# Corrección de textos de recetas e ingredientes (H-05, H-06, H-07) + aviso de estación en el recetario (H-01)

**Fecha:** 2026-12-22
**Alcance:** solo textos visibles (`description` / `recipeName`) en `Assets/_Projet/Resources/Recipes` y `Assets/_Projet/Resources/Ingredients`, más el texto de `Requiere: X` en `Assets/_Projet/Scripts/UI/PhoneUIController.RecipeBook.cs`.
**Sin tocar:** GUIDs, `.meta`, sprites, precios, niveles, estaciones, `SaveData`, fórmulas ni el `QuestSO` original.
**Sin ejecutar Unity** (la verificación en editor queda para el usuario).

---

## H-05 — Descripciones de QA/desarrollo visibles en el recetario

Se reemplazaron las notas de desarrollo por textos gastronómicos breves, en español chileno, sin menciones a Vicuña, valle ni Elqui.

### Recetas (`Resources/Recipes/rec_*.asset`)

| Archivo | Antes | Después |
|---|---|---|
| `rec_cafe.asset` | V4. Se prepara en su aparato y el chef lo lleva al mesón. Icono de alimento provisional reutilizado. | Café de filtro recién pasado, aromático y calentito, ideal para la once. |
| `rec_te.asset` | V4. Se prepara en su aparato y el chef lo lleva al mesón. Icono de alimento provisional reutilizado. | Infusión de té suave y reconfortante, servida caliente a cualquier hora. |
| `rec_tostadas.asset` | V4. Se prepara en su aparato y el chef lo lleva al mesón. Icono de alimento provisional reutilizado. | Pan tostado dorado y crujiente, perfecto con mantequilla o palta. |
| `rec_bebida_frutilla.asset` | Elaboración nueva V3 a partir de variantes existentes. Tiempo y balance iniciales; validar en Play Mode. | Licuado de frutillas maduras, dulce y refrescante, hecho al momento. |
| `rec_bebida_manzana.asset` | Elaboración nueva V3 a partir de variantes existentes. Tiempo y balance iniciales; validar en Play Mode. | Jugo de manzana fresca, dulce y refrescante, exprimido al momento. |
| `rec_bebida_mandarina.asset` | Elaboración nueva V3 a partir de variantes existentes. Tiempo y balance iniciales; validar en Play Mode. | Jugo de mandarinas jugosas, cítrico y refrescante, exprimido al momento. |
| `rec_queque_chocolate.asset` | Elaboración nueva V3 a partir de variantes existentes. Tiempo y balance iniciales; validar en Play Mode. | Queque esponjoso de chocolate, horneado hasta quedar tierno y aromático. |

### Preparaciones (`Resources/Recipes/prep_*.asset`, 31 archivos)

Antes, idéntico en los 31:

> Elaboración nueva V3 a partir de variantes existentes. Tiempo y balance iniciales; validar en Play Mode.

| Archivo | Después |
|---|---|
| `prep_asar_ing_carne_cerdo.asset` | Costillar de cerdo asado a las brasas, dorado por fuera y jugoso por dentro. |
| `prep_asar_ing_cebolla.asset` | Cebolla asada hasta caramelizar, dulce y aromática para acompañar. |
| `prep_asar_ing_carne_pollo.asset` | Presa de pollo asada a las brasas, dorada y jugosa. |
| `prep_asar_ing_choclo.asset` | Choclo asado a las brasas, dulce y con un toque ahumado. |
| `prep_asar_ing_carne_vacuno.asset` | Bife de vacuno asado a las brasas, dorado y jugoso. |
| `prep_asar_ing_choclo_lavado.asset` | Choclo lavado y asado a las brasas, dulce y con un toque ahumado. |
| `prep_asar_ing_meat.asset` | Bife de vacuno asado a la parrilla, sellado y jugoso. |
| `prep_asar_ing_potato.asset` | Papa asada a las brasas, con piel crocante y pulpa tierna. |
| `prep_asar_ing_salmon.asset` | Salmón a la plancha grill, dorado y jugoso. |
| `prep_asar_ing_vienesa.asset` | Vienesa asada a la parrilla, dorada y ahumada. |
| `prep_cocer_ing_carne_cerdo.asset` | Pulpa de cerdo cocida a fuego lento en caldo, tierna y sabrosa. |
| `prep_cocer_ing_carne_pollo.asset` | Presa de pollo cocida en caldo casero, tierna y aromática. |
| `prep_cocer_ing_carne_vacuno.asset` | Vacuno de olla cocido a fuego lento, tierno y con caldo sabroso. |
| `prep_cocer_ing_choclo.asset` | Choclo tierno cocido al agua, dulce y listo para la mesa. |
| `prep_cocer_ing_choclo_lavado.asset` | Choclo lavado y cocido al agua, dulce y listo para la mesa. |
| `prep_cocer_ing_egg.asset` | Huevo duro cocido, con yema firme y cremosa. |
| `prep_cocer_ing_meat.asset` | Carne de vacuno hervida hasta quedar tierna, en su caldo sabroso. |
| `prep_cocer_ing_potato.asset` | Papa cocida de olla, tierna y lista para guisos o puré. |
| `prep_cocer_ing_salmon.asset` | Salmón cocido al vapor, suave y jugoso. |
| `prep_cocer_ing_vienesa.asset` | Vienesa cocida en agua, tierna y lista para completos. |
| `prep_elaborar_craft_caldo.asset` | Caldo de campo concentrado, cocido a fuego lento con huesos y verduras. |
| `prep_elaborar_craft_pino.asset` | Pino tradicional de carne picada, cebolla y especias criollas. |
| `prep_freir_ing_carne_cerdo.asset` | Chicharrón de cerdo frito, dorado y crujiente. |
| `prep_freir_ing_carne_pollo.asset` | Pollo frito crujiente, dorado por fuera y jugoso por dentro. |
| `prep_freir_ing_carne_vacuno.asset` | Tiras de vacuno salteadas al sartén, doradas y jugosas. |
| `prep_freir_ing_cebolla.asset` | Sofrito de cebolla frita, dorado y aromático, base de muchos guisos. |
| `prep_freir_ing_egg.asset` | Huevo frito a la sartén, con borde crocante y yema blanda. |
| `prep_freir_ing_meat.asset` | Carne de vacuno frita en tiras, dorada y sabrosa. |
| `prep_freir_ing_potato.asset` | Papas fritas crujientes, doradas y calentitas. |
| `prep_freir_ing_salmon.asset` | Pescado frito crocante, dorado y jugoso por dentro. |
| `prep_freir_ing_vienesa.asset` | Vienesa frita dorada, crujiente por fuera y sabrosa. |

### Ingredientes (`Resources/Ingredients`)

| Archivo | Antes | Después |
|---|---|---|
| `ing_cafe_molido.asset` | Antes: `Insumo V4. Compra en contenedores de ingredientes.` | Café molido de tueste medio, aromático y listo para preparar. |
| `ing_mezcla_chocolate.asset` | Nuevo insumo V3. Icono provisional reutilizado; ajustar balance y arte en Unity. | Mezcla de queque de chocolate, dulce y lista para hornear. |
| `ing_mezcla_reposteria.asset` | Nuevo insumo V3. Icono provisional reutilizado; ajustar balance y arte en Unity. | Mezcla repostera tamizada, lista para queques y dulces. |

> Nota: `ing_cafe_molido.asset` conserva `m_Name: ing_leche`, porque es un nombre interno de asset y la tarea restringe los cambios a descripción o nombre visible. Queda documentado como pendiente.

---

## H-06 — `rec_chacarero`: la descripción no coincidía con los ingredientes reales

Verificado contra los GUID serializados: pan de campo, bife de vacuno asado, Porotos Granados, Tomate Limachino Picado y Pasta de Ají Chileno.

| Archivo | Antes | Después |
|---|---|---|
| `rec_chacarero.asset` | Churrasco con porotos verdes, rodajas de tomate y ají verde. | Churrasco de vacuno en pan de campo con porotos granados, tomate picado y pasta de ají chileno. |

---

## H-07 — Pulido de nombres visibles, capitalización y descripciones redundantes

| Archivo | Campo | Antes | Después |
|---|---|---|---|
| `rec_cafe.asset` | `recipeName` | Café de filtro | Café de Filtro |
| `rec_te.asset` | `recipeName` | Infusión de té | Infusión de Té |
| `rec_dulce_papaya_elqui.asset` | `recipeName` | Dulce de papaya del Elqui | Dulce de Papaya del Elqui |
| `rec_dulce_papaya_elqui.asset` | `description` | Postre de papaya en almíbar y limón. Receta de experimentación por nivel. | Postre de papaya en almíbar con un toque de limón, dulce y fresco. |
| `rec_fries.asset` | `description` | Papas Fritas Crujientes | Papas fritas doradas y crujientes, servidas calentitas. |
| `rec_steak.asset` | `description` | Bife de Lomo Jugoso | Bife de lomo a la parrilla, jugoso por dentro y dorado por fuera. |
| `rec_lemon_pie.asset` | `description` | Pie de Limón Merengado | Pie de limón con merengue dorado, dulce y ácido en su punto. |
| `rec_pizza.asset` | `description` | Pizza Margarita | Pizza de masa dorada con queso fundido, recién salida del horno. |
| `rec_waffle.asset` | `description` | Waffles con Frutas | Waffles dorados con frutas frescas, crujientes por fuera y tiernos por dentro. |

> El nombre visible de `rec_dulce_papaya_elqui` conserva el topónimo propio del plato (referenciado además por `ReputationMilestones.cs` y el generador `Lote05FoodCatalogSetup.cs`); solo se normalizó a formato Título. Ninguna descripción nueva menciona Vicuña, valle ni Elqui.

---

## H-01 — Aviso de compra en el recetario

**Archivo:** `Assets/_Projet/Scripts/UI/PhoneUIController.RecipeBook.cs` (`MissingStationRequirement`, antes línea 170).

**Antes:**

```csharp
return manager.HasAvailableStationFor(recipe) ? null : "Requiere: " + DishStationName(recipe.requiredStation);
```

**Después:**

```csharp
if (manager.HasAvailableStationFor(recipe)) return null;
string requirement = "Requiere: " + DishStationName(recipe.requiredStation);
return IsStationPlaced(recipe) ? requirement : requirement + " (cómpralo en Construir)";
```

Se añadió el helper privado `IsStationPlaced(RecipeSO)`, que consulta las mismas listas ya usadas por el método (`CookingStation.allActiveStations` y `ApplianceWorkstation.Active`) para distinguir:

- **Estación no colocada** → `Requiere: X (cómpralo en Construir)`.
- **Estación colocada pero no disponible** (p. ej. a la espera de mesón o desactivada) → se mantiene solo `Requiere: X`, sin invitar a comprar algo que ya se tiene.

No se cambió ninguna firma pública ni se tocaron reglas de `RecipeManager`; el texto base `Requiere: X` se conserva para todos los casos.

---

## Pendientes / fuera de alcance

1. **`craft_*` con texto de desarrollo (17 assets en `Resources/CraftingRecipes`)**: siguen con descripciones tipo "Receta nueva V3; balance inicial revisable..." y "V4. Receta filtrada por aparato...". Esa carpeta no está en el alcance autorizado de esta tarea; H-05 los incluye y quedan pendientes para otra pasada.
2. **`ing_cafe_molido.asset` `m_Name: ing_leche`**: nombre interno, no visible; fuera de la restricción "solo descripción o nombre visible".
3. **Descripciones de desarrollo en ingredientes tipo "Nuevo ingrediente/etapa Lote 05 de Villa del Chef..."**: se observaron en 9 assets (`ing_cabrito_crudo`, `ing_cabrito_guisado`, `ing_churrasca_dorada`, `ing_masa_churrasca`, `ing_papaya_cortada`, `ing_papaya_almibar`, `ing_papaya_entera`, `ing_papaya_partida`, `ing_queso_cabra`), pero no forman parte de la evidencia enumerada de H-05; no se modificaron para mantener el cambio mínimo.
4. **Generadores de catálogo**: `Lote05FoodCatalogSetup.cs` todavía contiene el nombre y la descripción antiguos de `rec_dulce_papaya_elqui`; si se reejecuta, podría sobrescribir los textos corregidos.

---

## Verificación realizada

- `grep` sobre `Resources/Recipes` y `Resources/Ingredients`: **0 coincidencias** de "Elaboración nueva V3", "validar en Play Mode", "Icono de alimento", "Insumo V4", "Nuevo insumo V3" o "provisional reutilizado".
- Cada edición fue un reemplazo exacto de la línea `description` (o `recipeName` en los 3 casos de H-07); no se modificaron GUID, sprites, precios, niveles, estaciones ni `requiredIngredients`.
- No se ejecutó Unity ni Play Mode; la compilación y las pruebas quedan a cargo del usuario.
