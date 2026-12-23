# QA_COMANDAS — Auditoría de Tablero de Comandas, Tarjetas, Notas de Mesa y Resumen de Fin de Día

- **Fecha**: 2026-12-22
- **Agente**: Antigravity (Gemini Hydrogen Medium)
- **Ámbito**: `OrderBoardUI.cs`, `OrderCardUI.cs`, `OrderBoardInitializer.cs`, `TableOrderNotesUI.cs`, `DaySummaryUI.cs` (resoluciones objetivo: móvil apaisado `2400x1080` / `1280x720` y PC)
- **Reglas verificadas**: R27, R28 punto 3, 4.6.1

## Hallazgos (`archivo:línea`) y Correcciones

1. **`Assets/_Projet/Scripts/UI/OrderBoardUI.cs:78-92, 134-142, 318-334` — Cierre, estado por defecto y raycasts**:
   - **Hallazgo**: `Awake()` no desactivaba `workersPanelRoot`, no reiniciaba explícitamente `panelCanvasGroup.alpha/blocksRaycasts/interactable` si el componente ya existía, ni deshabilitaba `GraphicRaycaster` en `OrderBoardCanvas` cuando estaba cerrado. En `Close()`, `panelRoot.SetActive(false)` quedaba diferido a `Update()` al terminar el fade.
   - **Corrección**: `Awake()` y `Close()` ahora fuerzan `alpha = 0f`, `blocksRaycasts = false`, `interactable = false`, desactivan `panelRoot`, `backdropRoot`, `workersPanelRoot` y deshabilitan `GraphicRaycaster` (`SetCanvasRaycasterEnabled(false)`), reactivándolo en `Open()`.

2. **`Assets/_Projet/Scripts/UI/OrderBoardUI.cs:345-380, 495-530` — Botón cerrar `SetAsLastSibling` tras cada refresco y tarjetas huérfanas**:
   - **Hallazgo**: `RebuildOrderList()` y `RebuildWorkerList()` usaban `Destroy(card.gameObject)` sin desvincular ni desactivar el objeto en el mismo frame (dejando hijos temporales durante `ForceRebuildLayoutImmediate` y objetos huérfanos en EditMode), retornaban antes de reconstruir el layout cuando `orders.Count == 0`, y no llamaban a `closeButton.transform.SetAsLastSibling()` tras refrescar la lista.
   - **Corrección**: Se desactivan y desvinculan (`SetParent(null, false)`) inmediatamente las tarjetas previas (usando `DestroyImmediate` en EditMode), se ejecuta `ForceRebuildLayoutImmediate` incluso con 0 órdenes, y se invoca `closeButton.transform.SetAsLastSibling()` al final de `RebuildOrderList()` y `RebuildWorkerList()`.

3. **`Assets/_Projet/Scripts/UI/OrderBoardInitializer.cs:165-275, 340-490` — Fuentes `< 14 pt`, nombres de plato cortados y layout del `VerticalLayoutGroup`**:
   - **Hallazgo**: En `CreateProgrammaticOrderCardPrefab()`, `RecipeNameText` tenía `resizeTextForBestFit = true` con `resizeTextMinSize = 10` dentro de una `CenterColumn` de solo `100 px` mientras `LeftColumn` acaparaba `minWidth = 200`, provocando recorte o encogimiento bajo `14 pt` en nombres largos; además `DishSpriteImage` iniciaba con `enabled = true` sin sprite y `Header`/`CloseButton`/`ScrollView`/`Footer` carecían de `LayoutElement` dentro del `VerticalLayoutGroup`/`HorizontalLayoutGroup`.
   - **Corrección**: Se ajustó `LeftColumn` (`minWidth = 110, preferredWidth = 130, flexibleWidth = 0.5f`) y `CenterColumn` (`minWidth = 160, preferredWidth = 190, flexibleWidth = 1f`), se fijó `RecipeNameText` en `14 pt` sin `resizeTextForBestFit` con `Wrap` y `minHeight = 36`, `DishSpriteImage.enabled = false` por defecto, `fontSize = 14` base en `StateText`/`PriorityText`/`ViewTableButton`, y se añadieron `LayoutElement` a `Header`, `CloseButton` (`44x44`, `flexibleWidth = 0`), `ScrollView` (`flexibleHeight = 1`) y `Footer`.

4. **`Assets/_Projet/Scripts/UI/OrderCardUI.cs:113-122, 165-190` — Barra de paciencia e icono sin sprite**:
   - **Hallazgo**: `patienceFillImage` usaba `fillAmount` sin proteger `NaN`/`Infinity`, sin desactivar la imagen en `0` (posible línea residual) y sin anclaje `Vector2.zero` si la imagen no era `Image.Type.Filled`.
   - **Corrección**: Se limpia `dishSpriteImage.sprite = null` cuando no hay sprite, se sanea `PatienceRatio` contra `NaN`/`Infinity`, se desactiva `patienceFillImage.enabled` en `<= 0.001f`, y si `type != Image.Type.Filled` se ancla en `Vector2.zero` ajustando el ancho dentro del padre.

5. **`Assets/_Projet/Scripts/UI/TableOrderNotesUI.cs:456-462` — Barra de paciencia en fichas de mesa**:
   - **Hallazgo**: `BindSlip` multiplicaba `pRatio * (SlipWidth - 4f)` sin proteger `NaN`, sin usar el ancho real de la ficha cuando `ApplyResponsiveLayout` reduce el widget y sin ocultar la barra cuando `pRatio <= 0`.
   - **Corrección**: Se fuerza `anchorMin = anchorMax = pivot = Vector2.zero`, se protege `NaN`/`Infinity`, se usa el ancho real del `RectTransform` de la ficha (fallback `SlipWidth`) y se desactiva `barImg.enabled` cuando `pRatio <= 0.001f`.

6. **`Assets/_Projet/Scripts/UI/DaySummaryUI.cs:310-355` — Ancho responsivo y cifras coherentes**:
   - **Hallazgo**: `panelRect.sizeDelta` era fijo (`720f`) sin acotarse al ancho disponible en viewports estrechos, y `RefreshContent()` no acotaba valores negativos si algún contador llegara corrupto.
   - **Corrección**: Se acota el ancho a `Mathf.Min(720f, availableWidth - 32f)` en `Show()`, manteniendo `720x290` abajo-centro en `2400x1080`, `1280x720` y `1920x1080` sin tapar botones ni el botón cerrar (`SetAsLastSibling()`), y se aplica `Mathf.Max(0, ...)` a los contadores del día.

## Verificación
- **Unity EditMode / PlayMode**: `NOT_RUN` (prohibición explícita de ejecutar Unity en esta sesión).
- **Pruebas nuevas**: `Assets/_Projet/Scripts/Core/Editor/QaComandasEditModeTests.cs` (`[Category("VDC_QA_COMANDAS")]`, 4 casos cubriendo `2400x1080`, `1280x720` y `1920x1080`).
