// =====================================================================
//  SyHost - özelleştirme (yalnızca Modern): tuş atamaları, sunucu olayları, vurgu rengi
//  Ayarlar > SYHOST bölümünden açılır. Tuşlar ve Sunucu olayları kendi ekranlarıdır.
//  Mantık Core\Keymap.cs, Core\ServerEvents.cs ve Core\Accent.cs içinde (selftest ile denenir).
// =====================================================================
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace SyHost;

static class WinSound
{
    [DllImport("user32.dll")] static extern bool MessageBeep(uint type);
    public static void Play(string name)
    {
        uint t = name switch { "Asterisk" => 0x40u, "Exclamation" => 0x30u, "Hand" => 0x10u, "Question" => 0x20u, "Beep" => 0xFFFFFFFFu, _ => 0u };
        if (string.IsNullOrEmpty(name)) return;
        try { MessageBeep(t); } catch { }
    }
}

sealed partial class App
{
    // ---------- Tuş atamaları ----------
    int KeySel;
    bool KeyCapture;
    string KeyNote, KeyNoteCol;

    Dictionary<string, string> KeyMapNow => Cfg.tuslar ?? (Cfg.tuslar = new Dictionary<string, string>());
    void SaveKeyMap() { if (Cfg.tuslar != null && Cfg.tuslar.Count == 0) Cfg.tuslar = null; SaveConfig(); }

    static readonly Regex FKeyRx = new(@"\bF(\d{1,2})\b", RegexOptions.Compiled);

    /// <summary>Yazıdaki varsayılan işlev tuşu adlarını (F1, F5...) şu anki atamaya göre değiştir; atama yoksa aynısı.</summary>
    string KF(string text)
    {
        if (Cfg.tuslar == null || Cfg.tuslar.Count == 0 || string.IsNullOrEmpty(text)) return text;
        return FKeyRx.Replace(text, m => Keymap.Label(Cfg.tuslar, m.Value));
    }

    void OpenKeys() { KeySel = 0; KeyCapture = false; KeyNote = null; Screen = "keys"; ResetFrame(); }

    List<string> RenderKeys(int W, int H)
    {
        var rows = new List<string> { "", "  " + Bo + c.brass + Lang.L("TUŞLAR") + R + "   " + VersionLine(), "" };
        KeySel = Math.Clamp(KeySel, 0, Keymap.Actions.Length - 1);
        for (int i = 0; i < Keymap.Actions.Length; i++)
        {
            KeyAction a = Keymap.Actions[i];
            bool sel = i == KeySel;
            string now = Keymap.Effective(Cfg.tuslar, a);
            bool changed = now != a.Default;
            string val = sel && KeyCapture ? c.yellow + Bo + Lang.L("bir tuşa bas...") : (changed ? c.brass + Bo : c.text) + now;
            string tail = changed ? c.dark + "   " + Lang.L("varsayılan: {0}", a.Default) : "";
            string line = "  " + (sel ? c.brass + Bo + "❯" : " ") + R + " " + PadV((sel ? Bo + c.text : c.soft) + Lang.L(a.Label), 30) + R + "  " + PadV(val + R, 18) + tail + R;
            rows.Add(sel ? SelLine(line, W) : line);
        }
        rows.Add("");
        var lines = new List<string>
        {
            c.soft + Lang.L("Enter'a bas, sonra yeni tuşa bas: işlev tuşu (F1-F12), Ctrl+harf ya da Alt+harf.") + R,
            c.soft + Lang.L("Bir tuş yalnızca tek işleve atanabilir. Del seçiliyi, R hepsini varsayılana döndürür.") + R,
        };
        if (KeyNote != null) foreach (string l in WordWrap(KeyNote, Math.Min(W, 90) - 6)) lines.Add(KeyNoteCol + l + R);
        foreach (string l in Card(Up(Lang.L("Tuşlar")), lines, Math.Min(W, 90))) rows.Add(" " + l);
        while (rows.Count < H - 2) rows.Add("");
        UpdateSky(W, H, 0.07, 1, false, 0.75);
        for (int r1 = 0; r1 < rows.Count; r1++) if (rows[r1] == "") rows[r1] = SkySeg(r1, 0, W);
        rows.Add(c.dark + new string('─', W) + R);
        rows.Add(" " + (KeyCapture ? Key("Esc", Lang.L("vazgeç")) : Key("↑↓", Lang.L("seç")) + Key("Enter", Lang.L("değiştir")) + Key("Del", Lang.L("varsayılan")) + Key("R", Lang.L("hepsini sıfırla")) + Key("Esc", Lang.L("geri"))));
        return rows;
    }

    void HandleKeysKey(ConsoleKeyInfo k, bool ctrl)
    {
        if (KeyCapture)
        {
            if (k.Key == ConsoleKey.Escape) { KeyCapture = false; KeyNote = null; return; }
            string key = Keymap.Format(k);
            KeyAction a = Keymap.Actions[Math.Clamp(KeySel, 0, Keymap.Actions.Length - 1)];
            var map = KeyMapNow;
            string why = Keymap.Assign(map, a.Id, key, out string other);
            if (why != null) { KeyNote = Lang.L(why, other != null ? Lang.L(other) : ""); KeyNoteCol = c.yellow; return; }
            KeyCapture = false; SaveKeyMap();
            KeyNote = Lang.L("{0}: {1}", Lang.L(a.Label), key); KeyNoteCol = c.green;
            return;
        }
        KeyNote = null;
        int n = Keymap.Actions.Length;
        switch (k.Key)
        {
            case ConsoleKey.UpArrow: KeySel = (KeySel + n - 1) % n; return;
            case ConsoleKey.DownArrow: KeySel = (KeySel + 1) % n; return;
            case ConsoleKey.Escape: Screen = "settings"; ResetFrame(); return;
            case ConsoleKey.Enter: KeyCapture = true; return;
            case ConsoleKey.Delete: case ConsoleKey.Backspace:
                Keymap.Reset(KeyMapNow, Keymap.Actions[KeySel].Id); SaveKeyMap();
                KeyNote = Lang.L("Varsayılana döndü."); KeyNoteCol = c.green; return;
        }
        if (!ctrl && LetterKey(k) == ConsoleKey.R) { KeyMapNow.Clear(); SaveKeyMap(); KeyNote = Lang.L("Tüm tuşlar varsayılana döndü."); KeyNoteCol = c.green; }
    }

    // ---------- Sunucu olayları ----------
    int EvSel;
    bool EvEditing;
    string EvBuf, EvNote, EvNoteCol;
    bool StopAnnounced, StopThenSet;
    string StopThen;

    /// <summary>Olayın mesajı: kullanıcı yazdıysa o, yoksa seçili dildeki varsayılan.</summary>
    string EvMsg(EventDef d) => Cfg.olaylar != null && Cfg.olaylar.TryGetValue(d.Id, out EventCfg e) && e.mesaj != null ? e.mesaj : Lang.L(d.DefMsg);

    Dictionary<string, EventCfg> EvMap => Cfg.olaylar ?? (Cfg.olaylar = new Dictionary<string, EventCfg>());

    /// <summary>Ekrandaki satırlar: her olay için açık/kapalı, mesaj, ses (ve kapanışta bekleme).</summary>
    static List<(EventDef D, string Field)> EvItems()
    {
        var l = new List<(EventDef, string)>();
        foreach (EventDef d in ServerEvents.All)
        {
            l.Add((d, "acik")); l.Add((d, "mesaj")); l.Add((d, "ses"));
            if (d.HasDelay) l.Add((d, "sn"));
        }
        return l;
    }

    void OpenEvents() { EvSel = 0; EvEditing = false; EvNote = null; Screen = "events"; ResetFrame(); }

    string EvValue(EventDef d, string field)
    {
        switch (field)
        {
            case "acik": return OnOff(ServerEvents.Enabled(Cfg.olaylar, d.Id));
            case "mesaj": { string m = EvMsg(d); return m.Length == 0 ? c.dim + Lang.L("yok") + R : c.text + m + R; }
            case "ses": { string s = ServerEvents.Sound(Cfg.olaylar, d); return s.Length == 0 ? c.dim + Lang.L("yok") + R : c.text + s + R + c.dark + "   ‹ ›" + R; }
            default: return c.text + Lang.L("{0} sn", ServerEvents.Seconds(Cfg.olaylar, d)) + R + c.dark + "   ‹ ›" + R;
        }
    }

    static string EvFieldLabel(EventDef d, string field) => field switch
    {
        "mesaj" => "Mesaj",
        "ses" => d.InGame ? "Minecraft sesi" : "Windows sesi",
        "sn" => "Bekleme",
        _ => d.Label,
    };

    List<string> RenderEvents(int W, int H)
    {
        var rows = new List<string> { "", "  " + Bo + c.brass + Lang.L("SUNUCU OLAYLARI") + R + "   " + VersionLine(), "" };
        var items = EvItems();
        EvSel = Math.Clamp(EvSel, 0, items.Count - 1);
        int avail = Math.Max(5, H - rows.Count - 10);
        int start = items.Count <= avail ? 0 : Math.Max(0, Math.Min(EvSel - avail / 2, items.Count - avail));
        for (int i = start; i < Math.Min(items.Count, start + avail); i++)
        {
            var (d, f) = items[i];
            bool sel = i == EvSel;
            bool head = f == "acik";
            string label = head ? (sel ? Bo + c.text : Bo + c.soft) + Lang.L(d.Label) : "    " + (sel ? Bo + c.text : c.soft) + Lang.L(EvFieldLabel(d, f));
            string val = sel && EvEditing ? c.text + EvBuf + c.brass + "▏" + R : EvValue(d, f);
            string line = "  " + (sel ? c.brass + Bo + "❯" : " ") + R + " " + PadV(label + R, 30) + "  " + val;
            rows.Add(sel ? SelLine(line, W) : line);
        }
        if (items.Count > avail) rows.Add("  " + c.dim + (start > 0 ? "▲ " : "") + (start + avail < items.Count ? "▼ " : "") + R);
        rows.Add("");
        var cur = items[EvSel];
        var lines = new List<string> { c.soft + Lang.L(cur.D.Help) + R };
        if (cur.Field == "mesaj") lines.Add(c.dim + Lang.L("Yer tutucular: {oyuncu} {sunucu} {sn} {oyuncular}") + R);
        if (cur.Field == "ses" && cur.D.InGame) lines.Add(c.dim + Lang.L("← → hazır sesler, Enter ile kendi sesini yaz (ör. minecraft:entity.cat.ambient).") + R);
        if (cur.Field == "ses" && !cur.D.InGame) lines.Add(c.dim + Lang.L("← → ile Windows sesini seç.") + R);
        lines.Add(c.dim + Lang.L("Hepsi varsayılan olarak kapalıdır.") + R);
        if (EvNote != null) foreach (string l in WordWrap(EvNote, Math.Min(W, 90) - 6)) lines.Add(EvNoteCol + l + R);
        foreach (string l in Card(Up(Lang.L(cur.D.Label)), lines, Math.Min(W, 90))) rows.Add(" " + l);
        while (rows.Count < H - 2) rows.Add("");
        UpdateSky(W, H, 0.07, 1, false, 0.75);
        for (int r1 = 0; r1 < rows.Count; r1++) if (rows[r1] == "") rows[r1] = SkySeg(r1, 0, W);
        rows.Add(c.dark + new string('─', W) + R);
        rows.Add(" " + (EvEditing ? Key("Enter", Lang.L("kaydet")) + Key("Esc", Lang.L("vazgeç"))
            : Key("↑↓", Lang.L("seç")) + Key("Enter", Lang.L("değiştir")) + Key("← →", Lang.L("ayarla")) + Key("T", Lang.L("dene")) + Key("Del", Lang.L("varsayılan")) + Key("Esc", Lang.L("geri"))));
        return rows;
    }

    void HandleEventsKey(ConsoleKeyInfo k, bool ctrl)
    {
        var items = EvItems();
        EvSel = Math.Clamp(EvSel, 0, items.Count - 1);
        var (d, f) = items[EvSel];
        if (EvEditing)
        {
            switch (k.Key)
            {
                case ConsoleKey.Escape: EvEditing = false; return;
                case ConsoleKey.Enter: EvCommit(d, f); return;
                case ConsoleKey.Backspace: if (EvBuf.Length > 0) EvBuf = EvBuf.Substring(0, EvBuf.Length - 1); return;
            }
            if (k.KeyChar >= 32 && EvBuf.Length < 200) EvBuf += k.KeyChar;
            return;
        }
        EvNote = null;
        int n = items.Count;
        switch (k.Key)
        {
            case ConsoleKey.UpArrow: EvSel = (EvSel + n - 1) % n; return;
            case ConsoleKey.DownArrow: EvSel = (EvSel + 1) % n; return;
            case ConsoleKey.Escape: Screen = "settings"; ResetFrame(); return;
            case ConsoleKey.LeftArrow: EvAdjust(d, f, -1); return;
            case ConsoleKey.RightArrow: EvAdjust(d, f, +1); return;
            case ConsoleKey.Enter:
                if (f == "mesaj") { EvEditing = true; EvBuf = EvMsg(d); }
                else if (f == "ses" && d.InGame) { EvEditing = true; EvBuf = ServerEvents.Sound(Cfg.olaylar, d); }
                else EvAdjust(d, f, +1);
                return;
            case ConsoleKey.Delete:
            {
                EventCfg e = ServerEvents.Get(EvMap, d.Id);
                if (f == "acik") e.acik = null; else if (f == "mesaj") e.mesaj = null; else if (f == "ses") e.ses = null; else e.sn = null;
                SaveConfig(); EvNote = Lang.L("Varsayılana döndü."); EvNoteCol = c.green; return;
            }
        }
        if (!ctrl && LetterKey(k) == ConsoleKey.T) EvTest(d);
    }

    void EvCommit(EventDef d, string f)
    {
        EventCfg e = ServerEvents.Get(EvMap, d.Id);
        if (f == "mesaj") e.mesaj = EvBuf.Trim();
        else if (f == "ses")
        {
            string s = ServerEvents.NormalizeMcSound(EvBuf);
            if (s == null) { EvNote = Lang.L("Geçersiz ses kimliği. Örnek: minecraft:block.note_block.bell"); EvNoteCol = c.yellow; return; }
            e.ses = s;
        }
        EvEditing = false; SaveConfig();
    }

    void EvAdjust(EventDef d, string f, int dir)
    {
        EventCfg e = ServerEvents.Get(EvMap, d.Id);
        switch (f)
        {
            case "acik": e.acik = !(e.acik == true); break;
            case "ses":
            {
                string[] list = d.InGame ? ServerEvents.McSounds : ServerEvents.WinSounds;
                int i = Array.IndexOf(list, ServerEvents.Sound(Cfg.olaylar, d));
                if (i < 0) i = 0; else i = ((i + dir) % list.Length + list.Length) % list.Length;
                e.ses = list[i];
                if (!d.InGame && !TestMode) WinSound.Play(e.ses);
                break;
            }
            case "sn": e.sn = Math.Clamp(ServerEvents.Seconds(Cfg.olaylar, d) + dir, 0, 60); break;
            default: return;
        }
        SaveConfig();
    }

    /// <summary>T: olayı şimdi dene (oyun içi olaylar için sunucu açık olmalı).</summary>
    void EvTest(EventDef d)
    {
        string msg = ServerEvents.Fill(EvMsg(d), "Steve", Cur?.ad ?? "SyHost", ServerEvents.Seconds(Cfg.olaylar, d), 1);
        string snd = ServerEvents.Sound(Cfg.olaylar, d);
        if (!d.InGame)
        {
            if (!TestMode) { WinSound.Play(snd); Tray.Balloon("SyHost", msg); }
            EvNote = Lang.L("Denendi."); EvNoteCol = c.green; return;
        }
        if (S != null && S.Running && Ps.Eq(Status, "ACIK"))
        {
            foreach (string cmd in ServerEvents.Commands(msg, snd, "@a")) S.Send(cmd);
            EvNote = Lang.L("Oyunculara gönderildi."); EvNoteCol = c.green;
        }
        else { EvNote = Lang.L("Oyun içi olayı denemek için sunucu açık olmalı."); EvNoteCol = c.yellow; }
    }

    // ---------- Olayların çalışması ----------
    /// <summary>Oyuncu girdi ya da çıktı: oyunculara mesaj ve ses.</summary>
    void EvPlayer(string id, string name)
    {
        if ((TestMode && S?.FakeRunning == null) || S == null || !S.Running || !ServerEvents.Enabled(Cfg.olaylar, id) || !ServerEvents.ValidPlayer(name)) return;
        EventDef d = ServerEvents.Find(id);
        string msg = ServerEvents.Fill(EvMsg(d), name, Cur?.ad, 0, Players.Count);
        foreach (string cmd in ServerEvents.Commands(msg, ServerEvents.Sound(Cfg.olaylar, d), id == "giris" ? name : "@a")) S.Send(cmd);
    }

    /// <summary>Sunucu açıldı ya da çöktü: bilgisayarda ses ve bildirim.</summary>
    void EvLocal(string id)
    {
        if (TestMode || !ServerEvents.Enabled(Cfg.olaylar, id)) return;
        EventDef d = ServerEvents.Find(id);
        string msg = ServerEvents.Fill(EvMsg(d), "", Cur?.ad, 0, Players.Count);
        string snd = ServerEvents.Sound(Cfg.olaylar, d);
        if (ServerEvents.ValidWinSound(snd)) WinSound.Play(snd);
        if (msg.Length > 0) Tray.Balloon(Cur?.ad ?? "SyHost", msg);
    }

    /// <summary>
    /// Kapanış olayı açıksa oyunculara mesaj ve sesi gönder, sunucunun kapanmadan önce bekleyeceği saniyeyi döndür.
    /// Olay kapalıysa null (eski davranış sürer).
    /// </summary>
    int? EvClosing()
    {
        if (S == null || !S.Running || !ServerEvents.Enabled(Cfg.olaylar, "kapanis")) return null;
        EventDef d = ServerEvents.Find("kapanis");
        int sec = ServerEvents.Seconds(Cfg.olaylar, d);
        string msg = ServerEvents.Fill(EvMsg(d), "", Cur?.ad, sec, Players.Count);
        foreach (string cmd in ServerEvents.Commands(msg, ServerEvents.Sound(Cfg.olaylar, d), "@a")) S.Send(cmd);
        return sec;
    }

    // ---------- Vurgu rengi ----------
    string AccentValue()
    {
        string id = Accent.Normalize(Cfg.vurgu);
        var (r, g, b) = Accent.Sample(id);
        var def = Array.Find(Accent.All, a => a.Id == id);
        return $"{E}[38;2;{r};{g};{b}m● {R}{c.text}{Lang.L(def.Name)}{R}{c.dark}   ‹ ›{R}";
    }

    void AccentAdjust(int d)
    {
        int n = Accent.All.Length;
        int i = ((Accent.IndexOf(Cfg.vurgu) + d) % n + n) % n;
        Cfg.vurgu = i == 0 ? null : Accent.All[i].Id;
        SaveConfig(); ResetFrame();
    }
}
