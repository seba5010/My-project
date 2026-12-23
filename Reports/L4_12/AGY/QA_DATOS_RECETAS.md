# QA_DATOS_RECETAS — Auditoría de Recetas, Ingredientes y Estaciones

- **Fecha**: 2026-12-23
- **Alcance**: `Assets/_Projet/Resources/Recipes` (119 `RecipeSO`), `Assets/_Projet/Resources/Ingredients` (144 `IngredientSO`), `Assets/_Projet/Resources/Stations` (14 `StationSO`), `Assets/_Projet/Resources/Crops` (12 `CropSO`), `Assets/_Projet/Resources/CraftingRecipes` (48 `CraftingRecipeSO`) y `Assets/_Projet/Resources/Furniture`.
- **Prueba EditMode creada**: [QaDatosRecetasEditModeTests.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/QaDatosRecetasEditModeTests.cs)
- **Nota de ejecución**: No se ejecutó Unity (según restricción de la tarea); la auditoría de datos se realizó inspeccionando directamente los `.asset` y sus scripts C#.

---

## Resumen Ejecutivo

| Criterio | Resultado | Detalle |
|---|---|---|
| ID único (`recipeID`) | OK | 119/119 recetas tienen `recipeID` no vacío y único. |
| Nombre en español no vacío (`recipeName`) | OK | 119/119 recetas tienen `recipeName` no vacío y en español. |
| Icono asignado (`icon`) | OK | 119/119 recetas tienen `icon` (y además `cookingPhaseSprite` y `finishedDishSprite`) asignado. |
| Tiempo de cocción (`cookTimeSeconds > 0`) | OK | 119/119 recetas tienen `cookTimeSeconds > 0`. |
| Precio de venta (`sellPrice > 0`) | Revisión por diseño | 82/82 platos finales (`outputIngredient == null`) tienen `sellPrice > 0`. **37 recetas intermedias** (`prep_*`, `outputIngredient != null`) tienen `sellPrice = 0` porque producen un ingrediente intermedio y no se venden directamente. |
| Existencia de ingredientes | OK | Todos los `requiredIngredients` existen en `Resources/Ingredients` con `amount > 0`. |
| Estación y camino de desbloqueo | OK | Las 9 `StationType` usadas tienen `StationSO` en `Resources/Stations` y presencia en cocina inicial (`KitchenLayoutPlan`) o desbloqueo/compra en catálogo (`exp_crops` para `station_horno`, o electrodomésticos de catálogo para `Cafetera`, `Juguera`, `Tostadora`, `Hervidor`). |
| Obtenibilidad de ingredientes | 1 hallazgo de serialización | Todos los ingredientes usados son alcanzables en runtime, pero `ing_sal_mar.asset` (usado por `prep_amasar_churrasca`) y otros 3 ingredientes tienen campos antiguos (`baseBuyPrice` en lugar de `buyPrice`) en su YAML. |

---

## Detalle por Receta / Dato Problemático (Para Decisión del Dueño)

### 1. Recetas intermedias (`prep_*`) con `sellPrice = 0` (37 recetas)

Las siguientes 37 recetas tienen `sellPrice = 0` y `outputIngredient != null`. En `QaDatosRecetasEditModeTests.T3_Recetas_TienenTiempoYPrecioMayoresQueCero`, los platos finales (`outputIngredient == null`) se validan estrictamente con `sellPrice > 0`, mientras que este grupo se marca con `Assert.Ignore` para no hacer fallar el suite por diseño intencional:

- `prep_almibar_papaya` (`Cocer papaya en almíbar`, `Cocina`)
- `prep_amasar_churrasca` (`Amasar churrasca`, `MesaPreparacion`)
- `prep_asar_ing_carne_cerdo` (`Asar Costillar de Cerdo Asado`, `Parrilla`)
- `prep_asar_ing_carne_pollo` (`Asar Presa de Pollo Asada / Dorada`, `Parrilla`)
- `prep_asar_ing_carne_vacuno` (`Asar Bife de Vacuno Asado`, `Parrilla`)
- `prep_asar_ing_cebolla` (`Preparar Cebolla Asada Caramelizada`, `Parrilla`)
- `prep_asar_ing_choclo` (`Preparar Choclo Asado a las Brasas`, `Parrilla`)
- `prep_asar_ing_choclo_lavado` (`Preparar Choclo Asado a las Brasas`, `Parrilla`)
- `prep_asar_ing_meat` (`Preparar Bife de Vacuno Asado`, `Parrilla`)
- `prep_asar_ing_potato` (`Preparar Papa Asada a las Brasas`, `Parrilla`)
- `prep_asar_ing_salmon` (`Preparar Salmón a la Plancha Grill`, `Parrilla`)
- `prep_asar_ing_vienesa` (`Preparar Vienesa Asada a la Parrilla`, `Parrilla`)
- `prep_cocer_ing_carne_cerdo` (`Preparar Pulpa de Cerdo Cocida`, `Cocina`)
- `prep_cocer_ing_carne_pollo` (`Preparar Presa de Pollo Cocida en Caldo`, `Cocina`)
- `prep_cocer_ing_carne_vacuno` (`Preparar Vacuno Cocido de Olla`, `Cocina`)
- `prep_cocer_ing_choclo` (`Preparar Choclo Cocido Tierno`, `Cocina`)
- `prep_cocer_ing_choclo_lavado` (`Preparar Choclo Cocido Tierno`, `Cocina`)
- `prep_cocer_ing_egg` (`Preparar Huevo Duro Cocido`, `Cocina`)
- `prep_cocer_ing_meat` (`Preparar Vacuno Cocido de Olla`, `Cocina`)
- `prep_cocer_ing_potato` (`Preparar Papa Cocida de Olla`, `Cocina`)
- `prep_cocer_ing_salmon` (`Preparar Salmón Cocido al Vapor`, `Cocina`)
- `prep_cocer_ing_vienesa` (`Preparar Vienesa Cocida en Agua`, `Cocina`)
- `prep_cortar_papaya` (`Cortar papaya en cubos`, `MesaPreparacion`)
- `prep_dorar_churrasca` (`Dorar churrasca`, `Parrilla`)
- `prep_elaborar_craft_caldo` (`Caldo Concentrado de Campo`, `Cocina`)
- `prep_elaborar_craft_pino` (`Pino Tradicional Chileno`, `Cocina`)
- `prep_freir_ing_carne_cerdo` (`Preparar Chicharrón de Cerdo Frito`, `Freidora`)
- `prep_freir_ing_carne_pollo` (`Preparar Pollo Frito Crujiente`, `Freidora`)
- `prep_freir_ing_carne_vacuno` (`Preparar Tiras de Vacuno Salteadas / Fritas`, `Freidora`)
- `prep_freir_ing_cebolla` (`Preparar Sofrito de Cebolla Frita`, `Freidora`)
- `prep_freir_ing_egg` (`Preparar Huevo Frito a la Sartén`, `Freidora`)
- `prep_freir_ing_meat` (`Preparar Tiras de Vacuno Salteadas / Fritas`, `Freidora`)
- `prep_freir_ing_potato` (`Preparar Papas Fritas Crujientes`, `Freidora`)
- `prep_freir_ing_salmon` (`Preparar Pescado Frito Crocante`, `Freidora`)
- `prep_freir_ing_vienesa` (`Preparar Vienesa Frita Dorada`, `Freidora`)
- `prep_guisar_cabrito` (`Guisar cabrito`, `Cocina`)
- `prep_partir_papaya` (`Partir papaya`, `MesaPreparacion`)

**Decisión sugerida para el dueño**: Mantener `sellPrice = 0` en preparaciones intermedias (comportamiento actual esperado) o asignarles un precio simbólico si en el futuro se permite venderlas.

---

### 2. Ingredientes con esquema YAML antiguo (`baseBuyPrice` / `baseSellPrice`)

- **`prep_amasar_churrasca`** (`Assets/_Projet/Resources/Recipes/prep_amasar_churrasca.asset`) usa **`ing_sal_mar.asset`**.
  - `ing_sal_mar.asset` serializa `baseBuyPrice: 8` y `baseSellPrice: 2` en lugar de `buyPrice` y `sellPrice`.
  - En runtime de Unity, al faltar `buyPrice` en el YAML, `IngredientSO` usa el valor por defecto del campo C# (`buyPrice = 5`, `sellPrice = 2`), por lo que `IsPurchasable` sigue siendo `true` en la tienda del teléfono, pero con precio 5 en lugar de 8.
- Otros 3 `IngredientSO` en `Resources/Ingredients` presentan la misma serialización antigua (`baseBuyPrice` / `baseSellPrice` sin `buyPrice`):
  - `ing_aji_color.asset`
  - `ing_comino_molido.asset`
  - `ing_oregano_elqui.asset`

**Decisión sugerida para el dueño**: Autorizar re-serializar esos 4 `.asset` para migrar `baseBuyPrice`/`baseSellPrice` a `buyPrice`/`sellPrice` con sus valores reales. No se editaron los `.asset` en esta tarea.
