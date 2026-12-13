// =====================================================================
//  SyHost - vurgu rengi (yalnızca Modern)
//  Arayüz kırmızı tonlarla çizilir. Başka bir vurgu seçilince karedeki KIRMIZI tonlu renkler (ton, doygunluk ve
//  parlaklık korunarak) seçilen tona çevrilir; gri/beyaz tonlar ve yeşil durum rengi olduğu gibi kalır.
//  Varsayılan ("kirmizi") karede hiçbir bayt değiştirmez: iki sürümün ekran eşliği bozulmaz.
// =====================================================================
using System.Text;

namespace SyHost;

public static class Accent
{
    // Kimlik, ad, hedef ton (derece). Kırmızının tonu ~355°.
    public static readonly (string Id, string Name, double Hue)[] All =
    {
        ("kirmizi", "Kırmızı", 355),
        ("turuncu", "Turuncu", 24),
        ("yesil", "Yeşil", 145),
        ("turkuaz", "Turkuaz", 180),
        ("mavi", "Mavi", 212),
        ("mor", "Mor", 272),
    };

    const double BaseHue = 355;

    public static string Normalize(string id) => Array.Exists(All, a => a.Id == id) ? id : "kirmizi";
    public static int IndexOf(string id) { int i = Array.FindIndex(All, a => a.Id == Normalize(id)); return i < 0 ? 0 : i; }
    public static (int R, int G, int B) Sample(string id)
    {
        var (r, g, b) = Shift(239, 55, 66, Array.Find(All, a => a.Id == Normalize(id)).Hue - BaseHue);
        return (r, g, b);
    }

    /// <summary>Karedeki satırlarda 38;2 ve 48;2 renk kodlarını çevir. Varsayılan vurguda satırları değiştirmez.</summary>
    public static void Apply(string[] frame, string id)
    {
        id = Normalize(id);
        if (id == "kirmizi") return;
        double delta = Array.Find(All, a => a.Id == id).Hue - BaseHue;
        for (int i = 0; i < frame.Length; i++)
            if (frame[i].IndexOf("\u001b[", StringComparison.Ordinal) >= 0) frame[i] = Line(frame[i], delta);
    }

    public static string Line(string s, double delta)
    {
        var sb = new StringBuilder(s.Length + 16);
        int i = 0;
        while (i < s.Length)
        {
            // ESC [ 38;2;R;G;B m  ya da  ESC [ 48;2;R;G;B m
            if (s[i] == '\u001b' && i + 7 < s.Length && s[i + 1] == '[' && (s[i + 2] == '3' || s[i + 2] == '4') && s[i + 3] == '8' && s[i + 4] == ';' && s[i + 5] == '2' && s[i + 6] == ';')
            {
                int end = s.IndexOf('m', i + 7);
                if (end > 0 && TryRgb(s, i + 7, end, out int r, out int g, out int b))
                {
                    var (nr, ng, nb) = Shift(r, g, b, delta);
                    sb.Append("\u001b[").Append(s[i + 2]).Append("8;2;").Append(nr).Append(';').Append(ng).Append(';').Append(nb).Append('m');
                    i = end + 1;
                    continue;
                }
            }
            sb.Append(s[i]); i++;
        }
        return sb.ToString();
    }

    static bool TryRgb(string s, int from, int to, out int r, out int g, out int b)
    {
        r = g = b = 0;
        string[] p = s.Substring(from, to - from).Split(';');
        return p.Length == 3 && int.TryParse(p[0], out r) && int.TryParse(p[1], out g) && int.TryParse(p[2], out b);
    }

    /// <summary>Kırmızı tonlu bir rengi delta derece çevirir; kırmızı değilse (gri, yeşil...) aynısını verir.</summary>
    public static (int R, int G, int B) Shift(int r, int g, int b, double delta)
    {
        double rf = r / 255.0, gf = g / 255.0, bf = b / 255.0;
        double max = Math.Max(rf, Math.Max(gf, bf)), min = Math.Min(rf, Math.Min(gf, bf));
        double chroma = max - min;
        if (max <= 0 || chroma / max < 0.08) return (r, g, b);   // gri / beyaz
        double h;
        if (max == rf) h = 60 * (((gf - bf) / chroma) % 6);
        else if (max == gf) h = 60 * ((bf - rf) / chroma + 2);
        else h = 60 * ((rf - gf) / chroma + 4);
        if (h < 0) h += 360;
        // yalnızca kırmızı bölgesi: 335° - 360° ve 0° - 18°
        if (!(h >= 335 || h <= 18)) return (r, g, b);
        double s = chroma / max, v = max;
        double nh = ((h + delta) % 360 + 360) % 360;
        return FromHsv(nh, s, v);
    }

    static (int, int, int) FromHsv(double h, double s, double v)
    {
        double c = v * s, x = c * (1 - Math.Abs((h / 60) % 2 - 1)), m = v - c;
        double r, g, b;
        if (h < 60) (r, g, b) = (c, x, 0);
        else if (h < 120) (r, g, b) = (x, c, 0);
        else if (h < 180) (r, g, b) = (0, c, x);
        else if (h < 240) (r, g, b) = (0, x, c);
        else if (h < 300) (r, g, b) = (x, 0, c);
        else (r, g, b) = (c, 0, x);
        return ((int)Math.Round((r + m) * 255), (int)Math.Round((g + m) * 255), (int)Math.Round((b + m) * 255));
    }
}
