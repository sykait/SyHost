// =====================================================================
//  SyHost - MCP ekranı (ana menüde M; yalnızca Modern)
//  Sunucuyu aç/kapat (S), araçları tek tek aç/kapat (Space), katmanları süz (Ctrl+1/2/3),
//  token'ı göster (T), bağlantı komutunu kopyala (C), token'ı yenile (R). Altta son çağrılar görünür.
// =====================================================================
namespace SyHost;

sealed partial class App
{
    int McpSel, McpTierMask = 7;       // 1 Okuma, 2 Yazma, 4 Tehlikeli (yalnızca listeyi süzer)
    bool McpShowToken;
    string McpNote, McpNoteCol;

    void OpenMcp() { McpReg ??= BuildMcpTools(); McpSel = 0; McpShowToken = false; McpNote = null; Screen = "mcp"; ResetFrame(); }

    string McpUrl => "http://127.0.0.1:" + McpPort + "/mcp";
    string McpCommand => "claude mcp add --transport http --scope user syhost " + McpUrl + " --header \"Authorization: Bearer " + (McpToken ?? "<token>") + "\"";

    List<(McpTool Tool, Func<McpArgs, string> Fn)> McpVisible() => (McpReg ??= BuildMcpTools()).FindAll(x => (McpTierMask & (1 << (int)x.Tool.Tier)) != 0);

    static string TierName(McpTier t) => t switch { McpTier.Read => "Okuma", McpTier.Write => "Yazma", _ => "Tehlikeli" };

    string McpTierBar()
    {
        string One(McpTier t, string onCol)
        {
            bool on = (McpTierMask & (1 << (int)t)) != 0;
            int total = McpReg.Count(x => x.Tool.Tier == t), open = McpReg.Count(x => x.Tool.Tier == t && McpToolOn(x.Tool));
            return c.dark + "[" + R + (on ? onCol + "●" : c.dark + "○") + " " + (on ? c.text : c.dim) + Lang.L(TierName(t)) + " " + open + "/" + total + R + c.dark + "]" + R;
        }
        return " " + One(McpTier.Read, c.green) + " " + One(McpTier.Write, c.yellow) + " " + One(McpTier.Danger, c.red);
    }

    List<string> RenderMcp(int W, int H)
    {
        McpReg ??= BuildMcpTools();
        var rows = new List<string> { "", "  " + Bo + c.brass + Lang.L("MCP SUNUCUSU") + R + "   " + VersionLine() };
        string state = McpOn ? c.green + "● " + Lang.L("açık") + R + "  " + c.cyan + McpUrl + R : c.dim + "○ " + Lang.L("kapalı") + R;
        rows.Add("  " + c.soft + PadV(Lang.L("Durum"), 8) + R + state);
        string tok = McpToken == null ? c.dim + Lang.L("henüz yok (sunucu ilk açılınca oluşur)") : McpShowToken ? c.text + McpToken : c.dim + new string('●', 16) + "  " + Lang.L("(T: göster)");
        rows.Add("  " + c.soft + PadV("Token", 8) + R + tok + R);
        if (McpErr != null) rows.Add("  " + c.red + Lang.L("Açılamadı: {0}", McpErr) + R);
        rows.Add(McpTierBar());
        rows.Add("");
        var vis = McpVisible();
        McpSel = Math.Max(0, Math.Min(McpSel, vis.Count - 1));
        var act = McpRecent(4);
        int tail = 4 + (act.Length > 0 ? act.Length + 1 : 1) + (McpNote != null ? 2 : 0);
        int avail = Math.Max(3, H - rows.Count - 3 - tail - 2);
        int start = vis.Count <= avail ? 0 : Math.Max(0, Math.Min(McpSel - avail / 2, vis.Count - avail));
        if (vis.Count == 0) rows.Add("  " + c.dim + Lang.L("Bu katmanlar kapalı. Ctrl+1 / Ctrl+2 / Ctrl+3 ile aç.") + R);
        for (int i = start; i < Math.Min(vis.Count, start + avail); i++)
        {
            McpTool t = vis[i].Tool;
            bool sel = i == McpSel, on = McpToolOn(t);
            string tier = t.Tier == McpTier.Read ? c.green + "▪" : t.Tier == McpTier.Write ? c.yellow + "▪" : c.red + "▪";
            string desc = t.Desc.Length > 60 ? t.Desc.Substring(0, 59) + "…" : t.Desc;
            string line = "  " + (sel ? c.brass + Bo + "❯" : " ") + R + " " + tier + R + " " + (sel ? Bo + c.text : c.soft) + PadV(t.Name, 26) + R + (on ? c.green + "● " + Lang.L("açık") : c.dim + "○ " + Lang.L("kapalı")) + R + "  " + c.dim + (W >= 110 ? desc : "") + R;
            rows.Add(sel ? SelLine(line, W) : line);
        }
        if (start + avail < vis.Count || start > 0) rows.Add("  " + c.dim + (start > 0 ? "▲ " : "") + (start + avail < vis.Count ? "▼ " : "") + Lang.L("{0} araç", vis.Count) + R);
        rows.Add("");
        rows.Add(Rule(Lang.L("SON ÇAĞRILAR"), W));
        if (act.Length == 0) rows.Add("  " + c.dim + Lang.L("Henüz çağrı yok.") + R);
        foreach (McpAct x in act)
            rows.Add("  " + c.dim + x.At.ToString("HH:mm:ss") + R + " " + (x.Result == "ok" ? c.green + "✓" : c.yellow + "✗") + R + " " + c.text + PadV(x.Tool, 24) + R + c.dim + PadV(x.Result, 8) + x.Ms + " ms  " + (x.Brief.Length > 40 ? x.Brief.Substring(0, 40) + "…" : x.Brief) + R);
        if (McpNote != null) { rows.Add(""); rows.Add("  " + McpNoteCol + McpNote + R); }
        while (rows.Count < H - 2) rows.Add("");
        UpdateSky(W, H, 0.07, 1, false, 0.75);
        for (int r1 = 0; r1 < rows.Count; r1++) if (rows[r1] == "") rows[r1] = SkySeg(r1, 0, W);
        rows.Add(c.dark + new string('─', W) + R);
        rows.Add(" " + Key("↑↓", Lang.L("seç")) + Key("Space", Lang.L("aç/kapat")) + Key("S", McpOn ? Lang.L("sunucuyu kapat") : Lang.L("sunucuyu aç")) + Key("T", Lang.L("token")) + Key("C", Lang.L("komutu kopyala")) + Key("R", Lang.L("token yenile")) + Key("Ctrl+1/2/3", Lang.L("katman")) + Key("Esc", Lang.L("geri")));
        return rows;
    }

    void HandleMcpKey(ConsoleKeyInfo k, bool ctrl)
    {
        var vis = McpVisible();
        McpNote = null;
        if (ctrl && k.Key is ConsoleKey.D1 or ConsoleKey.D2 or ConsoleKey.D3) { McpTierMask ^= 1 << (k.Key - ConsoleKey.D1); McpSel = 0; return; }
        switch (k.Key)
        {
            case ConsoleKey.UpArrow: if (vis.Count > 0) McpSel = (McpSel + vis.Count - 1) % vis.Count; return;
            case ConsoleKey.DownArrow: if (vis.Count > 0) McpSel = (McpSel + 1) % vis.Count; return;
            case ConsoleKey.Escape: Screen = "home"; ResetFrame(); return;
            case ConsoleKey.Spacebar: case ConsoleKey.Enter:
                if (vis.Count == 0) return;
                McpTool t = vis[Math.Min(McpSel, vis.Count - 1)].Tool;
                McpModes[t.Name] = !McpToolOn(t); McpSave();
                if (t.Tier == McpTier.Danger && McpModes[t.Name]) { McpNote = Lang.L("Tehlikeli araç açıldı: {0}. Yapay zekâ bunu onaysız çalıştırabilir.", t.Name); McpNoteCol = c.yellow; }
                return;
        }
        if (ctrl) return;
        switch (LetterKey(k))
        {
            case ConsoleKey.S:
                if (TestMode) McpTestOn = !McpTestOn;   // kare testinde gerçek bağlantı noktası açılmaz
                else if (McpOn) { McpStop(); McpEnabled = false; McpSave(); } else McpStart();
                if (McpErr != null) { McpNote = null; }
                return;
            case ConsoleKey.T: McpShowToken = !McpShowToken; return;
            case ConsoleKey.C:
                if (McpToken == null) { McpNote = Lang.L("Önce MCP sunucusunu aç (S)."); McpNoteCol = c.yellow; return; }
                if (TestMode || Clipboard.SetText(McpCommand, Native.Hwnd)) { McpNote = Lang.L("Bağlantı komutu panoya kopyalandı (token içerir; kimseyle paylaşma)."); McpNoteCol = c.green; }
                return;
            case ConsoleKey.R:
                McpToken = McpServer.NewToken(); McpSave();
                if (McpOn) McpStart();
                McpNote = Lang.L("Yeni token oluşturuldu. Eski token artık çalışmaz."); McpNoteCol = c.green;
                return;
        }
    }
}
