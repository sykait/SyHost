# =====================================================================
#  SyHost - MCP sunucusu testi: GERÇEK çalışan SyHost.exe'ye gerçek HTTP istekleri
#    tests\mcp\Test-Mcp.ps1 [-Exe <SyHost.exe>]      (varsayılan dist\SyHost.exe)
#  Deneme kökü D:\SyHostTest\mcp-<kimlik>; kullanıcının SyHost'una ve sunucularına dokunmaz.
#  Güncelleme "kapali" verilir: test GitHub'a hiç bağlanmaz. Başka bir SyHost açıksa test durur (tek kopya kilidi).
#  Kapsam: kimlik doğrulama, Host/Origin (DNS rebinding), protokol, 30+ aracın listesi, okuma/yazma araçları,
#  kapalı katmanın reddi, tehlikeli katmanın açılınca çalışması, eşzamanlı çağrılar, bozuk/büyük istekler,
#  token'ın günlüğe ya da çıktıya sızmaması, install_server hata yolları.
#  -WithInstall: gerçek bir Fabric sunucusu kurar (internet gerekir; deneme kökünde, birkaç dakika sürebilir).
# =====================================================================
[CmdletBinding()] param([string]$Exe, [switch]$WithInstall)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$Repo = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
if (-not $Exe) { $Exe = Join-Path $Repo 'dist\SyHost.exe' }
$base = 'D:\SyHostTest'; if (-not (Test-Path $base)) { $base = Join-Path ([IO.Path]::GetTempPath()) 'SyHostTest' }
$Root = Join-Path $base ('mcp-' + [guid]::NewGuid().ToString('N').Substring(0, 8))
$fails = 0
function Check([bool]$ok, [string]$name, [string]$extra = '') { if ($ok) { Write-Host "  ok    $name" -ForegroundColor Green } else { Write-Host "  HATA  $name  $extra" -ForegroundColor Red; $script:fails++ } }
$others = @(Get-Process -Name SyHost, SyHost-Terminal -ErrorAction SilentlyContinue)
if ($others.Count) { Write-Host 'Başka bir SyHost açık; test, tek kopya kilidi yüzünden çalışamaz. Onu kapatıp yeniden dene.' -ForegroundColor Yellow; exit 2 }
$port = Get-Random -Minimum 30000 -Maximum 45000
$token = -join ((1..64) | ForEach-Object { '{0:x}' -f (Get-Random -Maximum 16) })
$u8 = New-Object Text.UTF8Encoding $false
function Write-Setup([hashtable]$modes) {
    $d = "$Root\Data"; New-Item -ItemType Directory $d, "$Root\Servers\Demo\mods" -Force | Out-Null
    [IO.File]::WriteAllText("$d\ayarlar.json", (@{ dil = 'en'; kurulumTamam = $true; sunucuKokKlasoru = "$Root\Servers"; guncelleme = 'kapali'; kisayolMasaustu = $false; kisayolBaslat = $false; maksOyuncu = 5; otomatikYedekSaat = 3; saklanacakYedek = 10; cokerseYenidenBaslat = $true; yaziTipiBoyutu = 16 } | ConvertTo-Json), $u8)
    [IO.File]::WriteAllText("$d\sunucular.json", (ConvertTo-Json -InputObject @(@{ id = 'demo'; ad = 'Demo'; klasor = "$Root\Servers\Demo"; mc = '1.21.1'; loader = 'neoforge'; java = 21; paket = 'normal' }) ), $u8)
    if (-not (Test-Path "$Root\Servers\Demo\server.properties")) { [IO.File]::WriteAllText("$Root\Servers\Demo\server.properties", "motd=Merhaba`nmax-players=5`nonline-mode=true`ndifficulty=normal`n", $u8) }
    [IO.File]::WriteAllText("$d\mcp.json", (@{ enabled = $true; port = $port; token = $token; modes = $modes } | ConvertTo-Json), $u8)
}
function Start-App {
    Copy-Item $Exe "$Root\SyHost.exe" -Force
    $script:conhost = Start-Process "$env:SystemRoot\System32\conhost.exe" -ArgumentList "`"$Root\SyHost.exe`" --hosted --no-splash --root `"$Root`"" -PassThru
    for ($i = 0; $i -lt 100; $i++) {
        try { $c = New-Object Net.Sockets.TcpClient; $c.Connect('127.0.0.1', $port); $c.Close(); return $true } catch { Start-Sleep -Milliseconds 200 }
    }
    return $false
}
function Stop-App {
    Get-Process -Name SyHost -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq "$Root\SyHost.exe" } | Stop-Process -Force -ErrorAction SilentlyContinue
    if ($script:conhost -and -not $script:conhost.HasExited) { Stop-Process -Id $script:conhost.Id -Force -ErrorAction SilentlyContinue }
    Start-Sleep -Milliseconds 800
}
$http = New-Object Net.Http.HttpClient; $http.Timeout = [TimeSpan]::FromSeconds(45)
function Post([string]$body, [string]$tok = $token, [hashtable]$hdr = @{}, [string]$path = '/mcp', [string]$method = 'POST') {
    $req = New-Object Net.Http.HttpRequestMessage ([Net.Http.HttpMethod]::new($method)), "http://127.0.0.1:$port$path"
    if ($method -eq 'POST') { $req.Content = New-Object Net.Http.StringContent $body, $u8, 'application/json' }
    if ($tok) { [void]$req.Headers.TryAddWithoutValidation('Authorization', "Bearer $tok") }
    foreach ($k in $hdr.Keys) { if ($k -eq 'Host') { $req.Headers.Host = $hdr[$k] } else { [void]$req.Headers.TryAddWithoutValidation($k, $hdr[$k]) } }
    $r = $http.SendAsync($req).GetAwaiter().GetResult()
    [pscustomobject]@{ Code = [int]$r.StatusCode; Body = $r.Content.ReadAsStringAsync().GetAwaiter().GetResult() }
}
$script:id = 0
function Rpc([string]$method, $params = $null) {
    $script:id++
    $o = [ordered]@{ jsonrpc = '2.0'; id = $script:id; method = $method }; if ($null -ne $params) { $o.params = $params }
    $r = Post ($o | ConvertTo-Json -Depth 8 -Compress)
    if ($r.Code -ne 200) { return [pscustomobject]@{ Http = $r.Code; Raw = $r.Body } }
    $j = $r.Body | ConvertFrom-Json
    [pscustomobject]@{ Http = 200; Raw = $r.Body; Json = $j }
}
function Tool([string]$name, $arguments = @{}) {
    $r = Rpc 'tools/call' @{ name = $name; arguments = $arguments }
    if ($r.Http -ne 200) { return [pscustomobject]@{ Err = $true; Text = "HTTP $($r.Http) $($r.Raw)" } }
    if ($r.Json.error) { return [pscustomobject]@{ Err = $true; Text = $r.Json.error.message } }
    [pscustomobject]@{ Err = [bool]$r.Json.result.isError; Text = $r.Json.result.content[0].text }
}
$allOut = New-Object Text.StringBuilder
try {
    Write-Host "`n--- açılış" -ForegroundColor Cyan
    Write-Setup @{}
    Check (Start-App) "SyHost açıldı, MCP 127.0.0.1:$port dinliyor"
    $lis = Get-NetTCPConnection -LocalPort $port -State Listen -ErrorAction SilentlyContinue
    Check ($lis -and (@($lis.LocalAddress) -notcontains '0.0.0.0') -and (@($lis.LocalAddress) -notcontains '::')) 'yalnızca loopback dinleniyor (LAN''a açık değil)' (@($lis.LocalAddress) -join ',')

    Write-Host "`n--- kimlik doğrulama ve başlıklar" -ForegroundColor Cyan
    $init = '{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-03-26","capabilities":{},"clientInfo":{"name":"test","version":"1"}}}'
    Check ((Post $init '').Code -eq 401) 'token yok: 401'
    Check ((Post $init 'yanlis-token').Code -eq 401) 'yanlış token: 401'
    Check ((Post $init ($token + 'x')).Code -eq 401) 'token''a eklenmiş harf: 401'
    Check ((Post $init $token @{ Host = 'evil.example' }).Code -eq 403) 'yanlış Host (DNS rebinding): 403'
    Check ((Post $init $token @{ Origin = 'http://evil.example' }).Code -eq 403) 'yabancı Origin: 403'
    Check ((Post $init $token @{ Origin = 'http://localhost:3000' }).Code -eq 200) 'localhost Origin: kabul'
    Check ((Post '' $token @{} '/mcp' 'GET').Code -eq 405) 'GET /mcp: 405 (akış yok)'
    Check ((Post $init $token @{} '/baska').Code -eq 404) 'başka yol: 404'
    Check ((Post 'bu json degil').Code -eq 400) 'bozuk JSON: 400'
    $big = '{"jsonrpc":"2.0","id":1,"method":"ping","params":{"x":"' + ('a' * 1200000) + '"}}'
    Check ((Post $big).Code -eq 413) '1 MB''tan büyük istek: 413'

    Write-Host "`n--- protokol" -ForegroundColor Cyan
    $r = Rpc 'initialize' @{ protocolVersion = '2025-03-26'; capabilities = @{}; clientInfo = @{ name = 't'; version = '1' } }
    Check ($r.Json.result.protocolVersion -eq '2025-03-26' -and $r.Json.result.serverInfo.name -eq 'syhost' -and $null -ne $r.Json.result.capabilities.tools) 'initialize: sürüm eşleşti, serverInfo ve tools yeteneği'
    $r = Rpc 'initialize' @{ protocolVersion = '1999-01-01'; capabilities = @{} }
    Check ($r.Json.result.protocolVersion -eq '2025-06-18') 'bilinmeyen sürüm: sunucunun en yenisi'
    $n = Post '{"jsonrpc":"2.0","method":"notifications/initialized"}'
    Check ($n.Code -eq 202 -and $n.Body -eq '') 'bildirim: 202, gövdesiz'
    Check ((Rpc 'ping').Json.result -ne $null) 'ping'
    Check ((Rpc 'olmayan/yontem').Json.error.code -eq -32601) 'bilinmeyen yöntem: -32601'
    $b = Post '[{"jsonrpc":"2.0","id":7,"method":"ping"},{"jsonrpc":"2.0","method":"notifications/initialized"},{"jsonrpc":"2.0","id":8,"method":"ping"}]'
    Check (($b.Body | ConvertFrom-Json).Count -eq 2) 'toplu istek: bildirim hariç 2 yanıt'
    $r = Rpc 'tools/list'
    $tools = @($r.Json.result.tools)
    Check ($tools.Count -ge 30) "araç listesi: $($tools.Count) araç"
    Check (@($tools | Group-Object name | Where-Object Count -gt 1).Count -eq 0) 'araç adları benzersiz'
    Check (@($tools | Where-Object { -not $_.description -or $_.inputSchema.type -ne 'object' }).Count -eq 0) 'her aracın açıklaması ve nesne şeması var'
    $dang = @($tools | Where-Object { $_.annotations.destructiveHint })
    Check ($dang.Count -ge 6 -and ($dang.name -contains 'force_stop_server') -and ($dang.name -contains 'plugin_open')) "tehlikeli araçlar işaretli ($($dang.Count))"
    Check (@($tools | Where-Object { $_.annotations.readOnlyHint }).Count -ge 12) 'okuma araçları readOnlyHint ile işaretli'
    $need = 'syhost_info', 'list_servers', 'server_status', 'get_console', 'start_server', 'stop_server', 'restart_server', 'send_command', 'backup_now', 'set_server_property', 'set_server_option', 'set_setting', 'optimize', 'plugin_install', 'check_update', 'force_stop_server', 'remove_server_from_list'
    Check (@($need | Where-Object { $tools.name -notcontains $_ }).Count -eq 0) 'başlıca araçların hepsi listede' (($need | Where-Object { $tools.name -notcontains $_ }) -join ',')

    Write-Host "`n--- okuma araçları" -ForegroundColor Cyan
    $t = Tool 'syhost_info'; $info = $t.Text | ConvertFrom-Json
    Check (-not $t.Err -and $info.version -match '^\d+\.\d+\.\d+$' -and $info.servers -eq 1) "syhost_info: sürüm $($info.version), 1 sunucu"
    $t = Tool 'list_servers'; $ls = @($t.Text | ConvertFrom-Json)
    Check ($ls.Count -eq 1 -and $ls[0].id -eq 'demo' -and $ls[0].name -eq 'Demo' -and $ls[0].running -eq $false) 'list_servers: Demo, kapalı'
    $t = Tool 'server_status' @{ server = 'Demo' }; $st = $t.Text | ConvertFrom-Json
    Check ($st.running -eq $false -and $st.status -eq 'KAPALI') 'server_status: ada göre bulundu, kapalı'
    Check ((Tool 'server_status' @{ server = 'yok' }).Err) 'server_status: olmayan sunucu hata verir'
    $p = (Tool 'get_server_profile' @{ server = 'demo' }).Text | ConvertFrom-Json
    Check ($p.properties.motd -eq 'Merhaba' -and $p.properties.difficulty -eq 'normal') 'get_server_profile: server.properties okundu'
    Check ((Tool 'get_settings').Text -match '"language":"en"') 'get_settings'
    Check ((Tool 'system_info').Text -match 'totalRamGB') 'system_info'
    Check ((Tool 'list_commands').Text -match 'baslat') 'list_commands'
    $pl = @((Tool 'list_plugins').Text | ConvertFrom-Json)
    Check ($pl.Count -eq 1 -and $pl[0].id -eq 'frs' -and $pl[0].official -and -not $pl[0].installed -and $pl[0].needsAdmin) 'list_plugins: FRS resmî, kurulu değil, yönetici ister'
    Check ((Tool 'list_mods' @{ server = 'demo' }).Text -match '"count":0') 'list_mods'
    Check ((Tool 'list_backups' @{ server = 'demo' }).Text -eq '[]') 'list_backups'
    Check (-not (Tool 'update_status').Err) 'update_status'
    Check ((Tool 'get_console').Text -match 'konsol boş') 'get_console: sunucu açık değilken anlaşılır yanıt'

    Write-Host "`n--- yazma araçları" -ForegroundColor Cyan
    $t = Tool 'set_server_property' @{ server = 'demo'; key = 'difficulty'; value = 'hard' }
    Check (-not $t.Err -and ((Get-Content "$Root\Servers\Demo\server.properties" -Raw) -match 'difficulty=hard')) 'set_server_property: dosyaya yazıldı'
    Check ((Get-Content "$Root\Servers\Demo\server.properties" -Raw) -match 'motd=Merhaba') 'diğer anahtarlar korundu'
    Check ((Tool 'set_server_property' @{ server = 'demo'; key = 'difficulty'; value = 'banana' }).Err) 'geçersiz değer reddedildi'
    Check ((Tool 'set_server_property' @{ server = 'demo'; key = 'max-players'; value = '99999' }).Err) 'sınır dışı sayı reddedildi'
    Check ((Tool 'set_server_property' @{ server = 'demo'; key = 'online-mode'; value = 'false' }).Err) 'online-mode bu araçla değiştirilemez'
    Check ((Tool 'set_server_property' @{ server = 'demo'; key = 'enable-rcon'; value = 'true' }).Err) 'izinsiz anahtar (rcon) reddedildi'
    Check ((Tool 'set_server_property' @{ server = 'demo'; key = 'motd'; value = "iki`nsatir" }).Err) 'çok satırlı motd reddedildi'
    Check ((Get-Content "$Root\Servers\Demo\server.properties" -Raw) -match 'online-mode=true') 'online-mode dokunulmadı'
    $null = Tool 'set_server_option' @{ server = 'demo'; option = 'idleCloseMinutes'; value = '15' }
    $null = Tool 'set_server_option' @{ server = 'demo'; option = 'gcPercent'; value = '80' }
    $sj = (Get-Content "$Root\Data\sunucular.json" -Raw | ConvertFrom-Json)
    Check ($sj[0].bosKapat -eq 15 -and $sj[0].gcEsik -eq 80) 'set_server_option: sunucular.json''a yazıldı'
    Check ((Tool 'set_server_option' @{ server = 'demo'; option = 'gcPercent'; value = '12' }).Err) 'gcPercent sınırı'
    $null = Tool 'set_setting' @{ key = 'updateMode'; value = 'sor' }
    Check ((Get-Content "$Root\Data\ayarlar.json" -Raw | ConvertFrom-Json).guncelleme -eq 'sor') 'set_setting: ayarlar.json güncellendi'
    Check ((Tool 'set_setting' @{ key = 'updateMode'; value = 'hemen' }).Err -and (Tool 'set_setting' @{ key = 'bilinmeyen'; value = '1' }).Err) 'geçersiz ayar/değer reddedildi'
    Check ((Tool 'send_command' @{ command = 'say merhaba' }).Err) 'send_command: sunucu açık değilken hata'
    Check ((Tool 'stop_server' @{ server = 'demo' }).Err) 'stop_server: kapalı sunucu için hata'
    Check ((Tool 'set_server_property' @{ server = 'demo'; value = 'x' }).Err) 'zorunlu alan eksik: hata'

    Write-Host "`n--- tehlikeli katman kapalıyken" -ForegroundColor Cyan
    foreach ($d in 'force_stop_server', 'remove_server_from_list', 'plugin_open', 'plugin_remove', 'plugin_install_community', 'set_online_mode', 'apply_update') {
        $t = Tool $d @{ server = 'demo'; id = 'frs'; repo = 'a/b'; value = 'false' }
        Check ($t.Err -and $t.Text -match 'kapalı') "$d : kapalı, çalışmadı"
    }
    Check (@((Get-Content "$Root\Data\sunucular.json" -Raw | ConvertFrom-Json)).Count -eq 1) 'sunucu listesi dokunulmadı'

    Write-Host "`n--- eşzamanlı çağrılar" -ForegroundColor Cyan
    $tasks = 1..25 | ForEach-Object {
        $req = New-Object Net.Http.HttpRequestMessage ([Net.Http.HttpMethod]::Post), "http://127.0.0.1:$port/mcp"
        $req.Content = New-Object Net.Http.StringContent ('{"jsonrpc":"2.0","id":' + $_ + ',"method":"tools/call","params":{"name":"syhost_info","arguments":{}}}'), $u8, 'application/json'
        [void]$req.Headers.TryAddWithoutValidation('Authorization', "Bearer $token")
        $http.SendAsync($req)
    }
    [void][Threading.Tasks.Task]::WaitAll([Threading.Tasks.Task[]]$tasks)
    Check (@($tasks | Where-Object { [int]$_.Result.StatusCode -eq 200 }).Count -eq 25) '25 eşzamanlı çağrının hepsi 200'

    Write-Host "`n--- etkinlik kaydı ve gizlilik" -ForegroundColor Cyan
    $act = @((Tool 'mcp_activity' @{ count = 100 }).Text | ConvertFrom-Json)
    Check (($act.tool -contains 'list_servers') -and ($act | Where-Object { $_.tool -eq 'force_stop_server' -and $_.result -eq 'kapalı' })) 'etkinlik: çağrılar ve reddedilenler kayıtlı'
    $dump = (Get-ChildItem $Root -Recurse -File -ErrorAction SilentlyContinue | Where-Object { $_.Name -ne 'SyHost.exe' -and $_.Name -ne 'mcp.json' } | ForEach-Object { Get-Content $_.FullName -Raw -ErrorAction SilentlyContinue }) -join "`n"
    Check ($dump -notmatch [regex]::Escape($token)) 'token, mcp.json dışında hiçbir dosyada yok'
    Check ((Tool 'mcp_activity').Text -notmatch [regex]::Escape($token)) 'token etkinlik çıktısında yok'

    Write-Host "`n--- install_server / install_status (hata yolları)" -ForegroundColor Cyan
    Check ((Tool 'install_status').Text -match '"state":"idle"') 'başlangıçta idle'
    Check ((Tool 'install_server' @{ source = "$Root\yok.mrpack"; name = 'X' }).Err) 'olmayan kaynak reddedildi'
    Check ((Tool 'install_server' @{ source = 'modrinth:../../x'; name = 'X' }).Err) 'geçersiz Modrinth adı reddedildi'
    Check ((Tool 'install_server' @{ source = "$Root"; name = ('a' * 50) }).Err) 'çok uzun ad reddedildi'
    Check ((Tool 'install_server' @{ source = "$Root"; name = 'X'; world = 'rastgele' }).Err) 'geçersiz world reddedildi'
    New-Item -ItemType Directory "$Root\bos" -Force | Out-Null
    $null = Tool 'install_server' @{ source = "$Root\bos"; name = 'Bos' }
    $st = $null; for ($i = 0; $i -lt 40; $i++) { Start-Sleep -Milliseconds 300; $st = (Tool 'install_status').Text | ConvertFrom-Json; if ($st.state -ne 'preparing') { break } }
    Check ($st.state -eq 'error' -and $st.error) "mods klasörü olmayan kaynak: anlaşılır hata ($($st.error))"
    Check (@((Get-Content "$Root\Data\sunucular.json" -Raw | ConvertFrom-Json)).Count -eq 1) 'hatalı kurulum sunucu listesine bir şey eklemedi'
    if ($WithInstall) {
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $mr = "$Root\test.mrpack"; $z = [IO.Compression.ZipFile]::Open($mr, 'Create')
        $e = $z.CreateEntry('modrinth.index.json'); $w = New-Object IO.StreamWriter ($e.Open()); $w.Write('{"formatVersion":1,"game":"minecraft","versionId":"1","name":"TestPack","files":[],"dependencies":{"minecraft":"1.20.1","fabric-loader":"0.15.11"}}'); $w.Close(); $z.Dispose()
        $t = Tool 'install_server' @{ source = $mr; name = 'MCPKurulum' }
        Check (-not $t.Err) "install_server başladı: $($t.Text)"
        $seen = @{}; $st = $null
        for ($i = 0; $i -lt 600; $i++) { Start-Sleep -Seconds 1; $st = (Tool 'install_status').Text | ConvertFrom-Json; $seen[$st.state] = $true; if ($st.state -in 'done', 'error') { break } }
        Check ($st.state -eq 'done') "kurulum bitti (durumlar: $($seen.Keys -join ','))" ($st | ConvertTo-Json -Compress)
        Check ((Tool 'list_servers').Text -match 'MCPKurulum') 'yeni sunucu listede'
        Check (Test-Path "$Root\Servers\MCPKurulum\server.properties") 'sunucu klasörü ve server.properties oluştu'
    }

    Write-Host "`n--- tehlikeli araç açılınca (yeniden başlat, remove_server_from_list açık)" -ForegroundColor Cyan
    Stop-App
    Write-Setup @{ remove_server_from_list = $true }
    Check (Start-App) 'yeniden açıldı'
    $t = Tool 'remove_server_from_list' @{ server = 'demo' }
    Check (-not $t.Err -and $t.Text -match 'dosyaları duruyor') 'remove_server_from_list: çalıştı' $t.Text
    Check (@((Get-Content "$Root\Data\sunucular.json" -Raw | ConvertFrom-Json)).Count -eq 0) 'Demo listeden çıktı'
    Check (Test-Path "$Root\Servers\Demo\server.properties") 'sunucunun DOSYALARI silinmedi'
    Check ((Tool 'force_stop_server' @{ server = 'demo' }).Err) 'açılmayan diğer tehlikeli araç hâlâ kapalı/hatalı'
}
finally {
    Stop-App
    $http.Dispose()
    if ($Root -and (Test-Path $Root) -and $Root -like '*SyHostTest*mcp-*') { Remove-Item $Root -Recurse -Force -ErrorAction SilentlyContinue }
}
if ($fails) { Write-Host "`nSONUÇ: $fails hata" -ForegroundColor Red; exit 1 } else { Write-Host "`nSonuç: hepsi geçti" -ForegroundColor Green }
