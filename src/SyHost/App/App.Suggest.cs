// =====================================================================
//  SyHost - komut önerileri (Tab), komutlar ekranı, gizli yazı tipi ve pencere konumu
//  Öneri mantığı iki sürümde ortak: legacy\src\SyHost.Commands.cs (Cmds).
//  Terminal karşılığı: SyHost.ps1 Get-CurSuggest, Move-Suggest, Get-CmdUsageLine,
//  Get-SuggestRows, Render-Commands, Get-CurrentFace, Apply-Font, Record-WinPos.
// =====================================================================
namespace SyHost;

sealed partial class App
{
    const string SugBg = "\u001b[48;2;28;28;32m";
    const int SugMax = 7;

    CmdSuggest CurSuggest(string text) => Cmds.Suggest(text, Lang.Code, Players.ToList(), PackKeys);

    /// <summary>↑ ↓: birden fazla öneri görünürken öneriyi seçer (geçmişte gezinmiyorken).</summary>
    bool MoveSuggest(int d)
    {
        if (HistIdx >= 0 || InputText.Length == 0) return false;
        CmdSuggest s = CurSuggest(InputText);
        if (s == null || s.Items.Count < 2) return false;
        int n = s.Items.Count;
        SugSel = (Math.Min(SugSel, n - 1) + d + n) % n;
        TabBase = null;
        return true;
    }

    /// <summary>"gamemode <mod> [oyuncu]": komutun adı ve çevrilmiş kullanımı.</summary>
    string CmdUsageLine(CmdDef d)
    {
        string t = d.Name(Lang.Code);
        foreach (string u in d.Usage) t += " " + Lang.L(u);
        return t;
    }

    /// <summary>Giriş satırının hemen üstünde görünen öneri kutusu (satırlar yukarıdan aşağıya).</summary>
    List<string> SuggestRows(int W, CmdSuggest s)
    {
        var rows = new List<string>();
        if (s == null) return rows;
        int n = s.Items.Count;
        int sel = n > 0 ? Math.Min(SugSel, n - 1) : 0;
        if (s.ArgMode)
        {
            CmdDef d = s.Cmd;
            string head = Bo + c.brass + d.Name(Lang.Code) + R;
            for (int j = 0; j < d.Usage.Length; j++) head += " " + (j == s.ArgIndex ? Bo + c.text : c.dim) + Lang.L(d.Usage[j]) + R;
            head += c.dark + "  ·  " + R + c.soft + Lang.L(d.Desc) + R;
            rows.Add(head);
        }
        // Küçük modda (54x15) kutu en çok 4 satır: kullanım + 3 öneri (ya da 3 öneri + "… n öneri daha")
        bool mini = UiMode == "kucuk";
        int sugMax = mini ? 3 : SugMax;
        int first = Math.Max(0, Math.Min(sel - (sugMax - 1), n - sugMax));
        int last = Math.Min(n, first + sugMax);
        for (int i = first; i < last; i++)
        {
            bool isSel = i == sel;
            string line = (isSel ? c.brass + Bo + "› " : "  ") + R + (isSel ? Bo + c.text : c.soft) + s.Items[i] + R;
            if (!s.ArgMode)
            {
                CmdDef d = s.Defs[i];
                foreach (string u in d.Usage) line += " " + c.dim + Lang.L(u) + R;
                line += c.dark + "  ·  " + R + c.dim + Lang.L(d.Desc) + R;
            }
            rows.Add(line);
        }
        if (n > last - first && (!mini || rows.Count < 4)) rows.Add(c.dark + Lang.L("  … {0} öneri daha (↑ ↓)", n - (last - first)) + R);
        if (rows.Count == 0) return rows;
        int boxW = 0;
        foreach (string r in rows) boxW = Math.Max(boxW, VLen(r));
        boxW = Math.Min(W - 4, boxW);
        var outRows = new List<string>();
        foreach (string r in rows)
        {
            int l = VLen(r);
            string body = l > boxW ? Cut(r, boxW) : r + Ps.Rep(" ", boxW - l);
            outRows.Add(" " + SugBg + " " + body.Replace(R, R + SugBg) + " " + R);
        }
        return outRows;
    }

    /// <summary>Giriş satırı için öneriler (büyük modda, konsol ya da yardım açıkken); yoksa null.</summary>
    CmdSuggest InputSuggest()
    {
        // Büyük modda konsol ya da yardım açıkken; küçük modda yalnızca konsol açıkken (3 öneri)
        if (!Ps.In(UiMode, "buyuk", "kucuk") || !Ps.In(Mode, "log", "help") || InputText.Length == 0) return null;
        if (UiMode == "kucuk" && Mode != "log") return null;
        CmdSuggest s = CurSuggest(InputText);
        if (s == null || (s.Items.Count == 0 && !s.ArgMode)) return null;
        return s;
    }

    // ---------- Komutlar ekranı ----------
    List<string> RenderCommands(int W, int H)
    {
        var lines = new List<string>();
        foreach (var (g, title) in new[] { ("syhost", "SyHost komutları"), ("kisa", "Kısa komutlar (oyuncu yazmazsan herkese)"), ("mc", "Minecraft komutları (başına / yaz)") })
        {
            if (lines.Count > 0) lines.Add("");
            lines.Add("  " + Bo + c.text + Lang.L(title) + R);
            foreach (CmdDef d in Cmds.All)
            {
                if (d.Group != g) continue;
                string left = "    " + c.brass + (g == "mc" ? "/" : "") + d.Name(Lang.Code) + R;
                foreach (string u in d.Usage) left += " " + c.dim + Lang.L(u) + R;
                lines.Add(left + Ps.Rep(" ", Math.Max(2, 40 - VLen(left))) + c.soft + Lang.L(d.Desc) + R);
            }
        }
        int per = Math.Max(1, H - 5);
        int pages = Math.Max(1, (lines.Count + per - 1) / per);
        CmdPage = Math.Min(CmdPage, pages - 1);
        var rows = new List<string>
        {
            "",
            "  " + Bo + c.brass + Lang.L("TÜM KOMUTLAR") + R + c.dim + Lang.L("   (Esc ile kapat · ← → sayfa · Tab ile tamamla)") + R,
            "",
        };
        for (int i = CmdPage * per; i < Math.Min(lines.Count, (CmdPage + 1) * per); i++) rows.Add(lines[i]);
        while (rows.Count < H - 1) rows.Add("");
        rows.Add("  " + c.dim + Lang.L("Sayfa {0}/{1}", CmdPage + 1, pages) + R);
        while (rows.Count > H && rows.Count > 0) rows.RemoveAt(rows.Count - 1);
        return rows;
    }

    /// <summary>Harf tuşu: karaktere bakılır (klavye düzeni ya da tuş kodu gelmese de), değilse tuşun kendisi.</summary>
    static ConsoleKey LetterKey(ConsoleKeyInfo k) => k.KeyChar is >= 'a' and <= 'z' or >= 'A' and <= 'Z' ? (ConsoleKey)char.ToUpperInvariant(k.KeyChar) : k.Key;

    // ---------- Gizli yazı tipi (Ayarlar'daki gizli satırda kodla açılır, kalıcı) ----------
    /// <summary>Kullanılacak yazı tipi: gizli yazı tipi seçiliyse ve kurulabildiyse SyHost Craft.</summary>
    string CurrentFace() => Cfg.yaziTipi == "craft" && !TestMode && Fonts.EnsureCraft() ? Fonts.CraftFace : Fonts.Face;

    void ApplyFont()
    {
        if (TestMode) return;
        Native.SetFont(CurrentFace(), (short)(Cfg.yaziTipiBoyutu != 0 ? Cfg.yaziTipiBoyutu : 16));
        ResetFrame(); LastSize = "";
    }

    // ---------- Pencere konumu ----------
    /// <summary>Pencerenin şu anki yerini (o anki moduna göre) hatırla; dosyaya yazmaz.</summary>
    void RecordWinPos()
    {
        if (TestMode || SetupMode) return;
        try
        {
            int[] rc = Native.GetRect();
            if (Native.Visible && rc[2] > 100)
            {
                if (UiMode == "kucuk") { Win.kucukX = rc[0]; Win.kucukY = rc[1]; } else { Win.buyukX = rc[0]; Win.buyukY = rc[1]; }
            }
        }
        catch { }
    }
}
