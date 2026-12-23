# FIX_TUTORIAL_PASO0 — Guía visual, texto y autocompletado del Paso 0

**Fecha:** 2026-12-23  
**Objetivo:** Resolver el riesgo 1 de `Reports/L4_12/AGY/AUDIT_PRIMEROS_10_MIN.md` mejorando exclusivamente la guía del Paso 0 (`HarvestFirstCrop` cuando el huerto está bloqueado), sin modificar precios, tiempos de entrega, fórmulas económicas, `SaveData`, `PhoneShopService`, escenas ni arte.

## Cambios realizados

1. **Resaltado visible en `phoneTab` y `Tile_Tienda` sin bloquear clics** (`Assets/_Projet/Scripts/UI/TutorialTargetIndicator.cs`):
   - `PointToUITransform` ahora genera y posiciona dos elementos no bloqueantes (`raycastTarget = false`, `LayoutElement.ignoreLayout = true`):
     - `TutorialOpenArrow` (`statusArrow`): flecha indicadora con rebote y pulso continuo en `Update()` usando `Time.unscaledTime`.
     - `TutorialPulseHighlight` (`pulseHighlight`): marco dorado pulsante sobre el `RectTransform` objetivo (`phoneTab` cuando el teléfono está cerrado; `Tile_Tienda` cuando está abierto en inicio), visible incluso dentro de `RectMask2D`.
   - `RefreshPhoneTarget()` detiene el resaltado si el tutorial deja de estar activo o abandona `TutorialStep.HarvestFirstCrop`, y `Hide()` / `OnDestroy()` limpian ambos objetos.
   - Se exponen `ActiveUIArrow` y `ActiveUIPulseHighlight` como propiedades públicas para inspección en EditMode.

2. **Texto claro de Paso 0: `Directo` instantáneo vs `Paquete` con espera** (`Assets/_Projet/Scripts/Managers/TutorialManager.cs`):
   - `HarvestPhoneShopMessage` actualizado a:
     `"Abre la app Tienda en el teléfono y compra un ingrediente. Para el tutorial conviene la entrega Directo porque llega al instante; Paquete tarda 2 minutos."`
   - Mantiene longitud compacta (~150 caracteres) para conservar fuente `>= 14 pt` sin recorte tanto en PC (`1920x1080`, `1280x720`) como en móvil (`2400x1080`).

3. **Autocompletado del Paso 0 si ya compró antes de llegar al paso** (`Assets/_Projet/Scripts/Managers/TutorialManager.cs`):
   - Se agregó `HasDeliveredPhonePurchaseWithStock()` y `TryCompletePhonePurchaseStepFromStock()`, integrados en `ResolveEffectiveStep()` y `Start()`.
   - Cuando `exp_crops` está bloqueado, detecta si existe una orden en `SaveData.phoneShopOrders` con `status == PhoneOrderStatus.Entregado`, `quantity > 0` y stock real `> 0` en `InventoryManager.Instance`, avanzando automáticamente a `TutorialStep.CookFirstDish` (sin confundirse con el starter pack inicial ni con paquetes `EnCamino`/`ListoParaRetirar`).

4. **Pruebas EditMode** (`Assets/_Projet/Scripts/Core/Editor/FixTutorialPaso0EditModeTests.cs`):
   - `Step0Message_ExplainsDirectoInstantAndPaqueteDelay_AndFits14Pt` (`1280x720`, `1920x1080`, `2400x1080`).
   - `Step0TargetIndicator_HighlightsPhoneTabAndTiendaTile_WithoutBlockingRaycasts`.
   - `Step0_AutoCompletes_WhenDeliveredPhonePurchaseStockAlreadyExists`.
   - `Step0_DoesNotAutoComplete_WithStarterPackOnly_OrInTransitParcel_OrZeroStock`.

## Verificación
- **Nota:** No se ejecutó Unity (compilación/test runner pendiente de ejecución en Unity Editor por restricción de la tarea).
- Revisión de tipos, `using` y visibilidad: las pruebas usan únicamente API pública y reflexión sobre campos/ciclo de vida privados sin invocar métodos `internal` desde Editor.
