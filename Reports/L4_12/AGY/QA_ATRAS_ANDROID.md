# QA_ATRAS_ANDROID — Auditoría y Enrutamiento del Botón Atrás (Escape) en `02_Restaurant`

**Fecha:** 2026-12-22  
**Alcance:** Revisión estática de todos los listeners de `KeyCode.Escape` y `Keyboard.current.escapeKey` en `Assets/_Projet/Scripts/UI`, `Phone` y scripts relacionados en `02_Restaurant` (sin ejecutar Unity ni modificar `PauseMenuUI.cs`, `MainMenuController.cs`, `BootManager.cs`, `SaveManager.cs` ni `Input/`).

---

## 1. Inventario de listeners de `Escape` / `escapeKey`

| Archivo | Línea(s) | Qué escucha | Acción | Prioridad | Estado tras esta pasada |
|---|---:|---|---|---|---|
| `UIInputFocusGuard.cs` | 203-214, 296-304 | `Keyboard.current.escapeKey` + `KeyCode.Escape` | Libera foco de `InputField`/`TMP_InputField` (`HandleEscapeForTextFocus`) y cierra cocina (`KitchenBackPressed`) | Texto > Cocina | Sincronizado con `EscapeRouter.ConsumeEscape()` y `WasConsumedThisFrame`. |
| `LevelUpModalUI.cs` | 180 | `EscapeRouter.TryConsume(Dialog)` (antes `KeyCode.Escape`) | `Close()` | `Dialog` (60) | Corregido (antes en `LateUpdate` sin guarda de frame ni Input System). |
| `HelperIntroDialogUI.cs` | 99 | `EscapeRouter.TryConsume(Dialog)` + Gamepad East | Cancela selección o `OnNotNowClicked()` | `Dialog` (60) | Corregido (consume frame). |
| `NPCConversationDialogueUI.cs` | 78 | `EscapeRouter.TryConsume(Dialog)` + Gamepad East | `Close()` | `Dialog` (60) | Corregido (consume frame). |
| `DaySummaryUI.cs` | 110, 122 | `EscapeRouter.TryConsume(Dialog)` (antes `KeyCode.Escape`) | `Hide()` | `Dialog` (60) | Corregido (consume frame y soporta Input System). |
| `ServiceRecoveryPresenter.cs` | 133 | `EscapeRouter.TryConsume(Dialog)` (antes `KeyCode.Escape`) | `Close()` | `Dialog` (60) | Corregido (consume frame y soporta Input System). |
| `StoryDetailUI.cs` | 97 | `EscapeRouter.TryConsume(Dialog)` (antes `KeyCode.Escape`) | `Close()` | `Dialog` (60) | Corregido (evita cerrar `StoryCampaignUI` detrás en el mismo frame). |
| `ExpansionUI.cs` | 146-152 | `EscapeRouter.TryConsume(Dialog)` (nuevo `Update()`) | `Close()` | `Dialog` (60) | Añadido soporte de Escape con guarda de `openedFrame`. |
| `CookStationUI.cs` | 409 | `UIInputFocusGuard.KitchenBackPressed` | `Close()` -> `KitchenClosed()` | `Kitchen` (50) | Protegido vía `KitchenClosed()` -> `EscapeRouter.ConsumeEscape()`. |
| `RecipeExperimentUI.cs` | 129 | `UIInputFocusGuard.KitchenBackPressed` | `Close()` -> `KitchenClosed()` | `Kitchen` (50) | Protegido vía `KitchenClosed()` -> `EscapeRouter.ConsumeEscape()`. |
| `PhoneUIController.cs` | 531, 1219-1226 | `EscapeRouter.TryConsume(Phone)` (antes `KeyCode.Escape`) | `NavigateBack()`: sub-vista -> `ShowRecipeBook`/`ShowShop`/`ShowDishMenu`/`ShowHome()` -> `TogglePhone()` | `Phone` (40) | Corregido (consume frame y soporta Input System; respeta diálogos superiores). |
| `OrderBoardUI.cs` | 170 | `EscapeRouter.TryConsume(Panel)` (antes `KeyCode.Escape`) | `Close()` | `Panel` (30) | Corregido (consume frame, respeta foco de texto y modales superiores). |
| `InventoryUI.cs` | 91 | `EscapeRouter.TryConsume(Panel, IsEscapePressed())` | `Close()` | `Panel` (30) | Corregido (consume frame). |
| `BuildUI.cs` | 510 | `EscapeRouter.TryConsume(Panel, IsEscapePressed())` | `OnCloseClicked()` (sale de modo construcción) | `Panel` (30) | Corregido (consume frame). |
| `RecipeMasteryUI.cs` | 175 | `EscapeRouter.TryConsume(Panel, IsEscapePressed())` | `Close()` | `Panel` (30) | Corregido (consume frame). |
| `StaffMenuUI.cs` | 100 | `EscapeRouter.TryConsume(Panel, IsEscapePressed())` | `Close()` | `Panel` (30) | Corregido (consume frame). |
| `CropSelectionUI.cs` | 85 | `EscapeRouter.TryConsume(Panel)` (antes `KeyCode.Escape`) | `Close()` | `Panel` (30) | Corregido (consume frame y respeta foco de texto). |
| `StoryCampaignUI.cs` | 260 | `EscapeRouter.TryConsume(Panel)` (antes `KeyCode.Escape`) | `CloseDetailPanel()` o `Close()` | `Panel` (30) | Corregido (consume frame). |
| `VendorUI.cs` | 454 | `EscapeRouter.TryConsume(Panel)` (nuevo) | `Close()` | `Panel` (30) | Añadido cierre con Escape. |
| `MarketUI.cs` | 299 | `EscapeRouter.TryConsume(Panel)` (nuevo) | `Close()` | `Panel` (30) | Añadido cierre con Escape. |
| `CraftingUI.cs` | 116 | `EscapeRouter.TryConsume(Panel)` (nuevo) | `Close()` | `Panel` (30) | Añadido cierre con Escape. |
| `QuestUI.cs` | 248 | `EscapeRouter.TryConsume(Panel)` (nuevo) | `Close()` | `Panel` (30) | Añadido cierre con Escape. |
| `PauseMenuUI.cs` | 164 | `Input.GetKeyDown(KeyCode.Escape)` | `EndEditMode` / `CloseTouchSettingsModal` / `TogglePause()` | `Pause` (20) | **NO EDITADO** (restricción de tarjeta). Ver sección 3. |
| `KitchenActor.cs` | 754 | `EscapeRouter.TryConsume(World)` | `CancelTask()` | `World` (10) | Corregido (ya no cancela tarea si hay modal/teléfono/pausa abierta). |
| `MainMenuController.cs` | 519 | `Input.GetKeyDown(KeyCode.Escape)` | Cierra subpaneles en `01_MainMenu` | N/A | **NO EDITADO** (escena menú). `Application.Quit()` solo en `OnExitClicked()` (:787). |
| `PrologueController.cs` | 209 | `KeyCode.Escape` + `escapeKey` | Salta prólogo en `03_Prologue` | N/A | Fuera de `02_Restaurant`. |
| `MultiplayerLobbyUI.cs` | 113 | `Input.GetKeyDown(KeyCode.Escape)` | Cierra `lobbyRoot` | N/A | Lobby multijugador dedicado. |

---

## 2. Hallazgos principales (`archivo:linea`)

1. **Doble cierre y apertura simultánea de Pausa en el mismo frame:**
   - Ninguno de los paneles de `02_Restaurant` (`OrderBoardUI.cs:170`, `InventoryUI.cs:91`, `BuildUI.cs:510`, `RecipeMasteryUI.cs:175`, `StaffMenuUI.cs:100`, `DaySummaryUI.cs:110`, `CropSelectionUI.cs:85`, `HelperIntroDialogUI.cs:99`, `NPCConversationDialogueUI.cs:78`, `LevelUpModalUI.cs:180`, `ServiceRecoveryPresenter.cs:133`, `StoryCampaignUI.cs:260`, `StoryDetailUI.cs:97`, `PhoneUIController.cs:531`) marcaba `Escape` como consumido en el frame.
   - Al pulsar `Escape` (botón Atrás en Android), dos paneles abiertos simultáneamente (por ejemplo `StoryDetailUI` sobre `StoryCampaignUI`) podían cerrarse con una sola pulsación, y `PauseMenuUI.cs:164-186` abría el menú de pausa en el mismo frame.
   - Incluso `PhoneUIController.cs:531` al estar en `View.Inicio` llamaba `TogglePhone()` (`opened = false`), dejando `phoneOpen == false` para `PauseMenuUI.Update()` si `PauseMenuUI` corría después en el mismo frame.
2. **`KitchenActor.cs:754-757` cancelaba tareas de cocina con modales abiertos:**
   - Solo verificaba `!UIInputFocusGuard.KitchenBlocksInput`, por lo que cerrar `InventoryUI`, `OrderBoardUI`, `PhoneUIController`, etc. con `Escape` también cancelaba la tarea en curso del chef.
3. **Paneles sin soporte de botón Atrás (`Escape`):**
   - `ExpansionUI.cs`, `VendorUI.cs`, `MarketUI.cs`, `CraftingUI.cs` y `QuestUI.cs` no escuchaban `Escape`, haciendo que Atrás en Android cayera directo a `PauseMenuUI` o no respondiera.
4. **Cierre brusco de la aplicación (`Application.Quit`):**
   - Verificado por grep en `Assets/_Projet/Scripts/UI`: `Application.Quit()` solo existe en `MainMenuController.cs:787` (`OnExitClicked`) y `PauseMenuUI.cs:951` (`QuitGame`). Ningún listener de `Escape` cierra la app de golpe.
5. **Solo Legacy Input en varios scripts:**
   - `PhoneUIController.cs:531`, `OrderBoardUI.cs:170`, `DaySummaryUI.cs:110`, `CropSelectionUI.cs:85`, `LevelUpModalUI.cs:180`, `ServiceRecoveryPresenter.cs:133`, `StoryCampaignUI.cs:260`, `StoryDetailUI.cs:97` y `UIInputFocusGuard.cs:299` solo usaban `Input.GetKeyDown(KeyCode.Escape)` sin consultar `Keyboard.current.escapeKey.wasPressedThisFrame` bajo `ENABLE_INPUT_SYSTEM`.

---

## 3. Pendiente obligatorio en `PauseMenuUI.cs` (NO editado por restricción)

`PauseMenuUI.cs` no fue modificado porque otro agente lo edita actualmente. Para que el botón Atrás de Android sea 100% determinista independientemente del orden de ejecución de `Update()` entre `MonoBehaviour`s, en `PauseMenuUI.cs:164-174` se debe reemplazar:
```csharp
bool escPressed = Input.GetKeyDown(KeyCode.Escape);
```
por:
```csharp
bool escPressed = isPaused
    ? EscapeRouter.IsEscapePressedThisFrame() && !EscapeRouter.WasConsumedThisFrame
    : EscapeRouter.TryConsume(EscapePriority.Pause);
```
(o bien comprobar `if (!isPaused && (EscapeRouter.WasConsumedThisFrame || EscapeRouter.HasHigherPriorityModalOpen(EscapePriority.Pause))) return;` antes de `TogglePause()`).  
Con ese cambio en `PauseMenuUI.cs`, ni siquiera cuando `PauseMenuUI.Update()` se ejecute antes que `InventoryUI.Update()`, `BuildUI.Update()`, `OrderBoardUI.Update()` o `PhoneUIController.Update()` podrá abrirse la pausa sobre un panel/modal/teléfono abierto.

---

## 4. Lo corregido y verificación

- **Nuevo archivo:** `Assets/_Projet/Scripts/UI/EscapeRouter.cs` con `EscapePriority` (`Dialog > Kitchen > Phone > Panel > Pause > World`), guarda `WasConsumedThisFrame`, soporte dual `Input System` + `Legacy Input`, integración con `UIInputFocusGuard.HandleEscapeForTextFocus()` y `HasHigherPriorityModalOpen(...)`.
- **Sincronización en `UIInputFocusGuard.cs`:** `HandleEscapeForTextFocus()`, `KitchenClosed()` y `KitchenBackPressed` sincronizados con `EscapeRouter` e Input System.
- **Paneles actualizados:** `PhoneUIController`, `OrderBoardUI`, `InventoryUI`, `BuildUI`, `RecipeMasteryUI`, `StaffMenuUI`, `CropSelectionUI`, `DaySummaryUI`, `HelperIntroDialogUI`, `NPCConversationDialogueUI`, `LevelUpModalUI`, `ServiceRecoveryPresenter`, `StoryCampaignUI`, `StoryDetailUI`, `ExpansionUI`, `VendorUI`, `MarketUI`, `CraftingUI`, `QuestUI` y `KitchenActor`.
- **Pruebas EditMode creadas:** `Assets/_Projet/Scripts/Core/Editor/QaAtrasAndroidEditModeTests.cs` (`[Category("VDC_QA_ATRAS_ANDROID")]`, 5 casos).
- **Ejecución de Unity:** `NOT_RUN` (prohibición explícita de ejecutar Unity en esta sesión).
