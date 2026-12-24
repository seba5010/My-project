# QA_CONTRATAR_AYUDANTE — Revisión de Flujo de Contratación de Ayudante

## 1. Alcance y Reglas Verificadas
Se revisó en código el flujo completo de contratación, relevo, exclusión de comensales, uniforme de chef y persistencia del ayudante sin ejecutar Unity ni modificar `SaveData`, arte, escenas, precios ni fórmulas económicas:

1. **`HelperIntroDialogUI` (`helperIntroCustomersRequired` y disparo único)**:
   - `CustomerManager.HandleCustomerServed` (`Assets/_Projet/Scripts/Managers/CustomerManager.cs`) incrementa `saveData.customersServedTotal` y dispara `HelperIntroDialogUI.ShowIfAvailable()` cuando `!hired && !saveData.helperIntroTriggered && saveData.customersServedTotal >= helperIntroCustomersRequired` (`helperIntroCustomersRequired = 3`).
   - Si ya existe ayudante contratado (`HasHiredHelper`), marca `helperIntroTriggered = true` y no abre el diálogo.
   - Al aceptar (`TryHireHelper`) o rechazar (`RejectStrangerOffer`), se persiste `helperIntroTriggered = true`.
2. **Elección de ayudante en el elenco de Friends (`CharacterCatalog`)**:
   - `HelperIntroDialogUI.GetEligibleHelperFriends()` consulta `CharacterCatalog.GetIds(CharacterFilter.Helper)` (`Assets/_Projet/Resources/Characters/character_index.json` tiene `tomas` con `selectableAsHelper = false`), filtra por `ch.selectableAsHelper`, exige al menos un uniforme de chef completo (`ChefWhite` o `ChefBlack`) y excluye `selectedPlayerCharacterID`.
   - Nunca instancia un dummy ni al mono Tomás (`RestaurantBootstrap.DisableRestaurantSceneDummyWorkers` desactiva `Worker_Tomas` / `Worker_Helper` si no están gestionados por `WorkerManager`).
3. **Cobro / costo de contratación**:
   - En el flujo actual de Friends (`HelperIntroDialogUI.TryHireHelper`, `StaffMenuUI.OnConfirmSelectionClicked`), la contratación y el relevo de un Friend no deducen `coins` ni utilizan `WorkerSO.hireCost`; no existe doble cobro.
4. **Aparición de `WorkerController` en la cocina solo tras contratar**:
   - `WorkerManager.ReconcileHelper` y `WorkerManager.ApplyHelper` (`Assets/_Projet/Scripts/Managers/WorkerManager.cs`) despawnan cualquier worker activo si `data?.ResolveHelper() == null`.
   - `WorkerManager.SpawnWorker` valida `helper != null` y `workerData.workerID == $"worker_{helper.characterID}"` antes de reconciliar.
5. **Exclusión del jugador y del ayudante del pool de clientes**:
   - `CustomerManager.GetExcludedDinerIdentities(SaveData)` excluye `selectedPlayerCharacterID` y `save.ResolveHelper()` (tanto `characterID` como `name`) en `GetEligibleFriendIds()`, `GetEligibleFriends()` y `RestoreActiveCustomers()`.
6. **Cambio de ayudante (relevo)**:
   - `StaffMenuUI.OnConfirmSelectionClicked()` llama a `HelperIntroDialogUI.TryHireHelper(pendingSelectedFriend, pendingSelectedOutfit)` (`allowReplace: true`).
   - `WorkerManager.ApplyHelper` despawna al worker anterior (liberando sus reservas) e instancia el nuevo `WorkerController` (mantiene 1 solo activo). Al actualizarse `save.selectedHelperCharacterID`, `GetExcludedDinerIdentities` deja de excluir al ayudante anterior, reincorporándolo al pool de comensales.
7. **Uniforme de chef negro o blanco**:
   - `WorkerManager.ReconcileHelper` aplica `data.helperChefOutfit` (normalizando a `ChefWhite` o `ChefBlack` si es necesario) mediante `CharacterAppearanceController.ApplyCharacter(helper, outfit)`.
8. **Persistencia tras recargar**:
   - `SaveData` persiste `selectedHelperCharacterID`, `helperChefOutfit`, `helperIntroTriggered` y `helperSelectionSkipped`.
   - `WorkerManager.OnLoadGame` libera reservas previas y llama a `ReconcileHelper(data)`, reutilizando o recreando un único `WorkerController` sin duplicados y restaurando su `CharacterOutfit`.

## 2. Bugs Confirmados y Correcciones Mínimas Aplicadas
Se corrigieron únicamente 2 bugs confirmados en `Assets/_Projet/Scripts/UI/HelperIntroDialogUI.cs`:

1. **Reapertura/reinicio del modal mientras ya está visible (`ShowIfAvailable`)**:
   - **Causa**: Mientras el modal estaba abierto (`IsModalVisible == true`) y el jugador aún no había confirmado ni rechazado (por ejemplo, navegando en `selectionPanel`), si otro cliente era atendido, `CustomerManager.HandleCustomerServed` volvía a invocar `HelperIntroDialogUI.ShowIfAvailable()` porque `helperIntroTriggered` seguía en `false`. `ShowIfAvailable()` llamaba a `Instance.OpenInviteModal()`, reiniciando el panel a `invitePanel` y pisando la selección en curso.
   - **Corrección**: En `HelperIntroDialogUI.ShowIfAvailable()`, se agregó `if (Instance.IsModalVisible) return;` antes de `Instance.OpenInviteModal()`.
2. **Validación estricta de uniforme de chef y comparación por ID de jugador en `TryHireHelper`**:
   - **Causa**: `TryHireHelper` validaba `candidate.HasCompleteOutfit(outfit)` sin exigir que `outfit` fuera `ChefWhite` o `ChefBlack` (permitiendo potencialmente `CharacterOutfit.Normal`), y comparaba al jugador solo por referencia `candidate == CharacterSO.ResolveByID(data.selectedPlayerCharacterID)`.
   - **Corrección**: En `HelperIntroDialogUI.TryHireHelper`, se exige `outfit == CharacterOutfit.ChefWhite || outfit == CharacterOutfit.ChefBlack` y se compara también `string.Equals(candidate.characterID, data.selectedPlayerCharacterID, StringComparison.OrdinalIgnoreCase)`.

## 3. Pruebas EditMode Agregadas
Se creó `Assets/_Projet/Scripts/Core/Editor/ContratarAyudanteEditModeTests.cs` (`[Category("L4_12_QA_CONTRATAR_AYUDANTE")]`), sin `DontDestroyOnLoad`, usando `MockSaveManager` en memoria y reflexión `Public|NonPublic|Instance`/`Static`:

- `HelperIntroDialog_AppearsAfterRequiredCustomers_Once_AndDoesNotResetWhileVisible`
- `EligibleHelperFriends_ExcludesPlayerTomasAndDummies_AndRejectsNormalOutfit`
- `NoHelperHired_NoWorkerInKitchen_AndHiringSpawnsSingleWorkerWithoutDoubleCharge`
- `CustomerPool_ExcludesPlayerAndActiveHelper_AndReplacementRestoresPreviousHelper`
- `ChefOutfit_BlackOrWhite_PersistsAcrossReloadWithoutDuplicatingWorker`

## 4. Resultado de Precompilación (`precompila.py`)
- Corrida 1 (tras crear las pruebas): `Assembly-CSharp: 0 errores`, `Assembly-CSharp-Editor: 4 errores` en `ContratarAyudanteEditModeTests.cs` (por usar `gold` en lugar de `coins` e invocar método `internal` `IsEligibleCustomerAppearance` directamente). Corregido en `ContratarAyudanteEditModeTests.cs`.
- Corrida 2 (final): `python Reports/Dispatch/precompila.py` reportó `0` errores en `HelperIntroDialogUI.cs` y en `ContratarAyudanteEditModeTests.cs`, pero falló en `Assembly-CSharp` por un error preexistente ajeno a esta tarea en `Assets/_Projet/Scripts/Save/SaveManager.cs(1045,25): error CS0103: El nombre 'QuarantineInvalidBackup' no existe en el contexto actual` (no se modificó `SaveManager.cs` por restricción de alcance).
