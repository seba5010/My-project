# FIX_T3_RECETAS — Reactivación de `T3_Recetas_TienenTiempoYPrecioMayoresQueCero`

**Fecha:** 2026-12-24  
**Archivo modificado:** `Assets/_Projet/Scripts/Core/Editor/QaDatosRecetasEditModeTests.cs`  
**Referencia de auditoría:** `Reports/L4_12/AGY/AUDIT_PRUEBAS_OMITIDAS.md` (sección 3.4)

---

## 1. Problema detectado

La prueba `QaDatosRecetasEditModeTests.T3_Recetas_TienenTiempoYPrecioMayoresQueCero` ejecutaba `Assert.Ignore` al final cuando encontraba recetas intermedias con `sellPrice <= 0` (`37` recetas intermedias con `sellPrice = 0` por diseño), ocultando la prueba completa como omitida en los reportes EditMode.

---

## 2. Criterio real del código para recetas intermedias vs. platos vendibles

Se inspeccionaron `RecipeSO` y `RecipeManager`:

- **`Assets/_Projet/Scripts/ScriptableObjects/RecipeSO.cs` (líneas 55-56):**
  ```csharp
  [Header("Salida intermedia (vacío = plato para servir)")]
  public IngredientSO outputIngredient;
  ```
- **`Assets/_Projet/Scripts/Managers/RecipeManager.cs` (`IsRecipeOrderable`, línea 396):**
  ```csharp
  if (recipe == null || recipe.hiddenInV1 || string.IsNullOrEmpty(recipe.recipeID) || recipe.outputIngredient != null || !IsRecipeUnlocked(recipe.recipeID)) return false;
  ```

Por lo tanto, el criterio canónico del código es:
- **Receta intermedia:** `recipe.outputIngredient != null` (no puede ser pedida por clientes en el menú).
- **Plato para servir / vendible:** `recipe.outputIngredient == null`.

---

## 3. Cambio realizado

En `Assets/_Projet/Scripts/Core/Editor/QaDatosRecetasEditModeTests.cs` (`T3_Recetas_TienenTiempoYPrecioMayoresQueCero`):

1. Se eliminó la lista `intermediateZeroPrice` y el bloque `Assert.Ignore(...)`.
2. Se mantiene la validación de `cookTimeSeconds > 0` (y distinto de `NaN`/`Infinity`) para **todas** las recetas en `Resources/Recipes`.
3. Se exige `sellPrice > 0` únicamente cuando `recipe.outputIngredient == null` (platos finales que el cliente puede pedir), excluyendo las recetas intermedias (`outputIngredient != null`).

---

## 4. Verificación sobre los assets `RecipeSO` y precompilación

### 4.1 Inspección estática de `Assets/_Projet/**/Resources/Recipes/*.asset`

- **Total de `RecipeSO`:** `119`
- **Recetas con `cookTimeSeconds <= 0`:** `0`
- **Platos vendibles (`outputIngredient == null`) con `sellPrice <= 0`:** `0` (ninguna receta vendible rota que reportar)
- **Recetas intermedias (`outputIngredient != null`) con `sellPrice <= 0`:** `37` (todas con `sellPrice = 0` por diseño)

### 4.2 Precompilación (`python Reports/Dispatch/precompila.py`)

Ejecutado después del cambio, código de salida `0`:

- `Assembly-CSharp: 0 errores (7 archivos nuevos)`
- `Assembly-CSharp-Editor: 0 errores (141 archivos nuevos)`
- `Jugador-PC: 0 errores (7 archivos nuevos)`
- `Jugador-Android: 0 errores (7 archivos nuevos)`

*(Nota: No se ejecutó Unity ni se modificaron assets, escenas, `SaveData`, precios ni fórmulas de economía.)*
