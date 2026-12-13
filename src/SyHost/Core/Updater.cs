// =====================================================================
//  SyHost - kendi kendini güncelleme (yalnızca Modern sürüm)
//  GitHub'ın son sürümüne bakar, SyHost-<sürüm>.exe'yi iner, doğrular ve yerine koyar.
//  Doğrulama: SHA-256 (sürüm notundaki "### SHA-256" bloğu ya da dosyanın "digest" alanı) + boyut +
//  exe'nin sürüm bilgisi. Karma bulunamazsa ya da tutmazsa hiçbir şey değişmez.
//  Test için: SYHOST_UPDATE_API ortam değişkeni API adresini değiştirir (yalnızca 127.0.0.1'e izin verilir).
// =====================================================================
using System.Net.Http;
using System.Text;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace SyHost;

sealed class UpdateError : Exception { public UpdateError(string m) : base(m) { } }

sealed class UpdateRelease
{
    public string Version, Notes, Url, Sha256;
    public long Size;
}

static class Updater
{
    const string DefaultApi = "https://api.github.com/repos/sykait/SyHost";
    const string DownloadPrefix = "https://github.com/sykait/SyHost/releases/download/";
    const long MaxExe = 200L << 20;   // SyHost ~12 MB; bundan büyüğü bozuk say

    /// <summary>Test için: yalnızca bu bilgisayardaki sahte bir GitHub'a işaret edebilir.</summary>
    public static string Api
    {
        get
        {
            string v = Environment.GetEnvironmentVariable("SYHOST_UPDATE_API");
            if (!string.IsNullOrEmpty(v) && Uri.TryCreate(v, UriKind.Absolute, out Uri u) && u.IsLoopback) return v.TrimEnd('/');
            return DefaultApi;
        }
    }
    static bool Overridden => Api != DefaultApi;

    static HttpClient Http(string current)
    {
        var h = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
        h.DefaultRequestHeaders.UserAgent.ParseAdd("SyHost/" + current);   // yalnızca sürüm: başka hiçbir bilgi gönderilmez
        h.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return h;
    }

    /// <summary>"v1.2.0" / "1.2.0" -> Version; anlaşılmazsa null.</summary>
    public static Version ParseVersion(string tag)
    {
        if (string.IsNullOrWhiteSpace(tag)) return null;
        string t = tag.Trim().TrimStart('v', 'V');
        return Version.TryParse(t, out Version v) && v.Major >= 0 && v.Minor >= 0 ? v : null;
    }

    /// <summary>Sürüm notundaki "karma  SyHost-1.2.0.exe" satırı ya da dosyanın "sha256:..." digest'i.</summary>
    public static string FindHash(string body, string digest, string assetName)
    {
        if (!string.IsNullOrEmpty(digest) && digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
        {
            string h = digest.Substring(7).Trim().ToLowerInvariant();
            if (Regex.IsMatch(h, "^[0-9a-f]{64}$")) return h;
        }
        Match m = Regex.Match(body ?? "", "(?m)^\\s*([0-9a-fA-F]{64})\\s+\\*?" + Regex.Escape(assetName) + "\\s*$", RegexOptions.CultureInvariant);
        return m.Success ? m.Groups[1].Value.ToLowerInvariant() : null;
    }

    /// <summary>release JSON'undan güncelleme bilgisi; yeni değilse ya da dosya yoksa null. Karma yoksa UpdateError.</summary>
    public static UpdateRelease Parse(string json, string current)
    {
        using JsonDocument doc = JsonDocument.Parse(json);
        JsonElement r = doc.RootElement;
        if (r.ValueKind != JsonValueKind.Object) throw new UpdateError("release bilgisi okunamadı");
        if (Bool(r, "draft") || Bool(r, "prerelease")) return null;
        Version latest = ParseVersion(Str(r, "tag_name")), now = ParseVersion(current);
        if (latest == null || now == null || latest <= now) return null;   // asla eski sürüme dönmez
        string ver = latest.ToString(3), name = "SyHost-" + ver + ".exe";
        if (!r.TryGetProperty("assets", out JsonElement assets) || assets.ValueKind != JsonValueKind.Array) return null;
        foreach (JsonElement a in assets.EnumerateArray())
        {
            if (!string.Equals(Str(a, "name"), name, StringComparison.Ordinal)) continue;   // Legacy exe'si değil
            string url = Str(a, "browser_download_url");
            if (!(Overridden ? Uri.TryCreate(url, UriKind.Absolute, out Uri u) && u.IsLoopback : url.StartsWith(DownloadPrefix + "v" + ver + "/", StringComparison.Ordinal)))
                throw new UpdateError("indirme adresi beklenen yerde değil");
            string sha = FindHash(Str(r, "body"), Str(a, "digest"), name);
            if (sha == null) throw new UpdateError("sürümde SHA-256 yok, güncelleme yapılmadı");
            long size = a.TryGetProperty("size", out JsonElement s) && s.TryGetInt64(out long sz) ? sz : 0;
            if (size <= 0 || size > MaxExe) throw new UpdateError("dosya boyutu geçersiz");
            return new UpdateRelease { Version = ver, Notes = Str(r, "body") ?? "", Url = url, Sha256 = sha, Size = size };
        }
        return null;
    }

    static string Str(JsonElement e, string p) => e.TryGetProperty(p, out JsonElement v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
    static bool Bool(JsonElement e, string p) => e.TryGetProperty(p, out JsonElement v) && v.ValueKind == JsonValueKind.True;

    // Son bakışın ETag'i ve cevabı: değişmediyse GitHub 304 döner (bu istekler GitHub'ın saatlik sınırına sayılmaz)
    static string etag, etagJson;
    static readonly object etagLock = new();

    /// <summary>Test için: yalnızca sahte GitHub'a bakılırken SYHOST_UPDATE_AS şimdiki sürüm yerine geçer.</summary>
    public static string CurrentFor(string current)
    {
        string v = Environment.GetEnvironmentVariable("SYHOST_UPDATE_AS");
        return Overridden && ParseVersion(v) != null ? v : current;
    }

    /// <summary>GitHub'dan son sürüme bak. Yeni sürüm yoksa null.</summary>
    public static UpdateRelease Check(string current)
    {
        current = CurrentFor(current);
        try
        {
            using HttpClient h = Http(current);
            h.Timeout = TimeSpan.FromSeconds(20);
            using var req = new HttpRequestMessage(HttpMethod.Get, Api + "/releases/latest");
            lock (etagLock) { if (etag != null) req.Headers.TryAddWithoutValidation("If-None-Match", etag); }
            using HttpResponseMessage resp = h.SendAsync(req).GetAwaiter().GetResult();
            string json;
            if (resp.StatusCode == System.Net.HttpStatusCode.NotModified) { lock (etagLock) json = etagJson; }
            else
            {
                resp.EnsureSuccessStatusCode();
                json = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                lock (etagLock) { etag = resp.Headers.ETag?.Tag; etagJson = etag != null ? json : null; }
            }
            if (json == null) throw new UpdateError("GitHub boş cevap verdi");
            return Parse(json, current);
        }
        catch (UpdateError) { throw; }
        catch (Exception ex) { throw new UpdateError(ex.Message); }
    }

    /// <summary>Sürüm notundan okunacak kısım: indirme tablosu, "Temiz mi?" ve karma bloğu atılır; işaretler sadeleştirilir.
    /// Satırlar: "# başlık" (başlık), "• madde", düz metin. Boş satırlar korunur.</summary>
    public static List<string> PatchNotes(string body)
    {
        var res = new List<string>();
        if (string.IsNullOrWhiteSpace(body)) return res;
        bool skip = false, fence = false;
        foreach (string raw in body.Replace("\r", "").Split('\n'))
        {
            string l = raw.TrimEnd();
            if (l.TrimStart().StartsWith("```", StringComparison.Ordinal)) { fence = !fence; continue; }
            if (fence) continue;
            if (l.StartsWith("## ", StringComparison.Ordinal) || l.StartsWith("### ", StringComparison.Ordinal))
            {
                string t = l.TrimStart('#').Trim();
                skip = t.StartsWith("Which file", StringComparison.OrdinalIgnoreCase) || t.StartsWith("Is it clean", StringComparison.OrdinalIgnoreCase) || t.StartsWith("SHA-256", StringComparison.OrdinalIgnoreCase);
                if (!skip) res.Add("# " + Plain(t));
                continue;
            }
            if (skip || l.StartsWith("|", StringComparison.Ordinal) || l.StartsWith("The SHA-256 checksums", StringComparison.Ordinal)) continue;
            if (l.TrimStart().StartsWith("- ", StringComparison.Ordinal) || l.TrimStart().StartsWith("* ", StringComparison.Ordinal)) { res.Add("• " + Plain(l.TrimStart().Substring(2))); continue; }
            if (l.StartsWith("  ", StringComparison.Ordinal) && res.Count > 0 && res[res.Count - 1].StartsWith("•", StringComparison.Ordinal)) { res[res.Count - 1] += " " + Plain(l.Trim()); continue; }   // maddenin devamı
            res.Add(Plain(l.Trim()));
        }
        // baştaki/sondaki ve art arda boş satırlar
        var clean = new List<string>();
        foreach (string s in res) { if (s.Length == 0 && (clean.Count == 0 || clean[clean.Count - 1].Length == 0)) continue; clean.Add(s); }
        while (clean.Count > 0 && clean[clean.Count - 1].Length == 0) clean.RemoveAt(clean.Count - 1);
        return clean;
    }

    static string Plain(string s)
    {
        s = Regex.Replace(s, @"\[([^\]]+)\]\([^)]*\)", "$1");   // [metin](adres) -> metin
        return s.Replace("**", "").Replace("`", "").Replace("*", "").Trim();
    }

    /// <summary>Data\ayarlar.json'daki kip (otomatik, sor, kapali); okunamazsa varsayılan "otomatik".</summary>
    public static string ModeFromFile(string root)
    {
        try
        {
            using JsonDocument d = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, Portable.DataName, "ayarlar.json")));
            string m = Str(d.RootElement, "guncelleme");
            return m is "sor" or "kapali" ? m : "otomatik";
        }
        catch { return "otomatik"; }
    }

    public static string NewPath(string exe) => exe + ".new";
    static string SidePath(string exe) => exe + ".new.json";

    /// <summary>Yeni exe'yi yanına indirir ve doğrular (SyHost.exe.new). Hata olursa dosya silinir, hiçbir şey değişmez.</summary>
    public static void Download(UpdateRelease r, string exe, string current, Action<long, long> progress = null)
    {
        string dest = NewPath(exe);
        Discard(exe);
        try
        {
            FetchFile(r.Url, dest, r.Size, current, progress, Overridden);
            Verify(dest, r.Version, r.Sha256, r.Size);
            File.WriteAllText(SidePath(exe), SideJson(r), new UTF8Encoding(false));
        }
        catch (Exception ex)
        {
            Discard(exe);
            throw ex is UpdateError ? ex : new UpdateError(ex.Message);
        }
    }

    static string SideJson(UpdateRelease r)
    {
        using var ms = new MemoryStream();
        using (var w = new Utf8JsonWriter(ms, new JsonWriterOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
        {
            w.WriteStartObject();
            w.WriteString("version", r.Version); w.WriteString("sha256", r.Sha256); w.WriteNumber("size", r.Size);
            w.WriteString("notes", (r.Notes ?? "").Length > 20000 ? r.Notes.Substring(0, 20000) : r.Notes ?? "");
            w.WriteEndObject();
        }
        return Encoding.UTF8.GetString(ms.ToArray());
    }

    /// <summary>Yeni sürüm yerine konunca bırakılan iz (sürüm ve notlar): yeni SyHost açılışta "güncellendi" bildirimi gösterir.</summary>
    public static string AppliedPath(string exe) => exe + ".applied.json";

    /// <summary>Bir önceki açılışta yerine konan sürümün notları; yoksa null. Okununca silinir.</summary>
    public static (string Version, string Notes)? TakeApplied(string exe)
    {
        string p = AppliedPath(exe);
        try
        {
            if (!File.Exists(p)) return null;
            using JsonDocument d = JsonDocument.Parse(File.ReadAllText(p));
            var res = (Str(d.RootElement, "version"), Str(d.RootElement, "notes") ?? "");
            try { File.Delete(p); } catch { }
            return res.Item1 == null ? null : res;
        }
        catch { try { File.Delete(p); } catch { } return null; }
    }

    /// <summary>Bir adresi dosyaya indirir (yalnızca https; test için loopback http). Beklenenden büyükse keser. Dosya indirme bitene kadar kilitli tutulur.</summary>
    public static void FetchFile(string url, string dest, long size, string current, Action<long, long> progress, bool allowLoopbackHttp = false)
    {
        bool ok = Uri.TryCreate(url, UriKind.Absolute, out Uri u) && (u.Scheme == Uri.UriSchemeHttps || (allowLoopbackHttp && u.IsLoopback));
        if (!ok) throw new UpdateError("yalnızca https adresinden indirilir");
        using HttpClient h = Http(current);
        using HttpResponseMessage resp = h.GetAsync(url, HttpCompletionOption.ResponseHeadersRead).GetAwaiter().GetResult();
        resp.EnsureSuccessStatusCode();
        using var fs = new FileStream(dest, FileMode.Create, FileAccess.Write, FileShare.None);
        using Stream src = resp.Content.ReadAsStreamAsync().GetAwaiter().GetResult();
        byte[] buf = new byte[81920];
        long total = 0; int n;
        while ((n = src.Read(buf, 0, buf.Length)) > 0)
        {
            total += n;
            if (total > size) throw new UpdateError("dosya beklenenden büyük");
            fs.Write(buf, 0, n);
            progress?.Invoke(total, size);
        }
    }

    /// <summary>Boyut, SHA-256, "MZ" ve exe'nin sürüm bilgisi beklenenle aynı mı?</summary>
    public static void Verify(string path, string version, string sha256, long size)
    {
        var fi = new FileInfo(path);
        if (!fi.Exists || fi.Length != size) throw new UpdateError("boyut tutmuyor");
        string hex;
        using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read)) hex = Convert.ToHexString(SHA256.HashData(fs)).ToLowerInvariant();
        if (hex != sha256.ToLowerInvariant()) throw new UpdateError("SHA-256 tutmuyor");
        using (var fs = File.OpenRead(path)) if (fs.ReadByte() != 'M' || fs.ReadByte() != 'Z') throw new UpdateError("Windows programı değil");
        string fv = System.Diagnostics.FileVersionInfo.GetVersionInfo(path).FileVersion;
        if (fv != version + ".0") throw new UpdateError("exe'nin sürümü (" + fv + ") beklenenle (" + version + ") uyuşmuyor");
    }

    /// <summary>İndirilmiş, doğrulanmış ve şimdikinden yeni bir exe bekliyor mu? Sürümü verir; yoksa null (bozuksa siler).</summary>
    public static string Pending(string exe, string current)
    {
        string neu = NewPath(exe), side = SidePath(exe);
        if (!File.Exists(neu) || !File.Exists(side)) return null;
        try
        {
            using JsonDocument d = JsonDocument.Parse(File.ReadAllText(side));
            string ver = Str(d.RootElement, "version"), sha = Str(d.RootElement, "sha256");
            long size = d.RootElement.GetProperty("size").GetInt64();
            Version v = ParseVersion(ver), now = ParseVersion(current);
            if (v == null || now == null || v <= now) { Discard(exe); return null; }
            Verify(neu, ver, sha, size);
            return ver;
        }
        catch { Discard(exe); return null; }
    }

    /// <summary>SyHost.exe.new -> SyHost.exe. Her adımda hata olursa eski exe geri konur.</summary>
    public static bool Swap(string exe)
    {
        string neu = NewPath(exe), old = exe + ".old";
        try
        {
            if (!File.Exists(neu)) return false;
            try { if (File.Exists(old)) File.Delete(old); } catch { }
            File.Move(exe, old);   // çalışan exe'nin adı değiştirilebilir, silinemez
            try { File.Move(neu, exe); }
            catch { try { File.Move(old, exe); } catch { } return false; }
            try { if (File.Exists(SidePath(exe))) File.Copy(SidePath(exe), AppliedPath(exe), true); } catch { }
            try { File.Delete(SidePath(exe)); } catch { }
            return true;
        }
        catch { return false; }
    }

    /// <summary>Önceki güncellemeden kalan .old dosyası (eski SyHost kapanırken kilitli olabilir, birkaç kez dener).</summary>
    public static void CleanOld(string exe)
    {
        string old = exe + ".old";
        for (int i = 0; i < 20 && File.Exists(old); i++)
        {
            try { File.Delete(old); } catch { Thread.Sleep(250); }
        }
    }

    public static void Discard(string exe)
    {
        try { File.Delete(NewPath(exe)); } catch { }
        try { File.Delete(SidePath(exe)); } catch { }
    }
}
