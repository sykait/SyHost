// =====================================================================
//  SyHost - Eklentiler ekranı (ana menüde E; yalnızca Modern)
//  Üst çubuk konsol süzgecine benzer: [● Resmî] [● Topluluk] (Ctrl+1 / Ctrl+2) ve etiket (Tab).
//  Enter: kur ya da aç · U: güncelle · Del: kaldır · A: GitHub deposundan topluluk eklentisi ekle.
//  Çekirdek (katalog, indirme, doğrulama): Core/Plugins.cs
// =====================================================================
namespace SyHost;

sealed partial class App
{
    const int PlugOfficial = 1, PlugCommunity = 2;
    int PlugSel, PlugTag, PlugMask = 3;
    string PlugMode = "liste";          // liste | ekle | bekle | sor | sil
    string PlugInput = "", PlugNote, PlugNoteCol;
    PluginDef PlugPending;              // "sor": onay bekleyen topluluk eklentisi
    Task PlugTask;
    string PlugBusyId;
    long PlugGot, PlugTot;
    List<PluginDef> PlugAll = new();

    void OpenPlugins()
    {
        PlugAll = Plugins.All(Data); PlugSel = 0; PlugMode = "liste"; PlugNote = null; PlugInput = "";
        Screen = "plugins"; ResetFrame();
    }

    void ReloadPlugins() { PlugAll = Plugins.All(Data); Dirty = true; }

    List<PluginDef> PlugVisible()
    {
        string tag = PlugTag > 0 ? Plugins.KnownTags[PlugTag - 1] : null;
        return PlugAll.FindAll(d => ((d.Official ? PlugOfficial : PlugCommunity) & PlugMask) != 0 && (tag == null || Array.IndexOf(d.Tags, tag) >= 0));
    }

    string PlugFilterBar()
    {
        string One(int bit, string label, int cnt)
        {
            bool on = (PlugMask & bit) != 0;
            return c.dark + "[" + R + (on ? c.green + "●" : c.dark + "○") + " " + (on ? c.text : c.dim) + Lang.L(label) + " " + cnt + R + c.dark + "]" + R;
        }
        int off = PlugAll.Count(d => d.Official), com = PlugAll.Count - off;
        string tag = PlugTag > 0 ? Lang.L(Plugins.KnownTags[PlugTag - 1]) : Lang.L("Tümü");
        return " " + One(PlugOfficial, "Resmî", off) + " " + One(PlugCommunity, "Topluluk", com) + "     " + c.dim + Lang.L("Etiket") + " " + R + c.dark + "‹ " + R + c.text + tag + R + c.dark + " ›" + R;
    }

    string PlugState(PluginDef d)
    {
        if (PlugBusyId == d.Id) return c.yellow + Lang.L("iniyor") + (PlugTot > 0 ? " %" + (int)(PlugGot * 100 / PlugTot) : "") + R;
        if (!d.Installed) return c.dim + Lang.L("kurulu değil") + R;
        if (Plugins.UpdateAvailable(d)) return c.yellow + "▲ " + Lang.L("{0} çıktı", d.Version) + R;
        return c.green + "● " + Lang.L("kurulu") + R;
    }

    List<string> RenderPlugins(int W, int H)
    {
        if (PlugAll.Count == 0) PlugAll = Plugins.All(Data);
        var rows = new List<string> { "", "  " + Bo + c.brass + Lang.L("EKLENTİLER") + R + "   " + VersionLine(), PlugFilterBar(), "" };
        List<PluginDef> vis = PlugVisible();
        PlugSel = Math.Max(0, Math.Min(PlugSel, vis.Count - 1));
        if (vis.Count == 0) rows.Add("  " + c.dim + Lang.L("Bu süzgeçte eklenti yok. Ctrl+1 / Ctrl+2 ile süzgeçleri aç, ya da A ile topluluk eklentisi ekle.") + R);
        for (int i = 0; i < vis.Count; i++)
        {
            PluginDef d = vis[i];
            bool sel = i == PlugSel;
            string badge = d.Official ? c.cyan + "[" + Lang.L("Resmî") + "]" + R : c.yellow + "[" + Lang.L("Topluluk") + "]" + R;
            string line = "  " + (sel ? c.brass + Bo + "❯" : " ") + R + " " + (sel ? Bo + c.text : c.soft) + PadV(d.Name, 18) + R + c.dim + PadV(d.Publisher, 22) + R + " " + PadV(badge, 12) + " " + c.dim + PadV("v" + d.Version, 8) + R + PlugState(d);
            rows.Add(sel ? SelLine(line, W) : line);
        }
        rows.Add("");
        int cw = Math.Min(W, 100) - 6;
        var info = new List<string>();
        if (PlugMode == "sor" && PlugPending != null)
        {
            PluginDef p = PlugPending;
            info.Add(c.yellow + Bo + Lang.L("TOPLULUK EKLENTİSİ: SyHost ekibi bunu incelemedi.") + R);
            foreach (string l in WordWrap(Lang.L("Kurarsan bu program bilgisayarında senin yetkinle çalışır; SyHost onun ne yaptığını denetleyemez. Yalnızca güvendiğin bir yayıncının eklentisini kur."), cw)) info.Add(c.soft + l + R);
            info.Add("");
            info.Add(c.dim + Lang.L("Yayıncı") + "  " + R + c.text + p.Publisher + R + c.dim + "   " + Lang.L("Sürüm") + "  " + R + c.text + p.Version + R + c.dim + "   " + Lang.L("Dosya") + "  " + R + c.text + p.File + " (" + FormatMb(p.Size) + ")" + R);
            info.Add(c.dim + "SHA-256  " + R + c.text + p.Sha256.Substring(0, 16) + "…" + R + c.dim + "   " + Lang.L("Depo") + "  " + R + c.text + "github.com/" + p.Repo + R);
            rows.AddRange(Card(Up(Lang.L("Kurulsun mu?")), info, Math.Min(W, 100)).Select(l => " " + l));
        }
        else if (PlugMode == "sil" && vis.Count > 0)
            rows.AddRange(Card(Up(Lang.L("Kaldır")), new List<string> { c.text + Lang.L("{0} kaldırılsın mı? Dosyaları Data\\plugins klasöründen silinir.", vis[PlugSel].Name) + R }, Math.Min(W, 100)).Select(l => " " + l));
        else if (PlugMode == "ekle" || PlugMode == "bekle")
        {
            info.Add(c.soft + Lang.L("Eklentinin GitHub deposunu yaz (sahip/depo). Son sürümündeki .exe indirilir; SHA-256'sı GitHub'da yazılı olmalı.") + R);
            info.Add("");
            info.Add(c.dim + "github.com/" + R + c.text + PlugInput + R + (PlugMode == "ekle" ? c.brass + "▏" + R : c.dim + "  " + Lang.L("bakılıyor...") + R));
            rows.AddRange(Card(Up(Lang.L("Topluluk eklentisi ekle")), info, Math.Min(W, 100)).Select(l => " " + l));
        }
        else if (vis.Count > 0)
        {
            PluginDef d = vis[PlugSel];
            foreach (string l in WordWrap(Lang.L(d.Desc), cw)) info.Add(c.soft + l + R);
            info.Add("");
            string det = c.dim + Lang.L("Yayıncı") + " " + R + c.text + d.Publisher + R + c.dim + "   " + Lang.L("Sürüm") + " " + R + c.text + d.Version + R;
            if (!string.IsNullOrEmpty(d.License)) det += c.dim + "   " + Lang.L("Lisans") + " " + R + c.text + d.License + R;
            det += c.dim + "   " + Lang.L("Boyut") + " " + R + c.text + FormatMb(d.Size) + R;
            info.Add(det);
            if (d.Admin) info.Add(c.yellow + "▲ " + Lang.L("Açılırken Windows yönetici izni ister.") + R);
            if (!d.Official) info.Add(c.yellow + "▲ " + Lang.L("Topluluk eklentisi: SyHost ekibi incelemedi.") + R);
            rows.AddRange(Card(Up(d.Name), info, Math.Min(W, 100)).Select(l => " " + l));
        }
        if (PlugNote != null) { rows.Add(""); foreach (string l in WordWrap(PlugNote, Math.Min(W, 100) - 4)) rows.Add("  " + PlugNoteCol + l + R); }
        while (rows.Count < H - 2) rows.Add("");
        UpdateSky(W, H, 0.07, 1, false, 0.75);
        for (int r1 = 0; r1 < rows.Count; r1++) if (rows[r1] == "") rows[r1] = SkySeg(r1, 0, W);
        rows.Add(c.dark + new string('─', W) + R);
        string keys = PlugMode switch
        {
            "sor" => Key("Y", Lang.L("kur")) + Key("N", Lang.L("vazgeç")),
            "sil" => Key("Y", Lang.L("kaldır")) + Key("N", Lang.L("vazgeç")),
            "ekle" => Key("Enter", Lang.L("ara")) + Key("Esc", Lang.L("vazgeç")),
            "bekle" => "",
            _ => Key("↑↓", Lang.L("seç")) + Key("Enter", Lang.L("kur / aç")) + Key("U", Lang.L("güncelle")) + Key("Del", Lang.L("kaldır")) + Key("A", Lang.L("topluluk ekle")) + Key("Ctrl+1/2", Lang.L("süzgeç")) + Key("Tab", Lang.L("etiket")) + Key("Esc", Lang.L("geri")),
        };
        rows.Add(" " + keys);
        return rows;
    }

    static string FormatMb(long b) => b <= 0 ? "?" : (b / 1048576.0).ToString("0.0", Ps.Inv) + " MB";

    void HandlePluginKey(ConsoleKeyInfo k, bool ctrl)
    {
        List<PluginDef> vis = PlugVisible();
        PluginDef cur = vis.Count > 0 ? vis[Math.Max(0, Math.Min(PlugSel, vis.Count - 1))] : null;
        switch (PlugMode)
        {
            case "bekle": return;
            case "ekle":
                if (k.Key == ConsoleKey.Escape) { PlugMode = "liste"; PlugInput = ""; return; }
                if (k.Key == ConsoleKey.Backspace) { if (PlugInput.Length > 0) PlugInput = PlugInput[..^1]; return; }
                if (k.Key == ConsoleKey.Enter) { StartPlugLookup(); return; }
                if (k.KeyChar >= ' ' && PlugInput.Length < 140) PlugInput += k.KeyChar;
                return;
            case "sor":
                if (LetterKey(k) == ConsoleKey.Y && PlugPending != null) { PluginDef p = PlugPending; PlugPending = null; PlugMode = "liste"; StartPlugInstall(p); }
                else if (LetterKey(k) == ConsoleKey.N || k.Key == ConsoleKey.Escape) { PlugPending = null; PlugMode = "liste"; PlugNote = null; }
                return;
            case "sil":
                if (LetterKey(k) == ConsoleKey.Y && cur != null)
                {
                    try { Plugins.Remove(Data, cur.Id); PlugNote = Lang.L("{0} kaldırıldı.", cur.Name); PlugNoteCol = c.green; }
                    catch (Exception ex) { PlugNote = Lang.L("Kaldırılamadı: {0}", ex.Message); PlugNoteCol = c.red; }
                    PlugMode = "liste"; ReloadPlugins();
                }
                else if (LetterKey(k) == ConsoleKey.N || k.Key == ConsoleKey.Escape) PlugMode = "liste";
                return;
        }
        PlugNote = null;
        if (ctrl && k.Key == ConsoleKey.D1) { PlugMask ^= PlugOfficial; return; }
        if (ctrl && k.Key == ConsoleKey.D2) { PlugMask ^= PlugCommunity; return; }
        switch (k.Key)
        {
            case ConsoleKey.UpArrow: if (vis.Count > 0) PlugSel = (PlugSel + vis.Count - 1) % vis.Count; return;
            case ConsoleKey.DownArrow: if (vis.Count > 0) PlugSel = (PlugSel + 1) % vis.Count; return;
            case ConsoleKey.Tab: PlugTag = (PlugTag + 1) % (Plugins.KnownTags.Length + 1); PlugSel = 0; return;
            case ConsoleKey.Escape: Screen = "home"; ResetFrame(); return;
            case ConsoleKey.Delete: if (cur != null && cur.Installed) PlugMode = "sil"; return;
            case ConsoleKey.Enter:
                if (cur == null || PlugBusyId != null) return;
                if (!cur.Installed) StartPlugInstall(cur);
                else { string err = Plugins.Launch(Data, InstalledDef(cur)); PlugNote = err == "" ? Lang.L("{0} açıldı.", cur.Name) : Lang.L("Açılamadı: {0}", Lang.L(err)); PlugNoteCol = err == "" ? c.green : c.red; }
                return;
        }
        if (ctrl) return;
        if (LetterKey(k) == ConsoleKey.U && cur != null && Plugins.UpdateAvailable(cur) && PlugBusyId == null) { StartPlugInstall(cur); return; }
        if (LetterKey(k) == ConsoleKey.A) { PlugMode = "ekle"; PlugInput = ""; }
    }

    // Kurulu kaydın dosya adı (katalogdakinden farklı olabilir); açarken kayıttaki kullanılır
    PluginDef InstalledDef(PluginDef d) => Plugins.LoadInstalled(Data).Find(x => x.Id == d.Id) ?? d;

    void StartPlugInstall(PluginDef d)
    {
        if (PlugBusyId != null) return;
        PlugBusyId = d.Id; PlugGot = 0; PlugTot = d.Size; PlugNote = null;
        PlugTask = Task.Run(() =>
        {
            try { Plugins.Install(Data, d, VersionText, (g, t) => { PlugGot = g; PlugTot = t; Dirty = true; }); PlugNote = Lang.L("{0} kuruldu.", d.Name); PlugNoteCol = c.green; }
            catch (Exception ex) { PlugNote = Lang.L("Kurulamadı: {0}", ex.Message); PlugNoteCol = c.red; }
            PlugBusyId = null; ReloadPlugins();
        });
    }

    void StartPlugLookup()
    {
        string repo = PlugInput.Trim().Replace("https://github.com/", "").Trim('/');
        if (!Plugins.ValidRepo(repo)) { PlugNote = Lang.L("Depo adı 'sahip/depo' biçiminde olmalı."); PlugNoteCol = c.red; return; }
        PlugMode = "bekle";
        PlugTask = Task.Run(() =>
        {
            try { PlugPending = Plugins.FromRepo(repo); PlugMode = "sor"; PlugNote = null; }
            catch (Exception ex) { PlugNote = Lang.L("Eklenemedi: {0}", ex.Message); PlugNoteCol = c.red; PlugMode = "ekle"; }
            Dirty = true;
        });
    }
}
