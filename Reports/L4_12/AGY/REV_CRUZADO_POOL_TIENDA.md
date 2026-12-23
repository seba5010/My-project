# REV_CRUZADO_POOL_TIENDA

## Alcance
Revisión cruzada (solo bugs claros) de:
1. Pool de vapor de platos (`FoodMotionAnimator.InitSteamPuffs`) según `Reports/L4_12/AGY/FIX_POOL_FLOTANTES.md`.
2. Correcciones de tienda del teléfono / pruebas (`Reports/L4_12/AGY/QA_TIENDA_TELEFONO.md`, `Reports/L4_12/AGY/FIX_PASS102_A.md`).

Restricciones respetadas: no se ejecutó Unity; no se usaron comandos git de escritura; no se tocó arte, escenas, `SaveData`, fórmulas de precios/tiempos ni QuestSO; no se editó `Customers/CustomerController.cs`, `Workers/`, radio/música ni `AlbumUI/EscapeRouter`. No había herramienta `bash`/`git diff` disponible en esta sesión, así que la revisión se hizo leyendo el código actual y los reportes indicados.

Archivos revisados (solo los cambiados por esos trabajos + pruebas):
- `Assets/_Projet/Scripts/Cooking/FoodMotionAnimator.cs`
- `Assets/_Projet/Scripts/Cooking/KitchenActor.cs`
- `Assets/_Projet/Scripts/Cooking/ApplianceWorkstation.cs`
- `Assets/_Projet/Scripts/Core/Editor/FixPoolFlotantesEditModeTests.cs`
- `Assets/_Projet/Scripts/Core/Editor/QaTiendaTelefonoEditModeTests.cs`
- `Assets/_Projet/Scripts/Core/Editor/WorkerTaskSafetyEditModeTests.cs`
- Contexto de solo lectura para verificar contratos: `Assets/_Projet/Scripts/Cooking/DishInstance.cs`, `Assets/_Projet/Scripts/Managers/PreservationManager.cs`, `Assets/_Projet/Scripts/Phone/PhoneShopService.cs`, `Assets/_Projet/Scripts/Save/SaveManager.cs`, `Assets/_Projet/Scripts/Save/SaveData.cs`, `Assets/_Projet/Scripts/Economy/EconomyManager.cs`, `Assets/_Projet/Scripts/Inventory/InventoryManager.cs`, `Assets/_Projet/Scripts/Workers/WorkerController.cs`.

## 1) Pool de vapor (`FoodMotionAnimator`)

### Hallazgos verificados (OK)
- **Reset completo al reutilizar**: `InitSteamPuffs()` llama `ClearSteamPuffs()`, toma un puff inactivo con `TakeInactiveSteamPuff()` y reinicia estado antes de reactivarlo: nombre, `SetActive(true)`, padre (`SetParent(transform, false)`), posición local (`Vector3.zero`), escala (`Vector3.one`), sprite, `sortingOrder = 15`, color/alfa (`new Color(1,1,1,0)`), `age` escalonado, `lifetime`, `startOffset` y `horizontalPhase` (`FoodMotionAnimator.cs:397-428`). En `UpdateSteamPuffs()` además se recalculan posición, escala y alfa por progreso (`451-489`).
- **Corrutinas**: no hay corrutinas por puff. El vapor se anima en `Update()`; las corrutinas del componente (`activePopRoutine`/`activeJiggleRoutine`) son del plato, no de los puffs. No queda ninguna corrutina de puff que resetear.
- **Sin puffs visibles al apagar/guardar/entregar**: `ClearSteamPuffs()` desactiva (`SetActive(false)`) y mueve a pool inactivo (`492-502`). `SetupSteam(false)` limpia (`144-154`). `OnDisable()` limpia (`117-120`). `DishInstance` apaga vapor en `ChillDish`/`FreezeDish`/`MarkExpired` y en otros caminos que llaman `SetupSteam(false)` (verificado en `DishInstance.cs`: líneas con `SetupSteam(false)` en 191/205/247/282/292). `PreservationManager.StorePreparedDish()` destruye el GO del plato (`Destroy(dish.gameObject)`), por lo que el desactivado/destrucción también oculta/elimina los puffs hijos.
- **Sin crecimiento sin límite**: `InitSteamPuffs()` siempre limpia la lista activa y vuelve a poblarla con exactamente `steamPuffCount` (`397-428`). `TakeInactiveSteamPuff()` reutiliza y elimina de la cola inactiva; solo se crea `new GameObject` cuando no hay reutilizable (`430-442`). `ClearSteamPuffs()` solo mueve activos actuales al pool inactivo con guardia `Contains` (`492-502`). Máximo total = máximo `steamPuffCount` usado; no hay acumulación por frame ni por toggle.
- **Referencias muertas**: `TakeInactiveSteamPuff()` descarta entradas destruidas por Unity (`puff != null && puff.go != null && puff.sr != null`, `439`). `UpdateSteamPuffs()` tiene guarda defensiva (`451`).

### Bug claro corregido (mismo trabajo de pool)
- **`KitchenActor` podía dejar un `KitchenTool` huérfano oculto al destruirse el actor**: `ShowTool()` reutiliza el visual y lo parenta al ancla de la estación cuando `displayOnWorkSurface` aplica (`KitchenActor.cs:545-565`). `FinishTask()` solo lo oculta (`667-681`), y `OnDisable()` cancela la tarea. Eso está bien para pooling entre tareas, pero si el actor se destruía estando el tool parentado a una estación, `OnDestroy()` solo limpiaba `suspendedCarriers` y el GO quedaba inactivo huérfano bajo la estación (regresión respecto del `Destroy` anterior).
- **Fix mínimo aplicado** en `Assets/_Projet/Scripts/Cooking/KitchenActor.cs`: `OnDestroy()` ahora destruye el `toolVisual` (con `Destroy` en play / `DestroyImmediate` fuera de play) y limpia referencias. No cambia el comportamiento en vida del actor ni el reuso por `ShowTool/FinishTask`.

### Otros puntos revisados sin cambio
- `KitchenActor.ShowIngredientCarry/ShowTool/FinishTask`: reuso con `SetActive`, reinicio de parent/posición/escala/sprite/sorting; salida temprana de `ShowTool` conserva el sprite y evita dejar oculto un utensilio idéntico (`activeSelf` en la condición). Sin bug claro.
- `ApplianceWorkstation.ShowOutput/HideOutput/Reset`: icono reutilizado, ocultado en `Reset`, reactivado y refrescado al mostrar. Sin bug claro.
- `FixPoolFlotantesEditModeTests.cs`: cubre reuso de vapor, descarte de puff destruido, reuso de ingrediente/utensilio y reuso de icono de salida; no usa `GetInstanceID`; usa reflexión sobre miembros privados existentes (verificados por nombre en código).

## 2) Tienda del teléfono / pruebas

### Hallazgos verificados (OK)
- **Bloqueo mientras carga**: `PhoneShopService.EnsureData()` rechaza compras/operaciones si falta `SaveManager.Instance.Data`, `EconomyManager.Instance` o `InventoryManager.Instance` con `"La partida aún no termina de cargar. Intenta nuevamente."` (`PhoneShopService.cs:57-68`, usado por `ExecuteOrder`/`ExecuteCheckoutCart`/claim/etc.).
- **Desbloqueo al terminar carga, incluso sin save o corrupto**: `SaveManager.LoadOrCreateData()` termina asignando `currentSaveData` válido en rutas de memoria, archivo válido, backup válido y fallback; si no hay archivo/carga falla/corrupto crea default con `CreateDefaultSave()` (`SaveManager.cs:504-595, 1352-1380`). `CreateDefaultSave()` siempre setea `currentSaveData = new SaveData(...)`. Por tanto, al terminar la carga hay `Data` no nula y `EnsureData()` deja de bloquear por carga.
- **Cobro único**: `TryOrder` y `TryCheckoutCart` tienen guardia `purchaseInProgress` con `try/finally` (`PhoneShopService.cs:253-272, 379-397`). La UI además debouncea con `purchaseLockUntil` (`PhoneUIController.cs:99, 2367-2368`). `ExecuteOrder` valida saldo, cobra una vez (`SpendCoins`), revierte en memoria si falla entrega o guardado (`PhoneShopService.cs:293-348`).
- **Paquete pendiente no se pierde al recargar**: pedidos se guardan en `SaveData.phoneShopOrders` (`SaveData.cs:324, 579`) y la recarga los deserializa con el resto del save; la prueba `RecargaPartida_ConservaInventarioDirectoYPaquetePendiente` cubre directo + paquete pendiente + reclamo tras recarga.

### Revisión de fixes de pruebas (OK / sin bug claro)
- **`QaTiendaTelefonoEditModeTests.cs`**: el cambio de `SetAutoPropertySingleton` a `SetStaticField("_instance")` para `EconomyManager` es correcto. Verificado en código real: `EconomyManager` usa `private static EconomyManager _instance;` (`EconomyManager.cs:41-42`), mientras `InventoryManager` y `PhoneShopService` exponen `Instance { get; private set; }` (auto-property). `SaveManager` también usa `_instance` (coincide con el test). No usa `GetInstanceID`.
- **`WorkerTaskSafetyEditModeTests.cs`**: el estado `WaitingForOrderTaking` antes de `TryReserveOrderTaking` es correcto. Verificado en `WorkerController.TryReserveOrderTaking`: exige `customer.currentState == CustomerState.WaitingForOrderTaking` (`WorkerController.cs:1465-1471`). La prueba también mantiene `assignedTable` asignada. No es bug.

### Falsos positivos / no cambiados
- No encontré evidencia de doble cobro en el flujo revisado: hay guardia de servicio + debounce UI + rollback por fallo de entrega/guardado.
- No encontré un caso donde la carga termine y deje `Data` nula: todas las rutas de `LoadOrCreateData()` terminan con datos cargados o `CreateDefaultSave()`.
- `QaTiendaTelefonoEditModeTests.RecargaPartida_ConservaInventarioDirectoYPaquetePendiente` depende de que no esté activo el modo memoria de sesión (`SaveManager.InMemoryFirstSession` usa SessionState de editor y cambia SaveGame/LoadOrCreateData). No lo cambié porque no es un fallo claro del código bajo revisión y tocarlo implicaría asumir comportamiento de entorno; lo dejo como fragilidad potencial de prueba, no como bug de tienda.

## Resultado
- Cambio de código aplicado (mínimo): `KitchenActor.OnDestroy()` limpia `toolVisual` para evitar GO huérfano oculto al destruir el actor.
- No se aplicaron cambios en tienda/SaveData ni en tests de teléfono/trabajador: los fixes revisados son coherentes con el código actual.
- Pruebas Unity no ejecutadas (pendiente por el usuario).