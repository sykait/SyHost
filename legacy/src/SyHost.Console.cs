// =====================================================================
//  SyHost - konsol: uyarı/hata sınıflandırma, sade anlatım ve süzgeç mantığı
//  İki sürümde ortak (C# 5: $"" , ?. , => , out var YOK; Windows PowerShell'in csc'si derleyebilsin).
//    LogDoctor    sunucu satırını tanır: yığın izi satırı mı, bilinen bir hata mı, sade cümlesi ne
//    ConsoleView  Genel / Uyarılar / Hatalar süzgeci (bit maskesi) ve hazır kombinasyonlar
//  Metinler Türkçe anahtardır; ekranda Lang.L / L ile çevrilir (Lang.Screens.cs).
// =====================================================================
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace SyHost
{
    /// <summary>Bilinen bir sunucu uyarısı/hatası için sade başlık ve "ne yapmalı" ipucu (Türkçe anahtarlar).</summary>
    public sealed class LogHint
    {
        public string Title;
        public string Tip;
    }

    public static class LogDoctor
    {
        sealed class Rule
        {
            public Regex Rx;
            public string Title;
            public string Tip;
        }

        static readonly Rule[] Rules = Build();
        static readonly Dictionary<string, LogHint> Cache = new Dictionary<string, LogHint>();
        static readonly LogHint None = new LogHint();

        // Yığın izi satırları: "\tat a.b.C.d(C.java:12)", "Caused by: ...", "... 25 more", "Suppressed: ...", "java.lang.X: ..."
        static readonly Regex StackRx = new Regex(@"^\s+at\s+\S|^\s*Caused by:|^\s*\.\.\.\s*\d+\s+(more|common frames omitted)|^\s*Suppressed:|^[A-Za-z_][\w$]*(\.[A-Za-z_][\w$]*)+(Exception|Error|Throwable)(:|\s|$)", RegexOptions.Compiled);

        static Rule[] Build()
        {
            List<Rule> l = new List<Rule>();
            Add(l, @"invalid dist DEDICATED_SERVER|Attempted to load class net/minecraft/client|Error loading class: net/minecraft/client",
                "Bir mod, sunucuda olmayan oyuncu kodunu yüklemeye çalışıyor", "Sunucu açılıyorsa çoğu zaman zararsızdır; çöküyorsa o mod sunucu için değildir, çıkar ('optimize' bu tür modları bulur)");
            Add(l, @"OutOfMemoryError|Java heap space|GC overhead limit|Insufficient memory for the Java Runtime",
                "RAM yetmedi", "F3 ile daha yüksek paket seç, sonra 'yeniden' yaz");
            Add(l, @"Failed to bind to port|Address already in use|FAILED TO BIND|BindException",
                "Sunucu portu başka bir programda açık", "Eski sunucuyu kapat ('zorla' yaz) ya da portu kullanan programı kapat");
            Add(l, @"Can't keep up!|Is the server overloaded|A single server tick took",
                "Sunucu yetişemiyor, oyun takılabilir", "Daha yüksek paket seç ya da mod ve oyuncu sayısını azalt");
            Add(l, @"UnsupportedClassVersionError|Unsupported class file major version|class file version|requires Java \d+",
                "Java sürümü bu sunucuya uygun değil", "Sunucuyu yeniden kur, SyHost doğru Java'yı kendisi indirir");
            Add(l, @"You need to agree to the EULA",
                "EULA kabul edilmemiş", "eula.txt içine eula=true yaz ya da sunucuyu SyHost'tan yeniden aç");
            Add(l, @"Missing or unsupported mandatory dependencies|Missing dependency|Missing mandatory|is missing .*dependenc",
                "Bir mod, eksik bir şeye ihtiyaç duyuyor", "Eksik modu ekle ya da mod paketini 'guncelle' ile güncelle");
            Add(l, @"Mixin apply failed|Mixin transformation of|MixinApplyError|InvalidInjectionException|Mixin prepare failed",
                "İki mod birbiriyle çakışıyor", "Son eklediğin modu çıkar ya da mod paketini güncelle");
            Add(l, @"Failed to load mod|Skipping bad mod|ModLoadingException|Could not load mod|Error loading mod|has failed to load|Failed to load plugin",
                "Bir mod yüklenemedi", "Mod sürümü uyumsuz olabilir; paketi 'guncelle' ile güncelle ya da modu çıkar");
            Add(l, @"Registry mismatch|Unable to remap|Missing mods? (detected|from)|Missing registry entr",
                "Dünya ile modlar uyuşmuyor", "Mod paketi değişmiş olabilir; eski paketi kur ya da yedekten dön");
            Add(l, @"Failed to load level|Failed to read level|Exception reading .*level\.dat|level\.dat.*(corrupt|invalid)|world.*corrupt",
                "Dünya dosyası okunamadı", "Bozulmuş olabilir; 'yedekler' klasöründeki son yedeği geri yükle");
            Add(l, @"session\.lock|already locked|Failed to check session lock",
                "Dünya başka bir sunucu tarafından kullanılıyor", "Başka sunucu açıksa kapat ('zorla'), sonra tekrar aç");
            Add(l, @"No space left on device|not enough space on the disk|There is not enough space|Disk full",
                "Disk dolu", "Yer aç, eski yedekleri silebilirsin; sonra tekrar dene");
            Add(l, @"Failed to save (world|chunk|level)|Failed to store chunk|ChunkIOErrorReporter|Could not save (world|chunk|level)|problem while saving|saving chunk data",
                "Dünya kaydedilemedi", "Disk dolu ya da dosya başka programda açık olabilir; sunucuyu kapatıp yedeğe bak");
            Add(l, @"Failed to verify username|Authentication servers are down|Failed to authenticate|Invalid session",
                "Oyuncu doğrulanamadı", "Oyuncunun hesabı ya da internet bağlantısı sorunlu olabilir; F7 profilde online modu kontrol et");
            Add(l, @"TomlParseError|Configuration file .* is not correct|JsonSyntaxException|Failed to parse config|Could not read config|corrupted config",
                "Bir ayar dosyası bozuk", "Config klasöründeki o dosyanın yedeğini al, sonra sil; sunucu yenisini kendisi yapar");
            Add(l, @"UnknownHostException|Failed to download",
                "İnternet bağlantısı sorunu", "Bağlantını kontrol et, sonra tekrar dene");
            Add(l, @"Failed to start the minecraft server|Encountered an unexpected exception",
                "Sunucu açılırken hata oldu", "Üstteki hatalara bak; paketi 'guncelle' ile güncellemeyi dene");
            Add(l, @"^Exception in thread",
                "Sunucuda beklenmeyen bir hata oldu", "F5 ile teknik ayrıntıya bak; sürerse mod paketini güncelle");
            return l.ToArray();
        }

        static void Add(List<Rule> l, string rx, string title, string tip)
        {
            Rule r = new Rule();
            r.Rx = new Regex(rx, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);
            r.Title = title;
            r.Tip = tip;
            l.Add(r);
        }

        /// <summary>Satır, bir yığın izinin devamı mı? (önceki hatanın ayrıntısına eklenir)</summary>
        public static bool IsStackLine(string raw)
        {
            if (raw == null || raw.Length == 0) return false;
            return StackRx.IsMatch(raw);
        }

        /// <summary>Bilinen bir uyarı/hata ise sade başlık ve ipucu (Türkçe anahtarlar); değilse null.</summary>
        public static LogHint Explain(string kind, string msg)
        {
            if (msg == null || (kind != "warn" && kind != "error")) return null;
            LogHint h;
            lock (Cache)
            {
                if (Cache.TryGetValue(msg, out h)) return h == None ? null : h;
            }
            h = None;
            for (int i = 0; i < Rules.Length; i++)
            {
                if (Rules[i].Rx.IsMatch(msg))
                {
                    h = new LogHint();
                    h.Title = Rules[i].Title;
                    h.Tip = Rules[i].Tip;
                    break;
                }
            }
            lock (Cache)
            {
                if (Cache.Count > 2000) Cache.Clear();
                Cache[msg] = h;
            }
            return h == None ? null : h;
        }
    }

    /// <summary>Konsol süzgeci: bit maskesi (1 Genel, 2 Uyarılar, 4 Hatalar).</summary>
    public static class ConsoleView
    {
        public const int Genel = 1;
        public const int Uyari = 2;
        public const int Hata = 4;
        public const int All = 7;

        /// <summary>Kaydın hangi süzgece bağlı olduğu: uyarı, hata ya da genel.</summary>
        public static int Category(string kind)
        {
            if (kind == "warn") return Uyari;
            if (kind == "error") return Hata;
            return Genel;
        }

        /// <summary>Satır konsolda görünsün mü? Genel satırlar sade görünümde yalnızca V=true olanlar, F5 açıkken hepsi.</summary>
        public static bool Shows(int mask, string kind, bool visible, bool detail)
        {
            int cat = Category(kind);
            if ((mask & cat) == 0) return false;
            if (cat != Genel) return true;
            return detail || visible;
        }

        /// <summary>F8: Hepsi → Sadece Genel → Genel+Uyarı → Genel+Hata → Hepsi.</summary>
        public static int Cycle(int mask)
        {
            switch (mask)
            {
                case 7: return 1;
                case 1: return 3;
                case 3: return 5;
                default: return 7;
            }
        }

        public static int Toggle(int mask, int bit)
        {
            return mask ^ bit;
        }

        // Geniş karakterler (Japonca vb.) 2 sütun kaplar: ekrandaki sürümlerin WideRx'i ile aynı aralıklar
        static readonly Regex WideRx = new Regex("[ᄀ-ᅟ⺀-〾ぁ-㏿㐀-䶿一-鿿ꀀ-꓏가-힣豈-﫿︰-﹏＀-｠￠-￦]", RegexOptions.Compiled);

        static int CharW(char ch)
        {
            return (ch >= 0x1100 && WideRx.IsMatch(ch.ToString())) ? 2 : 1;
        }

        public static int Width(string s)
        {
            int n = 0;
            foreach (char ch in s ?? "") n += CharW(ch);
            return n;
        }

        /// <summary>Metni en çok w sütunluk satırlara böl: kelimeler boşluktan sarılır, w'den uzun kelime harf harf bölünür.</summary>
        public static List<string> Wrap(string text, int w)
        {
            List<string> lines = new List<string>();
            if (w < 1) w = 1;
            string cur = "";
            int curW = 0;
            foreach (string word in (text ?? "").Split(' '))
            {
                if (word.Length == 0) continue;
                int ww = Width(word);
                if (ww > w)
                {
                    if (curW > 0) { lines.Add(cur); cur = ""; curW = 0; }
                    foreach (char ch in word)
                    {
                        int cw = CharW(ch);
                        if (curW + cw > w && curW > 0) { lines.Add(cur); cur = ""; curW = 0; }
                        cur += ch; curW += cw;
                    }
                    continue;
                }
                if (curW == 0) { cur = word; curW = ww; }
                else if (curW + 1 + ww <= w) { cur += " " + word; curW += 1 + ww; }
                else { lines.Add(cur); cur = word; curW = ww; }
            }
            if (curW > 0) lines.Add(cur);
            return lines;
        }
    }
}
