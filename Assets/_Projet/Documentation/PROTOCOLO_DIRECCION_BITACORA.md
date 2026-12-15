# Protocolo de dirección y bitácora para agentes

Este protocolo gobierna el trabajo de Codex, NVIDIA, Antigravity, OpenCode y cualquier otra IA sobre Villa del Chef.

## 1. Propiedad de los documentos

- El director es el único que modifica por defecto `BACKLOG_MAESTRO_ACTIVO.md` y el resumen de `COORDINACION_ACTUAL.md`. Un agente puede actualizar el estado de una tarjeta si el director/propietario lo autoriza expresamente y la autorización queda registrada en `AI_SESSION_LOG.md`.
- En trabajo paralelo, NVIDIA registra solo en `ESTADO_NVIDIA.md` y OpenCode solo en `ESTADO_OPENCODE.md`; el director consolida revisiones y estados en `AI_SESSION_LOG.md`.
- Un agente sin bitácora exclusiva asignada usa append en `AI_SESSION_LOG.md`, nunca reescritura.
- Ningún agente reescribe o elimina entradas ajenas de bitácora.
- Los documentos históricos se conservan, pero no gobiernan estados actuales si contradicen el backlog activo.

## 2. Ciclo de una tarea

1. Leer `AGENTS.md`, `DIRECCION_PROYECTO_ACTUAL.md`, `BACKLOG_MAESTRO_ACTIVO.md`, `COORDINACION_ACTUAL.md` y las últimas entradas de bitácora.
2. Elegir una tarjeta `POR_TOMAR` sin dependencia bloqueada.
3. Inspeccionar archivos y procesos; comprobar que no existe reserva vigente sobre el mismo scope.
4. Añadir entrada `RESERVA` en su bitácora exclusiva o, si no tiene una, en la central, con rutas exactas antes de escribir.
5. Reproducir el defecto o establecer baseline. Si no puede ejecutarse, registrar `NOT_RUN`.
6. Implementar el cambio mínimo dentro del scope reservado.
7. Verificar de menor a mayor: estructura, compilación, tests focales, regresión vecina, Play Mode, visual y dispositivo si aplica.
8. Añadir entrada `ENTREGA_PARA_REVISION`, liberar rutas y señalar todo límite.
9. El director o QA independiente repite la evidencia y decide `ACEPTADA`, `DEVUELTA` o `BLOQUEADA`.
10. **Continuidad por caída de IA:** si el agente original se cae o no puede cerrar, y el director/propietario lo autoriza expresamente, el agente de relevo puede actualizar el estado a `ENTREGADA_PARA_REVISION`, `ACEPTADA_TECNICA` o al estado autorizado, dejando evidencia y límites en `AI_SESSION_LOG.md`. No puede declarar `ACEPTADA` plena ni cerrar release 1.0 sin revisión del director.
11. Commit/push solo después de revisión visual y autorización expresa del propietario.

## 3. Estados y significado

| Estado | Uso |
|---|---|
| `POR_TOMAR` | Tarjeta disponible, sin reserva vigente. |
| `RESERVADA` | El agente tomó la tarea y declara rutas antes de escribir. |
| `EN_IMPLEMENTACION` | Existe trabajo en curso; las rutas continúan bloqueadas para otros agentes. |
| `ENTREGADA_PARA_REVISION` | El agente terminó su alcance, adjuntó evidencia y liberó rutas. No significa aceptada. |
| `ACEPTADA_TECNICA` | El director aceptó la evidencia técnica de una tarjeta, pero puede quedar un alcance separado pendiente (visual, dispositivo o release). No equivale a `ACEPTADA` plena. |
| `ACEPTADA` | El director verificó criterios con evidencia posterior al cambio. |
| `DEVUELTA` | Falla concreta; se indica criterio y evidencia que debe corregirse. |
| `BLOQUEADA` | Dependencia externa o decisión del propietario impide avanzar. |
| `DESCARTADA_DE_1_0` | Excluida explícitamente del alcance de 1.0 por decisión del director. |

> `ENTREGA_PARA_REVISION` se usa como nombre del acto de entrega en la bitácora; el estado canónico es `ENTREGADA_PARA_REVISION`.

Quedan prohibidos como estado final aislado: `LISTO`, `COMPLETO`, `100%`, `FUNCIONA` o `VERIFICADO` sin contexto de prueba.

## 4. Plantilla de reserva

```markdown
### [TASK-ID] | [AGENTE] | RESERVA | [FECHA ISO]
Objetivo: beneficio concreto para el jugador.
Baseline: rama, HEAD y estado local observado.
Fuentes: documentos y requisitos leídos.
Reserva: rutas exactas que se editarán.
Preservar: arte, GUID, saves, escenas o APIs que no deben cambiar.
Pruebas previstas: comandos, escenas, casos y capturas.
Dependencias/bloqueos: tareas o decisiones necesarias.
Commit/push: NO AUTORIZADO.
```

## 5. Plantilla de entrega

```markdown
### [TASK-ID] | [AGENTE] | ENTREGA_PARA_REVISION | [FECHA ISO]
Cambio: comportamiento implementado y causa raíz.
Archivos: rutas exactas creadas/modificadas.
Prueba estática: comando, hora, resultado y ruta del log.
Unity Edit/Play: versión, escena, pasos, PASS/FAIL/NOT_RUN.
Visual: capturas nuevas, resolución, comparación y PENDING/APPROVED/REJECTED.
Dispositivo: modelo/OS/build o NOT_RUN.
Resultado por criterio: uno por uno, sin agrupar.
Límites: qué no se probó o no forma parte del alcance.
Evidencia: rutas persistentes y hashes cuando corresponda.
Liberación: rutas liberadas o reserva que continúa.
Siguiente: dependencia concreta.
Commit/push: NO REALIZADO.
```

## 6. Plantilla de revisión del director

```markdown
### [TASK-ID] | DIRECCION/QA | REVISION | [FECHA ISO]
Baseline revisado: HEAD/worktree y archivos examinados.
Evidencia repetida: comandos, escena, dispositivo y resultados.
Criterios: PASS/FAIL/NOT_RUN por cada aceptación.
Regresiones: encontradas o no observadas dentro del alcance.
Veredicto: ACEPTADA / DEVUELTA / BLOQUEADA.
Motivo: evidencia concreta.
Backlog: cambio de estado realizado por dirección o por agente con autorización expresa registrada.
```

## 7. Reservas y concurrencia

- Solo un escritor por archivo C#, escena, prefab, `.meta`, ScriptableObject o documento de coordinación.
- Lectura y QA pueden ejecutarse en paralelo si no inician Unity sobre el mismo clon ni alteran assets.
- No cerrar Unity ajeno. Antes de detener un proceso, verificar PID propio.
- `SaveData.cs`, escenas principales, Build Settings y generadores masivos requieren reserva exclusiva.
- Si aparecen cambios externos durante una tarea, detener la escritura, registrar conflicto y pedir reasignación.
- Una tarea no puede ampliar scope silenciosamente. Se añade una nueva reserva con justificación.

## 8. Evidencia mínima por tipo

| Tipo | Evidencia obligatoria |
|---|---|
| C# / datos | diff, compilación, test focal y regresión afectada |
| UI | Play Mode, capturas desktop y 20:9, interacción real y revisión visual |
| Arte | referencia, antes/después, import settings, contacto/sombra y aprobación del propietario |
| Guardado | fixture previo, migración, antes/después, backup y corte adversarial |
| Gameplay | video o secuencia reproducible, consola y contadores de estado/transacción |
| Android | APK hash, dispositivo/OS, instalación, touch, pausa, rendimiento y save |
| Documentación | enlaces válidos, estado respaldado por evidencia y ausencia de contradicción nueva |

## 9. Reglas de fallo

- Un FAIL se conserva y genera una corrección acotada; no se borra ni se renombra a PASS.
- No repetir un comando fallido sin diagnóstico o cambio material.
- Después de dos enfoques fallidos, devolver la tarea al director con causa y alternativas.
- Si falta Unity o dispositivo, marcar `NOT_RUN`; la tarea no se acepta por inspección estática.
- Un resultado anterior no certifica código nuevo.

## 10. Cierre de cada turno de dirección

El director publica tareas aceptadas, tareas devueltas, reservas activas, evidencia nueva, riesgos, próxima tarea única por agente y decisiones que requieren al propietario. El resumen no supera lo demostrado y nunca autoriza commit/push implícitamente.

## 11. Turno único de compilación y pruebas Unity

Para evitar bloqueos de `Library`, `Temp`, Bee y Test Runner, solo puede existir un **compilador activo** sobre este clon. Los demás agentes continúan inspección o implementación en archivos no reservados y consumen la evidencia publicada cuando su scope no cambió después de esa corrida.

### 11.1 Reserva y liberación

1. Antes de compilar, añadir en `AI_SESSION_LOG.md`: `COMPILACION_UNITY | [AGENTE] | RESERVA`, hora UTC, scope y pruebas previstas.
2. Confirmar que no existe otro `Unity.exe` asociado a este proyecto. Nunca cerrar ni matar un PID ajeno.
3. Mientras Unity compila o prueba, ningún agente modifica C#, `.asmdef`, paquetes, escenas, prefabs, ScriptableObjects ni `.meta` del mismo clon.
4. Al terminar, publicar comando, duración de pared, resultado, conteos y rutas de XML/log; luego registrar `LIBERADA`.
5. La evidencia solo puede reutilizarse si no hubo cambios posteriores en el scope probado. Si cambió C# o datos relacionados, se solicita un nuevo turno; no se consulta al director para repetir evidencia todavía vigente.

### 11.2 Comandos base desde la raíz del proyecto

```powershell
git status --short
dotnet restore Assembly-CSharp.csproj --nologo
dotnet build Assembly-CSharp.csproj --no-restore --nologo
dotnet restore Assembly-CSharp-Editor.csproj --nologo
dotnet build Assembly-CSharp-Editor.csproj --no-restore --nologo
```

Test focal EditMode en Unity 6000.6.2f1. Usar rutas absolutas entre comillas, `Start-Process -Wait` y **no combinar `-runTests` con `-quit`**, porque puede cerrar el Editor antes de producir el XML:

```powershell
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe'
$project = 'D:\escritorio\juego creado\My project'
$results = "$project\Temp\editmode_focal.xml"
$log = "$project\Temp\editmode_focal.log"
$arguments = "-batchmode -nographics -projectPath `"$project`" -runTests -testPlatform EditMode -testFilter `"NAMESPACE.Fixture`" -testResults `"$results`" -logFile `"$log`""
$process = Start-Process -FilePath $unity -ArgumentList $arguments -WindowStyle Hidden -Wait -PassThru
$process.ExitCode
```

Para la suite EditMode completa, omitir `-testFilter`. Antes de relanzar, revisar el proceso exacto:

```powershell
Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" | Select-Object ProcessId, CommandLine
```

### 11.3 Esperas operativas

| Operación | Espera normal | Cuándo investigar |
|---|---:|---:|
| `git status` / inventario | 1–5 s | 15 s |
| `dotnet restore` | 1–10 s | 60 s |
| build runtime incremental | 2–15 s | 90 s |
| build Editor incremental | 2–20 s | 120 s |
| Unity EditMode focal en caliente | 25–90 s | 5 min |
| Unity EditMode con reimportación | 1–5 min | 10 min |
| Play Mode o captura automatizada | 2–10 min | según guía de la tarea |

Esperar 15 segundos antes de la primera inspección y luego consultar proceso/log cada 10–15 segundos. Superar el rango no autoriza terminar el proceso: primero comprobar avance, `error CS`, diálogos, licencia y escritura reciente del log. Solo el agente que inició el PID puede detenerlo y debe registrar el motivo.

### 11.4 Evidencia compartida

- Cada corrida usa carpeta o nombres únicos por tarea/fecha; no sobreescribe evidencia ajena.
- El XML manda sobre frases del log; registrar `total`, `passed`, `failed`, `skipped`, código de salida y versión de Unity.
- Un fallo se conserva. Después de corregir, generar otra corrida y enlazar ambas.
- Si el agente solo necesita confirmar una entrega ajena, primero revisa `AI_SESSION_LOG.md` y la carpeta QA publicada. Pide un nuevo turno de compilación solo si la evidencia falta, es anterior al cambio o no cubre su fixture.

La secuencia copiable completa, incluidos guardado de logs/XML, lectura de conteos, Play Mode y prueba manual, está en `GUIA_PRUEBAS_AGENTES_20261019.md`.

## 12. Subdelegación controlada de diseño o arte

NVIDIA puede subdelegar una tarea de diseño originalmente prevista para Antigravity cuando esa herramienta falle, no esté disponible o no alcance el estándar. La autorización no permite ampliar scope ni reemplazar originales.

1. NVIDIA registra `DELEGACION` en `ESTADO_NVIDIA.md` antes de enviar el trabajo: ID, motivo del fallo, agente receptor, prompt/brief, fuentes leídas, rutas permitidas y entregable esperado.
2. El agente delegado trabaja solo en variantes nuevas y carpeta de evidencia asignada. No modifica escenas, prefabs, C#, ScriptableObjects, `.meta` ajenos ni assets originales.
3. Para arte debe conservar prompt, herramienta/modelo o versión disponible, fecha, referencias, archivo fuente, hash y comparativa. Debe cumplir AGENTS: pixel art premium, PPU/importación correctos y prohibición de diseños planos o masivos.
4. El agente delegado no toma el turno Unity salvo tarjeta separada. NVIDIA recibe, revisa estructura/importación y publica `ENTREGA_PARA_REVISION`; no puede autoaceptar su propia delegación.
5. Dirección verifica trazabilidad y el propietario aprueba visualmente. Solo entonces se crea una tarjeta de integración con rutas exactas.
6. Si dos delegados producen alternativas, se guardan con nombres distintos; nadie sobreescribe ni fusiona hasta decisión del propietario.
7. Tras dos intentos fallidos, NVIDIA devuelve la tarjeta con evidencia y alternativas. No genera cambios masivos para “compensar”.

## 13. Registro obligatorio de cada agente en la bitácora (directiva del propietario, 2026-12-15)

Todo agente (Antigravity, Codex, Nemotron/opencode u otro) que reciba una tarjeta debe:

1. **Al empezar:** leer AGENTS.md, las últimas ~300 líneas de `AI_SESSION_LOG.md` y su tarjeta en `PLAN_LANZAMIENTO_JUGABILIDAD_2026_12.md`.
2. **Al terminar:** **agregar al final** de `AI_SESSION_LOG.md` su propia entrada. Es solo append: nunca se editan ni se borran entradas ajenas. Formato:
   `### AAAA-MM-DD — <Agente> (<modelo>): <ID tarjeta> → ENTREGADA_PARA_REVISION`
   La entrada debe traer:
   - archivos tocados;
   - qué se hizo;
   - supuestos;
   - qué quedó pendiente o no se pudo hacer;
   - tests creados.
3. **Informe veraz:** declarar como hecho algo que no se hizo es causa de rechazo inmediato.
4. **Prohibido crear informes sueltos** (`summary.txt`, `REPORT_SUMMARY.md`, etc.) en la raíz del repo o fuera de las rutas asignadas. El informe va en la bitácora.
5. **Ningún agente cambia por sí mismo el estado a ACEPTADA.** Dirección (Claude) revisa y registra la aceptación o el rechazo con los motivos.
6. **Estructura del proyecto:**
   - prohibido mover, renombrar o reorganizar carpetas, namespaces o archivos fuera del alcance de la tarjeta;
   - prohibido borrar API pública existente.
