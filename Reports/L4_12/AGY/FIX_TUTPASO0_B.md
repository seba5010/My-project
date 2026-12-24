# FIX_TUTPASO0_B

**Fecha:** 2026-12-23
**Origen:** Revisión cruzada en `Reports/L1_04/oc_REV_CRUZADO_TUTPASO0.log` y `Reports/L4_12/AGY/REV_CUZADO_TUTPASO0.md`.
**Restricciones respetadas:** Sin ejecutar Unity, sin comandos git de escritura, sin tocar `SaveData`, `MicrowaveUI`, `PreservationUI`, `CustomerManager`, `WorkerManager`, arte ni escenas.

---

## Cambios aplicados

### B1 — Marcador inicial del paso 0 (órdenes viejas y pack inicial)
- **Archivo:** `Assets/_Projet/Scripts/Managers/TutorialManager.cs`
- Al iniciar en `TutorialStep.HarvestFirstCrop` dentro de `Start()`, `CaptureStep0Baseline(save)` registra en memoria:
  - las órdenes que ya tenían estado `PhoneOrderStatus.Entregado` (`baselineDeliveredOrders` / `baselineDeliveredOrderIds`), y
  - el stock normalizado inicial de `InventoryManager.Instance` (`baselineStockByNormalizedId` mediante `InventoryManager.NormalizeItemID`).
- `HasDeliveredPhonePurchaseWithStockForSession()` (usada por `HasDeliveredPhonePurchaseWithStock()` y `TryCompletePhonePurchaseStepFromStock()`) ahora exige:
  1. Que la orden `Entregado` no pertenezca al marcador inicial (`!IsBaselineDeliveredOrder(order)`).
  2. Que el stock actual sea mayor que cero y al menos `baselineStock + order.quantity`, evitando falsos positivos por el pack inicial (`ing_meat`, `ing_tomate_picado`, etc.) o por órdenes entregadas previas al tutorial.
- No se agregaron campos a `SaveData`.

### B2 — Apagado del resaltado del teléfono si `TutorialManager.Instance` es `null`
- **Archivo:** `Assets/_Projet/Scripts/UI/TutorialTargetIndicator.cs`
- En `RefreshPhoneTarget()`, se reemplazó la guarda `TutorialManager.Instance != null && ...` por:
  ```csharp
  var tm = TutorialManager.Instance;
  if (tm == null || !tm.isTutorialActive || tm.currentStep != TutorialStep.HarvestFirstCrop)
  {
      Hide();
      return;
  }
  ```
- Si `TutorialManager.Instance` es `null` mientras `guidingPhone` está activo, `Hide()` apaga inmediatamente `guidingPhone`, `statusArrow` y `pulseHighlight`.

### B3 — Integración de `TryCompletePhonePurchaseStepFromStock()`
- **Archivos:** `Assets/_Projet/Scripts/Managers/TutorialManager.cs`, `Assets/_Projet/Scripts/UI/TutorialTargetIndicator.cs`
- `TryCompletePhonePurchaseStepFromStock()` ahora se invoca desde:
  - `TutorialTargetIndicator.RefreshPhoneTarget()` durante el chequeo periódico del paso 0, llamando a `Hide()` si avanza el paso.
  - `TutorialManager.Update()` cuando queda pendiente el chequeo de inventario tras `Start()`.

### B4 — Reintento cuando `InventoryManager.Instance` es `null` en `Start`
- **Archivo:** `Assets/_Projet/Scripts/Managers/TutorialManager.cs`
- Si `InventoryManager.Instance` es `null` al ejecutar `CaptureStep0Baseline(save)` en `Start()`, se marca `pendingStep0InventoryCheck = true` y `step0StockBaselineCaptured = false`.
- En `Update()`, en cuanto `InventoryManager.Instance` deja de ser `null`, se limpia `pendingStep0InventoryCheck` y se ejecuta `TryCompletePhonePurchaseStepFromStock()`: si no hay compra nueva entregada durante el tutorial, captura entonces el marcador de stock (`CaptureStep0StockBaseline(inv)`).

### Ajustes a `FixTutorialPaso0EditModeTests`
- **Archivo:** `Assets/_Projet/Scripts/Core/Editor/FixTutorialPaso0EditModeTests.cs`
- Matriz de resoluciones actualizada a `(640, 960)`, `(1280, 720)` y `(1920, 1080)` para cubrir también la rama compacta móvil (`< 800`), validando tamaño de fuente `>= 14`, altura del texto y ajuste del panel dentro del canvas.
- Aislamiento completo de estáticos en `SetUp`/`TearDown` (`ExpansionManager.Instance`, `PhoneUIController.active`, `TutorialManager._instance`, `InventoryManager.Instance`, `SaveManager._instance`, `QuestManager.Instance`, `TutorialUI.Instance`, `TutorialTargetIndicator.Instance`) y aserción explícita en `SetStatic` si el miembro no existe.
- Cobertura explícita invocando `Awake`, `Start`, `Update` y `RefreshPhoneTarget` por reflexión:
  - `Step0TargetIndicator_HighlightsPhoneTabAndTiendaTile_AndHidesWhenInactiveOrNullManager`: verifica resaltado y apagado al cambiar de paso, desactivar tutorial o quedar `TutorialManager.Instance == null` (B2).
  - `Step0_DoesNotAutoComplete_WithOldDeliveredOrderAndStarterPack`: verifica que orden `Entregado` previa + stock del pack inicial no autocompletan el paso 0, incluso si entra una orden nueva sin ganancia real de stock (B1).
  - `Step0_CompletesViaTryComplete_OnlyWhenNewPurchaseDeliveredDuringTutorial`: verifica avance a `CookFirstDish` mediante `TryCompletePhonePurchaseStepFromStock()` al entregarse una compra nueva durante el tutorial (B1/B3).
  - `Step0_RetriesInventoryCheck_WhenInventoryManagerIsNullInStart`: verifica reintento en `Update()` cuando `InventoryManager.Instance` es `null` en `Start()` (B4/B3).

---

## Verificación
- **No se ejecutó Unity** por restricción explícita de la tarea. Queda pendiente correr `FixTutorialPaso0EditModeTests` (y la suite de tutorial relacionada) en Unity EditMode.
