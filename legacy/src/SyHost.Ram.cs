// =====================================================================
//  SyHost - RAM danışmanı ve "boşken kapat" adımları
//  İki sürümde ortak (C# 5: $"" , ?. , => , out var YOK; Windows PowerShell'in csc'si derleyebilsin).
//    Recommend   mod ve oyuncu sayısına göre önerilen en yüksek RAM (GB)
//    Level       paketin RAM'i bu öneriye göre yetersiz mi, fazla mı
//    IdleFlags   boşta RAM'i Windows'a geri veren JVM bayrakları
//    IdleSteps   "kimse yokken kapat" süreleri (dakika; 0 = kapalı)
// =====================================================================
using System;

namespace SyHost
{
    public static class RamAdvisor
    {
        /// <summary>Önerilen en yüksek RAM (GB, 3-16): 3 GB taban + mod başına ~30 MB + oyuncu başına ~250 MB.</summary>
        public static int Recommend(int mods, int players)
        {
            if (mods < 0) mods = 0;
            if (players < 1) players = 1;
            int r = (int)Math.Ceiling(3.0 + mods * 0.03 + players * 0.25);
            if (r < 3) r = 3;
            if (r > 16) r = 16;
            return r;
        }

        /// <summary>"low": paketin en yüksek RAM'i öneriden 2 GB'tan fazla düşük. "high": 4 GB'tan fazla yüksek (ve 8 GB üstü). Yoksa "ok".</summary>
        public static string Level(int ramMax, int recommended)
        {
            if (ramMax < recommended - 1) return "low";
            if (ramMax > recommended + 4 && ramMax > 8) return "high";
            return "ok";
        }

        /// <summary>Boşta RAM'i geri ver: açılışta ayrılan bellek (-Xms) en çok 2 GB.</summary>
        public static int IdleXms(int ramMin)
        {
            return Math.Max(1, Math.Min(ramMin, 2));
        }

        /// <summary>G1 boştaki yığını Windows'a geri verir. G1PeriodicGCInterval Java 12'den beri var, eski Java'larda bilinmeyen bayrak olurdu.</summary>
        public static string IdleFlags(int java)
        {
            string f = "-XX:MinHeapFreeRatio=10 -XX:MaxHeapFreeRatio=30";
            if (java >= 17) f += " -XX:G1PeriodicGCInterval=120000";
            return f;
        }

        /// <summary>Kimse yokken kapat süreleri (dakika). 0: kapalı.</summary>
        public static readonly int[] IdleSteps = { 0, 5, 10, 15, 20, 30, 45, 60, 90, 120 };

        /// <summary>Sunucunun Java belleği bu yüzdeye gelince çöp toplanır (0: kapalı).</summary>
        public static readonly int[] GcSteps = { 0, 70, 75, 80, 85, 90, 95 };

        public static int NextGc(int cur, int d)
        {
            int i = Array.IndexOf(GcSteps, cur);
            if (i < 0) i = 0;
            i = Math.Max(0, Math.Min(GcSteps.Length - 1, i + d));
            return GcSteps[i];
        }

        /// <summary>← → ile bir sonraki ya da önceki süre (başta ve sonda durur).</summary>
        public static int NextIdle(int cur, int d)
        {
            int i = Array.IndexOf(IdleSteps, cur);
            if (i < 0) i = 0;
            i = Math.Max(0, Math.Min(IdleSteps.Length - 1, i + d));
            return IdleSteps[i];
        }
    }
}
