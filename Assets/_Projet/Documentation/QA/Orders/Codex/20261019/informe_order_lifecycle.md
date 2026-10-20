# VDC-ORD-002 / 003 / 004 / 009 — cierre técnico

**Fecha:** 2026-10-19  
**Responsable de integración y revisión:** Codex  
**Resultado:** ACEPTADA TÉCNICA — lifecycle 9/9 PASS, proyección/estados 9/9 PASS y EditMode global 76/76 PASS.

## Cambios verificados

- `CustomerController` emite una sola orden por aparición de pool, usa un `CustomerSessionId` nuevo por aparición, reinicia paciencia/estado transitorio y procesa timeout una sola vez con tiempo escalado.
- `Table` conserva una suborden por cliente, rechaza platos incorrectos o redirecciones a otro comensal, hace idempotente la entrega y elimina tickets al cancelar la reserva.
- `OrderBoardService` es una proyección reconstruible: su clave usa sesión de cliente + receta, refresca paciencia desde el cliente y deriva estados desde la suborden de mesa sin persistir referencias en save.
- Servicio y cancelación son terminales; no vuelven a `Pending`. El servicio no duplica listeners al reactivarse y limpia el singleton al destruirse.
- La integración concurrente de Story40 se reparó sin inventar contenido: el modelo ahora refleja que `qa_key`, `priority`, `design_deps` y `content_safety` viven dentro de `gameplay`. La tabla canónica contiene 5 P0, 25 P1 y 10 P2.

## Cobertura focal

| Suite | Casos | Resultado |
|---|---:|---|
| `OrderLifecycleEditModeTests` | orden única, evento único, pausa/timeout, plato incorrecto, destinatario exacto, recetas iguales, grupo de cuatro, pool y commit idempotente | 9/9 PASS |
| `OrderBoardServiceEditModeTests` | identidad, duplicado, dos clientes/una receta, urgencia, cancelación, pool, éxito idempotente, estados derivados y listener único | 9/9 PASS |
| `StoryEpisodeServiceEditModeTests` | carga de 40 historias, recetas, migración, prioridades, actos e índices | 15/15 PASS |
| Suite EditMode completa | teléfono, save, clientes, historias, comandas y regresiones existentes | 76/76 PASS |

## Comandos y esperas reproducibles

1. Confirmar que no haya otro Editor ligado al proyecto:

   `Get-CimInstance Win32_Process -Filter "Name = 'Unity.exe'" | Where-Object { $_.CommandLine -like '*D:\escritorio\My project*' }`

2. Ejecutar lifecycle focal:

   `& 'C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe' -batchmode -nographics -projectPath 'D:\escritorio\My project' -runTests -testPlatform EditMode -testFilter 'VillaDelChef.EditorTests.OrderLifecycleEditModeTests' -testResults 'D:\escritorio\My project\Logs\OrderLifecycle_results5.xml' -logFile 'D:\escritorio\My project\Logs\OrderLifecycle_unity5.log'`

3. Ejecutar pizarra/estados focal:

   `& 'C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe' -batchmode -nographics -projectPath 'D:\escritorio\My project' -runTests -testPlatform EditMode -testFilter 'VillaDelChef.EditorTests.OrderBoardServiceEditModeTests' -testResults 'D:\escritorio\My project\Logs\OrderBoard_results6.xml' -logFile 'D:\escritorio\My project\Logs\OrderBoard_unity6.log'`

4. Ejecutar global quitando `-testFilter` y usando `Logs/EditMode_orders_phase_final.xml`.

5. El proceso se desacopla de PowerShell. Esperar el PID hasta 220 s y después 2 s antes de leer XML:

   `$p = Get-CimInstance Win32_Process -Filter "Name = 'Unity.exe'" | Where-Object { $_.CommandLine -like '*D:\escritorio\My project*' }; if ($p) { Wait-Process -Id $p.ProcessId -Timeout 220 }; Start-Sleep -Seconds 2`

**Tiempos observados:** lanzamiento ≈2,4 s; lifecycle focal ≈29 s; pizarra final ≈22,3 s; Story40 ≈22,4 s; global final ≈17,9 s. No relanzar Unity mientras el PID siga vivo.

## Evidencia y límites

- `Logs/OrderLifecycle_results5.xml` y `Logs/OrderLifecycle_unity5.log` — 9/9 PASS.
- `Logs/OrderBoard_results6.xml` y `Logs/OrderBoard_unity6.log` — 9/9 PASS.
- `Logs/StoryEpisode_results2.xml` y `Logs/StoryEpisode_unity2.log` — 15/15 PASS.
- `Logs/EditMode_orders_phase_final.xml` y `Logs/EditMode_orders_phase_final.log` — 76/76 PASS.
- Builds runtime/editor: 0 errores. Runtime conserva 5 advertencias preexistentes del lote concurrente; no bloquean estas tarjetas y no se ocultaron.
- Este cierre es técnico/EditMode. QA Play visual, responsive 540×960/1600×900 y flujo real de 10 servicios siguen bajo `VDC-ORD-010`, `VDC-ORD-011` y `VDC-ORD-016`.
- No se realizó commit ni push.
