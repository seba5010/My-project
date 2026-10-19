<#
  VILLA DEL CHEF — Exportador NO destructivo para Windows 10 / PowerShell 5.1.
  Copia los 40 PNG y, opcionalmente, los RecipeSO originales a una carpeta FUERA de Assets.
  No cambia nombres, GUIDs, ni el proyecto de origen. No usa internet.

  Ejemplo desde PowerShell, estando en la carpeta del paquete:
    powershell -ExecutionPolicy Bypass -File .\EXPORTAR_ASSETS_DESDE_UNITY_WINDOWS.ps1 -ProjectRoot 'D:\escritorio\My project'
#>
param(
  [Parameter(Mandatory=$true)][string]$ProjectRoot,
  [string]$OutputRoot = '',
  [switch]$IncludeRecipeSO,
  [switch]$IncludeMeta
)

$ErrorActionPreference = 'Stop'
$project = (Resolve-Path -LiteralPath $ProjectRoot).Path
if (-not (Test-Path -LiteralPath (Join-Path $project 'Assets\_Projet'))) {
  throw "No se encontró Assets\_Projet dentro de $project. Selecciona la carpeta raíz de tu proyecto Unity."
}
if ([string]::IsNullOrWhiteSpace($OutputRoot)) {
  $OutputRoot = Join-Path (Split-Path $project -Parent) 'VillaDelChef_40_Assets_Export'
}
$export = [System.IO.Path]::GetFullPath($OutputRoot)
$assetsRoot = [System.IO.Path]::GetFullPath((Join-Path $project 'Assets'))
if ($export.StartsWith($assetsRoot + [System.IO.Path]::DirectorySeparatorChar,[System.StringComparison]::OrdinalIgnoreCase)) {
  throw 'La carpeta de exportación no puede estar DENTRO de Assets de Unity: duplicaría GUIDs y datos importados.'
}
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$manifestPath = Join-Path $here 'MANIFIESTO_ASSETS_RECETAS_40.json'
if (-not (Test-Path -LiteralPath $manifestPath)) { throw "Falta el manifiesto: $manifestPath" }
$manifest = Get-Content -LiteralPath $manifestPath -Raw -Encoding UTF8 | ConvertFrom-Json
$paths = New-Object System.Collections.Generic.List[string]
foreach ($asset in $manifest.assets) {
  $paths.Add([string]$asset.sprite_png)
  if ($IncludeRecipeSO) { $paths.Add([string]$asset.recipe_so) }
}
$success = 0; $missing = 0; $skipped = 0
foreach ($relative in ($paths | Select-Object -Unique)) {
  if (-not $relative.StartsWith('Assets/_Projet/')) { throw "Ruta inesperada en manifiesto: $relative" }
  $safeRelative = $relative.Replace('/','\')
  $source = Join-Path $project $safeRelative
  $dest = Join-Path $export $safeRelative
  $list = @(@{Source=$source; Dest=$dest})
  if ($IncludeMeta) { $list += @{Source=($source + '.meta');Dest=($dest + '.meta')} }
  foreach ($pair in $list) {
    if (-not (Test-Path -LiteralPath $pair.Source)) {
      Write-Warning "FALTA: $($pair.Source)"
      $missing++; continue
    }
    if (Test-Path -LiteralPath $pair.Dest) {
      Write-Host "Existe, se conserva: $($pair.Dest)"; $skipped++; continue
    }
    $parent = Split-Path $pair.Dest -Parent
    if (-not (Test-Path -LiteralPath $parent)) { New-Item -Path $parent -ItemType Directory -Force | Out-Null }
    Copy-Item -LiteralPath $pair.Source -Destination $pair.Dest
    $success++
  }
}
Write-Host "`nExportación completada (sin tocar Unity). Copiados: $success; faltantes: $missing; conservados: $skipped"
Write-Host "Destino: $export"
if ($missing -gt 0) { Write-Warning 'Algunos recursos faltan en el proyecto local. No los sustituyas sin auditar referencias.' }
