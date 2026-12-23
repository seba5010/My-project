# QA_COCINA_ESTACIONES — Informe de revisión estática (SOLO LECTURA)

## Contexto y alcance

- **Proyecto:** Villa del Chef (Unity 6, 2D), directorio raíz del repositorio.
- **Tarea:** QA de estaciones y ciclo del plato — `CookingStation`, `CookStationUI`, `DeliveryCounter`, `KitchenWorkSurface`, `FurnitureSocketHost`, `ApplianceWorkstation`, `CraftingStation`, `KitchenActor` y sus dependencias de inventario/preservación.
- **Reglas consultadas:** AGENTS.md reglas 13, 16, 31 y secciones 4.5–4.7.
- **Objetivo del dueño:** restaurante jugable y ordenado para lanzamiento. `05_Vicuna` queda fuera de alcance (bloqueada).
- **Método:** traza manual de código con evidencia `archivo:línea`. **No se ejecutó Unity**, no se editó código ni assets, no se hicieron operaciones de git, borrado, movimiento ni instalación.
- **Convención:** los ítems marcados **SOSPECHA** no fueron verificados en ejecución; el resto son conclusiones directas del código leído.

> Nota sobre las reglas 16/31: la revisión se limitó a lógica de cocina/entrega. No se encontró evidencia de que estas estaciones modifiquen capas de piso exterior, y no se invocó Unity CLI, por lo que la regla 31 no entra en juego en esta tarea. La regla 13 (zonificación 16×6) y 4.7 (rotación/sprites direccionales) se tuvieron presentes al revisar montaje de aparatos; ver SOSPECHA 3.

---

## Resumen ejecutivo

| # | Severidad | Título | Ámbito |
|---|-----------|--------|--------|
| 1 | **BLOQUEANTE** | Los platos del mostrador se convierten en "recalentados" en cada carga; tras 2 recargas quedan inservibles e inguardables | `DeliveryCounter` + `DishInstance` + `PreservationManager` |
| 2 | **GRAVE** | Plato reservado por un ayudante se abandona en el mostrador cuando el comensal pierde la paciencia | `CustomerController` + `KitchenActor` + `DeliveryCounter` |
| 3 | **GRAVE** | El mostrador dice "Toca para Guardar en Frío" pero solo abre un tab; el botón "Refrigerar Plato" falla en silencio | `DeliveryCounter` + `PreservationUI` |
| 4 | **MENOR** | `DeliveryCounter` no persiste temperatura/estado de conservación ni `reheatCount` → la edad del plato se reinicia al cargar | `DeliveryCounter.PopulateSaveData` |

---

## Bug 1 — BLOQUEANTE: corrupción progresiva de platos en el mostrador al guardar/cargar

### Evidencia (`archivo:línea`)

- `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs:145-153` — `PopulateSaveData()` guarda sólo `recipeID`, aderezo, propina, `heatLevel` y `kitchenMasteryCredited`. **No guarda `reheatCount`, `stateChangedTimestampSeconds` ni `preservationState`.**
- `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs:201-204` — `RestoreFromSave()`:
  ```csharp
  newDish.heatLevel = entry.heatLevel;
  if (entry.heatLevel <= 0.05f) newDish.FreezeDish();
  else if (entry.heatLevel <= 0.35f) newDish.ChillDish();
  else newDish.ReheatDish();
  ```
  Todo plato **recién cocinado** (`heatLevel = 1.0`) entra por el `else` y se marca como **recalentado**.
- `Assets/_Projet/Scripts/Cooking/DishInstance.cs:209-217` — `ReheatDish()` hace `reheatCount++` (línea 216) y fija `heatLevel = 1.0f`, `preservationState = Reheated`.
- `Assets/_Projet/Scripts/Managers/PreservationManager.cs:22` — `public const int MaxReheatCount = 1;`
- `Assets/_Projet/Scripts/Cooking/DishInstance.cs:272-275` — `CanBeStored()` exige `reheatCount < MaxReheatCount`.
- `Assets/_Projet/Scripts/Cooking/DishInstance.cs:259-270` — `IsSafeToServe()` para `Reheated` exige `reheatCount <= MaxReheatCount` **y** `age < ReheatedServingWindowSeconds`.

### Descripción

1. Cocinas un plato. `DishInstance.Setup()` lo deja con `reheatCount = 0` y `heatLevel = 1.0` (`DishInstance.cs:99, 281`).
2. Guardas y recargas. `RestoreFromSave()` llama a `ReheatDish()` → `reheatCount = 1`, `heatLevel` sigue en `1.0`.
3. **Primera recarga:** `IsSafeToServe()` da `1 <= 1` → el plato todavía se puede servir, pero `CanBeStored()` da `1 < 1` → **ya no se puede guardar en frío**.
4. Guardas y recargas otra vez: como `heatLevel` volvió a ser `1.0`, se llama `ReheatDish()` de nuevo → `reheatCount = 2`. Ahora `IsSafeToServe()` da `2 <= 1` → **false**.
5. Ese plato queda permanentemente en `readyDishes`: `DeliveryCounter.FindMatchingDish()` (`DeliveryCounter.cs:271`) y `TakeNextDish()` (`DeliveryCounter.cs:297`) lo filtran por `IsSafeToServe()`; `PreservationManager.StorePreparedDish()` (`PreservationManager.cs:508-511`) lo rechaza por `CanBeStored()`. Ocupa una de las 4 plazas del mostrador y no hay forma jugable de sacarlo.

### Impacto en el ciclo del plato

- `PreservationUI.cs:183` — el botón "❄️ Refrigerar Plato" llama a `StorePreparedDish` y **no muestra ningún mensaje cuando éste devuelve `false`** → el botón parece no funcionar.
- `CustomerController.cs:1420-1426` — la red de seguridad R07 ("el plato ya cocinado no se pierde cuando la comanda caduca") depende de `StoreUnclaimedDishesForRecipe()` → `StorePreparedDish()`; con `reheatCount >= 1` **la red de seguridad deja de funcionar** y el plato se pierde formalmente.
- `PreservationManager.ReheatStoredDish()` (`PreservationManager.cs:598`) también produce un plato con `reheatCount = 1` que, al recargar, vuelve a incrementarse → mismo fallo para platos recalentados.

### Cómo reproducirlo

1. Abrir `02_Restaurant.unity`, cocinar cualquier receta y llevar el plato al mostrador (`DeliveryCounter`).
2. Guardar partida y recargar la escena.
3. Tocar el mostrador → pestaña Congelador → "❄️ Refrigerar Plato" sobre el plato recién cocinado. **No se guarda** (silenciosamente).
4. Repetir guardar/recargar una segunda vez. El plato sigue visible pero ningún comensal lo consume y ningún botón lo retira.

### Corrección propuesta

1. En `DeliveryCounter.PopulateSaveData()` persistir `reheatCount`, `stateChangedTimestampSeconds`, `preservationState`, `isCooked` e `isFrozen/isChilled` en `ReadyDishSaveEntry` (y en `FurnitureSocketHost.PopulateSurfaceSlotsSaveEntry()` para el caso de platos en sockets, `FurnitureSocketHost.cs:1072-1081`).
2. En `DeliveryCounter.RestoreFromSave()` sustituir el `else newDish.ReheatDish()` por una restauración **idempotente** del estado guardado: si `preservationState == Fresh`, no llamar a `ReheatDish()`; asignar directamente los campos (`reheatCount`, `preservationState`, `stateChangedTimestampSeconds`) y aplicar el tinte visual correspondiente sin incrementar contadores.
3. Alternativamente, si se quiere conservar el comportamiento de "recalentar al cargar", no incrementar `reheatCount` en esa ruta (método `RestoreThermalState(...)` separado de `ReheatDish()`).
4. Agregar `else` con `FloatingTextManager.ShowWarning` en `PreservationUI.cs:183` y en `PreservationManager.StorePreparedDish()` cuando `CanBeStored()` falle, para que el jugador reciba feedback.

---

## Bug 2 — GRAVE: plato huérfano al caducar la paciencia del comensal

### Evidencia (`archivo:línea`)

- `Assets/_Projet/Scripts/Customers/CustomerController.cs:1414-1426` — al agotarse la paciencia se llama `StoreUnclaimedDishesForRecipe(orderedDish, false)` **antes** de `LeaveRestaurantRoutine()` (línea 1444, que cambia el estado a `Leaving` en `CustomerController.cs:2351`).
- `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs:71-75` — `StoreUnclaimedDishesForRecipe()` omite explícitamente los platos con `dish.isReserved`.
- `Assets/_Projet/Scripts/Cooking/KitchenActor.cs:212-215` — `RequestServeTable()` marca `order.isDeliveryReserved = true` y `dish.isReserved = true` **antes** de caminar.
- `Assets/_Projet/Scripts/Cooking/KitchenActor.cs:219-227` — `ServingOrderIsValid()` exige `servingCustomer.currentState == CustomerState.WaitingForFood`.
- `Assets/_Projet/Scripts/Cooking/KitchenActor.cs:235-238` — si la orden dejó de ser válida, `ServeTableRoutine()` hace `yield break`.
- `Assets/_Projet/Scripts/Cooking/KitchenActor.cs:263-273` — `ReleaseServingReservations()` pone `servingReservedDish.isReserved = false` y limpia las referencias.
- `Assets/_Projet/Scripts/Cooking/KitchenActor.cs:454-456` — `FinishTask()` siempre invoca `ReleaseServingReservations()` en el `finally` de la coroutine.

### Descripción

Secuencia temporal:

1. El ayudante/chef reserva un plato del mostrador para una mesa (`isReserved = true`) y empieza a caminar.
2. Antes de que llegue, agota la paciencia del comensal. `CustomerController` intenta conservar el plato, pero `StoreUnclaimedDishesForRecipe()` lo **ignora porque está reservado** (`DeliveryCounter.cs:73`). El comensal se va.
3. En el siguiente frame, `ServingOrderIsValid()` falla (el cliente ya no está en `WaitingForFood`), la coroutine termina y `FinishTask()` libera `isReserved = false`.
4. En ese momento ya nadie vuelve a llamar a `StoreUnclaimedDishesForRecipe()`: el plato queda sin reserva, sin comensal y abandonado en `readyDishes` hasta que el jugador intervene manualmente.

### Cómo reproducirlo

1. Contratar ayudante y esperar a que un cliente pida un plato que ya esté en el mostrador.
2. Tocar la mesa para que el actor reserve el plato y comience a caminar.
3. Provocar que el cliente se vaya antes de la entrega (dejar agotar la paciencia, o forzar `currentState` distinto de `WaitingForFood` desde el editor).
4. Verificar en el Inspector `DeliveryCounter.readyDishes`: el plato sigue ahí, con `isReserved = false`, sin consumir y sin haber ido al frío.

### Corrección propuesta

1. En `KitchenActor.ReleaseServingReservations()` (o en un hook desde `FinishTask()`), cuando se libere una reserva cuyo pedido ya no es válido, llamar a:
   `DeliveryCounter.Instance?.StoreUnclaimedDishesForRecipe(servingOrder.recipe, false)` usando una copia local del recipe **antes** de poner `servingOrder = null`.
2. Alternativamente, relajar el filtro de `StoreUnclaimedDishesForRecipe()` para incluir platos reservados **cuyo `targetDinerOrder` pertenece al comensal que abandonó**, y dejar que `KitchenActor` cancele la reserva después.
3. Añadir un barrido periódico en `DeliveryCounter` que conserve platos sin reserva y sin pedido activo (complemento de defensivo, no sustituto del fix puntual).

---

## Bug 3 — GRAVE: el prompt del mostrador promete Guardar en Frío pero no lo hace; feedback ausente

### Evidencia (`archivo:línea`)

- `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs:17` — `InteractionPrompt`:
  ```csharp
  public string InteractionPrompt => readyDishes.Count > 0
      ? $"Mostrador de Entrega ({readyDishes.Count}/{GetEffectiveCapacity()}) - Toca para Guardar en Frío"
      : $"Mostrador de Entrega ({readyDishes.Count}/{GetEffectiveCapacity()})";
  ```
- `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs:27-33` — `Interact()` con platos disponibles **sólo** ejecuta `UI.PreservationUI.Instance.OpenTab(PreservationTab.Congelador)`. Nunca llama a `StoreAllUnclaimedDishesInColdStorage()` (método que sí existe en `DeliveryCounter.cs:40-58`).
- `Assets/_Projet/Scripts/UI/PreservationUI.cs:177-184` — el tab muestra tarjetas con botón "❄️ Refrigerar Plato" que llama a `StorePreparedDish()`. No hay rama `else` con mensaje de error (`PreservationManager.cs:508-545`).

### Descripción

El texto invita al jugador a guardar en frío con un toque, pero el toque abre un menú; luego el botón del menú falla silenciosamente si el plato no cumple `CanBeStored()` (ver Bug 1). El jugador percibe "la interfaz no responde" justo en el paso de recuperación de platos sobrantes, que es el mecanismo anti-pérdida del juego.

### Cómo reproducirlo

1. Cocinar y dejar un plato en el mostrador.
2. Tocar el mostrador: aparece el prompt "Toca para Guardar en Frío", pero al tocar sólo se abre el tab.
3. Pulsar "❄️ Refrigerar Plato": con el Bug 1 activo (tras una recarga) no ocurre nada visible.

### Corrección propuesta

1. Alinear prompt y acción: o bien cambiar el prompt a `"Toca para abrir Conservación"`, o bien hacer que `Interact()` llame a `StoreAllUnclaimedDishesInColdStorage(false)` y muestre un `FloatingTextManager.ShowSuccess/ShowWarning` con el número guardado.
2. Agregar feedback negativo en `PreservationUI.cs:183` y en `PreservationManager.StorePreparedDish()` cuando `CanBeStored()` falle: `"Este plato ya no puede conservarse; deséchalo en el compost"`.

---

## Bug 4 — MENOR: persistencia incompleta del estado térmico en el mostrador

### Evidencia (`archivo:línea`)

- `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs:145-153` y `:163-171` — `ReadyDishSaveEntry` se llena con `heatLevel` pero sin `reheatCount`, `preservationState` ni `stateChangedTimestampSeconds`.
- `Assets/_Projet/Scripts/Cooking/DishInstance.cs:94-99, 277-285` — `Setup()` → `MarkFresh()` fija `stateChangedTimestampSeconds = UtcNowSeconds()` y `reheatCount = 0`, es decir **la edad del plato se reinicia en cada carga**.
- `Assets/_Projet/Scripts/Cooking/DishInstance.cs:259-270` — `IsSafeToServe()` calcula la edad con `now - stateChangedTimestampSeconds`.

### Descripción

Un plato viejo del mostrador "rejuvenece" al cargar: su ventana de frescura vuelve a empezar. Es el efecto opuesto al Bug 1 y delata que el contrato de persistencia del mostrador está incompleto. Afecta al balance (platos que deberían caducar nunca caducan si se guarda/recarga periódicamente).

### Cómo reproducirlo

1. Dejar un plato en el mostrador más de `FreshServingWindowSeconds` (15 min, `PreservationManager.cs:17`) con el juego abierto → deja de ser servible (`IsSafeToServe() == false`).
2. Guardar y recargar → `stateChangedTimestampSeconds` vuelve a `now` → vuelve a ser servible.

### Corrección propuesta

Extender `Save.ReadyDishSaveEntry` con los tres campos y restaurarlos en `DeliveryCounter.RestoreFromSave()` exactamente como ya hace `FurnitureSocketHost.InstantiateRestoredSlotItem()` con `heatLevel` (`FurnitureSocketHost.cs:1176`). Aplicar el mismo criterio a `kitchenCarriedDishes` (`KitchenActor.PopulateCarrySaveData()`, `KitchenActor.cs:581-594`).

---

## SOSPECHAS (no verificadas en ejecución)

1. **Temporizadores de estaciones `Craft` dependientes de un único manager.** `CraftingStation.TickCrafting()` (`CraftingStation.cs:79-102`) sólo avanza desde `CraftingManager.CentralizedCraftingTickRoutine()` (`CraftingManager.cs:57-72`), que arranca en `Start()` (`CraftingManager.cs:51-55`). `CraftingStation.Start()` (`CraftingStation.cs:58-66`) sólo se registra si `CraftingManager.Instance != null`. `RestaurantBootstrap` sí lo crea (`RestaurantBootstrap.cs:457-460`), por lo que en `02_Restaurant` debería estar presente; **no verifiqué** qué ocurre si la escena se abre directamente sin bootstrap o si el manager se destruye: la estación quedaría en `Crafting` con `BlocksBuilding == true` (`ApplianceWorkstation.cs:58`) y no se podría vender/mover ni reiniciar.

2. **Sockets de cocción y bandeja con ids no canónicos.** `CookingStation.TryAcquireCookingSocket()` (`CookingStation.cs:156-172`) busca `Hornilla` o `Cubierta`; `DeliveryCounter.RealignDishesWithSockets()` (`DeliveryCounter.cs:423-449`) sólo dibuja bajoplatos para `bandeja_1..3`. **No verifiqué** los ids reales definidos en los `StationSO`/`FurnitureSO` ni en el prefab del mostrador. Si difieren, los platos en cocción/emplatado pueden caer en el branch `else` (`CookingStation.cs:390-395`, `DeliveryCounter.cs:551-569`) con `sortingOrder` calculado desde el renderer en lugar del canónico 9/10 (R10, regla 10 del AGENTS.md).

3. **Aparatos sobre mesones: marcas de montaje.** `KitchenWorkSurface.Mount()` (`KitchenWorkSurface.cs:20-31`) y `FurnitureSocketHost.MountGridObject()` (`FurnitureSocketHost.cs:525-567`) gestionan `SurfaceHost`/`SocketSurfaceHost`/`AwaitingSurface`. `BuildManager.SellObject()`/`StoreObject()` (`BuildManager.cs:700-751`, `:753-828`) bloquean vender si `appliance.BlocksBuilding`, estación no `Idle` o mostrador con platos, y desvinculan ocupantes (`BuildManager.cs:835-842`). **No verifiqué en escena** si todos los `FurnitureSO` de microondas/procesador/molino declaran `requiresWorkSurface` (`KitchenFurniturePresentation.cs:21-26`); si alguno no lo declara, `ApplianceWorkstation.Check()` (`ApplianceWorkstation.cs:149`) no exigiría mesón y podría operar un aparato "flotando" en el piso.

4. **Selección de actor al recoger.** `CookingStation.CollectFinishedDish()` (`CookingStation.cs:356-361`) usa siempre `KitchenActor.DefaultActor`, no el actor que tiene `ReservePickup()`. Si el plato está reservado por el ayudante y el chef es el actor seleccionado, se muestra "Chef ocupado, sin ruta o mesón lleno" aunque el ayudante esté en camino. **No verifiqué** la frecuencia real de este escenario ni si el mensaje confunde al jugador de forma material.

5. **NRE defensivo en el panel de cocina.** `CookStationUI.OpenForStation()` (`CookStationUI.cs:265`) llama a `RecipeManager.Instance.IsRecipeUnlocked(...)` dentro de `FindIndex` sin revalidar el singleton, aunque el bloque anterior (`:259`) sólo puebla `recipes` si `RecipeManager.Instance != null`. **No verifiqué** un estado en el que `recipes` quede con datos de una apertura previa y el singleton sea nulo (cambio de escena); el riesgo parece bajo.

---

## Verificación NO realizada (transparencia)

- No se abrió ni ejecutó Unity; por tanto **no se confirmaron en runtime** ninguna de las repro‑pasos, ni se inspeccionaron los `.unity`, prefabs o `.asset` para validar los ids de sockets y banderas `requiresWorkSurface`.
- No se ejecutaron los tests `CookingTransactionEditModeTests`, `FurnitureSocketEditModeTests`, `KitchenContinuityEditModeTests` ni `GameplayIntegrationEditModeTests`. De la búsqueda estática (`grep` sobre `CookingTransactionEditModeTests.cs`) se desprende que **no existe cobertura** de `RestoreFromSave`/`ReheatDish`/`reheatCount` para platos del mostrador, lo que explica que el Bug 1 haya pasado desapercibido.
- No se revisó la ciudad `05_Vicuna` (fuera de alcance por instructivo).

---

## Prioridad recomendada para el lanzamiento

1. **Bug 1 (BLOQUEANTE)** — debe corregirse antes de cualquier build: es el único que deja el mostrador inutilizable de forma progresiva y desactiva la red anti-pérdida de platos.
2. **Bug 2 (GRAVE)** — afecta directamente la sensación de "restaurante ordenado": platos fantasma ocupando el mesón de entrega.
3. **Bug 3 (GRAVE)** — corrección cheap de UX/feedback; se puede resolver junto con el Bug 1.
4. **Bug 4 (MENOR)** — cerrar el contrato de persistencia térmica en el mismo parche que el Bug 1.
