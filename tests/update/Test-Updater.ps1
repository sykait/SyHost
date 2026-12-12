# =====================================================================
#  SyHost - kendi kendini güncelleme testi (gerçek GitHub'a hiç bağlanmaz)
#  Yerel bir sahte GitHub (127.0.0.1) release bilgisi ve exe sunar; dist\SyHost.exe
#  SYHOST_UPDATE_API ile ona yönlendirilir (yalnızca loopback kabul edilir).
#    tests\update\Test-Updater.ps1            dist\SyHost.exe'yi dener
#  Kapsam: yeni sürüm, aynı/eski sürüm, yanlış karma, karmasız sürüm, yanlış sürüm bilgisi, yanlış boyut,
#  taslak/ön sürüm, yalnızca Legacy exe'si, başka adresten indirme, indirilen dosyanın sonradan bozulması.
# =====================================================================
[CmdletBinding()] param([string]$Exe)
$ErrorActionPreference = 'Stop'
$Repo = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
if (-not $Exe) { $Exe = Join-Path $Repo 'dist\SyHost.exe' }
if (-not (Test-Path $Exe)) { throw "exe yok: $Exe (önce build\Build.ps1 -Publish)" }
$V = [version](Get-Item $Exe).VersionInfo.FileVersion; $Ver = "{0}.{1}.{2}" -f $V.Major, $V.Minor, $V.Build
$Work = Join-Path ([IO.Path]::GetTempPath()) ('syhost-upd-' + [guid]::NewGuid().ToString('N')); New-Item -ItemType Directory $Work | Out-Null
$Web = Join-Path $Work 'web'; New-Item -ItemType Directory "$Web\releases", "$Web\dl" | Out-Null
$payload = [IO.File]::ReadAllBytes($Exe); $sha = (Get-FileHash $Exe -Algorithm SHA256).Hash.ToLower()
$fails = 0
function Check([bool]$ok, [string]$name, [string]$extra = '') { if ($ok) { Write-Host "  ok    $name" -ForegroundColor Green } else { Write-Host "  HATA  $name  $extra" -ForegroundColor Red; $script:fails++ } }

# --- sahte GitHub: dosya sunan küçük HttpListener (arka plan iş parçacığı) ---
$port = Get-Random -Minimum 20000 -Maximum 40000
$listener = New-Object Net.HttpListener; $listener.Prefixes.Add("http://127.0.0.1:$port/"); $listener.Start()
$ps = [powershell]::Create(); [void]$ps.AddCommand((Join-Path $PSScriptRoot 'FakeGitHub.ps1')).AddArgument($listener).AddArgument($Web)
$null = $ps.BeginInvoke()
$env:SYHOST_UPDATE_API = "http://127.0.0.1:$port"

function Set-Release([string]$tag, [string]$body, [object[]]$assets, [hashtable]$flags = @{}) {
    $o = [ordered]@{ tag_name = $tag; draft = [bool]$flags.draft; prerelease = [bool]$flags.prerelease; body = $body; assets = $assets }
    [IO.File]::WriteAllText("$Web\releases\latest", ($o | ConvertTo-Json -Depth 6), (New-Object Text.UTF8Encoding $false))
}
function Asset([string]$name, [long]$size = $payload.Length, [string]$digest = '', [string]$url = '') {
    $a = [ordered]@{ name = $name; size = $size; browser_download_url = $(if ($url) { $url } else { "http://127.0.0.1:$port/dl/$name" }) }
    if ($digest) { $a.digest = $digest }; $a
}
function Run([string]$current, [string]$mode = '0') {
    $d = Join-Path $Work ('run-' + [guid]::NewGuid().ToString('N').Substring(0, 6)); New-Item -ItemType Directory $d | Out-Null
    [IO.File]::WriteAllText("$d\SyHost.exe", 'ESKI-EXE')   # yerine konacak "kurulu" dosya
    $lines = & $Exe --selftest update "$d\SyHost.exe" $current $mode
    [pscustomobject]@{ Dir = $d; Out = @($lines); Map = @($lines | ForEach-Object { $_ }) }
}
function Has($r, [string]$line) { $r.Out -contains $line }
try {
    [IO.File]::WriteAllBytes("$Web\dl\SyHost-$Ver.exe", $payload)
    $good = "### SHA-256`n`n$sha  SyHost-$Ver.exe"

    Write-Host "`n--- yeni sürüm (v$Ver, şimdiki 0.0.1)" -ForegroundColor Cyan
    Set-Release "v$Ver" $good @((Asset "SyHost-$Ver.exe"))
    $r = Run '0.0.1' '1'
    Check (Has $r "sonuc|kontrol|$Ver") 'yeni sürüm bulundu'
    Check (Has $r 'sonuc|indirme|tamam') 'indirildi ve doğrulandı'
    Check (Has $r "sonuc|bekleyen|$Ver") 'bekleyen güncelleme tanındı'
    Check (Has $r 'sonuc|degistir|tamam') 'yer değiştirildi'
    Check (((Get-FileHash "$($r.Dir)\SyHost.exe" -Algorithm SHA256).Hash.ToLower()) -eq $sha) 'SyHost.exe artık yeni dosya'
    Check ((Get-Content "$($r.Dir)\SyHost.exe.old" -Raw) -eq 'ESKI-EXE') 'eski exe .old olarak duruyor'
    Check (-not (Test-Path "$($r.Dir)\SyHost.exe.new") -and -not (Test-Path "$($r.Dir)\SyHost.exe.new.json")) '.new ve yan dosyası kalmadı'

    Write-Host "`n--- karma sürüm notunun yerine dosyanın digest alanından" -ForegroundColor Cyan
    Set-Release "v$Ver" 'notta karma yok' @((Asset "SyHost-$Ver.exe" $payload.Length "sha256:$sha"))
    Check (Has (Run '0.0.1') "sonuc|bekleyen|$Ver") 'digest ile kabul edildi'

    Write-Host "`n--- güncelleme gerekmeyen durumlar" -ForegroundColor Cyan
    Set-Release "v$Ver" $good @((Asset "SyHost-$Ver.exe"))
    Check (Has (Run $Ver) 'sonuc|kontrol|yok') 'aynı sürüm: güncelleme yok'
    Check (Has (Run '99.0.0') 'sonuc|kontrol|yok') 'şimdiki sürüm daha yeni: eski sürüme dönmez'
    Set-Release "v$Ver" $good @((Asset "SyHost-$Ver.exe")) @{ draft = $true }
    Check (Has (Run '0.0.1') 'sonuc|kontrol|yok') 'taslak sürüm atlanır'
    Set-Release "v$Ver" $good @((Asset "SyHost-$Ver.exe")) @{ prerelease = $true }
    Check (Has (Run '0.0.1') 'sonuc|kontrol|yok') 'ön sürüm atlanır'
    Set-Release "v$Ver" $good @((Asset "SyHost-Legacy-$Ver.exe"))
    Check (Has (Run '0.0.1') 'sonuc|kontrol|yok') 'yalnızca Legacy exe''si varsa Modern güncellenmez'

    Write-Host "`n--- reddedilmesi gerekenler (hiçbir şey değişmemeli)" -ForegroundColor Cyan
    $bad = '0' * 64
    Set-Release "v$Ver" "$bad  SyHost-$Ver.exe" @((Asset "SyHost-$Ver.exe"))
    $r = Run '0.0.1' '1'
    Check ($r.Out -contains 'sonuc|hata|SHA-256 tutmuyor') 'yanlış karma reddedildi' ($r.Out -join ' / ')
    Check ((Get-Content "$($r.Dir)\SyHost.exe" -Raw) -eq 'ESKI-EXE' -and -not (Test-Path "$($r.Dir)\SyHost.exe.new")) 'yanlış karma: exe değişmedi, .new silindi'
    Set-Release "v$Ver" 'karma yok' @((Asset "SyHost-$Ver.exe"))
    $r = Run '0.0.1'
    Check (@($r.Out -match 'SHA-256 yok').Count -gt 0) 'karmasız sürüm reddedildi' ($r.Out -join ' / ')
    $nv = "{0}.{1}.{2}" -f $V.Major, $V.Minor, ($V.Build + 5)
    [IO.File]::WriteAllBytes("$Web\dl\SyHost-$nv.exe", $payload)
    Set-Release "v$nv" "$sha  SyHost-$nv.exe" @((Asset "SyHost-$nv.exe"))
    $r = Run '0.0.1'
    Check (@($r.Out -match 'sürümü .* uyuşmuyor').Count -gt 0) 'etikete uymayan exe sürümü reddedildi' ($r.Out -join ' / ')
    Set-Release "v$Ver" $good @((Asset "SyHost-$Ver.exe" ($payload.Length - 10)))
    $r = Run '0.0.1'
    Check (@($r.Out -match '^sonuc\|hata\|').Count -gt 0) 'yanlış boyut reddedildi' ($r.Out -join ' / ')
    Set-Release "v$Ver" $good @((Asset "SyHost-$Ver.exe" $payload.Length '' 'http://evil.example/SyHost.exe'))
    $r = Run '0.0.1'
    Check (@($r.Out -match 'indirme adresi').Count -gt 0) 'başka sunucudan indirme reddedildi' ($r.Out -join ' / ')

    Write-Host "`n--- indirildikten sonra dosya bozulursa" -ForegroundColor Cyan
    Set-Release "v$Ver" $good @((Asset "SyHost-$Ver.exe"))
    $r = Run '0.0.1' '0'
    Check (Has $r "sonuc|bekleyen|$Ver") 'indirildi, bekliyor'
    $fs = [IO.File]::Open("$($r.Dir)\SyHost.exe.new", 'Append'); $fs.WriteByte(0); $fs.Close()
    $p = & $Exe --selftest update "$($r.Dir)\SyHost.exe" '0.0.1' 'p'
    Check ($p -contains 'sonuc|bekleyen|yok') 'bozulan .new artık bekleyen sayılmaz'
    Check (-not (Test-Path "$($r.Dir)\SyHost.exe.new")) 'bozulan .new silindi'
}
finally {
    Remove-Item Env:\SYHOST_UPDATE_API -ErrorAction SilentlyContinue
    try { $listener.Stop(); $listener.Close() } catch { }; try { $ps.Dispose() } catch { }
    Remove-Item $Work -Recurse -Force -ErrorAction SilentlyContinue
}
if ($fails) { Write-Host "`nSONUÇ: $fails hata" -ForegroundColor Red; exit 1 } else { Write-Host "`nSonuç: hepsi geçti" -ForegroundColor Green }
