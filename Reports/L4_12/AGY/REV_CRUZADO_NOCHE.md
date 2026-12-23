# REV_CRUZADO_NOCHE

**Fecha**: 2026-12-23  
**Ámbito revisado**: `Reports/L4_12/AGY/QA_NOCHE_INTERIOR.md` y las 3 correcciones que declara, verificadas por lectura directa del código:  
1. Transición exacta a las `20:30` y `05:00` en los controladores horarios (`NightVariantController`, `WindowLightController`, `StallVisualStateController`).  
2. `TimedLightProp` que reiniciaba la llama/halo en cada minuto.  
3. `WorldClockManager.Start` notificando la fase al cargar partida.  

**Restricciones respetadas**: no se ejecutó Unity; no se usaron comandos git de escritura; no se tocaron escenas, arte, `SaveData`, precios/tiempos, ni `SaveManager`, `RuntimeLifecycle`, `BuildManager`, `GridObject`, `Table`, `Chair`, `QuestManager`.  
**Archivos editados**: únicamente `Assets/_Projet/Scripts/Environment/TimedLightProp.cs` (corrección mínima del hallazgo H1). El resto de hallazgos quedan documentados como pendientes porque su causa raíz está en archivos fuera del conjunto editable de esta tarea.

---

## 1. Verificación de las 3 correcciones del informe QA

| # | Corrección | Veredicto | Evidencia en código |
|---|---|---|---|
| 1 | Umbral de deduplicación `< 0.02f` causaba saltarse el minuto exacto de cambio de fase | **Confirmado y correcto** | `NightVariantController.cs:124`, `WindowLightController.cs:132`, `StallVisualStateController.cs:154-155` usan ahora `< 0.01f` y además comparan la fase (`_lastEvaluatedPhase`) y, en puestos, `_lastEvaluatedShopOpen`. 1 minuto de juego = `1/60 = 0.01667 h > 0.01`, por lo que `20:29→20:30` y `04:59→05:00` siempre pasan el guardia. No queda ningún `0.02f` horario en `Scripts/Environment` ni `Scripts/Urban` (grep). |
| 2 | `TimedLightProp` reasignaba el frame 0 y el color del halo en cada tick estando encendido | **Confirmado en su causa, con una regresión colateral corregida (H1)** | `TimedLightProp.cs:42` (`_hasAppliedLitState`) y el early-return de `SetLit` evitan el reinicio de la animación. Sin embargo, el early-return omitía configuración asignada después del primer `OnEnable` (detalle en H1). |
| 3 | `WorldClockManager.Start` no notificaba la hora cargada del guardado | **Confirmado y correcto** | `WorldClockManager.cs:82-88`: `LoadClockFromSave()` → `EvaluateInterval(suppressEvents: true)` → `GameEvents.TriggerClockTick(CurrentHour, CurrentMinute, CurrentIntervalName)`. La notificación es única (un solo `TriggerClockTick`) y ocurre antes del primer `Update`, por lo que ningún minuto se duplica con el bucle normal. |

No se encontró ningún falso positivo entre las 3 correcciones: las tres describen cambios que existen realmente en el código.

---

## 2. Checklist solicitado

### 2.1. La notificación inicial no dispara dos veces los eventos de cambio de fase ni cobra/cierra el restaurante al cargar

**Evento `OnClockTick`: se emite una sola vez al cargar.** `WorldClockManager.Start` llama una única vez a `GameEvents.TriggerClockTick` (`WorldClockManager.cs:86`). `GameEvents.SafeInvokeAction` (`GameEvents.cs:32-56`, usado en `:196`) recorre la lista de invocación con try/catch por suscriptor (R34), sin duplicar llamadas.

**No hay cobro ni cierre del restaurante por esta notificación:**
- `RestaurantOperatingManager` **no** se suscribe al reloj: solo escucha `GameEvents.OnCustomerLeft` (`RestaurantOperatingManager.cs:49-61`); su estado de apertura se carga desde `SaveData.restaurantOpen` en `Start` (`:68-89`) y solo cambia por acciones explícitas (`OpenRestaurant`/`CloseRestaurant`).
- `EvaluateInterval(suppressEvents: true)` (`WorldClockManager.cs:85,124-168`) no emite `OnMealIntervalChanged` al cargar, así que los sistemas de franja (`MiseEnPlacePlanner`, `ChefSpecialService`, `StoryEpisodeService`, `ChapterEventBridge`) no reaccionan a la carga.
- Los suscriptores de `OnClockTick` que podrían tener efectos son visuales/UI/ narrativos: `DayNightVisualController`, `NightVariantController`, `WindowLightController`, `StallVisualStateController`, `TimedLightProp`, `StreetLampController`, `DayNightClockUI`, `PhoneUIController`, `VendorScheduleController` (aún no `initialized` en `Start`), `ChapterEventBridge` (solo reenvía el minuto), `TuliluffyActionBridge`, `VillageMessageService`, `CustomRadioManager`, `ReviewService` (solo resetea su contador del día) y `ChefMatiasVendorController`. Ninguno ejecuta `SpendCoins` ni `CloseRestaurant` (grep de `CloseRestaurant(`/`SpendCoins` en `Scripts`).
- `OnNewDay` (posibles gastos/resets diarios) **no** se dispara en `Start`; solo en `AdvanceGameMinute` al cruzar medianoche (`WorldClockManager.cs:110-118`).

**Doble notificación visual (bajo impacto, pendiente H2):** el evento estático `DayNightVisualController.OnVisualStateChanged` sí puede invocarse más de una vez en el primer frame con la misma hora, porque `DayNightVisualController.Start` (`:129-133`) y la corrutina `RefreshAfterSceneBootstrap` (`:135-149`) fuerzan `UpdateDayNightVisuals(true)`, que invoca `OnVisualStateChanged` sin deduplicar (`:592`), además del tick inicial. Los 5 suscriptores del evento (NightVariant, WindowLight, Stall, TimedLightProp, StreetLamp) deduplican o son idempotentes, por lo que no se produce doble cambio de fase visible. Detalle y propuesta en H2.

### 2.2. Fase correcta cuando el reloj salta varios minutos (o varias horas) de una vez

**Cumple.** Los 4 controladores de fase derivan el estado de la hora absoluta, no de un contador incremental:
- `DayPhaseSchedule.GetPhase(hour)` (`DayPhaseSchedule.cs:30-39`) con límites canónicos `05:00 / 08:30 / 18:00 / 20:30 / 23:30`.
- El guardia de deduplicación solo descarta llamadas con la **misma fase** y una diferencia `< 0.01 h` (0.6 min). Cualquier salto mayor —incluido el salto de carga desde las 09:00 por defecto hasta, por ejemplo, las 02:00 o las 22:00 del guardado— cambia de fase y se aplica.
- `WorldClockManager.Update` (`:96-106`) avanza como máximo un minuto por frame y conserva el excedente en `minuteTimer`; tras un tirón largo el reloj se pone al día minuto a minuto (cada uno con su tick), nunca se salta minutos en silencio.

Ejemplo verificado: carga a las `20:30` exactas → `Night` (no `Sunset`); carga a las `05:00` exactas → `Dawn` (no `DeepNight`); salto `17:00 → 21:00` → `Night`; salto `22:00 → 02:00` → `DeepNight`.

### 2.3. Ninguna luz ni halo delante de una estación de cocina (R10)

**Cumple en el código revisado.** Resplandores de estación renderizan detrás:
- `CookingStation.EnsureCookingFX()` (`CookingStation.cs:99-154`): `sortingLayerID` de la estación y `sortingOrder = stationRenderer.sortingOrder - 1` (`:126`, autocorrección `:139-146`), alpha `0.35`.
- `MicrowaveStation.EnsureRunningFXBehindStation()` (`MicrowaveStation.cs:53-75`): `behindOrder = stationRenderer.sortingOrder - 1`, alpha máximo `0.35`.
- `CraftingStation.EnsureActiveFXBehindStation()` (`CraftingStation.cs:64-80`): mismo criterio.
- `DayNightVisualController.CleanupKitchenStationResidualHalos` (`:505-524`) destruye `Station_NightEmber` y `LightHalo` residuales en `CookingStation`, `ApplianceWorkstation`, `CraftingStation` y `KitchenWorkSurface`.
- `Entrance_WarmLight` usa `sortingOrder = -35` (`DayNightVisualController.cs:547`), detrás de muros (`-20`) y mobiliario (`>= 0`).
- En la escena `02_Restaurant.unity` no hay ningún `LightHalo`/`Station_NightEmber` serializado (grep; solo aparece `m_HaloStrength` del skybox y un `runningGlowColor` de `MicrowaveStation` cuyo `runningFX` es `{fileID: 0}`).

`TimedLightProp.EnsureHalo` coloca su halo en `sortingOrder + 1` (delante del prop, `TimedLightProp.cs:251`), lo cual **no viola R10**: solo se usa en velas de mesa creadas en `DayNightVisualController.cs:447-473` y en `StallVisualStateController.stallLight` (`:38`), nunca en estaciones de cocina. No hay ningún `TimedLightProp` serializado en escenas/prefabs (grep en `Assets/_Projet`).

---

## 3. Hallazgos

### H1 (CORREGIDO) — `TimedLightProp`: el early-return del fix 2 omitía sprites/color asignados después del primer `OnEnable`

- **Archivo**: `Assets/_Projet/Scripts/Environment/TimedLightProp.cs` (editable en esta tarea).
- **Causa**: `DayNightVisualController.DiscoverRestaurantNightProps` hace `candleGO.AddComponent<TimedLightProp>()` (`:447`) y recién después asigna `litSprite`, `unlitSprite`, `litAnimationFrames`, `lightColor` y horarios (`:448-472`). En runtime, `AddComponent` sobre un objeto activo ejecuta `Awake` y `OnEnable` de inmediato: el primer `UpdateLightState()` ocurre sin sprites y marca `_hasAppliedLitState = true`. La llamada final `prop.UpdateLightState()` (`:473`) entra al nuevo early-return y ya no aplica `unlitSprite` (vela invisible de día) ni sincroniza `lightColor` con el halo (alpha 0.50 por defecto en vez de 0.26 si el prop nace encendido, p. ej. al reentrar a `02_Restaurant` de noche con el reloj persistente).
- **Corrección aplicada (mínima)**: dentro del early-return se completa el sprite pendiente **solo si** `_propRenderer.sprite == null` (nunca pisa un frame de llama ya en curso) y se sincroniza el tinte base **solo si** `lightColor` cambió desde la última configuración (`_baseHaloColor != lightColor`), sin interferir con el micro-parpadeo de `Update`.
- **Compatibilidad**: `Update()` sigue siendo el único dueño de la animación de llama mientras `_isLit`; el fix del bug 2 (no reiniciar cada minuto) se conserva. No cambia firmas ni otras clases.

### H2 (PENDIENTE) — `DayNightVisualController` puede notificar `OnVisualStateChanged` 2-3 veces con la misma hora en el arranque

- **Archivo de causa raíz**: `Assets/_Projet/Scripts/Environment/DayNightVisualController.cs` (**no está en el conjunto editable de esta tarea**; no se modificó).
- **Evidencia**: `UpdateDayNightVisuals` invoca `OnVisualStateChanged?.Invoke(currentState, hour)` (`:592`) sin deduplicar; `Start` fuerza `UpdateDayNightVisuals(true)` (`:132`) y la corrutina post-bootstrap fuerza otro `UpdateDayNightVisuals(true)` (`:148`), además del tick inicial de `WorldClockManager`. Según el orden de `Start` (no garantizado entre GameObjects) se obtienen 2-3 invocaciones con el mismo estado/hora.
- **Impacto verificado**: los suscriptores actuales deduplican por fase/hora o son idempotentes (`NightVariantController:124`, `WindowLightController:132`, `StallVisualStateController:154`, `TimedLightProp.SetLit`), así que no hay doble cambio de fase visible ni doble cobro/cierre. El único efecto observable sería repetir un evento ambiental en horas bisagra exactas (`TriggerAmbientAudioEvents`, `:706-715`, con `force`).
- **Propuesta mínima (para el dueño del archivo)**: guardar `lastNotifiedHour/lastNotifiedState` e invocar `OnVisualStateChanged` solo si cambió el estado o la hora en al menos `0.01 h`; o llamar `UpdateDayNightVisuals(false)` en `Start` cuando `cachedTime` ya coincide.

### H3 (PENDIENTE) — `DiscoverFacades` sobrescribe `dayFacade` con el sprite nocturno en el redescubrimiento post-bootstrap

- **Archivo de causa raíz**: `Assets/_Projet/Scripts/Environment/DayNightVisualController.cs` (**no editable en esta tarea**).
- **Evidencia**: `DiscoverFacades` asigna incondicionalmente `controller.dayFacade = sr.sprite;` (`:379`). La corrutina `RefreshAfterSceneBootstrap` vuelve a llamar `DiscoverFacades()` un frame después (`:139-142`), cuando las ventanas ya cambiaron al sprite nocturno por el tick/forzado inicial. Resultado: `dayFacade` queda apuntando al sprite de noche; en la fase `Day` (`08:30-18:00`) `WindowLightController.UpdateFacadeState` (`:161-163`) mostraría la fachada nocturna hasta recrear el controlador.
- **Propuesta mínima**: asignar solo si `controller.dayFacade == null` o si el sprite actual no es una variante horaria (`_dawn`/`_sunset`/`_night`) y, en `WindowLightController.Awake`, resolver el sprite base antes de usarlo como fallback diurno (mismo criterio que ya se aplicó a `NightVariantController`).

### H4 (RIESGO DE PRUEBAS, PENDIENTE DE UNITY) — Las nuevas pruebas EditMode dependen del ciclo de vida

- `QaNocheInteriorEditModeTests.LoadingNightSave_SynchronizesWorldClockAndInteriorVisualsToNight` invoca `WorldClockManager.Start` por reflexión, lo que ejecuta `StartCoroutine(InitializeMenuSpecials())` en EditMode, y espera que `NightVariantController` ya esté suscrito a `OnClockTick` (eso ocurre en `OnEnable`). En EditMode, los callbacks `Awake/OnEnable` de MonoBehaviour sin `ExecuteAlways` no están garantizados; si no corren, el muro no recibiría el tick y la aserción fallaría. Recomendación: invocar `OnEnable` por reflexión (como ya hace `UatP0RegressionTests` con `DayNightVisualController`) o llamar explícitamente `controller.UpdateVisuals(22f)` antes de afirmar.
- `NightVariantController_TransitionsOnce...` también depende de si `OnEnable` se ejecutó antes de la primera llamada (si se ejecutó a una hora de la misma fase, el guardia podría descartar la primera aserción). No se puede certificar sin ejecutar Unity.
- El informe QA ya declara que las pruebas no fueron ejecutadas; se mantiene esa conclusión.

---

## 4. Posibles falsos positivos descartados (verificados y NO cambiados)

- **Umbral `0.02f` restante**: no existe en controladores horarios; el único `0.01f` de fase es el correcto (1 min = 0.01667 h).
- **Halo de `TimedLightProp` delante del prop**: válido para velas y puestos de feria; R10 solo prohíbe halos frontales en estaciones de cocina, y estas se limpian/corrigen por separado.
- **`WorldClockManager.Update` saltando minutos**: no los salta; avanza uno por frame conservando el excedente.
- **Cobro o cierre del restaurante al cargar**: `RestaurantOperatingManager` no escucha el reloj y `OnNewDay`/`OnMealIntervalChanged` no se disparan en `Start`.
- **Tick inicial duplicando el tick normal**: el primer `Update` llega al menos `realSecondsPerGameMinute` (0.83 s) después.

---

## 5. Pruebas

No ejecutadas (restricción explícita de no ejecutar Unity). Compilación y suites EditMode (`VDC_QA_NOCHE_INTERIOR`, `DayNightLightingEditModeTests`, `UatP0RegressionTests`) quedan pendientes de verificación en Unity. La corrección H1 es de compilación directa (solo C# dentro del mismo método) y no cambia firmas ni serialización.

---

## 6. Pendientes fuera de alcance

- H2 y H3 en `Assets/_Projet/Scripts/Environment/DayNightVisualController.cs` (no editable en esta tarea).
- H4 en `Assets/_Projet/Scripts/Core/Editor/QaNocheInteriorEditModeTests.cs` (prueba del agente QA; requiere Unity para certificarse).
- Validación visual en móvil/PC del ciclo completo `05:00 → 08:30 → 18:00 → 20:30 → 23:30`.

**Conclusión**: las 3 correcciones del informe QA son reales y correctas en su objetivo (transiciones exactas, llama estable, sincronización inicial). Se corrigió una regresión colateral del fix 2 en `TimedLightProp` (H1). Los hallazgos H2/H3 son duplicaciones/estados obsoletos de bajo impacto visual cuyas causas están en `DayNightVisualController`, fuera del conjunto editable de esta tarea. R10 se cumple en todos los caminos revisados.
