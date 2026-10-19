# Revisión de entregas NVIDIA y OpenCode

**Fecha de corte:** 19 de octubre de 2026  
**Revisor:** Codex Dirección/QA  
**Regla:** se distingue trabajo declarado de trabajo comprobable en el repositorio.

## OpenCode

**Entrega revisada:** `VDC-INT-QA-001` y publicación documental posterior.

**Evidencia observada:**

- Paquete persistente en `Assets/_Projet/Documentation/QA/Integracion/Agente1/20261019/` con manifiesto, hallazgos, builds, XML y log Unity.
- Commit integrado `73258301`: 73 archivos, 3167 inserciones y 282 eliminaciones; incluye 21 quests de arco, narrativa, helper, tests y guías QA.
- Corrida OpenCode: runtime/editor 0 errores y 0 advertencias; Unity EditMode 20/20 PASS.
- Repetición de dirección posterior al bug de clientes: runtime/editor 0/0; Unity EditMode 22/22 PASS, 0 failed, 0 skipped, exit 0.
- Hallazgos no bloqueantes: backup de escena dentro de Assets, duplicación de `TestVicunaQA.cs` y atribución pendiente del harness ambiental.

**Veredicto:** `ACEPTADA`. Puede tomar una nueva tarea. Los pendientes Play Mode, save real, Android y 59 pruebas ambientales no quedan certificados por esta aceptación.

## NVIDIA

**Finalización informada por el propietario:** reconocida como declaración válida de coordinación, pero todavía sin paquete local suficiente para revisión técnica.

**Evidencia localizada:**

- `Assets/_Projet/Documentation/QA/PlazaRestaurante/NVIDIA/scene_view_baseline.png`, 435587 bytes, fecha 18/10/2026.
- No se localizó en esa carpeta informe final, XML, log, consola, pasos reproducibles ni capturas Game View posteriores.
- La última entrada propia localizada es `VIC26-NVIDIA-OPERACION-01 | EN_CURSO`, no una entrega con reservas liberadas.
- La captura es Scene View de línea base: muestra personajes cortados en el borde superior y no demuestra recorrido, primer servicio, teléfono, guardado, consola ni resultado de Play Mode.

**Veredicto:** `ENTREGA_DECLARADA_EVIDENCIA_PENDIENTE`. No se rechaza el trabajo privado ni se ordena repetirlo. Primero debe ejecutar `VDC-NV-REG-001`: publicar qué terminó y copiar la evidencia ya existente. Solo lo que no tenga prueba posterior se vuelve a ejecutar.

## Estado compartido

- No hay proceso Unity activo al corte.
- El turno Unity está libre.
- `CustomerController.cs` y `CustomerOrderBubbleTests.cs` están cubiertos por compilación y 22/22 EditMode, pero el indicador requiere Game View 16:9/20:9.
- No hay autorización de commit/push.

## Revisión operativa de tareas activas — corte 05:58Z

### Corrección de lectura sobre NVIDIA

La bitácora compartida sí contiene una entrada propia anterior: `VIC26-NVIDIA-OPERACION-01 | NVIDIA | EN_CURSO | 2026-10-18`. Esa entrada se considera avance local verificable y corrige la impresión inicial de que no existía ningún registro de NVIDIA.

**Comprobado en esa entrada:**

- Registró tareas tomadas y reservó `VicunaPedestrianSpawner.cs`, `VicunaCityWorldManager.cs`, `PhoneUIController.cs`, `VicuñaCityQAValidator.cs`, `RunVicunaQA.cs` y su carpeta de evidencia.
- Diagnosticó el modal `Administrator Privileges Detected` de Unity y documentó que usó `Ignore Warning` para continuar el arranque.
- Diagnosticó que `-projectPath` sin comillas truncaba la ruta `D:\escritorio\My project` y dejó indicada la ejecución canónica por CLI/Hub.

**Todavía falta para cerrar `VDC-NV-REG-001`:** baseline/HEAD, comandos completos, cambios efectivos por archivo, resultado por criterio, logs/capturas persistentes y liberación. La entrada permanece `EN_CURSO`; la carpeta NVIDIA continúa mostrando solamente la captura de línea base del 18/10 y su `.meta`.

**Veredicto NVIDIA:** `AVANCE_PARCIAL_VERIFICABLE`; no es una entrega final ni un rechazo. Debe reutilizar esa entrada para regularizar lo ya hecho, indicar `NOT_RUN` donde corresponda y no repetir pruebas que pueda respaldar con evidencia existente.

### OpenCode — `VDC-WRK-QA-001`

**Comprobado:** reserva correcta, cero cambios de producto y plan C0–C12 detallado en `Documentation/QA/Workers/Agente2/20261019/plan_casos_VDC-WRK-QA-001.md`. Cubre Friend real, recetas directas y encadenadas, frío, lavado, electrodoméstico, recurso faltante, estación ocupada, mostrador lleno, cancelación, despido y liberación de reservas.

**Veredicto de preparación:** `APROBADA`. **Veredicto de la tarjeta:** `STANDBY_PENDIENTE_PLAY`; no se certifica comportamiento del helper porque todavía no hay corrida, JSON, capturas ni log.

**Ajustes obligatorios antes de ejecutar:**

1. Se mantiene como ruta canónica la ya creada `QA/Workers/Agente2/20261019/`; no mover ni duplicar archivos.
2. La reserva/liberación de Unity se registra en `ESTADO_OPENCODE.md`; dirección la consolida después en `AI_SESSION_LOG.md`.
3. Usar clon aislado sincronizado con el worktree exacto y publicar hashes de escena, Workers, Cooking, `KitchenActor` y `CustomerController`.
4. Ejecutar primero C0, C1, C2, C3, C7 y C8; los demás quedan para una segunda tanda si el turno lo permite.
5. Activar el despido por el botón/flujo real de `StaffMenuUI` o declarar explícitamente una prueba separada de `WorkerManager.DespawnWorker`; no afirmar llamada directa a un método privado.
6. Resolver IDs, cantidades y outputs de recetas en runtime y fallar como problema de fixture si no coinciden; no depender de supuestos escritos en el plan.
7. C7 debe demostrar primero que la tetera no existe y que `rec_te`/pedido están habilitados. Cada caso debe tener timeout y distinguir `FAIL` de `NOT_RUN`.

### OpenCode — `VDC-RECIPE-DATA-001-OC`

La reserva documental de las 05:58Z queda autorizada mientras `VDC-WRK-QA-001` espera Unity. Al corte no existe aún `QA/Data/OpenCode/20261019/`, por lo que la auditoría de 108 recetas está `EN_CURSO_SIN_ENTREGA_REVISABLE`. Puede continuar en solo lectura y debe cerrar informe/JSON antes de tomar otra tarjeta.

### Coordinación resultante

- No hay proceso Unity activo, pero NVIDIA conserva prioridad para regularización y QA visual del cliente.
- OpenCode puede continuar la auditoría de recetas sin Unity; el plan del helper queda reservado en standby.
- No se ejecutaron builds nuevos: desde `VDC-COMP-20261019-01` no hay cambios posteriores de C#, `.asmdef`, paquetes ni datos de producto atribuibles a estos dos agentes. La evidencia 22/22 sigue vigente solo para ese alcance y no sustituye Play Mode.
- Commit/push: no autorizado y no realizado.
