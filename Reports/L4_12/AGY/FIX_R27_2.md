# FIX_R27_2 · Correcciones P1, P2, R3, R5 y P3 (MarketUI / BuildUI)

- **Fecha**: 2026-12-22
- **Base**: `Reports/L4_12/AGY/REV_R27.md`
- **Alcance permitido**: solo `Assets/_Projet/Scripts/UI/MarketUI.cs` y `Assets/_Projet/Scripts/UI/BuildUI.cs`.
- **Método**: lectura de código + edición quirúrgica. **No se ejecutó Unity**, no se usó git y no se tocó ningún otro archivo.
- **Firmas**: no se cambió ninguna firma de método ni campo público.

## Correcciones aplicadas

### P1 · Botón Comprar clickeable sin monedas

- **Archivo**: `MarketUI.cs:411-414` (antes `405-407`).
- **Causa confirmada**: `UIFontHelper.SetupButton` (líneas 196) fuerza `button.interactable = true`; el `buyBtn.interactable = canAfford` se aplicaba antes y quedaba anulado.
- **Cambio**:
  ```csharp
  Button buyBtn = buyBtnGO.AddComponent<Button>();
  UIFontHelper.SetupButton(buyBtn, 1.05f, 0.95f);
  // P1: SetupButton fuerza interactable = true; el estado de compra se aplica después.
  buyBtn.interactable = canAfford;
  ```
- **Resultado**: sin monedas suficientes el botón queda gris y no recibe clic; con monedas sigue operativo.

### P2 · Pestañas inactivas del mercado ilegibles

- **Archivo**: `MarketUI.cs:269-274` (`UpdateTabVisuals`).
- **Causa confirmada**: `CreateCategoryTab` pintaba todas las etiquetas de marrón oscuro y `UpdateTabVisuals` solo recoloreaba la `Image`; las inactivas quedaban texto oscuro sobre fondo azul oscuro.
- **Cambio**: además de la `Image` se recolorea el `Text` hijo:
  ```csharp
  Text lbl = child.GetComponentInChildren<Text>(true);
  if (lbl != null)
      lbl.color = isActive ? new Color(0.18f, 0.12f, 0.08f) : Color.white;
  ```
- **Resultado**: pestaña activa mantiene texto oscuro sobre dorado; inactivas pasan a blanco sobre azul oscuro.

### R3 · Icono de mueble sin fallback

- **Archivo**: `BuildUI.cs:352-355`.
- **Causa confirmada**: solo se usaba `item.shopIcon`; un `FurnitureSO` con `shopIcon == null` pero `spriteFront` válido mostraba la celda vacía (verificado: `FurnitureSO` declara ambos campos, `spriteFront` en línea 75).
- **Cambio**:
  ```csharp
  Sprite icon = mysterySprite != null ? mysterySprite : (item.shopIcon != null ? item.shopIcon : item.spriteFront);
  iconImg.sprite = icon;
  iconImg.enabled = icon != null;
  ```
- **Resultado**: prioridad misterio (Tuliluffy bloqueado) → `shopIcon` → `spriteFront`; si los tres son nulos, la `Image` queda deshabilitada (nunca placeholder blanco).

### R5 · Mensaje de almacén vacío recortado por el GridLayoutGroup

- **Archivo**: `BuildUI.cs:418-436`.
- **Causa confirmada**: `emptyMsg` era hijo de `itemsContainer` (con `GridLayoutGroup`), que sobrescribía su `sizeDelta` al tamaño de celda.
- **Cambio**:
  - `emptyMsg.AddComponent<LayoutElement>().ignoreLayout = true;`
  - El rect se ancla arriba y se estira al ancho disponible: `anchorMin = (0,1)`, `anchorMax = (1,1)`, `pivot = (0.5,1)`, `anchoredPosition = (0,-8)`, `sizeDelta = (-24, 120)`.
  - Texto con offsets `(12,6)`/`(-12,-6)` para aprovechar el alto.
- **Resultado**: el mensaje conserva su tamaño propio y ancho completo del viewport; el texto largo ya no se recorta contra una celda de 280×130.

### P3 · Barra contextual de construcción sobre las pestañas

- **Archivo**: `BuildUI.cs:472-485`.
- **Causa confirmada**: `Build_ContextualBar` (440×52) se anclaba al Canvas en `y = 135..187`, solapando la fila de pestañas del BuildPanel (170 px de alto → `y = 149.6..190.4`).
- **Cambio**:
  - Se parenta en el mismo espacio que el `BuildPanel` (su padre, la safe area; fallback al Canvas si no existe).
  - `anchoredPosition = (0, 200)`: la barra ocupa `200..252`, con ~9.6 unidades de holgura sobre las pestañas.
- **Resultado**: al mover un mueble, la barra Almacenar/Vender/Cancelar queda por encima y las 8 pestañas siguen siendo pulsables. Al compartir el espacio de la safe area, la holgura se mantiene en móviles con notch/home indicator.

## Verificación de no regresión (estática)

- `HUDFixEditModeTests.BuildUI_UsesMinimumReadableFontSizes_ForTabsAndContextActions` lee `BuildUI.cs` por cadenas: se conservaron intactas todas las llamadas que exige (`ApplyCozyStyle(t, 14, tabTextColor, true);`, `ApplyCozyStyle(txt, 14, Color.white, true);`, `ApplyCozyStyle(emTxt, 14, new Color(0.95f, 0.90f, 0.80f), true);`, `ApplyCozyStyle(t, 14, Color.white, true);`) y ninguna de las prohibidas reaparece.
- `ProductCardLayoutEditModeTests.Build_WrapsName_BetweenIconAndPrice`: con un `FurnitureSO` de prueba sin sprites, el icono queda con `Image.enabled = false` pero el `RectTransform` "Icon" sigue existiendo, así que las aserciones de geometría no cambian.
- `FrenzyAndButtonAuditEditModeTests.ButtonSetup_AssignsTargetGraphic_AndDisablesChildRaycasts` prueba `SetupButton` directamente; no se modificó `UIFontHelper`.
- No hay pruebas en `Assets/_Projet/Scripts/Core/Editor/` que referencien `Build_ContextualBar` ni el mensaje `AlmacenVacioMsg`.

## Pendientes / fuera de alcance

- **R4** (scroll del catálogo de construcción vuelve al tope en cada repoblado, `BuildUI.cs:282`): no estaba en el encargo; no se tocó.
- **R1, R2, R6, P4** (tests de tarjetas, `[Category]`, mínimo de Best Fit, destrucción diferida): viven en `ProductCardLayoutEditModeTests.cs`, `ProductCardLayout.cs` e `InventoryUI.cs`, no autorizados en esta tarea.
- No se pudo ejecutar la suite EditMode en Unity; la verificación es analítica sobre los rects y sobre las cadenas que las pruebas existentes inspeccionan.
