# VDC-CLEAN-001 — Crea los .meta de la evidencia si Unity no los genero.
# Solo escribe junto a la carpeta de evidencia y su padre inmediato.
# No modifica assets, scripts, escenas ni .meta ajenos.

[CmdletBinding()]
param(
    [string]$ProjectRoot = (Get-Location).Path
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath $ProjectRoot).Path
$evidenceRel = 'Assets/_Projet/Documentation/QA/Clean/Agente-CLEAN/20261020'
$evidenceDir = Join-Path $root $evidenceRel

$targets = New-Object System.Collections.Generic.List[string]
# Carpeta padre preexistente y carpetas propias de la evidencia
$targets.Add((Join-Path $root 'Assets/_Projet/Documentation/QA/Clean'))
$targets.Add((Join-Path $root 'Assets/_Projet/Documentation/QA/Clean/Agente-CLEAN'))
$targets.Add((Join-Path $root $evidenceRel))
# Archivos de evidencia (sin .meta)
Get-ChildItem -LiteralPath $evidenceDir -File | Where-Object { $_.Name -notlike '*.meta' } |
    ForEach-Object { $targets.Add($_.FullName) }

# GUIDs existentes para no colisionar
$used = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)
Get-ChildItem -LiteralPath (Join-Path $root 'Assets') -Recurse -File -Filter '*.meta' |
    ForEach-Object {
        $m = [regex]::Match([System.IO.File]::ReadAllText($_.FullName), '(?m)^\uFEFF?guid:\s*([0-9a-fA-F]{32})\s*$')
        if ($m.Success) { [void]$used.Add($m.Groups[1].Value) }
    }

$utf8 = New-Object System.Text.UTF8Encoding($false)
$created = New-Object System.Collections.Generic.List[object]
$skipped = New-Object System.Collections.Generic.List[object]

function Get-MetaBody {
    param([string]$Path, [string]$Guid, [bool]$IsFolder)
    if ($IsFolder) {
        return "fileFormatVersion: 2`nguid: $Guid`nfolderAsset: yes`nDefaultImporter:`n  externalObjects: {}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n"
    }
    $ext = [System.IO.Path]::GetExtension($Path).ToLowerInvariant()
    switch ($ext) {
        '.md' { return "fileFormatVersion: 2`nguid: $Guid`nTextScriptImporter:`n  externalObjects: {}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n" }
        '.txt' { return "fileFormatVersion: 2`nguid: $Guid`nTextScriptImporter:`n  externalObjects: {}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n" }
        '.json' { return "fileFormatVersion: 2`nguid: $Guid`n" }
        '.csv' { return "fileFormatVersion: 2`nguid: $Guid`n" }
        default { return "fileFormatVersion: 2`nguid: $Guid`nDefaultImporter:`n  externalObjects: {}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n" }
    }
}

foreach ($target in $targets) {
    if (-not (Test-Path -LiteralPath $target)) {
        Write-Warning "No existe: $target"
        continue
    }
    $metaPath = "$target.meta"
    $rel = $target.Substring($root.Length).TrimStart('\', '/').Replace('\', '/')
    if (Test-Path -LiteralPath $metaPath) {
        $skipped.Add([pscustomobject]@{ ruta = $rel; motivo = 'meta ya existe' })
        continue
    }
    $isFolder = (Get-Item -LiteralPath $target).PSIsContainer
    $guid = $null
    do {
        $candidate = [guid]::NewGuid().ToString('N')
    } while (-not $used.Add($candidate))
    $guid = $candidate
    [System.IO.File]::WriteAllText($metaPath, (Get-MetaBody -Path $target -Guid $guid -IsFolder $isFolder), $utf8)
    $created.Add([pscustomobject]@{ ruta = $rel; tipo = if ($isFolder) { 'carpeta' } else { 'archivo' }; guid = $guid })
}

Write-Output "Metas creados: $($created.Count); omitidos: $($skipped.Count)"
$created | Format-Table -AutoSize
$skipped | Format-Table -AutoSize
