# Cierre de tareas activas — Dirección 2026-10-19

## Resultado

| Tarjeta | Estado | Evidencia principal |
|---|---:|---|
| `VDC-BUG-CUST-001` | ACEPTADA | 3 Friends × 9 frames, 16:9/20:9, focal 2/2 PASS |
| `VDC-WRK-QA-001` | ACEPTADA | Play C0/C1/C2/C3/C7/C8: 6/6 PASS, 0 errores |
| `VDC-SAVE-FIXTURE-001-OC` / `VDC-SAVE-001` | ACEPTADA | focal 11/11 y suite completa 35/35 PASS |
| `VDC-RECIPE-DATA-001-OC` | ACEPTADA | 108 recetas, 0 errores, 33 W, 31 I |

## Correcciones de producto y QA

- `CustomerController` calcula la posición con el borde inferior real del conjunto visual; el bocadillo ya no cubre la cabeza.
- La prueba de cliente mide el borde visible, no solo el pivote del root.
- La suite de save usa una categoría NUnit válida y una expectativa legacy alineada con la migración real.
- Se añadió un runner Play Mode reproducible para el ayudante, con save real desactivado, timeouts, JSON, matriz y capturas.

## Ejecución Unity reproducible

1. Calentamiento/importación: `Unity.exe -batchmode -nographics -quit -projectPath "D:\escritorio\My project" -logFile <log>`; espera máxima 240 s.
2. Worker Play: `Unity.exe -batchmode -force-d3d11 -job-worker-count 2 -projectPath "D:\escritorio\My project" -executeMethod VillaDelChef.EditorTools.WorkerAutonomyRuntimeQA.RunBatch -logFile <log>`; espera máxima 220 s; corrida final 69,3 s.
3. Cliente visual: `Unity.exe -batchmode -projectPath "D:\escritorio\My project" -executeMethod VillaDelChef.EditorTools.CustomerOrderBubbleVisualQA.RunBatch -logFile <log>`; espera máxima 180 s; salida 0.
4. EditMode focal/completo: `-runTests -testPlatform EditMode -testResults <xml>`; leer `test-run.total/passed/failed/skipped` antes de declarar PASS.

Durante Play se bloquean auto-refresh y recarga de assemblies; otros agentes escribieron documentación dentro de `Assets` y esa actividad invalidó dos intentos previos al forzar recompilación. El runner libera ambos bloqueos al salir y copia la evidencia a `Assets` solo fuera de Play.

## Evidencia

- Clientes: `Assets/_Projet/Documentation/QA/Customers/Codex/20261019/VisualBubble/`.
- Worker: `Assets/_Projet/Documentation/QA/Workers/Codex/20261019/Runtime/`.
- Save: `Assets/_Projet/Documentation/QA/Save/OpenCode/20261019/` + XML/logs en `Temp/`.
- Recetas: `Assets/_Projet/Documentation/QA/Data/OpenCode/20261019/`.

## Validación final

- Unity EditMode completo: **35/35 PASS**, 0 fallos, 0 omitidos; `Temp/final_editmode_20261019.xml`.
- Build `Assembly-CSharp.csproj`: 0 advertencias, 0 errores.
- Build `Assembly-CSharp-Editor.csproj`: 0 advertencias, 0 errores.
- Metas Unity: 10.784 GUID únicos, 0 duplicados.
- `git diff --check`: PASS después de normalizar el único espacio final detectado.
- Unity Editor activo al cierre: 0 procesos ligados a `-projectPath`.

## Estado NVIDIA

Confirmado: NVIDIA quizá revisó algo en su conversación, pero no lo publicó localmente. Estado conservado: **revisión informada, evidencia aún no visible**. No se atribuyen archivos, PASS ni cierre sin evidencia verificable en el workspace.

No se realizó commit ni push.
