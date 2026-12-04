// =====================================================================
//  SyHost - gizli kodun efektleri: ekran parlaması, sarsıntı, piksel patlaması ve
//  Minecraft'taki gibi sağ üstten kayan başarım kutusu. Kodun adımları da burada.
//  İki sürüm de bu dosyayı kullanır (bkz. SyHost.Commands.cs): C# 5 ile yazılır.
//  Kare satırları renk kodlu (ANSI) metinlerdir; geniş (Japonca) harfler 2 sütun sayılır.
// =====================================================================
using System;
using System.Text;

namespace SyHost
{
    public static class Fx
    {
        /// <summary>Kodun tuşları: ↑ ↑ ↓ ↓ ← → ← → B A Enter (ConsoleKey adlarıyla).</summary>
        public static readonly string[] Konami = { "UpArrow", "UpArrow", "DownArrow", "DownArrow", "LeftArrow", "RightArrow", "LeftArrow", "RightArrow", "B", "A", "Enter" };
        /// <summary>Ekranda gösterilen hâli.</summary>
        public static readonly string[] KonamiShown = { "↑", "↑", "↓", "↓", "←", "→", "←", "→", "B", "A", "Enter" };

        /// <summary>Bir tuş: doğruysa sıradaki adım (sonuncuda Konami.Length), yanlışsa -1 (baştaysa 0).</summary>
        public static int KonamiStep(int pos, string key)
        {
            if (pos < 0 || pos >= Konami.Length) pos = 0;
            if (string.Equals(key, Konami[pos], StringComparison.Ordinal)) return pos + 1;
            if (pos == 0) return 0;
            return -1;
        }

        public const double Length = 4.5;   // efektin toplam süresi (sn)

        static readonly int[][] Colors = { new[] { 239, 55, 66 }, new[] { 255, 255, 255 }, new[] { 255, 200, 90 }, new[] { 255, 120, 130 }, new[] { 120, 220, 140 } };

        static double Noise(int x, int y) { double v = Math.Sin(x * 12.9898 + y * 78.233) * 43758.5453; return v - Math.Floor(v); }

        static bool Wide(char ch)
        {
            return ch >= 0x1100 && (ch <= 0x115F || ch >= 0x2E80 && ch <= 0x303E || ch >= 0x3041 && ch <= 0x33FF || ch >= 0x3400 && ch <= 0x4DBF
                || ch >= 0x4E00 && ch <= 0x9FFF || ch >= 0xA000 && ch <= 0xA4CF || ch >= 0xAC00 && ch <= 0xD7A3 || ch >= 0xF900 && ch <= 0xFAFF
                || ch >= 0xFE30 && ch <= 0xFE4F || ch >= 0xFF00 && ch <= 0xFF60 || ch >= 0xFFE0 && ch <= 0xFFE6);
        }

        static int Esc(string s, int i)
        {
            // \e[ ... harf: kodun uzunluğu (değilse 0)
            if (s[i] != '\u001b' || i + 1 >= s.Length || s[i + 1] != '[') return 0;
            int j = i + 2;
            while (j < s.Length && (char.IsDigit(s[j]) || s[j] == ';' || s[j] == '?')) j++;
            return j < s.Length && char.IsLetter(s[j]) ? j - i + 1 : 0;
        }

        public static int VLen(string s)
        {
            int n = 0;
            for (int i = 0; i < s.Length; i++)
            {
                int e = Esc(s, i);
                if (e > 0) { i += e - 1; continue; }
                n += Wide(s[i]) ? 2 : 1;
            }
            return n;
        }

        /// <summary>İlk w sütun (renk kodlarıyla); kısaysa boşlukla doldurulur.</summary>
        public static string Cut(string s, int w)
        {
            var sb = new StringBuilder();
            int n = 0, i = 0;
            while (i < s.Length && n < w)
            {
                int e = Esc(s, i);
                if (e > 0) { sb.Append(s, i, e); i += e; continue; }
                int cw = Wide(s[i]) ? 2 : 1;
                if (n + cw > w) break;
                sb.Append(s[i]); n += cw; i++;
            }
            sb.Append("\u001b[0m");
            if (n < w) sb.Append(' ', w - n);
            return sb.ToString();
        }

        /// <summary>İlk w sütundan sonrası; o ana kadarki son renk kodu korunur.</summary>
        static string After(string s, int w)
        {
            int n = 0, i = 0;
            string last = "";
            while (i < s.Length && n < w)
            {
                int e = Esc(s, i);
                if (e > 0) { last += s.Substring(i, e); i += e; continue; }
                int cw = Wide(s[i]) ? 2 : 1;
                n += cw; i++;
            }
            string pad = n > w ? new string(' ', n - w) : "";   // geniş harfin yarısı ezildi
            return last + pad + s.Substring(i);
        }

        /// <summary>row'un col sütunundan başlayarak text'i üstüne yaz (row w sütunluk kalır).</summary>
        public static string Overlay(string row, int col, string text, int w)
        {
            if (col >= w) return row;
            int tw = VLen(text);
            if (col < 0) { if (-col >= tw) return row; text = After(text, -col); tw -= -col; col = 0; }
            if (col + tw > w) { text = Cut(text, w - col); tw = w - col; }
            return Cut(row, col) + text + "\u001b[0m" + After(row, col + tw);
        }

        /// <summary>
        /// Efekti kareye uygula. el: kod tamamlanalı kaç sn oldu. ox, oy: patlamanın merkezi (logonun ortası).
        /// title, sub: başarım kutusunun yazıları (çevrilmiş).
        /// </summary>
        public static string[] Apply(string[] frame, int W, double el, int ox, int oy, string title, string sub)
        {
            if (el < 0 || el >= Length || frame == null) return frame;
            int H = frame.Length;
            var f = (string[])frame.Clone();
            // 1) Parlama
            if (el < 0.12)
            {
                string white = "\u001b[48;2;235;235;240m" + new string(' ', W) + "\u001b[0m";
                for (int r = 0; r < H; r++) f[r] = white;
                return f;
            }
            // 2) Sarsıntı
            if (el < 0.7)
            {
                int off = (int)Math.Round(Math.Abs(Math.Sin(el * 55)) * 2 * (1 - (el - 0.12) / 0.58));
                if (off > 0) for (int r = 0; r < H; r++) f[r] = Cut(new string(' ', off) + f[r], W);
            }
            // 3) Piksel patlaması
            if (el < 2.4)
            {
                double t = el - 0.12;
                for (int i = 0; i < 70; i++)
                {
                    double a = Noise(i, 1) * Math.PI * 2, sp = 6 + Noise(i, 2) * 22;
                    double life = t / (1.6 + Noise(i, 3) * 0.6);
                    if (life >= 1) continue;
                    int x = (int)Math.Round(ox + Math.Cos(a) * sp * 2.2 * t);
                    int y = (int)Math.Round(oy + Math.Sin(a) * sp * t * 0.9 - 6 * t + 14 * t * t);
                    if (x < 0 || x >= W || y < 0 || y >= H) continue;
                    string g = life < 0.4 ? "█" : life < 0.7 ? "▓" : life < 0.9 ? "▒" : "·";
                    int[] c = Colors[(int)(Noise(i, 4) * Colors.Length) % Colors.Length];
                    f[y] = Overlay(f[y], x, "\u001b[38;2;" + c[0] + ";" + c[1] + ";" + c[2] + "m" + g, W);
                }
            }
            // 4) Başarım kutusu (sağ üstten kayar, sonunda geri gider)
            int bw = Math.Max(30, Math.Max(VLen(title), VLen(sub)) + 6);
            double k = el < 0.35 ? 1 - el / 0.35 : el > Length - 0.4 ? (el - (Length - 0.4)) / 0.4 : 0;
            int bx = W - bw - 2 + (int)Math.Round(k * (bw + 2));
            string bg = "\u001b[48;2;22;22;26m", edge = "\u001b[38;2;120;120;128m";
            string[] box =
            {
                bg + edge + "╭" + new string('─', bw - 2) + "╮",
                bg + edge + "│ " + "\u001b[1m\u001b[38;2;255;255;85m" + title + "\u001b[0m" + bg + new string(' ', Math.Max(0, bw - 4 - VLen(title))) + edge + " │",
                bg + edge + "│ " + "\u001b[38;2;240;240;240m" + sub + bg + new string(' ', Math.Max(0, bw - 4 - VLen(sub))) + edge + " │",
                bg + edge + "╰" + new string('─', bw - 2) + "╯",
            };
            for (int r = 0; r < box.Length && r + 1 < H; r++) f[r + 1] = Overlay(f[r + 1], bx, box[r] + "\u001b[0m", W);
            return f;
        }
    }
}
