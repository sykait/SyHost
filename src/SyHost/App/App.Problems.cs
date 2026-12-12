// =====================================================================
//  SyHost - uyarı ve hata ayrıntısı, süzgeç tuşları, küçük modda komut listesi
//  Terminal karşılığı: SyHost.ps1 Render-Problem, Render-CommandsMini, Toggle-Problem, Handle-FilterKey.
//  Mantık (sınıflandırma, süzgeç) iki sürümde ortak: legacy\src\SyHost.Console.cs
// =====================================================================
namespace SyHost;

sealed partial class App
{
    /// <summary>Ctrl+E / F8 (küçük mod): son uyarı ve hataların tam ayrıntısını aç ya da kapat.</summary>
    void ToggleProblem()
    {
        if (Mode == "hata") { Mode = ErrPrevMode == "hata" ? "log" : ErrPrevMode; return; }
        ErrPrevMode = Mode == "log" || Mode == "help" ? Mode : "log";
        ErrSel = 0; Mode = "hata";
    }

    /// <summary>Süzgeç tuşları: Ctrl+1/2/3 aç-kapa, F8 (büyük mod) hazır kombinasyonlar. Tuş işlendiyse true.</summary>
    bool HandleFilterKey(ConsoleKeyInfo k, bool ctrl)
    {
        if (ctrl && k.Key == ConsoleKey.E) { ToggleProblem(); return true; }
        int bit = 0;
        if (ctrl && k.Key == ConsoleKey.D1) bit = ConsoleView.Genel;
        else if (ctrl && k.Key == ConsoleKey.D2) bit = ConsoleView.Uyari;
        else if (ctrl && k.Key == ConsoleKey.D3) bit = ConsoleView.Hata;
        if (bit != 0) { FilterMask = ConsoleView.Toggle(FilterMask, bit); Scroll = 0; return true; }
        if (k.Key == ConsoleKey.F8)
        {
            if (UiMode == "kucuk") ToggleProblem();
            else { FilterMask = ConsoleView.Cycle(FilterMask); Scroll = 0; }
            return true;
        }
        return false;
    }

    /// <summary>Hata panelindeyken tuşlar: ← → kayıt değiştirir, Esc kapatır.</summary>
    bool HandleProblemKey(ConsoleKeyInfo k)
    {
        switch (k.Key)
        {
            case ConsoleKey.LeftArrow: case ConsoleKey.PageUp: ErrSel++; return true;
            case ConsoleKey.RightArrow: case ConsoleKey.PageDown: ErrSel = Math.Max(0, ErrSel - 1); return true;
            case ConsoleKey.Home: ErrSel = 0; return true;
            case ConsoleKey.Escape: ToggleProblem(); return true;
        }
        return false;
    }

    // ---------- Boşken kapat: kimse yokken ayarlanan süre dolunca sunucu kapanır (sunucu ayarı, F7) ----------
    // Terminal karşılığı: SyHost.ps1 Check-IdleClose
    void CheckIdleClose(DateTime now)
    {
        int idleMin = Cur?.bosKapat ?? 0;
        bool ok = idleMin > 0 && Status == "ACIK" && Players.Count == 0 && BackupStage == null && Mode != "closing";
        if (!ok) { IdleSince = null; IdleWarned = false; return; }
        if (IdleSince == null) IdleSince = now;
        double left = idleMin * 60 - (now - IdleSince.Value).TotalSeconds;
        if (left <= 0)
        {
            IdleSince = null; IdleWarned = false;
            AddLog("panel", Lang.L("{0} dk boyunca kimse girmedi, sunucu kapatılıyor. (Yeniden açmak için: {1})", idleMin, Cmd("baslat")));
            StopServer(null);
        }
        else if (left <= 60 && !IdleWarned && idleMin > 1)
        {
            IdleWarned = true;
            AddLog("panel", Lang.L("Kimse yok: 1 dk içinde sunucu kapanacak. Biri girerse iptal olur."));
        }
    }

    // ---------- Uyarı / hata ayrıntı paneli (büyük modda gövde, küçük modda olay alanının yerine) ----------
    List<string> RenderProblem(int W, int H)
    {
        var rows = new List<string>();
        var list = ProblemEntries();
        int tw = Math.Max(10, W - 4);
        if (list.Count == 0)
        {
            rows.Add("");
            rows.Add("  " + c.dim + Lang.L("Kayıtlı uyarı ya da hata yok.") + R);
        }
        else
        {
            ErrSel = Math.Max(0, Math.Min(ErrSel, list.Count - 1));
            LogEntry en = list[ErrSel];
            var bd = Badge[en.K];
            rows.Add(" " + bd.C1 + Bo + " " + bd.Label + R + c.dark + "  " + en.T + R + c.dim + "  " + (ErrSel + 1) + "/" + list.Count + (en.N > 1 ? "  ×" + en.N : "") + R);
            LogHint hint = LogDoctor.Explain(en.K, en.M);
            if (hint != null)
            {
                foreach (string l in ConsoleView.Wrap(Lang.L(hint.Title), tw)) rows.Add("  " + Bo + c.text + l + R);
                foreach (string l in ConsoleView.Wrap("└ " + Lang.L("Ne yapmalı: ") + Lang.L(hint.Tip), tw)) rows.Add("  " + c.brass + l + R);
            }
            rows.Add("  " + c.dark + "── " + R + c.dim + Lang.L("sunucunun yazdığı satır") + c.dark + " ──" + R);
            foreach (string l in ConsoleView.Wrap(en.M ?? "", tw)) rows.Add("  " + bd.C2 + l + R);
            if (en.D != null && en.D.Count > 0)
            {
                int shown = 0;
                foreach (string d in en.D)
                {
                    if (rows.Count >= H - 2) break;
                    foreach (string l in SplitByWidth(d.Replace("\t", "  "), tw)) { if (rows.Count < H - 2) rows.Add("  " + c.dim + l + R); }
                    shown++;
                }
                if (shown < en.D.Count) rows.Add("  " + c.dark + Lang.L("… {0} satır daha", en.D.Count - shown) + R);
            }
        }
        while (rows.Count > H - 1 && rows.Count > 0) rows.RemoveAt(rows.Count - 1);
        while (rows.Count < H - 1) rows.Add("");
        rows.Add("  " + Key("← →", Lang.L("önceki / sonraki")) + Key("Esc", Lang.L("kapat")));
        return rows;
    }

    // ---------- Küçük modda komut listesi: yalnızca komut ve kullanımı (açıklamalar büyük modda) ----------
    List<string> RenderCommandsMini(int W, int H)
    {
        var lines = new List<string>();
        foreach (CmdDef d in Cmds.All)
        {
            string left = " " + c.brass + d.Name(Lang.Code) + R;
            foreach (string u in d.Usage) left += " " + c.dim + Lang.L(u) + R;
            lines.Add(left);
        }
        int per = Math.Max(1, H - 2);
        int pages = Math.Max(1, (lines.Count + per - 1) / per);
        CmdPage = Math.Max(0, Math.Min(CmdPage, pages - 1));
        var rows = new List<string>();
        rows.Add(" " + Bo + c.brass + Lang.L("TÜM KOMUTLAR") + R + c.dim + "  " + (CmdPage + 1) + "/" + pages + R);
        for (int i = CmdPage * per; i < Math.Min(lines.Count, (CmdPage + 1) * per); i++) rows.Add(lines[i]);
        while (rows.Count < H - 1) rows.Add("");
        rows.Add(" " + Key("← →", Lang.L("sayfa")) + Key("Esc", Lang.L("kapat")));
        while (rows.Count > H) rows.RemoveAt(rows.Count - 1);
        return rows;
    }
}
