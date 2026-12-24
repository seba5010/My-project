# QA_COCCION_ESTADOS — Auditoría de Cocción y Estados

- **Fecha**: 2026-12-24
- **Alcance auditado**:
  - `Assets/_Projet/Scripts/Cooking/CookingStation.cs`
  - `Assets/_Projet/Scripts/Cooking/KitchenActor.cs`
  - `Assets/_Projet/Scripts/UI/CookStationUI.cs`
  - `Assets/_Projet/Scripts/Cooking/DishInstance.cs`
- **Restricciones respetadas**: Sin ejecución de Unity, sin comandos git destructivos ni commits/push, sin tocar `SaveData.cs`, `SaveManager.cs`, `QuestSO.cs`, arte, escenas, tiempos ni fórmulas de economía.

---

## 1. Resultados de Auditoría por Criterio

| # | Criterio auditado | Estado | Evidencia en código |
|---|---|---|---|
| 1 | Iniciar cocción descuenta ingredientes una sola vez (doble toque no cobra dos veces) | **APROBADO** | `CookStationUI.BeginSelected()` llama `CookingStation.StartCooking()` y cierra el panel; `CookingStation.ReservePreparation()` exige `TaskOwner == null && currentState == StationState.Idle` y cambia a `Preparing`. `CommitCooking()` exige `actor == TaskOwner && currentState == StationState.Preparing` y usa la guarda reentrante `committing = true` alrededor de `InventoryManager.ConsumeIngredients()`, pasando luego a `Cooking` y liberando `TaskOwner`. |
| 2 | Cancelar o salir de la estación a medias es coherente con los ingredientes y no deja la estación ocupada | **APROBADO** | Los ingredientes no se descuentan durante `Preparing`, sino recién en `CommitCooking()`. Al cancelar (`KitchenActor.CancelTask()` / `FinishTask()`) o abortar ruta/timeout, `CookingStation.ReleaseTask(actor)` invoca `ResetStation()`, devolviendo `currentState = Idle`, `TaskOwner = null`, `currentRecipe = null` y liberando sockets/visuales. |
| 3 | Plato listo que no se retira a tiempo pasa a quemado una sola vez y no queda en estado intermedio | **APROBADO** | `CookingStation.Update()` y `AdvanceSuspendedTime()` evalúan `currentState == StationState.DishReady && currentRecipe.canSpoilOnStation && readyElapsed >= GraceSeconds` y llaman `BurnDish()`, que cambia `currentState = StationState.Burnt`, marca `finishedDish.isCooked = false` y dispara `GameEvents.TriggerDishBurnt(this)` una sola vez. En `Burnt`, los ciclos posteriores no vuelven a entrar a `Cooking` ni `DishReady`. Si un actor iba en camino a recogerlo, `TakeFinishedDish()` / `CollectPreparedIngredient()` rechazan la recogida y `FinishTask()` libera `TaskOwner`. |
| 4 | Retirar el plato con el inventario o la bandeja llena no lo pierde ni lo duplica | **APROBADO** | Para insumos (`outputIngredient != null`), `CollectPreparedIngredient()` bloquea reentrancia limpiando temporalmente `finishedDish`, pero si `InventoryManager.AddItem()` falla o no alcanza `outputAmount`, revierte cualquier adición parcial con `RemoveItem()`, restaura `finishedDish`, mantiene `StationState.DishReady` y `ReleaseTask()` solo limpia `TaskOwner`. Para platos servibles, `TryRequestCollect()` verifica `DeliveryCounter.TryReserveKitchenSlot()` antes de retirar; si el mostrador está lleno rechaza antes de tocar la estación. Si `DepositKitchenDish()` falla en tránsito, `KitchenActor` conserva `CarriedDish` (o lo pasa a `worker.carryingDish` en `FinishTask()`), y `DeliveryCounter.PlaceDish()` impide duplicados con `readyDishes.Contains(dish)`. |
| 5 | Varias estaciones cocinando a la vez con jugador y ayudante no se roban el plato ni el `TaskOwner` | **APROBADO** | `TaskOwner` es exclusivo por instancia de `CookingStation`. `ReservePreparation()`, `ReservePickup()` y `ReserveCleaning()` exigen `TaskOwner == null`. `CommitCooking()`, `TakeFinishedDish()`, `CollectPreparedIngredient()`, `FinishCleaning()` y `ReleaseTask()` validan `TaskOwner == actor`. El estado de ruta y `CarriedDish` es por instancia de `KitchenActor`. |
| 6 | Pausar el juego congela los temporizadores de cocción y quemado | **APROBADO** | `CookingStation.Update()` inicia con `if (Time.timeScale <= 0f) return;`, congelando tanto `currentCookTimer` (`Cooking`) como `readyElapsed` (`DishReady`) y evitando transiciones mientras el juego está en pausa. |
| 7 | Guardar y recargar con algo cocinando no duplica ni pierde el plato | **APROBADO** | `CookingStation.PopulateAllStationsSaveData()` serializa estaciones activas (`Cooking`, `DishReady`, `Burnt`, `Cleaning`) usando `CookingRules.MarkLiveSnapshot()`. `RestoreStationState()` verifica `currentState == StationState.Idle` (idempotente ante recargas repetidas), restaura `Cooking` sin duplicar `finishedDish` o reconstruye `finishedDish` único en `DishReady`/`Burnt`, y `DishInstance.RestoreThermalState()` es idempotente. |

---

## 2. Bugs Confirmados y Parches Aplicados

No se detectaron bugs reales en los 4 archivos auditados respecto a los 7 criterios evaluados; por directiva de no introducir cambios especulativos, no se modificaron archivos de producción.

---

## 3. Pruebas EditMode Agregadas

- **Archivo**: `Assets/_Projet/Scripts/Core/Editor/CoccionEstadosEditModeTests.cs`
- **Categoría**: `[Category("QA_COCCION_ESTADOS")]`
- **Diseño**:
  - `MockSaveManager : SaveManager` con `CurrentSave` en memoria.
  - Limpieza de singletons previos con `DestroyImmediate` antes de `Awake`.
  - `TearDown` protegido con `try / finally` para restaurar `Time.timeScale`, listas estáticas y destruir objetos creados.
  - 7 pruebas unitarias cubriendo cada escenario de la auditoría:
    1. `IniciarCoccion_DobleToqueODobleLlamada_DescuentaIngredientesUnaSolaVez`
    2. `CancelarCoccionAMedias_DurantePreparacion_NoPierdeIngredientesYLiberaEstacion`
    3. `PlatoListoSinRetirar_PasaAQuemadoUnaSolaVezSinEstadoIntermedio`
    4. `RetirarPlato_ConInventarioOBandejaLlena_NoPierdeNiDuplica`
    5. `VariasEstacionesSimultaneas_JugadorYAyudante_NoSeRobanPlatoNiTaskOwner`
    6. `PausarJuego_TimeScaleCero_CongelaTemporizadoresDeCoccionYQuemado`
    7. `GuardarYRecargar_ConEstacionCocinandoYLista_NoDuplicaNiPierdePlato`

---

## 4. Validación de Compilación (`precompila.py`)

`python Reports/Dispatch/precompila.py` ejecutado tras la creación de `CoccionEstadosEditModeTests.cs` con **0 errores**:

- `Assembly-CSharp: 0 errores (7 archivos nuevos)`
- `Assembly-CSharp-Editor: 0 errores (171 archivos nuevos)`
- `Jugador-PC: 0 errores (7 archivos nuevos)`
- `Jugador-Android: 0 errores (7 archivos nuevos)`
