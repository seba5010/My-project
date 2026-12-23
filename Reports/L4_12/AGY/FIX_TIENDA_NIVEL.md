# FIX_TIENDA_NIVEL

## Problema
- La Tienda Online del teléfono mostraba todo `GetCatalog()` (todos los `IngredientSO` comprables de `Resources/Ingredients`) sin filtrar por nivel/uso real del jugador.
- La validación de compra sí bloqueaba por nivel (`Data.level < requested.unlockLevel`), pero el producto igual aparecía en la grilla.
- Ejemplos reportados (nivel 1, partida nueva): `ing_nori` / "Alga Nori Tostada" (unlockLevel 1, comprable, sin uso en `RecipeSO.requiredIngredients` ni en `CraftingRecipeSO` desbloqueable) y `ing_albahaca` / "Albahaca Fresca" (unlockLevel 1, comprable, sin uso en recetas/crafteos; solo aparece en texto de descripción de recetas).

## Cambios

### 1) `Assets/_Projet/Scripts/Phone/PhoneShopService.cs`
- **Antes:** `GetCatalog()` original en línea 57-71 devolvía todo el catálogo comprable de `Resources/Ingredients` sin filtro de nivel/uso. No existía `GetVisibleCatalog()`.
- **Después:** `GetCatalog()` queda intacto en línea 68-82 (misma firma/comportamiento, usado por validación de compra/carrito). Se agrega:
  - `GetVisibleCatalog()` (línea 84-94): API pública solicitada; devuelve catálogo visible calculando solo filtrado en memoria (`EnsureResourceIndex()` + `RebuildVisibleCatalog()`).
  - `RebuildVisibleCatalog()` (línea 96-126): recalcula visible desde `catalog` cacheado (sin recorrer Resources). Regla: incluye si `HasStockInPantry(item.ingredientID) > 0` **o** (`item.unlockLevel <= GetEffectivePlayerLevel()` **y** ingrediente usado en receta/crafteo desbloqueable).
  - `EnsureResourceIndex()` (línea 129-170): construye índice una sola vez (`resourceIndexBuilt`). Escanea `Resources/Recipes` (incluye `prep_*`) y `Resources/CraftingRecipes` y guarda IDs de ingredientes requeridos.
  - `IsIngredientUsedByRecipeOrCrafting(...)` (línea 172-189): true si el ingrediente está en alguna receta o en crafteo con `requiredPlayerLevel <= nivel efectivo`.
  - `HasStockInPantry(...)` (línea 191-196): `InventoryManager.Instance.GetItemCount(ingredientID) > 0`.
  - `GetEffectivePlayerLevel()` (línea 197-209): mismo criterio que `RecipeManager.GetEffectivePlayerLevel()` (`RecipeManager.cs:97-106`): `max(1, SaveData.level, ProgressionManager.CurrentLevel)`, usando `SaveManager.ExistingInstance ?? SaveManager.Instance`.
- **Cache/Resources:** `Resources.LoadAll<IngredientSO>("Ingredients")` sigue solo en `GetCatalog()` (ya cacheado por `catalogLoaded`); `Resources.LoadAll<RecipeSO>("Recipes")` y `Resources.LoadAll<CraftingRecipeSO>("CraftingRecipes")` se ejecutan solo una vez en `EnsureResourceIndex()` (`resourceIndexBuilt`). Los refrescos de UI no vuelven a recorrer Resources.

### 2) `Assets/_Projet/Scripts/UI/PhoneUIController.cs`
- **Antes (ShowShop, productos/filtros):** línea 1740-1758.
  - `IReadOnlyList<IngredientSO> products = shop != null ? shop.GetCatalog() : Array.Empty<IngredientSO>();`
  - La grilla y `FilterProducts(...)` usaban el catálogo completo.
  - No había mensaje de productos ocultos.
- **Después:** línea 1739-1763.
  - `shop.GetVisibleCatalog()` para grilla y filtros (`FilterProducts` recibe la lista visible).
  - Si hay ocultos (`shop.GetCatalog().Count - products.Count > 0`), muestra línea pequeña: `"Nuevos productos al subir de nivel"` (sin listar nombres).

### 3) `Assets/_Projet/Scripts/Core/Editor/TiendaNivelEditModeTests.cs` (nuevo)
- Prueba EditMode (patrón PhoneShopService / mock de SaveManager por singleton + `SetUp/TearDown` con restauración).
- `Nivel1_NoMuestraIngredientesDeNivelSuperior`: con nivel efectivo 1, ningún ingrediente visible tiene `unlockLevel > 1`.
- `Nivel1_IncluyeIngredientesDeRecetasPediblesDeNivel1`: todo ingrediente comprable (`GetCatalog`) requerido por recetas de nivel 1 pedibles (`unlockLevel <= 1`, no `hiddenInV1`, `outputIngredient == null`) aparece en `GetVisibleCatalog()`.

## Impacto visible (nivel 1, partida nueva)
- **Antes:** se mostraban todos los ingredientes comprables del catálogo completo (sin filtro de nivel/uso). Esto incluía items de nivel 1 no utilizables por recetas/crafteos desbloqueables, por ejemplo `Alga Nori Tostada` (`ing_nori`, unlock 1) y `Albahaca Fresca` (`ing_albahaca`, unlock 1).
- **Después:** solo se muestran comprables usables ahora en nivel 1: `unlockLevel <= nivel efectivo` y con uso en receta (`RecipeSO.requiredIngredients`, incl. `prep_*`) o en crafteo desbloqueable (`CraftingRecipeSO.requiredPlayerLevel <= nivel`), o con stock > 0 en despensa. Los no usables/altos de nivel quedan ocultos y se indica "Nuevos productos al subir de nivel".
- **Conteo exacto runtime:** no ejecuté Unity (pedido del usuario). La base estática actual tiene 13 ingredientes con `buyPrice: 0` y 9 con `unlockLevel > 1` en `Assets/_Projet/Resources/Ingredients`; además hay comprables de unlock 1 no usados en recetas/crafteos (ej. nori/albahaca) que antes aparecían y ahora se ocultan.

## Seguridad / alcance
- No se modificó `GetCatalog()` ni la validación de compra (`TryOrder`/`TryCheckoutCart` siguen validando contra catálogo y nivel).
- No se tocó `SaveData.cs`, `SaveManager.cs`, `RecipeManager.cs`.
- No se tocaron escenas, `.meta`, arte, `.asset`, ni git.
- No se ejecutó Unity.
- Verificación de sintaxis: `dotnet` no está disponible en el entorno; compilación no ejecutada aquí.
