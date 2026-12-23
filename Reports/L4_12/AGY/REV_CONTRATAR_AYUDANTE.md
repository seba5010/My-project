# REV_CONTRATAR_AYUDANTE — Auditoría de Contratación del Ayudante (Móvil y PC)

## Alcance
- Archivos editables permitidos: `Assets/_Projet/Scripts/UI/HelperIntroDialogUI.cs`, `Assets/_Projet/Scripts/Managers/WorkerManager.cs`.
- Revisión de flujo completo (solo lectura en scripts fuera de alcance): `CustomerManager.cs`, `StaffMenuUI.cs`, `PhoneUIController.Apps.cs`, `SaveData.cs`, `SaveData_Chapters.cs`, `UIFontHelper.cs`, `CharacterCardUI.cs`.
- Reglas verificadas: `AGENTS.md` §4.5 (elenco `Friends` en `Resources/Characters`, prohibición de dummies, exclusión dinámica del pool de clientes, uniforme de chef).

## Hallazgos (`archivo:línea`)

### 1. Invitación tras rechazo u omisión (`HelperIntroDialogUI.cs:138-151`)
- **Hallazgo**: `HelperIntroDialogUI.ShowIfAvailable()` únicamente comprobaba `TryMarkHelperIntroSeenIfAlreadyHired()`. Si el jugador rechazaba la oferta (`RejectStrangerOffer()`), `helperIntroTriggered = true` y `helperSelectionSkipped = true` quedaban guardados, pero `selectedHelperCharacterID` permanecía vacío, por lo que una llamada directa a `ShowIfAvailable()` volvía a abrir el diálogo.
- **Corrección**: En `HelperIntroDialogUI.cs` (`ShowIfAvailable()`), se valida `data.helperIntroTriggered || data.helperSelectionSkipped` antes de abrir el modal.

### 2. Lectura de diálogo, fuentes >= 14 pt, sin recortes y botones al frente (`HelperIntroDialogUI.cs:158-190`, `HelperIntroDialogUI.cs:565-670`)
- **Hallazgo**:
  - En `CreateFallbackModal()`, cuando `UIFontHelper.GetTextScale()` está al máximo (`1.35x`), `titleTxt` (base 20 pt -> 27 pt) y `bodyTxt` (base 16 pt -> 22 pt) podían recortarse verticalmente dentro de `titleRT` (`400x44`) y `bodyRT` (`400x140`).
  - En `OpenInviteModal()`, si el modal provenía de escena/prefab, no se garantizaba `SetAsLastSibling()` sobre `modalRoot` ni sobre `chooseHelperButton` / `notNowButton`, ni el piso de 14 pt en textos heredados.
- **Corrección**:
  - En `CreateFallbackModal()`, ampliado el contenedor a `640x400`, `titleRT` a `420x56`, `bodyRT` a `420x150` y habilitado `resizeTextForBestFit = true` con `resizeTextMinSize = 14` y `resizeTextMaxSize = Mathf.Max(14, txt.fontSize)` en título, cuerpo y botones (`ACEPTAR` / `RECHAZAR`).
  - En `OpenInviteModal()`, añadido `SetAsLastSibling()` para `modalRoot`, `chooseHelperButton` y `notNowButton`, además de piso mínimo de `14` pt en título, cuerpo y etiquetas de botones mediante `EnsureMinLabelFontSize()`.

### 3. Lista de amigos disponibles en panel de selección (`HelperIntroDialogUI.cs:369-394`)
- **Hallazgo**: `LoadAvailableFriends()` duplicaba el filtrado de `Resources.LoadAll<CharacterSO>("Characters")` usando comparación sensible a mayúsculas (`ch.characterID == playerID`) y sin verificar `HasCompleteOutfit(ChefWhite/ChefBlack)`.
- **Corrección**: Reemplazado el bucle manual por `availableFriends.AddRange(GetEligibleHelperFriends());`, unificando la exclusión insensible a mayúsculas del protagonista y la exigencia de uniforme de chef completo.

### 4. Verificaciones sin bug (confirmadas en código)
- **Contratación única e instanciación en cocina con uniforme de chef**: `HelperIntroDialogUI.cs` (`AcceptStrangerOffer`, `TryHireHelper(..., allowReplace: false)`) y `WorkerManager.cs` (`ReconcileHelper`, `ApplyHelper` en líneas `203-260`) crean exactamente 1 `WorkerController` en `initialWorkerGrid` `(16, 4)` dentro de cocina (`x: 8..23, y: 1..6`) aplicando `CharacterAppearanceController.ApplyCharacter(helper, outfit)` con `ChefWhite` o `ChefBlack`.
- **Exclusión y retorno al grupo de clientes**: `CustomerManager.cs:492-527` (`GetExcludedDinerIdentities` y `GetEligibleFriends`) excluye dinámicamente a `selectedPlayerCharacterID` y `save.ResolveHelper()`. Al cambiar de ayudante (`StaffMenuUI.cs:404` -> `TryHireHelper(..., allowReplace: true)` -> `WorkerManager.ReconcileHelper`), `WorkerManager.ApplyHelper` despawnea al ayudante anterior (`DespawnWorker`) y `CustomerManager` vuelve a incluirlo de inmediato en el pool de clientes.
- **Persistencia al guardar y cargar**: `TryHireHelper` y `RejectStrangerOffer` persisten en `SaveManager.Instance.SaveGame()`, y `WorkerManager.Start()` / `OnLoadGame()` (`WorkerManager.cs:42-50`, `262-268`) reconcilian el ayudante guardado al cargar la escena o la partida.

## Archivos creados/editados
- `Assets/_Projet/Scripts/UI/HelperIntroDialogUI.cs` (EDITADO)
- `Assets/_Projet/Scripts/Core/Editor/RevContratarAyudanteEditModeTests.cs` (NUEVO — 5 pruebas EditMode `[Category("VDC_REV_CONTRATAR_AYUDANTE")]`)
- `Reports/L4_12/AGY/REV_CONTRATAR_AYUDANTE.md` (NUEVO)
- `Assets/_Projet/Documentation/AI_SESSION_LOG.md` (EDITADO — entrada al final)

## Pruebas
- Unity EditMode/PlayMode: `NOT_RUN` (prohibición explícita de ejecutar Unity en esta sesión).
- Pruebas agregadas en `RevContratarAyudanteEditModeTests.cs`:
  1. `InviteDialog_FontsAtLeast14Pt_BestFitConfigured_AndButtonsInFront`
  2. `RejectOffer_DoesNotStickDialog_AndShowIfAvailableDoesNotReopen`
  3. `HireHelperOnce_ExcludesProtagonist_SpawnsChefInKitchen_AndExcludesFromCustomers`
  4. `ChangeHelper_DespawnsPrevious_AndReturnsPreviousToCustomerPool`
  5. `SaveAndLoad_PreservesHiredHelperAndOutfit`
