# DIAG_EXPERIMENTO — Diagnóstico de lectura (sin cambios de código)

## Contexto
- **Test:** `RecetaExperimental_SeGuardaYNoSeRedescubreAlRecargar` en `Assets/_Projet/Scripts/Core/Editor/MaestriaEditModeTests.cs`, líneas 262-303.
- **Flujo del test:** crea `qa_ing_harina` y `qa_ing_queso`, agrega **4 de cada una** al inventario, `TryExperiment` #1 → `Descubierta`, llama `LoadUnlockedRecipes` (simula recarga), `TryExperiment` #2 → se espera `YaConocida` (línea 300), pero se observa **`InventarioInsuficiente`**.

## Clase que implementa TryExperiment
- **`RecipeExperimentService`** (`sealed MonoBehaviour`, singleton), en `Assets/_Projet/Scripts/Discovery/RecipeExperimentService.cs`.
- `TryExperiment(IList<IngredientRequirement> selection, CookingMethod technique)`: **línea 177**. Sobrecargas con estación en las líneas 154 y 167 que delegan a la 177.

## Causa raíz (archivo y líneas reales)
El segundo intento devuelve `InventarioInsuficiente` por el **guardia de enfriamiento / rate-limit**, no por falta de inventario.

`RecipeExperimentService.cs:179-180`:
```csharp
if (processing || Time.unscaledTime < nextAllowedAttemptTime)
    return new ExperimentEvaluation(ExperimentOutcome.InventarioInsuficiente, null, "Ya se está procesando otro experimento.");
```
Tras el primer intento, la **línea 204** fija `nextAllowedAttemptTime = Time.unscaledTime + 0.5f;`.

Es la **misma instancia** del servicio en ambas llamadas: `experimentService` se crea una vez en `SetUp` (líneas 119-120 del test) y se reusa en las llamadas 289 y 299. En EditMode `Time.unscaledTime` no avanza 0,5 s entre llamadas consecutivas, así que `Time.unscaledTime < nextAllowedAttemptTime` es cierto en el segundo intento y el método devuelve `InventarioInsuficiente` **antes** de:
- validar inventario (`HasIngredients`, línea 193), y
- evaluar si la receta ya se conoce (`Evaluate` → `YaConocida`, líneas 197-200).

## Verificación de las cuatro hipótesis
1. **¿El primer intento consume más de 1 unidad?** No. `InventoryManager.ConsumeIngredients` (`InventoryManager.cs:270-289`) consume exactamente `req.amount` (1 harina + 1 queso). Tras el primer intento quedan 3 de cada uno; el inventario es suficiente para el segundo intento.
2. **¿LoadUnlockedRecipes (o otra llamada) vacía el inventario?** No. `RecipeManager.LoadUnlockedRecipes` (`RecipeManager.cs:147-177`) solo reconstruye `unlockedRecipeIDs` desde el save y llama `SyncToSave()` / `InvalidateOrderableCache()`; no toca `InventoryManager`.
3. **¿La validación de inventario va antes que la de receta conocida?** Sí en el orden de código (`HasIngredients` línea 193 antes que `Evaluate`/`YaConocida` líneas 197-200), pero **no es la causa del fallo**: como quedan 3 unidades de cada ingrediente, `HasIngredients` pasaría. Quien corta es el guardia de tiempo de la línea 179.
4. **¿Los IDs de ingrediente se normalizan distinto?** No. `NormalizeItemID` se aplica de forma consistente en `AddItem` (línea 196), `HasIngredients` (línea 260) y `ConsumeIngredients` (línea 278) sobre los mismos IDs (`qa_ing_harina`, `qa_ing_queso`); no hay desajuste de IDs.

## ¿Bug de producción o error de la prueba?
**Bug de producción.** El guardia de tiempo de `TryExperiment` devuelve `InventarioInsuficiente`, un resultado semánticamente incorrecto para un rate-limit/reentrada, y lo devuelve antes de llegar a `YaConocida`. La prueba está bien especificada: tras recargar, volver a experimentar con una receta ya conocida debe devolver `YaConocida` (línea 300); el servicio se lo impide por el enfriamiento de 0,5 s.

Nota adicional: incluso de pasar el guardia, la rama `YaConocida` sigue llamando a `ConsumeIngredients` (línea 201), así que volver a probar una receta conocida consume ingredientes. Eso es un asunto de diseño separado y no causa el `InventarioInsuficiente` reportado.

## Cambio mínimo para resolverlo
En `RecipeExperimentService.TryExperiment`, el guardia de tiempo (líneas 179-180) **no debe informar `InventarioInsuficiente`**. Corrección mínima: mantener solo el guardia de reentrada `processing` (o no devolver `InventarioInsuficiente` desde el guardia de tiempo; el rate-limit no tiene un outcome propio en `ExperimentOutcome`).

Alternativa si no se toca producción: la prueba debe respetar el enfriamiento (esperar >0,5 s o reiniciar `nextAllowedAttemptTime` por reflexión) antes del segundo `TryExperiment`.

Se recomienda la corrección en producción porque el resultado `InventarioInsuficiente` es engañoso y bloquea una ruta legítima (`YaConocida`).
