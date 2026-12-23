# Informe QA_NOCHE_INTERIOR — Ciclo Día/Noche e Iluminación Interior (`02_Restaurant`)

**Fecha**: 2026-12-23  
**Alcance**: Revisión estática de código del ciclo día/noche en `02_Restaurant` (`WorldClockManager`, `DayNightVisualController`, `DayPhaseSchedule`, `NightVariantController`, `TimedLightProp`, `WindowLightController`, `StallVisualStateController`, `StreetLampController`, `CookingStation`, `MicrowaveStation`, `CraftingStation`), cumplimiento de reglas **R10** y **R33** de `AGENTS.md`, corrección de bugs claros de código y agregado de pruebas EditMode.  
**Nota**: No se ejecutó Unity ni se modificaron escenas, arte, `SaveData`, economía ni los archivos excluidos (`PreservationManager`, `ChileEconomyPrices`, `EconomyManager`, `QuestManager`, `TutorialManager`).

---

## 1. Verificación de Reglas R10 y R33 (`AGENTS.md`)

| Regla / Criterio | Estado | Evidencia en código |
|---|---|---|
| **R10 — Ningún halo o luz frontal opaca estaciones, comida o UI** | Cumple | `DayNightVisualController.EnsureAmbientOverlay()` desactiva y deja transparente (`Color.clear`, `raycastTarget = false`, `enabled = false`) cualquier `DayNight_AmbientOverlay` heredado. `DayNightVisualController.ApplyGameplayVisibilityPolicy()` asigna `Sprite-Unlit-Default` a los renderers protegidos (pisos, muebles, personajes, ventanas). `Entrance_WarmLight` se renderiza en `sortingOrder = -35`. |
| **R10 — Resplandor detrás del mueble (`sortingOrder - 1`)** | Cumple | `CookingStation.EnsureCookingFX()` configura `Station_CookingFX` con `sortingLayerID == stationRenderer.sortingLayerID`, `sortingOrder = stationRenderer.sortingOrder - 1` y `alpha <= 0.45f` (`0.35f`). `MicrowaveStation.EnsureRunningFXBehindStation()` y `CraftingStation.EnsureActiveFXBehindStation()` aplican la misma corrección (`behindOrder = stationRenderer.sortingOrder - 1`, `alpha <= 0.45f`). |
| **R10 — Prohibido `LightHalo` o `Station_NightEmber` en estaciones** | Cumple | `DayNightVisualController.DiscoverRestaurantNightProps()` ejecuta `CleanupKitchenStationResidualHalos` sobre `CookingStation`, `ApplianceWorkstation`, `CraftingStation` y `KitchenWorkSurface`, destruyendo cualquier hijo `Station_NightEmber` o `LightHalo`. |
| **R33 — Variantes horarias en 4 fases sin parches negros** | Cumple | `NightVariantController` y `WindowLightController` usan `DayPhaseSchedule` (`Dawn` 05:00–08:30, `Day` 08:30–18:00, `Sunset` 18:00–20:30, `Night` 20:30–23:30, `DeepNight` 23:30–05:00) y alternan sprites `_dawn`, base, `_sunset`, `_night` / `_night_lit` / `_night_unlit`. |

---

## 2. Bugs Detectados y Corregidos

### Bug 1 — Salto de transición exacta en `20:30` y `05:00` en controladores horarios
- **Archivos**:
  - `Assets/_Projet/Scripts/Environment/NightVariantController.cs`
  - `Assets/_Projet/Scripts/Urban/WindowLightController.cs`
  - `Assets/_Projet/Scripts/Urban/StallVisualStateController.cs`
- **Causa raíz**: Los tres controladores usaban `if (Mathf.Abs(hour - _lastEvaluatedHour) < 0.02f) return;`. Dado que 1 minuto de juego equivale a `1 / 60 = 0.01667f` horas (`< 0.02f`), al avanzar minuto a minuto de `20:29` (`20.4833f`) a `20:30` (`20.5f`) o de `04:59` (`4.9833f`) a `05:00` (`5.0f`), la llamada exacta del cambio de fase quedaba descartada.
- **Corrección**: Se agregó seguimiento explícito de fase (`_hasEvaluated`, `_lastEvaluatedPhase`, y `_lastEvaluatedShopOpen` en `StallVisualStateController`) y se redujo el umbral de deduplicación intra-minuto a `< 0.01f` (0.6 min), asegurando que todo cambio de fase en `20:30` y `05:00` se aplique exactamente una vez sin parpadeo ni doble disparo entre `OnClockTick` y `OnVisualStateChanged`.
- **Adicional en `NightVariantController.Awake()`**: Si el sprite inicial del `SpriteRenderer` ya posee sufijo horario (`_dawn`, `_sunset`, `_night`, `_night_lit`, `_night_unlit`) y `daySprite` está vacío, intenta resolver primero el sprite diurno base antes de usar el sprite actual como fallback.

### Bug 2 — Reinicio de animación de llama y halo cada minuto en `TimedLightProp`
- **Archivo**: `Assets/_Projet/Scripts/Environment/TimedLightProp.cs`
- **Causa raíz**: `HandleClockTick` invoca `UpdateLightState(hour)` -> `SetLit(shouldBeLit)` en cada minuto de juego. Cuando el prop ya estaba encendido (`_isLit == true`), `SetLit(true)` reasignaba `_propRenderer.sprite = litAnimationFrames[0]` y restablecía `haloRenderer.color = lightColor` cada minuto (0.83 s), interrumpiendo la animación de 4 frames de las velas y el micro-parpadeo orgánico.
- **Corrección**: Se agregó `_hasAppliedLitState` para evitar reasignar el frame 0 o sobrescribir el color del halo cuando el estado encendido/apagado no cambió.

### Bug 3 — Carga de partida nocturna sin notificación inicial en `WorldClockManager.Start()`
- **Archivo**: `Assets/_Projet/Scripts/Managers/WorldClockManager.cs`
- **Causa raíz**: `WorldClockManager` inicia con `currentMinutesOfDay = 540` (09:00) hasta que `Start()` ejecuta `LoadClockFromSave()`. Si `DayNightVisualController.Awake()`, `NightVariantController.OnEnable()` o `TimedLightProp.OnEnable()` corren antes, evalúan horario diurno; luego `WorldClockManager.Start()` cargaba la hora nocturna pero llamaba `EvaluateInterval(suppressEvents: true)` sin emitir `GameEvents.TriggerClockTick(...)`.
- **Corrección**: `WorldClockManager.Start()` ahora emite `GameEvents.TriggerClockTick(CurrentHour, CurrentMinute, CurrentIntervalName)` inmediatamente tras `LoadClockFromSave()` y `EvaluateInterval(suppressEvents: true)`, sincronizando en el primer frame a `DayNightVisualController`, `NightVariantController`, `TimedLightProp` y demás suscriptores.

---

## 3. Verificación de Fugas / Objetos de Luz Duplicados

- `DayNightVisualController.DiscoverRestaurantNightProps()` verifica `table.transform.Find("Table_Candle") == null` antes de instanciar `Table_Candle`.
- `DayNightVisualController.EnsureRestaurantAmbientLighting()` verifica `entrance.transform.Find("Entrance_WarmLight") == null` antes de instanciar `Entrance_WarmLight` y evita duplicados en `nightLights`.
- `TimedLightProp.EnsureHalo()` reutiliza `haloChild` / `transform.Find("LightHalo")` y configura el material una sola vez (`_haloVisualConfigured`).
- `StreetLampController.EnsureNightGlow()` y `EnsureGroundPuddle()` reutilizan `NightGlow` / `GroundPuddle` y configuran el material una sola vez (`_glowVisualConfigured`, `_groundPuddleVisualConfigured`).

---

## 4. Pruebas EditMode Agregadas

Archivo creado: `Assets/_Projet/Scripts/Core/Editor/QaNocheInteriorEditModeTests.cs` (`[Category("VDC_QA_NOCHE_INTERIOR")]`)

1. `NightVariantController_TransitionsOnce_At2030And0500_WithoutSkippingOrFlickering`
2. `WindowLightController_TransitionsOnce_At2030And0500_WithoutSkipping`
3. `TimedLightProp_DoesNotResetFlameAnimation_OnSubsequentClockTicksWhileLit`
4. `LoadingNightSave_SynchronizesWorldClockAndInteriorVisualsToNight`
5. `MultipleNightCycles_DoNotCreateDuplicateLightObjects`

> **Estado de ejecución**: No ejecutadas (restricción explícita de no ejecutar Unity en esta sesión). Compilación y ejecución pendientes en el próximo lote de Unity EditMode.
