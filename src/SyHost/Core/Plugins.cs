// =====================================================================
//  SyHost - eklentiler (yalnızca Modern sürüm)
//  Eklenti = SyHost'un yanında çalışan ayrı bir program (ör. FRS). SyHost onu indirir, karmasını doğrular,
//  Data\plugins\<kimlik>\ klasörüne koyar ve istenince açar. SyHost'un içine kod yüklenmez.
//    Resmî     : bu dosyadaki katalog (SyHost ekibi seçer, karma ve adres sabittir; yeni bir SyHost sürümüyle güncellenir)
//    Topluluk  : kullanıcının GitHub deposu olarak eklediği; ekip incelemedi, açıkça uyarılır, karma yine zorunludur
//  Kurulu olanlar Data\plugins.json'da durur. Hiçbir eklenti SyHost açılırken kendiliğinden çalışmaz.
// =====================================================================
using System.Diagnostics;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace SyHost;

sealed class PluginDef
{
    public string Id, Name, Publisher, Repo, Version, File, Sha256, Url, Desc, License;
    public string[] Tags = Array.Empty<string>();
    public bool Official, Admin, SelfUpdates;   // Admin: açılırken Windows yönetici izni (UAC) ister; SelfUpdates: kendi kendini günceller (karma yalnızca kurulumda denetlenir)
    public long Size;
    public bool Installed;
    public string InstalledVersion;
}

static class Plugins
{
    /// <summary>Etiketler: süzgeç çubuğunda bunlar listelenir (Türkçe kaynak metin; arayüzde çevrilir).</summary>
    public static readonly string[] KnownTags = { "RAM", "Mod", "Yedek", "Ağ", "Araç" };

    // ---- Resmî katalog ----
    public static readonly PluginDef[] Official =
    {
        new PluginDef
        {
            Id = "frs", Name = "FRS", Publisher = "veyselpavyoncuoglu", Official = true, Repo = "veyselpavyoncuoglu/FRS",
            Version = "2.2", File = "FRS.exe", Size = 8841445,
            Sha256 = "cfb6331bc4d40cc85892923c1a68aee02074c90bc07acdee56d5924a859bf158",
            Url = "https://github.com/veyselpavyoncuoglu/FRS/releases/download/v2.2/FRS.exe",
            Tags = new[] { "RAM", "Araç" }, Admin = true, SelfUpdates = true, License = "MIT",
            Desc = "Windows'un RAM'ini temizler ve belleğin nereye gittiğini gösterir; kendi MCP sunucusu da var. Sunucunun Java belleğini küçültmez (bunu SyHost'un 'Java belleğini temizle' ayarı yapar).",
        },
    };

    static readonly Regex IdRx = new Regex("^[a-z0-9][a-z0-9-]{0,60}$", RegexOptions.CultureInvariant);
    static readonly Regex RepoRx = new Regex("^[A-Za-z0-9_.-]{1,39}/[A-Za-z0-9_.-]{1,100}$", RegexOptions.CultureInvariant);

    static string Dir(string data) => Path.Combine(data, "plugins");
    static string Db(string data) => Path.Combine(data, "plugins.json");
    public static string FolderOf(string data, string id) => Path.Combine(Dir(data), id);
    public static string ExeOf(string data, PluginDef d) => Path.Combine(FolderOf(data, d.Id), d.File);

    /// <summary>GitHub API adresi; test için yalnızca 127.0.0.1'e yönlendirilebilir (SYHOST_GITHUB_API).</summary>
    public static string GithubApi
    {
        get
        {
            string v = Environment.GetEnvironmentVariable("SYHOST_GITHUB_API");
            return !string.IsNullOrEmpty(v) && Uri.TryCreate(v, UriKind.Absolute, out Uri u) && u.IsLoopback ? v.TrimEnd('/') : "https://api.github.com";
        }
    }
    static bool ApiOverridden => GithubApi != "https://api.github.com";

    // ---- kurulu eklentiler (Data\plugins.json) ----
    public static List<PluginDef> LoadInstalled(string data)
    {
        var list = new List<PluginDef>();
        try
        {
            if (!File.Exists(Db(data))) return list;
            using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(Db(data)));
            foreach (JsonElement e in doc.RootElement.EnumerateArray())
            {
                var d = new PluginDef
                {
                    Id = S(e, "id"), Name = S(e, "name"), Publisher = S(e, "publisher"), Repo = S(e, "repo"), Version = S(e, "version"),
                    File = S(e, "file"), Sha256 = S(e, "sha256"), Url = S(e, "url"), Desc = S(e, "desc"), License = S(e, "license"),
                    Official = B(e, "official"), Admin = B(e, "admin"), SelfUpdates = B(e, "selfUpdates"),
                    Size = e.TryGetProperty("size", out JsonElement sz) && sz.TryGetInt64(out long l) ? l : 0, Installed = true,
                };
                d.InstalledVersion = d.Version;
                var tags = new List<string>();
                if (e.TryGetProperty("tags", out JsonElement t) && t.ValueKind == JsonValueKind.Array) foreach (JsonElement x in t.EnumerateArray()) if (x.ValueKind == JsonValueKind.String) tags.Add(x.GetString());
                d.Tags = tags.ToArray();
                // Kayıt bozuksa ya da klasör dışına işaret ediyorsa atla
                if (!IdRx.IsMatch(d.Id ?? "") || string.IsNullOrEmpty(d.File) || d.File.IndexOfAny(new[] { '\\', '/', ':' }) >= 0 || d.File.Contains("..")) continue;
                list.Add(d);
            }
        }
        catch { }
        return list;
    }

    static string S(JsonElement e, string p) => e.TryGetProperty(p, out JsonElement v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
    static bool B(JsonElement e, string p) => e.TryGetProperty(p, out JsonElement v) && v.ValueKind == JsonValueKind.True;

    static void SaveInstalled(string data, List<PluginDef> list)
    {
        Directory.CreateDirectory(data);
        using var ms = new MemoryStream();
        using (var w = new Utf8JsonWriter(ms, new JsonWriterOptions { Indented = true }))
        {
            w.WriteStartArray();
            foreach (PluginDef d in list)
            {
                w.WriteStartObject();
                w.WriteString("id", d.Id); w.WriteString("name", d.Name); w.WriteString("publisher", d.Publisher); w.WriteString("repo", d.Repo);
                w.WriteString("version", d.Version); w.WriteString("file", d.File); w.WriteString("sha256", d.Sha256); w.WriteString("url", d.Url);
                w.WriteString("desc", d.Desc); w.WriteString("license", d.License); w.WriteNumber("size", d.Size);
                w.WriteBoolean("official", d.Official); w.WriteBoolean("admin", d.Admin); w.WriteBoolean("selfUpdates", d.SelfUpdates);
                w.WriteStartArray("tags"); foreach (string t in d.Tags) w.WriteStringValue(t); w.WriteEndArray();
                w.WriteEndObject();
            }
            w.WriteEndArray();
        }
        string tmp = Db(data) + ".tmp";
        File.WriteAllBytes(tmp, ms.ToArray());
        File.Move(tmp, Db(data), true);
    }

    /// <summary>Resmî katalog + kurulu topluluk eklentileri; kurulu olanlar işaretli, resmî olanın yeni sürümü katalogdaysa InstalledVersion eski kalır.</summary>
    public static List<PluginDef> All(string data)
    {
        List<PluginDef> inst = LoadInstalled(data);
        var all = new List<PluginDef>();
        foreach (PluginDef o in Official)
        {
            PluginDef rec = inst.Find(x => x.Id == o.Id);
            all.Add(Copy(o, rec != null, rec?.Version));
        }
        foreach (PluginDef c in inst) if (!c.Official && !all.Exists(x => x.Id == c.Id)) all.Add(Copy(c, true, c.Version));
        return all;
    }

    static PluginDef Copy(PluginDef d, bool installed, string installedVer) => new PluginDef
    {
        Id = d.Id, Name = d.Name, Publisher = d.Publisher, Repo = d.Repo, Version = d.Version, File = d.File, Sha256 = d.Sha256, Url = d.Url, Desc = d.Desc,
        License = d.License, Tags = d.Tags, Official = d.Official, Admin = d.Admin, SelfUpdates = d.SelfUpdates, Size = d.Size, Installed = installed, InstalledVersion = installedVer,
    };

    /// <summary>Kurulu mu ve katalogdaki sürüm daha yeni mi?</summary>
    public static bool UpdateAvailable(PluginDef d) => d.Installed && d.InstalledVersion != d.Version && Updater.ParseVersion(d.Version) is { } n && (Updater.ParseVersion(d.InstalledVersion) is not { } o || n > o);

    // ---- topluluk eklentisi: "sahip/depo" -> son sürümdeki ilk .exe ----
    public static bool ValidRepo(string r) => r != null && RepoRx.IsMatch(r);

    public static PluginDef FromRepo(string ownerRepo)
    {
        if (!ValidRepo(ownerRepo)) throw new UpdateError("depo adı 'sahip/depo' biçiminde olmalı");
        using var h = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        h.DefaultRequestHeaders.UserAgent.ParseAdd("SyHost");
        h.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        string json;
        try { json = h.GetStringAsync(GithubApi + "/repos/" + ownerRepo + "/releases/latest").GetAwaiter().GetResult(); }
        catch (Exception ex) { throw new UpdateError("GitHub'dan alınamadı: " + ex.Message); }
        return ParseRepoRelease(ownerRepo, json);
    }

    public static PluginDef ParseRepoRelease(string ownerRepo, string json)
    {
        using JsonDocument doc = JsonDocument.Parse(json);
        JsonElement r = doc.RootElement;
        if (B(r, "draft") || B(r, "prerelease")) throw new UpdateError("depoda kararlı bir sürüm yok");
        string tag = S(r, "tag_name") ?? "?";
        if (r.TryGetProperty("assets", out JsonElement assets) && assets.ValueKind == JsonValueKind.Array)
            foreach (JsonElement a in assets.EnumerateArray())
            {
                string name = S(a, "name") ?? "";
                if (!name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || name.IndexOfAny(new[] { '\\', '/', ':' }) >= 0 || name.Contains("..")) continue;
                string url = S(a, "browser_download_url") ?? "";
                string prefix = "https://github.com/" + ownerRepo + "/releases/download/";
                if (!(ApiOverridden ? Uri.TryCreate(url, UriKind.Absolute, out Uri u) && u.IsLoopback : url.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
                    throw new UpdateError("indirme adresi beklenen yerde değil");
                string digest = S(a, "digest") ?? "";
                if (!digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase) || !Regex.IsMatch(digest.Substring(7), "^[0-9a-fA-F]{64}$"))
                    throw new UpdateError("sürümde SHA-256 yok, eklenti kurulmaz");
                long size = a.TryGetProperty("size", out JsonElement s) && s.TryGetInt64(out long sz) ? sz : 0;
                if (size <= 0 || size > (500L << 20)) throw new UpdateError("dosya boyutu geçersiz");
                string[] parts = ownerRepo.Split('/');
                string id = "c-" + Regex.Replace((parts[0] + "-" + parts[1]).ToLowerInvariant(), "[^a-z0-9-]", "-");
                if (id.Length > 61) id = id.Substring(0, 61);
                return new PluginDef
                {
                    Id = id, Name = parts[1], Publisher = parts[0], Repo = ownerRepo, Version = tag.TrimStart('v', 'V'), File = name, Size = size,
                    Sha256 = digest.Substring(7).ToLowerInvariant(), Url = url, Official = false, Tags = new[] { "Araç" },
                    Desc = (S(r, "body") ?? "").Replace("\r", "").Split('\n').FirstOrDefault(l => l.Trim().Length > 0)?.Trim() ?? "",
                };
            }
        throw new UpdateError("son sürümde .exe dosyası yok");
    }

    // ---- kur / kaldır / aç ----
    /// <summary>İndirir, boyut ve SHA-256'yı denetler, klasöre koyar ve kayda yazar. Hata olursa hiçbir şey kalmaz.</summary>
    public static void Install(string data, PluginDef d, string appVersion, Action<long, long> progress = null)
    {
        if (!IdRx.IsMatch(d.Id) || d.File.IndexOfAny(new[] { '\\', '/', ':' }) >= 0 || d.File.Contains("..")) throw new UpdateError("eklenti kaydı geçersiz");
        string folder = FolderOf(data, d.Id), tmp = Path.Combine(Dir(data), d.Id + ".indiriliyor");
        try { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); } catch { }
        Directory.CreateDirectory(tmp);
        string dest = Path.Combine(tmp, d.File);
        try
        {
            Updater.FetchFile(d.Url, dest, d.Size, appVersion, progress, ApiOverridden);
            string hex;
            using (var fs = new FileStream(dest, FileMode.Open, FileAccess.Read, FileShare.Read)) hex = Convert.ToHexString(SHA256.HashData(fs)).ToLowerInvariant();
            if (hex != d.Sha256.ToLowerInvariant()) throw new UpdateError("SHA-256 tutmuyor");
            using (var fs = File.OpenRead(dest)) if (fs.ReadByte() != 'M' || fs.ReadByte() != 'Z') throw new UpdateError("Windows programı değil");
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            Directory.Move(tmp, folder);
            List<PluginDef> list = LoadInstalled(data);
            list.RemoveAll(x => x.Id == d.Id);
            d.Installed = true; d.InstalledVersion = d.Version;
            list.Add(d);
            SaveInstalled(data, list);
        }
        catch (Exception ex)
        {
            try { Directory.Delete(tmp, true); } catch { }
            throw ex is UpdateError ? ex : new UpdateError(ex.Message);
        }
    }

    public static void Remove(string data, string id)
    {
        if (!IdRx.IsMatch(id ?? "")) throw new UpdateError("eklenti kimliği geçersiz");
        List<PluginDef> list = LoadInstalled(data);
        list.RemoveAll(x => x.Id == id);
        SaveInstalled(data, list);
        string folder = FolderOf(data, id);
        // Yalnızca Data\plugins altındaki kendi klasörü (kimlik doğrulandı, ayraç içermez)
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
    }

    /// <summary>Eklentiyi açar. Admin ise Windows yönetici izni sorar (kullanıcı reddederse hata mesajı). Dönüş: boş = tamam, doluysa hata.</summary>
    public static string Launch(string data, PluginDef d)
    {
        string exe = ExeOf(data, d);
        if (!File.Exists(exe)) return "dosya yok, yeniden kur";
        try
        {
            Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(exe) });
            return "";
        }
        catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 1223) { return "yönetici izni verilmedi"; }
        catch (Exception ex) { return ex.Message; }
    }
}
