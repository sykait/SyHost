// =====================================================================
//  SyHost - yeni dünya ayarları (kurulum sihirbazı): tohum, dünya türü, zorluk, oyun modu, hardcore
//  İki sürümde ortak (C# 5: $"" , ?. , => , out var YOK; Windows PowerShell'in csc'si derleyebilsin).
//  Ekranın kendisi (çizim ve tuşlar) her sürümde ayrı; seçimler server.properties'e "anahtar=değer;..." olarak gider.
// =====================================================================
using System;
using System.Text;

namespace SyHost
{
    public sealed class WorldOpts
    {
        public const int MaxSeed = 40;
        public const int FieldCount = 5;   // 0 tohum, 1 dünya türü, 2 zorluk, 3 oyun modu, 4 hardcore

        public string Seed = "";
        public int Type;          // TypeNames sırası
        public int Diff = 2;      // normal (SyHost'un varsayılanı)
        public int Mode;          // survival
        public bool Hard;
        public int Field;

        // Ekranda görünen adlar (Türkçe anahtar; ekranda çevrilir)
        public static readonly string[] TypeNames = { "Normal", "Düz", "Büyük biyomlar", "Genişletilmiş" };
        public static readonly string[] DiffKeys = { "peaceful", "easy", "normal", "hard" };
        public static readonly string[] DiffNames = { "Barışçıl", "Kolay", "Normal", "Zor" };
        public static readonly string[] ModeKeys = { "survival", "creative", "adventure" };
        public static readonly string[] ModeNames = { "Hayatta kalma", "Yaratıcı", "Macera" };

        /// <summary>Seçili satırı değiştir (← →). Tohum satırında bir şey olmaz.</summary>
        public void Change(int d)
        {
            switch (Field)
            {
                case 1: Type = Wrap(Type + d, TypeNames.Length); break;
                case 2: Diff = Wrap(Diff + d, DiffKeys.Length); break;
                case 3: Mode = Wrap(Mode + d, ModeKeys.Length); break;
                case 4: Hard = !Hard; break;
            }
        }

        static int Wrap(int v, int n) { return ((v % n) + n) % n; }

        /// <summary>Tohum satırında yazılan harf. ; ve = olamaz (ayar dizgisini bozar), denetim karakterleri olamaz.</summary>
        public void TypeChar(char ch)
        {
            if (Field != 0 || ch < 32 || ch == ';' || ch == '=' || Seed.Length >= MaxSeed) return;
            Seed += ch;
        }

        public void Back()
        {
            if (Field == 0 && Seed.Length > 0) Seed = Seed.Substring(0, Seed.Length - 1);
        }

        /// <summary>server.properties'teki dünya türü adı: 1.19'dan beri "minecraft:flat", 1.13-1.18 "flat", daha eskide "FLAT".</summary>
        public static string TypeId(int type, string mc)
        {
            int minor = 0;
            string[] p = (mc ?? "").Split('.');
            if (p.Length > 1) int.TryParse(p[1], out minor);
            string[] names = { "default", "flat", "largebiomes", "amplified" };
            string[] ns = { "normal", "flat", "large_biomes", "amplified" };
            type = Wrap(type, names.Length);
            if (minor >= 19) return "minecraft:" + ns[type];
            if (minor >= 13) return names[type];
            return names[type].ToUpperInvariant();
        }

        /// <summary>"level-seed=..;level-type=..;difficulty=..;gamemode=..;hardcore=.." (kurulumcuya gider).</summary>
        public string ToProps(string mc)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("level-seed=").Append((Seed ?? "").Trim());
            sb.Append(";level-type=").Append(TypeId(Type, mc));
            sb.Append(";difficulty=").Append(DiffKeys[Wrap(Diff, DiffKeys.Length)]);
            sb.Append(";gamemode=").Append(ModeKeys[Wrap(Mode, ModeKeys.Length)]);
            sb.Append(";hardcore=").Append(Hard ? "true" : "false");
            return sb.ToString();
        }
    }
}
