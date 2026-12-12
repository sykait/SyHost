// =====================================================================
//  SyHost - gizli öz denetim komutları (geliştirme ve otomatik testler için)
//    SyHost.exe --selftest shortcuts <klasör>
//    SyHost.exe --selftest folderlook <SyHost klasörü> <dil>
//    SyHost.exe --selftest migration <eski veri kopyası> <SyHost klasörü>
//    SyHost.exe --selftest paths <klasör>
//    SyHost.exe --selftest uninstall <SyHost klasörü> [<silinecek deneme klasörü>]   (Uninstall.SelfTest; deneme modunda)
//    SyHost.exe --selftest empty <deneme klasörü>   kaldırmadaki boşaltma, gerçekten (içinde syhost-selftest-bosalt.txt olmalı)
//    SyHost.exe --selftest trust <dosya>...   her dosya için "signed" ya da "unsigned" (Trust.IsSigned; hiçbirini çalıştırmaz)
//    SyHost.exe --selftest playitfile <dosya> <karma|-> ...   playit indirmesinin denetimi (App.PlayitFileOk)
//    SyHost.exe --selftest playiturl <adres>...                 hesap bağlama adresi (App.IsPlayitUrl)
//    SyHost.exe --selftest gc <java.exe> <pid> <Xmx bayt>   Java belleği: jcmd var mı, kullanılan %, GC.run sonrası % (JavaGc)
//    SyHost.exe --selftest plugin <repo|install|list|remove|official> <Data> [sahip/depo|kimlik]   eklentiler (SYHOST_GITHUB_API'deki sahte GitHub'a bakar)
//    SyHost.exe --selftest update <exe kopyası> <şimdiki sürüm> <0|1|p>   güncelleyici: SYHOST_UPDATE_API'deki sahte GitHub'a bakar, indirir, doğrular; 1 ise yer değiştirir, p yalnızca bekleyeni denetler
//  Kullanıcının gerçek kısayollarına ve verilerine dokunmaz: hepsi verilen klasörlerde çalışır.
// =====================================================================
namespace SyHost;

static class SelfTest
{
    public static int Run(string[] args)
    {
        string what = args.Length > 1 ? args[1] : "";
        try
        {
            switch (what)
            {
                case "shortcuts": return TestShortcuts(args[2]);
                case "folderlook": return TestFolderLook(args[2], args.Length > 3 ? args[3] : "tr");
                case "migration": return TestMigration(args[2], args[3]);
                case "paths": return TestPaths(args[2]);
                case "uninstall": return Uninstall.SelfTest(args[2], args.Length > 3 ? args[3] : null);
                case "empty": return TestEmpty(args[2]);
                case "trust":
                    foreach (string f in args.Skip(2)) Console.WriteLine((Trust.IsSigned(f) ? "signed  " : "unsigned") + "  " + f);
                    return 0;
                // playit indirmesinin denetimi (App.PlayitFileOk: SHA-256 + imza; "-" boş karma) ve hesap bağlama adresi
                // (App.IsPlayitUrl). Hiçbir dosya çalıştırılmaz; Test-Portable aynı girdileri Terminal sürümüne de verir.
                case "playitfile":
                    for (int i = 2; i + 1 < args.Length; i += 2)
                        Console.WriteLine("file|" + args[i] + "|" + args[i + 1] + "|" + (App.PlayitFileOk(args[i], args[i + 1] == "-" ? "" : args[i + 1]) ? "ok" : "fail"));
                    return 0;
                case "playiturl":
                    foreach (string u in args.Skip(2)) Console.WriteLine("url|" + u + "|" + (App.IsPlayitUrl(u) ? "ok" : "fail"));
                    return 0;
                case "plugin": return TestPlugin(args);
                case "gc": return TestGc(args[2], int.Parse(args[3]), long.Parse(args[4]));
                case "update": return TestUpdate(args[2], args[3], args.Length > 4 ? args[4] : "0");
                default: Console.WriteLine("bilinmeyen test: " + what); return 2;
            }
        }
        catch (Exception e) { Console.WriteLine("HATA: " + e); return 1; }
    }

    static int TestPlugin(string[] a)
    {
        string op = a[2], data = a.Length > 3 ? a[3] : "", arg = a.Length > 4 ? a[4] : "";
        try
        {
            switch (op)
            {
                case "official":
                    foreach (PluginDef d in Plugins.Official)
                        Console.WriteLine("sonuc|resmi|" + d.Id + "|" + d.Url.StartsWith("https://github.com/" + d.Repo + "/releases/download/") + "|" + (d.Sha256.Length == 64) + "|" + d.Official);
                    return 0;
                case "repo":
                {
                    PluginDef d = Plugins.FromRepo(arg);
                    Console.WriteLine("sonuc|depo|" + d.Id + "|" + d.File + "|" + d.Version + "|" + d.Sha256.Substring(0, 8));
                    return 0;
                }
                case "install":
                {
                    PluginDef d = Plugins.FromRepo(arg);
                    Plugins.Install(data, d, "0.0.1");
                    Console.WriteLine("sonuc|kuruldu|" + d.Id);
                    return 0;
                }
                case "remove": Plugins.Remove(data, arg); Console.WriteLine("sonuc|kaldirildi|" + arg); return 0;
                case "list":
                    foreach (PluginDef d in Plugins.All(data)) Console.WriteLine("sonuc|liste|" + d.Id + "|" + d.Official + "|" + d.Installed);
                    return 0;
                default: Console.WriteLine("bilinmeyen: " + op); return 2;
            }
        }
        catch (UpdateError e) { Console.WriteLine("sonuc|hata|" + e.Message); return 0; }
    }

    static int TestGc(string java, int pid, long xmx)
    {
        string jcmd = JavaGc.FindJcmd(java);
        Console.WriteLine("sonuc|jcmd|" + (jcmd == null ? "yok" : "var"));
        if (jcmd == null) return 0;
        Console.WriteLine("sonuc|once|" + JavaGc.UsedPercent(jcmd, pid, xmx));
        Console.WriteLine("sonuc|gc|" + (JavaGc.Run(jcmd, pid, "GC.run", 60000) == null ? "olmadi" : "tamam"));
        Console.WriteLine("sonuc|sonra|" + JavaGc.UsedPercent(jcmd, pid, xmx));
        Console.WriteLine("sonuc|ayristir|" + JavaGc.ParseUsedKb(" garbage-first heap   total 410624K, used 205848K [0x00") + "," + JavaGc.ParseUsedKb("garbage-first heap total reserved 1048576K, committed 410624K, used 99K") + "," + JavaGc.ParseUsedKb("yok"));
        return 0;
    }

    // Her satır "sonuc|ad|değer"; test betiği (tests\update\Test-Updater.ps1) bunları sahte GitHub'ın durumuyla karşılaştırır
    static int TestUpdate(string exe, string current, string mode)
    {
        try
        {
            if (mode == "p") { Console.WriteLine("sonuc|bekleyen|" + (Updater.Pending(exe, current) ?? "yok")); return 0; }   // yalnızca bekleyeni denetle
            UpdateRelease r = Updater.Check(current);
            Console.WriteLine("sonuc|kontrol|" + (r == null ? "yok" : r.Version));
            if (r == null) return 0;
            Updater.Download(r, exe, current);
            Console.WriteLine("sonuc|indirme|tamam");
            Console.WriteLine("sonuc|bekleyen|" + (Updater.Pending(exe, current) ?? "yok"));
            if (mode == "1") Console.WriteLine("sonuc|degistir|" + (Updater.Swap(exe) ? "tamam" : "olmadi"));
            return 0;
        }
        catch (UpdateError e) { Console.WriteLine("sonuc|hata|" + e.Message); return 0; }
    }

    static int Check(bool ok, string what) { Console.WriteLine((ok ? "ok    " : "HATA  ") + what); return ok ? 0 : 1; }

    static int TestShortcuts(string dir)
    {
        Environment.SetEnvironmentVariable("SYHOST_SHORTCUT_DIR", dir);
        int fail = 0;
        string a = Path.Combine(dir, "A", "SyHost.exe"), b = Path.Combine(dir, "B", "SyHost.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(a)); Directory.CreateDirectory(Path.GetDirectoryName(b));
        File.WriteAllText(a, "x"); File.WriteAllText(b, "x");
        string lnk = Shortcuts.DesktopPath;
        fail += Check(Shortcuts.Write(lnk, a, "SyHost test"), "kısayol yazıldı: " + lnk);
        var i = Shortcuts.Read(lnk);
        fail += Check(i != null, "kısayol okundu");
        if (i != null) Console.WriteLine($"      hedef={i.Value.Target}  argümanlar={i.Value.Args}  klasör={i.Value.WorkDir}  simge={i.Value.Icon}");
        fail += Check(Shortcuts.StateOf(lnk, a) == Shortcuts.State.Ours, "A için durum = Ours");
        fail += Check(Shortcuts.StateOf(lnk, b) == Shortcuts.State.OtherLive, "B için durum = OtherLive (A hâlâ duruyor)");
        File.Delete(a);
        fail += Check(Shortcuts.StateOf(lnk, b) == Shortcuts.State.Dead, "A silinince B için durum = Dead");
        fail += Check(Shortcuts.FixMoved(b, "SyHost test") >= 1, "FixMoved ölü kısayolu B'ye çevirdi");
        fail += Check(Shortcuts.StateOf(lnk, b) == Shortcuts.State.Ours, "artık B için durum = Ours");
        fail += Check(Shortcuts.RemoveOurs(b) >= 1 && !File.Exists(lnk), "RemoveOurs kısayolu sildi");
        Console.WriteLine(fail == 0 ? "SONUÇ: geçti" : $"SONUÇ: {fail} hata");
        return fail == 0 ? 0 : 1;
    }

    static int TestFolderLook(string root, string lang)
    {
        int fail = 0;
        string srv = Path.Combine(root, "Servers", "Deneme Sunucu");
        Directory.CreateDirectory(Path.Combine(srv, "yedekler"));
        // Data eski sürümlerde gizliydi: görünür yapıldığı görülsün
        var data = Directory.CreateDirectory(Path.Combine(root, "Data"));
        data.Attributes |= FileAttributes.Hidden;
        FolderLook.Apply(root, lang, new[] { srv });
        foreach (string d in new[] { root, Path.Combine(root, "Servers"), srv, Path.Combine(srv, "yedekler") })
        {
            string ini = Path.Combine(d, "desktop.ini");
            fail += Check(File.Exists(ini), "desktop.ini: " + d);
            if (File.Exists(ini)) Console.WriteLine("      " + File.ReadAllText(ini, System.Text.Encoding.Unicode).Replace("\r\n", " | "));
        }
        fail += Check((new DirectoryInfo(Path.Combine(root, "Data")).Attributes & FileAttributes.Hidden) == 0, "Data görünür (gizli değil)");
        Console.WriteLine(fail == 0 ? "SONUÇ: geçti" : $"SONUÇ: {fail} hata");
        return fail == 0 ? 0 : 1;
    }

    /// <summary>
    /// Kaldır > "SyHost klasörünün kendisi": SyHost kapanırken yapılan boşaltma, gerçekten (deneme modu değil). Yalnızca
    /// içinde syhost-selftest-bosalt.txt olan bir deneme klasöründe çalışır; SyHost.exe saklanır. Kalanlar yazılır
    /// (göreli yol ve öznitelik): Test-Uninstall aynı klasörü Terminal sürümüyle de boşaltıp karşılaştırır.
    /// </summary>
    static int TestEmpty(string dir)
    {
        Console.OutputEncoding = new System.Text.UTF8Encoding(false);
        dir = Path.GetFullPath(dir).TrimEnd('\\');
        if (!File.Exists(Path.Combine(dir, "syhost-selftest-bosalt.txt"))) { Console.WriteLine("HATA  syhost-selftest-bosalt.txt yok: " + dir); return 1; }
        Environment.SetEnvironmentVariable("SYHOST_DRYRUN", null);
        Uninstall.DeleteFolderAfterExit(dir, new[] { Path.Combine(dir, Portable.ExeName) });
        foreach (string e in Directory.EnumerateFileSystemEntries(dir, "*", SearchOption.AllDirectories).OrderBy(x => x, StringComparer.Ordinal))
            Console.WriteLine("kalan|" + Path.GetRelativePath(dir, e));
        Console.WriteLine("kok|" + (int)(new DirectoryInfo(dir).Attributes & (FileAttributes.ReadOnly | FileAttributes.System)));
        return 0;
    }

    static int TestMigration(string legacy, string root)
    {
        Environment.SetEnvironmentVariable("SYHOST_LEGACY_DATA", legacy);
        int fail = 0;
        string data = Path.Combine(root, "Data");
        fail += Check(Migration.HasLegacyData(), "eski veri bulundu: " + legacy);
        fail += Check(Migration.DataIsFresh(data), "yeni Data boş");
        var r = Migration.Copy(data, root, "tr");
        Console.WriteLine("      kopyalanan: " + string.Join(", ", r.Copied) + $"  sunucu: {r.Servers}  playit: {r.Playit}");
        fail += Check(File.Exists(Path.Combine(legacy, Migration.NoteName)), "eski klasöre not bırakıldı");
        fail += Check(Migration.MovedTo() == root, "not okunuyor: " + Migration.MovedTo());
        try { var s = Json.ReadSettings(Path.Combine(data, "ayarlar.json")); Console.WriteLine($"      sunucu klasörü: {s.sunucuKokKlasoru}  dil: {s.dil}  kurulumTamam: {s.kurulumTamam}"); } catch { }
        Console.WriteLine(fail == 0 ? "SONUÇ: geçti" : $"SONUÇ: {fail} hata");
        return fail == 0 ? 0 : 1;
    }

    static int TestPaths(string dir)
    {
        Console.WriteLine("varsayılan kurulum yeri: " + Portable.DefaultRoot());
        Console.WriteLine("İndirilenler: " + Portable.Downloads());
        Console.WriteLine("Windows dili: " + Portable.UiLanguage());
        Console.WriteLine($"OneDrive mı ({dir}): " + Portable.IsInOneDrive(dir));
        Console.WriteLine($"OneDrive mı (Masaüstü): " + Portable.IsInOneDrive(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)));
        Console.WriteLine($"yazılabilir mi ({dir}): " + Portable.CanWrite(dir));
        Console.WriteLine($"yazılabilir mi (Program Files): " + Portable.CanWrite(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "SyHostDeneme")));
        Console.WriteLine($"kendi boş klasörü mü (İndirilenler): " + Portable.IsOwnEmptyFolder(Portable.Downloads(), Path.Combine(Portable.Downloads(), "SyHost.exe")));
        Console.WriteLine("Cascadia Mono kurulu mu: " + Fonts.IsAvailable());
        return 0;
    }
}
