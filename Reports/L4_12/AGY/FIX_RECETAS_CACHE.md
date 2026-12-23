# Fix — Cache de recetas pedibles (Hallazgo 1)

**Fecha:** 2026-12-22  
**Archivos tocados (únicos):**
- `Assets/_Projet/Scripts/Managers/RecipeManager.cs`
- `Assets/_Projet/Scripts/Core/Editor/RecetasPedibleCacheEditModeTests.cs` (nueva)
- `Reports/L4_12/AGY/FIX_RECETAS_CACHE.md` (este reporte)

**No se tocó:** `CustomerController.cs`, `CustomerManager.cs`, escenas, assets, `SaveData`, fórmulas de precios/tiempos, ni otros scripts. No se ejecutó Unity. No se hicieron operaciones git.

## Hallazgo aplicado (REV_PRIMERA_SESION.md #1)

Se redujo el costo por pedido de `IsRecipeOrderable` / selección de menú evitando recalcular en bucle la validación recursiva costosa:

- Se agregó cache por receta (clave `recipeID`) para:
  - `AreIngredientsObtainable` (resultado cacheado por receta).
  - `HasAvailableStationFor` (resultado cacheado por receta, conveniente porque también se evalúa en el mismo flujo).
- La cache se usa **solo en PlayMode** (`Application.isPlaying == true`) y es válida **solo dentro del mismo frame** (`Time.frameCount`). Al cambiar de frame se limpia.
- Invalidación explícita:
  - `GameEvents.OnInventoryUpdated` (existe) -> invalida cache.
  - `UnlockRecipe(...)` / `LoadUnlockedRecipes()` -> invalidan cache (cambios de recetas desbloqueadas).
  - `OnPlayerLevelUp` / evaluación de desbloqueos por maestría (cuando desbloquea) -> invalidan cache al sincronizar.
- No existen eventos de estaciones ni de "receta desbloqueada" en `GameEvents`; se respetó la condición "si existen".

## EditMode (compatibilidad con pruebas existentes)

Para evitar resultados stale en EditMode (donde `Time.frameCount` puede no avanzar dentro de la misma prueba), la cache se **desactiva cuando `Application.isPlaying` es falso**. En EditMode se mantiene el cálculo directo original, por lo que cambios de estaciones/inventario dentro de la misma prueba se reflejan inmediatamente.

Pruebas existentes que quedan cubiertas por este criterio (no modificadas):
- `PrimeraSesionFixEditModeTests`
- `RecipeBookV1EditModeTests`
- `TableOrderCohesionAndVariationEditModeTests`

## Doble recorrido de `readyDishes`

- `IsRecipeOrderable` conserva una sola evaluación de platos listos (sin cambiar firmas públicas).
- Se agregó una sobrecarga privada `IsRecipeOrderable(recipe, includePreparedCounter, readyDishRecipeIDs)` para poder pasar un set precomputado.
- `GetAvailableMenuRecipes()` ahora construye **una sola vez** el set de IDs de platos listos del mostrador (`BuildReadyDishRecipeIDSet`) y lo reutiliza para todas las recetas evaluadas en esa llamada. Esto evita recorrer `readyDishes` por cada receta dentro del propio flujo de `GetAvailableMenuRecipes()`.
- La ruta pública `IsRecipeOrderable(RecipeSO, bool)` mantiene la firma y comportamiento; si no recibe set precomputado, hace el chequeo directo como antes.

Limitación conocida (fuera de alcance por archivo ajeno): `CustomerController` sigue recorriendo `readyDishes` y llamando `IsRecipeOrderable` por candidato; no se tocó porque el archivo pertenece a otro agente. La parte costosa recursiva queda cacheada por frame en PlayMode.

## Sin cambios de comportamiento/firmas

- No se cambiaron firmas públicas.
- No se cambió el criterio del filtro: mismo chequeo de receta válida/desbloqueada, mismo short-circuit por plato listo en mostrador, misma validación de estación disponible y misma validación recursiva de obtenibilidad de ingredientes.
- No se modificaron precios/tiempos/SaveData.

## Prueba nueva

`Assets/_Projet/Scripts/Core/Editor/RecetasPedibleCacheEditModeTests.cs`
- `IsRecipeOrderable_EditMode_ReflejaCambioDeEstacionesEnLaMismaPrueba`: agrega/quita estación en la misma prueba y verifica que el resultado se actualiza.
- `GetAvailableMenuRecipes_EditMode_NoUsaResultadoStaleCuandoCambiaLaEstacion`: verifica que el menú disponible refleja cambios de estación en la misma prueba.
- `IsRecipeOrderable_EditMode_UsaEstadoActualSinCacheStaleEntreLlamadas`: verifica consistencia en llamadas repetidas y actualización tras cambio real de estación.

Los accesos a miembros privados (`_instance`, `unlockedRecipeIDs`) se hacen por reflexión.

## Verificación

- Verificación estática por inspección del código y búsqueda de usos en `Assets/_Projet/Scripts/Core/Editor/` (sin cambios de firmas).
- **No ejecuté pruebas EditMode/PlayMode en Unity** (restricción del entorno/tarea). Queda pendiente ejecución en Unity por el usuario.
