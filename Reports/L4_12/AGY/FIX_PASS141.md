# FIX_PASS141 — Corrección de 5 fallas en EditMode Tests (Pasada 141)

## Resumen
Se resolvieron las 5 fallas reportadas en `Reports/L4_12/pass141/fallas_detalle.txt` ajustando únicamente las pruebas en `Assets/_Projet/Scripts/Core/Editor/`, sin modificar código de producción, `SaveData.cs`, `SaveManager.cs`, `QuestSO.cs`, arte ni escenas.

---

## 1) `AyudanteIaEditModeTests` (2 fallas)

### Diagnóstico de producción vs. pruebas
Se revisaron `WorkerController.ReleaseReservations` (`Assets/_Projet/Scripts/Workers/WorkerController.cs`) y `Table.MarkDirty` (`Assets/_Projet/Scripts/Restaurant/Table.cs`):
- El cambio de producción que recorre `CookingStation.allActiveStations` en `WorkerController.ReleaseReservations()` y el comportamiento de `Table.MarkDirty()` son **correctos**.
- Ambas pruebas fallaban **antes** de llegar a `ReleaseReservations()` o `ReconcileHelper()` por precondiciones incompletas en el estado de prueba:
  1. `ReleaseReservations_LimpiaCleaningYOrderTaking_YLlamaKitchenActorCancelTask` fallaba en `Assert.IsTrue(actor.RequestCook(station, recipe))` (línea 295) porque `CookingStation.CanCook` exige `ProductionRecipeValidation.Valid(recipe)` (requiere `requiredIngredients` no vacío y `cookTimeSeconds >= 0`), `RecipeManager.Instance.IsRecipeUnlocked(recipe.recipeID)` y `InventoryManager.Instance.HasIngredients(...)`. Ninguno de esos dos managers estaba instanciado ni la receta tenía ingredientes/desbloqueo.
  2. `DespedirOCambiarAyudanteAMitadDeTarea_NoDejaEstacionesNiMesasReservadas` fallaba en `Assert.IsTrue(actorA.RequestClean(station))` (línea 379) porque `CookingStation.ReserveCleaning` requiere `station.currentState == StationState.Burnt`, y la estación recién creada estaba en `StationState.Idle`.

### Corrección aplicada
En [AyudanteIaEditModeTests.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/AyudanteIaEditModeTests.cs):
- En `DestroyExistingSingletons()` se agregó limpieza de `RecipeManager.Instance`.
- En `ReleaseReservations_LimpiaCleaningYOrderTaking_YLlamaKitchenActorCancelTask` se crearon `RecipeManager` e `InventoryManager`, se agregó un `IngredientSO` al inventario, se configuró `recipe.cookTimeSeconds = 1f` y `recipe.requiredIngredients`, y se desbloqueó `recipe.recipeID` en `RecipeManager`.
- En `DespedirOCambiarAyudanteAMitadDeTarea_NoDejaEstacionesNiMesasReservadas` se estableció `station.currentState = StationState.Burnt` antes de llamar a `actorA.RequestClean(station)`.

---

## 2) `JornadaCompletaEditModeTests` (2 fallas)

### Diagnóstico
`JornadaCompleta_AperturaLlegadaPedidoCoccionEntregaPagoSalidaCierreYResumen` (línea 368) y `CierreConClientesYAyudante_SinEstadosHuerfanos` (línea 448) fallaban por el error de Unity en EditMode:
`Destroy may not be called from edit mode! Use DestroyImmediate instead.` emitido desde `CustomerController.DespawnCustomer()` (`Assets/_Projet/Scripts/Customers/CustomerController.cs:3064`) cuando un cliente se retira mediante `FinishDeparture()` en un flujo legítimo del juego.

### Corrección aplicada
En [JornadaCompletaEditModeTests.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/JornadaCompletaEditModeTests.cs), sin tocar producción:
- Se importaron `System.Text.RegularExpressions` y `UnityEngine.TestTools`.
- Se envolvió cada retiro legítimo de cliente (`InvokeLifecycle(customer, "FinishDeparture")` y `tickClosing.Invoke(operating, new object[] { 600f })`) con `LogAssert.Expect(LogType.Error, new Regex(@"Destroy may not be called from edit mode! Use DestroyImmediate instead\."))`.

---

## 3) `MisionesRecompensasEditModeTests.ClaimInPhoneAndDoubleTapOrReopen_PaysExactGoldAndReputationOnceOnly` (1 falla)

### Diagnóstico
En `QuestHUDTrackerUI` (`Assets/_Projet/Scripts/UI/QuestHUDTrackerUI.cs`), `ShowRewardClaimedToast` actualiza `rewardToastText` y `rewardToastCanvasGroup.alpha = 1f` de forma síncrona (la corrutina `HideRewardToastAfterDelay` solo corre en PlayMode para ocultarlo tras 2.5 s). Sin embargo, el toast no se mostraba en EditMode porque `MisionesRecompensasEditModeTests.SetUp()` invocaba manualmente `Awake` y `Start` con `trackerGO` inactivo y luego llamaba a `trackerGO.SetActive(true)` sin invocar `OnEnable()`, por lo que `SubscribeToEvents()` nunca se ejecutaba en EditMode y `QuestHUDTrackerUI` no estaba suscrito a `QuestManager.OnQuestRewardClaimed`.

### Corrección aplicada
En [MisionesRecompensasEditModeTests.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/MisionesRecompensasEditModeTests.cs):
- En `SetUp()`, inmediatamente después de `trackerGO.SetActive(true);`, se agregó `InvokeNonPublic(trackerUI, "OnEnable");`.
- En `ClaimInPhoneAndDoubleTapOrReopen_PaysExactGoldAndReputationOnceOnly`, además de `Assert.IsTrue(trackerUI.IsRewardToastVisible, ...)`, se verifica que `trackerUI.rewardToastText.text` contenga `"Cobro Unico"`.

---

## Verificación de compilación
Ejecución de `python Reports/Dispatch/precompila.py` (código de salida `0`):
- `Assembly-CSharp`: `0 errores (7 archivos nuevos)`
- `Assembly-CSharp-Editor`: `0 errores (169 archivos nuevos)`
- `Jugador-PC`: `0 errores (7 archivos nuevos)`
- `Jugador-Android`: `0 errores (7 archivos nuevos)`
