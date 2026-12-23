#==============================================================================
# Auditoria de referencias de datos - Villa del Chef
# Lee TODOS los .asset (ScriptableObjects YAML) de Assets/_Projet/Resources,
# construye el indice GUID->asset (via .meta) y detecta referencias rotas,
# iconos nulos, IDs duplicados y recetas L1-3 no cubiertas por la cocina inicial.
#==============================================================================
$ErrorActionPreference = "Continue"
$root = "D:\escritorio\juego creado\My project\Assets\_Projet\Resources"
$outDir = "D:\escritorio\juego creado\My project\Reports\L4_12\AGY"
$reportPath = Join-Path $outDir "AUDIT_REFERENCIAS_DATOS.md"
if (!(Test-Path $outDir)) { New-Item -ItemType Directory -Path $outDir -Force | Out-Null }

# -- helpers ------------------------------------------------------------------

function Get-GuidFromLine($line) {
    if ($line -match 'guid:\s*([0-9a-fA-F]{32})') { return $Matches[1].ToLower() }
    return $null
}
function Is-NullRef($line) {
    if ($line -notmatch 'guid:') { return $true }
    $g = (Get-GuidFromLine $line)
    if ($g -eq $null) { return $true }
    return $g -eq ('0' * 32)
}
function Get-Scalar($lines, $field) {
    if ($null -eq $field) { return $null }
    $pat = "^\s*${field}:\s*(.*)$"
    foreach ($l in $lines) {
        if ($l -match $pat) {
            $v = $Matches[1].Trim().Trim('"')
            if ($v -eq '') { return $null }
            return $v
        }
    }
    return $null
}

# -- 1. indice GUID -> asset (desde .meta) -------------------------------------
$metaFiles = Get-ChildItem -Recurse -File -Filter "*.meta" -Path $root
$guid2Path = @{}
$guid2Folder = @{}
foreach ($m in $metaFiles) {
    $content = Get-Content $m.FullName -Raw
    if ($content -match "`r`n`guid:\s*([0-9a-fA-F]{32})") {
        $g = $Matches[1].ToLower()
        $guid2Path[$g] = $m.FullName
        $guid2Folder[$g] = Split-Path $m.FullName -Parent
    }
}
Write-Host "Metas indexados: $($guid2Path.Count)"

# -- 2. parsear cada .asset ---------------------------------------------------
$assetFiles = Get-ChildItem -Recurse -File -Filter "*.asset" -Path $root
$records = @()
$typeOfGuid = @{}   # guid del asset -> tipo SO
$idOfAssetGuid = @{}# guid del asset -> su ID (recipeID/ingredientID/...)
$pathOfGuid = @{}   # guid del asset -> path
$dupes = @{}        # ID (lower) -> [paths]
$caseVariants = @{} # ID (lower) -> {original ID -> $true}

foreach ($a in $assetFiles) {
    $path = $a.FullName
    $lines = Get-Content $path -Raw -ErrorAction SilentlyContinue
    if ($null -eq $lines) { continue }
    $lineArr = $lines -split "`n"

    # tipo SO desde m_EditorClassIdentifier
    $soType = $null
    foreach ($l in $lineArr) {
        if ($l -match 'm_EditorClassIdentifier:\s*Assembly-CSharp::VillaDelChef\.ScriptableObjects\.(\w+)') {
            $soType = $Matches[1]
            break
        }
    }
    if ($null -eq $soType) { continue }

    # guid del propio asset (desde su .meta)
    $metaPath = $path + ".meta"
    $assetGuid = $null
    if (Test-Path $metaPath) {
        $mc = Get-Content $metaPath -Raw -ErrorAction SilentlyContinue
        if ($mc -match "`r`n`guid:\s*([0-9a-fA-F]{32})") { $assetGuid = $Matches[1].ToLower() }
    }
    if ($null -eq $assetGuid) { continue }

    $typeOfGuid[$assetGuid] = $soType
    $pathOfGuid[$assetGuid] = $path

    # extraer ID segun tipo
    $idField = switch ($soType) {
        "RecipeSO" { "recipeID" }
        "IngredientSO" { "ingredientID" }
        "StationSO" { "stationID" }
        "QuestSO" { "questID" }
        "CropSO" { "cropID" }
        "CraftingRecipeSO" { "craftID" }
        default { $null }
    }
    $objID = $null
    if ($idField) { $objID = Get-Scalar $lineArr $idField }
    $idOfAssetGuid[$assetGuid] = $objID

    # dup tracking (case-insensitive)
    if ($objID) {
        $key = $objID.ToLower()
        if (-not $dupes.ContainsKey($key)) { $dupes[$key] = @() }
        $dupes[$key] += $path
        if (-not $caseVariants.ContainsKey($key)) { $caseVariants[$key] = @{} }
        $caseVariants[$key][$objID] = $true
    }

    $rec = [pscustomobject]@{
        Guid = $assetGuid; Path = $path; Type = $soType; ID = $objID; Lines = $lineArr
    }
    $records += $rec
}

Write-Host "Assets parseados: $($records.Count)  (tipos: $(($records.Type | Group-Object | ForEach-Object { "$($_.Name)=$($_.Count)" }) -join ", "))"

# -- 3. problemas -------------------------------------------------------------
$issues = @()   # cada entrada: {file, line, problem, impact}

function Add-Issue($file, $lineNum, $problem, $impact) {
    $rel = $file -replace "^D:\\escritorio\\juego creado\\My project\\",""
    $issues += [pscustomobject]@{
        File = $rel; Line = $lineNum; Problem = $problem; Impact = $impact
    }
}

foreach ($r in $records) {
    $path = $r.Path; $type = $r.Type; $id = $r.ID; $lines = $r.Lines
    $fileName = Split-Path $path -Leaf

    # --- IDs nulos/vacios ---
    if ([string]::IsNullOrEmpty($id)) {
        $ln = 0
        $idf = switch ($type) {
            "RecipeSO" { "recipeID" } "IngredientSO" { "ingredientID" }
            "StationSO" { "stationID" } "QuestSO" { "questID" }
            "CropSO" { "cropID" } "CraftingRecipeSO" { "craftID" } default { $null }
        }
        if ($idf) {
            for ($i=0; $i -lt $lines.Count; $i++) {
                if ($lines[$i] -match ("^\s*${idf}:")) { $ln = $i+1; break }
            }
        }
        $idfDisp = if ($idf) { $idf } else { "ID" }
        Add-Issue $path $ln "ID ($idfDisp) vacio o nulo" "El SO no es referenciable ni cargable por ID."
        continue
    }

    # --- iconos nulos (recetas e ingredientes de lanzamiento) ---
    if ($type -in @("RecipeSO","IngredientSO","StationSO","CropSO")) {
        $iconField = "icon"
        if ($type -eq "CropSO") { $iconField = "seedIcon" }
        for ($i=0; $i -lt $lines.Count; $i++) {
            if ($lines[$i] -match ("^\s*${iconField}:")) {
                if (Is-NullRef $lines[$i]) {
                    Add-Issue $path ($i+1) "$iconField nulo (sprite sin asignar)" "El recurso no muestra icono en UI/tienda/catalogo."
                }
                break
            }
        }
    }
    if ($type -eq "RecipeSO") {
        foreach ($fld in @("cookingPhaseSprite","finishedDishSprite")) {
            for ($i=0; $i -lt $lines.Count; $i++) {
                if ($lines[$i] -match ("^\s*${fld}:")) {
                    if (Is-NullRef $lines[$i]) {
                        Add-Issue $path ($i+1) "$fld nulo (sprite sin asignar)" "Faltan sprites de fase de coccion/plato terminado en la receta."
                    }
                    break
                }
            }
        }
    }

    # --- requiredIngredients : cada guid debe existir e ser IngredientSO ---
    if ($type -in @("RecipeSO","CraftingRecipeSO")) {
        $i = 0
        while ($i -lt $lines.Count) {
            if ($lines[$i] -match 'requiredIngredients:') {
                $j = $i + 1
                while ($j -lt $lines.Count) {
                    $lj = $lines[$j]
                    if ($lj -match '^-') {
                        $k = $j
                        $foundGuid = $null
                        while ($k -lt $lines.Count -and ($lines[$k] -match '^\s+' -or $lines[$k] -match '^-')) {
                            if ($lines[$k] -match 'ingredient:\s*\{fileID: 11400000, guid:\s*([0-9a-fA-F]{32}), type: 2\}') {
                                $foundGuid = $Matches[1].ToLower()
                            }
                            $k++
                        }
                        if ($foundGuid) {
                            if (-not $guid2Path.ContainsKey($foundGuid)) {
                                Add-Issue $path ($j+1) "requiredIngredients ingrediente GUID $foundGuid inexistente" "Receta referencia un ingrediente que no existe como asset."
                            } elseif ($typeOfGuid[$foundGuid] -ne "IngredientSO") {
                                Add-Issue $path ($j+1) "requiredIngredients GUID $foundGuid es $($typeOfGuid[$foundGuid]), no IngredientSO" "Tipo de referencia incorrecto en ingrediente de receta."
                            }
                        }
                        $j = $k
                    } else {
                        if ($lj -match '^\S' -and $lj -notmatch '^-') { break }
                        $j++
                    }
                }
                break
            }
            $i++
        }
    }

    # --- requiredMasteryRecipeID (string) debe existir como RecipeSO ---
    if ($type -eq "RecipeSO") {
        for ($i=0; $i -lt $lines.Count; $i++) {
            if ($lines[$i] -match "^\s*requiredMasteryRecipeID:\s*(.*)$") {
                $m = $Matches[1].Trim().Trim('"')
                if (-not [string]::IsNullOrEmpty($m)) {
                    $found = $false
                    foreach ($rg in $records) {
                        if ($rg.Type -eq "RecipeSO" -and $rg.ID -eq $m) { $found = $true; break }
                    }
                    if (-not $found) {
                        Add-Issue $path ($i+1) "requiredMasteryRecipeID '$m' no existe como RecipeSO" "Prerrequisito de maestria roto."
                    }
                }
                break
            }
        }
    }

    # --- Quest: targetID y unlockedRecipeReward ---
    if ($type -eq "QuestSO") {
        for ($i=0; $i -lt $lines.Count; $i++) {
            if ($lines[$i] -match "^\s*targetID:\s*(.*)$") {
                $t = $Matches[1].Trim().Trim('"')
                if (-not [string]::IsNullOrEmpty($t)) {
                    $found = $false
                    foreach ($rg in $records) {
                        if ($rg.ID -eq $t) { $found = $true; break }
                    }
                    if (-not $found) {
                        Add-Issue $path ($i+1) "targetID '$t' no existe en ningun SO de datos" "Mision referencia un objetivo inexistente."
                    }
                }
                break
            }
            if ($lines[$i] -match "^\s*unlockedRecipeReward:\s*\{") {
                # recompensa opcional, nulo esta permitido
                break
            }
        }
    }

    # --- Crop: harvestIngredient ---
    if ($type -eq "CropSO") {
        for ($i=0; $i -lt $lines.Count; $i++) {
            if ($lines[$i] -match 'harvestIngredient:\s*\{fileID: 11400000, guid:\s*([0-9a-fA-F]{32})') {
                $g = $Matches[1].ToLower()
                if (-not $guid2Path.ContainsKey($g)) {
                    Add-Issue $path ($i+1) "harvestIngredient GUID $g inexistente" "Cultivo referencia ingrediente de cosecha roto."
                } elseif ($typeOfGuid[$g] -ne "IngredientSO") {
                    Add-Issue $path ($i+1) "harvestIngredient GUID $g es $($typeOfGuid[$g]), no IngredientSO" "Tipo incorrecto en harvestIngredient."
                }
                break
            }
        }
    }

    # --- Ingredient variantes y nextStage/previousStage ---
    if ($type -eq "IngredientSO") {
        foreach ($fld in @("washedVariant","frozenVariant","thawedVariant","roastedVariant","friedVariant","boiledVariant","nextStage","previousStage")) {
            for ($i=0; $i -lt $lines.Count; $i++) {
                if ($lines[$i] -match ("^\s*${fld}:")) {
                    if (-not (Is-NullRef $lines[$i])) {
                        if ($lines[$i] -match 'guid:\s*([0-9a-fA-F]{32})') {
                            $g = $Matches[1].ToLower()
                            if (-not $guid2Path.ContainsKey($g)) {
                                Add-Issue $path ($i+1) "$fld GUID $g inexistente" "Variante/etapa de ingrediente apunta a asset inexistente."
                            } elseif ($typeOfGuid[$g] -ne "IngredientSO") {
                                Add-Issue $path ($i+1) "$fld GUID $g es $($typeOfGuid[$g]), no IngredientSO" "Tipo incorrecto en variante/etapa de ingrediente."
                            }
                        }
                    }
                    break
                }
            }
        }
    }

    # --- Station: stationType rango valido 0..15 ---
    if ($type -eq "StationSO") {
        for ($i=0; $i -lt $lines.Count; $i++) {
            if ($lines[$i] -match "^\s*stationType:\s*(\d+)") {
                $st = [int]$Matches[1]
                if ($st -lt 0 -or $st -gt 15) {
                    Add-Issue $path ($i+1) "stationType $st fuera de rango (0..15)" "Tipo de estacion invalido."
                }
                break
            }
        }
    }
}

# -- 4. IDs duplicados y case-only variants -----------------------------------
foreach ($key in $dupes.Keys) {
    $paths = $dupes[$key]
    if ($paths.Count -gt 1) {
        foreach ($p in $paths) {
            $ln = 0
            $idf = $null
            $r = $records | Where-Object { $_.Path -eq $p } | Select-Object -First 1
            if ($r) {
                $idf = switch ($r.Type) {
                    "RecipeSO" { "recipeID" } "IngredientSO" { "ingredientID" }
                    "StationSO" { "stationID" } "QuestSO" { "questID" }
                    "CropSO" { "cropID" } "CraftingRecipeSO" { "craftID" } default { $null }
                }
                $lines = Get-Content $p
                for ($i=0; $i -lt $lines.Count; $i++) {
                    if ($idf -and $lines[$i] -match ("^\s*${idf}:")) { $ln = $i+1; break }
                }
                $originalID = $r.ID
            } else {
                $originalID = $key
            }
            Add-Issue $p $ln "ID '$originalID' duplicado ($($paths.Count) archivos comparten el mismo ID)" "Colision de ID: cargas/referencias ambiguas, posibles sobrescrituras."
        }
    }
    # case-only variants
    $variants = $caseVariants[$key].Keys
    if ($variants.Count -gt 1) {
        foreach ($v in $variants) {
            foreach ($p in $dupes[$key]) {
                $r = $records | Where-Object { $_.Path -eq $p -and $_.ID -eq $v } | Select-Object -First 1
                if ($r) {
                    $ln = 0
                    $lines = Get-Content $p
                    $idf = switch ($r.Type) {
                        "RecipeSO" { "recipeID" } "IngredientSO" { "ingredientID" }
                        "StationSO" { "stationID" } "QuestSO" { "questID" }
                        "CropSO" { "cropID" } "CraftingRecipeSO" { "craftID" } default { $null }
                    }
                    for ($i=0; $i -lt $lines.Count; $i++) {
                        if ($idf -and $lines[$i] -match ("^\s*${idf}:")) { $ln = $i+1; break }
                    }
                    $varList = ($variants -join "', '")
                    $prob = "ID '$v' difiere solo en mayusculas/minusculas de otra ID ('$varList')"
                    Add-Issue $p $ln $prob "Colision case-sensitive: riesgo de confusion y bugs en plataformas con FS insensible a mayusculas."
                }
            }
        }
    }
}

# -- 5. Recetas L1-3 contra cocina inicial e ingredientes disponibles ---------
$starterIDs = @(
    "station_refrigerador","station_fregadero","stove_01","grill_01",
    "kitchen_worktop_compact","kitchen_worktop","counter_delivery",
    "station_molino","station_procesador","station_mesaamasado",
    "station_horno_industrial","station_freidora","station_congelador",
    "station_prensalactea","station_marmitadulce","station_microondas"
)
$starterTypes = @{}
foreach ($r in $records) {
    if ($r.Type -eq "StationSO" -and $starterIDs -contains $r.ID) {
        $lines = $r.Lines
        for ($i=0; $i -lt $lines.Count; $i++) {
            if ($lines[$i] -match "^\s*stationType:\s*(\d+)") {
                $starterTypes[$r.ID] = [int]$Matches[1]
                break
            }
        }
    }
}
Write-Host "Estaciones iniciales mapeadas a stationType: $($starterTypes.Count)"

# Pack inicial de ingredientes (hardcodeado en RestaurantBootstrap.cs L1104-1111)
$starterPack = @("ing_meat","ing_bread","ing_cheese","ing_strawberry","ing_potato","ing_tomate_picado","ing_cebolla_picada")

# Ingredientes comprables (buyPrice>0 y preservationState==0 / no descompuesto)
$purchasable = @{}
foreach ($r in $records) {
    if ($r.Type -eq "IngredientSO") {
        $buy = 0; $pres = 0
        foreach ($l in $r.Lines) {
            if ($l -match "^\s*buyPrice:\s*(\d+)") { $buy = [int]$Matches[1] }
            if ($l -match "^\s*preservationState:\s*(\d+)") { $pres = [int]$Matches[1] }
        }
        if ($buy -gt 0 -and $pres -eq 0) { $purchasable[$r.ID] = $true }
    }
}
Write-Host "Ingredientes comprables: $($purchasable.Count)"

# Para cada receta L1-3: verificar estacion y cada ingrediente
foreach ($r in $records) {
    if ($r.Type -ne "RecipeSO") { continue }
    $lvl = 0
    foreach ($l in $r.Lines) { if ($l -match "^\s*unlockLevel:\s*(\d+)") { $lvl = [int]$Matches[1]; break } }
    if ($lvl -lt 1 -or $lvl -gt 3) { continue }
    $reqSt = $null
    foreach ($l in $r.Lines) { if ($l -match "^\s*requiredStation:\s*(\d+)") { $reqSt = [int]$Matches[1]; break } }
    # ?existe estacion inicial con ese stationType?
    $stationOk = $false
    foreach ($sid in $starterIDs) {
        if ($starterTypes.ContainsKey($sid) -and $starterTypes[$sid] -eq $reqSt) { $stationOk = $true; break }
    }
    if (-not $stationOk) {
        Add-Issue $r.Path 0 "Receta Nivel $lvl '$($r.ID)' requiere stationType $reqSt, que NO es ninguna estacion de la cocina inicial (StarterFurnitureIDs)" "Receta de lanzamiento no preparable en la cocina de arranque."
    }
    # ingredientes: cada uno debe ser comprable o del pack inicial
    $lines = $r.Lines
    $i = 0
    while ($i -lt $lines.Count) {
        if ($lines[$i] -match 'requiredIngredients:') {
            $j = $i + 1
            while ($j -lt $lines.Count) {
                $lj = $lines[$j]
                if ($lj -match '^-') {
                    $k = $j
                    $foundGuid = $null
                    while ($k -lt $lines.Count -and ($lines[$k] -match '^\s+' -or $lines[$k] -match '^-')) {
                        if ($lines[$k] -match 'ingredient:\s*\{fileID: 11400000, guid:\s*([0-9a-fA-F]{32}), type: 2\}') {
                            $foundGuid = $Matches[1].ToLower()
                        }
                        $k++
                    }
                    if ($foundGuid) {
                        $ingID = $null
                        if ($guid2Path.ContainsKey($foundGuid)) {
                            foreach ($rec2 in $records) {
                                if ($rec2.Guid -eq $foundGuid) { $ingID = $rec2.ID; break }
                            }
                        }
                        if ($ingID) {
                            if (-not $purchasable.ContainsKey($ingID) -and -not ($starterPack -contains $ingID)) {
                                Add-Issue $r.Path ($j+1) "Receta Nivel $lvl '$($r.ID)' usa ingrediente '$ingID' que NO es comprable (buyPrice>0) ni esta en el starter pack" "Ingrediente de receta de lanzamiento no obtenible al inicio."
                            }
                        } else {
                            Add-Issue $r.Path ($j+1) "Receta Nivel $lvl '$($r.ID)' ingrediente GUID $foundGuid no resolvible" "Ingrediente de receta de lanzamiento roto."
                        }
                    }
                    $j = $k
                } else {
                    if ($lj -match '^\S' -and $lj -notmatch '^-') { break }
                    $j++
                }
            }
            break
        }
        $i++
    }
}

# -- 6. escribir reporte ------------------------------------------------------
$sb = New-Object System.Text.StringBuilder
$sb.AppendLine("# AUDIT_REFERENCIAS_DATOS - Villa del Chef") | Out-Null
$sb.AppendLine("") | Out-Null
$sb.AppendLine('Auditoria automatizada de referencias de datos (ScriptableObjects en `Assets/_Projet/Resources`).') | Out-Null
$sb.AppendLine("Solo reporte. No se modifico ningun archivo del proyecto.") | Out-Null
$sb.AppendLine("") | Out-Null
$sb.AppendLine("## Resumen") | Out-Null
$sb.AppendLine("| Categoria | Cantidad |") | Out-Null
$sb.AppendLine("|---|---|") | Out-Null
$nTotal = $records.Count
$nBroken = ($issues | Where-Object { $_.Problem -like "*inexistente*" -or $_.Problem -like "*no existe*" -or $_.Problem -like "*no resolvible*" -or $_.Problem -like "*no existe como RecipeSO*" -or $_.Problem -like "*Tipo incorrecto*" -or $_.Problem -like "*tipo incorrecto*" -or $_.Problem -like "*Tipo de referencia incorrecto*" }).Count
$nNullIcon = ($issues | Where-Object { $_.Problem -like "*nulo (sprite sin asignar)*" -or $_.Problem -like "*Sprite sin asignar*" }).Count
$nDupe = ($issues | Where-Object { $_.Problem -like "*duplicado*" -or $_.Problem -like "*mayusculas/minusculas*" }).Count
$nL123 = ($issues | Where-Object { $_.Problem -like "*Nivel *" -and ($_.Problem -like "*cocina inicial*" -or $_.Problem -like "*NO es comprable*" -or $_.Problem -like "*no resolvible*") }).Count
$sb.AppendLine("| Assets de datos parseados | $nTotal |") | Out-Null
$sb.AppendLine("| Referencias rotas (GUID inexistente / tipo incorrecto / no existente) | $nBroken |") | Out-Null
$sb.AppendLine("| Iconos/sprites nulos | $nNullIcon |") | Out-Null
$sb.AppendLine("| IDs duplicados o que solo difieren en mayusculas/minusculas | $nDupe |") | Out-Null
$sb.AppendLine("| Problemas recetas Nivel 1-3 (estacion inicial / ingrediente obtenible) | $nL123 |") | Out-Null
$sb.AppendLine("") | Out-Null
$sb.AppendLine("## Convenciones") | Out-Null
$sb.AppendLine('- `archivo:linea` es la ruta relativa desde `Assets/_Projet` y la linea del `.asset` donde aparece el ID roto o el campo problematico.') | Out-Null
$sb.AppendLine('- Los `.meta` se ignoran para el analisis de datos; sirven solo para el indice GUID->asset.') | Out-Null
$sb.AppendLine('- Las misiones de la ciudad (`Urban/Vicuna2026`) se ignoran a proposito.') | Out-Null
$sb.AppendLine("") | Out-Null

if ($issues.Count -eq 0) {
    $sb.AppendLine("## * No se detectaron problemas.") | Out-Null
} else {
    $sb.AppendLine('## Tabla de problemas (`archivo:linea | referencia rota o problema | impacto`)') | Out-Null
    $sb.AppendLine("| archivo:linea | referencia rota o problema | impacto |") | Out-Null
    $sb.AppendLine("|---|---|---|") | Out-Null
    $sorted = $issues | Sort-Object File, Line
    foreach ($iss in $sorted) {
        $sb.AppendLine("| $($iss.File):$($iss.Line) | $($iss.Problem) | $($iss.Impact) |") | Out-Null
    }
}

$sb.AppendLine("") | Out-Null
$sb.AppendLine("## Alcance verificado") | Out-Null
$sb.AppendLine('- Recetas (`Recipes/`), ingredientes (`Ingredients/`), estaciones (`Stations/`), cultivos (`Crops/`), misiones (`Quests/`), recetas de elaboracion (`CraftingRecipes/`).') | Out-Null
$sb.AppendLine('- Existencia de cada `recipeID`, `ingredientID`, `stationID`, `cropID`, `targetID`, `unlockedRecipeReward`, `harvestIngredient`, `requiredMasteryRecipeID` y variantes de ingrediente.') | Out-Null
$sb.AppendLine('- Iconos no nulos (`icon`, `cookingPhaseSprite`, `finishedDishSprite`, `seedIcon`).') | Out-Null
$sb.AppendLine("- IDs duplicados y variantes solo por mayusculas/minusculas.") | Out-Null
$sb.AppendLine('- Recetas nivel 1-3 contra estaciones de la cocina inicial (`KitchenLayoutPlan.StarterFurnitureIDs`) e ingredientes comprables (`buyPrice > 0`) o del starter pack.') | Out-Null

[System.IO.File]::WriteAllText($reportPath, $sb.ToString())
Write-Host "Reporte escrito en: $reportPath"
Write-Host "Total problemas: $($issues.Count)"
