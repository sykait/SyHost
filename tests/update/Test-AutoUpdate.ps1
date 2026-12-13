# =====================================================================
#  SyHost - otomatik güncelleme, uçtan uca: GERÇEK uygulama, sahte GitHub (127.0.0.1)
#  Eski sürüm gibi davranan bir SyHost açılır (SYHOST_UPDATE_AS), yeni sürümü bulur, indirir, doğrular, kendini kapatıp yeni exe ile açar.
#    tests\update\Test-AutoUpdate.ps1 [-Exe <SyHost.exe>]
#  Denetler: bulma + indirme + kurma + yeniden açılma, kayıt dosyası (Data\guncelleme.log), "güncellendi" izi,
#  kip "kapalı" iken hiçbir şey indirmediği, sunucu açıkken kurmadığı (kare testi Test-Custom'da).
# =====================================================================
[CmdletBinding()] param([string]$Exe)
$ErrorActionPreference = 'Stop'
$Repo = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
if (-not $Exe) { $Exe = Join-Path $Repo 'dist\SyHost.exe' }
$V = [version](Get-Item $Exe).VersionInfo.FileVersion; $Ver = "{0}.{1}.{2}" -f $V.Major, $V.Minor, $V.Build
$Work = Join-Path ([IO.Path]::GetTempPath()) ('syhost-auto-' + [guid]::NewGuid().ToString('N')); New-Item -ItemType Directory $Work | Out-Null
$Web = Join-Path $Work 'web'; New-Item -ItemType Directory "$Web\releases", "$Web\dl" | Out-Null
$payload = [IO.File]::ReadAllBytes($Exe); $sha = (Get-FileHash $Exe -Algorithm SHA256).Hash.ToLower()
$fails = 0
function Check([bool]$ok, [string]$name, [string]$extra = '') { if ($ok) { Write-Host "  ok    $name" -ForegroundColor Green } else { Write-Host "  HATA  $name  $extra" -ForegroundColor Red; $script:fails++ } }
if (Get-Process SyHost -ErrorAction SilentlyContinue) { Write-Host '  atlandı: başka bir SyHost açık (tek kopya kilidi)'; exit 0 }
$port = Get-Random -Minimum 20000 -Maximum 40000
$listener = New-Object Net.HttpListener; $listener.Prefixes.Add("http://127.0.0.1:$port/"); $listener.Start()
$ps = [powershell]::Create(); [void]$ps.AddCommand((Join-Path $PSScriptRoot 'FakeGitHub.ps1')).AddArgument($listener).AddArgument($Web)
$null = $ps.BeginInvoke()
$env:SYHOST_UPDATE_API = "http://127.0.0.1:$port"; $env:SYHOST_UPDATE_AS = '1.0.0'
[IO.File]::WriteAllBytes("$Web\dl\SyHost-$Ver.exe", $payload)
$body = "## What's new in $Ver`n- Test notu`n`n### SHA-256`n`n$sha  SyHost-$Ver.exe"
$rel = [ordered]@{ tag_name = "v$Ver"; draft = $false; prerelease = $false; body = $body; assets = @([ordered]@{ name = "SyHost-$Ver.exe"; size = $payload.Length; browser_download_url = "http://127.0.0.1:$port/dl/SyHost-$Ver.exe" }) }
[IO.File]::WriteAllText("$Web\releases\latest", ($rel | ConvertTo-Json -Depth 6), (New-Object Text.UTF8Encoding $false))
function NewRoot([string]$mode) {
    $d = Join-Path $Work ('root-' + [guid]::NewGuid().ToString('N').Substring(0, 6)); New-Item -ItemType Directory "$d\Data" | Out-Null
    # "kurulu" exe: aynı program + sonuna birkaç bayt (karması farklı olsun; MZ başlığı ve sürüm bilgisi aynı kalır)
    [IO.File]::WriteAllBytes("$d\SyHost.exe", [byte[]]($payload + [byte[]](1..16)))
    [IO.File]::WriteAllText("$d\Data\ayarlar.json", ('{"dil":"en","kurulumTamam":true,"guncelleme":"' + $mode + '"}'), (New-Object Text.UTF8Encoding $false))
    [IO.File]::WriteAllText("$d\Data\sunucular.json", '[]', (New-Object Text.UTF8Encoding $false))
    $d
}
function StopAll { Get-Process SyHost -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue; Start-Sleep 1 }
try {
    Write-Host "`n--- Otomatik kip: bul, indir, doğrula, kur, yeniden aç (uçtan uca)" -ForegroundColor Cyan
    $d = NewRoot 'otomatik'
    $installedSha = (Get-FileHash "$d\SyHost.exe" -Algorithm SHA256).Hash.ToLower()
    $p = Start-Process "$d\SyHost.exe" -ArgumentList '--no-splash' -WorkingDirectory $d -WindowStyle Hidden -PassThru
    $swapped = $false; $t0 = Get-Date
    while (((Get-Date) - $t0).TotalSeconds -lt 90) {
        Start-Sleep 2
        if ((Test-Path "$d\Data\guncelleme.log") -and ((Get-Content "$d\Data\guncelleme.log" -Raw -Encoding UTF8) -match 'güncellendi:')) { $swapped = $true; break }
    }
    Check $swapped ("güncelleme kendiliğinden kuruldu ({0:n0} sn)" -f ((Get-Date) - $t0).TotalSeconds)
    Start-Sleep 6
    $running = @(Get-Process SyHost -ErrorAction SilentlyContinue)
    Check ($running.Count -ge 1) 'SyHost yeni exe ile yeniden açıldı (çalışıyor)' ("{0}" -f $running.Count)
    $log = if (Test-Path "$d\Data\guncelleme.log") { Get-Content "$d\Data\guncelleme.log" -Raw -Encoding UTF8 } else { '' }
    Check ($log -match "yeni sürüm bulundu: $Ver") 'günlük: yeni sürüm bulundu'
    Check ($log -match "indirildi ve doğrulandı: $Ver") 'günlük: indirildi ve doğrulandı'
    Check ($log -match "kuruluyor: $Ver") 'günlük: kuruluyor'
    Check ($log -match "güncellendi: $Ver") 'günlük: yeni sürüm açıldı ("güncellendi")'
    Check (-not (Test-Path "$d\SyHost.exe.applied.json")) '"güncellendi" izi okunup silindi'
    StopAll
    Check ((Get-FileHash "$d\SyHost.exe" -Algorithm SHA256).Hash.ToLower() -eq $sha) 'kurulu exe artık yeni sürümün aynısı (SHA-256)'
    Check ($installedSha -ne $sha) 'başlangıçtaki exe farklıydı (test geçerli)'
    StopAll

    Write-Host "`n--- Kip kapalı: hiçbir şey indirilmez" -ForegroundColor Cyan
    $d = NewRoot 'kapali'
    $p = Start-Process "$d\SyHost.exe" -ArgumentList '--no-splash' -WorkingDirectory $d -WindowStyle Hidden -PassThru
    Start-Sleep 25
    Check (-not (Test-Path "$d\SyHost.exe.new") -and -not (Test-Path "$d\SyHost.exe.old")) 'kapalıyken indirme/kurma yok'
    StopAll

    Write-Host "`n--- Sor kipi: indirir ama kurmaz" -ForegroundColor Cyan
    $d = NewRoot 'sor'
    $p = Start-Process "$d\SyHost.exe" -ArgumentList '--no-splash' -WorkingDirectory $d -WindowStyle Hidden -PassThru
    Start-Sleep 25
    Check (-not (Test-Path "$d\SyHost.exe.old")) 'sor kipinde kendiliğinden kurulmaz'
    StopAll

    Write-Host "`n--- Yeni sürüm yokken (aynı sürüm) hiçbir şey olmaz" -ForegroundColor Cyan
    $env:SYHOST_UPDATE_AS = $Ver
    $d = NewRoot 'otomatik'
    $p = Start-Process "$d\SyHost.exe" -ArgumentList '--no-splash' -WorkingDirectory $d -WindowStyle Hidden -PassThru
    Start-Sleep 20
    Check (-not (Test-Path "$d\SyHost.exe.new") -and -not (Test-Path "$d\SyHost.exe.old")) 'güncel sürümde indirme/kurma yok'
    StopAll
} finally {
    StopAll
    $listener.Stop(); $ps.Dispose()
    Remove-Item Env:\SYHOST_UPDATE_API, Env:\SYHOST_UPDATE_AS -ErrorAction SilentlyContinue
    Remove-Item $Work -Recurse -Force -ErrorAction SilentlyContinue
}
if ($fails) { Write-Host "`nSONUÇ: $fails hata" -ForegroundColor Red; exit 1 } else { Write-Host "`nSonuç: hepsi geçti" -ForegroundColor Green }
