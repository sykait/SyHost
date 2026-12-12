// =====================================================================
//  SyHost - sunucu profili ekranı (açıklama, simge, oyun ayarları, beyaz liste)
//  Mantık iki sürümde ortak: legacy\src\SyHost.Profile.cs (ProfileState, MotdDoc, ...).
//  Terminal karşılığı: SyHost.ps1 Open-Profile, Render-Profile, Handle-ProfileKey, Exit-Profile.
// =====================================================================
namespace SyHost;

sealed partial class App
{
    public ProfileState Prof;
    public ServerEntry ProfSrv;
    public int SrvMax;   // açık sunucunun server.properties'teki max-players (0: bilinmiyor)

    int ShownMax => SrvMax > 0 ? SrvMax : MaxPlayers;

    static readonly Dictionary<string, string> DiffName = new() { ["peaceful"] = "Barışçıl", ["easy"] = "Kolay", ["normal"] = "Normal", ["hard"] = "Zor" };
    static readonly Dictionary<string, string> ModeName = new() { ["survival"] = "Hayatta kalma", ["creative"] = "Yaratıcı", ["adventure"] = "Macera" };

    /// <summary>server.properties'teki max-players (yoksa 0).</summary>
    static int ReadMaxPlayers(string dir)
    {
        try { var p = ServerProps.Read(Path.Combine(dir ?? "", "server.properties")); return p.TryGetValue("max-players", out string v) && int.TryParse(v.Trim(), out int n) ? n : 0; }
        catch { return 0; }
    }

    void OpenProfile(ServerEntry srv, string ret)
    {
        if (srv == null) return;
        if (UiMode == "kucuk") SetUiMode("buyuk");
        ProfSrv = srv;
        Prof = ProfileState.Load(srv.klasor, srv.ad);
        Prof.Return = ret;
        Prof.IdleMin = srv.bosKapat ?? 0;
        Prof.RamBack = srv.ramGeri != false;
        ProfileState.ShowGc = ShowSelf;
        Prof.GcPct = srv.gcEsik ?? 0;
        Screen = "profile";
        ResetFrame();
    }

    bool ProfRunning => Prof != null && Prof.Return == "server" && S != null && S.Running;

    void ProfNote(string kind, string msg) { Prof.NoteKind = kind; Prof.Note = msg; }

    void ExitProfile()
    {
        var p = Prof;
        bool saved;
        if (TestMode) { p.SyncMotd(); saved = p.Changes.Count > 0; }
        else
        {
            try { saved = p.Save(); }
            catch (Exception ex) { ProfNote("error", Lang.L("Kaydedilemedi: {0}", ex.Message)); return; }
            // Sunucu ayarları (sunucular.json): boşken kapat, boşta RAM'i geri ver
            if (p.ExtraDirty && ProfSrv != null)
            {
                ProfSrv.bosKapat = p.IdleMin > 0 ? p.IdleMin : null;
                ProfSrv.ramGeri = p.RamBack ? null : false;
                ProfSrv.gcEsik = p.GcPct > 0 ? p.GcPct : null;
                SaveServers(); p.ExtraDirty = false; saved = true;
            }
        }
        if (p.Return == "server") SrvMax = TestMode ? SrvMax : ReadMaxPlayers(Cur?.klasor);
        if (p.Restart && ProfRunning) { p.Mode = "sor"; return; }
        LeaveProfile(saved);
    }

    void LeaveProfile(bool saved)
    {
        var p = Prof;
        if (p.Return == "server")
        {
            Screen = "server";
            if (saved || p.Restart) AddLog("ok", Lang.L("Profil kaydedildi. Sunucu bir sonraki açılışta yeni hâliyle görünür."));
        }
        else
        {
            Screen = "home";
            if (saved || p.Restart) ShowHomeMsg(Lang.L("{0} profili kaydedildi.", p.Name));
        }
        Prof = null;
        ResetFrame();
    }

    void HandleProfileKey(ConsoleKeyInfo k, bool ctrl)
    {
        var p = Prof;
        if (p == null) { Screen = "home"; return; }
        if (p.Mode == "sor")
        {
            if (k.Key == ConsoleKey.Enter)
            {
                Screen = "server"; Prof = null; ResetFrame();
                AddLog("panel", Lang.L("Yeniden başlatılıyor...")); StopServer("restart");
            }
            else if (k.Key == ConsoleKey.Escape) LeaveProfile(true);
            return;
        }
        if (p.Mode == "wl") { HandleWhitelistKey(k); return; }
        string f = p.FieldKey;
        bool motd = f == "motd1" || f == "motd2";
        int line = f == "motd2" ? 1 : 0;
        switch (k.Key)
        {
            case ConsoleKey.UpArrow: p.Field = (p.Field + ProfileState.Fields.Length - 1) % ProfileState.Fields.Length; p.Note = null; return;
            case ConsoleKey.DownArrow: p.Field = (p.Field + 1) % ProfileState.Fields.Length; p.Note = null; return;
            case ConsoleKey.LeftArrow: case ConsoleKey.RightArrow:
            {
                int d = k.Key == ConsoleKey.LeftArrow ? -1 : 1;
                if (f == "sablon")
                {
                    p.Template = p.Template < 0 ? (d > 0 ? 0 : Motd.TemplateCount - 1) : (p.Template + d + Motd.TemplateCount) % Motd.TemplateCount;
                    p.Motd = Motd.Template(p.Template, p.Name, Lang.L("Arkadaşlar sunucusu"));
                }
                else p.Change(d);
                return;
            }
            case ConsoleKey.Escape: case ConsoleKey.F7: ExitProfile(); return;
            case ConsoleKey.Enter:
                switch (f)
                {
                    case "motd1": p.Field = 1; return;
                    case "motd2": p.Field = 2; return;
                    case "simge": ProfPickIcon(); return;
                    case "beyaz": p.Mode = "wl"; p.WlInput = ""; p.WlSel = 0; p.Note = null; return;
                    case "sablon": return;
                    default: p.Change(1); return;
                }
            case ConsoleKey.Delete:
                if (motd) p.Motd.Clear(line);
                else if (f == "simge") ProfDefaultIcon();
                return;
            case ConsoleKey.Backspace: if (motd) p.Motd.Back(line); return;
            case ConsoleKey.F5: if (motd) p.Motd.B = !p.Motd.B; return;
            case ConsoleKey.F6: if (motd) p.Motd.I = !p.Motd.I; return;
            case ConsoleKey.F8: if (motd) p.Motd.Paint(line); return;
        }
        if (motd && k.KeyChar >= 32 && !ctrl) p.Motd.Type(line, k.KeyChar);
    }

    void ProfPickIcon()
    {
        var p = Prof;
        if (TestMode) return;
        string path = Native.PickFile(Lang.L("Simge için bir resim seç"), Lang.L("Resim (*.png;*.jpg;*.jpeg;*.gif;*.bmp)|*.png;*.jpg;*.jpeg;*.gif;*.bmp"));
        ResetFrame();
        if (string.IsNullOrEmpty(path)) return;
        string dst = Path.Combine(p.Dir, "server-icon.png");
        try { ServerIcon.Make(path, dst); }
        catch (PackError e) { ProfNote("error", e.Arg == null ? Lang.L(e.Key) : Lang.L(e.Key, e.Arg)); return; }
        catch (Exception e) { ProfNote("error", e.Message); return; }
        p.HasIcon = true; p.IconPx = ServerIcon.Pixels16(dst); p.Restart = true;
        ProfNote("ok", Lang.L("Simge hazır (64x64)."));
        RefreshFolderLook();
    }

    void ProfDefaultIcon()
    {
        var p = Prof;
        if (TestMode) return;
        string dst = Path.Combine(p.Dir, "server-icon.png");
        try { byte[] png = Asset("server-icon.png"); if (png != null) File.WriteAllBytes(dst, png); }
        catch (Exception e) { ProfNote("error", e.Message); return; }
        p.HasIcon = File.Exists(dst); p.IconPx = ServerIcon.Pixels16(dst); p.Restart = true;
        ProfNote("ok", Lang.L("SyHost simgesine dönüldü."));
    }

    void HandleWhitelistKey(ConsoleKeyInfo k)
    {
        var p = Prof;
        switch (k.Key)
        {
            case ConsoleKey.Escape: p.Mode = "liste"; p.Note = null; return;
            case ConsoleKey.UpArrow: if (p.Wl.Count > 0) p.WlSel = (p.WlSel + p.Wl.Count - 1) % p.Wl.Count; return;
            case ConsoleKey.DownArrow: if (p.Wl.Count > 0) p.WlSel = (p.WlSel + 1) % p.Wl.Count; return;
            case ConsoleKey.Backspace: if (p.WlInput.Length > 0) p.WlInput = p.WlInput.Substring(0, p.WlInput.Length - 1); return;
            case ConsoleKey.Delete:
            {
                if (p.Wl.Count == 0) return;
                string who = p.Wl[Math.Min(p.WlSel, p.Wl.Count - 1)];
                if (ProfRunning) { S.Send("whitelist remove " + who); AddLog("cmd", "whitelist remove " + who); }
                else if (!TestMode) { try { WhiteList.Remove(p.Dir, who); } catch (Exception e) { ProfNote("error", e.Message); return; } }
                p.Wl.RemoveAll(x => string.Equals(x, who, StringComparison.OrdinalIgnoreCase));
                p.WlSel = Math.Max(0, Math.Min(p.WlSel, p.Wl.Count - 1));
                ProfNote("ok", Lang.L("Listeden çıkarıldı: {0}", who));
                return;
            }
            case ConsoleKey.Enter:
            {
                string who = p.WlInput.Trim();
                if (who.Length == 0) return;
                if (!WhiteList.ValidName(who)) { ProfNote("error", Lang.L("Geçersiz oyuncu adı: '{0}'", who)); return; }
                if (p.Wl.Exists(x => string.Equals(x, who, StringComparison.OrdinalIgnoreCase))) { ProfNote("warn", Lang.L("{0} zaten listede.", who)); return; }
                if (ProfRunning) { S.Send("whitelist add " + who); AddLog("cmd", "whitelist add " + who); }
                else if (!TestMode)
                {
                    try { WhiteList.Add(p.Dir, who, p.Bool("online-mode", true)); }
                    catch (PackError e) { ProfNote("error", e.Arg == null ? Lang.L(e.Key) : Lang.L(e.Key, e.Arg)); return; }
                    catch (Exception e) { ProfNote("error", e.Message); return; }
                    p.Wl = WhiteList.Names(p.Dir);
                }
                if (ProfRunning || TestMode) p.Wl.Add(who);
                p.WlInput = "";
                ProfNote("ok", Lang.L("Listeye eklendi: {0}", who));
                return;
            }
        }
        if (k.KeyChar >= 32 && p.WlInput.Length < 16) p.WlInput += k.KeyChar;
    }

    // ---------- Çizim ----------
    string ProfOnOff(bool on) => on ? c.green + Bo + Up(Lang.L("açık")) + R : c.dim + Bo + Up(Lang.L("kapalı")) + R;

    string ProfValue(string f, bool sel)
    {
        var p = Prof;
        string arrows = sel ? c.dark + "   ‹ ›" + R : "";
        switch (f)
        {
            case "motd1": case "motd2":
            {
                var ln = p.Motd.Lines[f == "motd2" ? 1 : 0];
                string t = ln.Count > 0 ? Motd.Ansi(ln) : (sel ? "" : c.dark + Lang.L("(boş)") + R);
                return t + (sel ? c.brass + "▌" + R : "");
            }
            case "sablon": return sel ? c.brass + Bo + "‹ " + (p.Template >= 0 ? (p.Template + 1).ToString() : "-") + "/" + Motd.TemplateCount + " ›" + R : c.dim + Lang.L("← → ile seç") + R;
            case "simge": return (p.HasIcon ? c.text + Lang.L("var") : c.dim + Lang.L("yok")) + R + (sel ? c.dim + Lang.L("   Enter: resim seç · Del: SyHost simgesi") + R : "");
            case "online":
                return p.Bool("online-mode", true)
                    ? c.green + Bo + Up(Lang.L("açık")) + R + c.dim + Lang.L("   sadece orijinal Minecraft") + R + arrows
                    : c.yellow + Bo + Up(Lang.L("kapalı")) + R + c.yellow + Lang.L("   orijinal Minecraft'ı olmayanlar da girebilir") + R + arrows;
            case "oyuncu": return c.text + p.Int("max-players", 20) + R + arrows;
            case "beyaz": return ProfOnOff(p.Bool("white-list", false)) + c.dim + Lang.L("   {0} kişi", p.Wl.Count) + (sel ? Lang.L("   Enter: isimler") : "") + R + arrows;
            case "zorluk": { string v = p.Get("difficulty", "easy").Trim().ToLowerInvariant(); return c.text + (DiffName.TryGetValue(v, out string n) ? Lang.L(n) : v) + R + arrows; }
            case "mod": { string v = p.Get("gamemode", "survival").Trim().ToLowerInvariant(); return c.text + (ModeName.TryGetValue(v, out string n) ? Lang.L(n) : v) + R + arrows; }
            case "pvp": return ProfOnOff(p.Bool("pvp", true)) + arrows;
            case "gorus": return c.text + Lang.L("{0} chunk", p.Int("view-distance", 10)) + R + arrows;
            case "dunya":
            {
                string seed = p.Get("level-seed", "").Trim();
                string type = p.Get("level-type", "minecraft:normal").Trim();
                return c.text + Lang.L("Tohum: ") + R + (seed.Length > 0 ? c.text + seed : c.dim + Lang.L("rastgele")) + R + c.dark + "  ·  " + R + c.text + Lang.L("Tür: ") + R + c.text + type.Replace("minecraft:", "") + R + c.dim + Lang.L("   (değişmez)") + R;
            }
            case "hayvan": return ProfOnOff(p.Bool("spawn-animals", true)) + arrows;
            case "canavar": return ProfOnOff(p.Bool("spawn-monsters", true)) + arrows;
            case "koylu": return ProfOnOff(p.Bool("spawn-npcs", true)) + arrows;
            case "komutblok": return ProfOnOff(p.Bool("enable-command-block", false)) + arrows;
            case "ucma": return ProfOnOff(p.Bool("allow-flight", false)) + arrows;
            case "nether": return ProfOnOff(p.Bool("allow-nether", true)) + arrows;
            case "yapilar": return ProfOnOff(p.Bool("generate-structures", true)) + arrows;
            case "koruma": return c.text + Lang.L("{0} blok", p.Int("spawn-protection", 16)) + R + arrows;
            case "bosKapat": return (p.IdleMin > 0 ? c.green + Bo + Lang.L("{0} dk sonra kapat", p.IdleMin) : c.dim + Bo + Up(Lang.L("kapalı"))) + R + arrows;
            case "ramGeri": return ProfOnOff(p.RamBack) + arrows;
            case "gcEsik": return (p.GcPct > 0 ? c.green + Bo + Lang.L("%{0} dolunca", p.GcPct) : c.dim + Bo + Up(Lang.L("kapalı"))) + R + arrows;
        }
        return "";
    }

    static readonly string[] ProfLabels = { "Açıklama 1. satır", "Açıklama 2. satır", "Hazır açıklama", "Simge", "Online mod", "Maks. oyuncu", "Beyaz liste", "Zorluk", "Oyun modu", "PvP", "Görüş mesafesi",
        "Dünya", "Hayvan üremesi", "Canavar üremesi", "Köylü üremesi", "Komut blokları", "Uçma izni", "Nether", "Yapılar", "Spawn koruması", "Boşken kapat", "Boşta RAM'i geri ver", "Java belleğini temizle" };

    List<string> ProfHelp(string f)
    {
        var p = Prof;
        var l = new List<string>();
        switch (f)
        {
            case "motd1": case "motd2":
                l.Add(Lang.L("Yaz: harf ekler · ← → renk · F5 kalın · F6 italik · F8 satırı boya · Del satırı sil"));
                l.Add(Lang.L("Şu anki biçim: ") + Motd.ColorAnsi(p.Motd.Color) + "■ " + Lang.L(Motd.Names[p.Motd.Color + 1]) + R
                    + (p.Motd.B ? c.text + Bo + Lang.L("  kalın") + R : "") + (p.Motd.I ? c.text + Lang.L("  italik") + R : ""));
                break;
            case "sablon": l.Add(Lang.L("← → ile hazır açıklamalardan birini seç; sonra satırları istediğin gibi değiştirebilirsin.")); break;
            case "simge": l.Add(Lang.L("Bilgisayarından bir resim seç (png, jpg); SyHost onu ortadan kırpıp 64x64 yapar.")); break;
            case "online":
                l.Add(Lang.L("KAPALI: orijinal Minecraft'ı olmayan arkadaşların da girebilir (TLauncher gibi)."));
                l.Add(Lang.L("Dikkat: o zaman herkes istediği isimle girebilir; beyaz listeyi açman önerilir."));
                break;
            case "oyuncu": l.Add(Lang.L("Aynı anda en fazla kaç kişi girebilir.")); break;
            case "beyaz": l.Add(Lang.L("Açıksa sadece listedeki oyuncular girebilir. Enter ile isim ekle ya da çıkar.")); break;
            case "zorluk": l.Add(Lang.L("Canavarların ne kadar zorlu olduğu.")); break;
            case "mod": l.Add(Lang.L("Yeni giren oyuncuların oyun modu.")); break;
            case "pvp": l.Add(Lang.L("Kapalıysa oyuncular birbirine zarar veremez.")); break;
            case "gorus": l.Add(Lang.L("Oyuncuların ne kadar uzağı görebileceği. Yüksek değer bilgisayarı yorar.")); break;
            case "dunya": l.Add(Lang.L("Tohum ve dünya türü sadece dünya ilk oluşturulurken geçerlidir; sonradan değişmez. Yeni dünyada farklı bir tohum için sunucuyu yeniden kur.")); break;
            case "hayvan": l.Add(Lang.L("Kapalıysa inek, koyun gibi hayvanlar doğmaz.")); break;
            case "canavar": l.Add(Lang.L("Kapalıysa zombi, creeper gibi canavarlar doğmaz.")); break;
            case "koylu": l.Add(Lang.L("Kapalıysa yeni köylüler ve gezgin tüccar doğmaz.")); break;
            case "komutblok": l.Add(Lang.L("Açıksa komut blokları çalışır. Bazı mod paketleri bunu ister.")); break;
            case "ucma": l.Add(Lang.L("Kapalıysa uçma modları olmadan havada kalan oyuncular atılır. Modlu uçma (jetpack, elytra) için açık bırak.")); break;
            case "nether": l.Add(Lang.L("Kapalıysa Nether portalları çalışmaz.")); break;
            case "yapilar": l.Add(Lang.L("Kapalıysa yeni açılan bölgelerde köy, kale gibi yapılar oluşmaz. Mevcut bölgeler değişmez.")); break;
            case "koruma": l.Add(Lang.L("Başlangıç noktasının çevresinde (blok) sadece yöneticiler inşa edebilir. 0 = kapalı.")); break;
            case "bosKapat": l.Add(Lang.L("Kimse yokken bu süre dolunca sunucu kendiliğinden kapanır, RAM boşalır. Kapanınca arkadaşların giremez; SyHost'ta 'baslat' yaz.")); break;
            case "gcEsik": l.Add(Lang.L("Sunucunun Java belleği bu oranda dolunca SyHost Java'ya çöp topla komutu gönderir; dolu görünen ama kullanılmayan bellek geri alınır. Sunucu bir an takılabilir. jcmd gerekir (JDK); SyHost'un indirdiği Java'da (JRE) yoktur.")); break;
            case "ramGeri": l.Add(Lang.L("Açıksa sunucu sakinken kullanılmayan RAM Windows'a geri verilir. Yeniden başlatınca geçerli olur.")); break;
        }
        return l;
    }

    List<string> RenderProfile(int W, int H)
    {
        var rows = new List<string>();
        var p = Prof;
        if (p == null) { while (rows.Count < H) rows.Add(""); return rows; }
        bool online = p.Bool("online-mode", true);
        rows.Add("");
        rows.Add("  " + Bo + c.brass + Lang.L("SUNUCU PROFİLİ") + R + c.dim + "   " + p.Name + R);
        rows.Add("");
        rows.Add(Rule(Lang.L("MINECRAFT'TA BÖYLE GÖRÜNÜR"), W));
        rows.Add("");
        // Önizleme: soldaki simge, yanında Minecraft'ın sunucu listesindeki satırlar
        string[] icon = ServerIcon.Rows(p.IconPx);
        string right = c.soft + "0/" + p.Int("max-players", 20) + R + " " + c.green + "▂▄▆█" + R;
        string[] text =
        {
            c.text + p.Name + R + c.dark + Lang.L("   ← bu adı her oyuncu kendi listesinde yazar") + R,
            Motd.Ansi(p.Motd.Lines[0]),
            Motd.Ansi(p.Motd.Lines[1]),
            "",
            online ? "" : c.yellow + "▲ " + Lang.L("Online mod kapalı: orijinal Minecraft'ı olmayanlar da girebilir.") + R,
        };
        int textW = Math.Max(20, Math.Min(90, W - 30));
        for (int i = 0; i < 8; i++)
        {
            string t = i >= 1 && i <= 5 ? text[i - 1] : "";
            string r = i == 1 ? right : "";
            rows.Add("    " + icon[i] + "   " + PadV(t, textW) + "  " + r);
        }
        rows.Add("");
        if (p.Mode == "wl")
        {
            rows.Add(Rule(Lang.L("BEYAZ LİSTE"), W, c.dim + " " + Lang.L("{0} kişi", p.Wl.Count) + " " + R));
            rows.Add("");
            rows.Add("  " + c.soft + Lang.L("Açıksa sadece bu oyuncular girebilir. Şu an: ") + R + ProfOnOff(p.Bool("white-list", false)));
            rows.Add("");
            if (p.Wl.Count == 0) rows.Add("   " + c.dim + Lang.L("Listede kimse yok.") + R);
            int start = Math.Max(0, Math.Min(p.WlSel - 7, p.Wl.Count - 8));
            for (int i = start; i < Math.Min(p.Wl.Count, start + 8); i++)
                rows.Add("   " + (i == p.WlSel ? c.brass + Bo + "❯ " + c.text : "  " + c.soft) + p.Wl[i] + R);
            rows.Add("");
            rows.Add("  " + c.soft + Lang.L("Eklenecek isim: ") + R + c.brass + Bo + "❯ " + R + Bo + c.text + p.WlInput + R + c.brass + "▌" + R);
            if (ProfRunning) rows.Add("  " + c.dim + Lang.L("Sunucu açık: değişiklik hemen geçerli olur.") + R);
        }
        else if (p.Mode == "sor")
        {
            rows.Add(Rule(Lang.L("KAYDEDİLDİ"), W));
            rows.Add("");
            rows.Add("  " + c.green + Bo + Lang.L("Profil kaydedildi.") + R);
            rows.Add("  " + c.soft + Lang.L("Sunucu açık; yeni açıklama, simge ve ayarlar yeniden başlatınca görünür.") + R);
            rows.Add("");
            rows.Add("  " + Pill("240;240;240", "18;18;20", "Enter") + c.text + Lang.L(" Şimdi yeniden başlat   ") + R + Pill("50;50;56", "235;235;235", "Esc") + c.text + Lang.L(" Sonra") + R);
        }
        else
        {
            // Ayar listesi pencereye sığmazsa seçili satırın çevresi görünür; ▲ ▼ başka satırların olduğunu gösterir
            var helpRows = new List<string>();
            foreach (string l in ProfHelp(p.FieldKey)) foreach (string w in WordWrap(l, W - 6)) helpRows.Add("  " + c.dim + w + R);
            int noteN = string.IsNullOrEmpty(p.Note) ? 0 : 2;
            int avail = H - 2 - rows.Count - 2 - 1 - helpRows.Count - noteN;
            var entries = new List<(int Idx, string Line)>();
            for (int i = 0; i < ProfileState.Fields.Length; i++)
            {
                bool sel = i == p.Field;
                string f = ProfileState.Fields[i];
                string label = Lang.L(ProfLabels[i]);
                string lc = f == "online" && !online ? c.yellow : sel ? Bo + c.text : c.soft;
                entries.Add((i, "  " + (sel ? c.brass + Bo + "❯ " : "  ") + R + lc + label + R + Ps.Rep(" ", Math.Max(1, 22 - VLen(label))) + ProfValue(f, sel)));
                if (i == 1 || i == 3 || i == 6 || i == 10 || i == 19) entries.Add((-1, ""));
            }
            int selPos = entries.FindIndex(e => e.Idx == p.Field);
            int total = entries.Count;
            int vis = Math.Max(5, Math.Min(total, avail));
            int start = total <= vis ? 0 : Math.Max(0, Math.Min(selPos - vis / 2, total - vis));
            string more = (start > 0 ? " ▲" : "") + (start + vis < total ? " ▼" : "");
            rows.Add(Rule(Lang.L("AYARLAR"), W, more.Length > 0 ? c.dim + more + " " + R : ""));
            rows.Add("");
            for (int i = start; i < Math.Min(total, start + vis); i++) rows.Add(entries[i].Line);
            rows.Add("");
            foreach (string l in helpRows) rows.Add(l);
        }
        if (!string.IsNullOrEmpty(p.Note))
        {
            rows.Add("");
            string col = p.NoteKind == "error" ? c.red : p.NoteKind == "warn" ? c.yellow : c.green;
            rows.Add("  " + col + "● " + p.Note + R);
        }
        while (rows.Count < H - 2) rows.Add("");
        while (rows.Count > H - 2 && rows.Count > 0) rows.RemoveAt(rows.Count - 1);
        rows.Add(c.dark + Ps.Rep("─", W) + R);
        if (p.Mode == "wl") rows.Add(" " + Key(Lang.L("yaz"), Lang.L("isim")) + Key("Enter", Lang.L("ekle")) + Key("↑↓", Lang.L("seç")) + Key("Del", Lang.L("çıkar")) + Key("Esc", Lang.L("geri")));
        else if (p.Mode == "sor") rows.Add(" " + Key("Enter", Lang.L("yeniden başlat")) + Key("Esc", Lang.L("sonra")));
        else rows.Add(" " + Key("↑↓", Lang.L("seç")) + Key("← →", Lang.L("değiştir")) + Key("Enter", Lang.L("aç")) + Key("Esc", Lang.L("kaydet ve çık")));
        return rows;
    }
}
