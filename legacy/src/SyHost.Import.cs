// =====================================================================
//  SyHost - başka kaynaklardan gelen paketleri Modrinth paketine (.mrpack) çevirir
//  Kaynaklar: CurseForge paketi (.zip, içinde modlarla), Prism / MultiMC örneği, hazır sunucu paketi ya da herhangi
//  bir klasör / .zip (içinde "mods" klasörü olan). Çıktı: modrinth.index.json (dosya listesi boş) + overrides/<her şey>.
//  Böylece mevcut kurulum hattı (Java, mod yükleyici, ayar dosyaları, dünya) hiç değişmeden çalışır.
//  İki sürümde ortak (C# 5: $"" , ?. , => , out var YOK; Windows PowerShell'in csc'si derleyebilsin).
//  İndirme YOK: modlar kaynağın içinde olmalı (CurseForge'da "modlarla dışa aktar").
// =====================================================================
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

namespace SyHost
{
    /// <summary>Çevirinin sonucu: ekranda ve kurulumda gösterilecek bilgiler.</summary>
    public sealed class ImportResult
    {
        public string Name, Version, Mc, Loader, LoaderVer;   // Loader: neoforge | forge | fabric | quilt
        public string Source;                                  // curseforge | prism | genel
        public int Mods, ClientOnly;
    }

    public static class PackImport
    {
        // ---------- Kaynak: klasör ya da zip, aynı arayüz ----------
        abstract class Src
        {
            public List<string> Names = new List<string>();   // "/" ile ayrılmış göreli yollar (yalnızca dosyalar)
            public abstract byte[] Read(string rel);
            public bool Has(string rel) { return Names.Contains(rel); }
        }

        sealed class DirSrc : Src
        {
            readonly string root;
            public DirSrc(string dir)
            {
                root = dir.TrimEnd('\\', '/');
                foreach (string f in Directory.GetFiles(root, "*", SearchOption.AllDirectories))
                    Names.Add(f.Substring(root.Length + 1).Replace('\\', '/'));
            }
            public override byte[] Read(string rel) { return File.ReadAllBytes(Path.Combine(root, rel.Replace('/', '\\'))); }
        }

        sealed class ZipSrc : Src, IDisposable
        {
            readonly ZipArchive zip;
            readonly Dictionary<string, ZipArchiveEntry> map = new Dictionary<string, ZipArchiveEntry>(StringComparer.Ordinal);
            public ZipSrc(string path)
            {
                zip = ZipFile.OpenRead(path);
                foreach (ZipArchiveEntry e in zip.Entries)
                {
                    if (e.Name.Length == 0) continue;
                    string n = e.FullName.Replace('\\', '/');
                    map[n] = e; Names.Add(n);
                }
            }
            public override byte[] Read(string rel)
            {
                using (Stream s = map[rel].Open())
                using (MemoryStream ms = new MemoryStream())
                {
                    byte[] buf = new byte[81920]; int n;
                    while ((n = s.Read(buf, 0, buf.Length)) > 0) ms.Write(buf, 0, n);
                    return ms.ToArray();
                }
            }
            public void Dispose() { zip.Dispose(); }
        }

        // Sunucuda çalışmayan bilinen oyuncu modları (dosya adında geçer). Fabric'te ayrıca fabric.mod.json "environment": "client".
        static readonly string[] ClientNames =
        {
            "optifine", "sodium", "iris", "embeddium", "rubidium", "oculus", "xaerominimap", "xaeroworldmap", "xaeros_minimap", "xaeros_world_map",
            "betterf3", "modmenu", "lambdynlights", "entityculling", "immediatelyfast", "continuity", "replaymod", "mousetweaks", "controlling",
            "notenoughanimations", "skinlayers3d", "indium", "zume", "fabricskyboxes", "citresewn", "dynamic_fps", "dynamicfps", "sodiumextra",
            "reeses_sodium_options", "reeses-sodium-options", "iris-flywheel", "cull-leaves", "cullleaves", "particlerain", "nvidium",
        };

        static readonly Regex SideRx = new Regex("side\\s*=\\s*\"([A-Za-z]+)\"", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);
        // Yeni sunucuya geçmeyecekler: günlükler, yedekler, SyHost'un kendi klasörü, yükleyicinin yeniden kuracağı kütüphaneler,
        // oyuncu tarafı (resourcepacks, shaderpacks), başlatma betikleri ve jar'ları (SyHost kendi Java bayraklarıyla açar)
        static readonly Regex SkipRx = new Regex("^(logs|crash-reports|crash_reports|screenshots|\\.git|\\.fabric|\\.syhost|\\.mixin\\.out|versions|libraries|cache|yedekler|backups?|resourcepacks|shaderpacks|saves/.*/session\\.lock)(/|$)|(^|/)(options\\.txt|servers\\.dat|usercache\\.json|user_jvm_args\\.txt|eula\\.txt|\\.DS_Store|Thumbs\\.db)$|^[^/]+\\.(jar|bat|cmd|sh|ps1)$|\\.log$|(^|/)session\\.lock$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

        /// <summary>Jar sunucuda işe yaramaz mı? İçindeki bilgiden (Fabric "environment", Forge "side") ve bilinen adlardan anlaşılır.</summary>
        public static bool IsClientOnlyJar(string fileName, byte[] jar)
        {
            string fn = (fileName ?? "").ToLowerInvariant();
            foreach (string c in ClientNames) if (fn.IndexOf(c, StringComparison.Ordinal) >= 0) return true;
            if (jar == null) return false;
            try
            {
                using (MemoryStream ms = new MemoryStream(jar))
                using (ZipArchive z = new ZipArchive(ms, ZipArchiveMode.Read))
                {
                    ZipArchiveEntry fab = z.GetEntry("fabric.mod.json");
                    if (fab != null)
                    {
                        string t = ReadEntry(fab);
                        Match m = Regex.Match(t, "\"environment\"\\s*:\\s*\"([^\"]*)\"");
                        return m.Success && m.Groups[1].Value.ToLowerInvariant() == "client";
                    }
                    foreach (string toml in new string[] { "META-INF/neoforge.mods.toml", "META-INF/mods.toml" })
                    {
                        ZipArchiveEntry e = z.GetEntry(toml);
                        if (e == null) continue;
                        MatchCollection sides = SideRx.Matches(ReadEntry(e));
                        if (sides.Count == 0) return false;
                        foreach (Match s in sides) if (s.Groups[1].Value.ToUpperInvariant() != "CLIENT") return false;
                        return true;   // bütün bağımlılıklar "yalnızca oyuncu" diyor
                    }
                }
            }
            catch { }
            return false;
        }

        // UTF-8 metin; başındaki BOM (bazı araçlar yazar) atılır
        static string Utf8(byte[] b) { return Encoding.UTF8.GetString(b).TrimStart((char)0xFEFF); }

        static string ReadEntry(ZipArchiveEntry e)
        {
            using (StreamReader sr = new StreamReader(e.Open(), Encoding.UTF8)) return sr.ReadToEnd();
        }

        // ---------- Sürüm bilgisini bul ----------
        static string Prefix(string path) { int i = path.LastIndexOf('/'); return i < 0 ? "" : path.Substring(0, i + 1); }

        // En az derinlikteki dosyanın yolu (aynı derinlikte ilk bulunan); yoksa null
        static string Shallowest(List<string> names, string fileName)
        {
            string best = null; int bd = int.MaxValue;
            foreach (string n in names)
            {
                if (!n.Equals(fileName, StringComparison.OrdinalIgnoreCase) && !n.EndsWith("/" + fileName, StringComparison.OrdinalIgnoreCase)) continue;
                int d = n.Split('/').Length;
                if (d < bd) { bd = d; best = n; }
            }
            return best;
        }

        static Dictionary<string, object> Obj(object o) { return o as Dictionary<string, object>; }
        static List<object> Arr(object o) { return o as List<object>; }

        static string LoaderOfId(string id, out string ver)
        {
            // CurseForge: "forge-47.2.0", "neoforge-21.1.233", "fabric-0.16.10", "quilt-0.26.0"
            ver = null;
            if (string.IsNullOrEmpty(id)) return null;
            int dash = id.IndexOf('-');
            if (dash <= 0) return null;
            string k = id.Substring(0, dash).ToLowerInvariant();
            ver = id.Substring(dash + 1);
            if (k == "forge" || k == "neoforge" || k == "fabric" || k == "quilt") return k;
            return null;
        }

        /// <summary>Kaynaktan (klasör ya da .zip) bir .mrpack üretir. Sorun olursa PackError (Türkçe anahtar).</summary>
        public static ImportResult Convert(string source, string outMrpack)
        {
            if (string.IsNullOrEmpty(source) || (!File.Exists(source) && !Directory.Exists(source))) throw new PackError("Dosya ya da klasör bulunamadı.", null);
            Src s;
            string fallbackName = Path.GetFileNameWithoutExtension(source.TrimEnd('\\', '/'));
            if (Directory.Exists(source)) { fallbackName = Path.GetFileName(source.TrimEnd('\\', '/')); s = new DirSrc(source); }
            else
            {
                try { s = new ZipSrc(source); }
                catch (Exception) { throw new PackError("Bu dosya açılamadı (geçerli bir .zip değil).", null); }
            }
            try
            {
                ImportResult r = new ImportResult();
                r.Name = fallbackName; r.Version = "1.0.0"; r.Source = "genel";
                string game = null;   // oyun klasörünün yolu ("" ya da "x/"): mods, config, saves bunun içinde

                // 1) CurseForge: manifest.json
                string cf = Shallowest(s.Names, "manifest.json");
                if (cf != null)
                {
                    Dictionary<string, object> m = null;
                    try { m = Obj(MiniJson.Parse(Utf8(s.Read(cf)))); } catch { }
                    Dictionary<string, object> mcObj = m == null ? null : Obj(MiniJson.Get(m, "minecraft"));
                    if (mcObj != null && MiniJson.Get(mcObj, "version") is string)
                    {
                        r.Source = "curseforge"; r.Mc = (string)MiniJson.Get(mcObj, "version");
                        string nm = MiniJson.Str(MiniJson.Get(m, "name")), vr = MiniJson.Str(MiniJson.Get(m, "version"));
                        if (!string.IsNullOrEmpty(nm)) r.Name = nm;
                        if (!string.IsNullOrEmpty(vr)) r.Version = vr;
                        List<object> mls = Arr(MiniJson.Get(mcObj, "modLoaders"));
                        if (mls != null)
                        {
                            foreach (object o in mls)
                            {
                                string v; string l = LoaderOfId(MiniJson.Str(MiniJson.Get(Obj(o), "id")), out v);
                                if (l != null) { r.Loader = l; r.LoaderVer = v; if (MiniJson.Get(Obj(o), "primary") is bool && (bool)MiniJson.Get(Obj(o), "primary")) break; }
                            }
                        }
                        string ov = MiniJson.Str(MiniJson.Get(m, "overrides")); if (string.IsNullOrEmpty(ov)) ov = "overrides";
                        game = Prefix(cf) + ov + "/";
                    }
                }

                // 2) Prism / MultiMC: mmc-pack.json (+ minecraft/ ya da .minecraft/)
                if (game == null)
                {
                    string mmc = Shallowest(s.Names, "mmc-pack.json");
                    if (mmc != null)
                    {
                        Dictionary<string, object> m = null;
                        try { m = Obj(MiniJson.Parse(Utf8(s.Read(mmc)))); } catch { }
                        List<object> comps = m == null ? null : Arr(MiniJson.Get(m, "components"));
                        if (comps != null)
                        {
                            r.Source = "prism";
                            foreach (object o in comps)
                            {
                                Dictionary<string, object> c = Obj(o); string uid = MiniJson.Str(MiniJson.Get(c, "uid")), ver = MiniJson.Str(MiniJson.Get(c, "version"));
                                if (uid == "net.minecraft") r.Mc = ver;
                                else if (uid == "net.neoforged") { r.Loader = "neoforge"; r.LoaderVer = ver; }
                                else if (uid == "net.minecraftforge") { r.Loader = "forge"; r.LoaderVer = ver; }
                                else if (uid == "net.fabricmc.fabric-loader") { r.Loader = "fabric"; r.LoaderVer = ver; }
                                else if (uid == "org.quiltmc.quilt-loader") { r.Loader = "quilt"; r.LoaderVer = ver; }
                            }
                            string pre = Prefix(mmc);
                            foreach (string n in s.Names) { if (n.StartsWith(pre + ".minecraft/", StringComparison.Ordinal)) { game = pre + ".minecraft/"; break; } if (n.StartsWith(pre + "minecraft/", StringComparison.Ordinal)) game = pre + "minecraft/"; }
                            if (game == null) game = pre;
                        }
                    }
                }

                // 3) Genel: içinde .jar olan en sığ "mods" klasörü oyun klasörünün içindedir (sunucu paketi, kendi klasörün...)
                if (game == null)
                {
                    int bd = int.MaxValue;
                    foreach (string n in s.Names)
                    {
                        int i = n.IndexOf("mods/", StringComparison.Ordinal);
                        if (i < 0 || (i > 0 && n[i - 1] != '/') || !n.EndsWith(".jar", StringComparison.OrdinalIgnoreCase)) continue;
                        int d = n.Split('/').Length;
                        if (d < bd) { bd = d; game = n.Substring(0, i); }
                    }
                }
                if (game == null) throw new PackError("Burada bir 'mods' klasörü ya da mod dosyası bulamadım.", null);

                // Sürüm bilgisi yoksa sunucu paketinin dosyalarından çıkar (libraries/..., fabric-server-launch.jar)
                if (r.Mc == null || r.Loader == null || r.LoaderVer == null) GuessFromFiles(s, game, r);
                if (r.Mc == null || r.Loader == null || r.LoaderVer == null)
                    throw new PackError("Paketin Minecraft ve mod yükleyici sürümü anlaşılamadı. CurseForge ya da Prism paketi ver, ya da klasörde sunucunun 'libraries' klasörü olsun.", null);
                if (r.Loader == "quilt") throw new PackError("Quilt paketleri henüz desteklenmiyor (NeoForge, Forge, Fabric destekleniyor).", null);

                // Modların kendisi pakette mi?
                int jarCount = 0;
                foreach (string n in s.Names) if (n.StartsWith(game + "mods/", StringComparison.Ordinal) && n.EndsWith(".jar", StringComparison.OrdinalIgnoreCase)) jarCount++;
                if (jarCount == 0)
                    throw new PackError("Bu pakette modların kendisi yok (sadece liste). CurseForge'da profili modlarla birlikte dışa aktar ya da çalışan klasörünü ver.", null);

                // Çalışan bir sunucu klasörünün dünyası ("world" ya da server.properties'teki level-name) paketin kayıtlı dünyası olur:
                // sihirbaz onu "Paketteki kayıtlı dünyayla başla" diye sunar (yeni bir dünyanın üstüne kopyalanmaz)
                string level = LevelName(s, game);
                string levelPre = (level != null && s.Has(game + level + "/level.dat")) ? game + level + "/" : null;

                // Yaz
                string tmp = outMrpack + ".tmp";
                if (File.Exists(tmp)) File.Delete(tmp);
                using (ZipArchive zo = ZipFile.Open(tmp, ZipArchiveMode.Create))
                {
                    foreach (string n in s.Names)
                    {
                        if (!n.StartsWith(game, StringComparison.Ordinal)) continue;
                        string rel = n.Substring(game.Length);
                        if (rel.Length == 0 || rel.IndexOf("..", StringComparison.Ordinal) >= 0) continue;
                        if (levelPre != null && n.StartsWith(levelPre, StringComparison.Ordinal))
                        {
                            string inWorld = n.Substring(levelPre.Length);
                            if (inWorld.Length == 0 || inWorld.EndsWith("session.lock", StringComparison.OrdinalIgnoreCase)) continue;
                            rel = "saves/" + level + "/" + inWorld;   // kayıtlı dünya: SkipRx'e takılmasın
                            byte[] wdata = s.Read(n);
                            ZipArchiveEntry we = zo.CreateEntry("overrides/" + rel, CompressionLevel.Fastest);
                            using (Stream ws = we.Open()) ws.Write(wdata, 0, wdata.Length);
                            continue;
                        }
                        if (SkipRx.IsMatch(rel)) continue;
                        byte[] data = s.Read(n);
                        bool isMod = rel.StartsWith("mods/", StringComparison.Ordinal) && rel.EndsWith(".jar", StringComparison.OrdinalIgnoreCase) && rel.IndexOf('/', 5) < 0;
                        if (isMod)
                        {
                            if (IsClientOnlyJar(Path.GetFileName(rel), data)) { r.ClientOnly++; continue; }
                            r.Mods++;
                        }
                        ZipArchiveEntry e = zo.CreateEntry("overrides/" + rel, isMod ? CompressionLevel.NoCompression : CompressionLevel.Fastest);
                        using (Stream es = e.Open()) es.Write(data, 0, data.Length);
                    }
                    ZipArchiveEntry ie = zo.CreateEntry("modrinth.index.json");
                    using (StreamWriter w = new StreamWriter(ie.Open(), new UTF8Encoding(false))) w.Write(Index(r));
                }
                if (File.Exists(outMrpack)) File.Delete(outMrpack);
                File.Move(tmp, outMrpack);
                return r;
            }
            finally
            {
                IDisposable d = s as IDisposable;
                if (d != null) d.Dispose();
            }
        }

        // server.properties'teki level-name (yoksa "world")
        static string LevelName(Src s, string game)
        {
            string p = game + "server.properties";
            if (s.Has(p))
            {
                Match m = Regex.Match(Utf8(s.Read(p)), "^\\s*level-name\\s*=\\s*(.+?)\\s*$", RegexOptions.Multiline);
                if (m.Success && m.Groups[1].Value.IndexOfAny(new char[] { '/', '\\', ':' }) < 0 && m.Groups[1].Value.IndexOf("..", StringComparison.Ordinal) < 0) return m.Groups[1].Value;
            }
            return "world";
        }

        /// <summary>
        /// Kurulumun yazdığı server.properties. defaults: SyHost'un varsayılanları ("anahtar=değer"); forced: her zaman yazılanlar.
        /// keepExisting (başka kaynaktan içe aktarılan sunucu): varsayılanlar yalnızca eksik anahtarları doldurur, böylece kendi
        /// sunucunun çevrimdışı modu, MOTD'si, oyuncu sayısı gibi ayarları ezilmez. Dosya yoksa oluşturulur.
        /// </summary>
        public static void WriteServerProperties(string pf, string[] defaults, string[] forced, bool keepExisting)
        {
            List<string> lines = new List<string>();
            if (File.Exists(pf)) lines.AddRange(File.ReadAllLines(pf));
            foreach (string d in defaults) Apply(lines, d, !keepExisting);
            foreach (string f in forced) Apply(lines, f, true);
            File.WriteAllLines(pf, lines.ToArray(), new UTF8Encoding(false));
        }

        static void Apply(List<string> lines, string kv, bool overwrite)
        {
            int eq = kv == null ? -1 : kv.IndexOf('=');
            if (eq <= 0) return;
            string k = kv.Substring(0, eq), v = kv.Substring(eq + 1);
            Regex rx = new Regex("^" + Regex.Escape(k) + "=", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            bool found = false;
            for (int i = 0; i < lines.Count; i++)
                if (rx.IsMatch(lines[i])) { found = true; if (overwrite) lines[i] = k + "=" + v; }
            if (!found) lines.Add(k + "=" + v);
        }

        static string Q(string v) { return "\"" + (v ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"") + "\""; }

        static string Index(ImportResult r)
        {
            string key = r.Loader == "fabric" ? "fabric-loader" : r.Loader == "quilt" ? "quilt-loader" : r.Loader;
            return "{\"formatVersion\":1,\"game\":\"minecraft\",\"versionId\":" + Q(r.Version) + ",\"name\":" + Q(r.Name) + ",\"files\":[],"
                + "\"dependencies\":{\"minecraft\":" + Q(r.Mc) + "," + Q(key) + ":" + Q(r.LoaderVer) + "},"
                + "\"syhost\":{\"mods\":" + r.Mods.ToString(CultureInfo.InvariantCulture) + ",\"clientOnly\":" + r.ClientOnly.ToString(CultureInfo.InvariantCulture) + ",\"source\":" + Q(r.Source) + "}}";
        }

        // Sunucu paketinin dosyalarından: libraries/net/neoforged/neoforge/21.1.233/..., libraries/net/minecraftforge/forge/1.20.1-47.2.0/...,
        // libraries/net/fabricmc/fabric-loader/0.16.10/..., libraries/net/minecraft/server/1.20.1/...
        static void GuessFromFiles(Src s, string game, ImportResult r)
        {
            foreach (string n in s.Names)
            {
                if (!n.StartsWith(game + "libraries/", StringComparison.Ordinal)) continue;
                string rel = n.Substring(game.Length + "libraries/".Length);
                Match m;
                if (r.Loader == null || r.LoaderVer == null)
                {
                    m = Regex.Match(rel, "^net/neoforged/neoforge/([^/]+)/");
                    if (m.Success) { r.Loader = "neoforge"; r.LoaderVer = m.Groups[1].Value; }
                    m = Regex.Match(rel, "^net/minecraftforge/forge/([0-9][^/-]*)-([^/]+)/");
                    if (m.Success) { r.Loader = "forge"; r.LoaderVer = m.Groups[2].Value; if (r.Mc == null) r.Mc = m.Groups[1].Value; }
                    m = Regex.Match(rel, "^net/fabricmc/fabric-loader/([^/]+)/");
                    if (m.Success) { r.Loader = "fabric"; r.LoaderVer = m.Groups[1].Value; }
                }
                if (r.Mc == null)
                {
                    m = Regex.Match(rel, "^net/minecraft/server/([^/]+)/");
                    if (m.Success) r.Mc = m.Groups[1].Value;
                }
            }
        }
    }
}
