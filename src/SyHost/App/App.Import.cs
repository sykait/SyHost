// =====================================================================
//  SyHost - yeni sunucu: kaynak seçimi (Modrinth paketi, CurseForge/Prism .zip, hazır klasör)
//  Terminal karşılığı: SyHost.ps1 Render-Source, Handle-SourceKey, Pick-Source, Start-Prepare, Poll-Prepare.
//  Çeviri mantığı iki sürümde ortak: legacy\src\SyHost.Import.cs (PackImport).
// =====================================================================
namespace SyHost;

sealed partial class App
{
    /// <summary>Kaynak seçenekleri: 0 .mrpack, 1 .zip (CurseForge, Prism...), 2 klasör.</summary>
    const int SourceCount = 3;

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
        if (Ps.Eq(wz.Step, "hazirla"))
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
            string[] t = { Lang.L("Modrinth paketi (.mrpack)"), Lang.L("CurseForge, Prism ya da başka bir paket (.zip)"), Lang.L("Hazır sunucu klasörü") };
            string[] d = { Lang.L("Modrinth'ten indirdiğin paket dosyası"), Lang.L("Modlarıyla birlikte dışa aktarılmış paket"), Lang.L("İçinde mods klasörü olan klasör: kendi sunucun ya da sunucu paketi") };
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
        if (Ps.Eq(w.Step, "hazirla")) return;   // paket hazırlanırken tuşlar beklenir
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

    /// <summary>Her karede: hazırlık bittiyse sonucu işle.</summary>
    void PollPrepare()
    {
        var w = Wiz;
        if (w == null || !Ps.Eq(w.Step, "hazirla") || w.Job is not Task<string> t || !t.IsCompleted) return;
        string err = t.Result; string tmp = w.Target;
        w.Job = null; w.Target = null;
        if (err != null) { w.Step = "kaynak"; w.Note = err; try { File.Delete(tmp); } catch { } return; }
        OpenPack(tmp, tmp);
    }
}
