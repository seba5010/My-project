# FIX UI Iconos 2 (R27) — Hallazgos 6, 9 y 12

- Fecha: 2026-12-22
- Regla aplicada: `AGENTS.md` R27 ("Contrato uGUI de Catálogos y Prevención de Placeholders Blancos": fallback canónico `Resources.Load<IngredientSO>("Ingredients/" + id).icon`, `Image.enabled = false` si el sprite sigue nulo, nombres de productos >= 250 px y `RectMask2D` en contenedores con scroll).
- Auditorías de origen: `Reports/L4_12/AGY/AUDIT_UI_PLACEHOLDERS.md` y `Reports/L4_12/AGY/FIX_UI_ICONOS.md`.
- Verificación: inspección estática de código (sin ejecutar Unity, según instrucción). Búsqueda previa con `grep` en `Assets/_Projet/Scripts/Core/Editor/` de usos de `PhoneUIController`, `ShowShop`, `CreateProductCard`, `ProductGrid`, `ProdCard_`, `ApplyShopIcon`, `RectMask2D` y `cellSize` antes de tocar cualquier código. No se cambió ninguna firma de método.
- No se modificaron arte, escenas, `SaveData`, `QuestSO` original, precios ni tiempos; no se ejecutaron comandos Git.

## Resultado por hallazgo

| Hallazgo | Ubicación auditada | Estado | Acción |
| :--- | :--- | :--- | :--- |
| 6 | `Assets/_Projet/Scripts/UI/BuildUI.cs:253-270` (`PopulateCatalog`, `itemsContainer` sin `UIScrollHelper`/`RectMask2D`) | **Confirmado en código, NO editado** | Archivo **OCUPADO** por otro agente. Queda documentado como pendiente. |
| 9 | `Assets/_Projet/Scripts/UI/PhoneUIController.cs:1784-1796` (`ShowShop`, grilla de productos) y `2134-2148` (`CreateProductCard`, nombre) | **Confirmado en código, CORREGIDO** | Único archivo de los tres hallazgos que no está ocupado. Ver detalle abajo. |
| 12 | `Assets/_Projet/Scripts/UI/PhoneUIController.Missions.cs:251-256` (`ShowMissions`) | **Falso positivo / sin defecto, NO editado** | Archivo **OCUPADO**, además la auditoría ya concluyó que no requiere cambio: `ShowMissions` garantiza `RectMask2D` en `contentScroll.viewport` y el título/objetivo usan layout flexible (sin `sizeDelta` fijo < 250 px). |

## Cambio aplicado — Hallazgo 9 (`PhoneUIController.cs`)

Defecto verificado: `ProductGrid` usaba 2 columnas de `cellSize = (184, 196)` y `CreateProductCard` anclaba el nombre entre `0.04` y `0.96` de la celda (~169 px útiles), por debajo del mínimo R27 de 250 px. El alto del `AddCard` tampoco compensaba el espaciado entre filas.

Cambio mínimo en `ShowShop`:
- Grilla a **1 columna** con `cellSize = (280, 206)` y `constraintCount = 1` → ancho útil del nombre `0,92 * 280 = 257,6 px >= 250 px` (el ancho disponible del panel es 400 px, por lo que no desborda).
- `rows = filtered.Count` y alto de `AddCard("ProductGrid", Mathf.Max(1, rows) * (206 + 10) - 10 + 16)` para reflejar exactamente celdas + espaciado + padding (8+8), evitando que la última fila se recorte o solape la etiqueta siguiente.
- Se conservan intactos el nombre del objeto `ProductGrid`, el prefijo `ProdCard_`, el anclaje del texto de nombre, `DarkText`, `resizeTextForBestFit` y el `Button` de cada tarjeta.

### Comprobaciones R27 en el mismo archivo (sin cambio adicional requerido)
- **Fallback de icono y placeholder blanco**: `ApplyShopIcon` (`PhoneUIController.cs:2069-2081`) ya consulta `Resources.Load<IngredientSO>("Ingredients/" + item.ingredientID)` cuando `item.icon` es nulo y fija `image.enabled = icon != null`. Lo usan `RenderSelectedProductCard`, `CreateProductCard` y la fila del carrito (`ApplyShopIcon` en línea ~2453). `ApplyIconSprite` (línea ~3767) también desactiva el `Image` si el sprite es nulo.
- **RectMask2D del scroll**: `EnsureUIBuilt` añade `RectMask2D` tanto a `ScreenArea` (línea 924) como al `Viewport` del `ScrollRect` (línea 935), por lo que el catálogo de la tienda queda recortado correctamente.

### Compatibilidad con tests (`Assets/_Projet/Scripts/Core/Editor/`)
- `PhoneAppsCaptureRunner.cs` busca `screenContent.Find("ProductGrid")` e hijos `ProdCard_*`: se preservan ambos nombres.
- `PhoneCheckoutTransactionEditModeTests.cs` (`ShowShop`, `NavigateBack`) y `MiracleTeachingAndPhoneEditModeTests.cs` (iconos nulos / `RectMask2D`) conservan sus expectativas; no se tocaron `ApplyShopIcon`, `ApplyIconSprite`, `contentScroll` ni firmas públicas/privadas.

## Pendientes / observaciones (archivos ocupados, NO modificados)

1. **Hallazgo 6** — `BuildUI.cs`: añadir `UIScrollHelper.EnsureScrollRectSetup(itemsContainer, isGrid: true, columns: 4)` (o `RectMask2D` + `ScrollRect`) en `PopulateCatalog` cuando el agente que ocupa el archivo lo libere.
2. **Hallazgo 12** — `PhoneUIController.Missions.cs`: sin acción; mantener la guarda de `RectMask2D` en `ShowMissions` ante futuros cambios de layout.
3. `CropSelectionUI.cs` (ocupado por otro agente) y `PhoneUIController.RecipeBook.cs:365` (ocupado; `ApplyIconSprite(sprite, ingredient.icon)` sin consultar `IngredientSO` canónico como fallback): revisar cuando se liberen, si se desea cobertura R27 adicional.
4. Hallazgos de ancho de texto 3, 5 y 8 documentados como pendientes de rediseño de layout en `FIX_UI_ICONOS.md`.

## Estado

- 1/3 hallazgos asignados corregido en código (hallazgo 9).
- 1/3 confirmado pero bloqueado por archivo ocupado (hallazgo 6 → pendiente).
- 1/3 verificado como falso positivo / sin defecto (hallazgo 12 → sin cambio).
- Validación visual y en Editor pendiente de ejecución por parte del usuario (Unity no ejecutado en esta sesión).
