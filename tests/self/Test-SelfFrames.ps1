# =====================================================================
#  SyHost - Modern'e özel ekranların kare denetimi (güncelleme, eklentiler, MCP)
#  Terminal sürümünde karşılığı olmadığı için parity'ye girmez: SYHOST_SHOW_SELF=1 ile Modern'in tek karesi çizilir
#  ve beklenen metinler aranır. Taban: tests\parity\scenarios\set-sel12-en.json (Ayarlar ekranı).
#    tests\self\Test-SelfFrames.ps1 [-Exe <SyHost.exe>]
# =====================================================================
[CmdletBinding()] param([string]$Exe)
$ErrorActionPreference = 'Stop'
$Repo = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
if (-not $Exe) { $Exe = Join-Path $Repo 'dist\SyHost.exe' }
$work = Join-Path ([IO.Path]::GetTempPath()) ('syhost-self-' + [guid]::NewGuid().ToString('N')); New-Item -ItemType Directory $work | Out-Null
$base = Get-Content (Join-Path $Repo 'tests\parity\scenarios\set-sel12-en.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$fails = 0
function Check([bool]$ok, [string]$name, [string]$extra = '') { if ($ok) { Write-Host "  ok    $name" -ForegroundColor Green } else { Write-Host "  HATA  $name  $extra" -ForegroundColor Red; $script:fails++ } }
# Taban senaryoyu kopyalayıp durumu değiştirir, kareyi çizer, ANSI kodlarını atıp düz metin döndürür
function Frame([hashtable]$patch, [string]$lang = 'en', [switch]$Show = $true) {
    $sc = $base | ConvertTo-Json -Depth 20 | ConvertFrom-Json
    $sc.lang = $lang
    foreach ($k in $patch.Keys) {
        if ($k -like 'state.*') { $n = $k.Substring(6); if ($sc.state.PSObject.Properties[$n]) { $sc.state.$n = $patch[$k] } else { $sc.state | Add-Member -NotePropertyName $n -NotePropertyValue $patch[$k] } }
        else { $sc.$k = $patch[$k] }
    }
    $f = Join-Path $work ([guid]::NewGuid().ToString('N').Substring(0, 8)); $in = "$f.json"; $out = "$f.txt"
    [IO.File]::WriteAllText($in, ($sc | ConvertTo-Json -Depth 20), (New-Object Text.UTF8Encoding $false))
    $rootDir = Join-Path $work ("root-" + $lang); New-Item -ItemType Directory "$rootDir\Data" -Force | Out-Null
    [IO.File]::WriteAllText("$rootDir\Data\ayarlar.json", ("{""dil"":""$lang"",""kurulumTamam"":true}"), (New-Object Text.UTF8Encoding $false))
    [IO.File]::WriteAllText("$rootDir\Data\sunucular.json", "[]", (New-Object Text.UTF8Encoding $false))
    $env:SYHOST_SHOW_SELF = $(if ($Show) { '1' } else { '0' })
    & $Exe --frame $in $out --root $rootDir | Out-Null
    Remove-Item Env:\SYHOST_SHOW_SELF
    ([IO.File]::ReadAllText($out) -replace ([string][char]27 + '\[[0-9;]*[A-Za-z]'), '')
}
try {
    $env:DOTNET_ROOT = $(if ($env:DOTNET_ROOT) { $env:DOTNET_ROOT } else { Join-Path $env:LOCALAPPDATA 'Microsoft\dotnet' })
    Write-Host "`n--- Güncelleme: Ayarlar satırı" -ForegroundColor Cyan
    $t = Frame @{ 'state.settings' = @{ sel = 11 } }
    Check ($t -match 'Updates\s+automatic') 'satır görünür, varsayılan "automatic"'
    Check ($t -match 'SyHost checks GitHub') 'açıklama kartı görünür'
    $t = Frame @{ 'state.settings' = @{ sel = 11 }; 'state.selfState' = 'hazir'; 'state.selfVer' = '1.3.0' }
    Check ($t -match '▲ 1\.3\.0 ready') 'hazır: "▲ 1.3.0 ready"'
    $t = Frame @{ 'state.settings' = @{ sel = 11 }; 'state.selfState' = 'hata' }
    Check ($t -match 'could not check') 'hata durumu'
    $t = Frame @{ 'state.settings' = @{ sel = 11 } } 'tr'
    Check ($t -match 'Güncelleme\s+otomatik') 'Türkçe'
    $t = Frame @{ 'state.settings' = @{ sel = 11 } } 'ja'
    Check ($t -match 'アップデート\s+自動') 'Japonca'
    Write-Host "`n--- Güncelleme: kare testinde (parity) gizli" -ForegroundColor Cyan
    $t = Frame @{ 'state.settings' = @{ sel = 11 } } 'en' -Show:$false
    Check ($t -notmatch 'Updates\s+automatic') 'SYHOST_SHOW_SELF olmadan satır yok'
    Write-Host "`n--- Profil: Java belleğini temizle satırı" -ForegroundColor Cyan
    $prof = Get-Content (Join-Path $Repo 'tests\parity\scenarios\p12-profile-ramgeri-en.json') -Raw -Encoding UTF8 | ConvertFrom-Json
    $pf = @{ field = 22; gcPct = 80 }
    $sc0 = $base; $base = $prof
    try {
        $prof.state.keys = @(); $prof.state.profile | Add-Member -NotePropertyName field -NotePropertyValue 22 -Force; $prof.state.profile | Add-Member -NotePropertyName gcPct -NotePropertyValue 80 -Force
        $t = Frame @{}
        Check ($t -match 'Clean Java memory\s+at 80%') 'satır görünür: "at 80%"'
        Check ($t -match 'When the server') 'açıklama görünür'
        $prof.state.profile.gcPct = 0
        $t = Frame @{}
        Check ($t -match 'Clean Java memory\s+OFF') 'kapalı'
        $t = Frame @{} 'en' -Show:$false
        Check ($t -notmatch 'Clean Java memory') 'kare testinde (parity) gizli'
    } finally { $base = $sc0 }
    Write-Host "`n--- Eklentiler ekranı" -ForegroundColor Cyan
    $pl = @{ 'state.screen' = 'plugins' }
    $t = Frame $pl
    Check ($t -match 'PLUGINS') 'başlık'
    Check ($t -match '\[● Official 1\] \[● Community 0\]') 'süzgeç çubuğu: Resmî 1, Topluluk 0, ikisi de açık'
    Check ($t -match 'FRS\s+veyselpavyoncuoglu\s+\[Official\]\s+v2\.2\s+not set up') 'FRS satırı: resmî, v2.2, kurulu değil'
    Check ($t -match 'administrator permission') 'FRS: yönetici izni uyarısı'
    Check ($t -match 'shrink a server') 'FRS: Java belleğini küçültmediği açıkça yazılı'
    $t = Frame ($pl + @{ 'state.plugMask' = 2 })
    Check ($t -match '\[○ Official 1\] \[● Community 0\]' -and $t -match 'No plugins in this filter') 'yalnızca Topluluk açık: boş liste ve yönlendirme'
    $t = Frame ($pl + @{ 'state.plugTag' = 3 })
    Check ($t -match 'Tag ‹ Backup ›' -and $t -match 'No plugins in this filter') 'etiket süzgeci (Yedek): FRS görünmez'
    $t = Frame ($pl + @{ 'state.plugMode' = 'sor'; 'state.plugRepo' = 'acme/tool' })
    Check ($t -match 'COMMUNITY PLUGIN: the SyHost team has not reviewed this') 'topluluk onayı: inceleme yapılmadığı uyarısı'
    Check ($t -match 'acme' -and $t -match 'aaaaaaaaaaaaaaaa') 'topluluk onayı: yayıncı ve SHA-256 gösteriliyor'
    $t = Frame ($pl + @{ 'state.plugMode' = 'ekle'; 'state.plugInput' = 'acme/to' })
    Check ($t -match 'github\.com/acme/to') 'depo yazma kutusu'
    $t = Frame $pl 'tr'
    Check ($t -match 'EKLENTİLER' -and $t -match '\[● Resmî 1\]') 'Türkçe'
    $t = Frame $pl 'ja'
    Check ($t -match 'プラグイン' -and $t -match '公式') 'Japonca'
    $t = Frame @{ 'state.screen' = 'home' }
    Check ($t -match 'E plugins') 'ana menü: "E plugins" tuşu görünür'
    $t = Frame @{ 'state.screen' = 'home' } 'en' -Show:$false
    Check ($t -notmatch 'E plugins') 'kare testinde (parity) ana menüde yok'
    Write-Host "`n--- MCP ekranı" -ForegroundColor Cyan
    $m = @{ 'state.screen' = 'mcp'; 'state.mcpOn' = $true }
    $t = Frame $m
    Check ($t -match 'MCP SERVER') 'başlık'
    Check ($t -match 'Status\s+● on\s+http://127\.0\.0\.1:13380/mcp') 'durum: açık ve adres'
    Check ($t -notmatch 'TESTTOKEN') 'token varsayılan olarak gizli'
    Check ($t -match '\[● Read \d+/\d+\] \[● Write \d+/\d+\] \[● Dangerous 0/\d+\]') 'katman çubuğu: Okuma ve Yazma tamamen açık, Tehlikeli 0 açık'
    Check ($t -match 'syhost_info\s+● on') 'araç listesi: açık araç'
    $t = Frame ($m + @{ 'state.mcpTierMask' = 4 })
    Check ($t -match 'force_stop_server\s+○ off' -and $t -notmatch 'list_servers') 'yalnızca Tehlikeli katman: varsayılan kapalı'
    $t = Frame ($m + @{ 'state.mcpShowToken' = $true })
    Check ($t -match 'TESTTOKEN-not-a-real-token') 'T ile token görünür'
    $t = Frame ($m + @{ 'state.mcpOff' = @('list_servers') })
    Check ($t -match 'list_servers\s+○ off') 'tek tek kapatılan araç "off"'
    $t = Frame @{ 'state.screen' = 'mcp' }
    Check ($t -match 'Status\s+○ off') 'kapalıyken durum: off'
    $t = Frame $m 'tr'
    Check ($t -match 'MCP SUNUCUSU' -and $t -match 'Okuma' -and $t -match 'Tehlikeli') 'Türkçe'
    $t = Frame $m 'ja'
    Check ($t -match 'MCP サーバー' -and $t -match '読み取り') 'Japonca'
    $t = Frame @{ 'state.screen' = 'home' }
    Check ($t -match 'M MCP') 'ana menü: "M MCP" tuşu görünür'
    Write-Host "`n--- Tuş akışları (senaryodaki tuşlar gerçek tuş işleyicisinden geçer)" -ForegroundColor Cyan
    $t = Frame ($pl + @{ 'state.keys' = @('Ctrl+D1') })
    Check ($t -match '\[○ Official 1\]' -and $t -match 'No plugins in this filter') 'Eklentiler: Ctrl+1 Resmî süzgecini kapatır'
    $t = Frame ($pl + @{ 'state.keys' = @('Tab') })
    Check ($t -match 'Tag ‹ RAM ›' -and $t -match 'FRS') 'Eklentiler: Tab etiketi RAM yapar, FRS görünür'
    $t = Frame ($pl + @{ 'state.keys' = @('Tab', 'Tab') })
    Check ($t -match 'Tag ‹ Mods ›' -and $t -match 'No plugins in this filter') 'Eklentiler: ikinci Tab (Mod): FRS görünmez'
    $t = Frame ($pl + @{ 'state.keys' = @('a', 'x', 'y') })
    Check ($t -cmatch 'ADD A COMMUNITY PLUGIN' -and $t -match 'github\.com/xy') 'Eklentiler: A ile depo kutusu açılır, yazılanlar görünür' ($t.Substring(0, [Math]::Min(700, $t.Length)))
    $t = Frame ($pl + @{ 'state.keys' = @('a', 'x', 'Escape') })
    Check ($t -cnotmatch 'ADD A COMMUNITY PLUGIN' -and $t -match 'FRS') 'Eklentiler: Esc ekleme kutusunu kapatır'
    $t = Frame ($pl + @{ 'state.keys' = @('Delete') })
    Check ($t -cnotmatch 'REMOVE') 'Eklentiler: kurulu olmayanı silme kutusu açılmaz'
    $mc = @{ 'state.screen' = 'mcp'; 'state.mcpOn' = $true }
    $t = Frame ($mc + @{ 'state.keys' = @('Spacebar') })
    Check ($t -match 'syhost_info\s+○ off' -and $t -match '\[● Read 12/13\]') 'MCP: Space seçili aracı kapatır, sayaç 12/13 olur'
    $t = Frame ($mc + @{ 'state.keys' = @('Ctrl+D3') })
    Check ($t -match '\[○ Dangerous 0/7\]' -and $t -notmatch 'force_stop_server') 'MCP: Ctrl+3 tehlikeli katmanı listeden gizler'
    $t = Frame ($mc + @{ 'state.mcpTierMask' = 4; 'state.keys' = @('Spacebar') })
    Check ($t -match 'force_stop_server\s+● on' -and $t -match 'Dangerous tool turned on: force_stop_server') 'MCP: tehlikeli araç açılınca açık uyarı çıkar'
    $t = Frame ($mc + @{ 'state.keys' = @('t') })
    Check ($t -match 'TESTTOKEN-not-a-real-token') 'MCP: T token''ı gösterir'
    $t = Frame ($mc + @{ 'state.keys' = @('t', 't') })
    Check ($t -notmatch 'TESTTOKEN') 'MCP: ikinci T gizler'
    $t = Frame ($mc + @{ 'state.keys' = @('s') })
    Check ($t -match 'Status\s+○ off') 'MCP: S sunucuyu kapatır (kare testinde gerçek bağlantı noktası açılmaz)'
    $t = Frame ($mc + @{ 'state.keys' = @('Escape') })
    Check ($t -match 'SERVERS|sunucu|server' -and $t -notmatch 'MCP SERVER') 'MCP: Esc ana menüye döner'
    $t = Frame @{ 'state.screen' = 'home'; 'state.keys' = @('e') }
    Check ($t -match 'PLUGINS') 'Ana menü: E eklentileri açar'
    $t = Frame @{ 'state.screen' = 'home'; 'state.keys' = @('m') }
    Check ($t -match 'MCP SERVER') 'Ana menü: M MCP ekranını açar'
    Write-Host "`n--- Güncelleme: ana menü satırı" -ForegroundColor Cyan
    $homeP = @{ 'state.screen' = 'home'; 'state.selfState' = 'hazir'; 'state.selfVer' = '1.3.0' }
    $t = Frame $homeP
    Check ($t -match 'SyHost 1\.3\.0 downloaded') 'hazır satırı'
    $t = Frame @{ 'state.screen' = 'home'; 'state.selfState' = 'var'; 'state.selfVer' = '1.3.0' }
    Check ($t -match 'SyHost 1\.3\.0 is out') 'çıktı satırı'
    $t = Frame @{ 'state.screen' = 'home'; 'state.selfState' = 'iniyor'; 'state.selfVer' = '1.3.0'; 'state.selfGot' = 42 }
    Check ($t -match 'Downloading SyHost 1\.3\.0\.\.\. 42%') 'iniyor satırı yüzdeyle'
}
finally { Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue }
if ($fails) { Write-Host "`nSONUÇ: $fails hata" -ForegroundColor Red; exit 1 } else { Write-Host "`nSonuç: hepsi geçti" -ForegroundColor Green }

