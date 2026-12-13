// =====================================================================
//  SyHost - Ayarlar ekranı (ana menüde F9)
//  Görünüm ana menüdeki liste gibi: seçili satır nabız gibi atan koyu kırmızı
//  zeminle vurgulanır, altta seçili ayarın açıklaması kartta görünür.
//  Her değişiklik hemen ayarlar.json'a yazılır.
// =====================================================================
using System.Diagnostics;

namespace SyHost;

sealed partial class App
{
    int SetSel;
    string SetNote, SetNoteCol;

    static readonly (string Key, string Group, string Label, string Help)[] SettingRows =
    {
        ("dil", "GENEL", "Dil", "Arayüzün dili. Klasör adları da bu dilde görünür."),
        ("klasor", "GENEL", "Sunucu klasörü", "Yeni sunucuların kurulacağı yer. Enter ile değiştir."),
        ("masaustu", "GENEL", "Masaüstü kısayolu", "Enter ile aç ya da kapat."),
        ("baslat", "GENEL", "Başlat menüsü kısayolu", "Enter ile aç ya da kapat."),
        ("yazi", "GENEL", "Yazı boyutu", "← → ile ayarla. Pencere yeni boyuta göre büyür ya da küçülür."),
        ("font", "GENEL", "Yazı tipi", "Gizli kodla açılan yazı tipi. ← → ile Cascadia Mono ile SyHost Craft arasında geç."),
        ("arkadas", "SUNUCU", "Arkadaş bağlantısı (playit)", "Arkadaşlarının internetten bağlanması için. Enter ile kur ya da yeniden bağla."),
        ("java", "SUNUCU", "Java", "Bulunan Java sürümleri. Enter ile Java 21'i SyHost klasörüne indir."),
        ("oyuncu", "SUNUCU", "Maksimum oyuncu", "Yeni kurulan sunucular için. ← → ile ayarla."),
        ("yedek", "SUNUCU", "Otomatik yedek", "Sunucu açıkken dünya kaç saatte bir yedeklensin. 0 = kapalı."),
        ("sakla", "SUNUCU", "Saklanacak yedek", "Her sunucuda tutulacak en yeni yedek sayısı."),
        ("cokme", "SUNUCU", "Çökerse yeniden başlat", "Sunucu beklenmedik şekilde kapanırsa 10 saniye sonra yeniden açılır."),
        ("guncelleme", "SYHOST", "Güncelleme", "SyHost'un yeni sürümlerine GitHub'dan bakılır. Otomatik: indirilir ve bir sonraki açılışta kurulur. Sor: yalnızca haber verir, Enter ile kurarsın. Dosyanın SHA-256 karması doğrulanmazsa hiçbir şey değişmez."),
        ("vurgu", "SYHOST", "Vurgu rengi", "Arayüzün ana rengi. ← → ile 6 renk arasında geç. Gri ve beyaz tonlar değişmez."),
        ("tuslar", "SYHOST", "Tuşlar", "İşlev tuşlarını (F1, F2, F7 vb.) kendine göre değiştir. Enter ile aç."),
        ("olaylar", "SYHOST", "Sunucu olayları", "Sunucu kapanırken, açılınca, oyuncu girip çıkınca, çökünce mesaj ve ses. Enter ile aç. Hepsi varsayılan olarak kapalı."),
        ("arkaplan", "SYHOST", "Arka plan", "Menülerdeki arka plan: yıldızlar, yağmur, su dalgaları, ateş, kar, ateş böcekleri ya da kapalı. ← → ile seç; arkada hemen görürsün."),
        ("yogunluk", "SYHOST", "Efekt yoğunluğu", "Arka plan efektinin yoğunluğu: 1 (az) - 5 (çok). 3 varsayılandır. ← → ile ayarla."),
        ("ac", "SYHOST", "Klasörü aç", "SyHost klasörünü Explorer'da açar."),
        ("kaldir", "SYHOST", "SyHost'u kaldır", "Kısayolları ve klasör dışındaki izleri kaldırır; istersen klasörü de siler."),
        ("gizli", "SYHOST", "", ""),   // boş görünen gizli satır: kod burada girilir
    };

    // Görünen satırlar: yazı tipi satırı yalnızca gizli kod girildiyse
    (string Key, string Group, string Label, string Help)[] VisibleSettings() => Array.FindAll(SettingRows, r => (r.Key != "font" || Cfg.gizliKod == true) && (!(r.Key is "guncelleme" or "vurgu" or "tuslar" or "olaylar" or "arkaplan" or "yogunluk") || ShowSelf));

    void OpenSettings()
    {
        SetSel = 0; SetNote = null; KonamiPos = 0;
        Screen = "settings";
        ResetFrame();
    }

    string OnOff(bool on) => on ? c.green + "● " + Lang.L("açık") + R : c.dim + "○ " + Lang.L("kapalı") + R;

    string ShortcutValue(int i)
    {
        var st = ShortcutState(i);
        if (st == Shortcuts.State.Ours) return OnOff(true);
        if (st == Shortcuts.State.OtherLive) return c.yellow + "● " + Lang.L("başka bir SyHost'u açıyor") + R;
        return OnOff(false);
    }

    string SettingValue(string key)
    {
        switch (key)
        {
            case "dil": return c.text + Lang.NameOf(Lang.Code) + R;
            case "klasor": return c.text + Cfg.sunucuKokKlasoru + R;
            case "masaustu": return ShortcutValue(0);
            case "baslat": return ShortcutValue(1);
            case "yazi": return c.text + (Cfg.yaziTipiBoyutu != 0 ? Cfg.yaziTipiBoyutu : 16) + R + c.dark + "   ‹ ›" + R;
            case "arkadas":
                if (PlayitOn()) return c.green + Lang.L("● açık (playit)") + R + "  " + Bo + c.cyan + Cfg.arkadasAdresi + R;
                if (HasFriendAddr) return c.yellow + Lang.L("● bağlanıyor") + R + "  " + Bo + c.cyan + Cfg.arkadasAdresi + R;
                return c.dim + Lang.L("kurulu değil") + R;
            case "java":
            {
                var parts = new List<string>();
                foreach (int m in new[] { 25, 21, 17, 8 }) parts.Add(FindJava(m) != null ? c.text + m + " " + c.green + "✓" + R : c.dark + m + " —" + R);
                return string.Join("   ", parts);
            }
            case "oyuncu": return c.text + MaxPlayers + R + c.dark + "   ‹ ›" + R;
            case "yedek": return c.text + (Cfg.otomatikYedekSaat <= 0 ? Lang.L("kapalı") : Lang.L("{0} saatte bir", Cfg.otomatikYedekSaat)) + R + c.dark + "   ‹ ›" + R;
            case "sakla": return c.text + Cfg.saklanacakYedek + R + c.dark + "   ‹ ›" + R;
            case "cokme": return OnOff(Cfg.cokerseYenidenBaslat);
            case "font": return c.text + (Cfg.yaziTipi == "craft" ? "SyHost Craft" : "Cascadia Mono") + R + c.dark + "   ‹ ›" + R;
            case "guncelleme": return SelfUpdateValue();
            case "vurgu": return AccentValue();
            case "arkaplan": return AmbModeValue();
            case "yogunluk": return AmbLevelValue();
            case "tuslar": return c.text + (Cfg.tuslar != null && Cfg.tuslar.Count > 0 ? Lang.L("{0} değişti", Cfg.tuslar.Count) : Lang.L("varsayılan")) + R;
            case "olaylar": { int on = Cfg.olaylar == null ? 0 : ServerEvents.All.Count(e => ServerEvents.Enabled(Cfg.olaylar, e.Id)); return on == 0 ? c.dim + Lang.L("hepsi kapalı") + R : c.green + Lang.L("{0} açık", on) + R; }
            case "ac": return c.dim + AppRoot + R;
            default: return "";
        }
    }

    private partial List<string> RenderSettings(int W, int H)
    {
        var rows = new List<string>
        {
            "",
            "  " + Bo + c.brass + Lang.L("AYARLAR") + R + "   " + VersionLine(),
        };
        var vis = VisibleSettings();
        SetSel = Math.Min(SetSel, vis.Length - 1);
        string group = null;
        for (int i = 0; i < vis.Length; i++)
        {
            var s = vis[i];
            if (s.Group != group) { group = s.Group; rows.Add(""); rows.Add(Rule(Lang.L(group), W)); }
            bool sel = i == SetSel;
            // Gizli satır: boş görünür (arka plandaki yıldızlar geçer); üstüne gelince silik üç nokta
            if (s.Key == "gizli") { rows.Add(sel ? "    " + c.dark + "· · ·" + R : ""); continue; }
            string label = s.Key == "kaldir" ? (sel ? Bo + c.red : c.red) + Lang.L(s.Label) : (sel ? Bo + c.text : c.soft) + Lang.L(s.Label);
            string line = "  " + (sel ? c.brass + Bo + "❯" : " ") + R + " " + PadV(label, 30) + "  " + SettingValue(s.Key);
            rows.Add(sel ? SelLine(line, W) : line);
        }
        rows.Add("");
        var cur = vis[SetSel];
        if (cur.Key == "gizli") SecretRows(rows, W);
        else
        {
            var lines = new List<string>();
            foreach (string l in WordWrap(Lang.L(cur.Help), Math.Min(W, 90) - 6)) lines.Add(c.soft + l + R);
            if (SetNote != null) foreach (string l in WordWrap(SetNote, Math.Min(W, 90) - 6)) lines.Add(SetNoteCol + l + R);
            foreach (string l in Card(Up(Lang.L(cur.Label)), lines, Math.Min(W, 90))) rows.Add(" " + l);
        }

        while (rows.Count < H - 2) rows.Add("");
        UpdateSky(W, H, 0.07, 1, false, 0.75);
        for (int r1 = 0; r1 < rows.Count; r1++) if (rows[r1] == "") rows[r1] = SkySeg(r1, 0, W);
        rows.Add(c.dark + new string('─', W) + R);
        rows.Add(" " + Key("↑↓", Lang.L("seç")) + Key("Enter", Lang.L("değiştir")) + Key("← →", Lang.L("ayarla")) + Key("Esc", Lang.L("geri")));
        return rows;
    }

    // Gizli satır seçiliyken: SYHOST logosu (her doğru tuşta parlar) ve kodun tuşları (doğru basılanlar yanar)
    void SecretRows(List<string> rows, int W)
    {
        double now = T();
        bool exploding = now - KonamiAt >= 0 && now - KonamiAt < 2.4;
        double shine = KonamiPos > 0 ? (double)KonamiPos / Fx.Konami.Length * (LogoW + 16) - 8 : -100;
        KonamiOy = rows.Count + 3; KonamiOx = 4 + LogoW / 2;
        var logo = RenderLogo(1.0, shine);
        foreach (string l in logo) rows.Add(exploding ? "" : "    " + l);
        rows.Add("");
        double fe = now - KonamiFail;
        bool fail = fe >= 0 && fe < 0.5;
        string seq = fail ? Ps.Rep(" ", Ps.Int(Math.Abs(Math.Sin(fe * 50)) * 2)) : "";
        for (int i = 0; i < Fx.KonamiShown.Length; i++)
            seq += (fail ? c.red + Bo : i < KonamiPos ? c.brass + Bo : c.dark) + Fx.KonamiShown[i] + R + (i < Fx.KonamiShown.Length - 1 ? "  " : "");
        rows.Add("    " + seq);
        if (Cfg.gizliKod == true && !exploding) { rows.Add(""); rows.Add("    " + c.green + Lang.L("Gizli yazı tipi açık. GENEL → Yazı tipi satırından değiştirebilirsin.") + R); }
    }

    // Gizli satırda tuşlar: Esc satırdan çıkar, diğerleri kodu yazar
    void SecretKey(ConsoleKeyInfo k)
    {
        if (k.Key == ConsoleKey.Escape) { SetSel = Math.Max(0, SetSel - 1); KonamiPos = 0; return; }
        int r = Fx.KonamiStep(KonamiPos, LetterKey(k).ToString());
        if (r < 0) { KonamiPos = 0; KonamiFail = T(); return; }
        KonamiPos = r;
        if (r < Fx.Konami.Length) return;
        // Tamam: efekt, yazı tipi açılır ve kalıcı olur
        KonamiPos = 0; KonamiAt = T();
        // Yazı tipi satırı ilk kez görünür (üstte): seçim gizli satırda kalsın, kayıp "kaldır"a gelmesin
        if (Cfg.gizliKod != true) SetSel++;
        Cfg.gizliKod = true; Cfg.yaziTipi = "craft"; SaveConfig();
        ApplyFont();
    }

    private partial void HandleSettingsKey(ConsoleKeyInfo k, bool ctrl)
    {
        var vis = VisibleSettings();
        int n = vis.Length;
        string key = vis[Math.Min(SetSel, n - 1)].Key;
        if (key == "gizli") { SecretKey(k); return; }
        switch (k.Key)
        {
            case ConsoleKey.UpArrow: SetSel = (SetSel + n - 1) % n; SetNote = null; return;
            case ConsoleKey.DownArrow: SetSel = (SetSel + 1) % n; SetNote = null; return;
            case ConsoleKey.Escape: case ConsoleKey.F9: Screen = "home"; ResetFrame(); return;
            case ConsoleKey.LeftArrow: SettingAdjust(key, -1); return;
            case ConsoleKey.RightArrow: SettingAdjust(key, +1); return;
            case ConsoleKey.Enter: SettingEnter(key); return;
        }
    }

    void SettingAdjust(string key, int d)
    {
        switch (key)
        {
            case "dil":
            {
                int i = Array.FindIndex(Lang.Languages, l => l.Code == Lang.Code);
                int n = Lang.Languages.Length;
                SetLanguage(Lang.Languages[((i + d) % n + n) % n].Code);
                return;
            }
            case "yazi":
                Cfg.yaziTipiBoyutu = Math.Clamp((Cfg.yaziTipiBoyutu != 0 ? Cfg.yaziTipiBoyutu : 16) + d, 10, 36);
                SaveConfig();
                Native.SetFont(CurrentFace(), (short)Cfg.yaziTipiBoyutu);
                ResetFrame();
                return;
            case "oyuncu": MaxPlayers = Math.Clamp(MaxPlayers + d, 1, 200); Cfg.maksOyuncu = MaxPlayers; SaveConfig(); return;
            case "yedek": Cfg.otomatikYedekSaat = Math.Clamp((int)Math.Round(Cfg.otomatikYedekSaat) + d, 0, 24); SaveConfig(); return;
            case "sakla": Cfg.saklanacakYedek = Math.Clamp(Cfg.saklanacakYedek + d, 1, 100); SaveConfig(); return;
            case "cokme": Cfg.cokerseYenidenBaslat = !Cfg.cokerseYenidenBaslat; SaveConfig(); return;
            case "font": Cfg.yaziTipi = Cfg.yaziTipi == "craft" ? "" : "craft"; SaveConfig(); ApplyFont(); return;
            case "guncelleme": SelfUpdateAdjust(d); return;
            case "vurgu": AccentAdjust(d); return;
            case "arkaplan": AmbAdjustMode(d); return;
            case "yogunluk": AmbAdjustLevel(d); return;
            case "masaustu": case "baslat": SettingEnter(key); return;
        }
    }

    void SettingEnter(string key)
    {
        SetNote = null;
        switch (key)
        {
            case "dil": SettingAdjust("dil", +1); return;
            case "klasor":
            {
                string picked = TestMode ? null : Native.PickFolder(Lang.L("Yeni sunucuların kurulacağı klasörü seç"), Directory.Exists(Cfg.sunucuKokKlasoru) ? Cfg.sunucuKokKlasoru : AppRoot);   // test modunda pencere açılmaz
                ResetFrame();
                if (string.IsNullOrEmpty(picked)) return;
                if (Portable.IsInOneDrive(picked)) { SetNote = Lang.L("Bu klasör OneDrive ile eşitleniyor. Sunucu dosyaları büyük ve sürekli değişir; OneDrive dışında bir yer önerilir."); SetNoteCol = c.yellow; }
                Cfg.sunucuKokKlasoru = picked; SaveConfig();
                return;
            }
            case "masaustu": case "baslat":
            {
                bool desk = Shortcuts.StateOf(Shortcuts.DesktopPath, ExePath) == Shortcuts.State.Ours;
                bool start = Shortcuts.StateOf(Shortcuts.StartMenuPath, ExePath) == Shortcuts.State.Ours;
                if (key == "masaustu") desk = !desk; else start = !start;
                ApplyShortcuts(desk, start);
                return;
            }
            case "arkadas": StartFirstRun("arkadas"); ResetFrame(); return;
            case "java":
                if (FindJava(21) != null) { SetNote = Lang.L("Java 21 hazır"); SetNoteCol = c.green; return; }
                StartFirstRun("java"); ResetFrame(); return;
            case "yazi": case "oyuncu": case "yedek": case "sakla": SettingAdjust(key, +1); return;
            case "cokme": case "font": SettingAdjust(key, +1); return;
            case "guncelleme": SelfUpdateEnter(); return;
            case "vurgu": AccentAdjust(+1); return;
            case "arkaplan": AmbAdjustMode(+1); return;
            case "yogunluk": AmbAdjustLevel(+1); return;
            case "tuslar": OpenKeys(); return;
            case "olaylar": OpenEvents(); return;
            case "ac": if (!TestMode) { try { Process.Start(new ProcessStartInfo("explorer.exe", "\"" + AppRoot + "\"") { UseShellExecute = true }); } catch { } } return;
            case "kaldir": StartUninstall(); return;
        }
    }

    /// <summary>Dili hemen değiştir (yeniden başlatmadan): metinler, klasör adları ve kısayol açıklamaları.</summary>
    void SetLanguage(string code)
    {
        Lang.Code = code; Cfg.dil = code; SaveConfig();
        InitTables();
        WorldSizeCache.Clear();   // "henüz oluşmadı" gibi yazılar yeni dilde yeniden hesaplansın
        RefreshFolderLook();
        string desc = Lang.L("SyHost - modlu Minecraft sunucu merkezi");
        if (ShortcutsWritable)
            foreach (string lnk in Shortcuts.Locations())
                try { if (Shortcuts.StateOf(lnk, ExePath) == Shortcuts.State.Ours) Shortcuts.Write(lnk, ExePath, desc); } catch { }
        ResetFrame();
    }
}
