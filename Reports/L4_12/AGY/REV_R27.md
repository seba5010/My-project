# REV_R27 · Revisión del rediseño R27 de nombres en catálogos

- **Fecha**: 2026-12-22
- **Revisado**: `FIX_R27_TEXTOS.md` (Codex) y los cambios en `ProductCardLayout.cs`, `InventoryUI.cs`, `MarketUI.cs`, `BuildUI.cs` y `ProductCardLayoutEditModeTests.cs`.
- **Cotejado con**: `HUDFixEditModeTests.cs`, `BuildSystemEditModeTests.cs`, `UatP0RegressionTests.cs`, `RestaurantSceneSetupEditor.cs` (layout generado de los modales), `UIFontHelper.cs` y `UIScrollHelper.cs`.
- **Método**: lectura de código y aritmética de rects con el CanvasScaler real (1920×1080, match 0.5). **No se ejecutó Unity, no se usó git y no se modificó ningún archivo** salvo este informe.

## Veredicto

El rediseño es sólido en lo esencial: la geometría de las tres tarjetas cuadra sin solapes, los iconos nulos quedan ocultos (R27), no hay recálculo de layout por frame y las celdas no desbordan ni en 720×1280 ni en 1920×1080. Sí quedan problemas reales: las pruebas nuevas no prueban el "salto de línea" que anuncian y nunca se ejecutaron, un botón de compra pierde su estado deshabilitado y las pestañas inactivas del mercado quedan ilegibles.

## Hallazgos en los cambios R27

### R1 · [Media] Las pruebas dicen "Wraps" pero no prueban el salto de línea

- **Archivo:línea**: `Assets/_Projet/Scripts/Core/Editor/ProductCardLayoutEditModeTests.cs:117` (también `:63`, `:84`, `:99`; lo anuncia `FIX_R27_TEXTOS.md:22`).
- **Escenario**: `CheckName` solo comprueba `horizontalOverflow == Wrap`, `resizeTextForBestFit` y `resizeTextMinSize >= 14`. Un cambio que dejara los nombres en una sola línea truncada seguiría pasando los tres tests. Tampoco se verifica que el último elemento (badge/precio) quede dentro de la tarjeta.
- **Arreglo (2 líneas)**:
```csharp
Assert.Greater(label.preferredHeight, label.fontSize * 1.5f, "El nombre de prueba debe ocupar 2+ líneas");
Assert.LessOrEqual(label.preferredHeight, 48f, "El nombre debe caber en la banda de 48 px");
```

### R2 · [Media] Las pruebas nuevas nunca se ejecutaron y no llevan `[Category]`

- **Archivo:línea**: `FIX_R27_TEXTOS.md:24` y `ProductCardLayoutEditModeTests.cs:11`.
- **Escenario**: el propio informe admite "Unity quedó cerrado" y "Claude tiene pendiente ejecutar EditMode". Además, a diferencia de prácticamente todas las suites del proyecto (p. ej. `HUDFixEditModeTests.cs:13`), esta clase no tiene `[Category]`, por lo que queda fuera de los lotes selectivos por categoría.
- **Arreglo (2 líneas)**:
```csharp
[TestFixture]
[Category("VDC_L4_12_R27_PRODUCT_CARDS")]
```

### R3 · [Baja] Icono de mueble sin fallback canónico: la celda queda vacía

- **Archivo:línea**: `InventoryUI.cs:404-405` y `BuildUI.cs:352-353`.
- **Escenario**: un `FurnitureSO` con `shopIcon == null` (pero con `spriteFront` válido) muestra la tarjeta sin icono. R27 pide enlazar el sprite canónico antes de rendirse; aquí directamente se oculta.
- **Arreglo (2 líneas)**:
```csharp
Sprite icon = furn.shopIcon != null ? furn.shopIcon : furn.spriteFront;
iconImg.sprite = icon; iconImg.enabled = icon != null;
```
(En `BuildUI`, `icon = mysterySprite != null ? mysterySprite : (item.shopIcon != null ? item.shopIcon : item.spriteFront);`)

### R4 · [Baja] El catálogo de construcción vuelve al tope en cada repoblado

- **Archivo:línea**: `BuildUI.cs:282`.
- **Escenario**: el jugador desplaza el catálogo y luego se desbloquea una expansión (`RefreshExpansion` → `PopulateCatalog`, `BuildUI.cs:76-80`) o se reentra al modo construcción: `content.anchoredPosition = Vector2.zero` resetea el scroll aunque el filtro no haya cambiado. Contradice el `anchoredPosition.y` preservado por `ProductCardLayout.ConfigureGrid` (`ProductCardLayout.cs:26`).
- **Arreglo (2 líneas)**:
```csharp
// eliminar la línea 282: el ScrollRect ya acota al reconstruir
// o: if (currentFilter != lastPopulatedFilter) content.anchoredPosition = Vector2.zero;
```

### R5 · [Baja] El mensaje de almacén vacío queda forzado al tamaño de celda de la grilla

- **Archivo:línea**: `BuildUI.cs:416-421`.
- **Escenario**: `emptyMsg` se parenta a `itemsContainer`, que tiene `GridLayoutGroup`, así que su `sizeDelta = 460×90` es sobrescrito a 280×130. Con `VDC_TextScale = 1.18` el texto largo (≈168 caracteres) ocupa ~7 líneas a 17 pt y se recorta contra los 114 px útiles.
- **Arreglo (2 líneas)**:
```csharp
emptyMsg.AddComponent<LayoutElement>().ignoreLayout = true;
// o parentar emptyMsg al viewport/panel en vez de a itemsContainer
```

### R6 · [Baja] `ConfigureName` fija el mínimo en 14 sin acotarlo al máximo

- **Archivo:línea**: `ProductCardLayout.cs:52-53`.
- **Escenario**: si en el futuro se llama con una etiqueta de menos de 14 pt, `resizeTextMinSize (14) > resizeTextMaxSize (fontSize)` y el resultado de Best Fit no está garantizado. Hoy todas las llamadas son 14/15, así que no falla.
- **Arreglo (2 líneas)**:
```csharp
label.resizeTextMinSize = Mathf.Min(14, label.fontSize);
label.resizeTextMaxSize = label.fontSize;
```

## Hallazgos preexistentes en los archivos revisados

### P1 · [Media] `SetupButton` anula el estado deshabilitado del botón Comprar

- **Archivo:línea**: `MarketUI.cs:406-407` (causa: `UIFontHelper.cs:196`).
- **Escenario**: sin monedas, `buyBtn.interactable = canAfford` se aplica y una línea después `UIFontHelper.SetupButton` fuerza `interactable = true`. El botón gris "Comprar" sigue siendo clickable; el clic solo imprime un warning desde `BuyItem`. El proyecto ya documenta este peligro en `ExpansionUI.cs:223` y `CharacterCardUI.cs:148`.
- **Arreglo (2 líneas)**:
```csharp
UIFontHelper.SetupButton(buyBtn, 1.05f, 0.95f);
buyBtn.interactable = canAfford;
```

### P2 · [Media] Las pestañas inactivas del mercado nunca recuperan un color legible

- **Archivo:línea**: `MarketUI.cs:246` y `MarketUI.cs:258-269`.
- **Escenario**: `CreateCategoryTab` pinta todas las etiquetas de marrón oscuro `(0.18, 0.12, 0.08)` y `UpdateTabVisuals` solo recolorea la `Image`. Las 4 pestañas inactivas quedan texto oscuro sobre fondo azul oscuro `(0.2, 0.23, 0.28)`.
- **Arreglo (2 líneas)**:
```csharp
Text lbl = child.GetComponentInChildren<Text>();
if (lbl != null) lbl.color = isActive ? new Color(0.18f, 0.12f, 0.08f) : Color.white;
```

### P3 · [Baja] La barra contextual de construcción tapa las pestañas centrales

- **Archivo:línea**: `BuildUI.cs:468-472`.
- **Escenario**: al mover un mueble, `Build_ContextualBar` (440×52, anclada abajo, y = 135..187) se dibuja sobre el Canvas después del panel y cubre la fila de pestañas (y = 149.6..190.4 en un panel de 170 px): 3-4 pestañas del centro quedan sin poder pulsarse.
- **Arreglo (2 líneas)**:
```csharp
rt.anchoredPosition = new Vector2(0f, 200f); // por encima de las pestañas (190.4)
// o parentar la barra dentro del BuildPanel con un layout propio
```

### P4 · [Baja] Destrucción diferida: un frame con celdas duplicadas en la grilla

- **Archivo:línea**: `InventoryUI.cs:319-321` y `MarketUI.cs:327-329`.
- **Escenario**: en Play Mode `Destroy` no elimina al instante; las tarjetas nuevas se crean antes de que mueran las viejas, el `ContentSizeFitter` ve el doble de hijos durante un frame y el ScrollRect salta. En EditMode las viejas quedan hasta el final del frame (y el `foreach` puede saltarse hijos al destruirlas).
- **Arreglo (2 líneas)**:
```csharp
child.gameObject.SetActive(false); // el LayoutGroup ignora inactivos de inmediato
Destroy(child.gameObject);
```

## Comprobado sin hallazgo

### Geometría de las tarjetas (unidades de Canvas)

| Tarjeta | Tamaño | Icono (y) | Banda nombre (y) | Barra inferior (y) | Holguras |
| --- | --- | --- | --- | --- | --- |
| Inventory | 280×184 | 58±29 → [29, 87] | 1±24 → [-23, 25] | badge [-50, -26] · botón [-83, -55] | 4 / 3 / 5 px |
| Market | 280×200 | 62±28 → [34, 90] | 6±24 → [-18, 30] | stock [-46, -22] · botón [-88, -52] | 4 / 4 / 6 px |
| Build | 280×130 | 37±24 → [13, 61] | -14±24 → [-38, 10] | precio [-63, -39] | 3 / 1 px |

No hay solape entre nombre, icono, contador/stock/precio y botón. El caso más ajustado es Build nombre↔precio (1 px), sin intersecar.

### Resoluciones 720×1280 y 1920×1080

- Con `CanvasScaler` 1920×1080 y `match = 0.5`, 720×1280 produce un canvas de **1080×1920** unidades; 1920×1080 produce **1920×1080**. En ambos, los modales fijos caben: Inventory 760×540, Market 820×560, BuildPanel 170 de alto.
- Columnas con `GridLayoutGroup.Flexible` y spacing 15: Inventory (viewport 684) → **2** (575 ≤ 684; 3 = 870 no cabe); Market (738) → **2**; Build (720×1280: 1080-290 = 790; 1920×1080: 1630) → **2** y **5** respectivamente. Ninguna celda desborda. Incluso en una ventana extrema de 360×800 (canvas ≈ 966 de ancho) los modales de 760/820 caben.
- El ancho útil del nombre es 260 px en las tres vistas (≥ 250, R27), y stock/precio/contador también 260.

### Otros puntos pedidos

- **Layout por frame**: ninguno. `InventoryUI`, `MarketUI` y `ProductCardLayout` no tienen `Update`; `BuildUI.Update` solo llama a `UpdateContextualBar`, que lee `activeSelf` y no marca layout dirty. `ConfigureGrid`/`ConfigureName` se ejecutan al poblar, no por frame.
- **Image con sprite nulo (R27)**: los iconos de las tres vistas quedan con `enabled = sprite != null` (con fallback a `IngredientSO` en insumos). Las únicas `Image` con sprite nulo son fondos sólidos deliberados (fondo de tarjeta, botones de color y la `NameBand` crema), no placeholders blancos.
- **Relación del NPC**: `VendorUI` no fue modificado por R27. El único texto de vínculo (`MerchantBondText`) va en y = -74..-112; el timer en -48..-70 y el scroll empieza en 139 desde arriba, sin solape. Nota menor: el rect del rol llega a -76 (2 px de solape de rect con el vínculo); a 15 pt el glifo no lo alcanza, pero con `VDC_TextScale = 1.18` queda al límite.
- **Contrato de tests existentes**: se mantienen las 16 condiciones de cadena de `HUDFixEditModeTests` para Inventory/Build y `NameText`/`PriceText` de `BuildSystemEditModeTests`.

## Limitaciones

- Sin Unity no se pudieron ejecutar los 3 tests nuevos ni ver el render real; la verificación de tamaños es analítica sobre los rects y el CanvasScaler.
- La medición de textos de `FIX_R27_TEXTOS.md:21` es una estimación con Pillow, no el renderizado de Unity; a `VDC_TextScale = 1.35` el rango Best Fit (14..19 pt) no fue medido y podría truncar nombres de 3+ líneas.
