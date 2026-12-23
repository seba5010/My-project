$ErrorActionPreference = "Stop"

$grepFile = "C:\Users\seba5\AppData\Local\Temp\dsh-spill-U1WqdE\session-b98d21070ce5\f66d9aec924b-grep-results.txt"
$outCsv   = "D:\escritorio\juego creado\My project\routes_extracted.csv"

$content = Get-Content $grepFile -Raw

$lines = $content -split "`n"

$currentFile = ""
$results = New-Object System.Collections.Generic.List[PSCustomObject]

foreach ($line in $lines) {
    # Detectar ruta de archivo (comienza con Assets\_Projet\ o Assets/_Projet/)
    if ($line -match '^Assets[_\\/]Projet[_\\/].*\.cs\s*$') {
        $currentFile = $line.Trim()
        continue
    }
    # Detectar línea con número
    if ($line -match '^Line\s+(\d+):\s*(.*)$') {
        $lineNum = [int]$matches[1]
        $code = $matches[2]
        # Buscar todas las llamadas Resources.Load / Resources.LoadAll con string literal
        # Patrón: Resources.Load<Type>("ruta") o Resources.LoadAll<Type>("ruta") o con $"
        $regex = [regex]'Resources\.Load(?:All)?<[^>]*>\(\s*\$?"([^"]*)"'
        foreach ($m in $regex.Matches($code)) {
            $route = $m.Groups[1].Value
            $isDynamic = $code -match '\$"[^"]*"'  # aproximado
            $results += [PSCustomObject]@{
                File     = $currentFile
                Line     = $lineNum
                Route    = $route
                CodeSnip = $code.Substring(0, [Math]::Min(120, $code.Length))
            }
        }
    }
}

$results | Select-Object File,Line,Route,CodeSnip | Export-Csv -Path $outCsv -NoTypeInformation -Encoding utf8

$uniq = $results | Select-Object -ExpandProperty Route | Select-Object -Unique
"TOTAL matches extraídos: $($results.Count)"
"Rutas únicas: $($uniq.Count)"
"Salvo en: $outCsv"
$uniq | Sort-Object
