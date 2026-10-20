# VDC-COOK-001 / VDC-SERVICE-001 / VDC-PARTY-001 / VDC-ORD-011 — cierre técnico

**Fecha:** 2026-10-19  
**Responsable:** Codex  
**Veredicto:** PASS técnico — cocina 6/6, servicio/grupos 10/10, Play real 6/6 y global EditMode 92/92.

## Correcciones

- `Table.ReserveForParty` rechaza reservas insuficientes sin ocupar sillas ni mutar la mesa.
- `Table.CancelPartyReservation` elimina atómicamente los tickets del grupo, libera sillas y nunca convierte una mesa sucia/en limpieza a `Available`.
- `CustomerPartyController` cuenta cada miembro servido una sola vez, hace idempotente el abandono y limpia la reserva antes de ordenar la salida.
- `CustomerController` permite un solo commit de pago por aparición de pool.
- `CookingStation` y `Table` destruyen visuales de forma segura tanto en Play como en herramientas EditMode.

## Evidencia

| Suite | Cobertura | Resultado |
|---|---|---|
| `CookingTransactionEditModeTests` | 10 ciclos estación→plato, consumo exacto, commit duplicado, cambio de stock, plato único, pickup exclusivo y capacidad de mostrador | 6/6 PASS |
| `RestaurantServicePartyEditModeTests` | reserva atómica, servido idempotente, cancelación, mesa sucia, limpieza, pago único, 100 ciclos grupos 1–4 y 10 servicios | 10/10 PASS |
| `WorkerAutonomyRuntimeQA` | escena `02_Restaurant`, Friend `alex`, cocina directa, cadena intermedia, refrigeración, pedido imposible y devolución de plato | 6/6 PASS, 0 errores |
| EditMode global | regresión completa vigente | 92/92 PASS |

El run Play posterior a los cambios observó movimiento máximo de 0,490 unidades/frame. C1 completó `rec_queque_chocolate` con consumo exacto, mesón y entrega; C2 produjo dos elaboraciones intermedias y sirvió `rec_steak`.

## Comandos

- Cocina focal: `Unity.exe -batchmode -nographics -projectPath "D:\escritorio\My project" -runTests -testPlatform EditMode -testFilter VillaDelChef.EditorTests.CookingTransactionEditModeTests -testResults "D:\escritorio\My project\Logs\CookingTxn_results2.xml" -logFile "D:\escritorio\My project\Logs\CookingTxn_unity2.log"`
- Servicio/grupos focal: usar el mismo comando con filtro `VillaDelChef.EditorTests.RestaurantServicePartyEditModeTests` y `Logs/ServiceParty_results3.xml`.
- Play real: `Unity.exe -batchmode -force-d3d11 -job-worker-count 2 -projectPath "D:\escritorio\My project" -executeMethod VillaDelChef.EditorTools.WorkerAutonomyRuntimeQA.RunBatch -logFile "D:\escritorio\My project\Logs\WorkerAutonomy_revalidation.log"`
- Global: quitar `-testFilter` y escribir `Logs/EditMode_cook_service_party_final.xml`.

Esperar el PID de Unity hasta 220 s y 2 s extra antes de leer resultados. Tiempos observados: cocina ≈21,4 s; servicio/grupos ≈23,0 s; Play ≈82,7 s; global ≈19,7 s.

## Límite pendiente

No se declara validación visual de `CookStationUI`, giros/scroll ni capturas 540×960/1600×900. Esa evidencia se integra con `VDC-ORD-005`, `VDC-ORD-010`, `VDC-UI-001` y `VDC-ORD-016`; no invalida los contratos transaccionales aquí aceptados.

No se realizó commit ni push.
