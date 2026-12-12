# =====================================================================
#  SyHost - içe aktarma çevirici testi (legacy\src\SyHost.Import.cs)
#  Sahte CurseForge / Prism / klasör paketleri üretir, PackImport.Convert ile .mrpack'e çevirir ve sonucu denetler.
#    tests\import\Test-Import.ps1
#  Gerçek dosyalara dokunmaz: her şey geçici klasörde.
# =====================================================================
[CmdletBinding()]
param([string[]]$ExtraSources = @())
$ErrorActionPreference = 'Stop'
$Repo = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$src = @(Get-ChildItem (Join-Path $Repo 'legacy\src') -Filter 'SyHost.*.cs' | ForEach-Object FullName) + $ExtraSources
$dll = Join-Path ([IO.Path]::GetTempPath()) ('SyHostImportTest-' + [Guid]::NewGuid().ToString('N') + '.dll')
Add-Type -Path $src -ReferencedAssemblies System.Windows.Forms, System.Drawing, System.IO.Compression, System.IO.Compression.FileSystem -OutputAssembly $dll -OutputType Library
Add-Type -Path $dll

$work = Join-Path ([IO.Path]::GetTempPath()) ('SyHostImport-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory $work | Out-Null
$fail = 0
function Check([string]$name, [bool]$ok, [string]$detail = '') {
    if ($ok) { Write-Host "PASS  $name" } else { Write-Host "FAIL  $name  $detail" -ForegroundColor Red; $script:fail++ }
}

# Sahte jar: zip, içinde verilen dosyalar
function New-Jar([string]$path, [hashtable]$entries) {
    $fs = [IO.File]::Open($path, 'Create')
    $z = New-Object IO.Compression.ZipArchive($fs, [IO.Compression.ZipArchiveMode]::Create)
    foreach ($k in $entries.Keys) { $e = $z.CreateEntry($k); $w = New-Object IO.StreamWriter($e.Open()); $w.Write($entries[$k]); $w.Dispose() }
    $z.Dispose(); $fs.Dispose()
}
function New-Zip([string]$zipPath, [string]$dir) {
    if (Test-Path $zipPath) { Remove-Item $zipPath }
    [IO.Compression.ZipFile]::CreateFromDirectory($dir, $zipPath)
}
function Read-Index([string]$mrpack) {
    $z = [IO.Compression.ZipFile]::OpenRead($mrpack)
    try { $e = $z.GetEntry('modrinth.index.json'); $r = New-Object IO.StreamReader($e.Open()); $t = $r.ReadToEnd(); $r.Dispose(); $names = @($z.Entries | ForEach-Object FullName); [pscustomobject]@{ Index = ($t | ConvertFrom-Json); Names = $names } }
    finally { $z.Dispose() }
}

try {
    # ---------- 1) CurseForge paketi (modlarla) ----------
    $cf = Join-Path $work 'cf'; New-Item -ItemType Directory "$cf\overrides\mods", "$cf\overrides\config" -Force | Out-Null
    '{"minecraft":{"version":"1.20.1","modLoaders":[{"id":"forge-47.2.0","primary":true}]},"manifestType":"minecraftModpack","name":"Test CF","version":"2.1","files":[{"projectID":1,"fileID":2}],"overrides":"overrides"}' | Set-Content "$cf\manifest.json" -Encoding UTF8
    New-Jar "$cf\overrides\mods\guzel-mod-1.0.jar" @{ 'META-INF/mods.toml' = 'modLoader="javafml"' }
    New-Jar "$cf\overrides\mods\sadece-oyuncu.jar" @{ 'fabric.mod.json' = '{"id":"x","environment":"client"}' }
    New-Jar "$cf\overrides\mods\sodium-fabric-0.5.jar" @{ 'fabric.mod.json' = '{"id":"sodium"}' }
    New-Jar "$cf\overrides\mods\toml-client.jar" @{ 'META-INF/mods.toml' = '[[dependencies.m]]' + "`n" + 'modId="forge" side="CLIENT"' }
    'a=b' | Set-Content "$cf\overrides\config\x.toml"
    'x' | Set-Content "$cf\overrides\options.txt"
    New-Zip "$work\cf.zip" $cf
    $r = [SyHost.PackImport]::Convert("$work\cf.zip", "$work\cf.mrpack")
    Check 'CF: ad/sürüm' ($r.Name -eq 'Test CF' -and $r.Version -eq '2.1') "$($r.Name) $($r.Version)"
    Check 'CF: mc/yükleyici' ($r.Mc -eq '1.20.1' -and $r.Loader -eq 'forge' -and $r.LoaderVer -eq '47.2.0') "$($r.Mc) $($r.Loader) $($r.LoaderVer)"
    Check 'CF: 1 mod, 3 sadece oyuncu' ($r.Mods -eq 1 -and $r.ClientOnly -eq 3) "mods=$($r.Mods) client=$($r.ClientOnly)"
    $ix = Read-Index "$work\cf.mrpack"
    Check 'CF: index bağımlılıkları' ($ix.Index.dependencies.minecraft -eq '1.20.1' -and $ix.Index.dependencies.forge -eq '47.2.0')
    Check 'CF: jar ve ayar kopyalandı, options.txt atlandı' (($ix.Names -contains 'overrides/mods/guzel-mod-1.0.jar') -and ($ix.Names -contains 'overrides/config/x.toml') -and -not ($ix.Names -contains 'overrides/options.txt') -and -not ($ix.Names -contains 'overrides/mods/sadece-oyuncu.jar'))

    # ---------- 2) Sadece liste olan CurseForge paketi: hata ----------
    $cf2 = Join-Path $work 'cf2'; New-Item -ItemType Directory "$cf2\overrides" -Force | Out-Null
    '{"minecraft":{"version":"1.20.1","modLoaders":[{"id":"forge-47.2.0","primary":true}]},"name":"Bos","version":"1","files":[{"projectID":1,"fileID":2}],"overrides":"overrides"}' | Set-Content "$cf2\manifest.json" -Encoding UTF8
    'x' | Set-Content "$cf2\overrides\a.txt"
    New-Zip "$work\cf2.zip" $cf2
    $msg = $null; try { [void][SyHost.PackImport]::Convert("$work\cf2.zip", "$work\cf2.mrpack") } catch { $msg = $_.Exception.InnerException.Message; if (-not $msg) { $msg = $_.Exception.Message } }
    Check 'CF (jar yok): anlaşılır hata' ($msg -like '*modların kendisi yok*') $msg

    # ---------- 3) Prism / MultiMC örneği ----------
    $pr = Join-Path $work 'prism'; New-Item -ItemType Directory "$pr\Ornek\.minecraft\mods", "$pr\Ornek\.minecraft\saves\Dunyam" -Force | Out-Null
    '{"components":[{"uid":"net.minecraft","version":"1.21.1"},{"uid":"net.neoforged","version":"21.1.233"}],"formatVersion":1}' | Set-Content "$pr\Ornek\mmc-pack.json" -Encoding UTF8
    New-Jar "$pr\Ornek\.minecraft\mods\a.jar" @{ 'META-INF/neoforge.mods.toml' = 'x' }
    'dat' | Set-Content "$pr\Ornek\.minecraft\saves\Dunyam\level.dat"
    'log' | Set-Content "$pr\Ornek\.minecraft\latest.log"
    New-Zip "$work\prism.zip" $pr
    $r = [SyHost.PackImport]::Convert("$work\prism.zip", "$work\prism.mrpack")
    Check 'Prism: mc/yükleyici' ($r.Mc -eq '1.21.1' -and $r.Loader -eq 'neoforge' -and $r.LoaderVer -eq '21.1.233') "$($r.Mc) $($r.Loader) $($r.LoaderVer)"
    $ix = Read-Index "$work\prism.mrpack"
    Check 'Prism: dünya ve mod kopyalandı, log atlandı' (($ix.Names -contains 'overrides/saves/Dunyam/level.dat') -and ($ix.Names -contains 'overrides/mods/a.jar') -and -not ($ix.Names -contains 'overrides/latest.log'))

    # ---------- 4) Hazır sunucu paketi klasörü (libraries'ten sürüm) ----------
    $sv = Join-Path $work 'server'; New-Item -ItemType Directory "$sv\mods", "$sv\libraries\net\neoforged\neoforge\21.1.100" -Force | Out-Null
    New-Jar "$sv\mods\b.jar" @{ 'META-INF/neoforge.mods.toml' = 'x' }
    'x' | Set-Content "$sv\libraries\net\neoforged\neoforge\21.1.100\neoforge-21.1.100.jar"
    New-Item -ItemType Directory "$sv\libraries\net\minecraft\server\1.21.1" -Force | Out-Null
    'x' | Set-Content "$sv\libraries\net\minecraft\server\1.21.1\server-1.21.1.jar"
    $r = [SyHost.PackImport]::Convert($sv, "$work\server.mrpack")
    Check 'Klasör: libraries yolundan sürüm' ($r.Mc -eq '1.21.1' -and $r.Loader -eq 'neoforge' -and $r.LoaderVer -eq '21.1.100' -and $r.Mods -eq 1) "$($r.Mc) $($r.Loader) $($r.LoaderVer) mods=$($r.Mods)"
    Check 'Klasör: adı klasör adı' ($r.Name -eq 'server') $r.Name

    # ---------- 5) Sürümü anlaşılamayan klasör: hata ----------
    $bad = Join-Path $work 'bad'; New-Item -ItemType Directory "$bad\mods" -Force | Out-Null
    New-Jar "$bad\mods\c.jar" @{ 'x.txt' = 'x' }
    $msg = $null; try { [void][SyHost.PackImport]::Convert($bad, "$work\bad.mrpack") } catch { $msg = $_.Exception.InnerException.Message; if (-not $msg) { $msg = $_.Exception.Message } }
    Check 'Sürüm bulunamayan klasör: anlaşılır hata' ($msg -like '*anlaşılamadı*') $msg

    # ---------- 6) mods klasörü olmayan zip ----------
    $none = Join-Path $work 'none'; New-Item -ItemType Directory $none -Force | Out-Null; 'x' | Set-Content "$none\readme.txt"
    New-Zip "$work\none.zip" $none
    $msg = $null; try { [void][SyHost.PackImport]::Convert("$work\none.zip", "$work\none.mrpack") } catch { $msg = $_.Exception.InnerException.Message; if (-not $msg) { $msg = $_.Exception.Message } }
    Check 'mods yok: anlaşılır hata' ($msg -like '*mods*') $msg
}
finally {
    Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
    Remove-Item $dll -Force -ErrorAction SilentlyContinue
}
Write-Host ''
if ($fail) { Write-Host "Sonuç: $fail HATA" -ForegroundColor Red; exit 1 } else { Write-Host 'Sonuç: hepsi geçti' }
