// =====================================================================
//  SyHost - çalışan bir Java sunucusunun belleğini okuma ve çöp toplatma (jcmd ile)
//  jcmd yalnızca JDK'da bulunur; SyHost'un indirdiği Temurin JRE'de yoktur. Bulunamazsa özellik "kullanılamıyor" der.
//  Yalnızca bu bilgisayardaki, SyHost'un kendi başlattığı sunucuya (PID) bağlanır.
// =====================================================================
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace SyHost;

static class JavaGc
{
    /// <summary>java.exe'nin yanındaki jcmd.exe; yoksa null (JRE).</summary>
    public static string FindJcmd(string javaExe)
    {
        try
        {
            string dir = Path.GetDirectoryName(javaExe);
            string j = dir == null ? null : Path.Combine(dir, "jcmd.exe");
            return j != null && File.Exists(j) ? j : null;
        }
        catch { return null; }
    }

    /// <summary>"GC.heap_info" çıktısından kullanılan bellek (KB): " garbage-first heap total 410624K, used 205848K [..." (yeni JDK: "total reserved ..., committed ..., used ...K").</summary>
    public static long ParseUsedKb(string heapInfo)
    {
        Match m = Regex.Match(heapInfo ?? "", @"\bused\s+(\d+)K", RegexOptions.CultureInvariant);
        return m.Success && long.TryParse(m.Groups[1].Value, out long kb) ? kb : -1;
    }

    /// <summary>jcmd'yi çalıştırır; çıktıyı verir. Zaman aşımında süreç sonlandırılır ve null döner.</summary>
    public static string Run(string jcmd, int pid, string command, int timeoutMs)
    {
        try
        {
            var psi = new ProcessStartInfo(jcmd, pid + " " + command)
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
                StandardOutputEncoding = System.Text.Encoding.UTF8,
            };
            using Process p = Process.Start(psi);
            Task<string> outT = p.StandardOutput.ReadToEndAsync();
            p.StandardError.ReadToEndAsync();
            if (!p.WaitForExit(timeoutMs)) { try { p.Kill(true); } catch { } return null; }
            return p.ExitCode == 0 ? outT.GetAwaiter().GetResult() : null;
        }
        catch { return null; }
    }

    /// <summary>Kullanılan yığın / en çok yığın (0-100); okunamazsa -1.</summary>
    public static int UsedPercent(string jcmd, int pid, long xmxBytes)
    {
        long kb = ParseUsedKb(Run(jcmd, pid, "GC.heap_info", 10000));
        return kb < 0 || xmxBytes <= 0 ? -1 : (int)Math.Min(100, kb * 1024 * 100 / xmxBytes);
    }
}
