# Test-Updater.ps1'in sahte GitHub'ı: web klasöründeki dosyaları 127.0.0.1'den sunar (yalnızca test)
param($Listener, $Web)
while ($Listener.IsListening) {
    try { $ctx = $Listener.GetContext() } catch { break }
    try {
        $rel = $ctx.Request.Url.AbsolutePath.TrimStart('/').Replace('/', '\')
        if ($rel -match '\.\.') { $ctx.Response.StatusCode = 400 }
        else {
            $f = Join-Path $Web $rel
            if (Test-Path -LiteralPath $f -PathType Leaf) { $b = [IO.File]::ReadAllBytes($f); $ctx.Response.OutputStream.Write($b, 0, $b.Length) } else { $ctx.Response.StatusCode = 404 }
        }
    } catch { }
    try { $ctx.Response.Close() } catch { }
}
