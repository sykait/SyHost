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
//    SyHost.exe --selftest custom   tuş atamaları, sunucu olayları ve vurgu rengi mantığı (hiçbir dosyaya dokunmaz)
//    SyHost.exe --selftest bench <senaryo.json> <klasör> [N]      kare kurma süresi (ms/kare, KB/kare)
//    SyHost.exe --selftest benchlog <senaryo.json> <klasör> [N]   sunucu çıktısı satırı işleme hızı (µs/satır)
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
                case "custom": return TestCustom();
                case "benchlog": return App.RunLogBench(args[2], args[3], args.Length > 4 ? int.Parse(args[4]) : 50000);
                case "bench": return App.RunFrameBench(args[2], args[3], args.Length > 4 ? int.Parse(args[4]) : 200);
                default: Console.WriteLine("bilinmeyen test: " + what); return 2;
            }
        }
        catch (Exception e) { Console.WriteLine("HATA: " + e); return 1; }
    }

    static ConsoleKeyInfo CK(ConsoleKey k, bool ctrl = false, bool alt = false, bool shift = false) => new ConsoleKeyInfo('\0', k, shift, alt, ctrl);

    static int TestCustom()
    {
        int bad = 0;
        void Chk(string name, bool ok) { Console.WriteLine((ok ? "ok|" : "HATA|") + name); if (!ok) bad++; }
        // ---- Tuş atamaları ----
        var m = new Dictionary<string, string>();
        Chk("varsayilan: atama yokken tuş aynen geçer", Keymap.Translate(m, CK(ConsoleKey.F7), "server")?.Key == ConsoleKey.F7);
        Chk("format F7", Keymap.Format(CK(ConsoleKey.F7)) == "F7");
        Chk("format Ctrl+K", Keymap.Format(CK(ConsoleKey.K, ctrl: true)) == "Ctrl+K");
        Chk("format Alt+P", Keymap.Format(CK(ConsoleKey.P, alt: true)) == "Alt+P");
        Chk("format düz harf atanamaz", Keymap.Format(CK(ConsoleKey.K)) == null);
        Chk("format Shift atanamaz", Keymap.Format(CK(ConsoleKey.F7, shift: true)) == null);
        Chk("format Ctrl+F1 atanamaz", Keymap.Format(CK(ConsoleKey.F1, ctrl: true)) == null);
        Chk("F11 reddedilir", Keymap.Reject("F11") != null);
        Chk("Ctrl+C reddedilir", Keymap.Reject("Ctrl+C") != null);
        Chk("Ctrl+K kabul", Keymap.Reject("Ctrl+K") == null);
        Chk("atama: profil -> Ctrl+K", Keymap.Assign(m, "profile", "Ctrl+K", out _) == null && m["profile"] == "Ctrl+K");
        Chk("Ctrl+K basılınca F7 gibi çalışır", Keymap.Translate(m, CK(ConsoleKey.K, ctrl: true), "server")?.Key == ConsoleKey.F7);
        Chk("yerinden alınan F7 hiçbir şey yapmaz", Keymap.Translate(m, CK(ConsoleKey.F7), "server") == null);
        Chk("başka tuşlar etkilenmez", Keymap.Translate(m, CK(ConsoleKey.F5), "server")?.Key == ConsoleKey.F5);
        Chk("kapsam: F7 ana menüde etkilenmez", Keymap.Translate(m, CK(ConsoleKey.F7), "home")?.Key == ConsoleKey.F7);
        Chk("çakışma: F5 -> Ctrl+K reddedilir", Keymap.Assign(m, "detail", "Ctrl+K", out string other) != null && other != null);
        Chk("çakışma: başka eylemin varsayılan tuşuna atama reddedilir", Keymap.Assign(m, "detail", "F2", out _) != null);
        Chk("yerinden alınan varsayılan tuş (F7) boştur: başka eyleme verilebilir", Keymap.Assign(m, "detail", "F7", out _) == null && Keymap.Translate(m, CK(ConsoleKey.F7), "server")?.Key == ConsoleKey.F5);
        Keymap.Reset(m, "detail");
        Chk("varsayılana dön: atama silinir", !m.ContainsKey("detail"));
        Chk("Label: atanan tuş yazılışı", Keymap.Label(m, "F7") == "Ctrl+K" && Keymap.Label(m, "F5") == "F5");
        Chk("varsayılan tuşa atamak kaydı siler", Keymap.Assign(m, "profile", "F7", out _) == null && !m.ContainsKey("profile"));
        var dirty = new Dictionary<string, string> { ["help"] = "Ctrl+K", ["pack"] = "Ctrl+K", ["mini"] = "Ctrl+C", ["pin"] = "F11", ["xyz"] = "F1", ["hide"] = "F2" };
        var cl = Keymap.Clean(dirty);
        Chk("Clean: ilk çakışan kalır, geçersizler atılır", cl.Count == 1 && cl["help"] == "Ctrl+K");
        // F-tuşu yazısı dönüşümü
        var m2 = new Dictionary<string, string> { ["detail"] = "Alt+D" };
        Chk("Label F5 -> Alt+D", Keymap.Label(m2, "F5") == "Alt+D");
        // ---- Sunucu olayları ----
        Chk("oyuncu adı geçerli", ServerEvents.ValidPlayer("Steve_01") && ServerEvents.ValidPlayer(".Bedrock"));
        Chk("oyuncu adı enjeksiyon: boşluk/satır/; reddedilir", !ServerEvents.ValidPlayer("a b") && !ServerEvents.ValidPlayer("a\nstop") && !ServerEvents.ValidPlayer("@a") && !ServerEvents.ValidPlayer("") && !ServerEvents.ValidPlayer(null));
        Chk("ses kimliği geçerli", ServerEvents.ValidMcSound("minecraft:block.note_block.bell") && ServerEvents.ValidMcSound(""));
        Chk("ses kimliği enjeksiyon reddedilir", !ServerEvents.ValidMcSound("minecraft:x master @a ~ ~ ~ 1 1\nstop") && !ServerEvents.ValidMcSound("x y") && !ServerEvents.ValidMcSound("nocolon"));
        Chk("NormalizeMcSound: kısa ad", ServerEvents.NormalizeMcSound("Entity.Cat.Ambient") == "minecraft:entity.cat.ambient");
        Chk("NormalizeMcSound: kötü", ServerEvents.NormalizeMcSound("a b") == null);
        Chk("Fill: yer tutucular", ServerEvents.Fill("Hi {oyuncu} @ {sunucu} {sn}s {oyuncular}", "Alex", "Create", 5, 3) == "Hi Alex @ Create 5s 3");
        Chk("Fill: satır sonu atılır", ServerEvents.Fill("a\nb\r\tc", "", "", 0, 0) == "abc");
        Chk("Fill: 200 karakter sınırı", ServerEvents.Fill(new string('x', 500), "", "", 0, 0).Length == 200);
        Chk("JsonText: tırnak ve ters bölü", ServerEvents.JsonText("a\"b\\c") == "{\"text\":\"a\\\"b\\\\c\"}");
        Chk("JsonText: Türkçe/Japonca Unicode kaçışı", ServerEvents.JsonText("ş日") == "{\"text\":\"\\u015f\\u65e5\"}");
        var cmds = ServerEvents.Commands("Hoş geldin Alex!", "minecraft:entity.player.levelup", "Alex");
        Chk("Commands: tellraw + playsound", cmds.Count == 2 && cmds[0].StartsWith("tellraw Alex {\"text\"") && cmds[1] == "execute as Alex at @s run playsound minecraft:entity.player.levelup master @s ~ ~ ~ 1 1");
        Chk("Commands: kötü oyuncu adı komut üretmez", ServerEvents.Commands("x", "minecraft:a:b", "Alex; stop").Count == 0);
        Chk("Commands: ses yoksa yalnız mesaj", ServerEvents.Commands("x", "", "@a").Count == 1);
        Chk("Commands: kötü ses atlanır", ServerEvents.Commands("x", "bad sound", "@a").Count == 1);
        var cfg = new Dictionary<string, EventCfg>();
        Chk("olaylar varsayılan KAPALI", ServerEvents.All.All(e => !ServerEvents.Enabled(cfg, e.Id)) && !ServerEvents.Enabled(null, "kapanis"));
        ServerEvents.Get(cfg, "kapanis").acik = true; ServerEvents.Get(cfg, "kapanis").sn = 999;
        Chk("olay açılır, bekleme 0-60'a kırpılır", ServerEvents.Enabled(cfg, "kapanis") && ServerEvents.Seconds(cfg, ServerEvents.Find("kapanis")) == 60);
        Chk("Sound: varsayılan ses", ServerEvents.Sound(cfg, ServerEvents.Find("giris")) == "minecraft:entity.player.levelup");
        // ---- Vurgu rengi ----
        var (rr, gg, bb) = Accent.Shift(239, 55, 66, 0);
        Chk("vurgu: delta 0 rengi korur", rr == 239 && gg == 55 && bb == 66);
        Chk("vurgu: gri değişmez", Accent.Shift(110, 110, 116, 120) == (110, 110, 116) && Accent.Shift(240, 240, 240, 120) == (240, 240, 240) && Accent.Shift(58, 58, 64, 120) == (58, 58, 64));
        Chk("vurgu: yeşil durum rengi değişmez", Accent.Shift(120, 220, 140, 120) == (120, 220, 140));
        var blue = Accent.Sample("mavi");
        Chk("vurgu: kırmızı -> mavi (mavi baskın)", blue.B > blue.R && blue.B > blue.G);
        var green = Accent.Sample("yesil");
        Chk("vurgu: kırmızı -> yeşil (yeşil baskın)", green.G > green.R && green.G > green.B);
        Chk("vurgu: tüm renkler farklı", Accent.All.Select(a => Accent.Sample(a.Id)).Distinct().Count() == 6);
        var fr = new[] { "\u001b[38;2;239;55;66mHi\u001b[0m \u001b[48;2;200;30;45m x \u001b[0m", "düz satır", "\u001b[38;2;110;110;116mgri\u001b[0m" };
        var copy = (string[])fr.Clone();
        Accent.Apply(copy, "kirmizi");
        Chk("vurgu: kırmızıda kare aynen kalır", copy[0] == fr[0] && copy[1] == fr[1] && copy[2] == fr[2]);
        Accent.Apply(copy, "mavi");
        Chk("vurgu: mavide kırmızı kodlar değişir, gri ve düz satır kalır", copy[0] != fr[0] && copy[0].Contains("\u001b[48;2;") && copy[1] == fr[1] && copy[2] == fr[2] && copy[0].Contains("Hi") && copy[0].EndsWith("\u001b[0m"));
        Chk("vurgu: bilinmeyen kimlik kırmızıya düşer", Accent.Normalize("pembe") == "kirmizi" && Accent.Normalize(null) == "kirmizi");
        // ayarlar.json gidiş-dönüş
        var s = new Settings { tuslar = new() { ["profile"] = "Ctrl+K" }, vurgu = "mavi", olaylar = new() { ["giris"] = new EventCfg { acik = true, mesaj = "Merhaba {oyuncu}", ses = "minecraft:entity.cat.ambient", sn = 3 } } };
        var back = Json.ParseSettings(Json.WriteSettings(s));
        Chk("ayarlar.json: tuslar/vurgu/olaylar gidiş-dönüş", back.tuslar["profile"] == "Ctrl+K" && back.vurgu == "mavi" && back.olaylar["giris"].acik == true && back.olaylar["giris"].mesaj == "Merhaba {oyuncu}" && back.olaylar["giris"].sn == 3);
        var old = Json.ParseSettings("{\"dil\":\"tr\",\"kurulumTamam\":true}");
        Chk("eski ayarlar.json: yeni alanlar boş", old.tuslar == null && old.vurgu == null && old.olaylar == null);
        Console.WriteLine(bad == 0 ? "sonuc|tamam" : "sonuc|hata|" + bad);
        return bad == 0 ? 0 : 1;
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
