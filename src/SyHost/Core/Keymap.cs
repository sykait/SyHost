// =====================================================================
//  SyHost - tuş atamaları (yalnızca Modern)
//  Sunucu ve ana menü ekranlarındaki işlev tuşları değiştirilebilir. Atamalar ayarlar.json "tuslar"da
//  (eylem -> "F7", "Ctrl+K", "Alt+P") saklanır; boşsa varsayılanlar geçerlidir.
//  Uygulama koduna dokunmamak için gelen tuş, ait olduğu eylemin VARSAYILAN tuşuna çevrilir:
//  atanmış tuş = varsayılan tuş gibi çalışır, yerinden alınan varsayılan tuş ise hiçbir şey yapmaz.
// =====================================================================
namespace SyHost;

public sealed class KeyAction
{
    public string Id, Label, Default, Scope;   // Scope: "server" ya da "both" (sunucu + ana menü)
}

public static class Keymap
{
    public static readonly KeyAction[] Actions =
    {
        new() { Id = "help", Label = "Yardım", Default = "F1", Scope = "server" },
        new() { Id = "hide", Label = "Paneli gizle", Default = "F2", Scope = "both" },
        new() { Id = "pack", Label = "Performans paketi", Default = "F3", Scope = "server" },
        new() { Id = "mini", Label = "Küçük mod", Default = "F4", Scope = "server" },
        new() { Id = "detail", Label = "Detaylı konsol", Default = "F5", Scope = "server" },
        new() { Id = "pin", Label = "Küçük modu üstte tut", Default = "F6", Scope = "server" },
        new() { Id = "profile", Label = "Sunucu profili", Default = "F7", Scope = "server" },
        new() { Id = "filters", Label = "Konsol süzgeçleri", Default = "F8", Scope = "server" },
        new() { Id = "settings", Label = "Ayarlar (ana menü)", Default = "F9", Scope = "home" },
        new() { Id = "close", Label = "Kapat", Default = "F10", Scope = "both" },
    };

    // Ctrl+ ile atanamayan harfler: konsolun ya da SyHost'un kendi kısayolları
    const string ReservedCtrl = "CEHIJLMQV";

    public static KeyAction Find(string id) => Array.Find(Actions, a => a.Id == id);

    /// <summary>Tuşun yazılışı: "F7", "Ctrl+K", "Alt+P". Atanamayacak bir tuşsa null.</summary>
    public static string Format(ConsoleKeyInfo k)
    {
        bool ctrl = (k.Modifiers & ConsoleModifiers.Control) != 0, alt = (k.Modifiers & ConsoleModifiers.Alt) != 0, shift = (k.Modifiers & ConsoleModifiers.Shift) != 0;
        if (shift) return null;
        string name;
        if (k.Key >= ConsoleKey.F1 && k.Key <= ConsoleKey.F12) name = "F" + (k.Key - ConsoleKey.F1 + 1);
        else if (k.Key >= ConsoleKey.A && k.Key <= ConsoleKey.Z) name = ((char)('A' + (k.Key - ConsoleKey.A))).ToString();
        else return null;
        bool isF = name[0] == 'F' && name.Length > 1;
        if (isF) return ctrl || alt ? null : name;   // yalnızca düz işlev tuşları
        if (ctrl == alt) return null;                  // harf: Ctrl ya da Alt ile (ikisi birden ya da hiçbiri değil)
        return (ctrl ? "Ctrl+" : "Alt+") + name;
    }

    /// <summary>Bu tuş atanabilir mi? Değilse nedeni (Türkçe anahtar), olursa null.</summary>
    public static string Reject(string key)
    {
        if (key == null) return "Bu tuş atanamaz. İşlev tuşu (F1-F12), Ctrl+harf ya da Alt+harf kullan.";
        if (key == "F11") return "F11 Windows'a ayrılmış.";
        if (key.StartsWith("Ctrl+", StringComparison.Ordinal) && ReservedCtrl.Contains(key[5])) return "Bu Ctrl tuşu SyHost'un ya da konsolun kendi kısayolu.";
        return null;
    }

    /// <summary>Eylemin şu anki tuşu (atanmışsa o, yoksa varsayılan).</summary>
    public static string Effective(IDictionary<string, string> user, KeyAction a) =>
        user != null && user.TryGetValue(a.Id, out string v) && !string.IsNullOrEmpty(v) ? v : a.Default;

    /// <summary>Bu tuşu şu an kullanan başka eylem (varsa).</summary>
    public static KeyAction UsedBy(IDictionary<string, string> user, string key, string exceptId) =>
        Array.Find(Actions, a => a.Id != exceptId && Effective(user, a) == key);

    /// <summary>
    /// Atamayı dene. Tamamsa null; olmazsa nedeni (Türkçe anahtar). Varsayılana dönmek atamayı siler.
    /// Başka bir eylemin tuşuna atama reddedilir (önce o eylemi başka tuşa ver).
    /// </summary>
    public static string Assign(IDictionary<string, string> user, string id, string key, out string otherLabel)
    {
        otherLabel = null;
        KeyAction a = Find(id);
        if (a == null) return "Bilinmeyen eylem.";
        string why = Reject(key);
        if (why != null) return why;
        KeyAction other = UsedBy(user, key, id);
        if (other != null) { otherLabel = other.Label; return "Bu tuşu zaten başka bir eylem kullanıyor: {0}"; }
        if (key == a.Default) user.Remove(id); else user[id] = key;
        return null;
    }

    public static void Reset(IDictionary<string, string> user, string id) => user.Remove(id);

    /// <summary>Atamalardaki geçersiz ya da çakışan kayıtları ayıkla (elle düzenlenmiş dosya).</summary>
    public static Dictionary<string, string> Clean(IDictionary<string, string> raw)
    {
        var res = new Dictionary<string, string>();
        if (raw == null) return res;
        foreach (KeyAction a in Actions)
        {
            if (!raw.TryGetValue(a.Id, out string v) || string.IsNullOrEmpty(v) || v == a.Default) continue;
            if (Reject(v) != null) continue;
            res[a.Id] = v;
        }
        // aynı tuş iki eyleme atanmışsa ilki kalır; bir eylemin varsayılan tuşunu (değişmemişse) alamaz
        var seen = new HashSet<string>();
        foreach (KeyAction a in Actions)
        {
            string e = res.TryGetValue(a.Id, out string v) ? v : a.Default;
            if (!seen.Add(e)) res.Remove(a.Id);
        }
        return res;
    }

    static ConsoleKeyInfo Make(string key)
    {
        if (key[0] == 'F') return new ConsoleKeyInfo('\0', ConsoleKey.F1 + int.Parse(key.Substring(1)) - 1, false, false, false);
        bool ctrl = key.StartsWith("Ctrl+", StringComparison.Ordinal);
        ConsoleKey ck = ConsoleKey.A + (key[key.Length - 1] - 'A');
        return new ConsoleKeyInfo('\0', ck, false, !ctrl, ctrl);
    }

    /// <summary>
    /// Basılan tuşu çevir. Dönüş: aynı tuş (atama yok / ilgisiz), varsayılan tuşa çevrilmiş tuş, ya da null (yutulur).
    /// screen: "server" ya da "home".
    /// </summary>
    public static ConsoleKeyInfo? Translate(IDictionary<string, string> user, ConsoleKeyInfo k, string screen)
    {
        if (user == null || user.Count == 0) return k;
        string pressed = Format(k);
        if (pressed == null) return k;
        foreach (KeyAction a in Actions)
        {
            if (!InScope(a, screen)) continue;
            if (user.TryGetValue(a.Id, out string v) && v == pressed) return Make(a.Default);
        }
        foreach (KeyAction a in Actions)
        {
            if (!InScope(a, screen)) continue;
            // varsayılan tuşu başka yere taşınmış eylem: bu tuş artık boşta
            if (a.Default == pressed && user.TryGetValue(a.Id, out string v) && v != pressed) return null;
        }
        return k;
    }

    static bool InScope(KeyAction a, string screen) => a.Scope == "both" || a.Scope == screen;

    /// <summary>Varsayılan tuş yazılışını (F5 gibi) şu anki tuşa çevir; değişmediyse aynısı.</summary>
    public static string Label(IDictionary<string, string> user, string defaultKey)
    {
        if (user == null || user.Count == 0) return defaultKey;
        KeyAction a = Array.Find(Actions, x => x.Default == defaultKey);
        return a == null ? defaultKey : Effective(user, a);
    }
}
