// =====================================================================
//  SyHost - komut listesi, açıklamalar, Tab ile tamamlama ve kısa komutlar
//  İki sürüm de bu dosyayı kullanır: Terminal sürümü SyHost.Core.dll içinde,
//  C# sürümü doğrudan derler (src\SyHost\SyHost.csproj). Bu yüzden C# 5 ile yazılır
//  (.NET Framework'ün csc.exe'si): $"..", ?. , => gövdeleri yok.
//  Açıklamalar ve kullanım parçaları Türkçe anahtardır; ekranda seçili dile çevrilir
//  (C#: Lang.L, Terminal: L). Çeviriler src\SyHost\App\Lang.Screens.cs içinde.
// =====================================================================
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace SyHost
{
    /// <summary>Bir komut: adı, kullanımı, açıklaması ve argümanlarının türü.</summary>
    public sealed class CmdDef
    {
        public string Tr;         // Türkçe ekranda görünen ad
        public string En;         // diğer dillerde görünen ad
        public string[] Alias;    // ayrıca kabul edilen adlar
        public string[] Usage;    // kullanım parçaları (her biri çevrilir): "<oyuncu>", "[sebep]"
        public string Desc;       // açıklama (Türkçe anahtar)
        public string Group;      // syhost, kisa, mc
        public string[] Args;     // her argümanın türü: player, name, pack, gamemode, ... ya da "a|b|c"

        public string Name(string lang) { return lang == "tr" ? Tr : En; }
    }

    /// <summary>Giriş satırının altında değil üstünde görünen öneriler (Minecraft'taki gibi).</summary>
    public sealed class CmdSuggest
    {
        public bool ArgMode;              // false: komut adları, true: komutun argümanı
        public CmdDef Cmd;                // ArgMode'da yazılan komut
        public int ArgIndex;              // ArgMode'da kaçıncı argüman (0'dan)
        public string Partial = "";       // tamamlanan yarım kelime
        public bool Slash;                // satır / ile başladı
        public List<string> Items = new List<string>();   // önerilen metinler
        public List<CmdDef> Defs = new List<CmdDef>();    // ad modunda her önerinin komutu
    }

    public static class Cmds
    {
        public static readonly List<CmdDef> All = new List<CmdDef>();
        static readonly Regex SpaceRx = new Regex(@"\s+");
        static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

        static void Add(string group, string tr, string en, string desc, string usage, string args, params string[] alias)
        {
            var d = new CmdDef();
            d.Group = group; d.Tr = tr; d.En = en; d.Desc = desc;
            d.Usage = string.IsNullOrEmpty(usage) ? new string[0] : usage.Split(' ');
            d.Args = string.IsNullOrEmpty(args) ? new string[0] : args.Split(' ');
            d.Alias = alias ?? new string[0];
            All.Add(d);
        }

        static Cmds()
        {
            // ---------- SyHost ----------
            Add("syhost", "yardim", "help", "Yardımı açar. yardim <komut>: o komutu anlatır.", "[komut]", "command", "?");
            Add("syhost", "komutlar", "commands", "Tüm komutları açıklamalarıyla listeler.", "", "");
            Add("syhost", "baslat", "start", "Sunucuyu açar.", "", "");
            Add("syhost", "durdur", "stop", "Sunucuyu güvenle kapatır (dünya kaydedilir).", "", "");
            Add("syhost", "yeniden", "restart", "Sunucuyu kapatıp yeniden açar.", "", "");
            Add("syhost", "paket", "pack", "Performans paketini seçer (F3).", "[paket]", "pack");
            Add("syhost", "yedek", "backup", "Dünyayı hemen yedekler.", "", "");
            Add("syhost", "guncelle", "update", "Mod paketinin yeni sürümünü arar ve kurar.", "", "");
            Add("syhost", "profil", "profile", "Sunucunun açıklamasını, simgesini ve ayarlarını değiştirir (F7).", "", "");
            Add("syhost", "optimize", "optimize", "Sunucuyu RAM ve hız modlarıyla hafifletir. optimize: önerileri gösterir, optimize kur: kurar (sunucu kapalıyken), optimize geri: kaldırır.", "[kur|geri]", "kur|geri");
            Add("syhost", "oyuncular", "players", "Oyundaki oyuncuları gösterir.", "", "", "list");
            Add("syhost", "adres", "address", "Arkadaşlarının gireceği adresi gösterir.", "", "");
            Add("syhost", "kopyala", "copy", "Adresi panoya kopyalar.", "", "");
            Add("syhost", "op", "op", "Oyuncuyu yönetici (OP) yapar.", "<oyuncu>", "name");
            Add("syhost", "unop", "unop", "Oyuncunun yöneticiliğini geri alır.", "<oyuncu>", "name", "deop");
            Add("syhost", "gizle", "hide", "Paneli gizler; sunucu çalışmaya devam eder.", "", "");
            Add("syhost", "kucuk", "mini", "Köşedeki küçük moda geçer.", "", "");
            Add("syhost", "buyuk", "full", "Büyük moda döner.", "", "", "tam");
            Add("syhost", "ustte", "pin", "Küçük modu her zaman üstte tutar ya da bırakır.", "", "");
            Add("syhost", "detay", "detail", "Tüm teknik kayıtları gösterir.", "", "");
            Add("syhost", "sade", "simple", "Sadece önemli olayları gösterir.", "", "");
            Add("syhost", "temizle", "clear", "Konsolu temizler.", "", "", "cls");
            Add("syhost", "klasor", "folder", "Sunucunun klasörünü açar.", "", "");
            Add("syhost", "zorla", "force", "Takılan sunucuyu zorla kapatır.", "", "");
            Add("syhost", "menu", "menu", "Sunucuyu kapatıp ana menüye döner.", "", "", "kapat", "close");
            Add("syhost", "cikis", "exit", "Sunucuyu ve SyHost'u kapatır.", "", "", "quit");

            // ---------- Kısa komutlar (sunucuya oyunun kendi komutlarını gönderir, bir şey kurmaz) ----------
            Add("kisa", "gunduz", "day", "Saati gündüze alır.", "", "");
            Add("kisa", "ogle", "noon", "Saati öğlene alır.", "", "");
            Add("kisa", "gece", "night", "Saati geceye alır.", "", "");
            Add("kisa", "gunes", "sun", "Yağmuru durdurur, havayı açar.", "", "");
            Add("kisa", "yagmur", "rain", "Yağmur yağdırır.", "", "");
            Add("kisa", "firtina", "thunder", "Fırtına başlatır.", "", "");
            Add("kisa", "iyilestir", "heal", "Canı ve açlığı doldurur.", "[oyuncu]", "player");
            Add("kisa", "besle", "feed", "Açlığı doldurur.", "[oyuncu]", "player");
            Add("kisa", "yaratici", "creative", "Yaratıcı moda alır.", "[oyuncu]", "player");
            Add("kisa", "hayatta", "survival", "Hayatta kalma moduna alır.", "[oyuncu]", "player");
            Add("kisa", "macera", "adventure", "Macera moduna alır.", "[oyuncu]", "player");
            Add("kisa", "izleyici", "spectator", "İzleyici moduna alır.", "[oyuncu]", "player");
            Add("kisa", "kaydet", "save", "Dünyayı hemen diske kaydeder.", "", "");
            Add("kisa", "envanter", "keepinv", "Ölünce eşyalar kaybolmasın (keepInventory).", "[ac|kapat]", "onoff");
            Add("kisa", "tps", "tps", "Sunucunun hızını (TPS) gösterir.", "", "");

            // ---------- Minecraft'ın kendi komutları (olduğu gibi sunucuya gider) ----------
            Add("mc", "gamemode", "gamemode", "Oyun modunu değiştirir.", "<mod> [oyuncu]", "gamemode player");
            Add("mc", "time", "time", "Oyun saatini ayarlar.", "<set|add|query> <değer>", "time timeval");
            Add("mc", "weather", "weather", "Havayı değiştirir.", "<clear|rain|thunder>", "weather");
            Add("mc", "difficulty", "difficulty", "Zorluğu değiştirir.", "<zorluk>", "difficulty");
            Add("mc", "gamerule", "gamerule", "Oyun kuralını gösterir ya da değiştirir.", "<kural> [değer]", "gamerule bool");
            Add("mc", "tp", "tp", "Oyuncuyu başka bir oyuncunun yanına ışınlar.", "<oyuncu> <hedef>", "player player", "teleport");
            Add("mc", "give", "give", "Oyuncuya eşya verir.", "<oyuncu> <eşya> [adet]", "player item");
            Add("mc", "effect", "effect", "Oyuncuya etki verir ya da etkileri kaldırır.", "<give|clear> <oyuncu> [etki]", "effectop player effect");
            Add("mc", "xp", "xp", "Deneyim puanı ya da seviyesi verir.", "<add|set|query> <oyuncu> <miktar>", "xpop player", "experience");
            Add("mc", "kill", "kill", "Hedefi öldürür.", "<hedef>", "player");
            Add("mc", "kick", "kick", "Oyuncuyu sunucudan atar.", "<oyuncu> [sebep]", "name");
            Add("mc", "ban", "ban", "Oyuncuyu sunucudan yasaklar.", "<oyuncu> [sebep]", "name");
            Add("mc", "pardon", "pardon", "Oyuncunun yasağını kaldırır.", "<oyuncu>", "");
            Add("mc", "ban-ip", "ban-ip", "Bir IP adresini yasaklar.", "<adres>", "");
            Add("mc", "banlist", "banlist", "Yasaklıları listeler.", "", "");
            Add("mc", "whitelist", "whitelist", "Beyaz listeyi yönetir: açıksa sadece listedekiler girer.", "<on|off|add|remove|list> [oyuncu]", "whitelist name");
            Add("mc", "say", "say", "Oyundaki herkese mesaj yazar.", "<mesaj>", "");
            Add("mc", "msg", "msg", "Bir oyuncuya özel mesaj atar.", "<oyuncu> <mesaj>", "name", "tell", "w");
            Add("mc", "spawnpoint", "spawnpoint", "Oyuncunun doğma noktasını bulunduğu yer yapar.", "[oyuncu]", "player");
            Add("mc", "seed", "seed", "Dünyanın tohumunu (seed) gösterir.", "", "");
            Add("mc", "save-all", "save-all", "Dünyayı diske kaydeder.", "", "");
            Add("mc", "reload", "reload", "Veri paketlerini yeniden yükler.", "", "");
        }

        // PowerShell'deki Norm ile aynı: küçük harf (Türkçe kurallarıyla), Türkçe harfler İngilizceye
        public static string Norm(string s)
        {
            s = (s ?? "").ToLower(Tr);
            return s.Replace('ı', 'i').Replace('ş', 's').Replace('ğ', 'g').Replace('ü', 'u').Replace('ö', 'o').Replace('ç', 'c');
        }

        /// <summary>Adı (ekrandaki, diğer dildeki ya da takma adı) verilen komut; yoksa null.</summary>
        public static CmdDef Find(string word)
        {
            string n = Norm((word ?? "").TrimStart('/'));
            if (n.Length == 0) return null;
            foreach (CmdDef d in All)
            {
                if (n == d.Tr || n == d.En) return d;
                foreach (string a in d.Alias) if (n == a) return d;
            }
            return null;
        }

        /// <summary>Kullanım satırı: komut adı + çevrilmiş parçalar. hi: vurgulanacak parçanın sırası (-1: yok).</summary>
        public static string[] UsageParts(CmdDef d)
        {
            return d.Usage;
        }

        /// <summary>Argüman türünün seçenekleri (Minecraft'ın kendi değerleri).</summary>
        public static string[] Options(string kind, string lang, IList<string> players, IList<string> packs)
        {
            var list = new List<string>();
            switch (kind)
            {
                case "player":
                    if (players != null) list.AddRange(players);
                    list.Add("@a"); list.Add("@p"); list.Add("@r"); list.Add("@s");
                    break;
                case "name":
                    if (players != null) list.AddRange(players);
                    break;
                case "pack": if (packs != null) list.AddRange(packs); break;
                case "gamemode": list.AddRange(new[] { "survival", "creative", "adventure", "spectator" }); break;
                case "time": list.AddRange(new[] { "set", "add", "query" }); break;
                case "timeval": list.AddRange(new[] { "day", "noon", "night", "midnight" }); break;
                case "weather": list.AddRange(new[] { "clear", "rain", "thunder" }); break;
                case "difficulty": list.AddRange(new[] { "peaceful", "easy", "normal", "hard" }); break;
                case "onoff": list.AddRange(lang == "tr" ? new[] { "ac", "kapat" } : new[] { "on", "off" }); break;
                case "bool": list.AddRange(new[] { "true", "false" }); break;
                case "whitelist": list.AddRange(new[] { "on", "off", "add", "remove", "list", "reload" }); break;
                case "effectop": list.AddRange(new[] { "give", "clear" }); break;
                case "xpop": list.AddRange(new[] { "add", "set", "query" }); break;
                case "gamerule":
                    list.AddRange(new[] { "keepInventory", "doDaylightCycle", "doWeatherCycle", "doMobSpawning", "mobGriefing", "doFireTick",
                        "doInsomnia", "playersSleepingPercentage", "naturalRegeneration", "doImmediateRespawn", "showDeathMessages",
                        "announceAdvancements", "randomTickSpeed", "spawnRadius" });
                    break;
                case "effect":
                    list.AddRange(new[] { "speed", "haste", "strength", "regeneration", "resistance", "fire_resistance", "water_breathing",
                        "night_vision", "invisibility", "jump_boost", "slow_falling", "saturation", "instant_health", "glowing" });
                    break;
                case "item":
                    list.AddRange(new[] { "diamond", "iron_ingot", "gold_ingot", "netherite_ingot", "golden_apple", "cooked_beef", "bread",
                        "torch", "oak_log", "ender_pearl", "elytra", "totem_of_undying", "firework_rocket", "experience_bottle" });
                    break;
                case "command":
                    foreach (CmdDef d in All) list.Add(d.Name(lang));
                    list.Sort(StringComparer.Ordinal);
                    break;
            }
            return list.ToArray();
        }

        /// <summary>Yazılan satıra göre öneriler; öneri yoksa null.</summary>
        public static CmdSuggest Suggest(string input, string lang, IList<string> players, IList<string> packs)
        {
            input = input ?? "";
            string t = input.TrimStart();
            if (t.Length == 0) return null;
            var s = new CmdSuggest();
            if (t[0] == '/') { s.Slash = true; t = t.Substring(1); }
            if (!SpaceRx.IsMatch(t))
            {
                // Komut adı: ekrandaki adı yazılanla başlayanlar, alfabetik
                string n = Norm(t);
                if (n.Length == 0 && !s.Slash) return null;
                var hits = new List<CmdDef>();
                // "/" ile yalnızca Minecraft komutları, "/" olmadan yalnızca SyHost komutları (syhost + kısa) önerilir
                foreach (CmdDef d in All) if ((d.Group == "mc") == s.Slash && d.Name(lang).StartsWith(n, StringComparison.Ordinal)) hits.Add(d);
                hits.Sort(delegate (CmdDef a, CmdDef b) { return string.CompareOrdinal(a.Name(lang), b.Name(lang)); });
                if (hits.Count == 0) return null;
                s.Partial = t;
                foreach (CmdDef d in hits) { s.Items.Add(d.Name(lang)); s.Defs.Add(d); }
                return s;
            }
            // Argüman: komut bilinmiyorsa öneri yok
            string[] words = SpaceRx.Split(t);
            CmdDef cmd = Find(words[0]);
            if (cmd == null || (cmd.Group == "mc") != s.Slash) return null;
            bool trailing = char.IsWhiteSpace(t[t.Length - 1]);
            int filled = 0;
            foreach (string w in words) if (w.Length > 0) filled++;
            s.ArgMode = true; s.Cmd = cmd;
            s.ArgIndex = trailing ? filled - 1 : filled - 2;
            s.Partial = trailing ? "" : words[words.Length - 1];
            if (s.ArgIndex >= 0 && s.ArgIndex < cmd.Args.Length)
            {
                string kind = cmd.Args[s.ArgIndex];
                string[] opts = Options(kind, lang, players, packs);
                foreach (string o in opts)
                    if (o.StartsWith(s.Partial, StringComparison.OrdinalIgnoreCase) && !s.Items.Contains(o)) s.Items.Add(o);
            }
            return s;
        }

        /// <summary>sel'inci öneriyle tamamlanmış satır (sonunda bir boşluk).</summary>
        public static string Complete(string input, CmdSuggest s, int sel)
        {
            if (s == null || s.Items.Count == 0) return input;
            if (sel < 0 || sel >= s.Items.Count) sel = 0;
            string item = s.Items[sel];
            if (!s.ArgMode) return (s.Slash ? "/" : "") + item + " ";
            string baseText = (input ?? "").TrimStart();
            return baseText.Substring(0, baseText.Length - s.Partial.Length) + item + " ";
        }

        /// <summary>Seçili önerinin henüz yazılmamış kısmı (giriş satırında soluk görünür); yoksa "".</summary>
        public static string Ghost(string input, CmdSuggest s, int sel)
        {
            if (s == null || s.Items.Count == 0 || string.IsNullOrEmpty(input) || char.IsWhiteSpace(input[input.Length - 1])) return "";
            if (sel < 0 || sel >= s.Items.Count) sel = 0;
            string item = s.Items[sel];
            string typed = s.ArgMode ? s.Partial : Norm(s.Partial);
            if (typed.Length == 0 || item.Length <= typed.Length || !item.StartsWith(typed, StringComparison.OrdinalIgnoreCase)) return "";
            return item.Substring(typed.Length);
        }

        /// <summary>
        /// Kısa komutun sunucuya gidecek Minecraft komutları. Kısa komut değilse null.
        /// Kullanım hatasında boş dizi döner ve warn doldurulur (Türkçe anahtar; {0} komutun adı).
        /// Oyuncu yazılmazsa: oyunda tek kişi varsa o, yoksa herkes (@a).
        /// </summary>
        public static string[] Expand(string word, string arg, IList<string> players, string loader, out string warn)
        {
            warn = null;
            CmdDef d = Find(word);
            if (d == null || d.Group != "kisa") return null;
            arg = (arg ?? "").Trim();
            string first = arg.Length > 0 ? SpaceRx.Split(arg)[0] : "";
            string who = first.Length > 0 ? first : (players != null && players.Count == 1 ? players[0] : "@a");
            switch (d.Tr)
            {
                case "gunduz": return new[] { "time set day" };
                case "ogle": return new[] { "time set noon" };
                case "gece": return new[] { "time set night" };
                case "gunes": return new[] { "weather clear" };
                case "yagmur": return new[] { "weather rain" };
                case "firtina": return new[] { "weather thunder" };
                case "iyilestir": return new[] { "effect give " + who + " minecraft:instant_health 1 4 true", "effect give " + who + " minecraft:saturation 1 20 true" };
                case "besle": return new[] { "effect give " + who + " minecraft:saturation 1 20 true" };
                case "yaratici": return new[] { "gamemode creative " + who };
                case "hayatta": return new[] { "gamemode survival " + who };
                case "macera": return new[] { "gamemode adventure " + who };
                case "izleyici": return new[] { "gamemode spectator " + who };
                case "kaydet": return new[] { "save-all" };
                case "envanter":
                {
                    string v = Norm(first);
                    if (v.Length == 0 || v == "ac" || v == "on" || v == "acik" || v == "true") return new[] { "gamerule keepInventory true" };
                    if (v == "kapat" || v == "off" || v == "kapali" || v == "false") return new[] { "gamerule keepInventory false" };
                    warn = "Kullanım: {0} ac | kapat";
                    return new string[0];
                }
                case "tps":
                    if (string.Equals(loader, "neoforge", StringComparison.OrdinalIgnoreCase)) return new[] { "neoforge tps" };
                    if (string.Equals(loader, "forge", StringComparison.OrdinalIgnoreCase)) return new[] { "forge tps" };
                    warn = "TPS komutu yalnızca NeoForge ve Forge sunucularında var.";
                    return new string[0];
            }
            return null;
        }
    }
}
