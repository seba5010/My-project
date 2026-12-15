# Guía reproducible de pruebas para agentes

**Entorno comprobado:** Windows PowerShell, Unity `6000.6.2f1`, proyecto `D:\escritorio\juego creado\My project`.  
**Objetivo:** que NVIDIA, OpenCode u otro agente puedan compilar, probar y publicar evidencia sin depender del director.  
**Autoridad operativa:** `PROTOCOLO_DIRECCION_BITACORA.md` §11; esta guía lo vuelve copiable paso a paso.

## 1. Antes de ejecutar

1. Leer `AGENTS.md`, tarjeta activa, últimas entradas de bitácora y protocolo §11.
2. Registrar `COMPILACION_UNITY | [AGENTE] | RESERVA` con scope, hora UTC, comandos y carpeta de evidencia.
3. Confirmar que no existe otro Unity sobre este proyecto:

```powershell
Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" |
    Select-Object ProcessId, CommandLine
```

4. Si aparece un PID ajeno o no identificable, **no cerrarlo**: continuar trabajo sin Unity y registrar espera.
5. Crear una carpeta única y persistente, por ejemplo:

```powershell
$task = 'VDC-EJEMPLO-001'
$agent = 'NVIDIA'
$date = Get-Date -Format 'yyyyMMdd-HHmmss'
$evidence = "Assets/_Projet/Documentation/QA/$task/$agent/$date"
New-Item -ItemType Directory -Force -Path $evidence | Out-Null
```

## 2. Estado y compilación C#

Ejecutar desde la raíz del proyecto y guardar salida completa:

```powershell
git status --short | Tee-Object "$evidence/git-status-before.txt"

dotnet restore Assembly-CSharp.csproj --nologo 2>&1 |
    Tee-Object "$evidence/dotnet-restore-runtime.log"
dotnet build Assembly-CSharp.csproj --no-restore --nologo 2>&1 |
    Tee-Object "$evidence/dotnet-build-runtime.log"

dotnet restore Assembly-CSharp-Editor.csproj --nologo 2>&1 |
    Tee-Object "$evidence/dotnet-restore-editor.log"
dotnet build Assembly-CSharp-Editor.csproj --no-restore --nologo 2>&1 |
    Tee-Object "$evidence/dotnet-build-editor.log"
```

Registrar por cada build: código de salida, errores, advertencias y duración. Un log sin conteos no basta.

## 3. Test focal EditMode

Sustituir `NAMESPACE.Fixture` por el fixture exacto de la tarjeta. No usar `-quit` junto a `-runTests`.

```powershell
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe'
$project = 'D:\escritorio\juego creado\My project'
$run = Get-Date -Format 'yyyyMMdd-HHmmss'
$results = "$project\Temp\${task}_${run}_editmode_focal.xml"
$log = "$project\Temp\${task}_${run}_editmode_focal.log"
$arguments = "-batchmode -nographics -projectPath `"$project`" -runTests -testPlatform EditMode -testFilter `"NAMESPACE.Fixture`" -testResults `"$results`" -logFile `"$log`""

$watch = [System.Diagnostics.Stopwatch]::StartNew()
$process = Start-Process -FilePath $unity -ArgumentList $arguments -WindowStyle Hidden -Wait -PassThru
$watch.Stop()

"ExitCode=$($process.ExitCode) Seconds=$([math]::Round($watch.Elapsed.TotalSeconds,2))"
Copy-Item -LiteralPath $results -Destination "$evidence/editmode-focal.xml"
Copy-Item -LiteralPath $log -Destination "$evidence/editmode-focal.log"
```

Espera normal: `25–90 s` en caliente o `1–5 min` con reimportación. Primera inspección a los `15 s`; después cada `10–15 s`. No relanzar mientras el PID exista.

## 4. Regresión EditMode completa

Usar el mismo bloque anterior, pero retirar por completo:

```text
-testFilter "NAMESPACE.Fixture"
```

Guardar como `editmode-full.xml` y `editmode-full.log`. La corrida completa se hace después de que el focal pase; no sustituye una prueba de Play Mode o visual requerida por la tarjeta.

## 5. Test automatizado PlayMode

Solo si existen fixtures PlayMode para el alcance. Cambiar plataforma y filtro:

```powershell
$arguments = "-batchmode -nographics -projectPath `"$project`" -runTests -testPlatform PlayMode -testFilter `"NAMESPACE.Fixture`" -testResults `"$results`" -logFile `"$log`""
$process = Start-Process -FilePath $unity -ArgumentList $arguments -WindowStyle Hidden -Wait -PassThru
$process.ExitCode
```

Si no hay fixture, registrar `NOT_RUN` y ejecutar el recorrido manual definido en la tarjeta. Inspección estática nunca reemplaza Play Mode cuando el criterio exige gameplay.

## 6. Prueba funcional manual en Game View

1. Reservar el turno Unity y la carpeta de evidencia; no editar producto durante el diagnóstico.
2. Abrir la escena exacta indicada por la tarjeta, normalmente `Assets/_Projet/Scenes/02_Restaurant.unity`.
3. Limpiar Console, activar `Error Pause` solo si la guía lo pide y anotar la hora de inicio.
4. Ejecutar cada caso en orden y registrar: precondición, acciones numeradas, resultado esperado, resultado observado, `PASS/FAIL` y contador relevante.
5. Capturar Game View en `16:9` y `20:9` cuando exista UI. Usar nombres únicos: `01_estado_inicial_16x9.png`, `02_resultado_20x9.png`.
6. Para gameplay, incluir como mínimo consola exportada, save antes/después si cambia estado, y video o secuencia de capturas que demuestre la transición completa.
7. Salir de Play Mode sin guardar escenas accidentales. Registrar cualquier diálogo de importación, crash, warning nuevo o paso no ejecutado.

Una captura de Scene View no prueba gameplay. Una captura final aislada no prueba transiciones, pago único, reservas o persistencia.

## 7. Leer el resultado real

El XML manda sobre el texto optimista del log. Extraer conteos:

```powershell
[xml]$testXml = Get-Content -LiteralPath "$evidence/editmode-focal.xml"
$run = $testXml.'test-run'
[pscustomobject]@{
    Result  = $run.result
    Total   = $run.total
    Passed  = $run.passed
    Failed  = $run.failed
    Skipped = $run.skipped
}

Select-String -Path "$evidence/*.log" -Pattern 'error CS|Exception:|Crash|FAIL' |
    Set-Content "$evidence/log-errors.txt"
```

Si falta XML, el test es `NOT_RUN/INVALID`, aunque el proceso devuelva `0`. Conservar toda corrida fallida y crear nombres nuevos para la repetición.

## 8. Entrega y liberación

Publicar en la bitácora exclusiva del agente:

```markdown
### [TASK-ID] | [AGENTE] | ENTREGA_PARA_REVISION | [UTC]
Baseline/HEAD:
Archivos modificados:
Comandos exactos:
Duración y esperas:
Unity versión/PID:
Resultado focal: total/passed/failed/skipped/exit code:
Resultado regresión:
Play Mode/manual: PASS/FAIL/NOT_RUN por caso:
Visual/dispositivo:
Evidencia persistente:
Límites y riesgos:
Liberación del turno Unity y rutas:
Commit/push: NO REALIZADO.
```

Al final registrar `COMPILACION_UNITY_LIBERADA`. Otro agente reutiliza esa evidencia si su scope no cambió; no necesita volver a pedir al director que compile.

## 9. Cuándo detenerse

- Primer FAIL: conservar evidencia, diagnosticar y reportar; una tarjeta de QA no corrige producto por su cuenta.
- Dos enfoques fallidos: devolver a dirección con causa, no seguir ampliando cambios.
- Más de 5 minutos focal o 10 minutos con reimportación: inspeccionar PID y log; no matar el proceso por tiempo solamente.
- Cambio externo durante la corrida: invalidar evidencia del scope afectado y registrar conflicto.
- Arte/UI sin aprobación visual del propietario: `ENTREGA_PARA_REVISION`, nunca `ACEPTADA`.

No hay commit/push autorizado.
