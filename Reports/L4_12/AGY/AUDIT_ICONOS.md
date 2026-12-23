# Auditoría de Íconos y Sprites en ScriptableObjects (Regla R27)

- **Fecha**: 2026-12-21
- **Modo**: SOLO LECTURA. No se ejecutó Unity. No se modificó ningún `.asset`, `.meta` ni script. El único archivo escrito es este informe.
- **Alcance**: `Assets/_Projet/Resources/Ingredients`, `Recipes`, `Furniture`, `Stations` y `Crops` (archivos `.asset` en YAML).
- **Criterio R27**: todo campo `icon` (o `sprite`) debe tener `guid` distinto de cero y ese `guid` debe existir en algún `.meta` bajo `Assets/_Projet`.

---

## 1. Metodología

1. Se listaron todos los `.asset` de las 5 carpetas y se extrajeron, con búsqueda de texto, los campos de tipo ícono/sprite de cada tipo de ScriptableObject:
   - `IngredientSO`: `icon`
   - `RecipeSO`: `icon`, `cookingPhaseSprite`, `finishedDishSprite`
   - `FurnitureSO`: `shopIcon`, `spriteFront`, `spriteBack`, `spriteSideRight`, `spriteSideLeft`
   - `StationSO`: `spriteFront`, `spriteBack`, `spriteSideRight`, `spriteSideLeft`, `icon`
   - `CropSO`: `seedIcon`, `seedStageSprite`, `stage01Sprite`, `stage02Sprite`, `stage03Sprite`, `readyStageSprite`, `harvestedStageSprite`
2. Un campo se considera **VACÍO** cuando aparece como `{fileID: 0}` (sin `guid`).
3. Para los campos con `guid` se buscó literalmente el texto del `guid` de 32 caracteres hexadecimales dentro de archivos `*.meta` bajo `Assets/_Projet`. La búsqueda se hizo por lotes; en cada lote se exigió que el número de coincidencias reportado fuera exactamente igual al número de guids enviados (uno por `.meta`), de modo que cualquier guid faltante se habría detectado como una diferencia de conteo. Los guids ya validados en una carpeta no se repitieron en otra.
4. Los guids llamativos por su forma secuencial (por ejemplo `a411000100024f9c84a176da6900f8NN` o `e5f60718293a4b5c6d7e8f90a1b2c3d4`) **no se descartaron por su apariencia**: se verificaron con la misma búsqueda y se comprobó que sí existen en `.meta` reales.

---

## 2. Resumen ejecutivo

**No se encontró ningún asset con campo de ícono vacío ni con guid inexistente en las 5 carpetas.** La lista de assets con "ícono vacío o guid inexistente" está vacía.

Sin embargo, sí existen campos `sprite` vacíos (`{fileID: 0}`) en variantes direccionales y en la etapa cosechada de cultivos. Se detallan en el Anexo A, marcados como no críticos para R27 porque no son el ícono de catálogo y el código que los consume tiene respaldo nulo (`FurnitureSO.GetDirectionalSprite`, `StationSO.GetDirectionalSprite`).

## 3. Resultados por carpeta

| Carpeta | Assets `.asset` | Referencias de ícono/sprite auditadas | Guids únicos verificados | Guids inexistentes | Campos vacíos |
|---|---:|---:|---:|---:|---:|
| `Resources/Ingredients` | 144 | 144 (`icon`) | 138 | **0** | 0 |
| `Resources/Recipes` | 119 | 357 (`icon`, `cookingPhaseSprite`, `finishedDishSprite`) | 86 nuevos + compartidos ya validados en Ingredients | **0** | 0 |
| `Resources/Furniture` | 80 | 368 (`shopIcon` + `sprite*`) | 159 | **0** | 112 |
| `Resources/Stations` | 14 | 70 (`icon` + `sprite*`) | Todos reutilizados y validados en Furniture | **0** | 1 |
| `Resources/Crops` | 12 | 84 (`seedIcon` + etapas) | 25 | **0** | 10 |

### 3.1. `Resources/Ingredients` (144 assets)

- Assets con ícono vacío o guid inexistente: **NINGUNO**.
- Los 144 `IngredientSO` tienen `icon` con `guid` no nulo; los 138 guids únicos existen en `.meta` bajo `Assets/_Projet`.

### 3.2. `Resources/Recipes` (119 assets)

- Assets con ícono vacío o guid inexistente: **NINGUNO**.
- Los 119 `RecipeSO` tienen `icon`, `cookingPhaseSprite` y `finishedDishSprite` no nulos (357 referencias); todos sus guids existen en `.meta`.

### 3.3. `Resources/Furniture` (80 assets)

- Assets con ícono vacío o guid inexistente: **NINGUNO**.
- `shopIcon` está presente y con guid válido en los 80 assets. Los 112 campos vacíos son `sprite*` direccionales (ver Anexo A).

### 3.4. `Resources/Stations` (14 assets)

- Assets con ícono vacío o guid inexistente: **NINGUNO**.
- `icon` presente en los 14 assets. 1 campo vacío: `spriteSideLeft` en `station_congelador.asset`.

### 3.5. `Resources/Crops` (12 assets)

- Assets con ícono vacío o guid inexistente: **NINGUNO**.
- `seedIcon` presente en los 12 assets. 10 campos vacíos: `harvestedStageSprite` (ver Anexo A).

---

## 4. Marca aparte: assets mostrados por la UI de catálogo del teléfono / recetas

**Ninguno que marcar**: no existe ningún asset problemático en las 5 carpetas, de modo que ningún ingrediente comprable ni receta aparece en una lista de fallos.

Además, los campos que consume la interfaz están completos en el 100% de los assets auditados:

- `IngredientSO.icon` → usado por `MarketUI.cs` (línea 362), `PhoneUIController.cs` (línea 2071), `InventoryUI.cs` (línea 479), `VendorUI.cs` (línea 837) y `PhoneUIController.RecipeBook.cs` (línea 365). Los 144 ingredientes tienen ícono válido.
- `RecipeSO.icon` / `RecipeSO.finishedDishSprite` → usados por `PhoneUIController.cs` (líneas 1479 y 1535), `PhoneUIController.RecipeBook.cs` (líneas 124 y 250), `CookStationUI.cs` (líneas 458 y 516) y `RecipeMasteryUI.cs` (líneas 454 y 558). Las 119 recetas tienen ambos campos válidos.
- `FurnitureSO.shopIcon` → usado por `BuildUI.cs` (línea 328), `InventoryUI.cs` (línea 404) y `ShopInteriorController.cs` (línea 842). Los 80 muebles tienen `shopIcon` válido.

---

## 5. Anexo A: campos sprite vacíos (`{fileID: 0}`)

> No son campos de ícono. Se listan porque el pedido incluye "icon (o sprite)". Todos corresponden a variantes direccionales opcionales o a la etapa cosechada de cultivos; el código de `FurnitureSO`/`StationSO` retorna el sprite frontal o el ícono cuando la variante es nula.

### A.1. `Resources/Furniture` (112 campos en 49 assets)

| Asset | Campo(s) vacío(s) |
|---|---|
| chair_bar_stool | spriteSideLeft |
| chair_cushion | spriteSideLeft |
| chair_cushion_emerald | spriteSideLeft |
| chair_cushion_sapphire | spriteSideLeft |
| chair_terrace_wicker | spriteSideLeft |
| chair_wood | spriteSideLeft |
| crop_plot | spriteFront, spriteBack, spriteSideRight, spriteSideLeft |
| decor_tuliluffy_azul | spriteBack, spriteSideRight, spriteSideLeft |
| decor_tuliluffy_crema | spriteBack, spriteSideRight, spriteSideLeft |
| decor_tuliluffy_flor | spriteBack, spriteSideRight, spriteSideLeft |
| decor_tuliluffy_madera | spriteBack, spriteSideRight, spriteSideLeft |
| decor_tuliluffy_roja | spriteBack, spriteSideRight, spriteSideLeft |
| decor_tuliluffy_terracota | spriteBack, spriteSideRight, spriteSideLeft |
| decor_tuliluffy_verde | spriteBack, spriteSideRight, spriteSideLeft |
| door_kitchen_bistro | spriteBack, spriteSideRight, spriteSideLeft |
| door_kitchen_rustic | spriteBack, spriteSideRight, spriteSideLeft |
| door_kitchen_steel | spriteBack, spriteSideRight, spriteSideLeft |
| door_kitchen_wood | spriteBack, spriteSideRight, spriteSideLeft |
| door_restaurant_double | spriteBack, spriteSideRight, spriteSideLeft |
| floor_checker_retro | spriteBack, spriteSideRight, spriteSideLeft |
| floor_cobblestone | spriteBack, spriteSideRight, spriteSideLeft |
| floor_marble_carrara | spriteBack, spriteSideRight, spriteSideLeft |
| floor_planks_pine | spriteBack, spriteSideRight, spriteSideLeft |
| floor_terracotta | spriteBack, spriteSideRight, spriteSideLeft |
| floor_wood_oak | spriteBack, spriteSideRight, spriteSideLeft |
| floor_wood_walnut | spriteBack, spriteSideRight, spriteSideLeft |
| kitchen_drawer_cabinet | spriteSideLeft |
| kitchen_dish_rack | spriteSideLeft |
| kitchen_waste_bin | spriteSideLeft |
| station_congelador | spriteSideLeft |
| station_marmitadulce | spriteSideLeft |
| station_prensalactea | spriteSideLeft |
| table_bistro_small | spriteSideLeft |
| table_dining_white | spriteSideLeft |
| table_round | spriteSideLeft |
| table_round_wood | spriteSideLeft |
| table_terrace_wicker | spriteSideLeft |
| table_wood | spriteSideLeft |
| wall_brick_red | spriteBack, spriteSideRight, spriteSideLeft |
| wall_kitchen_aqua | spriteBack, spriteSideRight, spriteSideLeft |
| wall_kitchen_brick | spriteBack, spriteSideRight, spriteSideLeft |
| wall_kitchen_partition | spriteBack, spriteSideRight, spriteSideLeft |
| wall_kitchen_steel | spriteBack, spriteSideRight, spriteSideLeft |
| wall_kitchen_stone | spriteBack, spriteSideRight, spriteSideLeft |
| wall_navy_blue | spriteBack, spriteSideRight, spriteSideLeft |
| wall_plaster_white | spriteBack, spriteSideRight, spriteSideLeft |
| wall_sage_green | spriteBack, spriteSideRight, spriteSideLeft |
| wall_warm_terracotta | spriteBack, spriteSideRight, spriteSideLeft |
| wall_wood_rustic | spriteBack, spriteSideRight, spriteSideLeft |

### A.2. `Resources/Stations` (1 campo)

| Asset | Campo vacío |
|---|---|
| station_congelador | spriteSideLeft |

### A.3. `Resources/Crops` (10 campos)

| Asset | Campo vacío |
|---|---|
| crop_apple | harvestedStageSprite |
| crop_blueberry | harvestedStageSprite |
| crop_choclo | harvestedStageSprite |
| crop_lemon | harvestedStageSprite |
| crop_pineapple | harvestedStageSprite |
| crop_porotos | harvestedStageSprite |
| crop_strawberry | harvestedStageSprite |
| crop_tomate | harvestedStageSprite |
| crop_zapallo | harvestedStageSprite |
| crop_watermelon | harvestedStageSprite |

> `crop_rosas` y `crop_uva` sí tienen `harvestedStageSprite` con guid válido. Ninguno de estos 10 assets es un ingrediente comprable ni una receta.

---

## 6. Observaciones (no son fallos)

- **Íconos compartidos entre assets** (mismo `guid` en varios `.asset`, todos existentes): por ejemplo `ee6c73322811186489feada1fee4e065` en `ing_salmon` e `ing_machas`; `1fad8a3ba5cd4ce2aff86c03894cb5f9` en `ing_prieta` e `ing_vienesa`; `48c394bce8be76d4a8de4b504f1b9293` en `ing_chocolate` e `ing_cafe_molido`; `e3a0f4a0f15cc504981670a979c55a64` en `ing_flour` e `ing_flour_con_polvo`; `a163c9cf5c3f4ebbbf35bec24ee44fa1` en `ing_carne_vacuno` e `ing_meat`; `1ba327d654c4e4d45b3dabc7e346b0c3` en `ing_dough` e `ing_mezcla_reposteria`. Es reutilización de arte, no una referencia rota.
- **Guids con aspecto secuencial** (`a411000100024f9c84a176da6900f8NN`, `e5f60718293a4b5c6d7e8f90a1b2c3d4`, `c3d4e5f60718293a4b5c6d7e8f90a1b2` en `ing_levadura`, etc.): se verificaron individualmente y **todos existen** en `.meta` reales. No se reportan como faltantes.

## 7. Limitaciones

- Se verificó la **existencia del guid**, no que la textura referenciada sea visualmente el ícono correcto del ítem.
- La verificación por lotes se apoya en la unicidad de guids que Unity impone por proyecto: cada lote devolvió exactamente tantas coincidencias como guids enviados.
- No se auditaron los guids propios de los `.asset` ni referencias distintas de los campos ícono/sprite listados en la metodología.
- No se ejecutó Unity ni ningún proceso de importación.
