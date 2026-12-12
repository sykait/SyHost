# =====================================================================
#  SyHost - kaynak seçimi işleri (Terminal sürümü; C#: App.Import.cs içindeki StartPrepare, StartSearch, StartPackDownload)
#  Arka plandaki ayrı çalışma alanında çalışır: yalnızca ortak C# yardımcılarını ([SyHost.PackImport], [SyHost.Modrinth])
#  çağırır ve @(hata anahtarı, hata argümanı, sonuç) döndürür; hata anahtarı $null ise iş başarılıdır.
#    mode prepare   a = kaynak (zip ya da klasör), b = çıktı .mrpack yolu
#    mode search    a = aranan metin            -> sonuç: bulunan paketlerin listesi
#    mode download  a = Modrinth proje adı, b = indirilecek yol
# =====================================================================
param($mode, $a, $b)
try {
    if ($mode -eq 'prepare') {
        [void][SyHost.PackImport]::Convert([string]$a, [string]$b)
        return , @($null, $null, $null)
    }
    if ($mode -eq 'search') {
        return , @($null, $null, @([SyHost.Modrinth]::SearchPacks([string]$a)))
    }
    if ($mode -eq 'download') {
        $f = [SyHost.Modrinth]::Latest([string]$a, $null, $null)
        if (-not $f) { return , @('Bu paketin indirilebilir bir sürümü yok.', $null, $null) }
        [SyHost.Modrinth]::Download($f, [string]$b)
        return , @($null, $null, $null)
    }
}
catch {
    $e = $_.Exception
    while ($e.InnerException) { $e = $e.InnerException }
    if ($e -is [SyHost.PackError]) { return , @($e.Key, $e.Arg, $null) }
    return , @($e.Message, $null, $null)
}
