// =====================================================================
//  SyHost - komutlar ve tuşlar (sunucu ekranı)
//  legacy/src/SyHost.ps1: "Komutlar (sunucu ekranı)" (847-919) ve
//  "Tuşlar" (921-977) bölümlerinin birebir karşılığı.
// =====================================================================
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace SyHost;

sealed partial class App
{
    // PowerShell'deki -split '\s+', -match '\s' ve -replace '\S+\s*$' (hepsi büyük-küçük harf duyarsız)
    static readonly Regex CmdSpaceRx = new(@"\s+", RegexOptions.IgnoreCase);
    static readonly Regex CmdHasSpaceRx = new(@"\s", RegexOptions.IgnoreCase);
    static readonly Regex CmdLastWordRx = new(@"\S+\s*$", RegexOptions.IgnoreCase);

    // ---------- Komutlar (sunucu ekranı) ----------
    // Ekranda gösterilen komut adı (Türkçe dışındaki dillerde İngilizce komutlar)
    private partial string Cmd(string tr)
    {
        tr ??= "";
        if (Lang.Code == "tr") return tr;
        int i = Array.IndexOf(BuiltinsTr, tr);
        return i >= 0 ? BuiltinsEn[i] : tr;
    }

    private partial void RunCommand(string line)
    {
        line = (line ?? "").Trim();
        if (line.Length == 0) return;
        if (History.Count == 0 || !Ps.Eq(History[History.Count - 1], line)) History.Add(line);
        HistIdx = -1;
        // "/" ile başlayan satır Minecraft komutudur: olduğu gibi sunucuya gider. "/" yoksa yalnızca SyHost komutları çalışır.
        if (line[0] == '/')
        {
            string mcLine = line.TrimStart('/').Trim();
            if (mcLine.Length == 0) return;
            if (S != null && S.Running) { AddLog("cmd", line); ReplyUntil = Now().AddSeconds(2); S.Send(mcLine); }
            else AddLog("warn", Lang.L("Sunucu kapalı."));
            return;
        }
        string[] parts = CmdSpaceRx.Split(line, 2);
        string cmd = Norm(parts[0]);
        string arg = parts.Length > 1 ? parts[1] : "";
        if (Ps.In(cmd, "yardim", "help", "?"))
        {
            // yardim <komut>: o komutun kullanımı ve açıklaması (Minecraft'taki /help gibi)
            if (arg.Trim().Length > 0)
            {
                CmdDef d = Cmds.Find(CmdSpaceRx.Split(arg.Trim())[0]);
                if (d != null) AddLog("panel", CmdUsageLine(d) + "  —  " + Lang.L(d.Desc));
                else AddLog("warn", Lang.L("Böyle bir komut yok: '{0}'  (tüm komutlar: {1})", arg.Trim(), Cmd("komutlar")));
            }
            else { if (UiMode == "kucuk") SetUiMode("buyuk"); Mode = "help"; }
        }
        else if (Ps.In(cmd, "komutlar", "commands")) { Mode = "komutlar"; CmdPage = 0; }
        else if (Ps.In(cmd, "profil", "profile")) { OpenProfile(Cur, "server"); }
        else if (Ps.Eq(cmd, "optimize")) { CmdOptimize(arg); }
        else if (Ps.In(cmd, "guncelle", "update"))
        {
            if (S != null && S.Running) AddLog("warn", Lang.L("Güncellemek için önce sunucuyu durdur: {0}", Cmd("durdur")));
            else { var srv = Cur; GoHome(); StartUpdate(srv); }
        }
        else if (Ps.In(cmd, "baslat", "start")) { StartServer(); }
        else if (Ps.In(cmd, "durdur", "stop")) { if (AutoRestartAt != null) { AutoRestartAt = null; AddLog("ok", Lang.L("Otomatik yeniden başlatma iptal edildi.")); } else StopServer(null); }
        else if (Ps.In(cmd, "yeniden", "restart")) { AddLog("panel", Lang.L("Yeniden başlatılıyor...")); StopServer("restart"); }
        else if (Ps.In(cmd, "paket", "pack")) { if (arg.Length > 0) SetPack(arg); else { if (UiMode == "kucuk") SetUiMode("buyuk"); Mode = "paket"; } }
        else if (Ps.In(cmd, "yedek", "backup")) { StartBackup(); }
        else if (Ps.In(cmd, "oyuncular", "players", "list")) { if (S != null && S.Running) { ReplyUntil = Now().AddSeconds(2); S.Send("list"); } else AddLog("warn", Lang.L("Sunucu kapalı.")); }
        else if (Ps.In(cmd, "adres", "address"))
        {
            AddLog("ok", Lang.L("Arkadaşların:  {0}", FriendAddr));
            AddLog("ok", Lang.L("Sen (bu PC):   localhost"));
            if (!string.IsNullOrEmpty(Cfg.sesAdresi) && HasFriendAddr) AddLog("ok", Lang.L("Sesli sohbet:  {0}  (otomatik)", Cfg.sesAdresi));
        }
        else if (Ps.In(cmd, "kopyala", "copy"))
        {
            if (HasFriendAddr)
            {
                // Set-Clipboard (test modunda panoya dokunulmaz)
                if (TestMode || Clipboard.SetText(FriendAddr, Native.Hwnd)) AddLog("ok", Lang.L("Adres panoya kopyalandı: {0}  (Discord'a yapıştırabilirsin)", FriendAddr));
                // Pano başka bir programda kilitli kaldı: PowerShell burada çökerdi; kopyalandı demek yerine adresi göster
                else AddLog("warn", Lang.L("Arkadaşların:  {0}", FriendAddr));
            }
            else AddLog("warn", Lang.L("Henüz arkadaşların için bir dış adres yok."));
        }
        else if (Ps.In(cmd, "gizle", "hide")) { HidePanel(); }
        else if (Ps.In(cmd, "kucuk", "mini")) { if (UiMode != "kucuk") SetUiMode("kucuk"); }
        else if (Ps.In(cmd, "buyuk", "tam", "full")) { if (UiMode != "buyuk") SetUiMode("buyuk"); }
        else if (Ps.In(cmd, "ustte", "pin"))
        {
            Win.ustte = !Win.ustte;
            if (UiMode == "kucuk" && !TestMode) Native.SetTopMost(Win.ustte);
            AddLog("ok", Win.ustte ? Lang.L("Küçük mod her zaman üstte kalacak.") : Lang.L("Küçük mod artık üstte sabitlenmiyor."));
            SaveWinState();
        }
        else if (Ps.In(cmd, "detay", "sade", "detail", "simple"))
        {
            Detail = Ps.In(cmd, "detay", "detail"); Scroll = 0;
            AddLog("ok", Detail ? KF(Lang.L("Detaylı konsol: tüm teknik kayıtlar görünüyor. (F5 ile sade görünüme dön)")) : KF(Lang.L("Sade konsol: sadece önemli olaylar görünüyor. (F5 ile detaylı görünüm)")));
        }
        else if (Ps.In(cmd, "temizle", "cls", "clear")) { Log.Clear(); Scroll = 0; }
        else if (Ps.In(cmd, "klasor", "folder")) { CmdOpenFolder(Cur?.klasor); }
        else if (Ps.In(cmd, "zorla", "force"))
        {
            if (S != null && S.Running)
            {
                StopRequested = true;
                if (!TestMode) { try { S.P.Kill(); } catch { } }
                AddLog("warn", Lang.L("Sunucu zorla kapatıldı (son otomatik kayıttan sonrası kaybolabilir)."));
            }
            else
            {
                // Yalnızca SyHost'un başlattığı sunucular (IsSyHostServer) kapatılır; başka bir programın sunucusuna dokunulmaz
                List<int> pids;
                try { pids = OtherServerPids() ?? new List<int>(); } catch { pids = new List<int>(); }
                foreach (int pid in pids)
                {
                    if (!IsSyHostServer(pid)) { AddLog("warn", Lang.L("PID {0}: bu sunucuyu SyHost başlatmadı, ona dokunulmadı. Kendi penceresinden ya da Görev Yöneticisi'nden kapatabilirsin.", pid)); continue; }
                    string err = TestMode ? null : CmdKillProcess(pid);
                    if (err == null) AddLog("warn", Lang.L("Eski sunucu süreci kapatıldı (PID {0}).", pid));
                    else AddLog("error", err);
                }
            }
        }
        else if (Ps.In(cmd, "op", "unop", "deop"))
        {
            // op isim: yönetici yap; unop (deop) isim: yöneticiliği geri al. Sunucunun kendi yanıtı konsola düşer.
            string who = arg.Trim();
            if (who.Length == 0) AddLog("warn", Lang.L("Kullanım: {0} <oyuncu adı>", cmd));
            else if (S != null && S.Running)
            {
                string mc = (cmd == "op" ? "op " : "deop ") + who;
                AddLog("cmd", mc); ReplyUntil = Now().AddSeconds(2); S.Send(mc);
            }
            else AddLog("warn", Lang.L("Sunucu kapalı."));
        }
        else if (Ps.In(cmd, "menu", "kapat", "close")) { BeginShutdown("home"); }
        else if (Ps.In(cmd, "cikis", "exit", "quit")) { BeginShutdown("quit"); }
        else if (Cmds.Expand(cmd, arg, Players.ToList(), Cur?.loader, out string warn) is string[] qol)
        {
            // Kısa komutlar (gunduz, iyilestir...): oyunun kendi komutlarına çevrilip sunucuya gider
            if (warn != null) AddLog("warn", Lang.L(warn, Cmds.Find(cmd).Name(Lang.Code)));
            else if (S != null && S.Running)
            {
                ReplyUntil = Now().AddSeconds(2);
                foreach (string q in qol) { AddLog("cmd", q); S.Send(q); }
            }
            else AddLog("warn", Lang.L("Sunucu kapalı."));
        }
        else
        {
            AddLog("warn", Lang.L("Bilinmeyen komut: '{0}'. Minecraft komutu için başına / koy: /{0}", line));
        }
    }

    // Start-Process explorer.exe $Cur.klasor. Yol tırnak içinde: boşluklu ya da virgüllü klasörler de doğru açılsın.
    void CmdOpenFolder(string dir)
    {
        if (TestMode) return;
        try { Process.Start(new ProcessStartInfo("explorer.exe", "\"" + dir + "\"") { UseShellExecute = true })?.Dispose(); }
        catch { }
    }

    // Stop-Process -Id pid -Force. Süreç zaten kapanmışsa da kapatılmış sayılır (null); kapatılamazsa hata mesajı döner.
    static string CmdKillProcess(int pid)
    {
        try
        {
            using var p = Process.GetProcessById(pid);
            p.Kill();
            return null;
        }
        catch (ArgumentException) { return null; }          // böyle bir süreç artık yok
        catch (InvalidOperationException) { return null; }  // süreç bu arada kapandı
        catch (Exception ex) { return ex.Message; }
    }

    // $PackKeys[$PackSel]: PowerShell dizisi gibi eksi sıra sondan sayar, dışarıdaysa null
    static string CmdPackAt(int i)
    {
        if (i < 0) i += PackKeys.Length;
        return i >= 0 && i < PackKeys.Length ? PackKeys[i] : null;
    }

    // Tab: seçili öneriyle tamamla. Art arda Tab, birden fazla öneri varken sıradakine geçer (Minecraft'taki gibi).
    private partial void CompleteInput()
    {
        if (TabBase != null && InputText == TabLast)
        {
            CmdSuggest b = CurSuggest(TabBase);
            if (b != null && b.Items.Count > 1)
            {
                TabSel = (TabSel + 1) % b.Items.Count;
                InputText = Cmds.Complete(TabBase, b, TabSel); TabLast = InputText;
                return;
            }
        }
        CmdSuggest s = CurSuggest(InputText);
        if (s == null || s.Items.Count == 0) return;
        int sel = Math.Min(SugSel, s.Items.Count - 1);
        TabBase = InputText; TabSel = sel;
        InputText = Cmds.Complete(InputText, s, sel); TabLast = InputText;
        SugSel = 0;
    }

    // ---------- Tuşlar ----------
    private partial void HandleKey(ConsoleKeyInfo k)
    {
        // Güncelleme geri sayımı sürerken Esc: bu oturumda kendiliğinden kurma
        if (k.Key == ConsoleKey.Escape && SelfApplyAt != null && (Screen == "home" || Screen == "server")) { SelfDefer = true; SelfApplyAt = null; Dirty = true; return; }
        // Atanmış tuşlar (Ayarlar > Tuşlar): sunucu ve ana menüde basılan tuş eyleminin varsayılan tuşuna çevrilir
        if (Cfg.tuslar != null && Cfg.tuslar.Count > 0 && (Screen == "server" || Screen == "home"))
        {
            ConsoleKeyInfo? t = Keymap.Translate(Cfg.tuslar, k, Screen);
            if (t == null) { Dirty = true; return; }
            k = t.Value;
        }
        HandleKeyCore(k);
    }

    void HandleKeyCore(ConsoleKeyInfo k)
    {
        Dirty = true;
        bool ctrl = (k.Modifiers & ConsoleModifiers.Control) != 0;
        switch (Screen)
        {
            case "splash": AfterSplash(); return;
            case "outro": Quit = true; return;
            case "home": HandleHomeKey(k, ctrl); return;
            case "wizard": HandleWizardKey(k, ctrl); return;
            // yalnızca C# sürümünde olan ekranlar
            case "firstrun": HandleFirstRunKey(k, ctrl); return;
            case "settings": HandleSettingsKey(k, ctrl); return;
            case "uninstall": HandleUninstallKey(k, ctrl); return;
            case "profile": HandleProfileKey(k, ctrl); return;
            case "plugins": HandlePluginKey(k, ctrl); return;
            case "mcp": HandleMcpKey(k, ctrl); return;
            case "keys": HandleKeysKey(k, ctrl); return;
            case "events": HandleEventsKey(k, ctrl); return;
            case "notes": HandleNotesKey(k); return;
        }
        // --- sunucu ekranı ---
        if (Mode == "closing") return;
        if (Mode == "kapat")
        {
            switch (k.Key)
            {
                case ConsoleKey.Enter: BeginShutdown("home"); return;
                case ConsoleKey.K: BeginShutdown("quit"); return;
                case ConsoleKey.Escape: Mode = "log"; return;
                case ConsoleKey.H: Mode = "log"; return;
            }
            return;
        }
        if (k.Key == ConsoleKey.F10 || (ctrl && k.Key == ConsoleKey.Q)) { if (Allow("kapat")) Mode = "kapat"; return; }
        if (Mode == "paket")
        {
            // Özel paket kartında: ↑ ↓ satır seçer, + - değiştirir (klavye düzeni ne olursa olsun karaktere de bakılır)
            bool custom = PackSel == 3;
            if (k.KeyChar == '+' || k.Key == ConsoleKey.Add || k.Key == ConsoleKey.OemPlus) { if (custom) ChangeCustomPack(1); return; }
            if (k.KeyChar == '-' || k.Key == ConsoleKey.Subtract || k.Key == ConsoleKey.OemMinus) { if (custom) ChangeCustomPack(-1); return; }
            switch (k.Key)
            {
                case ConsoleKey.LeftArrow: PackSel = (PackSel + 3) % 4; return;
                case ConsoleKey.RightArrow: PackSel = (PackSel + 1) % 4; return;
                case ConsoleKey.UpArrow: if (custom) PackField = (PackField + 2) % 3; return;
                case ConsoleKey.DownArrow: if (custom) PackField = (PackField + 1) % 3; return;
                case ConsoleKey.D1: PackSel = 0; return;
                case ConsoleKey.D2: PackSel = 1; return;
                case ConsoleKey.D3: PackSel = 2; return;
                case ConsoleKey.D4: PackSel = 3; return;
                case ConsoleKey.Enter: SetPack(CmdPackAt(PackSel)); Mode = "log"; return;
                case ConsoleKey.Escape: Mode = "log"; return;
                case ConsoleKey.F3: Mode = "log"; return;
            }
        }
        if (Mode == "komutlar")
        {
            switch (k.Key)
            {
                case ConsoleKey.LeftArrow: case ConsoleKey.PageUp: CmdPage = Math.Max(0, CmdPage - 1); return;
                case ConsoleKey.RightArrow: case ConsoleKey.PageDown: CmdPage++; return;
                case ConsoleKey.Escape: Mode = "log"; return;
            }
        }
        // Süzgeç tuşları (Ctrl+1/2/3, F8) ve hata ayrıntısı (Ctrl+E); hata panelindeyken ← → Esc
        if (HandleFilterKey(k, ctrl)) return;
        if (Mode == "hata" && HandleProblemKey(k)) return;
        if (UiMode == "kucuk" && (k.Key == ConsoleKey.F1 || k.Key == ConsoleKey.F3)) SetUiMode("buyuk");
        switch (k.Key)
        {
            case ConsoleKey.F1: Mode = Mode == "help" ? "log" : "help"; return;
            case ConsoleKey.F2: if (Allow("F2")) HidePanel(); return;
            case ConsoleKey.F3: Mode = "paket"; PackSel = Array.IndexOf(PackKeys, ActivePack); PackField = 0; return;
            case ConsoleKey.F4: ToggleUiMode(); return;
            case ConsoleKey.F5: if (Allow("F5", 400)) RunCommand(Detail ? "simple" : "detail"); return;
            case ConsoleKey.F6: if (Allow("F6")) RunCommand("pin"); return;
            case ConsoleKey.F7: if (Allow("F7", 600)) OpenProfile(Cur, "server"); return;
            case ConsoleKey.PageUp: Scroll = Math.Min(Log.Count - 1, Scroll + 10); return;
            case ConsoleKey.PageDown: Scroll = Math.Max(0, Scroll - 10); return;
            case ConsoleKey.End: Scroll = 0; return;
            case ConsoleKey.Home: Scroll = Math.Max(0, Log.Count - 5); return;
            case ConsoleKey.UpArrow:
                if (MoveSuggest(-1)) return;
                if (History.Count > 0)
                {
                    if (HistIdx < 0) HistIdx = History.Count - 1; else if (HistIdx > 0) HistIdx--;
                    InputText = History[HistIdx];
                }
                return;
            case ConsoleKey.DownArrow:
                if (MoveSuggest(1)) return;
                if (HistIdx >= 0)
                {
                    if (HistIdx < History.Count - 1) { HistIdx++; InputText = History[HistIdx]; }
                    else { HistIdx = -1; InputText = ""; }
                }
                return;
            case ConsoleKey.Tab: CompleteInput(); return;
            case ConsoleKey.Enter:
            {
                string t = InputText; InputText = "";
                if (Mode != "log") Mode = "log";
                RunCommand(t);
                return;
            }
            case ConsoleKey.Escape: if (Mode != "log") Mode = "log"; else { InputText = ""; SugSel = 0; TabBase = null; } return;
            case ConsoleKey.Backspace:
                SugSel = 0; TabBase = null;
                if (InputText.Length > 0)
                {
                    // Ctrl+Backspace: son kelimeyi sil
                    if (ctrl) InputText = CmdLastWordRx.Replace(InputText, "");
                    else InputText = InputText.Substring(0, InputText.Length - 1);
                }
                return;
        }
        if (ctrl && k.Key == ConsoleKey.W && SelfNotes != null) { OpenNotes(); return; }
        if (ctrl && k.Key == ConsoleKey.C) { InputText = ""; SugSel = 0; TabBase = null; return; }
        if (ctrl && k.Key == ConsoleKey.L) { Log.Clear(); Scroll = 0; return; }
        if (k.KeyChar >= 32)
        {
            if (Mode == "help" || Mode == "komutlar" || Mode == "hata") Mode = "log";
            if (InputText.Length < 240) InputText += k.KeyChar;
            SugSel = 0; TabBase = null;
        }
    }
}
