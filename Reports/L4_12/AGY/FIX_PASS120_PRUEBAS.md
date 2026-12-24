# FIX_PASS120_PRUEBAS

**Fecha:** 2026-12-24  
**Alcance:** Corrección de pruebas EditMode tras los hallazgos de `Reports/L4_12/pass120/fallas_detalle.txt` y `Reports/L4_12/pass120/editmode.xml`.  
**No tocado:** `TutorialManager`, `PrologueController` ni sus pruebas, código de producción, arte, escenas, `SaveData`, recompensas o fórmulas de economía. Sin comandos `git` destructivos ni `commit/push/add`.

## Diagnóstico y correcciones por prueba

### 1. `ClientesCicloEditModeTests.Patience_Applies06FactorWhileKitchenWorksOrder`
- **Archivo:** `Assets/_Projet/Scripts/Core/Editor/ClientesCicloEditModeTests.cs`
- **Falla en pass120:** `System.ArgumentException : Set Method not found for 'State'` al invocar `typeof(CookingStation).GetProperty("State")?.SetValue(station, StationState.Cooking)`.
- **Causa:** En `CookingStation.cs`, `State` es una propiedad de solo lectura (`public StationState State => currentState;`) respaldada por el campo público `public StationState currentState`.
- **Corrección:** Reemplazado por asignación directa `station.currentState = StationState.Cooking;`.

### 2. `CoccionFlujoEditModeTests.OrderBoard_MarksSingleOrderReadyOnDishReady_AndRevertsIfBurnt`
- **Archivo:** `Assets/_Projet/Scripts/Core/Editor/CoccionFlujoEditModeTests.cs` (sin cambios) y revisión de `Assets/_Projet/Scripts/UI/OrderBoardService.cs` + `Assets/_Projet/Scripts/Cooking/CookingStation.cs`.
- **Análisis:** La prueba espera `OrderBoardService.OrderState.Pending` tras quemar el plato en estación (`station.AdvanceSuspendedTime(station.GraceSeconds)`). En el código actual (`FIX_COMANDAS_LISTO.md`, hallazgo H4), `CookingStation.BurnDish()` mantiene `finishedDish` y `currentRecipe` no nulos y dispara `GameEvents.TriggerDishBurnt(this)`, y `OrderBoardService.OnDishBurntHandler` revierte la comanda vinculada (`orderInfo.readyDish == burntDish`) a `OrderState.Pending`. Tanto el código de `OrderBoardService` como la aserción de la prueba coinciden con el comportamiento esperado (un plato quemado tras estar listo devuelve la comanda a `Pending`).

### 3. `ExpansionesFlujoEditModeTests.ExpansionUI_ClickUnlock_RespectsInsufficientCoins_AndCompletesValidPurchase`
- **Archivo:** `Assets/_Projet/Scripts/Core/Editor/ExpansionesFlujoEditModeTests.cs`
- **Falla en pass120:** `La compra debe completarse. Expected: True But was: False`.
- **Causa:** `ExpansionUI.Open(ExpansionSO)` registra `openedFrame = Time.frameCount;` y `ExpansionUI.OnUnlockClicked()` ignora clics en el mismo frame (`if (Time.frameCount == openedFrame) return;`). En EditMode `Time.frameCount` no avanza dentro de un método `[Test]` síncrono, por lo que `OnUnlockClicked` retornaba temprano.
- **Corrección:** Antes de invocar `OnUnlockClicked` (tanto en el caso de saldo insuficiente como en el de saldo exacto), se simula el avance de frame con `SetInstanceField(ui, "openedFrame", Time.frameCount - 1);`.

### 4. `ExpansionesFlujoEditModeTests.ReloadViaStart_WithAllFourExpansionsSaved_OpensAllRooms_HidesSigns_AndPreventsDoubleCharge`
- **Archivo:** `Assets/_Projet/Scripts/Core/Editor/ExpansionesFlujoEditModeTests.cs`
- **Falla en pass120:** `TargetInvocationException -> NullReferenceException` en `GridManager.LockZoneArea` (`GridManager.cs:410`) llamado desde `ExpansionManager.ApplyInitialLockState()` durante `InvokeInstanceMethod(expManager, "Start")`.
- **Causa:** En EditMode `AddComponent<GridManager>()` no ejecuta `Awake()`, por lo que `grid.InitializeGrid()` no se había ejecutado y la matriz `cells` estaba `null`.
- **Corrección:** Se llama explícitamente `grid.InitializeGrid();` inmediatamente después de `gridGO.AddComponent<GridManager>();`.

## Verificación
- Ejecutado `python Reports/Dispatch/precompila.py` tras las ediciones finales: **0 errores** en las 4 configuraciones (`Assembly-CSharp`, `Assembly-CSharp-Editor`, `Jugador-PC`, `Jugador-Android`).
- Unity no fue ejecutado (según restricción); pendiente re-ejecución de pruebas EditMode en Unity para confirmar en runtime de editor.
