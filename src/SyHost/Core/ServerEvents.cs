// =====================================================================
//  SyHost - sunucu olayları (yalnızca Modern)
//  Olay olunca oyunculara mesaj ve Minecraft sesi, bilgisayarda Windows sesi ve bildirim.
//  Hepsi varsayılan KAPALI. Ayarlar: ayarlar.json "olaylar" (olay kimliği -> EventCfg).
//  Oyuncu adı ve ses kimliği sunucuya komut olarak gittiği için sıkı denetlenir (komut enjeksiyonu olmasın).
// =====================================================================
using System.Text;
using System.Text.RegularExpressions;

namespace SyHost;

public sealed class EventCfg
{
    public bool? acik { get; set; }
    public string mesaj { get; set; }
    public string ses { get; set; }
    public int? sn { get; set; }
}

public sealed class EventDef
{
    public string Id, Label, Help, DefMsg, DefSound;
    public bool InGame;     // true: mesaj/ses oyuncularda (Minecraft sesi); false: bilgisayarda (Windows sesi + bildirim)
    public bool HasDelay;   // kapanmadan önce bekleme süresi var mı
    public int DefSec;
}

public static class ServerEvents
{
    public static readonly EventDef[] All =
    {
        new() { Id = "kapanis", Label = "Sunucu kapanırken", Help = "Sunucu kapatılmadan önce oyunculara mesaj ve ses. Sunucu bu süre kadar sonra kapanır.", InGame = true, HasDelay = true, DefSec = 5,
                DefMsg = "Sunucu {sn} saniye içinde kapanıyor, dünya kaydedilecek. Görüşürüz!", DefSound = "minecraft:block.note_block.bell" },
        new() { Id = "acilis", Label = "Sunucu açılınca", Help = "Sunucu girilebilir olunca bilgisayarda ses çalar ve bildirim çıkar.", InGame = false,
                DefMsg = "{sunucu} açık, girilebilir.", DefSound = "Asterisk" },
        new() { Id = "giris", Label = "Oyuncu girince", Help = "Oyuncu katılınca ona karşılama mesajı ve sesi. {oyuncu} adı yazar.", InGame = true,
                DefMsg = "Hoş geldin {oyuncu}!", DefSound = "minecraft:entity.player.levelup" },
        new() { Id = "cikis", Label = "Oyuncu çıkınca", Help = "Oyuncu ayrılınca kalanlara mesaj. {oyuncu} adı yazar.", InGame = true,
                DefMsg = "{oyuncu} oyundan ayrıldı.", DefSound = "" },
        new() { Id = "cokme", Label = "Sunucu çökünce", Help = "Sunucu beklenmedik kapanınca bilgisayarda ses çalar ve bildirim çıkar.", InGame = false,
                DefMsg = "{sunucu} beklenmedik şekilde kapandı.", DefSound = "Hand" },
    };

    /// <summary>Oyun içi olaylarda önerilen Minecraft sesleri (özel kimlik de yazılabilir).</summary>
    public static readonly string[] McSounds =
    {
        "", "minecraft:block.note_block.bell", "minecraft:entity.player.levelup", "minecraft:entity.experience_orb.pickup",
        "minecraft:block.note_block.pling", "minecraft:entity.villager.yes", "minecraft:block.anvil.land",
        "minecraft:entity.enderman.teleport", "minecraft:block.beacon.deactivate", "minecraft:entity.ender_dragon.growl",
    };

    /// <summary>Bilgisayar olaylarında Windows sesleri.</summary>
    public static readonly string[] WinSounds = { "", "Asterisk", "Exclamation", "Hand", "Question", "Beep" };

    static readonly Regex NameRx = new(@"^[A-Za-z0-9_.\-]{1,32}$", RegexOptions.Compiled);
    static readonly Regex SoundRx = new(@"^[a-z0-9_.\-]+:[a-z0-9_./\-]+$", RegexOptions.Compiled);

    public static EventDef Find(string id) => Array.Find(All, e => e.Id == id);

    public static bool ValidPlayer(string name) => name != null && NameRx.IsMatch(name);
    public static bool ValidMcSound(string s) => string.IsNullOrEmpty(s) || (s.Length <= 100 && SoundRx.IsMatch(s));
    public static bool ValidWinSound(string s) => string.IsNullOrEmpty(s) || Array.IndexOf(WinSounds, s) >= 0;

    public static bool Enabled(IDictionary<string, EventCfg> cfg, string id) => cfg != null && cfg.TryGetValue(id, out EventCfg e) && e.acik == true;
    public static string Message(IDictionary<string, EventCfg> cfg, EventDef d) => cfg != null && cfg.TryGetValue(d.Id, out EventCfg e) && e.mesaj != null ? e.mesaj : d.DefMsg;
    public static string Sound(IDictionary<string, EventCfg> cfg, EventDef d) => cfg != null && cfg.TryGetValue(d.Id, out EventCfg e) && e.ses != null ? e.ses : d.DefSound;
    public static int Seconds(IDictionary<string, EventCfg> cfg, EventDef d) => Math.Clamp(cfg != null && cfg.TryGetValue(d.Id, out EventCfg e) && e.sn != null ? e.sn.Value : d.DefSec, 0, 60);

    public static EventCfg Get(IDictionary<string, EventCfg> cfg, string id)
    {
        if (!cfg.TryGetValue(id, out EventCfg e)) { e = new EventCfg(); cfg[id] = e; }
        return e;
    }

    /// <summary>Mesaj şablonu: {oyuncu}, {sunucu}, {sn}, {oyuncular}. Satır sonu ve denetim karakterleri atılır, 200 karakterle sınırlı.</summary>
    public static string Fill(string template, string player, string server, int sec, int players)
    {
        string t = template ?? "";
        t = t.Replace("{oyuncu}", player ?? "").Replace("{sunucu}", server ?? "").Replace("{sn}", sec.ToString()).Replace("{oyuncular}", players.ToString());
        var sb = new StringBuilder();
        foreach (char ch in t) if (ch >= ' ' && ch != '\u007f') sb.Append(ch);
        string r = sb.ToString().Trim();
        return r.Length > 200 ? r.Substring(0, 200) : r;
    }

    /// <summary>tellraw için JSON düz metni (tırnak, ters bölü ve Unicode kaçışlı).</summary>
    public static string JsonText(string s)
    {
        var sb = new StringBuilder("{\"text\":\"");
        foreach (char ch in s)
        {
            if (ch == '"') sb.Append("\\\"");
            else if (ch == '\\') sb.Append("\\\\");
            else if (ch < ' ') sb.Append("\\u").Append(((int)ch).ToString("x4"));
            else if (ch > '~') sb.Append("\\u").Append(((int)ch).ToString("x4"));
            else sb.Append(ch);
        }
        return sb.Append("\"}").ToString();
    }

    /// <summary>Oyun içi olay için sunucuya gidecek komutlar. target: "@a" ya da geçerli bir oyuncu adı.</summary>
    public static List<string> Commands(string message, string sound, string target)
    {
        var list = new List<string>();
        if (target != "@a" && !ValidPlayer(target)) return list;
        if (!string.IsNullOrEmpty(message)) list.Add("tellraw " + target + " " + JsonText(message));
        if (!string.IsNullOrEmpty(sound) && ValidMcSound(sound)) list.Add("execute as " + target + " at @s run playsound " + sound + " master @s ~ ~ ~ 1 1");
        return list;
    }

    /// <summary>Yazılan Minecraft sesi geçerli mi, değilse düzeltilmiş hâli ("minecraft:" eklenir) ya da null.</summary>
    public static string NormalizeMcSound(string s)
    {
        s = (s ?? "").Trim().ToLowerInvariant();
        if (s.Length == 0) return "";
        if (!s.Contains(':')) s = "minecraft:" + s;
        return ValidMcSound(s) ? s : null;
    }
}
