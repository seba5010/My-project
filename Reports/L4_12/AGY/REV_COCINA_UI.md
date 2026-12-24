# REV_COCINA_UI — Revisión crítica QA_COCINA_UI / CookStationUI

**Fecha**: 2026-12-24  
**Alcance revisado**: `Assets/_Projet/Scripts/UI/CookStationUI.cs`, `Assets/_Projet/Scripts/Core/Editor/CocinaUiEditModeTests.cs`, y contexto de uso en `CookingStation.cs`, `PhoneUIController.cs`, `EscapeRouter.cs`, `UIInputFocusGuard.cs`, `PlayerController.cs`, `TouchInputManager.cs`.  
**Restricciones respetadas**: no Unity, no git, no arte/escenas/QuestSO/SaveData, no fórmulas, cambios mínimos en código.

## Resumen

Se revisaron los 4 fixes reportados en `QA_COCINA_UI.md` (EscapeRouter, cierre por teléfono, cierre por alejamiento, fallback R27 de iconos + best fit). La mayoría son seguros, pero había **2 bugs reales confirmados** introducidos/asociados al fix de auto-cierre por distancia y **1 hueco real de limpieza de EscapeRouter** en ciclo de vida. Se corrigieron con cambios mínimos en `CookStationUI.cs`.

## Bugs confirmados y corregidos

### 1) Auto-cierre por distancia medía desde el pivote del transform (falso cierre en estaciones 2x1 / desplazamiento móvil)
- **Archivo**: `Assets/_Projet/Scripts/UI/CookStationUI.cs`
- **Evidencia**: `Update()` comparaba `Vector2.Distance(playerPos, stationTr.position)` con umbral fijo `3.5f`. `stationTr.position` es el pivote del objeto; en estaciones grandes/2x1 o con origen no centrado, el jugador puede estar junto al lado útil de la estación pero lejos del pivote. Con joystick móvil, un desplazamiento pequeño acumulado (>=1.5f desde la apertura) podía satisfacer ambas condiciones y cerrar la UI sola.
- **Impacto**: cierre inesperado de la UI en móvil/2x1 mientras el jugador ajusta posición; mala UX y sensación de “se cerró sola”.
- **Fix mínimo**:
  - Se agregó `DistanceToStation(Transform, Vector2)` que usa `Collider2D.ClosestPoint()` cuando existe collider habilitado (distancia real al cuerpo físico de la estación), con fallback al transform.
  - Se ajustaron umbrales a valores más tolerantes (`MaxStationDistance = 4.5f`, `MinPlayerMoveAwayDistance = 2.0f`) para evitar cierres por micro-movimiento en móvil.
  - Se agregó `hasOpenPlayerPosition` para no aplicar el criterio de “se alejó desde la apertura” cuando no hubo posición de jugador válida al abrir.
- **No se tocó**: lógica de cocción, reserva, consumo de ingredientes ni estados de estación.

### 2) Fallback de icono usaba `Resources.Load` en cada refresco de render (costo evitable)
- **Archivo**: `Assets/_Projet/Scripts/UI/CookStationUI.cs`
- **Evidencia**: `ResolveIngredientIcon()` hacía `Resources.Load<IngredientSO>("Ingredients/" + id)` cada vez que un ingrediente no tenía `icon` y se re-renderizaba la receta. No era “por frame” continuo (el render ocurre por eventos/refresh), pero sí repetible en refrescos frecuentes (inventario/cold/menu) y evitable.
- **Impacto**: carga/rebúsqueda repetida de recursos en UI.
- **Fix mínimo**: cache estático `ingredientIconCache` (Dictionary por `ingredientID`) con validación `cached != null` para tolerar descarga de Unity objects.

### 3) `OnDisable` no desregistraba de `EscapeRouter` (entrada huérfana)
- **Archivo**: `Assets/_Projet/Scripts/UI/CookStationUI.cs`
- **Evidencia**: `Close()` desregistraba (`EscapeRouter.Unregister(this)`), pero `OnDisable()` solo desuscribía eventos y ocultaba `view`. Otros paneles del proyecto (`InventoryUI`, `PhoneUIController`, `OrderBoardUI`, `QuestUI`, `StaffMenuUI`, `StoryCampaignUI`, etc.) desregistran en `OnDisable`.
- **Impacto**: si el componente se desactiva/destruye en flujo no estándar con la vista abierta, puede quedar referencia en pila de EscapeRouter (entrada huérfana). `EscapeRouter.HandleBackPress()` purga referencias muertas de `UnityEngine.Object`, pero el patrón quedaba inconsistente y sucio.
- **Fix mínimo**: `EscapeRouter.Unregister(this);` en `OnDisable()`.

## Hallazgos revisados (sin bug confirmado / no cambiados)

- **“Se cierra en medio de una cocción y pierde el plato o ingredientes”**: **no confirmado**. `Close()` solo desregistra EscapeRouter, marca `KitchenClosed()` y oculta la vista; limpia estado UI (`targetStation/targetAppliance/selectedRecipe/operations`). No llama a cancelar cocción, no consume ni devuelve ingredientes, no muta `CookingStation`. La cocción/progreso vive en la estación.
- **“Cierre al abrir el teléfono deja la estación reservada”**: **no confirmado**. La reserva real de estación la hace el flujo de actor (`CookingStation.ReservePreparation` / `RequestStart`/`StartCooking`), no abrir la UI. Cerrar UI por teléfono solo oculta selección.
- **“Doble registro en EscapeRouter”**: **no confirmado como corrupción**. `EscapeRouter.Register` ya desduplica (`Unregister` previo). `Close()` desregistra. El registro agregado por B1 es redundante en producción porque `EscapeRouter.HandleBackPress()` no se usa en runtime (solo aparece en tests), pero no rompe el flujo; se mantuvo para no romper la prueba agregada y evitar cambio innecesario.
- **“Resources.Load por frame”**: **parcialmente falso positivo**. No era por frame; era por refresco de render. Aun así se cacheó por ser mínimo/seguro.
- **R10 (halos frontales)**: **sin problema en CookStationUI**. Este UI no crea halos de mundo; el fix R10 citado aplica a `CookingStation/CraftingStation` (fuera del alcance de edición de esta tarea).
- **Medición “con el ayudante”**: la UI comprueba `PlayerController.Instance` (jugador), no el ayudante. Eso es coherente con una UI abierta por interacción del jugador.

## Pruebas/validación

- No se ejecutó Unity ni EditMode/PlayMode tests (prohibido por instrucción).
- No se ejecutó compilación externa; los cambios fueron locales y de bajo riesgo de sintaxis (solo C# en `CookStationUI.cs`).
- Las pruebas existentes relevantes (`CocinaUiEditModeTests`) siguen siendo compatibles: el caso de alejamiento usa distancia grande (10u) y no depende del nuevo `hasOpenPlayerPosition` para cerrar.

## Archivos modificados

- `Assets/_Projet/Scripts/UI/CookStationUI.cs` (fixes mínimos de distancia/colisionador, cache de icono, unregister en OnDisable).
- `Reports/L4_12/AGY/REV_COCINA_UI.md` (este informe).

## Pendientes / fuera de alcance

- Ejecutar `CocinaUiEditModeTests` / suite de cocina en Unity Editor cuando Claude lo corra.
- Si se desea endurecer más la UX móvil, evaluar (con prueba en dispositivo) un umbral por tipo de estación o por bounds de grid completo; no lo apliqué para no sobreajustar sin evidencia de runtime.
- El registro de `CookStationUI` en `EscapeRouter` queda como compatibilidad para tests; el flujo real de ESC/Back en runtime usa `UIInputFocusGuard.KitchenBackPressed`/`EscapeRouter.TryConsume` en Updates. No lo cambié por no ser bug confirmado.