# REV_LUZ_COCINA — Auditoría de Iluminación, Halos y Overlays en Cocina (R10 / R33)

**Fecha**: 2026-12-22  
**Agente**: Antigravity (Gemini Hydrogen Medium)  
**Alcance**: `Assets/_Projet/Scripts/` y `Assets/VillaDelChef/` (búsqueda estática, verificación de `sortingOrder`, ciclo día/noche y HUD de cocina).

---

## 1. Resumen Ejecutivo

- Se auditaron todas las referencias a `LightHalo`, `Station_NightEmber`, `Station_CookingFX`, `runningFX`, `activeFX`, `Light2D`, `DayNight_AmbientOverlay`, `NightVariantController` y overlays de UI/HUD de cocina.
- No se detectaron `Light2D` ni overlays nocturnos tintando/blanqueando estaciones, ingredientes en cocción o el HUD de cocina (`DayNight_AmbientOverlay` se desactiva en `DayNightVisualController.EnsureAmbientOverlay()`, y `Light2D` solo se usa en faroles/calles urbanas bajo `Scripts/Urban/`).
- Se detectaron **4 brechas/riesgos reales** en código de cocina y limpieza nocturna, todos corregidos con cambios mínimos y verificados con compilación Roslyn (`Runtime exit: 0`, `Editor exit: 0`) más 5 pruebas EditMode nuevas en `RevLuzCocinaEditModeTests.cs`.

---

## 2. Hallazgos (`archivo:línea`)

### A. Violaciones o brechas reales corregidas

1. **Comida en cocción sin socket podía quedar en `sortingOrder = 3` (< 9)**  
   - `Assets/_Projet/Scripts/Cooking/CookingStation.cs:451-455` (antes de la edición: `sr.sortingOrder = (bodyRenderer != null ? bodyRenderer.sortingOrder : 9) + 1;`).  
   - Si `bodyRenderer` tenía `sortingOrder = 2` (estándar de estación) y no había `FurnitureSocketHost`, el ingrediente/plato en cocción quedaba en `3` en vez de `9/10`, por debajo de partes accesorias (`sortingOrder <= 8`).  
   - **Corrección**: se sincroniza `sr.sortingLayerID = bodyRenderer.sortingLayerID` y se garantiza `sr.sortingOrder = Mathf.Max(9, (bodyRenderer != null ? bodyRenderer.sortingOrder : 8) + 1);`.

2. **`Station_CookingFX` no sincronizaba `sortingLayerID` con `stationRenderer`**  
   - `Assets/_Projet/Scripts/Cooking/CookingStation.cs:123-125, 136-144`.  
   - `sr.sortingOrder` ya quedaba en `stationRenderer.sortingOrder - 1`, pero faltaba copiar `stationRenderer.sortingLayerID` tanto al crear `Station_CookingFX` como en la auto-corrección de instancias preexistentes.  
   - **Corrección**: se asigna `sr.sortingLayerID = stationRenderer.sortingLayerID` en creación y auto-corrección, manteniendo `sortingOrder = stationRenderer.sortingOrder - 1` y `alpha <= 0.45f`.

3. **`MicrowaveStation.runningFX` y `CraftingStation.activeFX` sin guarda R10 de capa/orden/alpha**  
   - `Assets/_Projet/Scripts/Cooking/MicrowaveStation.cs:27-28, 42-56` (`runningGlowColor` con `alpha = 1f`, y `LateUpdate` activando `runningFX` sin validar `sortingOrder` ni `alpha`).  
   - `Assets/_Projet/Scripts/Crafting/CraftingStation.cs:49-57, 326-328` (`activeFX` activado sin validar `sortingOrder` ni `alpha`).  
   - **Corrección**: agregados `MicrowaveStation.EnsureRunningFXBehindStation()` (invocado en `Awake()` y al activarse en `LateUpdate()`) y `CraftingStation.EnsureActiveFXBehindStation()` (invocado en `Awake()`), forzando en todo `SpriteRenderer` hijo `sortingLayerID = stationRenderer.sortingLayerID`, `sortingOrder = stationRenderer.sortingOrder - 1` y `alpha <= 0.45f`.

4. **Limpieza nocturna solo cubría `CookingStation` y solo `Station_NightEmber`**  
   - `Assets/_Projet/Scripts/Environment/DayNightVisualController.cs:505-520` (`DiscoverRestaurantNightProps`).  
   - Electrodomésticos (`ApplianceWorkstation`), estaciones de crafting (`CraftingStation`) y mesones (`KitchenWorkSurface`) no limpiaban `Station_NightEmber` ni `LightHalo` residuales.  
   - **Corrección**: extraído `CleanupKitchenStationResidualHalos(Component)` y aplicado a `CookingStation`, `ApplianceWorkstation`, `CraftingStation` y `KitchenWorkSurface` para remover tanto `Station_NightEmber` como `LightHalo`.

---

### B. Puntos auditados que ya cumplen R10 / R33 (sin cambios necesarios)

- `Assets/_Projet/Scripts/Environment/DayNightVisualController.cs:205-217`: `EnsureAmbientOverlay()` fuerza `DayNight_AmbientOverlay` a `Color.clear`, `raycastTarget = false`, `enabled = false`.
- `Assets/_Projet/Scripts/Environment/DayNightVisualController.cs:649-668`: `ApplyGameplayVisibilityPolicy()` y `IsProtectedGameplayRenderer()` asignan `Sprite-Unlit-Default` a pisos, muebles, estaciones y comida para evitar oscurecimiento o tinte nocturno.
- `Assets/_Projet/Scripts/Cooking/DishInstance.cs:110` y `CookingStation.cs:397-398`: platos terminados quedan en `sortingOrder = 10` (`hostSortingLayerID` cuando usan socket).
- `Assets/_Projet/Scripts/Cooking/CookingStation.cs:447-448`: comida en cocción con socket queda en `sortingOrder = 9` (`hostSortingLayerID`).
- `Assets/_Projet/Scripts/Cooking/ApplianceWorkstation.cs:387`: `ApplianceOutput` queda en `sortingOrder = 20`.
- `Assets/_Projet/Scripts/Environment/TimedLightProp.cs:212-216`: halos frontales restringidos a props emisores decorativos (velas de comedor, faroles); no se adjunta a estaciones de cocina.
- `Assets/_Projet/Scripts/Urban/StreetLampController.cs:162-180` y `Assets/_Projet/Scripts/Urban/*Manager.cs`: `Light2D` y `Light2DConfig` limitados a faroles y calles urbanas (`05_Vicuna`).
- `Assets/_Projet/Scripts/UI/CookStationUI.cs:140, 602, 633` y `Assets/VillaDelChef/UIEnhancement/Scripts/KitchenVisualOverlayAddon.cs:67-95`: `RestaurantDim` (`0.70f`) es fondo modal estándar al abrir recetario; `SelectedHalo` es indicador de receta seleccionada; `Addon_StationBackdrop` (`0.42f`) va detrás de `DishPanel` dentro del modal; `Addon_LiveOrders` tiene `blocksRaycasts = false`. Ninguno afecta la vista de la cocina ni aplica tinte nocturno.
- `Assets/_Projet/Scenes/02_Restaurant.unity:29567`: única coincidencia en escena es `runningFX: {fileID: 0}` (sin halos, embers ni `Light2D` en escena).

---

## 3. Pruebas y Verificación

- **Nuevas pruebas EditMode**: `Assets/_Projet/Scripts/Core/Editor/RevLuzCocinaEditModeTests.cs` (`[Category("VDC_REV_LUZ_COCINA")]`, 5 tests):
  1. `CookingStation_EnsureCookingFX_RendersBehindStation_OnSameSortingLayer`
  2. `CookingStation_CookingFood_WithoutSocket_RendersAtLeastOrder9`
  3. `MicrowaveStation_RunningFX_EnforcedBehindStationAndSoftAlpha`
  4. `CraftingStation_ActiveFX_EnforcedBehindStationAndSoftAlpha`
  5. `DayNightVisualController_CleansNightEmbersAndHalos_FromAllKitchenStationsAndCounters`
- **Compilación Roslyn** (`Temp/RevLuzCocina/`): `PASS` (`Runtime exit: 0`, `Editor exit: 0`).
- **Unity EditMode Runner**: `NOT_RUN` (prohibición explícita de ejecutar Unity en esta sesión).
