# Informe QA_PERSONAL — Contratación y Gestión de Personal (`02_Restaurant`)

## 1. Alcance Revisado
Se auditó el flujo completo de contratación, relevo, despido, uniformes, exclusión de dummies y elegibilidad de clientes en `02_Restaurant`:
- Botón `PERSONAL` en HUD (`Assets/_Projet/Scripts/UI/HUDController.cs`, `Assets/_Projet/Scripts/UI/RestaurantHUDPresentation.cs`) y acceso desde el teléfono (`Assets/_Projet/Scripts/UI/PhoneUIController.Apps.cs`).
- Menú de personal (`Assets/_Projet/Scripts/UI/StaffMenuUI.cs`) e invitación/contratación (`Assets/_Projet/Scripts/UI/HelperIntroDialogUI.cs`).
- Gestor de trabajadores y ciclo de vida en cocina (`Assets/_Projet/Scripts/Managers/WorkerManager.cs`, `Assets/_Projet/Scripts/Workers/WorkerController.cs`, `Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs`).
- Pool de clientes y exclusiones (`Assets/_Projet/Scripts/Managers/CustomerManager.cs`).
- Uniformes y validación de elenco (`Assets/_Projet/Scripts/ScriptableObjects/CharacterSO.cs`, `Assets/_Projet/Scripts/Characters/CharacterAppearanceController.cs`, `Assets/_Projet/Scripts/Save/SaveData_Chapters.cs`).

## 2. Lista de Bugs Encontrados
No se encontraron bugs confirmados en la lógica actual de runtime tras la inspección del código:
1. **Cobro al contratar ayudante**: `HelperIntroDialogUI.TryHireHelper` y `StaffMenuUI.OnConfirmSelectionClicked` no cobran oro ni duplican cobros al contratar un ayudante del elenco (`Friends`). El campo `WorkerSO.hireCost` únicamente se inicializa en `ChileEconomyPrices.ApplyToLoadedResources` sobre assets heredados de `Resources/Workers` y no se descuenta en la contratación de ayudantes.
2. **Sueldos diarios**: No existe un sistema de descuento automático de sueldos diarios sobre el saldo del jugador (`DayStatsTracker`, `WorldClockManager`, `RestaurantOperatingManager`), por lo que no se producen descuentos dobles ni saldos negativos por nómina.
3. **Despedir o cambiar de ayudante (reservas y duplicados)**:
   - `StaffMenuUI.OnDismissHelperClicked` limpia `selectedHelperCharacterID` y llama a `WorkerManager.Instance.ReconcileHelper`.
   - `WorkerManager.ApplyHelper` recorre `activeWorkers` en orden inverso, elimina referencias nulas/duplicadas y llama a `DespawnWorker` sobre el ayudante saliente.
   - `WorkerManager.DespawnWorker` invoca `worker.ReleaseReservations()` (liberando `currentlyReservedDish`, `currentlyReservedDinerOrder`, `currentlyReservedTable`, `carryingDish`, tareas de `KitchenActor` y estaciones de `CookingStation`), remueve el trabajador de `activeWorkers`, libera `runtimeHelperData` y destruye el `GameObject`.
4. **Elenco oficial (`Resources/Characters`), cero dummies y cocina vacía sin contrato**:
   - `SaveData.ResolveHelper` exige un `CharacterSO` válido en `Resources/Characters` con `selectableAsHelper` y al menos un uniforme de chef completo, excluyendo al protagonista.
   - `WorkerManager.SpawnWorker` rechaza cualquier `WorkerSO` que no coincida con `worker_{helper.characterID}`.
   - `WorkerManager.ReconcileHelper` despawnea todos los workers cuando `helper == null`.
   - `RestaurantBootstrap.DisableRestaurantSceneDummyWorkers` desactiva dummies de escena (`Worker_Tomas`, `Worker_Helper` no gestionados).
5. **Exclusión del pool de clientes y reincorporación del ayudante anterior**:
   - `CustomerManager.GetExcludedDinerIdentities` excluye tanto al protagonista (`selectedPlayerCharacterID` y su `CharacterSO`) como al ayudante activo (`save.ResolveHelper()`), aplicándose en `GetEligibleFriendIds`, `GetEligibleFriends`, `SelectEligibleFriendAppearance`, `TrySpawnCustomerParty` y `RestoreDinersAtTables`.
   - Al cambiar o despedir al ayudante, `save.ResolveHelper()` deja de incluir al ayudante anterior, por lo que vuelve a ser elegible como cliente de inmediato.
6. **Uniformes de chef del ayudante**:
   - `HelperIntroDialogUI.TryHireHelper`, `StaffMenuUI.SetCurrentHelperOutfit` y `WorkerManager.ReconcileHelper` restringen los uniformes a `CharacterOutfit.ChefWhite` y `CharacterOutfit.ChefBlack` validando `HasCompleteOutfit`, y `CharacterAppearanceController.ApplyCharacter` aplica el `AnimatorController` y sprite correspondientes.

## 3. Archivos Cambiados / Creados
- **Creado**: `Assets/_Projet/Scripts/Core/Editor/PersonalEditModeTests.cs` (nuevas pruebas EditMode).
- **Creado**: `Reports/L4_12/AGY/QA_PERSONAL.md` (este informe).
- No se modificaron scripts de runtime, escenas, arte, `SaveData.cs`, `SaveManager.cs`, `QuestSO.cs` ni fórmulas de economía.

## 4. Pruebas Agregadas
Archivo: `Assets/_Projet/Scripts/Core/Editor/PersonalEditModeTests.cs` (categoría `[Category("L4_12_QA_PERSONAL")]`).
Nota: Unity no fue ejecutado por restricción explícita de la tarea; las pruebas quedaron escritas y listas para ejecutarse en EditMode Test Runner.
- `HireHelper_DoesNotDoubleChargeOrRequireNegativeBalance_AndInstantiatesSingleCastHelper`: verifica contratación con `MockSaveManager` (sin escritura en disco ni cobro doble), creación de un único `WorkerController` del elenco real y asignación de uniforme.
- `ReconcileHelper_WithoutHiredHelper_LeavesNoNpcInKitchen_AndRejectsDummies`: verifica desactivación de `Worker_Tomas`, rechazo de `SpawnWorker` con `WorkerSO` dummy y limpieza total sin ayudante contratado.
- `ChangeAndDismissHelper_DespawnsPreviousWorker_ReleasesReservations_AndRestoresCustomerEligibility`: verifica relevo y despido vía `StaffMenuUI`, destrucción del ayudante previo sin duplicados, liberación de reservas de mesa y plato, exclusión de jugador/ayudante activo en `CustomerManager.GetEligibleFriendIds` y retorno del ayudante anterior/despedido al pool de clientes.
- `HelperChefOutfits_RejectNormalOutfit_AndSwitchBetweenBlackAndWhite`: verifica rechazo de `CharacterOutfit.Normal` y cambio entre `ChefWhite` y `ChefBlack`.
