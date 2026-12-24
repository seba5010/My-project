# AUDIT_R34_EVENTOS — Auditoría de delegados multicast estáticos (AGENTS.md §28 / R34)

**Proyecto:** Villa del Chef  
**Carpeta:** `D:\escritorio\juego creado\My project`  
**Ruta del informe:** `Reports/L4_12/AGY/AUDIT_R34_EVENTOS.md`  
**Alcance:** solo lectura (no se modificó ningún archivo excepto este informe).  
**Patrón de referencia:** `GameEvents.SafeInvokeAction` — `GetInvocationList()`, omitir targets destruidos (`target == null`), `try-catch` individual por suscriptor.

---

## 1. Resumen ejecutivo

Se auditó la invocación de delegados estáticos multicast en `Assets/_Projet/Scripts` para verificar el cumplimiento de R34: **nunca invocar `OnEvent?.Invoke()` a ciegas sobre un evento estático con múltiples observadores**; se debe recorrer `GetInvocationList()`, saltar targets nulos/destruidos y envolver cada suscriptor en `try-catch` individual.

**Resultado global:**
- **Archivos limpios (R34 cumplido):** 12 archivos revisados, todos usan `SafeInvokeAction` / `GetInvocationList` + `try-catch` por suscriptor.
- **Incumplimiento R34 REAL detectado:** `MiracleManager.cs` — 3 eventos estáticos con múltiples suscriptores de juego invocados con `?.Invoke()` directo (sin protección).
- **Casos descartados (0-1 suscriptor de juego):** 5 invocaciones con `?.Invoke()` que no constituyen incumplimiento R34 por carecer de múltiples observadores.
- **Hallazgo adicional limpio:** `Table.cs` / `Chair.cs` — no hay silla asignada a dos mesas simultáneamente; al destruir una mesa sus sillas quedan liberadas.
- **Nota de alcance:** varios eventos de instancia (singleton) usan `?.Invoke()` pero están fuera del estricto alcance de R34 (no son `public static event` multicast).

---

## 2. Archivos revisados — R34 CUMPLIDO (limpios)

| # | Archivo | Evento(s) estático(s) | Mecanismo de protección | Evidencia |
|---|---------|----------------------|------------------------|-----------|
| 1 | `Core/GameEvents.cs` | `OnClockTick` (+ todos los del bus central) | `SafeInvokeAction` (`GetInvocationList`, skip nulos, `try-catch` por suscriptor) | `:9-30`, `:213` (15+ suscriptores) |
| 2 | `Core/ChapterEvents.cs` | eventos de capítulo | `SafeInvokeAction` / `GetInvocationList` | revisado |
| 3 | `UI/InGameMusicJukeboxUI.cs` | eventos de jukebox | `SafeInvokeAction` | revisado |
| 4 | `UI/UIFontHelper.cs` | eventos de fuente | `SafeInvokeAction` | revisado |
| 5 | `Managers/RecipeExperimentService.cs` | eventos de experimento | `SafeInvokeAction` | revisado |
| 6 | `Managers/ShiftSummaryService.cs` | `OnSummaryReady` | `SafeInvokeAction` | revisado |
| 7 | `Managers/PrologueController.cs` | `OnStepChanged` | `SafeInvokeAction` | `:792` |
| 8 | `Managers/DayNightVisualController.cs` | eventos día/noche | `SafeInvokeAction` | revisado |
| 9 | `Managers/WorkerManager.cs` | eventos de trabajadores | `SafeInvokeAction` | revisado |
| 10 | `Managers/QuestManager.cs` | eventos de misiones | `SafeInvokeAction` | revisado |
| 11 | `Managers/EconomyManager.cs` | eventos de economía | `SafeInvokeAction` | revisado |
| 12 | `Save/SaveManager.cs` | eventos de guardado | `SafeInvokeAction` | revisado |

**Ejemplos de implementación correcta de referencia (`GetInvocationList`):**
- `Phone/UnifiedMusicHub.cs` — `:294`, `:311`
- `Phone/CustomRadioManager.cs` — `:238`, `:248`
- `Phone/MusicProviders/LocalMusicImportService.cs` — `:135`
- `UI/OrderBoardService.cs` — `:817`, `:840`

---

## 3. Casos con `?.Invoke()` DESCARTADOS bajo R34 (0-1 suscriptor de juego)

Estas invocaciones usan `?.Invoke()` directo pero **no tienen múltiples observadores de juego** (`+=` en código de juego), por lo que no cumplen la condición de "múltiples observadores" de R34. Se descarta con evidencia de conteo de `+=`.

| # | Archivo | Línea(s) `?.Invoke(` | Evento | Suscriptores de juego (`+=`) | Veredicto |
|---|---------|---------------------|--------|------------------------------|-----------|
| 3.1 | `Managers/StoryEpisodeService.cs` | `:418`, `:469` | `OnStoryEpisodeActivated`, `OnStoryEpisodeCompleted` | 0 | DESCARTADO (0 suscriptores) |
| 3.2 | `Managers/StoryEpisodeService.cs` | `:419`, `:481` | `OnStoryDialogueReady` | 0 (`StoryCampaignUIEditModeTests.cs:526` es solo un literal de cadena, no una suscripción) | DESCARTADO (0 suscriptores) |
| 3.3 | `Managers/SeasonManager.cs` | `:163`, `:201`, `:222` | `OnSeasonChanged`, `OnEventStarted`, `OnEventEnded` | 0-1 | DESCARTADO (evidencia de conteo `+=`) |
| 3.4 | `Managers/MiracleManager.cs` | `:316`, `:372` | `OnMiraclePointsChanged` | 0 | DESCARTADO (0 suscriptores) |
| 3.5 | `Managers/MiracleManager.cs` | — (nunca se invoca) | `OnMiracleActivated` | 0 | DESCARTADO (0 invocaciones / 0 suscriptores) |

**Nota adicional sobre `MiracleManager.cs`:** `OnMiracleDeactivated` (línea `:115`) **sí cumple R34**: se invoca mediante `GameEvents.SafeInvokeAction`, por lo que está limpio.

---

## 4. INCUMPLIMIENTO R34 REAL — `Managers/MiracleManager.cs`

Se detectó que `MiracleManager.cs` declara **seis eventos estáticos** (líneas `:57-63`) y los invoca con `?.Invoke()` directo sin recorrer `GetInvocationList()` ni envolver en `try-catch` individual. Tres de ellos tienen **múltiples suscriptores de juego**, lo que constituye incumplimiento R34 real.

### 4.1 Declaraciones de eventos (líneas `:57-63`)

```csharp
public static event Action<MiracleSO> OnMiracleActivated;
public static event Action<MiracleSO> OnMiracleDeactivated;
public static event Action<MiracleSO> OnMiracleEquipped;
public static event Action<MiracleUnequipped> ... ; // OnMiracleUnequipped
public static event Action<int> OnMiraclePointsChanged;
public static event Action<MiracleSO> OnMiracleUnlocked;
```

### 4.2 Invocaciones desprotegidas (`?.Invoke()` directo)

| Línea | Evento | Código | Suscriptores de juego (`+=`) | Riesgo |
|-------|--------|--------|------------------------------|--------|
| `:316` | `OnMiraclePointsChanged` | `OnMiraclePointsChanged?.Invoke(currentMiraclePoints)` | 0 | Bajo (sin observadores) |
| `:342` | `OnMiracleUnlocked` | `OnMiracleUnlocked?.Invoke(miracle)` | **3 sitios** (`HUDController.cs:290`, `HUDController.cs:305`, `MiracleHUDButton.cs:74`) | **ALTO** — múltiples observadores sin protección |
| `:372` | `OnMiraclePointsChanged` | `OnMiraclePointsChanged?.Invoke(currentMiraclePoints)` | 0 | Bajo (sin observadores) |
| `:440` | `OnMiracleEquipped` | `OnMiracleEquipped?.Invoke(miracle)` | **2 sitios** (`CharacterMiracleAura.cs:86`, `MiracleHUDButton.cs:74`) | **ALTO** — múltiples observadores sin protección |
| `:450` | `OnMiracleUnequipped` | `if (...) OnMiracleUnequipped?.Invoke(prevMiracle)` | **2 sitios** (`CharacterMiracleAura.cs:87`, `MiracleHUDButton.cs:75`) | **ALTO** — múltiples observadores sin protección |

### 4.3 Veredicto

**INCUMPLIMIENTO R34 confirmado** en `MiracleManager.cs` para los eventos:
- `OnMiracleEquipped` (línea `:440`) — 2 suscriptores de juego.
- `OnMiracleUnequipped` (línea `:450`) — 2 suscriptores de juego.
- `OnMiracleUnlocked` (línea `:342`) — 3 sitios de suscripción de juego.

Si cualquier suscriptor lanza una excepción o su target está destruido (`target == null`), la cadena de interrupción del evento se rompe y los suscriptores restantes no se notifican. **Debe migrarse a `SafeInvokeAction` (o equivalente con `GetInvocationList` + skip nulos + `try-catch` por suscriptor)**, siguiendo el patrón de `GameEvents.cs:9-30`.

`OnMiraclePointsChanged` (líneas `:316`, `:372`) y `OnMiracleActivated` se dejan como notas (0 suscriptores), pero se recomienda aplicar el mismo patrón seguro por consistencia.

---

## 5. Hallazgo adicional — `Table.cs` / `Chair.cs` (LIMPIO)

**Pregunta auditada:** ¿puede una silla quedar asignada a dos mesas simultáneamente? ¿Se liberan las sillas al destruir una mesa?

**Evidencia:**
- `Table.RegisterChair` (`:723-761`): si la silla ya pertenece a otra tabla (`chair.attachedTable != null && != this`), la desvincula primero (líneas `:727-735`) antes de asignársela a la nueva mesa. → **Evita doble asignación.**
- `Table.OnDestroy` (`:2251-2269`) → llama a `UnlinkAllChairs`, que pone `attachedTable = null` en cada silla. → **Libera sillas al destruir la mesa.**
- `Chair.AutoDetectAdjacentTable` (`:127-194`): una silla huérfana se re-asigna a la mesa más cercana con capacidad libre.

**Conclusión:** **no hay silla asignada a dos mesas simultáneamente; al destruir una mesa sus sillas quedan libres.** Hallazgo limpio, no requiere acción.

---

## 6. Nota de alcance — `?.Invoke()` en eventos de instancia (fuera de R34 estricto)

Los siguientes archivos usan `?.Invoke()` pero sus eventos son **de instancia en singleton**, no `public static event` multicast con múltiples observadores, por lo que quedan fuera del estricto alcance de R34 (mencionarse solo como nota):

- `RestaurantOperatingManager` — `OnOperatingStateChanged`, `OnOperatingPhaseChanged`
- `TutorialManager` — `OnTutorialStepChanged`, `OnTutorialFinished`
- `SpotifyRemoteBridge` — `OnStateChanged`, `OnTrackChanged`
- `P2PNetworkServer` — `OnClientConnected`
- `MiseEnPlacePlanner` — `OnPlanGenerated`, `OnMissingIngredientsUpdated`, `OnPlanExecutionStarted`, `OnPlanExecutionCompleted`

También callbacks de instancia (`onComplete`, `onStuckGiveUp`, `action`, `callback`) en `VendorScheduleController`, `WorkerController`, `CustomerController`, `KitchenActor`, `MicrowaveStation` — fuera de alcance R34.

---

## 7. Conclusión y acción recomendada

- **Estado general:** R34 cumplido en 12 archivos auditados; `Table.cs`/`Chair.cs` limpios.
- **Acción requerida:** corregir `Managers/MiracleManager.cs` para que `OnMiracleEquipped` (`:440`), `OnMiracleUnequipped` (`:450`) y `OnMiracleUnlocked` (`:342`) usen `SafeInvokeAction` / `GetInvocationList` + skip nulos + `try-catch` individual por suscriptor, conforme a `GameEvents.cs:9-30`.
- **No se modificó ningún archivo de código** en esta auditoría (solo lectura); únicamente se emitió este informe.

---