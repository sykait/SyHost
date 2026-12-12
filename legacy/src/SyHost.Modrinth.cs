// =====================================================================
//  SyHost - Modrinth erişimi (paket arama, sürüm bulma, güvenli indirme) ve sunucu optimizasyonu
//  İki sürümde ortak (C# 5: $"" , ?. , => , out var YOK; Windows PowerShell'in csc'si derleyebilsin).
//    Modrinth     paket arama, bir projenin loader + Minecraft sürümüne uygun son sürümü, karması doğrulanan indirme
//    ModOptimizer sunucuya RAM / hız modları önerir, onayla kurar, geri alır (arka planda; mesajlar OptJob.Q'dan okunur)
//  Sorunlar PackError (Türkçe anahtar) ile gelir; ekranda çevrilir.
// =====================================================================
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace SyHost
{
    /// <summary>Arama sonucundaki bir paket.</summary>
    public sealed class ModrinthHit
    {
        public string Slug, Title, Description;
        public long Downloads;
    }

    /// <summary>Bir projenin indirilecek sürümü.</summary>
    public sealed class ModrinthFile
    {
        public string Version, FileName, Url, Sha1;
        public long Size;
    }

    public static class Modrinth
    {
        const string Api = "https://api.modrinth.com/v2/";

        static HttpWebRequest Request(string url)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = "sykait/SyHost/" + PackTools.AppVersion + " (github.com/sykait/SyHost)";
            req.Timeout = 30000;
            req.ReadWriteTimeout = 60000;
            req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            return req;
        }

        /// <summary>Metni indir; 404 ise null. Diğer hatalarda PackError.</summary>
        public static string GetText(string path)
        {
            try
            {
                using (HttpWebResponse resp = (HttpWebResponse)Request(Api + path).GetResponse())
                using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8)) return sr.ReadToEnd();
            }
            catch (WebException e)
            {
                HttpWebResponse hr = e.Response as HttpWebResponse;
                if (hr != null && hr.StatusCode == HttpStatusCode.NotFound) return null;
                throw new PackError("Modrinth'e ulaşılamadı: {0}", e.Message);
            }
        }

        /// <summary>Modrinth'te modpack ara (en çok indirilen 8).</summary>
        public static List<ModrinthHit> SearchPacks(string query)
        {
            List<ModrinthHit> list = new List<ModrinthHit>();
            string q = "search?query=" + Uri.EscapeDataString(query ?? "") + "&limit=8&index=downloads&facets=" + Uri.EscapeDataString("[[\"project_type:modpack\"]]");
            string text = GetText(q);
            Dictionary<string, object> root = text == null ? null : MiniJson.Parse(text) as Dictionary<string, object>;
            List<object> hits = root == null ? null : MiniJson.Get(root, "hits") as List<object>;
            if (hits == null) return list;
            foreach (object o in hits)
            {
                Dictionary<string, object> h = o as Dictionary<string, object>;
                if (h == null) continue;
                ModrinthHit m = new ModrinthHit();
                m.Slug = MiniJson.Str(MiniJson.Get(h, "slug")) ?? "";
                m.Title = MiniJson.Str(MiniJson.Get(h, "title")) ?? m.Slug;
                m.Description = MiniJson.Str(MiniJson.Get(h, "description")) ?? "";
                object dl = MiniJson.Get(h, "downloads");
                if (dl is double) m.Downloads = (long)(double)dl;
                if (m.Slug.Length > 0) list.Add(m);
            }
            return list;
        }

        /// <summary>Projenin son sürümü: loader (boşsa fark etmez) ve Minecraft sürümüne uygun, yayın (release) tercih edilir. Yoksa null.</summary>
        public static ModrinthFile Latest(string slug, string loader, string mc)
        {
            string q = "project/" + Uri.EscapeDataString(slug) + "/version";
            string sep = "?";
            if (!string.IsNullOrEmpty(loader)) { q += sep + "loaders=" + Uri.EscapeDataString("[\"" + loader + "\"]"); sep = "&"; }
            if (!string.IsNullOrEmpty(mc)) q += sep + "game_versions=" + Uri.EscapeDataString("[\"" + mc + "\"]");
            string text = GetText(q);
            List<object> list = text == null ? null : MiniJson.Parse(text) as List<object>;
            if (list == null) return null;
            Dictionary<string, object> best = null; string bestDate = ""; bool bestRelease = false;
            foreach (object o in list)
            {
                Dictionary<string, object> v = o as Dictionary<string, object>;
                if (v == null) continue;
                string d = MiniJson.Str(MiniJson.Get(v, "date_published")) ?? "";
                bool rel = (MiniJson.Str(MiniJson.Get(v, "version_type")) ?? "release") == "release";
                bool better = best == null || (rel && !bestRelease) || (rel == bestRelease && string.CompareOrdinal(d, bestDate) > 0);
                if (better) { best = v; bestDate = d; bestRelease = rel; }
            }
            if (best == null) return null;
            List<object> files = MiniJson.Get(best, "files") as List<object>;
            Dictionary<string, object> file = null;
            if (files != null)
                foreach (object o in files)
                {
                    Dictionary<string, object> f = o as Dictionary<string, object>;
                    if (f == null) continue;
                    if (file == null || (MiniJson.Get(f, "primary") is bool && (bool)MiniJson.Get(f, "primary"))) file = f;
                }
            if (file == null) return null;
            ModrinthFile r = new ModrinthFile();
            r.Version = MiniJson.Str(MiniJson.Get(best, "version_number")) ?? "";
            r.FileName = MiniJson.Str(MiniJson.Get(file, "filename")) ?? "";
            r.Url = MiniJson.Str(MiniJson.Get(file, "url")) ?? "";
            r.Sha1 = (MiniJson.Str(MiniJson.Get(MiniJson.Get(file, "hashes") as Dictionary<string, object>, "sha1")) ?? "").ToLowerInvariant();
            object size = MiniJson.Get(file, "size");
            if (size is double) r.Size = (long)(double)size;
            return r.Url.Length == 0 ? null : r;
        }

        /// <summary>Dosyayı indir: önce .part, karma tutarsa yerine taşı. Karma tutmazsa PackError.</summary>
        public static void Download(ModrinthFile f, string dest)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(dest));
            string part = dest + ".part";
            try
            {
                using (HttpWebResponse resp = (HttpWebResponse)Request(f.Url).GetResponse())
                using (Stream s = resp.GetResponseStream())
                using (FileStream fs = new FileStream(part, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    byte[] buf = new byte[81920]; int n;
                    while ((n = s.Read(buf, 0, buf.Length)) > 0) fs.Write(buf, 0, n);
                }
            }
            catch (WebException e)
            {
                try { File.Delete(part); } catch { }
                throw new PackError("Modrinth'e ulaşılamadı: {0}", e.Message);
            }
            if (f.Sha1.Length > 0 && !string.Equals(PackTools.Sha1File(part), f.Sha1, StringComparison.OrdinalIgnoreCase))
            {
                try { File.Delete(part); } catch { }
                throw new PackError("İndirilen dosya bozuk (karma tutmadı): {0}", f.FileName);
            }
            if (File.Exists(dest)) File.Delete(dest);
            File.Move(part, dest);
        }
    }

    /// <summary>Arka planda çalışan optimizasyon işinin mesajları: {tür, Türkçe anahtar, argümanlar...}. Tür: panel, ok, warn, error.</summary>
    public sealed class OptJob
    {
        public ConcurrentQueue<string[]> Q = new ConcurrentQueue<string[]>();
        public volatile bool Done;
        public void Say(string kind, string key, params string[] args)
        {
            string[] m = new string[2 + args.Length];
            m[0] = kind; m[1] = key;
            for (int i = 0; i < args.Length; i++) m[2 + i] = args[i];
            Q.Enqueue(m);
        }
    }

    public static class ModOptimizer
    {
        public const string Log = "optimize.txt";   // .syhost\optimize.txt: yapılanlar (geri almak için). "ad\tproje\tsürüm" = eklenen mod, "-\tad" = devre dışı bırakılan oyuncu modu
        public const string Disabled = "devre-disi";   // .syhost\devre-disi: sunucuda gerekmeyen oyuncu modları buraya TAŞINIR (silinmez)

        // RAM ve hız modları: ad parçası (zaten kuruluysa atlanır), Modrinth projesi, hangi yükleyicilerde, neye yarar (Türkçe anahtar)
        sealed class Cand { public string Slug, Title, Why, Has; public string[] Loaders; }
        static readonly Cand[] Cands =
        {
            C("ferrite-core", "FerriteCore", "RAM'i azaltır", "ferritecore", "neoforge", "forge", "fabric", "quilt"),
            C("modernfix", "ModernFix", "RAM'i azaltır, açılışı hızlandırır", "modernfix", "neoforge", "forge", "fabric"),
            C("lithium", "Lithium", "sunucu hızını artırır", "lithium", "fabric", "neoforge"),
        };

        static Cand C(string slug, string title, string why, string has, params string[] loaders)
        {
            Cand c = new Cand(); c.Slug = slug; c.Title = title; c.Why = why; c.Has = has; c.Loaders = loaders; return c;
        }

        static string StateDir(string serverDir) { return Path.Combine(serverDir, PackTools.StateDir); }

        static bool Present(string modsDir, string part)
        {
            if (!Directory.Exists(modsDir)) return false;
            foreach (string f in Directory.GetFiles(modsDir, "*.jar"))
                if (Path.GetFileName(f).ToLowerInvariant().IndexOf(part, StringComparison.Ordinal) >= 0) return true;
            return false;
        }

        /// <summary>mode: "liste" (neler kurulabilir), "kur" (kur), "geri" (kurulanları kaldır).</summary>
        public static OptJob Start(string mode, string serverDir, string loader, string mc)
        {
            OptJob job = new OptJob();
            Task.Factory.StartNew(delegate
            {
                try
                {
                    if (mode == "geri") Revert(job, serverDir);
                    else Run(job, mode == "kur", serverDir, loader, mc);
                }
                catch (PackError e) { job.Say("error", e.Key, e.Arg == null ? new string[0] : new string[] { e.Arg }); }
                catch (Exception e) { job.Say("error", "Beklenmeyen hata: {0}", e.Message); }
                finally { job.Done = true; }
            }, System.Threading.CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
            return job;
        }

        static void Run(OptJob job, bool install, string serverDir, string loader, string mc)
        {
            string mods = Path.Combine(serverDir, "mods");
            if (!Directory.Exists(mods)) throw new PackError("Sunucuda mods klasörü yok.", null);
            List<string> wantedLines = new List<string>();
            int found = 0;
            // Sunucuda hiç gerekmeyen oyuncu modları (aynı dedektör içe aktarmada da kullanılır): listele, kur'da devre dışı bırak
            List<string> clientJars = FindClientOnly(mods, serverDir);
            if (clientJars.Count > 0)
            {
                if (!install) job.Say("warn", "Sunucuda gerekmeyen oyuncu modları var ({0}): {1}", clientJars.Count.ToString(CultureInfo.InvariantCulture), string.Join(", ", clientJars.ToArray()));
                else { Backup(serverDir, mods); DisableAll(job, serverDir, mods, clientJars); found++; }
            }
            foreach (Cand c in Cands)
            {
                if (Array.IndexOf(c.Loaders, loader) < 0) continue;
                if (Present(mods, c.Has)) { job.Say("info", "{0} zaten kurulu.", c.Title); continue; }
                ModrinthFile f = Modrinth.Latest(c.Slug, loader, mc);
                if (f == null) { job.Say("info", "{0}: {1} için uygun sürüm yok.", c.Title, mc); continue; }
                found++;
                if (!install)
                {
                    job.Say("panel", "{0} {1}: {2}", c.Title, f.Version, c.Why);
                    continue;
                }
                if (wantedLines.Count == 0 && clientJars.Count == 0) Backup(serverDir, mods);
                job.Say("panel", "{0} {1} indiriliyor...", c.Title, f.Version);
                string dest = Path.Combine(mods, f.FileName);
                Modrinth.Download(f, dest);
                Directory.CreateDirectory(StateDir(serverDir));
                File.AppendAllText(Path.Combine(StateDir(serverDir), Log), f.FileName + "\t" + c.Slug + "\t" + f.Version + "\r\n", new UTF8Encoding(false));
                wantedLines.Add(f.FileName);
                job.Say("ok", "{0} kuruldu.", c.Title);
            }
            if (found == 0) job.Say("ok", "Eklenecek bir şey yok: önerilen modların hepsi zaten kurulu ya da bu sürüm için yok.");
            else if (install) job.Say("ok", "Bitti ({0} mod eklendi). Sunucuyu yeniden başlat. Sorun olursa: 'optimize geri'", wantedLines.Count.ToString(CultureInfo.InvariantCulture));
            else job.Say("panel", "Kurmak için sunucu kapalıyken: optimize kur  ·  geri almak için: optimize geri");
        }

        // Bir sonraki geri alma için dosya adlarını yedekle: yedekler\optimize-<tarih>.txt (mod klasörünün o anki listesi)
        static void Backup(string serverDir, string mods)
        {
            try
            {
                string dir = Path.Combine(serverDir, "yedekler");
                Directory.CreateDirectory(dir);
                List<string> names = new List<string>();
                foreach (string f in Directory.GetFiles(mods, "*.jar")) names.Add(Path.GetFileName(f));
                names.Sort(StringComparer.OrdinalIgnoreCase);
                File.WriteAllLines(Path.Combine(dir, "optimize-" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture) + ".txt"), names.ToArray(), new UTF8Encoding(false));
            }
            catch { }
        }

        /// <summary>mods klasöründe oyuncu tarafına ait olduğu anlaşılan jar'lar (daha önce devre dışı bırakılanlar hariç).</summary>
        public static List<string> FindClientOnly(string mods, string serverDir)
        {
            List<string> r = new List<string>();
            foreach (string f in Directory.GetFiles(mods, "*.jar"))
            {
                try { if (PackImport.IsClientOnlyJar(Path.GetFileName(f), File.ReadAllBytes(f))) r.Add(Path.GetFileName(f)); } catch { }
            }
            r.Sort(StringComparer.OrdinalIgnoreCase);
            return r;
        }

        static void DisableAll(OptJob job, string serverDir, string mods, List<string> names)
        {
            string off = Path.Combine(StateDir(serverDir), Disabled);
            Directory.CreateDirectory(off);
            int n = 0;
            foreach (string name in names)
            {
                string from = Path.Combine(mods, name), to = Path.Combine(off, name);
                try
                {
                    if (File.Exists(to)) File.Delete(to);
                    File.Move(from, to);
                    File.AppendAllText(Path.Combine(StateDir(serverDir), Log), "-\t" + name + "\r\n", new UTF8Encoding(false));
                    n++;
                }
                catch { }
            }
            job.Say("ok", "{0} oyuncu modu devre dışı bırakıldı (silinmedi: .syhost\\devre-disi).", n.ToString(CultureInfo.InvariantCulture));
        }

        static void Revert(OptJob job, string serverDir)
        {
            string log = Path.Combine(StateDir(serverDir), Log);
            if (!File.Exists(log)) { job.Say("warn", "Geri alınacak bir optimizasyon yok."); return; }
            int n = 0, back = 0;
            foreach (string line in File.ReadAllLines(log))
            {
                string[] parts = line.Split('\t');
                bool moved = parts[0].Trim() == "-";
                string name = (moved ? (parts.Length > 1 ? parts[1] : "") : parts[0]).Trim();
                if (name.Length == 0 || name.IndexOf("..", StringComparison.Ordinal) >= 0 || name.IndexOfAny(new char[] { '\\', '/' }) >= 0) continue;
                try
                {
                    if (moved)
                    {
                        string off = Path.Combine(StateDir(serverDir), Disabled, name), to = Path.Combine(serverDir, "mods", name);
                        if (File.Exists(off) && !File.Exists(to)) { File.Move(off, to); back++; }
                    }
                    else
                    {
                        string p = Path.Combine(serverDir, "mods", name);
                        if (File.Exists(p)) { File.Delete(p); n++; }
                    }
                }
                catch { }
            }
            try { File.Delete(log); } catch { }
            job.Say("ok", "{0} mod kaldırıldı, {1} oyuncu modu geri konuldu. Sunucuyu yeniden başlat.", n.ToString(CultureInfo.InvariantCulture), back.ToString(CultureInfo.InvariantCulture));
        }
    }
}
