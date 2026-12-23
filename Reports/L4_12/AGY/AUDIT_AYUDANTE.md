# Auditoría del Ayudante (SOLO LECTURA)

- **Proyecto**: Villa del Chef (`D:\escritorio\juego creado\My project`)
- **Fecha**: 2026-12-21
- **Alcance**: contratación (`helperContracted`, `WorkerManager`), selección del personaje del elenco (regla 4.5), `WorkerController` (tomar orden, servir, limpiar, reservas, `ReleaseReservations`), políticas (`workerPolicies` / `workerBlockReasons`) y guardado/carga del ayudante.
- **Método**: inspección estática de código, escenas y assets. **No se ejecutó Unity**, no se compiló, no se corrió ningún test y **no se modificó código, escenas ni assets**. Este informe es el único archivo escrito.
- **Continuidad**: la revisión previa de este mismo informe cubría H01–H16. Esta revisión los revalida contra el código actual y agrega H17–H22.
- **Estado de la revisión**: completo sobre los archivos listados al final.

---

## 1. Resumen ejecutivo

| ID | Severidad | Tema | Ubicación principal |
| :--- | :--- | :--- | :--- |
| H01 | **Alta** | Ayudante perdido al cargar por ID no canónico o uniforme inválido | `RestaurantBootstrap.cs:857-865` |
| H02 | Media | Doble fuente de verdad de contratación: `helperContracted` vs `selectedHelperCharacterID` | `Chapter04_HelperFriend.cs:67,89-108,203-223` |
| H03 | Media | El servicio real del ayudante nunca progresa el capítulo (y suma tiempo sin ayudante) | `ChapterEventBridge.cs:112`, `Chapter04_HelperFriend.cs:147-168` |
| H04 | Media | Cambio de ayudante reutiliza el worker sin actualizar identidad → política y nombre huérfanos | `HelperIntroDialogUI.cs:504-539` |
| H05 | Baja | Entradas fantasma en `activeWorkers` → excepción al contratar y ayudante que no aparece | `WorkerManager.cs:104-107` |
| H06 | Media | `ReturnDishRoutine` en bucle infinito sin mostrador; NullReference si el mostrador se destruye al caminar | `WorkerController.cs:1198-1229` |
| H07 | Media | Sin `try/finally` en corrutinas de tarea: una excepción deja al ayudante trabado y la reserva huérfana | `WorkerController.cs:1397-1455` |
| H08 | Media | `StopCoroutine` del padre no detiene `WalkToRoutine` hija → caminatas concurrentes y limpieza huérfana | `WorkerController.cs:1319-1351,1403` |
| H09 | Baja | `OnLoadGame` se suscribe tarde y nunca reconcilia al ayudante con la partida | `WorkerManager.cs:33-36,184-192` |
| H10 | Media (latente) | `Worker_Tomas` (dummy visual) puede convivir con el ayudante real; bloque de sanidad inoperante | `RestaurantBootstrap.cs:868-894` |
| H11 | Media | Comparación cruda de identidad en restauración de comensales (case-sensitive) | `CustomerManager.cs:147-148` |
| H12 | Baja | Reactivar el GameObject del ayudante lo congela (corrutina y estado no se reinician) | `WorkerController.cs:191-199,267-290` |
| H13 | Baja | `workerBlockReasons` se serializa pero nunca se escribe | `WorkerController.cs:126-138` |
| H14 | Baja | Rama de limpieza abandona la reserva sin liberar la flag | `WorkerController.cs:1273-1281` |
| H15 | Baja | Clave de política por nombre de asset y fallback silencioso | `OrderBoardUI.cs:572`, `WorkerManager.cs:168-179` |
| H16 | Baja | Log repetido de bloqueo crítico cada 0,4 s | `WorkerController.cs:126-138,376-396` |
| H17 | Media | **No existe ningún `WorkerPolicySO`**: la UI y la persistencia de políticas están muertas | `OrderBoardUI.cs:579-583`, `WorkerManager.cs:168-179` |
| H18 | Media | Los pesos de política no gobiernan la prioridad; 4 campos nunca se leen | `WorkerController.cs:428-620` |
| H19 | Media | La invitación del ayudante puede volver a contratar/reemplazar si ya hay uno | `HelperIntroDialogUI.cs:109-120,150-180,252-299` |
| H20 | Media | Mise en place consume ingredientes antes de que la tarea se reserve con éxito | `WorkerController.cs:775-779,803-807` |
| H21 | Baja | La tarjeta del ayudante muestra "Desconocido" al tomar comanda | `OrderBoardUI.cs:752-768` |
| H22 | Baja | `activeTaskRoutine = StartCoroutine(...)` puede resucitar un handle ya terminado | `WorkerController.cs:460,548,562` |

**Recuento**: 1 Alta · 11 Media · 10 Baja. Ningún hallazgo fue confirmado ejecutando el juego.

---

## 2. Hallazgos detallados

### H01 · Ayudante perdido al cargar por ID no canónico o uniforme inválido
- **Severidad**: Alta
- **Ubicación**: `Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs:857-865`
- **Colaboran**: `Assets/_Projet/Scripts/UI/HelperIntroDialogUI.cs:490-499`, `Assets/_Projet/Scripts/UI/StaffMenuUI.cs:218-237`, `Assets/_Projet/Scripts/Managers/CustomerManager.cs:147-148,377-391`, `Assets/_Projet/Scripts/Save/SaveData.cs:299`

**Evidencia**
```csharp
// RestaurantBootstrap.cs:857-864
if (!string.IsNullOrEmpty(save.selectedHelperCharacterID))
{
    CharacterSO helperSO = Resources.Load<CharacterSO>($"Characters/{save.selectedHelperCharacterID}");
    if (helperSO != null)
    {
        UI.HelperIntroDialogUI.ApplyHelperToRestaurant(helperSO, save.helperChefOutfit);
```
`Resources.Load` exige el nombre exacto del asset y distingue mayúsculas. En cambio `StaffMenuUI.ResolveCurrentHelper()` (`StaffMenuUI.cs:223-235`) resuelve explícitamente partidas antiguas con diferencias de mayúsculas o con el **nombre del asset** en vez del `characterID`.

Segundo disparador, misma consecuencia: `ApplyHelperToRestaurant` aborta en silencio si el uniforme guardado no está completo para el personaje (`HelperIntroDialogUI.cs:494-499`). `helperChefOutfit` puede quedar inválido por un save antiguo o por un cambio posterior de assets; la UI de personal solo valida al cambiar el uniforme, no al cargar.

**Escenario**
1. Partida antigua o migrada con `selectedHelperCharacterID = "Dafne"` (asset) o con distinta capitalización.
2. Al cargar `02_Restaurant`, `Resources.Load("Characters/Dafne")` devuelve `null` y no se instancia ningún `WorkerController`.
3. `StaffMenuUI` sí muestra al ayudante como asignado (usa fallback), pero no lo instancia.
4. Además `CustomerManager.GetEligibleFriends()` excluye al ayudante comparando el ID crudo con `characterID` (`OrdinalIgnoreCase`): con un nombre de asset el filtro no coincide y ese amigo puede entrar como comensal. `RestoreWaitingDiners` compara con `==` (H11), aún más estricto.
5. Variante: `selectedHelperCharacterID` resuelve bien, pero `helperChefOutfit` no está completo → `ApplyHelperToRestaurant` retorna sin spawnear y el save sigue diciendo "contratado".

**Impacto**: el ayudante desaparece de la cocina al cargar; posible doble identidad (ayudante también como cliente); estado del save inconsistente con la escena.
**Verificación sugerida**: cargar un save con ID no canónico y otro con uniforme inválido, y comparar la resolución de `RestaurantBootstrap` vs `StaffMenuUI`.

---

### H02 · Dos fuentes de verdad para la contratación
- **Severidad**: Media
- **Ubicación**: `Assets/_Projet/Scripts/Narrative/Chapters/Chapter04_HelperFriend.cs:67,89-108,203-223`
- **Colaboran**: `Assets/_Projet/Scripts/Narrative/ChapterGameEvents.cs:92-93`, `Assets/_Projet/Scripts/UI/HelperIntroDialogUI.cs:284-294,467-478`, `Assets/_Projet/Scripts/UI/StaffMenuUI.cs:428-436`, `Assets/_Projet/Scripts/Save/SaveData_Chapters.cs:69`, `Assets/_Projet/Scripts/Save/SaveData.cs:299`

**Evidencia**
- El spawn real depende exclusivamente de `SaveData.selectedHelperCharacterID` (`RestaurantBootstrap.cs:857`, `HelperIntroDialogUI.cs:490-539`, `StaffMenuUI.cs:268,431`).
- El capítulo 4 lee/usa otro flag: `helperContracted = save.helperContracted;` (`Chapter04_HelperFriend.cs:67`).
- Ese flag solo se escribe en `OnMerchantHired` (`Chapter04_HelperFriend.cs:102`), pero `ChapterGameEvents.TriggerMerchantHired` **no tiene ningún llamador** en el proyecto (`ChapterGameEvents.cs:93`).
- `HireHelper` (`Chapter04_HelperFriend.cs:203-223`) tampoco persiste nada: solo llama a `CheckCH04Progress()`, que escribe el save únicamente si cambia `ch04Unlocked` (`174-196`), y agrega a `helperHistory` un `merchantID` del dominio `CustomerSO`, no el `characterID` del elenco.
- El diálogo real de contratación guarda `selectedHelperCharacterID` pero nunca toca `helperContracted` (`HelperIntroDialogUI.cs:284-292,467-475`).

**Escenario**: el jugador contrata por el diálogo/`StaffMenu` → hay ayudante en cocina, pero el capítulo 4 lo considera no contratado (0 % del 20 % de progreso). A la inversa, marcar `helperContracted` no instancia nada: al cargar no aparece ningún ayudante.
**Impacto**: estado narrativo y progreso inconsistentes con la realidad; imposible desbloquear CH04 por la vía real.
**Verificación sugerida**: contar llamadas a `TriggerMerchantHired`/`HireHelper` y comparar con las escrituras de `helperContracted`.

---

### H03 · El servicio del ayudante nunca progresa el capítulo
- **Severidad**: Media
- **Ubicación**: `Assets/_Projet/Scripts/Narrative/ChapterEventBridge.cs:107-120` (línea 112)
- **Colaboran**: `Assets/_Projet/Scripts/Narrative/Chapters/Chapter04_HelperFriend.cs:23,147-159,165-168,241-255`

**Evidencia**
```csharp
// ChapterEventBridge.cs:112
ChapterGameEvents.TriggerOrderServed(data, false);   // wasHelper siempre false
```
```csharp
// Chapter04_HelperFriend.cs:147-152
private void OnOrderServed(CustomerSO customer, bool wasHelper)
{
    if (wasHelper && currentHelper != null)   // currentHelper nunca se asigna
```
- `currentHelper` solo aparece en su declaración (`Chapter04_HelperFriend.cs:23`) y en `GetCurrentHelper()` (`229`); no hay ninguna asignación en el proyecto.
- `OnGameMinuteChanged` suma `helperServiceTime += 1f` **aunque no exista ayudante** (`165-169`), y `GetProgress` lo usa para hasta 30 % del progreso (`241-255`).

**Escenario**: el ayudante sirve 100 pedidos → `helperOrdersServed` sigue en 0 y CH04 no avanza. A la vez, una partida sin ayudante acumula `helperServiceTime` y puede mostrar progreso de capítulo 4 sin haber contratado a nadie.
**Impacto**: métricas, desbloqueo y porcentaje de capítulo incorrectos.
**Verificación sugerida**: buscar asignaciones de `currentHelper` y llamadas a `TriggerOrderServed` con `wasHelper = true`.

---

### H04 · Cambio de ayudante reutiliza el worker con identidad vieja
- **Severidad**: Media
- **Ubicación**: `Assets/_Projet/Scripts/UI/HelperIntroDialogUI.cs:504-539`
- **Colaboran**: `Assets/_Projet/Scripts/UI/StaffMenuUI.cs:426-443`, `Assets/_Projet/Scripts/UI/OrderBoardUI.cs:566-575,693-750`, `Assets/_Projet/Scripts/Managers/WorkerManager.cs:150-163`, `Assets/_Projet/Scripts/Customers/CustomerController.cs:2392-2401`, `Assets/_Projet/Scripts/UI/PhoneUIController.Apps.cs:268-317`

**Evidencia**
```csharp
// HelperIntroDialogUI.cs:507-512
if (WorkerManager.Instance.activeWorkers.Count > 0)
{
    var worker = WorkerManager.Instance.activeWorkers[0];
    var app = worker.GetComponent<CharacterAppearanceController>();
    if (app == null) app = worker.gameObject.AddComponent<CharacterAppearanceController>();
    app.ApplyCharacter(helperCharacter, outfit);
}
```
Solo se reemplaza la apariencia. No se actualiza `worker.workerData`, ni `workerID`, ni `workerName` (el `WorkerSO` solo se crea en la rama `else`, `517-530`). Sin embargo:
- `OrderBoardUI.OnWorkerPolicyChanged` guarda la política con `worker.workerData.workerID` (`OrderBoardUI.cs:570-573`).
- `WorkerManager.ApplySavedPolicy` la recupera por ese mismo ID (`WorkerManager.cs:155`).
- `WorkerCardUI` muestra `workerData.workerName` (`OrderBoardUI.cs:702`) y `CustomerController.ConfirmOrderTaken` usa ese nombre para el aviso flotante (`CustomerController.cs:2396`).

**Escenario**: contratar a A, fijar política "Limpiar" en la pizarra, luego relevar a B desde `StaffMenuUI.OnConfirmSelectionClicked` (`StaffMenuUI.cs:426-443`). B hereda la política y el `worker_A` del objeto; el dropdown la vuelve a guardar bajo `worker_A`. Al recargar se instancia `worker_B` y su política se pierde; la entrada `worker_A` queda huérfana. La pizarra y los avisos siguen llamando a B con el nombre de A.
**Impacto**: políticas inconsistentes, pérdida silenciosa de configuración tras relevo y nombres incorrectos en UI.
**Verificación sugerida**: inspeccionar `worker.workerData.workerID/workerName` después de un relevo y comparar con `selectedHelperCharacterID`.

---

### H05 · Entradas fantasma en `activeWorkers`
- **Severidad**: Baja (condicional)
- **Ubicación**: `Assets/_Projet/Scripts/Managers/WorkerManager.cs:62-107`
- **Colaboran**: `Assets/_Projet/Scripts/Workers/WorkerController.cs:196-199`, `Assets/_Projet/Scripts/UI/HelperIntroDialogUI.cs:507-512`, `Assets/_Projet/Scripts/UI/StaffMenuUI.cs:273-277`

**Evidencia**
```csharp
// WorkerManager.cs:104-107
public void DespawnWorker(WorkerController worker)
{
    if (worker == null) return;   // no lo remueve de activeWorkers
```
`WorkerController.OnDestroy` libera reservas pero **no se auto-remueve** de `WorkerManager.activeWorkers` (`WorkerController.cs:196-199`). `SpawnWorker` tampoco valida duplicados ni limpia entradas muertas antes de agregar (`WorkerManager.cs:62-101`).

**Escenario**: el worker es destruido por una vía distinta a `DespawnWorker` (herramientas de editor, transiciones futuras, pooling). La lista conserva el fake-null. Al contratar de nuevo, `HelperIntroDialogUI` entra por `activeWorkers.Count > 0` y ejecuta `worker.GetComponent<...>()` sobre un objeto destruido → `MissingReferenceException`; nunca se instancia el nuevo ayudante. Despedirlo desde `StaffMenuUI` tampoco limpia la lista (`DespawnWorker` retorna en la primera línea).
**Impacto**: ayudante que no aparece y no se puede recuperar sin recargar escena.
**Verificación sugerida**: revisar si algún camino destruye `WorkerController` sin `DespawnWorker`.

---

### H06 · `ReturnDishRoutine` sin salida si no hay mostrador
- **Severidad**: Media
- **Ubicación**: `Assets/_Projet/Scripts/Workers/WorkerController.cs:1198-1229`
- **Colaboran**: `WorkerController.cs:384-394`, `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs:255-257`, `Assets/_Projet/Scripts/Building/BuildManager.cs:784-806`

**Evidencia**
```csharp
// WorkerController.cs:1202-1222
while (carryingDish != null)
{
    if (DeliveryCounter.Instance != null)
    {
        ...
        if (reachedCounter && DeliveryCounter.Instance.HasSpace())   // 1209: sin re-chequeo de null tras caminar
        ...
    }
    currentState = WorkerState.WaitingCounterSpace;
    yield return new WaitForSeconds(1.0f);
    currentState = WorkerState.ReturningDish;
}
```
**Escenario 1 (bucle infinito)**: el ayudante lleva un plato y `DeliveryCounter.Instance` es nulo (mostrador vendido/destruido, escena parcial, test). El bucle no tiene timeout ni aborto: queda en `WaitingCounterSpace` para siempre. `WorkerThinkRoutine` no puede elegir otra tarea porque `carryingDish != null` y `activeTaskRoutine != null` (`384-390`).

**Escenario 2 (NullReference)**: el mostrador se destruye **mientras** el ayudante camina hacia él. La comprobación `DeliveryCounter.Instance != null` fue antes de `WalkToRoutine`; al volver, `DeliveryCounter.Instance.HasSpace()` (línea 1209) lanza `NullReferenceException`. La corrutina muere con `carryingDish` no nulo y `activeTaskRoutine` no nulo: el ayudante queda trabado y el plato retenido.

**¿Es alcanzable?**: `BuildManager.SellObject`/`StartMovingObject`/`StoreObject` bloquean el mostrador solo si `readyDishes.Count > 0 || HasKitchenReservations` (`BuildManager.cs:548,802,855`). `HasKitchenReservations` cuenta únicamente `kitchenSlots` (`DeliveryCounter.cs:256`), **no** el plato que lleva el ayudante (`WorkerController.carryingDish`) ni sus reservas de mesa/pedido. Tras recoger el único plato, `readyDishes` queda vacío y el mostrador es vendible mientras el ayudante aún lo lleva.

**Impacto**: ayudante inutilizado sin recuperación hasta recargar o recolocar un mostrador.
**Verificación sugerida**: vender el mostrador mientras el ayudante lleva un plato y provocar una entrega fallida (mesa inalcanzable o pedido invalidado).

---

### H07 · Excepción en corrutina deja estado y reserva huérfanos
- **Severidad**: Media (condicional)
- **Ubicación**: `Assets/_Projet/Scripts/Workers/WorkerController.cs:1397-1455`
- **Colaboran**: `WorkerController.cs:1055-1196,1255-1301`, `Assets/_Projet/Scripts/Customers/CustomerController.cs:2520-2532`

**Evidencia**
```csharp
// WorkerController.cs:1430-1447 (sin try/finally ni revalidación de nulidad)
yield return new WaitForSeconds(0.8f);
if (targetCustomer.HasPlayerFocus || (targetTable != null && targetTable.HasPlayerFocus)) { ... }
targetCustomer.ConfirmOrderTaken(this);
if (targetTable != null) targetTable.isOrderTakingReserved = false;
currentlyReservedTable = null;
```
**Escenario**: durante los 0,8 s de `TakingOrder` el comensal es destruido (sin `ObjectPoolManager`, `DespawnCustomer` hace `Destroy(gameObject)`, `CustomerController.cs:2520-2532`) o una llamada interna lanza. La excepción aborta la corrutina: `currentState` queda en `TakingOrder`, `activeTaskRoutine` no se limpia y `isOrderTakingReserved` queda en `true`. La mesa deja de admitir clientes o grupos (`Table.cs:724-736,753-764`) y el ayudante no vuelve a pensar.

**Nota**: con `ObjectPoolManager` presente el comensal se recicla (no se destruye) y `GameEvents` usa invocación segura, por lo que el disparador es condicional; el defecto de fondo es la ausencia de `try/finally` y de revalidación tras cada espera. El mismo patrón existe en `DeliveryTaskRoutine` y `CleaningTaskRoutine` (todas sus salidas dependen de código lineal, no de un `finally`).
**Impacto**: mesa permanentemente bloqueada + ayudante trabado.
**Verificación sugerida**: buscar `try/finally` en las rutinas de tarea (no hay) y los accesos a referencias Unity sin chequeo tras `yield`.

---

### H08 · `StopCoroutine` del padre no detiene `WalkToRoutine` hija
- **Severidad**: Media
- **Ubicación**: `Assets/_Projet/Scripts/Workers/WorkerController.cs:1319-1351` (línea 1333)
- **Colaboran**: `WorkerController.cs:1397-1403,1457-1579`, `WorkerController.cs:201-265`, `Assets/_Projet/Scripts/Restaurant/Table.cs:74`

**Evidencia**
```csharp
// WorkerController.cs:1331-1335
if (activeTaskRoutine != null)
{
    StopCoroutine(activeTaskRoutine);
    activeTaskRoutine = null;
}
// WorkerController.cs:1403
yield return StartCoroutine(WalkToRoutine(targetTable.gridPosition, success => reached = success));
```
En Unity, `StartCoroutine` dentro de otra corrutina crea una corrutina **hija independiente**: detener el padre no detiene a la hija. `ReleaseReservations()` tampoco detiene `activeTaskRoutine` (`WorkerController.cs:201-265`).

**Escenario**: el jugador toca la mesa/cliente mientras el ayudante camina a tomar la orden (`Table.cs:74` → `NotifyPlayerAttending` → `CancelOrderTakingIfTargeting`). Se detiene el padre, pero la hija sigue desplazando el `Rigidbody2D`. A los 0,4 s el think loop inicia otra tarea con otra `WalkToRoutine`: dos corrutinas llaman `rb.MovePosition` en el mismo cuerpo. Si la vieja falla, su `ReleaseReservations()` (`1488`/`1577`) borra la reserva de la tarea nueva (`currentlyReservedTable`); la nueva rutina de limpieza ya no podrá ejecutar `FinishCleaning` porque `targetTable == currentlyReservedTable` será falso (`1291-1294`), dejando la mesa en estado `Cleaning`. El jugador puede rescatarla limpiándola a mano, pero el estado es inconsistente.
**Impacto**: jitter/trabas y posible mesa bloqueada en limpieza; el ayudante puede quedar con dos caminatas activas.
**Verificación sugerida**: revisar si `CancelOrderTakingIfTargeting` detiene también la caminata hija (no lo hace) y el uso de `ReleaseReservations` dentro de la hija.

---

### H09 · `OnLoadGame` se suscribe tarde y no reconcilia al ayudante
- **Severidad**: Baja
- **Ubicación**: `Assets/_Projet/Scripts/Managers/WorkerManager.cs:33-36,184-192`
- **Colaboran**: `Assets/_Projet/Scripts/Save/SaveManager.cs:151-185,412-454`, `Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs:95,389-393`

**Evidencia**
```csharp
// WorkerManager.cs:33-36 (Awake)
if (SaveManager.Instance != null)
    SaveManager.Instance.OnLoadGame += OnLoadGame;
```
`SaveManager` carga la partida en su propio `Awake` y dispara `OnLoadGame` una sola vez (`SaveManager.cs:454`). En el flujo normal Boot → Menú → Restaurante, el `WorkerManager` del restaurante se crea después (`RestaurantBootstrap.cs:389-393`) y se suscribe cuando el evento ya ocurrió. En carga directa de `02_Restaurant`, si se suscribe antes, `activeWorkers` todavía está vacío.

Además, `OnDestroy` se desuscribe de `SaveManager.ExistingInstance` (`WorkerManager.cs:46-48`) mientras `Awake` se suscribió a `SaveManager.Instance` (`33`): si la instancia cambió, el listener queda colgado. `OnLoadGame` tampoco instancia al ayudante faltante ni destruye el sobrante; solo reaplica políticas a los workers existentes (`184-192`).
**Impacto**: política no reaplicada al worker existente; desincronización si se añade carga en caliente.
**Verificación sugerida**: confirmar el orden `Awake`/carga y que `OnLoadGame` no reconcilia `activeWorkers`.

---

### H10 · `Worker_Tomas` (dummy visual) puede convivir con el ayudante real
- **Severidad**: Media (latente)
- **Ubicación**: `Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs:868-894`
- **Evidencia en escena**: `Assets/_Projet/Scenes/02_Restaurant.unity:6617-6649` (`Worker_Tomas`, `m_IsActive: 0`, solo `Transform` + `SpriteRenderer`; sin `WorkerController`)

**Evidencia**
```csharp
// RestaurantBootstrap.cs:868-883
var workerObj = (GameObject.Find("Worker_Tomas") ... ?? GameObject.Find("Worker_Helper"));
if (workerObj != null)
{
    bool hasHiredHelper = ... !string.IsNullOrEmpty(SaveManager.Instance.SaveData.selectedHelperCharacterID);
    if (!hasHiredHelper) workerObj.SetActive(false);
    else { workerObj.SetActive(true); ... }
}
```
`GameObject.Find` **ignora objetos inactivos**. Como `Worker_Tomas` está inactivo en la escena, el bloque nunca lo encuentra y la rama de sanidad no hace nada. Si alguien lo activa (inspector o escena variante), al contratar un ayudante el bootstrap hace `SetActive(true)` sobre el Tomás y además `ApplyHelperToRestaurant` (`862`) instancia al ayudante real: dos ayudantes visibles, uno de ellos el dummy/mono, violando la regla 4.5. Con la lógica actual el dummy se **desactiva** justo cuando **no** hay ayudante y se **activa** cuando sí lo hay: inverso a la intención declarada en el comentario.

**Nota**: la preservación del asset de Tomás es deliberada (AGENTS 4.5); el defecto es la gestión de visibilidad. En el estado actual de `02_Restaurant` el dummy está inactivo, por lo que el riesgo es latente.
**Impacto**: duplicidad visual y violación del canon del elenco.
**Verificación sugerida**: comparar `m_IsActive` de la escena con el uso de `GameObject.Find`.

---

### H11 · Comparación cruda de identidad en restauración de comensales
- **Severidad**: Media
- **Ubicación**: `Assets/_Projet/Scripts/Managers/CustomerManager.cs:147-148`
- **Colaboran**: `CustomerManager.cs:155-157,377-391`

**Evidencia**
```csharp
// CustomerManager.cs:147 (case-sensitive)
if (entry == null || entry.patience <= 0 || entry.characterID == save.CurrentSave.selectedHelperCharacterID || ...
...
// CustomerManager.cs:389-390 (case-insensitive)
if (string.Equals(c.characterID, helperID, StringComparison.OrdinalIgnoreCase)) continue;
```
**Escenario**: save con `selectedHelperCharacterID` "Dafne" y un `waitingDiners` "dafne" (o al revés). El filtro de ayudante no aplica; si el personaje se resuelve (línea 155), el ayudante puede volver como comensal sentado mientras también está en cocina. Si el ID del comensal no coincide con ningún `CharacterSO`, el comensal guardado se descarta silenciosamente (`continue`, línea 157) sin aviso al jugador.
**Impacto**: "ayudante que también aparece como cliente" o pérdida de comensales guardados.
**Verificación sugerida**: normalizar con `StringComparer.OrdinalIgnoreCase` (o `V8IdentityResolver.NormalizeId`) en todas las comparaciones de identidad.

---

### H12 · Reactivar el GameObject del ayudante lo congela
- **Severidad**: Baja (latente)
- **Ubicación**: `Assets/_Projet/Scripts/Workers/WorkerController.cs:191-199`
- **Colaboran**: `WorkerController.cs:267-290,376-396`

**Evidencia**
```csharp
private void OnDisable() { ReleaseReservations(); }
```
No hay `OnEnable`. No se resetean `currentState` ni `activeTaskRoutine`. `WorkerThinkRoutine` se lanza una sola vez en `Start` (`289`) y no se relanza.

**Escenario**: `SetActive(false)` detiene la corrutina de pensamiento y la tarea; al reactivar, `Start` no se repite y la corrutina no vuelve: el ayudante queda sin pensar, posiblemente con `currentState = DeliveringToTable` y un handle de corrutina muerto. Hoy no hay disparador claro en runtime (el bootstrap solo hace `SetActive` sobre objetos `Worker_*`, y el worker instanciado siempre está activo), pero es el patrón natural de una futura función "descansar/ocultar".
**Impacto**: ayudante congelado sin recuperación.
**Verificación sugerida**: revisar `OnEnable` (no existe) y el ciclo de vida de la corrutina.

---

### H13 · `workerBlockReasons` se serializa pero nunca se escribe
- **Severidad**: Baja
- **Ubicación**: `Assets/_Projet/Scripts/Workers/WorkerController.cs:126-138`
- **Colaboran**: `Assets/_Projet/Scripts/Save/SaveData.cs:482-488`, `Assets/_Projet/Scripts/Save/SaveData_Serialization.cs:132,162-167`, `Assets/_Projet/Scripts/Save/SaveManager.cs:696-704`

`ReportBlockReason` solo actualiza `currentBlockReason` / `currentBlockContext` en memoria. No existe ninguna escritura a `SaveData.workerBlockReasons` (la búsqueda global solo encuentra declaración, serialización, migración y tests).
**Escenario**: tras cualquier bloqueo y recarga, el diccionario está vacío; la UI no puede mostrar la última razón persistida.
**Impacto**: funcionalidad declarada pero muerta; no bloquea, pero engaña el diagnóstico.

---

### H14 · Rama de limpieza abandona la reserva sin liberarla
- **Severidad**: Baja (defensivo)
- **Ubicación**: `Assets/_Projet/Scripts/Workers/WorkerController.cs:1273-1281`
- **Colaboran**: `Assets/_Projet/Scripts/Restaurant/Table.cs:1533-1537,724-736,753-764`

**Evidencia**
```csharp
if (targetTable == null || (!targetTable.needsCleaning && targetTable.tableState != TableState.Dirty))
{
    currentlyReservedTable = null;   // no hace targetTable.isCleaningReserved = false
    ...
```
Hoy las vías conocidas que "desensucian" la mesa (`FinishCleaning`, `MarkDirty`, `CancelCustomerReservation`, `Interact`) sí limpian `isCleaningReserved`, por lo que no se reprodujo un caso real. El hueco es para cualquier vía futura que cambie el estado sin tocar la flag: la mesa quedaría bloqueada permanentemente para clientes y grupos, sin dueño.

---

### H15 · Clave de política basada en nombre de asset
- **Severidad**: Baja
- **Ubicación**: `Assets/_Projet/Scripts/UI/OrderBoardUI.cs:572`
- **Colaboran**: `WorkerManager.cs:168-179`

Se guarda `(newPolicy != null ? newPolicy.name : null) ?? "Equilibrado"` y se recupera comparando `p.policyName == policyName || p.name == policyName`. Si se renombra el asset o no existe un `WorkerPolicySO` llamado exactamente "Equilibrado", la política guardada no se resuelve, `ApplySavedPolicy` no aplica nada y el ayudante queda con la política por defecto en silencio (sin warning). Ver H17: además no existe hoy ningún asset de política.

---

### H16 · Log repetido de bloqueo crítico
- **Severidad**: Baja
- **Ubicación**: `Assets/_Projet/Scripts/Workers/WorkerController.cs:126-138`
- **Colaboran**: `WorkerController.cs:376-396`

`ReportBlockReason` hace `Debug.Log` cuando `reason.IsCritical()` **aunque no haya cambiado**, y `CheckForWork` se ejecuta cada 0,4 s. Un bloqueo crítico persistente genera ~2,5 logs/s por ayudante. En móvil es ruido y costo innecesario. No es funcional, pero afecta diagnóstico y rendimiento.

---

### H17 · No existe ningún `WorkerPolicySO`: la UI y la persistencia de políticas están muertas
- **Severidad**: Media
- **Ubicación**: `Assets/_Projet/Scripts/UI/OrderBoardUI.cs:579-583`
- **Colaboran**: `Assets/_Projet/Scripts/Managers/WorkerManager.cs:168-179`, `Assets/_Projet/Scripts/Workers/WorkerPolicySO.cs:88-155`

**Evidencia**
- `OrderBoardUI.GetAvailablePolicies()` hace `Resources.LoadAll<WorkerPolicySO>("Policies")`.
- Búsqueda global: no existe `Assets/_Projet/Resources/Policies/` ni ningún `*.asset` de tipo `WorkerPolicySO` en el proyecto. Los factories `CreateDefault/CreateDeliveryFocused/CreateCookingFocused/CreateCleaningFocused` no tienen ningún llamador.
- Por lo tanto el dropdown de política queda vacío (`WorkerCardUI.SetupPolicyDropdown`, `OrderBoardUI.cs:618-642`) y `WorkerManager.FindPolicyByName` siempre devuelve `null`: cualquier política guardada en `workerPolicies` se ignora en silencio al cargar.

**Escenario**: el jugador no puede cambiar la política del ayudante; si un save antiguo tiene una política guardada, nunca se reaplica.
**Impacto**: sistema de políticas declarado pero no funcional de punta a punta (UI + persistencia).
**Verificación sugerida**: `Resources.LoadAll<WorkerPolicySO>("Policies").Length == 0`.

---

### H18 · Los pesos de política no gobiernan la prioridad; 4 campos nunca se leen
- **Severidad**: Media
- **Ubicación**: `Assets/_Projet/Scripts/Workers/WorkerController.cs:428-620`
- **Colaboran**: `Assets/_Projet/Scripts/Workers/WorkerPolicySO.cs:32-83`

**Evidencia**
- `WorkerPolicySO.GetNormalizedWeights()` normaliza los pesos para que sumen 1.
- `CheckForWork` los usa únicamente como compuertas `> 0f` (`428-432`); el orden de prioridades es fijo y hardcodeado: entrega → recoger estación/electrodoméstico → tomar orden → limpiar → cocinar → prep (`437-620`).
- `preferReadyDishes` solo se usa para reportar `ReportBlockReason` (`464-468,489-492`); no cambia la decisión.
- `maxConcurrentTasks`, `skipCleaningUnlessCritical`, `preferredStationType` y `maxTaskDistance` solo aparecen en `WorkerPolicySO` (factory/declaración), nunca se leen en el runtime.

**Escenario**: se elige la política "Limpiar" (cleaning 10 vs delivery 1): el ayudante sigue entregando platos primero porque `deliveryWeight > 0` y la rama de entrega va antes. Las cuatro políticas de fábrica mantienen todas las categorías `> 0`, así que se comportan casi igual; solo `preferUrgentOrders` y los pesos en cero tienen efecto real.
**Impacto**: la promesa de "prioridad por oficio" no se cumple; el jugador percibe que cambiar política no hace nada.
**Verificación sugerida**: comparar dos `WorkerPolicySO` con pesos opuestos y observar que el orden de ramas no cambia.

---

### H19 · La invitación del ayudante puede volver a contratar/reemplazar si ya hay uno
- **Severidad**: Media
- **Ubicación**: `Assets/_Projet/Scripts/UI/HelperIntroDialogUI.cs:109-120,150-180,252-299`
- **Colaboran**: `Assets/_Projet/Scripts/Managers/CustomerManager.cs:243-255`, `Assets/_Projet/Scripts/UI/HelperIntroDialogUI.cs:333-358,450-482,490-540`

**Evidencia**
- `ShowIfAvailable()` no comprueba `selectedHelperCharacterID`; solo se dispara si `helperIntroTriggered == false` (`CustomerManager.cs:250-254`).
- `GetEligibleHelperFriends()` excluye al protagonista, pero **no al ayudante ya contratado** (`150-180`); `ResolveStrangerCandidate()` tampoco.
- `AcceptStrangerOffer()` escribe `selectedHelperCharacterID` y aplica el ayudante sin verificar si ya había uno (`284-294`).
- `ApplyHelperToRestaurant` reutiliza `activeWorkers[0]` (H04), así que el ayudante anterior es reemplazado visualmente sin pasar por `DespawnWorker`, sin liberar sus reservas y sin limpiar su política.

**Escenario**: save antiguo con `selectedHelperCharacterID` no vacío pero `helperIntroTriggered == false` (el campo se agregó después y no hay migración; `SaveManager.cs:558-870` no lo toca). Tras servir 3 clientes reaparece el modal "Un desconocido en la puerta"; aceptar sobrescribe el ayudante existente. Lo mismo si el modal se invoca por código/QA con un ayudante activo. No hay validación de que `selectedHelperCharacterID != selectedPlayerCharacterID` al cargar.
**Impacto**: reemplazo accidental del ayudante, pérdida de su política y reservas potencialmente activas.
**Verificación sugerida**: cargar un save con ayudante y `helperIntroTriggered = false`, servir 3 clientes y aceptar la oferta.

---

### H20 · Mise en place consume ingredientes antes de que la tarea se reserve con éxito
- **Severidad**: Media
- **Ubicación**: `Assets/_Projet/Scripts/Workers/WorkerController.cs:766-783,788-810`
- **Colaboran**: `WorkerController.cs:685-735`, `Assets/_Projet/Scripts/Cooking/KitchenActor.cs:132-138,375-382`

**Evidencia**
```csharp
// ExecuteMiseEnPlaceCookingStage
if (!InventoryManager.Instance.HasIngredients(stage.requiredIngredients)) return false;
InventoryManager.Instance.ConsumeIngredients(stage.requiredIngredients);   // 775
bool requested = actor.RequestCook(station, stage.sourceRecipe);           // 778
if (!requested) return false;                                               // 779: sin reembolso
```
```csharp
// ExecuteMiseEnPlaceCraftingStage
InventoryManager.Instance.ConsumeIngredients(craftRecipe.requiredIngredients); // 803
bool requested = actor.RequestAppliance(appliance, operation);                  // 806
if (!requested) return false;                                                    // 807: sin reembolso
```
`RequestCook` puede fallar aunque `FindFreeStationForRecipe` haya encontrado la estación: `CanReach(target)` falla si el pasillo se bloqueó, `Begin(target)` falla si `worker.IsAvailableForKitchenCommand` es falso (p. ej. H22) o si `target.ReservePreparation` no puede reservar. `RequestAppliance` tiene las mismas condiciones (`KitchenActor.cs:375-381`).

**Escenario**: el planificador de mise en place está activo; el ayudante intenta cocinar una etapa, consume los ingredientes y la estación queda inalcanzable u ocupada entre la comprobación y la solicitud. Los ingredientes desaparecen del inventario sin producir nada.
**Impacto**: pérdida silenciosa de ingredientes del jugador.
**Verificación sugerida**: forzar `CanReach == false` (bloquear el pasillo) justo después de `FindFreeStationForRecipe` y comprobar el inventario.

---

### H21 · La tarjeta del ayudante muestra "Desconocido" al tomar comanda
- **Severidad**: Baja
- **Ubicación**: `Assets/_Projet/Scripts/UI/OrderBoardUI.cs:752-768`
- **Colaboran**: `WorkerController.cs:17-31`

`WorkerCardUI.GetStateText` cubre `Idle`, `WalkingToCounter`, `PickingDish`, `DeliveringToTable`, `SearchingDirtyTable`, `WalkingToDirtyTable`, `Cleaning`, `ReturningDish`, `WaitingCounterSpace` y `ReturningToIdle`, pero no `WalkingToTakeOrder` ni `TakingOrder` (los dos estados nuevos de toma de comanda). Mientras el ayudante va a tomar una orden o la está tomando, la pizarra muestra "Desconocido". `PhoneUIController.Apps.FormatWorkerState` sí los cubre (`327-383`), lo que evidencia la inconsistencia.
**Impacto**: diagnóstico/UX incorrectos durante una tarea normal.

---

### H22 · `activeTaskRoutine = StartCoroutine(...)` puede resucitar un handle ya terminado
- **Severidad**: Baja (condicional)
- **Ubicación**: `Assets/_Projet/Scripts/Workers/WorkerController.cs:460,548,562`
- **Colaboran**: `WorkerController.cs:78,384-394,1068-1085,1457-1497`

**Evidencia**
```csharp
// p. ej. WorkerController.cs:459-460
if (activeTaskRoutine != null) StopCoroutine(activeTaskRoutine);
activeTaskRoutine = StartCoroutine(DeliveryTaskRoutine(...));
```
Si la corrutina termina **sin ceder** antes de que `StartCoroutine` retorne (por ejemplo `WalkToRoutine` retorna de inmediato con `path.Count == 0` y la tarea sale por un `yield break` que pone `activeTaskRoutine = null`), la asignación posterior escribe el handle ya finalizado. `activeTaskRoutine` queda no nulo para siempre hasta que otra tarea lo sobrescriba.

**Escenario**: el ayudante está en el perímetro del mostrador (fue empujado por el `Rigidbody2D` dinámico o el mostrador se reubicó junto a su celda idle) y la recogida del plato falla (`TakeSpecificDish` devuelve null). La tarea termina síncrona; `IsAvailableForKitchenCommand` (`78`) queda en falso permanentemente: ya no puede cocinar, recoger ni servir por comandos de cocina. Si además conserva un plato, `WorkerThinkRoutine` no inicia `ReturnDishRoutine` porque `activeTaskRoutine != null` (`384-390`).
**Impacto**: pérdida de disponibilidad de cocina; posible plato retenido. Baja probabilidad.

---

## 3. Comportamientos verificados correctos (sin hallazgo)

Para no sobre-alarmar, lo siguiente fue revisado y **sí** cumple:

- **Nunca dummy en el spawn normal de `WorkerManager`**: si no hay prefab se crea un `Worker_Helper` genérico, pero la apariencia se toma de un `CharacterSO` real del elenco (`WorkerManager.cs:73-82`, `HelperIntroDialogUI.cs:516-537`). La regla "nunca dummy" se respeta en el camino de contratación.
- **El ayudante no aparece sin contratar en el flujo normal**: `RestaurantBootstrap` solo llama `ApplyHelperToRestaurant` si `selectedHelperCharacterID` no está vacío (`RestaurantBootstrap.cs:857-865`), `Worker_Tomas` está inactivo en la escena y `WorkerManager.activeWorkers` arranca vacío. El riesgo latente es H10.
- **Exclusión del pool de clientes en spawns normales**: `GetEligibleFriends` excluye jugador y ayudante por `characterID` con `OrdinalIgnoreCase` (`CustomerManager.cs:377-391`), y los grupos usan esa misma lista (`491-498`). El problema es la restauración de diners guardados (H11) y los IDs legacy (H01).
- **`ReleaseReservations` normal**: libera plato reservado, orden de entrega reservada (`isDeliveryReserved`), limpia **ambas** flags de mesa (`isCleaningReserved`, `isOrderTakingReserved`) y cancela la tarea de `KitchenActor` (`WorkerController.cs:201-223`). Las rutinas de tarea normales también liberan sus flags en sus salidas (salvo las excepciones descritas en H07/H08).
- **Reservas respetadas por mesas**: `HasAvailableChair` y `CanAccommodateParty` excluyen mesas reservadas, sucias o en limpieza (`Table.cs:724-736,753-764`), de modo que una reserva huérfana sí bloquea de verdad (por eso la severidad de H07/H08).
- **Ayudante fuera de la ciudad**: `EnsurePlayerAvatarAndHelper` retorna antes de instanciar nada si `inCity` (`RestaurantBootstrap.cs:852`), y `VicuñaPedestrianSpawner` / `ShopInteriorController` reservan la identidad del ayudante.
- **Despido limpio en el camino normal**: `StaffMenuUI.OnDismissHelperClicked` limpia el save y llama `DespawnWorker` (`StaffMenuUI.cs:261-281`), que destruye el worker y activa `ReleaseReservations` vía `OnDestroy`.
- **Tomás preservado**: `Worker_Tomas` sigue en la escena, inactivo, coherente con la preservación patrimonial pedida en 4.5.

---

## 4. Recomendaciones de priorización (sin implementar)

1. **H01** primero: normalizar la resolución de identidad en `RestaurantBootstrap` igual que `StaffMenuUI`/`PhoneUIController.Apps`, y resolver un uniforme por defecto válido si el guardado no está completo.
2. **H17/H18**: crear los `WorkerPolicySO` canónicos en `Resources/Policies` o eliminar la UI de políticas; hacer que los pesos realmente ordenen las tareas y eliminar los campos muertos.
3. **H02/H03/H19**: unificar `helperContracted` con `selectedHelperCharacterID`, conectar el servicio real del ayudante al progreso del capítulo y bloquear la invitación si ya hay ayudante.
4. **H04/H05**: modelar el relevo como despawn + spawn (o actualizar `workerData`), limpiar entradas nulas de `activeWorkers` y validar duplicados en `SpawnWorker`.
5. **H06/H07/H08/H20**: envolver las rutinas de tarea en `try/finally`, detener caminatas hijas o usar un token de cancelación, dar timeout/abort al bucle de devolución de plato y consumir ingredientes solo después de reservar la tarea.
6. **H09/H13/H15/H21/H22**: corregir la suscripción de carga, persistir o eliminar `workerBlockReasons`, resolver políticas por ID estable, completar los estados de UI y eliminar la resurrección de handles de corrutina.

---

## 5. Archivos revisados

**Scripts de runtime**
- `Assets/_Projet/Scripts/Workers/WorkerController.cs`
- `Assets/_Projet/Scripts/Managers/WorkerManager.cs`
- `Assets/_Projet/Scripts/Workers/WorkerPolicySO.cs`, `WorkerBlockReason.cs`, `WorkerOrderPriority.cs`, `WorkerSupplyMonitor.cs`
- `Assets/_Projet/Scripts/UI/HelperIntroDialogUI.cs`, `StaffMenuUI.cs`, `OrderBoardUI.cs`, `PhoneUIController.Apps.cs`
- `Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs` (jugador/ayudante y managers)
- `Assets/_Projet/Scripts/Managers/CustomerManager.cs`
- `Assets/_Projet/Scripts/Restaurant/Table.cs`, `DeliveryCounter.cs`
- `Assets/_Projet/Scripts/Customers/CustomerController.cs`
- `Assets/_Projet/Scripts/Cooking/KitchenActor.cs`
- `Assets/_Projet/Scripts/Building/BuildManager.cs`, `GridObject.cs`
- `Assets/_Projet/Scripts/Save/SaveManager.cs`, `SaveData.cs`, `SaveData_Chapters.cs`, `SaveData_Serialization.cs`
- `Assets/_Projet/Scripts/Narrative/Chapters/Chapter04_HelperFriend.cs`, `Narrative/ChapterEventBridge.cs`, `Narrative/ChapterGameEvents.cs`
- `Assets/_Projet/Scripts/Utilities/GridPathfinding.cs`
- `Assets/_Projet/Scripts/Core/ObjectPoolManager.cs` (despawn)

**Assets y escena**
- `Assets/_Projet/Resources/Characters/*.asset` (elegibilidad `selectableAsHelper`, `canAppearAsCustomer`, `characterID`)
- `Assets/_Projet/Resources/Policies/` (no existe)
- `Assets/_Projet/Scenes/02_Restaurant.unity` (`WorkerManager` serializado, `Worker_Tomas` inactivo)
- `Assets/_Projet/Scenes/02_Restaurant_Plaza.unity`, `02_Restaurant_Vicuna2026_Prototype.unity` (estado de `Worker_Tomas`)

**No revisado**: arte, UI visual, audio, escenas `05_Vicuna`/`04_ShopInterior` más allá de las referencias de identidad, y cualquier comportamiento en ejecución.
