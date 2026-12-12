// =====================================================================
//  SyHost - yeni sunucu kurma sihirbazı (ekran tarafı)
//  legacy/src/SyHost.ps1'deki aynı adlı fonksiyonların birebir karşılığı:
//  Read-Pack (605-623), Safe-FolderName (625-632), Start-Wizard (795-803),
//  Wizard-WorldOptions (804-814), Begin-Install (815-831), Check-Install (832-845),
//  Handle-WizardKey (1006-1040), Render-Wizard (1360-1451).
//  Kurulumun kendisi (indirme, kopyalama) Core/Installer.cs'te.
// =====================================================================
using System.IO.Compression;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace SyHost;

sealed partial class App
{
    // PowerShell'deki -match / -replace gibi büyük-küçük harf duyarsız
    static readonly Regex WizSaveRx = new(@"^overrides/saves/([^/]+)/level\.dat$", RegexOptions.IgnoreCase);
    static readonly Regex WizBadCharRx = new(@"[\\/:*?""<>|]", RegexOptions.IgnoreCase);
    static readonly Regex WizSpaceRx = new(@"\s+", RegexOptions.IgnoreCase);
    static readonly Regex WizIdRx = new("[^a-z0-9]", RegexOptions.IgnoreCase);

    // ---------- Paketi oku (Read-Pack) ----------
    private partial PackInfo ReadPack(string path)
    {
        using var zip = ZipFile.OpenRead(path);
        var ie = zip.GetEntry("modrinth.index.json");
        if (ie == null) throw new InvalidDataException(Lang.L("Bu dosya bir Modrinth paketi (.mrpack) değil."));
        string text;
        using (var sr = new StreamReader(ie.Open())) text = sr.ReadToEnd();
        using var doc = JsonDocument.Parse(text);
        JsonElement idx = doc.RootElement;
        JsonElement deps = WizProp(idx, "dependencies");
        string loader = null, lv = null;
        foreach (string k in new[] { "neoforge", "forge", "fabric-loader", "quilt-loader" })
        {
            if (WizHas(deps, k)) { loader = k.Replace("-loader", ""); lv = WizStr(WizProp(deps, k)); break; }
        }
        if (loader == null) throw new InvalidDataException(Lang.L("Paketin mod yükleyicisi anlaşılamadı."));

        // Hazır dünyalar: overrides/saves/<ad>/level.dat
        var found = new List<string>();
        foreach (var en in zip.Entries)
        {
            var m = WizSaveRx.Match(en.FullName);
            if (m.Success) found.Add(m.Groups[1].Value);
        }
        // Sort-Object -Unique: kültüre göre, büyük-küçük harf duyarsız sırala; aynı sayılanlardan birini tut
        var cmp = StringComparer.CurrentCultureIgnoreCase;
        var saves = new List<string>();
        foreach (string s in found.OrderBy(x => x, cmp)) if (saves.Count == 0 || cmp.Compare(saves[^1], s) != 0) saves.Add(s);

        // Sunucuya inecek modlar ve sadece oyuncuda çalışanlar (env.server yoksa sunucuda da çalışır sayılır)
        int mods = 0, clientOnly = 0;
        foreach (var f in WizItems(WizProp(idx, "files")))
        {
            bool unsupported = Ps.Eq(WizStr(WizProp(WizProp(f, "env"), "server")), "unsupported");
            string p = WizStr(WizProp(f, "path"));
            if (!unsupported && p != null && p.StartsWith("mods/", StringComparison.OrdinalIgnoreCase)) mods++;
            if (unsupported) clientOnly++;
        }
        // Başka kaynaktan çevrilen paket (SyHost.Import.cs): modlar overrides içinde, sayılar indekste
        JsonElement sy = WizProp(idx, "syhost");
        if (sy.ValueKind == JsonValueKind.Object)
        {
            if (sy.TryGetProperty("mods", out JsonElement sm) && sm.TryGetInt32(out int smn)) mods = smn;
            if (sy.TryGetProperty("clientOnly", out JsonElement sc) && sc.TryGetInt32(out int scn)) clientOnly = scn;
        }
        bool imported = sy.ValueKind == JsonValueKind.Object;
        string mc = WizStr(WizProp(deps, "minecraft"));
        return new PackInfo
        {
            Path = path, Name = WizStr(WizProp(idx, "name")), Version = WizStr(WizProp(idx, "versionId")), Mc = mc, Loader = loader, LoaderVer = lv,
            Java = GetJavaMajor(mc ?? ""), Mods = mods, ClientOnly = clientOnly, Imported = imported,
            Saves = saves, SizeMb = Math.Round(new FileInfo(path).Length / 1048576.0),
        };
    }

    // JSON özelliği: PowerShell'deki gibi adı büyük-küçük harf duyarsız; aynı ad iki kez varsa sonuncusu geçer
    static JsonElement WizProp(JsonElement e, string name)
    {
        JsonElement v = default;
        if (e.ValueKind == JsonValueKind.Object)
            foreach (var p in e.EnumerateObject())
                if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)) v = p.Value;
        return v;
    }

    // $obj.PSObject.Properties.Name -contains $name (değeri null olsa da özellik vardır)
    static bool WizHas(JsonElement e, string name)
    {
        if (e.ValueKind == JsonValueKind.Object)
            foreach (var p in e.EnumerateObject())
                if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    // Değerin metni; yoksa ya da null ise null
    static string WizStr(JsonElement e) => e.ValueKind switch
    {
        JsonValueKind.String => e.GetString(),
        JsonValueKind.Undefined or JsonValueKind.Null => null,
        _ => e.GetRawText(),
    };

    // $idx.files | Where-Object ... : dizi ise elemanları, tek bir nesne ise kendisi
    static IEnumerable<JsonElement> WizItems(JsonElement e)
    {
        if (e.ValueKind == JsonValueKind.Array) { foreach (var x in e.EnumerateArray()) yield return x; }
        else if (e.ValueKind == JsonValueKind.Object) yield return e;
    }

    // ---------- Klasör adı (Safe-FolderName) ----------
    private partial string SafeFolderName(string name)
    {
        string n = WizBadCharRx.Replace(name ?? "", "").Trim().TrimEnd('.');
        n = WizSpaceRx.Replace(n, "");
        if (n.Length == 0) n = "Sunucu";
        string bas = Path.Combine(Cfg.sunucuKokKlasoru, n), p = bas;
        int i = 2;
        // SyHost klasörünün kendisi sunucu klasörü seçildiyse App (Terminal sürümünün uygulaması) adı kullanılmaz
        while (File.Exists(p) || Directory.Exists(p) || IsReservedServerDir(p)) { p = bas + "-" + i; i++; }
        return p;
    }

    bool IsReservedServerDir(string p)
    {
        try
        {
            string parent = Path.GetDirectoryName(Path.GetFullPath(p))?.TrimEnd('\\');
            if (!string.Equals(parent, AppRoot.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) return false;
            string name = Path.GetFileName(p);
            return Ps.In(name, "App", "App.new", "App.old");
        }
        catch { return false; }
    }

    // ---------- Sihirbazı başlat (Start-Wizard) ----------
    private partial void StartWizard()
    {
        // Önce kaynak seçilir (Modrinth paketi, CurseForge/Prism .zip, hazır klasör); sonra isim adımı başlar
        Wiz = new WizardState { Step = "kaynak", Mode = "kur", Name = "", WorldSel = 0, Sync = null, Job = null, Target = null };
        Screen = "wizard";
        ResetFrame();
    }

    // ---------- Dünya seçenekleri (Wizard-WorldOptions) ----------
    private partial List<(string Label, string Value)> WizardWorldOptions()
    {
        var opts = new List<(string Label, string Value)>();
        var saves = Wiz?.Info?.Saves;
        int i = 1;
        if (saves != null)
        {
            foreach (string sv in saves)
            {
                string label = Lang.L("Paketteki kayıtlı dünyayla başla") + (saves.Count > 1 ? " (" + i + ")" : "");
                opts.Add((label, sv ?? ""));
                i++;
            }
        }
        opts.Add((Lang.L("Yepyeni bir dünya oluştur"), ""));
        // Kendi dünyan: klasördeki level.dat ya da .zip (seçilince adı görünür)
        string own = string.IsNullOrEmpty(Wiz?.WorldSrc) ? Lang.L("Kendi dünyamı seç (level.dat ya da .zip)") : Lang.L("Kendi dünyan: {0}", PackTools.WorldLabel(Wiz.WorldSrc));
        opts.Add((own, OwnWorld));
        return opts;
    }

    const string OwnWorld = "*kendi*";

    // Seçilen seçenek "Yepyeni bir dünya oluştur" mu? (paketteki dünya ve kendi dünyan değil)
    bool WizNewWorld(WizardState w) => WizOptAt(WizardWorldOptions(), w.WorldSel).Value == "";

    // Özet satırı: "tohum: 1234 · Düz · Zor · Yaratıcı · hardcore"
    string WizWorldSummary(WorldOpts o) =>
        Lang.L("tohum: {0}", o.Seed.Length > 0 ? o.Seed : Lang.L("rastgele")) + " · " + Lang.L(WorldOpts.TypeNames[o.Type]) + " · " + Lang.L(WorldOpts.DiffNames[o.Diff]) + " · " + Lang.L(WorldOpts.ModeNames[o.Mode]) + (o.Hard ? " · hardcore" : "");

    // PowerShell dizisi gibi: eksi sıra sondan sayar, dışarıdaysa boş
    static (string Label, string Value) WizOptAt(List<(string Label, string Value)> opts, int i)
    {
        if (i < 0) i += opts.Count;
        return i >= 0 && i < opts.Count ? opts[i] : (null, null);
    }

    static int WizSaveCount(PackInfo inf) => inf?.Saves?.Count ?? 0;

    // $LoaderName[$x]: tabloda yoksa boş ($null)
    static string WizLoaderName(string k) => k != null && LoaderName.TryGetValue(k, out string v) ? v : null;

    // ---------- Kurulum (Begin-Install, Check-Install) ----------
    private partial List<string> InstallStepNames(PackInfo info) => new()
    {
        Lang.L("Klasör hazırlanıyor"), Lang.L("Java {0} kontrol ediliyor", info.Java), Lang.L("{0} {1} kuruluyor", WizLoaderName(info.Loader), info.LoaderVer),
        Lang.L("Modlar indiriliyor"), Lang.L("Ayar dosyaları kopyalanıyor"), Lang.L("Dünya hazırlanıyor"), Lang.L("Son ayarlar yapılıyor"),
    };

    private partial void BeginInstall()
    {
        var w = Wiz;
        w.Target = SafeFolderName(w.Name);
        string worldName = WizOptAt(WizardWorldOptions(), w.WorldSel).Value ?? "";
        string worldOpts = WizNewWorld(w) ? w.World.ToProps(w.Info.Mc) : "";   // yeni dünya: tohum, tür, zorluk, mod, hardcore
        if (worldName == OwnWorld) worldName = ""; else w.WorldSrc = null;
        var sync = new InstallSync();
        foreach (string n in InstallStepNames(w.Info)) sync.Steps.Add(new InstallStep { N = n, S = 0 });
        w.PostBase = sync.Steps.Count;
        foreach (string n in PackTools.PostStepKeys("kur", !string.IsNullOrEmpty(w.WorldSrc), w.Shaders.Count + w.Resources.Count > 0)) sync.Steps.Add(new InstallStep { N = Lang.L(n), S = 0 });
        PackInfo info = w.Info;
        string target = w.Target, voiceHost = Cfg.playitKullan ? Cfg.sesAdresi : "", motd = w.Name + " | SyHost", data = Data;
        int maxPlayers = MaxPlayers;
        w.Sync = sync;
        w.Job = Task.Run(() => WizInstall(sync, info, target, worldName, voiceHost, maxPlayers, motd, data, worldOpts));
        w.StartedAt = Now();
        w.Step = "kurulum";
    }

    // Arka planda çalışır. Installer.Run kendi hatalarını yakalar; yine de bir hata kaçarsa PowerShell'deki
    // gibi hata yazılır, süren adım x olur ve kurulum bitmiş sayılır (ekran "kuruluyor"da takılı kalmasın).
    static void WizInstall(InstallSync sync, PackInfo info, string target, string worldName, string voiceHost, int maxPlayers, string motd, string data, string worldOpts = "")
    {
        try { Installer.Run(sync, info, target, worldName, voiceHost, maxPlayers, motd, data, worldOpts); }
        catch (Exception ex)
        {
            if (string.IsNullOrEmpty(sync.Error)) sync.Error = string.IsNullOrEmpty(ex.Message) ? ex.GetType().Name : ex.Message;
            foreach (var st in sync.Steps) if (st.S == 1) { st.S = 3; break; }
        }
        finally { sync.Done = true; }
    }

    private partial void CheckInstall()
    {
        var w = Wiz;
        if (w != null && Ps.In(w.Step, "hazirla", "arayor", "indir")) { PollPrepare(); return; }
        if (w != null && Ps.Eq(w.Mode, "guncelle") && Ps.In(w.Step, "ukontrol", "uindir")) { PollUpdate(); return; }
        if (w == null || !Ps.Eq(w.Step, "kurulum") || w.Sync == null || !w.Sync.Done) return;
        try { w.Job?.Wait(); } catch { }   // EndInvoke: Done en sonda yazılır, iş hemen biter
        if (!string.IsNullOrEmpty(w.Sync.Error)) { w.Step = "hata"; return; }
        // Kurulumdan sonra: kendi dünyan, shader / resource pack'ler, paket bilgisi (güncellemede: yedek ve yerleştirme)
        if (w.Post == null)
        {
            w.Sync.Detail = "";
            w.Post = PackTools.StartPost(PostArgs(w));
        }
        for (int i = w.PostBase; i < w.Sync.Steps.Count; i++)
        {
            int pk = i - w.PostBase;
            w.Sync.Steps[i].S = pk < w.Post.Stage || w.Post.Done && w.Post.ErrorKey == null ? 2 : pk == w.Post.Stage ? (w.Post.Done ? 3 : 1) : 0;
        }
        if (!w.Post.Done) return;
        if (w.Post.ErrorKey != null)
        {
            w.Sync.Error = w.Post.ErrorArg == null ? Lang.L(w.Post.ErrorKey) : Lang.L(w.Post.ErrorKey, w.Post.ErrorArg);
            w.Step = "hata"; return;
        }
        var res = w.Sync.Result;
        if (Ps.Eq(w.Mode, "guncelle")) { FinishUpdate(res); return; }
        string id = WizIdRx.Replace(Norm(w.Name), "");
        if (id.Length == 0) id = "sunucu";
        string bas = id; int k = 2;
        while (Servers.Exists(s => Ps.Eq(s?.id, id))) { id = bas + k; k++; }
        var entry = new ServerEntry
        {
            id = id, ad = w.Name, klasor = w.Target, mc = res?.mc, loader = res?.loader, loaderSurum = res?.loaderSurum, java = res?.java ?? 0, baslat = res?.baslat,
            paket = "normal", eklenme = Now().ToString("yyyy-MM-dd HH:mm"), sonAcilis = null, sonBaslatmaSn = null,
        };
        Servers.Add(entry); SaveServers();
        RefreshFolderLook();   // yeni sunucunun klasörü hemen kendi simgesini alsın
        HomeSel = Servers.Count - 1;
        w.Step = "bitti";
    }

    // ---------- Çizim (Render-Wizard) ----------
    private partial List<string> RenderWizard(int W, int H)
    {
        var rows = new List<string>();
        var wz = Wiz;
        if (wz != null && Ps.Eq(wz.Mode, "guncelle")) return RenderUpdate(W, H);
        if (wz != null && Ps.In(wz.Step, "kaynak", "hazirla", "ara", "arayor", "sonuc", "indir")) return RenderSource(W, H);
        if (wz?.Info == null) { while (rows.Count < H) rows.Add(""); return rows; }   // sihirbaz yoksa (olmamalı) boş ekran
        var inf = wz.Info;
        int saveCount = WizSaveCount(inf);
        rows.Add("");
        rows.Add("  " + Bo + c.brass + Lang.L("YENİ SUNUCU KURULUMU") + R + c.dim + "   " + inf.Name + " " + inf.Version + R);
        string[] labels = { Lang.L("İsim"), Lang.L("Dünya"), Lang.L("Ekstralar"), Lang.L("Onay"), Lang.L("Kurulum") };
        int curIdx = Ps.Eq(wz.Step, "isim") ? 0 : Ps.In(wz.Step, "dunya", "dunyaayar") ? 1 : Ps.Eq(wz.Step, "ekstra") ? 2 : Ps.Eq(wz.Step, "onay") ? 3 : 4;
        rows.Add(StepBar(labels, curIdx, Ps.Eq(wz.Step, "bitti")));
        rows.Add("");
        rows.Add(Rule(Lang.L("PAKET"), W));
        rows.Add("  " + c.soft + Lang.L("Minecraft ") + R + c.text + inf.Mc + R + c.dark + "  ·  " + R + c.soft + Lang.L("Yükleyici ") + R + c.text + WizLoaderName(inf.Loader) + " " + inf.LoaderVer + R
            + c.dark + "  ·  " + R + c.soft + Lang.L("Sunucu modu ") + R + c.text + inf.Mods + R + c.dim + Lang.L(" (+{0} sadece oyuncuda)", inf.ClientOnly) + R
            + c.dark + "  ·  " + R + c.soft + "Java " + R + c.text + inf.Java + R);
        rows.Add("");

        string step = wz.Step;
        if (Ps.Eq(step, "isim"))
        {
            rows.Add(Rule(Lang.L("SUNUCUNUN ADI"), W));
            rows.Add("");
            rows.Add("  " + c.soft + Lang.L("Listede görünecek isim:") + R);
            rows.Add("  " + c.brass + Bo + "❯ " + R + Bo + c.text + wz.Name + R + c.brass + "▌" + R);
            rows.Add("");
            rows.Add("  " + c.dim + Lang.L("Kurulacağı klasör: {0}", SafeFolderName(wz.Name)) + R);
            rows.Add("");
            rows.Add("  " + Key("Enter", Lang.L("devam")) + Key("Esc", Lang.L("iptal")));
            rows.Add("");
            rows.Add(Rule(Lang.L("BİLMEN GEREKEN"), W));
            rows.Add("");
            foreach (string l in WordWrap(Lang.L("Bir sunucu için sadece şunlar gerekir: mod paketi (.mrpack), dünya, shader ve resource pack'ler."), W - 6)) rows.Add("  " + c.soft + l + R);
            foreach (string l in WordWrap(Lang.L("Başka dosya göndermene ya da kopyalamana gerek yok; Java, mod yükleyici ve modları SyHost kendisi kurar."), W - 6)) rows.Add("  " + c.dim + l + R);
        }
        else if (Ps.Eq(step, "dunya"))
        {
            rows.Add(Rule(Lang.L("DÜNYA"), W));
            rows.Add("");
            rows.Add("  " + c.soft + (saveCount > 0 ? Lang.L("Pakette hazır bir dünya var. Nasıl başlayalım?") : Lang.L("Hangi dünyayla başlayalım?")) + R);
            rows.Add("");
            var opts = WizardWorldOptions();
            for (int i = 0; i < opts.Count; i++)
            {
                bool isS = i == wz.WorldSel;
                rows.Add("   " + (isS ? c.brass + Bo + "❯ " + c.text : "  " + c.soft) + opts[i].Label + R);
            }
            rows.Add("");
            if (!string.IsNullOrEmpty(wz.Note)) { rows.Add("  " + c.yellow + wz.Note + R); rows.Add(""); }
            rows.Add("  " + Key("↑↓", Lang.L("seç")) + Key("Enter", Lang.L("devam")) + Key("Esc", Lang.L("geri")));
        }
        else if (Ps.Eq(step, "dunyaayar"))
        {
            var wo = wz.World;
            rows.Add(Rule(Lang.L("YENİ DÜNYA AYARLARI"), W, c.dim + Lang.L(" isteğe bağlı ") + R));
            rows.Add("");
            foreach (string l in WordWrap(Lang.L("Dünya ilk açılışta bu ayarlarla oluşturulur. Hepsi sonradan da (tohum ve dünya türü hariç) sunucu profilinden (F7) değişir."), W - 6)) rows.Add("  " + c.soft + l + R);
            rows.Add("");
            string[] wl = { Lang.L("Tohum"), Lang.L("Dünya türü"), Lang.L("Zorluk"), Lang.L("Oyun modu"), Lang.L("Hardcore") };
            for (int i = 0; i < WorldOpts.FieldCount; i++)
            {
                bool sel = i == wo.Field;
                string v;
                switch (i)
                {
                    case 0: v = wo.Seed.Length > 0 ? c.text + wo.Seed + R : c.dim + Lang.L("(boş = rastgele)") + R; if (sel) v += c.brass + "▌" + R; break;
                    case 1: v = c.text + Lang.L(WorldOpts.TypeNames[wo.Type]) + R; break;
                    case 2: v = c.text + Lang.L(WorldOpts.DiffNames[wo.Diff]) + R; break;
                    case 3: v = c.text + Lang.L(WorldOpts.ModeNames[wo.Mode]) + R; break;
                    default: v = wo.Hard ? c.red + Bo + Up(Lang.L("açık")) + R + c.dim + Lang.L("   ölen oyuncu bir daha giremez") + R : c.dim + Bo + Up(Lang.L("kapalı")) + R; break;
                }
                rows.Add("   " + (sel ? c.brass + Bo + "❯ " : "  ") + R + (sel ? Bo + c.text : c.soft) + wl[i] + R + Ps.Rep(" ", Math.Max(1, 16 - VLen(wl[i]))) + v + (sel && i != 0 ? c.dark + "   ‹ ›" + R : ""));
            }
            rows.Add("");
            rows.Add("  " + Key("↑↓", Lang.L("seç")) + Key("← →", Lang.L("değiştir")) + Key(Lang.L("yaz"), Lang.L("tohum")) + Key("Enter", Lang.L("devam")) + Key("Esc", Lang.L("geri")));
        }
        else if (Ps.Eq(step, "ekstra"))
        {
            rows.Add(Rule(Lang.L("SHADER VE RESOURCE PACK'LER"), W, c.dim + Lang.L(" isteğe bağlı ") + R));
            rows.Add("");
            foreach (string l in WordWrap(Lang.L("Bunlar oyuncuların bilgisayarında çalışır. SyHost onları sunucu klasörüne (shaderpacks, resourcepacks) koyar; arkadaşlarına oradan gönderebilirsin."), W - 6)) rows.Add("  " + c.soft + l + R);
            rows.Add("");
            if (wz.Shaders.Count + wz.Resources.Count == 0) rows.Add("   " + c.dim + Lang.L("Henüz bir şey eklenmedi.") + R);
            foreach (string f in wz.Shaders) rows.Add("   " + c.green + "✓ " + R + c.text + Path.GetFileName(f) + R + c.dim + "  shader" + R);
            foreach (string f in wz.Resources) rows.Add("   " + c.green + "✓ " + R + c.text + Path.GetFileName(f) + R + c.dim + "  resource pack" + R);
            rows.Add("");
            if (!string.IsNullOrEmpty(wz.Note)) { rows.Add("  " + c.yellow + wz.Note + R); rows.Add(""); }
            rows.Add("  " + Key("S", Lang.L("shader ekle")) + Key("R", Lang.L("resource pack ekle")) + Key("Del", Lang.L("listeyi temizle")) + Key("Enter", Lang.L("devam")) + Key("Esc", Lang.L("geri")));
        }
        else if (Ps.Eq(step, "onay"))
        {
            rows.Add(Rule(Lang.L("ÖZET"), W));
            rows.Add("");
            string worldTxt = WizOptAt(WizardWorldOptions(), wz.WorldSel).Label;
            rows.Add("  " + c.soft + Lang.L("İsim       ") + R + Bo + c.text + wz.Name + R);
            rows.Add("  " + c.soft + Lang.L("Klasör     ") + R + c.text + SafeFolderName(wz.Name) + R);
            rows.Add("  " + c.soft + Lang.L("Dünya      ") + R + c.text + worldTxt + R);
            if (WizNewWorld(wz)) rows.Add("  " + c.soft + Lang.L("Ayarlar    ") + R + c.text + WizWorldSummary(wz.World) + R);
            rows.Add("  " + c.soft + Lang.L("Ekstralar  ") + R + c.text + (wz.Shaders.Count + wz.Resources.Count > 0 ? Lang.L("{0} shader, {1} resource pack", wz.Shaders.Count, wz.Resources.Count) : Lang.L("yok")) + R);
            rows.Add("  " + c.soft + Lang.L("İndirilecek") + R + c.text + Lang.L(" {0} mod", inf.Mods) + (string.IsNullOrEmpty(FindJava(inf.Java)) ? " + Java " + inf.Java : "") + " + " + WizLoaderName(inf.Loader) + R);
            rows.Add("");
            rows.Add("  " + c.dim + Lang.L("Kurarak Minecraft kullanım sözleşmesini (aka.ms/MinecraftEULA) kabul etmiş olursun.") + R);
            if (string.IsNullOrEmpty(FindJava(inf.Java))) rows.Add("  " + c.dim + Lang.L("Java {0} otomatik olarak SyHost klasörüne indirilecek.", inf.Java) + R);
            rows.Add("");
            rows.Add("  " + Pill("240;240;240", "18;18;20", "Enter") + c.text + Lang.L(" Kur   ") + R + Pill("50;50;56", "235;235;235", "Esc") + c.text + Lang.L(" Geri") + R);
        }
        else if (Ps.In(step, "kurulum", "bitti", "hata")) WizStepsBlock(rows, W);
        while (rows.Count < H) rows.Add("");
        return rows;
    }

    void WizAddExtra(List<string> list, string title)
    {
        if (TestMode) return;
        string pick = Native.PickFile(title, Lang.L("Paket (*.zip)|*.zip"));
        ResetFrame();
        if (string.IsNullOrEmpty(pick)) return;
        if (!list.Exists(x => string.Equals(x, pick, StringComparison.OrdinalIgnoreCase))) list.Add(pick);
        Wiz.Note = null;
    }

    // Adım çubuğu: "1 İsim  ›  2 Dünya  ›  ..."
    string StepBar(string[] labels, int curIdx, bool done)
    {
        string sb = "  ";
        for (int i = 0; i < labels.Length; i++)
        {
            string col = (i < curIdx || done) ? c.green : i == curIdx ? c.brass + Bo : c.dark;
            sb += col + (i + 1) + " " + labels[i] + R + c.dark + (i < labels.Length - 1 ? "  ›  " : "") + R;
        }
        return sb;
    }

    // Kurulum adımları ve sonucu (kurulum, bitti, hata); güncellemede de kullanılır
    void WizStepsBlock(List<string> rows, int W)
    {
        var wz = Wiz;
        var sy = wz.Sync;
        bool upd = Ps.Eq(wz.Mode, "guncelle");
        string step = wz.Step;
        rows.Add(Rule(Lang.L("KURULUM"), W, c.dim + " " + FmtDur(Now() - wz.StartedAt) + " " + R));
        rows.Add("");
        int stIdx = -1;
        foreach (var st in sy?.Steps ?? new List<InstallStep>())
        {
            stIdx++;
            int s = st.S;   // arka plandaki kurulum değiştirebilir: bu karede bir kez oku
            string n = st.N ?? "";
            string mark = s switch { 2 => c.green + Bo + "✓", 1 => c.brass + Spin(), 3 => c.red + Bo + "x", _ => c.dark + "·" };
            string txt = s == 1 ? Shimmer(n, new[] { 229, 231, 235 }, new[] { 255, 70, 80 }) : s == 2 ? c.soft + n : s == 3 ? c.red + n : c.dark + n;
            rows.Add("   " + mark + R + "  " + txt + R);
            if (s == 1 && stIdx == 3) { int pct = sy.Pct; rows.Add("      " + BarP(pct, 30) + " " + c.brass + Bo + "%" + pct + R + c.dim + "  " + sy.Count + R); }
        }
        rows.Add("");
        if (Ps.Eq(step, "kurulum"))
        {
            rows.Add("   " + c.dim + sy?.Detail + R);
            rows.Add("");
            rows.Add("   " + c.brass + Pulse() + R + " " + Shimmer(Verb() + "…", new[] { 110, 110, 120 }, new[] { 255, 60, 70 }));
        }
        else if (Ps.Eq(step, "bitti"))
        {
            if (upd)
            {
                rows.Add("   " + Bo + c.green + Lang.L("{0} güncellendi: {1} → {2}", wz.Name, string.IsNullOrEmpty(wz.OldVer) ? "?" : wz.OldVer, wz.NewVer) + R);
                if (wz.Report != null && wz.Report.Kept > 0) foreach (string l in WordWrap(Lang.L("{0} ayar dosyasını sen değiştirdiğin için korudum; paketin yeni hâli yanında .yeni olarak duruyor.", wz.Report.Kept), W - 8)) rows.Add("   " + c.yellow + l + R);
                if (wz.Report != null) rows.Add("   " + c.dim + Lang.L("Yedek: {0}", wz.Report.BackupZip) + R);
            }
            else rows.Add("   " + Bo + c.green + Lang.L("{0} hazır!", wz.Name) + R);
            var failed = sy?.Failed;
            if (failed != null && failed.Count > 0) rows.Add("   " + c.yellow + Lang.L("Şu modlar indirilemedi: {0}", string.Join(", ", failed)) + R);
            rows.Add("");
            rows.Add("   " + Pill("240;240;240", "18;18;20", "Enter") + c.text + Lang.L(" Sunucuyu şimdi aç   ") + R + Pill("50;50;56", "235;235;235", "Esc") + c.text + Lang.L(" Ana menü") + R);
        }
        else
        {
            rows.Add("   " + Bo + c.red + (upd ? Lang.L("Güncelleme tamamlanamadı:") : Lang.L("Kurulum tamamlanamadı:")) + R);
            foreach (string l in WordWrap(sy?.Error ?? "", W - 8)) rows.Add("   " + c.red + l + R);
            rows.Add("");
            if (upd) rows.Add("   " + c.dim + Lang.L("Yedekler: {0}", Path.Combine(wz.Server?.klasor ?? "", "yedekler")) + R);
            else rows.Add("   " + c.dim + Lang.L("Yarım kalan klasör: {0}", wz.Target) + R);
            rows.Add("   " + Pill("50;50;56", "235;235;235", "Enter") + c.text + Lang.L(" Ana menüye dön") + R);
        }
    }

    // ---------- Tuşlar (Handle-WizardKey) ----------
    private partial void HandleWizardKey(ConsoleKeyInfo k, bool ctrl)
    {
        var w = Wiz;
        if (w == null) return;
        if (Ps.Eq(w.Mode, "guncelle") && Ps.In(w.Step, "ukontrol", "uonay", "uindir")) { HandleUpdateKey(k); return; }
        if (Ps.In(w.Step, "kaynak", "hazirla", "ara", "arayor", "sonuc", "indir")) { HandleSourceKey(k); return; }
        if (Ps.Eq(w.Step, "isim"))
        {
            w.Name ??= "";
            switch (k.Key)
            {
                case ConsoleKey.Enter:
                    if (w.Name.Trim().Length > 0) { w.Name = w.Name.Trim(); w.Step = "dunya"; w.Note = null; }
                    return;
                case ConsoleKey.Escape: DropTemp(w); Screen = "home"; ResetFrame(); return;
                case ConsoleKey.Backspace: if (w.Name.Length > 0) w.Name = w.Name.Substring(0, w.Name.Length - 1); return;
            }
            if (k.KeyChar >= 32 && w.Name.Length < 32) w.Name += k.KeyChar;
        }
        else if (Ps.Eq(w.Step, "dunya"))
        {
            int n = WizardWorldOptions().Count;
            switch (k.Key)
            {
                case ConsoleKey.UpArrow: w.WorldSel = (w.WorldSel + n - 1) % n; w.Note = null; break;
                case ConsoleKey.DownArrow: w.WorldSel = (w.WorldSel + 1) % n; w.Note = null; break;
                case ConsoleKey.Enter:
                    if (WizOptAt(WizardWorldOptions(), w.WorldSel).Value == OwnWorld && (string.IsNullOrEmpty(w.WorldSrc) || !TestMode))
                    {
                        // Kendi dünyan: klasöründeki level.dat ya da .zip dosyası
                        string pick = TestMode ? null : Native.PickFile(Lang.L("Dünyanı seç: klasöründeki level.dat ya da .zip"), Lang.L("Minecraft dünyası (level.dat, *.zip)|level.dat;*.zip"));
                        ResetFrame();
                        if (string.IsNullOrEmpty(pick)) { w.Note = string.IsNullOrEmpty(w.WorldSrc) ? Lang.L("Dosya seçilmedi.") : null; if (string.IsNullOrEmpty(w.WorldSrc)) break; }
                        else if (!PackTools.IsWorld(pick)) { w.Note = Lang.L("Seçilen dosya bir Minecraft dünyası değil (level.dat ya da içinde level.dat olan .zip)."); break; }
                        else w.WorldSrc = pick;
                    }
                    w.Note = null; w.Step = WizNewWorld(w) ? "dunyaayar" : "ekstra"; break;
                case ConsoleKey.Escape: w.Step = "isim"; w.Note = null; break;
            }
        }
        else if (Ps.Eq(w.Step, "dunyaayar"))
        {
            var wo = w.World;
            switch (k.Key)
            {
                case ConsoleKey.UpArrow: wo.Field = (wo.Field + WorldOpts.FieldCount - 1) % WorldOpts.FieldCount; return;
                case ConsoleKey.DownArrow: wo.Field = (wo.Field + 1) % WorldOpts.FieldCount; return;
                case ConsoleKey.LeftArrow: wo.Change(-1); return;
                case ConsoleKey.RightArrow: wo.Change(1); return;
                case ConsoleKey.Backspace: wo.Back(); return;
                case ConsoleKey.Enter: w.Note = null; w.Step = "ekstra"; return;
                case ConsoleKey.Escape: w.Note = null; w.Step = "dunya"; return;
            }
            if (k.KeyChar >= 32) wo.TypeChar(k.KeyChar);
        }
        else if (Ps.Eq(w.Step, "ekstra"))
        {
            switch (LetterKey(k))
            {
                case ConsoleKey.S: WizAddExtra(w.Shaders, Lang.L("Shader pack seç (.zip)")); break;
                case ConsoleKey.R: WizAddExtra(w.Resources, Lang.L("Resource pack seç (.zip)")); break;
                case ConsoleKey.Delete: case ConsoleKey.Backspace: w.Shaders.Clear(); w.Resources.Clear(); w.Note = null; break;
                case ConsoleKey.Enter: w.Note = null; w.Step = "onay"; break;
                case ConsoleKey.Escape: w.Note = null; w.Step = WizNewWorld(w) ? "dunyaayar" : "dunya"; break;
            }
        }
        else if (Ps.Eq(w.Step, "onay"))
        {
            switch (k.Key)
            {
                case ConsoleKey.Enter: BeginInstall(); break;
                case ConsoleKey.Escape: w.Step = "ekstra"; break;
            }
        }
        else if (Ps.Eq(w.Step, "bitti"))
        {
            switch (k.Key)
            {
                case ConsoleKey.Enter:
                    DropTemp(w);
                    if (Ps.Eq(w.Mode, "guncelle") && w.Server != null) { var us = w.Server; Wiz = null; EnterServer(us); }
                    else if (Servers.Count > 0) { var srv = Servers[Servers.Count - 1]; Wiz = null; EnterServer(srv); }
                    break;
                case ConsoleKey.Escape: DropTemp(w); Wiz = null; Screen = "home"; ResetFrame(); break;
            }
        }
        else if (Ps.Eq(w.Step, "hata"))
        {
            if (k.Key == ConsoleKey.Enter || k.Key == ConsoleKey.Escape) { DropTemp(w); Wiz = null; Screen = "home"; ResetFrame(); }
        }
    }
}
