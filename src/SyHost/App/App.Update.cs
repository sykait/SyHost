// =====================================================================
//  SyHost - mod paketini güncelleme (sihirbazın "guncelle" modu)
//  Akış: ukontrol (Modrinth'te ara) → uonay (ne olacak) → uindir (yeni .mrpack) →
//  kurulum (yeni sürüm geçici klasöre kurulur, sonra yedek + yerleştirme) → bitti / hata.
//  Ortak kısım: legacy\src\SyHost.Packs.cs (PackTools). Terminal karşılığı: SyHost.ps1
//  Start-Update, Poll-Update, Handle-UpdateKey, Begin-UpdateInstall, Finish-Update, Render-Update.
// =====================================================================
namespace SyHost;

sealed partial class App
{
    /// <summary>Güncelleme ekranını aç (sunucu kapalıyken).</summary>
    void StartUpdate(ServerEntry srv)
    {
        if (srv == null) return;
        ResetFrame();
        var st = PackTools.ReadState(srv.klasor ?? "");
        Wiz = new WizardState
        {
            Mode = "guncelle", Step = "ukontrol", Server = srv, Name = srv.ad, OldVer = st?.Version,
            Check = TestMode ? null : PackTools.StartCheck(srv.klasor ?? ""), StartedAt = Now(),
        };
        Screen = "wizard";
    }

    // Kurulumdan sonraki adımların bilgileri (kur ve guncelle)
    PackPostArgs PostArgs(WizardState w)
    {
        var a = new PackPostArgs
        {
            Mode = w.Mode, Mrpack = w.Info.Path, Name = w.Info.Name, Version = w.Info.Version, Mc = w.Info.Mc, Loader = w.Info.Loader, LoaderVer = w.Info.LoaderVer,
        };
        if (Ps.Eq(w.Mode, "guncelle")) { a.ServerDir = w.Server.klasor; a.StagingDir = w.Staging; a.DeleteAfter = w.DlPath; }
        else
        {
            a.ServerDir = w.Target; a.WorldSrc = w.WorldSrc;
            a.Shaders = w.Shaders.ToArray(); a.Resources = w.Resources.ToArray();
        }
        return a;
    }

    void PollUpdate()
    {
        var w = Wiz;
        if (Ps.Eq(w.Step, "ukontrol") && w.Check != null && w.Check.Done)
        {
            w.CheckRes = w.Check.Result as PackCheck ?? new PackCheck { State = "hata" };
            if (w.Check.ErrorKey != null) w.Note = w.Check.ErrorArg == null ? Lang.L(w.Check.ErrorKey) : Lang.L(w.Check.ErrorKey, w.Check.ErrorArg);
            w.Step = "uonay";
        }
        else if (Ps.Eq(w.Step, "uindir") && w.Dl != null && w.Dl.Done)
        {
            if (w.Dl.ErrorKey != null) { UpdFail(w.Dl.ErrorArg == null ? Lang.L(w.Dl.ErrorKey) : Lang.L(w.Dl.ErrorKey, w.Dl.ErrorArg)); return; }
            BeginUpdateInstall(w.DlPath);
        }
    }

    // Kurulum başlamadan biten güncelleme: hata ekranı
    void UpdFail(string msg)
    {
        var w = Wiz;
        w.Sync = new InstallSync { Error = msg, Done = true };
        w.Step = "hata";
    }

    void HandleUpdateKey(ConsoleKeyInfo k)
    {
        var w = Wiz;
        if (Ps.Eq(w.Step, "ukontrol")) { if (k.Key == ConsoleKey.Escape) { Wiz = null; Screen = "home"; ResetFrame(); } return; }
        if (!Ps.Eq(w.Step, "uonay")) return;
        switch (LetterKey(k))
        {
            case ConsoleKey.Enter:
                if (w.CheckRes != null && w.CheckRes.State == "yeni" && !TestMode)
                {
                    w.DlPath = Path.Combine(w.Server.klasor, PackTools.StateDir, "indirilen.mrpack");
                    w.Dl = PackTools.StartDownload(w.CheckRes, w.DlPath);
                    w.Step = "uindir";
                }
                return;
            case ConsoleKey.D:
            {
                if (TestMode) return;
                string path = Native.PickFile(Lang.L("Yeni sürümün .mrpack dosyasını seç"), Lang.L("Modrinth paketi (*.mrpack)|*.mrpack"));
                ResetFrame();
                if (string.IsNullOrEmpty(path)) { w.Note = Lang.L("Dosya seçilmedi."); return; }
                w.DlPath = null;
                BeginUpdateInstall(path);
                return;
            }
            case ConsoleKey.Escape: Wiz = null; Screen = "home"; ResetFrame(); return;
        }
    }

    void BeginUpdateInstall(string path)
    {
        var w = Wiz;
        PackInfo info;
        try { info = ReadPack(path); }
        catch (Exception ex) { UpdFail(Lang.L("Paket okunamadı: {0}", ex.Message)); return; }
        if (Ps.Eq(info.Loader, "quilt")) { UpdFail(Lang.L("Quilt paketleri henüz desteklenmiyor (NeoForge, Forge, Fabric destekleniyor).")); return; }
        w.Info = info; w.NewVer = info.Version;
        w.Target = w.Server.klasor;
        w.Staging = Path.Combine(w.Server.klasor, PackTools.StateDir, "yeni");
        PackTools.TryDeleteDir(w.Staging);
        var sync = new InstallSync();
        foreach (string n in InstallStepNames(info)) sync.Steps.Add(new InstallStep { N = n, S = 0 });
        w.PostBase = sync.Steps.Count;
        foreach (string n in PackTools.PostStepKeys("guncelle", false, false)) sync.Steps.Add(new InstallStep { N = Lang.L(n), S = 0 });
        string staging = w.Staging, voiceHost = Cfg.playitKullan ? Cfg.sesAdresi : "", motd = w.Name + " | SyHost", data = Data;
        int maxPlayers = MaxPlayers;
        w.Sync = sync;
        w.Job = Task.Run(() => WizInstall(sync, info, staging, "", voiceHost, maxPlayers, motd, data));
        w.StartedAt = Now();
        w.Step = "kurulum";
    }

    void FinishUpdate(InstallResult res)
    {
        var w = Wiz;
        var srv = w.Server;
        if (res != null) { srv.mc = res.mc; srv.loader = res.loader; srv.loaderSurum = res.loaderSurum; srv.java = res.java; srv.baslat = res.baslat; }
        SaveServers();
        ModCountCache.Clear(); WorldSizeCache.Clear();
        w.Report = w.Post.Result as PackMergeReport;
        w.Step = "bitti";
    }

    List<string> RenderUpdate(int W, int H)
    {
        var rows = new List<string>();
        var wz = Wiz;
        var srv = wz.Server;
        rows.Add("");
        rows.Add("  " + Bo + c.brass + Lang.L("MOD PAKETİ GÜNCELLEME") + R + c.dim + "   " + srv?.ad + R);
        int cur = Ps.Eq(wz.Step, "ukontrol") ? 0 : Ps.In(wz.Step, "uonay", "uindir") ? 1 : 2;
        rows.Add(StepBar(new[] { Lang.L("Kontrol"), Lang.L("Onay"), Lang.L("Kurulum") }, cur, Ps.Eq(wz.Step, "bitti")));
        rows.Add("");
        rows.Add(Rule(Lang.L("SUNUCU"), W));
        rows.Add("  " + c.soft + Lang.L("Minecraft ") + R + c.text + srv?.mc + R + c.dark + "  ·  " + R + c.soft + Lang.L("Yükleyici ") + R + c.text + WizLoaderName(srv?.loader) + " " + srv?.loaderSurum + R
            + c.dark + "  ·  " + R + c.soft + Lang.L("Paket sürümü ") + R + c.text + (string.IsNullOrEmpty(wz.OldVer) ? Lang.L("bilinmiyor") : wz.OldVer) + R);
        rows.Add("");
        string step = wz.Step;
        if (Ps.Eq(step, "ukontrol"))
        {
            rows.Add(Rule(Lang.L("KONTROL"), W));
            rows.Add("");
            rows.Add("   " + c.brass + Spin() + R + " " + Shimmer(Lang.L("Modrinth'te yeni sürüm aranıyor…"), new[] { 229, 231, 235 }, new[] { 255, 70, 80 }));
            rows.Add("");
            rows.Add("  " + Key("Esc", Lang.L("geri")));
        }
        else if (Ps.Eq(step, "uonay"))
        {
            var r = wz.CheckRes ?? new PackCheck();
            rows.Add(Rule(Lang.L("SONUÇ"), W));
            rows.Add("");
            switch (r.State)
            {
                case "yeni": rows.Add("  " + Bo + c.green + Lang.L("Yeni sürüm var: {0} → {1}", r.Current, r.Latest) + R); break;
                case "guncel": rows.Add("  " + c.green + Lang.L("Zaten en yeni sürüm ({0}).", r.Current) + R); break;
                case "yok":
                    rows.Add("  " + c.yellow + Lang.L("Bu paket Modrinth'te bulunamadı.") + R);
                    rows.Add("  " + c.soft + Lang.L("Yeni sürümün .mrpack dosyası sende varsa D ile seçebilirsin.") + R);
                    break;
                case "bilgiyok":
                    rows.Add("  " + c.yellow + Lang.L("Bu sunucunun paket bilgisi yok (eski bir SyHost ile kuruldu).") + R);
                    rows.Add("  " + c.soft + Lang.L("Yeni .mrpack dosyasını D ile seç; sonraki güncellemeler kendiliğinden bulunur.") + R);
                    break;
                default: rows.Add("  " + c.red + Lang.L("Kontrol edilemedi: {0}", wz.Note ?? "?") + R); break;
            }
            if (r.State != "hata" && !string.IsNullOrEmpty(wz.Note)) rows.Add("  " + c.yellow + wz.Note + R);
            rows.Add("");
            rows.Add(Rule(Lang.L("NE OLACAK?"), W));
            rows.Add("");
            foreach (string t in new[]
            {
                Lang.L("Önce dünya, modlar ve ayarlar yedeklenir (yedekler klasörüne)."),
                Lang.L("Modlar ve mod yükleyici yeni sürümle değişir; senin eklediğin modlar kalır."),
                Lang.L("Değiştirmediğin ayar dosyaları güncellenir. Değiştirdiklerin korunur, yenisi yanına .yeni olarak konur."),
                Lang.L("Dünyan, server.properties, OP ve beyaz liste olduğu gibi kalır."),
            })
            {
                bool firstLine = true;
                foreach (string l in WordWrap(t, W - 10)) { rows.Add("   " + c.soft + (firstLine ? "• " : "  ") + l + R); firstLine = false; }
            }
            rows.Add("");
            rows.Add("  " + (r.State == "yeni" ? Pill("240;240;240", "18;18;20", "Enter") + c.text + Lang.L(" Güncelle   ") + R : "")
                + Pill("50;50;56", "235;235;235", "D") + c.text + Lang.L(" Dosyadan seç (.mrpack)   ") + R + Pill("50;50;56", "235;235;235", "Esc") + c.text + Lang.L(" Geri") + R);
        }
        else if (Ps.Eq(step, "uindir"))
        {
            int pct = wz.Dl?.Pct ?? 0;
            rows.Add(Rule(Lang.L("İNDİRME"), W));
            rows.Add("");
            rows.Add("   " + BarP(pct, 30) + " " + c.brass + Bo + "%" + pct + R + c.dim + "  " + wz.CheckRes?.FileName + R);
        }
        else WizStepsBlock(rows, W);
        while (rows.Count < H) rows.Add("");
        return rows;
    }
}
