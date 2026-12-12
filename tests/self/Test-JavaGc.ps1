# =====================================================================
#  SyHost - Java belleği temizliği (JavaGc) gerçek bir JVM'e karşı
#  Bilgisayardaki ilk JDK'yı (jcmd.exe olan) kullanır; ~200 MB tutan küçük bir Java programı açar, kapatır.
#    tests\self\Test-JavaGc.ps1 [-Exe <SyHost.exe>]
# =====================================================================
[CmdletBinding()] param([string]$Exe)
$ErrorActionPreference = 'Stop'
$Repo = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
if (-not $Exe) { $Exe = Join-Path $Repo 'dist\SyHost.exe' }
$fails = 0
function Check([bool]$ok, [string]$name, [string]$extra = '') { if ($ok) { Write-Host "  ok    $name" -ForegroundColor Green } else { Write-Host "  HATA  $name  $extra" -ForegroundColor Red; $script:fails++ } }
$jdk = Get-ChildItem 'C:\Program Files\Microsoft', 'C:\Program Files\Eclipse Adoptium', 'C:\Program Files\Java' -Directory -Filter 'jdk*' -ErrorAction SilentlyContinue |
    Where-Object { Test-Path (Join-Path $_.FullName 'bin\jcmd.exe') } | Select-Object -First 1
if (-not $jdk) { Write-Host '  atlandı: bu bilgisayarda jcmd olan bir JDK yok'; exit 0 }
$bin = Join-Path $jdk.FullName 'bin'
$w = Join-Path ([IO.Path]::GetTempPath()) ('syhost-gc-' + [guid]::NewGuid().ToString('N')); New-Item -ItemType Directory $w | Out-Null
$p = $null
try {
    $env:DOTNET_ROOT = $(if ($env:DOTNET_ROOT) { $env:DOTNET_ROOT } else { Join-Path $env:LOCALAPPDATA 'Microsoft\dotnet' })
    # 200 MB ayırır, yarısını bırakır (çöp olur), bekler
    [IO.File]::WriteAllText("$w\Idle.java", 'public class Idle { public static void main(String[] a) throws Exception { byte[][] k = new byte[200][]; for (int i = 0; i < 200; i++) k[i] = new byte[1024*1024]; for (int i = 0; i < 150; i++) k[i] = null; Thread.sleep(90000); } }')
    & "$bin\javac.exe" -d $w "$w\Idle.java"
    # SyHost'un gerçek bayrakları (DisableExplicitGC dahil): GC.run bunlarla da çalışmalı
    $flags = '-Xms256M -Xmx1G -XX:+UseG1GC -XX:+UnlockExperimentalVMOptions -XX:+DisableExplicitGC -XX:InitiatingHeapOccupancyPercent=90 -XX:MinHeapFreeRatio=10 -XX:MaxHeapFreeRatio=30'
    $psi = New-Object Diagnostics.ProcessStartInfo "$bin\java.exe", "$flags -cp . Idle"; $psi.WorkingDirectory = $w; $psi.UseShellExecute = $false; $psi.CreateNoWindow = $true
    $p = [Diagnostics.Process]::Start($psi); Start-Sleep 3
    $o = & $Exe --selftest gc "$bin\java.exe" $p.Id 1073741824
    $m = @{}; foreach ($l in $o) { $x = $l -split '\|', 3; if ($x.Count -eq 3) { $m[$x[1]] = $x[2] } }
    Check ($m.jcmd -eq 'var') 'JDK: jcmd bulundu'
    Check ($m.gc -eq 'tamam') 'GC.run çalıştı (DisableExplicitGC açıkken de)'
    Check ([int]$m.sonra -lt [int]$m.once) "kullanılan bellek düştü: %$($m.once) -> %$($m.sonra)" ($o -join ' / ')
    Check ($m.ayristir -eq '205848,99,-1') 'heap_info ayrıştırma (eski ve yeni JDK biçimi, geçersiz girdi)' $m.ayristir
    # JRE gibi: jcmd olmayan klasör
    New-Item -ItemType Directory "$w\jre\bin" -Force | Out-Null; Copy-Item "$bin\java.exe" "$w\jre\bin\java.exe" -ErrorAction SilentlyContinue
    $o2 = & $Exe --selftest gc "$w\jre\bin\java.exe" $p.Id 1073741824
    Check ($o2 -contains 'sonuc|jcmd|yok') 'JRE (jcmd yok): "yok" denir, hata vermez'
}
finally { if ($p -and -not $p.HasExited) { $p.Kill() }; Start-Sleep 1; Remove-Item $w -Recurse -Force -ErrorAction SilentlyContinue }
if ($fails) { Write-Host "`nSONUÇ: $fails hata" -ForegroundColor Red; exit 1 } else { Write-Host "`nSonuç: hepsi geçti" -ForegroundColor Green }
