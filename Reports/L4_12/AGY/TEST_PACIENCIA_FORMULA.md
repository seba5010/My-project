# L4-12 AGY — Test EditMode: fórmula de paciencia del cliente

## Objetivo
Crear un test EditMode nuevo que fije el comportamiento **actual** (sin cambiarlo) de la paciencia del cliente en Villa del Chef.

## Archivo creado
- `Assets/_Projet/Scripts/Core/Editor/PatienceFormulaEditModeTests.cs`

No se modificó ningún archivo de código de juego.

## Comportamiento fijado (referencias verificadas)

### 1) Fórmula de paciencia efectiva (`CustomerController`)
- `ComputePatienceForRecipe(basePatienceSeconds, preparationTimeSeconds, bufferSeconds)` (líneas ~72-77 de `Assets/_Projet/Scripts/Customers/CustomerController.cs`):
  - `basePatience = Mathf.Max(1f, basePatienceSeconds)`
  - `required = Mathf.Max(0f, preparationTimeSeconds) + Mathf.Max(0f, bufferSeconds)`
  - resultado = `Mathf.Max(basePatience, required)`
- Uso real al entrar en `WaitingForFood` (líneas ~1396-1401):
  - `maxPatience = ComputePatienceForRecipe(customerData?.basePatienceSeconds ?? 60f, RecipePreparationTime.ComputeSeconds(orderedDish), serviceBufferSeconds)`
  - `currentPatience = Mathf.Max(0f, maxPatience)`
- `serviceBufferSeconds` (privado `[SerializeField]`, línea ~65): valor por defecto **18f**, verificado por reflexión (`BindingFlags.Instance | BindingFlags.NonPublic`).

### 2) Tiempo real de preparación (`RecipePreparationTime`)
- `RecipePreparationTime.ComputeSeconds(RecipeSO recipe, IList<RecipeSO> knownRecipes, IList<CraftingRecipeSO> knownCrafts)` (líneas ~53-70 de `Assets/_Projet/Scripts/Cooking/RecipePreparationTime.cs`).
- Test puro (sin Resources): receta simple con `cookTimeSeconds = 22f`, sin ingredientes/cadena/craft => devuelve **22s**.

### 3) Multiplicadores de desgaste por franja horaria (`DayPhaseSchedule`)
- `GetPatienceDecayMultiplier(float hour)` (líneas ~54-61 de `Assets/_Projet/Scripts/Environment/DayPhaseSchedule.cs`), con `Mathf.Repeat(hour, 24f)`:
  - 12:00–<15:00 (almuerzo): **1.15**
  - 15:00–<18:00 (tarde calma): **0.90**
  - 19:30–<22:00 (cena): **1.10**
  - resto: **1.00**
- Se fijan bordes y wrap-around (ej. 36h = 12h, -1h = 23h).

## Verificación de miembros usados
Antes de usarlos se verificó con grep/lectura:
- `CustomerController.ComputePatienceForRecipe` (static public) y `serviceBufferSeconds` (private SerializeField).
- `RecipePreparationTime.ComputeSeconds` (overload puro público).
- `DayPhaseSchedule.GetPatienceDecayMultiplier` (static public).
- Campos de datos: `RecipeSO.cookTimeSeconds`, `RecipeSO.requiredIngredients`, `RecipeSO.outputIngredient`; `CustomerSO.basePatienceSeconds`.

## Estilo / convenciones
- `#if UNITY_EDITOR`, namespace `VillaDelChef.EditorTests`, `[Category("VDC_PATIENCE_FORMULA")]`.
- Patrón alineado con `Assets/_Projet/Scripts/Core/Editor/WorkerDepthSortingEditModeTests.cs` (NUnit, TearDown con `DestroyImmediate`, tracking de objetos).
- Cada variable declarada antes de uso.

## Restricciones respetadas
- No se ejecutó Unity.
- No se modificó código de juego.
- No se usó git commit/push/reset/checkout/clean/stash/add.
- No se borró ni se instaló nada; no se tocó arte.
