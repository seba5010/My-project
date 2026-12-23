# AUDIT_REFERENCIAS_DATOS - Villa del Chef

Auditoria automatizada de referencias de datos (ScriptableObjects en `Assets/_Projet/Resources`).
Solo reporte. No se modifico ningun archivo del proyecto.

## Resumen
| Categoria | Cantidad |
|---|---|
| Assets de datos parseados | 158 |
| Referencias rotas (GUID inexistente / tipo incorrecto / no existente) | 0 |
| Iconos/sprites nulos | 0 |
| IDs duplicados o que solo difieren en mayusculas/minusculas | 0 |
| Problemas recetas Nivel 1-3 (estacion inicial / ingrediente obtenible) | 0 |

## Convenciones
- `archivo:linea` es la ruta relativa desde `Assets/_Projet` y la linea del `.asset` donde aparece el ID roto o el campo problematico.
- Los `.meta` se ignoran para el analisis de datos; sirven solo para el indice GUID->asset.
- Las misiones de la ciudad (`Urban/Vicuna2026`) se ignoran a proposito.

## * No se detectaron problemas.

## Alcance verificado
- Recetas (`Recipes/`), ingredientes (`Ingredients/`), estaciones (`Stations/`), cultivos (`Crops/`), misiones (`Quests/`), recetas de elaboracion (`CraftingRecipes/`).
- Existencia de cada `recipeID`, `ingredientID`, `stationID`, `cropID`, `targetID`, `unlockedRecipeReward`, `harvestIngredient`, `requiredMasteryRecipeID` y variantes de ingrediente.
- Iconos no nulos (`icon`, `cookingPhaseSprite`, `finishedDishSprite`, `seedIcon`).
- IDs duplicados y variantes solo por mayusculas/minusculas.
- Recetas nivel 1-3 contra estaciones de la cocina inicial (`KitchenLayoutPlan.StarterFurnitureIDs`) e ingredientes comprables (`buyPrice > 0`) o del starter pack.
