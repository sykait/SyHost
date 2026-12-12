// =====================================================================
//  SyHost - yeni sunucu: kaynak seçimi (Modrinth paketi, CurseForge/Prism .zip, hazır klasör)
//  Terminal karşılığı: SyHost.ps1 Render-Source, Handle-SourceKey, Pick-Source, Start-Prepare, Poll-Prepare.
//  Çeviri mantığı iki sürümde ortak: legacy\src\SyHost.Import.cs (PackImport).
// =====================================================================
namespace SyHost;

sealed partial class App
{
    /// <summary>Kaynak seçenekleri: 0 .mrpack, 1 .zip (CurseForge, Prism...), 2 klasör, 3 Modrinth'te ara.</summary>
    const int SourceCount = 4;

    string ImportTmpDir => Path.Combine(Data, "tmp");

    /// <summary>Eski içe aktarma dosyalarını sil (yarım kalmış kurulumlardan): bir saatten eski olanlar.</summary>
    void CleanImportTemp()
    {
        try
        {
            if (!Directory.Exists(ImportTmpDir)) return;
            foreach (string f in Directory.GetFiles(ImportTmpDir, "import-*.mrpack*"))
                if ((DateTime.Now - File.GetLastWriteTime(f)).TotalHours >= 1) { try { File.Delete(f); } catch { } }
        }
        catch { }
    }

    /// <summary>Sihirbazdan çıkarken içe aktarmadan kalan geçici paketi sil.</summary>
    void DropTemp(WizardState w)
    {
        if (w == null || string.IsNullOrEmpty(w.TempPack)) return;
        try { File.Delete(w.TempPack); } catch { }
        w.TempPack = null;
    }

    // ---------- Kaynak seçimi ekranı ----------
    List<string> RenderSource(int W, int H)
    {
        var rows = new List<string>();
        var wz = Wiz;
        rows.Add("");
        rows.Add("  " + Bo + c.brass + Lang.L("YENİ SUNUCU KURULUMU") + R);
        rows.Add("");
        if (Ps.Eq(wz.Step, "ara"))
        {
            rows.Add(Rule(Lang.L("MODRINTH'TE ARA"), W));
            rows.Add("");
            rows.Add("  " + c.soft + Lang.L("Paket adını yaz:") + R);
            rows.Add("  " + c.brass + Bo + "❯ " + R + Bo + c.text + wz.Name + R + c.brass + "▌" + R);
            if (!string.IsNullOrEmpty(wz.Note)) { rows.Add(""); foreach (string l in WordWrap(wz.Note, W - 6)) rows.Add("  " + c.yellow + l + R); }
            rows.Add("");
            rows.Add("  " + Key("Enter", Lang.L("ara")) + Key("Esc", Lang.L("geri")));
        }
        else if (Ps.In(wz.Step, "arayor", "indir"))
        {
            bool dl = Ps.Eq(wz.Step, "indir");
            rows.Add(Rule(dl ? Lang.L("PAKET İNDİRİLİYOR") : Lang.L("ARANIYOR"), W));
            rows.Add("");
            rows.Add("   " + c.brass + Pulse() + R + " " + Shimmer((dl ? Lang.L("{0} indiriliyor", wz.Info?.Name ?? wz.Name) : Lang.L("Modrinth'te aranıyor")) + "…", new[] { 110, 110, 120 }, new[] { 255, 60, 70 }));
        }
        else if (Ps.Eq(wz.Step, "sonuc"))
        {
            rows.Add(Rule(Lang.L("SONUÇLAR"), W, c.dim + " " + wz.Name + " " + R));
            rows.Add("");
            for (int i = 0; i < wz.Hits.Count; i++)
            {
                bool sel = i == wz.WorldSel;
                ModrinthHit h = wz.Hits[i];
                rows.Add("   " + (sel ? c.brass + Bo + "❯ " + c.text : "  " + c.soft) + h.Title + R + c.dim + "   " + Lang.L("{0} indirme", FormatCount(h.Downloads)) + R);
                rows.Add("       " + c.dim + (h.Description ?? "").Replace("\n", " ") + R);
            }
            if (wz.Hits.Count == 0) rows.Add("   " + c.dim + Lang.L("Bu aramada paket çıkmadı.") + R);
            if (!string.IsNullOrEmpty(wz.Note)) { rows.Add(""); foreach (string l in WordWrap(wz.Note, W - 6)) rows.Add("  " + c.yellow + l + R); }
            rows.Add("");
            rows.Add("  " + Key("↑↓", Lang.L("seç")) + Key("Enter", Lang.L("indir ve kur")) + Key("Esc", Lang.L("yeni arama")));
        }
        else if (Ps.Eq(wz.Step, "hazirla"))
        {
            rows.Add(Rule(Lang.L("PAKET HAZIRLANIYOR"), W));
            rows.Add("");
            rows.Add("   " + c.brass + Pulse() + R + " " + Shimmer(Lang.L("Dosyalar okunuyor ve modlar ayıklanıyor") + "…", new[] { 110, 110, 120 }, new[] { 255, 60, 70 }));
            rows.Add("");
            rows.Add("  " + c.dim + Lang.L("Büyük paketlerde bu bir dakikayı bulabilir. Sadece sunucuda çalışan modlar alınır.") + R);
        }
        else
        {
            rows.Add(Rule(Lang.L("SUNUCUYU NEYLE KURALIM?"), W));
            rows.Add("");
            string[] t = { Lang.L("Modrinth paketi (.mrpack)"), Lang.L("CurseForge, Prism ya da başka bir paket (.zip)"), Lang.L("Hazır sunucu klasörü"), Lang.L("Modrinth'te ara") };
            string[] d = { Lang.L("Modrinth'ten indirdiğin paket dosyası"), Lang.L("Modlarıyla birlikte dışa aktarılmış paket"), Lang.L("İçinde mods klasörü olan klasör: kendi sunucun ya da sunucu paketi"), Lang.L("Paketi uygulamadan arayıp seç, SyHost indirir") };
            for (int i = 0; i < SourceCount; i++)
            {
                bool sel = i == wz.WorldSel;
                rows.Add("   " + (sel ? c.brass + Bo + "❯ " + c.text : "  " + c.soft) + t[i] + R);
                rows.Add("       " + c.dim + d[i] + R);
            }
            rows.Add("");
            foreach (string l in WordWrap(Lang.L("Paketin modları kendi içinde olmalı, SyHost CurseForge'dan mod indirmez. CurseForge'da profili modlarla birlikte dışa aktar."), W - 6)) rows.Add("  " + c.dim + l + R);
            if (!string.IsNullOrEmpty(wz.Note)) { rows.Add(""); foreach (string l in WordWrap(wz.Note, W - 6)) rows.Add("  " + c.yellow + l + R); }
            rows.Add("");
            rows.Add("  " + Key("↑↓", Lang.L("seç")) + Key("Enter", Lang.L("devam")) + Key("Esc", Lang.L("geri")));
        }
        while (rows.Count < H) rows.Add("");
        return rows;
    }

    void HandleSourceKey(ConsoleKeyInfo k)
    {
        var w = Wiz;
        if (Ps.In(w.Step, "hazirla", "arayor", "indir")) return;   // iş sürerken tuşlar beklenir
        if (Ps.Eq(w.Step, "ara"))
        {
            switch (k.Key)
            {
                case ConsoleKey.Enter: if (w.Name.Trim().Length > 0) StartSearch(w.Name.Trim()); else w.Note = Lang.L("Aranacak bir şey yaz."); return;
                case ConsoleKey.Escape: w.Step = "kaynak"; w.Note = null; w.WorldSel = 3; return;
                case ConsoleKey.Backspace: if (w.Name.Length > 0) w.Name = w.Name.Substring(0, w.Name.Length - 1); return;
            }
            if (k.KeyChar >= 32 && w.Name.Length < 60) w.Name += k.KeyChar;
            return;
        }
        if (Ps.Eq(w.Step, "sonuc"))
        {
            int n = Math.Max(1, w.Hits.Count);
            switch (k.Key)
            {
                case ConsoleKey.UpArrow: w.WorldSel = (w.WorldSel + n - 1) % n; w.Note = null; return;
                case ConsoleKey.DownArrow: w.WorldSel = (w.WorldSel + 1) % n; w.Note = null; return;
                case ConsoleKey.Enter: if (w.Hits.Count > 0) StartPackDownload(w.Hits[Math.Min(w.WorldSel, w.Hits.Count - 1)]); return;
                case ConsoleKey.Escape: w.Step = "ara"; w.Note = null; return;
            }
            return;
        }
        switch (k.Key)
        {
            case ConsoleKey.UpArrow: w.WorldSel = (w.WorldSel + SourceCount - 1) % SourceCount; w.Note = null; break;
            case ConsoleKey.DownArrow: w.WorldSel = (w.WorldSel + 1) % SourceCount; w.Note = null; break;
            case ConsoleKey.Enter: PickSource(w.WorldSel); break;
            case ConsoleKey.Escape: Wiz = null; Screen = "home"; ResetFrame(); break;
        }
    }

    void PickSource(int i)
    {
        var w = Wiz;
        if (i == 3) { w.Step = "ara"; w.Name = ""; w.Note = null; return; }
        if (TestMode) { w.Note = Lang.L("Dosya seçilmedi."); return; }   // test modunda pencere açılmaz
        string path;
        if (i == 0) path = Native.PickFile(Lang.L("Kurulacak modpack dosyasını seç (.mrpack)"), Lang.L("Modrinth paketi (*.mrpack)|*.mrpack"));
        else if (i == 1) path = Native.PickFile(Lang.L("Kurulacak paketi seç (.zip)"), Lang.L("Paket (*.zip)|*.zip"));
        else path = Native.PickFolder(Lang.L("İçinde mods klasörü olan sunucu klasörünü seç"), null);
        ResetFrame();
        if (string.IsNullOrEmpty(path)) { w.Note = Lang.L("Dosya seçilmedi."); return; }
        w.Note = null;
        if (i == 0) OpenPack(path, null);
        else StartPrepare(path);
    }

    /// <summary>Hazır bir .mrpack'i okuyup sihirbazı isim adımından başlat.</summary>
    void OpenPack(string path, string temp)
    {
        var w = Wiz;
        PackInfo info;
        try { info = ReadPack(path); }
        catch (Exception ex) { w.Note = Lang.L("Paket okunamadı: {0}", ex.Message); w.Step = "kaynak"; if (temp != null) try { File.Delete(temp); } catch { } return; }
        if (Ps.Eq(info.Loader, "quilt")) { w.Note = Lang.L("Quilt paketleri henüz desteklenmiyor (NeoForge, Forge, Fabric destekleniyor)."); w.Step = "kaynak"; if (temp != null) try { File.Delete(temp); } catch { } return; }
        Wiz = new WizardState { Step = "isim", Mode = "kur", Info = info, Name = info.Name ?? "", WorldSel = 0, Sync = null, Job = null, Target = null, TempPack = temp };
    }

    /// <summary>Başka kaynağı (zip ya da klasör) arka planda geçici bir .mrpack'e çevir.</summary>
    void StartPrepare(string src)
    {
        var w = Wiz;
        string dst = Path.Combine(ImportTmpDir, "import-" + Guid.NewGuid().ToString("N") + ".mrpack");
        try { Directory.CreateDirectory(ImportTmpDir); } catch { }
        w.Target = dst; w.Note = null; w.StartedAt = Now(); w.Step = "hazirla";
        w.Job = Task.Run(() =>
        {
            try { PackImport.Convert(src, dst); return (string)null; }
            catch (PackError e) { return e.Arg == null ? Lang.L(e.Key) : Lang.L(e.Key, e.Arg); }
            catch (Exception e) { return e.Message; }
        });
    }

    /// <summary>Her karede: hazırlık, arama ya da indirme bittiyse sonucu işle.</summary>
    void PollPrepare()
    {
        var w = Wiz;
        if (w == null || !Ps.In(w.Step, "hazirla", "arayor", "indir") || w.Job is not Task<string> t || !t.IsCompleted) return;
        string err = t.Result; string tmp = w.Target; string step = w.Step;
        w.Job = null; w.Target = null;
        if (step == "arayor")
        {
            if (err != null) { w.Step = "ara"; w.Note = err; return; }
            w.Step = "sonuc"; w.WorldSel = 0; w.Note = null; return;
        }
        if (err != null)
        {
            w.Step = step == "indir" ? "sonuc" : "kaynak"; w.Note = err;
            if (tmp != null) try { File.Delete(tmp); } catch { }
            return;
        }
        OpenPack(tmp, tmp);
    }

    /// <summary>1560000 → "1.6M", 847000 → "847K" (dile bağlı değil).</summary>
    static string FormatCount(long n)
    {
        if (n >= 1000000) return (n / 1000000.0).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "M";
        if (n >= 1000) return (n / 1000.0).ToString("0", System.Globalization.CultureInfo.InvariantCulture) + "K";
        return n.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>Modrinth'te modpack ara (arka planda).</summary>
    void StartSearch(string query)
    {
        var w = Wiz;
        w.Note = null; w.Step = "arayor"; w.StartedAt = Now(); w.Hits = new List<ModrinthHit>();
        w.Job = Task.Run(() =>
        {
            try { var hits = Modrinth.SearchPacks(query); lock (w) { w.Hits = hits; } return (string)null; }
            catch (PackError e) { return e.Arg == null ? Lang.L(e.Key) : Lang.L(e.Key, e.Arg); }
            catch (Exception e) { return e.Message; }
        });
    }

    /// <summary>Seçilen paketin son sürümünü indir; bitince kurulum sihirbazı açılır.</summary>
    void StartPackDownload(ModrinthHit hit)
    {
        var w = Wiz;
        string dst = Path.Combine(ImportTmpDir, "import-" + Guid.NewGuid().ToString("N") + ".mrpack");
        w.Target = dst; w.Note = null; w.Step = "indir"; w.StartedAt = Now(); w.Info = new PackInfo { Name = hit.Title };
        string slug = hit.Slug;
        w.Job = Task.Run(() =>
        {
            try
            {
                ModrinthFile f = Modrinth.Latest(slug, null, null);
                if (f == null) return Lang.L("Bu paketin indirilebilir bir sürümü yok.");
                Modrinth.Download(f, dst);
                return (string)null;
            }
            catch (PackError e) { return e.Arg == null ? Lang.L(e.Key) : Lang.L(e.Key, e.Arg); }
            catch (Exception e) { return e.Message; }
        });
    }
}
