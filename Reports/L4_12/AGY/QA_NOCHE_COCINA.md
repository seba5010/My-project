# Informe QA_NOCHE_COCINA — Ciclo Día y Noche en `02_Restaurant`

**Fecha:** 2026-12-24  
**Alcance revisado por código:** `DayNightVisualController.cs`, `TimedLightProp.cs`, `KitchenStationView.cs`, `CookingStation.cs`, `CraftingStation.cs`, `NightVariantController.cs`, `DayPhaseSchedule.cs`, `DishInstance.cs`, `KitchenFurniturePresentation.cs`, `StreetLampController.cs`.  
**Restricción de ejecución:** No se ejecutó Unity ni comandos de terminal (análisis y verificación estática por código).

---

## 1. Bugs Confirmados y Corregidos

### Bug 1 — `Entrance_WarmLight` (`nightLights`) no se apagaba al llegar el día
- **Archivo:** `Assets/_Projet/Scripts/Environment/DayNightVisualController.cs`
- **Descripción:** `EnsureRestaurantAmbientLighting()` creaba `Entrance_WarmLight` y lo agregaba a `nightLights`, pero `UpdateDayNightVisuals()` nunca recorría `nightLights` para activar/desactivar sus objetos según `IsDecorativeLightActive(hour)`. Además, si `Entrance_WarmLight` ya existía tras recargar o re-descubrir, no se reincorporaba a `nightLights`.
- **Corrección:**
  - En `EnsureRestaurantAmbientLighting()`, si `Entrance_WarmLight` ya existe se reutiliza sin duplicar, se asegura su presencia en `nightLights` y se sincroniza su estado activo con `IsDecorativeLightActive(GetCurrentHour())`.
  - En `UpdateDayNightVisuals()`, se recorre `nightLights` limpiando nulos y aplicando `SetActive(glowActive)` para apagar las luces al llegar el día y encenderlas de noche.

### Bug 2 — Resplandor `Station_CookingFX` con `sortingOrder` potencialmente `>=` al de la estación
- **Archivo:** `Assets/_Projet/Scripts/Cooking/CookingStation.cs`
- **Descripción:** `EnsureCookingFX()` buscaba únicamente `GetComponent<SpriteRenderer>()` en la raíz. En estaciones modulares con `KitchenFurniturePresentation` (`useKitchenModules = true`), el `SpriteRenderer` raíz queda deshabilitado y el renderer visible reside en el hijo `KitchenVisual`; si no había renderer en raíz, `sortingOrder` caía en `2 - 1 = 1` (encima de muebles en `sortingOrder = 0`, violando R10/R18). Además, en instancias pre-existentes solo corregía si `fxSR.sortingOrder >= stationRenderer.sortingOrder` en vez de fijar `stationRenderer.sortingOrder - 1`, y no garantizaba `SharedUnlitSpriteMaterial`.
- **Corrección:**
  - Se agregó `ResolveStationRenderer()` (prioriza `KitchenVisual` activo, luego `GetComponent<SpriteRenderer>()` activo, luego renderers hijos propios excluyendo FX/indicadores/comida).
  - `EnsureCookingFX()` asigna siempre `fxSR.sortingOrder = stationRenderer.sortingOrder - 1` (o `-1` si no hay renderer) y sincroniza `sortingLayerID` y `SharedUnlitSpriteMaterial`.

### Bug 3 — Comida en cocción y plato listo creados en runtime sin `SharedUnlitSpriteMaterial`
- **Archivos:** `Assets/_Projet/Scripts/Cooking/CookingStation.cs`, `Assets/_Projet/Scripts/Cooking/DishInstance.cs`
- **Descripción:** `SpawnCookingPhaseVisual()` y `DishInstance.Setup()` instanciaban el `SpriteRenderer` de la comida en runtime sin asignar `DayNightVisualController.SharedUnlitSpriteMaterial`, mientras `ApplyGameplayVisibilityPolicy()` solo se ejecuta en `Awake`/`Start`/`OnFurniturePlaced`.
- **Corrección:** Se asigna `DayNightVisualController.SharedUnlitSpriteMaterial` al `SpriteRenderer` de `Cooking_*` en `SpawnCookingPhaseVisual()` y al `dishRenderer` en `DishInstance.Setup()`.

---

## 2. Verificaciones Sin Bugs Adicionales Confirmados

- **Duplicación de halos al cambiar fase horaria o recargar:** `CookingStation.EnsureCookingFX()` reutiliza `transform.Find("Station_CookingFX")`; `TimedLightProp.EnsureHalo()` reutiliza `transform.Find("LightHalo")`; `DayNightVisualController.DiscoverRestaurantNightProps()` reutiliza `Table_Candle` y limpia `LightHalo`/`Station_NightEmber` de estaciones de cocina (`CookingStation`, `ApplianceWorkstation`, `CraftingStation`, `KitchenWorkSurface`) conforme a R10.
- **Materiales instanciados por frame:** `CookingStation.Update()`, `TimedLightProp.Update()` y `KitchenStationView.LateUpdate()` no instancian materiales por frame (solo actualizan `color`, `localScale` o geometría UI cuando hay cambios).
- **Tinte nocturno en UI o comida en cocción:** `DayNightVisualController.EnsureAmbientOverlay()` deshabilita `DayNight_AmbientOverlay` (`Color.clear`, `raycastTarget = false`, `enabled = false`) y `ApplyBackgroundTint()` solo afecta renderers bajo `scenery_background`, `environment_background` o `sky_background`.

---

## 3. Archivos Modificados y Creados

- **Modificados:**
  - `Assets/_Projet/Scripts/Environment/DayNightVisualController.cs`
  - `Assets/_Projet/Scripts/Cooking/CookingStation.cs`
  - `Assets/_Projet/Scripts/Cooking/DishInstance.cs`
- **Creados:**
  - `Assets/_Projet/Scripts/Core/Editor/NocheCocinaEditModeTests.cs`
  - `Reports/L4_12/AGY/QA_NOCHE_COCINA.md`

---

## 4. Pruebas EditMode Agregadas

Archivo: `Assets/_Projet/Scripts/Core/Editor/NocheCocinaEditModeTests.cs` (no ejecutadas en Unity por restricción de la tarea; listas para correr en EditMode Test Runner):

1. `CookingStation_EnsureCookingFX_AlwaysPlacesGlowStrictlyBehindStation_AndDoesNotDuplicate`
2. `CookingStation_SpawnCookingPhaseVisual_UsesUnlitMaterialAndRendersAboveStation`
3. `DayNightVisualController_DiscoverRestaurantNightProps_RemovesForbiddenStationHalos`
4. `DayNightVisualController_EntranceWarmLight_TurnsOffAtDay_OnAtNight_WithoutDuplicates`
5. `DayNightVisualController_NightTint_DoesNotAffectUIOrCookingFood_AndDisablesLegacyOverlay`
6. `TimedLightProp_TurnsOffAtDay_AndDoesNotDuplicateHalo`
