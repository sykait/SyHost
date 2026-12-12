// =====================================================================
//  SyHost - sunucunun Java belleği profildeki eşiğe gelince çöp topla (Modern; profil: "Java belleğini temizle")
//  Yalnızca SyHost'un kendi başlattığı sunucunun Java'sına, jcmd ile. Sistem belleğine dokunmaz.
//  Her 30 sn'de bir okur; eşik aşılırsa GC.run, en çok 5 dakikada bir. Sonrasında hâlâ yüksekse bellek gerçekten
//  kullanılıyordur: bir uyarı yazılır ve 15 dakika beklenir.
// =====================================================================
namespace SyHost;

sealed partial class App
{
    DateTime GcNextAt = DateTime.MinValue;
    Task GcTask;
    (string Kind, string Msg)? GcResult;
    bool GcNoJcmdWarned;

    void CheckGc(DateTime now)
    {
        if (GcResult is { } r) { GcResult = null; AddLog(r.Kind, r.Msg); }   // görev bittiğinde ana iş parçacığında yaz
        int pct = Cur?.gcEsik ?? 0;
        if (TestMode || pct <= 0 || S == null || !S.Running || Status != "ACIK") return;
        if ((GcTask != null && !GcTask.IsCompleted) || now < GcNextAt) return;
        GcNextAt = now.AddSeconds(30);
        string java; try { java = FindJava(Cur.java); } catch { java = null; }
        string jcmd = JavaGc.FindJcmd(java);
        if (jcmd == null)
        {
            if (!GcNoJcmdWarned) { GcNoJcmdWarned = true; AddLog("warn", Lang.L("Java belleği temizlenemiyor: bu Java'da jcmd yok (JRE). Bir JDK kurman gerekir.")); }
            return;
        }
        int pid = S.P.Id; long xmx = (long)LoadedRamMax * 1024 * 1024 * 1024;
        GcTask = Task.Run(() =>
        {
            int used = JavaGc.UsedPercent(jcmd, pid, xmx);
            if (used < pct) return;
            if (JavaGc.Run(jcmd, pid, "GC.run", 60000) == null) { GcResult = ("warn", Lang.L("Java belleği temizlenemedi (jcmd yanıt vermedi).")); return; }
            int after = JavaGc.UsedPercent(jcmd, pid, xmx);
            if (after >= pct)
            {
                GcNextAt = DateTime.Now.AddMinutes(15);
                GcResult = ("warn", Lang.L("Java belleği %{0} → %{1}: hâlâ yüksek, bellek gerçekten kullanılıyor. RAM paketini artırmayı düşün (F3).", used, after));
            }
            else
            {
                GcNextAt = DateTime.Now.AddMinutes(5);
                GcResult = ("panel", Lang.L("Java belleği temizlendi: %{0} → %{1}", used, after));
            }
        });
    }
}
