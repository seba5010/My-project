# Fix StaffMenuUI LateUpdate + Reflexión en Pruebas (L4_12 AGY)

**Fecha**: 2026-12-22  
**Tarea**: `FIX_STAFF_Y_REFLEXION`  
**Alcance**: `Assets/_Projet/Scripts/UI/StaffMenuUI.cs` y los EditMode tests pendientes listados en `Reports/L4_12/AGY/FIX_REFLEXION_PRUEBAS.md`.  
**Restricciones respetadas**: no se ejecutó Unity, no se hicieron commits/push, no se tocaron escenas, arte, `SaveData`, fórmulas de precios/tiempos ni el `QuestSO` original. No se tocaron los archivos excluidos (`SaveManagerLifecycleEditModeTests`, `SmokeDiaEditModeTests`, `FixCh06RadioEditModeTests`, `QaTransicionesEditModeTests`, `QaPrologoUiEditModeTests`).

---

## 1. `StaffMenuUI.LateUpdate` (punto 14 de `AUDIT_UPDATE_PESADO.md`)

**Archivo**: `Assets/_Projet/Scripts/UI/StaffMenuUI.cs`

- **53-58**: nuevos campos de caché `layoutCanvas`, `layoutRect`, `lastSafeArea`, `lastScreenSize`, `lastRectSize`, `lastCanvasScaleFactor`.
- **184-186** (`Open()`): invalida el caché (`layoutCanvas = null; layoutRect = null; lastCanvasScaleFactor = -1f;`) para revalidar al reabrir.
- **245-272** (`LateUpdate`): 
  - `GetComponentInParent<Canvas>()` se ejecuta solo cuando `layoutCanvas == null` o cambió el `RectTransform` del menú (antes: cada frame con el menú abierto).
  - Se guarda el último `Screen.safeArea`, `Screen.width/height`, tamaño del rect y `rootCanvas.scaleFactor`; si nada cambió, retorno temprano.
  - `rect.localScale` y `MainMenuController.ClampPanelToParent(rect, 20)` se aplican solo cuando cambió alguno de esos valores.
  - La fórmula de `fit` y el clamp son idénticos al código anterior: no cambia lo que se ve.

---

## 2. Reflexión en pruebas: `GetField/GetProperty/GetMethod` + `?.SetValue/?.GetValue/?.Invoke`

Criterio: miembro guardado en variable, `Assert.IsNotNull(variable, "... not found")` y llamada sin `?.`. Cada miembro se verificó con grep en el código de juego **antes** de convertir. `using NUnit.Framework` existe en todos los archivos editados.

| Archivo | Líneas | Miembros / helpers verificados |
|---|---|---|
| `CoinSourceRefundEditModeTests.cs` | 91 | `SetSingleton` → `EconomyManager._instance` (`EconomyManager.cs:41`) |
| `CrossAuditWave1EditModeTests.cs` | 462 | `EventSystem.m_EventSystems` (interno de uGUI, ya usado en otros tests del repo) |
| `FirstHelperEditModeTests.cs` | 642, 656, 663 | `SetStaticField`/`SetStaticPropertyBacking`/`SetPrivateField` → `SaveManager._instance`, `WorkerManager.Instance`, `HelperIntroDialogUI.Instance`, campos serializados de `HelperIntroDialogUI` y `StaffMenuUI.currentHelperNameText` |
| `FixPrimera2BajosEditModeTests.cs` | 166, 178, 185 | `PhoneUIController.active`, `PhoneUIController.opened`, `TouchInputManager.mainCamera` y props `Instance` de CameraController2D/TouchInputManager/BuildManager/OrderBoardUI/PhoneUIController/TutorialUI/TutorialTargetIndicator |
| `FixSceneLoadedEditModeTests.cs` | 22 | `ShiftSummaryService.Awake` (`ShiftSummaryService.cs:86`) |
| `FrenzyAndButtonAuditEditModeTests.cs` | 168 | `InvokeLifecycle` → `Awake/Start/OnDestroy` de `RestaurantOperatingManager` y `FrenzyManager` |
| `HelperMessagesEditModeTests.cs` | 68 | `InvokeAwake` → `Awake` de `WorkerController` y `KitchenActor` |
| `KitchenStarterLayoutEditModeTests.cs` | 195 | `GridManager.Instance` (`GridManager.cs:41`) |
| `Lanz2EditModeTests.cs` | 466 | `InvokePrivate` → `TutorialManager.OnDestroy/RegisterEvents` (`TutorialManager.cs:157,101`) |
| `LanzSoloRestauranteEditModeTests.cs` | 558 | `InvokePrivate` → `PhoneUIController.OnDestroy` (`PhoneUIController.cs:370`) |
| `MerchantNarrativeEditModeTests.cs` | 41 | `QuestManager.cachedLevelFromEvent` (`QuestManager.cs:105`) |
| `OrderLifecycleEditModeTests.cs` | 95, 100 (y uso en 123) | `WorldClockManager.Instance` (`WorldClockManager.cs:24`) y `WorldClockManager.currentMinutesOfDay` (`WorldClockManager.cs:37`) |
| `P0QuestClaimAndClockEditModeTests.cs` | 385 | `SetSingleton` → `QuestManager.Instance`, `EconomyManager.Instance`, `WorldClockManager.Instance`, `SaveManager._instance` |
| `PhoneAppsV2EditModeTests.cs` | 341 | `InvokePrivateMethod` → `PhoneUIController.OnDestroy` |
| `PhoneHUDVerificationEditModeTests.cs` | 37, 44, 74, 80, 97, 103, 120, 126, 144, 183, 187, 201, 250, 298, 302, 307, 335, 358, 413, 450, 538, 575, 611, 621, 645, 680 | `HUDController.Start`, `PhoneUIController.phoneTab/OnEnable/OnDisable/panel/active/FindOrCreatePhoneCanvas` (`PhoneUIController.cs:62,291,303,60,54,1034`; `HUDController.cs:71`) |
| `PhoneLauncherHomeEditModeTests.cs` | 388 | `InvokePrivateMethod` → `PhoneUIController.OnDestroy` |
| `PhoneMissionsTabEditModeTests.cs` | 315 | `InvokePrivateMethod` → `PhoneUIController.OnDestroy` |
| `PhoneShopAndHUDRefinementEditModeTests.cs` | 65 | `HUDController.Start` (`HUDController.cs:71`) |
| `PrologoMejorasEditModeTests.cs` | 460 | `SetStaticProperty` → `SaveManager.Instance` (`SaveManager.cs:29`) |
| `QaDialogosFlotantesEditModeTests.cs` | 304, 323 | `GetStaticField` → `SaveManager._instance`; `SetStaticPropertyBacking` → `Instance` de HelperIntroDialogUI/NPCConversationDialogueUI/FloatingTextManager/ObjectPoolManager (todas auto-props existentes) |
| `QaInventarioUiEditModeTests.cs` | 257, 278 | `TutorialUI.Instance` (`TutorialUI.cs:15`), `PhoneUIController.active` (`PhoneUIController.cs:54`) |
| `QaMaestriaUiEditModeTests.cs` | 227, 271 | `TutorialUI.Instance`, `RecipeLockTooltip.OnDisable` (`RecipeLockTooltip.cs:36`) |
| `QaPersonalEditModeTests.cs` | 236, 243, 250, 257, 264, 271 | Helpers de reflexión → `StaffMenuUI` (`menuRoot`, `backdropRoot`, `closeBtn`, `selectionPanel`, `availableFriends`, `friendsGridContainer`, `pendingSelectedFriend`, `UpdateSelectionDisplay`, `OnConfirmSelectionClicked`, `OpenSelectionPanel`, `OnDismissHelperClicked`), `WorkerManager.Instance`, `StaffMenuUI.Instance`, `SaveManager._instance` |
| `QaTelLanzadorEditModeTests.cs` | 49, 77 | `ChefVsChefController.Instance` (`ChefVsChefController.cs:35`) |
| `QaTelMisionesRecetarioEditModeTests.cs` | 336 | `InvokePrivateMethod` → `PhoneUIController.OnDestroy/NavigateBack` (`PhoneUIController.cs:370,1243`) |
| `QaTutorialUiEditModeTests.cs` | 189, 216 | `HelperIntroDialogUI.modalRoot` (`HelperIntroDialogUI.cs:26`); `InvokePrivate` → `TutorialTargetIndicator.Awake/PointToUITransform/Update`, `TutorialUI.RelocateIfOverlappingTarget` |
| `Qc06AffinityHooksEditModeTests.cs` | 320 | `SetStaticPropertyBacking` → `CharacterAffinityService.Instance` (`CharacterAffinityService.cs:27`) |
| `Qc07Qc04ServiceAndChairEditModeTests.cs` | 347 | `SetStaticPropertyBacking` → `GridManager.Instance` (`GridManager.cs:41`) |
| `QuestSourcesEditModeTests.cs` | 138, 192 | `InvokePrivate` → `QuestManager.OnDestroy`; `SetSingleton` → `SaveManager._instance`, `ProgressionManager.Instance`, `QuestManager.Instance`, `EconomyManager._instance` |
| `RevCocinarFlujoEditModeTests.cs` | 372, 379, 386 | `InvokeLifecycle/InvokeMethod/SetStaticProperty` → `Awake` de InventoryManager/DeliveryCounter/CraftingStation, `ApplianceWorkstation.TickProduction`, `Instance` de InventoryManager/DeliveryCounter/GridManager |
| `RevContratarAyudanteEditModeTests.cs` | 126, 127, 297, 311 | `HelperIntroDialogUI.inviteTitleText/inviteBodyText` (`HelperIntroDialogUI.cs:32-33`), `SetStaticField`/`SetStaticPropertyBacking` → `SaveManager._instance`, `WorkerManager.Instance`, `HelperIntroDialogUI.Instance` |
| `RevEventosR34EditModeTests.cs` | 108, 127 | `OrderBoardService.OnOrdersChanged` (`OrderBoardService.cs:31`) |
| `RevMisionesRestauranteEditModeTests.cs` | 398 | `InvokePrivate` → `PhoneShopService.OnDestroy` (`PhoneShopService.cs:50`) |
| `SceneCycleAuditD20EditModeTests.cs` | 105, 320 | `InvokeLifecycle` → `Awake` de ObjectPoolManager/CustomerManager/CustomRadioManager/UnifiedMusicHub/OrderBoardService/AudioManager y `RegisterEvents/OnDestroy` de AudioManager; `AudioManager._instance` (`AudioManager.cs:11`) |
| `SceneSplitR1EditModeTests.cs` | 577 | `SaveManager.currentSaveData` (campo existente en `SaveManager.cs`) |
| `TutorialToStoryEditModeTests.cs` | 264, 501 | `EventSystem.m_EventSystems`; `InvokePrivate` → `TutorialUI.HandleShortcut` (`TutorialUI.cs:142`), `QuestManager.OnDestroy`, `TutorialManager.OnDestroy` |
| `VendorRelationshipAndArcLevelEditModeTests.cs` | 486 | `InvokePrivate` → `QuestManager.OnDestroy` |
| `VillageMessageServiceEditModeTests.cs` | 717 | `ResetSingleton` → `VillageMessageService.Instance` (`VillageMessageService.cs:48`) y `PhoneMessageUI.Instance` (`PhoneMessageUI.cs:21`) |

**Nota**: `PrimeraSesionFixEditModeTests.cs` está en la lista de pendientes pero ya no contiene patrones `?.SetValue/?.GetValue/?.Invoke` (pasada previa los cubrió): sin cambios.

---

## 3. No convertidos (falsos positivos / fuera del patrón)

| Archivo:línea | Código | Motivo |
|---|---|---|
| `VicunaCity2026EditModeTests.cs:863` | `visit?.Invoke(p);` | `visit` es un parámetro `Action<Vector2Int>` de la función local `Flood`, no un miembro de reflexión. El `?.` es una comprobación legítima de delegado nulo; no se tocó. |
| `RevEventosR34EditModeTests.cs:109,128` | `((Action)onOrdersChangedField.GetValue(null))?.Invoke();` | Tras convertir el `GetField(...)?.GetValue(...)` a variable + `Assert`, el `?.Invoke()` restante opera sobre el delegado `Action` (puede ser null si no hay suscriptores), no sobre un `MemberInfo`. Se dejó intacto para no cambiar el comportamiento. |

---

## 4. Archivos excluidos (no tocados)

`SaveManagerLifecycleEditModeTests.cs`, `SmokeDiaEditModeTests.cs`, `FixCh06RadioEditModeTests.cs`, `QaTransicionesEditModeTests.cs`, `QaPrologoUiEditModeTests.cs` (los edita otro agente), además de `QaGamepadEditModeTests.cs`, `QaTactilEditModeTests.cs`, los `Mobile*` y `RevMesasSillasEditModeTests.cs` que el informe previo ya reservaba a otros agentes.

## 5. Verificación

- No se ejecutó Unity (según la tarea, lo corre el agente posterior).
- Se re-ejecutó grep de `\?\.(SetValue|GetValue|Invoke)` en `Assets/_Projet/Scripts/Core/Editor`: en los archivos de la lista de pendientes solo quedan los dos casos de delegado documentados en la sección 3.
- Ningún archivo fuera de la tarea fue modificado.
