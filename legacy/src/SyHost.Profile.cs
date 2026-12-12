// =====================================================================
//  SyHost - sunucu profili: Minecraft'ın sunucu listesinde görünen açıklama (MOTD),
//  simge (server-icon.png) ve oyun ayarları (server.properties, whitelist.json).
//  İki sürüm de bu dosyayı kullanır (bkz. SyHost.Commands.cs): C# 5 ile yazılır.
//  Ekranın kendisi (çizim ve tuşlar) her sürümde ayrı: C# App.Profile.cs, Terminal SyHost.ps1.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace SyHost
{
    /// <summary>Açıklamanın bir harfi ve biçimi. Color -1: Minecraft'ın varsayılanı (gri).</summary>
    public sealed class McChar
    {
        public char Ch;
        public int Color = -1;
        public bool B, I, U;
        public McChar Copy() { var c = new McChar(); c.Ch = Ch; c.Color = Color; c.B = B; c.I = I; c.U = U; return c; }
    }

    /// <summary>İki satırlık açıklama ve yazılacak harflerin biçimi.</summary>
    public sealed class MotdDoc
    {
        public const int MaxLen = 45;   // Minecraft'ın listesinde bir satıra sığan yaklaşık harf sayısı
        public List<McChar>[] Lines = { new List<McChar>(), new List<McChar>() };
        public int Color = -1;
        public bool B, I, U;

        public void Type(int line, char ch)
        {
            if (line < 0 || line > 1 || Lines[line].Count >= MaxLen || ch < 32 || ch == '§') return;
            var c = new McChar(); c.Ch = ch; c.Color = Color; c.B = B; c.I = I; c.U = U;
            Lines[line].Add(c);
        }

        public void Back(int line) { if (line >= 0 && line <= 1 && Lines[line].Count > 0) Lines[line].RemoveAt(Lines[line].Count - 1); }
        public void Clear(int line) { if (line >= 0 && line <= 1) Lines[line].Clear(); }

        /// <summary>Satırın tamamını şu anki biçimle boya.</summary>
        public void Paint(int line)
        {
            if (line < 0 || line > 1) return;
            foreach (McChar c in Lines[line]) { c.Color = Color; c.B = B; c.I = I; c.U = U; }
        }

        /// <summary>Renk sırası: varsayılan, sonra Minecraft'ın 16 rengi.</summary>
        public void NextColor(int d) { Color = ((Color + 1 + d) % 17 + 17) % 17 - 1; }

        public string Text(int line)
        {
            var sb = new StringBuilder();
            foreach (McChar c in Lines[line]) sb.Append(c.Ch);
            return sb.ToString();
        }

        /// <summary>Minecraft biçimi: §renk §l §o §n, satırlar arası \n.</summary>
        public string Encode()
        {
            var sb = new StringBuilder();
            for (int l = 0; l < 2; l++)
            {
                if (l == 1) { if (Lines[1].Count == 0) break; sb.Append('\n'); }
                McChar prev = null;
                foreach (McChar c in Lines[l])
                {
                    bool same = prev != null && prev.Color == c.Color && prev.B == c.B && prev.I == c.I && prev.U == c.U;
                    if (!same)
                    {
                        if (prev != null || c.Color >= 0 || c.B || c.I || c.U)
                        {
                            sb.Append(c.Color >= 0 ? "§" + Motd.Codes[c.Color] : "§r");
                            if (c.B) sb.Append("§l");
                            if (c.I) sb.Append("§o");
                            if (c.U) sb.Append("§n");
                        }
                    }
                    sb.Append(c.Ch);
                    prev = c;
                }
            }
            string s = sb.ToString();
            return s.StartsWith("§r", StringComparison.Ordinal) ? s.Substring(2) : s;
        }

        public static MotdDoc Parse(string motd)
        {
            var d = new MotdDoc();
            motd = (motd ?? "").Replace("\r", "");
            int line = 0;
            int color = -1; bool b = false, it = false, u = false;
            for (int i = 0; i < motd.Length; i++)
            {
                char ch = motd[i];
                if (ch == '\n') { line++; if (line > 1) break; color = -1; b = it = u = false; continue; }
                if (ch == '§' && i + 1 < motd.Length)
                {
                    char k = char.ToLowerInvariant(motd[++i]);
                    int ci = Motd.Codes.IndexOf(k);
                    if (ci >= 0) { color = ci; b = it = u = false; }
                    else if (k == 'l') b = true;
                    else if (k == 'o') it = true;
                    else if (k == 'n') u = true;
                    else if (k == 'r') { color = -1; b = it = u = false; }
                    continue;
                }
                if (d.Lines[line].Count >= MaxLen) continue;
                var c = new McChar(); c.Ch = ch; c.Color = color; c.B = b; c.I = it; c.U = u;
                d.Lines[line].Add(c);
            }
            return d;
        }
    }

    public static class Motd
    {
        public const string Codes = "0123456789abcdef";
        // Minecraft'ın renkleri (0-f) ve varsayılan gri
        public static readonly int[][] Rgb =
        {
            new[] { 0, 0, 0 }, new[] { 0, 0, 170 }, new[] { 0, 170, 0 }, new[] { 0, 170, 170 }, new[] { 170, 0, 0 }, new[] { 170, 0, 170 },
            new[] { 255, 170, 0 }, new[] { 170, 170, 170 }, new[] { 85, 85, 85 }, new[] { 85, 85, 255 }, new[] { 85, 255, 85 },
            new[] { 85, 255, 255 }, new[] { 255, 85, 85 }, new[] { 255, 85, 255 }, new[] { 255, 255, 85 }, new[] { 255, 255, 255 },
        };
        /// <summary>Renklerin adları (Türkçe anahtar; ekranda çevrilir). İlki varsayılan.</summary>
        public static readonly string[] Names =
        {
            "Varsayılan (gri)", "Siyah", "Koyu mavi", "Koyu yeşil", "Koyu turkuaz", "Koyu kırmızı", "Mor", "Altın", "Gri",
            "Koyu gri", "Mavi", "Yeşil", "Turkuaz", "Kırmızı", "Pembe", "Sarı", "Beyaz",
        };

        static string Fg(int color)
        {
            int[] c = color >= 0 && color < 16 ? Rgb[color] : Rgb[7];
            // Siyah koyu ekranda görünmez: biraz aç
            if (color == 0) c = new[] { 60, 60, 60 };
            return "\u001b[38;2;" + c[0] + ";" + c[1] + ";" + c[2] + "m";
        }

        public static string ColorAnsi(int color) { return Fg(color); }

        /// <summary>Satırı konsol renkleriyle (sonunda \e[0m).</summary>
        public static string Ansi(List<McChar> line)
        {
            var sb = new StringBuilder();
            McChar prev = null;
            foreach (McChar c in line)
            {
                if (prev == null || prev.Color != c.Color || prev.B != c.B || prev.I != c.I || prev.U != c.U)
                {
                    sb.Append("\u001b[0m").Append(Fg(c.Color));
                    if (c.B) sb.Append("\u001b[1m");
                    if (c.I) sb.Append("\u001b[3m");
                    if (c.U) sb.Append("\u001b[4m");
                }
                sb.Append(c.Ch);
                prev = c;
            }
            sb.Append("\u001b[0m");
            return sb.ToString();
        }

        public const int TemplateCount = 5;

        /// <summary>Hazır açıklamalar. tag: çevrilmiş ikinci satır ("Arkadaşlar sunucusu").</summary>
        public static MotdDoc Template(int i, string name, string tag)
        {
            name = name ?? "";
            string up = name.ToUpper(CultureInfo.InvariantCulture);
            string s;
            switch (((i % TemplateCount) + TemplateCount) % TemplateCount)
            {
                case 0: s = "§6§l◆ §e§l" + up + " §6§l◆\n§7" + tag; break;
                case 1: s = "§b§l" + name + "\n§3» §b" + tag; break;
                case 2: s = "§c§l" + name + " §8• §fModded\n§7" + tag; break;
                case 3: s = "§a§l" + name + "\n§2● §a" + tag; break;
                default: s = "§d§l" + name + " §5♦\n§f" + tag; break;
            }
            return MotdDoc.Parse(s);
        }
    }

    /// <summary>server.properties: satır sırası ve yorumlar korunur; Java'nın kaçış kuralları.</summary>
    public static class ServerProps
    {
        public static Dictionary<string, string> Read(string path)
        {
            var d = new Dictionary<string, string>(StringComparer.Ordinal);
            if (!File.Exists(path)) return d;
            foreach (string raw in File.ReadAllLines(path, Encoding.UTF8))
            {
                string line = raw.TrimStart();
                if (line.Length == 0 || line[0] == '#' || line[0] == '!') continue;
                int eq = line.IndexOf('=');
                if (eq < 0) continue;
                d[Unescape(line.Substring(0, eq).Trim())] = Unescape(line.Substring(eq + 1));
            }
            return d;
        }

        public static void Write(string path, IDictionary<string, string> changes)
        {
            var lines = File.Exists(path) ? new List<string>(File.ReadAllLines(path, Encoding.UTF8)) : new List<string>();
            var done = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < lines.Count; i++)
            {
                string line = lines[i].TrimStart();
                if (line.Length == 0 || line[0] == '#' || line[0] == '!') continue;
                int eq = line.IndexOf('=');
                if (eq < 0) continue;
                string key = Unescape(line.Substring(0, eq).Trim());
                string v;
                if (changes.TryGetValue(key, out v)) { lines[i] = key + "=" + Escape(v); done.Add(key); }
            }
            foreach (KeyValuePair<string, string> kv in changes) if (!done.Contains(kv.Key)) lines.Add(kv.Key + "=" + Escape(kv.Value));
            File.WriteAllText(path, string.Join("\n", lines.ToArray()) + "\n", new UTF8Encoding(false));
        }

        public static string Escape(string v)
        {
            var sb = new StringBuilder();
            v = v ?? "";
            for (int i = 0; i < v.Length; i++)
            {
                char ch = v[i];
                if (ch == '\\') sb.Append("\\\\");
                else if (ch == '\n') sb.Append("\\n");
                else if (ch == '\r') sb.Append("\\r");
                else if (ch == '\t') sb.Append("\\t");
                else if (ch == ' ' && i == 0) sb.Append("\\ ");
                else if (ch < 0x20 || ch > 0x7e) sb.Append("\\u").Append(((int)ch).ToString("x4", CultureInfo.InvariantCulture));
                else sb.Append(ch);
            }
            return sb.ToString();
        }

        public static string Unescape(string s)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                char ch = s[i];
                if (ch != '\\' || i + 1 >= s.Length) { sb.Append(ch); continue; }
                char e = s[++i];
                switch (e)
                {
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'u':
                        int code;
                        if (s.Length - i - 1 >= 4 && int.TryParse(s.Substring(i + 1, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out code))
                        { sb.Append((char)code); i += 4; }
                        else sb.Append('u');
                        break;
                    default: sb.Append(e); break;
                }
            }
            return sb.ToString();
        }
    }

    /// <summary>Simge: resmi ortadan kırpıp 64x64 PNG yapar (GDI+; iki sürümde de Windows'un kendisi).</summary>
    public static class ServerIcon
    {
        [StructLayout(LayoutKind.Sequential)]
        struct StartupInput { public int Version; public IntPtr Callback; public int NoThread; public int NoCodecs; }

        [DllImport("gdiplus.dll", ExactSpelling = true)] static extern int GdiplusStartup(out IntPtr token, ref StartupInput input, IntPtr output);
        [DllImport("gdiplus.dll", ExactSpelling = true)] static extern void GdiplusShutdown(IntPtr token);
        [DllImport("gdiplus.dll", ExactSpelling = true, CharSet = CharSet.Unicode)] static extern int GdipLoadImageFromFile(string file, out IntPtr image);
        [DllImport("gdiplus.dll", ExactSpelling = true)] static extern int GdipGetImageWidth(IntPtr image, out uint w);
        [DllImport("gdiplus.dll", ExactSpelling = true)] static extern int GdipGetImageHeight(IntPtr image, out uint h);
        [DllImport("gdiplus.dll", ExactSpelling = true)] static extern int GdipCreateBitmapFromScan0(int w, int h, int stride, int format, IntPtr scan0, out IntPtr bitmap);
        [DllImport("gdiplus.dll", ExactSpelling = true)] static extern int GdipGetImageGraphicsContext(IntPtr image, out IntPtr graphics);
        [DllImport("gdiplus.dll", ExactSpelling = true)] static extern int GdipSetInterpolationMode(IntPtr graphics, int mode);
        [DllImport("gdiplus.dll", ExactSpelling = true)] static extern int GdipSetPixelOffsetMode(IntPtr graphics, int mode);
        [DllImport("gdiplus.dll", ExactSpelling = true)] static extern int GdipDrawImageRectRectI(IntPtr graphics, IntPtr image, int dx, int dy, int dw, int dh, int sx, int sy, int sw, int sh, int unit, IntPtr attrs, IntPtr cb, IntPtr cbData);
        [DllImport("gdiplus.dll", ExactSpelling = true, CharSet = CharSet.Unicode)] static extern int GdipSaveImageToFile(IntPtr image, string file, ref Guid encoder, IntPtr prms);
        [DllImport("gdiplus.dll", ExactSpelling = true)] static extern int GdipBitmapGetPixel(IntPtr bitmap, int x, int y, out int argb);
        [DllImport("gdiplus.dll", ExactSpelling = true)] static extern int GdipDeleteGraphics(IntPtr graphics);
        [DllImport("gdiplus.dll", ExactSpelling = true)] static extern int GdipDisposeImage(IntPtr image);

        static readonly object Gate = new object();
        static IntPtr token;

        static void Start()
        {
            if (token != IntPtr.Zero) return;
            var si = new StartupInput(); si.Version = 1;
            if (GdiplusStartup(out token, ref si, IntPtr.Zero) != 0) { token = IntPtr.Zero; throw new PackError("Resim açılamadı.", null); }
        }

        // Kare olacak şekilde ortadan kırpıp size x size bitmap yap (çağıran GdipDisposeImage ile bırakır)
        static IntPtr Square(string src, int size)
        {
            IntPtr img;
            if (GdipLoadImageFromFile(src, out img) != 0 || img == IntPtr.Zero) throw new PackError("Bu dosya bir resim değil (png, jpg, gif, bmp).", null);
            try
            {
                uint w, h;
                GdipGetImageWidth(img, out w); GdipGetImageHeight(img, out h);
                if (w == 0 || h == 0) throw new PackError("Bu dosya bir resim değil (png, jpg, gif, bmp).", null);
                int side = (int)Math.Min(w, h), sx = (int)(w - side) / 2, sy = (int)(h - side) / 2;
                IntPtr bmp;
                if (GdipCreateBitmapFromScan0(size, size, 0, 0x26200A, IntPtr.Zero, out bmp) != 0) throw new PackError("Resim açılamadı.", null);
                IntPtr g;
                GdipGetImageGraphicsContext(bmp, out g);
                // Küçük resimler (piksel sanatı) bulanıklaşmasın: büyütürken en yakın komşu, küçültürken yüksek kalite
                GdipSetInterpolationMode(g, side < size ? 5 : 7);
                GdipSetPixelOffsetMode(g, 4);
                GdipDrawImageRectRectI(g, img, 0, 0, size, size, sx, sy, side, side, 2, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
                GdipDeleteGraphics(g);
                return bmp;
            }
            finally { GdipDisposeImage(img); }
        }

        /// <summary>src resmini dst'ye 64x64 PNG olarak yaz. Hata PackError (Türkçe anahtar).</summary>
        public static void Make(string src, string dst)
        {
            lock (Gate)
            {
                Start();
                IntPtr bmp = Square(src, 64);
                try
                {
                    var png = new Guid("557CF406-1A04-11D3-9A73-0000F81EF32E");
                    string tmp = dst + ".tmp";
                    if (GdipSaveImageToFile(bmp, tmp, ref png, IntPtr.Zero) != 0) throw new PackError("Simge kaydedilemedi.", null);
                    if (File.Exists(dst)) File.Delete(dst);
                    File.Move(tmp, dst);
                }
                finally { GdipDisposeImage(bmp); }
            }
        }

        /// <summary>Önizleme için 16x16 piksel (ARGB); okunamazsa null.</summary>
        public static int[] Pixels16(string png)
        {
            try
            {
                if (!File.Exists(png)) return null;
                lock (Gate)
                {
                    Start();
                    IntPtr bmp = Square(png, 16);
                    try
                    {
                        var px = new int[256];
                        for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) { int a; GdipBitmapGetPixel(bmp, x, y, out a); px[y * 16 + x] = a; }
                        return px;
                    }
                    finally { GdipDisposeImage(bmp); }
                }
            }
            catch { return null; }
        }

        /// <summary>Simgenin konsoldaki hâli: 8 satır x 16 sütun (▀ ile iki piksel bir harf). px null ise boş kutu.</summary>
        public static string[] Rows(int[] px)
        {
            var rows = new string[8];
            for (int r = 0; r < 8; r++)
            {
                var sb = new StringBuilder();
                for (int x = 0; x < 16; x++)
                {
                    int top = px == null ? Empty(x, r * 2) : px[(r * 2) * 16 + x];
                    int bot = px == null ? Empty(x, r * 2 + 1) : px[(r * 2 + 1) * 16 + x];
                    sb.Append("\u001b[38;2;").Append(Mix(top)).Append("m\u001b[48;2;").Append(Mix(bot)).Append("m▀");
                }
                sb.Append("\u001b[0m");
                rows[r] = sb.ToString();
            }
            return rows;
        }

        // Simge yokken: dama deseni
        static int Empty(int x, int y) { return ((x / 2 + y / 2) % 2 == 0) ? unchecked((int)0xFF2A2A30) : unchecked((int)0xFF222228); }

        // Saydam pikseller koyu zemine karışır
        static string Mix(int argb)
        {
            int a = (argb >> 24) & 0xFF, r = (argb >> 16) & 0xFF, g = (argb >> 8) & 0xFF, b = argb & 0xFF;
            r = (r * a + 18 * (255 - a)) / 255; g = (g * a + 18 * (255 - a)) / 255; b = (b * a + 20 * (255 - a)) / 255;
            return r + ";" + g + ";" + b;
        }
    }

    /// <summary>Beyaz liste (whitelist.json). Sunucu kapalıyken dosya düzenlenir; açıkken ekran sunucuya komut gönderir.</summary>
    public static class WhiteList
    {
        public static List<string> Names(string serverDir)
        {
            var list = new List<string>();
            try
            {
                string f = Path.Combine(serverDir, "whitelist.json");
                if (!File.Exists(f)) return list;
                var arr = MiniJson.Parse(File.ReadAllText(f, Encoding.UTF8)) as List<object>;
                if (arr != null) foreach (object o in arr) { string n = MiniJson.Str(MiniJson.Get(o as Dictionary<string, object>, "name")); if (!string.IsNullOrEmpty(n)) list.Add(n); }
            }
            catch { }
            return list;
        }

        static List<KeyValuePair<string, string>> Entries(string f)
        {
            var list = new List<KeyValuePair<string, string>>();
            try
            {
                if (!File.Exists(f)) return list;
                var arr = MiniJson.Parse(File.ReadAllText(f, Encoding.UTF8)) as List<object>;
                if (arr != null)
                    foreach (object o in arr)
                    {
                        var d = o as Dictionary<string, object>;
                        string n = MiniJson.Str(MiniJson.Get(d, "name")), u = MiniJson.Str(MiniJson.Get(d, "uuid"));
                        if (!string.IsNullOrEmpty(n) && !string.IsNullOrEmpty(u)) list.Add(new KeyValuePair<string, string>(n, u));
                    }
            }
            catch { }
            return list;
        }

        static void Save(string f, List<KeyValuePair<string, string>> list)
        {
            var sb = new StringBuilder("[");
            for (int i = 0; i < list.Count; i++)
            {
                sb.Append(i == 0 ? "\n" : ",\n");
                sb.Append("  {\n    \"uuid\": \"").Append(list[i].Value).Append("\",\n    \"name\": \"").Append(list[i].Key).Append("\"\n  }");
            }
            sb.Append(list.Count > 0 ? "\n]" : "]");
            File.WriteAllText(f, sb.ToString(), new UTF8Encoding(false));
        }

        /// <summary>Geçerli bir Minecraft adı mı (3-16 harf, rakam, alt çizgi).</summary>
        public static bool ValidName(string n)
        {
            if (string.IsNullOrEmpty(n) || n.Length < 3 || n.Length > 16) return false;
            foreach (char ch in n) if (!(ch >= 'a' && ch <= 'z' || ch >= 'A' && ch <= 'Z' || ch >= '0' && ch <= '9' || ch == '_')) return false;
            return true;
        }

        /// <summary>Çevrim dışı (online-mode=false) oyuncunun kimliği: Minecraft'ın kendi kuralı.</summary>
        public static string OfflineUuid(string name)
        {
            byte[] h;
            using (var md5 = MD5.Create()) h = md5.ComputeHash(Encoding.UTF8.GetBytes("OfflinePlayer:" + name));
            h[6] = (byte)((h[6] & 0x0f) | 0x30);
            h[8] = (byte)((h[8] & 0x3f) | 0x80);
            return Dashes(BitConverter.ToString(h).Replace("-", "").ToLowerInvariant());
        }

        static string Dashes(string x) { return x.Substring(0, 8) + "-" + x.Substring(8, 4) + "-" + x.Substring(12, 4) + "-" + x.Substring(16, 4) + "-" + x.Substring(20, 12); }

        /// <summary>Dosyaya ekle. online: kimlik Mojang'dan alınır (ad yoksa hata). Hata PackError.</summary>
        public static void Add(string serverDir, string name, bool online)
        {
            if (!ValidName(name)) throw new PackError("Geçersiz oyuncu adı: '{0}'", name);
            string f = Path.Combine(serverDir, "whitelist.json");
            var list = Entries(f);
            foreach (var kv in list) if (string.Equals(kv.Key, name, StringComparison.OrdinalIgnoreCase)) return;
            string uuid;
            if (online)
            {
                try
                {
                    var req = (HttpWebRequest)WebRequest.Create("https://api.mojang.com/users/profiles/minecraft/" + Uri.EscapeDataString(name));
                    req.UserAgent = "sykait/SyHost/" + PackTools.AppVersion + " (github.com/sykait/SyHost)";
                    req.Timeout = 10000;
                    string text;
                    using (var resp = (HttpWebResponse)req.GetResponse())
                    using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8)) text = sr.ReadToEnd();
                    var d = MiniJson.Parse(text) as Dictionary<string, object>;
                    string id = MiniJson.Str(MiniJson.Get(d, "id"));
                    string real = MiniJson.Str(MiniJson.Get(d, "name"));
                    if (string.IsNullOrEmpty(id) || id.Length != 32) throw new PackError("Böyle bir Minecraft hesabı yok: '{0}'", name);
                    uuid = Dashes(id.ToLowerInvariant());
                    if (!string.IsNullOrEmpty(real)) name = real;
                }
                catch (WebException e)
                {
                    var hr = e.Response as HttpWebResponse;
                    if (hr != null && (hr.StatusCode == HttpStatusCode.NotFound || (int)hr.StatusCode == 204)) throw new PackError("Böyle bir Minecraft hesabı yok: '{0}'", name);
                    throw new PackError("Mojang'a ulaşılamadı: {0}", e.Message);
                }
            }
            else uuid = OfflineUuid(name);
            list.Add(new KeyValuePair<string, string>(name, uuid));
            Save(f, list);
        }

        public static void Remove(string serverDir, string name)
        {
            string f = Path.Combine(serverDir, "whitelist.json");
            var list = Entries(f);
            list.RemoveAll(delegate (KeyValuePair<string, string> kv) { return string.Equals(kv.Key, name, StringComparison.OrdinalIgnoreCase); });
            Save(f, list);
        }
    }

    /// <summary>Profil ekranının durumu (iki sürüm aynı alanları kullanır).</summary>
    public sealed class ProfileState
    {
        public string Dir = "", Name = "";
        public Dictionary<string, string> Props = new Dictionary<string, string>(StringComparer.Ordinal);
        public Dictionary<string, string> Changes = new Dictionary<string, string>(StringComparer.Ordinal);
        public MotdDoc Motd = new MotdDoc();
        public int Field;              // seçili satır
        public int Template = -1;      // son seçilen hazır açıklama
        public int[] IconPx;           // önizleme pikselleri (null: simge yok)
        public bool HasIcon;
        public List<string> Wl = new List<string>();
        public int WlSel;
        public string WlInput = "";
        public string Mode = "liste";  // liste | wl | sor
        public string Note, NoteKind;  // NoteKind: ok, warn, error
        public bool Restart;           // sunucu açıkken yeniden başlatma isteyen bir şey değişti
        public string Return = "home"; // home | server

        public int IdleMin;            // boşken kapat: kaç dakika sonra (0: kapalı). Sunucu ayarı (sunucular.json), server.properties değil
        public bool RamBack = true;    // boşta RAM'i Windows'a geri ver (sunucular.json)
        public bool ExtraDirty;        // IdleMin ya da RamBack değişti: ekran sunucular.json'a yazmalı

        public int GcPct;              // sunucunun Java belleği bu yüzdeye gelince çöp topla (0: kapalı). Yalnızca Modern kullanır
        public static bool ShowGc;     // Modern açar; Terminal sürümünde "gcEsik" satırı hiç görünmez
        static readonly string[] BaseFields = { "motd1", "motd2", "sablon", "simge", "online", "oyuncu", "beyaz", "zorluk", "mod", "pvp", "gorus",
            "dunya", "hayvan", "canavar", "koylu", "komutblok", "ucma", "nether", "yapilar", "koruma", "bosKapat", "ramGeri" };
        static readonly string[] GcFields = { "motd1", "motd2", "sablon", "simge", "online", "oyuncu", "beyaz", "zorluk", "mod", "pvp", "gorus",
            "dunya", "hayvan", "canavar", "koylu", "komutblok", "ucma", "nether", "yapilar", "koruma", "bosKapat", "ramGeri", "gcEsik" };
        public static string[] Fields { get { return ShowGc ? GcFields : BaseFields; } }
        public static readonly string[] Difficulties = { "peaceful", "easy", "normal", "hard" };
        public static readonly string[] GameModes = { "survival", "creative", "adventure" };

        public static ProfileState Load(string dir, string name)
        {
            var p = new ProfileState();
            p.Dir = dir ?? ""; p.Name = name ?? "";
            p.Props = ServerProps.Read(Path.Combine(p.Dir, "server.properties"));
            p.Motd = MotdDoc.Parse(p.Get("motd", ""));
            string icon = Path.Combine(p.Dir, "server-icon.png");
            p.HasIcon = File.Exists(icon);
            p.IconPx = ServerIcon.Pixels16(icon);
            p.Wl = WhiteList.Names(p.Dir);
            return p;
        }

        public string Get(string key, string def)
        {
            string v;
            if (Changes.TryGetValue(key, out v)) return v;
            if (Props.TryGetValue(key, out v)) return v;
            return def;
        }

        public bool Bool(string key, bool def) { string v = Get(key, def ? "true" : "false"); return string.Equals(v.Trim(), "true", StringComparison.OrdinalIgnoreCase); }

        public int Int(string key, int def)
        {
            int n;
            return int.TryParse(Get(key, "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out n) ? n : def;
        }

        public void Set(string key, string value) { Changes[key] = value; Restart = true; }

        public string FieldKey { get { return Fields[Math.Max(0, Math.Min(Fields.Length - 1, Field))]; } }

        /// <summary>← → : seçili ayarı değiştir. Açıklama satırlarında rengi değiştirir.</summary>
        public void Change(int d)
        {
            switch (FieldKey)
            {
                case "motd1": case "motd2": Motd.NextColor(d); break;
                case "sablon": break;   // ekran çevrilmiş ikinci satırla Template'i çağırır
                case "online": SetOnline(!Bool("online-mode", true)); break;
                case "oyuncu": Set("max-players", Math.Max(1, Math.Min(200, Int("max-players", 20) + d)).ToString(CultureInfo.InvariantCulture)); break;
                case "beyaz": SetWhitelist(!Bool("white-list", false)); break;
                case "zorluk": Set("difficulty", Cycle(Difficulties, Get("difficulty", "easy"), d)); break;
                case "mod": Set("gamemode", Cycle(GameModes, Get("gamemode", "survival"), d)); break;
                case "pvp": Set("pvp", Bool("pvp", true) ? "false" : "true"); break;
                case "gorus": Set("view-distance", Math.Max(3, Math.Min(32, Int("view-distance", 10) + d)).ToString(CultureInfo.InvariantCulture)); break;
                case "dunya": break;   // tohum ve dünya türü sonradan değişmez (salt okunur)
                case "hayvan": Flip("spawn-animals", true); break;
                case "canavar": Flip("spawn-monsters", true); break;
                case "koylu": Flip("spawn-npcs", true); break;
                case "komutblok": Flip("enable-command-block", false); break;
                case "ucma": Flip("allow-flight", false); break;
                case "nether": Flip("allow-nether", true); break;
                case "yapilar": Flip("generate-structures", true); break;
                case "koruma": Set("spawn-protection", Math.Max(0, Math.Min(64, Int("spawn-protection", 16) + d)).ToString(CultureInfo.InvariantCulture)); break;
                case "bosKapat": IdleMin = RamAdvisor.NextIdle(IdleMin, d); ExtraDirty = true; break;   // yeniden başlatma gerekmez
                case "ramGeri": RamBack = !RamBack; ExtraDirty = true; Restart = true; break;           // bir sonraki açılışta geçerli olur
                case "gcEsik": GcPct = RamAdvisor.NextGc(GcPct, d); ExtraDirty = true; break;           // yeniden başlatma gerekmez
            }
        }

        // Açık / kapalı değiştir (server.properties)
        void Flip(string key, bool def) { Set(key, Bool(key, def) ? "false" : "true"); }

        // Orijinal Minecraft'ı olmayanlar da girebilsin: imzalı sohbet zorunluluğu da kapanır (yoksa sohbette atılırlar)
        public void SetOnline(bool on)
        {
            Set("online-mode", on ? "true" : "false");
            Set("enforce-secure-profile", on ? "true" : "false");
        }

        public void SetWhitelist(bool on)
        {
            Set("white-list", on ? "true" : "false");
            Set("enforce-whitelist", on ? "true" : "false");
        }

        static string Cycle(string[] list, string cur, int d)
        {
            int i = Array.IndexOf(list, (cur ?? "").Trim().ToLowerInvariant());
            if (i < 0) i = 0; else i = ((i + d) % list.Length + list.Length) % list.Length;
            return list[i];
        }

        /// <summary>Açıklama değiştiyse Changes'e yaz.</summary>
        public void SyncMotd()
        {
            string m = Motd.Encode();
            if (m != Get("motd", "")) Set("motd", m);
        }

        /// <summary>Değişiklikleri server.properties'e yaz. Bir şey yazıldıysa true.</summary>
        public bool Save()
        {
            SyncMotd();
            if (Changes.Count == 0) return false;
            ServerProps.Write(Path.Combine(Dir, "server.properties"), Changes);
            foreach (KeyValuePair<string, string> kv in Changes) Props[kv.Key] = kv.Value;
            Changes.Clear();
            return true;
        }
    }
}
