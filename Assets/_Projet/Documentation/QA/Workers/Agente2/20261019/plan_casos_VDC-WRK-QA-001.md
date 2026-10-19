# VDC-WRK-QA-001 — Plan de casos (fase de preparación, sin Unity)

**Tarjeta:** `VDC-WRK-QA-001` — QA del ayudante real (Agente 2 — OpenCode).
**Modo:** diagnóstico Play Mode, primera pasada. **No se corrigen defectos desde esta tarjeta** (requiere tarjeta FIX nueva).
**Fecha:** 19 de octubre de 2026. **Autor:** OpenCode.
**Baseline:** HEAD `73258301` + fix `VDC-BUG-CUST-001` en worktree. Compilación base `VDC-COMP-20261019-01` (runtime/editor 0/0; EditMode 22/22).
**Estado:** PLAN REDACTADO. Ejecución pendiente de la liberación del turno Unity por NVIDIA (`VDC-BUG-CUST-001-VISUAL`).

---

## 0. Alcance y confirmaciones previas (paso 2 de la tarjeta)

1. **El ayudante es un Friend contratado real, nunca dummy/Tomas.** Evidencia de código (19-oct):
   - La contratación vive en `StaffMenuUI` / `HelperIntroDialogUI` sobre `CharacterSO` de `Resources/Characters` (filtro `selectableAsHelper`, exclusión del protagonista y del invitado-comensal activo). `HelperIntroDialogUI.ApplyHelperToRestaurant(CharacterSO, outfit)` lo aplica al restaurante y `WorkerManager.SpawnWorker(...)` instancia el `WorkerController`.
   - `RestaurantBootstrap.EnsurePlayerAvatarAndHelper` restaura el ayudante guardado (`selectedHelperCharacterID`) y **desactiva** `Worker_Tomas` / `Worker_Helper` de escena cuando no hay ayudante contratado.
   - El pool agotado nunca crea dummy ni duplica identidades (suite previa: “Exhausted Friend roster never creates a dummy or duplicate”).
   - **Verificación en ejecución (C0):** `selectedHelperCharacterID` ≠ "" y perteneciente a `Resources/Characters` con `selectableAsHelper`; `WorkerManager.activeWorkers.Count == 1`; `Worker_Tomas/Worker_Helper` inactivos; `CustomerManager.IsFriendCurrentlyCustomer(helperID) == false`.
2. **Sin cambios de producto:** esta fase y la ejecución no modificarán C#/assets/escenas/prefabs/save del producto. La evidencia escrita vive solo bajo esta carpeta + `ESTADO_OPENCODE.md`.
3. **Mobiliario disponible en `02_Restaurant`** (guía §3, auditoría 19-oct): Parrilla, Cocina, Horno, Horno Industrial, Freidora, Microondas, Fregadero (con `WashStation`), Refrigerador, Congelador, Procesador, MesaAmasado y Molino. **Ausentes:** Cafetera, Hervidor, Batidora, Juguera, Tostadora, PrensaLáctea y MarmitaDulce (los pedidos que dependan de ellos quedan bloqueados por contenido — usar para C7, p. ej. `rec_te`).
4. **Referencias de código leídas (solo lectura):** `Scripts/Workers/WorkerController.cs`, `Scripts/Workers/WorkerProductionPlanner.cs`, `Scripts/Cooking/KitchenActor.cs`, `Scripts/Cooking/ProductionContracts.cs`, `Scripts/Managers/WorkerManager.cs`, `Scripts/UI/StaffMenuUI.cs`, `Scripts/UI/HelperIntroDialogUI.cs`, `Scripts/Core/RestaurantBootstrap.cs`.

## 1. Mecánica de ejecución propuesta (a validar al tomar el turno)

Precedente verificado (sesión `vicuna2026-restaurante-turno`, 18/10): QA en **clon aislado** del proyecto con runner de Editor + runner runtime.

- Comando base del precedente: `Unity.exe -batchmode -force-d3d11 -job-worker-count 2 -projectPath <.gravitas/sessions/.../UnityUIQA> -executeMethod <Runner>.Run -logFile <log>`.
- Aislamiento de datos del jugador: marcador físico + `Application.productName` distinto + `persistentDataPath` QA (verificado en el precedente; el save real no se toca).
- El runner debe: fijar partida nueva → contratar ayudante real (C0) → montar inventario/frío por caso → provocar pedidos deterministas → esperar con tolerancias (P5 corre máx. 1 vez/segundo; pasos de preparación 0.45 s; think del worker 0.4 s) → registrar observables → capturar PNG → escribir `resultado_casos.json` → salir con código 0/1.
- **Observables por transición:** `WorkerController.currentState`, `KitchenActor.Status/IsBusy/CarriedDish`, `CookingStation.currentState/TaskOwner/currentRecipe`, `ApplianceWorkstation.State/TaskOwner/CurrentOperation`, `DishInstance.isReserved`, `Table.DinerOrderInfo.isDeliveryReserved/isServed`, `DeliveryCounter.readyDishes.Count/HasSpace()`, `InventoryManager.GetItemCount(...)`, `PreservationManager.GetColdStorageItems()` (antes/después), consola (`Debug.Log`/`LogWarning`) con marca de tiempo.
- **Anti-teletransporte:** muestrear posiciones por frame en 2–3 caminatas y comprobar movimiento continuo (paso ≤ velocidad × Δt, sin saltos > umbral).
- El fuente del runner se preservará como `.cs.txt` dentro de esta carpeta junto con el log y los PNG.
- Verificación de sincronización del clon con el worktree actual se hará **al iniciar la fase de ejecución**; si no puede sincronizarse sin ambigüedad, se consulta a dirección antes de correr (nunca se toca el producto).
- **Un solo Unity a la vez** (protocolo §11 / reglas anti-colisión). La reserva del turno se anotará en `ESTADO_OPENCODE.md` al liberar NVIDIA.

## 2. Casos

Severidad de un FAIL: **BLOQUEANTE** (rompe el servicio o pierde objetos), **ALTA** (estado inconsistente al reanudar), **MEDIA** (comportamiento errático sin pérdida), **BAJA** (cosmético/log).

### C0 — Ayudante Friend contratado (paso 2) · obligatorio
- **Setup:** clon aislado, partida nueva, `selectedHelperCharacterID == ""`.
- **Pasos:** contratar un Friend elegible con uniforme completo por el flujo real (`StaffMenuUI`/`HelperIntroDialogUI`); registrar ID, nombre y posición inicial (cocina, grid ≈ (16,4)).
- **PASS:** 1 worker activo, Friend real con outfit chef completo, excluido del pool de clientes, `Worker_Tomas/Worker_Helper` inactivos, sin excepciones.
- **FAIL:** dummy/Tomas activo como ayudante; 2 workers; outfit incompleto; excepción en consola.

### C1 — E1: receta viable directa (regresión P4) · obligatorio
- **Setup:** inventario con ingredientes completos de una receta de un solo paso (sin procesados intermedios) y estación libre requerida.
- **PASS:** P4 cocina; estación `Idle→(Preparing)→Cooking→DishReady` con `TaskOwner` worker y liberación al recoger; P2 → mostrador; P1 → mesa con `isServed` true; consumos exactos (antes/después).
- **FAIL:** no cocina habiendo estación libre e insumos; el plato no llega a la mesa; consumo ≠ esperado (BLOQUEANTE si pierde/duplica ítems).

### C2 — E2: cadena intermedia `rec_steak` · obligatorio
- **Setup:** inventario **solo** `ing_meat` + `ing_potato` (crudos); sin `ing_vacuno_asado` ni `ing_papa_asada` (inventario y frío); Parrilla presente; comensal pide `rec_steak`.
- **PASS (secuencia):** 1) P4 no cocina `rec_steak` ni consume crudos; 2) P5 produce `prep_asar_ing_potato` o `prep_asar_ing_meat` en Parrilla (worker camina, prepara); 3) P2 recoge la elaboración **al inventario** (`+ing_papa_asada` o `+ing_vacuno_asado`) sin exigir espacio de mostrador (no debe aparecer “Mesón lleno”); 4) segundo `prep_*`; 5) P4 cocina `rec_steak`; P2 → mostrador; P1 → mesa; consumos exactos en cada transacción.
- **FAIL:** cocina `rec_steak` sin procesados; procesados no van al inventario; idle con Parrilla libre e insumos presentes; duplicación de consumos (BLOQUEANTE).

### C3 — E3: retiro del almacenamiento en frío · obligatorio
- **Setup:** retirar de inventario el ingrediente X de la receta; X existe **solo** en refrigerador/congelador (`PreservationManager`, flag `isFrozen`).
- **PASS:** P5 camina a la unidad fría (**sin teletransporte**: muestreo continuo), ejecuta el retiro (contrato `RetrieveIngredient`), el inventario sube `+X` y la cadena continúa hasta servir.
- **FAIL:** retira sin caminar; no retira habiendo stock; excepción.

### C4 — E4: variante lavada `rec_sopaipillas` · deseable
- **Setup:** inventario `ing_zapallo` (crudo) + `ing_flour_con_polvo`; **sin** `ing_zapallo_lavado` (inventario y frío); Fregadero presente.
- **PASS:** P5 despacha lavado (kind `Wash`, ~3 s) en Fregadero → resultado `DishReady` → **P2b** lo recoge al inventario (`+ing_zapallo_lavado`, texto flotante “+ … · Inventario”) → P4 cocina `rec_sopaipillas` en Freidora → P2 → P1.
- **FAIL:** idle con Fregadero y zapallo crudo; lavado colgado sin recogerse (DishReady sin dueño > umbral); consumo inexacto.

### C5 — E5: elaboración en electrodoméstico · deseable
- **Setup:** receta que requiera procesados (`ing_tomate_picado` / `ing_palta_molida` / `ing_mayonesa`) con crudos en inventario y electrodoméstico correspondiente presente (Procesador).
- **PASS:** P5 usa el electrodoméstico (camina → `Preparing` → `DishReady`), P2b lo recoge al inventario y la cadena continúa.
- **FAIL:** resultado huérfano en el aparato; aparato sin usar teniendo ruta válida; consumo inexacto.

### C6 — E6: cadena larga `rec_completo_italiano` · deseable
- **Setup:** inventario `ing_bread`, `ing_vienesa`, `ing_palta`, `ing_tomate`, `ing_egg`, `ing_lemon`; Cocina + Procesador + Parrilla presentes.
- **PASS:** cadena paso a paso (cocer vienesa; picar tomate; moler palta; mayonesa) con cantidades **mínimas necesarias**; plato final servido.
- **FAIL:** elaboraciones duplicadas sin necesidad; pedido bloqueado habiendo rutas; pérdidas.

### C7 — E7: bloqueo real sin recursos · obligatorio
- **Setup:** pedido con ingrediente imposible o estación ausente (candidato determinista: `rec_te` → Hervidor no colocado).
- **PASS:** el ayudante queda idle sin gastos ni excepciones; el cliente se retira con la penalización normal; ningún ciclo de despacho repetido sin efecto; reservas limpias.
- **FAIL:** errores en consola; gastos fantasma; bucles de despacho (MALLA: revisar frecuencia de reintentos P5 ≤ 1/s y sin logs de error repetidos).

### C8 — E8: regresión general · obligatorio
- **P1/P2/P3:** entrega, recogida y limpieza igual que antes de la tarjeta.
- **Cocinado manual del jugador sin interferencias:** el jugador cocina; el worker no roba estación ni reserva.
- **Despido (`StaffMenuUI.OnDismissHelperClicked` → `DespawnWorker` → `WorkerController.OnDestroy` → `ReleaseReservations`):** con el worker cargando un plato, el plato termina en el mostrador (`AddDish` o `ForceAddOverflowDish`) o se reembolsan ingredientes si no hay mostrador; `isReserved`/`isCleaningReserved`/`isDeliveryReserved` liberados; contador de `DishInstance` antes/después consistente; sin platos colgados.
- **Sin teletransportes:** 2–3 caminatas completas muestreadas.
- **Modo construcción:** activar `BuildManager.isBuildMode` durante una caminata → la tarea aborta limpia (reservas liberadas, sin excepción).

### C9 — Estación ocupada · deseable
- **Setup:** la única estación capaz de R está ocupada por el jugador (estado ≠ `Idle` o `TaskOwner` = actor jugador). Cliente pide R.
- **PASS:** el worker no roba ni cancela la tarea del jugador (`TaskOwner` y estado inalterados durante la ocupación); espera o realiza otra tarea útil; al liberarse la estación (si el pedido sigue), cocina.
- **FAIL:** robo de estación/tarea; doble cocción; reserva duplicada (ALTA).

### C10 — Mostrador lleno · deseable
- **Setup:** llenar el mostrador hasta `HasSpace() == false`; provocar un plato listo en estación que requiere depósito y mantener pedido en espera; tener también una elaboración (`prep_*`) lista en otra estación.
- **PASS:** el plato **no** se recoge hasta que haya espacio (P2 exige counter space para platos); la **elaboración sí** se recoge (no requiere mostrador) y va al inventario; al liberarse espacio, el plato se recoge y deposita; sin pérdidas ni duplicados.
- **FAIL:** plato perdido/duplicado; errores; elaboración bloqueada indebidamente (BLOQUEANTE si pierde el plato).

### C11 — Cancelación de cliente · deseable
- **Setup:** cliente con pedido y worker reservado en camino (`DeliveryTaskRoutine`). Antes de llegar a la mesa, el cliente se retira/se cancela (estado ≠ `WaitingForFood`).
- **PASS:** al llegar, `canDeliver == false` → `ReturnDishRoutine` → el plato vuelve al mostrador (o espera espacio); log esperado: `[WorkerController] Cliente no disponible o pedido inválido al llegar a la mesa. Devolviendo plato al mostrador.`; `isDeliveryReserved` liberado; worker vuelve a `Idle`; sin plato huérfano.
- **FAIL:** plato perdido; reservas colgadas; excepción (ALTA/BLOQUEANTE).

### C12 — Plato reservado / liberación de reservas · deseable
- **Setup:** plato en mostrador con `isReserved == true` y orden con `isDeliveryReserved == true` (reservado por el worker para el comensal A); habilitar un segundo flujo de reclamo (jugador con `RequestServeTable` u otro matching) mientras la reserva está activa.
- **PASS:** ningún otro actor toma el plato reservado (`FindMatchingDish`/matching exige `!isReserved`; `RequestServeTable` exige `!dish.isReserved`); entrega única al comensal A; si la reserva se invalida (A se retira), se libera y el plato queda disponible/regresa sin quedar pegado.
- **FAIL:** doble reclamo del mismo plato; entrega a mesa equivocada; reserva pegada sin dueño (ALTA).

## 3. Criterios de aceptación de la tanda

- **Obligatorios:** C0, C1, C2, C3, C7, C8. **Deseables:** C4–C6 y C9–C12 (según mobiliario y tiempo).
- 0 excepciones en consola; 0 pérdidas/duplicaciones de inventario o platos en todos los casos ejecutados.
- PASS/FAIL **exacto por criterio** con severidad y, en caso de FAIL, personaje/estado/posición visual/archivo probable (sin corregir).

## 4. Evidencia a producir en la fase de ejecución (esta carpeta)

`resultado_casos.json` (PASS/FAIL/severidad por caso + observables), `matriz_pass_fail.md`, `capturas/` (PNG por caso: inicio, trabajando, resultado), `unity-worker-qa.log` (consola completa), `source-hashes.json` (hashes de los scripts Workers/Cooking/AI al momento de correr), fuente del runner como `.cs.txt`, y la entrada ENTREGA en `ESTADO_OPENCODE.md`.

## 5. Límites y discrepancias (para dirección)

- **Ruta de evidencia:** la tarjeta despachada indica `QA/Workers/Agente2/20261019/`; la cola maestra cita `QA/Workers/OpenCode/20261019/`. Se usa la ruta de la tarjeta; se anota para reconciliación.
- La guía E1–E8 decía “Ejecución QA en Unity: pendiente (root)”; el despacho vigente asigna la ejecución a OpenCode tras la liberación de NVIDIA.
- La guía §5 pedía registrar resultados en `AI_SESSION_LOG.md`; las reglas anti-colisión lo reservan al director → los resultados van a `ESTADO_OPENCODE.md` + esta carpeta y dirección consolida.
- Sin partidas reales: el save del propietario no se toca (clon aislado con `persistentDataPath` QA propio).
