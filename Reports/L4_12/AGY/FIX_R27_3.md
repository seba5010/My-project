# FIX_R27_3 · Correcciones R4, R1, R2, R6 y P4 (BuildUI / tarjetas / inventario)

- **Fecha**: 2026-12-22
- **Base**: `Reports/L4_12/AGY/REV_R27.md` (hallazgos R1, R2, R4, R6, P4) y `Reports/L4_12/AGY/FIX_R27_2.md` (sección Pendientes).
- **Alcance permitido y usado**: `Assets/_Projet/Scripts/UI/BuildUI.cs`, `Assets/_Projet/Scripts/UI/ProductCardLayout.cs`, `Assets/_Projet/Scripts/UI/InventoryUI.cs`, `Assets/_Projet/Scripts/Core/Editor/ProductCardLayoutEditModeTests.cs`.
- **Método**: lectura del código y edición quirúrgica con la herramienta de edición. **No se ejecutó Unity**, no se usó git y no se tocó ningún otro archivo.
- **Firmas**: no se cambió ninguna firma de método ni campo público existente (solo se añadieron dos campos privados y una función privada de prueba).

## Verificación de cada hallazgo

| ID | Archivo | ¿Confirmado en código? | Acción |
| --- | --- | --- | --- |
| R4 | `BuildUI.cs:282` | Sí: `content.anchoredPosition = Vector2.zero` en cada `PopulateCatalog`, también desde `RefreshExpansion` y `HandleBuildModeToggled`. | Corregido |
| R1 | `ProductCardLayoutEditModeTests.cs` | Sí: `CheckName` solo comprueba propiedades (`Wrap`, Best Fit, min ≥ 14), nunca que el texto ocupe 2+ líneas ni que el badge quede dentro. | Corregido (variante robusta) |
| R2 | `ProductCardLayoutEditModeTests.cs:11` | Sí: la clase no tenía `[TestFixture]` ni `[Category]`, a diferencia del resto de suites. | Corregido |
| R6 | `ProductCardLayout.cs:52-53` | Sí: con `fontSize < 14`, `resizeTextMinSize (14) > resizeTextMaxSize (fontSize)`. Hoy no se dispara (14/15), pero el rango podía quedar inválido. | Corregido |
| P4 | `InventoryUI.cs:319-321` | Sí: `Destroy` es diferido y el `GridLayoutGroup`/`ContentSizeFitter` ve las celdas viejas y las nuevas durante un frame. | Corregido |

## Cambios aplicados

### R4 · El catálogo de construcción vuelve al tope en cada repoblado

- **Archivo**: `BuildUI.cs` (campos privados nuevos junto a `tabsContainer`; bloque de `PopulateCatalog`).
- **Cambio**:
  ```csharp
  // R4: permite conservar el scroll del catálogo cuando el repoblado no cambia de categoría.
  private bool catalogPopulatedOnce;
  private BuildFilter lastPopulatedFilter;
  ...
  // R4: solo volver al tope cuando cambia la categoría; ConfigureGrid ya preserva anchoredPosition.y.
  bool filterChanged = !catalogPopulatedOnce || lastPopulatedFilter != currentFilter;
  if (filterChanged)
      content.anchoredPosition = Vector2.zero;
  catalogPopulatedOnce = true;
  lastPopulatedFilter = currentFilter;
  ```
- **Resultado**: al desbloquearse una expansión o al reentrar al modo construcción se conserva la posición del catálogo; al pulsar otra pestaña (o abrir Almacén desde cero) sí vuelve al tope. `scroll.StopMovement()` se mantiene para cortar la inercia al reconstruir.

### R1 · Las pruebas "Wraps" no probaban el salto de línea

- **Archivo**: `ProductCardLayoutEditModeTests.cs` (`CheckName` + helper `AssertWrapsLongName`).
- **Cambio**:
  - `Assert.LessOrEqual(label.preferredHeight, 48f, ...)`: el nombre real debe caber en la banda de 48 px.
  - `AssertWrapsLongName(label)`: triplica el texto del label, mide `preferredHeight` y lo restaura; exige `preferredHeight > fontSize * 1.5`, es decir 2+ líneas para un nombre largo (falla si alguien cambia `Wrap` por `Truncate`).
  - `Assert.GreaterOrEqual(badge.localPosition.y + badge.rect.yMin, card.rect.yMin - 0.01f, ...)`: el último elemento (CountBadge / Stock / PriceText) queda dentro de la tarjeta.
- **Por qué no se copió literal la propuesta**: `Assert.Greater(label.preferredHeight, label.fontSize * 1.5f)` sobre el nombre real asume que todos los nombres de prueba ocupan 2+ líneas, y "Tiras de Vacuno Salteadas / Fritas" puede caber en una sola línea a 14 pt. Se aplica la misma idea sobre un texto garantizado largo para no acoplar la prueba a métricas de fuente.

### R2 · Pruebas nuevas sin `[Category]`

- **Archivo**: `ProductCardLayoutEditModeTests.cs:11`.
- **Cambio**: `[TestFixture]` y `[Category("VDC_L4_12_R27_PRODUCT_CARDS")]`, alineado con el resto de suites del proyecto.

### R6 · `ConfigureName` fija el mínimo en 14 sin acotarlo al máximo

- **Archivo**: `ProductCardLayout.cs` (`ConfigureName`).
- **Cambio**:
  ```csharp
  // R6: rango de Best Fit siempre válido (min <= max) y sin bajar del piso legible de 14 pt (R28).
  label.resizeTextMinSize = 14;
  label.resizeTextMaxSize = Mathf.Max(14, label.fontSize);
  ```
- **Desviación deliberada**: la revisión proponía `resizeTextMinSize = Mathf.Min(14, label.fontSize)`, que con `fontSize = 12` permitiría texto por debajo de 14 pt (contradiciendo R28). Se mantiene el piso en 14 y se eleva el máximo a 14 cuando el llamador pide menos. Con las llamadas actuales (14/15) el resultado es idéntico.

### P4 · Destrucción diferida con celdas duplicadas

- **Archivo**: `InventoryUI.cs` (`RefreshInventory`).
- **Cambio**:
  ```csharp
  // P4: la destrucción de Unity es diferida; desactivar primero evita que el LayoutGroup
  // cuente las celdas viejas durante un frame (y en EditMode se destruyen al instante).
  var staleCards = new List<GameObject>();
  foreach (Transform child in itemsContainer) staleCards.Add(child.gameObject);
  foreach (var staleCard in staleCards)
  {
      staleCard.SetActive(false);
      if (Application.isPlaying) Destroy(staleCard);
      else DestroyImmediate(staleCard);
  }
  ```
- **Resultado**: el `GridLayoutGroup` ignora las tarjetas viejas en el mismo frame (sin salto de scroll) y en EditMode se destruyen al instante, evitando que el `foreach` se salte hijos. La colección se copia antes de destruir para poder usar `DestroyImmediate`.

## Verificación de no regresión (estática)

- `HUDFixEditModeTests.InventoryUI_UsesMinimumReadableFontSizes_ForTabsAndStoredItemCards` y `BuildUI_UsesMinimumReadableFontSizes_ForTabsAndContextActions` leen el fuente por cadenas: todas las cadenas que exigen (`ApplyCozyStyle(..., 14, ...)`) siguen presentes y ninguna de las prohibidas se reintrodujo. Fuente mínima 14 respetada (R28).
- No hay ninguna `Image` nueva con `sprite` nulo y color blanco (R27): los cambios no crean elementos visuales.
- `ProductCardLayout` es `internal`; el test no lo referencia directamente (solo usa `InventoryUI.EnsureLayoutIntegrity`, `BuildUI.PopulateCatalog` y reflexión sobre métodos privados), así que la nueva prueba compila aunque el test viva en otro ensamblado.
- No hay otras suites que referencien `ProductCardLayoutEditModeTests`, `ConfigureName` ni la categoría nueva.

## Pendientes / fuera de alcance

- **P4 en `MarketUI.cs:327-329`**: el mismo patrón de destrucción diferida existe en `RefreshMarket`, pero `MarketUI.cs` no estaba autorizado en esta tarea.
- **Ejecución de la suite EditMode**: no se ejecutó Unity (restricción de la tarea); la verificación es analítica sobre los rects, las fuentes y las cadenas que otras pruebas inspeccionan.
- No se detectaron falsos positivos entre los hallazgos encargados; los cinco eran reales en el código.
