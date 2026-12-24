# FIX_PASS119 — Corrección de 6 Fallos de la Pasada 119

**Fecha**: 2026-12-24  
**Origen**: `Reports/L4_12/pass119/fallas_detalle.txt`  
**Verificación de compilación**: `python Reports/Dispatch/precompila.py` → **0 errores en las 4 configuraciones**.

---

## Resumen de Fallas y Correcciones

### 1. `AyudanteTareasEditModeTests.ReleaseReservations_ValidOrderLeavesDishOnCounterForReassignment`
- **Archivo**: `Assets/_Projet/Scripts/Core/Editor/AyudanteTareasEditModeTests.cs`
- **Causa**: La prueba invocaba `InvokeLifecycle(preservation, "Awake")` sobre `PreservationManager`. `PreservationManager.Awake()` llama a `DontDestroyOnLoad(gameObject)`, lo cual lanza `InvalidOperationException` en EditMode.
- **Arreglo**: Se reemplazó `InvokeLifecycle(preservation, "Awake")` por la asignación directa de la instancia estática mediante el helper existente `InstanceField(typeof(PreservationManager)).SetValue(null, preservation)`, evitando ejecutar `Awake()` en EditMode.

### 2 y 3. `ExpansionesFlujoEditModeTests` (`ExpansionUI_ClickUnlock_RespectsInsufficientCoins_AndCompletesValidPurchase` y `ReloadViaStart_WithAllFourExpansionsSaved_OpensAllRooms_HidesSigns_AndPreventsDoubleCharge`)
- **Archivo**: `Assets/_Projet/Scripts/Core/Editor/ExpansionesFlujoEditModeTests.cs`
- **Causa**: `CreateMasteryManager(int stars)` intentaba asignar por reflexión el campo `RecipeMasteryManager.totalMasteryStars`, pero `RecipeMasteryManager` calcula el total dinámicamente mediante `GetTotalMasteryStars() => SumStars(records)` a partir del diccionario privado `records` (`Dictionary<string, RecipeMasteryRecord>`).
- **Arreglo**: Se actualizó `CreateMasteryManager(int stars)` para inicializar el campo privado `records` con una entrada `RecipeMasteryManager.RecipeMasteryRecord` cuya propiedad `masteryStars` equivale a `stars`.

### 4. `GuardarTrasComprasEditModeTests.SourceCode_AllPurchaseAndRewardMethods_CallRequestSaveSoon`
- **Archivo**: `Assets/_Projet/Scripts/Core/Editor/GuardarTrasComprasEditModeTests.cs`
- **Causa**: La prueba buscaba `RequestSaveSoon("compra_tienda_directa")` dentro de `public bool TryOrder(` en `Assets/_Projet/Scripts/Phone/PhoneShopService.cs`. Sin embargo, `TryOrder` delega la ejecución transaccional en `private bool ExecuteOrder(IngredientSO requested, int quantity, PhoneDeliveryMode mode, out string message)`, donde sí existe `SaveManager.Instance?.RequestSaveSoon("compra_tienda_directa");` (de forma análoga a `TryCheckoutCart` → `ExecuteCheckoutCart`).
- **Arreglo**: Se actualizó la firma inspeccionada en la prueba de `"public bool TryOrder("` a `"private bool ExecuteOrder("`.

### 5. `QaAyudanteTareasEditModeTests.PausedTick_KeepsReservationAndDoesNotStartAnotherTask` (prueba antigua)
- **Archivo**: `Assets/_Projet/Scripts/Workers/WorkerController.cs`
- **Causa**: En `TickWork(float deltaTime)`, cuando `activeTaskRoutine == null` y `carryingDish == null`, el bloque `if (currentState != WorkerState.Idle) ReleaseReservations();` liberaba una reserva activa sin corrutina (como la creada por `TryReserveOrderTaking`) y permitía que `if (currentState == WorkerState.Idle) CheckForWork();` iniciara inmediatamente una segunda tarea sobre la misma reserva.
- **Arreglo**: Se eliminó la liberación automática dentro de `TickWork`, dejando `else if (currentState == WorkerState.Idle) CheckForWork();`, de modo que una reserva activa sin `activeTaskRoutine` se conserva y no se inicia otra tarea sobre ella.

### 6. `RutasClientes2EditModeTests.PerimetroLejano_NoCuentaComoSalida` (prueba antigua)
- **Archivo**: `Assets/_Projet/Scripts/Customers/CustomerController.cs`
- **Causa**: `WalkToRoutine` cambió su firma a 4 parámetros con valores opcionales (`targetGrid`, `onComplete`, `keepWalkingCondition`, `onStuckGiveUp`). Al invocarla por reflexión con 2 argumentos en `RutasClientes2EditModeTests.Routine(customer, "WalkToRoutine", customer.exitGridPos, new Action<bool>(...))`, .NET lanzó `TargetParameterCountException`.
- **Arreglo**: Se restauró `private IEnumerator WalkToRoutine(Vector2Int targetGrid, System.Action<bool> onComplete)` con exactamente 2 parámetros delegando a `WalkToRoutineCore(...)`, y se actualizaron los 4 llamadores internos de 3–4 argumentos en `CustomerController.cs` para usar `WalkToRoutineCore(...)` (sin duplicar el nombre `WalkToRoutine`, evitando `AmbiguousMatchException` en reflexión).

---

## Verificación

Comando ejecutado:
```powershell
python Reports/Dispatch/precompila.py
```
Resultado:
- `Assembly-CSharp`: 0 errores (7 archivos nuevos)
- `Assembly-CSharp-Editor`: 0 errores (112 archivos nuevos)
- `Jugador-PC`: 0 errores (7 archivos nuevos)
- `Jugador-Android`: 0 errores (7 archivos nuevos)
