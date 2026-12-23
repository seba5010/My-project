# Limpieza de textos de desarrollo/QA en `craft_*` y descripciones Lote 05

**Fecha:** 2026-12-22
**Alcance:** solo textos visibles (`description`) en 17 assets de `Assets/_Projet/Resources/CraftingRecipes`, `description` de 9 ingredientes Lote 05 en `Assets/_Projet/Resources/Ingredients` y el literal generador de `Assets/_Projet/Scripts/Core/Editor/Lote05FoodCatalogSetup.cs`.
**Sin tocar:** GUIDs, `.meta`, sprites, iconos, precios, niveles, estaciones, ingredientes requeridos, tiempos, `SaveData`, fórmulas ni `m_Name`.
**Sin ejecutar Unity** (no se abre el editor ni batchmode; la verificación en editor queda para el usuario).

---

## 1. `craft_*` con texto de desarrollo (17 assets)

### Plantilla A — 13 archivos

Antes, idéntico en los 13:

> `Receta nueva V3; balance inicial revisable. Arte del resultado provisional cuando no existe sprite propio.`

| Archivo | Después |
|---|---|
| `craft_bebida_frutilla.asset` | Licuado de frutillas maduras, dulce y refrescante, hecho al momento. |
| `craft_bebida_manzana.asset` | Jugo de manzana fresca, dulce y refrescante, exprimido al momento. |
| `craft_bebida_mandarina.asset` | Jugo de mandarinas jugosas, cítrico y refrescante, exprimido al momento. |
| `craft_mezcla_chocolate.asset` | Mezcla de chocolate batida a punto, esponjosa y lista para hornear. |
| `craft_mezcla_reposteria.asset` | Mezcla repostera tamizada y batida, lista para queques y dulces. |
| `craft_prensar_queso.asset` | Queso fresco prensado hasta compactar, tierno y lleno de sabor. |
| `craft_preparar_ing_carne_cerdo.asset` | Pulpa de cerdo trozada, lista para guisos, empanadas y chicharrones. |
| `craft_preparar_ing_carne_pollo.asset` | Pollo desmenuzado, tierno y listo para empanadas, guisos y rellenos. |
| `craft_preparar_ing_carne_vacuno.asset` | Posta de vacuno picada, lista para guisos, pino y empanadas. |
| `craft_preparar_ing_cebolla_lavada.asset` | Cebolla criolla picada, fresca y lista para el pino y los sofritos. |
| `craft_preparar_ing_choclo_lavado.asset` | Pastelera de choclo con albahaca, dulce y cremosa, lista para servir. |
| `craft_preparar_ing_tomate_lavado.asset` | Tomate picado, jugoso y fresco, para ensaladas y preparaciones. |
| `craft_preparar_ing_palta_lavada.asset` | Palta molida cremosa, lista para completos y tostadas. |

### Plantilla B — 4 archivos

Antes, idéntico en los 4:

> `V4. Receta filtrada por aparato; recogida física y transporte según salida.`

| Archivo | Después |
|---|---|
| `craft_cafe.asset` | Café de filtro recién pasado, aromático y reconfortante. |
| `craft_hervir_agua.asset` | Agua hervida y lista para infusiones, caldos y preparaciones calientes. |
| `craft_te.asset` | Té suave y aromático, servido caliente para acompañar la tarde. |
| `craft_tostadas.asset` | Pan tostado dorado y crujiente, perfecto con mantequilla o palta. |

> Ninguna de las descripciones nuevas menciona Vicuña, valle ni Elqui. Solo se reemplazó la línea `description`; `recipeName`, `m_Name`, iconos, estaciones y demás campos quedaron intactos.

---

## 2. Descripciones Lote 05 de ingredientes (9 assets)

Antes, idéntico en los 9:

> `Nuevo ingrediente/etapa Lote 05 de Villa del Chef. Se obtiene de compra o preparación física según categoría.`

| Archivo | Después |
|---|---|
| `ing_cabrito_crudo.asset` | Carne de cabrito fresca y tierna, lista para guisos y asados. |
| `ing_cabrito_guisado.asset` | Cabrito guisado a fuego lento, tierno y bañado en su jugo. |
| `ing_churrasca_dorada.asset` | Churrasca dorada a la plancha, crocante por fuera y suave por dentro. |
| `ing_masa_churrasca.asset` | Masa de churrasca amasada a mano, lista para dorar a la plancha. |
| `ing_papaya_cortada.asset` | Papaya en cubos, dulce y jugosa, lista para postres y almíbar. |
| `ing_papaya_almibar.asset` | Papaya en almíbar, dulce y brillante, perfecta para postres. |
| `ing_papaya_entera.asset` | Papaya fresca, dulce y jugosa, recién llegada de la huerta. |
| `ing_papaya_partida.asset` | Papaya partida por la mitad, dulce y jugosa, lista para seguir preparando. |
| `ing_queso_cabra.asset` | Queso de cabra fresco y suave, ideal para churrascas y ensaladas. |

> Solo se reemplazó la línea `description`. `ingredientName`, `m_Name`, `ingredientID`, iconos, categorías, precios, niveles, cadenas de etapas y referencias quedaron intactos.

---

## 3. Literal del generador `Lote05FoodCatalogSetup.cs`

**Archivo:** `Assets/_Projet/Scripts/Core/Editor/Lote05FoodCatalogSetup.cs` (`MakeIngredient`, línea 124).

**Antes:**

```csharp
obj.description="Nuevo ingrediente/etapa Lote 05 de Villa del Chef. Se obtiene de compra o preparación física según categoría.";
```

**Después:**

```csharp
obj.description="Ingrediente fresco y de temporada, listo para tus preparaciones.";
```

Con esto, una regeneración desde cero del catálogo Lote 05 ya no reintroduce el texto de desarrollo. No se modificó ningún otro literal del generador (nombres de ingredientes, precios, niveles, estaciones ni recetas).

---

## Observaciones / pendientes (no modificados, por cambio mínimo)

1. **`ing_papaya_entera.ingredientName` = `Papaya fresca del valle`** (y su literal gemelo en `Lote05FoodCatalogSetup.cs`, línea 46). Es un nombre visible existente, no un texto de desarrollo/QA; además el catálogo usa nombres con origen geográfico en otros assets (`Orégano del Elqui`, `Longaniza de Chillán`, `Tomate Limachino`). No se tocó. Si se desea eliminar la mención "valle" del nombre, corresponde a un renombrado aparte.
2. **`Lote05FoodCatalogSetup.cs`, líneas 81-82** (`rec_dulce_papaya_elqui`): conserva el nombre/descripción antiguos del pendiente #4 del reporte `FIX_RECETAS_TEXTOS.md`. No forma parte de los 17 `craft_*` ni de las 9 descripciones de esta tarea, por lo que no se modificó aquí.
3. **`ing_cafe_molido.asset` (`m_Name: ing_leche`)**: pendiente ya documentado; nombre interno, fuera de alcance.

---

## Verificación realizada

- `grep` de `Receta nueva V3`, `balance inicial revisable`, `Arte del resultado provisional`, `V4. Receta filtrada` y `filtrada por aparato` sobre `Resources/CraftingRecipes`: **0 coincidencias**.
- `grep` de `Nuevo ingrediente/etapa` y `Lote 05 de Villa del Chef` sobre `Resources/Ingredients`: **0 coincidencias**.
- `grep` de los mismos marcadores en `Lote05FoodCatalogSetup.cs`: **0 coincidencias**.
- `grep` de `TODO`, `pendiente`, `validar`, `QA`, `placeholder`, `provisional`, `revisable`, `V3.`, `V4.` y `experimental` sobre los `craft_*.asset`: **0 coincidencias**.
- Cada edición fue un reemplazo exacto de la línea `description` (una coincidencia por archivo); no se alteraron GUIDs, `.meta`, sprites, precios, estaciones ni `m_Name`.
- No se ejecutó Unity ni Play Mode; compilación y pruebas quedan a cargo del usuario.
