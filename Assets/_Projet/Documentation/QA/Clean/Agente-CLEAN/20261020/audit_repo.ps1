# VDC-CLEAN-001 / VDC-CLEAN-AUDIT-001-OC
# Auditoria de solo lectura: git status, artefactos, .meta y GUIDs.
# No borra, mueve, renombra ni hace stage/commit. Escribe solo en $OutDir.
#
# Uso reproducible desde la raiz del proyecto:
#   powershell -NoProfile -ExecutionPolicy Bypass -File "Assets\_Projet\Documentation\QA\Clean\Agente-CLEAN\20261020\audit_repo.ps1"

[CmdletBinding()]
param(
    [string]$ProjectRoot = (Get-Location).Path,
    [string]$OutDir = ''
)

if ([string]::IsNullOrWhiteSpace($OutDir)) {
    $OutDir = Split-Path -Parent $PSCommandPath
}

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
trap {
    Write-Host ("AUDIT_ERROR line={0} text={1} message={2}" -f $_.InvocationInfo.ScriptLineNumber, $_.InvocationInfo.Line.Trim(), $_.Exception.Message)
    throw
}
$script:Utf8 = New-Object System.Text.UTF8Encoding($false)
$script:Root = (Resolve-Path -LiteralPath $ProjectRoot).Path
$script:Assets = Join-Path $script:Root 'Assets'
$script:Sep = [System.IO.Path]::DirectorySeparatorChar

function Write-Utf8 {
    param([string]$Path, [string]$Text)
    [System.IO.File]::WriteAllText($Path, $Text, $script:Utf8)
}

function Get-RelPath {
    param([string]$FullName)
    $prefix = $script:Root.TrimEnd('\', '/') + [System.IO.Path]::DirectorySeparatorChar
    if ($FullName.StartsWith($prefix, [System.StringComparison]::OrdinalIgnoreCase)) {
        return $FullName.Substring($prefix.Length).Replace('\', '/')
    }
    return $FullName.Replace('\', '/')
}

function Invoke-Git {
    param([string[]]$GitArgs)
    $previous = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    $lines = & git -C $script:Root @GitArgs 2>&1
    $code = $LASTEXITCODE
    $ErrorActionPreference = $previous
    return [pscustomobject]@{ ExitCode = $code; Lines = @($lines | ForEach-Object { [string]$_ }) }
}

function Test-UnityIgnoredPath {
    param([string]$RelativePath)
    # Unity ignora archivos/carpetas ocultas, terminadas en ~ y llamadas cvs.
    foreach ($segment in ($RelativePath -split '/')) {
        if ([string]::IsNullOrWhiteSpace($segment)) { continue }
        if ($segment.StartsWith('.')) { return $true }
        if ($segment.EndsWith('~')) { return $true }
        if ($segment -ieq 'cvs') { return $true }
    }
    return $false
}

function Get-TempKind {
    param([string]$RelativePath)
    $name = [System.IO.Path]::GetFileName($RelativePath)
    if ($name -like '*.bak' -or $name -like '*.bak.meta') { return 'backup .bak' }
    if ($name -like '*.tmp' -or $name -eq '.tmp') { return 'temporal .tmp' }
    if ($name -like '~$*') { return 'bloqueo Office ~$' }
    if ($name -like '*.orig') { return 'parche .orig' }
    if ($name -like '*.rej') { return 'parche .rej' }
    if ($name -like '*snippet*') { return 'fragmento de codigo (snippet)' }
    if ($name -like '*.log') { return 'log' }
    if ($name -in @('Thumbs.db', '.DS_Store', 'desktop.ini')) { return 'basura de sistema operativo' }
    if ($name -like '*.stackdump') { return 'volcado de crash' }
    if ($name -like '*.pidb' -or $name -like '*.userprefs') { return 'cache de IDE/Unity' }
    return $null
}

New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

# ---------------------------------------------------------------------------
# 1. Estado de Git
# ---------------------------------------------------------------------------
$statusShort = Invoke-Git @('status', '--short', '--untracked-files=all')
$statusIgnored = Invoke-Git @('status', '--porcelain=v1', '--ignored=matching', '--untracked-files=all')
$diffStat = Invoke-Git @('diff', '--stat')
$diffCheck = Invoke-Git @('diff', '--check')
$diffCachedStat = Invoke-Git @('diff', '--cached', '--stat')
$headInfo = Invoke-Git @('log', '-1', '--format=%H%x09%ci%x09%s')
$branch = Invoke-Git @('rev-parse', '--abbrev-ref', 'HEAD')
$upstream = Invoke-Git @('rev-list', '--left-right', '--count', 'HEAD...@{upstream}')

Write-Utf8 (Join-Path $OutDir 'git_status_short.txt') (($statusShort.Lines -join "`n") + "`n")
Write-Utf8 (Join-Path $OutDir 'git_diff_stat.txt') (($diffStat.Lines -join "`n") + "`n")
Write-Utf8 (Join-Path $OutDir 'git_diff_check.txt') (($diffCheck.Lines -join "`n") + "`n")
Write-Utf8 (Join-Path $OutDir 'git_diff_cached_stat.txt') (($diffCachedStat.Lines -join "`n") + "`n")
Write-Utf8 (Join-Path $OutDir 'git_status_ignored.txt') (($statusIgnored.Lines -join "`n") + "`n")

$statusEntries = @()
foreach ($line in $statusShort.Lines) {
    if ([string]::IsNullOrWhiteSpace($line)) { continue }
    $statusEntries += [pscustomobject]@{
        codigo = $line.Substring(0, 2)
        ruta   = $line.Substring(3).Trim('"')
    }
}

$ignoredEntries = @()
foreach ($line in $statusIgnored.Lines) {
    if ($line -match '^!! (.+)$') {
        $ignoredEntries += $Matches[1].Trim('"')
    }
}

# Cambios consolidados en HEAD (el worktree ya estaba limpio al auditar).
$headChanges = @()
$nameStatus = Invoke-Git @('show', '--name-status', '--format=', 'HEAD')
foreach ($line in $nameStatus.Lines) {
    if ([string]::IsNullOrWhiteSpace($line)) { continue }
    $parts = $line -split "`t"
    if ($parts.Count -ge 3 -and $parts[0].StartsWith('R')) {
        $headChanges += [pscustomobject]@{ estado = $parts[0]; ruta = $parts[1]; rutaDestino = $parts[2] }
    } elseif ($parts.Count -ge 2) {
        $headChanges += [pscustomobject]@{ estado = $parts[0]; ruta = $parts[1]; rutaDestino = $null }
    }
}

# ---------------------------------------------------------------------------
# 2. Inventario del Arbol de Assets
# ---------------------------------------------------------------------------
$allItems = @(Get-ChildItem -LiteralPath $script:Assets -Recurse -Force -ErrorAction SilentlyContinue)
$assetsRootInfo = Get-Item -LiteralPath $script:Assets
$assetDirs = @($allItems | Where-Object { $_.PSIsContainer })
$assetFiles = @($allItems | Where-Object { -not $_.PSIsContainer })
$metaFiles = @($assetFiles | Where-Object { $_.Name -like '*.meta' })
$contentFiles = @($assetFiles | Where-Object { $_.Name -notlike '*.meta' })

$tracked = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)
$trackedResult = Invoke-Git @('ls-files')
foreach ($t in $trackedResult.Lines) { if ($t) { [void]$tracked.Add($t.Replace('\', '/')) } }

# 2a. .meta faltantes (archivos y carpetas no ignorados por Unity)
$missingMeta = New-Object System.Collections.Generic.List[object]
foreach ($item in $allItems) {
    if ($item.Name -like '*.meta') { continue }
    $rel = Get-RelPath $item.FullName
    if (Test-UnityIgnoredPath $rel) { continue }
    $metaPath = "$($item.FullName).meta"
    if (-not (Test-Path -LiteralPath $metaPath)) {
        $missingMeta.Add([pscustomobject]@{
            ruta = $rel
            tipo = if ($item.PSIsContainer) { 'carpeta' } else { 'archivo' }
            trackeado = $tracked.Contains($rel)
        })
    }
}

# 2b. .meta huerfanos (su asset ya no existe)
$orphanMeta = New-Object System.Collections.Generic.List[object]
foreach ($meta in $metaFiles) {
    $target = $meta.FullName.Substring(0, $meta.FullName.Length - 5)
    if (-not (Test-Path -LiteralPath $target)) {
        $orphanMeta.Add([pscustomobject]@{
            meta = (Get-RelPath $meta.FullName)
            assetEsperado = (Get-RelPath $target)
        })
    }
}

# 2c. GUIDs: formato, duplicados exactos
$guidRecords = New-Object System.Collections.Generic.List[object]
$invalidGuid = New-Object System.Collections.Generic.List[object]
foreach ($meta in $metaFiles) {
    $text = [System.IO.File]::ReadAllText($meta.FullName)
    $match = [regex]::Match($text, '(?m)^\uFEFF?guid:\s*([0-9a-fA-F]{32})\s*$')
    if (-not $match.Success) {
        $invalidGuid.Add([pscustomobject]@{ meta = (Get-RelPath $meta.FullName); motivo = 'sin linea guid de 32 hex' })
        continue
    }
    $guidRecords.Add([pscustomobject]@{
        guid = $match.Groups[1].Value.ToLowerInvariant()
        meta = (Get-RelPath $meta.FullName)
    })
}
$duplicateGuids = @(
    $guidRecords | Group-Object guid | Where-Object { $_.Count -gt 1 } |
    ForEach-Object {
        [pscustomobject]@{
            guid = $_.Name
            cantidad = $_.Count
            metas = @($_.Group | ForEach-Object { $_.meta })
        }
    }
)

# 2d. Artefactos temporales dentro de Assets
$tempArtifacts = New-Object System.Collections.Generic.List[object]
foreach ($file in $contentFiles) {
    $rel = Get-RelPath $file.FullName
    $kind = Get-TempKind $rel
    if ($null -ne $kind) {
        $tempArtifacts.Add([pscustomobject]@{
            ruta = $rel
            tipo = $kind
            bytes = $file.Length
            trackeado = $tracked.Contains($rel)
            ultimaEscritura = $file.LastWriteTime.ToString('yyyy-MM-dd HH:mm:ss')
        })
    }
}

# 2e. Nombres duplicados y duplicados exactos por SHA256 (foco TestVicuna)
$vicunaFiles = @($contentFiles | Where-Object { $_.Name -match 'TestVicuna|VicunaValidation' })
$vicunaHashes = @()
foreach ($f in $vicunaFiles) {
    $vicunaHashes += [pscustomobject]@{
        ruta = (Get-RelPath $f.FullName)
        bytes = $f.Length
        sha256 = (Get-FileHash -LiteralPath $f.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    }
}
$vicunaExactDupes = @(
    $vicunaHashes | Group-Object sha256 | Where-Object { $_.Count -gt 1 } |
    ForEach-Object {
        [pscustomobject]@{
            sha256 = $_.Name
            archivos = @($_.Group | ForEach-Object { $_.ruta })
        }
    }
)
$vicunaSameName = @(
    $vicunaHashes | Group-Object { [System.IO.Path]::GetFileName($_.ruta) } | Where-Object { $_.Count -gt 1 } |
    ForEach-Object {
        [pscustomobject]@{
            nombre = $_.Name
            archivos = @($_.Group | ForEach-Object { $_.ruta })
            hashesDistintos = (@($_.Group | Select-Object -ExpandProperty sha256 -Unique).Count -gt 1)
        }
    }
)

# ---------------------------------------------------------------------------
# 3. Clasificacion de rutas (para CSV)
# ---------------------------------------------------------------------------
function Get-Classification {
    param([string]$Path, [string]$Estado)

    $p = $Path.Replace('\', '/')
    $leaf = [System.IO.Path]::GetFileName($p)

    if ($Estado -eq 'D') {
        if ($leaf -like '~$*') { return @('temporal accidental', 'backup/archivo temporal', 'Bajo', 'Borrado ya confirmado en HEAD; era bloqueo de Office') }
        return @('borrado intencional', 'producto/datos', 'Medio', 'Borrado consolidado en HEAD; verificar que no se requiera restaurar')
    }
    if ($leaf -like '*.meta') { return @('soporte .meta', 'soporte de asset', 'Bajo', 'Acompana al asset; no clasificar por separado') }
    if ($p -like 'Assets/_Recovery/*') { return @('recuperacion', 'temporal accidental', 'Medio', 'Escena de recuperacion de crash de Unity') }
    if ($leaf -like '*.bak') { return @('backup/generado', 'backup', 'Medio', 'Respaldo de escena; comparar con original antes de archivar') }
    if ($leaf -like '*snippet*') { return @('temporal accidental', 'temporal', 'Bajo', 'Fragmento pegado de CustomerController; no compila ni se usa') }
    if ($p -like 'QA/*') { return @('QA durable', 'documentacion QA', 'Bajo', 'Evidencia en raiz QA/ en vez de Documentation/QA/') }
    if ($p -like 'Assets/_Projet/Documentation/QA/*') { return @('QA durable', 'documentacion QA', 'Bajo', 'Evidencia QA; conservar') }
    if ($p -like 'Assets/_Projet/Documentation/*') { return @('documentacion', 'documentacion', 'Bajo', 'Documento del proyecto') }
    if ($p -like 'Assets/_Projet/Scripts/*' -or $p -like 'Assets/_Projet/Editor/*' -or $p -like 'Assets/_Projet/Validation/*') {
        if ($leaf -match 'TestVicuna|VicunaValidation|VicunaQA') { return @('QA durable (arnes de prueba)', 'QA temporal', 'Medio', 'Arnes de validacion de Vicuna; candidato a archivo tras revision') }
        return @('producto C#/editor', 'producto', 'Bajo', 'Codigo o herramienta de editor del juego')
    }
    if ($p -like 'Assets/_Projet/Scenes/TestVicuna*' -or $p -like 'Assets/_Projet/Scenes/VicunaTestScene*' -or $p -like 'Assets/_Projet/Scenes/Testing/*') {
        return @('QA durable (escena de prueba)', 'QA temporal', 'Medio', 'Escena de prueba/validacion, no flujo principal')
    }
    if ($p -like 'Assets/_Projet/Scenes/*') { return @('producto/escena', 'producto', 'Alto', 'Escena principal del juego') }
    if ($p -like 'Assets/_Drop/*') { return @('asset de entrada / paquete', 'asset nuevo', 'Bajo', 'Zona de intercambio _Drop; no es producto final') }
    if ($p -like 'Assets/esenario/*') { return @('arte nuevo mal ubicado', 'arte/asset nuevo', 'Medio', 'Panoramas fuera de Assets/_Projet; requiere decision del propietario') }
    if ($p -eq 'Assets/VicunaQAReport.txt') { return @('QA generado en raiz de Assets', 'QA temporal', 'Bajo', 'Reporte de validacion suelto en Assets/') }
    if ($p -like 'Assets/Resources/*') { return @('generado por paquete (IAP)', 'configuracion generada', 'Bajo', 'BillingMode.json generado por Unity IAP') }
    if ($p -like 'Assets/Settings/Build Profiles/*') { return @('configuracion de build (Unity 6)', 'configuracion', 'Bajo', 'Build Profiles de Unity 6; revisar nombres y commit') }
    if ($p -like 'Assets/*') { return @('asset de proyecto', 'producto', 'Medio', 'Revisar ubicacion/uso') }
    if ($p -like 'ProjectSettings/*') { return @('configuracion del proyecto', 'configuracion', 'Alto', 'Ajuste de Player/Build/calidad; revisar con direccion') }
    if ($p -like 'Packages/*') { return @('configuracion del proyecto', 'configuracion', 'Alto', 'Manifiesto/lock de paquetes; revisar con direccion') }
    if ($p -match '\.(csproj|slnx|sln)$') { return @('generado por IDE/Unity', 'generado', 'Bajo', 'Archivo de proyecto generado; ya ignorado por .gitignore si no esta trackeado') }
    if ($p -match '\.(log|txt)$') { return @('log/temporal de sesion', 'temporal', 'Bajo', 'Salida de pruebas o consola en raiz') }
    if ($p -match '\.(md|docx|json|csv)$') { return @('documentacion', 'documentacion', 'Bajo', 'Documento de trabajo en raiz') }
    if ($p -match '\.(png|jpg|jpeg|wav|mp3)$') { return @('arte/asset de sesion', 'arte/asset nuevo', 'Medio', 'Imagen o audio suelto en raiz; revisar autoria') }
    if ($p -match '\.cs$') { return @('temporal accidental (script suelto)', 'temporal', 'Bajo', 'Script fuera de Assets/ no lo compila Unity') }
    return @('desconocido', 'desconocido', 'Alto', 'Requiere revision del propietario')
}

function Get-Action {
    param([string]$Clasificacion)
    switch -Regex ($Clasificacion) {
        '^producto' { return 'Conservar' }
        '^documentacion$' { return 'Conservar' }
        '^QA durable$' { return 'Conservar; evaluar mover a Documentation/QA tras autorizacion' }
        '^QA durable \(' { return 'Conservar; archivar tras autorizacion si no se reutiliza' }
        '^arte nuevo mal ubicado' { return 'Requiere revision del propietario; proponer mover a Assets/_Projet/Art' }
        '^asset de entrada' { return 'Conservar en _Drop; no promover sin revision' }
        '^configuracion' { return 'Conservar' }
        '^soporte' { return 'Conservar junto al asset' }
        '^borrado intencional' { return 'Conservar decision; documentar en el informe' }
        '^recuperacion' { return 'Archivar fuera de Assets tras autorizacion' }
        '^backup' { return 'Archivar fuera de Assets tras autorizacion y diff' }
        '^temporal' { return 'Archivar fuera de Assets / borrar solo tras autorizacion' }
        '^log' { return 'Archivar fuera de Assets / borrar solo tras autorizacion' }
        '^generado' { return 'Ignorar en Git; no borrar' }
        '^generado por paquete' { return 'Conservar (generado por paquete)' }
        default { return 'Requiere revision del propietario' }
    }
}

# Filas: cambios de HEAD + artefactos conocidos fuera de HEAD
$inventory = New-Object System.Collections.Generic.List[object]
$seen = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)

# Entradas reales del git status final (incluye trabajo concurrente de otros agentes)
foreach ($entry in $statusEntries) {
    $code = $entry.codigo.Trim()
    $estado = if ($code -eq '??') { 'A' } elseif ($code.Length -gt 0) { $code.Substring(0, 1) } else { '?' }
    $key = "STATUS|$($entry.ruta)|$code"
    if (-not $seen.Add($key)) { continue }
    $c = Get-Classification -Path $entry.ruta -Estado $estado
    $inventory.Add([pscustomobject]@{
        ruta = $entry.ruta
        origen = 'git status final'
        estado_git = $code
        clasificacion = $c[0]
        categoria = $c[1]
        accion_propuesta = Get-Action $c[0]
        riesgo = $c[2]
        notas = $c[3]
    })
}

foreach ($change in $headChanges) {
    $path = if ($change.rutaDestino) { $change.rutaDestino } else { $change.ruta }
    $key = "$($change.estado)|$path"
    if (-not $seen.Add($key)) { continue }
    $c = Get-Classification -Path $path -Estado $change.estado
    $inventory.Add([pscustomobject]@{
        ruta = $path
        origen = 'HEAD b4a370d4'
        estado_git = $change.estado
        clasificacion = $c[0]
        categoria = $c[1]
        accion_propuesta = Get-Action $c[0]
        riesgo = $c[2]
        notas = $c[3]
    })
}

$knownExtra = @(
    'Assets/_Projet/Scripts/Customers/CustomerController_snippet.txt',
    'Assets/_Projet/Scenes/02_Restaurant.unity.bak',
    'Assets/_Recovery/0.unity',
    'Assets/Resources/BillingMode.json',
    'Assets/Settings/Build Profiles/iOS.asset',
    'Assets/Settings/Build Profiles/villa chef .exe.asset',
    'Assets/VicunaQAReport.txt',
    'Assets/esenario/esenario.png',
    'Assets/esenario/ecenario lado derecho.png',
    'Assets/esenario/esenario_panorama_seamless.png',
    'QA/Story40/OpenCode/20261019/cuaderno_resenas_memoria.md',
    'QA/Story40/OpenCode/20261019/implementacion_servicio_narrativo.md',
    'QA/Story40/OpenCode/20261019/integracion_40_episodios.md',
    'QA/Story40/OpenCode/20261019/integracion_customercontroller.md',
    'QA/Story40/OpenCode/20261019/mecanicas_complementarias.md',
    'QA/Story40/OpenCode/20261019/ui_pizarra_burbuja.md',
    'TestVicunaValidation.cs',
    'RunVicunaValidation.cs',
    'Assets/_Projet/TestVicunaQA.cs',
    'Assets/_Projet/Scripts/Validation/TestVicunaQA.cs',
    'Assets/_Projet/Scripts/Validation/TestVicunaQARunner.cs',
    'Assets/_Projet/Validation/Editor/TestVicunaCity.cs',
    'Assets/_Projet/Editor/TestVicunaCitySetup.cs',
    'Assets/_Projet/Editor/RunVicunaQA.cs',
    'Assets/_Projet/Editor/SetupVicunaTestScene.cs',
    'Assets/_Projet/Scenes/TestVicunaQA.unity',
    'Assets/_Projet/Scenes/Testing/TestVicunaQA.unity',
    'Assets/_Projet/Scenes/TestVicunaCity.unity',
    'Assets/_Projet/Scenes/VicunaTestScene.unity',
    'Assets/_Projet/Scenes/04_Vicuna_Documentacion.unity',
    'Assets/_Drop/Villa_del_Chef_40_Historias_y_Recetas',
    'Assets/_Drop/Villa_del_Chef_40_Historias_Recetas_Git_Actualizado_2026.zip',
    'Assets/_Drop/Villa_del_Chef_Vicuna_2026_Complemento_Ciudad_Unity.zip'
)
foreach ($path in $knownExtra) {
    if (-not (Test-Path -LiteralPath (Join-Path $script:Root $path))) {
        # Las entradas ausentes se registran igual para dejar constancia.
        $estado = 'AUSENTE'
    } else {
        $estado = if (Test-Path -LiteralPath (Join-Path $script:Root "$path.meta")) { 'M' } else { '?' }
        if ($tracked.Contains($path)) { $estado = 'TRACKED' }
    }
    $key = "EXTRA|$path"
    if (-not $seen.Add($key)) { continue }
    $c = Get-Classification -Path $path -Estado 'A'
    $inventory.Add([pscustomobject]@{
        ruta = $path
        origen = 'hallazgo dirigido'
        estado_git = $estado
        clasificacion = $c[0]
        categoria = $c[1]
        accion_propuesta = Get-Action $c[0]
        riesgo = $c[2]
        notas = $c[3]
    })
}

# Artefactos temporales detectados por patron, aunque no esten en la lista dirigida
foreach ($t in $tempArtifacts) {
    $key = "TEMP|$($t.ruta)"
    if (-not $seen.Add($key)) { continue }
    $c = Get-Classification -Path $t.ruta -Estado 'A'
    $inventory.Add([pscustomobject]@{
        ruta = $t.ruta
        origen = 'patron temporal'
        estado_git = if ($t.trackeado) { 'TRACKED' } else { 'IGNORADO/UNTRACKED' }
        clasificacion = $c[0]
        categoria = $c[1]
        accion_propuesta = Get-Action $c[0]
        riesgo = $c[2]
        notas = "$($c[3]); tipo=$($t.tipo); bytes=$($t.bytes)"
    })
}

$inventory | Sort-Object ruta | Export-Csv -LiteralPath (Join-Path $OutDir 'inventario_git_status.csv') -NoTypeInformation -Encoding UTF8

# ---------------------------------------------------------------------------
# 4. Conteos y JSON
# ---------------------------------------------------------------------------
$byClassification = @(
    $inventory | Group-Object clasificacion | Sort-Object Count -Descending |
    ForEach-Object { [pscustomobject]@{ clasificacion = $_.Name; cantidad = $_.Count } }
)
$byStatus = @(
    $inventory | Group-Object estado_git | Sort-Object Count -Descending |
    ForEach-Object { [pscustomobject]@{ estado = $_.Name; cantidad = $_.Count } }
)
$byTopIgnored = @(
    $ignoredEntries | ForEach-Object { ($_ -split '/')[0] } | Group-Object | Sort-Object Count -Descending |
    ForEach-Object { [pscustomobject]@{ topLevel = $_.Name; cantidad = $_.Count } }
)

$dupMetaCount = 0
foreach ($d in $duplicateGuids) { $dupMetaCount += @($d.metas).Count }

$nDiffStat = @($diffStat.Lines | Where-Object { $_ }).Count
$nDiffCheck = @($diffCheck.Lines | Where-Object { $_ }).Count
$nDiffCached = @($diffCachedStat.Lines | Where-Object { $_ }).Count

$result = [pscustomobject]@{
    generadoUtc = [DateTime]::UtcNow.ToString('yyyy-MM-ddTHH:mm:ssZ')
    proyecto = $script:Root
    git = [pscustomobject]@{
        rama = ($branch.Lines -join '')
        head = ($headInfo.Lines -join '')
        aheadBehind = ($upstream.Lines -join '')
        statusShortLineas = $statusEntries.Count
        diffStatLineas = $nDiffStat
        diffCheckLineas = $nDiffCheck
        diffCachedStatLineas = $nDiffCached
        worktreeLimpio = ($statusEntries.Count -eq 0)
        ignoradosTotal = $ignoredEntries.Count
        ignoradosPorTopLevel = $byTopIgnored
    }
    conteos = [pscustomobject]@{
        archivosAssets = $contentFiles.Count
        carpetasAssets = $assetDirs.Count
        metas = $metaFiles.Count
        metaFaltantes = $missingMeta.Count
        metaHuerfanos = $orphanMeta.Count
        guidsLeidos = $guidRecords.Count
        guidsInvalidos = $invalidGuid.Count
        guidsDuplicadosGrupos = $duplicateGuids.Count
        guidsDuplicadosMetas = $dupMetaCount
        temporalesDetectados = $tempArtifacts.Count
        testVicunaArchivos = $vicunaFiles.Count
        testVicunaDuplicadosExactos = $vicunaExactDupes.Count
    }
    metaFaltantes = $missingMeta.ToArray()
    metaHuerfanos = $orphanMeta.ToArray()
    guidsInvalidos = $invalidGuid.ToArray()
    guidsDuplicados = @($duplicateGuids)
    temporales = $tempArtifacts.ToArray()
    testVicuna = [pscustomobject]@{
        archivos = @($vicunaHashes)
        duplicadosExactos = @($vicunaExactDupes)
        mismosNombres = @($vicunaSameName)
    }
    inventario = [pscustomobject]@{
        filas = $inventory.Count
        porClasificacion = $byClassification
        porEstado = $byStatus
    }
    gitStatus = @($statusEntries)
    gitIgnoradosAssets = @($ignoredEntries | Where-Object { $_ -like 'Assets/*' })
}

$json = $result | ConvertTo-Json -Depth 10
Write-Utf8 (Join-Path $OutDir 'verificacion_metas.json') $json

# Resumen legible para consola
Write-Output "HEAD: $($result.git.head)"
Write-Output "git status: $($statusEntries.Count) entradas; diff --check: $($result.git.diffCheckLineas) lineas"
Write-Output "Assets: $($contentFiles.Count) archivos, $($assetDirs.Count) carpetas, $($metaFiles.Count) metas"
Write-Output "Meta faltantes: $($missingMeta.Count); huerfanos: $($orphanMeta.Count); GUID duplicados: $($duplicateGuids.Count) grupos; invalidos: $($invalidGuid.Count)"
Write-Output "Temporales: $($tempArtifacts.Count); TestVicuna archivos: $($vicunaFiles.Count), duplicados exactos: $($vicunaExactDupes.Count)"
Write-Output "CSV filas: $($inventory.Count)"
