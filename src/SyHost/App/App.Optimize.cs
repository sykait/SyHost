// =====================================================================
//  SyHost - optimize komutu: RAM ve hız modlarını öner, onayla kur, geri al
//  Terminal karşılığı: SyHost.ps1 Run-Optimize, Poll-Optimize.
//  İş (Modrinth, indirme, geri alma) iki sürümde ortak: legacy\src\SyHost.Modrinth.cs (ModOptimizer).
// =====================================================================
namespace SyHost;

sealed partial class App
{
    OptJob Opt;

    /// <summary>optimize [kur|geri]: önerileri listeler; kur: sunucu kapalıyken kurar; geri: kurulanları kaldırır.</summary>
    void CmdOptimize(string arg)
    {
        string a = Norm(arg ?? "").Trim();
        string mode = a.Length == 0 ? "liste" : Ps.In(a, "kur", "install") ? "kur" : Ps.In(a, "geri", "undo") ? "geri" : null;
        if (mode == null) { AddLog("warn", Lang.L("Kullanım: {0}", Cmd("optimize") + " [kur|geri]")); return; }
        if (Cur == null) return;
        if (Opt != null && !Opt.Done) { AddLog("warn", Lang.L("Optimizasyon zaten sürüyor.")); return; }
        if (mode != "liste" && S != null && S.Running) { AddLog("warn", Lang.L("Önce sunucuyu durdur: {0}", Cmd("durdur"))); return; }
        AddLog("panel", mode == "geri" ? Lang.L("Kurulan modlar kaldırılıyor...") : Lang.L("Modrinth'e bakılıyor..."));
        Opt = ModOptimizer.Start(mode, Cur.klasor, Cur.loader, Cur.mc);
    }

    /// <summary>Her karede: optimizasyon işinin mesajlarını konsola aktar.</summary>
    void PollOptimize()
    {
        if (Opt == null) return;
        while (Opt.Q.TryDequeue(out string[] m))
        {
            var args = new object[Math.Max(0, m.Length - 2)];
            for (int i = 0; i < args.Length; i++) args[i] = Lang.L(m[2 + i]);   // "RAM'i azaltır" gibi parçalar da çevrilir; sürüm numaraları aynen kalır
            AddLog(m[0] == "info" ? "panel" : m[0], args.Length == 0 ? Lang.L(m[1]) : Lang.L(m[1], args));
        }
        if (Opt.Done && Opt.Q.IsEmpty) Opt = null;
    }
}
