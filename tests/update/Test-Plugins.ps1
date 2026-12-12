# =====================================================================
#  SyHost - eklenti çekirdeği testi (gerçek GitHub'a hiç bağlanmaz; sahte GitHub 127.0.0.1'de)
#    tests\update\Test-Plugins.ps1 [-Exe <SyHost.exe>]
#  Kapsam: resmî katalog (adres/karma biçimi), topluluk eklentisi kurma, yanlış karma, karmasız sürüm,
#  "MZ" olmayan dosya, kötü depo adı, klasör dışına çıkan dosya adı, kaldırma.
# =====================================================================
[CmdletBinding()] param([string]$Exe)
$ErrorActionPreference = 'Stop'
$Repo = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
if (-not $Exe) { $Exe = Join-Path $Repo 'dist\SyHost.exe' }
$env:DOTNET_ROOT = $(if ($env:DOTNET_ROOT) { $env:DOTNET_ROOT } else { Join-Path $env:LOCALAPPDATA 'Microsoft\dotnet' })
$Work = Join-Path ([IO.Path]::GetTempPath()) ('syhost-plug-' + [guid]::NewGuid().ToString('N')); New-Item -ItemType Directory $Work | Out-Null
$Web = Join-Path $Work 'web'; New-Item -ItemType Directory "$Web\repos\acme\tool\releases", "$Web\dl" | Out-Null
$Data = Join-Path $Work 'Data'; New-Item -ItemType Directory $Data | Out-Null
$fails = 0
function Check([bool]$ok, [string]$name, [string]$extra = '') { if ($ok) { Write-Host "  ok    $name" -ForegroundColor Green } else { Write-Host "  HATA  $name  $extra" -ForegroundColor Red; $script:fails++ } }
$port = Get-Random -Minimum 20000 -Maximum 40000
$listener = New-Object Net.HttpListener; $listener.Prefixes.Add("http://127.0.0.1:$port/"); $listener.Start()
$ps = [powershell]::Create(); [void]$ps.AddCommand((Join-Path $PSScriptRoot 'FakeGitHub.ps1')).AddArgument($listener).AddArgument($Web); $null = $ps.BeginInvoke()
$env:SYHOST_GITHUB_API = "http://127.0.0.1:$port"
function Rel([string]$name, [string]$sha, [long]$size, [hashtable]$flags = @{}, [string]$url = '') {
    $a = [ordered]@{ name = $name; size = $size; browser_download_url = $(if ($url) { $url } else { "http://127.0.0.1:$port/dl/$name" }) }
    if ($sha) { $a.digest = "sha256:$sha" }
    $o = [ordered]@{ tag_name = 'v1.4'; draft = [bool]$flags.draft; prerelease = [bool]$flags.prerelease; body = "Küçük bir araç`nikinci satır"; assets = @($a) }
    [IO.File]::WriteAllText("$Web\repos\acme\tool\releases\latest", ($o | ConvertTo-Json -Depth 6), (New-Object Text.UTF8Encoding $false))
}
function Sx([string[]]$a) { @(& $Exe --selftest plugin @a) }
try {
    Write-Host "`n--- resmî katalog" -ForegroundColor Cyan
    $o = Sx @('official', $Data)
    Check ($o -contains 'sonuc|resmi|frs|True|True|True') 'FRS: https GitHub sürüm adresi, 64 haneli karma, resmî'

    # içinde MZ başlığı olan sahte exe
    $good = New-Object byte[] 4096; $good[0] = 77; $good[1] = 90; [IO.File]::WriteAllBytes("$Web\dl\tool.exe", $good)
    $sha = (Get-FileHash "$Web\dl\tool.exe" -Algorithm SHA256).Hash.ToLower()

    Write-Host "`n--- topluluk eklentisi: kurma" -ForegroundColor Cyan
    Rel 'tool.exe' $sha 4096
    $o = Sx @('repo', $Data, 'acme/tool')
    Check ($o -contains "sonuc|depo|c-acme-tool|tool.exe|1.4|$($sha.Substring(0,8))") 'depo okundu (kimlik, dosya, sürüm, karma)' ($o -join ' / ')
    $o = Sx @('install', $Data, 'acme/tool')
    Check ($o -contains 'sonuc|kuruldu|c-acme-tool') 'kuruldu' ($o -join ' / ')
    Check (Test-Path "$Data\plugins\c-acme-tool\tool.exe") 'dosya Data\plugins\c-acme-tool altında'
    Check ((Get-Content "$Data\plugins.json" -Raw) -match '"official": false') 'kayıt topluluk (official=false) olarak yazıldı'
    $o = Sx @('list', $Data)
    Check ($o -contains 'sonuc|liste|frs|True|False') 'liste: FRS kurulu değil'
    Check ($o -contains 'sonuc|liste|c-acme-tool|False|True') 'liste: topluluk eklentisi kurulu'

    Write-Host "`n--- reddedilmesi gerekenler (hiçbir şey kalmamalı)" -ForegroundColor Cyan
    Remove-Item "$Data\plugins" -Recurse -Force; Remove-Item "$Data\plugins.json"
    Rel 'tool.exe' ('0' * 64) 4096
    $o = Sx @('install', $Data, 'acme/tool')
    Check (($o -join ' ') -match 'SHA-256 tutmuyor') 'yanlış karma reddedildi' ($o -join ' / ')
    Check (-not (Test-Path "$Data\plugins\c-acme-tool") -and -not (Test-Path "$Data\plugins.json")) 'yanlış karma: klasör ve kayıt yok'
    Check (@(Get-ChildItem "$Data\plugins" -ErrorAction SilentlyContinue).Count -eq 0) 'yanlış karma: .indiriliyor artığı yok'
    Rel 'tool.exe' '' 4096
    Check ((Sx @('repo', $Data, 'acme/tool')) -join ' ' -match 'SHA-256 yok') 'karmasız sürüm reddedildi'
    $txt = [Text.Encoding]::ASCII.GetBytes('bu bir exe degil'); [IO.File]::WriteAllBytes("$Web\dl\tool.exe", $txt)
    Rel 'tool.exe' (Get-FileHash "$Web\dl\tool.exe" -Algorithm SHA256).Hash.ToLower() $txt.Length
    Check ((Sx @('install', $Data, 'acme/tool')) -join ' ' -match 'Windows programı değil') 'karması doğru ama exe olmayan dosya reddedildi'
    [IO.File]::WriteAllBytes("$Web\dl\tool.exe", $good)
    Rel '..\evil.exe' $sha 4096
    Check ((Sx @('repo', $Data, 'acme/tool')) -join ' ' -match '\.exe dosyası yok') 'klasör dışına çıkan dosya adı atlandı'
    Rel 'tool.exe' $sha 4096 @{} 'http://evil.example/tool.exe'
    Check ((Sx @('repo', $Data, 'acme/tool')) -join ' ' -match 'indirme adresi') 'başka sunucudan indirme reddedildi'
    Rel 'tool.exe' $sha 4096 @{ prerelease = $true }
    Check ((Sx @('repo', $Data, 'acme/tool')) -join ' ' -match 'kararlı bir sürüm yok') 'ön sürüm reddedildi'
    foreach ($bad in '..\..\x', 'acme', 'acme/tool/extra', 'ac me/tool', '/tool') {
        Check ((Sx @('repo', $Data, $bad)) -join ' ' -match 'biçiminde olmalı') "kötü depo adı reddedildi: $bad"
    }

    Write-Host "`n--- kaldırma" -ForegroundColor Cyan
    Rel 'tool.exe' $sha 4096
    $null = Sx @('install', $Data, 'acme/tool')
    Check (Test-Path "$Data\plugins\c-acme-tool") 'kuruldu (önkoşul)'
    New-Item -ItemType Directory "$Data\plugins\baska" -Force | Out-Null; 'x' | Set-Content "$Data\plugins\baska\dosya.txt"
    $o = Sx @('remove', $Data, 'c-acme-tool')
    Check (-not (Test-Path "$Data\plugins\c-acme-tool")) 'klasör silindi'
    Check (Test-Path "$Data\plugins\baska\dosya.txt") 'başka klasöre dokunulmadı'
    Check ((Get-Content "$Data\plugins.json" -Raw) -notmatch 'c-acme-tool') 'kayıttan çıktı'
    $o = Sx @('remove', $Data, '..\..\Data')
    Check (($o -join ' ') -match 'geçersiz') 'kimlikte yol dolaşma reddedildi'
}
finally {
    Remove-Item Env:\SYHOST_GITHUB_API -ErrorAction SilentlyContinue
    try { $listener.Stop(); $listener.Close() } catch { }; try { $ps.Dispose() } catch { }
    Remove-Item $Work -Recurse -Force -ErrorAction SilentlyContinue
}
if ($fails) { Write-Host "`nSONUÇ: $fails hata" -ForegroundColor Red; exit 1 } else { Write-Host "`nSonuç: hepsi geçti" -ForegroundColor Green }
