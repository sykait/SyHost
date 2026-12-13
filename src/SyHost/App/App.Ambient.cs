// =====================================================================
//  SyHost - arka plan efektleri (yalnızca Modern)
//  Menülerde ve ayar ekranlarında boş satırlarda görünen gökyüzü: yıldızlar (varsayılan), yağmur, su dalgaları, ateş, kar,
//  ateş böcekleri ya da kapalı. Yoğunluk 1-5 (varsayılan 3 = eski görünüm). Ayarlar > Arka plan, Yoğunluk.
//  Varsayılan (yıldız, yoğunluk 3) ayarlarda kare bayt bayt eskisi gibidir: iki sürümün ekran eşliği bozulmaz.
// =====================================================================
namespace SyHost;

sealed class AmbP
{
    public double x, y, vx, vy, age, life, ph, ground;
    public int kind;
}

sealed partial class App
{
    public static readonly (string Id, string Name)[] AmbModes =
    {
        ("yildiz", "Yıldızlar"), ("yagmur", "Yağmur"), ("dalga", "Su dalgaları"), ("ates", "Ateş"), ("kar", "Kar"), ("ateshocegi", "Ateş böcekleri"), ("kapali", "Kapalı"),
    };
    static readonly double[] AmbFactor = { 0.3, 0.65, 1.0, 1.8, 3.0 };

    readonly List<AmbP> Amb = new();
    readonly List<AmbP> Ripples = new();
    double[] FireHeat; int FireW, FireH; double FireAcc, AmbAcc;
    string AmbLast = "yildiz";

    public string AmbMode => Array.Exists(AmbModes, m => m.Id == Cfg.arkaplan) ? Cfg.arkaplan : "yildiz";
    public int AmbLevel => Math.Clamp(Cfg.yogunluk ?? 3, 1, 5);
    public double AmbDens => AmbFactor[AmbLevel - 1];

    string AmbModeValue()
    {
        string id = AmbMode;
        return c.text + Lang.L(Array.Find(AmbModes, m => m.Id == id).Name) + R + c.dark + "   ‹ ›" + R;
    }

    string AmbLevelValue()
    {
        int n = AmbLevel;
        return c.text + new string('●', n) + c.dark + new string('○', 5 - n) + R + c.dim + "  " + n + "/5" + R + c.dark + "   ‹ ›" + R;
    }

    void AmbAdjustMode(int d)
    {
        int n = AmbModes.Length, i = Array.FindIndex(AmbModes, m => m.Id == AmbMode);
        i = ((i + d) % n + n) % n;
        Cfg.arkaplan = i == 0 ? null : AmbModes[i].Id;
        SaveConfig(); AmbReset(); ResetFrame();
    }

    void AmbAdjustLevel(int d)
    {
        int v = Math.Clamp(AmbLevel + d, 1, 5);
        Cfg.yogunluk = v == 3 ? null : v;
        SaveConfig(); AmbReset(); ResetFrame();
    }

    void AmbReset() { Amb.Clear(); Ripples.Clear(); FireHeat = null; AmbAcc = 0; StarsSize = ""; }

    static void Put(Dictionary<int, Dictionary<int, string>> rows, int row, int col, string cell)
    {
        if (!rows.TryGetValue(row, out var r)) { r = new Dictionary<int, string>(); rows[row] = r; }
        r[col] = cell;
    }

    string Rgb2(double r, double g, double b, double k = 1.0)
    {
        k = Math.Clamp(k, 0, 1);
        return $"{E}[38;2;{Ps.Int(12 + (r - 12) * k)};{Ps.Int(12 + (g - 12) * k)};{Ps.Int(12 + (b - 12) * k)}m";
    }

    /// <summary>Yıldız dışı modlar için parçacıkları ilerlet ve MeteorRows'a (SkySeg'in okuduğu hücreler) dök.</summary>
    void AmbUpdate(int W, int H, double dt, double bright)
    {
        string mode = AmbMode; double dens = AmbDens;
        if (AmbLast != mode) { AmbLast = mode; AmbReset(); }
        var rows = new Dictionary<int, Dictionary<int, string>>();
        double now = T();
        switch (mode)
        {
            case "yagmur":
            {
                AmbAcc += W * 0.42 * dens * dt;
                while (AmbAcc >= 1 && Amb.Count < 900)
                {
                    AmbAcc -= 1;
                    Amb.Add(new AmbP { x = Rnd.NextDouble() * (W + 14), y = -1 - Rnd.NextDouble() * 2, vx = -2.6, vy = 15 + Rnd.NextDouble() * 11, ground = H * 0.48 + Rnd.NextDouble() * H * 0.46 });
                }
                for (int i = Amb.Count - 1; i >= 0; i--)
                {
                    var p = Amb[i]; p.x += p.vx * dt; p.y += p.vy * dt;
                    if (p.y >= p.ground) { Ripples.Add(new AmbP { x = p.x, y = p.ground, life = 0.7 }); Amb.RemoveAt(i); continue; }
                    int row = Ps.Int(Math.Round(p.y)), col = Ps.Int(Math.Round(p.x));
                    if (row >= 0 && row < H && col >= 0 && col < W)
                    {
                        Put(rows, row, col, Rgb2(150, 165, 200, bright) + (p.vy > 21 ? "│" : "¦"));
                        if (row > 0) Put(rows, row - 1, Ps.Int(Math.Round(p.x - p.vx * 0.06)), Rgb2(80, 90, 120, bright) + "·");
                    }
                }
                for (int i = Ripples.Count - 1; i >= 0; i--)
                {
                    var rp = Ripples[i]; rp.age += dt;
                    if (rp.age > rp.life || Ripples.Count > 400) { Ripples.RemoveAt(i); continue; }
                    double q = rp.age / rp.life; double k = (1 - q) * bright;
                    int row = Ps.Int(Math.Round(rp.y)), col = Ps.Int(Math.Round(rp.x));
                    if (row < 0 || row >= H) continue;
                    if (q < 0.3) { if (col >= 0 && col < W) Put(rows, row, col, Rgb2(150, 175, 215, k) + "∙"); }
                    else if (q < 0.6) { if (col >= 0 && col < W) Put(rows, row, col, Rgb2(130, 155, 200, k) + "◦"); }
                    else { if (col - 2 >= 0 && col - 2 < W) Put(rows, row, col - 2, Rgb2(100, 125, 170, k) + "("); if (col + 2 >= 0 && col + 2 < W) Put(rows, row, col + 2, Rgb2(100, 125, 170, k) + ")"); }
                }
                break;
            }
            case "dalga":
            {
                AmbAcc += (0.5 + W / 55.0) * dens * 0.5 * dt;
                while (AmbAcc >= 1 && Ripples.Count < 120)
                {
                    AmbAcc -= 1;
                    Ripples.Add(new AmbP { x = Rnd.NextDouble() * W, y = H * 0.38 + Rnd.NextDouble() * H * 0.55, life = 2.4 + Rnd.NextDouble() * 1.2 });
                }
                for (int i = Ripples.Count - 1; i >= 0; i--)
                {
                    var rp = Ripples[i]; rp.age += dt;
                    if (rp.age > rp.life) { Ripples.RemoveAt(i); continue; }
                    double q = rp.age / rp.life;
                    for (int ring = 0; ring < 2; ring++)
                    {
                        double a = rp.age - ring * 0.35; if (a <= 0) continue;
                        double r = a * 8.5, ry = r * 0.42;
                        double k = Math.Pow(Math.Max(0, 1 - q), 1.4) * (ring == 0 ? 1.0 : 0.6) * bright;
                        int n = Math.Max(10, Ps.Int(r * 4));
                        for (int s = 0; s < n; s++)
                        {
                            double ang = 2 * Math.PI * s / n;
                            int col = Ps.Int(Math.Round(rp.x + r * Math.Cos(ang))), row = Ps.Int(Math.Round(rp.y + ry * Math.Sin(ang)));
                            if (row < 0 || row >= H || col < 0 || col >= W) continue;
                            string ch = Math.Abs(Math.Sin(ang)) > 0.8 ? "─" : Math.Abs(Math.Cos(ang)) > 0.8 ? "│" : "·";
                            Put(rows, row, col, Rgb2(110, 160, 205, k) + ch);
                        }
                    }
                }
                break;
            }
            case "kar":
            {
                AmbAcc += W * 0.22 * dens * dt;
                while (AmbAcc >= 1 && Amb.Count < 700)
                {
                    AmbAcc -= 1;
                    Amb.Add(new AmbP { x = Rnd.NextDouble() * W, y = -1, vy = 2.2 + Rnd.NextDouble() * 3.0, ph = Rnd.NextDouble() * 6.28, kind = Rnd.Next(0, 3) });
                }
                for (int i = Amb.Count - 1; i >= 0; i--)
                {
                    var p = Amb[i]; p.y += p.vy * dt; p.x += Math.Sin(now * 1.1 + p.ph) * 2.2 * dt;
                    if (p.y >= H) { Amb.RemoveAt(i); continue; }
                    int row = Ps.Int(Math.Round(p.y)), col = Ps.Int(Math.Round(p.x));
                    if (row < 0 || row >= H || col < 0 || col >= W) continue;
                    Put(rows, row, col, Rgb2(215, 220, 232, bright * (p.kind == 0 ? 0.45 : p.kind == 1 ? 0.7 : 1)) + (p.kind == 0 ? "·" : p.kind == 1 ? "•" : "*"));
                }
                break;
            }
            case "ateshocegi":
            {
                int target = Math.Clamp(Ps.Int(W * H * 0.0022 * dens), 2, 160);
                while (Amb.Count < target) Amb.Add(new AmbP { x = Rnd.NextDouble() * W, y = H * 0.25 + Rnd.NextDouble() * H * 0.7, vx = (Rnd.NextDouble() - 0.5) * 3, vy = (Rnd.NextDouble() - 0.5) * 1.5, ph = 0.5 + Rnd.NextDouble() * 1.4, age = Rnd.NextDouble() * 6 });
                while (Amb.Count > target) Amb.RemoveAt(Amb.Count - 1);
                foreach (var p in Amb)
                {
                    p.vx += (Rnd.NextDouble() - 0.5) * 6 * dt; p.vy += (Rnd.NextDouble() - 0.5) * 3 * dt;
                    p.vx = Math.Clamp(p.vx, -2.5, 2.5); p.vy = Math.Clamp(p.vy, -1.2, 1.2);
                    p.x += p.vx * dt; p.y += p.vy * dt;
                    if (p.x < 0) p.x += W; else if (p.x >= W) p.x -= W;
                    if (p.y < 1) p.vy = Math.Abs(p.vy); else if (p.y > H - 3) p.vy = -Math.Abs(p.vy);
                    double b = (Math.Sin(now * p.ph + p.age) + 1) / 2;
                    if (b < 0.3) continue;
                    int row = Ps.Int(Math.Round(p.y)), col = Ps.Int(Math.Round(p.x));
                    if (row < 0 || row >= H || col < 0 || col >= W) continue;
                    Put(rows, row, col, Rgb2(205, 225, 90, (b - 0.3) / 0.7 * bright) + (b > 0.75 ? "●" : b > 0.5 ? "•" : "·"));
                }
                break;
            }
            case "ates":
            {
                int fh = Math.Clamp(Ps.Int(H * (0.32 + 0.06 * (AmbLevel - 3))), 4, Math.Max(4, H - 3));
                if (FireHeat == null || FireW != W || FireH != fh) { FireW = W; FireH = fh; FireHeat = new double[W * fh]; }
                FireAcc += dt;
                double decay = 0.085 - 0.012 * (AmbLevel - 3);
                int steps = 0;
                while (FireAcc >= 1 / 24.0 && steps++ < 4)
                {
                    FireAcc -= 1 / 24.0;
                    for (int x = 0; x < W; x++) FireHeat[(fh - 1) * W + x] = Rnd.NextDouble() < 0.82 ? 0.7 + Rnd.NextDouble() * 0.3 : Rnd.NextDouble() * 0.4;
                    for (int y = 0; y < fh - 1; y++)
                        for (int x = 0; x < W; x++)
                        {
                            double a = FireHeat[(y + 1) * W + x] * 2, b = FireHeat[(y + 1) * W + Math.Max(0, x - 1)], cc = FireHeat[(y + 1) * W + Math.Min(W - 1, x + 1)];
                            double below2 = y + 2 < fh ? FireHeat[(y + 2) * W + x] : FireHeat[(y + 1) * W + x];
                            double h = (a + b + cc + below2) / 5.0 - decay * (0.4 + Rnd.NextDouble() * 0.9);
                            FireHeat[y * W + x] = h > 0 ? h : 0;
                        }
                }
                if (FireAcc > 0.2) FireAcc = 0;
                int top = H - 2 - fh;   // en alttaki iki satır alt çubuğa ayrılır
                for (int y = 0; y < fh; y++)
                {
                    int row = top + y; if (row < 0 || row >= H) continue;
                    for (int x = 0; x < W; x++)
                    {
                        double h = FireHeat[y * W + x];
                        if (h < 0.1) continue;
                        string ch = h < 0.2 ? "·" : h < 0.36 ? "░" : h < 0.55 ? "▒" : h < 0.75 ? "▓" : "█";
                        double r = 70 + h * 200, g = h * h * 190, b = h * h * h * h * 70;
                        Put(rows, row, x, $"{E}[38;2;{Ps.Int(12 + (Math.Min(255, r) - 12) * bright)};{Ps.Int(12 + (g - 12 < 0 ? 0 : g - 12) * bright)};{Ps.Int(12 + b * bright)}m{ch}");
                    }
                }
                break;
            }
        }
        MeteorRows = rows;
    }
}
