// =====================================================================
//  SyHost - MCP sunucusu (Model Context Protocol, "Streamable HTTP"; yalnızca Modern sürüm)
//  Bir yapay zekâ aracının (ör. Claude) SyHost'u kullanıcı gibi görmesini ve yönetmesini sağlar.
//  Güvenlik: yalnızca 127.0.0.1'i dinler; token (Authorization: Bearer) zorunlu; Host ve Origin başlıkları denetlenir
//  (DNS rebinding); varsayılan KAPALI; her araç ayrı ayrı açılıp kapatılır; her çağrı etkinlik kaydına yazılır.
//  Bu dosya yalnızca protokolü bilir. Araçların ne yaptığı App.Mcp.cs'te, uygulama durumuna dokunan her şey
//  ana iş parçacığında çalışır (bu dosyadaki iş parçacığı uygulama durumuna asla dokunmaz).
// =====================================================================
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace SyHost;

enum McpTier { Read = 0, Write = 1, Danger = 2 }

sealed class McpTool
{
    public string Name, Desc, Schema;
    public McpTier Tier;
}

/// <summary>Protokol ile uygulama arasındaki köprü: araç listesi ve çağrı (çağrı ana iş parçacığında çalışır).</summary>
interface IMcpHost
{
    IReadOnlyList<McpTool> Tools { get; }
    /// <summary>Aracı çalıştırır; (hata mı, metin). argsJson her zaman bir JSON nesnesi.</summary>
    (bool IsError, string Text) Call(string tool, string argsJson);
}

sealed class McpServer
{
    public const string Name = "syhost";
    static readonly string[] Versions = { "2025-06-18", "2025-03-26", "2024-11-05" };
    const int MaxHeader = 16 * 1024, MaxBody = 1024 * 1024;

    readonly IMcpHost host;
    readonly string token, version;
    TcpListener listener;
    volatile bool stopping;
    public int Port { get; private set; }

    public McpServer(IMcpHost host, string token, string version) { this.host = host; this.token = token; this.version = version; }

    /// <summary>Yeni bir rastgele token (URL'de ve başlıkta güvenli).</summary>
    public static string NewToken() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).Replace('+', '-').Replace('/', '_').TrimEnd('=');

    /// <summary>Port 0 verilirse boş bir port seçilir. Bağlanamazsa istisna.</summary>
    public void Start(int port)
    {
        listener = new TcpListener(IPAddress.Loopback, port);   // yalnızca bu bilgisayar
        listener.Start();
        Port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var t = new Thread(AcceptLoop) { IsBackground = true, Name = "syhost-mcp" };
        t.Start();
    }

    public void Stop() { stopping = true; try { listener?.Stop(); } catch { } }

    void AcceptLoop()
    {
        while (!stopping)
        {
            TcpClient cl;
            try { cl = listener.AcceptTcpClient(); } catch { break; }
            ThreadPool.QueueUserWorkItem(_ => { try { Serve(cl); } catch { } finally { try { cl.Close(); } catch { } } });
        }
    }

    // ---- HTTP ----
    void Serve(TcpClient cl)
    {
        cl.ReceiveTimeout = 10000; cl.SendTimeout = 10000;
        using NetworkStream ns = cl.GetStream();
        if (!ReadRequest(ns, out string method, out string path, out Dictionary<string, string> h, out byte[] body, out int err))
        { if (err != 0) Respond(ns, err, null); return; }
        // DNS rebinding: yalnızca bu bilgisayarın adlarıyla gelen istekler
        if (!HostOk(h.GetValueOrDefault("host"))) { Respond(ns, 403, Err(null, -32600, "Host başlığı geçersiz")); return; }
        if (h.TryGetValue("origin", out string origin) && !OriginOk(origin)) { Respond(ns, 403, Err(null, -32600, "Origin geçersiz")); return; }
        if (!TokenOk(h.GetValueOrDefault("authorization"))) { Respond(ns, 401, Err(null, -32001, "Token geçersiz"), "WWW-Authenticate: Bearer"); return; }
        if (path != "/mcp") { Respond(ns, 404, null); return; }
        if (method != "POST") { Respond(ns, 405, null, "Allow: POST"); return; }   // SSE akışı yok
        string reply;
        try { reply = Handle(Encoding.UTF8.GetString(body)); }
        catch (JsonException) { Respond(ns, 400, Err(null, -32700, "JSON okunamadı")); return; }
        if (reply == null) Respond(ns, 202, null); else Respond(ns, 200, reply);
    }

    bool HostOk(string host)
    {
        if (string.IsNullOrEmpty(host)) return false;
        return host == "127.0.0.1:" + Port || host == "localhost:" + Port;
    }

    static bool OriginOk(string origin)
    {
        if (!Uri.TryCreate(origin, UriKind.Absolute, out Uri u)) return false;
        return (u.Scheme == "http" || u.Scheme == "https") && (u.Host == "127.0.0.1" || u.Host == "localhost");
    }

    bool TokenOk(string auth)
    {
        if (string.IsNullOrEmpty(auth) || !auth.StartsWith("Bearer ", StringComparison.Ordinal)) return false;
        byte[] a = Encoding.UTF8.GetBytes(auth.Substring(7).Trim()), b = Encoding.UTF8.GetBytes(token);
        return CryptographicOperations.FixedTimeEquals(a, b);
    }

    static bool ReadRequest(NetworkStream ns, out string method, out string path, out Dictionary<string, string> h, out byte[] body, out int err)
    {
        method = path = null; h = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); body = null; err = 400;
        var head = new List<byte>();
        try
        {
            while (head.Count < MaxHeader)
            {
                int b = ns.ReadByte();
                if (b < 0) { err = 0; return false; }
                head.Add((byte)b);
                int n = head.Count;
                if (n >= 4 && head[n - 4] == '\r' && head[n - 3] == '\n' && head[n - 2] == '\r' && head[n - 1] == '\n') break;
            }
            int m = head.Count;
            if (m < 4 || head[m - 1] != '\n' || head[m - 2] != '\r' || head[m - 3] != '\n' || head[m - 4] != '\r') { err = 431; return false; }
        }
        catch { err = 0; return false; }
        string[] lines = Encoding.ASCII.GetString(head.ToArray()).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        string[] rl = lines.Length > 0 ? lines[0].Split(' ') : Array.Empty<string>();
        if (rl.Length < 3 || !rl[1].StartsWith("/")) return false;
        method = rl[0]; path = rl[1].Split('?')[0];
        for (int i = 1; i < lines.Length; i++) { int c = lines[i].IndexOf(':'); if (c > 0) h[lines[i].Substring(0, c).Trim()] = lines[i].Substring(c + 1).Trim(); }
        if (h.ContainsKey("transfer-encoding")) { err = 411; return false; }   // yalnızca Content-Length
        long len = 0;
        if (h.TryGetValue("content-length", out string cl) && !long.TryParse(cl, out len)) return false;
        if (len < 0 || len > MaxBody) { err = 413; return false; }
        body = new byte[len];
        try { int got = 0; while (got < len) { int n = ns.Read(body, got, (int)len - got); if (n <= 0) { err = 0; return false; } got += n; } }
        catch { err = 0; return false; }
        return true;
    }

    static void Respond(NetworkStream ns, int code, string json, string extra = null)
    {
        string text = code switch { 200 => "OK", 202 => "Accepted", 400 => "Bad Request", 401 => "Unauthorized", 403 => "Forbidden", 404 => "Not Found", 405 => "Method Not Allowed", 411 => "Length Required", 413 => "Payload Too Large", 431 => "Request Header Fields Too Large", _ => "Error" };
        byte[] b = json == null ? Array.Empty<byte>() : Encoding.UTF8.GetBytes(json);
        string head = "HTTP/1.1 " + code + " " + text + "\r\n" + (json != null ? "Content-Type: application/json; charset=utf-8\r\n" : "") +
            "Content-Length: " + b.Length + "\r\nCache-Control: no-store\r\nConnection: close\r\n" + (extra != null ? extra + "\r\n" : "") + "\r\n";
        byte[] hb = Encoding.ASCII.GetBytes(head);
        ns.Write(hb, 0, hb.Length); if (b.Length > 0) ns.Write(b, 0, b.Length);
    }

    // ---- JSON-RPC ----
    /// <summary>Gelen JSON'u işler; yanıtı döndürür (yalnızca bildirimse null).</summary>
    public string Handle(string body)
    {
        using JsonDocument doc = JsonDocument.Parse(body);
        JsonElement root = doc.RootElement;
        if (root.ValueKind == JsonValueKind.Array)
        {
            var parts = new List<string>();
            foreach (JsonElement m in root.EnumerateArray()) { string r = One(m); if (r != null) parts.Add(r); }
            return parts.Count == 0 ? null : "[" + string.Join(",", parts) + "]";
        }
        return One(root);
    }

    string One(JsonElement m)
    {
        if (m.ValueKind != JsonValueKind.Object) return Err(null, -32600, "Geçersiz istek");
        bool hasId = m.TryGetProperty("id", out JsonElement id) && id.ValueKind != JsonValueKind.Null;
        string idRaw = hasId ? id.GetRawText() : null;
        string method = m.TryGetProperty("method", out JsonElement me) && me.ValueKind == JsonValueKind.String ? me.GetString() : null;
        if (method == null) return hasId ? Err(idRaw, -32600, "method yok") : null;   // yanıt mesajları yok sayılır
        if (!hasId) return null;                                                      // bildirim (notifications/initialized...)
        JsonElement p = m.TryGetProperty("params", out JsonElement pp) ? pp : default;
        switch (method)
        {
            case "initialize":
            {
                string want = p.ValueKind == JsonValueKind.Object && p.TryGetProperty("protocolVersion", out JsonElement pv) && pv.ValueKind == JsonValueKind.String ? pv.GetString() : null;
                string use = Array.IndexOf(Versions, want) >= 0 ? want : Versions[0];
                return Ok(idRaw, "{\"protocolVersion\":" + Q(use) + ",\"capabilities\":{\"tools\":{\"listChanged\":false}},\"serverInfo\":{\"name\":" + Q(Name) + ",\"version\":" + Q(version) + "},\"instructions\":" +
                    Q("SyHost sunucu merkezi. Araçlar Okuma (gözlem), Yazma ve Tehlikeli olarak ayrılır; kapalı bir araç kullanıcı SyHost'un MCP ekranından açana kadar çalışmaz.") + "}");
            }
            case "ping": return Ok(idRaw, "{}");
            case "tools/list":
            {
                var sb = new StringBuilder("{\"tools\":[");
                bool first = true;
                foreach (McpTool t in host.Tools)
                {
                    if (!first) sb.Append(','); first = false;
                    sb.Append("{\"name\":").Append(Q(t.Name)).Append(",\"description\":").Append(Q(t.Desc)).Append(",\"inputSchema\":").Append(t.Schema)
                      .Append(",\"annotations\":{\"readOnlyHint\":").Append(t.Tier == McpTier.Read ? "true" : "false").Append(",\"destructiveHint\":").Append(t.Tier == McpTier.Danger ? "true" : "false").Append("}}");
                }
                return Ok(idRaw, sb.Append("]}").ToString());
            }
            case "tools/call":
            {
                if (p.ValueKind != JsonValueKind.Object || !p.TryGetProperty("name", out JsonElement n) || n.ValueKind != JsonValueKind.String) return Err(idRaw, -32602, "name yok");
                string name = n.GetString();
                if (!host.Tools.Any(t => t.Name == name)) return Err(idRaw, -32602, "bilinmeyen araç: " + name);
                string args = p.TryGetProperty("arguments", out JsonElement a) && a.ValueKind == JsonValueKind.Object ? a.GetRawText() : "{}";
                var (isErr, text) = host.Call(name, args);
                return Ok(idRaw, "{\"content\":[{\"type\":\"text\",\"text\":" + Q(text) + "}],\"isError\":" + (isErr ? "true" : "false") + "}");
            }
            default: return Err(idRaw, -32601, "yöntem yok: " + method);
        }
    }

    static string Ok(string id, string result) => "{\"jsonrpc\":\"2.0\",\"id\":" + id + ",\"result\":" + result + "}";
    static string Err(string id, int code, string msg) => "{\"jsonrpc\":\"2.0\",\"id\":" + (id ?? "null") + ",\"error\":{\"code\":" + code + ",\"message\":" + Q(msg) + "}}";
    /// <summary>JSON metni (yansıtmasız, NativeAOT için).</summary>
    public static string Q(string s)
    {
        var sb = new StringBuilder("\"");
        foreach (char ch in s ?? "")
            switch (ch)
            {
                case '"': sb.Append("\\\""); break;
                case '\\': sb.Append("\\\\"); break;
                case '\n': sb.Append("\\n"); break;
                case '\r': sb.Append("\\r"); break;
                case '\t': sb.Append("\\t"); break;
                default: if (ch < 0x20) sb.Append("\\u").Append(((int)ch).ToString("x4")); else sb.Append(ch); break;
            }
        return sb.Append('"').ToString();
    }
}
