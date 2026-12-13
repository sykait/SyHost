# =====================================================================
#  SyHost - Modlu Minecraft sunucu merkezi (Terminal sürümü)
#  Modrinth paketlerinden (.mrpack) sunucu kurar, açar ve yönetir.
#
#  Yapımcı : sykait
#  Lisans  : LICENSE.md (kullanırsan kredi vermek zorunlu)
# =====================================================================
#  -Root      SyHost klasörü (Data ve Servers burada). Verilmezse uygulama klasörünün bir üstü.
#  -Exe       SyHost.exe'nin yolu (başlatıcı verir): kurulum, kısayollar ve yeniden açma bunu kullanır
#  -NoSplash  açılış animasyonunu atla (kurulumdan hemen sonra yeniden açılınca)
#  -TestFrame senaryo.json -TestOut kare.txt
#             test modu: senaryodaki durumu kurar, tek bir kareyi dosyaya yazar ve çıkar.
#             C# sürümüyle (SyHost.exe --frame) aynı biçim; tests\parity iki çıktıyı karşılaştırır.
param([string]$Root, [string]$Exe, [switch]$NoSplash, [string]$TestFrame, [string]$TestOut)
$ErrorActionPreference = 'Stop'
# Yolda % varsa başlatıcı yolları komut satırına yazmaz (conhost onları değiştirirdi), veri olarak ortam
# değişkenleriyle verir: buradan okunur ve hemen silinir (java ve playit gibi alt süreçlere geçmesin).
$LaunchedByEnv = (-not $Root) -and [bool]$env:SYHOST_LAUNCH_ROOT
if ($LaunchedByEnv) { $Root = $env:SYHOST_LAUNCH_ROOT; if (-not $Exe) { $Exe = $env:SYHOST_LAUNCH_EXE } }
Remove-Item Env:SYHOST_LAUNCH_ROOT, Env:SYHOST_LAUNCH_EXE -ErrorAction SilentlyContinue
$SrcDir  = Split-Path -Parent $MyInvocation.MyCommand.Path
# Uygulama dosyaları (src, config, fonts, icons). Kurulumda SyHost klasöründeki App klasörüdür.
$AppDir  = Split-Path -Parent $SrcDir
if (-not $Root) { $Root = Split-Path -Parent $AppDir }
$AppRoot = [IO.Path]::GetFullPath($Root)
# Ortam değişkenleriyle açıldıysa çalışma klasörü SyHost klasörü olsun (kurulum ekranında geçici App klasörüydü; C# ile aynı)
if ($LaunchedByEnv) { try { Set-Location -LiteralPath $AppRoot; [Environment]::CurrentDirectory = $AppRoot } catch {} }
# Testlerde pencere adı (ve tek kopya kilidi) değişebilir: açık olan gerçek SyHost'a dokunulmaz
$Title   = if ($env:SYHOST_TEST_TITLE) { $env:SYHOST_TEST_TITLE } else { 'SyHost' }
$Version = '1.3.5'
$VersionText = $Version
$Edition = 'Terminal'
# SyHost.exe (başlatıcı): kısayollar onu açar, kurulum onu kopyalar
$ExePath = if ($Exe) { [IO.Path]::GetFullPath($Exe) } else { Join-Path $AppRoot 'SyHost.exe' }

# Kullanıcı verileri (ayarlar, sunucu listesi, playit anahtarı) SyHost klasöründeki Data klasöründe durur.
# İki sürüm de aynı düzeni ve aynı dosyaları kullanır; biri bırakıp diğeri devam edebilir.
$Data = Join-Path $AppRoot 'Data'
# Data yoksa SyHost bu klasörde kurulu değil (ör. İndirilenler'den açıldı): ilk açılışın 1. aşaması, diske yazılmaz
# (yalnızca bir Data klasörü yetmez: SyHost'un ayar ya da sunucu listesi aranır; C#: Portable.IsInstalled)
$SetupMode = (-not $TestFrame) -and -not ([IO.File]::Exists([IO.Path]::Combine($Data, 'ayarlar.json')) -or [IO.File]::Exists([IO.Path]::Combine($Data, 'sunucular.json')))

# ---------- Tek kopya (test modunda atlanır: açık bir SyHost'a dokunmasın) ----------
# İki sürüm aynı kilidi kullanır: aynı anda yalnızca bir SyHost açık olabilir. Yardımcı koddan önce denetlenir:
# ikinci kopya hiçbir şey derlemez, var olan DLL'i yükleyip açık pencereyi öne getirir ve kapanır.
$MutexName = 'Local\SyHostSunucuMerkezi' + $(if ($Title -ceq 'SyHost') { '' } else { "-$Title" })
if (-not $TestFrame) {
    $created = $false
    $mutex = New-Object System.Threading.Mutex($true, $MutexName, [ref]$created)
    if (-not $created) {
        foreach ($d in (Join-Path $AppDir 'bin\SyHost.Core.dll'), (Join-Path $AppDir 'cache\SyHost.Core.dll')) {
            if (Test-Path -LiteralPath $d) { try { Add-Type -LiteralPath $d; [void][SyHost.Native]::FocusWindow($Title) } catch {}; break }
        }
        exit
    }
}

# ---------- Yardımcı kod (C#) ----------
# Başlatıcı (SyHost.exe) derlenmiş hâlini App\bin klasörüne koyar. Yalnızca geliştirirken (repodan çalışınca:
# -Exe ve App\version.txt yok; legacy\SyHost.bat ve tests\parity böyle açar) kaynaktan derlenip App\cache'e yazılır.
$CoreDll = Join-Path $AppDir 'bin\SyHost.Core.dll'
if (-not (Test-Path -LiteralPath $CoreDll)) {
    if ($Exe -or (Test-Path -LiteralPath (Join-Path $AppDir 'version.txt'))) {
        # Başlatıcının çıkardığı uygulamada DLL eksik: kaynaktan derlenmez. Başlatıcı bir sonraki açılışta App'i yeniler.
        throw "SyHost.Core.dll is missing: $CoreDll. Open SyHost.exe again to restore it."
    }
    $CoreSrc = @(Get-ChildItem -LiteralPath $SrcDir -Filter 'SyHost.*.cs' | Sort-Object Name)
    $CoreDll = Join-Path $AppDir 'cache\SyHost.Core.dll'
    $CoreNewest = ($CoreSrc | Sort-Object LastWriteTimeUtc -Descending | Select-Object -First 1).LastWriteTimeUtc
    if (-not (Test-Path -LiteralPath $CoreDll) -or $CoreNewest -gt (Get-Item -LiteralPath $CoreDll).LastWriteTimeUtc) {
        New-Item -ItemType Directory -Force (Split-Path $CoreDll) | Out-Null
        Write-Host 'Preparing SyHost...'
        Add-Type -Path @($CoreSrc | ForEach-Object { $_.FullName }) -ReferencedAssemblies System.Windows.Forms, System.Drawing, System.IO.Compression, System.IO.Compression.FileSystem -OutputAssembly $CoreDll -OutputType Library
    }
}
Add-Type -Path $CoreDll
Add-Type -AssemblyName Microsoft.VisualBasic
Add-Type -AssemblyName System.IO.Compression.FileSystem
[SyHost.Native]::DpiAware()
[SyHost.Net]::EnableTls12()

$Host.UI.RawUI.WindowTitle = $(if ($TestFrame) { "$Title test" } else { $Title })
[Console]::OutputEncoding = [Text.Encoding]::UTF8
[Console]::InputEncoding  = New-Object Text.UTF8Encoding $false
[Console]::TreatControlCAsInput = $true
try { (Get-Process -Id $PID).PriorityClass = 'High' } catch {}

# ---------- Dosyalar ----------
$DefaultCfgFile = Join-Path $AppDir 'config\default-settings.json'
$CfgFile      = Join-Path $Data 'ayarlar.json'
$ServersFile  = Join-Path $Data 'sunucular.json'
$WinFile      = Join-Path $Data 'pencere.json'
$ErrorLog     = Join-Path $Data 'hata.log'
$PlayitSecret = Join-Path $Data 'playit.toml'
$Utf8NoBom    = New-Object Text.UTF8Encoding $false

# Dil: en (varsayılan), tr, ja. Lang.Screens.ps1 üretilir (build\Sync-Lang.ps1).
. (Join-Path $SrcDir 'Lang.ps1')
. (Join-Path $SrcDir 'Lang.Screens.ps1')

# Metni dosyaya güvenle yaz: önce geçici dosya, sonra yerine koy (yarım dosya kalmasın). UTF-8, BOM'suz.
function Write-TextFile([string]$path, [string]$text) {
    $tmp = $path + '.tmp'
    [IO.File]::WriteAllText($tmp, $text, $Utf8NoBom)
    if ([IO.File]::Exists($path)) { try { [IO.File]::Replace($tmp, $path, $null); return } catch { [IO.File]::Copy($tmp, $path, $true); [IO.File]::Delete($tmp); return } }
    [IO.File]::Move($tmp, $path)
}

# ---------- Ayarlar ----------
# C# sürümündeki Settings sınıfıyla aynı varsayılanlar (dosyada olmayan alan bu değeri alır)
$CfgDefaults = [ordered]@{ dil = 'en'; sunucuKokKlasoru = 'Servers'; arkadasAdresi = ''; sesAdresi = ''; playitKullan = $false; maksOyuncu = 5; cokerseYenidenBaslat = $true; otomatikYedekSaat = 3; saklanacakYedek = 10; yaziTipiBoyutu = 16 }
# ozel: kullanıcının kendi ayarladığı paket (RAM, çekirdek, öncelik). (C#: App.State.cs PackKeys)
$PackKeys = @('dusuk', 'normal', 'yuksek', 'ozel')
# Özel pakette seçilebilen öncelikler (sırayla) ve paket ekranında düzenlenen satır: 0 RAM, 1 çekirdek, 2 öncelik
$PrioCycle = @('BelowNormal', 'Normal', 'AboveNormal', 'High')
$PackField = 0
function Read-DefaultSettings { Get-Content -LiteralPath $DefaultCfgFile -Raw -Encoding UTF8 | ConvertFrom-Json }

# sunucuKokKlasoru: boşsa SyHost klasöründeki Servers, göreliyse SyHost klasörüne göre
function Resolve-RootDir([string]$v) {
    $v = [Environment]::ExpandEnvironmentVariables([string]$v).Trim()
    if ($v.Length -eq 0) { return [IO.Path]::Combine($AppRoot, 'Servers') }
    if (-not [IO.Path]::IsPathRooted($v)) { return [IO.Path]::GetFullPath([IO.Path]::Combine($AppRoot, $v)) }
    $v
}
# SyHost klasörünün içindeki yol göreli ("Servers\Ad") yazılır, dışındaki mutlak kalır
function ConvertTo-StoredPath([string]$abs) {
    if ([string]::IsNullOrEmpty($abs)) { return $abs }
    try {
        $full = [IO.Path]::GetFullPath($abs).TrimEnd('\')
        $rootT = $AppRoot.TrimEnd('\')
        if ($full.StartsWith($rootT + '\', [StringComparison]::OrdinalIgnoreCase)) { return $full.Substring($rootT.Length + 1) }
        if ([string]::Equals($full, $rootT, [StringComparison]::OrdinalIgnoreCase)) { return '.' }
        return $full
    } catch { return $abs }
}
# Dosyadaki yolu mutlak yola çevir (göreliyse SyHost klasörüne göre)
function ConvertFrom-StoredPath([string]$stored) {
    if ([string]::IsNullOrEmpty($stored)) { return $stored }
    $v = [Environment]::ExpandEnvironmentVariables($stored)
    try { if ([IO.Path]::IsPathRooted($v)) { return $v }; return [IO.Path]::GetFullPath([IO.Path]::Combine($AppRoot, $v)) } catch { return $v }
}

function Load-Config {
    if ($SetupMode) {
        # Henüz kurulmadı: diske hiçbir şey yazma, Windows'un dilini öner
        $cfg = Read-DefaultSettings
        $cfg.dil = Get-UiLanguage
    } else {
        New-Item -ItemType Directory -Force -Path $Data | Out-Null
        if (-not (Test-Path -LiteralPath $CfgFile)) { Write-TextFile $CfgFile ([IO.File]::ReadAllText($DefaultCfgFile, [Text.Encoding]::UTF8)) }
        try {
            $cfg = Get-Content -LiteralPath $CfgFile -Raw -Encoding UTF8 | ConvertFrom-Json
            if ($cfg -isnot [System.Management.Automation.PSCustomObject]) { throw 'ayar dosyası bir nesne değil' }
        } catch {
            # Bozuk ayar dosyası: kenara al, varsayılanla devam et (veri kaybolmasın)
            try { Copy-Item -LiteralPath $CfgFile -Destination ($CfgFile + '.bozuk') -Force } catch {}
            $cfg = Read-DefaultSettings
        }
    }
    foreach ($k in $CfgDefaults.Keys) {
        if ($null -eq $cfg.PSObject.Properties[$k]) { $cfg | Add-Member -NotePropertyName $k -NotePropertyValue $CfgDefaults[$k] }
        elseif ($null -eq $cfg.$k -and $k -in 'arkadasAdresi', 'sesAdresi', 'dil', 'sunucuKokKlasoru') { $cfg.$k = $CfgDefaults[$k] }
    }
    # Elle bozulmuş sayı ve açık/kapalı alanları varsayılana döner (çökmesin; C# böyle bir dosyayı baştan varsayılanla açar)
    foreach ($k in 'maksOyuncu', 'otomatikYedekSaat', 'saklanacakYedek', 'yaziTipiBoyutu') {
        $v = $cfg.$k; $d = 0.0
        if ($v -is [bool] -or -not [double]::TryParse([string]$v, [Globalization.NumberStyles]::Float, [Globalization.CultureInfo]::InvariantCulture, [ref]$d)) { $cfg.$k = $CfgDefaults[$k] }
    }
    foreach ($k in 'playitKullan', 'cokerseYenidenBaslat') { if ($cfg.$k -isnot [bool]) { $cfg.$k = $CfgDefaults[$k] } }
    $cfg.sunucuKokKlasoru = Resolve-RootDir $cfg.sunucuKokKlasoru
    # Dil: en (varsayılan), tr, ja
    $script:LangCode = if (@($Languages.Keys) -ccontains [string]$cfg.dil) { [string]$cfg.dil } else { 'en' }   # C# Lang.Has gibi büyük-küçük harfe duyarlı ("TR" bilinmeyen dildir)
    # Eksik paket varsa varsayılandan tamamla
    $def = $null
    if ($null -eq $cfg.PSObject.Properties['paketler'] -or $null -eq $cfg.paketler) { $def = Read-DefaultSettings; $cfg | Add-Member -NotePropertyName paketler -NotePropertyValue $def.paketler -Force }
    $hadCustom = $null -ne $cfg.paketler.PSObject.Properties['ozel']
    foreach ($pk in 'dusuk', 'normal', 'yuksek') {
        if ($null -eq $cfg.paketler.PSObject.Properties[$pk]) { if (-not $def) { $def = Read-DefaultSettings }; $cfg.paketler | Add-Member -NotePropertyName $pk -NotePropertyValue $def.paketler.$pk }
    }
    $script:Cfg = $cfg
    # İlk açılışta paketleri bu bilgisayarın RAM'ine ve çekirdek sayısına göre ayarla
    if ($null -eq $cfg.PSObject.Properties['paketlerAyarlandi'] -or $null -eq $cfg.paketlerAyarlandi) {
        $totGb = [Math]::Floor((New-Object Microsoft.VisualBasic.Devices.ComputerInfo).TotalPhysicalMemory / 1GB)
        $thr = [Environment]::ProcessorCount
        function Clamp([double]$v, [int]$lo, [int]$hi) { [int][Math]::Max($lo, [Math]::Min($hi, [Math]::Round($v))) }
        $plan = @{ dusuk = @((Clamp ($totGb * 0.2) 3 8), 2, [Math]::Max(2, [int]($thr / 4))); normal = @((Clamp ($totGb * 0.33) 4 12), 4, [Math]::Max(2, [int]($thr / 2))); yuksek = @((Clamp ($totGb * 0.5) 5 20), 6, $thr) }
        foreach ($pk in 'dusuk', 'normal', 'yuksek') {   # hazır üç paket; ÖZEL aşağıda NORMAL'den başlar
            $mx = $plan[$pk][0]
            $cfg.paketler.$pk.ramMax = $mx
            $cfg.paketler.$pk.ramMin = [Math]::Max(2, $mx - $plan[$pk][1])
            $cfg.paketler.$pk.cekirdek = $plan[$pk][2]
        }
        $cfg | Add-Member -NotePropertyName paketlerAyarlandi -NotePropertyValue $true -Force
        if (-not $SetupMode) { Save-Config }
    }
    # Özel paket yoksa (eski ayar dosyası) NORMAL'in o anki değerleriyle başlar (C#: App.cs LoadConfig)
    if (-not $hadCustom) {
        $np = $cfg.paketler.normal
        $cfg.paketler | Add-Member -NotePropertyName ozel -NotePropertyValue ([pscustomobject][ordered]@{ ad = 'ÖZEL'; ramMin = $np.ramMin; ramMax = $np.ramMax; cekirdek = $np.cekirdek; oncelik = $np.oncelik; aciklama = 'Kendi ayarın: ↑ ↓ ile satırı seç, + - ile değiştir.' }) -Force
    }
    $script:Packs = $cfg.paketler
    $script:MaxPlayers = if ($cfg.maksOyuncu) { [int]$cfg.maksOyuncu } else { 5 }
    $script:Threads  = [Environment]::ProcessorCount
    $script:TotalRam = (New-Object Microsoft.VisualBasic.Devices.ComputerInfo).TotalPhysicalMemory
    $script:HasFriendAddr = [bool]$cfg.arkadasAdresi -and [bool]$cfg.playitKullan
}
# Ayarları kaydet. Sunucu kök klasörü SyHost klasörünün içindeyse göreli yazılır.
function Save-Config {
    $abs = $Cfg.sunucuKokKlasoru
    $Cfg.sunucuKokKlasoru = ConvertTo-StoredPath $abs
    try { Write-TextFile $CfgFile ($Cfg | ConvertTo-Json -Depth 6) } finally { $Cfg.sunucuKokKlasoru = $abs }
}

# Taşınabilir klasör: kurulum, eski verinin taşınması, kısayollar, klasör görünümü, yazı tipi (Portable.ps1)
. (Join-Path $SrcDir 'Portable.ps1')

# Kurulu klasöre yazılamıyorsa (ör. Program Files'a taşınmış) sessizce çökme, anlaşılır uyarı göster (C#: Program.cs).
# Diske ilk yazan Load-Config'ten önce; uyarı Windows'un dilinde.
if (-not $SetupMode -and -not $TestFrame -and -not (Test-CanWrite $Data)) {
    $LangCode = Get-UiLanguage
    Show-Alert (L "SyHost bu klasöre yazamıyor:`n{0}`n`nSyHost klasörünü içindekilerle birlikte (SyHost.exe, Servers ve Data) yazılabilir bir yere taşı (ör. {1}) ve SyHost.exe'yi oradan aç." $AppRoot (Get-DefaultRoot))
    exit 1
}

Load-Config
[void][SyHost.Native]::SetFont('Cascadia Mono', [int16]$(if ($Cfg.yaziTipiBoyutu) { $Cfg.yaziTipiBoyutu } else { 16 }))
$PackNameKey = @{ dusuk = 'DÜŞÜK'; normal = 'NORMAL'; yuksek = 'YÜKSEK'; ozel = 'ÖZEL' }
$PackDescKey = @{ dusuk = 'Ağır bir oyun oynarken. Sistemini en az yoran ayar.'; normal = 'Günlük kullanım. 2-5 kişi için en dengeli ayar.'; yuksek = 'Dev fabrikalar ve hızlı keşif için tam güç.'; ozel = 'Kendi ayarın: ↑ ↓ ile satırı seç, + - ile değiştir.' }
function PackName([string]$k) { L $PackNameKey[$k] }
# Öncelik adı: tabloda yoksa boş (C#: SrvPrioText / ViewPrio); eksik "oncelik" çizimi bozmasın
function PrioText($k) { if ($k -and $PrioTr.ContainsKey([string]$k)) { $PrioTr[[string]$k] } else { $null } }
function PackDesc([string]$k) { L $PackDescKey[$k] }
$FriendAddr = if ($HasFriendAddr) { $Cfg.arkadasAdresi } else { (L 'henüz yok') }

# ---------- Sunucu listesi ----------
# Dosyada SyHost klasörünün içindeki sunucular göreli ("Servers\Ad") durur; bellekte hep mutlak yoldur.
$Servers = New-Object System.Collections.Generic.List[object]
function Load-Servers {
    $script:Servers.Clear()
    if (-not (Test-Path -LiteralPath $ServersFile)) { return }
    try { $data = Get-Content -LiteralPath $ServersFile -Raw -Encoding UTF8 | ConvertFrom-Json }
    catch {
        # Bozuk liste: kenara al, boş listeyle devam et (veri kaybolmasın; C# LoadServers gibi)
        try { Copy-Item -LiteralPath $ServersFile -Destination ($ServersFile + '.bozuk') -Force } catch {}
        return
    }
    foreach ($sv in $data) {
        if ($sv -isnot [System.Management.Automation.PSCustomObject]) { continue }
        foreach ($f in 'paket', 'sonAcilis', 'sonBaslatmaSn', 'eklenme') { if ($null -eq $sv.PSObject.Properties[$f]) { $sv | Add-Member -NotePropertyName $f -NotePropertyValue $null -Force } }
        # Eksik metin alanları boş olsun (C#'ta null): elle düzenlenmiş bir listede ekran çizimi hata vermesin
        foreach ($f in 'id', 'ad', 'klasor', 'mc', 'loader', 'loaderSurum', 'baslat') { if ($null -eq $sv.PSObject.Properties[$f] -or $null -eq $sv.$f) { $sv | Add-Member -NotePropertyName $f -NotePropertyValue '' -Force } }
        if (-not $sv.paket) { $sv.paket = 'normal' }
        # Paket adı küçük harfle ("YUKSEK" yazılmış olsa da; C# da böyle)
        $pk = ([string]$sv.paket).ToLowerInvariant(); if ($PackKeys -ccontains $pk) { $sv.paket = $pk }
        $sv.klasor = ConvertFrom-StoredPath ([string]$sv.klasor)
        $script:Servers.Add($sv)
    }
}
function Save-Servers {
    $arr = @(foreach ($sv in $Servers) { $o = $sv.PSObject.Copy(); if ($null -ne $o.PSObject.Properties['klasor']) { $o.klasor = ConvertTo-StoredPath ([string]$sv.klasor) }; $o })
    $json = if ($arr.Count -eq 0) { '[]' } elseif ($arr.Count -eq 1) { '[' + ($arr[0] | ConvertTo-Json -Depth 5) + ']' } else { $arr | ConvertTo-Json -Depth 5 }
    Write-TextFile $ServersFile $json
}
if (-not $SetupMode) { Load-Servers }

# ---------- Java (kurulumda da kullanılır; C#: Core\Java.cs) ----------
# Java yoksa bilgisayara kurulmaz: Eclipse Temurin JRE, SyHost'un kendi klasörüne (Data\tools\java-N) indirilir.
# Fonksiyonlar Java.ps1'de (arka plan işleri de aynı dosyayı yükler); $DataDir'i yükleyen ayarlar.
$DataDir = $Data
. (Join-Path $SrcDir 'Java.ps1')

# ---------- Renkler ve metin ----------
$E = [char]27
function Rgb($cr, $cg, $cb) { "$E[38;2;${cr};${cg};${cb}m" }
$R = "$E[0m"; $Bo = "$E[1m"
$c = @{
    brass = (Rgb 239 55 66); copper = (Rgb 160 28 40); text = (Rgb 240 240 240); soft = (Rgb 165 165 170)
    dim = (Rgb 110 110 116); dark = (Rgb 58 58 64); green = (Rgb 120 220 140); yellow = (Rgb 255 135 135)
    red = (Rgb 255 70 80); cyan = (Rgb 255 255 255); blue = (Rgb 220 220 225); orange = (Rgb 220 60 70); violet = (Rgb 255 160 165)
}
$PackColor = @{ dusuk = (Rgb 235 235 235); normal = (Rgb 239 55 66); yuksek = (Rgb 255 30 45); ozel = (Rgb 255 140 150) }
$PrioTr = @{ Normal = (L 'Normal'); AboveNormal = (L 'Normal Üstü'); High = (L 'Yüksek'); BelowNormal = (L 'Düşük'); Idle = (L 'En Düşük') }
$LoaderName = @{ neoforge = 'NeoForge'; forge = 'Forge'; fabric = 'Fabric'; quilt = 'Quilt' }

$AnsiRx = [regex]"$E\[[0-9;?]*[A-Za-z]"
# Japonca/Çince gibi geniş karakterler ekranda iki sütun kaplar
$WideRx = [regex]'[ᄀ-ᅟ⺀-〾ぁ-㏿㐀-䶿一-鿿ꀀ-꓏가-힣豈-﫿︰-﹏＀-｠￠-￦]'
function CharW([char]$ch) { if ([int]$ch -ge 0x1100 -and $WideRx.IsMatch([string]$ch)) { 2 } else { 1 } }
function VLen([string]$str) { $plain = $AnsiRx.Replace($str, ''); $plain.Length + $WideRx.Matches($plain).Count }
function Cut([string]$str, [int]$w) {
    $sb = New-Object Text.StringBuilder; $n = 0; $i = 0
    while ($i -lt $str.Length -and $n -lt $w) {
        if ($str[$i] -eq $E) { $m = $AnsiRx.Match($str, $i); if ($m.Success -and $m.Index -eq $i) { [void]$sb.Append($m.Value); $i += $m.Length; continue } }
        $cw = CharW $str[$i]
        if ($n + $cw -gt $w) { break }
        [void]$sb.Append($str[$i]); $n += $cw; $i++
    }
    [void]$sb.Append($R)
    if ($n -lt $w) { [void]$sb.Append(' ' * ($w - $n)) }
    $sb.ToString()
}
function PadV([string]$str, [int]$w) {
    $l = VLen $str
    if ($l -lt $w) { return $str + $R + (' ' * ($w - $l)) }
    if ($l -gt $w) { return Cut $str $w }
    $str + $R
}
function WordWrap([string]$text, [int]$w) {
    if ($WideRx.IsMatch($text)) { return , (WordWrap-Wide $text $w) }
    $out = New-Object System.Collections.Generic.List[string]; $line = ''
    foreach ($word in ($text -split ' ')) {
        if ($line.Length -eq 0) { $line = $word } elseif (($line.Length + 1 + $word.Length) -le $w) { $line += ' ' + $word } else { $out.Add($line); $line = $word }
    }
    if ($line) { $out.Add($line) }
    , $out
}
# Geniş (Japonca vb.) karakter içeren metni ekran genişliğine göre böl: kelimeler boşluktan, geniş karakterler
# tek tek bölünebilir (Japoncada kelime arası boşluk yok); kapanış noktalaması satır başına düşmez. (C#: WordWrapWide)
$WideClosers = '、。，．）」』】〉》！？：；ー'
function WordWrap-Wide([string]$text, [int]$w) {
    $out = New-Object System.Collections.Generic.List[string]; $line = New-Object Text.StringBuilder; $lw = 0; $i = 0; $space = $false
    while ($i -lt $text.Length) {
        $ch = $text[$i]
        if ($ch -eq ' ') { $space = $true; $i++; continue }
        $s = $i
        if ((CharW $ch) -eq 2) { $i++; while ($i -lt $text.Length -and $WideClosers.IndexOf($text[$i]) -ge 0) { $i++ } }
        else { while ($i -lt $text.Length -and $text[$i] -ne ' ' -and (CharW $text[$i]) -eq 1) { $i++ } }
        $seg = $text.Substring($s, $i - $s)
        $sw = VLen $seg
        if ($lw -gt 0 -and $lw + $(if ($space) { 1 } else { 0 }) + $sw -gt $w) { $out.Add($line.ToString()); [void]$line.Clear(); $lw = 0 }
        elseif ($lw -gt 0 -and $space) { [void]$line.Append(' '); $lw++ }
        [void]$line.Append($seg); $lw += $sw; $space = $false
    }
    if ($lw -gt 0) { $out.Add($line.ToString()) }
    , $out
}
# Düz metni tam w sütuna sığdır: uzunsa kes (geniş karakter yarıda kalmaz), kısaysa boşlukla doldur (C#: FitV)
function Fit-V([string]$s, [int]$w) {
    $sb = New-Object Text.StringBuilder; $n = 0
    foreach ($ch in $s.ToCharArray()) { $cw = CharW $ch; if ($n + $cw -gt $w) { break }; [void]$sb.Append($ch); $n += $cw }
    [void]$sb.Append(' ', $w - $n); $sb.ToString()
}
# Düz metnin sondan en çok w sütunluk kısmı (yazılan komutun görünen yeri; C#: TailByWidth)
function Tail-ByWidth([string]$s, [int]$w) {
    $n = 0; $i = $s.Length
    while ($i -gt 0) { $cw = CharW $s[$i - 1]; if ($n + $cw -gt $w) { break }; $n += $cw; $i-- }
    $s.Substring($i)
}
# Düz metni en çok w sütunluk parçalara böl (geniş karakter 2 sütun; C#: SplitByWidth)
function Split-ByWidth([string]$s, [int]$w) {
    $out = New-Object System.Collections.Generic.List[string]; $sb = New-Object Text.StringBuilder; $n = 0
    foreach ($ch in $s.ToCharArray()) {
        $cw = CharW $ch
        if ($n + $cw -gt $w -and $n -gt 0) { $out.Add($sb.ToString()); [void]$sb.Clear(); $n = 0 }
        [void]$sb.Append($ch); $n += $cw
    }
    if ($sb.Length -gt 0) { $out.Add($sb.ToString()) }
    , $out
}
function Pill([string]$bg, [string]$fg, [string]$text) { "$E[48;2;${bg}m$E[38;2;${fg}m$E[1m $text $R" }
function Norm([string]$str) {
    $str = $str.ToLower([Globalization.CultureInfo]::GetCultureInfo('tr-TR'))
    $str.Replace('ı', 'i').Replace('ş', 's').Replace('ğ', 'g').Replace('ü', 'u').Replace('ö', 'o').Replace('ç', 'c')
}

# ---------- Animasyon araçları ----------
$Clock = [Diagnostics.Stopwatch]::StartNew()
function T { $Clock.Elapsed.TotalSeconds }
$SpinFrames = '⣾⣽⣻⢿⡿⣟⣯⣷'
function Spin([double]$speed = 12) { [string]$SpinFrames[[int]((T) * $speed) % $SpinFrames.Length] }
$PulseFrames = @('∙', '•', '◉', '⬤', '◉', '•')
function Pulse { [string]$PulseFrames[[int]((T) * 7) % $PulseFrames.Count] }

# Parıltı: metnin üzerinden ışık geçer
function Shimmer([string]$text, [int[]]$base, [int[]]$hi, [double]$speed = 16, [double]$width = 4) {
    $len = $text.Length
    if ($len -eq 0) { return '' }
    $center = (((T) * $speed) % ($len + 14)) - 7
    $sb = New-Object Text.StringBuilder
    for ($i = 0; $i -lt $len; $i++) {
        $k = [Math]::Max(0.0, 1.0 - [Math]::Abs($i - $center) / $width)
        $cr = [int]($base[0] + ($hi[0] - $base[0]) * $k); $cg = [int]($base[1] + ($hi[1] - $base[1]) * $k); $cb = [int]($base[2] + ($hi[2] - $base[2]) * $k)
        [void]$sb.Append("$E[38;2;$cr;$cg;${cb}m").Append($text[$i])
    }
    [void]$sb.Append($R); $sb.ToString()
}

$Verbs = @((L 'Dişliler hizalanıyor'), (L 'Çarklar yağlanıyor'), (L 'Pirinç parlatılıyor'), (L 'Redstone ısıtılıyor'), (L "Chunk'lar örülüyor"),
    (L "Creeper'lar sakinleştiriliyor"), (L 'Köylüler pazarlığa hazırlanıyor'), (L 'Elmaslar sayılıyor'), (L 'Su çarkı çevriliyor'),
    (L 'Biyomlar boyanıyor'), (L 'Ender incileri cilalanıyor'), (L 'Mekanik presler ayarlanıyor'), (L 'Trenler raya oturtuluyor'), (L 'Rüzgar değirmeni kuruluyor'))
function Verb { $Verbs[[int]((T) / 2.6) % $Verbs.Count] }

function BarP([double]$pct, [int]$w) {
    if ($pct -lt 0) { $pct = 0 }; if ($pct -gt 100) { $pct = 100 }
    $fill = [int][Math]::Round($pct / 100 * $w)
    $sb = New-Object Text.StringBuilder
    $head = [int]((T) * 14) % [Math]::Max(1, $w + 6)
    for ($i = 0; $i -lt $w; $i++) {
        if ($i -lt $fill) {
            $k = [Math]::Max(0.0, 1.0 - [Math]::Abs($i - $head) / 3.0)
            $cr = [int](200 + 55 * $k); $cg = [int](30 + 225 * $k); $cb = [int](42 + 213 * $k)
            [void]$sb.Append("$E[38;2;$cr;$cg;${cb}m▰")
        } else { [void]$sb.Append($c.dark + '▱') }
    }
    [void]$sb.Append($R); $sb.ToString()
}
function Bar([double]$f, [int]$w) {
    if ($f -lt 0) { $f = 0 }; if ($f -gt 1) { $f = 1 }
    $n = [int][Math]::Round($f * $w)
    $col = if ($f -lt 0.6) { $c.green } elseif ($f -lt 0.85) { $c.yellow } else { $c.red }
    $col + ([string][char]0x2588 * $n) + $c.dark + ([string][char]0x2591 * ($w - $n)) + $R
}

# ---------- Logo ----------
$Font = @{
    'S' = @('███████╗', '██╔════╝', '███████╗', '╚════██║', '███████║', '╚══════╝')
    'Y' = @('██╗   ██╗', '╚██╗ ██╔╝', ' ╚████╔╝ ', '  ╚██╔╝  ', '   ██║   ', '   ╚═╝   ')
    'H' = @('██╗  ██╗', '██║  ██║', '███████║', '██╔══██║', '██║  ██║', '╚═╝  ╚═╝')
    'O' = @(' ██████╗ ', '██╔═══██╗', '██║   ██║', '██║   ██║', '╚██████╔╝', ' ╚═════╝ ')
    'T' = @('████████╗', '╚══██╔══╝', '   ██║   ', '   ██║   ', '   ██║   ', '   ╚═╝   ')
}
$LogoPlain = 0..5 | ForEach-Object { $row = $_; ('SYHOST'.ToCharArray() | ForEach-Object { $Font[[string]$_][$row] }) -join '' }
$LogoW = $LogoPlain[0].Length

# Logo: kırmızı-beyaz dalga sürekli akar, ara ara parlar ve "glitch" yapar
$Rnd = New-Object Random
$GlitchUntil = 0.0; $GlitchNext = 4.0; $GlitchRows = @{}
function Render-Logo([double]$reveal = 1.0, [double]$shine = -100) {
    $rows = New-Object System.Collections.Generic.List[string]
    $now = T
    if ($now -gt $GlitchNext) { $script:GlitchUntil = $now + 0.18; $script:GlitchNext = $now + 3.5 + $Rnd.NextDouble() * 4; $script:GlitchRows = @{}; foreach ($gr in 0..5) { if ($Rnd.NextDouble() -lt 0.45) { $GlitchRows[$gr] = $Rnd.Next(-3, 4) } } }
    $glitch = $now -lt $GlitchUntil
    $edge = $reveal * ($LogoW + 4)
    for ($r0 = 0; $r0 -lt 6; $r0++) {
        $sb = New-Object Text.StringBuilder; $line = $LogoPlain[$r0]
        $shift = if ($glitch -and $GlitchRows.ContainsKey($r0)) { $GlitchRows[$r0] } else { 0 }
        if ($shift -gt 0) { [void]$sb.Append(' ' * $shift) }
        $startI = if ($shift -lt 0) { -$shift } else { 0 }
        for ($i = $startI; $i -lt $line.Length; $i++) {
            $ch = $line[$i]
            if ($ch -eq ' ' -or $i -gt $edge) { [void]$sb.Append(' '); continue }
            # akan dalga: 0..1
            $wave = ([Math]::Sin(($i / 7.0) - $now * 2.6 + $r0 * 0.35) + 1) / 2
            if ($ch -eq [char]0x2588) { $cr = 175 + 80 * $wave; $cg = 18 + 70 * [Math]::Pow($wave, 3); $cb = 30 + 70 * [Math]::Pow($wave, 3) }
            else { $cr = 70 + 40 * $wave; $cg = 14; $cb = 20 }
            $k = 0.0
            if ($edge - $i -lt 3 -and $reveal -lt 1) { $k = 1 - ($edge - $i) / 3 }
            $d = [Math]::Abs(($i - $r0 * 0.8) - $shine); if ($d -lt 5) { $k = [Math]::Max($k, 1 - $d / 5) }
            if ($glitch -and $GlitchRows.ContainsKey($r0)) { $k = [Math]::Max($k, 0.55) }
            $cr = [int]($cr + (255 - $cr) * $k); $cg = [int]($cg + (255 - $cg) * $k); $cb = [int]($cb + (255 - $cb) * $k)
            [void]$sb.Append("$E[38;2;$cr;$cg;${cb}m$ch")
        }
        [void]$sb.Append($R); $rows.Add($sb.ToString())
    }
    , $rows
}
function Logo-Shine { $p = (T) % 4.5; if ($p -lt 1.3) { return ($p / 1.3) * ($LogoW + 16) - 8 }; -100 }

# ---------- Durum ----------
$Screen = 'splash'            # splash | home | wizard | server
$SplashStart = 0.0
$HomeSel = 0; $HomeMode = 'list'; $HomeMsg = ''; $HomeMsgUntil = [DateTime]::MinValue
$WorldSizeCache = @{}; $ModCountCache = @{}
$Cur = $null
$S = $null
$Status = 'KAPALI'
$StatusLook = @{ KAPALI = @($c.red, (L 'KAPALI')); BASLIYOR = @($c.yellow, (L 'AÇILIYOR')); ACIK = @($c.green, (L 'AÇIK')); DURUYOR = @($c.orange, (L 'KAPANIYOR')) }
$StartTime = $null; $WasRunning = $false; $StopRequested = $false; $AfterStop = $null; $AutoRestartAt = $null; $StopSentAt = $null
$Players = New-Object 'System.Collections.Generic.SortedSet[string]' ([StringComparer]::OrdinalIgnoreCase)
$LoadedRamMax = 0; $RamPending = $false
$Log = New-Object System.Collections.Generic.List[object]
$Scroll = 0; $Mode = 'log'; $ActivePack = 'normal'; $PackSel = 1
$InputText = ''; $History = New-Object System.Collections.Generic.List[string]; $HistIdx = -1
# Öneriler (Tab), komutlar ekranının sayfası, sürpriz yazı tipi (C#: App.State.cs)
$SugSel = 0; $TabBase = $null; $TabLast = $null; $TabSel = 0; $CmdPage = 0
# Konsol süzgeci (1 Genel, 2 Uyarılar, 4 Hatalar; üçü açık başlar), hata paneli, sunucunun son önekli satırından doğan kayıt (C#: App.State.cs)
$FilterMask = 7; $ErrSel = 0; $ErrPrevMode = 'log'; $LastSrv = $null; $LastAdded = $null
# Boşken kapat (sunucu ayarı): sunucu ne zamandan beri boş, kapanmadan önceki uyarı verildi mi; pencere efektlerini en son ne zaman kapattık
$IdleSince = $null; $IdleWarned = $false; $LastGlass = [DateTime]::MinValue
$SugMax = 7; $SugBg = "$E[48;2;28;28;32m"
$Dirty = $true; $LastRender = [DateTime]::MinValue; $LastSize = ''; $WasVisible = $true; $HideTipShown = $false
$PrevFrame = @()
$RamNow = 0; $CpuNow = 0; $LastCpuMs = 0; $LastStat = Get-Date; $SysFree = 0; $LastSlow = [DateTime]::MinValue
$BackupStage = $null; $BackupTask = $null; $BackupDst = $null; $BackupSince = $null; $LastBackup = Get-Date
$Detail = $false; $ReplyUntil = [DateTime]::MinValue
$Stage = 0; $StopPhase = 0; $ClosingSince = $null; $ShutdownStopAt = $null; $FinishAt = $null; $AfterClose = 'home'
$ExpectedStart = 35; $ModCount = 0
$CrashTimes = New-Object System.Collections.Generic.List[datetime]
$Quit = $false
$RestartApp = $false
$Wiz = $null

# ---------- Yeni ekranlar: ilk açılış, ayarlar, kaldır (FirstRun.ps1, Settings.ps1, Uninstall.ps1) ----------
$NextAfterSplash = 'home'      # açılış animasyonundan sonra gidilecek ekran
$LaunchAfterExit = $null       # SyHost kapanınca açılacak SyHost.exe (kurulum ya da güncellemeden sonra)
$DeleteRootAfterExit = $false  # kaldır: SyHost kapanınca klasörü de sil
$FrMigrated = $null            # açılışta eski veriler kopyalandıysa: [pscustomobject]@{ Servers = <sayı>; Playit = <bool> }
$FrMovedTo = $null             # eski veriler daha önce başka bir SyHost klasörüne taşınmışsa o klasör
$Fr = $null                    # ilk açılış durumu (New-FirstRunState)
# Test modunda sabitlenen sistem bilgileri (C#: App.FirstRun.cs Test* alanları). $null: gerçek değer kullanılır.
$TestJava = $null; $TestJavaOwn = $null; $TestFontOk = $null; $TestPlayitReady = $null; $TestDryRun = $null
$TestShortcut = $null; $TestOsBuild = $null; $TestDefaultRoot = $null; $TestLegacyDir = $null

# ---------- Pencere modu ----------
$Win = [pscustomobject]@{ mod = 'buyuk'; buyukX = $null; buyukY = $null; kucukX = $null; kucukY = $null; ustte = $true }
if (-not $SetupMode -and (Test-Path -LiteralPath $WinFile)) { try { $w0 = Get-Content -LiteralPath $WinFile -Raw | ConvertFrom-Json; foreach ($pn in $w0.PSObject.Properties.Name) { $Win.$pn = $w0.$pn } } catch {} }
$UiMode = 'buyuk'
$BigSize = @(130, 42); $MiniSize = @(54, 15)

function Set-ConsoleSize([int]$w, [int]$h) {
    try {
        $max = $Host.UI.RawUI.MaxPhysicalWindowSize
        $w = [Math]::Min($w, $max.Width); $h = [Math]::Min($h, $max.Height)
        [Console]::SetWindowSize(1, 1); [Console]::SetBufferSize($w, $h); [Console]::SetWindowSize($w, $h)
    } catch {}
}
function Save-WinState {
    try {
        $rc = [SyHost.Native]::GetRect()
        if ([SyHost.Native]::Visible -and $rc[2] -gt 100) {
            if ($UiMode -eq 'kucuk') { $Win.kucukX = $rc[0]; $Win.kucukY = $rc[1] } else { $Win.buyukX = $rc[0]; $Win.buyukY = $rc[1] }
        }
        if ($Screen -eq 'server') { $Win.mod = $UiMode }
        if ($TestFrame -or $SetupMode) { return }   # kurulmadan önce diske bir şey yazılmaz (yandaki ilgisiz bir Data klasörüne de)
        Write-TextFile $WinFile ($Win | ConvertTo-Json)
    } catch {}
}
function Wait-WinRect {
    $prev = [SyHost.Native]::GetRect()
    for ($i = 0; $i -lt 20; $i++) {
        Start-Sleep -Milliseconds 40
        $cur2 = [SyHost.Native]::GetRect()
        if ($cur2[2] -eq $prev[2] -and $cur2[3] -eq $prev[3] -and $i -ge 2) { return , $cur2 }
        $prev = $cur2
    }
    , $prev
}
function Reset-Frame { $script:PrevFrame = @(); [Console]::Write("$E[2J"); $script:Dirty = $true }
# Pencerenin şu anki yerini (o anki moduna göre) hatırla; dosyaya yazmaz (C#: RecordWinPos)
function Record-WinPos {
    if ($TestFrame -or $SetupMode) { return }
    try {
        $rc = [SyHost.Native]::GetRect()
        if ([SyHost.Native]::Visible -and $rc[2] -gt 100) { if ($UiMode -eq 'kucuk') { $Win.kucukX = $rc[0]; $Win.kucukY = $rc[1] } else { $Win.buyukX = $rc[0]; $Win.buyukY = $rc[1] } }
    } catch {}
}
function Set-UiMode([string]$m, [switch]$NoSave) {
    # Ekran değişirken (-NoSave) de pencerenin o anki yeri hatırlansın: küçük mod en son bırakıldığı yere döner
    if ($m -ne $UiMode) { Record-WinPos }
    if (-not $NoSave) { Save-WinState }
    $script:UiMode = $m
    if ($m -eq 'kucuk') {
        if ($Mode -notin 'log', 'kapat', 'closing', 'hata', 'komutlar') { $script:Mode = 'log' }
        Set-ConsoleSize $MiniSize[0] $MiniSize[1]
        $rc = Wait-WinRect
        if ($Win.kucukX -ne $null -and [SyHost.Native]::OnAnyScreen($Win.kucukX, $Win.kucukY)) { [SyHost.Native]::MoveTo($Win.kucukX, $Win.kucukY) }
        else { $wa = [SyHost.Native]::WorkArea(); [SyHost.Native]::MoveTo($wa[0] + $wa[2] - $rc[2] - 12, $wa[1] + $wa[3] - $rc[3] - 12) }
        [SyHost.Native]::SetTopMost([bool]$Win.ustte)
    } else {
        [SyHost.Native]::SetTopMost($false)
        Set-ConsoleSize $BigSize[0] $BigSize[1]
        if ($Win.buyukX -ne $null -and [SyHost.Native]::OnAnyScreen($Win.buyukX, $Win.buyukY)) { [SyHost.Native]::MoveTo($Win.buyukX, $Win.buyukY) }
        else { $rc = Wait-WinRect; $wa = [SyHost.Native]::WorkArea(); [SyHost.Native]::MoveTo($wa[0] + [int](($wa[2] - $rc[2]) / 2), $wa[1] + [int](($wa[3] - $rc[3]) / 2)) }
    }
    Reset-Frame; $script:LastSize = ''
    if (-not $NoSave) { Save-WinState }
}

# Tuş basılı tutulunca art arda tetiklenmesin
$LastPress = @{}
function Allow([string]$key, [int]$ms = 1000) {
    $now = Get-Date
    if ($LastPress.ContainsKey($key) -and ($now - $LastPress[$key]).TotalMilliseconds -lt $ms) { return $false }
    $LastPress[$key] = $now
    $true
}
function Clear-KeyBuffer { try { while ([Console]::KeyAvailable) { [void][Console]::ReadKey($true) } } catch {} }
function Toggle-UiMode {
    if ($Screen -ne 'server') { return }
    if (-not (Allow 'mini' 1000)) { Clear-KeyBuffer; return }
    if (-not [SyHost.Native]::Visible) { [SyHost.Native]::Show() }
    if ($UiMode -eq 'kucuk') { Set-UiMode 'buyuk' } else { Set-UiMode 'kucuk' }
    Clear-KeyBuffer
    $script:LastPress['mini'] = Get-Date
}

# ---------- Konsol kaydı ----------
# Kayıt, şu anki süzgeçlerle konsolda görünür mü? (Genel / Uyarılar / Hatalar + F5) — C#: LogShows
function Test-LogShows($en) { [SyHost.ConsoleView]::Shows($FilterMask, [string]$en.K, [bool]$en.V, [bool]$Detail) }
# Uyarı ve hata sayısı (tekrarlar tek sayılır): @(uyarı, hata) — C#: CountProblems
function Get-ProblemCounts {
    $w = 0; $e = 0
    foreach ($en in $Log) { if ($en.K -ceq 'warn') { $w++ } elseif ($en.K -ceq 'error') { $e++ } }
    , @($w, $e)
}
# Hata panelindeki kayıtlar: uyarılar ve hatalar, yeniden eskiye — C#: ProblemEntries
function Get-ProblemEntries {
    $l = New-Object System.Collections.Generic.List[object]
    for ($i = $Log.Count - 1; $i -ge 0; $i--) { if ($Log[$i].K -ceq 'warn' -or $Log[$i].K -ceq 'error') { $l.Add($Log[$i]) } }
    , $l
}
# Eklenen kayıt $script:LastAdded'dadır (çıktıya bir şey vermez: çağıran işlevlerin çıktısı bozulmasın)
function Add-Log([string]$kind, [string]$msg, [string]$time, [bool]$vis = $true) {
    if (-not $time) { $time = (Get-Date).ToString('HH:mm:ss') }
    # Aynı uyarı/hata art arda gelirse yeni satır açma: sayacı artır (son 40 kayda bakılır)
    if ($kind -ceq 'warn' -or $kind -ceq 'error') {
        $seen = 0
        for ($i = $script:Log.Count - 1; $i -ge 0 -and $seen -lt 40; $i--, $seen++) {
            $p = $script:Log[$i]
            if ($p.K -ceq $kind -and $p.M -ceq $msg) { $p.N++; $p.T = $time; $script:LastAdded = $p; $script:Dirty = $true; return }
        }
    }
    $en = [pscustomobject]@{ T = $time; K = $kind; M = $msg; V = $vis; N = 1; D = $null }
    $script:Log.Add($en)
    $script:LastAdded = $en
    if ($script:Log.Count -gt 4000) { $script:Log.RemoveRange(0, 1000) }
    if ($script:Scroll -gt 0 -and (Test-LogShows $en)) { $script:Scroll++ }
    $script:Dirty = $true
}
# Dili sırayla değiştir (en → tr → ja), ayara kaydet ve SyHost'u yeni dille yeniden aç
function Switch-Language {
    $codes = @($Languages.Keys)
    $next = $codes[([Array]::IndexOf($codes, $LangCode) + 1) % $codes.Count]
    $Cfg.dil = $next
    Save-Config
    $script:RestartApp = $true; $script:Quit = $true
}
function Home-Msg([string]$msg) { $script:HomeMsg = $msg; $script:HomeMsgUntil = (Get-Date).AddSeconds(6); $script:Dirty = $true }

# ---------- Paketler ----------
function Get-Mask([int]$n) {
    if ($n -le 0 -or $n -ge $Threads) { $n = $Threads }
    $m = [long]0
    for ($i = $Threads - $n; $i -lt $Threads; $i++) { $m = $m -bor ([long]1 -shl $i) }
    $m
}
function Apply-PackLive {
    if (-not ($S -and $S.Running)) { return }
    $p = $Packs.$ActivePack
    try { $S.P.PriorityClass = [Diagnostics.ProcessPriorityClass]$p.oncelik } catch {}
    try { $S.P.ProcessorAffinity = [IntPtr](Get-Mask $p.cekirdek) } catch {}
}
# ---------- Özel paket (C#: App.Server.cs SetCustomPack, ChangeCustomPack) ----------
# RAM: 2 GB ile (bilgisayarın RAM'i - 2 GB) arası; en az RAM, diğer paketler gibi en çoktan 2 GB az (en az 2)
function CustomMaxRam { [Math]::Max(2, [int][Math]::Floor($TotalRam / 1GB) - 2) }
function CustomRamMin([int]$max) { [Math]::Min($max, [Math]::Max(2, $max - 2)) }
# "paket ozel <RAM> [çekirdek]": sayılar geçerliyse yazar ve kaydeder
function Set-CustomPack([string[]]$parts) {
    $p = $Packs.ozel; $maxRam = CustomMaxRam
    $ram = 0
    if (-not [int]::TryParse($parts[1], [Globalization.NumberStyles]::None, [Globalization.CultureInfo]::InvariantCulture, [ref]$ram) -or $ram -lt 2 -or $ram -gt $maxRam) { Add-Log warn (L 'RAM {0}-{1} GB arasında olmalı.' 2 $maxRam); return $false }
    $cores = [Math]::Min([int]$p.cekirdek, $Threads)
    if ($parts.Count -gt 2 -and (-not [int]::TryParse($parts[2], [Globalization.NumberStyles]::None, [Globalization.CultureInfo]::InvariantCulture, [ref]$cores) -or $cores -lt 1 -or $cores -gt $Threads)) { Add-Log warn (L 'Çekirdek {0}-{1} arasında olmalı.' 1 $Threads); return $false }
    $p.ramMax = $ram; $p.ramMin = CustomRamMin $ram; $p.cekirdek = $cores
    Save-Config
    $true
}
# Paket ekranında + / -: seçili satırı (RAM, çekirdek, öncelik) bir adım değiştirir. Enter ile uygulanır.
function Change-CustomPack([int]$d) {
    $p = $Packs.ozel
    if ($PackField -eq 0) { $p.ramMax = [Math]::Max(2, [Math]::Min((CustomMaxRam), [int]$p.ramMax + $d)); $p.ramMin = CustomRamMin $p.ramMax }
    elseif ($PackField -eq 1) { $p.cekirdek = [Math]::Max(1, [Math]::Min($Threads, [Math]::Min([int]$p.cekirdek, $Threads) + $d)) }
    else {
        $i = [Array]::IndexOf($PrioCycle, [string]$p.oncelik); if ($i -lt 0) { $i = 1 }
        $p.oncelik = $PrioCycle[[Math]::Max(0, [Math]::Min($PrioCycle.Count - 1, $i + $d))]
    }
    Save-Config
}
function Set-Pack([string]$name) {
    # "ozel 8 4": özel paket, 8 GB RAM, 4 çekirdek (sayılar isteğe bağlı; yalnızca özel pakette)
    $parts = @(([string]$name).Trim() -split '\s+')
    $n = Norm $parts[0]
    $key = switch -Regex ($n) { '^(dusuk|low|eco|1|低)$' { 'dusuk' } '^(normal|orta|2|標準)$' { 'normal' } '^(yuksek|high|max|3|高)$' { 'yuksek' } '^(ozel|custom|4|カスタム)$' { 'ozel' } default { $null } }
    if (-not $key -or ($parts.Count -gt 1 -and $key -ne 'ozel') -or $parts.Count -gt 3) { Add-Log warn (L "Böyle bir paket yok: '{0}'. Seçenekler: dusuk, normal, yuksek, ozel" $name); return }
    if ($parts.Count -gt 1 -and -not (Set-CustomPack $parts)) { return }
    $script:ActivePack = $key
    $script:PackSel = [Array]::IndexOf($PackKeys, $key)
    if ($Cur) { $Cur.paket = $key; Save-Servers }
    $p = $Packs.$key
    Apply-PackLive
    Add-Log ok ((L "Paket: {0}  ·  RAM {1}-{2} GB  ·  {3} çekirdek  ·  öncelik {4}") -f (PackName $key), $p.ramMin, $p.ramMax, [Math]::Min($p.cekirdek, $Threads), (PrioText $p.oncelik))
    if ($S -and $S.Running) {
        if ($p.ramMax -ne $LoadedRamMax) { $script:RamPending = $true; Add-Log panel (L "Çekirdek ve öncelik hemen uygulandı. RAM değişikliği için 'yeniden' yaz.") }
        else { $script:RamPending = $false }
    }
}

# ---------- playit (sadece SyHost açıkken) ----------
# playit 2.x: playitd.exe tünelleri çalıştırır. Data\tools\playit içine iner (FirstRun.ps1, arkadaş adımı);
# eski sürümün Program Files'taki kopyası da kullanılabilir. Yalnızca SyHost açıkken çalışır.
$PlayitToolDir = Join-Path $Data 'tools\playit'
$PlayitLegacyBin = 'C:\Program Files\playit_gg\bin'
$PlayitExe = $null
$Pl = $null
# Kendiliğinden yeniden başlatma sınırı: 10 dakikada en çok 3 açılış. Windows ya da bir güvenlik programı playit'i
# açtırmıyorsa (Win32 hatası) bu oturumda bir daha denenmez: her 10 saniyede yeniden denemek kapatılınca geri gelen
# gizli bir program gibi görünürdü. $PlayitHold: kaldır ekranı klasörü silecek, playit yeniden açılmasın.
# (C#: App.Server.cs PlayitMayRestart)
$PlayitStarts = New-Object System.Collections.Generic.List[DateTime]
$PlayitBlocked = $false
$PlayitHold = $false
# Win32: erişim reddedildi, virüs/istenmeyen yazılım, ilke engeli, akıllı uygulama denetimi ve itibar engelleri.
# Yalnızca bunlar playit'i bu oturumda durdurur; diğer hatalar geçicidir (sınır: 10 dakikada 3 başlatma).
# Kullanıcı Ayarlar'da playit'i onaylayınca (Devam, Yeniden bağla) yeniden denenir.
$PlayitBlockCodes = @(5, 225, 226, 786, 1260, 4551, 4556, 4557, 4558, 4580, 4582)
function PlayitMayRestart([DateTime]$now) {
    if ($PlayitBlocked -or $PlayitHold) { return $false }
    for ($i = $PlayitStarts.Count - 1; $i -ge 0; $i--) { if (($now - $PlayitStarts[$i]).TotalMinutes -gt 10) { $PlayitStarts.RemoveAt($i) } }
    $PlayitStarts.Count -lt 3
}
# Kullanıcı playit'i yeniden bağladı: sınır sıfırlanır
function PlayitResetBudget { $PlayitStarts.Clear(); $script:PlayitBlocked = $false }
function Start-Playit {
    if (-not $Cfg.playitKullan -or $PlayitHold) { return }
    if ($Pl -and $Pl.Running) { return }
    $script:PlayitExe = Find-PlayitDaemon
    # Program ya da anahtar yoksa playit'i bu oturum için kapat (ayar dosyadaki gibi kalır; program gelince yeniden denenir)
    if (-not $PlayitExe -or -not (Test-Path -LiteralPath $PlayitSecret)) { $script:HasFriendAddr = $false; return }
    $script:Pl = New-Object SyHost.Server
    $PlayitStarts.Add((Get-Date))
    try { $Pl.Start($PlayitExe, "--secret-path `"$PlayitSecret`" --socket-path \\.\pipe\syhost-playit --log-path `"$(Join-Path (Split-Path $PlayitSecret) 'playit.log')`"", (Split-Path $PlayitSecret)) }
    catch {
        $x = $_.Exception; while ($x -is [System.Management.Automation.MethodInvocationException] -and $null -ne $x.InnerException) { $x = $x.InnerException }
        if ($x -is [System.ComponentModel.Win32Exception] -and $PlayitBlockCodes -contains $x.NativeErrorCode) {
            $script:PlayitBlocked = $true
            Add-Log warn (L 'playit açılamadı: Windows ya da bir virüs tarayıcısı engelledi ({0}). Yeniden denemek için: F9 > Arkadaş bağlantısı (playit) > Devam.' $x.Message)
        }
    }
    [SyHost.CloseGuard]::Playit = $Pl
}
# Kapanmasını da bekle: hemen ardından klasör silinecekse playitd.exe ve playit.log serbest kalsın
function Stop-Playit { if ($Pl -and $Pl.Running) { try { $Pl.P.Kill(); [void]$Pl.P.WaitForExit(5000) } catch {} } }
function PlayitOn { [bool]($Pl -and $Pl.Running) }

# ---------- Sunucu kontrolü ----------
$JvmBase = '-XX:+UseG1GC -XX:+ParallelRefProcEnabled -XX:MaxGCPauseMillis=200 -XX:+UnlockExperimentalVMOptions -XX:+DisableExplicitGC -XX:G1ReservePercent=20 -XX:G1HeapWastePercent=5 -XX:G1MixedGCCountTarget=4 -XX:InitiatingHeapOccupancyPercent=15 -XX:G1MixedGCLiveThresholdPercent=90 -XX:G1RSetUpdatingPauseTimePercent=5 -XX:SurvivorRatio=32 -XX:+PerfDisableSharedMem -XX:MaxTenuringThreshold=1'

# [ ] joker sayılmasın diye -LiteralPath (ör. 'BetterMC[FORGE]' klasörü)
function Get-ModCount([string]$dir) { @(Get-ChildItem -LiteralPath (Join-Path $dir 'mods') -Filter *.jar -ErrorAction SilentlyContinue).Count }

function Ensure-VoiceHost {
    if (-not $Cfg.sesAdresi -or -not $Cfg.playitKullan) { return }
    $vp = Join-Path $Cur.klasor 'config\voicechat\voicechat-server.properties'
    if (-not (Test-Path -LiteralPath $vp)) { return }
    $txt = [IO.File]::ReadAllText($vp)
    if ($txt -match '(?m)^voice_host=(.*)$' -and $Matches[1].Trim() -ne $Cfg.sesAdresi) {
        $txt = [regex]::Replace($txt, '(?m)^voice_host=.*$', "voice_host=$($Cfg.sesAdresi)")
        [IO.File]::WriteAllText($vp, $txt, (New-Object Text.UTF8Encoding $false))
    }
}

# Çalışan başka sunucular: komut satırında "nogui" geçen java.exe. Hangisinin SyHost'un olduğunu Test-SyHostServer söyler:
# iki sürüm de (0.5.0 da) sunucuyu -Dsyhost=1 ile başlatır. 'zorla' yalnızca bunları kapatır, başka bir programın açtığı
# sunucuya dokunmaz. (C#: App.Server.cs OtherServerPids ve IsSyHostServer)
function Get-OtherServers { @(Get-CimInstance Win32_Process -Filter "Name='java.exe'" | Where-Object { $_.CommandLine -match 'nogui' }) }
function Test-SyHostServer([string]$cl) { [bool]$cl -and $cl.IndexOf('-Dsyhost=1', [StringComparison]::OrdinalIgnoreCase) -ge 0 }
# Süreci kapat: zaten kapanmışsa da kapatılmış sayılır ($null); kapatılamazsa hata metni döner (C#: CmdKillProcess)
function Stop-ServerProcess([int]$procId) {
    try { $p = [Diagnostics.Process]::GetProcessById($procId) } catch { return $null }
    try { $p.Kill(); $null }
    catch { $x = Get-InnerException $_.Exception; if ($x -is [InvalidOperationException]) { $null } else { $x.Message } }
    finally { $p.Dispose() }
}
function Start-Server {
    if ($S -and $S.Running) { Add-Log panel (L 'Sunucu zaten açık.'); return }
    $script:StopSentAt = $null   # önceki "stop"un 60 sn sayacı yeni sunucuyu öldürmesin
    if (-not (Test-Path -LiteralPath (Join-Path $Cur.klasor 'mods')) -and -not (Test-Path -LiteralPath $Cur.klasor)) { Add-Log error (L 'Sunucu klasörü bulunamadı: {0}  (taşındı ya da silindi)' $Cur.klasor); return }
    $other = @(Get-OtherServers)
    if ($other.Count) {
        # SyHost'un başlattığı bir sunucu 'zorla' ile kapatılabilir; başka bir programınki kullanıcı tarafından kapatılmalı
        $mine = @($other | Where-Object { Test-SyHostServer $_.CommandLine })
        if ($mine.Count) { Add-Log error ((L "Başka bir sunucu zaten çalışıyor (PID {0}). Önce onu kapat ya da 'zorla' yaz.") -f $mine[0].ProcessId) }
        else { Add-Log error (L 'Başka bir Minecraft sunucusu çalışıyor (PID {0}); onu SyHost başlatmadı. Önce onu kapat.' $other[0].ProcessId) }
        return
    }
    $java = Find-Java ([int]$Cur.java)
    if (-not $java) { Add-Log error (L 'Java {0} bulunamadı. Sunucuyu yeniden kurman gerekebilir.' $Cur.java); return }
    $eula = Join-Path $Cur.klasor 'eula.txt'
    if (-not (Test-Path -LiteralPath $eula) -or -not (Select-String -LiteralPath $eula -Pattern 'eula=true' -Quiet)) { Set-Content -LiteralPath $eula 'eula=true' -Encoding ASCII }
    Ensure-VoiceHost
    $p = $Packs.$ActivePack
    $gc = if ($p.ramMax -ge 12) { '-XX:G1NewSizePercent=40 -XX:G1MaxNewSizePercent=50 -XX:G1HeapRegionSize=16M' } else { '-XX:G1NewSizePercent=30 -XX:G1MaxNewSizePercent=40 -XX:G1HeapRegionSize=8M' }
    # Boşta RAM'i geri ver (varsayılan açık): başlangıç belleği küçülür, G1 boştaki yığını Windows'a geri verir
    $giveBack = ($Cur.ramGeri -ne $false)
    $xms = if ($giveBack) { [string][SyHost.RamAdvisor]::IdleXms([int]$p.ramMin) } else { [string]$p.ramMin }
    $idleFlags = if ($giveBack) { ' ' + [SyHost.RamAdvisor]::IdleFlags([int]$Cur.java) } else { '' }
    $jargs = "-Xms${xms}G -Xmx$($p.ramMax)G $JvmBase $gc$idleFlags -Dfile.encoding=UTF-8 -Dstdout.encoding=UTF-8 -Dstderr.encoding=UTF-8 -Dsyhost=1 $($Cur.baslat)"
    # RAM yetersizse (mod ve oyuncu sayısına göre) açılırken uyar; Uyarılar süzgecinde görünür
    $ramRec = [SyHost.RamAdvisor]::Recommend([int]$ModCount, [int](ShownMax))
    if ([SyHost.RamAdvisor]::Level([int]$p.ramMax, $ramRec) -eq 'low') { Add-Log warn (L 'RAM yetersiz olabilir: {0} mod ve {1} oyuncu için en az {2} GB önerilir, paket {3} GB. F3 ile paketi yükselt.' $ModCount (ShownMax) $ramRec $p.ramMax) }
    $script:S = New-Object SyHost.Server
    try { $S.Start($java, $jargs, $Cur.klasor) } catch { Add-Log error (L 'Sunucu başlatılamadı: {0}' $_.Exception.Message); return }
    [SyHost.CloseGuard]::Current = $S
    Apply-PackLive
    $script:Status = 'BASLIYOR'; $script:StartTime = Get-Date; $script:Players.Clear()
    $script:LoadedRamMax = $p.ramMax; $script:RamPending = $false; $script:StopRequested = $false; $script:AutoRestartAt = $null
    $script:LastCpuMs = 0; $script:WasRunning = $true; $script:Stage = 1; $script:StopPhase = 0
    $Cur.sonAcilis = (Get-Date).ToString('yyyy-MM-dd HH:mm'); Save-Servers
    Add-Log panel ((L "Sunucu başlatılıyor...  paket {0} · RAM {1}-{2} GB") -f (PackName $ActivePack), $p.ramMin, $p.ramMax)
}
function Stop-Server([string]$then) {
    if (-not ($S -and $S.Running)) {
        if ($then -eq 'close') { $script:FinishAt = (Get-Date).AddMilliseconds(700) } elseif ($then -eq 'restart') { Start-Server } else { Add-Log panel (L 'Sunucu zaten kapalı.') }
        return
    }
    $script:AfterStop = $then; $script:StopRequested = $true; $script:Status = 'DURUYOR'; $script:StopSentAt = Get-Date; $script:StopPhase = 1
    $S.Send('stop')
    Add-Log panel (L 'Sunucu durduruluyor, dünya kaydediliyor...')
}

function Start-Backup {
    if ($BackupStage) { Add-Log warn (L 'Zaten bir yedek alınıyor.'); return }
    $dir = Join-Path $Cur.klasor 'yedekler'
    New-Item -ItemType Directory -Force $dir | Out-Null
    $script:BackupDst = Join-Path $dir ("world-{0}.zip" -f (Get-Date -Format 'yyyy-MM-dd_HH-mm-ss'))
    $script:LastBackup = Get-Date
    if ($S -and $S.Running -and $Status -eq 'ACIK') {
        $S.Send('save-off'); $S.Send('save-all flush')
        $script:BackupStage = 'saving'; $script:BackupSince = Get-Date
        Add-Log panel (L 'Yedek: dünya diske kaydediliyor...')
    } else { Begin-Zip }
}
function Begin-Zip {
    if (-not (Test-Path -LiteralPath (Join-Path $Cur.klasor 'world'))) { Add-Log warn (L 'Yedeklenecek dünya henüz yok (sunucu bir kez açılınca oluşur).'); if ($S -and $S.Running) { $S.Send('save-on') }; $script:BackupStage = $null; return }
    $script:BackupTask = [SyHost.Backup]::ZipAsync((Join-Path $Cur.klasor 'world'), $BackupDst)
    $script:BackupStage = 'zipping'
    Add-Log panel (L 'Yedek: sıkıştırılıyor (oyun devam edebilir)...')
}
function Check-Backup {
    if ($BackupStage -eq 'saving' -and ((Get-Date) - $BackupSince).TotalSeconds -gt 40) { Begin-Zip }
    if ($BackupStage -eq 'zipping' -and $BackupTask.IsCompleted) {
        if ($S -and $S.Running) { $S.Send('save-on') }
        if ($BackupTask.IsFaulted) { Add-Log error ((L "Yedek alınamadı: ") + $BackupTask.Exception.InnerException.Message) }
        else {
            $mb = [Math]::Round((Get-Item -LiteralPath $BackupDst).Length / 1MB)
            Add-Log ok ((L "Yedek alındı: {0}  ({1} MB)") -f (Split-Path $BackupDst -Leaf), $mb)
            Refresh-FolderLook   # ilk yedekte açılan yedekler klasörü de simgesini ve adını alsın
            $keep = [int]$Cfg.saklanacakYedek
            if ($keep -gt 0) { Get-ChildItem -LiteralPath (Split-Path $BackupDst) -Filter 'world-*.zip' | Sort-Object Name -Descending | Select-Object -Skip $keep | ForEach-Object { Remove-Item -LiteralPath $_.FullName -Force -ErrorAction SilentlyContinue } }
        }
        $script:BackupStage = $null; $script:BackupTask = $null
    }
}

$LineRx = [regex]'^\[(\d\d:\d\d:\d\d)\] \[(.+?)/([A-Z]+)\] \[(.*?)\]: ?(.*)$'
$LineRx2 = [regex]'^\[(\d\d:\d\d:\d\d)\] \[(.+?)/([A-Z]+)\]: ?(.*)$'
function Add-ServerLine([string]$raw) {
    $raw = $AnsiRx.Replace($raw, '')
    $prefixed = $true
    $m = $LineRx.Match($raw)
    if ($m.Success) { $t = $m.Groups[1].Value; $lvl = $m.Groups[3].Value; $msg = $m.Groups[5].Value }
    else {
        $m2 = $LineRx2.Match($raw)
        if ($m2.Success) { $t = $m2.Groups[1].Value; $lvl = $m2.Groups[3].Value; $msg = $m2.Groups[4].Value }
        else { $t = $null; $lvl = if ($raw.StartsWith('[STDERR]')) { 'ERROR' } else { 'INFO' }; $msg = $raw; $prefixed = $false }
    }
    $kind = switch ($lvl) { 'WARN' { 'warn' } 'ERROR' { 'error' } 'FATAL' { 'error' } default { 'info' } }
    # Yığın izi satırları ("at ...", "Caused by: ...") ayrı hata sayılmaz: önceki hatanın ayrıntısına eklenir
    if ($prefixed) { $script:LastSrv = $null }
    else {
        $body = if ($msg.StartsWith('[STDERR]', [StringComparison]::Ordinal)) { $msg.Substring(8) } else { $msg }
        if ([SyHost.LogDoctor]::IsStackLine($body) -and $LastSrv -and ($LastSrv.K -ceq 'warn' -or $LastSrv.K -ceq 'error')) {
            $kind = 'info'
            if ($null -eq $LastSrv.D) { $LastSrv.D = New-Object System.Collections.Generic.List[string] }
            if ($LastSrv.D.Count -lt 60) { $LastSrv.D.Add($body.TrimEnd()) }
        }
    }

    if ($Status -eq 'BASLIYOR') {
        if ($Stage -lt 2) { $script:Stage = 2 }
        if ($msg -match '^Starting minecraft server version' -and $Stage -lt 3) { $script:Stage = 3 }
        elseif ($msg -match 'Preparing (level|start region|spawn)' -and $Stage -lt 4) { $script:Stage = 4 }
    }
    if ($msg -match '^Stopping the server') { $script:StopPhase = [Math]::Max($StopPhase, 1) }
    elseif ($msg -match 'Saving (worlds|chunks|players)') { $script:StopPhase = [Math]::Max($StopPhase, 2) }
    elseif ($msg -match 'All (dimensions|chunks) are saved') { $script:StopPhase = [Math]::Max($StopPhase, 3) }

    if ($msg -match '^Done \(([\d\.,]+)s\)!') {
        $script:Status = 'ACIK'
        if ($StartTime) { $script:ExpectedStart = [int][Math]::Ceiling(((Get-Date) - $StartTime).TotalSeconds); $Cur.sonBaslatmaSn = $ExpectedStart; Save-Servers }
        Add-Log info $msg $t $false
        if ($HasFriendAddr) { Add-Log ok ((L "Sunucu hazır! ({0} sn)  Arkadaşların şu adresle girebilir: {1}") -f $ExpectedStart, $FriendAddr) }
        else { Add-Log ok ((L "Sunucu hazır! ({0} sn)  Bu bilgisayardan 'localhost' ile girebilirsin.") -f $ExpectedStart) }
        [SyHost.Tray]::Balloon((L '{0} açık' $Cur.ad), (L 'Arkadaşların artık girebilir.'))
        return
    }
    if ($msg -match '^(\S{1,16}) joined the game$') { [void]$Players.Add($Matches[1]); $kind = 'join'; $msg = L '{0} oyuna katıldı' $Matches[1] }
    elseif ($msg -match '^(\S{1,16}) left the game$') { [void]$Players.Remove($Matches[1]); $kind = 'leave'; $msg = L '{0} oyundan ayrıldı' $Matches[1] }
    elseif ($msg -match '^<([^>]+)> (.*)$') { $kind = 'chat' }
    elseif ($msg -match 'There are (\d+) of a max of (\d+) players online:?\s*(.*)$') {
        $Players.Clear(); foreach ($n in ($Matches[3] -split ',\s*')) { if ($n.Trim()) { [void]$Players.Add($n.Trim()) } }
        $msg = (L 'Çevrimiçi: {0}/{1}' $Matches[1] $Matches[2]) + $(if ($Players.Count) { "  ·  " + ($Players -join ', ') } else { '' }); $kind = 'ok'
    }
    elseif ($msg -match '^Saved the game' -and $BackupStage -eq 'saving') { Add-Log info $msg $t $false; Begin-Zip; return }
    # Sunucu kendisi kapanıyor (oyun içinden /stop ya da konsola yazılan stop): çökme sayılmaz, yeniden başlatılmaz
    elseif ($msg -match '^Stopping the server') { $script:Status = 'DURUYOR'; $script:StopRequested = $true }
    $vis = ($kind -in 'join', 'leave', 'chat', 'ok') -or ($kind -eq 'error' -and $Status -eq 'ACIK') -or ((Get-Date) -lt $ReplyUntil)
    Add-Log $kind $msg $t $vis
    if ($prefixed) { $script:LastSrv = $LastAdded }
    elseif ($LastSrv -and ($kind -ceq 'warn' -or $kind -ceq 'error')) { $script:LastSrv = $LastAdded }   # önekli olmayan hata satırı (ör. [STDERR]): sonraki yığın izi ona eklenir
}

# ---------- Ekranlar arası geçiş ----------
function Enter-Server($srv) {
    $script:Cur = $srv
    $script:Log.Clear(); $script:Scroll = 0; $script:Mode = 'log'; $script:InputText = ''
    $script:ActivePack = if ($PackKeys -contains $srv.paket) { $srv.paket } else { 'normal' }
    $script:PackSel = [Array]::IndexOf($PackKeys, $ActivePack)
    $script:ExpectedStart = if ($srv.sonBaslatmaSn) { [Math]::Max(10, [int]$srv.sonBaslatmaSn) } else { 45 }
    $script:ModCount = Get-ModCount $srv.klasor
    $script:SrvMax = Read-MaxPlayers $srv.klasor
    $script:Status = 'KAPALI'; $script:WasRunning = $false; $script:Players.Clear(); $script:LastBackup = Get-Date
    $script:AutoRestartAt = $null; $script:StopSentAt = $null; $script:RamNow = 0; $script:CpuNow = 0; $script:Detail = $false
    $CrashTimes.Clear()
    $script:Screen = 'server'
    if ($Win.mod -eq 'kucuk' -and $UiMode -ne 'kucuk') { Set-UiMode 'kucuk' -NoSave } else { Reset-Frame }
    Add-Log panel (L '{0} açılıyor. Kapatmak için F10, nasıl kullanılır için F1.' $srv.ad)
    Start-Server
}
function Go-Home {
    $script:Screen = 'home'; $script:Mode = 'log'; $script:HomeMode = 'list'
    $script:S = $null; $script:Status = 'KAPALI'; $script:FinishAt = $null; $script:ShutdownStopAt = $null; $script:AutoRestartAt = $null; $script:StopSentAt = $null
    $CrashTimes.Clear()
    $ModCountCache.Clear(); $WorldSizeCache.Clear()
    if ($UiMode -eq 'kucuk') { Set-UiMode 'buyuk' -NoSave; $Win.mod = 'kucuk' } else { Reset-Frame }
}
function Begin-Shutdown([string]$after) {
    if ($Mode -eq 'closing') { return }
    $script:AfterClose = $after
    $script:Mode = 'closing'; $script:ClosingSince = Get-Date
    [SyHost.Native]::Show()
    if ($S -and $S.Running) {
        if ($Status -eq 'ACIK' -and $Players.Count) {
            $S.Send('say ' + (L 'Sunucu kapaniyor, dunya kaydediliyor. Gorusuruz!'))
            $script:ShutdownStopAt = (Get-Date).AddSeconds(3)
        } else { $script:ShutdownStopAt = Get-Date }
    } else { $script:ShutdownStopAt = $null; $script:FinishAt = (Get-Date).AddMilliseconds(700) }
    $script:Dirty = $true
}
function Hide-Panel {
    Record-WinPos   # geri getirilince aynı yerde açılsın
    [SyHost.Native]::Hide()
    if (-not $HideTipShown) { [SyHost.Tray]::Balloon((L 'SyHost gizlendi'), (L 'Sunucu çalışmaya devam ediyor. Geri getirmek için Ctrl+Alt+G ya da saat yanındaki simge.')); $script:HideTipShown = $true }
}

# ---------- Kurulum sihirbazı ----------
function Read-Pack([string]$path) {
    try {
        $zip = [IO.Compression.ZipFile]::OpenRead($path)
        try {
            $ie = $zip.GetEntry('modrinth.index.json')
            if (-not $ie) { throw (L 'Bu dosya bir Modrinth paketi (.mrpack) değil.') }
            $sr = New-Object IO.StreamReader($ie.Open()); $idx = $sr.ReadToEnd() | ConvertFrom-Json; $sr.Close()
            $deps = $idx.dependencies
            $loader = $null; $lv = $null
            foreach ($k in 'neoforge', 'forge', 'fabric-loader', 'quilt-loader') { if ($deps.PSObject.Properties.Name -contains $k) { $loader = ($k -replace '-loader', ''); $lv = $deps.$k; break } }
            if (-not $loader) { throw (L 'Paketin mod yükleyicisi anlaşılamadı.') }
            $saves = @($zip.Entries | Where-Object { $_.FullName -match '^overrides/saves/([^/]+)/level\.dat$' } | ForEach-Object { ($_.FullName -split '/')[2] } | Sort-Object -Unique)
            $srvFiles = @($idx.files | Where-Object { $_.env.server -ne 'unsupported' -and $_.path -like 'mods/*' })
            $modCount = $srvFiles.Count; $clientCount = @($idx.files | Where-Object { $_.env.server -eq 'unsupported' }).Count
            # Başka kaynaktan çevrilen paket (SyHost.Import.cs): modlar overrides içinde, sayılar indekste
            if ($null -ne $idx.syhost) { $modCount = [int]$idx.syhost.mods; $clientCount = [int]$idx.syhost.clientOnly }
            # Name hep metin: adı olmayan pakette sihirbaz Enter'da çökmesin (C#: Name ?? "")
            [pscustomobject]@{
                Path = $path; Name = [string]$idx.name; Version = $idx.versionId; Mc = $deps.minecraft; Loader = $loader; LoaderVer = $lv
                Java = (Get-JavaMajor $deps.minecraft); Mods = $modCount; ClientOnly = $clientCount; Imported = ($null -ne $idx.syhost)
                # Get-Item [ ] karakterlerini joker sayar ('Paket [1.21].mrpack' okunamazdı): .NET ile oku
                Saves = $saves; SizeMb = [Math]::Round((New-Object IO.FileInfo $path).Length / 1MB)
            }
        } finally { $zip.Dispose() }
    } catch {
        # .NET hatalarının asıl metni (C# sürümündeki gibi), 'Exception calling "OpenRead"...' sarmalı olmadan
        $ex = $_.Exception
        while ($ex -is [Management.Automation.ExtendedTypeSystemException] -and $ex.InnerException) { $ex = $ex.InnerException }
        throw $ex
    }
}

function Safe-FolderName([string]$name) {
    $n = ($name -replace '[\\/:*?"<>|]', '').Trim().TrimEnd('.')
    $n = $n -replace '\s+', ''
    if (-not $n) { $n = 'Sunucu' }
    # C# Path.Combine gibi: Join-Path takılı olmayan sürücüde hata verir, ekran çizilemezdi
    $root = [string]$Cfg.sunucuKokKlasoru
    $base = if (-not $root) { $n } elseif ($root.EndsWith('\') -or $root.EndsWith('/')) { $root + $n } else { $root + '\' + $n }
    $p = $base; $i = 2
    # Test-Path [ ] karakterlerini joker sayar: 'x[1]' klasörü varken boş sanılır, kurulum başka sunucunun klasörüne yazardı
    # SyHost klasörünün kendisi sunucu klasörü seçildiyse App (Terminal sürümünün uygulaması) adı kullanılmaz
    while ([IO.File]::Exists($p) -or [IO.Directory]::Exists($p) -or (Test-ReservedServerDir $p)) { $p = "$base-$i"; $i++ }
    $p
}
function Test-ReservedServerDir([string]$p) {
    try {
        $parent = [IO.Path]::GetDirectoryName([IO.Path]::GetFullPath($p)).TrimEnd('\')
        if (-not [string]::Equals($parent, $AppRoot.TrimEnd('\'), [StringComparison]::OrdinalIgnoreCase)) { return $false }
        [IO.Path]::GetFileName($p) -in 'App', 'App.new', 'App.old'
    } catch { $false }
}

# ---------- Kurulum: indirme ve yükleyici yardımcıları ----------
# Install.ps1 (arka plandaki kurulum işi InstallJob.ps1 ve paralel mod indirme InstallModJob.ps1 onu yükler)

# Sihirbazın arka plan kurulumu: InstallJob.ps1 (C# Core/Installer.cs Run)
# Kurulumun ekran metinleri: arka planda dil tablosu yok. Begin-Install InstallJob.ps1'deki L anahtarlarını çevirip verir.
$InstallTextKeys = @([regex]::Matches([IO.File]::ReadAllText((Join-Path $SrcDir 'InstallJob.ps1'), [Text.Encoding]::UTF8), "\bL '((?:[^']|'')*)'") | ForEach-Object { $_.Groups[1].Value.Replace("''", "'") } | Select-Object -Unique)

function Start-Wizard {
    # Önce kaynak seçilir (Modrinth paketi, CurseForge/Prism .zip, hazır klasör); sonra isim adımı başlar
    $script:Wiz = New-WizState 'kaynak' $null '' 0
    $script:Screen = 'wizard'
    Reset-Frame
}

# ---------- Kaynak seçimi (C#: App.Import.cs) ----------
$SourceCount = 4
$ImportTmpDir = Join-Path $Data 'tmp'
# Eski içe aktarma dosyalarını sil (yarım kalmış kurulumlardan): bir saatten eski olanlar
function Clean-ImportTemp {
    try {
        if (-not (Test-Path -LiteralPath $ImportTmpDir)) { return }
        foreach ($f in [IO.Directory]::GetFiles($ImportTmpDir, 'import-*.mrpack*')) { if (((Get-Date) - [IO.File]::GetLastWriteTime($f)).TotalHours -ge 1) { try { [IO.File]::Delete($f) } catch {} } }
    } catch {}
}
# Sihirbazdan çıkarken içe aktarmadan kalan geçici paketi sil
function Drop-Temp($w) {
    if (-not $w -or -not $w.TempPack) { return }
    try { [IO.File]::Delete([string]$w.TempPack) } catch {}
    $w.TempPack = $null
}
if (-not $TestFrame -and -not $SetupMode) { Clean-ImportTemp }   # yarım kalmış içe aktarmalardan kalan geçici paketler
function Render-Source([int]$W, [int]$H) {
    $rows = New-Object System.Collections.Generic.List[string]
    $wz = $Wiz
    $rows.Add('')
    $rows.Add('  ' + $Bo + $c.brass + (L 'YENİ SUNUCU KURULUMU') + $R)
    $rows.Add('')
    if ($wz.Step -eq 'ara') {
        $rows.Add((Rule (L "MODRINTH'TE ARA") $W))
        $rows.Add('')
        $rows.Add('  ' + $c.soft + (L 'Paket adını yaz:') + $R)
        $rows.Add('  ' + $c.brass + $Bo + '❯ ' + $R + $Bo + $c.text + $wz.Name + $R + $c.brass + '▌' + $R)
        if ($wz.Note) { $rows.Add(''); foreach ($l in (WordWrap $wz.Note ($W - 6))) { $rows.Add('  ' + $c.yellow + $l + $R) } }
        $rows.Add('')
        $rows.Add('  ' + (Key 'Enter' (L 'ara')) + (Key 'Esc' (L 'geri')))
    } elseif ($wz.Step -in 'arayor', 'indir') {
        $dl = ($wz.Step -eq 'indir')
        $rows.Add((Rule $(if ($dl) { L 'PAKET İNDİRİLİYOR' } else { L 'ARANIYOR' }) $W))
        $rows.Add('')
        $rows.Add('   ' + $c.brass + (Pulse) + $R + ' ' + (Shimmer ($(if ($dl) { L '{0} indiriliyor' $(if ($wz.Info) { $wz.Info.Name } else { $wz.Name }) } else { L "Modrinth'te aranıyor" }) + '…') @(110, 110, 120) @(255, 60, 70)))
    } elseif ($wz.Step -eq 'sonuc') {
        $rows.Add((Rule (L 'SONUÇLAR') $W ($c.dim + ' ' + $wz.Name + ' ' + $R)))
        $rows.Add('')
        for ($i = 0; $i -lt $wz.Hits.Count; $i++) {
            $sel = ($i -eq $wz.WorldSel)
            $hit = $wz.Hits[$i]
            $rows.Add('   ' + $(if ($sel) { $c.brass + $Bo + '❯ ' + $c.text } else { '  ' + $c.soft }) + $hit.Title + $R + $c.dim + '   ' + (L '{0} indirme' (Format-Count $hit.Downloads)) + $R)
            $rows.Add('       ' + $c.dim + ([string]$hit.Description).Replace("`n", ' ') + $R)
        }
        if ($wz.Hits.Count -eq 0) { $rows.Add('   ' + $c.dim + (L 'Bu aramada paket çıkmadı.') + $R) }
        if ($wz.Note) { $rows.Add(''); foreach ($l in (WordWrap $wz.Note ($W - 6))) { $rows.Add('  ' + $c.yellow + $l + $R) } }
        $rows.Add('')
        $rows.Add('  ' + (Key '↑↓' (L 'seç')) + (Key 'Enter' (L 'indir ve kur')) + (Key 'Esc' (L 'yeni arama')))
    } elseif ($wz.Step -eq 'hazirla') {
        $rows.Add((Rule (L 'PAKET HAZIRLANIYOR') $W))
        $rows.Add('')
        $rows.Add('   ' + $c.brass + (Pulse) + $R + ' ' + (Shimmer ((L 'Dosyalar okunuyor ve modlar ayıklanıyor') + '…') @(110, 110, 120) @(255, 60, 70)))
        $rows.Add('')
        $rows.Add('  ' + $c.dim + (L 'Büyük paketlerde bu bir dakikayı bulabilir. Sadece sunucuda çalışan modlar alınır.') + $R)
    } else {
        $rows.Add((Rule (L 'SUNUCUYU NEYLE KURALIM?') $W))
        $rows.Add('')
        $t = @((L 'Modrinth paketi (.mrpack)'), (L 'CurseForge, Prism ya da başka bir paket (.zip)'), (L 'Hazır sunucu klasörü'), (L "Modrinth'te ara"))
        $d = @((L "Modrinth'ten indirdiğin paket dosyası"), (L 'Modlarıyla birlikte dışa aktarılmış paket'), (L 'İçinde mods klasörü olan klasör: kendi sunucun ya da sunucu paketi'), (L 'Paketi uygulamadan arayıp seç, SyHost indirir'))
        for ($i = 0; $i -lt $SourceCount; $i++) {
            $sel = ($i -eq $wz.WorldSel)
            $rows.Add('   ' + $(if ($sel) { $c.brass + $Bo + '❯ ' + $c.text } else { '  ' + $c.soft }) + $t[$i] + $R)
            $rows.Add('       ' + $c.dim + $d[$i] + $R)
        }
        $rows.Add('')
        foreach ($l in (WordWrap (L "Paketin modları kendi içinde olmalı, SyHost CurseForge'dan mod indirmez. CurseForge'da profili modlarla birlikte dışa aktar.") ($W - 6))) { $rows.Add('  ' + $c.dim + $l + $R) }
        if ($wz.Note) { $rows.Add(''); foreach ($l in (WordWrap $wz.Note ($W - 6))) { $rows.Add('  ' + $c.yellow + $l + $R) } }
        $rows.Add('')
        $rows.Add('  ' + (Key '↑↓' (L 'seç')) + (Key 'Enter' (L 'devam')) + (Key 'Esc' (L 'geri')))
    }
    while ($rows.Count -lt $H) { $rows.Add('') }
    , $rows
}
function Handle-SourceKey([ConsoleKeyInfo]$k) {
    $w = $Wiz
    if ($w.Step -in 'hazirla', 'arayor', 'indir') { return }   # iş sürerken tuşlar beklenir
    if ($w.Step -eq 'ara') {
        switch ($k.Key) {
            'Enter' { if ($w.Name.Trim()) { Start-Search $w.Name.Trim() } else { $w.Note = (L 'Aranacak bir şey yaz.') }; return }
            'Escape' { $w.Step = 'kaynak'; $w.Note = $null; $w.WorldSel = 3; return }
            'Backspace' { if ($w.Name.Length) { $w.Name = $w.Name.Substring(0, $w.Name.Length - 1) }; return }
        }
        if ($k.KeyChar -and [int]$k.KeyChar -ge 32 -and $w.Name.Length -lt 60) { $w.Name += $k.KeyChar }
        return
    }
    if ($w.Step -eq 'sonuc') {
        $n = [Math]::Max(1, $w.Hits.Count)
        switch ($k.Key) {
            'UpArrow' { $w.WorldSel = ($w.WorldSel + $n - 1) % $n; $w.Note = $null; return }
            'DownArrow' { $w.WorldSel = ($w.WorldSel + 1) % $n; $w.Note = $null; return }
            'Enter' { if ($w.Hits.Count -gt 0) { Start-PackDownload $w.Hits[[Math]::Min($w.WorldSel, $w.Hits.Count - 1)] }; return }
            'Escape' { $w.Step = 'ara'; $w.Note = $null; return }
        }
        return
    }
    switch ($k.Key) {
        'UpArrow' { $w.WorldSel = ($w.WorldSel + $SourceCount - 1) % $SourceCount; $w.Note = $null }
        'DownArrow' { $w.WorldSel = ($w.WorldSel + 1) % $SourceCount; $w.Note = $null }
        'Enter' { Pick-Source $w.WorldSel }
        'Escape' { $script:Wiz = $null; $script:Screen = 'home'; Reset-Frame }
    }
}
function Pick-Source([int]$i) {
    $w = $Wiz
    if ($i -eq 3) { $w.Step = 'ara'; $w.Name = ''; $w.Note = $null; return }
    if ($TestFrame) { $w.Note = (L 'Dosya seçilmedi.'); return }   # test modunda pencere açılmaz
    if ($i -eq 0) { $path = [SyHost.Native]::PickFile((L 'Kurulacak modpack dosyasını seç (.mrpack)'), (L 'Modrinth paketi (*.mrpack)|*.mrpack')) }
    elseif ($i -eq 1) { $path = [SyHost.Native]::PickFile((L 'Kurulacak paketi seç (.zip)'), (L 'Paket (*.zip)|*.zip')) }
    else { $path = Pick-Folder (L 'İçinde mods klasörü olan sunucu klasörünü seç') $null }
    Reset-Frame
    if (-not $path) { $w.Note = (L 'Dosya seçilmedi.'); return }
    $w.Note = $null
    if ($i -eq 0) { Open-Pack $path $null } else { Start-Prepare $path }
}
# Hazır bir .mrpack'i okuyup sihirbazı isim adımından başlat
function Open-Pack([string]$path, $temp) {
    $w = $Wiz
    try { $info = Read-Pack $path } catch { $w.Note = (L 'Paket okunamadı: {0}' $_.Exception.Message); $w.Step = 'kaynak'; if ($temp) { try { [IO.File]::Delete([string]$temp) } catch {} }; return }
    if ($info.Loader -eq 'quilt') { $w.Note = (L 'Quilt paketleri henüz desteklenmiyor (NeoForge, Forge, Fabric destekleniyor).'); $w.Step = 'kaynak'; if ($temp) { try { [IO.File]::Delete([string]$temp) } catch {} }; return }
    $script:Wiz = New-WizState 'isim' $info ([string]$info.Name) 0
    $script:Wiz.TempPack = $temp
}
# Başka kaynağı (zip ya da klasör) arka planda geçici bir .mrpack'e çevir
function Start-Prepare([string]$src) {
    $w = $Wiz
    $dst = Join-Path $ImportTmpDir ('import-' + [Guid]::NewGuid().ToString('N') + '.mrpack')
    try { [void][IO.Directory]::CreateDirectory($ImportTmpDir) } catch {}
    $w.Target = $dst; $w.Note = $null; $w.StartedAt = Get-Date; $w.Step = 'hazirla'
    $ps = [powershell]::Create()
    [void]$ps.AddCommand((Join-Path $SrcDir 'SourceJob.ps1')).AddParameter('mode', 'prepare').AddParameter('a', $src).AddParameter('b', $dst)
    $w.PS = $ps; $w.Handle = $ps.BeginInvoke()
}
# Her karede: hazırlık, arama ya da indirme bittiyse sonucu işle
function Poll-Prepare {
    $w = $Wiz
    if (-not $w -or $w.Step -notin 'hazirla', 'arayor', 'indir' -or -not $w.Handle -or -not $w.Handle.IsCompleted) { return }
    $res = $null
    try { $res = $w.PS.EndInvoke($w.Handle) } catch { $res = @(, @($_.Exception.Message, $null, $null)) }
    $tmp = [string]$w.Target; $step = $w.Step
    $w.PS.Dispose(); $w.PS = $null; $w.Handle = $null; $w.Target = $null
    $pair = if ($res -and $res.Count) { $res[0] } else { @('?', $null, $null) }
    $key = $pair[0]; $arg = $pair[1]
    $msg = if ($key) { $(if ($null -ne $arg) { L $key $arg } else { L $key }) } else { $null }
    if ($step -eq 'arayor') {
        if ($msg) { $w.Step = 'ara'; $w.Note = $msg; return }
        $w.Hits = New-Object System.Collections.Generic.List[object]
        foreach ($h in $pair[2]) { $w.Hits.Add($h) }
        $w.Step = 'sonuc'; $w.WorldSel = 0; $w.Note = $null; return
    }
    if ($msg) {
        $w.Step = $(if ($step -eq 'indir') { 'sonuc' } else { 'kaynak' }); $w.Note = $msg
        if ($tmp) { try { [IO.File]::Delete($tmp) } catch {} }
        return
    }
    Open-Pack $tmp $tmp
}
# 1560000 -> "1.6M", 847000 -> "847K" (dile bağlı değil) — C#: FormatCount
function Format-Count($n) {
    $n = [long]$n; $inv = [Globalization.CultureInfo]::InvariantCulture
    if ($n -ge 1000000) { return ($n / 1000000.0).ToString('0.#', $inv) + 'M' }
    if ($n -ge 1000) { return ($n / 1000.0).ToString('0', $inv) + 'K' }
    $n.ToString($inv)
}
# Modrinth'te modpack ara (arka planda)
function Start-Search([string]$query) {
    $w = $Wiz
    $w.Note = $null; $w.Step = 'arayor'; $w.StartedAt = Get-Date; $w.Hits = New-Object System.Collections.Generic.List[object]
    $ps = [powershell]::Create()
    [void]$ps.AddCommand((Join-Path $SrcDir 'SourceJob.ps1')).AddParameter('mode', 'search').AddParameter('a', $query)
    $w.PS = $ps; $w.Handle = $ps.BeginInvoke()
}
# Seçilen paketin son sürümünü indir; bitince kurulum sihirbazı açılır
function Start-PackDownload($hit) {
    $w = $Wiz
    $dst = Join-Path $ImportTmpDir ('import-' + [Guid]::NewGuid().ToString('N') + '.mrpack')
    try { [void][IO.Directory]::CreateDirectory($ImportTmpDir) } catch {}
    $w.Target = $dst; $w.Note = $null; $w.Step = 'indir'; $w.StartedAt = Get-Date; $w.Info = [pscustomobject]@{ Name = [string]$hit.Title }
    $ps = [powershell]::Create()
    [void]$ps.AddCommand((Join-Path $SrcDir 'SourceJob.ps1')).AddParameter('mode', 'download').AddParameter('a', [string]$hit.Slug).AddParameter('b', $dst)
    $w.PS = $ps; $w.Handle = $ps.BeginInvoke()
}
function Wizard-WorldOptions {
    $opts = @()
    $i = 1
    foreach ($sv in $Wiz.Info.Saves) {
        $label = (L 'Paketteki kayıtlı dünyayla başla') + $(if ($Wiz.Info.Saves.Count -gt 1) { " ($i)" } else { '' })
        $opts += , @($label, [string]$sv)
        $i++
    }
    $opts += , @((L 'Yepyeni bir dünya oluştur'), '')
    # Kendi dünyan: klasördeki level.dat ya da .zip (seçilince adı görünür)
    $own = if (-not $Wiz.WorldSrc) { (L 'Kendi dünyamı seç (level.dat ya da .zip)') } else { (L 'Kendi dünyan: {0}' ([SyHost.PackTools]::WorldLabel($Wiz.WorldSrc))) }
    $opts += , @($own, '*kendi*')
    , $opts
}
# Kurulum adımlarının ekranda görünen adları (sırası InstallJob.ps1'deki adımlarla aynı)
function Get-InstallStepNames($info) {
    @((L 'Klasör hazırlanıyor'), (L 'Java {0} kontrol ediliyor' $info.Java), (L '{0} {1} kuruluyor' $LoaderName[$info.Loader] $info.LoaderVer), (L 'Modlar indiriliyor'), (L 'Ayar dosyaları kopyalanıyor'), (L 'Dünya hazırlanıyor'), (L 'Son ayarlar yapılıyor'))
}
# Seçilen seçenek "Yepyeni bir dünya oluştur" mu? (paketteki dünya ve kendi dünyan değil) — C#: WizNewWorld
function Wiz-NewWorld($w) { [string](Wizard-WorldOptions)[$w.WorldSel][1] -eq '' }
# Özet satırı: "tohum: 1234 · Düz · Zor · Yaratıcı · hardcore" — C#: WizWorldSummary
function Wiz-WorldSummary($o) {
    (L 'tohum: {0}' $(if ($o.Seed.Length -gt 0) { $o.Seed } else { (L 'rastgele') })) + ' · ' + (L ([SyHost.WorldOpts]::TypeNames[$o.Type])) + ' · ' + (L ([SyHost.WorldOpts]::DiffNames[$o.Diff])) + ' · ' + (L ([SyHost.WorldOpts]::ModeNames[$o.Mode])) + $(if ($o.Hard) { ' · hardcore' } else { '' })
}
function Begin-Install {
    $w = $Wiz
    $w.Target = Safe-FolderName $w.Name
    $worldName = [string](Wizard-WorldOptions)[$w.WorldSel][1]
    $worldOpts = $(if (Wiz-NewWorld $w) { $w.World.ToProps([string]$w.Info.Mc) } else { '' })   # yeni dünya: tohum, tür, zorluk, mod, hardcore
    if ($worldName -eq '*kendi*') { $worldName = '' } else { $w.WorldSrc = $null }
    $sync = New-InstallSync @(Get-InstallStepNames $w.Info)
    $w.PostBase = $sync.Steps.Count
    $sync.Steps = @($sync.Steps) + @(foreach ($n in [SyHost.PackTools]::PostStepKeys('kur', [bool]$w.WorldSrc, ($w.Shaders.Count + $w.Resources.Count) -gt 0)) { [hashtable]::Synchronized(@{ N = (L $n); S = 0 }) })
    Start-InstallJob $w $w.Info $w.Target $worldName $sync $worldOpts
}
function Check-Install {
    if ($Wiz -and $Wiz.Step -in 'hazirla', 'arayor', 'indir') { Poll-Prepare; return }
    if ($Wiz -and $Wiz.Mode -eq 'guncelle' -and $Wiz.Step -in 'ukontrol', 'uindir') { Poll-Update; return }
    if (-not $Wiz -or $Wiz.Step -ne 'kurulum') { return }
    if ($null -eq $Wiz.Post) {
    if (-not $Wiz.Sync.Done) {
        # InstallJob.ps1 hiç çalışamadıysa (yok, açılamadı ya da virüs tarayıcısı engelledi) "bitti" hiç gelmez:
        # kurulum ekranı sonsuza dek beklemesin, hata ekranı açılsın (C#'ta iş aynı süreçte çalışır)
        if ($null -eq $Wiz.Handle -or -not $Wiz.Handle.IsCompleted) { return }
        try { [void]$Wiz.PS.EndInvoke($Wiz.Handle) } catch {}
        $msg = Get-JobFailText $Wiz.PS
        $Wiz.Sync.Error = $(if ($msg) { $msg } else { Join-Path $SrcDir 'InstallJob.ps1' })
        $Wiz.Sync.Done = $true
    }
    try { $Wiz.PS.EndInvoke($Wiz.Handle) } catch {}
    try { $Wiz.PS.Dispose() } catch {}
    if ($Wiz.Sync.Error) { $Wiz.Step = 'hata'; return }
    # Kurulumdan sonra: kendi dünyan, shader / resource pack'ler, paket bilgisi (güncellemede: yedek ve yerleştirme)
    $Wiz.Sync.Detail = ''
    $Wiz.Post = [SyHost.PackTools]::StartPost((Get-PostArgs $Wiz))
    }
    for ($i = $Wiz.PostBase; $i -lt $Wiz.Sync.Steps.Count; $i++) {
        $pk = $i - $Wiz.PostBase
        $Wiz.Sync.Steps[$i].S = $(if ($pk -lt $Wiz.Post.Stage -or ($Wiz.Post.Done -and $null -eq $Wiz.Post.ErrorKey)) { 2 } elseif ($pk -eq $Wiz.Post.Stage) { if ($Wiz.Post.Done) { 3 } else { 1 } } else { 0 })
    }
    if (-not $Wiz.Post.Done) { return }
    if ($null -ne $Wiz.Post.ErrorKey) {
        $Wiz.Sync.Error = $(if ($null -eq $Wiz.Post.ErrorArg) { L $Wiz.Post.ErrorKey } else { L $Wiz.Post.ErrorKey $Wiz.Post.ErrorArg })
        $Wiz.Step = 'hata'; return
    }
    $res = $Wiz.Sync.Result
    if ($Wiz.Mode -eq 'guncelle') { Finish-Update $res; return }
    $id = (Norm $Wiz.Name) -replace '[^a-z0-9]', ''
    if (-not $id) { $id = 'sunucu' }
    $base = $id; $k = 2; while ($Servers | Where-Object { $_.id -eq $id }) { $id = "$base$k"; $k++ }
    $entry = [pscustomobject]@{ id = $id; ad = $Wiz.Name; klasor = $Wiz.Target; mc = $res.mc; loader = $res.loader; loaderSurum = $res.loaderSurum; java = [int]$res.java; baslat = $res.baslat; paket = 'normal'; eklenme = (Get-Date).ToString('yyyy-MM-dd HH:mm'); sonAcilis = $null; sonBaslatmaSn = $null }
    $Servers.Add($entry); Save-Servers
    # Minecraft'ın sunucu listesinde görünen simge: paket kendi simgesini getirmediyse SyHost'unki (64x64)
    Copy-ServerIcon $Wiz.Target
    Refresh-FolderLook   # yeni sunucunun klasörü hemen kendi simgesini alsın
    $script:HomeSel = $Servers.Count - 1
    $Wiz.Step = 'bitti'
}


# ---------- Sunucu profili ekranı (C#: App.Profile.cs) ----------
# Mantık iki sürümde ortak: SyHost.Profile.cs ([SyHost.ProfileState], [SyHost.MotdDoc], ...)
$Prof = $null; $ProfSrv = $null; $SrvMax = 0
function ShownMax { if ($SrvMax -gt 0) { $SrvMax } else { $MaxPlayers } }
$DiffName = @{ peaceful = 'Barışçıl'; easy = 'Kolay'; normal = 'Normal'; hard = 'Zor' }
$ModeName = @{ survival = 'Hayatta kalma'; creative = 'Yaratıcı'; adventure = 'Macera' }
$ProfLabels = @('Açıklama 1. satır', 'Açıklama 2. satır', 'Hazır açıklama', 'Simge', 'Online mod', 'Maks. oyuncu', 'Beyaz liste', 'Zorluk', 'Oyun modu', 'PvP', 'Görüş mesafesi',
    'Dünya', 'Hayvan üremesi', 'Canavar üremesi', 'Köylü üremesi', 'Komut blokları', 'Uçma izni', 'Nether', 'Yapılar', 'Spawn koruması', 'Boşken kapat', "Boşta RAM'i geri ver")
function Read-MaxPlayers([string]$dir) {
    try { $p = [SyHost.ServerProps]::Read([IO.Path]::Combine([string]$dir, 'server.properties')); $n = 0; if ($p.ContainsKey('max-players') -and [int]::TryParse($p['max-players'].Trim(), [ref]$n)) { $n } else { 0 } } catch { 0 }
}
function Open-Profile($srv, [string]$ret) {
    if (-not $srv) { return }
    if ($UiMode -eq 'kucuk') { Set-UiMode 'buyuk' }
    $script:ProfSrv = $srv
    $script:Prof = [SyHost.ProfileState]::Load([string]$srv.klasor, [string]$srv.ad)
    $Prof.Return = $ret
    $Prof.IdleMin = $(if ($srv.bosKapat) { [int]$srv.bosKapat } else { 0 })
    $Prof.RamBack = ($srv.ramGeri -ne $false)
    $script:Screen = 'profile'
    Reset-Frame
}
function Prof-Running { [bool]($Prof -and $Prof.Return -eq 'server' -and $S -and $S.Running) }
function Prof-Note([string]$kind, [string]$msg) { $Prof.NoteKind = $kind; $Prof.Note = $msg }
function Exit-Profile {
    $p = $Prof
    if ($TestFrame) { $p.SyncMotd(); $saved = $p.Changes.Count -gt 0 }
    else {
        try { $saved = $p.Save() } catch { Prof-Note 'error' (L 'Kaydedilemedi: {0}' $_.Exception.Message); return }
        # Sunucu ayarları (sunucular.json): boşken kapat, boşta RAM'i geri ver
        if ($p.ExtraDirty -and $ProfSrv) {
            $ProfSrv | Add-Member -NotePropertyName bosKapat -NotePropertyValue $(if ($p.IdleMin -gt 0) { [int]$p.IdleMin } else { $null }) -Force
            $ProfSrv | Add-Member -NotePropertyName ramGeri -NotePropertyValue $(if ($p.RamBack) { $null } else { $false }) -Force
            Save-Servers; $p.ExtraDirty = $false; $saved = $true
        }
    }
    if ($p.Return -eq 'server' -and -not $TestFrame) { $script:SrvMax = Read-MaxPlayers $Cur.klasor }
    if ($p.Restart -and (Prof-Running)) { $p.Mode = 'sor'; return }
    Leave-Profile $saved
}
function Leave-Profile([bool]$saved) {
    $p = $Prof
    if ($p.Return -eq 'server') {
        $script:Screen = 'server'
        if ($saved -or $p.Restart) { Add-Log ok (L 'Profil kaydedildi. Sunucu bir sonraki açılışta yeni hâliyle görünür.') }
    } else {
        $script:Screen = 'home'
        if ($saved -or $p.Restart) { Home-Msg (L '{0} profili kaydedildi.' $p.Name) }
    }
    $script:Prof = $null
    Reset-Frame
}
function Handle-ProfileKey([ConsoleKeyInfo]$k, [bool]$ctrl) {
    $p = $Prof
    if (-not $p) { $script:Screen = 'home'; return }
    if ($p.Mode -eq 'sor') {
        if ($k.Key -eq 'Enter') { $script:Screen = 'server'; $script:Prof = $null; Reset-Frame; Add-Log panel (L 'Yeniden başlatılıyor...'); Stop-Server 'restart' }
        elseif ($k.Key -eq 'Escape') { Leave-Profile $true }
        return
    }
    if ($p.Mode -eq 'wl') { Handle-WhitelistKey $k; return }
    $f = $p.FieldKey
    $motd = ($f -eq 'motd1' -or $f -eq 'motd2')
    $line = if ($f -eq 'motd2') { 1 } else { 0 }
    $n = [SyHost.ProfileState]::Fields.Length
    switch ($k.Key) {
        'UpArrow' { $p.Field = ($p.Field + $n - 1) % $n; $p.Note = $null; return }
        'DownArrow' { $p.Field = ($p.Field + 1) % $n; $p.Note = $null; return }
        { $_ -in 'LeftArrow', 'RightArrow' } {
            $d = if ($k.Key -eq 'LeftArrow') { -1 } else { 1 }
            if ($f -eq 'sablon') {
                $tc = [SyHost.Motd]::TemplateCount
                $p.Template = $(if ($p.Template -lt 0) { if ($d -gt 0) { 0 } else { $tc - 1 } } else { ($p.Template + $d + $tc) % $tc })
                $p.Motd = [SyHost.Motd]::Template($p.Template, $p.Name, (L 'Arkadaşlar sunucusu'))
            } else { $p.Change($d) }
            return
        }
        { $_ -in 'Escape', 'F7' } { Exit-Profile; return }
        'Enter' {
            switch ($f) {
                'motd1' { $p.Field = 1 }
                'motd2' { $p.Field = 2 }
                'simge' { Prof-PickIcon }
                'beyaz' { $p.Mode = 'wl'; $p.WlInput = ''; $p.WlSel = 0; $p.Note = $null }
                'sablon' { }
                default { $p.Change(1) }
            }
            return
        }
        'Delete' { if ($motd) { $p.Motd.Clear($line) } elseif ($f -eq 'simge') { Prof-DefaultIcon }; return }
        'Backspace' { if ($motd) { $p.Motd.Back($line) }; return }
        'F5' { if ($motd) { $p.Motd.B = -not $p.Motd.B }; return }
        'F6' { if ($motd) { $p.Motd.I = -not $p.Motd.I }; return }
        'F8' { if ($motd) { $p.Motd.Paint($line) }; return }
    }
    if ($motd -and [int]$k.KeyChar -ge 32 -and -not $ctrl) { $p.Motd.Type($line, $k.KeyChar) }
}
function Prof-PickIcon {
    $p = $Prof
    if ($TestFrame) { return }
    $path = [SyHost.Native]::PickFile((L 'Simge için bir resim seç'), (L 'Resim (*.png;*.jpg;*.jpeg;*.gif;*.bmp)|*.png;*.jpg;*.jpeg;*.gif;*.bmp'))
    Reset-Frame
    if (-not $path) { return }
    $dst = [IO.Path]::Combine($p.Dir, 'server-icon.png')
    try { [SyHost.ServerIcon]::Make($path, $dst) }
    catch {
        $ex = $_.Exception; while ($ex.InnerException -and -not ($ex -is [SyHost.PackError])) { $ex = $ex.InnerException }
        if ($ex -is [SyHost.PackError]) { Prof-Note 'error' $(if ($null -eq $ex.Arg) { L $ex.Key } else { L $ex.Key $ex.Arg }) } else { Prof-Note 'error' $ex.Message }
        return
    }
    $p.HasIcon = $true; $p.IconPx = [SyHost.ServerIcon]::Pixels16($dst); $p.Restart = $true
    Prof-Note 'ok' (L 'Simge hazır (64x64).')
    Refresh-FolderLook
}
function Prof-DefaultIcon {
    $p = $Prof
    if ($TestFrame) { return }
    $dst = [IO.Path]::Combine($p.Dir, 'server-icon.png')
    try {
        foreach ($src in [IO.Path]::Combine($AppDir, 'icons\server-icon.png'), [IO.Path]::Combine([IO.Path]::GetDirectoryName($AppDir), 'src\SyHost\Assets\server-icon.png')) {
            if ([IO.File]::Exists($src)) { [IO.File]::Copy($src, $dst, $true); break }
        }
    } catch { Prof-Note 'error' $_.Exception.Message; return }
    $p.HasIcon = [IO.File]::Exists($dst); $p.IconPx = [SyHost.ServerIcon]::Pixels16($dst); $p.Restart = $true
    Prof-Note 'ok' (L 'SyHost simgesine dönüldü.')
}
function Handle-WhitelistKey([ConsoleKeyInfo]$k) {
    $p = $Prof
    switch ($k.Key) {
        'Escape' { $p.Mode = 'liste'; $p.Note = $null; return }
        'UpArrow' { if ($p.Wl.Count) { $p.WlSel = ($p.WlSel + $p.Wl.Count - 1) % $p.Wl.Count }; return }
        'DownArrow' { if ($p.Wl.Count) { $p.WlSel = ($p.WlSel + 1) % $p.Wl.Count }; return }
        'Backspace' { if ($p.WlInput.Length) { $p.WlInput = $p.WlInput.Substring(0, $p.WlInput.Length - 1) }; return }
        'Delete' {
            if ($p.Wl.Count -eq 0) { return }
            $who = $p.Wl[[Math]::Min($p.WlSel, $p.Wl.Count - 1)]
            if (Prof-Running) { $S.Send("whitelist remove $who"); Add-Log cmd "whitelist remove $who" }
            elseif (-not $TestFrame) { try { [SyHost.WhiteList]::Remove($p.Dir, $who) } catch { Prof-Note 'error' $_.Exception.Message; return } }
            for ($i = $p.Wl.Count - 1; $i -ge 0; $i--) { if ([string]::Equals($p.Wl[$i], $who, [StringComparison]::OrdinalIgnoreCase)) { $p.Wl.RemoveAt($i) } }
            $p.WlSel = [Math]::Max(0, [Math]::Min($p.WlSel, $p.Wl.Count - 1))
            Prof-Note 'ok' (L 'Listeden çıkarıldı: {0}' $who)
            return
        }
        'Enter' {
            $who = $p.WlInput.Trim()
            if (-not $who) { return }
            if (-not [SyHost.WhiteList]::ValidName($who)) { Prof-Note 'error' (L "Geçersiz oyuncu adı: '{0}'" $who); return }
            foreach ($x in $p.Wl) { if ([string]::Equals($x, $who, [StringComparison]::OrdinalIgnoreCase)) { Prof-Note 'warn' (L '{0} zaten listede.' $who); return } }
            if (Prof-Running) { $S.Send("whitelist add $who"); Add-Log cmd "whitelist add $who" }
            elseif (-not $TestFrame) {
                try { [SyHost.WhiteList]::Add($p.Dir, $who, $p.Bool('online-mode', $true)) }
                catch {
                    $ex = $_.Exception; while ($ex.InnerException -and -not ($ex -is [SyHost.PackError])) { $ex = $ex.InnerException }
                    if ($ex -is [SyHost.PackError]) { Prof-Note 'error' $(if ($null -eq $ex.Arg) { L $ex.Key } else { L $ex.Key $ex.Arg }) } else { Prof-Note 'error' $ex.Message }
                    return
                }
                $p.Wl = [SyHost.WhiteList]::Names($p.Dir)
            }
            if ((Prof-Running) -or $TestFrame) { $p.Wl.Add($who) }
            $p.WlInput = ''
            Prof-Note 'ok' (L 'Listeye eklendi: {0}' $who)
            return
        }
    }
    if ([int]$k.KeyChar -ge 32 -and $p.WlInput.Length -lt 16) { $p.WlInput += $k.KeyChar }
}
function Prof-OnOff([bool]$on) { if ($on) { $c.green + $Bo + (Up (L 'açık')) + $R } else { $c.dim + $Bo + (Up (L 'kapalı')) + $R } }
function Prof-Value([string]$f, [bool]$sel) {
    $p = $Prof
    $arrows = if ($sel) { $c.dark + '   ‹ ›' + $R } else { '' }
    switch ($f) {
        { $_ -in 'motd1', 'motd2' } {
            $ln = $p.Motd.Lines[$(if ($f -eq 'motd2') { 1 } else { 0 })]
            $t = if ($ln.Count -gt 0) { [SyHost.Motd]::Ansi($ln) } elseif ($sel) { '' } else { $c.dark + (L '(boş)') + $R }
            return $t + $(if ($sel) { $c.brass + '▌' + $R } else { '' })
        }
        'sablon' { if ($sel) { return $c.brass + $Bo + '‹ ' + $(if ($p.Template -ge 0) { [string]($p.Template + 1) } else { '-' }) + '/' + [SyHost.Motd]::TemplateCount + ' ›' + $R } else { return $c.dim + (L '← → ile seç') + $R } }
        'simge' { return $(if ($p.HasIcon) { $c.text + (L 'var') } else { $c.dim + (L 'yok') }) + $R + $(if ($sel) { $c.dim + (L '   Enter: resim seç · Del: SyHost simgesi') + $R } else { '' }) }
        'online' {
            if ($p.Bool('online-mode', $true)) { return $c.green + $Bo + (Up (L 'açık')) + $R + $c.dim + (L '   sadece orijinal Minecraft') + $R + $arrows }
            return $c.yellow + $Bo + (Up (L 'kapalı')) + $R + $c.yellow + (L "   orijinal Minecraft'ı olmayanlar da girebilir") + $R + $arrows
        }
        'oyuncu' { return $c.text + $p.Int('max-players', 20) + $R + $arrows }
        'beyaz' { return (Prof-OnOff $p.Bool('white-list', $false)) + $c.dim + (L '   {0} kişi' $p.Wl.Count) + $(if ($sel) { (L '   Enter: isimler') } else { '' }) + $R + $arrows }
        'zorluk' { $v = $p.Get('difficulty', 'easy').Trim().ToLowerInvariant(); return $c.text + $(if ($DiffName.ContainsKey($v)) { L $DiffName[$v] } else { $v }) + $R + $arrows }
        'mod' { $v = $p.Get('gamemode', 'survival').Trim().ToLowerInvariant(); return $c.text + $(if ($ModeName.ContainsKey($v)) { L $ModeName[$v] } else { $v }) + $R + $arrows }
        'pvp' { return (Prof-OnOff $p.Bool('pvp', $true)) + $arrows }
        'gorus' { return $c.text + (L '{0} chunk' $p.Int('view-distance', 10)) + $R + $arrows }
        'dunya' {
            $seed = $p.Get('level-seed', '').Trim()
            $type = $p.Get('level-type', 'minecraft:normal').Trim()
            return $c.text + (L 'Tohum: ') + $R + $(if ($seed.Length -gt 0) { $c.text + $seed } else { $c.dim + (L 'rastgele') }) + $R + $c.dark + '  ·  ' + $R + $c.text + (L 'Tür: ') + $R + $c.text + $type.Replace('minecraft:', '') + $R + $c.dim + (L '   (değişmez)') + $R
        }
        'hayvan' { return (Prof-OnOff $p.Bool('spawn-animals', $true)) + $arrows }
        'canavar' { return (Prof-OnOff $p.Bool('spawn-monsters', $true)) + $arrows }
        'koylu' { return (Prof-OnOff $p.Bool('spawn-npcs', $true)) + $arrows }
        'komutblok' { return (Prof-OnOff $p.Bool('enable-command-block', $false)) + $arrows }
        'ucma' { return (Prof-OnOff $p.Bool('allow-flight', $false)) + $arrows }
        'nether' { return (Prof-OnOff $p.Bool('allow-nether', $true)) + $arrows }
        'yapilar' { return (Prof-OnOff $p.Bool('generate-structures', $true)) + $arrows }
        'koruma' { return $c.text + (L '{0} blok' $p.Int('spawn-protection', 16)) + $R + $arrows }
        'bosKapat' { return $(if ($p.IdleMin -gt 0) { $c.green + $Bo + (L '{0} dk sonra kapat' $p.IdleMin) } else { $c.dim + $Bo + (Up (L 'kapalı')) }) + $R + $arrows }
        'ramGeri' { return (Prof-OnOff $p.RamBack) + $arrows }
    }
    ''
}
function Prof-Help([string]$f) {
    $p = $Prof
    $l = New-Object System.Collections.Generic.List[string]
    switch ($f) {
        { $_ -in 'motd1', 'motd2' } {
            $l.Add((L 'Yaz: harf ekler · ← → renk · F5 kalın · F6 italik · F8 satırı boya · Del satırı sil'))
            $l.Add((L 'Şu anki biçim: ') + [SyHost.Motd]::ColorAnsi($p.Motd.Color) + '■ ' + (L ([SyHost.Motd]::Names[$p.Motd.Color + 1])) + $R + $(if ($p.Motd.B) { $c.text + $Bo + (L '  kalın') + $R } else { '' }) + $(if ($p.Motd.I) { $c.text + (L '  italik') + $R } else { '' }))
        }
        'sablon' { $l.Add((L '← → ile hazır açıklamalardan birini seç; sonra satırları istediğin gibi değiştirebilirsin.')) }
        'simge' { $l.Add((L 'Bilgisayarından bir resim seç (png, jpg); SyHost onu ortadan kırpıp 64x64 yapar.')) }
        'online' {
            $l.Add((L "KAPALI: orijinal Minecraft'ı olmayan arkadaşların da girebilir (TLauncher gibi)."))
            $l.Add((L 'Dikkat: o zaman herkes istediği isimle girebilir; beyaz listeyi açman önerilir.'))
        }
        'oyuncu' { $l.Add((L 'Aynı anda en fazla kaç kişi girebilir.')) }
        'beyaz' { $l.Add((L 'Açıksa sadece listedeki oyuncular girebilir. Enter ile isim ekle ya da çıkar.')) }
        'zorluk' { $l.Add((L 'Canavarların ne kadar zorlu olduğu.')) }
        'mod' { $l.Add((L 'Yeni giren oyuncuların oyun modu.')) }
        'pvp' { $l.Add((L 'Kapalıysa oyuncular birbirine zarar veremez.')) }
        'gorus' { $l.Add((L 'Oyuncuların ne kadar uzağı görebileceği. Yüksek değer bilgisayarı yorar.')) }
        'dunya' { $l.Add((L 'Tohum ve dünya türü sadece dünya ilk oluşturulurken geçerlidir; sonradan değişmez. Yeni dünyada farklı bir tohum için sunucuyu yeniden kur.')) }
        'hayvan' { $l.Add((L 'Kapalıysa inek, koyun gibi hayvanlar doğmaz.')) }
        'canavar' { $l.Add((L 'Kapalıysa zombi, creeper gibi canavarlar doğmaz.')) }
        'koylu' { $l.Add((L 'Kapalıysa yeni köylüler ve gezgin tüccar doğmaz.')) }
        'komutblok' { $l.Add((L 'Açıksa komut blokları çalışır. Bazı mod paketleri bunu ister.')) }
        'ucma' { $l.Add((L 'Kapalıysa uçma modları olmadan havada kalan oyuncular atılır. Modlu uçma (jetpack, elytra) için açık bırak.')) }
        'nether' { $l.Add((L 'Kapalıysa Nether portalları çalışmaz.')) }
        'yapilar' { $l.Add((L 'Kapalıysa yeni açılan bölgelerde köy, kale gibi yapılar oluşmaz. Mevcut bölgeler değişmez.')) }
        'koruma' { $l.Add((L 'Başlangıç noktasının çevresinde (blok) sadece yöneticiler inşa edebilir. 0 = kapalı.')) }
        'bosKapat' { $l.Add((L "Kimse yokken bu süre dolunca sunucu kendiliğinden kapanır, RAM boşalır. Kapanınca arkadaşların giremez; SyHost'ta 'baslat' yaz.")) }
        'ramGeri' { $l.Add((L 'Açıksa sunucu sakinken kullanılmayan RAM Windows''a geri verilir. Yeniden başlatınca geçerli olur.')) }
    }
    , $l
}
function Render-Profile([int]$W, [int]$H) {
    $rows = New-Object System.Collections.Generic.List[string]
    $p = $Prof
    if (-not $p) { while ($rows.Count -lt $H) { $rows.Add('') }; return , $rows }
    $online = $p.Bool('online-mode', $true)
    $rows.Add('')
    $rows.Add('  ' + $Bo + $c.brass + (L 'SUNUCU PROFİLİ') + $R + $c.dim + "   $($p.Name)" + $R)
    $rows.Add('')
    $rows.Add((Rule (L "MINECRAFT'TA BÖYLE GÖRÜNÜR") $W))
    $rows.Add('')
    # Önizleme: soldaki simge, yanında Minecraft'ın sunucu listesindeki satırlar
    $icon = [SyHost.ServerIcon]::Rows($p.IconPx)
    $right = $c.soft + '0/' + $p.Int('max-players', 20) + $R + ' ' + $c.green + '▂▄▆█' + $R
    $text = @(
        ($c.text + $p.Name + $R + $c.dark + (L '   ← bu adı her oyuncu kendi listesinde yazar') + $R),
        [SyHost.Motd]::Ansi($p.Motd.Lines[0]),
        [SyHost.Motd]::Ansi($p.Motd.Lines[1]),
        '',
        $(if ($online) { '' } else { $c.yellow + '▲ ' + (L "Online mod kapalı: orijinal Minecraft'ı olmayanlar da girebilir.") + $R })
    )
    $textW = [Math]::Max(20, [Math]::Min(90, $W - 30))
    for ($i = 0; $i -lt 8; $i++) {
        $t = if ($i -ge 1 -and $i -le 5) { $text[$i - 1] } else { '' }
        $rr = if ($i -eq 1) { $right } else { '' }
        $rows.Add('    ' + $icon[$i] + '   ' + (PadV $t $textW) + '  ' + $rr)
    }
    $rows.Add('')
    if ($p.Mode -eq 'wl') {
        $rows.Add((Rule (L 'BEYAZ LİSTE') $W ($c.dim + ' ' + (L '{0} kişi' $p.Wl.Count) + ' ' + $R)))
        $rows.Add('')
        $rows.Add('  ' + $c.soft + (L 'Açıksa sadece bu oyuncular girebilir. Şu an: ') + $R + (Prof-OnOff $p.Bool('white-list', $false)))
        $rows.Add('')
        if ($p.Wl.Count -eq 0) { $rows.Add('   ' + $c.dim + (L 'Listede kimse yok.') + $R) }
        $start = [Math]::Max(0, [Math]::Min($p.WlSel - 7, $p.Wl.Count - 8))
        for ($i = $start; $i -lt [Math]::Min($p.Wl.Count, $start + 8); $i++) {
            $rows.Add('   ' + $(if ($i -eq $p.WlSel) { $c.brass + $Bo + '❯ ' + $c.text } else { '  ' + $c.soft }) + $p.Wl[$i] + $R)
        }
        $rows.Add('')
        $rows.Add('  ' + $c.soft + (L 'Eklenecek isim: ') + $R + $c.brass + $Bo + '❯ ' + $R + $Bo + $c.text + $p.WlInput + $R + $c.brass + '▌' + $R)
        if (Prof-Running) { $rows.Add('  ' + $c.dim + (L 'Sunucu açık: değişiklik hemen geçerli olur.') + $R) }
    } elseif ($p.Mode -eq 'sor') {
        $rows.Add((Rule (L 'KAYDEDİLDİ') $W))
        $rows.Add('')
        $rows.Add('  ' + $c.green + $Bo + (L 'Profil kaydedildi.') + $R)
        $rows.Add('  ' + $c.soft + (L 'Sunucu açık; yeni açıklama, simge ve ayarlar yeniden başlatınca görünür.') + $R)
        $rows.Add('')
        $rows.Add('  ' + (Pill '240;240;240' '18;18;20' 'Enter') + $c.text + (L ' Şimdi yeniden başlat   ') + $R + (Pill '50;50;56' '235;235;235' 'Esc') + $c.text + (L ' Sonra') + $R)
    } else {
        # Ayar listesi pencereye sığmazsa seçili satırın çevresi görünür; ▲ ▼ başka satırların olduğunu gösterir
        $helpRows = New-Object System.Collections.Generic.List[string]
        foreach ($hl in (Prof-Help $p.FieldKey)) { foreach ($wl in (WordWrap $hl ($W - 6))) { $helpRows.Add('  ' + $c.dim + $wl + $R) } }
        $noteN = if ($p.Note) { 2 } else { 0 }
        $avail = $H - 2 - $rows.Count - 2 - 1 - $helpRows.Count - $noteN
        $fields = [SyHost.ProfileState]::Fields
        $entries = New-Object System.Collections.Generic.List[object]
        for ($i = 0; $i -lt $fields.Length; $i++) {
            $sel = ($i -eq $p.Field)
            $f = $fields[$i]
            $label = L $ProfLabels[$i]
            $lc = if ($f -eq 'online' -and -not $online) { $c.yellow } elseif ($sel) { $Bo + $c.text } else { $c.soft }
            $entries.Add([pscustomobject]@{ Idx = $i; Line = ('  ' + $(if ($sel) { $c.brass + $Bo + '❯ ' } else { '  ' }) + $R + $lc + $label + $R + (' ' * [Math]::Max(1, 22 - (VLen $label))) + (Prof-Value $f $sel)) })
            if ($i -eq 1 -or $i -eq 3 -or $i -eq 6 -or $i -eq 10 -or $i -eq 19) { $entries.Add([pscustomobject]@{ Idx = -1; Line = '' }) }
        }
        $selPos = 0
        for ($i = 0; $i -lt $entries.Count; $i++) { if ($entries[$i].Idx -eq $p.Field) { $selPos = $i; break } }
        $total = $entries.Count
        $vis = [Math]::Max(5, [Math]::Min($total, $avail))
        $start = if ($total -le $vis) { 0 } else { [Math]::Max(0, [Math]::Min($selPos - [int][Math]::Floor($vis / 2), $total - $vis)) }
        $more = $(if ($start -gt 0) { ' ▲' } else { '' }) + $(if ($start + $vis -lt $total) { ' ▼' } else { '' })
        $rows.Add((Rule (L 'AYARLAR') $W $(if ($more.Length -gt 0) { $c.dim + $more + ' ' + $R } else { '' })))
        $rows.Add('')
        for ($i = $start; $i -lt [Math]::Min($total, $start + $vis); $i++) { $rows.Add($entries[$i].Line) }
        $rows.Add('')
        foreach ($hr in $helpRows) { $rows.Add($hr) }
    }
    if ($p.Note) {
        $rows.Add('')
        $col = if ($p.NoteKind -eq 'error') { $c.red } elseif ($p.NoteKind -eq 'warn') { $c.yellow } else { $c.green }
        $rows.Add('  ' + $col + '● ' + $p.Note + $R)
    }
    while ($rows.Count -lt $H - 2) { $rows.Add('') }
    while ($rows.Count -gt $H - 2 -and $rows.Count -gt 0) { $rows.RemoveAt($rows.Count - 1) }
    $rows.Add($c.dark + ('─' * $W) + $R)
    if ($p.Mode -eq 'wl') { $rows.Add(' ' + (Key (L 'yaz') (L 'isim')) + (Key 'Enter' (L 'ekle')) + (Key '↑↓' (L 'seç')) + (Key 'Del' (L 'çıkar')) + (Key 'Esc' (L 'geri'))) }
    elseif ($p.Mode -eq 'sor') { $rows.Add(' ' + (Key 'Enter' (L 'yeniden başlat')) + (Key 'Esc' (L 'sonra'))) }
    else { $rows.Add(' ' + (Key '↑↓' (L 'seç')) + (Key '← →' (L 'değiştir')) + (Key 'Enter' (L 'aç')) + (Key 'Esc' (L 'kaydet ve çık'))) }
    , $rows
}

# ---------- Komutlar (sunucu ekranı) ----------
$BuiltinsTr = @('yardim', 'baslat', 'durdur', 'yeniden', 'paket', 'yedek', 'oyuncular', 'adres', 'kopyala', 'gizle', 'kucuk', 'buyuk', 'ustte', 'detay', 'sade', 'temizle', 'klasor', 'zorla', 'menu', 'cikis', 'op', 'unop', 'komutlar', 'guncelle', 'profil')
$BuiltinsEn = @('help', 'start', 'stop', 'restart', 'pack', 'backup', 'players', 'address', 'copy', 'hide', 'mini', 'full', 'pin', 'detail', 'simple', 'clear', 'folder', 'force', 'menu', 'exit', 'op', 'unop', 'commands', 'update', 'profile')
$Builtins = if ($LangCode -eq 'tr') { $BuiltinsTr } else { $BuiltinsEn }
# Ekranda gösterilen komut adı (Türkçe dışındaki dillerde İngilizce komutlar)
function Cmd([string]$tr) { if ($LangCode -eq 'tr') { return $tr }; $i = [Array]::IndexOf($BuiltinsTr, $tr); if ($i -ge 0) { $BuiltinsEn[$i] } else { $tr } }
$PlayerCmds = @('op', 'unop', 'deop', 'kick', 'ban', 'pardon', 'tp', 'msg', 'tell', 'gamemode', 'give', 'kill', 'whitelist')

function Run-Command([string]$line) {
    $line = $line.Trim()
    if (-not $line) { return }
    if ($History.Count -eq 0 -or $History[$History.Count - 1] -ne $line) { $History.Add($line) }
    $script:HistIdx = -1
    # "/" ile başlayan satır Minecraft komutudur: olduğu gibi sunucuya gider. "/" yoksa yalnızca SyHost komutları çalışır.
    if ($line[0] -eq '/') {
        $mcLine = $line.TrimStart('/').Trim()
        if (-not $mcLine) { return }
        if ($S -and $S.Running) { Add-Log cmd $line; $script:ReplyUntil = (Get-Date).AddSeconds(2); $S.Send($mcLine) }
        else { Add-Log warn (L 'Sunucu kapalı.') }
        return
    }
    $parts = $line -split '\s+', 2
    $cmd = Norm $parts[0]
    $arg = if ($parts.Count -gt 1) { $parts[1] } else { '' }
    switch ($cmd) {
        { $_ -in 'yardim', 'help', '?' } {
            # yardim <komut>: o komutun kullanımı ve açıklaması (Minecraft'taki /help gibi)
            if ($arg.Trim()) {
                $d = [SyHost.Cmds]::Find(($arg.Trim() -split '\s+')[0])
                if ($d) { Add-Log panel ((Get-CmdUsageLine $d) + '  —  ' + (L $d.Desc)) }
                else { Add-Log warn (L "Böyle bir komut yok: '{0}'  (tüm komutlar: {1})" $arg.Trim() (Cmd 'komutlar')) }
            } else { if ($UiMode -eq 'kucuk') { Set-UiMode 'buyuk' }; $script:Mode = 'help' }
            break
        }
        { $_ -in 'komutlar', 'commands' } { $script:Mode = 'komutlar'; $script:CmdPage = 0; break }
        { $_ -in 'profil', 'profile' } { Open-Profile $Cur 'server'; break }
        { $_ -eq 'optimize' } { Run-Optimize $arg; break }
        { $_ -in 'guncelle', 'update' } {
            if ($S -and $S.Running) { Add-Log warn (L 'Güncellemek için önce sunucuyu durdur: {0}' (Cmd 'durdur')) }
            else { $srv = $Cur; Go-Home; Start-Update $srv }
            break
        }
        { $_ -in 'baslat', 'start' } { Start-Server; break }
        { $_ -in 'durdur', 'stop' } { if ($AutoRestartAt) { $script:AutoRestartAt = $null; Add-Log ok (L 'Otomatik yeniden başlatma iptal edildi.') } else { Stop-Server $null }; break }
        { $_ -in 'yeniden', 'restart' } { Add-Log panel (L 'Yeniden başlatılıyor...'); Stop-Server 'restart'; break }
        { $_ -in 'paket', 'pack' } { if ($arg) { Set-Pack $arg } else { if ($UiMode -eq 'kucuk') { Set-UiMode 'buyuk' }; $script:Mode = 'paket' }; break }
        { $_ -in 'yedek', 'backup' } { Start-Backup; break }
        { $_ -in 'oyuncular', 'players', 'list' } { if ($S -and $S.Running) { $script:ReplyUntil = (Get-Date).AddSeconds(2); $S.Send('list') } else { Add-Log warn (L 'Sunucu kapalı.') }; break }
        { $_ -in 'adres', 'address' } {
            Add-Log ok (L 'Arkadaşların:  {0}' $FriendAddr)
            Add-Log ok (L 'Sen (bu PC):   localhost')
            if ($Cfg.sesAdresi -and $HasFriendAddr) { Add-Log ok (L 'Sesli sohbet:  {0}  (otomatik)' $Cfg.sesAdresi) }
            break
        }
        { $_ -in 'kopyala', 'copy' } { if ($HasFriendAddr) { Set-Clipboard -Value $FriendAddr; Add-Log ok (L "Adres panoya kopyalandı: {0}  (Discord'a yapıştırabilirsin)" $FriendAddr) } else { Add-Log warn (L 'Henüz arkadaşların için bir dış adres yok.') }; break }
        { $_ -in 'gizle', 'hide' } { Hide-Panel; break }
        { $_ -in 'kucuk', 'mini' } { if ($UiMode -ne 'kucuk') { Set-UiMode 'kucuk' }; break }
        { $_ -in 'buyuk', 'tam', 'full' } { if ($UiMode -ne 'buyuk') { Set-UiMode 'buyuk' }; break }
        { $_ -in 'ustte', 'pin' } {
            $Win.ustte = -not [bool]$Win.ustte
            if ($UiMode -eq 'kucuk') { [SyHost.Native]::SetTopMost([bool]$Win.ustte) }
            Add-Log ok ($(if ($Win.ustte) { (L 'Küçük mod her zaman üstte kalacak.') } else { (L 'Küçük mod artık üstte sabitlenmiyor.') }))
            Save-WinState; break
        }
        { $_ -in 'detay', 'sade', 'detail', 'simple' } { $script:Detail = ($_ -in 'detay', 'detail'); $script:Scroll = 0; Add-Log ok ($(if ($Detail) { (L 'Detaylı konsol: tüm teknik kayıtlar görünüyor. (F5 ile sade görünüme dön)') } else { (L 'Sade konsol: sadece önemli olaylar görünüyor. (F5 ile detaylı görünüm)') })); break }
        { $_ -in 'temizle', 'cls', 'clear' } { $Log.Clear(); $script:Scroll = 0; break }
        { $_ -in 'klasor', 'folder' } { Start-Process explorer.exe $Cur.klasor; break }
        { $_ -in 'zorla', 'force' } {
            if ($S -and $S.Running) { $script:StopRequested = $true; $S.P.Kill(); Add-Log warn (L 'Sunucu zorla kapatıldı (son otomatik kayıttan sonrası kaybolabilir).') }
            else {
                # Yalnızca SyHost'un başlattığı sunucular kapatılır; başka bir programın sunucusuna dokunulmaz (C#: App.Commands.cs)
                foreach ($o in @(Get-OtherServers)) {
                    if (-not (Test-SyHostServer $o.CommandLine)) { Add-Log warn (L "PID {0}: bu sunucuyu SyHost başlatmadı, ona dokunulmadı. Kendi penceresinden ya da Görev Yöneticisi'nden kapatabilirsin." $o.ProcessId); continue }
                    $err = if ($TestFrame) { $null } else { Stop-ServerProcess $o.ProcessId }
                    if ($null -eq $err) { Add-Log warn (L 'Eski sunucu süreci kapatıldı (PID {0}).' $o.ProcessId) } else { Add-Log error $err }
                }
            }
            break
        }
        { $_ -in 'op', 'unop', 'deop' } {
            # op isim: yönetici yap; unop (deop) isim: yöneticiliği geri al. Sunucunun kendi yanıtı konsola düşer. (C#: App.Commands.cs)
            $who = $arg.Trim()
            if (-not $who) { Add-Log warn (L 'Kullanım: {0} <oyuncu adı>' $cmd) }
            elseif ($S -and $S.Running) {
                $mc = $(if ($cmd -eq 'op') { 'op ' } else { 'deop ' }) + $who
                Add-Log cmd $mc; $script:ReplyUntil = (Get-Date).AddSeconds(2); $S.Send($mc)
            }
            else { Add-Log warn (L 'Sunucu kapalı.') }
            break
        }
        { $_ -in 'menu', 'kapat', 'close' } { Begin-Shutdown 'home'; break }
        { $_ -in 'cikis', 'exit', 'quit' } { Begin-Shutdown 'quit'; break }
        default {
            # Kısa komutlar (gunduz, iyilestir...): oyunun kendi komutlarına çevrilip sunucuya gider
            $warn = $null
            $qol = [SyHost.Cmds]::Expand($cmd, $arg, [string[]]@($Players), [string]$Cur.loader, [ref]$warn)
            if ($null -ne $qol) {
                if ($null -ne $warn) { Add-Log warn (L $warn ([SyHost.Cmds]::Find($cmd).Name($LangCode))) }
                elseif ($S -and $S.Running) { $script:ReplyUntil = (Get-Date).AddSeconds(2); foreach ($q in $qol) { Add-Log cmd $q; $S.Send($q) } }
                else { Add-Log warn (L 'Sunucu kapalı.') }
            }
            else { Add-Log warn (L "Bilinmeyen komut: '{0}'. Minecraft komutu için başına / koy: /{0}" $line) }
        }
    }
}
# Tab: seçili öneriyle tamamla. Art arda Tab, birden fazla öneri varken sıradakine geçer (Minecraft'taki gibi).
function Complete-Input {
    if ($null -ne $TabBase -and $InputText -ceq $TabLast) {
        $b = Get-CurSuggest $TabBase
        if ($null -ne $b -and $b.Items.Count -gt 1) {
            $script:TabSel = ($TabSel + 1) % $b.Items.Count
            $script:InputText = [SyHost.Cmds]::Complete($TabBase, $b, $TabSel); $script:TabLast = $script:InputText
            return
        }
    }
    $s = Get-CurSuggest $InputText
    if ($null -eq $s -or $s.Items.Count -eq 0) { return }
    $sel = [Math]::Min($SugSel, $s.Items.Count - 1)
    $script:TabBase = $InputText; $script:TabSel = $sel
    $script:InputText = [SyHost.Cmds]::Complete($InputText, $s, $sel); $script:TabLast = $script:InputText
    $script:SugSel = 0
}

# ---------- Komut önerileri, komutlar ekranı, gizli yazı tipi, pencere konumu (C#: App.Suggest.cs) ----------
# Öneri mantığı iki sürümde ortak: SyHost.Commands.cs ([SyHost.Cmds])
function Get-CurSuggest([string]$text) { [SyHost.Cmds]::Suggest($text, $LangCode, [string[]]@($Players), [string[]]$PackKeys) }
# ↑ ↓: birden fazla öneri görünürken öneriyi seçer (geçmişte gezinmiyorken)
function Move-Suggest([int]$d) {
    if ($HistIdx -ge 0 -or $InputText.Length -eq 0) { return $false }
    $s = Get-CurSuggest $InputText
    if ($null -eq $s -or $s.Items.Count -lt 2) { return $false }
    $n = $s.Items.Count
    $script:SugSel = ([Math]::Min($SugSel, $n - 1) + $d + $n) % $n
    $script:TabBase = $null
    $true
}
# "gamemode <mod> [oyuncu]": komutun adı ve çevrilmiş kullanımı
function Get-CmdUsageLine($d) { $t = $d.Name($LangCode); foreach ($u in $d.Usage) { $t += ' ' + (L $u) }; $t }
# Giriş satırının hemen üstünde görünen öneri kutusu (satırlar yukarıdan aşağıya)
function Get-SuggestRows([int]$W, $s) {
    $rows = New-Object System.Collections.Generic.List[string]
    if ($null -eq $s) { return , $rows }
    $n = $s.Items.Count
    $sel = if ($n -gt 0) { [Math]::Min($SugSel, $n - 1) } else { 0 }
    if ($s.ArgMode) {
        $d = $s.Cmd
        $head = $Bo + $c.brass + $d.Name($LangCode) + $R
        for ($j = 0; $j -lt $d.Usage.Length; $j++) { $head += ' ' + $(if ($j -eq $s.ArgIndex) { $Bo + $c.text } else { $c.dim }) + (L $d.Usage[$j]) + $R }
        $head += $c.dark + '  ·  ' + $R + $c.soft + (L $d.Desc) + $R
        $rows.Add($head)
    }
    # Küçük modda (54x15) kutu en çok 4 satır: kullanım + 3 öneri (ya da 3 öneri + "… n öneri daha")
    $mini = ($UiMode -eq 'kucuk')
    $sugMax = if ($mini) { 3 } else { $SugMax }
    $first = [Math]::Max(0, [Math]::Min($sel - ($sugMax - 1), $n - $sugMax))
    $last = [Math]::Min($n, $first + $sugMax)
    for ($i = $first; $i -lt $last; $i++) {
        $isSel = ($i -eq $sel)
        $line = $(if ($isSel) { $c.brass + $Bo + '› ' } else { '  ' }) + $R + $(if ($isSel) { $Bo + $c.text } else { $c.soft }) + $s.Items[$i] + $R
        if (-not $s.ArgMode) {
            $d = $s.Defs[$i]
            foreach ($u in $d.Usage) { $line += ' ' + $c.dim + (L $u) + $R }
            $line += $c.dark + '  ·  ' + $R + $c.dim + (L $d.Desc) + $R
        }
        $rows.Add($line)
    }
    if ($n -gt $last - $first -and (-not $mini -or $rows.Count -lt 4)) { $rows.Add($c.dark + (L '  … {0} öneri daha (↑ ↓)' ($n - ($last - $first))) + $R) }
    if ($rows.Count -eq 0) { return , $rows }
    $boxW = 0
    foreach ($row in $rows) { $boxW = [Math]::Max($boxW, (VLen $row)) }
    $boxW = [Math]::Min($W - 4, $boxW)
    $out = New-Object System.Collections.Generic.List[string]
    foreach ($row in $rows) {
        $l = VLen $row
        $body = if ($l -gt $boxW) { Cut $row $boxW } else { $row + (' ' * ($boxW - $l)) }
        $out.Add(' ' + $SugBg + ' ' + $body.Replace($R, $R + $SugBg) + ' ' + $R)
    }
    , $out
}
# Giriş satırı için öneriler (büyük modda, konsol ya da yardım açıkken); yoksa $null
function Get-InputSuggest {
    # Büyük modda konsol ya da yardım açıkken; küçük modda yalnızca konsol açıkken (3 öneri)
    if ($UiMode -notin 'buyuk', 'kucuk' -or $Mode -notin 'log', 'help' -or $InputText.Length -eq 0) { return $null }
    if ($UiMode -eq 'kucuk' -and $Mode -ne 'log') { return $null }
    $s = Get-CurSuggest $InputText
    if ($null -eq $s -or ($s.Items.Count -eq 0 -and -not $s.ArgMode)) { return $null }
    $s
}
# Komutlar ekranı
function Render-Commands([int]$W, [int]$H) {
    $lines = New-Object System.Collections.Generic.List[string]
    foreach ($g in @(@('syhost', 'SyHost komutları'), @('kisa', 'Kısa komutlar (oyuncu yazmazsan herkese)'), @('mc', 'Minecraft komutları (başına / yaz)'))) {
        if ($lines.Count -gt 0) { $lines.Add('') }
        $lines.Add('  ' + $Bo + $c.text + (L $g[1]) + $R)
        foreach ($d in [SyHost.Cmds]::All) {
            if ($d.Group -ne $g[0]) { continue }
            $left = '    ' + $c.brass + $(if ($g[0] -eq 'mc') { '/' } else { '' }) + $d.Name($LangCode) + $R
            foreach ($u in $d.Usage) { $left += ' ' + $c.dim + (L $u) + $R }
            $lines.Add($left + (' ' * [Math]::Max(2, 40 - (VLen $left))) + $c.soft + (L $d.Desc) + $R)
        }
    }
    $per = [Math]::Max(1, $H - 5)
    $pages = [Math]::Max(1, [int][Math]::Floor(($lines.Count + $per - 1) / $per))
    $script:CmdPage = [Math]::Min($CmdPage, $pages - 1)
    $rows = New-Object System.Collections.Generic.List[string]
    $rows.Add('')
    $rows.Add('  ' + $Bo + $c.brass + (L 'TÜM KOMUTLAR') + $R + $c.dim + (L '   (Esc ile kapat · ← → sayfa · Tab ile tamamla)') + $R)
    $rows.Add('')
    for ($i = $CmdPage * $per; $i -lt [Math]::Min($lines.Count, ($CmdPage + 1) * $per); $i++) { $rows.Add($lines[$i]) }
    while ($rows.Count -lt $H - 1) { $rows.Add('') }
    $rows.Add('  ' + $c.dim + (L 'Sayfa {0}/{1}' ($CmdPage + 1) $pages) + $R)
    while ($rows.Count -gt $H -and $rows.Count -gt 0) { $rows.RemoveAt($rows.Count - 1) }
    , $rows
}
# Yardımdaki kısa komutlar: ilk sekizi, seçili dilin adlarıyla
function Help-Qol { $names = @(); foreach ($d in [SyHost.Cmds]::All) { if ($d.Group -eq 'kisa' -and $names.Count -lt 8) { $names += $d.Name($LangCode) } }; $names -join ' ' }

# Harf tuşu: karaktere bakılır (klavye düzeni ya da tuş kodu gelmese de), değilse tuşun kendisi (C#: LetterKey)
function Letter-Key([ConsoleKeyInfo]$k) { $i = [int]$k.KeyChar; if (($i -ge 97 -and $i -le 122) -or ($i -ge 65 -and $i -le 90)) { [string][char]::ToUpperInvariant($k.KeyChar) } else { [string]$k.Key } }
# ---------- Gizli yazı tipi (Ayarlar'daki gizli satırda kodla açılır, kalıcı; C#: CurrentFace, ApplyFont) ----------
# Gizli kod: kaçıncı adımda, ne zaman tamamlandı / yanlış girildi (T); patlamanın merkezi (logonun ortası)
$KonamiPos = 0; $KonamiAt = -100.0; $KonamiFail = -100.0; $KonamiOx = 40; $KonamiOy = 30
function Get-CurrentFace { if ($Cfg.yaziTipi -eq 'craft' -and -not $TestFrame -and (Install-CraftFont)) { 'SyHost Craft' } else { 'Cascadia Mono' } }
function Apply-Font {
    if ($TestFrame) { return }
    [void][SyHost.Native]::SetFont((Get-CurrentFace), [int16]$(if ($Cfg.yaziTipiBoyutu) { $Cfg.yaziTipiBoyutu } else { 16 }))
    Reset-Frame; $script:LastSize = ''
}

# ---------- Tuşlar ----------
function Handle-Key([ConsoleKeyInfo]$k) {
    Handle-KeyCore $k
}
function Handle-KeyCore([ConsoleKeyInfo]$k) {
    $script:Dirty = $true
    $ctrl = ($k.Modifiers -band [ConsoleModifiers]::Control) -ne 0
    switch ($Screen) {
        'splash' { After-Splash; return }
        'outro' { $script:Quit = $true; return }
        'home' { Handle-HomeKey $k $ctrl; return }
        'wizard' { Handle-WizardKey $k $ctrl; return }
        'firstrun' { Handle-FirstRunKey $k $ctrl; return }
        'settings' { Handle-SettingsKey $k $ctrl; return }
        'uninstall' { Handle-UninstallKey $k $ctrl; return }
        'profile' { Handle-ProfileKey $k $ctrl; return }
    }
    # --- sunucu ekranı ---
    if ($Mode -eq 'closing') { return }
    if ($Mode -eq 'kapat') {
        switch ($k.Key) {
            'Enter' { Begin-Shutdown 'home'; return }
            'K' { Begin-Shutdown 'quit'; return }
            'Escape' { $script:Mode = 'log'; return } 'H' { $script:Mode = 'log'; return }
        }
        return
    }
    if ($k.Key -eq 'F10' -or ($ctrl -and $k.Key -eq 'Q')) { if (Allow 'kapat') { $script:Mode = 'kapat' }; return }
    if ($Mode -eq 'paket') {
        # Özel paket kartında: ↑ ↓ satır seçer, + - değiştirir (klavye düzeni ne olursa olsun karaktere de bakılır)
        if ($k.KeyChar -eq [char]'+' -or $k.Key -in 'Add', 'OemPlus') { if ($PackSel -eq 3) { Change-CustomPack 1 }; return }
        if ($k.KeyChar -eq [char]'-' -or $k.Key -in 'Subtract', 'OemMinus') { if ($PackSel -eq 3) { Change-CustomPack (-1) }; return }
        switch ($k.Key) {
            'LeftArrow' { $script:PackSel = ($PackSel + 3) % 4; return }
            'RightArrow' { $script:PackSel = ($PackSel + 1) % 4; return }
            'UpArrow' { if ($PackSel -eq 3) { $script:PackField = ($PackField + 2) % 3 }; return }
            'DownArrow' { if ($PackSel -eq 3) { $script:PackField = ($PackField + 1) % 3 }; return }
            'D1' { $script:PackSel = 0; return } 'D2' { $script:PackSel = 1; return } 'D3' { $script:PackSel = 2; return } 'D4' { $script:PackSel = 3; return }
            'Enter' { Set-Pack $PackKeys[$PackSel]; $script:Mode = 'log'; return }
            'Escape' { $script:Mode = 'log'; return }
            'F3' { $script:Mode = 'log'; return }
        }
    }
    if ($Mode -eq 'komutlar') {
        switch ($k.Key) {
            { $_ -in 'LeftArrow', 'PageUp' } { $script:CmdPage = [Math]::Max(0, $CmdPage - 1); return }
            { $_ -in 'RightArrow', 'PageDown' } { $script:CmdPage++; return }
            'Escape' { $script:Mode = 'log'; return }
        }
    }
    # Süzgeç tuşları (Ctrl+1/2/3, F8) ve hata ayrıntısı (Ctrl+E); hata panelindeyken ← → Esc
    if (Handle-FilterKey $k $ctrl) { return }
    if ($Mode -eq 'hata' -and (Handle-ProblemKey $k)) { return }
    if ($UiMode -eq 'kucuk' -and $k.Key -in 'F1', 'F3') { Set-UiMode 'buyuk' }
    switch ($k.Key) {
        'F1' { $script:Mode = if ($Mode -eq 'help') { 'log' } else { 'help' }; return }
        'F2' { if (Allow 'F2') { Hide-Panel }; return }
        'F3' { $script:Mode = 'paket'; $script:PackSel = [Array]::IndexOf($PackKeys, $ActivePack); $script:PackField = 0; return }
        'F4' { Toggle-UiMode; return }
        'F5' { if (Allow 'F5' 400) { Run-Command $(if ($Detail) { 'simple' } else { 'detail' }) }; return }
        'F6' { if (Allow 'F6') { Run-Command 'pin' }; return }
        'F7' { if (Allow 'F7' 600) { Open-Profile $Cur 'server' }; return }
        'PageUp' { $script:Scroll = [Math]::Min($Log.Count - 1, $Scroll + 10); return }
        'PageDown' { $script:Scroll = [Math]::Max(0, $Scroll - 10); return }
        'End' { $script:Scroll = 0; return }
        'Home' { $script:Scroll = [Math]::Max(0, $Log.Count - 5); return }
        'UpArrow' { if (Move-Suggest (-1)) { return }; if ($History.Count) { if ($HistIdx -lt 0) { $script:HistIdx = $History.Count - 1 } elseif ($HistIdx -gt 0) { $script:HistIdx-- }; $script:InputText = $History[$HistIdx] }; return }
        'DownArrow' { if (Move-Suggest 1) { return }; if ($HistIdx -ge 0) { if ($HistIdx -lt $History.Count - 1) { $script:HistIdx++; $script:InputText = $History[$HistIdx] } else { $script:HistIdx = -1; $script:InputText = '' } }; return }
        'Tab' { Complete-Input; return }
        'Enter' { $t = $InputText; $script:InputText = ''; if ($Mode -ne 'log') { $script:Mode = 'log' }; Run-Command $t; return }
        'Escape' { if ($Mode -ne 'log') { $script:Mode = 'log' } else { $script:InputText = ''; $script:SugSel = 0; $script:TabBase = $null }; return }
        'Backspace' { $script:SugSel = 0; $script:TabBase = $null; if ($InputText.Length) { if ($ctrl) { $script:InputText = ($InputText -replace '\S+\s*$', '') } else { $script:InputText = $InputText.Substring(0, $InputText.Length - 1) } }; return }
    }
    if ($ctrl -and $k.Key -eq 'C') { $script:InputText = ''; $script:SugSel = 0; $script:TabBase = $null; return }
    if ($ctrl -and $k.Key -eq 'L') { $Log.Clear(); $script:Scroll = 0; return }
    if ($k.KeyChar -and [int]$k.KeyChar -ge 32) {
        if ($Mode -eq 'help' -or $Mode -eq 'komutlar' -or $Mode -eq 'hata') { $script:Mode = 'log' }
        if ($InputText.Length -lt 240) { $script:InputText += $k.KeyChar }
        $script:SugSel = 0; $script:TabBase = $null
    }
}

function Handle-HomeKey([ConsoleKeyInfo]$k, [bool]$ctrl) {
    $count = $Servers.Count + 1   # + yeni sunucu
    if ($HomeMode -eq 'sil') {
        switch ($k.Key) {
            'Enter' { $gone = $Servers[$HomeSel]; $Servers.RemoveAt($HomeSel); Save-Servers; $script:HomeSel = [Math]::Max(0, $HomeSel - 1); $script:HomeMode = 'list'; Home-Msg (L '{0} listeden kaldırıldı (dosyaları duruyor: {1})' $gone.ad $gone.klasor) }
            default { $script:HomeMode = 'list' }
        }
        return
    }
    switch ($k.Key) {
        'UpArrow' { $script:HomeSel = ($HomeSel + $count - 1) % $count; return }
        'DownArrow' { $script:HomeSel = ($HomeSel + 1) % $count; return }
        'Enter' {
            if (-not (Allow 'homeEnter' 800)) { return }
            if ($HomeSel -ge $Servers.Count) { Start-Wizard } else { Enter-Server $Servers[$HomeSel] }
            return
        }
        'Delete' { if ($HomeSel -lt $Servers.Count) { $script:HomeMode = 'sil' }; return }
        'F2' { if (Allow 'F2') { Hide-Panel }; return }
        'F9' { Open-Settings; return }
        'F10' { if (Allow 'F10') { Start-Outro }; return }
        'Escape' { return }
    }
    if ($ctrl -and $k.Key -eq 'Q') { Start-Outro; return }
    # P: seçili sunucunun profili (açıklama, simge, ayarlar)
    if ((Letter-Key $k) -eq 'P' -and -not $ctrl) { if ($HomeSel -lt $Servers.Count) { Open-Profile $Servers[$HomeSel] 'home' }; return }
    # G (Türkçe) / U: seçili sunucunun mod paketini güncelle
    if ((Letter-Key $k) -in 'G', 'U' -and -not $ctrl) { if ($HomeSel -lt $Servers.Count -and (Allow 'homeEnter' 800)) { Start-Update $Servers[$HomeSel] }; return }
    if ($k.Key -eq 'L' -and -not $ctrl) { if (Allow 'lang' 1500) { Switch-Language }; return }
    if ($k.KeyChar -eq '+' -or $k.KeyChar -eq 'n' -or $k.KeyChar -eq 'N') { $script:HomeSel = $Servers.Count; Start-Wizard }
}

function Handle-WizardKey([ConsoleKeyInfo]$k, [bool]$ctrl) {
    $w = $Wiz
    if ($w.Mode -eq 'guncelle' -and $w.Step -in 'ukontrol', 'uonay', 'uindir') { Handle-UpdateKey $k; return }
    if ($w.Step -in 'kaynak', 'hazirla', 'ara', 'arayor', 'sonuc', 'indir') { Handle-SourceKey $k; return }
    switch ($w.Step) {
        'isim' {
            switch ($k.Key) {
                'Enter' { if ($w.Name.Trim()) { $w.Name = $w.Name.Trim(); $w.Step = 'dunya'; $w.Note = $null }; return }
                'Escape' { Drop-Temp $w; $script:Screen = 'home'; Reset-Frame; return }
                'Backspace' { if ($w.Name.Length) { $w.Name = $w.Name.Substring(0, $w.Name.Length - 1) }; return }
            }
            if ($k.KeyChar -and [int]$k.KeyChar -ge 32 -and $w.Name.Length -lt 32) { $w.Name += $k.KeyChar }
        }
        'dunya' {
            $n = (Wizard-WorldOptions).Count
            switch ($k.Key) {
                'UpArrow' { $w.WorldSel = ($w.WorldSel + $n - 1) % $n; $w.Note = $null }
                'DownArrow' { $w.WorldSel = ($w.WorldSel + 1) % $n; $w.Note = $null }
                'Enter' {
                    if ((Wizard-WorldOptions)[$w.WorldSel][1] -eq '*kendi*' -and (-not $w.WorldSrc -or -not $TestFrame)) {
                        # Kendi dünyan: klasöründeki level.dat ya da .zip dosyası
                        $pick = if ($TestFrame) { $null } else { [SyHost.Native]::PickFile((L 'Dünyanı seç: klasöründeki level.dat ya da .zip'), (L 'Minecraft dünyası (level.dat, *.zip)|level.dat;*.zip')) }
                        Reset-Frame
                        if (-not $pick) { $w.Note = $(if (-not $w.WorldSrc) { (L 'Dosya seçilmedi.') } else { $null }); if (-not $w.WorldSrc) { return } }
                        elseif (-not [SyHost.PackTools]::IsWorld($pick)) { $w.Note = (L 'Seçilen dosya bir Minecraft dünyası değil (level.dat ya da içinde level.dat olan .zip).'); return }
                        else { $w.WorldSrc = $pick }
                    }
                    $w.Note = $null; $w.Step = $(if (Wiz-NewWorld $w) { 'dunyaayar' } else { 'ekstra' })
                }
                'Escape' { $w.Step = 'isim'; $w.Note = $null }
            }
        }
        'dunyaayar' {
            $wo = $w.World
            switch ($k.Key) {
                'UpArrow' { $wo.Field = ($wo.Field + [SyHost.WorldOpts]::FieldCount - 1) % [SyHost.WorldOpts]::FieldCount; return }
                'DownArrow' { $wo.Field = ($wo.Field + 1) % [SyHost.WorldOpts]::FieldCount; return }
                'LeftArrow' { $wo.Change(-1); return }
                'RightArrow' { $wo.Change(1); return }
                'Backspace' { $wo.Back(); return }
                'Enter' { $w.Note = $null; $w.Step = 'ekstra'; return }
                'Escape' { $w.Note = $null; $w.Step = 'dunya'; return }
            }
            if ($k.KeyChar -and [int]$k.KeyChar -ge 32) { $wo.TypeChar($k.KeyChar) }
        }
        'ekstra' {
            switch (Letter-Key $k) {
                'S' { Wiz-AddExtra $w.Shaders (L 'Shader pack seç (.zip)') }
                'R' { Wiz-AddExtra $w.Resources (L 'Resource pack seç (.zip)') }
                { $_ -in 'Delete', 'Backspace' } { $w.Shaders.Clear(); $w.Resources.Clear(); $w.Note = $null }
                'Enter' { $w.Note = $null; $w.Step = 'onay' }
                'Escape' { $w.Note = $null; $w.Step = $(if (Wiz-NewWorld $w) { 'dunyaayar' } else { 'dunya' }) }
            }
        }
        'onay' {
            switch ($k.Key) {
                'Enter' { Begin-Install }
                'Escape' { $w.Step = 'ekstra' }
            }
        }
        'bitti' {
            switch ($k.Key) {
                'Enter' {
                    Drop-Temp $w
                    if ($w.Mode -eq 'guncelle' -and $w.Server) { $us = $w.Server; $script:Wiz = $null; Enter-Server $us }
                    elseif ($Servers.Count) { $srv = $Servers[$Servers.Count - 1]; $script:Wiz = $null; Enter-Server $srv }
                }
                'Escape' { Drop-Temp $w; $script:Wiz = $null; $script:Screen = 'home'; Reset-Frame }
            }
        }
        'hata' { if ($k.Key -in 'Enter', 'Escape') { Drop-Temp $w; $script:Wiz = $null; $script:Screen = 'home'; Reset-Frame } }
    }
}

# ---------- Çizim: ortak ----------
function New-Badges {
    @{
        info = @((L 'BİLGİ'), $c.dim, $c.soft); warn = @((L 'UYARI'), $c.yellow, (Rgb 253 230 138)); error = @((L 'HATA'), $c.red, (Rgb 254 202 202))
        panel = @('SYHOST', $c.brass, $c.brass); ok = @('SYHOST', $c.green, (Rgb 187 247 208)); join = @((L 'GİRİŞ'), $c.green, $c.green)
        leave = @((L 'ÇIKIŞ'), $c.orange, $c.orange); chat = @((L 'SOHBET'), $c.cyan, $c.cyan); cmd = @((L 'KOMUT'), $c.violet, $c.violet)
    }
}
$Badge = New-Badges
# Konsoldaki rozet sütununun genişliği: dilin en geniş rozeti, en az 6 (Japonca 8)
function Get-BadgeW { $m = 6; foreach ($b in $Badge.Values) { $v = VLen $b[0]; if ($v -gt $m) { $m = $v } }; $m }
$BadgeW = Get-BadgeW
function Card([string]$title, [string[]]$lines, [int]$w) {
    $bc = $c.dark
    $top = $bc + '╭─ ' + $R + $Bo + $c.brass + $title + $R + ' ' + $bc + ('─' * [Math]::Max(0, $w - (VLen $title) - 5)) + '╮' + $R
    $out = @($top)
    foreach ($l in $lines) { $out += $bc + '│' + $R + ' ' + (PadV $l ($w - 4)) + ' ' + $bc + '│' + $R }
    $out += $bc + '╰' + ('─' * ($w - 2)) + '╯' + $R
    , $out
}
function Fmt-Dur([TimeSpan]$t) { '{0:00}:{1:00}:{2:00}' -f [int][Math]::Floor($t.TotalHours), $t.Minutes, $t.Seconds }
function Fmt-When([string]$when) {
    if (-not $when) { return (L 'hiç açılmadı') }
    try { $d = [datetime]::ParseExact($when, 'yyyy-MM-dd HH:mm', $null) } catch { return $when }
    if ($d.Date -eq (Get-Date).Date) { return (L 'bugün ') + $d.ToString('HH:mm') }
    if ($d.Date -eq (Get-Date).Date.AddDays(-1)) { return (L 'dün ') + $d.ToString('HH:mm') }
    $d.ToString('dd.MM.yyyy')
}
function Rule([string]$label, [int]$W, [string]$extra = '') {
    $n = [Math]::Max(0, $W - (VLen $label) - 4 - (VLen $extra))
    $pos = ((T) * 38) % [Math]::Max(1, $n + 24) - 12
    $sb = New-Object Text.StringBuilder
    for ($i = 0; $i -lt $n; $i++) {
        $k = [Math]::Max(0.0, 1.0 - [Math]::Abs($i - $pos) / 10.0)
        $cr = [int](58 + 197 * $k); $cg = [int](58 - 18 * $k); $cb = [int](64 - 14 * $k)
        [void]$sb.Append("$E[38;2;$cr;$cg;${cb}m─")
    }
    $c.dark + '── ' + $R + $Bo + (Shimmer $label @(239, 55, 66) @(255, 255, 255) 9 3) + $R + ' ' + $sb.ToString() + $R + $extra
}
function Key([string]$key, [string]$what) { $c.brass + $key + $R + $c.dim + " $what  " + $R }

# ---------- Çizim: açılış ----------
$LogoLetters = @('S', 'Y', 'H', 'O', 'S', 'T')
# Tek bir logo satırını renklendir: k = beyazlık (0..1), fade = karartma (0..1)
function Color-LogoLine([string]$line, [int]$r0, [double]$k, [double]$fade = 0) {
    $sb = New-Object Text.StringBuilder
    $now = T
    for ($i = 0; $i -lt $line.Length; $i++) {
        $ch = $line[$i]
        if ($ch -eq ' ') { [void]$sb.Append(' '); continue }
        $wave = ([Math]::Sin(($i / 7.0) - $now * 2.6 + $r0 * 0.35) + 1) / 2
        if ($ch -eq [char]0x2588) { $cr = 175 + 80 * $wave; $cg = 18 + 70 * [Math]::Pow($wave, 3); $cb = 30 + 70 * [Math]::Pow($wave, 3) }
        else { $cr = 70 + 40 * $wave; $cg = 14; $cb = 20 }
        $cr = $cr + (255 - $cr) * $k; $cg = $cg + (255 - $cg) * $k; $cb = $cb + (255 - $cb) * $k
        $cr = [int]($cr + (24 - $cr) * $fade); $cg = [int]($cg + (24 - $cg) * $fade); $cb = [int]($cb + (28 - $cb) * $fade)
        [void]$sb.Append("$E[38;2;$cr;$cg;${cb}m$ch")
    }
    [void]$sb.Append($R); $sb.ToString()
}
function Render-LogoDrop([double]$el) {
    $rows = New-Object System.Collections.Generic.List[string]
    $landAll = 5 * 0.11 + 0.38
    $flash = if ($el -gt $landAll) { [Math]::Max(0.0, 1.0 - ($el - $landAll) / 0.45) } else { 0.0 }
    $shine = if ($el -gt $landAll + 0.25 -and $el -lt $landAll + 1.4) { (($el - $landAll - 0.25) / 1.15) * ($LogoW + 16) - 8 } else { -100 }
    for ($r0 = 0; $r0 -lt 6; $r0++) {
        $line = ''
        $ks = New-Object System.Collections.Generic.List[double]
        for ($L = 0; $L -lt 6; $L++) {
            $glyph = $Font[$LogoLetters[$L]]; $wd = $glyph[0].Length
            $pp = [Math]::Min(1.0, [Math]::Max(0.0, ($el - $L * 0.11) / 0.38))
            $ease = 1 - [Math]::Pow(1 - $pp, 3)
            $off = [int][Math]::Round((1 - $ease) * 7)
            $src = $r0 - $off
            $seg = if ($pp -gt 0 -and $src -ge 0 -and $src -le 5) { $glyph[$src] } else { ' ' * $wd }
            # harf inerken beyaz, indikten sonra kırmızıya döner
            $land = [Math]::Max(0.0, 1.0 - [Math]::Max(0.0, $el - ($L * 0.11 + 0.38)) / 0.3)
            $kk = if ($pp -lt 1) { 0.85 } else { 0.85 * $land }
            for ($q = 0; $q -lt $wd; $q++) { $ks.Add($kk) }
            $line += $seg
        }
        $sb = New-Object Text.StringBuilder
        $now = T
        for ($i = 0; $i -lt $line.Length; $i++) {
            $ch = $line[$i]
            if ($ch -eq ' ') { [void]$sb.Append(' '); continue }
            $wave = ([Math]::Sin(($i / 7.0) - $now * 2.6 + $r0 * 0.35) + 1) / 2
            if ($ch -eq [char]0x2588) { $cr = 175 + 80 * $wave; $cg = 18 + 70 * [Math]::Pow($wave, 3); $cb = 30 + 70 * [Math]::Pow($wave, 3) }
            else { $cr = 70 + 40 * $wave; $cg = 14; $cb = 20 }
            $k = [Math]::Max($ks[$i], $flash * 0.7)
            $d = [Math]::Abs(($i - $r0 * 0.8) - $shine); if ($d -lt 5) { $k = [Math]::Max($k, 1 - $d / 5) }
            $cr = [int]($cr + (255 - $cr) * $k); $cg = [int]($cg + (255 - $cg) * $k); $cb = [int]($cb + (255 - $cb) * $k)
            [void]$sb.Append("$E[38;2;$cr;$cg;${cb}m$ch")
        }
        [void]$sb.Append($R); $rows.Add($sb.ToString())
    }
    , $rows
}

# ---------- Gökyüzü: rastgele kayan yıldızlar (meteorlar) + hafif yanıp sönen yıldızlar ----------
$Meteors = New-Object System.Collections.Generic.List[hashtable]
$MeteorRows = @{}; $MeteorLastT = 0.0; $MeteorNextSpawn = 0.0
$Stars = @{}; $StarsSize = ''; $TwinkleOn = $false

function Update-Sky([int]$W, [int]$H, [double]$perSec, [int]$maxN, [bool]$twinkle, [double]$bright = 1.0) {
    $now = T
    $dt = [Math]::Min(0.15, [Math]::Max(0.0, $now - $script:MeteorLastT)); $script:MeteorLastT = $now
    $script:TwinkleOn = $twinkle
    # arka plandaki yıldızlar (ekran boyutu değişince yeniden dağıt)
    if ($twinkle -and $script:StarsSize -ne "$W,$H") {
        $script:Stars = @{}; $script:StarsSize = "$W,$H"
        $count = [int]($W * $H * 0.010)
        for ($i = 0; $i -lt $count; $i++) { $ry = $Rnd.Next(0, $H); if (-not $Stars.ContainsKey($ry)) { $Stars[$ry] = New-Object System.Collections.Generic.List[object] }; $Stars[$ry].Add(@($Rnd.Next(0, $W), ($Rnd.NextDouble() * 100))) }
    }
    # yeni meteor: rastgele aralıklarla (üstel dağılım)
    if ($perSec -gt 0 -and $now -ge $script:MeteorNextSpawn) {
        if ($Meteors.Count -lt $maxN) {
            $dir = if ($Rnd.NextDouble() -lt 0.7) { -1 } else { 1 }
            $vy = 7 + $Rnd.NextDouble() * 9
            $Meteors.Add(@{
                x = [double]($Rnd.Next([int]($W * 0.1), $W + 10)); y = [double]($Rnd.Next(-2, [int][Math]::Max(1, $H * 0.45)))
                vx = $dir * $vy * (1.8 + $Rnd.NextDouble() * 1.2); vy = $vy; len = $Rnd.Next(5, 12)
                age = 0.0; life = 0.7 + $Rnd.NextDouble() * 1.1
            })
            if ($dir -gt 0) { $Meteors[$Meteors.Count - 1].x = [double]($Rnd.Next(-10, [int]($W * 0.9))) }
        }
        $script:MeteorNextSpawn = $now + (-[Math]::Log(1 - $Rnd.NextDouble() * 0.999)) / $perSec
    }
    # hareket ettir, ömrü bitenleri sil
    for ($i = $Meteors.Count - 1; $i -ge 0; $i--) {
        $m = $Meteors[$i]
        $m.x += $m.vx * $dt; $m.y += $m.vy * $dt; $m.age += $dt
        if ($m.age -gt $m.life -or $m.y -gt $H + $m.len -or $m.x -lt -20 -or $m.x -gt $W + 20) { $Meteors.RemoveAt($i) }
    }
    # hücrelere dök: kafa beyaz, kuyruk kırmızıdan karanlığa
    $rowsMap = @{}
    foreach ($m in $Meteors) {
        $fade = 1.0 - [Math]::Max(0.0, ($m.age - $m.life * 0.6) / ($m.life * 0.4))
        $fade = [Math]::Min($fade, [Math]::Min(1.0, $m.age / 0.12)) * $bright
        $sx = if ($m.vx -lt 0) { 1.0 } else { -1.0 }
        $sy = - [Math]::Abs($m.vy / $m.vx)
        for ($k = $m.len; $k -ge 0; $k--) {
            $col = [int][Math]::Round($m.x + $sx * $k); $row = [int][Math]::Round($m.y + $sy * $k)
            if ($row -lt 0 -or $row -ge $H -or $col -lt 0 -or $col -ge $W) { continue }
            $t = $k / [double]$m.len
            if ($t -lt 0.15) { $cr = 255; $cg = 235; $cb = 230 } elseif ($t -lt 0.5) { $q = ($t - 0.15) / 0.35; $cr = 255 - 20 * $q; $cg = 235 - 190 * $q; $cb = 230 - 175 * $q } else { $q = ($t - 0.5) / 0.5; $cr = 235 - 170 * $q; $cg = 45 - 30 * $q; $cb = 55 - 35 * $q }
            $cr = [int](12 + ($cr - 12) * $fade); $cg = [int](12 + ($cg - 12) * $fade); $cb = [int](12 + ($cb - 12) * $fade)
            $ch = if ($k -eq 0) { '●' } elseif ($t -lt 0.35) { '•' } else { '·' }
            if (-not $rowsMap.ContainsKey($row)) { $rowsMap[$row] = @{} }
            $rowsMap[$row][$col] = "$E[38;2;$cr;$cg;${cb}m$ch"
        }
    }
    $script:MeteorRows = $rowsMap
}

# Bir satırın [x0, x1) aralığındaki gökyüzü parçası
function Sky-Seg([int]$row, [int]$x0, [int]$x1) {
    if ($x1 -le $x0) { return '' }
    $marks = New-Object 'System.Collections.Generic.SortedDictionary[int,string]'
    if ($TwinkleOn -and $Stars.ContainsKey($row)) {
        $now = T
        foreach ($sv in $Stars[$row]) {
            $col = [int]$sv[0]; $seed = [double]$sv[1]
            if ($col -lt $x0 -or $col -ge $x1) { continue }
            $b = ([Math]::Sin($now * (0.8 + ($seed % 7) * 0.25) + $seed) + 1) / 2
            if ($b -gt 0.45) { $v = [int](40 + 70 * ($b - 0.45) / 0.55); $marks[$col] = "$E[38;2;$($v + 20);$([int]($v * 0.35));$([int]($v * 0.4))m·" }
        }
    }
    if ($MeteorRows.ContainsKey($row)) { foreach ($kv in $MeteorRows[$row].GetEnumerator()) { if ($kv.Key -ge $x0 -and $kv.Key -lt $x1) { $marks[$kv.Key] = $kv.Value } } }
    if ($marks.Count -eq 0) { return ' ' * ($x1 - $x0) }
    $sb = New-Object Text.StringBuilder; $pos = $x0
    foreach ($kv in $marks.GetEnumerator()) { if ($kv.Key -gt $pos) { [void]$sb.Append(' ' * ($kv.Key - $pos)) }; [void]$sb.Append($kv.Value); $pos = $kv.Key + 1 }
    if ($pos -lt $x1) { [void]$sb.Append($R).Append(' ' * ($x1 - $pos)) }
    [void]$sb.Append($R); $sb.ToString()
}
function Sky-Row([int]$row, [int]$W, [string]$text, [int]$col) {
    if (-not $text) { return Sky-Seg $row 0 $W }
    $len = VLen $text
    (Sky-Seg $row 0 $col) + $text + $R + (Sky-Seg $row ($col + $len) $W)
}

$SplashLen = 2.6
function Render-Splash([int]$W, [int]$H) {
    $rows = New-Object System.Collections.Generic.List[string]
    $el = (T) - $SplashStart
    $top = [int][Math]::Max(1, ($H - 14) / 2)
    Update-Sky $W $H 2.6 6 $true
    # içerik: satır -> (metin, başlangıç sütunu)
    $items = @{}
    $lc = [int][Math]::Max(0, ($W - $LogoW) / 2)
    $li = 0; foreach ($l in (Render-LogoDrop $el)) { $items[$top + $li] = @($l, $lc); $li++ }
    $tag = (L 'modlu Minecraft sunucu merkezi')
    $typed = $tag.Substring(0, [int][Math]::Min($tag.Length, [Math]::Max(0, ($el - 1.0) * 34)))
    $caret = if ($el -gt 0.9 -and ($typed.Length -lt $tag.Length -or [int]((T) * 3) % 2 -eq 0)) { $c.brass + '▌' } else { ' ' }
    $tc = [int][Math]::Max(0, ($W - (VLen $tag)) / 2)   # ekran genişliğine göre (Japonca 2 sütun)
    $items[$top + 7] = @(($c.text + $typed + $caret + (' ' * ((VLen $tag) - (VLen $typed)))), $tc)
    $pct = [Math]::Min(100, $el / ($SplashLen - 0.2) * 100)
    $items[$top + 9] = @((BarP $pct 30), [int][Math]::Max(0, ($W - 30) / 2))
    $word = if ($pct -lt 100) { (L 'hazırlanıyor') } else { (L 'hazır       ') }
    $items[$top + 10] = @(($c.brass + $(if ($pct -lt 100) { Spin } else { '✓' }) + $R + ' ' + (Shimmer $word @(120, 120, 126) @(255, 255, 255))), [int][Math]::Max(0, ($W - 16) / 2))
    for ($r1 = 0; $r1 -lt $H; $r1++) {
        if ($items.ContainsKey($r1)) { $rows.Add((Sky-Row $r1 $W $items[$r1][0] $items[$r1][1])) }
        else { $rows.Add((Sky-Seg $r1 0 $W)) }
    }
    , $rows
}

# ---------- Kapanış: logo kıvılcımlara dağılır ----------
$OutroStart = 0.0; $OutroLen = 2.0
function Start-Outro {
    if (-not $TestFrame -and -not [SyHost.Native]::Visible) { $script:Quit = $true; return }
    $script:Screen = 'outro'; $script:OutroStart = T
    Reset-Frame
}
function Noise([int]$x, [int]$y) { $v = [Math]::Sin($x * 12.9898 + $y * 78.233) * 43758.5453; $v - [Math]::Floor($v) }
function Render-Outro([int]$W, [int]$H) {
    $rows = New-Object System.Collections.Generic.List[string]
    $el = (T) - $OutroStart
    $p = [Math]::Min(1.0, $el / ($OutroLen - 0.35))
    $top = [int][Math]::Max(1, ($H - 12) / 2)
    for ($i = 0; $i -lt $top; $i++) { $rows.Add('') }
    $pad = ' ' * [int][Math]::Max(0, ($W - $LogoW) / 2)
    for ($r0 = 0; $r0 -lt 6; $r0++) {
        $src = $LogoPlain[$r0]; $chars = New-Object char[] $src.Length
        for ($i = 0; $i -lt $src.Length; $i++) {
            $n = Noise $i $r0
            # önce sağdan sola bir dalga, sonra rastgele dağılma
            $thr = $p * 1.25 - (1 - $i / [double]$LogoW) * 0.25
            if ($src[$i] -eq ' ' -or $n -lt $thr) { $chars[$i] = ' ' }
            elseif ($n -lt $thr + 0.08) { $chars[$i] = '·' }
            else { $chars[$i] = $src[$i] }
        }
        $line = New-Object string (, $chars)
        $flash = [Math]::Max(0.0, 1.0 - $el / 0.25) * 0.8
        $rows.Add($pad + (Color-LogoLine $line $r0 $flash ([Math]::Min(1.0, $p * 0.9))))
    }
    $rows.Add('')
    $msg = (L 'görüşürüz')
    $fade = [Math]::Min(1.0, [Math]::Max(0.0, ($el - 0.9) / 0.7))
    $base = [int](240 - 200 * $fade)
    $rows.Add((' ' * [int][Math]::Max(0, ($W - (VLen $msg)) / 2)) + (Shimmer $msg @($base, $base, $base) @(255, [int](70 + 150 * $fade), [int](80 + 140 * $fade)) 14 3))
    $rows.Add('')
    $rows.Add((' ' * [int][Math]::Max(0, ($W - 22) / 2)) + $c.dark + (L 'sunucular kapalı · ') + $c.copper + '■' + $R)
    , $rows
}

# ---------- Çizim: ana menü ----------
function Render-Home([int]$W, [int]$H) {
    $rows = New-Object System.Collections.Generic.List[string]
    $logo = Render-Logo 1.0 (Logo-Shine)
    $info = @(
        ($Bo + $c.brass + (L 'SUNUCU MERKEZİ') + $R),
        ($c.dim + "v$VersionText  ·  $Edition  ·  sykait" + $R),
        ($c.dark + ('─' * 38) + $R),
        ($c.soft + (L 'Arkadaş adresi  ') + $R + $(if ($HasFriendAddr) { $Bo + $c.cyan + $FriendAddr } else { $c.dim + (L 'henüz yok') }) + $R),
        ($c.soft + (L 'Dış erişim      ') + $R + $(if (PlayitOn) { $c.green + (L '● açık (playit)') } elseif ($HasFriendAddr) { $c.yellow + (L '● bağlanıyor') } else { $c.yellow + (L '● kurulu değil') + $c.dim + (L '  (F9 ayarlar)') }) + $R),
        ($c.soft + (L 'Bilgisayar      ') + $R + $c.text + ((L '{0:0.0} GB boş') -f ($SysFree / 1GB)) + $R + $c.dim + (' / {0:0} GB' -f ($TotalRam / 1GB)) + $R)
    )
    $rows.Add('')
    for ($i = 0; $i -lt 6; $i++) { $rows.Add('    ' + $logo[$i] + $(if ($W -ge $LogoW + 52) { '        ' + $info[$i] } else { '' })) }
    $rows.Add('')
    $rows.Add((Rule (L 'SUNUCULARIN') $W ($c.dim + (L ' {0} sunucu ' $Servers.Count) + $R)))
    $rows.Add('')
    $sel = [Math]::Min($HomeSel, $Servers.Count)
    $pulse = ([Math]::Sin((T) * 4) + 1) / 2
    $hlBg = "$E[48;2;$([int](45 + 35 * $pulse));$([int](14 + 6 * $pulse));$([int](20 + 8 * $pulse))m"
    for ($i = 0; $i -le $Servers.Count; $i++) {
        $isSel = ($i -eq $sel)
        if ($i -lt $Servers.Count) {
            $sv = $Servers[$i]
            if (-not $ModCountCache.ContainsKey($sv.id)) { $ModCountCache[$sv.id] = Get-ModCount $sv.klasor }
            $icon = if ($isSel) { $c.brass + (Spin 6) } else { $c.dark + '⬡' }
            $name = Fit-V ([string]$sv.ad) 22   # ekran genişliğine göre: Japonca adlar da hizalı
            $meta = (L '{0} {1} · {2} mod' $LoaderName[$sv.loader] $sv.mc $ModCountCache[$sv.id])
            $line = '  ' + $(if ($isSel) { $c.brass + $Bo + '❯' } else { ' ' }) + $R + ' ' + $icon + $R + ' ' + $(if ($isSel) { $Bo + $c.text } else { $c.soft }) + $name + $R + '  ' + $c.dim + $meta + (' ' * [Math]::Max(0, 32 - (VLen $meta))) + $R + '  ' + $c.dark + (L 'son açılış: ') + $R + $c.soft + (Fmt-When $sv.sonAcilis) + $R
        } else {
            $line = '  ' + $(if ($isSel) { $c.green + $Bo + '❯' } else { ' ' }) + $R + ' ' + $c.green + '+' + $R + ' ' + $(if ($isSel) { $Bo + $c.green } else { $c.soft }) + (L 'Yeni sunucu ekle') + $R + $c.dim + (L '   bir .mrpack dosyası seçip kur') + $R
        }
        if ($isSel) { $vl = VLen $line; $line = $hlBg + $line.Replace($R, $R + $hlBg) + (' ' * [Math]::Max(0, $W - 1 - $vl)) + $R }
        $rows.Add($line)
    }
    $rows.Add('')

    # Seçili sunucu ayrıntısı
    if ($HomeMode -eq 'sil' -and $sel -lt $Servers.Count) {
        $sv = $Servers[$sel]
        foreach ($l in (Card (L 'LİSTEDEN KALDIR') @(
            ($Bo + $c.red + (L '{0} listeden kaldırılsın mı?' $sv.ad) + $R),
            ($c.soft + (L 'Dosyaları silinmez, klasörü yerinde kalır:') + $R),
            ($c.dim + $sv.klasor + $R),
            '',
            ((Pill '200;30;45' '255;255;255' 'Enter') + $c.text + (L ' Evet, kaldır    ') + $R + (Pill '50;50;56' '235;235;235' (L 'herhangi bir tuş')) + $c.text + (L ' Vazgeç') + $R)
        ) ([Math]::Min($W, 90)))) { $rows.Add(' ' + $l) }
    } elseif ($sel -lt $Servers.Count) {
        $sv = $Servers[$sel]
        if (-not $WorldSizeCache.ContainsKey($sv.id)) {
            $wd = Join-Path $sv.klasor 'world'
            $WorldSizeCache[$sv.id] = if (Test-Path -LiteralPath $wd) { '{0:0} MB' -f ((Get-ChildItem -LiteralPath $wd -Recurse -File -ErrorAction SilentlyContinue | Measure-Object Length -Sum).Sum / 1MB) } else { (L 'henüz oluşmadı') }
        }
        $pk = if ($PackKeys -contains $sv.paket) { $sv.paket } else { 'normal' }
        foreach ($l in (Card (Up $sv.ad) @(
            ($c.soft + (L 'Sürüm     ') + $R + $c.text + "Minecraft $($sv.mc)  ·  $($LoaderName[$sv.loader]) $($sv.loaderSurum)" + $R),
            ($c.soft + (L 'Paket     ') + $R + $Bo + $PackColor[$pk] + (PackName $pk) + $R + $c.dim + (L '   ·   Java {0}   ·   dünya {1}' $sv.java $WorldSizeCache[$sv.id]) + $R),
            ($c.soft + (L 'Klasör    ') + $R + $c.dim + $sv.klasor + $R),
            ($c.brass + 'Enter' + $R + $c.dim + (L ' aç') + $R + $c.dark + '  ·  ' + $R + $c.brass + $(if ($LangCode -eq 'tr') { 'G' } else { 'U' }) + $R + $c.dim + (L ' mod paketini güncelle') + $R + $c.dark + '  ·  ' + $R + $c.brass + 'P' + $R + $c.dim + (L ' profil') + $R)
        ) ([Math]::Min($W, 90)))) { $rows.Add(' ' + $l) }
    } else {
        foreach ($l in (Card (L 'YENİ SUNUCU') @(
            ($c.text + (L "Enter'a bas, Modrinth paketini (.mrpack) seç.") + $R),
            ($c.soft + (L 'Java, mod yükleyici, modlar ve ayarlar kendiliğinden kurulur.') + $R),
            ($c.dim + (L 'Desteklenen: NeoForge · Forge · Fabric') + $R),
            ($c.brass + (L "Gereken tek şey: mod paketi, dünya, shader ve resource pack'ler.") + $R)
        ) ([Math]::Min($W, 90)))) { $rows.Add(' ' + $l) }
    }
    if ($HomeMsg -and (Get-Date) -lt $HomeMsgUntil) { $rows.Add(''); $rows.Add('  ' + $c.yellow + '● ' + $HomeMsg + $R) }

    while ($rows.Count -lt $H - 2) { $rows.Add('') }
    Update-Sky $W $H 0.07 1 $false 0.75
    for ($r1 = 0; $r1 -lt $rows.Count; $r1++) { if ($rows[$r1] -eq '') { $rows[$r1] = Sky-Seg $r1 0 $W } }
    $rows.Add($c.dark + ('─' * $W) + $R)
    $rows.Add(' ' + (Key '↑↓' (L 'seç')) + (Key 'Enter' (L 'aç')) + (Key '+' (L 'yeni sunucu')) + (Key 'Del' (L 'listeden kaldır')) + (Key 'L' ((L 'dil') + ': ' + $Languages[$LangCode])) + (Key 'F9' (L 'ayarlar')) + (Key 'F2' (L 'gizle')) + $c.dark + '│  ' + $R + (Pill '200;30;45' '255;255;255' (L 'F10 ÇIK')))
    , $rows
}

# ---------- Çizim: sihirbaz ----------
function Render-Wizard([int]$W, [int]$H) {
    $rows = New-Object System.Collections.Generic.List[string]
    $wz = $Wiz
    if ($wz -and $wz.Mode -eq 'guncelle') { $ur = Render-Update $W $H; return , $ur }
    if ($wz -and $wz.Step -in 'kaynak', 'hazirla', 'ara', 'arayor', 'sonuc', 'indir') { $sr = Render-Source $W $H; return , $sr }
    $inf = $wz.Info
    $rows.Add('')
    $rows.Add('  ' + $Bo + $c.brass + (L 'YENİ SUNUCU KURULUMU') + $R + $c.dim + "   $($inf.Name) $($inf.Version)" + $R)
    $labels = @((L 'İsim'), (L 'Dünya'), (L 'Ekstralar'), (L 'Onay'), (L 'Kurulum'))
    $curIdx = switch ($wz.Step) { 'isim' { 0 } 'dunya' { 1 } 'dunyaayar' { 1 } 'ekstra' { 2 } 'onay' { 3 } default { 4 } }
    $rows.Add((Step-Bar $labels $curIdx ($wz.Step -eq 'bitti')))
    $rows.Add('')
    $rows.Add((Rule (L 'PAKET') $W))
    $rows.Add('  ' + $c.soft + (L 'Minecraft ') + $R + $c.text + $inf.Mc + $R + $c.dark + '  ·  ' + $R + $c.soft + (L 'Yükleyici ') + $R + $c.text + "$($LoaderName[$inf.Loader]) $($inf.LoaderVer)" + $R + $c.dark + '  ·  ' + $R + $c.soft + (L 'Sunucu modu ') + $R + $c.text + $inf.Mods + $R + $c.dim + (L ' (+{0} sadece oyuncuda)' $inf.ClientOnly) + $R + $c.dark + '  ·  ' + $R + $c.soft + 'Java ' + $R + $c.text + $inf.Java + $R)
    $rows.Add('')

    switch ($wz.Step) {
        'isim' {
            $rows.Add((Rule (L 'SUNUCUNUN ADI') $W))
            $rows.Add('')
            $rows.Add('  ' + $c.soft + (L 'Listede görünecek isim:') + $R)
            $rows.Add('  ' + $c.brass + $Bo + '❯ ' + $R + $Bo + $c.text + $wz.Name + $R + $c.brass + '▌' + $R)
            $rows.Add('')
            $rows.Add('  ' + $c.dim + (L 'Kurulacağı klasör: {0}' (Safe-FolderName $wz.Name)) + $R)
            $rows.Add('')
            $rows.Add('  ' + (Key 'Enter' (L 'devam')) + (Key 'Esc' (L 'iptal')))
            $rows.Add('')
            $rows.Add((Rule (L 'BİLMEN GEREKEN') $W))
            $rows.Add('')
            foreach ($l in (WordWrap (L "Bir sunucu için sadece şunlar gerekir: mod paketi (.mrpack), dünya, shader ve resource pack'ler.") ($W - 6))) { $rows.Add('  ' + $c.soft + $l + $R) }
            foreach ($l in (WordWrap (L 'Başka dosya göndermene ya da kopyalamana gerek yok; Java, mod yükleyici ve modları SyHost kendisi kurar.') ($W - 6))) { $rows.Add('  ' + $c.dim + $l + $R) }
        }
        'dunya' {
            $rows.Add((Rule (L 'DÜNYA') $W))
            $rows.Add('')
            $rows.Add('  ' + $c.soft + $(if ($inf.Saves.Count) { (L 'Pakette hazır bir dünya var. Nasıl başlayalım?') } else { (L 'Hangi dünyayla başlayalım?') }) + $R)
            $rows.Add('')
            $opts = Wizard-WorldOptions
            for ($i = 0; $i -lt $opts.Count; $i++) {
                $isS = ($i -eq $wz.WorldSel)
                $rows.Add('   ' + $(if ($isS) { $c.brass + $Bo + '❯ ' + $c.text } else { '  ' + $c.soft }) + $opts[$i][0] + $R)
            }
            $rows.Add('')
            if ($wz.Note) { $rows.Add('  ' + $c.yellow + $wz.Note + $R); $rows.Add('') }
            $rows.Add('  ' + (Key '↑↓' (L 'seç')) + (Key 'Enter' (L 'devam')) + (Key 'Esc' (L 'geri')))
        }
        'dunyaayar' {
            $wo = $wz.World
            $rows.Add((Rule (L 'YENİ DÜNYA AYARLARI') $W ($c.dim + (L ' isteğe bağlı ') + $R)))
            $rows.Add('')
            foreach ($l in (WordWrap (L 'Dünya ilk açılışta bu ayarlarla oluşturulur. Hepsi sonradan da (tohum ve dünya türü hariç) sunucu profilinden (F7) değişir.') ($W - 6))) { $rows.Add('  ' + $c.soft + $l + $R) }
            $rows.Add('')
            $wl = @((L 'Tohum'), (L 'Dünya türü'), (L 'Zorluk'), (L 'Oyun modu'), (L 'Hardcore'))
            for ($i = 0; $i -lt [SyHost.WorldOpts]::FieldCount; $i++) {
                $sel = ($i -eq $wo.Field)
                switch ($i) {
                    0 { $v = $(if ($wo.Seed.Length -gt 0) { $c.text + $wo.Seed + $R } else { $c.dim + (L '(boş = rastgele)') + $R }); if ($sel) { $v += $c.brass + '▌' + $R } }
                    1 { $v = $c.text + (L ([SyHost.WorldOpts]::TypeNames[$wo.Type])) + $R }
                    2 { $v = $c.text + (L ([SyHost.WorldOpts]::DiffNames[$wo.Diff])) + $R }
                    3 { $v = $c.text + (L ([SyHost.WorldOpts]::ModeNames[$wo.Mode])) + $R }
                    default { $v = $(if ($wo.Hard) { $c.red + $Bo + (Up (L 'açık')) + $R + $c.dim + (L '   ölen oyuncu bir daha giremez') + $R } else { $c.dim + $Bo + (Up (L 'kapalı')) + $R }) }
                }
                $rows.Add('   ' + $(if ($sel) { $c.brass + $Bo + '❯ ' } else { '  ' }) + $R + $(if ($sel) { $Bo + $c.text } else { $c.soft }) + $wl[$i] + $R + (' ' * [Math]::Max(1, 16 - (VLen $wl[$i]))) + $v + $(if ($sel -and $i -ne 0) { $c.dark + '   ‹ ›' + $R } else { '' }))
            }
            $rows.Add('')
            $rows.Add('  ' + (Key '↑↓' (L 'seç')) + (Key '← →' (L 'değiştir')) + (Key (L 'yaz') (L 'tohum')) + (Key 'Enter' (L 'devam')) + (Key 'Esc' (L 'geri')))
        }
        'ekstra' {
            $rows.Add((Rule (L "SHADER VE RESOURCE PACK'LER") $W ($c.dim + (L ' isteğe bağlı ') + $R)))
            $rows.Add('')
            foreach ($l in (WordWrap (L 'Bunlar oyuncuların bilgisayarında çalışır. SyHost onları sunucu klasörüne (shaderpacks, resourcepacks) koyar; arkadaşlarına oradan gönderebilirsin.') ($W - 6))) { $rows.Add('  ' + $c.soft + $l + $R) }
            $rows.Add('')
            if ($wz.Shaders.Count + $wz.Resources.Count -eq 0) { $rows.Add('   ' + $c.dim + (L 'Henüz bir şey eklenmedi.') + $R) }
            foreach ($f in $wz.Shaders) { $rows.Add('   ' + $c.green + '✓ ' + $R + $c.text + [IO.Path]::GetFileName($f) + $R + $c.dim + '  shader' + $R) }
            foreach ($f in $wz.Resources) { $rows.Add('   ' + $c.green + '✓ ' + $R + $c.text + [IO.Path]::GetFileName($f) + $R + $c.dim + '  resource pack' + $R) }
            $rows.Add('')
            if ($wz.Note) { $rows.Add('  ' + $c.yellow + $wz.Note + $R); $rows.Add('') }
            $rows.Add('  ' + (Key 'S' (L 'shader ekle')) + (Key 'R' (L 'resource pack ekle')) + (Key 'Del' (L 'listeyi temizle')) + (Key 'Enter' (L 'devam')) + (Key 'Esc' (L 'geri')))
        }
        'onay' {
            $rows.Add((Rule (L 'ÖZET') $W))
            $rows.Add('')
            $worldTxt = (Wizard-WorldOptions)[$wz.WorldSel][0]
            $rows.Add('  ' + $c.soft + (L 'İsim       ') + $R + $Bo + $c.text + $wz.Name + $R)
            $rows.Add('  ' + $c.soft + (L 'Klasör     ') + $R + $c.text + (Safe-FolderName $wz.Name) + $R)
            $rows.Add('  ' + $c.soft + (L 'Dünya      ') + $R + $c.text + $worldTxt + $R)
            if (Wiz-NewWorld $wz) { $rows.Add('  ' + $c.soft + (L 'Ayarlar    ') + $R + $c.text + (Wiz-WorldSummary $wz.World) + $R) }
            $rows.Add('  ' + $c.soft + (L 'Ekstralar  ') + $R + $c.text + $(if ($wz.Shaders.Count + $wz.Resources.Count -gt 0) { (L '{0} shader, {1} resource pack' $wz.Shaders.Count $wz.Resources.Count) } else { (L 'yok') }) + $R)
            $rows.Add('  ' + $c.soft + (L 'İndirilecek') + $R + $c.text + (L ' {0} mod' $inf.Mods) + $(if (-not (Find-Java $inf.Java)) { " + Java $($inf.Java)" } else { '' }) + " + $($LoaderName[$inf.Loader])" + $R)
            $rows.Add('')
            $rows.Add('  ' + $c.dim + (L 'Kurarak Minecraft kullanım sözleşmesini (aka.ms/MinecraftEULA) kabul etmiş olursun.') + $R)
            if (-not (Find-Java $inf.Java)) { $rows.Add('  ' + $c.dim + (L 'Java {0} otomatik olarak SyHost klasörüne indirilecek.' $inf.Java) + $R) }
            $rows.Add('')
            $rows.Add('  ' + (Pill '240;240;240' '18;18;20' 'Enter') + $c.text + (L ' Kur   ') + $R + (Pill '50;50;56' '235;235;235' 'Esc') + $c.text + (L ' Geri') + $R)
        }
        { $_ -in 'kurulum', 'bitti', 'hata' } { Wiz-StepsBlock $rows $W }
    }
    while ($rows.Count -lt $H) { $rows.Add('') }
    , $rows
}

# ---------- Sihirbaz yardımcıları ve mod paketi güncelleme (C#: App.Wizard.cs, App.Update.cs) ----------
# Ortak kısım: SyHost.Packs.cs ([SyHost.PackTools])
function New-WizState([string]$step, $info, [string]$name, [int]$worldSel) {
    [pscustomobject]@{
        Step = $step; Mode = 'kur'; Info = $info; Name = $name; WorldSel = $worldSel; Sync = $null; PS = $null; Handle = $null; Target = $null; StartedAt = $null
        WorldSrc = $null; Shaders = (New-Object System.Collections.Generic.List[string]); Resources = (New-Object System.Collections.Generic.List[string]); World = (New-Object SyHost.WorldOpts); TempPack = $null; Hits = (New-Object System.Collections.Generic.List[object])
        Post = $null; PostBase = 0; Note = $null; Server = $null; Check = $null; Dl = $null; CheckRes = $null
        OldVer = $null; NewVer = $null; DlPath = $null; Staging = $null; Report = $null
    }
}
function Wiz-AddExtra($list, [string]$title) {
    if ($TestFrame) { return }
    $pick = [SyHost.Native]::PickFile($title, (L 'Paket (*.zip)|*.zip'))
    Reset-Frame
    if (-not $pick) { return }
    $dup = $false; foreach ($x in $list) { if ([string]::Equals($x, $pick, [StringComparison]::OrdinalIgnoreCase)) { $dup = $true } }
    if (-not $dup) { $list.Add($pick) }
    $Wiz.Note = $null
}
# Adım çubuğu: "1 İsim  ›  2 Dünya  ›  ..."
function Step-Bar([string[]]$labels, [int]$curIdx, [bool]$done) {
    $sb = '  '
    for ($i = 0; $i -lt $labels.Count; $i++) {
        $col = if ($i -lt $curIdx -or $done) { $c.green } elseif ($i -eq $curIdx) { $c.brass + $Bo } else { $c.dark }
        $sb += $col + "$($i + 1) $($labels[$i])" + $R + $c.dark + $(if ($i -lt $labels.Count - 1) { '  ›  ' } else { '' }) + $R
    }
    $sb
}
# Kurulum adımları ve sonucu (kurulum, bitti, hata); güncellemede de kullanılır
function Wiz-StepsBlock($rows, [int]$W) {
    $wz = $Wiz; $sy = $wz.Sync
    $upd = ($wz.Mode -eq 'guncelle')
    $rows.Add((Rule (L 'KURULUM') $W ($c.dim + ' ' + (Fmt-Dur ((Get-Date) - $wz.StartedAt)) + ' ' + $R)))
    $rows.Add('')
    $stIdx = -1
    foreach ($st in $sy.Steps) {
        $stIdx++
        $mark = switch ([int]$st.S) { 2 { $c.green + $Bo + '✓' } 1 { $c.brass + (Spin) } 3 { $c.red + $Bo + 'x' } default { $c.dark + '·' } }
        $txt = if ([int]$st.S -eq 1) { Shimmer $st.N @(229, 231, 235) @(255, 70, 80) } elseif ([int]$st.S -eq 2) { $c.soft + $st.N } elseif ([int]$st.S -eq 3) { $c.red + $st.N } else { $c.dark + $st.N }
        $rows.Add('   ' + $mark + $R + '  ' + $txt + $R)
        if ([int]$st.S -eq 1 -and $stIdx -eq 3) { $rows.Add('      ' + (BarP $sy.Pct 30) + ' ' + $c.brass + $Bo + "%$($sy.Pct)" + $R + $c.dim + "  $($sy.Count)" + $R) }
    }
    $rows.Add('')
    if ($wz.Step -eq 'kurulum') {
        $rows.Add('   ' + $c.dim + $sy.Detail + $R)
        $rows.Add('')
        $rows.Add('   ' + $c.brass + (Pulse) + $R + ' ' + (Shimmer ((Verb) + '…') @(110, 110, 120) @(255, 60, 70)))
    } elseif ($wz.Step -eq 'bitti') {
        if ($upd) {
            $rows.Add('   ' + $Bo + $c.green + (L '{0} güncellendi: {1} → {2}' $wz.Name $(if ($wz.OldVer) { $wz.OldVer } else { '?' }) $wz.NewVer) + $R)
            if ($wz.Report -and $wz.Report.Kept -gt 0) { foreach ($l in (WordWrap (L '{0} ayar dosyasını sen değiştirdiğin için korudum; paketin yeni hâli yanında .yeni olarak duruyor.' $wz.Report.Kept) ($W - 8))) { $rows.Add('   ' + $c.yellow + $l + $R) } }
            if ($wz.Report) { $rows.Add('   ' + $c.dim + (L 'Yedek: {0}' $wz.Report.BackupZip) + $R) }
        } else { $rows.Add('   ' + $Bo + $c.green + (L '{0} hazır!' $wz.Name) + $R) }
        if (@($sy.Failed).Count) { $rows.Add('   ' + $c.yellow + (L 'Şu modlar indirilemedi: {0}' ((@($sy.Failed)) -join ', ')) + $R) }
        $rows.Add('')
        $rows.Add('   ' + (Pill '240;240;240' '18;18;20' 'Enter') + $c.text + (L ' Sunucuyu şimdi aç   ') + $R + (Pill '50;50;56' '235;235;235' 'Esc') + $c.text + (L ' Ana menü') + $R)
    } else {
        $rows.Add('   ' + $Bo + $c.red + $(if ($upd) { (L 'Güncelleme tamamlanamadı:') } else { (L 'Kurulum tamamlanamadı:') }) + $R)
        foreach ($l in (WordWrap ([string]$sy.Error) ($W - 8))) { $rows.Add('   ' + $c.red + $l + $R) }
        $rows.Add('')
        if ($upd) { $rows.Add('   ' + $c.dim + (L 'Yedekler: {0}' ([IO.Path]::Combine([string]$wz.Server.klasor, 'yedekler'))) + $R) }
        else { $rows.Add('   ' + $c.dim + (L 'Yarım kalan klasör: {0}' $wz.Target) + $R) }
        $rows.Add('   ' + (Pill '50;50;56' '235;235;235' 'Enter') + $c.text + (L ' Ana menüye dön') + $R)
    }
}
# Kurulumdan sonraki adımların bilgileri (kur ve guncelle)
function Get-PostArgs($w) {
    $a = New-Object SyHost.PackPostArgs
    $a.Mode = [string]$w.Mode; $a.Mrpack = [string]$w.Info.Path; $a.Name = [string]$w.Info.Name; $a.Version = [string]$w.Info.Version
    $a.Mc = [string]$w.Info.Mc; $a.Loader = [string]$w.Info.Loader; $a.LoaderVer = [string]$w.Info.LoaderVer
    if ($w.Mode -eq 'guncelle') { $a.ServerDir = [string]$w.Server.klasor; $a.StagingDir = [string]$w.Staging; $a.DeleteAfter = $w.DlPath }
    else { $a.ServerDir = [string]$w.Target; $a.WorldSrc = $w.WorldSrc; $a.Shaders = [string[]]@($w.Shaders); $a.Resources = [string[]]@($w.Resources) }
    $a
}
# Kurulum işini arka planda başlat (InstallJob.ps1); yeni sunucu kurulumu ve güncelleme ortak kullanır
function Start-InstallJob($w, $info, [string]$target, [string]$worldName, $sync, [string]$worldOpts = '') {
    $tt = New-Object System.Collections.Hashtable ([StringComparer]::Ordinal)
    foreach ($k in $InstallTextKeys) { $tt[$k] = L $k }
    $inf = @{ Path = [string]$info.Path; Mc = [string]$info.Mc; Loader = [string]$info.Loader; LoaderVer = [string]$info.LoaderVer; Imported = [bool]$info.Imported }
    $ps = [powershell]::Create()
    [void]$ps.AddCommand((Join-Path $SrcDir 'InstallJob.ps1')).AddParameter('sync', $sync).AddParameter('info', $inf).AddParameter('target', $target).AddParameter('worldName', $worldName).AddParameter('voiceHost', $(if ($Cfg.playitKullan) { $Cfg.sesAdresi } else { '' })).AddParameter('maxPlayers', $MaxPlayers).AddParameter('motd', "$($w.Name) | SyHost").AddParameter('dataDir', $Data).AddParameter('tt', $tt).AddParameter('worldOpts', $worldOpts)
    $w.Sync = $sync; $w.PS = $ps; $w.Handle = $ps.BeginInvoke(); $w.StartedAt = Get-Date
    $w.Step = 'kurulum'
}
function New-InstallSync($names) {
    $sync = [hashtable]::Synchronized(@{ Steps = @(); Pct = 0; Count = ''; Detail = ''; Done = $false; Error = $null; Result = $null; Failed = @() })
    $sync.Steps = @($names | ForEach-Object { [hashtable]::Synchronized(@{ N = $_; S = 0 }) })
    $sync
}

# Güncelleme ekranını aç (sunucu kapalıyken)
function Start-Update($srv) {
    if (-not $srv) { return }
    Reset-Frame
    $st = [SyHost.PackTools]::ReadState([string]$srv.klasor)
    $w = New-WizState 'ukontrol' $null ([string]$srv.ad) 0
    $w.Mode = 'guncelle'; $w.Server = $srv; $w.OldVer = $(if ($st) { $st.Version } else { $null }); $w.StartedAt = Get-Date
    if (-not $TestFrame) { $w.Check = [SyHost.PackTools]::StartCheck([string]$srv.klasor) }
    $script:Wiz = $w
    $script:Screen = 'wizard'
}
function Poll-Update {
    $w = $Wiz
    if ($w.Step -eq 'ukontrol' -and $w.Check -and $w.Check.Done) {
        $w.CheckRes = $(if ($w.Check.Result -is [SyHost.PackCheck]) { $w.Check.Result } else { $r0 = New-Object SyHost.PackCheck; $r0.State = 'hata'; $r0 })
        if ($null -ne $w.Check.ErrorKey) { $w.Note = $(if ($null -eq $w.Check.ErrorArg) { L $w.Check.ErrorKey } else { L $w.Check.ErrorKey $w.Check.ErrorArg }) }
        $w.Step = 'uonay'
    } elseif ($w.Step -eq 'uindir' -and $w.Dl -and $w.Dl.Done) {
        if ($null -ne $w.Dl.ErrorKey) { Upd-Fail $(if ($null -eq $w.Dl.ErrorArg) { L $w.Dl.ErrorKey } else { L $w.Dl.ErrorKey $w.Dl.ErrorArg }); return }
        Begin-UpdateInstall $w.DlPath
    }
}
# Kurulum başlamadan biten güncelleme: hata ekranı
function Upd-Fail([string]$msg) {
    $sync = New-InstallSync @()
    $sync.Error = $msg; $sync.Done = $true
    $Wiz.Sync = $sync
    $Wiz.Step = 'hata'
}
function Handle-UpdateKey([ConsoleKeyInfo]$k) {
    $w = $Wiz
    if ($w.Step -eq 'ukontrol') { if ($k.Key -eq 'Escape') { $script:Wiz = $null; $script:Screen = 'home'; Reset-Frame }; return }
    if ($w.Step -ne 'uonay') { return }
    switch (Letter-Key $k) {
        'Enter' {
            if ($w.CheckRes -and $w.CheckRes.State -eq 'yeni' -and -not $TestFrame) {
                $w.DlPath = [IO.Path]::Combine([string]$w.Server.klasor, [SyHost.PackTools]::StateDir, 'indirilen.mrpack')
                $w.Dl = [SyHost.PackTools]::StartDownload($w.CheckRes, $w.DlPath)
                $w.Step = 'uindir'
            }
            return
        }
        'D' {
            if ($TestFrame) { return }
            $path = [SyHost.Native]::PickFile((L 'Yeni sürümün .mrpack dosyasını seç'), (L 'Modrinth paketi (*.mrpack)|*.mrpack'))
            Reset-Frame
            if (-not $path) { $w.Note = (L 'Dosya seçilmedi.'); return }
            $w.DlPath = $null
            Begin-UpdateInstall $path
            return
        }
        'Escape' { $script:Wiz = $null; $script:Screen = 'home'; Reset-Frame; return }
    }
}
function Begin-UpdateInstall([string]$path) {
    $w = $Wiz
    try { $info = Read-Pack $path } catch { Upd-Fail (L 'Paket okunamadı: {0}' $_.Exception.Message); return }
    if ($info.Loader -eq 'quilt') { Upd-Fail (L 'Quilt paketleri henüz desteklenmiyor (NeoForge, Forge, Fabric destekleniyor).'); return }
    $w.Info = $info; $w.NewVer = $info.Version
    $w.Target = [string]$w.Server.klasor
    $w.Staging = [IO.Path]::Combine([string]$w.Server.klasor, [SyHost.PackTools]::StateDir, 'yeni')
    [SyHost.PackTools]::TryDeleteDir($w.Staging)
    $sync = New-InstallSync @(Get-InstallStepNames $info)
    $w.PostBase = $sync.Steps.Count
    $sync.Steps = @($sync.Steps) + @(foreach ($n in [SyHost.PackTools]::PostStepKeys('guncelle', $false, $false)) { [hashtable]::Synchronized(@{ N = (L $n); S = 0 }) })
    Start-InstallJob $w $info $w.Staging '' $sync
}
function Finish-Update($res) {
    $w = $Wiz; $srv = $w.Server
    if ($res) { $srv.mc = $res.mc; $srv.loader = $res.loader; $srv.loaderSurum = $res.loaderSurum; $srv.java = [int]$res.java; $srv.baslat = $res.baslat }
    Save-Servers
    $WorldSizeCache.Clear()
    $w.Report = $w.Post.Result
    $w.Step = 'bitti'
}
function Render-Update([int]$W, [int]$H) {
    $rows = New-Object System.Collections.Generic.List[string]
    $wz = $Wiz; $srv = $wz.Server
    $rows.Add('')
    $rows.Add('  ' + $Bo + $c.brass + (L 'MOD PAKETİ GÜNCELLEME') + $R + $c.dim + "   $($srv.ad)" + $R)
    $cur = if ($wz.Step -eq 'ukontrol') { 0 } elseif ($wz.Step -in 'uonay', 'uindir') { 1 } else { 2 }
    $rows.Add((Step-Bar @((L 'Kontrol'), (L 'Onay'), (L 'Kurulum')) $cur ($wz.Step -eq 'bitti')))
    $rows.Add('')
    $rows.Add((Rule (L 'SUNUCU') $W))
    $rows.Add('  ' + $c.soft + (L 'Minecraft ') + $R + $c.text + $srv.mc + $R + $c.dark + '  ·  ' + $R + $c.soft + (L 'Yükleyici ') + $R + $c.text + "$($LoaderName[[string]$srv.loader]) $($srv.loaderSurum)" + $R + $c.dark + '  ·  ' + $R + $c.soft + (L 'Paket sürümü ') + $R + $c.text + $(if ($wz.OldVer) { $wz.OldVer } else { (L 'bilinmiyor') }) + $R)
    $rows.Add('')
    switch ($wz.Step) {
        'ukontrol' {
            $rows.Add((Rule (L 'KONTROL') $W))
            $rows.Add('')
            $rows.Add('   ' + $c.brass + (Spin) + $R + ' ' + (Shimmer (L "Modrinth'te yeni sürüm aranıyor…") @(229, 231, 235) @(255, 70, 80)))
            $rows.Add('')
            $rows.Add('  ' + (Key 'Esc' (L 'geri')))
        }
        'uonay' {
            $ck = if ($wz.CheckRes) { $wz.CheckRes } else { New-Object SyHost.PackCheck }
            $rows.Add((Rule (L 'SONUÇ') $W))
            $rows.Add('')
            switch ($ck.State) {
                'yeni' { $rows.Add('  ' + $Bo + $c.green + (L 'Yeni sürüm var: {0} → {1}' $ck.Current $ck.Latest) + $R) }
                'guncel' { $rows.Add('  ' + $c.green + (L 'Zaten en yeni sürüm ({0}).' $ck.Current) + $R) }
                'yok' {
                    $rows.Add('  ' + $c.yellow + (L "Bu paket Modrinth'te bulunamadı.") + $R)
                    $rows.Add('  ' + $c.soft + (L 'Yeni sürümün .mrpack dosyası sende varsa D ile seçebilirsin.') + $R)
                }
                'bilgiyok' {
                    $rows.Add('  ' + $c.yellow + (L 'Bu sunucunun paket bilgisi yok (eski bir SyHost ile kuruldu).') + $R)
                    $rows.Add('  ' + $c.soft + (L 'Yeni .mrpack dosyasını D ile seç; sonraki güncellemeler kendiliğinden bulunur.') + $R)
                }
                default { $rows.Add('  ' + $c.red + (L 'Kontrol edilemedi: {0}' $(if ($wz.Note) { $wz.Note } else { '?' })) + $R) }
            }
            if ($ck.State -ne 'hata' -and $wz.Note) { $rows.Add('  ' + $c.yellow + $wz.Note + $R) }
            $rows.Add('')
            $rows.Add((Rule (L 'NE OLACAK?') $W))
            $rows.Add('')
            foreach ($t in @((L 'Önce dünya, modlar ve ayarlar yedeklenir (yedekler klasörüne).'), (L 'Modlar ve mod yükleyici yeni sürümle değişir; senin eklediğin modlar kalır.'), (L 'Değiştirmediğin ayar dosyaları güncellenir. Değiştirdiklerin korunur, yenisi yanına .yeni olarak konur.'), (L 'Dünyan, server.properties, OP ve beyaz liste olduğu gibi kalır.'))) {
                $firstLine = $true
                foreach ($l in (WordWrap $t ($W - 10))) { $rows.Add('   ' + $c.soft + $(if ($firstLine) { '• ' } else { '  ' }) + $l + $R); $firstLine = $false }
            }
            $rows.Add('')
            $rows.Add('  ' + $(if ($ck.State -eq 'yeni') { (Pill '240;240;240' '18;18;20' 'Enter') + $c.text + (L ' Güncelle   ') + $R } else { '' }) + (Pill '50;50;56' '235;235;235' 'D') + $c.text + (L ' Dosyadan seç (.mrpack)   ') + $R + (Pill '50;50;56' '235;235;235' 'Esc') + $c.text + (L ' Geri') + $R)
        }
        'uindir' {
            $pct = if ($wz.Dl) { [int]$wz.Dl.Pct } else { 0 }
            $rows.Add((Rule (L 'İNDİRME') $W))
            $rows.Add('')
            $rows.Add('   ' + (BarP $pct 30) + ' ' + $c.brass + $Bo + "%$pct" + $R + $c.dim + "  $(if ($wz.CheckRes) { $wz.CheckRes.FileName })" + $R)
        }
        default { Wiz-StepsBlock $rows $W }
    }
    while ($rows.Count -lt $H) { $rows.Add('') }
    , $rows
}

# ---------- Çizim: sunucu ekranı ----------
$StageNames = @{ 0 = (L 'Java açılıyor'); 1 = (L 'Java açılıyor'); 2 = (L 'Modlar yükleniyor'); 3 = (L 'Sunucu ayarları yükleniyor'); 4 = (L 'Dünya hazırlanıyor') }
function Get-StartPct {
    if (-not $StartTime) { return 0 }
    $el = ((Get-Date) - $StartTime).TotalSeconds
    $pct = [Math]::Min(95, $el / [Math]::Max(5, $ExpectedStart) * 100)
    $min = switch ([int]$Stage) { 2 { 8 } 3 { 55 } 4 { 75 } default { 0 } }
    [int][Math]::Max($pct, $min)
}
function Get-StatusStrip([switch]$Short) {
    switch ($Status) {
        'KAPALI' {
            if ($AutoRestartAt) {
                $sec = [int][Math]::Max(0, ($AutoRestartAt - (Get-Date)).TotalSeconds)
                return (Pill '200;30;45' '255;255;255' (L '■ KAPALI')) + $c.yellow + $(if ($Short) { (L '  {0} sn sonra açılıyor' $sec) } else { (L '  Sunucu çöktü, {0} sn sonra kendiliğinden yeniden açılacak.' $sec) }) + $R
            }
            if ($Short) { return (Pill '200;30;45' '255;255;255' (L '■ KAPALI')) + $c.soft + (L '  açmak: baslat') + $R }
            return (Pill '200;30;45' '255;255;255' (L '■ SUNUCU KAPALI')) + $c.soft + (L '  Açmak için ') + $R + $Bo + $c.brass + (Cmd 'baslat') + $R + $c.soft + (L " yaz ve Enter'a bas.") + $R
        }
        'BASLIYOR' {
            $pct = Get-StartPct
            if ($Short) { return (Pill '190;28;42' '255;255;255' ((Spin) + (L ' AÇILIYOR'))) + ' ' + (BarP $pct 10) + $c.yellow + " %$pct" + $R }
            $left = [int][Math]::Max(0, $ExpectedStart - ((Get-Date) - $StartTime).TotalSeconds)
            $eta = if ($left -gt 0) { (L '~{0} sn' $left) } else { (L 'birazdan') }
            return (Pill '190;28;42' '255;255;255' ((Spin) + (L ' HAZIRLANIYOR'))) + '  ' + (BarP $pct 16) + ' ' + $c.yellow + $Bo + "%$pct" + $R + '  ' + (Shimmer (L 'Adım {0}/4 · {1}' ([Math]::Max(1, [int]$Stage)) $StageNames[[int]$Stage]) @(229, 231, 235) @(255, 70, 80)) + $c.dim + (L '  ·  {0}  ·  ' $eta) + $R + $c.dark + (Verb) + '…' + $R
        }
        'ACIK' {
            if ($Short) { return (Pill '240;240;240' '18;18;20' (L '● AÇIK')) + $c.green + (L '  girilebilir') + $R }
            return (Pill '240;240;240' '18;18;20' (L '● SUNUCU AÇIK')) + $(if ($HasFriendAddr) { $c.green + (L '  Arkadaşların girebilir: ') + $R + $Bo + $c.cyan + $FriendAddr + $R + $c.dim + (L "   (kopyalamak için: kopyala)") } else { $c.green + (L '  Sen girebilirsin: ') + $R + $Bo + $c.cyan + 'localhost' }) + $R
        }
        'DURUYOR' {
            $ph = switch ([int]$StopPhase) { 2 { (L 'Dünya kaydediliyor') } 3 { (L 'Son işlemler yapılıyor') } default { (L 'Kapatılıyor') } }
            if ($Short) { return (Pill '110;14;24' '255;220;222' ((Spin) + (L ' KAPANIYOR'))) + $c.orange + "  $ph" + $R }
            return (Pill '110;14;24' '255;220;222' ((Spin) + (L ' SUNUCU KAPANIYOR'))) + '  ' + (Shimmer "$ph…" @(220, 45, 55) @(255, 255, 255)) + $c.dim + (L '  lütfen bekle') + $R
        }
    }
}

function Render-Header([int]$W) {
    $rows = New-Object System.Collections.Generic.List[string]
    $look = $StatusLook[$Status]
    $p = $Packs.$ActivePack
    if ($script:ShowLogo) {
        $logo = Render-Logo 1.0 (Logo-Shine)
        $info = @(
            ($Bo + $c.brass + (Up $Cur.ad) + $R),
            ($c.dim + (L '{0} {1}  ·  {2} mod  ·  en fazla {3} oyuncu' $LoaderName[$Cur.loader] $Cur.mc $ModCount (ShownMax)) + $R),
            ($c.dark + ('─' * 38) + $R),
            ($c.soft + (L 'Adres  ') + $R + $(if ($HasFriendAddr) { $Bo + $c.cyan + $FriendAddr } else { $c.dim + (L 'dış adres yok') }) + $R),
            ($c.soft + (L 'Yerel  ') + $R + $c.dim + (L 'localhost  (bu bilgisayardan giriş)') + $R),
            ($c.dim + (L 'F1 nasıl kullanılır  ·  F3 paket  ·  F2 gizle') + $R)
        )
        $rows.Add('')
    for ($i = 0; $i -lt 6; $i++) { $rows.Add('    ' + $logo[$i] + $(if ($W -ge $LogoW + 52) { '        ' + $info[$i] } else { '' })) }
        $rows.Add('')
    }
    $lw = [int][Math]::Floor($W / 2); $rw = $W - $lw
    $up = if ($StartTime -and $S -and $S.Running) { Fmt-Dur ((Get-Date) - $StartTime) } else { '--:--:--' }
    $plist = if ($Players.Count) { $c.text + ($Players -join ', ') } else { $c.dim + (L 'kimse yok') }
    $dot = if ($Status -in 'BASLIYOR', 'DURUYOR') { Spin } else { '●' }
    $left = @(
        ($look[0] + $Bo + "$dot " + $look[1] + $R + '     ' + $c.dim + (L 'süre ') + $R + $c.text + $up + $R),
        ($c.soft + (L 'Oyuncular ') + $R + $Bo + $c.text + "$($Players.Count)/$(ShownMax)" + $R + '   ' + $plist + $R),
        ($c.soft + (L 'Paket     ') + $R + $Bo + $PackColor[$ActivePack] + (PackName $ActivePack) + $R + '   ' + $c.dim + (L 'öncelik ') + $R + $c.text + (PrioText $p.oncelik) + $R + $(if ($RamPending) { '   ' + $c.yellow + (L "! RAM için 'yeniden'") + $R } else { '' }))
    )
    $barW = [Math]::Max(8, $rw - 40)
    $running = $S -and $S.Running
    $ramGb = $RamNow / 1GB
    $ramMax = if ($running) { $LoadedRamMax } else { $p.ramMax }
    $ramTxt = if ($running) { '{0,4:0.0} / {1} GB' -f $ramGb, $ramMax } else { "  - / $ramMax GB" }
    $cpuTxt = if ($running) { '{0,4:0}%' -f $CpuNow } else { '   -' }
    $cores = [Math]::Min($p.cekirdek, $Threads)
    $plTxt = if ($HasFriendAddr -and (PlayitOn)) { $c.green + (L '● açık (playit)') } elseif ($HasFriendAddr) { $c.yellow + (L '● bağlanıyor') } else { $c.yellow + (L '● yok') }
    $right = @(
        ($c.soft + 'RAM  ' + $R + (Bar ($(if ($running) { $ramGb / [Math]::Max(1, $ramMax) } else { 0 })) $barW) + ' ' + $c.text + $ramTxt + $R),
        ($c.soft + 'CPU  ' + $R + (Bar ($(if ($running) { $CpuNow / 100 } else { 0 })) $barW) + ' ' + $c.text + $cpuTxt + $R + $c.dim + (L '  {0}/{1} çekirdek' $cores $Threads) + $R),
        ($c.soft + (L 'Dış erişim ') + $R + $plTxt + $R + '    ' + $c.soft + (L 'Bilgisayar ') + $R + $c.text + ((L '{0:0.0} GB boş') -f ($SysFree / 1GB)) + $R)
    )
    $lc = Card (L 'DURUM') $left $lw
    $rc = Card (L 'KAYNAKLAR') $right $rw
    for ($i = 0; $i -lt $lc.Count; $i++) { $rows.Add($lc[$i] + $rc[$i]) }
    , $rows
}

# ---------- Konsol süzgeç çubuğu: [● Genel] [● Uyarı 3] [● Hata 1] (kapalı olan ○ ve soluk) — C#: FilterBar ----------
function Get-FilterBar {
    $pc = Get-ProblemCounts
    $parts = New-Object System.Collections.Generic.List[string]
    foreach ($f in @(@(1, 'Genel', $c.green, 0), @(2, 'Uyarı', $Badge.warn[1], $pc[0]), @(4, 'Hata', $Badge.error[1], $pc[1]))) {
        $on = ($FilterMask -band $f[0]) -ne 0
        $parts.Add($c.dark + '[' + $R + $(if ($on) { $f[2] + '●' } else { $c.dark + '○' }) + ' ' + $(if ($on) { $c.text } else { $c.dim }) + (L $f[1]) + $(if ($f[3] -gt 0) { ' ' + $f[3] } else { '' }) + $R + $c.dark + ']' + $R)
    }
    ' ' + ($parts -join ' ') + ' '
}
# Küçük modun üst şeridindeki sayaç: ▲2 ◆1 (hiç yoksa boş) — C#: MiniCounters
function Get-MiniCounters {
    $pc = Get-ProblemCounts; $s = ''
    if ($pc[0] -gt 0) { $s += $Badge.warn[1] + '▲' + $pc[0] + $R + ' ' }
    if ($pc[1] -gt 0) { $s += $Badge.error[1] + '◆' + $pc[1] + $R + ' ' }
    $s
}
# ---------- Uyarı / hata ayrıntısı, süzgeç tuşları (C#: App.Problems.cs) ----------
# Ctrl+E / F8 (küçük mod): son uyarı ve hataların tam ayrıntısını aç ya da kapat
function Toggle-Problem {
    if ($Mode -eq 'hata') { $script:Mode = if ($ErrPrevMode -eq 'hata') { 'log' } else { $ErrPrevMode }; return }
    $script:ErrPrevMode = if ($Mode -eq 'log' -or $Mode -eq 'help') { $Mode } else { 'log' }
    $script:ErrSel = 0; $script:Mode = 'hata'
}
# Süzgeç tuşları: Ctrl+1/2/3 aç-kapa, F8 (büyük mod) hazır kombinasyonlar. Tuş işlendiyse $true
function Handle-FilterKey([ConsoleKeyInfo]$k, [bool]$ctrl) {
    if ($ctrl -and $k.Key -eq 'E') { Toggle-Problem; return $true }
    $bit = 0
    if ($ctrl -and $k.Key -eq 'D1') { $bit = 1 } elseif ($ctrl -and $k.Key -eq 'D2') { $bit = 2 } elseif ($ctrl -and $k.Key -eq 'D3') { $bit = 4 }
    if ($bit) { $script:FilterMask = [SyHost.ConsoleView]::Toggle($FilterMask, $bit); $script:Scroll = 0; return $true }
    if ($k.Key -eq 'F8') {
        if ($UiMode -eq 'kucuk') { Toggle-Problem } else { $script:FilterMask = [SyHost.ConsoleView]::Cycle($FilterMask); $script:Scroll = 0 }
        return $true
    }
    $false
}
# Hata panelindeyken tuşlar: ← → kayıt değiştirir, Esc kapatır
function Handle-ProblemKey([ConsoleKeyInfo]$k) {
    switch ($k.Key) {
        { $_ -in 'LeftArrow', 'PageUp' } { $script:ErrSel++; return $true }
        { $_ -in 'RightArrow', 'PageDown' } { $script:ErrSel = [Math]::Max(0, $ErrSel - 1); return $true }
        'Home' { $script:ErrSel = 0; return $true }
        'Escape' { Toggle-Problem; return $true }
    }
    $false
}
# ---------- optimize komutu: RAM ve hız modlarını öner, onayla kur, geri al (C#: App.Optimize.cs) ----------
# İş (Modrinth, indirme, geri alma) iki sürümde ortak: SyHost.Modrinth.cs ([SyHost.ModOptimizer])
$Opt = $null
function Run-Optimize([string]$arg) {
    $a = Norm ($arg.Trim())
    $mode = if ($a -eq '') { 'liste' } elseif ($a -in 'kur', 'install') { 'kur' } elseif ($a -in 'geri', 'undo') { 'geri' } else { $null }
    if (-not $mode) { Add-Log warn (L 'Kullanım: {0}' ((Cmd 'optimize') + ' [kur|geri]')); return }
    if (-not $Cur) { return }
    if ($Opt -and -not $Opt.Done) { Add-Log warn (L 'Optimizasyon zaten sürüyor.'); return }
    if ($mode -ne 'liste' -and $S -and $S.Running) { Add-Log warn (L 'Önce sunucuyu durdur: {0}' (Cmd 'durdur')); return }
    Add-Log panel $(if ($mode -eq 'geri') { L 'Kurulan modlar kaldırılıyor...' } else { L "Modrinth'e bakılıyor..." })
    $script:Opt = [SyHost.ModOptimizer]::Start($mode, [string]$Cur.klasor, [string]$Cur.loader, [string]$Cur.mc)
}
# Her karede: optimizasyon işinin mesajlarını konsola aktar
function Poll-Optimize {
    if (-not $Opt) { return }
    $m = $null
    while ($Opt.Q.TryDequeue([ref]$m)) {
        $margs = @(for ($i = 2; $i -lt $m.Length; $i++) { L $m[$i] })   # "RAM'i azaltır" gibi parçalar da çevrilir; sürüm numaraları aynen kalır
        $text = if ($margs.Count) { L $m[1] @margs } else { L $m[1] }
        Add-Log $(if ($m[0] -eq 'info') { 'panel' } else { $m[0] }) $text
    }
    if ($Opt.Done -and $Opt.Q.IsEmpty) { $script:Opt = $null }
}
# Boşken kapat: kimse yokken ayarlanan süre dolunca sunucu kapanır (sunucu ayarı, F7) — C#: CheckIdleClose
function Check-IdleClose($now) {
    $idleMin = if ($Cur -and $Cur.bosKapat) { [int]$Cur.bosKapat } else { 0 }
    $ok = ($idleMin -gt 0 -and $Status -eq 'ACIK' -and $Players.Count -eq 0 -and -not $BackupStage -and $Mode -ne 'closing')
    if (-not $ok) { $script:IdleSince = $null; $script:IdleWarned = $false; return }
    if ($null -eq $IdleSince) { $script:IdleSince = $now }
    $left = $idleMin * 60 - ($now - $IdleSince).TotalSeconds
    if ($left -le 0) {
        $script:IdleSince = $null; $script:IdleWarned = $false
        Add-Log panel (L '{0} dk boyunca kimse girmedi, sunucu kapatılıyor. (Yeniden açmak için: {1})' $idleMin (Cmd 'baslat'))
        Stop-Server $null
    } elseif ($left -le 60 -and -not $IdleWarned -and $idleMin -gt 1) {
        $script:IdleWarned = $true
        Add-Log panel (L 'Kimse yok: 1 dk içinde sunucu kapanacak. Biri girerse iptal olur.')
    }
}
# Büyük modda gövde, küçük modda olay alanının yerine geçer
function Render-Problem([int]$W, [int]$H) {
    $rows = New-Object System.Collections.Generic.List[string]
    $list = Get-ProblemEntries
    $tw = [Math]::Max(10, $W - 4)
    if ($list.Count -eq 0) {
        $rows.Add('')
        $rows.Add('  ' + $c.dim + (L 'Kayıtlı uyarı ya da hata yok.') + $R)
    } else {
        $script:ErrSel = [Math]::Max(0, [Math]::Min($ErrSel, $list.Count - 1))
        $en = $list[$ErrSel]
        $bd = $Badge[$en.K]
        $rows.Add(' ' + $bd[1] + $Bo + ' ' + $bd[0] + $R + $c.dark + '  ' + $en.T + $R + $c.dim + '  ' + ($ErrSel + 1) + '/' + $list.Count + $(if ($en.N -gt 1) { '  ×' + $en.N } else { '' }) + $R)
        $hint = [SyHost.LogDoctor]::Explain([string]$en.K, [string]$en.M)
        if ($hint) {
            foreach ($l in [SyHost.ConsoleView]::Wrap((L $hint.Title), $tw)) { $rows.Add('  ' + $Bo + $c.text + $l + $R) }
            foreach ($l in [SyHost.ConsoleView]::Wrap('└ ' + (L 'Ne yapmalı: ') + (L $hint.Tip), $tw)) { $rows.Add('  ' + $c.brass + $l + $R) }
        }
        $rows.Add('  ' + $c.dark + '── ' + $R + $c.dim + (L 'sunucunun yazdığı satır') + $c.dark + ' ──' + $R)
        foreach ($l in [SyHost.ConsoleView]::Wrap([string]$en.M, $tw)) { $rows.Add('  ' + $bd[2] + $l + $R) }
        if ($en.D -and $en.D.Count -gt 0) {
            $shown = 0
            foreach ($d in $en.D) {
                if ($rows.Count -ge $H - 2) { break }
                foreach ($l in (Split-ByWidth ($d.Replace("`t", '  ')) $tw)) { if ($rows.Count -lt $H - 2) { $rows.Add('  ' + $c.dim + $l + $R) } }
                $shown++
            }
            if ($shown -lt $en.D.Count) { $rows.Add('  ' + $c.dark + (L '… {0} satır daha' ($en.D.Count - $shown)) + $R) }
        }
    }
    while ($rows.Count -gt $H - 1 -and $rows.Count -gt 0) { $rows.RemoveAt($rows.Count - 1) }
    while ($rows.Count -lt $H - 1) { $rows.Add('') }
    $rows.Add('  ' + (Key '← →' (L 'önceki / sonraki')) + (Key 'Esc' (L 'kapat')))
    , $rows
}
# Küçük modda komut listesi: yalnızca komut ve kullanımı (açıklamalar büyük modda)
function Render-CommandsMini([int]$W, [int]$H) {
    $lines = New-Object System.Collections.Generic.List[string]
    foreach ($d in [SyHost.Cmds]::All) {
        $left = ' ' + $c.brass + $d.Name($LangCode) + $R
        foreach ($u in $d.Usage) { $left += ' ' + $c.dim + (L $u) + $R }
        $lines.Add($left)
    }
    $per = [Math]::Max(1, $H - 2)
    $pages = [Math]::Max(1, [int][Math]::Floor(($lines.Count + $per - 1) / $per))
    $script:CmdPage = [Math]::Max(0, [Math]::Min($CmdPage, $pages - 1))
    $rows = New-Object System.Collections.Generic.List[string]
    $rows.Add(' ' + $Bo + $c.brass + (L 'TÜM KOMUTLAR') + $R + $c.dim + '  ' + ($CmdPage + 1) + '/' + $pages + $R)
    for ($i = $CmdPage * $per; $i -lt [Math]::Min($lines.Count, ($CmdPage + 1) * $per); $i++) { $rows.Add($lines[$i]) }
    while ($rows.Count -lt $H - 1) { $rows.Add('') }
    $rows.Add(' ' + (Key '← →' (L 'sayfa')) + (Key 'Esc' (L 'kapat')))
    while ($rows.Count -gt $H) { $rows.RemoveAt($rows.Count - 1) }
    , $rows
}

function Render-Log([int]$W, [int]$H) {
    $rows = New-Object System.Collections.Generic.List[string]
    $bw = $BadgeW; $pre = 12 + $bw; $avail = [Math]::Max(10, $W - $pre - 1)   # rozet sütunu dilin en geniş rozeti kadar (Japonca 8)
    $idx = $Log.Count - 1; $skip = $Scroll
    while ($idx -ge 0 -and $skip -gt 0) { if (Test-LogShows $Log[$idx]) { $skip-- }; $idx-- }
    while ($idx -ge 0 -and $rows.Count -lt $H) {
        $en = $Log[$idx]
        if (-not (Test-LogShows $en)) { $idx--; continue }
        $bd = $Badge[$en.K]; if (-not $bd) { $bd = $Badge.info }
        # Bilinen uyarı/hata: sade cümle + "ne yapmalı" ipucu (F5 açıkken ham satır görünür)
        $hint = if ($Detail) { $null } else { [SyHost.LogDoctor]::Explain([string]$en.K, [string]$en.M) }
        $msg = if ($hint) { L $hint.Title } else { $en.M }
        if ($en.N -gt 1) { $msg += '  ×' + $en.N }
        $chunks = New-Object System.Collections.Generic.List[string]
        if ($msg.Length -eq 0) { $chunks.Add('') }
        elseif ($hint) { $chunks = [SyHost.ConsoleView]::Wrap($msg, $avail) }
        else { $chunks = Split-ByWidth $msg $avail }   # ekran genişliğine göre (geniş karakter 2 sütun)
        $block = New-Object System.Collections.Generic.List[string]
        for ($j = 0; $j -lt $chunks.Count; $j++) {
            if ($j -eq 0) { $head = $c.dark + $en.T + ' ' + $R + $bd[1] + $Bo + $bd[0] + (' ' * [Math]::Max(0, $bw - (VLen $bd[0]))) + $R + $c.dark + ' │ ' + $R }
            else { $head = (' ' * (9 + $bw)) + $c.dark + ' │ ' + $R }
            $block.Add($head + $bd[2] + $chunks[$j] + $R)
        }
        if ($hint) {
            foreach ($tl in [SyHost.ConsoleView]::Wrap('└ ' + (L 'Ne yapmalı: ') + (L $hint.Tip), $avail)) { $block.Add((' ' * (9 + $bw)) + $c.dark + ' │ ' + $R + $c.dim + $tl + $R) }
        }
        $rows.InsertRange(0, $block)
        $idx--
    }
    while ($rows.Count -gt $H -and $rows.Count -gt 0) { $rows.RemoveAt(0) }
    if ($rows.Count -eq 0) { $rows.Add($c.dim + (L '  Henüz önemli bir olay yok. Tüm teknik kayıtları görmek için F5.') + $R) }
    while ($rows.Count -lt $H) { $rows.Insert(0, '') }
    , $rows
}

function Render-Help([int]$W, [int]$H) {
    $k = $c.brass; $d = $c.soft; $hd = $Bo + $c.text
    $items = @(
        ($Bo + $c.brass + (L 'NASIL KULLANILIR?') + $R + $c.dim + (L '   (Esc ile kapat)') + $R),
        '',
        ($hd + (L '1) Sunucu açılırken') + $R),
        ($d + '   ' + (L 'Üstteki şerit SARI iken bekle. YEŞİL/BEYAZ "SUNUCU AÇIK" yazınca hazırdır.') + $R),
        ($hd + (L '2) Arkadaşını oyuna almak') + $R),
        ($d + '   ' + (L "a. {0} yaz, Enter'a bas  →  adres panoya kopyalanır" ($k + (Cmd 'kopyala') + $R + $d)) + $R),
        ($d + '   ' + (L "b. Discord'dan arkadaşına yapıştır (Ctrl+V)") + $R),
        ($d + '   ' + (L 'c. Arkadaşın: Minecraft → Çok Oyunculu → Sunucu Ekle → adresi yapıştırır') + $R),
        ($hd + (L '3) Kapatmak') + $R),
        ($d + '   ' + (L 'F10 → Enter: sunucuyu kapatıp ana menüye döner.  K: her şeyi kapatır.') + $R),
        ($hd + (L '4) Gizlemek / küçültmek') + $R),
        ($d + '   ' + (L 'F2 gizler (sunucu çalışmaya devam eder). Geri getirmek için Ctrl+Alt+G (her yerden).') + $R),
        ($d + '   ' + (L 'F4 ya da Ctrl+Alt+K köşedeki küçük moda geçirir. F6 küçük modu üstte tutar.') + $R),
        ($hd + (L '5) Performans paketi') + $R),
        ($d + '   ' + (L 'F3 bas → ← → ile seç → Enter. Oyun oynarken DÜŞÜK, normalde NORMAL.') + $R),
        ($d + '   ' + (L 'ÖZEL: RAM, çekirdek ve önceliği kendin ayarla (F3 → 4 → ↑ ↓ ve + -, ya da {0}).' ($k + (Cmd 'paket') + ' ozel 8 4' + $R + $d)) + $R),
        ($hd + (L '6) Diğer') + $R),
        ($d + '   ' + (L '{0} dünyayı yedekler (zaten 3 saatte bir kendiliğinden)   F5 tüm teknik kayıtları gösterir' ($k + (Cmd 'yedek') + $R + $d)) + $R),
        ($d + '   ' + (L '{0} isim yönetici yapar, {1} isim yöneticiliği geri alır.' ($k + 'op' + $R + $d) ($k + 'unop' + $R + $d)) + $R),
        ($d + '   ' + (L 'Süzgeç: Ctrl+1 Genel · Ctrl+2 Uyarılar · Ctrl+3 Hatalar · F8 kombinasyon · Ctrl+E ayrıntı') + $R),
        ($d + '   ' + (L 'Kısa komutlar: {0} (oyuncu yazmazsan herkese)' ($k + (Help-Qol) + $R + $d)) + $R),
        ($d + '   ' + (L 'Oyun komutlarını direkt yaz: kick isim  say mesaj  time set day') + $R),
        ($d + '   ' + (L 'Mod paketinin yeni sürümü için: {0}' ($k + (Cmd 'guncelle') + $R + $d)) + $R),
        ($d + '   ' + (L 'F7 profil: açıklama, simge, online mod, beyaz liste ve oyun ayarları.') + $R),
        '',
        ($c.dim + '  ' + (L 'Tab komutu tamamlar, ↑ ↓ öneriyi seçer. Tüm komutlar ve açıklamaları: {0}' ($c.brass + (Cmd 'komutlar') + $c.dim)) + $R)
    )
    $rows = New-Object System.Collections.Generic.List[string]
    foreach ($i in $items) { if ($rows.Count -lt $H) { $rows.Add('  ' + $i) } }
    while ($rows.Count -lt $H) { $rows.Add('') }
    , $rows
}

function Render-Packs([int]$W, [int]$H) {
    $rows = New-Object System.Collections.Generic.List[string]
    $cw = [int][Math]::Floor(($W - 7) / 4); $inner = $cw - 4
    $cards = @()
    for ($i = 0; $i -lt 4; $i++) {
        $key = $PackKeys[$i]; $p = $Packs.$key; $sel = ($i -eq $PackSel); $act = ($key -eq $ActivePack)
        # Özel paket seçiliyken düzenlenen satırın değeri ‹ › içinde (C#: RenderPacks Val)
        $edit = $sel -and $i -eq 3
        $vals = @("$($p.ramMin)-$($p.ramMax) GB", "$([Math]::Min($p.cekirdek,$Threads)) / $Threads", (PrioText $p.oncelik))
        for ($f = 0; $f -lt 3; $f++) { $vals[$f] = if ($edit -and $PackField -eq $f) { $c.brass + $Bo + '‹ ' + $vals[$f] + ' ›' + $R } else { $c.text + $vals[$f] + $R } }
        if ($sel) { $bc = $c.brass; $tl = '╔'; $tr = '╗'; $bl = '╚'; $br = '╝'; $hz = '═'; $vt = '║' } else { $bc = $c.dark; $tl = '╭'; $tr = '╮'; $bl = '╰'; $br = '╯'; $hz = '─'; $vt = '│' }
        $body = New-Object System.Collections.Generic.List[string]
        $body.Add('')
        $body.Add($Bo + $PackColor[$key] + "$($i + 1)  " + (PackName $key) + $R)
        $body.Add($c.dark + ('─' * [Math]::Max(0, [Math]::Min(18, $inner))) + $R)
        $body.Add($c.soft + (L 'RAM       ') + $R + $vals[0])
        $body.Add($c.soft + (L 'Çekirdek  ') + $R + $vals[1])
        $body.Add($c.soft + (L 'Öncelik   ') + $R + $vals[2])
        $body.Add('')
        foreach ($l in (WordWrap (PackDesc $key) $inner)) { $body.Add($c.dim + $l + $R) }
        while ($body.Count -lt 11) { $body.Add('') }
        $body.Add($(if ($act) { $c.green + $Bo + (L '● ŞU AN AKTİF') + $R } elseif ($sel) { $c.brass + (L 'Enter ile seç') + $R } else { '' }))
        $card = @($bc + $tl + ($hz * [Math]::Max(0, $cw - 2)) + $tr + $R)
        foreach ($l in $body) { $card += $bc + $vt + $R + ' ' + (PadV $l $inner) + ' ' + $bc + $vt + $R }
        $card += $bc + $bl + ($hz * [Math]::Max(0, $cw - 2)) + $br + $R
        $cards += , $card
    }
    $rows.Add('')
    $rows.Add('  ' + $Bo + $c.brass + (L 'KAYNAK PAKETİ SEÇ') + $R + $c.dim + (L '   Çekirdek ve öncelik anında değişir, RAM yeniden başlatınca.') + $R)
    $rows.Add('')
    for ($ri = 0; $ri -lt $cards[0].Count; $ri++) { $rows.Add('  ' + $cards[0][$ri] + ' ' + $cards[1][$ri] + ' ' + $cards[2][$ri] + ' ' + $cards[3][$ri]) }
    $rows.Add('')
    $rows.Add('  ' + (Key '← →' (L 'seç')) + (Key '1 2 3 4' (L 'hızlı seçim')) + $(if ($PackSel -eq 3) { (Key '↑ ↓' (L 'ayar')) + (Key '+ -' (L 'değiştir')) } else { '' }) + (Key 'Enter' (L 'uygula')) + (Key 'Esc' (L 'vazgeç')))
    while ($rows.Count -gt $H -and $rows.Count -gt 0) { $rows.RemoveAt($rows.Count - 1) }
    while ($rows.Count -lt $H) { $rows.Add('') }
    , $rows
}

function Mark([int]$state) { switch ($state) { 2 { $c.green + $Bo + '✓' + $R } 1 { $c.yellow + (Spin) + $R } default { $c.dark + '·' + $R } } }
function Render-Confirm([int]$W, [int]$H) {
    $rows = New-Object System.Collections.Generic.List[string]
    $rows.Add('')
    $rows.Add('  ' + $Bo + $c.red + (L '{0} KAPATILSIN MI?' (Up $Cur.ad)) + $R)
    $rows.Add('')
    if ($Players.Count) { $rows.Add('  ' + $c.yellow + (L 'Dikkat: şu an {0} kişi oyunda ({1})' $Players.Count ($Players -join ', ')) + $R); $rows.Add('') }
    $rows.Add('  ' + $c.soft + (L 'Oyunculara haber verilir, dünya kaydedilir, sunucu kapanır.') + $R)
    $rows.Add('')
    $rows.Add('  ' + (Pill '190;28;42' '255;255;255' 'Enter') + $c.text + (L ' Kapat, ana menüye dön') + $R)
    $rows.Add('  ' + (Pill '200;30;45' '255;255;255' '  K  ') + $c.text + (L " Kapat ve SyHost'u tamamen kapat") + $R)
    $rows.Add('  ' + (Pill '50;50;56' '235;235;235' ' Esc ') + $c.text + (L ' Vazgeç') + $R)
    while ($rows.Count -gt $H -and $rows.Count -gt 0) { $rows.RemoveAt($rows.Count - 1) }
    while ($rows.Count -lt $H) { $rows.Add('') }
    , $rows
}
function Render-Closing([int]$W, [int]$H) {
    $running = $S -and $S.Running
    $s1 = if ($ShutdownStopAt) { 1 } else { 2 }
    $s2 = if (-not $running -or $StopPhase -ge 3) { 2 } elseif (-not $ShutdownStopAt) { 1 } else { 0 }
    $s3 = if (-not $running) { 2 } elseif ($StopPhase -ge 3) { 1 } else { 0 }
    $s4 = if ($FinishAt) { 1 } else { 0 }
    $el = if ($ClosingSince) { [int]((Get-Date) - $ClosingSince).TotalSeconds } else { 0 }
    $last = if ($AfterClose -eq 'quit') { (L "SyHost kapanıyor") } else { (L 'Ana menüye dönülüyor') }
    $rows = New-Object System.Collections.Generic.List[string]
    $rows.Add('')
    $rows.Add('  ' + (Shimmer (L 'KAPATILIYOR') @(220, 45, 55) @(255, 255, 255) 10) + $c.dim + "   $el sn" + $R)
    $rows.Add('')
    $rows.Add('  ' + (Mark $s1) + ' ' + $c.text + (L 'Oyunculara haber veriliyor') + $R)
    $rows.Add('  ' + (Mark $s2) + ' ' + $c.text + (L 'Dünya kaydediliyor') + $R)
    $rows.Add('  ' + (Mark $s3) + ' ' + $c.text + (L 'Sunucu kapanıyor') + $R)
    $rows.Add('  ' + (Mark $s4) + ' ' + $c.text + $last + $R)
    $rows.Add('')
    if ($FinishAt) { $rows.Add('  ' + $c.green + $Bo + (L 'Her şey kaydedildi.') + $R) }
    else { $rows.Add('  ' + $c.dim + (L 'Bekle, kendisi bitecek. 60 sn içinde kapanmazsa zorla kapatılır.') + $R) }
    while ($rows.Count -gt $H -and $rows.Count -gt 0) { $rows.RemoveAt($rows.Count - 1) }
    while ($rows.Count -lt $H) { $rows.Add('') }
    , $rows
}

$MiniKinds = @('join', 'leave', 'chat', 'panel', 'ok', 'error', 'cmd')
function Render-Mini([int]$W, [int]$H) {
    $rows = New-Object System.Collections.Generic.List[string]
    $running = $S -and $S.Running
    $p = $Packs.$ActivePack
    $up = if ($StartTime -and $running) { Fmt-Dur ((Get-Date) - $StartTime) } else { '--:--:--' }
    $pin = if ($Win.ustte) { $c.brass + '■' } else { $c.dark + '□' }
    $left = Get-StatusStrip -Short
    $right = (Get-MiniCounters) + $c.text + $up + $R + ' ' + $pin + $R
    $rows.Add($left + (' ' * [Math]::Max(1, $W - (VLen $left) - (VLen $right))) + $right)
    $rows.Add($c.dark + ('─' * $W) + $R)
    # Uyarı/hata ayrıntısı ve komut listesi: durum şeridinin altında tüm gövdenin yerine geçer
    if ($Mode -eq 'hata' -or $Mode -eq 'komutlar') {
        $pb = if ($Mode -eq 'hata') { Render-Problem $W ($H - 2) } else { Render-CommandsMini $W ($H - 2) }
        foreach ($l in $pb) { $rows.Add($l) }
        return , $rows
    }
    $plist = if ($Players.Count) { $c.text + ($Players -join ', ') } else { $c.dim + (L 'kimse yok') }
    $rows.Add($Bo + $c.brass + $Cur.ad + $R + $c.dark + '  ·  ' + $R + $c.soft + (L 'Oyuncu ') + $R + $Bo + $c.text + "$($Players.Count)/$(ShownMax)  " + $R + $plist + $R)
    $ramMax = if ($running) { $LoadedRamMax } else { $p.ramMax }
    $barW = [Math]::Max(6, $W - 22)
    $rows.Add($c.soft + 'RAM ' + $R + (Bar ($(if ($running) { ($RamNow / 1GB) / [Math]::Max(1, $ramMax) } else { 0 })) $barW) + $c.text + $(if ($running) { ' {0,4:0.0}/{1} GB' -f ($RamNow / 1GB), $ramMax } else { "   -/$ramMax GB" }) + $R)
    $rows.Add($c.soft + 'CPU ' + $R + (Bar ($(if ($running) { $CpuNow / 100 } else { 0 })) $barW) + $c.text + $(if ($running) { ' {0,4:0}%' -f $CpuNow } else { '    -' }) + $R)
    $plTxt = if ($HasFriendAddr -and (PlayitOn)) { $c.green + '●' } else { $c.yellow + '●' }
    $rows.Add($c.soft + (L 'Paket ') + $R + $Bo + $PackColor[$ActivePack] + (PackName $ActivePack) + $R + $(if ($RamPending) { $c.yellow + ' !' + $R } else { '' }) + $c.dark + '  ·  ' + $R + $c.soft + (L 'dış ') + $R + $plTxt + $R + $(if ($BackupStage) { $c.dark + '  ·  ' + $R + $c.brass + (L 'yedek...') + $R } else { '' }))
    $rows.Add($(if ($HasFriendAddr) { $Bo + $c.cyan + $FriendAddr } else { $c.dim + (L 'yerel: localhost') }) + $R)
    $rows.Add($c.dark + '── ' + $R + $c.dim + (L 'son olaylar ') + $c.dark + ('─' * [Math]::Max(0, $W - 15)) + $R)
    $evH = $H - $rows.Count - 2
    if ($Mode -in 'kapat', 'closing') {
        $ov = if ($Mode -eq 'kapat') { Render-Confirm $W ($evH + 1) } else { Render-Closing $W ($evH + 1) }
        $rows.RemoveAt($rows.Count - 1)
        foreach ($l in $ov) { $rows.Add($l.Substring([Math]::Min(1, $l.Length))) }
        $rows.Add($(if ($Mode -eq 'kapat') { $c.text + (L 'Enter menü · K tamamen kapat · Esc vazgeç') } else { $c.dim + (L 'kapanıyor, bekle...') }) + $R)
        return , $rows
    }
    $ev = New-Object System.Collections.Generic.List[string]
    $tw = [Math]::Max(8, $W - 8)   # "SS:dd " (6) + işaret "▲ " (2) sütunundan sonra kalan genişlik
    for ($i = $Log.Count - 1; $i -ge 0 -and $ev.Count -lt $evH; $i--) {
        $en = $Log[$i]
        $prob = ($en.K -ceq 'warn' -or $en.K -ceq 'error')
        # Uyarı ve hatalar Genel / Uyarılar / Hatalar süzgecine uyar; diğerleri Genel süzgecine
        if (($FilterMask -band [SyHost.ConsoleView]::Category([string]$en.K)) -eq 0) { continue }
        if (-not $prob -and $MiniKinds -notcontains $en.K) { continue }
        $bd = $Badge[$en.K]
        if (-not $prob) { $ev.Insert(0, $c.dark + $en.T.Substring(0, 5) + ' ' + $R + $bd[2] + $en.M + $R); continue }
        # Uyarı/hata: kesilmez, 2-3 satıra sarılır (bilinen durumda sade cümle, değilse ham satır)
        $hint = [SyHost.LogDoctor]::Explain([string]$en.K, [string]$en.M)
        $text = if ($hint) { L $hint.Title } else { [string]$en.M }
        if ($en.N -gt 1) { $text += ' ×' + $en.N }
        $parts = [SyHost.ConsoleView]::Wrap($text, $tw)
        $max = if ($hint) { 2 } else { 3 }
        $block = New-Object System.Collections.Generic.List[string]
        for ($j = 0; $j -lt $parts.Count -and $j -lt $max; $j++) {
            $part = $parts[$j]
            if ($j -eq $max - 1 -and $parts.Count -gt $max) { $part = $part.Substring(0, [Math]::Max(0, $part.Length - 1)) + '…' }
            $mark = if ($en.K -ceq 'warn') { '▲ ' } else { '◆ ' }
            if ($j -eq 0) { $block.Add($c.dark + $en.T.Substring(0, 5) + ' ' + $R + $bd[1] + $mark + $R + $bd[2] + $part + $R) }
            else { $block.Add('        ' + $bd[2] + $part + $R) }
        }
        $ev.InsertRange(0, $block)
    }
    while ($ev.Count -gt $evH) { $ev.RemoveAt(0) }
    if ($ev.Count -eq 0) { $ev.Add($c.dim + (L 'henüz bir şey yok') + $R) }
    while ($ev.Count -lt $evH) { $ev.Add('') }
    foreach ($l in $ev) { $rows.Add($l) }
    $pc = Get-ProblemCounts
    $rows.Add((Key 'F4' (L 'büyüt')) + (Key 'F2' (L 'gizle')) + (Key 'F6' (L 'üstte')) + $(if ($pc[0] + $pc[1] -gt 0) { Key 'F8' (L 'hata') } else { '' }) + $c.red + $Bo + 'F10' + $R + $c.dim + (L ' kapat') + $R)
    , $rows
}

function Render-Server([int]$W, [int]$H) {
    $all = New-Object System.Collections.Generic.List[string]
    if ($UiMode -eq 'kucuk') {
        foreach ($mr in (Render-Mini ($W - 1) ($H - 1))) { $all.Add(' ' + $mr) }
        return , $all
    }
    $script:ShowLogo = ($H -ge 34 -and $W -ge 70)
    foreach ($hr in (Render-Header $W)) { $all.Add($hr) }
    $all.Add(' ' + (Get-StatusStrip))
    $label = switch ($Mode) { 'help' { (L 'YARDIM') } 'paket' { (L 'PAKETLER') } 'komutlar' { (L 'KOMUTLAR') } 'hata' { (L 'SORUN AYRINTISI') } 'kapat' { (L 'KAPAT') } 'closing' { (L 'KAPATILIYOR') } default { if ($Detail) { (L 'KONSOL · detaylı') } else { (L 'KONSOL · sade (önemli olaylar)') } } }
    $extra = if ($Mode -eq 'log' -and $Scroll -gt 0) { $c.yellow + (L ' ▲ {0} satır yukarıdasın · End ile en alta ' $Scroll) + $R } elseif ($BackupStage) { $c.brass + ' ' + (Spin) + (L ' yedek alınıyor... ') + $R } else { '' }
    if ($Mode -eq 'log') { $extra += Get-FilterBar }
    $all.Add((Rule $label $W $extra))
    $bodyH = $H - $all.Count - 3
    $body = switch ($Mode) { 'help' { Render-Help $W $bodyH } 'paket' { Render-Packs $W $bodyH } 'komutlar' { Render-Commands $W $bodyH } 'hata' { Render-Problem $W $bodyH } 'kapat' { Render-Confirm $W $bodyH } 'closing' { Render-Closing $W $bodyH } default { Render-Log $W $bodyH } }
    foreach ($br2 in $body) { $all.Add($br2) }
    $all.Add($c.dark + ('─' * $W) + $R)
    $all.Add(' ' + (Key 'F1' (L 'nasıl kullanılır')) + (Key 'F2' (L 'gizle')) + (Key 'F3' (L 'paket')) + (Key 'F4' (L 'küçük')) + (Key 'F5' (L 'detaylı konsol')) + (Key 'F7' (L 'profil')) + (Key 'F8' (L 'süzgeç')) + $c.dark + '│  ' + $R + (Pill '200;30;45' '255;255;255' (L 'F10 KAPAT')))
    , $all
}

# ---------- Çizim: kare ----------
# Bir kareyi hazırla: her satır tam $W genişliğinde. Test modunda dosyaya yazılan şey de budur.
# ---------- Yeni ekranlar için ortak yardımcılar (C#: App.FirstRun.cs, App.Settings.cs) ----------
# İlk açılış durumu (C#: FirstRunState). Arka plan işi: Job (çalışırken $null değil), Sync (iş ile paylaşılan tablo:
# Done bitti mi, Text ekranda görünen ilerleme yazısı, Error hata metni).
function New-FirstRunState {
    [pscustomobject]@{
        Steps = New-Object System.Collections.Generic.List[string]; Index = 0; Sel = 0
        ReturnTo = $null      # $null: ilk açılış; 'settings': Ayarlar'dan açılan tek adım
        Target = $null        # kurulum yeri
        OtherInstall = $null  # bilgisayardaki başka bir SyHost
        Note = $null; NoteCol = $null   # adımın altındaki kısa not
        Confirm = $false      # OneDrive uyarısından sonra ikinci Enter bekleniyor
        Job = $null; Sync = [hashtable]::Synchronized(@{ Done = $true; Text = ''; Error = $null })
        Desk = $true; Start = $true
        Phase = ''            # arkadaş adımının alt aşaması: soru, indir, bagla, adres, hazir
        Code = $null          # playit eşleştirme kodu
        Field = 0             # 0: Minecraft adresi, 1: sesli sohbet adresi
        McAddr = ''; VoiceAddr = ''
    }
}
# Test modunda sabitlenebilen bilgiler (C#: FontOk, OsBuild, DefaultRootShown, LegacyDirShown, DryRunShown, ShortcutState)
function FontOk { if ($null -ne $TestFontOk) { return [bool]$TestFontOk }; [bool](Test-FontAvailable) }
function OsBuild { if ($null -ne $TestOsBuild) { return [int]$TestOsBuild }; [Environment]::OSVersion.Version.Build }
function DefaultRootShown { if ($null -ne $TestDefaultRoot) { return [string]$TestDefaultRoot }; Get-DefaultRoot }
function LegacyDirShown { if ($null -ne $TestLegacyDir) { return [string]$TestLegacyDir }; Get-LegacyDir }
function DryRunShown { if ($null -ne $TestDryRun) { return [bool]$TestDryRun }; [bool](Test-DryRun) }
# Kısayol durumu: 0 Masaüstü, 1 Başlat menüsü. Değer: Missing | Ours | Dead | OtherLive | Foreign
function Get-ShortcutState([int]$i) {
    if ($null -ne $TestShortcut) { $k = if ($i -eq 0) { 'desktop' } else { 'start' }; if ($TestShortcut.ContainsKey($k)) { return $TestShortcut[$k] }; return 'Missing' }
    Get-LinkState (Get-ShortcutLocations)[$i] $ExePath
}
# Seçili satır vurgusu (nabız gibi atan koyu kırmızı zemin; C#: SelLine)
function SelLine([string]$line, [int]$W) {
    $pulse = ([Math]::Sin((T) * 4) + 1) / 2
    $hlBg = "$E[48;2;$([int](45 + 35 * $pulse));$([int](14 + 6 * $pulse));$([int](20 + 8 * $pulse))m"
    $vl = VLen $line
    $hlBg + $line.Replace($R, $R + $hlBg) + (' ' * [Math]::Max(0, $W - 1 - $vl)) + $R
}
function VersionLine { $c.dim + 'v' + $VersionText + '  ·  ' + $Edition + '  ·  sykait' + $R }
# Arayüz dilinin kurallarıyla büyük harf (Türkçede i → İ; İngilizce ve Japoncada i → I)
function Up([string]$s) { if ($null -eq $s) { return '' }; $s.ToUpper([Globalization.CultureInfo]::GetCultureInfo($(if ($LangCode -eq 'tr') { 'tr-TR' } else { 'en-US' }))) }
# Kısayolları istenen hâle getir: açıksa yaz (başka bir SyHost'unkini de değiştirir), kapalıysa bizimkini sil
# Kısayollar yazılabilir mi: gerçek çalışmada evet; test modunda yalnızca SYHOST_SHORTCUT_DIR bir test klasörünü gösteriyorsa
function ShortcutsWritable { (-not $TestFrame) -or [bool]$env:SYHOST_SHORTCUT_DIR }
function Apply-Shortcuts([bool]$desk, [bool]$start) {
    foreach ($p in @(@('kisayolMasaustu', $desk), @('kisayolBaslat', $start))) { $Cfg | Add-Member -NotePropertyName $p[0] -NotePropertyValue $p[1] -Force }
    Save-Config
    if (-not (ShortcutsWritable)) { return }
    $desc = L 'SyHost - modlu Minecraft sunucu merkezi'
    $locs = @(Get-ShortcutLocations)
    $want = @($desk, $start)
    for ($i = 0; $i -lt $locs.Count; $i++) {
        try {
            if ($want[$i]) { [void](Write-Shortcut $locs[$i] $ExePath $desc) }
            elseif ((Get-LinkState $locs[$i] $ExePath) -eq 'Ours') { Remove-Item -LiteralPath $locs[$i] -Force }
        } catch {}
    }
}
# Dile bağlı tablolar (açılışta bir kez hesaplananlar): dil değişince ve eski veriler taşınınca yeniden hesaplanır
function Init-Tables {
    $script:FriendAddr = if ($HasFriendAddr) { $Cfg.arkadasAdresi } else { (L 'henüz yok') }
    $script:PrioTr = @{ Normal = (L 'Normal'); AboveNormal = (L 'Normal Üstü'); High = (L 'Yüksek'); BelowNormal = (L 'Düşük'); Idle = (L 'En Düşük') }
    $script:Verbs = @((L 'Dişliler hizalanıyor'), (L 'Çarklar yağlanıyor'), (L 'Pirinç parlatılıyor'), (L 'Redstone ısıtılıyor'), (L "Chunk'lar örülüyor"),
        (L "Creeper'lar sakinleştiriliyor"), (L 'Köylüler pazarlığa hazırlanıyor'), (L 'Elmaslar sayılıyor'), (L 'Su çarkı çevriliyor'),
        (L 'Biyomlar boyanıyor'), (L 'Ender incileri cilalanıyor'), (L 'Mekanik presler ayarlanıyor'), (L 'Trenler raya oturtuluyor'), (L 'Rüzgar değirmeni kuruluyor'))
    $script:StatusLook = @{ KAPALI = @($c.red, (L 'KAPALI')); BASLIYOR = @($c.yellow, (L 'AÇILIYOR')); ACIK = @($c.green, (L 'AÇIK')); DURUYOR = @($c.orange, (L 'KAPANIYOR')) }
    $script:StageNames = @{ 0 = (L 'Java açılıyor'); 1 = (L 'Java açılıyor'); 2 = (L 'Modlar yükleniyor'); 3 = (L 'Sunucu ayarları yükleniyor'); 4 = (L 'Dünya hazırlanıyor') }
    $script:Badge = New-Badges
    $script:BadgeW = Get-BadgeW
    $script:Builtins = if ($LangCode -eq 'tr') { $BuiltinsTr } else { $BuiltinsEn }
    # Tepsi menüsü (dil değişince de güncellenir; menü bir sonraki açılışta yeni yazılarla görünür)
    try { [SyHost.Tray]::SetLabels((L 'Paneli Göster'), (L 'Paneli Gizle'), (L 'Küçük / Büyük Mod  (Ctrl+Alt+K)'), (L 'Sunucuyu Yeniden Başlat'), (L "SyHost'u Kapat")) } catch {}
}
# Klasör simgelerini ve dile göre adlarını arka planda yeniden uygula (yeni sunucu, ilk yedek). Test modunda yapılmaz.
function Refresh-FolderLook {
    if ($TestFrame) { return }
    try { $null = Start-FolderLook $AppRoot $LangCode @(foreach ($sv in $Servers) { [string]$sv.klasor }) } catch {}
}
# Yeni sunucuya SyHost'un Minecraft sunucu listesi simgesi (server-icon.png); paketin kendi simgesi varsa dokunulmaz
function Copy-ServerIcon([string]$dir) {
    try {
        $dst = [IO.Path]::Combine($dir, 'server-icon.png')
        if (-not [IO.Directory]::Exists($dir) -or [IO.File]::Exists($dst)) { return }
        foreach ($src in [IO.Path]::Combine($AppDir, 'icons\server-icon.png'), [IO.Path]::Combine([IO.Path]::GetDirectoryName($AppDir), 'src\SyHost\Assets\server-icon.png')) {
            if ([IO.File]::Exists($src)) { [IO.File]::Copy($src, $dst, $false); return }
        }
    } catch {}
}
# Açılışta oluşan ana menü mesajı (Türkçe anahtar): ana menü ilk görününce gösterilir
$PendingHomeMsg = $null
function Show-PendingHomeMsg { if ($PendingHomeMsg) { Home-Msg (L $PendingHomeMsg); $script:PendingHomeMsg = $null } }
# SyHost'u (yeniden) aç: başlatıcı varsa onu, yoksa (geliştirirken) betiği doğrudan
function Start-SyHost([string]$exe, [switch]$NoSplash) {
    if ($exe -and (Test-Path -LiteralPath $exe -PathType Leaf)) {
        if ($NoSplash) { Start-Process -FilePath $exe -ArgumentList '--no-splash' } else { Start-Process -FilePath $exe }
        return
    }
    # Başlatıcı yok (geliştirirken repodan çalışıyor): conhost içinde PowerShell'le yeniden aç. Betikler bu bilgisayarda
    # yazıldığı için RemoteSigned yeter. Tam yollar: yalın adlar çalışma klasöründe (SyHost klasörü) de aranırdı.
    $sys = [Environment]::SystemDirectory
    $a = "`"$([IO.Path]::Combine($sys, 'WindowsPowerShell\v1.0\powershell.exe'))`" -NoProfile -ExecutionPolicy RemoteSigned -File `"$SrcDir\SyHost.ps1`" -Root `"$AppRoot`"" + $(if ($NoSplash) { ' -NoSplash' } else { '' })
    Start-Process ([IO.Path]::Combine($sys, 'conhost.exe')) -ArgumentList $a
}

# Yeni ekranlar (her biri kendi dosyasında; C# App.FirstRun.cs + App.PlayitSetup.cs, App.Settings.cs, App.Uninstall.cs)
. (Join-Path $SrcDir 'FirstRun.ps1')
. (Join-Path $SrcDir 'Settings.ps1')
. (Join-Path $SrcDir 'Uninstall.ps1')

function Build-Frame([int]$W, [int]$H) {
    $showCursor = $false; $cursorCol = 1
    switch ($Screen) {
        'splash' { $rows = Render-Splash $W $H }
        'outro' { $rows = Render-Outro $W $H }
        'home' { $rows = Render-Home $W $H }
        'wizard' { $rows = Render-Wizard $W $H }
        'firstrun' { $rows = Render-FirstRun $W $H }
        'settings' { $rows = Render-Settings $W $H }
        'uninstall' { $rows = Render-Uninstall $W $H }
        'profile' { $rows = Render-Profile $W $H }
        default {
            $rows = Render-Server $W $H
            # Öneriler giriş satırının hemen üstünde (Minecraft'taki gibi), alttaki satırların üzerine çizilir
            $sug = Get-InputSuggest
            $box = Get-SuggestRows $W $sug
            for ($bi = 0; $bi -lt $box.Count -and $bi -lt $rows.Count; $bi++) { $rows[$rows.Count - $box.Count + $bi] = $box[$bi] }
            $promptCol = if ($S -and $S.Running) { $c.green } else { $c.red }
            $prompt = ' ' + $promptCol + $Bo + '❯' + $R + ' '
            $maxIn = $W - 5
            $shown = Tail-ByWidth $InputText $maxIn   # sığmayan baş kısım görünmez (geniş karakter 2 sütun)
            # İmleç yanıp sönmez: konsolun kendi imleci hiç gösterilmez, yerine sabit bir çizgi çizilir
            $caret = $c.brass + '▏' + $R
            if ($Mode -eq 'closing') { $rows.Add('') }
            elseif ($shown.Length -eq 0) { $rows.Add($prompt + $caret + $c.dark + (L 'komut yaz... (F1 yardım)') + $R) }
            else {
                $ghost = [SyHost.Cmds]::Ghost($InputText, $sug, $SugSel)
                $rows.Add($prompt + $c.text + $shown + $R + $caret + $(if ($ghost.Length -gt 0) { $c.dark + (Fit-V $ghost ([Math]::Max(0, $maxIn - (VLen $shown)))) + $R } else { '' }))
            }
        }
    }
    $newFrame = New-Object string[] $H
    for ($i = 0; $i -lt $H; $i++) {
        $line = if ($i -lt $rows.Count) { PadV $rows[$i] $W } else { ' ' * $W }
        $newFrame[$i] = $line
    }
    # Gizli kod efekti (parlama, sarsıntı, piksel patlaması, başarım kutusu; SyHost.Effects.cs)
    $ke = (T) - $KonamiAt
    if ($ke -ge 0 -and $ke -lt [SyHost.Fx]::Length) { $newFrame = [SyHost.Fx]::Apply($newFrame, $W, $ke, $KonamiOx, $KonamiOy, (L 'Başarım kazanıldı!'), (L 'Gizli kod · SyHost Craft')) }
    @{ Frame = $newFrame; ShowCursor = $showCursor; CursorCol = $cursorCol }
}
# Kareyi konsola çiz: yalnızca değişen satırlar yazılır
function Render {
    $W = [Console]::WindowWidth - 1; $H = [Console]::WindowHeight
    try { if ([Console]::BufferHeight -ne $H -or [Console]::BufferWidth -ne ($W + 1)) { [Console]::SetBufferSize($W + 1, $H) } } catch {}
    $fr = Build-Frame $W $H
    $newFrame = $fr.Frame
    $sb = New-Object Text.StringBuilder
    [void]$sb.Append("$E[?25l")
    for ($i = 0; $i -lt $H; $i++) {
        $line = $newFrame[$i]
        # -cne: yalnızca harf büyüklüğü değişen satır da yeniden çizilsin (-ne büyük/küçük harfe bakmaz)
        if ($i -ge $PrevFrame.Count -or $PrevFrame[$i] -cne $line) { [void]$sb.Append("$E[$($i + 1);1H").Append($line) }
    }
    $script:PrevFrame = $newFrame
    if ($fr.ShowCursor) { [void]$sb.Append("$E[$H;$($fr.CursorCol)H$E[?25h") }
    [Console]::Write($sb.ToString())
}
function Animating {
    if ($Screen -in 'splash', 'wizard', 'home', 'outro', 'firstrun', 'settings', 'uninstall', 'profile') { return $true }
    if ($Screen -eq 'server' -and $UiMode -eq 'buyuk') { return $true }
    if ($Screen -eq 'server' -and ($Status -in 'BASLIYOR', 'DURUYOR' -or $Mode -in 'closing', 'kapat' -or $BackupStage)) { return $true }
    $false
}

# ---------- Test modu: tek bir kareyi dosyaya yaz ----------
# SyHost.ps1 -TestFrame senaryo.json -TestOut kare.txt
# Senaryodaki durumu kurar, saati dondurur, bir kare çizer ve satırları dosyaya yazar.
# C# sürümündeki App.RunFrameTest / ApplyScenario'nun birebir karşılığı (src\SyHost\App\App.cs):
# aynı senaryo iki sürümde de çalıştırılır, iki çıktı bayt bayt aynı olmalıdır (tests\parity).
# Dil ve ayarlar normal açılıştaki gibi ayarlar.json'dan, sunucular sunucular.json'dan gelir.
if ($TestFrame) {
    $TestOutPath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($TestOut)
    try {
        $TestScn = Get-Content -LiteralPath $TestFrame -Raw -Encoding UTF8 | ConvertFrom-Json
        $TestInv = [Globalization.CultureInfo]::InvariantCulture
        # Alan var ve null değil mi (C#: Has)
        function Test-ScnHas($obj, [string]$name) { $null -ne $obj -and $null -ne $obj.PSObject.Properties[$name] -and $null -ne $obj.PSObject.Properties[$name].Value }
        function ConvertTo-ScnDate($v) { [datetime]::ParseExact([string]$v, 'yyyy-MM-dd HH:mm:ss', $TestInv) }

        # Saat donar: T ve Get-Date hep senaryodaki değeri verir
        $TestT = [double]$TestScn.t
        $TestNow = ConvertTo-ScnDate $TestScn.now
        function T { $script:TestT }
        function Get-Date([string]$Format) { if ($Format) { $script:TestNow.ToString($Format) } else { $script:TestNow } }
        if (Test-ScnHas $TestScn 'version') { $Version = [string]$TestScn.version; $VersionText = $Version }
        if (Test-ScnHas $TestScn 'edition') { $Edition = [string]$TestScn.edition }
        $TestW = [int]$TestScn.w; $TestH = [int]$TestScn.h
        $TestSt = $TestScn.state
        if ($TestSt -is [System.Management.Automation.PSCustomObject]) {
            if (Test-ScnHas $TestSt 'screen') { $Screen = [string]$TestSt.screen }
            if (Test-ScnHas $TestSt 'splashStart') { $SplashStart = [double]$TestSt.splashStart }
            if (Test-ScnHas $TestSt 'outroStart') { $OutroStart = [double]$TestSt.outroStart }
            # Rastgelelik kapalı: glitch ve yeni meteor yok, yalnızca senaryodakiler
            $GlitchNext = 1e9; $GlitchUntil = 0.0
            if (Test-ScnHas $TestSt 'glitch') {
                $TestG = $TestSt.glitch
                $GlitchUntil = [double]$TestG.until
                $GlitchNext = if ($null -ne $TestG.PSObject.Properties['next']) { [double]$TestG.next } else { 1e9 }
                $GlitchRows = @{}
                foreach ($TestP in $TestG.rows.PSObject.Properties) { $GlitchRows[[int]::Parse($TestP.Name, $TestInv)] = [int]$TestP.Value }
            }
            $MeteorNextSpawn = if (Test-ScnHas $TestSt 'meteorNextSpawn') { [double]$TestSt.meteorNextSpawn } else { 1e9 }
            $MeteorLastT = $TestT
            $StarsSize = "$TestW,$TestH"
            $Stars = @{}
            if (Test-ScnHas $TestSt 'stars') {
                foreach ($TestS in $TestSt.stars) {
                    $TestRow = [int]$TestS[0]
                    if (-not $Stars.ContainsKey($TestRow)) { $Stars[$TestRow] = New-Object System.Collections.Generic.List[object] }
                    $Stars[$TestRow].Add(@([int]$TestS[1], [double]$TestS[2]))
                }
            }
            $Meteors = New-Object System.Collections.Generic.List[hashtable]
            if (Test-ScnHas $TestSt 'meteors') {
                foreach ($TestM in $TestSt.meteors) {
                    $Meteors.Add(@{ x = [double]$TestM.x; y = [double]$TestM.y; vx = [double]$TestM.vx; vy = [double]$TestM.vy; len = [int]$TestM.len; age = [double]$TestM.age; life = [double]$TestM.life })
                }
            }

            # Ana menü
            if (Test-ScnHas $TestSt 'homeSel') { $HomeSel = [int]$TestSt.homeSel }
            if (Test-ScnHas $TestSt 'homeMode') { $HomeMode = [string]$TestSt.homeMode }
            if (Test-ScnHas $TestSt 'homeMsg') { $HomeMsg = [string]$TestSt.homeMsg }
            if (Test-ScnHas $TestSt 'homeMsgUntil') { $HomeMsgUntil = ConvertTo-ScnDate $TestSt.homeMsgUntil }
            if (Test-ScnHas $TestSt 'modCounts') { foreach ($TestP in $TestSt.modCounts.PSObject.Properties) { $ModCountCache[$TestP.Name] = [int]$TestP.Value } }
            if (Test-ScnHas $TestSt 'worldSizes') { foreach ($TestP in $TestSt.worldSizes.PSObject.Properties) { $WorldSizeCache[$TestP.Name] = [string]$TestP.Value } }
            if (Test-ScnHas $TestSt 'sysFree') { $SysFree = [double]$TestSt.sysFree }
            if (Test-ScnHas $TestSt 'totalRam') { $TotalRam = [double]$TestSt.totalRam }
            if (Test-ScnHas $TestSt 'threads') { $Threads = [int]$TestSt.threads }
            if (Test-ScnHas $TestSt 'javaFound') {
                $TestJavaFound = [bool]$TestSt.javaFound
                function Find-Java([int]$major) { if ($script:TestJavaFound) { 'java.exe' } else { $null } }
            }
            # playit yok; açık mı kapalı mı senaryo söyler (yoksa kapalı)
            $Pl = [pscustomobject]@{ Running = ((Test-ScnHas $TestSt 'playitOn') -and [bool]$TestSt.playitOn) }

            # Sunucu ekranı
            if (Test-ScnHas $TestSt 'cur') { $Cur = $null; foreach ($TestSv in $Servers) { if ($TestSv.id -ceq [string]$TestSt.cur) { $Cur = $TestSv; break } } }
            if (Test-ScnHas $TestSt 'status') { $Status = [string]$TestSt.status }
            if (Test-ScnHas $TestSt 'mode') { $Mode = [string]$TestSt.mode }
            if (Test-ScnHas $TestSt 'uiMode') { $UiMode = [string]$TestSt.uiMode }
            if (Test-ScnHas $TestSt 'detail') { $Detail = [bool]$TestSt.detail }
            if (Test-ScnHas $TestSt 'scroll') { $Scroll = [int]$TestSt.scroll }
            # Süreç yok: yalnızca "çalışıyor mu" bilgisi
            # Sahte sunucu: Send hiçbir yere gitmez (C#: ServerProcess.FakeRunning)
            if (Test-ScnHas $TestSt 'running') { $S = [pscustomobject]@{ Running = [bool]$TestSt.running }; $S | Add-Member -MemberType ScriptMethod -Name Send -Value { param($t) } }
            if (Test-ScnHas $TestSt 'startTime') { $StartTime = ConvertTo-ScnDate $TestSt.startTime }
            if (Test-ScnHas $TestSt 'players') { foreach ($TestP in $TestSt.players) { [void]$Players.Add([string]$TestP) } }
            if (Test-ScnHas $TestSt 'ramNow') { $RamNow = [double]$TestSt.ramNow }
            if (Test-ScnHas $TestSt 'cpuNow') { $CpuNow = [double]$TestSt.cpuNow }
            if (Test-ScnHas $TestSt 'loadedRamMax') { $LoadedRamMax = [int]$TestSt.loadedRamMax }
            if (Test-ScnHas $TestSt 'ramPending') { $RamPending = [bool]$TestSt.ramPending }
            if (Test-ScnHas $TestSt 'activePack') { $ActivePack = [string]$TestSt.activePack }
            if (Test-ScnHas $TestSt 'packSel') { $PackSel = [int]$TestSt.packSel }
            if (Test-ScnHas $TestSt 'stage') { $Stage = [int]$TestSt.stage }
            if (Test-ScnHas $TestSt 'stopPhase') { $StopPhase = [int]$TestSt.stopPhase }
            if (Test-ScnHas $TestSt 'expectedStart') { $ExpectedStart = [int]$TestSt.expectedStart }
            if (Test-ScnHas $TestSt 'modCount') { $ModCount = [int]$TestSt.modCount }
            if (Test-ScnHas $TestSt 'backupStage') { $BackupStage = [string]$TestSt.backupStage }
            if (Test-ScnHas $TestSt 'autoRestartAt') { $AutoRestartAt = ConvertTo-ScnDate $TestSt.autoRestartAt }
            if (Test-ScnHas $TestSt 'closingSince') { $ClosingSince = ConvertTo-ScnDate $TestSt.closingSince }
            if (Test-ScnHas $TestSt 'shutdownStopAt') { $ShutdownStopAt = ConvertTo-ScnDate $TestSt.shutdownStopAt }
            if (Test-ScnHas $TestSt 'finishAt') { $FinishAt = ConvertTo-ScnDate $TestSt.finishAt }
            if (Test-ScnHas $TestSt 'afterClose') { $AfterClose = [string]$TestSt.afterClose }
            if (Test-ScnHas $TestSt 'inputText') { $InputText = [string]$TestSt.inputText }
            if (Test-ScnHas $TestSt 'winUstte') { $Win.ustte = [bool]$TestSt.winUstte }
            if (Test-ScnHas $TestSt 'filterMask') { $FilterMask = [int]$TestSt.filterMask }
            if (Test-ScnHas $TestSt 'errSel') { $ErrSel = [int]$TestSt.errSel }
            if (Test-ScnHas $TestSt 'log') {
                foreach ($TestE in $TestSt.log) {
                    $TestLe = [pscustomobject]@{ T = [string]$TestE.T; K = [string]$TestE.K; M = [string]$TestE.M; V = [bool]$TestE.V; N = 1; D = $null }
                    if (Test-ScnHas $TestE 'N') { $TestLe.N = [int]$TestE.N }
                    if (Test-ScnHas $TestE 'D') { $TestLe.D = New-Object System.Collections.Generic.List[string]; foreach ($TestD in $TestE.D) { $TestLe.D.Add([string]$TestD) } }
                    $Log.Add($TestLe)
                }
            }

            # Sihirbaz
            if (Test-ScnHas $TestSt 'wizard') {
                $TestWz = $TestSt.wizard; $TestI = $TestWz.info
                $TestInfo = [pscustomobject]@{
                    Path = [string]$TestI.Path; Name = [string]$TestI.Name; Version = [string]$TestI.Version; Mc = [string]$TestI.Mc; Loader = [string]$TestI.Loader; LoaderVer = [string]$TestI.LoaderVer
                    Java = [int]$TestI.Java; Mods = [int]$TestI.Mods; ClientOnly = [int]$TestI.ClientOnly
                    Saves = @(foreach ($TestX in $TestI.Saves) { [string]$TestX }); SizeMb = [double]$TestI.SizeMb
                }
                $Wiz = New-WizState ([string]$TestWz.step) $TestInfo ([string]$TestWz.name) ([int]$TestWz.worldSel)
                if (Test-ScnHas $TestWz 'worldSrc') { $Wiz.WorldSrc = [string]$TestWz.worldSrc }
                if (Test-ScnHas $TestWz 'hits') { foreach ($TestHit in $TestWz.hits) { $Wiz.Hits.Add([pscustomobject]@{ Slug = [string]$TestHit.Slug; Title = [string]$TestHit.Title; Description = [string]$TestHit.Description; Downloads = [long]$TestHit.Downloads }) } }
                if (Test-ScnHas $TestWz 'world') {
                    $TestWo = $TestWz.world
                    if (Test-ScnHas $TestWo 'seed') { $Wiz.World.Seed = [string]$TestWo.seed }
                    if (Test-ScnHas $TestWo 'type') { $Wiz.World.Type = [int]$TestWo.type }
                    if (Test-ScnHas $TestWo 'diff') { $Wiz.World.Diff = [int]$TestWo.diff }
                    if (Test-ScnHas $TestWo 'mode') { $Wiz.World.Mode = [int]$TestWo.mode }
                    if (Test-ScnHas $TestWo 'hard') { $Wiz.World.Hard = [bool]$TestWo.hard }
                    if (Test-ScnHas $TestWo 'field') { $Wiz.World.Field = [int]$TestWo.field }
                }
                if (Test-ScnHas $TestWz 'note') { $Wiz.Note = [string]$TestWz.note }
                if (Test-ScnHas $TestWz 'shaders') { foreach ($TestX in $TestWz.shaders) { $Wiz.Shaders.Add([string]$TestX) } }
                if (Test-ScnHas $TestWz 'resources') { foreach ($TestX in $TestWz.resources) { $Wiz.Resources.Add([string]$TestX) } }
                if (Test-ScnHas $TestWz 'target') { $Wiz.Target = [string]$TestWz.target }
                if (Test-ScnHas $TestWz 'startedAt') { $Wiz.StartedAt = ConvertTo-ScnDate $TestWz.startedAt }
                if (Test-ScnHas $TestWz 'sync') {
                    $TestY = $TestWz.sync
                    $TestSync = [hashtable]::Synchronized(@{ Steps = @(); Pct = 0; Count = ''; Detail = ''; Done = $false; Error = $null; Result = $null; Failed = @() })
                    $TestNames = @(Get-InstallStepNames $TestInfo)
                    $TestK = 0
                    $TestSync.Steps = @(foreach ($TestX in $TestY.steps) { [hashtable]::Synchronized(@{ N = $(if ($TestK -lt $TestNames.Count) { $TestNames[$TestK] } else { '' }); S = [int]$TestX }); $TestK++ })
                    if (Test-ScnHas $TestY 'pct') { $TestSync.Pct = [int]$TestY.pct }
                    if (Test-ScnHas $TestY 'count') { $TestSync.Count = [string]$TestY.count }
                    if (Test-ScnHas $TestY 'detail') { $TestSync.Detail = [string]$TestY.detail }
                    if (Test-ScnHas $TestY 'error') { $TestSync.Error = [string]$TestY.error }
                    if (Test-ScnHas $TestY 'failed') { $TestSync.Failed = @(foreach ($TestX in $TestY.failed) { [string]$TestX }) }
                    $Wiz.Sync = $TestSync
                }
            }
            # Profil ekranı (C#: App.cs, aynı alanlar)
            if (Test-ScnHas $TestSt 'profile') {
                $TestPr = $TestSt.profile
                $TestSrv = $null; foreach ($TestX in $Servers) { if ($TestX.id -eq [string]$TestPr.server) { $TestSrv = $TestX } }
                $ProfSrv = $TestSrv
                $Prof = [SyHost.ProfileState]::Load([string]$TestSrv.klasor, [string]$TestSrv.ad)
                if (Test-ScnHas $TestPr 'return') { $Prof.Return = [string]$TestPr.return }
                if (Test-ScnHas $TestPr 'props') { foreach ($TestQ in $TestPr.props.PSObject.Properties) { $Prof.Props[$TestQ.Name] = [string]$TestQ.Value } }
                $Prof.Motd = [SyHost.MotdDoc]::Parse($(if (Test-ScnHas $TestPr 'motd') { [string]$TestPr.motd } else { $Prof.Get('motd', '') }))
                if (Test-ScnHas $TestPr 'field') { $Prof.Field = [int]$TestPr.field }
                if (Test-ScnHas $TestPr 'mode') { $Prof.Mode = [string]$TestPr.mode }
                if (Test-ScnHas $TestPr 'wl') { foreach ($TestX in $TestPr.wl) { $Prof.Wl.Add([string]$TestX) } }
                if (Test-ScnHas $TestPr 'wlInput') { $Prof.WlInput = [string]$TestPr.wlInput }
                if (Test-ScnHas $TestPr 'wlSel') { $Prof.WlSel = [int]$TestPr.wlSel }
                if (Test-ScnHas $TestPr 'template') { $Prof.Template = [int]$TestPr.template }
                if (Test-ScnHas $TestPr 'note') { $Prof.Note = [string]$TestPr.note }
                if (Test-ScnHas $TestPr 'noteKind') { $Prof.NoteKind = [string]$TestPr.noteKind }
                if (Test-ScnHas $TestPr 'hasIcon') { $Prof.HasIcon = [bool]$TestPr.hasIcon }
            }
            # Mod paketi güncelleme ekranı (C#: App.cs, aynı alanlar)
            if (Test-ScnHas $TestSt 'update') {
                $TestUp = $TestSt.update
                $TestSrv = $null; foreach ($TestX in $Servers) { if ($TestX.id -eq [string]$TestUp.server) { $TestSrv = $TestX } }
                $Wiz = New-WizState ([string]$TestUp.step) $null ([string]$TestSrv.ad) 0
                $Wiz.Mode = 'guncelle'; $Wiz.Server = $TestSrv; $Wiz.StartedAt = Get-Date
                if (Test-ScnHas $TestUp 'oldVer') { $Wiz.OldVer = [string]$TestUp.oldVer }
                if (Test-ScnHas $TestUp 'note') { $Wiz.Note = [string]$TestUp.note }
                if (Test-ScnHas $TestUp 'check') {
                    $TestCk = $TestUp.check; $TestR = New-Object SyHost.PackCheck
                    $TestR.State = [string]$TestCk.state; $TestR.Current = [string]$TestCk.current; $TestR.Latest = [string]$TestCk.latest; $TestR.FileName = [string]$TestCk.fileName
                    $Wiz.CheckRes = $TestR
                }
                if (Test-ScnHas $TestUp 'pct') { $Wiz.Dl = New-Object SyHost.PackJob; $Wiz.Dl.Pct = [int]$TestUp.pct }
            }
        }

        # ---------- Yeni ekranlar (ilk açılış, ayarlar, kaldır): C# App.TestScenario.cs ile aynı alanlar ----------
        if ($TestSt -is [System.Management.Automation.PSCustomObject]) {
            function Get-ScnStr($o, [string]$n) { if ($null -ne $o.PSObject.Properties[$n] -and $o.$n -is [string]) { [string]$o.$n } else { $null } }
            function Get-ScnBool($o, [string]$n, [bool]$def = $false) { if ($null -ne $o.PSObject.Properties[$n] -and $o.$n -is [bool]) { [bool]$o.$n } else { $def } }
            function Get-ScnInt($o, [string]$n, [int]$def = 0) { if ($null -ne $o.PSObject.Properties[$n] -and $null -ne $o.$n -and $o.$n -isnot [string] -and $o.$n -isnot [bool]) { [int]$o.$n } else { $def } }
            function Get-ScnColor([string]$n) { switch ($n) { 'yellow' { $c.yellow } 'red' { $c.red } 'green' { $c.green } 'dim' { $c.dim } 'soft' { $c.soft } 'text' { $c.text } 'brass' { $c.brass } default { $null } } }
            if (Test-ScnHas $TestSt 'appRoot') { $AppRoot = [string]$TestSt.appRoot }
            if (Test-ScnHas $TestSt 'setupMode') { $SetupMode = [bool]$TestSt.setupMode }
            if (Test-ScnHas $TestSt 'defaultRoot') { $TestDefaultRoot = [string]$TestSt.defaultRoot }
            if (Test-ScnHas $TestSt 'legacyDir') { $TestLegacyDir = [string]$TestSt.legacyDir }
            if (Test-ScnHas $TestSt 'osBuild') { $TestOsBuild = [int]$TestSt.osBuild }
            if (Test-ScnHas $TestSt 'dryRun') { $TestDryRun = [bool]$TestSt.dryRun }
            if (Test-ScnHas $TestSt 'fontOk') { $TestFontOk = [bool]$TestSt.fontOk }
            if (Test-ScnHas $TestSt 'javaOwn') { $TestJavaOwn = [bool]$TestSt.javaOwn }
            if (Test-ScnHas $TestSt 'playitReady') { $TestPlayitReady = [bool]$TestSt.playitReady }
            if ((Test-ScnHas $TestSt 'javaFound') -and $TestSt.javaFound -is [System.Management.Automation.PSCustomObject]) {
                $TestJava = @{}
                foreach ($TestP in $TestSt.javaFound.PSObject.Properties) { $TestJava[[int]::Parse($TestP.Name, $TestInv)] = [bool]$TestP.Value }
                function Find-Java([int]$major) { if ($script:TestJava.ContainsKey($major) -and $script:TestJava[$major]) { 'java.exe' } else { $null } }
            }
            if (Test-ScnHas $TestSt 'shortcuts') {
                $TestShortcut = @{}
                foreach ($TestP in $TestSt.shortcuts.PSObject.Properties) {
                    $TestShortcut[$TestP.Name] = switch -CaseSensitive ([string]$TestP.Value) { 'ours' { 'Ours' } 'other' { 'OtherLive' } 'dead' { 'Dead' } 'foreign' { 'Foreign' } default { 'Missing' } }
                }
            }
            if (Test-ScnHas $TestSt 'migrated') { $FrMigrated = [pscustomobject]@{ Servers = (Get-ScnInt $TestSt.migrated 'servers'); Playit = (Get-ScnBool $TestSt.migrated 'playit') } }
            if (Test-ScnHas $TestSt 'movedTo') { $FrMovedTo = [string]$TestSt.movedTo }
            if (Test-ScnHas $TestSt 'firstRun') {
                $TestF = $TestSt.firstRun
                $Fr = New-FirstRunState
                $Fr.Index = Get-ScnInt $TestF 'index'; $Fr.Sel = Get-ScnInt $TestF 'sel'; $Fr.ReturnTo = Get-ScnStr $TestF 'returnTo'
                $Fr.Target = Get-ScnStr $TestF 'target'; $Fr.OtherInstall = Get-ScnStr $TestF 'otherInstall'
                $Fr.Note = Get-ScnStr $TestF 'note'; $Fr.NoteCol = Get-ScnColor (Get-ScnStr $TestF 'noteCol'); $Fr.Confirm = Get-ScnBool $TestF 'confirm'
                $Fr.Sync.Text = $(if ($null -ne (Get-ScnStr $TestF 'jobText')) { Get-ScnStr $TestF 'jobText' } else { '' })
                $Fr.Desk = Get-ScnBool $TestF 'desk' $true; $Fr.Start = Get-ScnBool $TestF 'start' $true
                $Fr.Phase = $(if ($null -ne (Get-ScnStr $TestF 'phase')) { Get-ScnStr $TestF 'phase' } else { '' }); $Fr.Field = Get-ScnInt $TestF 'field'
                $Fr.McAddr = $(if ($null -ne (Get-ScnStr $TestF 'mcAddr')) { Get-ScnStr $TestF 'mcAddr' } else { '' })
                $Fr.VoiceAddr = $(if ($null -ne (Get-ScnStr $TestF 'voiceAddr')) { Get-ScnStr $TestF 'voiceAddr' } else { '' })
                foreach ($TestX in $TestF.steps) { $Fr.Steps.Add([string]$TestX) }
                if (Get-ScnBool $TestF 'busy') { $Fr.Job = 'test'; $Fr.Sync.Done = $false }
            }
            if (Test-ScnHas $TestSt 'settings') {
                $SetSel = Get-ScnInt $TestSt.settings 'sel'; $SetNote = Get-ScnStr $TestSt.settings 'note'; $SetNoteCol = Get-ScnColor (Get-ScnStr $TestSt.settings 'noteCol')
                # Gizli kod: kaçıncı adımda, ne zaman tamamlandı / yanlış girildi (senaryonun t'sine göre)
                $KonamiPos = Get-ScnInt $TestSt.settings 'konamiPos'
                if (Test-ScnHas $TestSt.settings 'konamiAt') { $KonamiAt = [double]$TestSt.settings.konamiAt }
                if (Test-ScnHas $TestSt.settings 'konamiFail') { $KonamiFail = [double]$TestSt.settings.konamiFail }
            }
            if (Test-ScnHas $TestSt 'uninstall') {
                $UnItems = New-Object System.Collections.Generic.List[object]
                foreach ($TestX in $TestSt.uninstall.items) {
                    $UnItems.Add([pscustomobject]@{
                        Key = (Get-ScnStr $TestX 'key'); Title = (Get-ScnStr $TestX 'title'); Detail = $(if ($null -ne (Get-ScnStr $TestX 'detail')) { Get-ScnStr $TestX 'detail' } else { '' })
                        On = (Get-ScnBool $TestX 'on'); NeedsAdmin = (Get-ScnBool $TestX 'needsAdmin'); State = (Get-ScnInt $TestX 'state'); Error = (Get-ScnStr $TestX 'error')
                    })
                }
                $UnSel = Get-ScnInt $TestSt.uninstall 'sel'; $UnPhase = $(if ($null -ne (Get-ScnStr $TestSt.uninstall 'phase')) { Get-ScnStr $TestSt.uninstall 'phase' } else { 'liste' })
            }
            # Tuşlar: durum kurulduktan sonra sırayla basılır (C#: TestKey). Tek karakter yazılan harftir;
            # diğerleri ConsoleKey adıdır (önüne Ctrl+, Shift+, Alt+ gelebilir).
            if (Test-ScnHas $TestSt 'keys') {
                function ConvertTo-TestKey([string]$s) {
                    if ($s.Length -eq 1) {
                        $ch = $s[0]; $n = [int]$ch
                        $key = if (($n -ge 97 -and $n -le 122) -or ($n -ge 65 -and $n -le 90)) { [ConsoleKey][int][char]::ToUpperInvariant($ch) }
                               elseif ($n -ge 48 -and $n -le 57) { [ConsoleKey]([int][ConsoleKey]::D0 + $n - 48) }
                               elseif ($ch -eq ' ') { [ConsoleKey]::Spacebar } elseif ($ch -eq '+') { [ConsoleKey]::OemPlus } elseif ($ch -eq '-') { [ConsoleKey]::OemMinus } elseif ($ch -eq '.') { [ConsoleKey]::OemPeriod }
                               else { [ConsoleKey]::NoName }
                        return New-Object ConsoleKeyInfo $ch, $key, ($n -ge 65 -and $n -le 90), $false, $false
                    }
                    $shift = $false; $alt = $false; $ctrl = $false
                    while ($true) {
                        if ($s.StartsWith('Ctrl+', [StringComparison]::Ordinal)) { $ctrl = $true; $s = $s.Substring(5) }
                        elseif ($s.StartsWith('Shift+', [StringComparison]::Ordinal)) { $shift = $true; $s = $s.Substring(6) }
                        elseif ($s.StartsWith('Alt+', [StringComparison]::Ordinal)) { $alt = $true; $s = $s.Substring(4) }
                        else { break }
                    }
                    $k = [ConsoleKey]$s
                    $c0 = switch ($k) { 'Enter' { [char]13 } 'Spacebar' { [char]32 } 'Tab' { [char]9 } 'Escape' { [char]27 } 'Backspace' { [char]8 } default { [char]0 } }
                    $ki = [int]$k
                    if ($ctrl -and $ki -ge 65 -and $ki -le 90) { $c0 = [char]($ki - 64) }
                    elseif ($ki -ge 65 -and $ki -le 90) { $c0 = if ($shift) { [char]$ki } else { [char]($ki + 32) } }
                    New-Object ConsoleKeyInfo $c0, $k, $shift, $alt, $ctrl
                }
                foreach ($TestKs in $TestSt.keys) { Handle-Key (ConvertTo-TestKey ([string]$TestKs)) }
            }
        }

        # Kareyi çiz ve yaz: her satır "\n" ile biter, en sonda imleç satırı; UTF-8 (BOM'suz)
        $TestFr = Build-Frame $TestW $TestH
        $TestSb = New-Object Text.StringBuilder
        foreach ($TestLine in $TestFr.Frame) { [void]$TestSb.Append($TestLine).Append("`n") }
        [void]$TestSb.Append('#cursor ').Append($(if ($TestFr.ShowCursor) { 'on ' } else { 'off ' })).Append([string]$TestFr.CursorCol).Append("`n")
        [IO.File]::WriteAllText($TestOutPath, $TestSb.ToString(), (New-Object Text.UTF8Encoding $false))
    } catch {
        # Gizli pencerede hata görünmez: yanına yaz
        try { [IO.File]::WriteAllText($TestOutPath + '.error.txt', ($_ | Out-String) + $_.ScriptStackTrace, (New-Object Text.UTF8Encoding $false)) } catch {}
        exit 1
    }
    exit 0
}

# ---------- Başlangıç ----------
[SyHost.Native]::PrepareConsole()
[SyHost.Native]::DisableCloseButton()
Set-WindowIcon
[SyHost.CloseGuard]::Install()
# Tepsi simgesi SyHost.exe'nin kendi simgesi (yoksa kırmızı "S"); menü yazıları Init-Tables'ta seçili dilden verilir
[SyHost.Tray]::Start($Title, $ExePath)
[SyHost.Native]::MakeOpaque()
# Eski verileri taşı, taşınmış klasörün kısayollarını düzelt, klasör görünümünü uygula (Portable.ps1)
Invoke-PortableStartup
Init-Tables
# Pencere, taşınan pencere.json'daki konuma da yerleşebilsin (C#: SetUiMode, PortableStartup'tan sonra)
# Gizli yazı tipi seçiliyse (Portable.ps1 yüklendikten sonra kurulabilir)
if ($Cfg.yaziTipi -eq 'craft') { Apply-Font }
# Her açılışta ekranın tam ortasında (sonra istediğin yere taşıyabilirsin)
$Win.buyukX = $null; $Win.buyukY = $null
Set-UiMode 'buyuk' -NoSave
$SplashStart = if ($NoSplash) { (T) - $SplashLen - 1 } else { T }
Start-Playit
$SysFree = (New-Object Microsoft.VisualBasic.Devices.ComputerInfo).AvailablePhysicalMemory

try {
    while (-not $Quit) {
        $now = Get-Date

        if ($Screen -eq 'splash' -and ((T) - $SplashStart) -gt $SplashLen) { After-Splash }
        Fr-Poll
        if ($Screen -eq 'outro' -and ((T) - $OutroStart) -gt $OutroLen) { $script:Quit = $true; break }

        # Tepsi menüsü ve kısayollar
        $a = $null
        while ([SyHost.Tray]::Actions.TryDequeue([ref]$a)) {
            switch ($a) {
                'mini' { Toggle-UiMode }
                'quit' {
                    if ($Screen -eq 'profile' -and $Prof -and $Prof.Return -eq 'server') { $script:Prof = $null; $script:Screen = 'server'; Reset-Frame }
                    if ($Screen -eq 'server') { Begin-Shutdown 'quit' }
                    elseif ($Screen -eq 'wizard' -and $Wiz -and $Wiz.Step -eq 'kurulum') { [SyHost.Tray]::Balloon((L 'Kurulum sürüyor'), (L 'Kurulum bitince kapatabilirsin.')) }
                    elseif ($Screen -ne 'outro') { Start-Outro }
                }
                # Kapatılırken (F10) yeniden başlatma yok: kapanış yarıda kalır, ekran takılırdı
                'restart' { if ($Screen -eq 'server' -and $Mode -ne 'closing') { Add-Log panel (L 'Yeniden başlatılıyor...'); Stop-Server 'restart' } }
            }
        }

        # Sunucu çıktısı
        if ($S) { $line = $null; $n = 0; while ($n -lt 400 -and $S.Out.TryDequeue([ref]$line)) { Add-ServerLine $line; $n++ } }

        # Sunucu kapandı mı?
        if ($WasRunning -and -not ($S -and $S.Running)) {
            $line = $null; while ($S.Out.TryDequeue([ref]$line)) { Add-ServerLine $line }
            $code = '?'; try { $code = $S.P.ExitCode } catch {}
            $script:Status = 'KAPALI'; $Players.Clear(); $script:WasRunning = $false; $script:RamNow = 0; $script:CpuNow = 0
            if ($StopRequested) { Add-Log ok (L 'Sunucu durdu, dünya kaydedildi.') }
            else {
                Add-Log error (L 'Sunucu beklenmedik şekilde kapandı (kod {0}).' $code)
                [SyHost.Tray]::Balloon((L '{0} kapandı' $Cur.ad), (L 'Beklenmedik bir kapanma oldu.'))
                $CrashTimes.Add($now)
                while ($CrashTimes.Count -and ($now - $CrashTimes[0]).TotalMinutes -gt 10) { $CrashTimes.RemoveAt(0) }
                if ($CrashTimes.Count -ge 3) {
                    Add-Log error (L 'Sunucu son 10 dakikada {0} kez çöktü, otomatik yeniden başlatma durduruldu. F5 ile ayrıntılara bakabilirsin.' $CrashTimes.Count)
                } elseif ($Cfg.cokerseYenidenBaslat -and $Mode -ne 'closing' -and $Screen -in 'server', 'profile') { $script:AutoRestartAt = $now.AddSeconds(10); Add-Log panel (L '10 saniye içinde otomatik yeniden başlatılacak... (iptal: durdur)') }
            }
            $then = $AfterStop; $script:AfterStop = $null; $script:StopRequested = $false
            if ($then -eq 'restart') { Start-Server } elseif ($then -eq 'close') { $script:FinishAt = $now.AddMilliseconds(1200) }
        }
        if ($AutoRestartAt -and $now -ge $AutoRestartAt) { $script:AutoRestartAt = $null; if ($Screen -in 'server', 'profile' -and $Mode -ne 'closing') { Start-Server } }

        # Kapatma adımları
        if ($ShutdownStopAt -and $now -ge $ShutdownStopAt) { $script:ShutdownStopAt = $null; Stop-Server 'close' }
        if ($Mode -eq 'closing' -and $StopSentAt -and $S -and $S.Running -and ($now - $StopSentAt).TotalSeconds -gt 60) {
            Add-Log warn (L 'Sunucu 60 sn içinde kapanmadı, zorla kapatılıyor.'); $script:StopRequested = $true; try { $S.P.Kill() } catch {}
        }
        if ($FinishAt -and $now -ge $FinishAt) {
            $script:FinishAt = $null
            if ($AfterClose -eq 'quit') { Start-Outro } else { Go-Home }
        }
        if ($Mode -ne 'closing' -and $Status -eq 'DURUYOR' -and $StopSentAt -and ($now - $StopSentAt).TotalSeconds -gt 120 -and $S -and $S.Running) {
            Add-Log warn (L "Sunucu 2 dakikadır kapanmıyor. Zorla kapatmak için 'zorla' yaz."); $script:StopSentAt = $null
        }

        # Yedek, optimizasyon ve kurulum
        Check-Backup
        Poll-Optimize
        if ($Screen -eq 'server') {
            $autoH = [double]$Cfg.otomatikYedekSaat
            if ($autoH -gt 0 -and $Status -eq 'ACIK' -and -not $BackupStage -and ($now - $LastBackup).TotalHours -ge $autoH) { Add-Log panel (L 'Otomatik yedek zamanı.'); Start-Backup }
            Check-IdleClose $now
        }
        Check-Install

        # Klavye
        if ([SyHost.Native]::Visible) { while ([Console]::KeyAvailable) { Handle-Key ([Console]::ReadKey($true)) } }

        # Pencerenin bulanıklık/cam efektleri başka bir programca (ör. Windhawk) geri verilmiş olabilir: 2 sn'de bir kapat
        if (-not $TestFrame -and [SyHost.Native]::Visible -and ($now - $LastGlass).TotalSeconds -ge 2) { $script:LastGlass = $now; [SyHost.Native]::ClearEffects() }

        # İstatistikler
        if (($now - $LastStat).TotalMilliseconds -ge 1000) {
            if ($S -and $S.Running) {
                try {
                    $S.P.Refresh(); $script:RamNow = $S.P.WorkingSet64
                    $cpuMs = $S.P.TotalProcessorTime.TotalMilliseconds
                    if ($LastCpuMs -gt 0) { $script:CpuNow = [Math]::Min(100, ($cpuMs - $LastCpuMs) / ($now - $LastStat).TotalMilliseconds / $Threads * 100) }
                    $script:LastCpuMs = $cpuMs
                } catch {}
            }
            $script:SysFree = (New-Object Microsoft.VisualBasic.Devices.ComputerInfo).AvailablePhysicalMemory
            if (($now - $LastSlow).TotalSeconds -ge 10) {
                $script:LastSlow = $now
                [SyHost.Native]::MakeOpaque()
                if ($Pl) { $pll = $null; while ($Pl.Out.TryDequeue([ref]$pll)) {} }
                if ($Cfg.playitKullan -and -not (PlayitOn) -and (PlayitMayRestart $now)) { Start-Playit }
                $tip = if ($Screen -eq 'server') { (L 'SyHost · {0} · {1} · {2}/{3}' $Cur.ad $StatusLook[$Status][1] $Players.Count (ShownMax)) } else { (L 'SyHost · ana menü') }
                [SyHost.Tray]::SetText($tip)
            }
            $script:LastStat = $now; $script:Dirty = $true
        }

        # Çiz
        $vis = [SyHost.Native]::Visible
        $size = "$([Console]::WindowWidth)x$([Console]::WindowHeight)"
        if ($size -ne $LastSize) { $script:LastSize = $size; Reset-Frame }
        if ($vis -and -not $WasVisible) { Reset-Frame }
        $script:WasVisible = $vis
        $anim = Animating
        $interval = if ($anim) { 60 } else { 40 }
        if ($vis -and ($Dirty -or $anim) -and ($now - $LastRender).TotalMilliseconds -ge $interval) { Render; $script:Dirty = $false; $script:LastRender = $now }

        Start-Sleep -Milliseconds 20
    }
}
catch {
    $msg = $_ | Out-String
    try { [IO.File]::AppendAllText($ErrorLog, ("[{0}] {1}" -f (Get-Date), $msg) + [Environment]::NewLine, $Utf8NoBom) } catch {}
    [SyHost.Native]::Show()
    [Console]::Write("$E[0m$E[2J$E[H$E[?25h")
    Write-Host (L 'SyHost bir hatayla karşılaştı:') -ForegroundColor Red
    Write-Host $msg
    if ($S -and $S.Running) { Write-Host (L 'Sunucu güvenle durduruluyor...') -ForegroundColor Yellow; $S.Send('stop'); [void]$S.P.WaitForExit(60000) }
    Write-Host (L 'Ayrıntı: {0}' $ErrorLog)
    Read-Host (L 'Kapatmak için Enter')
}
finally {
    Save-WinState
    if ($S -and $S.Running) { $S.Send('stop'); [void]$S.P.WaitForExit(60000) }
    if ($S -and $S.Running) { try { $S.P.Kill() } catch {} }
    Stop-Playit
    [SyHost.Tray]::Close()
    # Kaldır: klasörün içi, kilit hâlâ bizdeyken silinir (bu sırada ikinci bir SyHost açılıp yazmasın). Başlatıcı exe
    # ve SyHost.Core.dll'i bu süreçte yüklü App klasörü kalır. (C#: Program.cs)
    if ($DeleteRootAfterExit) {
        # Büyük bir klasörde boşaltmak uzun sürebilir: pencere boş kalmasın (C#: Program.cs)
        try { [Console]::Write("$E[0m$E[2J$E[H  " + (L 'SyHost klasörünün içi boşaltılıyor...')) } catch {}
        Remove-RootAfterExit $AppRoot @($ExePath, $AppDir)
    }
    try { $mutex.ReleaseMutex(); $mutex.Dispose() } catch {}
    # Kurulumdan/güncellemeden sonra yeni yerden aç; dil değişince yeniden aç
    if ($LaunchAfterExit) { Start-SyHost $LaunchAfterExit -NoSplash } elseif ($RestartApp) { Start-SyHost $ExePath -NoSplash }
    # Kaldır: boş kalan klasörü Explorer'da göster, kullanıcı oradan siler
    if ($DeleteRootAfterExit -and -not (Test-DryRun)) { Show-UninstallFolder $AppRoot }
}
[Environment]::Exit(0)
