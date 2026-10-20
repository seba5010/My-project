# Cierre técnico de tareas disponibles y alcance urbano 1.0

**Fecha:** 20 de octubre de 2026  
**Agente:** Codex  
**Commit/push:** no ejecutado

## Resultado

- `VDC-ORD-012-OC`: ranking del helper corregido para priorizar tickets accionables por paciencia relativa, mayor espera y desempate estable; rechaza órdenes servidas, reservadas, saliendo o sin cliente válido.
- `VDC-ORD-013-OC`: la carga primaria y desde backup inicia con el restaurante cerrado en memoria; no reescribe un save vigente al cargar y `SaveData` no incorpora tickets de servicio runtime.
- `VDC-NAR-QA-001`: los diez tests automatizados de comerciantes pasan. La guía P1–P9 incluye interacción y presentación visual, por lo que queda `ENTREGADA_PARA_REVISION` hasta inspección humana.
- `VDC-CITY-001`: por orden del propietario, la versión 1.0 muestra solo plaza y restaurante. La ciudad amplia y los 45 POI se conservan como expansión futura, sin borrar assets.

## Configuración urbana

- `VicunaCityWorldManager.plazaOnly` queda activo por defecto.
- `RestaurantBootstrap` fuerza `plazaOnly=true` y `build45POIMap=false` al crear el manager.
- No se reconstruyó ni sobrescribió `02_Restaurant.unity`.
- No se borraron escenas, assets urbanos ni investigación geográfica.

## Validación Unity

Comando:

```powershell
Unity.exe -batchmode -nographics -projectPath "D:\escritorio\My project" -runTests -testPlatform EditMode -testFilter "VillaDelChef.EditorTests.SaveMigrationEditModeTests;VillaDelChef.EditorTests.WorkerOrderPriorityEditModeTests;VillaDelChef.EditorTests.MerchantNarrativeEditModeTests;VillaDelChef.EditorTests.UrbanReleaseScopeEditModeTests" -testResults "D:\escritorio\My project\Logs\AvailableTasks_Final2.xml" -logFile "D:\escritorio\My project\Logs\AvailableTasks_Final2.log"
```

- PID: `12516`.
- Inicio: `2026-10-20T13:42:15.1958308-03:00`.
- Espera: `82,3 s`, incluida pausa adicional de `2 s` antes de leer XML/log.
- Resultado: `29/29 PASS`, `0 FAIL`, `0 SKIP`.
- Evidencia: `Logs/AvailableTasks_Final2.xml` y `Logs/AvailableTasks_Final2.log`.

## Pendientes que no deben declararse cerrados

- Recorrido visual P1–P9 de narrativa con capturas.
- Play Mode de plaza → entrada → restaurante y verificación de corredores/colliders.
- `VDC-SAVE-002`: corte físico durante escritura, almacenamiento lleno y pausa/reanudación en plataforma objetivo.
- `VDC-ORD-007-OC`: queda desbloqueada, no implementada en este lote.
- Cualquier tarea que dependa de G1/G2, dispositivo Android, aprobación artística o evidencia privada de otro agente.
