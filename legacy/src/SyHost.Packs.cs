// =====================================================================
//  SyHost - mod paketi araçları: kendi dünyanı ekleme, shader / resource pack
//  kopyalama, paket bilgisi (.syhost\paket.txt), Modrinth'te yeni sürüm arama,
//  güncellemeden önce yedek ve yeni sürümü sunucuya yerleştirme.
//  İki sürüm de bu dosyayı kullanır (bkz. SyHost.Commands.cs): C# 5 ile yazılır.
//  Hata metinleri Türkçe anahtardır (PackError.Key + Arg); ekranda çevrilir.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace SyHost
{
    /// <summary>Ekranda çevrilerek gösterilen hata: Key Türkçe anahtar, Arg {0} yerine geçer.</summary>
    public sealed class PackError : Exception
    {
        public string Key;
        public string Arg;
        public PackError(string key, string arg) : base(arg == null ? key : string.Format(key, arg)) { Key = key; Arg = arg; }
    }

    /// <summary>Arka plandaki işin durumu; ekran her karede okur.</summary>
    public sealed class PackJob
    {
        public volatile bool Done;
        public volatile int Stage;        // sürmekte olan adım (0'dan)
        public volatile int Pct;          // indirme yüzdesi
        public string Detail = "";
        public string ErrorKey;           // hata: Türkçe anahtar
        public string ErrorArg;
        public object Result;
        public string Error { get { return ErrorKey == null ? null : (ErrorArg == null ? ErrorKey : string.Format(ErrorKey, ErrorArg)); } }
    }

    /// <summary>Kurulu paketin bilgisi (.syhost\paket.txt).</summary>
    public sealed class PackState
    {
        public string Name = "", Version = "", Mc = "", Loader = "", LoaderVer = "", Sha1 = "";
        public Dictionary<string, string> Files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>Modrinth'te arama sonucu. State: yeni, guncel, yok (Modrinth'te değil), bilgiyok (paket bilgisi yok), hata.</summary>
    public sealed class PackCheck
    {
        public string State = "hata";
        public string Current = "", Latest = "", Url = "", Sha1 = "", FileName = "";
        public long Size;
    }

    /// <summary>Güncellemenin özeti.</summary>
    public sealed class PackMergeReport
    {
        public int Kept;                  // kullanıcının değiştirdiği, korunan ayar dosyaları (yenisi .yeni)
        public int Updated;               // güncellenen dosyalar
        public int ModsRemoved;           // kaldırılan eski mod dosyaları
        public string BackupZip = "";
    }

    /// <summary>Kurulum bittikten sonraki adımların bilgileri.</summary>
    public sealed class PackPostArgs
    {
        public string Mode = "kur";       // kur ya da guncelle
        public string ServerDir;          // sunucu klasörü
        public string StagingDir;         // guncelle: yeni sürümün kurulduğu geçici klasör
        public string Mrpack;             // kurulan .mrpack
        public string Name, Version, Mc, Loader, LoaderVer;
        public string WorldSrc;           // kur: kendi dünyan (klasördeki level.dat ya da .zip)
        public string[] Shaders = new string[0];
        public string[] Resources = new string[0];
        public string DeleteAfter;        // indirilen geçici .mrpack (bitince silinir)
    }

    public static class PackTools
    {
        public const string StateDir = ".syhost";
        const string Api = "https://api.modrinth.com/v2/";
        static readonly Regex SkipFilesRx = new Regex("^(resourcepacks|shaderpacks)/", RegexOptions.IgnoreCase);
        static readonly Regex SkipOverridesRx = new Regex("^(resourcepacks|shaderpacks|saves)/", RegexOptions.IgnoreCase);
        // Güncellemede yedeğe girmeyen ve yeni sürümden kopyalanmayan klasörler / dosyalar
        static readonly string[] BackupSkip = { "yedekler", StateDir, "libraries", "logs", "crash-reports", "versions", ".fabric", "cache" };
        static readonly string[] KeepUserTop = { "world", "server.properties", "eula.txt", "server-icon.png", "ops.json", "whitelist.json",
            "banned-players.json", "banned-ips.json", "usercache.json", "user_jvm_args.txt", "kurulum.log", "yedekler", StateDir, "logs",
            "crash-reports", "desktop.ini", "mods", "shaderpacks", "resourcepacks" };
        static readonly string[] ReplaceTop = { "libraries", "versions", ".fabric" };

        /// <summary>Uygulamanın sürümü: Modrinth isteklerinin User-Agent'ında (Modrinth bunu istiyor).</summary>
        public static string AppVersion = "1.1.2";

        // ---------- Adım adları (iki sürüm de aynı listeyi çevirerek gösterir) ----------
        public static string[] PostStepKeys(string mode, bool world, bool extras)
        {
            var l = new List<string>();
            if (mode == "guncelle")
            {
                l.Add("Eski dosyalar yedekleniyor");
                l.Add("Yeni sürüm yerleştiriliyor");
            }
            else
            {
                if (world) l.Add("Kendi dünyan kopyalanıyor");
                if (extras) l.Add("Shader ve resource pack'ler kopyalanıyor");
            }
            l.Add("Paket bilgisi kaydediliyor");
            return l.ToArray();
        }

        // ---------- Karma ----------
        public static string Sha1File(string path)
        {
            using (var sha = SHA1.Create())
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                return Hex(sha.ComputeHash(fs));
        }

        static string Sha1Stream(Stream s)
        {
            using (var sha = SHA1.Create()) return Hex(sha.ComputeHash(s));
        }

        static string Hex(byte[] b)
        {
            var sb = new StringBuilder(b.Length * 2);
            foreach (byte x in b) sb.Append(x.ToString("x2", CultureInfo.InvariantCulture));
            return sb.ToString();
        }

        // ---------- Paketin sunucuya inen dosyaları: yol -> sha1 ----------
        public static Dictionary<string, string> ReadPackFiles(string mrpack)
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            using (ZipArchive zip = ZipFile.OpenRead(mrpack))
            {
                ZipArchiveEntry ie = zip.GetEntry("modrinth.index.json");
                if (ie == null) throw new PackError("Bu dosya bir Modrinth paketi (.mrpack) değil.", null);
                string text;
                using (var sr = new StreamReader(ie.Open())) text = sr.ReadToEnd();
                var idx = MiniJson.Parse(text) as Dictionary<string, object>;
                var files = MiniJson.Get(idx, "files") as List<object>;
                if (files != null)
                {
                    foreach (object fo in files)
                    {
                        var f = fo as Dictionary<string, object>;
                        if (f == null) continue;
                        string p = MiniJson.Str(MiniJson.Get(f, "path"));
                        string env = MiniJson.Str(MiniJson.Get(MiniJson.Get(f, "env") as Dictionary<string, object>, "server"));
                        if (string.IsNullOrEmpty(p) || string.Equals(env, "unsupported", StringComparison.OrdinalIgnoreCase)) continue;
                        p = p.Replace('\\', '/');
                        if (SkipFilesRx.IsMatch(p) || !SafeRel(p)) continue;
                        string sha = MiniJson.Str(MiniJson.Get(MiniJson.Get(f, "hashes") as Dictionary<string, object>, "sha1")) ?? "";
                        map[p] = sha.ToLowerInvariant();
                    }
                }
                foreach (string pre in new[] { "overrides/", "server-overrides/" })
                {
                    foreach (ZipArchiveEntry en in zip.Entries)
                    {
                        string fn = en.FullName.Replace('\\', '/');
                        if (!fn.StartsWith(pre, StringComparison.Ordinal) || en.Name.Length == 0) continue;
                        string rel = fn.Substring(pre.Length);
                        if (SkipOverridesRx.IsMatch(rel) || !SafeRel(rel)) continue;
                        using (Stream s = en.Open()) map[rel] = Sha1Stream(s);
                    }
                }
            }
            return map;
        }

        static bool SafeRel(string rel)
        {
            if (string.IsNullOrEmpty(rel) || rel.StartsWith("/") || rel.Contains(":")) return false;
            foreach (string part in rel.Split('/')) if (part == ".." ) return false;
            return true;
        }

        static string Combine(string dir, string rel) { return Path.Combine(dir, rel.Replace('/', Path.DirectorySeparatorChar)); }

        // ---------- Paket bilgisi ----------
        public static string StateFile(string serverDir) { return Path.Combine(serverDir, StateDir, "paket.txt"); }

        public static PackState ReadState(string serverDir)
        {
            try
            {
                string f = StateFile(serverDir);
                if (!File.Exists(f)) return null;
                var st = new PackState();
                foreach (string line in File.ReadAllLines(f, Encoding.UTF8))
                {
                    string[] p = line.Split('\t');
                    if (p.Length < 2) continue;
                    switch (p[0])
                    {
                        case "ad": st.Name = p[1]; break;
                        case "surum": st.Version = p[1]; break;
                        case "mc": st.Mc = p[1]; break;
                        case "loader": st.Loader = p[1]; break;
                        case "loaderSurum": st.LoaderVer = p[1]; break;
                        case "sha1": st.Sha1 = p[1]; break;
                        case "dosya": if (p.Length >= 3) st.Files[p[2]] = p[1]; break;
                    }
                }
                return st;
            }
            catch { return null; }
        }

        public static void WriteState(string serverDir, PackState st)
        {
            string dir = Path.Combine(serverDir, StateDir);
            DirectoryInfo di = Directory.CreateDirectory(dir);
            try { di.Attributes |= FileAttributes.Hidden; } catch { }
            var sb = new StringBuilder();
            sb.Append("SyHost paket 1\r\n");
            sb.Append("ad\t").Append(Clean(st.Name)).Append("\r\n");
            sb.Append("surum\t").Append(Clean(st.Version)).Append("\r\n");
            sb.Append("mc\t").Append(Clean(st.Mc)).Append("\r\n");
            sb.Append("loader\t").Append(Clean(st.Loader)).Append("\r\n");
            sb.Append("loaderSurum\t").Append(Clean(st.LoaderVer)).Append("\r\n");
            sb.Append("sha1\t").Append(Clean(st.Sha1)).Append("\r\n");
            var keys = new List<string>(st.Files.Keys);
            keys.Sort(StringComparer.Ordinal);
            foreach (string k in keys) sb.Append("dosya\t").Append(st.Files[k]).Append('\t').Append(Clean(k)).Append("\r\n");
            string tmp = StateFile(serverDir) + ".tmp";
            File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(false));
            if (File.Exists(StateFile(serverDir))) File.Delete(StateFile(serverDir));
            File.Move(tmp, StateFile(serverDir));
        }

        static string Clean(string s) { return (s ?? "").Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' '); }

        static PackState NewState(PackPostArgs a, Dictionary<string, string> files)
        {
            var st = new PackState();
            st.Name = a.Name ?? ""; st.Version = a.Version ?? ""; st.Mc = a.Mc ?? ""; st.Loader = a.Loader ?? ""; st.LoaderVer = a.LoaderVer ?? "";
            st.Sha1 = Sha1File(a.Mrpack);
            st.Files = files;
            return st;
        }

        // ---------- Kendi dünyan ----------
        /// <summary>Seçilen dosya bir dünya mı: level.dat ya da içinde level.dat olan .zip.</summary>
        public static bool IsWorld(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) return false;
                if (string.Equals(Path.GetFileName(path), "level.dat", StringComparison.OrdinalIgnoreCase)) return true;
                using (ZipArchive zip = ZipFile.OpenRead(path)) return ZipWorldRoot(zip) != null;
            }
            catch { return false; }
        }

        /// <summary>Ekranda görünen dünya adı: klasörün ya da .zip dosyasının adı.</summary>
        public static string WorldLabel(string path)
        {
            if (string.IsNullOrEmpty(path)) return "";
            if (string.Equals(Path.GetFileName(path), "level.dat", StringComparison.OrdinalIgnoreCase)) return Path.GetFileName(Path.GetDirectoryName(path));
            return Path.GetFileNameWithoutExtension(path);
        }

        static string ZipWorldRoot(ZipArchive zip)
        {
            string best = null;
            foreach (ZipArchiveEntry en in zip.Entries)
            {
                string fn = en.FullName.Replace('\\', '/');
                if (!string.Equals(en.Name, "level.dat", StringComparison.OrdinalIgnoreCase)) continue;
                string root = fn.Substring(0, fn.Length - en.Name.Length);
                if (best == null || root.Length < best.Length) best = root;
            }
            return best;
        }

        public static void ImportWorld(string src, string worldDir)
        {
            if (!IsWorld(src)) throw new PackError("Seçilen dosya bir Minecraft dünyası değil (level.dat ya da içinde level.dat olan .zip).", null);
            string full = Path.GetFullPath(worldDir).TrimEnd('\\') + "\\";
            Directory.CreateDirectory(worldDir);
            if (string.Equals(Path.GetFileName(src), "level.dat", StringComparison.OrdinalIgnoreCase))
            {
                string from = Path.GetDirectoryName(Path.GetFullPath(src));
                if (full.StartsWith(from.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase)) throw new PackError("Seçilen dosya bir Minecraft dünyası değil (level.dat ya da içinde level.dat olan .zip).", null);
                CopyDir(from, worldDir);
                return;
            }
            using (ZipArchive zip = ZipFile.OpenRead(src))
            {
                string root = ZipWorldRoot(zip);
                foreach (ZipArchiveEntry en in zip.Entries)
                {
                    string fn = en.FullName.Replace('\\', '/');
                    if (!fn.StartsWith(root, StringComparison.Ordinal) || en.Name.Length == 0) continue;
                    string rel = fn.Substring(root.Length);
                    if (!SafeRel(rel) || string.Equals(en.Name, "session.lock", StringComparison.OrdinalIgnoreCase)) continue;
                    string dst = Path.GetFullPath(Combine(worldDir, rel));
                    if (!dst.StartsWith(full, StringComparison.OrdinalIgnoreCase)) continue;
                    Directory.CreateDirectory(Path.GetDirectoryName(dst));
                    en.ExtractToFile(dst, true);
                }
            }
        }

        static void CopyDir(string from, string to)
        {
            Directory.CreateDirectory(to);
            foreach (string f in Directory.GetFiles(from))
            {
                if (string.Equals(Path.GetFileName(f), "session.lock", StringComparison.OrdinalIgnoreCase)) continue;
                using (var inp = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var outp = new FileStream(Path.Combine(to, Path.GetFileName(f)), FileMode.Create)) inp.CopyTo(outp);
            }
            foreach (string d in Directory.GetDirectories(from)) CopyDir(d, Path.Combine(to, Path.GetFileName(d)));
        }

        static void CopyExtras(string[] files, string dir)
        {
            if (files == null || files.Length == 0) return;
            Directory.CreateDirectory(dir);
            foreach (string f in files) if (File.Exists(f)) File.Copy(f, Path.Combine(dir, Path.GetFileName(f)), true);
        }

        // ---------- Kurulumdan sonraki adımlar (arka planda) ----------
        public static PackJob StartPost(PackPostArgs a)
        {
            var job = new PackJob();
            Task.Factory.StartNew(delegate { RunPost(job, a); }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
            return job;
        }

        static void RunPost(PackJob job, PackPostArgs a)
        {
            try
            {
                Dictionary<string, string> files = ReadPackFiles(a.Mrpack);
                if (a.Mode == "guncelle")
                {
                    PackState old = ReadState(a.ServerDir);
                    job.Stage = 0;
                    string zip = BackupZipPath(a.ServerDir);
                    Backup(a.ServerDir, zip, job);
                    job.Stage = 1;
                    PackMergeReport rep = Merge(a.ServerDir, a.StagingDir, old, files);
                    rep.BackupZip = zip;
                    job.Result = rep;
                    job.Stage = 2;
                    WriteState(a.ServerDir, NewState(a, files));
                    TryDeleteDir(a.StagingDir);
                }
                else
                {
                    int st = 0;
                    if (!string.IsNullOrEmpty(a.WorldSrc)) { job.Stage = st++; ImportWorld(a.WorldSrc, Path.Combine(a.ServerDir, "world")); }
                    if (a.Shaders.Length + a.Resources.Length > 0)
                    {
                        job.Stage = st++;
                        CopyExtras(a.Shaders, Path.Combine(a.ServerDir, "shaderpacks"));
                        CopyExtras(a.Resources, Path.Combine(a.ServerDir, "resourcepacks"));
                    }
                    job.Stage = st;
                    WriteState(a.ServerDir, NewState(a, files));
                }
                if (!string.IsNullOrEmpty(a.DeleteAfter)) { try { File.Delete(a.DeleteAfter); } catch { } }
            }
            catch (PackError e) { job.ErrorArg = e.Arg; job.ErrorKey = e.Key; }
            catch (Exception e) { job.ErrorArg = null; job.ErrorKey = string.IsNullOrEmpty(e.Message) ? e.GetType().Name : e.Message; }
            finally { job.Done = true; }
        }

        public static void TryDeleteDir(string dir)
        {
            for (int i = 0; i < 3; i++)
            {
                try { if (Directory.Exists(dir)) Directory.Delete(dir, true); return; }
                catch { Thread.Sleep(300); }
            }
        }

        // ---------- Yedek ----------
        public static string BackupZipPath(string serverDir)
        {
            return Path.Combine(serverDir, "yedekler", "guncelleme-" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture) + ".zip");
        }

        static bool InList(string[] list, string name)
        {
            foreach (string s in list) if (string.Equals(s, name, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        static void Backup(string serverDir, string dst, PackJob job)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(dst));
            string tmp = dst + ".tmp";
            string root = Path.GetFullPath(serverDir).TrimEnd('\\');
            using (var fs = new FileStream(tmp, FileMode.Create))
            using (var zip = new ZipArchive(fs, ZipArchiveMode.Create))
            {
                foreach (string top in Directory.GetFileSystemEntries(root))
                {
                    string name = Path.GetFileName(top);
                    if (InList(BackupSkip, name)) continue;
                    if (File.Exists(top)) { if (!name.EndsWith(".jar", StringComparison.OrdinalIgnoreCase)) AddToZip(zip, top, name); continue; }
                    foreach (string f in Directory.EnumerateFiles(top, "*", SearchOption.AllDirectories))
                    {
                        if (f.EndsWith("session.lock", StringComparison.OrdinalIgnoreCase)) continue;
                        job.Detail = name;
                        AddToZip(zip, f, f.Substring(root.Length + 1).Replace('\\', '/'));
                    }
                }
            }
            if (File.Exists(dst)) File.Delete(dst);
            File.Move(tmp, dst);
        }

        static void AddToZip(ZipArchive zip, string file, string rel)
        {
            try
            {
                using (var inp = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    ZipArchiveEntry e = zip.CreateEntry(rel, CompressionLevel.Fastest);
                    using (Stream o = e.Open()) inp.CopyTo(o);
                }
            }
            catch { }
        }

        // ---------- Yeni sürümü yerleştir ----------
        /// <summary>
        /// Modlar: paketin eski modları kaldırılır, yenileri konur; kullanıcının eklediği modlar kalır (paket bilgisi
        /// yoksa eski modların hepsi kaldırılır, yedekte durur). Ayar dosyaları: kullanıcı değiştirmediyse yenisi konur;
        /// değiştirdiyse onunki kalır, paketinki yanına .yeni olarak konur. Mod yükleyici (libraries vb.) yenisiyle
        /// değişir. Dünya, server.properties, OP ve beyaz liste olduğu gibi kalır.
        /// </summary>
        public static PackMergeReport Merge(string serverDir, string staging, PackState old, Dictionary<string, string> files)
        {
            var rep = new PackMergeReport();
            string mods = Path.Combine(serverDir, "mods");
            Directory.CreateDirectory(mods);
            // 1) Eski modlar
            foreach (string f in Directory.GetFiles(mods))
            {
                string rel = "mods/" + Path.GetFileName(f);
                bool packMod = old == null ? f.EndsWith(".jar", StringComparison.OrdinalIgnoreCase) : old.Files.ContainsKey(rel);
                if (packMod && !files.ContainsKey(rel)) { File.Delete(f); rep.ModsRemoved++; }
            }
            // 2) Paketin dosyaları
            foreach (KeyValuePair<string, string> kv in files)
            {
                string rel = kv.Key;
                string src = Combine(staging, rel);
                if (!File.Exists(src)) continue;   // indirilemeyen mod: sunucudaki kalır
                string dst = Combine(serverDir, rel);
                Directory.CreateDirectory(Path.GetDirectoryName(dst));
                bool isMod = rel.StartsWith("mods/", StringComparison.OrdinalIgnoreCase);
                if (!File.Exists(dst)) { File.Copy(src, dst, true); rep.Updated++; continue; }
                string cur = Sha1File(dst);
                if (string.Equals(cur, kv.Value, StringComparison.OrdinalIgnoreCase)) continue;
                string was;
                bool untouched = isMod || (old != null && old.Files.TryGetValue(rel, out was) && string.Equals(cur, was, StringComparison.OrdinalIgnoreCase));
                if (untouched) { File.Copy(src, dst, true); rep.Updated++; }
                else { File.Copy(src, dst + ".yeni", true); rep.Kept++; }
            }
            // 3) Eski paketin artık olmayan dosyaları: kullanıcı değiştirmediyse kaldır
            if (old != null)
            {
                foreach (KeyValuePair<string, string> kv in old.Files)
                {
                    if (files.ContainsKey(kv.Key) || kv.Key.StartsWith("mods/", StringComparison.OrdinalIgnoreCase)) continue;
                    string dst = Combine(serverDir, kv.Key);
                    if (File.Exists(dst) && string.Equals(Sha1File(dst), kv.Value, StringComparison.OrdinalIgnoreCase)) { try { File.Delete(dst); } catch { } }
                }
            }
            // 4) Mod yükleyici: paketin yönetmediği üst düzey dosya ve klasörler
            var packTop = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string rel in files.Keys) packTop.Add(rel.Split('/')[0]);
            foreach (string top in Directory.GetFileSystemEntries(staging))
            {
                string name = Path.GetFileName(top);
                if (InList(KeepUserTop, name) || packTop.Contains(name)) continue;
                string dst = Path.Combine(serverDir, name);
                if (Directory.Exists(top))
                {
                    if (InList(ReplaceTop, name)) TryDeleteDir(dst);
                    CopyDir(top, dst);
                }
                else File.Copy(top, dst, true);
            }
            return rep;
        }

        // ---------- Modrinth ----------
        public static PackJob StartCheck(string serverDir)
        {
            var job = new PackJob();
            Task.Factory.StartNew(delegate
            {
                try { job.Result = Check(ReadState(serverDir)); }
                catch (PackError e) { job.ErrorArg = e.Arg; job.ErrorKey = e.Key; }
                catch (Exception e) { job.ErrorKey = string.IsNullOrEmpty(e.Message) ? e.GetType().Name : e.Message; }
                finally { job.Done = true; }
            }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
            return job;
        }

        public static PackCheck Check(PackState st)
        {
            var r = new PackCheck();
            if (st == null || string.IsNullOrEmpty(st.Sha1)) { r.State = "bilgiyok"; return r; }
            r.Current = st.Version;
            string vtext = GetText(Api + "version_file/" + st.Sha1 + "?algorithm=sha1");
            if (vtext == null) { r.State = "yok"; return r; }
            var cur = MiniJson.Parse(vtext) as Dictionary<string, object>;
            string pid = MiniJson.Str(MiniJson.Get(cur, "project_id"));
            string curId = MiniJson.Str(MiniJson.Get(cur, "id"));
            string cv = MiniJson.Str(MiniJson.Get(cur, "version_number"));
            if (!string.IsNullOrEmpty(cv)) r.Current = cv;
            string q = "project/" + pid + "/version?loaders=" + Uri.EscapeDataString("[\"" + st.Loader + "\"]") + "&game_versions=" + Uri.EscapeDataString("[\"" + st.Mc + "\"]");
            string ltext = GetText(Api + q);
            var list = ltext == null ? null : MiniJson.Parse(ltext) as List<object>;
            Dictionary<string, object> best = null;
            string bestDate = "";
            if (list != null)
            {
                foreach (object o in list)
                {
                    var v = o as Dictionary<string, object>;
                    if (v == null) continue;
                    string d = MiniJson.Str(MiniJson.Get(v, "date_published")) ?? "";
                    if (best == null || string.CompareOrdinal(d, bestDate) > 0) { best = v; bestDate = d; }
                }
            }
            if (best == null || MiniJson.Str(MiniJson.Get(best, "id")) == curId) { r.State = "guncel"; return r; }
            var vfiles = MiniJson.Get(best, "files") as List<object>;
            Dictionary<string, object> file = null;
            if (vfiles != null)
                foreach (object o in vfiles)
                {
                    var f = o as Dictionary<string, object>;
                    if (f == null) continue;
                    if (file == null || MiniJson.Get(f, "primary") is bool && (bool)MiniJson.Get(f, "primary")) file = f;
                }
            if (file == null) { r.State = "guncel"; return r; }
            r.State = "yeni";
            r.Latest = MiniJson.Str(MiniJson.Get(best, "version_number")) ?? "";
            r.Url = MiniJson.Str(MiniJson.Get(file, "url")) ?? "";
            r.FileName = MiniJson.Str(MiniJson.Get(file, "filename")) ?? "";
            r.Sha1 = (MiniJson.Str(MiniJson.Get(MiniJson.Get(file, "hashes") as Dictionary<string, object>, "sha1")) ?? "").ToLowerInvariant();
            object size = MiniJson.Get(file, "size");
            if (size is double) r.Size = (long)(double)size;
            return r;
        }

        static HttpWebRequest Request(string url)
        {
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = "sykait/SyHost/" + AppVersion + " (github.com/sykait/SyHost)";
            req.Timeout = 30000;
            req.ReadWriteTimeout = 60000;
            req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            return req;
        }

        /// <summary>Metni indir; 404 ise null. Diğer hatalarda PackError.</summary>
        static string GetText(string url)
        {
            try
            {
                using (var resp = (HttpWebResponse)Request(url).GetResponse())
                using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8)) return sr.ReadToEnd();
            }
            catch (WebException e)
            {
                var hr = e.Response as HttpWebResponse;
                if (hr != null && hr.StatusCode == HttpStatusCode.NotFound) return null;
                throw new PackError("Modrinth'e ulaşılamadı: {0}", e.Message);
            }
        }

        /// <summary>Yeni sürümün .mrpack dosyasını indir (karması tutmazsa hata).</summary>
        public static PackJob StartDownload(PackCheck c, string dest)
        {
            var job = new PackJob();
            Task.Factory.StartNew(delegate
            {
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(dest));
                    string tmp = dest + ".part";
                    using (var resp = (HttpWebResponse)Request(c.Url).GetResponse())
                    using (Stream s = resp.GetResponseStream())
                    using (var fs = new FileStream(tmp, FileMode.Create))
                    {
                        long total = resp.ContentLength > 0 ? resp.ContentLength : c.Size, got = 0;
                        var buf = new byte[81920];
                        int n;
                        while ((n = s.Read(buf, 0, buf.Length)) > 0)
                        {
                            fs.Write(buf, 0, n); got += n;
                            if (total > 0) job.Pct = (int)Math.Min(100, got * 100 / total);
                        }
                    }
                    if (!string.IsNullOrEmpty(c.Sha1) && !string.Equals(Sha1File(tmp), c.Sha1, StringComparison.OrdinalIgnoreCase))
                    {
                        File.Delete(tmp);
                        throw new PackError("İndirilen paket bozuk geldi, tekrar dene.", null);
                    }
                    if (File.Exists(dest)) File.Delete(dest);
                    File.Move(tmp, dest);
                    job.Pct = 100;
                    job.Result = dest;
                }
                catch (PackError e) { job.ErrorArg = e.Arg; job.ErrorKey = e.Key; }
                catch (WebException e) { job.ErrorKey = "Modrinth'e ulaşılamadı: {0}"; job.ErrorArg = e.Message; }
                catch (Exception e) { job.ErrorKey = string.IsNullOrEmpty(e.Message) ? e.GetType().Name : e.Message; }
                finally { job.Done = true; }
            }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
            return job;
        }
    }

    /// <summary>Küçük bir JSON okuyucu: nesne Dictionary, dizi List, sayı double, true/false bool, null.</summary>
    public static class MiniJson
    {
        public static object Parse(string s)
        {
            int i = 0;
            object v = Value(s, ref i);
            return v;
        }

        public static object Get(Dictionary<string, object> o, string k)
        {
            object v;
            if (o != null && o.TryGetValue(k, out v)) return v;
            return null;
        }

        public static string Str(object o) { return o as string; }

        static void Ws(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

        static object Value(string s, ref int i)
        {
            Ws(s, ref i);
            if (i >= s.Length) throw new FormatException("JSON");
            char c = s[i];
            if (c == '{')
            {
                var o = new Dictionary<string, object>(StringComparer.Ordinal);
                i++; Ws(s, ref i);
                if (i < s.Length && s[i] == '}') { i++; return o; }
                while (true)
                {
                    Ws(s, ref i);
                    string k = Text(s, ref i);
                    Ws(s, ref i);
                    if (i >= s.Length || s[i] != ':') throw new FormatException("JSON");
                    i++;
                    o[k] = Value(s, ref i);
                    Ws(s, ref i);
                    if (i < s.Length && s[i] == ',') { i++; continue; }
                    if (i < s.Length && s[i] == '}') { i++; return o; }
                    throw new FormatException("JSON");
                }
            }
            if (c == '[')
            {
                var a = new List<object>();
                i++; Ws(s, ref i);
                if (i < s.Length && s[i] == ']') { i++; return a; }
                while (true)
                {
                    a.Add(Value(s, ref i));
                    Ws(s, ref i);
                    if (i < s.Length && s[i] == ',') { i++; continue; }
                    if (i < s.Length && s[i] == ']') { i++; return a; }
                    throw new FormatException("JSON");
                }
            }
            if (c == '"') return Text(s, ref i);
            if (string.CompareOrdinal(s, i, "true", 0, 4) == 0) { i += 4; return true; }
            if (string.CompareOrdinal(s, i, "false", 0, 5) == 0) { i += 5; return false; }
            if (string.CompareOrdinal(s, i, "null", 0, 4) == 0) { i += 4; return null; }
            int st = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            if (st == i) throw new FormatException("JSON");
            return double.Parse(s.Substring(st, i - st), CultureInfo.InvariantCulture);
        }

        static string Text(string s, ref int i)
        {
            if (s[i] != '"') throw new FormatException("JSON");
            i++;
            var sb = new StringBuilder();
            while (i < s.Length)
            {
                char c = s[i++];
                if (c == '"') return sb.ToString();
                if (c != '\\') { sb.Append(c); continue; }
                char e = s[i++];
                switch (e)
                {
                    case 'n': sb.Append('\n'); break;
                    case 't': sb.Append('\t'); break;
                    case 'r': sb.Append('\r'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'u': sb.Append((char)Convert.ToInt32(s.Substring(i, 4), 16)); i += 4; break;
                    default: sb.Append(e); break;
                }
            }
            throw new FormatException("JSON");
        }
    }
}
