# QA_PERSONAL — Auditoría Pantalla PERSONAL (`StaffMenuUI`)

**Fecha:** 2026-12-22  
**Alcance permitido:** Edición exclusiva de `Assets/_Projet/Scripts/UI/StaffMenuUI.cs` + pruebas EditMode (`Assets/_Projet/Scripts/Core/Editor/QaPersonalEditModeTests.cs`).  
**Ejecución de Unity:** `NOT_RUN` (prohibición explícita en la sesión).

---

## 1. Hallazgos Verificados en Código

### H1 — Botón `X` (`closeBtn`) oculto cuando se abre el panel de selección
- **Ubicación original:** `Assets/_Projet/Scripts/UI/StaffMenuUI.cs:489` y `OpenSelectionPanel()` (`262-267`).
- **Problema:** `closeBtn` se creaba como hijo de `overviewPanel` en lugar de `menuRoot`. Al abrir el menú sin ayudante contratado (`Open()` -> `OpenSelectionPanel()`) o al pulsar `CAMBIAR AYUDANTE`, `overviewPanel.SetActive(false)` ocultaba el botón `X`, dejando el panel de selección sin cierre por botón.
- **Corrección:** Reubicado `closeBtn` como hijo directo de `root.transform` (`menuRoot`) en la esquina superior derecha (`(300, 188)`), llamando a `closeBtn.transform.SetAsLastSibling()` en `Open()`, `OpenOverviewPanel()` y `OpenSelectionPanel()`.

### H2 — Ausencia de cierre por toque afuera (backdrop) y por tecla `ESC`
- **Ubicación original:** `Assets/_Projet/Scripts/UI/StaffMenuUI.cs:117-136` (`Open()` / `Close()`) y ausencia de `Update()` / `OnDisable()` / `OnDestroy()`.
- **Problema:** No existía un backdrop de pantalla completa detrás de `menuRoot`, por lo que tocar fuera del modal no lo cerraba y dejaba pasar clics al mundo/HUD. Tampoco existía manejo de `KeyCode.Escape` / `Keyboard.current.escapeKey`.
- **Corrección:** Agregado `EnsureBackdrop()` (`StaffMenu_Backdrop` con `Image` atenuador + `Button` conectado a `Close()`), activado detrás de `menuRoot` en `Open()` y desactivado en `Close()` y `OnDisable()` para no dejar bloqueadores de raycast; agregado `Update()` con cierre por `ESC` (respetando `UIInputFocusGuard.IsTextInputFocused`) y `OnDestroy()` para limpieza segura del singleton y backdrop.

### H3 — Lista de elegibles no validaba uniforme de chef completo
- **Ubicación original:** `Assets/_Projet/Scripts/UI/StaffMenuUI.cs:269-289` (`LoadEligibleFriends()`).
- **Problema:** Filtraba protagonista (`playerID`), ayudante actual (`currentHelperID`) y `selectableAsHelper`, pero no validaba `HasCompleteOutfit(ChefWhite) || HasCompleteOutfit(ChefBlack)` (a diferencia de `HelperIntroDialogUI.GetEligibleHelperFriends()`).
- **Corrección:** `LoadEligibleFriends()` ahora reutiliza directamente `HelperIntroDialogUI.GetEligibleHelperFriends()` (que excluye protagonista, valida `selectableAsHelper`, exige uniforme completo de chef y ordena por `characterID`), excluyendo además a `currentHelperID`.

### H4 — Tarjetas de amigos con fuentes `< 14 pt` y riesgo de recorte de nombres
- **Ubicación original:** `Assets/_Projet/Scripts/UI/StaffMenuUI.cs:317` (`PopulateFriendsGrid()`), `525` (`GridLayoutGroup`), `546` (`selectionNameText`), y `Assets/_Projet/Scripts/UI/CharacterCardUI.cs:138-141, 189, 200` (12 pt / 10 pt).
- **Problema:** `CharacterCardUI.CreateProceduralCard` genera `nameText` en 12 pt y `statusText` en 10 pt, y las celdas `100x110` recortaban nombres largos con fuentes >= 14 pt. `selectionNameText` (`160x30`) también era estrecho para nombres compuestos.
- **Corrección:** En `StaffMenuUI.cs` (sin tocar `CharacterCardUI.cs`), agregado `ConfigureCardLegibility(cardGO)` para garantizar `fontSize >= 14`, `resizeTextForBestFit = true` (`min = 14`), `PreviewImage.enabled = (sprite != null)` (R27) y anchors holgados; ampliado el modal fallback a `680x450` (escalado por `LateUpdate()` en móvil apaisado y PC), viewport `380x268` con `RectMask2D` y fondo sutil `raycastTarget = true`, celdas `114x134`, y `selectionNameText` de `210x44` sin solapamiento entre botones de uniforme y `CONFIRMAR`.

### H5 — Limpieza en EditMode (`Awake` y `PopulateFriendsGrid`)
- **Ubicación original:** `Assets/_Projet/Scripts/UI/StaffMenuUI.cs:57, 310`.
- **Problema:** `Destroy(...)` directo en `Awake()` y `PopulateFriendsGrid()` falla en pruebas EditMode.
- **Corrección:** Uso de `Application.isPlaying ? Destroy(...) : DestroyImmediate(...)`.

---

## 2. Verificación de Flujos y Reglas

1. **Contratar, despedir y reemplazar (`HelperIntroDialogUI.TryHireHelper` y `WorkerManager`):**
   - `OnConfirmSelectionClicked()` (`StaffMenuUI.cs`) valida protagonista, `selectableAsHelper`, uniforme completo y que el amigo no sea comensal activo (`CustomerManager.IsFriendCurrentlyCustomer`), y llama a `HelperIntroDialogUI.TryHireHelper(pendingSelectedFriend, pendingSelectedOutfit)` (`allowReplace: true`).
   - `TryHireHelper` actualiza `SaveData`, llama a `WorkerManager.Instance.ReconcileHelper(data)` y guarda (`SaveGame()`).
   - `WorkerManager.ReconcileHelper` -> `ApplyHelper` -> `DespawnWorker` llama a `worker.ReleaseReservations()` (R19: libera reservas de mesa y cancela tarea en `KitchenActor`) antes de destruir al trabajador anterior, garantizando un único ayudante activo sin duplicados ni reservas huérfanas.
   - `OnDismissHelperClicked()` limpia `selectedHelperCharacterID`, llama a `WorkerManager.Instance.ReconcileHelper` y guarda.
2. **Omisión de invitación inicial:**
   - Si el jugador rechazó la invitación (`helperIntroTriggered = true`, `helperSelectionSkipped = true`), `StaffMenuUI.Open()` abre directamente `SelectionPanel` y `TryHireHelper` contrata al ayudante limpiando `helperSelectionSkipped = false`.
3. **Costos y sueldos:**
   - Verificado en `HelperIntroDialogUI.TryHireHelper`, `WorkerManager.cs` y búsqueda global de `SpendCoins`/`RemoveCoins`: contratar un amigo como ayudante cuesta `0` monedas y no cobra sueldo diario (el campo `WorkerSO.hireCost` en `ChileEconomyPrices.cs:384` no se descuenta en el sistema actual). `StaffMenuUI` no muestra cargos ficticios, manteniendo coherencia total (`0` mostrado = `0` cobrado).

---

## 3. Pruebas EditMode Agregadas

Archivo nuevo: `Assets/_Projet/Scripts/Core/Editor/QaPersonalEditModeTests.cs` (`[Category("VDC_QA_PERSONAL")]`):
- `OpenAndClose_XAndBackdropWorkInBothModes_WithoutLeavingBlockers`
- `EligibleList_ExcludesProtagonist_RequiresChefUniform_UsesRectMask2D_AndMin14PtFonts`
- `HireReplaceAndDismiss_WhenIntroWasSkipped_KeepSingleWorkerAndNoOrphans`
