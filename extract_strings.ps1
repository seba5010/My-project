$root = "D:\escritorio\juego creado\My project\Assets\_Projet\Scripts"
$files = Get-ChildItem -Path $root -Filter *.cs -Recurse | Where-Object { 
    $p = $_.FullName
    $p -notmatch '\\Editor\\' -and $p -notmatch '\\Urban\\' -and $p -notmatch '\\Network\\'
}
$results = @()
foreach ($f in $files) {
    $content = Get-Content -Path $f.FullName -Raw -ErrorAction SilentlyContinue
    if ($null -eq $content) { continue }
    $rel = $f.FullName.Substring($root.Length + 1)
    $matches = [regex]::Matches($content, '"((?:[^"\\]|\\.)*)"')
    foreach ($m in $matches) {
        $val = $m.Groups[1].Value
        $val = $val -replace '\\"', '"' -replace '\n', "`n" -replace '\t', "`t" -replace '\r', "`r"
        if ($val.Length -ge 2 -and $val.Length -le 40 -and $val -match '^[A-Za-z0-9\s\.\,\!\?\-\:\;\_\(\)\$\{\}\+\=\>\▶\▶\'\u00a9\u00ae\u2122\u00a7]+$') {
            if ($val -notmatch '^[a-z_]+$' -or $val.Length -le 15) {
                $lineNum = 0
                $lines = $content -split "`n"
                for ($i=0; $i -lt $lines.Length; $i++) {
                    if ($lines[$i] -contains $m.Value) { $lineNum = $i + 1; break }
                }
                $results += [PSCustomObject]@{ Archivo = $rel; Linea = $lineNum; Texto = $val }
            }
        }
    }
}
$results | Sort-Object Archivo, Linea | Format-Table -AutoSize -Wrap | Out-File -FilePath "D:\escritorio\juego creado\My project\Reports\L4_12\AGY\strings_raw.txt" -Encoding utf8
