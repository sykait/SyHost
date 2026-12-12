# =====================================================================
#  SyHost - optimize komutu testi (legacy\src\SyHost.Modrinth.cs ModOptimizer)
#  Geçici sunucu klasöründe: öneri listesi, kurulum (Modrinth'ten gerçek indirme, karma doğrulamalı), geri alma.
#  İnternet gerekir. Gerçek sunuculara dokunmaz.
# =====================================================================
$ErrorActionPreference = 'Stop'
$Repo = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$src = @(Get-ChildItem (Join-Path $Repo 'legacy\src') -Filter 'SyHost.*.cs' | ForEach-Object FullName)
$dll = Join-Path ([IO.Path]::GetTempPath()) ('SyHostOptTest-' + [Guid]::NewGuid().ToString('N') + '.dll')
Add-Type -Path $src -ReferencedAssemblies System.Windows.Forms, System.Drawing, System.IO.Compression, System.IO.Compression.FileSystem -OutputAssembly $dll -OutputType Library
Add-Type -Path $dll
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$work = Join-Path ([IO.Path]::GetTempPath()) ('SyHostOpt-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory "$work\mods" | Out-Null
$fail = 0
function Check([string]$name, [bool]$ok, [string]$detail = '') { if ($ok) { Write-Host "PASS  $name" } else { Write-Host "FAIL  $name  $detail" -ForegroundColor Red; $script:fail++ } }
function Run-Job([string]$mode) {
    $job = [SyHost.ModOptimizer]::Start($mode, $work, 'neoforge', '1.21.1')
    $sw = [Diagnostics.Stopwatch]::StartNew()
    while (-not $job.Done -and $sw.Elapsed.TotalSeconds -lt 120) { Start-Sleep -Milliseconds 200 }
    $out = @(); $m = $null
    while ($job.Q.TryDequeue([ref]$m)) { $out += , @($m) }
    [pscustomobject]@{ Done = $job.Done; Msgs = $out; Text = (($out | ForEach-Object { $_[0] + ':' + $_[1] }) -join ' | ') }
}
try {
    $r = Run-Job 'liste'
    Check 'liste: bitti, FerriteCore ve ModernFix önerildi' ($r.Done -and $r.Text -like '*{0} {1}: {2}*' -and (@($r.Msgs | Where-Object { $_[2] -eq 'FerriteCore' }).Count -eq 1) -and (@($r.Msgs | Where-Object { $_[2] -eq 'ModernFix' }).Count -eq 1)) $r.Text
    Check 'liste: hiçbir dosya inmedi' (@(Get-ChildItem "$work\mods").Count -eq 0)
    $r = Run-Job 'kur'
    $jars = @(Get-ChildItem "$work\mods" -Filter *.jar)
    Check 'kur: öneriler indi (FerriteCore, ModernFix, Lithium)' ($r.Done -and $jars.Count -eq 3) "$($jars.Name -join ',') :: $($r.Text)"
    Check 'kur: kayıt dosyası yazıldı' (Test-Path "$work\.syhost\optimize.txt")
    $r = Run-Job 'liste'
    Check 'tekrar liste: zaten kurulu' ($r.Text -like '*zaten kurulu*') $r.Text
    $r = Run-Job 'geri'
    Check 'geri: jarlar silindi, kayıt silindi' (@(Get-ChildItem "$work\mods" -Filter *.jar).Count -eq 0 -and -not (Test-Path "$work\.syhost\optimize.txt")) $r.Text
    $r = Run-Job 'geri'
    Check 'geri (tekrar): anlaşılır uyarı' ($r.Text -like '*warn:Geri alınacak*') $r.Text
}
finally { Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue; Remove-Item $dll -Force -ErrorAction SilentlyContinue }
if ($fail) { Write-Host "Sonuç: $fail HATA" -ForegroundColor Red; exit 1 } else { Write-Host 'Sonuç: hepsi geçti' }
