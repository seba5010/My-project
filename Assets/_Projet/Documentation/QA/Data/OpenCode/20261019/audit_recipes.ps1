# ============================================================================
# VDC-RECIPE-DATA-001-OC — Auditoría READ-ONLY de las recetas (Resources/Recipes)
# ============================================================================
# Autor: OpenCode (dirección interina). Fecha: 19/10/2026.
#
# Este script SOLO LEE assets (.asset/.meta/.png) y escribe sus propios
# productos de evidencia (inventario_recetas.json + informe_auditoria_recetas.md)
# en su carpeta ($PSScriptRoot). No modifica ni reimporta ningún asset del juego.
#
# Uso:
#   powershell -ExecutionPolicy Bypass -File audit_recipes.ps1 -RepoRoot "D:\escritorio\My project"
# ============================================================================

param(
    [string]$RepoRoot = (Get-Location).Path,
    [string]$OutDir = $PSScriptRoot
)

$ErrorActionPreference = 'Stop'
[Threading.Thread]::CurrentThread.CurrentCulture = [Globalization.CultureInfo]::InvariantCulture

if (-not $OutDir) { $OutDir = (Get-Location).Path }
if (-not (Test-Path -LiteralPath (Join-Path $RepoRoot 'Assets\_Projet\Resources\Recipes'))) {
    throw "No se encontró Assets\_Projet\Resources\Recipes bajo '$RepoRoot'."
}

$recipesDir     = Join-Path $RepoRoot 'Assets\_Projet\Resources\Recipes'
$ingredientsDir = Join-Path $RepoRoot 'Assets\_Projet\Resources\Ingredients'
$toolsDir       = Join-Path $RepoRoot 'Assets\_Projet\Resources\KitchenTools'
$stationsDir    = Join-Path $RepoRoot 'Assets\_Projet\Resources\Stations'
$assetsRoot     = Join-Path $RepoRoot 'Assets'

$recipeScriptGuid = 'bcc47e58370a07246913a8a2844398a1'  # RecipeSO.cs

$stationTypes = @(
    'Cocina', 'Parrilla', 'Horno', 'Freidora', 'Cafetera', 'MesaPreparacion',
    'Refrigerador', 'MesaEntrega', 'Fregadero', 'Congelador', 'Microondas',
    'HornoIndustrial', 'Batidora', 'Juguera', 'Tostadora', 'Hervidor'
)
$categories = @('PlatoPrincipal', 'Acompanamiento', 'Bebida', 'Postre')
$rarities   = @('Comun', 'Raro', 'Especial', 'Gourmet')

$findings = New-Object System.Collections.ArrayList

function Add-Finding {
    param([string]$Sev, [string]$Code, [string]$Recipe, [string]$Detail)
    [void]$findings.Add([pscustomobject]@{ sev = $Sev; code = $Code; recipe = $Recipe; detail = $Detail })
}

function Read-Utf8 {
    param([string]$Path)
    return [IO.File]::ReadAllText($Path, [Text.Encoding]::UTF8)
}

function Read-RefInline {
    param([string]$Val)
    if ($Val -match '\{fileID: (\d+)(?:, guid: ([0-9a-f]{32}))?') {
        $guid = $null
        if ($Matches.Count -gt 2 -and $Matches[2]) { $guid = $Matches[2] }
        return @{ fid = [int64]$Matches[1]; guid = $guid }
    }
    return @{ fid = 0; guid = $null }
}

# ---------------------------------------------------------------------------
# 1) Mapa GUID -> ruta relativa (todos los .meta de Assets)
# ---------------------------------------------------------------------------
Write-Host '[1/6] Indexando GUIDs de Assets...'
$guidMap = @{}
$pathToGuid = @{}
$metaFiles = [IO.Directory]::GetFiles($assetsRoot, '*.meta', [IO.SearchOption]::AllDirectories)
foreach ($mf in $metaFiles) {
    $t = [IO.File]::ReadAllText($mf)
    $m = [regex]::Match($t, '(?m)^guid: ([0-9a-f]{32})')
    if ($m.Success) {
        $guid = $m.Groups[1].Value
        $asset = $mf.Substring(0, $mf.Length - 5)
        $rel = $asset.Substring($RepoRoot.Length + 1)
        $guidMap[$guid] = $rel
        $pathToGuid[$rel] = $guid
    }
}
Write-Host ("      metas indexados: {0}" -f $guidMap.Count)

# ---------------------------------------------------------------------------
# 2) Índices de ingredientes, herramientas y estaciones
# ---------------------------------------------------------------------------
Write-Host '[2/6] Indexando ingredientes, herramientas y estaciones...'

$ingById = @{}
$ingGuidToId = @{}
foreach ($f in [IO.Directory]::GetFiles($ingredientsDir, '*.asset', [IO.SearchOption]::AllDirectories)) {
    $t = Read-Utf8 $f
    $m = [regex]::Match($t, '(?m)^  ingredientID: ?(.*)$')
    if (-not $m.Success) { continue }
    $id = $m.Groups[1].Value.Trim()
    if ($id -eq '') { continue }
    $rel = $f.Substring($RepoRoot.Length + 1)
    $ingById[$id] = $rel
    if ($pathToGuid.ContainsKey($rel)) { $ingGuidToId[$pathToGuid[$rel]] = $id }
}

$toolById = @{}
foreach ($f in [IO.Directory]::GetFiles($toolsDir, '*.asset', [IO.SearchOption]::AllDirectories)) {
    $t = Read-Utf8 $f
    $m = [regex]::Match($t, '(?m)^  toolID: ?(.*)$')
    if (-not $m.Success) { continue }
    $id = $m.Groups[1].Value.Trim()
    if ($id -eq '') { continue }
    $toolById[$id] = $f.Substring($RepoRoot.Length + 1)
}

$stationByType = @{}
$stationIds = @()
foreach ($f in [IO.Directory]::GetFiles($stationsDir, '*.asset', [IO.SearchOption]::AllDirectories)) {
    $t = Read-Utf8 $f
    $idM = [regex]::Match($t, '(?m)^  stationID: ?(.*)$')
    $stM = [regex]::Match($t, '(?m)^  stationType: (\d+)')
    $stID = ''
    if ($idM.Success) { $stID = $idM.Groups[1].Value.Trim() }
    if ($stM.Success) {
        $stType = [int]$stM.Groups[1].Value
        if (-not $stationByType.ContainsKey($stType)) { $stationByType[$stType] = @() }
        $stationByType[$stType] += $stID
    }
    if ($stID -ne '') { $stationIds += $stID }
}
Write-Host ("      ingredientes: {0} | herramientas: {1} | estaciones: {2}" -f $ingById.Count, $toolById.Count, $stationIds.Count)

# ---------------------------------------------------------------------------
# 3) Parseo de las 108 recetas
# ---------------------------------------------------------------------------
function Parse-RecipeAsset {
    param([string]$Text)
    $lines = $Text -split "`r?`n"
    $fields = @{}
    $ings = @()
    $tools = @()
    $i = 0
    while ($i -lt $lines.Count) {
        $line = $lines[$i]
        if ($line -match '^  ([A-Za-z_][A-Za-z0-9_]*): ?(.*)$') {
            $key = $Matches[1]
            $val = $Matches[2].Trim()

            if ($key -eq 'requiredIngredients' -and $val -eq '') {
                $i++
                while ($i -lt $lines.Count -and $lines[$i] -match '^  - ingredient: \{fileID: (\d+)(?:, guid: ([0-9a-f]{32}))?') {
                    $fid = [int64]$Matches[1]
                    $g = $null
                    if ($Matches.Count -gt 2 -and $Matches[2]) { $g = $Matches[2] }
                    $amt = 0
                    if (($i + 1) -lt $lines.Count -and $lines[$i + 1] -match '^    amount: (\d+)') {
                        $amt = [int]$Matches[1]
                        $i++
                    }
                    $ings += @{ fid = $fid; guid = $g; amount = $amt }
                    $i++
                }
                continue
            }

            if ($key -eq 'requiredToolIDs') {
                if ($val -eq '') {
                    $i++
                    while ($i -lt $lines.Count -and $lines[$i] -match '^  - (.+)$') {
                        $tools += $Matches[1].Trim()
                        $i++
                    }
                    continue
                }
                continue
            }

            if ($key -in @('icon', 'cookingPhaseSprite', 'finishedDishSprite')) {
                $fields[$key] = Read-RefInline $val
                $i++
                continue
            }

            if ($key -eq 'outputIngredient') {
                if ($val -like '{*') {
                    $fields[$key] = Read-RefInline $val
                }
                else {
                    $fid = 0; $g = $null; $j = $i + 1
                    while ($j -lt $lines.Count -and $lines[$j] -match '^    (fileID|guid|type): ?(.*)$') {
                        $fKey = $Matches[1]
                        $fVal = $Matches[2]
                        if ($fKey -eq 'fileID') {
                            $parsedId = 0
                            if ([int64]::TryParse($fVal.Trim(), [ref]$parsedId)) { $fid = $parsedId }
                        }
                        elseif ($fKey -eq 'guid') { $g = $fVal.Trim() }
                        $j++
                    }
                    $fields[$key] = @{ fid = $fid; guid = $g }
                    $i = $j - 1
                }
                $i++
                continue
            }

            $fields[$key] = $val
        }
        $i++
    }
    return @{ fields = $fields; ingredients = $ings; tools = $tools }
}

function Get-IntField {
    param($Fields, [string]$Key, [int]$Default = -1)
    if (-not $Fields.ContainsKey($Key)) { return $Default }
    $v = 0
    if ([int]::TryParse([string]$Fields[$Key], [ref]$v)) { return $v }
    return $Default
}

function Get-FloatField {
    param($Fields, [string]$Key, [double]$Default = -1)
    if (-not $Fields.ContainsKey($Key)) { return $Default }
    $v = 0.0
    if ([double]::TryParse([string]$Fields[$Key], [Globalization.NumberStyles]::Float, [Globalization.CultureInfo]::InvariantCulture, [ref]$v)) { return $v }
    return $Default
}

function Get-SpriteInfo {
    param([string]$Rel)
    $info = [pscustomobject]@{
        path = $Rel; exists = $false; isPng = $false; width = 0; height = 0;
        filterMode = $null; ppu = $null; compression = $null
    }
    if (-not $Rel) { return $info }
    $abs = Join-Path $RepoRoot $Rel
    if (-not (Test-Path -LiteralPath $abs)) { return $info }
    $info.exists = $true
    if ($Rel -like '*.png') {
        $info.isPng = $true
        try {
            $b = [IO.File]::ReadAllBytes($abs)
            if ($b.Length -ge 24 -and $b[0] -eq 137 -and $b[1] -eq 80) {
                $info.width = ($b[16] -shl 24) + ($b[17] -shl 16) + ($b[18] -shl 8) + $b[19]
                $info.height = ($b[20] -shl 24) + ($b[21] -shl 16) + ($b[22] -shl 8) + $b[23]
            }
        }
        catch { }
        $meta = $abs + '.meta'
        if (Test-Path -LiteralPath $meta) {
            $mt = [IO.File]::ReadAllText($meta)
            $m1 = [regex]::Match($mt, '(?m)^\s*filterMode: (\d+)')
            if ($m1.Success) { $info.filterMode = [int]$m1.Groups[1].Value }
            $m2 = [regex]::Match($mt, '(?m)^\s*spritePixelsToUnits: (\d+)')
            if ($m2.Success) { $info.ppu = [int]$m2.Groups[1].Value }
            $m3 = [regex]::Match($mt, '(?m)^\s*textureCompression: (\d+)')
            if ($m3.Success) { $info.compression = [int]$m3.Groups[1].Value }
        }
    }
    return $info
}

Write-Host '[3/6] Parseando recetas...'
$recipeFiles = [IO.Directory]::GetFiles($recipesDir, '*.asset', [IO.SearchOption]::TopDirectoryOnly) | Sort-Object
$recipes = New-Object System.Collections.ArrayList

foreach ($f in $recipeFiles) {
    $text = Read-Utf8 $f
    $parsed = Parse-RecipeAsset $text
    $fields = $parsed.fields
    $rel = $f.Substring($RepoRoot.Length + 1)
    $fileName = [IO.Path]::GetFileNameWithoutExtension($rel)

    $recipeID = ''
    if ($fields.ContainsKey('recipeID')) { $recipeID = ([string]$fields['recipeID']).Trim() }
    $recipeName = ''
    if ($fields.ContainsKey('recipeName')) { $recipeName = [string]$fields['recipeName'] }

    $spriteRefs = @{}
    foreach ($k in @('icon', 'cookingPhaseSprite', 'finishedDishSprite')) {
        $ref = $null
        if ($fields.ContainsKey($k)) { $ref = $fields[$k] }
        $spriteRel = $null
        $spriteFid = 0
        $spriteGuid = $null
        if ($ref) { $spriteFid = $ref.fid; $spriteGuid = $ref.guid }
        if ($spriteFid -ne 0 -and $spriteGuid -and $guidMap.ContainsKey($spriteGuid)) { $spriteRel = $guidMap[$spriteGuid] }
        $spriteRefs[$k] = @{ fid = $spriteFid; guid = $spriteGuid; path = $spriteRel }
    }

    $resolvedIngs = @()
    foreach ($ing in $parsed.ingredients) {
        $ingId = $null
        $ingPath = $null
        if ($ing.guid -and $guidMap.ContainsKey($ing.guid)) {
            $ingPath = $guidMap[$ing.guid]
            if ($ingGuidToId.ContainsKey($ing.guid)) { $ingId = $ingGuidToId[$ing.guid] }
        }
        $resolvedIngs += @{ guid = $ing.guid; fid = $ing.fid; amount = $ing.amount; id = $ingId; path = $ingPath }
    }

    $outRef = $null
    if ($fields.ContainsKey('outputIngredient')) { $outRef = $fields['outputIngredient'] }
    $outId = $null; $outPath = $null; $outFid = 0
    if ($outRef) {
        $outFid = $outRef.fid
        if ($outFid -ne 0 -and $outRef.guid -and $guidMap.ContainsKey($outRef.guid)) {
            $outPath = $guidMap[$outRef.guid]
            if ($ingGuidToId.ContainsKey($outRef.guid)) { $outId = $ingGuidToId[$outRef.guid] }
        }
    }

    $desc = ''
    if ($fields.ContainsKey('description')) { $desc = ([string]$fields['description']).Trim() }

    $rec = [pscustomobject]@{
        file          = $rel
        objectName    = [string]$fields['m_Name']
        recipeID      = $recipeID
        recipeName    = $recipeName
        kind          = $(if ($fileName -like 'prep_*') { 'prep' } elseif ($fileName -like 'rec_*') { 'rec' } else { 'otro' })
        category      = Get-IntField $fields 'category'
        rarity        = Get-IntField $fields 'rarity'
        station       = Get-IntField $fields 'requiredStation'
        ingredients   = $resolvedIngs
        tools         = $parsed.tools
        sprites       = $spriteRefs
        cookTime      = Get-FloatField $fields 'cookTimeSeconds'
        grace         = Get-FloatField $fields 'collectionGraceSeconds'
        sellPrice     = Get-IntField $fields 'sellPrice'
        xp            = Get-IntField $fields 'experienceReward'
        unlockLevel   = Get-IntField $fields 'unlockLevel'
        outputFid     = $outFid
        outputID      = $outId
        outputPath    = $outPath
        outputAmount  = Get-IntField $fields 'outputAmount' 1
        masteryRef    = $(if ($fields.ContainsKey('requiredMasteryRecipeID')) { ([string]$fields['requiredMasteryRecipeID']).Trim() } else { '' })
        masteryStars  = Get-IntField $fields 'requiredMasteryStars' 0
        totalStars    = Get-IntField $fields 'requiredTotalMasteryStars' 0
        description   = $desc
        scriptGuid    = $null
    }
    if ($fields.ContainsKey('m_Script')) {
        $sm = [regex]::Match([string]$fields['m_Script'], 'guid: ([0-9a-f]{32})')
        if ($sm.Success) { $rec.scriptGuid = $sm.Groups[1].Value }
    }
    [void]$recipes.Add($rec)
}
Write-Host ("      recetas parseadas: {0}" -f $recipes.Count)

# ---------------------------------------------------------------------------
# 4) Validaciones
# ---------------------------------------------------------------------------
Write-Host '[4/6] Validando...'

$idCount = @{}
foreach ($r in $recipes) {
    if ($r.recipeID -ne '') {
        if (-not $idCount.ContainsKey($r.recipeID)) { $idCount[$r.recipeID] = 0 }
        $idCount[$r.recipeID]++
    }
}
$nameCount = @{}
foreach ($r in $recipes) {
    if ($r.recipeName -ne '') {
        if (-not $nameCount.ContainsKey($r.recipeName)) { $nameCount[$r.recipeName] = 0 }
        $nameCount[$r.recipeName]++
    }
}
$recipeIdSet = @{}
foreach ($k in $idCount.Keys) { $recipeIdSet[$k] = $true }

foreach ($r in $recipes) {
    $label = $r.recipeID
    if ($label -eq '') { $label = $r.file }

    if ($r.scriptGuid -ne $recipeScriptGuid) { Add-Finding 'E' 'REC-024' $label 'm_Script no apunta a RecipeSO.' }
    if ($r.recipeID -eq '') { Add-Finding 'E' 'REC-001' $label 'recipeID vacío.' }
    elseif ($r.recipeID -ne $r.objectName) { Add-Finding 'E' 'REC-001' $label ("recipeID '{0}' != m_Name '{1}'." -f $r.recipeID, $r.objectName) }
    if ($r.recipeID -ne '' -and $idCount[$r.recipeID] -gt 1) { Add-Finding 'E' 'REC-002' $label 'recipeID duplicado.' }
    if ($r.recipeName -eq '') { Add-Finding 'E' 'REC-003' $label 'recipeName vacío.' }
    elseif ($nameCount[$r.recipeName] -gt 1) { Add-Finding 'W' 'REC-W03' $label ("recipeName duplicado: '{0}'." -f $r.recipeName) }

    foreach ($k in @('icon', 'cookingPhaseSprite', 'finishedDishSprite')) {
        $info = $r.sprites[$k]
        if (-not $info.guid) {
            Add-Finding 'E' 'REC-004' $label ("{0} sin referencia (fileID {1})." -f $k, $info.fid)
        }
        elseif (-not $guidMap.ContainsKey($info.guid)) {
            Add-Finding 'E' 'REC-004' $label ("{0} apunta a GUID inexistente {1}." -f $k, $info.guid)
        }
    }

    if ($r.station -lt 0 -or $r.station -ge $stationTypes.Count) {
        Add-Finding 'E' 'REC-007' $label ("requiredStation fuera de rango: {0}." -f $r.station)
    }

    if ($r.ingredients.Count -eq 0) {
        Add-Finding 'E' 'REC-008' $label 'requiredIngredients vacío.'
    }
    else {
        $seen = @{}
        foreach ($ing in $r.ingredients) {
            if (-not $ing.id) {
                if ($ing.guid) { Add-Finding 'E' 'REC-009' $label ("ingrediente {0} no resuelve a IngredientSO." -f $ing.guid) }
                else { Add-Finding 'E' 'REC-009' $label 'ingrediente sin referencia (fileID 0).' }
            }
            else {
                if ($seen.ContainsKey($ing.id)) { Add-Finding 'E' 'REC-011' $label ("ingrediente duplicado en la receta: {0}." -f $ing.id) }
                $seen[$ing.id] = $true
            }
            if ($ing.amount -lt 1) { Add-Finding 'E' 'REC-010' $label ("cantidad inválida para {0}: {1}." -f $(if ($ing.id) { $ing.id } else { $ing.guid }), $ing.amount) }
        }
    }

    foreach ($tool in $r.tools) {
        if (-not $toolById.ContainsKey($tool)) { Add-Finding 'W' 'REC-W07' $label ("toolID sin KitchenToolSO: {0}." -f $tool) }
    }

    if ($r.outputFid -ne 0) {
        if (-not $r.outputID) { Add-Finding 'E' 'REC-012' $label 'outputIngredient no resuelve a IngredientSO.' }
    }
    if ($r.outputAmount -lt 1) { Add-Finding 'E' 'REC-013' $label ("outputAmount inválido: {0}." -f $r.outputAmount) }
    if ($r.kind -eq 'prep' -and $r.outputFid -eq 0) { Add-Finding 'W' 'REC-W02' $label 'prep_ sin outputIngredient (no transforma nada).' }

    if ($r.masteryRef -ne '') {
        if ($r.masteryRef -eq $r.recipeID) { Add-Finding 'E' 'REC-017' $label 'requiredMasteryRecipeID se autorreferencia.' }
        elseif (-not $recipeIdSet.ContainsKey($r.masteryRef)) { Add-Finding 'E' 'REC-014' $label ("requiredMasteryRecipeID inexistente: {0}." -f $r.masteryRef) }
    }
    elseif ($r.masteryStars -gt 0) { Add-Finding 'E' 'REC-016' $label 'requiredMasteryStars > 0 sin requiredMasteryRecipeID.' }
    if ($r.masteryStars -lt 0 -or $r.masteryStars -gt 5) { Add-Finding 'E' 'REC-015' $label ("requiredMasteryStars fuera de 0..5: {0}." -f $r.masteryStars) }
    if ($r.totalStars -lt 0) { Add-Finding 'E' 'REC-015' $label ("requiredTotalMasteryStars negativo: {0}." -f $r.totalStars) }
    elseif ($r.totalStars -gt 25) { Add-Finding 'W' 'REC-W09' $label ("requiredTotalMasteryStars alto: {0}." -f $r.totalStars) }

    if ($r.unlockLevel -lt 1 -or $r.unlockLevel -gt 50) { Add-Finding 'E' 'REC-018' $label ("unlockLevel fuera de 1..50: {0}." -f $r.unlockLevel) }
    elseif ($r.unlockLevel -gt 20) { Add-Finding 'W' 'REC-W08' $label ("unlockLevel tardío: {0}." -f $r.unlockLevel) }

    if ($r.sellPrice -lt 0) { Add-Finding 'E' 'REC-019' $label ("sellPrice negativo: {0}." -f $r.sellPrice) }
    if ($r.xp -lt 0) { Add-Finding 'E' 'REC-019' $label ("experienceReward negativo: {0}." -f $r.xp) }
    if ($r.cookTime -le 0) { Add-Finding 'E' 'REC-020' $label ("cookTimeSeconds <= 0: {0}." -f $r.cookTime) }
    if ($r.category -lt 0 -or $r.category -ge $categories.Count) { Add-Finding 'E' 'REC-021' $label ("category fuera de rango: {0}." -f $r.category) }
    if ($r.rarity -lt 0 -or $r.rarity -ge $rarities.Count) { Add-Finding 'E' 'REC-022' $label ("rarity fuera de rango: {0}." -f $r.rarity) }
    if ($r.description -eq '') { Add-Finding 'W' 'REC-W10' $label 'description vacía.' }
    if ($r.kind -eq 'rec' -and $r.sellPrice -eq 0) { Add-Finding 'W' 'REC-W01' $label 'rec_ con sellPrice 0 (no vendible).' }

    if ($r.station -ge 0 -and $r.station -lt $stationTypes.Count -and -not $stationByType.ContainsKey($r.station)) {
        Add-Finding 'W' 'REC-W11' $label ("estación sin StationSO: {0}." -f $stationTypes[$r.station])
    }
}

# Pares de contenido idéntico (mismo recipeName y misma firma de datos)
$byName = @{}
foreach ($r in $recipes) {
    if ($r.recipeName -eq '') { continue }
    $sigParts = @()
    foreach ($ing in $r.ingredients) { $sigParts += ([string]$ing.guid) }
    $sigParts = $sigParts | Sort-Object
    $sig = ($sigParts -join ',') + '|' + $r.station + '|' + $r.cookTime + '|' + $r.sellPrice + '|' + $r.xp + '|' + $r.unlockLevel + '|' + ([string]$r.outputID)
    if (-not $byName.ContainsKey($r.recipeName)) { $byName[$r.recipeName] = @() }
    $byName[$r.recipeName] += @{ id = $r.recipeID; sig = $sig }
}
foreach ($name in $byName.Keys) {
    $arr = $byName[$name]
    if ($arr.Count -lt 2) { continue }
    for ($x = 0; $x -lt $arr.Count; $x++) {
        for ($y = $x + 1; $y -lt $arr.Count; $y++) {
            if ($arr[$x].sig -eq $arr[$y].sig) {
                Add-Finding 'W' 'REC-W13' $arr[$x].id ("posible receta duplicada de contenido: {0} y {1} (misma firma)." -f $arr[$x].id, $arr[$y].id)
            }
        }
    }
}

# Validación de arte (se hace aparte para reutilizar caché de sprites)
Write-Host '[5/6] Validando arte de sprites referenciados...'
$spriteCache = @{}
$artStats = @{ dims = @{}; ppu = @{}; filter = @{}; compression = @{} }

foreach ($r in $recipes) {
    foreach ($k in @('icon', 'cookingPhaseSprite', 'finishedDishSprite')) {
        $info = $r.sprites[$k]
        if (-not $info.guid -or -not $guidMap.ContainsKey($info.guid)) { continue }
        $rel = $guidMap[$info.guid]
        if (-not $spriteCache.ContainsKey($rel)) { $spriteCache[$rel] = Get-SpriteInfo $rel }
        $sp = $spriteCache[$rel]

        $dimKey = 'n/a'
        if ($sp.isPng -and $sp.width -gt 0) { $dimKey = "{0}x{1}" -f $sp.width, $sp.height }
        if (-not $artStats.dims.ContainsKey($dimKey)) { $artStats.dims[$dimKey] = 0 }
        $artStats.dims[$dimKey]++

        if ($sp.ppu -ne $null) {
            $pk = [string]$sp.ppu
            if (-not $artStats.ppu.ContainsKey($pk)) { $artStats.ppu[$pk] = 0 }
            $artStats.ppu[$pk]++
            if ($sp.ppu -ne 16 -and $sp.ppu -ne 32) { Add-Finding 'W' 'REC-W06' $r.recipeID ("PPU inesperado en {0} ({1}): {2}." -f $k, $rel, $sp.ppu) }
        }
        if ($sp.filterMode -ne $null) {
            $fk = [string]$sp.filterMode
            if (-not $artStats.filter.ContainsKey($fk)) { $artStats.filter[$fk] = 0 }
            $artStats.filter[$fk]++
            if ($sp.filterMode -ne 0) { Add-Finding 'W' 'REC-W05' $r.recipeID ("{0} con FilterMode {1} (no Point): {2}." -f $k, $sp.filterMode, $rel) }
        }
        if ($sp.compression -ne $null) {
            $ck = [string]$sp.compression
            if (-not $artStats.compression.ContainsKey($ck)) { $artStats.compression[$ck] = 0 }
            $artStats.compression[$ck]++
        }
        if ($k -eq 'finishedDishSprite' -and $sp.isPng -and ($sp.width -ne 64 -or $sp.height -ne 64)) {
            Add-Finding 'W' 'REC-W04' $r.recipeID ("finishedDishSprite no es 64x64: {0} ({1}x{2})." -f $rel, $sp.width, $sp.height)
        }
        if ($k -ne 'finishedDishSprite' -and $sp.isPng -and ($sp.width -ne 64 -or $sp.height -ne 64)) {
            Add-Finding 'I' 'REC-I01' $r.recipeID ("{0} no es 64x64: {1} ({2}x{3})." -f $k, $rel, $sp.width, $sp.height)
        }
    }
}

# ---------------------------------------------------------------------------
# 5) Totales
# ---------------------------------------------------------------------------
$tot = @{}
$tot.totalRecipes = $recipes.Count
$tot.rec = ($recipes | Where-Object { $_.kind -eq 'rec' }).Count
$tot.prep = ($recipes | Where-Object { $_.kind -eq 'prep' }).Count

$tot.byStation = @{}
$tot.byCategory = @{}
$tot.byRarity = @{}
$tot.byUnlock = @{}
foreach ($r in $recipes) {
    $sk = $(if ($r.station -ge 0 -and $r.station -lt $stationTypes.Count) { $stationTypes[$r.station] } else { "inválido:$($r.station)" })
    if (-not $tot.byStation.ContainsKey($sk)) { $tot.byStation[$sk] = 0 }
    $tot.byStation[$sk]++

    $ck = $(if ($r.category -ge 0 -and $r.category -lt $categories.Count) { $categories[$r.category] } else { "inválido:$($r.category)" })
    if (-not $tot.byCategory.ContainsKey($ck)) { $tot.byCategory[$ck] = 0 }
    $tot.byCategory[$ck]++

    $rk = $(if ($r.rarity -ge 0 -and $r.rarity -lt $rarities.Count) { $rarities[$r.rarity] } else { "inválido:$($r.rarity)" })
    if (-not $tot.byRarity.ContainsKey($rk)) { $tot.byRarity[$rk] = 0 }
    $tot.byRarity[$rk]++

    $uk = [string]$r.unlockLevel
    if (-not $tot.byUnlock.ContainsKey($uk)) { $tot.byUnlock[$uk] = 0 }
    $tot.byUnlock[$uk]++
}

$recOnly = $recipes | Where-Object { $_.kind -eq 'rec' }
$tot.sellPriceMin = ($recOnly | Measure-Object -Property sellPrice -Minimum).Minimum
$tot.sellPriceMax = ($recOnly | Measure-Object -Property sellPrice -Maximum).Maximum
$tot.sellPriceAvg = [Math]::Round(($recOnly | Measure-Object -Property sellPrice -Average).Average, 1)
$tot.sellPriceZero = ($recOnly | Where-Object { $_.sellPrice -eq 0 }).Count

$usedIngredients = @{}
foreach ($r in $recipes) { foreach ($ing in $r.ingredients) { if ($ing.id) { $usedIngredients[$ing.id] = $true } } }
$slotSum = 0
foreach ($r in $recipes) { $slotSum += $r.ingredients.Count }
$tot.ingredientSlots = $slotSum
$tot.ingredientsUsed = $usedIngredients.Count
$unusedIngredients = @()
foreach ($k in ($ingById.Keys | Sort-Object)) { if (-not $usedIngredients.ContainsKey($k)) { $unusedIngredients += $k } }
$tot.ingredientsUnused = $unusedIngredients.Count

$stationsUsed = @{}
foreach ($r in $recipes) { if ($r.station -ge 0) { $stationsUsed[$r.station] = $true } }
$stationsWithoutRecipes = @()
for ($s = 0; $s -lt $stationTypes.Count; $s++) { if (-not $stationsUsed.ContainsKey($s)) { $stationsWithoutRecipes += ("{0} ({1})" -f $stationTypes[$s], $s) } }

$sevE = ($findings | Where-Object { $_.sev -eq 'E' }).Count
$sevW = ($findings | Where-Object { $_.sev -eq 'W' }).Count
$sevI = ($findings | Where-Object { $_.sev -eq 'I' }).Count

Write-Host ("      hallazgos: E={0} W={1} I={2}" -f $sevE, $sevW, $sevI)

# ---------------------------------------------------------------------------
# 6) Productos de evidencia
# ---------------------------------------------------------------------------
Write-Host '[6/6] Escribiendo productos...'

$generatedAt = [DateTime]::UtcNow.ToString('yyyy-MM-ddTHH:mm:ssZ')
$inventory = [pscustomobject]@{
    card       = 'VDC-RECIPE-DATA-001-OC'
    generatedAtUtc = $generatedAt
    repoRoot   = $RepoRoot
    totals     = $tot
    findings   = $findings
    unusedIngredients = $unusedIngredients
    stationsWithoutRecipes = $stationsWithoutRecipes
    recipes    = $recipes
}
$jsonPath = Join-Path $OutDir 'inventario_recetas.json'
$json = $inventory | ConvertTo-Json -Depth 10
[IO.File]::WriteAllText($jsonPath, $json, (New-Object Text.UTF8Encoding($false)))

# --- Informe Markdown ---
$sb = New-Object System.Text.StringBuilder
function Add-Line { param([string]$T = '') [void]$sb.AppendLine($T) }

Add-Line '# Informe de auditoría de recetas — `VDC-RECIPE-DATA-001-OC`'
Add-Line ''
Add-Line ("- **Fecha**: {0}" -f $generatedAt)
Add-Line '- **Autor**: OpenCode (dirección interina)'
Add-Line '- **Alcance**: 108 recetas de `Assets/_Projet/Resources/Recipes/` (77 `rec_*` + 31 `prep_*`).'
Add-Line '- **Modo**: solo lectura. Este informe y `inventario_recetas.json` son los únicos productos escritos.'
Add-Line ('- **Script**: `audit_recipes.ps1` (misma carpeta). Reproducible con `-RepoRoot`.')
Add-Line ''
Add-Line '## Totales'
Add-Line ''
Add-Line '| Métrica | Valor |'
Add-Line '| :--- | :--- |'
Add-Line ("| Recetas totales | {0} (rec: {1}, prep: {2}) |" -f $tot.totalRecipes, $tot.rec, $tot.prep)
Add-Line ("| Ingredientes indexados | {0} |" -f $ingById.Count)
Add-Line ("| Ingredientes usados por recetas | {0} |" -f $tot.ingredientsUsed)
Add-Line ("| Ingredientes sin uso | {0} |" -f $tot.ingredientsUnused)
Add-Line ("| sellPrice (rec): min/avg/max | {0} / {1} / {2} |" -f $tot.sellPriceMin, $tot.sellPriceAvg, $tot.sellPriceMax)
Add-Line ("| rec con sellPrice 0 | {0} |" -f $tot.sellPriceZero)
Add-Line ("| Herramientas indexadas | {0} |" -f $toolById.Count)
Add-Line ("| Estaciones indexadas | {0} |" -f $stationIds.Count)
Add-Line ("| Hallazgos | E: {0} · W: {1} · I: {2} |" -f $sevE, $sevW, $sevI)
Add-Line ''

Add-Line '## Distribuciones'
Add-Line ''
Add-Line '### Por estación'
Add-Line ''
Add-Line '| Estación | Recetas |'
Add-Line '| :--- | ---: |'
foreach ($k in ($tot.byStation.Keys | Sort-Object)) { Add-Line ("| {0} | {1} |" -f $k, $tot.byStation[$k]) }
Add-Line ''
Add-Line '### Por categoría / rareza'
Add-Line ''
Add-Line '| Categoría | Recetas | | Rareza | Recetas |'
Add-Line '| :--- | ---: | :--- | :--- | ---: |'
$cats = @($tot.byCategory.Keys | Sort-Object)
$rars = @($tot.byRarity.Keys | Sort-Object)
$maxRows = [Math]::Max($cats.Count, $rars.Count)
for ($i = 0; $i -lt $maxRows; $i++) {
    $c1 = ''; $c2 = ''
    if ($i -lt $cats.Count) { $c1 = $cats[$i]; $c2 = $tot.byCategory[$c1] }
    $z1 = ''; $z2 = ''
    if ($i -lt $rars.Count) { $z1 = $rars[$i]; $z2 = $tot.byRarity[$z1] }
    Add-Line ("| {0} | {1} | | {2} | {3} |" -f $c1, $c2, $z1, $z2)
}
Add-Line ''
Add-Line '### Por nivel de desbloqueo'
Add-Line ''
Add-Line '| unlockLevel | Recetas |'
Add-Line '| ---: | ---: |'
foreach ($k in ($tot.byUnlock.Keys | Sort-Object { [int]$_ })) { Add-Line ("| {0} | {1} |" -f $k, $tot.byUnlock[$k]) }
Add-Line ''

Add-Line '## Arte (sprites referenciados)'
Add-Line ''
Add-Line '| Dimensión PNG | Referencias |'
Add-Line '| :--- | ---: |'
foreach ($k in ($artStats.dims.Keys | Sort-Object)) { Add-Line ("| {0} | {1} |" -f $k, $artStats.dims[$k]) }
Add-Line ''
Add-Line '| PPU | Referencias | | FilterMode | Referencias | | Compresión (default) | Referencias |'
Add-Line '| --- | ---: | :--- | --- | ---: | :--- | --- | ---: |'
$ppus = @($artStats.ppu.Keys | Sort-Object)
$fils = @($artStats.filter.Keys | Sort-Object)
$comps = @($artStats.compression.Keys | Sort-Object)
$maxRows = [Math]::Max($ppus.Count, [Math]::Max($fils.Count, $comps.Count))
for ($i = 0; $i -lt $maxRows; $i++) {
    $a1 = ''; $a2 = ''; $b1 = ''; $b2 = ''; $c1 = ''; $c2 = ''
    if ($i -lt $ppus.Count) { $a1 = $ppus[$i]; $a2 = $artStats.ppu[$a1] }
    if ($i -lt $fils.Count) { $b1 = $fils[$i]; $b2 = $artStats.filter[$b1] }
    if ($i -lt $comps.Count) { $c1 = $comps[$i]; $c2 = $artStats.compression[$c1] }
    Add-Line ("| {0} | {1} | | {2} | {3} | | {4} | {5} |" -f $a1, $a2, $b1, $b2, $c1, $c2)
}
Add-Line ''

Add-Line '## Hallazgos (E = error de datos, W = advertencia, I = informativo)'
Add-Line ''
$byCode = $findings | Group-Object code | Sort-Object Name
Add-Line '| Código | Severidad | Cantidad |'
Add-Line '| :--- | :--- | ---: |'
foreach ($g in $byCode) {
    $sev = ($g.Group | Select-Object -First 1).sev
    Add-Line ("| {0} | {1} | {2} |" -f $g.Name, $sev, $g.Count)
}
Add-Line ''
$details = $findings | Where-Object { $_.sev -eq 'E' -or $_.sev -eq 'W' } | Sort-Object sev, code, recipe
Add-Line ("### Detalle de E y W ({0} entradas)" -f $details.Count)
Add-Line ''
Add-Line '| Sev | Código | Receta | Detalle |'
Add-Line '| :--- | :--- | :--- | :--- |'
foreach ($d in $details) {
    $det = ([string]$d.detail).Replace('|', '/')
    Add-Line ('| {0} | {1} | `{2}` | {3} |' -f $d.sev, $d.code, $d.recipe, $det)
}
Add-Line ''
Add-Line ("### Informativos (I): {0} entradas (ver JSON para el detalle)" -f $sevI)
Add-Line ''

Add-Line '## Cobertura'
Add-Line ''
if ($unusedIngredients.Count -gt 0) {
    Add-Line ("### Ingredientes sin uso en recetas ({0})" -f $unusedIngredients.Count)
    Add-Line ''
    Add-Line ('`' + ($unusedIngredients -join '`, `') + '`')
    Add-Line ''
}
if ($stationsWithoutRecipes.Count -gt 0) {
    Add-Line ("### Tipos de estación sin ninguna receta ({0})" -f $stationsWithoutRecipes.Count)
    Add-Line ''
    Add-Line ('- ' + ($stationsWithoutRecipes -join "`r`n- "))
    Add-Line ''
}
Add-Line '## Conclusión'
Add-Line ''
Add-Line ("Se auditaron {0} recetas con {1} errores de datos, {2} advertencias y {3} informativos. " -f $tot.totalRecipes, $sevE, $sevW, $sevI)
Add-Line 'Esta pasada es diagnóstica: no se corrigió ningún asset. Los errores E deben priorizarse en una tarjeta FIX de dirección; los W requieren decisión de diseño.'
Add-Line ''
Add-Line '### Límites'
Add-Line ''
Add-Line '- Sin abrir Unity (auditoría estática sobre serialización YAML).'
Add-Line '- Sin modificar recetas, ingredientes, estaciones ni sprites.'
Add-Line '- Sin commit/push.'

$mdPath = Join-Path $OutDir 'informe_auditoria_recetas.md'
[IO.File]::WriteAllText($mdPath, $sb.ToString(), (New-Object Text.UTF8Encoding($false)))

Write-Host ''
Write-Host ("OK -> {0}" -f $jsonPath)
Write-Host ("OK -> {0}" -f $mdPath)
Write-Host ("Recetas: {0} | E: {1} | W: {2} | I: {3}" -f $recipes.Count, $sevE, $sevW, $sevI)
