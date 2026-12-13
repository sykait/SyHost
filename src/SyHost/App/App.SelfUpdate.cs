// =====================================================================
//  SyHost - otomatik güncelleme: arka plan kontrolü, bildirim, yama notları, kendiliğinden yeniden başlatma (yalnızca Modern)
//  Çekirdek (indir, doğrula, yer değiştir): Core/Updater.cs
//  Kip (Ayarlar > Güncelleme): otomatik (varsayılan) = 5 dakikada bir bakar, indirir, doğrular; sunucu kapalı ve kurulum yokken
//                              15 sn sonra kendini kapatıp yeni sürümle açar. sor = yalnızca haber ver, Enter ile kur; kapalı = hiç bakma.
//  Bir sunucu açıkken ya da kurulum sürerken hiçbir şey yeniden başlamaz; ekran "sunucuyu kapat" der.
//  Güncelleme indirilince başarım tarzı bildirim ("Yeni yama notları! v1.3.9"); W ile notlar okunur.
//  Her adım Data\guncelleme.log'a yazılır (sorun olursa nedeni görünür).
// =====================================================================
namespace SyHost;

sealed partial class App
{
    string SelfState = "";            // "" | kontrol | var | iniyor | hazir | hata | yok
    string SelfVer, SelfErr;
    long SelfGot, SelfTotal;
    UpdateRelease SelfRel;
    Task SelfTask;
    DateTime SelfNext = DateTime.MinValue;
    int SelfFails;
    /// <summary>Yeni sürümün (ya da az önce kurulanın) sürüm notları; yoksa null.</summary>
    string SelfNotes, SelfNotesVer;
    /// <summary>Başarım bildirimi: ne zaman başladı (T()), hangi sürüm, "güncellendi" mi ("hazır" değil).</summary>
    double ToastAt = -1000; string ToastVer; bool ToastDone;
    DateTime? SelfApplyAt; bool SelfDefer;
    bool SelfBusyNoted;
    /// <summary>Modern'e özel ekranlar (güncelleme, eklentiler, MCP). Kare testinde gizli: iki sürümün karşılaştırması bozulmasın;
    /// Modern'e özel kare denetimi için SYHOST_SHOW_SELF=1.</summary>
    public bool ShowSelf => !TestMode || Environment.GetEnvironmentVariable("SYHOST_SHOW_SELF") == "1";
    public bool SwapOnExit;          // kapanırken SyHost.exe.new yerine konur (Program.Main)

    public const int SelfEverySec = 300;   // yeni sürüm bu aralıkla aranır (ETag sayesinde sınıra sayılmaz)
    public const int SelfApplyAfterSec = 15;

    public string SelfMode => Cfg.guncelleme is "sor" or "kapali" ? Cfg.guncelleme : "otomatik";

    string SelfModeLabel() => SelfMode switch { "sor" => Lang.L("sor"), "kapali" => Lang.L("kapalı"), _ => Lang.L("otomatik") };

    /// <summary>Ana menü ve Ayarlar için: indirilmiş ya da çıkmış yeni sürüm var mı?</summary>
    bool ServerBusy() => (S != null && S.Running) || Wiz?.Job != null;

    void SelfLog(string msg)
    {
        if (TestMode) return;
        try
        {
            string f = Path.Combine(Data, "guncelleme.log");
            if (File.Exists(f) && new FileInfo(f).Length > 200_000) File.Delete(f);
            File.AppendAllText(f, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + msg + Environment.NewLine, Json.Utf8NoBom);
        }
        catch { }
    }

    /// <summary>Açılışta: önceki oturumda kurulan sürümün notları varsa "güncellendi" bildirimini göster.</summary>
    void SelfStartup()
    {
        if (TestMode) return;
        var ap = Updater.TakeApplied(ExePath);
        if (ap == null) return;
        if (Updater.ParseVersion(ap.Value.Version) == null || ap.Value.Version != VersionText) return;
        SelfNotes = ap.Value.Notes; SelfNotesVer = ap.Value.Version;
        ToastAt = T(); ToastVer = ap.Value.Version; ToastDone = true;
        SelfLog("güncellendi: " + VersionText);
    }

    // Açılıştan 5 sn sonra, sonra 5 dakikada bir (hata olursa 5, 10, 30 dakika sonra)
    void PollSelfUpdate(DateTime now)
    {
        if (TestMode) return;
        SelfAutoApplyTick(now);
        if (SelfTask != null && !SelfTask.IsCompleted) return;
        if (SelfNext == DateTime.MinValue) SelfNext = now.AddSeconds(5);
        if (SelfMode == "kapali" || now < SelfNext) return;
        StartSelfCheck(false);
    }

    /// <summary>manual: Ayarlar'da Enter ("şimdi bak"), kipten bağımsız; apply: bulursa hemen indir ve kur.</summary>
    void StartSelfCheck(bool manual, bool apply = false)
    {
        if (SelfTask != null && !SelfTask.IsCompleted) return;
        SelfNext = DateTime.Now.AddSeconds(SelfEverySec);
        if (SelfState is not ("var" or "hazir" or "iniyor")) SelfState = "kontrol";
        SelfErr = null;
        SelfTask = Task.Run(() =>
        {
            try
            {
                UpdateRelease rel = Updater.Check(VersionText);
                SelfFails = 0;
                if (rel == null)
                {
                    if (SelfState is not ("var" or "hazir" or "iniyor")) SelfState = manual ? "yok" : "";
                    Dirty = true; return;
                }
                if (SelfState == "hazir" && rel.Version == SelfVer) { Dirty = true; return; }   // zaten indirildi
                SelfRel = rel; SelfVer = rel.Version;
                SelfState = "var"; Dirty = true;
                SelfLog("yeni sürüm bulundu: " + rel.Version + " (şimdiki " + VersionText + ", kip " + SelfMode + ")");
                if (SelfMode == "otomatik" || apply) SelfDownload(apply);
            }
            catch (Exception ex)
            {
                SelfState = "hata"; SelfErr = ex.Message; SelfRel = null; Dirty = true;
                SelfFails++;
                SelfNext = DateTime.Now.AddSeconds(SelfFails <= 1 ? 300 : SelfFails == 2 ? 600 : 1800);
                SelfLog("HATA: " + ex.Message + " (yeniden denenecek: " + SelfNext.ToString("HH:mm:ss") + ")");
            }
        });
    }

    void SelfDownload(bool thenApply)
    {
        SelfState = "iniyor"; SelfGot = 0; SelfTotal = SelfRel.Size; Dirty = true;
        long last = 0;
        Updater.Download(SelfRel, ExePath, VersionText, (g, t) => { SelfGot = g; SelfTotal = t; if (g - last > 400_000) { last = g; Dirty = true; } });
        SelfNotes = SelfRel.Notes; SelfNotesVer = SelfRel.Version;
        SelfState = "hazir"; Dirty = true;
        SelfApplyAt = null; SelfDefer = false; SelfBusyNoted = false;
        ToastAt = T(); ToastVer = SelfRel.Version; ToastDone = false;
        SelfLog("indirildi ve doğrulandı: " + SelfRel.Version);
        try { Tray.Balloon(Lang.L("Yeni yama notları! v{0}", SelfRel.Version), Lang.L("SyHost güncellemesi hazır.")); } catch { }
        if (thenApply) SelfApply();
    }

    /// <summary>Hazır güncellemeyi şimdi kur: SyHost kapanır, yeni exe yerine konur ve açılır.</summary>
    void SelfApply()
    {
        if (ServerBusy()) { SetNote = Lang.L("Sunucu açıkken ya da kurulum sürerken güncellenmez. Önce sunucuyu kapat."); SetNoteCol = c.yellow; return; }
        SelfLog("kuruluyor: " + SelfVer);
        SwapOnExit = true; Quit = true; Dirty = true;
    }

    /// <summary>Otomatik kipte: indirilen güncelleme, sunucu kapalı ve kurulum yokken kısa bir geri sayımdan sonra kendiliğinden kurulur.</summary>
    void SelfAutoApplyTick(DateTime now)
    {
        if (SelfState != "hazir" || SelfMode != "otomatik" || SelfDefer || Quit) { SelfApplyAt = null; return; }
        bool where = Screen == "home" || Screen == "splash" || (Screen == "server" && Mode == "log" && AutoRestartAt == null && BackupStage == null);
        if (ServerBusy())
        {
            SelfApplyAt = null;
            if (!SelfBusyNoted) { SelfBusyNoted = true; SelfLog("sunucu açık: güncelleme sunucu kapanınca kurulacak"); try { Tray.Balloon(Lang.L("Yeni yama notları! v{0}", SelfVer), Lang.L("Güncellemek için sunucuyu kapat.")); } catch { } }
            return;
        }
        if (!where || Screen == "notes") { SelfApplyAt = null; return; }
        if (SelfApplyAt == null) SelfApplyAt = now.AddSeconds(Native.Visible ? SelfApplyAfterSec : 3);
        if (now >= SelfApplyAt) SelfApply();
    }

    int SelfApplyLeft() => SelfApplyAt == null ? -1 : Math.Max(0, (int)Math.Ceiling((SelfApplyAt.Value - Now()).TotalSeconds));

    /// <summary>Ana menüde başlığın altındaki tek satır; yeni sürüm yoksa boş.</summary>
    string SelfUpdateLine()
    {
        string read = SelfNotes != null ? c.dim + "  " + R + Key("W", Lang.L("yama notları")) : "";
        switch (SelfState)
        {
            case "hazir":
                if (ServerBusy()) return "  " + c.yellow + "▲ " + R + c.text + Lang.L("SyHost {0} hazır", SelfVer) + R + c.dim + Lang.L(" · kurmak için sunucuyu kapat") + R + read;
                if (SelfMode == "otomatik" && SelfApplyAt != null && !SelfDefer) return "  " + c.green + "▲ " + R + c.text + Lang.L("SyHost {0} kuruluyor · {1} sn", SelfVer, SelfApplyLeft()) + R + c.dim + Lang.L(" · Esc: sonra") + R + read;
                return "  " + c.green + "▲ " + R + c.text + Lang.L("SyHost {0} indirildi", SelfVer) + R + c.dim + (SelfMode == "otomatik" ? Lang.L(" · bir sonraki açılışta kurulur") : Lang.L(" · Ayarlar → Güncelleme'den kur")) + R + read;
            case "iniyor": return "  " + c.yellow + "▲ " + R + c.text + Lang.L("SyHost {0} indiriliyor... %{1}", SelfVer, SelfTotal > 0 ? (int)(SelfGot * 100 / SelfTotal) : 0) + R;
            case "var": return "  " + c.yellow + "▲ " + R + c.text + Lang.L("SyHost {0} çıktı", SelfVer) + R + c.dim + Lang.L(" · Ayarlar → Güncelleme'den kur") + R + read;
            default:
                if (SelfNotes != null && ToastDone) return "  " + c.green + "✓ " + R + c.text + Lang.L("SyHost {0} kuruldu", SelfNotesVer) + R + read;
                return "";
        }
    }

    string SelfUpdateValue()
    {
        string v = c.text + SelfModeLabel() + R + c.dark + "   ‹ ›" + R;
        switch (SelfState)
        {
            case "hazir": return v + "  " + c.green + Lang.L("▲ {0} hazır", SelfVer) + R;
            case "iniyor": return v + "  " + c.yellow + Lang.L("▲ {0} iniyor", SelfVer) + R;
            case "var": return v + "  " + c.yellow + Lang.L("▲ {0} çıktı", SelfVer) + R;
            case "kontrol": return v + "  " + c.dim + Lang.L("bakılıyor...") + R;
            case "yok": return v + "  " + c.dim + Lang.L("güncel") + R;
            case "hata": return v + "  " + c.red + Lang.L("kontrol edilemedi") + R;
            default: return v;
        }
    }

    void SelfUpdateAdjust(int d)
    {
        string[] modes = { "otomatik", "sor", "kapali" };
        int i = (Array.IndexOf(modes, SelfMode) + d + modes.Length) % modes.Length;
        Cfg.guncelleme = modes[i]; SaveConfig();
        if (modes[i] != "kapali") SelfNext = DateTime.MinValue;
        SelfApplyAt = null; SelfDefer = false;
        SetNote = null;
    }

    void SelfUpdateEnter()
    {
        switch (SelfState)
        {
            case "hazir": SelfApply(); return;
            case "var": StartSelfCheck(true, true); return;
            case "iniyor": case "kontrol": return;
            case "hata": SetNote = Lang.L("Kontrol edilemedi: {0}", SelfErr); SetNoteCol = c.red; StartSelfCheck(true); return;
            default: StartSelfCheck(true); SetNote = Lang.L("GitHub'daki son sürüme bakılıyor..."); SetNoteCol = c.dim; return;
        }
    }

    // ---------- Başarım bildirimi ----------
    /// <summary>Sağ üstte kayarak giren kutu: "★ Yeni yama notları! v1.3.9". 9 sn görünür, sonra kayarak çıkar.</summary>
    void ApplyToast(string[] frame, int W)
    {
        if (ToastVer == null || frame.Length < 6 || W < 50) return;
        double age = T() - ToastAt;
        const double In = 0.45, Stay = 9.0, Out = 0.5;
        if (age < 0 || age > Stay + Out) return;
        string title = ToastDone ? Lang.L("Güncellendi!") : Lang.L("Yeni yama notları!");
        string l2 = ToastDone ? "v" + ToastVer + (SelfNotes != null ? "  ·  " + Lang.L("W: oku") : "") : "v" + ToastVer + (SelfNotes != null ? "  ·  " + Lang.L("W: oku") : "");
        string l3 = ToastDone ? "" : SelfState == "hazir" ? (ServerBusy() ? Lang.L("sunucuyu kapat, kurulsun") : SelfApplyAt != null && !SelfDefer ? Lang.L("{0} sn sonra kurulur · Esc", SelfApplyLeft()) : Lang.L("indirildi")) : Lang.L("indiriliyor...");
        int inner = Math.Min(Math.Max(Math.Max(VLen(title) + 4, VLen(l2) + 3), VLen(l3) + 3), Math.Max(24, W / 2 - 4));
        inner = Math.Max(inner, 28);
        int boxW = inner + 2;
        double slide = age < In ? 1 - (age / In) : age > Stay ? (age - Stay) / Out : 0;
        slide = slide * slide * (age < In ? 1 : 1);
        int off = (int)Math.Round(slide * (boxW + 2));
        int left = W - boxW - 1 + off;
        if (left >= W - 1) return;
        double glow = (Math.Sin(age * 4) + 1) / 2;
        string bc = $"{E}[38;2;{(int)(200 + 55 * glow)};{(int)(150 + 70 * glow)};{(int)(60 + 60 * glow)}m";
        string star = bc + Bo + "★" + R;
        var box = new List<string>
        {
            bc + "╭" + new string('─', inner) + "╮" + R,
            bc + "│" + R + " " + star + " " + Bo + c.text + PadV(title, inner - 4) + R + " " + bc + "│" + R,
            bc + "│" + R + "   " + c.soft + PadV(l2, inner - 3) + R + bc + "│" + R,
        };
        if (l3.Length > 0) box.Add(bc + "│" + R + "   " + c.dim + PadV(l3, inner - 3) + R + bc + "│" + R);
        box.Add(bc + "╰" + new string('─', inner) + "╯" + R);
        for (int i = 0; i < box.Count && 1 + i < frame.Length; i++)
        {
            string row = frame[1 + i];
            int vis = W - left;
            string line = box[i];
            if (off > 0) line = Cut(line, Math.Max(0, vis));   // kutu sağdan içeri kayarken kenardan taşan kısım kesilir
            frame[1 + i] = Cut(row, left) + R + line + R;
            int fl = VLen(frame[1 + i]);
            if (fl < W) frame[1 + i] += Ps.Rep(" ", W - fl);
        }
    }

    // ---------- Yama notları ekranı ----------
    int NotesScroll; string NotesReturn = "home";

    bool CanOpenNotes() => SelfNotes != null && (Screen == "home" || Screen == "server" || Screen == "settings");

    void OpenNotes()
    {
        NotesReturn = Screen; NotesScroll = 0; Screen = "notes"; ResetFrame();
    }

    List<string> NotesLines(int w)
    {
        var res = new List<string>();
        foreach (string l in Updater.PatchNotes(SelfNotes))
        {
            if (l.Length == 0) { res.Add(""); continue; }
            if (l.StartsWith("# ", StringComparison.Ordinal)) { if (res.Count > 0) res.Add(""); res.Add(Bo + c.brass + l.Substring(2) + R); continue; }
            bool bullet = l.StartsWith("• ", StringComparison.Ordinal);
            var wr = WordWrap(bullet ? l.Substring(2) : l, w - 4);
            for (int i = 0; i < wr.Count; i++) res.Add((bullet ? (i == 0 ? c.brass + "• " + R : "  ") : "") + c.text + wr[i] + R);
        }
        return res;
    }

    List<string> RenderNotes(int W, int H)
    {
        var rows = new List<string> { "", "  " + Bo + c.brass + Lang.L("YAMA NOTLARI") + R + "  " + c.text + "v" + SelfNotesVer + R + "   " + VersionLine(), "" };
        var all = NotesLines(Math.Min(W - 6, 100));
        int avail = Math.Max(3, H - rows.Count - 3);
        NotesScroll = Math.Clamp(NotesScroll, 0, Math.Max(0, all.Count - avail));
        for (int i = NotesScroll; i < Math.Min(all.Count, NotesScroll + avail); i++) rows.Add("   " + all[i]);
        if (all.Count == 0) rows.Add("   " + c.dim + Lang.L("Bu sürümde not yok.") + R);
        if (all.Count > avail) rows.Add("  " + c.dim + (NotesScroll > 0 ? "▲ " : "") + (NotesScroll + avail < all.Count ? "▼ " : "") + R);
        while (rows.Count < H - 2) rows.Add("");
        UpdateSky(W, H, 0.07, 1, false, 0.75);
        for (int r1 = 0; r1 < rows.Count; r1++) if (rows[r1] == "") rows[r1] = SkySeg(r1, 0, W);
        rows.Add(c.dark + new string('─', W) + R);
        rows.Add(" " + Key("↑↓", Lang.L("kaydır")) + Key("PgUp PgDn", Lang.L("sayfa")) + Key("Esc", Lang.L("geri")));
        return rows;
    }

    void HandleNotesKey(ConsoleKeyInfo k)
    {
        switch (k.Key)
        {
            case ConsoleKey.UpArrow: NotesScroll = Math.Max(0, NotesScroll - 1); return;
            case ConsoleKey.DownArrow: NotesScroll++; return;
            case ConsoleKey.PageUp: NotesScroll = Math.Max(0, NotesScroll - 10); return;
            case ConsoleKey.PageDown: NotesScroll += 10; return;
            case ConsoleKey.Home: NotesScroll = 0; return;
            case ConsoleKey.End: NotesScroll = 9999; return;
            case ConsoleKey.Escape: case ConsoleKey.Backspace: case ConsoleKey.Enter:
                Screen = NotesReturn is "home" or "server" or "settings" ? NotesReturn : "home"; ResetFrame(); return;
        }
    }
}
