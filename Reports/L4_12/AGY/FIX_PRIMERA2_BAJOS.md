# FIX_PRIMERA2_BAJOS — Corrección de los 3 Riesgos Bajos de REV_PRIMERA_SESION2

- **Fecha**: 2026-12-22
- **Agente**: Antigravity (Gemini Hydrogen Medium)
- **Referencia**: `Reports/L4_12/AGY/REV_PRIMERA_SESION2.md`

---

## 1. Correcciones aplicadas (`archivo:linea`)

1. **`Assets/_Projet/Scripts/Input/TouchInputManager.cs:104-110`**
   - `IsWorldGestureBlocked()` ahora incluye `UIInputFocusGuard.IsModalBlockingWorld` además de `IsTextInputFocused`, `KitchenBlocksInput` y `IsPhoneBlockingWorld`.
   - Mantiene intacta la cámara libre en modo construcción (`BuildManager.isBuildMode` no activa `IsModalBlockingWorld`) y el paneo/zoom normal cuando no hay ningún modal abierto.
   - Verificado que las pruebas existentes `MobileAndCameraQualityEditModeTests` (`T03`, `T04`), `MobileLayoutEditModeTests.TouchStartedOnWorld_At20x9_PansCamera`, `MobilePassL403EditModeTests` (`R32`) y `QaTactilEditModeTests` no abren modales durante sus casos de paneo/zoom.

2. **`Assets/_Projet/Scripts/UI/TutorialTargetIndicator.cs:107-118, 149, 173, 198, 219, 240, 355-363, 396-409`**
   - Añadido flag `focusedCameraOnTarget` (se marca `true` cuando `PointToTransform` llama a `CameraController2D.Instance.FocusOn(target.position)`) y el helper `ResumeCameraFollowingIfFocused()`.
   - Cuando el indicador termina de señalar un objeto (`Hide()`, `OnDestroy()`, cambio a indicador UI en `RefreshServiceTarget()`, `RefreshPhoneTarget()` o `PointToUITransform()`), llama a `CameraController2D.Instance.ResumeFollowing()` sin esperar a que el jugador mueva el joystick o pulse teclas.

3. **`Assets/_Projet/Scripts/UI/TutorialUI.cs:94, 211-244`**
   - Añadido `IsPhoneBlockingBanner` y `SyncPhoneRaycastBlock()`, invocado en `Update()` y aplicado también en `ShowTutorialPanel()`.
   - Mientras `PhoneUIController.Instance.BlocksWorldInput` es verdadero, `tutorialRaycaster.enabled`, `canvasGroup.interactable` y `canvasGroup.blocksRaycasts` quedan en `false` para que el banner del tutorial no reciba toques ni clics; al cerrarse el teléfono se restauran automáticamente si el panel sigue activo.

4. **Pruebas EditMode nuevas (`Assets/_Projet/Scripts/Core/Editor/FixPrimera2BajosEditModeTests.cs`)**
   - `TouchInputManager_BlocksPanWhenModalOpen_AllowsPanInBuildMode`
   - `TutorialTargetIndicator_Hide_ResumesCameraFollowingAfterFocusOn`
   - `TutorialUI_DisablesBannerRaycastsWhilePhoneOpen_AndRestoresWhenClosed`

---

## 2. Revisión de guardas del tutorial en `InventoryUI` y `RecipeMasteryUI`

- Se revisaron todos los pasos de `TutorialStep` y `TutorialManager.GetMessageForStep()` (`Assets/_Projet/Scripts/Managers/TutorialManager.cs:9-17, 200-222`):
  - `HarvestFirstCrop` (0): cosechar parcela o comprar en la tienda del teléfono.
  - `CookFirstDish` (1): tocar `Cocina a Gas` y cocinar primer platillo.
  - `ServeCustomer` (2): abrir restaurante (`CERRADO`), tomar pedido, retirar plato y servir en mesa.
  - `ExplainMarketAndFarming` (3): paso informativo (`Siguiente`).
  - `ExplainQuestsAndFinish` (4): paso informativo (`Finalizar`).
- **Conclusión**: Ningún paso del tutorial pide abrir `Inventario`, `Almacén`, `Construir` ni `Maestría`. Por lo tanto, se mantienen intactas las guardas `InventoryUI.IsBlockedByPhoneOrTutorial()` (`Assets/_Projet/Scripts/UI/InventoryUI.cs:105-112`) y `RecipeMasteryUI.IsBlockedByPhoneOrTutorial()` (`Assets/_Projet/Scripts/UI/RecipeMasteryUI.cs:130-137`) sin editar esos archivos.
