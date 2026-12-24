# Auditoría de Rendimiento en Update / LateUpdate (`02_Restaurant`)

**Fecha:** 2026-12-24  
**Objetivo:** Detectar trabajo costoso repetido por frame en dispositivos Android de gama baja dentro de `Update`, `LateUpdate`, `FixedUpdate` y `OnGUI` de los scripts de runtime usados en `02_Restaurant` (excluyendo `Editor` y `05_Vicuna`).

---

## 1. Tabla de Hallazgos Priorizada por Costo Real

| Archivo | Método | Costo | Corregido | Detalle / Estado |
|---|---|---|---|---|
| `Assets/_Projet/Scripts/UI/KitchenStationView.cs` | `LateUpdate()` | **Alto** (N instancias activas en cocina, cada frame) | **Sí** | Reasignaba `caption.text`, `stateText.text`, `dishIcon.sprite`, `dishIcon.enabled`, `dishIcon.color`, `checks[i].SetActive` y `localScale` en cada frame sin comprobar cambios. Se agregó `SetTextIfChanged` y guardas de igualdad. |
| `Assets/_Projet/Scripts/Building/KitchenFurniturePresentation.cs` | `LateUpdate()` -> `UpdatePot()`, `RefreshIfDirty()` | **Alto** (20+ muebles de cocina, cada frame) | **Sí** | `UpdatePot()` reasignaba `pot.sprite` cada frame aunque el índice a 9 FPS no cambiara; `RefreshIfDirty()` llamaba dos veces a `GetComponentsInChildren<SpriteRenderer>()` (asignando arreglo) cuando `source == null`. Se agregó guarda `if (pot.sprite != next)` y se reemplazó por `GetComponentInChildren<SpriteRenderer>()` sin asignación. |
| `Assets/_Projet/Scripts/UI/VendorUI.cs` | `Update()` | **Bajo-Medio** (1 instancia, cada 1 s cuando está abierto) | **Sí** | Interpolaba string y reasignaba `restockTimerText.text` cada 1 s incluso cuando `daysLeft` (rotación semanal de Chef Matías) o `remaining` no cambiaban. Se cachearon `lastRestockDaysLeft` y `lastRestockSeconds`. |
| `Assets/_Projet/Scripts/Customers/CustomerController.cs` | `Update()`, `LateUpdate()` | Medio (N clientes) | **No** | Ya cuenta con cachés `_lastPatienceBarRatio`, `_lastPatienceColorRatio`, `_lastPatienceCountdownSecond`, `_lastCalibratedSprite` y `_cachedDepthSortingOrder`. |
| `Assets/_Projet/Scripts/Cooking/CookingStation.cs` | `Update()` | Medio (estaciones activas) | **No** | Ya cachea `_cachedCombinedCookSpeed` cada 0.25 s y limita el pulso de `cookingFX` a ~15 Hz (`0.066f`). |
| `Assets/_Projet/Scripts/Workers/WorkerController.cs` | `Update()`, `LateUpdate()` | Medio (ayudantes) | **No** | `TickWork` usa temporizador `ThinkInterval`; `LateUpdate` usa `characterRendererLookupExhausted`. |
| `Assets/_Projet/Scripts/Cooking/KitchenActor.cs` | `Update()`, `LateUpdate()` | Medio (actores de cocina) | **No** | Ya cachea `playerSpriteRenderer` con `if (playerSpriteRenderer == null)`. |
| `Assets/_Projet/Scripts/UI/TableOrderNotesUI.cs` | `Update()` | Bajo-Medio (1 instancia, cada 0.4 s) | **No** | Ya está limitado a `0.4f` s y eventos; `RefreshNotes()` cachea `lastCount` y usa `tableCache`. |
| `Assets/_Projet/Scripts/UI/PhoneUIController.cs` | `Update()`, `LateUpdate()` | Bajo (1 instancia) | **No** | `LateUpdate` está protegido por `pendingScreenLayout`; `RefreshClockDisplay` cachea `(h, m, local)`; `Update` usa temporizadores de `0.25f` y `1f` s. |
| `Assets/_Projet/Scripts/UI/CookStationUI.cs` | `Update()`, `LateUpdate()` | Bajo (1 instancia cuando está abierto) | **No** | `Update` cachea `actorLabel` con `lastRole`/`lastStatus`; `LateUpdate` solo llama `GetComponentInParent<ScrollRect>()` cuando cambia `lastFocus`. |
| `Assets/_Projet/Scripts/Environment/DayNightVisualController.cs` | `Update()` | Bajo (1 instancia) | **No** | Reevalúa cada `0.5f` s (`FallbackVisualsInterval`) y usa `visibilityDirty` + `ambientOverlayLookupDone`. |
| `Assets/_Projet/Scripts/Restaurant/DoorController.cs` | `Update()` | Bajo (puertas) | **No** | Escaneo acotado a `0.12f` s con `_cachedPlayer`. |
| `Assets/_Projet/Scripts/UI/FrenzyUI.cs` | `Update()` | Bajo (1 instancia) | **No** | Solo actualiza `fillAmount` cuando `FrenzyManager.IsFrenzyActive` es verdadero. |
| `Assets/_Projet/Scripts/UI/RestaurantHUDPresentation.cs` | `LateUpdate()` | Bajo (1 instancia) | **No** | Solo reconstruye layout cuando cambian `Screen.safeArea`, resolución o `canvas.scaleFactor`. |
| `Assets/_Projet/Scripts/UI/OrderBoardUI.cs` | `Update()` | Bajo (1 instancia) | **No** | Refresco de tarjetas acotado a `0.25f` s solo cuando `_isOpen`. |
| `Assets/_Projet/Scripts/UI/StaffMenuUI.cs` | `LateUpdate()` | Bajo (1 instancia) | **No** | Cachea `layoutCanvas` y sale temprano si no cambian escala, safe area o tamaño. |
| `Assets/_Projet/Scripts/UI/RecipeMasteryUI.cs` | `Update()`, `LateUpdate()` | Bajo (1 instancia) | **No** | `LateUpdate` sale temprano si no cambian escala, safe area o tamaño. |
| `Assets/_Projet/Scripts/UI/MiracleHUDButton.cs` | `Update()` | Bajo (1 instancia) | **No** | Limitado por `RefreshInterval`. |
| `Assets/_Projet/Scripts/UI/RadioElquiTimelineView.cs` | `Update()` | Bajo (1 instancia) | **No** | Ya cachea `lastElapsedSecond`, `lastDurationSecond` y `lastReady`. |
| `Assets/_Projet/Scripts/Building/Decorations/TuliluffyPersonalityAnimator.cs` | `Update()` | Bajo (decoración) | **No** | Tiene frustum culling (`!spriteRenderer.isVisible`) y verifica `spriteRenderer.sprite != targetFrame`. |
| `Assets/_Projet/Scripts/Environment/TimedLightProp.cs` | `Update()` | Bajo (props iluminados) | **No** | Verifica `_propRenderer.sprite != litAnimationFrames[frameIdx]` antes de asignar. |
| `Assets/_Projet/Scripts/UI/SafeAreaController.cs` / `SafeAreaFitter.cs` | `Update()` | Muy bajo | **No** | Solo ejecutan `ApplySafeArea()` si cambian `Screen.safeArea`, tamaño u orientación. |
| `Assets/_Projet/Scripts/Managers/PreservationManager.cs` | `Update()` | Muy bajo | **No** | Limitado por `checkIntervalSeconds`. |
| `Assets/_Projet/Scripts/Managers/WorldClockManager.cs` | `Update()` | Muy bajo | **No** | Acumulador simple de `Time.deltaTime` hasta `realSecondsPerGameMinute`. |

---

## 2. Pruebas y Verificación

- **Pruebas EditMode:** Se amplió `Assets/_Projet/Scripts/Core/Editor/RendimientoUpdateEditModeTests.cs` con `UpdateAndLateUpdate_RetainUiAndSpriteGuards` y `[TearDown]` protegido con `try`/`finally`.
- **Precompilación (`python Reports/Dispatch/precompila.py`):**
  - `Assembly-CSharp`: **0 errores**
  - `Assembly-CSharp-Editor`: **0 errores**
  - `Jugador-PC`: **0 errores**
  - `Jugador-Android`: **0 errores**
