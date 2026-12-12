// =====================================================================
//  SyHost - otomatik güncelleme: arka plan kontrolü, ana menü satırı, Ayarlar satırı (yalnızca Modern)
//  Çekirdek (indir, doğrula, yer değiştir): Core/Updater.cs
//  Kip (Ayarlar > Güncelleme): otomatik (varsayılan) = indir, bir sonraki açılışta kur;
//                              sor = yalnızca haber ver, Enter ile indir ve kur; kapalı = hiç bakma.
//  Bir sunucu açıkken ya da kurulum sürerken hiçbir şey yeniden başlamaz.
// =====================================================================
namespace SyHost;

sealed partial class App
{
    string SelfState = "";            // "" | kontrol | var | iniyor | hazir | hata
    string SelfVer, SelfErr;
    long SelfGot, SelfTotal;
    UpdateRelease SelfRel;
    Task SelfTask;
    DateTime SelfNext = DateTime.MinValue;
    /// <summary>Modern'e özel ekranlar (güncelleme, eklentiler, MCP). Kare testinde gizli: iki sürümün karşılaştırması bozulmasın;
    /// Modern'e özel kare denetimi için SYHOST_SHOW_SELF=1.</summary>
    public bool ShowSelf => !TestMode || Environment.GetEnvironmentVariable("SYHOST_SHOW_SELF") == "1";
    public bool SwapOnExit;          // kapanırken SyHost.exe.new yerine konur (Program.Main)

    public string SelfMode => Cfg.guncelleme is "sor" or "kapali" ? Cfg.guncelleme : "otomatik";

    string SelfModeLabel() => SelfMode switch { "sor" => Lang.L("sor"), "kapali" => Lang.L("kapalı"), _ => Lang.L("otomatik") };

    /// <summary>Ana menü ve Ayarlar için: indirilmiş ya da çıkmış yeni sürüm var mı?</summary>
    bool ServerBusy() => (S != null && S.Running) || Wiz?.Job != null;

    // Açılıştan 5 sn sonra, sonra 6 saatte bir (hata olursa 1 saat sonra)
    void PollSelfUpdate(DateTime now)
    {
        if (TestMode || (SelfTask != null && !SelfTask.IsCompleted)) return;
        if (SelfNext == DateTime.MinValue) SelfNext = now.AddSeconds(5);
        if (SelfMode == "kapali" || SelfState is "hazir" || now < SelfNext) return;
        StartSelfCheck(false);
    }

    /// <summary>manual: Ayarlar'da Enter ("şimdi bak"), kipten bağımsız; apply: bulursa hemen indir ve kur.</summary>
    void StartSelfCheck(bool manual, bool apply = false)
    {
        if (SelfTask != null && !SelfTask.IsCompleted) return;
        SelfNext = DateTime.Now.AddHours(6);
        if (SelfState != "var") SelfState = "kontrol";
        SelfErr = null;
        SelfTask = Task.Run(() =>
        {
            try
            {
                SelfRel ??= Updater.Check(VersionText);
                if (SelfRel == null) { SelfState = manual ? "yok" : ""; Dirty = true; return; }
                SelfVer = SelfRel.Version;
                SelfState = "var"; Dirty = true;
                if (SelfMode == "otomatik" || apply) SelfDownload(apply);
            }
            catch (UpdateError ex) { SelfState = "hata"; SelfErr = ex.Message; SelfNext = DateTime.Now.AddHours(1); SelfRel = null; Dirty = true; }
            catch (Exception ex) { SelfState = "hata"; SelfErr = ex.Message; SelfNext = DateTime.Now.AddHours(1); SelfRel = null; Dirty = true; }
        });
    }

    void SelfDownload(bool thenApply)
    {
        SelfState = "iniyor"; SelfGot = 0; SelfTotal = SelfRel.Size; Dirty = true;
        long last = 0;
        Updater.Download(SelfRel, ExePath, VersionText, (g, t) => { SelfGot = g; SelfTotal = t; if (g - last > 400_000) { last = g; Dirty = true; } });
        SelfState = "hazir"; Dirty = true;
        if (thenApply) SelfApply();
    }

    /// <summary>Hazır güncellemeyi şimdi kur: SyHost kapanır, yeni exe yerine konur ve açılır.</summary>
    void SelfApply()
    {
        if (ServerBusy()) { SetNote = Lang.L("Sunucu açıkken ya da kurulum sürerken güncellenmez. Önce sunucuyu kapat."); SetNoteCol = c.yellow; return; }
        SwapOnExit = true; Quit = true; Dirty = true;
    }

    /// <summary>Ana menüde başlığın altındaki tek satır; yeni sürüm yoksa boş.</summary>
    string SelfUpdateLine()
    {
        switch (SelfState)
        {
            case "hazir": return "  " + c.green + "▲ " + R + c.text + Lang.L("SyHost {0} indirildi · bir sonraki açılışta kurulur", SelfVer) + R + c.dim + Lang.L("  (Ayarlar → Güncelleme)") + R;
            case "iniyor": return "  " + c.yellow + "▲ " + R + c.text + Lang.L("SyHost {0} indiriliyor... %{1}", SelfVer, SelfTotal > 0 ? (int)(SelfGot * 100 / SelfTotal) : 0) + R;
            case "var": return "  " + c.yellow + "▲ " + R + c.text + Lang.L("SyHost {0} çıktı", SelfVer) + R + c.dim + Lang.L(" · Ayarlar → Güncelleme'den kur") + R;
            default: return "";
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
        SetNote = null;
    }

    void SelfUpdateEnter()
    {
        switch (SelfState)
        {
            case "hazir": SelfApply(); return;
            case "var": StartSelfCheck(true, true); return;
            case "iniyor": case "kontrol": return;
            case "hata": SetNote = Lang.L("Kontrol edilemedi: {0}", SelfErr); SetNoteCol = c.red; SelfRel = null; StartSelfCheck(true); return;
            default: StartSelfCheck(true); SetNote = Lang.L("GitHub'daki son sürüme bakılıyor..."); SetNoteCol = c.dim; return;
        }
    }
}
