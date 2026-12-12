// =====================================================================
//  SyHost - MCP araçları (yalnızca Modern)
//  Her araç, kullanıcının uygulamada yapabildiği bir şeye karşılık gelir ve üç katmandan birindedir:
//    Okuma (gözlem) · Yazma (ayar/komut/başlat-durdur) · Tehlikeli (zorla kapat, listeden sil, program çalıştır, güncelle)
//  Varsayılan: Okuma ve Yazma açık, Tehlikeli kapalı; MCP'nin kendisi de kapalı gelir (M ekranından açılır).
//  Uygulama durumuna yalnızca ana iş parçacığı dokunur: araç çağrıları PollMcp ile sıraya alınıp orada çalışır.
//  Protokol: Core/Mcp.cs. Ekran: App.McpScreen.cs.
// =====================================================================
using System.Collections.Concurrent;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace SyHost;

sealed class McpFail : Exception { public McpFail(string m) : base(m) { } }

sealed class McpArgs
{
    readonly JsonElement e;
    public McpArgs(string json) { using var d = JsonDocument.Parse(json); e = d.RootElement.Clone(); }
    public string Str(string n) => e.TryGetProperty(n, out JsonElement v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
    public int? Int(string n) => e.TryGetProperty(n, out JsonElement v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out int i) ? i : null;
    public bool? Bool(string n) => e.TryGetProperty(n, out JsonElement v) ? v.ValueKind == JsonValueKind.True ? true : v.ValueKind == JsonValueKind.False ? false : null : null;
    public string Need(string n) { string s = Str(n); if (string.IsNullOrWhiteSpace(s)) throw new McpFail("'" + n + "' gerekli"); return s; }
}

sealed class McpAct { public DateTime At; public string Tool, Brief, Result; public int Ms; }

sealed partial class App
{
    // ---- ayarlar (Data\mcp.json) ----
    public bool McpEnabled;
    public int McpPort = 13380;
    public string McpToken;
    public Dictionary<string, bool> McpModes = new();   // araç adı -> açık mı (yoksa katmanın varsayılanı)
    McpServer McpSrv;
    string McpErr;                                       // açılamadıysa nedeni (MCP ekranında görünür)
    bool McpInited;
    readonly List<McpAct> McpLog = new();
    readonly ConcurrentQueue<McpWork> McpQueue = new();
    List<(McpTool Tool, Func<McpArgs, string> Fn)> McpReg;

    // install_server: sihirbazı arka planda sürer (kaynak hazırlanır, isim adımına gelince ad ve dünya verilir, kurulum başlar)
    (string Name, string World)? McpInst;
    string McpInstErr;

    void PollMcpInstall()
    {
        if (McpInst == null || Wiz == null) return;
        var (name, world) = McpInst.Value;
        if (Wiz.Step == "isim" && Wiz.Info != null)
        {
            var opts = WizardWorldOptions();
            int idx = world == "pack" ? opts.FindIndex(o => !string.IsNullOrEmpty(o.Value) && o.Value != OwnWorld) : opts.FindIndex(o => o.Value == "");
            McpInst = null;
            if (idx < 0) { McpInstErr = "pakette kayıtlı dünya yok (world: new kullan)"; return; }
            Wiz.Name = name; Wiz.WorldSel = idx; BeginInstall(); Screen = "wizard"; ResetFrame();
        }
        else if (Wiz.Step is "kaynak" or "hata" && Wiz.Job == null) { McpInstErr = string.IsNullOrEmpty(Wiz.Note) ? "kaynak okunamadı" : Wiz.Note; McpInst = null; }
    }

    string McpInstallState()
    {
        if (McpInst != null) return "preparing";
        if (Wiz == null) return McpInstErr != null ? "error" : "idle";
        return Wiz.Step switch { "hazirla" or "arayor" or "indir" => "preparing", "kurulum" => "installing", "bitti" => "done", "hata" => "error", _ => McpInstErr != null ? "error" : "idle" };
    }

    sealed class McpWork { public string Tool, Args; public TaskCompletionSource<(bool, string)> Done = new(TaskCreationOptions.RunContinuationsAsynchronously); }

    string McpFile => Path.Combine(Data, "mcp.json");

    void McpLoad()
    {
        try
        {
            if (!File.Exists(McpFile)) return;
            using JsonDocument d = JsonDocument.Parse(File.ReadAllText(McpFile));
            JsonElement r = d.RootElement;
            McpEnabled = r.TryGetProperty("enabled", out JsonElement en) && en.ValueKind == JsonValueKind.True;
            if (r.TryGetProperty("port", out JsonElement po) && po.TryGetInt32(out int p) && p is >= 1024 and <= 65535) McpPort = p;
            if (r.TryGetProperty("token", out JsonElement t) && t.ValueKind == JsonValueKind.String && t.GetString().Length >= 20) McpToken = t.GetString();
            if (r.TryGetProperty("modes", out JsonElement m) && m.ValueKind == JsonValueKind.Object)
                foreach (JsonProperty pr in m.EnumerateObject()) if (pr.Value.ValueKind is JsonValueKind.True or JsonValueKind.False) McpModes[pr.Name] = pr.Value.GetBoolean();
        }
        catch { }
    }

    void McpSave()
    {
        try
        {
            string json = Js(w =>
            {
                w.WriteStartObject();
                w.WriteBoolean("enabled", McpEnabled); w.WriteNumber("port", McpPort); w.WriteString("token", McpToken ?? "");
                w.WriteStartObject("modes"); foreach (var kv in McpModes) w.WriteBoolean(kv.Key, kv.Value); w.WriteEndObject();
                w.WriteEndObject();
            }, true);
            Directory.CreateDirectory(Data);
            File.WriteAllText(McpFile + ".tmp", json); File.Move(McpFile + ".tmp", McpFile, true);
        }
        catch { }
    }

    bool McpTestOn;   // yalnızca kare testi: ekranda "açık" göster
    public bool McpOn => McpSrv != null || McpTestOn;

    void McpStart()
    {
        McpStop();
        McpErr = null;
        try
        {
            McpToken ??= McpServer.NewToken();
            McpReg ??= BuildMcpTools();
            McpSrv = new McpServer(new McpHost(this), McpToken, VersionText);
            McpSrv.Start(McpPort);
            McpEnabled = true; McpSave();
        }
        catch (Exception ex) { McpSrv = null; McpErr = ex.Message; }
        Dirty = true;
    }

    void McpStop() { McpSrv?.Stop(); McpSrv = null; }

    /// <summary>Uygulama açılışında bir kez (ayarı oku, açıksa başlat) ve her turda sıraya gelen çağrıları çalıştır.</summary>
    void PollMcp()
    {
        if (TestMode) return;
        if (!McpInited) { McpInited = true; McpLoad(); if (McpEnabled) McpStart(); }
        PollMcpInstall();
        for (int i = 0; i < 20 && McpQueue.TryDequeue(out McpWork w); i++)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            (bool Err, string Text) res;
            string tool = w.Tool;
            try
            {
                var fn = McpReg.Find(x => x.Tool.Name == tool);
                res = (false, fn.Fn(new McpArgs(w.Args)));
                if (fn.Tool.Tier != McpTier.Read) AddLog("panel", Lang.L("MCP: {0}", tool));
            }
            catch (McpFail f) { res = (true, f.Message); }
            catch (Exception ex) { res = (true, "beklenmeyen hata: " + ex.Message); }
            McpRecord(tool, w.Args, res.Err ? "hata" : "ok", (int)sw.ElapsedMilliseconds);
            w.Done.TrySetResult(res);
            Dirty = true;
        }
    }

    void McpRecord(string tool, string args, string result, int ms)
    {
        string brief = args.Length > 90 ? args.Substring(0, 90) + "…" : args;
        lock (McpLog) { McpLog.Add(new McpAct { At = DateTime.Now, Tool = tool, Brief = brief == "{}" ? "" : brief, Result = result, Ms = ms }); if (McpLog.Count > 200) McpLog.RemoveAt(0); }
    }

    McpAct[] McpRecent(int n) { lock (McpLog) return McpLog.Skip(Math.Max(0, McpLog.Count - n)).ToArray(); }

    /// <summary>Araç açık mı? Kayıtlı seçim yoksa katmanın varsayılanı (Okuma ve Yazma açık, Tehlikeli kapalı).</summary>
    public bool McpToolOn(McpTool t) => McpModes.TryGetValue(t.Name, out bool on) ? on : t.Tier != McpTier.Danger;

    sealed class McpHost : IMcpHost
    {
        readonly App a;
        public McpHost(App a) { this.a = a; }
        public IReadOnlyList<McpTool> Tools => a.McpReg.Select(x => x.Tool).ToList();
        public (bool IsError, string Text) Call(string tool, string argsJson)
        {
            McpTool t = a.McpReg.Find(x => x.Tool.Name == tool).Tool;
            if (!a.McpToolOn(t))
            {
                a.McpRecord(tool, argsJson, "kapalı", 0);
                return (true, "Bu araç kapalı (katman: " + t.Tier + "). Kullanıcı SyHost'ta M tuşuyla MCP ekranından açabilir.");
            }
            var w = new McpWork { Tool = tool, Args = argsJson };
            a.McpQueue.Enqueue(w);
            if (!w.Done.Task.Wait(30000)) { a.McpRecord(tool, argsJson, "zaman aşımı", 30000); return (true, "SyHost 30 saniyede yanıt vermedi (meşgul olabilir)."); }
            return w.Done.Task.Result;
        }
    }

    // ---- yardımcılar ----
    static string Js(Action<Utf8JsonWriter> f, bool indent = false)
    {
        using var ms = new MemoryStream();
        using (var w = new Utf8JsonWriter(ms, new JsonWriterOptions { Indented = indent, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping })) f(w);
        return Encoding.UTF8.GetString(ms.ToArray());
    }

    ServerEntry McpServerArg(McpArgs a, bool allowCur = true)
    {
        string q = a.Str("server");
        if (string.IsNullOrWhiteSpace(q))
        {
            if (allowCur && Cur != null) return Cur;
            throw new McpFail("'server' gerekli (list_servers ile kimlik ya da ad bak)");
        }
        ServerEntry e = Servers.Find(s => string.Equals(s.id, q, StringComparison.OrdinalIgnoreCase)) ?? Servers.Find(s => string.Equals(s.ad, q, StringComparison.OrdinalIgnoreCase));
        return e ?? throw new McpFail("sunucu bulunamadı: " + q);
    }

    bool McpRunning => S != null && S.Running;
    bool McpIsCur(ServerEntry s) => Cur != null && Screen == "server" && s.id == Cur.id;

    void NeedRunningCur(ServerEntry s)
    {
        if (!McpIsCur(s) || !McpRunning) throw new McpFail("'" + s.ad + "' şu an açık değil");
    }

    static (string Name, string Desc, string[] Allowed) P(string n, string d, params string[] allowed) => (n, d, allowed);

    static McpTool Def(string name, McpTier tier, string desc, params (string Name, string Type, string Desc, bool Req)[] ps)
    {
        string props = string.Join(",", ps.Select(p => McpServer.Q(p.Name) + ":{\"type\":" + McpServer.Q(p.Type) + ",\"description\":" + McpServer.Q(p.Desc) + "}"));
        string req = string.Join(",", ps.Where(p => p.Req).Select(p => McpServer.Q(p.Name)));
        return new McpTool { Name = name, Tier = tier, Desc = desc, Schema = "{\"type\":\"object\",\"properties\":{" + props + "}" + (req.Length > 0 ? ",\"required\":[" + req + "]" : "") + "}" };
    }

    static readonly (string, string, string, bool) SrvP = ("server", "string", "Sunucu kimliği ya da adı (list_servers). Boşsa şu an açık olan sunucu.", false);

    static readonly HashSet<string> McpAllowedBuiltins = new(StringComparer.OrdinalIgnoreCase) { "baslat", "start", "durdur", "stop", "yeniden", "restart", "paket", "pack", "yedek", "backup", "oyuncular", "players", "list", "adres", "address", "optimize" };

    // izin verilen server.properties anahtarları ve geçerlilik denetimi (online-mode ayrı, Tehlikeli araçta)
    static string McpPropCheck(string key, string value)
    {
        value = (value ?? "").Trim();
        switch (key)
        {
            case "motd": if (value.Length > 200 || value.Contains('\n') || value.Contains('\r')) throw new McpFail("motd en çok 200 karakter, tek satır"); return value;
            case "max-players": return IntIn(value, 1, 1000);
            case "view-distance": return IntIn(value, 2, 32);
            case "simulation-distance": return IntIn(value, 3, 32);
            case "spawn-protection": return IntIn(value, 0, 64);
            case "difficulty": return OneOf(value, "peaceful", "easy", "normal", "hard");
            case "gamemode": return OneOf(value, "survival", "creative", "adventure", "spectator");
            case "pvp": case "white-list": case "spawn-animals": case "spawn-monsters": case "spawn-npcs": case "enable-command-block":
            case "allow-flight": case "allow-nether": case "generate-structures": case "force-gamemode": return OneOf(value, "true", "false");
            default: throw new McpFail("bu anahtar değiştirilemez: " + key + " (izinli: motd, max-players, view-distance, simulation-distance, spawn-protection, difficulty, gamemode, pvp, white-list, spawn-animals, spawn-monsters, spawn-npcs, enable-command-block, allow-flight, allow-nether, generate-structures, force-gamemode)");
        }
    }
    static string IntIn(string v, int lo, int hi) => int.TryParse(v, out int i) && i >= lo && i <= hi ? i.ToString(Ps.Inv) : throw new McpFail("değer " + lo + "-" + hi + " arasında bir sayı olmalı");
    static string OneOf(string v, params string[] ok) { string l = v.ToLowerInvariant(); return Array.IndexOf(ok, l) >= 0 ? l : throw new McpFail("değer şunlardan biri olmalı: " + string.Join(", ", ok)); }

    List<(McpTool, Func<McpArgs, string>)> BuildMcpTools()
    {
        var L = new List<(McpTool, Func<McpArgs, string>)>();
        void Add(McpTool t, Func<McpArgs, string> f) => L.Add((t, f));
        var R = McpTier.Read; var W = McpTier.Write; var D = McpTier.Danger;

        // ======== OKUMA ========
        Add(Def("syhost_info", R, "SyHost'un genel durumu: sürüm, sürüm türü, dil, açık ekran, sunucu sayısı, güncelleme ve MCP durumu."), a => Js(w =>
        {
            w.WriteStartObject(); w.WriteString("version", VersionText); w.WriteString("edition", Edition); w.WriteString("language", Lang.Code); w.WriteString("screen", Screen);
            w.WriteNumber("servers", Servers.Count); w.WriteString("runningServer", McpRunning ? Cur?.ad : null);
            w.WriteStartObject("update"); w.WriteString("mode", SelfMode); w.WriteString("state", string.IsNullOrEmpty(SelfState) ? "güncel" : SelfState); w.WriteString("version", SelfVer); w.WriteEndObject();
            w.WriteStartObject("mcp"); w.WriteNumber("port", McpPort); w.WriteEndObject();
            w.WriteEndObject();
        }));
        Add(Def("list_servers", R, "SyHost'taki sunucuların listesi."), a => Js(w =>
        {
            w.WriteStartArray();
            foreach (ServerEntry s in Servers)
            {
                w.WriteStartObject(); w.WriteString("id", s.id); w.WriteString("name", s.ad); w.WriteString("minecraft", s.mc); w.WriteString("loader", s.loader); w.WriteNumber("java", s.java);
                w.WriteString("pack", s.paket); w.WriteString("folder", s.klasor); w.WriteString("lastStart", s.sonAcilis);
                w.WriteBoolean("running", McpRunning && McpIsCur(s)); w.WriteNumber("idleCloseMinutes", s.bosKapat ?? 0); w.WriteNumber("gcPercent", s.gcEsik ?? 0);
                w.WriteEndObject();
            }
            w.WriteEndArray();
        }));
        Add(Def("server_status", R, "Bir sunucunun durumu: açık mı, oyuncular, çalışma süresi, bellek, RAM paketi.", SrvP), a =>
        {
            ServerEntry s = McpServerArg(a);
            bool cur = McpIsCur(s);
            return Js(w =>
            {
                w.WriteStartObject(); w.WriteString("id", s.id); w.WriteString("name", s.ad);
                w.WriteString("status", cur ? Status : "KAPALI"); w.WriteBoolean("running", cur && McpRunning);
                w.WriteStartArray("players"); if (cur) foreach (string p in Players) w.WriteStringValue(p); w.WriteEndArray();
                w.WriteNumber("maxPlayers", cur ? SrvMax : ReadMaxPlayers(s.klasor));
                if (cur && McpRunning && StartTime != null) w.WriteNumber("uptimeSeconds", (int)(Now() - StartTime.Value).TotalSeconds);
                if (cur && McpRunning) { try { w.WriteNumber("javaMemoryMB", (int)(S.P.WorkingSet64 / 1048576)); w.WriteNumber("processId", S.P.Id); } catch { } w.WriteNumber("ramMaxGB", LoadedRamMax); }
                w.WriteString("pack", s.paket); w.WriteNumber("mods", GetModCount(s.klasor));
                w.WriteEndObject();
            });
        });
        Add(Def("get_console", R, "Açık sunucunun konsol satırları (en yeni sonda). filter: all, warn (uyarı+hata) ya da error.",
            ("lines", "integer", "Kaç satır (1-300, varsayılan 60)", false), ("filter", "string", "all | warn | error", false)), a =>
        {
            int n = Math.Clamp(a.Int("lines") ?? 60, 1, 300);
            string f = (a.Str("filter") ?? "all").ToLowerInvariant();
            IEnumerable<LogEntry> q = Log;
            if (f == "error") q = q.Where(e => e.K == "error"); else if (f == "warn") q = q.Where(e => e.K is "warn" or "error");
            else if (f != "all") throw new McpFail("filter: all, warn ya da error");
            var sb = new StringBuilder();
            foreach (LogEntry e in q.Skip(Math.Max(0, q.Count() - n)))
                sb.Append('[').Append(e.T).Append("] ").Append(e.K.ToUpperInvariant()).Append(' ').Append(e.M).Append(e.N > 1 ? "  (x" + e.N + ")" : "").Append('\n');
            return sb.Length == 0 ? "(konsol boş; sunucu açık değilse satır yoktur)" : sb.ToString();
        });
        Add(Def("get_server_profile", R, "Sunucunun server.properties ayarları ve SyHost'a özel seçenekleri (boşken kapat, boşta RAM'i geri ver, Java belleğini temizle).", SrvP), a =>
        {
            ServerEntry s = McpServerArg(a);
            var props = ServerProps.Read(Path.Combine(s.klasor ?? "", "server.properties"));
            string[] keys = { "motd", "max-players", "online-mode", "difficulty", "gamemode", "pvp", "white-list", "view-distance", "simulation-distance", "spawn-protection", "spawn-animals", "spawn-monsters", "spawn-npcs", "enable-command-block", "allow-flight", "allow-nether", "generate-structures", "level-name", "level-seed", "level-type", "hardcore", "force-gamemode" };
            return Js(w =>
            {
                w.WriteStartObject(); w.WriteString("server", s.ad);
                w.WriteStartObject("properties"); foreach (string k in keys) if (props.TryGetValue(k, out string v)) w.WriteString(k, v); w.WriteEndObject();
                w.WriteStartObject("syhost"); w.WriteNumber("idleCloseMinutes", s.bosKapat ?? 0); w.WriteBoolean("giveBackIdleRam", s.ramGeri != false); w.WriteNumber("gcPercent", s.gcEsik ?? 0); w.WriteEndObject();
                w.WriteEndObject();
            });
        });
        Add(Def("list_backups", R, "Sunucunun yedekleri (yedekler klasörü).", SrvP), a =>
        {
            ServerEntry s = McpServerArg(a);
            string dir = Path.Combine(s.klasor ?? "", "yedekler");
            return Js(w =>
            {
                w.WriteStartArray();
                if (Directory.Exists(dir))
                    foreach (FileInfo f in new DirectoryInfo(dir).GetFiles().OrderByDescending(x => x.LastWriteTime).Take(100))
                    { w.WriteStartObject(); w.WriteString("name", f.Name); w.WriteNumber("sizeMB", Math.Round(f.Length / 1048576.0, 1)); w.WriteString("date", f.LastWriteTime.ToString("yyyy-MM-dd HH:mm")); w.WriteEndObject(); }
                w.WriteEndArray();
            });
        });
        Add(Def("list_mods", R, "Sunucunun mods klasöründeki dosyalar.", SrvP), a =>
        {
            ServerEntry s = McpServerArg(a);
            string dir = Path.Combine(s.klasor ?? "", "mods");
            string[] names = Directory.Exists(dir) ? Directory.GetFiles(dir, "*.jar").Select(Path.GetFileName).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToArray() : Array.Empty<string>();
            return Js(w => { w.WriteStartObject(); w.WriteNumber("count", names.Length); w.WriteStartArray("files"); foreach (string n in names) w.WriteStringValue(n); w.WriteEndArray(); w.WriteEndObject(); });
        });
        Add(Def("get_settings", R, "SyHost ayarları (Ayarlar ekranındakiler)."), a => Js(w =>
        {
            w.WriteStartObject(); w.WriteString("language", Cfg.dil); w.WriteString("serversFolder", Cfg.sunucuKokKlasoru); w.WriteNumber("maxPlayersNewServers", Cfg.maksOyuncu);
            w.WriteNumber("backupEveryHours", Cfg.otomatikYedekSaat); w.WriteNumber("keepBackups", Cfg.saklanacakYedek); w.WriteBoolean("restartOnCrash", Cfg.cokerseYenidenBaslat);
            w.WriteString("updateMode", SelfMode); w.WriteNumber("fontSize", Cfg.yaziTipiBoyutu); w.WriteString("friendAddress", Cfg.arkadasAdresi);
            w.WriteEndObject();
        }));
        Add(Def("system_info", R, "Bilgisayar: toplam ve boş RAM, işlemci iş parçacığı sayısı, bulunan Java sürümleri."), a => Js(w =>
        {
            w.WriteStartObject(); w.WriteNumber("totalRamGB", Math.Round(TotalRam / 1073741824.0, 1)); w.WriteNumber("freeRamGB", Math.Round(SysFree / 1073741824.0, 1)); w.WriteNumber("threads", Environment.ProcessorCount);
            w.WriteStartObject("java"); foreach (int m in new[] { 8, 17, 21, 25 }) { string j = null; try { j = FindJava(m); } catch { } w.WriteBoolean(m.ToString(), j != null); } w.WriteEndObject();
            w.WriteEndObject();
        }));
        Add(Def("list_commands", R, "SyHost komut adları (sunucu konsolunda yazılabilenler; ayrıca her Minecraft komutu da yazılabilir)."), a =>
            string.Join("\n", BuiltinsTr.Select((t, i) => t + " / " + BuiltinsEn[Math.Min(i, BuiltinsEn.Length - 1)])));
        Add(Def("list_plugins", R, "Eklentiler: resmî ve topluluk, kurulu olup olmadığı."), a => Js(w =>
        {
            w.WriteStartArray();
            foreach (PluginDef d in Plugins.All(Data))
            { w.WriteStartObject(); w.WriteString("id", d.Id); w.WriteString("name", d.Name); w.WriteString("publisher", d.Publisher); w.WriteBoolean("official", d.Official); w.WriteString("version", d.Version); w.WriteBoolean("installed", d.Installed); w.WriteBoolean("needsAdmin", d.Admin); w.WriteEndObject(); }
            w.WriteEndArray();
        }));
        Add(Def("update_status", R, "SyHost güncellemesi: kip, durum, bulunan sürüm."), a => Js(w =>
        { w.WriteStartObject(); w.WriteString("current", VersionText); w.WriteString("mode", SelfMode); w.WriteString("state", string.IsNullOrEmpty(SelfState) ? "güncel" : SelfState); w.WriteString("available", SelfVer); w.WriteString("error", SelfErr); w.WriteEndObject(); }));
        Add(Def("mcp_activity", R, "Bu MCP sunucusuna gelen son çağrılar.", ("count", "integer", "Kaç kayıt (1-100, varsayılan 20)", false)), a => Js(w =>
        {
            w.WriteStartArray();
            foreach (McpAct x in McpRecent(Math.Clamp(a.Int("count") ?? 20, 1, 100)))
            { w.WriteStartObject(); w.WriteString("time", x.At.ToString("HH:mm:ss")); w.WriteString("tool", x.Tool); w.WriteString("result", x.Result); w.WriteNumber("ms", x.Ms); w.WriteEndObject(); }
            w.WriteEndArray();
        }));

        // ======== YAZMA ========
        Add(Def("start_server", W, "Sunucuyu açar (SyHost sunucu ekranına geçer). Aynı anda tek sunucu açılabilir.", SrvP), a =>
        {
            ServerEntry s = McpServerArg(a, false);
            if (McpRunning) throw new McpFail(McpIsCur(s) ? "'" + s.ad + "' zaten açık" : "başka bir sunucu açık: " + Cur?.ad + " (önce stop_server)");
            EnterServer(s);
            return "'" + s.ad + "' başlatılıyor. Durumu server_status, konsolu get_console ile izle.";
        });
        Add(Def("stop_server", W, "Açık sunucuyu düzgünce durdurur (dünya kaydedilir).", SrvP), a => { ServerEntry s = McpServerArg(a); NeedRunningCur(s); RunCommand(Cmd("durdur")); return "'" + s.ad + "' durduruluyor, dünya kaydediliyor."; });
        Add(Def("restart_server", W, "Açık sunucuyu yeniden başlatır.", SrvP), a => { ServerEntry s = McpServerArg(a); NeedRunningCur(s); RunCommand(Cmd("yeniden")); return "'" + s.ad + "' yeniden başlatılıyor."; });
        Add(Def("send_command", W, "Açık sunucunun konsoluna komut gönderir: her Minecraft komutu (op, kick, whitelist, say...) ve SyHost'un baslat/durdur/yeniden/paket/yedek/oyuncular/adres/optimize komutları. Ekranı değiştiren SyHost komutları engellenir.",
            ("command", "string", "Komut, başında / olmadan", true), SrvP), a =>
        {
            ServerEntry s = McpServerArg(a); NeedRunningCur(s);
            string line = a.Need("command").Trim().TrimStart('/');
            if (line.Length == 0 || line.Length > 400 || line.Contains('\n') || line.Contains('\r')) throw new McpFail("komut boş, çok uzun ya da çok satırlı");
            string first = line.Split(' ', 2)[0];
            bool builtin = Array.Exists(BuiltinsTr, x => string.Equals(x, first, StringComparison.OrdinalIgnoreCase)) || Array.Exists(BuiltinsEn, x => string.Equals(x, first, StringComparison.OrdinalIgnoreCase));
            if (builtin && !McpAllowedBuiltins.Contains(first)) throw new McpFail("'" + first + "' SyHost'un ekranını değiştirir; MCP'den kullanılamaz. İzinli SyHost komutları: " + string.Join(", ", McpAllowedBuiltins.OrderBy(x => x)));
            int before = Log.Count;
            RunCommand(line);
            return "gönderildi: " + line + "  (yanıt için get_console)";
        });
        Add(Def("backup_now", W, "Dünyanın yedeğini şimdi alır (sunucu ekranındaki 'yedek').", SrvP), a => { ServerEntry s = McpServerArg(a); if (!McpIsCur(s)) throw new McpFail("önce sunucu açılmalı"); StartBackup(); return "yedek başlatıldı; ilerleme için get_console."; });
        Add(Def("gc_now", W, "Açık sunucunun Java'sına şimdi çöp topla komutu gönderir (jcmd gerekir, JDK).", SrvP), a =>
        {
            ServerEntry s = McpServerArg(a); NeedRunningCur(s);
            string java = FindJava(s.java); string jcmd = JavaGc.FindJcmd(java);
            if (jcmd == null) throw new McpFail("bu Java'da jcmd yok (JRE); bir JDK gerekir");
            long xmx = (long)LoadedRamMax * 1073741824L; int pid = S.P.Id;
            int before = JavaGc.UsedPercent(jcmd, pid, xmx);
            if (JavaGc.Run(jcmd, pid, "GC.run", 60000) == null) throw new McpFail("jcmd yanıt vermedi");
            return "Java belleği %" + before + " → %" + JavaGc.UsedPercent(jcmd, pid, xmx);
        });
        Add(Def("set_server_property", W, "server.properties ayarı değiştirir (izinli anahtarlar: motd, max-players, view-distance, simulation-distance, spawn-protection, difficulty, gamemode, pvp, white-list, spawn-animals, spawn-monsters, spawn-npcs, enable-command-block, allow-flight, allow-nether, generate-structures, force-gamemode). Sunucu yeniden başlayınca geçerli olur.",
            ("key", "string", "Anahtar", true), ("value", "string", "Değer", true), SrvP), a =>
        {
            ServerEntry s = McpServerArg(a);
            string key = a.Need("key"), val = McpPropCheck(key, a.Need("value"));
            ServerProps.Write(Path.Combine(s.klasor ?? "", "server.properties"), new Dictionary<string, string> { [key] = val });
            return key + "=" + val + " yazıldı" + (McpIsCur(s) && McpRunning ? " (sunucu yeniden başlayınca geçerli olur)" : "");
        });
        Add(Def("set_server_option", W, "SyHost'a özel sunucu seçenekleri: idleCloseMinutes (0=kapalı), giveBackIdleRam (true/false), gcPercent (0=kapalı, 70-95).",
            ("option", "string", "idleCloseMinutes | giveBackIdleRam | gcPercent", true), ("value", "string", "Değer", true), SrvP), a =>
        {
            ServerEntry s = McpServerArg(a);
            string o = a.Need("option"), v = a.Need("value").Trim().ToLowerInvariant();
            switch (o)
            {
                case "idleCloseMinutes": { int m = int.TryParse(v, out int x) && x >= 0 && x <= 720 ? x : throw new McpFail("0-720 arası dakika"); s.bosKapat = m > 0 ? m : null; break; }
                case "giveBackIdleRam": s.ramGeri = v == "true" ? null : v == "false" ? false : throw new McpFail("true ya da false"); break;
                case "gcPercent": { int g = int.TryParse(v, out int x) && (x == 0 || (x >= 50 && x <= 99)) ? x : throw new McpFail("0 ya da 50-99"); s.gcEsik = g > 0 ? g : null; break; }
                default: throw new McpFail("bilinmeyen seçenek: " + o);
            }
            SaveServers();
            return o + " = " + v;
        });
        Add(Def("set_setting", W, "SyHost ayarı: updateMode (otomatik|sor|kapali), backupEveryHours (0-24), keepBackups (1-100), restartOnCrash (true/false), maxPlayersNewServers (1-200).",
            ("key", "string", "Ayar adı", true), ("value", "string", "Değer", true)), a =>
        {
            string k = a.Need("key"), v = a.Need("value").Trim().ToLowerInvariant();
            switch (k)
            {
                case "updateMode": Cfg.guncelleme = v is "otomatik" or "sor" or "kapali" ? v : throw new McpFail("otomatik, sor ya da kapali"); break;
                case "backupEveryHours": Cfg.otomatikYedekSaat = int.TryParse(v, out int h) && h is >= 0 and <= 24 ? h : throw new McpFail("0-24"); break;
                case "keepBackups": Cfg.saklanacakYedek = int.TryParse(v, out int n) && n is >= 1 and <= 100 ? n : throw new McpFail("1-100"); break;
                case "restartOnCrash": Cfg.cokerseYenidenBaslat = v == "true" ? true : v == "false" ? false : throw new McpFail("true ya da false"); break;
                case "maxPlayersNewServers": MaxPlayers = Cfg.maksOyuncu = int.TryParse(v, out int m) && m is >= 1 and <= 200 ? m : throw new McpFail("1-200"); break;
                default: throw new McpFail("bilinmeyen ayar: " + k);
            }
            SaveConfig();
            return k + " = " + v;
        });
        Add(Def("check_update", W, "GitHub'da SyHost'un yeni sürümüne bakar (kip kapalı olsa da)."), a => { StartSelfCheck(true); return "bakılıyor; sonucu update_status ile oku."; });
        Add(Def("optimize", W, "Mod paketi optimizasyonu: list (öner), kur (FerriteCore, ModernFix, Lithium ekle ve sunucuda gerekmeyen oyuncu modlarını devre dışı bırak), geri (geri al). kur/geri için sunucu kapalı olmalı.",
            ("mode", "string", "list | kur | geri", true), SrvP), a =>
        {
            ServerEntry s = McpServerArg(a);
            string m = a.Need("mode").ToLowerInvariant();
            if (m is not ("list" or "kur" or "geri")) throw new McpFail("mode: list, kur ya da geri");
            if (m != "list" && McpRunning) throw new McpFail("önce sunucuyu durdur");
            if (Cur?.id != s.id || Screen != "server") { if (McpRunning) throw new McpFail("başka sunucu açık"); Cur = s; }
            CmdOptimize(m == "list" ? "" : m);
            return "başlatıldı; sonuç konsola yazılır (get_console).";
        });
        Add(Def("plugin_install", W, "Resmî bir eklentiyi kurar (list_plugins). İndirir, SHA-256'sını doğrular; çalıştırmaz.", ("id", "string", "Eklenti kimliği (ör. frs)", true)), a =>
        {
            PluginDef d = Plugins.Official.FirstOrDefault(x => x.Id == a.Need("id")) ?? throw new McpFail("resmî eklenti bulunamadı (topluluk eklentisi için plugin_install_community)");
            Plugins.Install(Data, d, VersionText);
            return d.Name + " " + d.Version + " kuruldu.";
        });

        Add(Def("install_server", W, "Yeni sunucu kurar (sihirbazla aynı akış, SyHost'ta görünür). source: .mrpack yolu, CurseForge/Prism .zip, hazır sunucu klasörü ya da 'modrinth:<slug>'. Kurulum arka planda sürer: install_status ile izle.",
            ("source", "string", "Yol ya da modrinth:<slug>", true), ("name", "string", "Sunucunun adı", true), ("world", "string", "new (varsayılan) ya da pack (paketteki kayıtlı dünya)", false)), a =>
        {
            if (McpRunning) throw new McpFail("bir sunucu açıkken kurulum başlatılamaz (önce stop_server)");
            if (McpInstallState() is "preparing" or "installing") throw new McpFail("başka bir kurulum sürüyor (install_status)");
            string name = a.Need("name").Trim();
            if (name.Length > 40 || name.Any(ch => char.IsControl(ch))) throw new McpFail("ad en çok 40 karakter, kontrol karakteri olmadan");
            string world = (a.Str("world") ?? "new").ToLowerInvariant();
            if (world is not ("new" or "pack")) throw new McpFail("world: new ya da pack");
            string src = a.Need("source").Trim();
            McpInstErr = null;
            Wiz = new WizardState { Step = "kaynak", Mode = "kur", Name = "", WorldSel = 0 };
            Screen = "wizard"; ResetFrame();
            if (src.StartsWith("modrinth:", StringComparison.OrdinalIgnoreCase))
            {
                string slug = src.Substring(9).Trim().ToLowerInvariant();
                if (!System.Text.RegularExpressions.Regex.IsMatch(slug, "^[a-z0-9][a-z0-9_-]{1,63}$")) throw new McpFail("Modrinth adı geçersiz (yalnızca küçük harf, rakam, - ve _)");
                StartPackDownload(new ModrinthHit { Slug = slug, Title = slug });
            }
            else
            {
                string path = Path.GetFullPath(src);
                if (!File.Exists(path) && !Directory.Exists(path)) throw new McpFail("kaynak bulunamadı: " + path);
                if (path.EndsWith(".mrpack", StringComparison.OrdinalIgnoreCase)) OpenPack(path, null); else StartPrepare(path);
            }
            McpInst = (name, world);
            return "kurulum başlatıldı ('" + name + "'). İlerleme için install_status.";
        });
        Add(Def("install_status", R, "install_server'ın durumu: idle, preparing, installing, done ya da error; adımlar ve sonuç."), a =>
        {
            string st = McpInstallState();
            return Js(w =>
            {
                w.WriteStartObject(); w.WriteString("state", st);
                if (st == "error") w.WriteString("error", McpInstErr ?? Wiz?.Sync?.Error ?? Wiz?.Note);
                if (st == "installing" && Wiz?.Sync != null)
                {
                    w.WriteStartArray("steps");
                    foreach (var sp in Wiz.Sync.Steps) { w.WriteStartObject(); w.WriteString("step", sp.N); w.WriteString("status", sp.S switch { 0 => "waiting", 1 => "running", 2 => "done", _ => "failed" }); w.WriteEndObject(); }
                    w.WriteEndArray();
                }
                if (st == "done" && Servers.Count > 0) { w.WriteString("serverId", Servers[Servers.Count - 1].id); w.WriteString("serverName", Servers[Servers.Count - 1].ad); }
                w.WriteEndObject();
            });
        });

        // ======== TEHLİKELİ ========
        Add(Def("force_stop_server", D, "Sunucuyu zorla kapatır (dünya kaydedilmeyebilir).", SrvP), a => { ServerEntry s = McpServerArg(a); NeedRunningCur(s); RunCommand(Cmd("zorla")); return "'" + s.ad + "' zorla kapatıldı."; });
        Add(Def("remove_server_from_list", D, "Sunucuyu SyHost listesinden çıkarır (dosyalar silinmez).", ("server", "string", "Sunucu kimliği ya da adı", true)), a =>
        {
            ServerEntry s = McpServerArg(a, false);
            if (McpRunning && McpIsCur(s)) throw new McpFail("önce sunucuyu durdur");
            Servers.Remove(s); SaveServers(); ModCountCache.Clear();
            return "'" + s.ad + "' listeden çıkarıldı (dosyaları duruyor: " + s.klasor + ")";
        });
        Add(Def("set_online_mode", D, "Sunucunun online-mode ayarı (false: orijinal Minecraft'ı olmayanlar da girebilir, hesap güvenliği düşer).", ("value", "string", "true | false", true), SrvP), a =>
        {
            ServerEntry s = McpServerArg(a);
            string v = OneOf(a.Need("value").Trim(), "true", "false");
            ServerProps.Write(Path.Combine(s.klasor ?? "", "server.properties"), new Dictionary<string, string> { ["online-mode"] = v });
            return "online-mode=" + v + " yazıldı (yeniden başlatınca geçerli).";
        });
        Add(Def("plugin_install_community", D, "GitHub deposundan topluluk eklentisi kurar (SyHost ekibi incelemedi). İndirir ve SHA-256'yı doğrular; çalıştırmaz.", ("repo", "string", "sahip/depo", true)), a =>
        {
            PluginDef d = Plugins.FromRepo(a.Need("repo"));
            Plugins.Install(Data, d, VersionText);
            return d.Name + " " + d.Version + " (topluluk) kuruldu: dosya " + d.File + ", SHA-256 " + d.Sha256.Substring(0, 16) + "…";
        });
        Add(Def("plugin_open", D, "Kurulu bir eklentiyi çalıştırır (yönetici izni isteyebilir).", ("id", "string", "Eklenti kimliği", true)), a =>
        {
            PluginDef d = Plugins.LoadInstalled(Data).Find(x => x.Id == a.Need("id")) ?? throw new McpFail("bu eklenti kurulu değil");
            string err = Plugins.Launch(Data, d);
            return err == "" ? d.Name + " açıldı." : throw new McpFail("açılamadı: " + err);
        });
        Add(Def("plugin_remove", D, "Kurulu bir eklentiyi siler.", ("id", "string", "Eklenti kimliği", true)), a => { string id = a.Need("id"); Plugins.Remove(Data, id); return id + " kaldırıldı."; });
        Add(Def("apply_update", D, "İndirilmiş SyHost güncellemesini kurar: SyHost kapanıp yeni sürümle açılır, MCP bağlantısı kesilir. Sunucu açıkken çalışmaz."), a =>
        {
            if (SelfState != "hazir") throw new McpFail("hazır bir güncelleme yok (update_status)");
            if (ServerBusy()) throw new McpFail("sunucu açıkken ya da kurulum sürerken güncellenmez");
            SelfApply();
            return "güncelleme kuruluyor; SyHost yeniden açılacak.";
        });
        return L;
    }
}
