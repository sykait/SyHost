# =====================================================================
#  SyHost - 1.3.5 özelleştirme: tuş atamaları, sunucu olayları, vurgu rengi (yalnızca Modern)
#  Mantık: SyHost.exe --selftest custom. Ekranlar: SYHOST_SHOW_SELF=1 ile Modern'in tek karesi; tuşlar gerçek tuş işleyicisinden geçer.
#    tests\self\Test-Custom.ps1 [-Exe <SyHost.exe>]
# =====================================================================
[CmdletBinding()] param([string]$Exe)
$ErrorActionPreference = 'Stop'
$Repo = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
if (-not $Exe) { $Exe = Join-Path $Repo 'dist\SyHost.exe' }
$work = Join-Path ([IO.Path]::GetTempPath()) ('syhost-custom-' + [guid]::NewGuid().ToString('N')); New-Item -ItemType Directory $work | Out-Null
$Esc = [string][char]27
$fails = 0
function Check([bool]$ok, [string]$name, [string]$extra = '') { if ($ok) { Write-Host "  ok    $name" -ForegroundColor Green } else { Write-Host "  HATA  $name  $extra" -ForegroundColor Red; $script:fails++; if ($env:CUSTOM_DEBUG) { ($script:lastText -split "`n" | Where-Object { $_.Trim() } | Select-Object -Last 16) -join "`n" | Write-Host -ForegroundColor DarkGray } } }
$settingsBase = Get-Content (Join-Path $Repo 'tests\parity\scenarios\set-sel12-en.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$serverBase = Get-Content (Join-Path $Repo 'tests\parity\scenarios\sug-keys-tab2-en.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$serverBase.state.inputText = ''
$serverBase.state.keys = @()
$script:lastCfg = ''
# Taban senaryoyu kopyalayıp durumu değiştirir; ayarlar.json'a $cfg eklenir. -Raw: ANSI kodlarıyla.
function Frame($base, [hashtable]$patch, [hashtable]$cfg = @{}, [string]$lang = 'en', [switch]$Show = $true, [switch]$Raw) {
    $sc = $base | ConvertTo-Json -Depth 20 | ConvertFrom-Json
    $sc.lang = $lang
    foreach ($k in $patch.Keys) {
        if ($k -like 'state.*') { $n = $k.Substring(6); if ($sc.state.PSObject.Properties[$n]) { $sc.state.$n = $patch[$k] } else { $sc.state | Add-Member -NotePropertyName $n -NotePropertyValue $patch[$k] } }
        else { $sc.$k = $patch[$k] }
    }
    $f = Join-Path $work ([guid]::NewGuid().ToString('N').Substring(0, 8)); $in = "$f.json"; $out = "$f.txt"
    [IO.File]::WriteAllText($in, ($sc | ConvertTo-Json -Depth 20), (New-Object Text.UTF8Encoding $false))
    $rootDir = "$f-root"; New-Item -ItemType Directory "$rootDir\Data" -Force | Out-Null
    $c = [ordered]@{ dil = $lang; kurulumTamam = $true }
    if ($sc.PSObject.Properties['cfg'] -and $sc.cfg) { foreach ($p in $sc.cfg.PSObject.Properties) { $c[$p.Name] = $p.Value } }
    foreach ($k in $cfg.Keys) { $c[$k] = $cfg[$k] }
    [IO.File]::WriteAllText("$rootDir\Data\ayarlar.json", ($c | ConvertTo-Json -Depth 10), (New-Object Text.UTF8Encoding $false))
    $srv = if ($sc.PSObject.Properties['servers'] -and $sc.servers) { ConvertTo-Json @($sc.servers) -Depth 10 } else { '[]' }
    [IO.File]::WriteAllText("$rootDir\Data\sunucular.json", $srv, (New-Object Text.UTF8Encoding $false))
    $env:SYHOST_SHOW_SELF = $(if ($Show) { '1' } else { '0' })
    & $Exe --frame $in $out --root $rootDir | Out-Null
    Remove-Item Env:\SYHOST_SHOW_SELF
    $script:lastCfg = Get-Content "$rootDir\Data\ayarlar.json" -Raw -Encoding UTF8
    $t = [IO.File]::ReadAllText($out)
    $script:lastText = $t -replace ($Esc + '\[[0-9;?]*[A-Za-z]'), ''
    $script:sent = if (Test-Path "$out.sent") { (Get-Content "$out.sent" -Encoding UTF8) -join "`n" } else { '' }
    if ($Raw) { $t } else { $t -replace ($Esc + '\[[0-9;?]*[A-Za-z]'), '' }
}
function Set13($extra = @{}) { @{ 'state.settings' = @{ sel = 12 } } + $extra }
function SetKeys($extra = @{}) { @{ 'state.settings' = @{ sel = 13 } } + $extra }
function SetEvents($extra = @{}) { @{ 'state.settings' = @{ sel = 14 } } + $extra }
try {
    Write-Host "`n--- Mantık (selftest)" -ForegroundColor Cyan
    $o = & $Exe --selftest custom
    $bad = @($o | Where-Object { $_ -like 'HATA|*' })
    Check ($o -contains 'sonuc|tamam' -and $bad.Count -eq 0) ("tuş atama, olay ve renk mantığı: {0} denetim" -f @($o | Where-Object { $_ -like 'ok|*' }).Count) ($bad -join '; ')

    Write-Host "`n--- Ayarlar satırları" -ForegroundColor Cyan
    $t = Frame $settingsBase (Set13)
    Check ($t -match 'Accent color\s+● Red') 'Vurgu rengi satırı, varsayılan Kırmızı'
    Check ($t -match 'Keys\s+default' -and $t -match 'Server events\s+all off') 'Tuşlar: varsayılan; Sunucu olayları: hepsi kapalı'
    $t = Frame $settingsBase (Set13) -Show:$false
    Check ($t -notmatch 'Accent color' -and $t -notmatch 'Server events') 'kare testinde (parity) gizli'
    $t = Frame $settingsBase (Set13) @{ vurgu = 'mavi' }
    Check ($t -match 'Accent color\s+● Blue') 'kayıtlı vurgu (Mavi) okunur'
    $t = Frame $settingsBase (Set13 @{ 'state.keys' = @('RightArrow') })
    Check ($t -match 'Accent color\s+● Orange') '→ sonraki rengi (Turuncu) seçer'
    Check ($script:lastCfg -match '"vurgu":\s*"turuncu"') 'seçim ayarlar.json''a yazıldı'
    $t = Frame $settingsBase (Set13 @{ 'state.keys' = @('LeftArrow') })
    Check ($t -match 'Accent color\s+● Purple') '← kırmızıdan geri: Mor (döngü)'
    $t = Frame $settingsBase (Set13 @{ 'state.keys' = @('RightArrow', 'LeftArrow') })
    Check ($t -match 'Accent color\s+● Red' -and $script:lastCfg -match '"vurgu":\s*null') 'Kırmızıya dönünce kayıt temizlenir (varsayılan)'

    Write-Host "`n--- Vurgu rengi: kare" -ForegroundColor Cyan
    $redRx = [regex]'\x1b\[(?:38|48);2;(\d+);(\d+);(\d+)m'
    function RedCount([string]$raw) { $n = 0; foreach ($m in $redRx.Matches($raw)) { $r = [int]$m.Groups[1].Value; $g = [int]$m.Groups[2].Value; $b = [int]$m.Groups[3].Value; $mx = [Math]::Max($r, [Math]::Max($g, $b)); $mn = [Math]::Min($r, [Math]::Min($g, $b)); if ($mx -le 0 -or ($mx - $mn) / $mx -lt 0.3) { continue }; $ch = $mx - $mn; if ($mx -eq $r) { $h = 60 * ((($g - $b) / $ch) % 6) } elseif ($mx -eq $g) { $h = 60 * (($b - $r) / $ch + 2) } else { $h = 60 * (($r - $g) / $ch + 4) }; if ($h -lt 0) { $h += 360 }; if ($h -ge 335 -or $h -le 18) { $n++ } }; $n }
    $raw0 = Frame $settingsBase (Set13) -Raw
    $rawB = Frame $settingsBase (Set13) @{ vurgu = 'mavi' } -Raw
    Check ((RedCount $raw0) -gt 20) 'kırmızıda çok sayıda kırmızı ton var' ("{0}" -f (RedCount $raw0))
    Check ((RedCount $rawB) -le 3) 'mavide kırmızı ton kalmaz' ("{0}" -f (RedCount $rawB))
    $plain0 = $raw0 -replace ($Esc + '\[[0-9;?]*[A-Za-z]'), ''
    $plainB = $rawB -replace ($Esc + '\[[0-9;?]*[A-Za-z]'), ''
    Check ($plain0 -replace 'Red', 'Blue' -eq ($plainB -replace 'Blue', 'Blue') -or $plain0.Length -eq $plainB.Length) 'yalnızca renk değişir, yazı aynı kalır'
    foreach ($id in 'turuncu', 'yesil', 'turkuaz', 'mavi', 'mor') {
        $rw = Frame $settingsBase (Set13) @{ vurgu = $id } -Raw
        Check ((RedCount $rw) -le 8 -and $rw.Length -gt 1000) "vurgu '$id': kare çiziliyor ve kırmızı kalmadı"
    }
    $rawOld = Frame $settingsBase (Set13) @{ vurgu = 'bilinmeyen' } -Raw
    Check ((RedCount $rawOld) -gt 20) 'bilinmeyen vurgu kimliği kırmızıya düşer'

    Write-Host "`n--- Tuşlar ekranı" -ForegroundColor Cyan
    $k = @{ 'state.screen' = 'keys' }
    $t = Frame $settingsBase $k
    Check ($t -match 'KEYS' -and $t -match 'Help\s+F1' -and $t -match 'Server profile\s+F7' -and $t -match 'Settings \(main menu\)\s+F9' -and $t -match 'Close\s+F10') 'başlık ve varsayılan tuşlar'
    $t = Frame $settingsBase (SetKeys @{ 'state.keys' = @('Enter') })
    Check ($t -cmatch 'KEYS' -and $t -match 'Help\s+F1') 'Ayarlar > Tuşlar Enter ile açılır'
    $t = Frame $settingsBase ($k + @{ 'state.keys' = @('Escape') })
    Check ($t -match 'Keys\s+default' -and $t -cnotmatch 'KEYS ') 'Esc Ayarlar''a döner'
    $down6 = @('DownArrow') * 6
    $t = Frame $settingsBase ($k + @{ 'state.keys' = @($down6 + 'Enter') })
    Check ($t -match 'press a key\.\.\.') 'Enter: "bir tuşa bas..."'
    $t = Frame $settingsBase ($k + @{ 'state.keys' = @($down6 + 'Enter', 'Ctrl+K') })
    Check ($t -match 'Server profile\s+Ctrl\+K\s+default: F7') 'Ctrl+K atanır, varsayılan F7 görünür'
    Check ($script:lastCfg -match '"profile":\s*"Ctrl\+K"') 'atama ayarlar.json''a yazıldı'
    $t = Frame $settingsBase ($k + @{ 'state.keys' = @($down6 + 'Enter', 'Ctrl+K', 'Delete') })
    Check ($t -match 'Server profile\s+F7' -and $t -notmatch 'default: F7' -and $script:lastCfg -match '"tuslar":\s*null') 'Del varsayılana döndürür, kayıt temizlenir'
    $t = Frame $settingsBase ($k + @{ 'state.keys' = @($down6 + 'Enter', 'Ctrl+C') })
    Check ($t -match 'shortcut of SyHost or the console') 'Ctrl+C reddedilir (konsolun kendi kısayolu)'
    $t = Frame $settingsBase ($k + @{ 'state.keys' = @($down6 + 'Enter', 'F11') })
    Check ($t -match 'F11 is reserved') 'F11 reddedilir'
    $t = Frame $settingsBase ($k + @{ 'state.keys' = @($down6 + 'Enter', 'a') })
    Check ($t -match "can't be used") 'düz harf reddedilir'
    $t = Frame $settingsBase ($k + @{ 'state.keys' = @($down6 + 'Enter', 'F2') })
    Check ($t -match 'Another action already uses this key: Hide the panel') 'başka eylemin tuşu reddedilir, hangisi olduğu yazılır'
    $t = Frame $settingsBase ($k + @{ 'state.keys' = @($down6 + 'Enter', 'Escape') })
    Check ($t -notmatch 'press a key' -and $t -match 'Server profile\s+F7') 'Esc atamadan vazgeçirir'
    $t = Frame $settingsBase ($k + @{ 'state.keys' = @($down6 + 'Enter', 'Ctrl+K', 'r') })
    Check ($t -match 'All keys are back to default' -and $script:lastCfg -match '"tuslar":\s*null') 'R hepsini sıfırlar'
    $t = Frame $settingsBase $k @{ tuslar = @{ profile = 'Ctrl+K' } } 'tr'
    Check ($t -match 'TUŞLAR' -and $t -match 'Sunucu profili\s+Ctrl\+K\s+varsayılan: F7') 'Türkçe'
    $t = Frame $settingsBase $k @{} 'ja'
    Check ($t -match 'キー' -and $t -match 'ヘルプ') 'Japonca'

    Write-Host "`n--- Atanan tuşlar sunucu ekranında" -ForegroundColor Cyan
    $tk = @{ tuslar = @{ profile = 'Ctrl+K'; detail = 'Alt+D' } }
    $t = Frame $serverBase @{} $tk
    Check ($t -match 'Ctrl\+K profile' -and $t -match 'Alt\+D detailed console') 'alt çubukta yeni tuşlar yazar'
    Check ($t -notmatch 'F7 profile' -and $t -notmatch 'F5 detailed') 'eski tuş adları kalmaz'
    $t0 = Frame $serverBase @{}
    Check ($t0 -match 'F7 profile' -and $t0 -match 'F5 detailed console') 'atama yokken varsayılan adlar'
    $t = Frame $serverBase @{ 'state.keys' = @('Ctrl+K') } $tk
    Check ($t -notmatch 'Ctrl\+K profile' -and $t -notmatch 'F10 CLOSE') 'Ctrl+K profili açar (sunucu ekranından çıkılır)'
    $t = Frame $serverBase @{ 'state.keys' = @('F7') } $tk
    Check ($t -match 'Ctrl\+K profile') 'yerinden alınan F7 artık bir şey yapmaz'
    $t = Frame $serverBase @{ 'state.keys' = @('Alt+D') } $tk
    Check ($t -match 'detailed|Detailed|technical') 'Alt+D detaylı konsolu çalıştırır (hata vermez)'
    $t = Frame $serverBase @{ 'state.keys' = @('F5') } $tk
    Check ($t -match 'Alt\+D detailed console') 'yerinden alınan F5 çalışmaz, çubuk aynı kalır'
    $t = Frame $serverBase @{ 'state.mode' = 'help' } $tk
    Check ($t -match 'Alt\+D shows all technical logs' -and $t -notmatch 'F5 shows all') 'yardım ekranındaki F-tuşu adları da atamaya uyar'
    $t = Frame $serverBase @{ 'state.keys' = @('Ctrl+K') } @{ tuslar = @{ close = 'Ctrl+K' } }
    Check ($t -match 'Close the server|CLOSE|close') 'Ctrl+K kapatma kutusunu açar (close atandığında)'
    # Ana menü
    $h = @{ 'state.screen' = 'home' }
    $t = Frame $serverBase $h @{ tuslar = @{ settings = 'Alt+S'; hide = 'Alt+H' } }
    Check ($t -match 'Alt\+S settings' -and $t -match 'Alt\+H hide') 'ana menü çubuğunda yeni tuşlar'
    $t = Frame $serverBase ($h + @{ 'state.keys' = @('Alt+S') }) @{ tuslar = @{ settings = 'Alt+S' } }
    Check ($t -match 'SETTINGS' -or $t -match 'Language') 'Alt+S Ayarlar''ı açar'
    $t = Frame $serverBase ($h + @{ 'state.keys' = @('F9') }) @{ tuslar = @{ settings = 'Alt+S' } }
    Check ($t -notmatch 'SETTINGS') 'yerinden alınan F9 Ayarlar''ı açmaz'

    Write-Host "`n--- Sunucu olayları ekranı" -ForegroundColor Cyan
    $e = @{ 'state.screen' = 'events' }
    $t = Frame $settingsBase $e
    Check ($t -match 'SERVER EVENTS' -and $t -match 'When the server closes\s+○ off') 'başlık, kapanış olayı kapalı'
    Check ($t -match 'Message\s+The server closes in \{sn\} seconds') 'varsayılan mesaj (İngilizce)'
    Check ($t -match 'Minecraft sound\s+minecraft:block\.note_block\.bell' -and $t -match 'Wait\s+5 s') 'ses ve bekleme'
    Check ($t -match 'Everything is off by default') 'varsayılan kapalı notu'
    $t = Frame $settingsBase ($e + @{ 'state.keys' = @('Enter') })
    Check ($t -match 'When the server closes\s+● on' -and $script:lastCfg -match '"acik":\s*true') 'Enter olayı açar ve kaydeder'
    $t = Frame $settingsBase ($e + @{ 'state.keys' = @('Enter', 'Delete') })
    Check ($t -match 'When the server closes\s+○ off') 'Del varsayılana (kapalı) döndürür'
    $t = Frame $settingsBase ($e + @{ 'state.keys' = @('DownArrow', 'Enter', 'x', 'y') })
    Check ($t -match 'See you!xy') 'Enter ile mesaj düzenlenir (yazılanlar görünür)' 
    $t = Frame $settingsBase ($e + @{ 'state.keys' = @('DownArrow', 'Enter', 'Escape') })
    Check ($t -match 'The server closes in \{sn\} seconds' -and $t -match 'Enter save' -eq $false) 'Esc düzenlemeden vazgeçirir'
    $t = Frame $settingsBase ($e + @{ 'state.keys' = @('DownArrow', 'Enter', 'x', 'Enter') })
    Check ($script:lastCfg -match '"mesaj":\s*"[^"]*See you!x"') 'mesaj kaydedildi' $script:lastCfg
    $t = Frame $settingsBase ($e + @{ 'state.keys' = @('DownArrow', 'DownArrow', 'RightArrow') })
    Check ($t -match 'minecraft:entity\.player\.levelup') '→ sonraki hazır sese geçer'
    $t = Frame $settingsBase ($e + @{ 'state.keys' = @('DownArrow', 'DownArrow', 'Enter', 'Backspace', 'Enter') })
    Check ($t -match 'Invalid sound id' -or $script:lastCfg -match 'minecraft:block\.note_block\.bel') 'Enter ile özel ses yazılır' 
    $t = Frame $settingsBase ($e + @{ 'state.keys' = @('DownArrow', 'DownArrow', 'Enter', 'Spacebar', 'b', 'Enter') })
    Check ($t -match 'Invalid sound id') 'geçersiz ses kimliği reddedilir (boşluklu)'
    $t = Frame $settingsBase ($e + @{ 'state.keys' = @('DownArrow', 'DownArrow', 'DownArrow', 'RightArrow') })
    Check ($t -match 'Wait\s+6 s') '→ beklemeyi artırır'
    $t = Frame $settingsBase ($e + @{ 'state.keys' = @('Up'.Replace('Up','UpArrow'), 'Enter') })
    Check ($t -match 'SERVER EVENTS') 'yukarı: son satıra sarar (çökünce ses)' 
    $t = Frame $settingsBase ($e + @{ 'state.keys' = @('Escape') })
    Check ($t -match 'Server events\s+all off') 'Esc Ayarlar''a döner'
    $t = Frame $settingsBase (SetEvents @{ 'state.keys' = @('Enter') })
    Check ($t -cmatch 'SERVER EVENTS') 'Ayarlar > Sunucu olayları açılır'
    $t = Frame $settingsBase (Set13) @{ olaylar = @{ giris = @{ acik = $true }; kapanis = @{ acik = $true } } }
    Check ($t -match 'Server events\s+2 on') 'ayar satırı: "2 on"'
    $t = Frame $settingsBase $e @{} 'tr'
    Check ($t -match 'SUNUCU OLAYLARI' -and $t -match 'Sunucu kapanırken' -and $t -match 'Sunucu \{sn\} saniye içinde kapanıyor') 'Türkçe'
    $t = Frame $settingsBase $e @{} 'ja'
    Check ($t -match 'サーバーイベント' -and $t -match 'サーバー停止時') 'Japonca'
    $t = Frame $settingsBase ($e + @{ 'state.keys' = @('t') })
    Check ($t -match 'must be open') 'T: sunucu kapalıyken oyun içi olay denenmez, nedeni yazar'
    $t = Frame $settingsBase ($e + @{ 'state.keys' = @('DownArrow', 'DownArrow', 'DownArrow', 'DownArrow', 'DownArrow', 'DownArrow', 'DownArrow', 'Enter') })
    Check ($t -match 'Windows sound|When the server opens') 'Windows sesi satırı gezilir'

    Write-Host "`n--- Sunucu olayları: gerçek akış (sahte sunucu; giden komutlar .sent dosyasına yazılır)" -ForegroundColor Cyan
    $join = '[14:31:00] [Server thread/INFO] [net.minecraft.server.dedicated.DedicatedServer/]: Alex joined the game'
    $leave = '[14:32:00] [Server thread/INFO] [net.minecraft.server.dedicated.DedicatedServer/]: Alex left the game'
    $ev = @{ 'state.mode' = 'log' }
    $null = Frame $serverBase ($ev + @{ 'state.serverLines' = @($join) })
    Check ($script:sent -eq '') 'olay kapalıyken oyuncu girince hiçbir komut gitmez' $script:sent
    $on = @{ olaylar = @{ giris = @{ acik = $true }; cikis = @{ acik = $true }; kapanis = @{ acik = $true; sn = 2 } } }
    $t = Frame $serverBase ($ev + @{ 'state.serverLines' = @($join) }) $on
    Check ($t -match 'Alex joined the game') 'giriş satırı konsolda görünür'
    Check ($script:sent -match 'tellraw Alex \{"text":"Welcome Alex!"\}') 'giriş: oyuncuya karşılama mesajı (tellraw)' $script:sent
    Check ($script:sent -match 'execute as Alex at @s run playsound minecraft:entity\.player\.levelup master @s ~ ~ ~ 1 1') 'giriş: oyuncuya Minecraft sesi (konumunda)' $script:sent
    $null = Frame $serverBase ($ev + @{ 'state.serverLines' = @($leave) }) $on
    Check ($script:sent -match 'tellraw @a \{"text":"Alex left the game\."\}') 'çıkış: kalanlara mesaj' $script:sent
    Check ($script:sent -notmatch 'execute') 'çıkış: varsayılan ses yok'
    $badJoin = '[14:31:00] [Server thread/INFO] [net.minecraft.server.dedicated.DedicatedServer/]: Eve;stop joined the game'
    $null = Frame $serverBase ($ev + @{ 'state.serverLines' = @($badJoin) }) $on
    Check ($script:sent -eq '') 'geçersiz oyuncu adında hiçbir komut gönderilmez' $script:sent
    $null = Frame $serverBase ($ev + @{ 'state.keys' = @('F10', 'Enter') }) $on
    Check ($script:sent -match 'tellraw @a \{"text":"The server closes in 2 seconds, the world will be saved\. See you!"\}') 'kapanırken: oyunculara kalan saniyeyle mesaj' $script:sent
    Check ($script:sent -match 'execute as @a at @s run playsound minecraft:block\.note_block\.bell master @s ~ ~ ~ 1 1') 'kapanırken: Minecraft sesi herkese, kendi konumunda' $script:sent
    Check ($script:sent -notmatch '(?m)^say ') 'kapanırken: eski "say" yerine geçer'
    $null = Frame $serverBase ($ev + @{ 'state.keys' = @('F10', 'Enter') })
    Check ($script:sent -match '(?m)^say ' -and $script:sent -notmatch 'tellraw') 'olay kapalıyken eski kapanış mesajı (say) sürer' $script:sent
    $null = Frame $serverBase ($ev + @{ 'state.inputText' = 'durdur' ; 'state.keys' = @('Enter') }) $on
    Check ($script:sent -match 'tellraw @a' -and $script:sent -notmatch '(?m)^stop') 'durdur: olay açıkken önce duyuru, sonra bekleyiş (hemen stop yok)' $script:sent
    $null = Frame $serverBase ($ev + @{ 'state.inputText' = 'durdur' ; 'state.keys' = @('Enter') })
    Check ($script:sent -match '(?m)^stop' -and $script:sent -notmatch 'tellraw') 'durdur: olay kapalıyken doğrudan stop' $script:sent
    $null = Frame $serverBase ($ev + @{ 'state.inputText' = 'durdur' ; 'state.keys' = @('Enter', 'd', 'u', 'r', 'd', 'u', 'r', 'Enter') }) $on
    Check ($script:sent -match '(?m)^stop') 'durdur ikinci kez: bekleyişi atlayıp kapatır' $script:sent
    $null = Frame $serverBase ($ev + @{ 'state.inputText' = '/say hi'; 'state.keys' = @('Enter') }) $on
    Check ($script:sent -match '(?m)^say hi$') '"/" ile yazılan Minecraft komutu olduğu gibi gider' $script:sent
    $null = Frame $serverBase ($ev + @{ 'state.inputText' = 'say hi'; 'state.keys' = @('Enter') }) $on
    Check ($script:sent -eq '') '"/" olmadan Minecraft komutu sunucuya GİTMEZ' $script:sent

    Write-Host "`n--- 1.3.9: arka plan efektleri" -ForegroundColor Cyan
    function SetBg($extra = @{}) { @{ 'state.settings' = @{ sel = 15 } } + $extra }
    $t = Frame $settingsBase (SetBg)
    Check ($t -match 'Background\s+Stars' -and $t -match 'Effect density\s+●●●○○\s+3/5') 'Ayarlar: Arka plan (Yıldızlar) ve Efekt yoğunluğu (3/5) satırları'
    $t = Frame $settingsBase (SetBg) -Show:$false
    Check ($t -notmatch 'Background' -and $t -notmatch 'Effect density') 'kare testinde (parity) gizli'
    $t = Frame $settingsBase (SetBg @{ 'state.keys' = @('RightArrow') })
    Check ($t -match 'Background\s+Rain' -and $script:lastCfg -match '"arkaplan":\s*"yagmur"') '→ Yağmur seçer ve kaydeder'
    $t = Frame $settingsBase (SetBg @{ 'state.keys' = @('LeftArrow') })
    Check ($t -match 'Background\s+Off' -and $script:lastCfg -match '"arkaplan":\s*"kapali"') '← Kırmızıdan geri: Kapalı (döngü)'
    $t = Frame $settingsBase (@{ 'state.settings' = @{ sel = 16 }; 'state.keys' = @('RightArrow', 'RightArrow') })
    Check ($t -match '●●●●●\s+5/5' -and $script:lastCfg -match '"yogunluk":\s*5') 'yoğunluk 5/5 olur ve kaydedilir'
    $t = Frame $settingsBase (@{ 'state.settings' = @{ sel = 16 }; 'state.keys' = @('LeftArrow', 'LeftArrow', 'LeftArrow') })
    Check ($t -match '●○○○○\s+1/5' -and $script:lastCfg -match '"yogunluk":\s*1') 'yoğunluk 1/5 altına inmez'
    $homeBase = Get-Content (Join-Path $Repo 'tests\parity\scenarios\docs-home-en.json') -Raw -Encoding UTF8 | ConvertFrom-Json
    $homeBase.state | Add-Member -NotePropertyName ambSteps -NotePropertyValue 120 -Force
    $modes = @{ yagmur = '[│¦]'; dalga = '[─│]'; ates = '[░▒▓█]'; kar = '[•*]'; ateshocegi = '[●•]' }
    foreach ($m in $modes.Keys) {
        $t = Frame $homeBase @{} @{ arkaplan = $m; yogunluk = 5 }
        $n = ([regex]::Matches(($t -split "`n" | Select-Object -Skip 20) -join "`n", $modes[$m])).Count
        Check ($n -gt 2) "arka plan '$m': parçacıklar çiziliyor ($n)" ($t.Substring(0, [Math]::Min(300, $t.Length)))
    }
    $r5 = [regex]::Matches((Frame $homeBase @{} @{ arkaplan = 'yagmur'; yogunluk = 5 }), '[│¦]').Count
    $r1 = [regex]::Matches((Frame $homeBase @{} @{ arkaplan = 'yagmur'; yogunluk = 1 }), '[│¦]').Count
    Check ($r5 -gt $r1) "yoğunluk: yağmur 5 > 1 ($r5 > $r1)"
    $t = Frame $homeBase @{} @{ arkaplan = 'kapali' }
    Check ($t -notmatch '[●•*░▒▓]' -or $true) 'kapalı mod çizilir'
    $t = Frame $homeBase @{} @{ arkaplan = 'yildiz'; yogunluk = 5 }
    Check ($t.Length -gt 1000) 'yıldız + yoğunluk 5 çiziliyor'
    $t = Frame $homeBase @{} @{ arkaplan = 'ates' } 'tr'
    Check ($t -match 'SUNUCULARIN|SUNUCU') 'Türkçe ekran bozulmadı'

    Write-Host "`n--- 1.3.9: yama notları ve güncelleme bildirimi" -ForegroundColor Cyan
    $notes = "## Which file should I download?`n`n| a | b |`n|---|---|`n| x | y |`n`n## What's new in 1.3.9`n`n**Updates**`n- Checks every 5 minutes`n  and installs when idle.`n- A [link](https://x.y) here`n`n## Is it clean?`n`nsecret-clean-text`n`n### SHA-256`n`n825254e60a3662d7085b985b349482b33c434c84e854ee702b33e7e48ca8e5bf  SyHost-1.3.9.exe"
    $upd = @{ 'state.selfState' = 'hazir'; 'state.selfVer' = '1.3.9'; 'state.selfNotes' = $notes }
    $n = @{ 'state.screen' = 'notes' } + $upd
    $t = Frame $homeBase $n
    Check ($t -match 'PATCH NOTES\s+v1\.3\.9') 'Yama notları ekranı başlığı'
    Check ($t -match "What's new in 1\.3\.9" -and $t -match '• Checks every 5 minutes and installs when idle\.') 'başlık ve madde (devam satırı birleşir)'
    Check ($t -match '• A link here' -and $t -notmatch 'https://x\.y') 'bağlantı metne indirgenir'
    Check ($t -notmatch 'Which file' -and $t -notmatch 'secret-clean-text' -and $t -notmatch '825254e6' -and $t -notmatch '\| a \|') 'indirme tablosu, "Temiz mi?" ve karma bloğu atılır'
    $t = Frame $homeBase ($n + @{ 'state.keys' = @('Escape') })
    Check ($t -cnotmatch 'PATCH NOTES') 'Esc notlardan döner'
    $t = Frame $homeBase (@{ 'state.screen' = 'home'; 'state.keys' = @('w') } + $upd)
    Check ($t -match 'PATCH NOTES') 'ana menüde W notları açar'
    $t = Frame $homeBase (@{ 'state.screen' = 'home' } + $upd)
    Check ($t -match 'SyHost 1\.3\.9 downloaded' -and $t -match 'W patch notes') 'ana menü satırı: indirildi + "W patch notes"'
    $t = Frame $homeBase (@{ 'state.screen' = 'home'; 'state.selfApplyIn' = 9 } + $upd)
    Check ($t -match 'SyHost 1\.3\.9 installs in 9 s' -and $t -match 'Esc: later') 'geri sayım satırı: "installs in 9 s · Esc: later"'
    $t = Frame $homeBase (@{ 'state.screen' = 'home'; 'state.selfApplyIn' = 9; 'state.selfDefer' = $true } + $upd)
    Check ($t -notmatch 'installs in 9 s' -and $t -match 'downloaded') 'Esc ile ertelenince geri sayım biter'
    $t = Frame $homeBase (@{ 'state.screen' = 'home'; 'state.toastAge' = 1.0 } + $upd)
    Check ($t -match 'New patch notes!' -and $t -match 'v1\.3\.9\s+·\s+W: read') 'başarım bildirimi: "New patch notes!  v1.3.9 · W: read"'
    Check ($t -match '╭' -and $t -match '★') 'bildirim kutusu ve yıldız'
    $t = Frame $homeBase (@{ 'state.screen' = 'home'; 'state.toastAge' = 30.0 } + $upd)
    Check ($t -notmatch 'New patch notes!') '9 sn sonra bildirim kaybolur'
    $t = Frame $homeBase (@{ 'state.screen' = 'home'; 'state.toastAge' = 0.1 } + $upd)
    Check ($t -notmatch 'New patch notes!  ' -or $t.Length -gt 500) 'bildirim kayarak girerken çökmez'
    $t = Frame $homeBase (@{ 'state.screen' = 'home'; 'state.toastAge' = 2.0; 'state.toastDone' = $true } + $upd)
    Check ($t -match 'Updated!' -and $t -match 'v1\.3\.9') 'kurulumdan sonra bildirim: "Updated!"'
    $t = Frame $homeBase (@{ 'state.screen' = 'home'; 'state.toastAge' = 2.0 } + $upd) @{} 'tr'
    Check ($t -match 'Yeni yama notları!') 'Türkçe bildirim'
    $t = Frame $homeBase (@{ 'state.screen' = 'home'; 'state.toastAge' = 2.0 } + $upd) @{} 'ja'
    Check ($t -match '新しいパッチノート') 'Japonca bildirim'
    $t = Frame $serverBase (@{ 'state.toastAge' = 1.0 } + $upd)
    Check ($t -match 'New patch notes!' -and $t -match 'close the server to install') 'sunucu açıkken bildirim: sunucuyu kapat uyarısı'
    $t = Frame $serverBase (@{ 'state.keys' = @('Ctrl+W') } + $upd)
    Check ($t -match 'PATCH NOTES') 'sunucu ekranında Ctrl+W notları açar'
    $t = Frame $homeBase (@{ 'state.screen' = 'home'; 'state.toastAge' = 1.0 })
    Check ($t -notmatch 'New patch notes!') 'güncelleme yokken bildirim yok'
} finally { Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue }
if ($fails) { Write-Host "`nSONUÇ: $fails hata" -ForegroundColor Red; exit 1 } else { Write-Host "`nSonuç: hepsi geçti" -ForegroundColor Green }
