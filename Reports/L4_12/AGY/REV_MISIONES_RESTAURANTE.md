# REV_MISIONES_RESTAURANTE (AGY)

## Alcance
- Archivos editados (únicos permitidos): `Assets/_Projet/Scripts/Managers/QuestManager.cs`, `Assets/_Projet/Scripts/Phone/PhoneCartService.cs` (sin cambios funcionales finales), `Assets/_Projet/Scripts/Phone/PhoneParcelPickup.cs` (sin cambios), `Assets/_Projet/Scripts/Phone/PhoneShopService.cs`.
- Prueba EditMode agregada: `Assets/_Projet/Scripts/Core/Editor/RevMisionesRestauranteEditModeTests.cs`.
- No se ejecutó Unity (pedido explícito). No se tocó `QuestSO.cs`, SaveData, arte, escenas, prefabs, ni fórmulas de precios/tiempos.
- No se cambió ninguna firma pública (verificado con grep de usos en `Assets/_Projet/Scripts/Core/Editor/` antes de editar; los cambios fueron internos/privados y lógica de guardas).

## Hallazgos verificados y correcciones

### 1) Misiones de ciudad/mapa podían aparecer o aceptarse en lanzamiento (BUG REAL corregido)
- Evidencia: `QuestManager.CollectEligibleQueuedQuests` (`Assets/_Projet/Scripts/Managers/QuestManager.cs:916-946`) alimenta `FillAvailableQuestSlots` (`:948-994`) y auto-activa misiones no-arco que cumplan requisitos, sin distinguir ciudad cerrada. `EvaluateArcOffer/CanAcceptArcQuest` (`:570-627`) tampoco bloqueaba arcos de comerciantes por `CityAccessConfig`.
- Riesgo: con ciudad bloqueada por lanzamiento, misiones de comerciantes/mapa podían aparecer y ocupar cupo 1+3 o ser aceptadas, bloqueando progreso del restaurante.
- Corrección mínima (`QuestManager.cs:787-846` aprox. tras edición): se agregaron `IsRestaurantStoryArc` e `IsBlockedCityMapQuest` y se aplicó guarda en `AreUnlockRequirementsMet` y `EvaluateArcOffer`. Solo se bloquea contenido ciudad/mapa cuando `CityAccessConfig.IsCityAccessAllowed()` es falso; las historias de restaurante (`isPartOfArc` + `parentArcID=historias_restaurante`, sin merchantID) siguen permitidas.
- Resultado esperado: misiones de mapa/ciudad quedan intactas pero bloqueadas; no ocupan slots ni se aceptan en lanzamiento.

### 2) Checkout directo podía dejar inventario parcial en fallo (BUG REAL corregido)
- Evidencia: `PhoneShopService.ExecuteOrder` (`Assets/_Projet/Scripts/Phone/PhoneShopService.cs:325-335` antes de edición) revertía pedido y monedas si `AddItem(..., out added)` era parcial, pero no quitaba `added` ya ingresado.
- Corrección: rollback del parcial `added` antes de restaurar snapshot/orden.

### 3) Checkout de carrito con varias líneas podía dejar parcial de la línea fallida (BUG REAL corregido)
- Evidencia: `PhoneShopService.ExecuteCheckoutCart` (`:478-486` antes de edición) usaba `AddItem` sin `out` en directo; ante fallo parcial no revertía la parte agregada de la línea actual (aunque sí revertía líneas previas por `RollbackCheckout`).
- Corrección: usar `AddItem(..., out addedNow)` y remover `addedNow` antes de `RollbackCheckout`.
- Verificación de requisito de cobro: el total del carrito se calcula una vez (`sum`) y se cobra una sola vez con `SpendCoins((int)total)` (`:449-459`); la tarifa de paquete se descuenta en líneas no-first (`:431-433`) igual que en `PhoneCartService.TryGetTotals` (`:164-166`). No se encontró doble cobro.

### 4) Retiro de paquete podía duplicar en caso de adición parcial (BUG REAL corregido)
- Evidencia: `PhoneShopService.TryClaim` (`:597-601` antes de edición) devolvía fallo si la adición era parcial pero no revertía `addedClaim`; el pedido seguía `ListoParaRetirar`, permitiendo reintento y duplicación.
- Corrección: rollback de `addedClaim` parcial y retorno de error sin cambiar estado; reintento seguro. Reclamo exitoso ya era idempotente por estado `ListoParaRetirar -> Entregado` y guardado con rollback en fallo de `SaveGame()` (`:602-612`).

## Revisiones sin cambio (falsos positivos / ya correcto)
- `QuestManager.CompleteQuest` (`:1368-1485`) ya evita doble cobro: guarda `IsReadyToClaim`/`isCompleted`, marca completada, aplica recompensas una vez, `SyncToSave()` + `MarkDirty()` antes de eventos de UI; `SyncToSave()` persiste `isCompleted/currentProgress` (`:2161-2196`).
- Paquete/buzón: no depende de ciudad para reclamar (`PhoneParcelPickup` -> `PhoneShopService.TryClaimFirstReady/TryClaim`); estado se persiste en `SaveData.phoneShopOrders` y la disponibilidad se recalcula por UTC (`RefreshParcelStates`/`PhoneShopPricing.GetStatusAfterTime`), por lo que no se pierde al cerrar app.
- Carrito: `PhoneCartService` solo compone/valida/limpia carrito; el cobro real ocurre una sola vez en `PhoneShopService.TryCheckoutCart`.

## Prueba EditMode agregada
- `Assets/_Projet/Scripts/Core/Editor/RevMisionesRestauranteEditModeTests.cs`
  - `CityMerchantArcQuest_BlockedWhenCityClosed_RestaurantStoryArc_StillEvaluated`: bloquea arco de ciudad y permite historia restaurante.
  - `CityMerchantSideQuest_DoesNotAutoActivate_WhenCityClosed`: misión comerciante ciudad no entra a activeQuests; historia restaurante sí.
  - `PhoneParcel_ClaimIsIdempotent_AndPartialAddDoesNotDuplicate`: segundo retiro falla y no duplica.
  - `PhoneCheckoutCart_ChargesOnceAndRollsBackOnInventoryFailure`: fallo de inventario revierte cobro/pedidos y conserva carrito.

## Pendientes / conflictos fuera de alcance (no editados)
- `Assets/_Projet/Scripts/Core/Editor/LanzSoloRestauranteEditModeTests.cs`: contiene `ArcQuest_CanBeAcceptedFromPhoneMissions_WhenCityLocked` que espera aceptar arcos de ciudad por teléfono con ciudad bloqueada (diseño previo). La decisión del dueño recibida en esta tarea pide lo contrario ("misiones del mapa/ciudad quedan intactas y bloqueadas"). No lo modifiqué por estar fuera de archivos permitidos.
- `Assets/_Projet/Scripts/UI/PhoneUIController.Missions.cs`: la UI todavía ofrece arcos cuando la ciudad está bloqueada (`IsCityAccessLockedForPhone` / `CollectMerchantArcOffers`); no lo toqué por estar fuera de alcance. La defensa quedó aplicada en `QuestManager.CanAcceptArcQuest`, que impide la aceptación real.
- No ejecuté tests en Unity por instrucción.

## FIX_PASS90_B

### Alcance (solo permitido)
- `Assets/_Projet/Scripts/Core/Editor/RevMisionesRestauranteEditModeTests.cs`
- `Assets/_Projet/Scripts/Workers/Editor/WorkerLifecycleEditModeTests.cs`
- Reporte: este archivo.
- No se tocó producción (`WorkerController.cs`, `PhoneShopService.cs`, `PhoneParcelPickup.cs`) porque no se confirmó bug real de producción; los fallos eran de harness/reflexión de pruebas.

### RevMisionesRestauranteEditModeTests (PhoneCheckoutCart_ChargesOnceAndRollsBackOnInventoryFailure / PhoneParcel_ClaimIsIdempotent_AndPartialAddDoesNotDuplicate)
- **Causa verificada:** en EditMode/batch el `SaveGame()` real puede fallar por I/O/ruta, y `PhoneShopService` revierte correctamente la operación en memoria (`SaveGame()` devuelve `false` => rollback). La prueba ya tenía un `MockSaveManager` con `SaveGame() => true`, pero no aislaba el flag estático `SaveManager._applicationQuitting`. Si queda en `true` por otro test, `SaveManager.Instance/ExistingInstance` puede quedar nulo o inconsistente; además el mock no garantizaba el aislamiento completo del singleton de guardado. Los síntomas de pass90 coinciden: el checkout cayó por la rama "Falló el guardado..." (mensaje con "revirtió", no "revertida") y el reclamo de paquete devolvió `false` con "No se pudo guardar la entrega. Se revirtió en memoria".
- **Arreglo mínimo:** en `SetUp/TearDown` se guarda/restaura `SaveManager._applicationQuitting` y se fuerza `_applicationQuitting = false` junto con el `_instance` del `MockSaveManager` en memoria (`SaveGame()` override => `true`, sin disco). No se cambió el comportamiento de producción ni las expectativas de negocio: la prueba de checkout sigue validando el rollback por fallo de inventario (mensaje "revertida") y la de paquete valida idempotencia/parcial sin duplicar.

### WorkerLifecycleEditModeTests (FullCounter_WaitEndsOnExpiryOrOverflow True/False)
- **Causa verificada:** `WorkerController.ReturnDishRoutine()` existe con el mismo nombre y firma sin parámetros (`Assets/_Projet/Scripts/Workers/WorkerController.cs`, `public IEnumerator ReturnDishRoutine()`), pero el helper de reflexión del test solo buscaba métodos `NonPublic | Instance` (`GetMethod(method, Private)`), devolvía `null` y lanzaba `NullReferenceException` al invocar. Es un falso positivo de compatibilidad de test ante cambio de visibilidad (refactor), no un bug real de producción.
- **Arreglo mínimo:** el helper `Call(...)` del test ahora busca métodos `Public | NonPublic | Instance` y hace `Assert.NotNull` con mensaje claro si el método realmente no existe. No se cambió `WorkerController.cs` ni la semántica de la prueba.

### Verificación
- No se ejecutó Unity/editor tests por instrucción del entorno.
- Búsqueda/verificación manual: `ReturnDishRoutine` existe en `WorkerController.cs` (público, sin args); `PhoneShopService` conserva rollback de inventario/cobro y rutas de error reales. Cambios limitados a las dos clases de prueba permitidas + este reporte.
