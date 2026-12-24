# REV_GUARDAR_HUERTO — Informe de revisión cruzada de guardado/carga

**Proyecto:** Villa del Chef (`D:\escritorio\juego creado\My project`)  
**Ámbito:** Solo lectura + reporte. No se modificó ningún archivo. No se ejecutó Unity. No se usó git.  
**Archivos revisados:**
- `Assets/_Projet/Scripts/Managers/RestaurantOperatingManager.cs`
- `Assets/_Projet/Scripts/Managers/ExpansionManager.cs`
- `Assets/_Projet/Scripts/Managers/WorldClockManager.cs`
- `Assets/_Projet/Scripts/Managers/FarmingManager.cs`
- `Assets/_Projet/Scripts/Farming/CropPlot.cs`

---

## Metodología

Se leyó cada archivo objetivo y se verificó:
1. Existencia y firma exacta de cada método mencionado.
2. Líneas reales donde se declaran y se invocan.
3. Flujos de suscripción a `SaveManager.OnLoadGame` (alta/baja, protección contra doble suscripción).
4. Secuencia de inicialización en `Awake` / `OnEnable` / `Start`.
5. Comportamiento de bloqueo/desbloqueo de zonas de expansión al cargar.

Para cada hallazgo se cita: **archivo**, **línea real**, **nombre del método exacto**, y veredicto **REAL** (confirmado en código) o **DESCARTADO** (no se cumple, con razón).

---

## (a) RestaurantOperatingManager — RestoreFromSave, BindSaveManager, UnbindSaveManager

**Veredicto: REAL**

| Método | Archivo | Líneas | Observación |
|--------|---------|--------|-------------|
| `BindSaveManager()` | `RestaurantOperatingManager.cs` | 79-89 | Obtiene `SaveManager.ExistingInstance ?? SaveManager.Instance`; si `boundSaveManager == save` retorna (evita doble suscripción); llama `UnbindSaveManager()` antes de reasignar; suscribe `boundSaveManager.OnLoadGame += HandleSaveLoaded`. |
| `UnbindSaveManager()` | `RestaurantOperatingManager.cs` | 91-98 | Si `boundSaveManager != null`, hace `-= HandleSaveLoaded` y pone `boundSaveManager = null`. |
| `RestoreFromSave(SaveData data)` | `RestaurantOperatingManager.cs` | 112-132 | **Público**. Restaura `isOpen`, `closingElapsed`, `exitsRequested`, `serviceCloseCompleted`, `awaitingWaitingDinersRestore`, `State`. Maneja `data == null`. |
| `HandleSaveLoaded(SaveData data)` | `RestaurantOperatingManager.cs` | 100-103 | Invoca `RestoreFromSave(data)`. Suscrito a `OnLoadGame` vía `BindSaveManager()`. |
| `Start()` | `RestaurantOperatingManager.cs` | 105-110 | Llama `BindSaveManager()` y luego `RestoreFromSave(data)` con `data` del save manager. |
| `OnEnable()` / `OnDisable()` / `OnDestroy()` | `RestaurantOperatingManager.cs` | 57-77 | `OnEnable` (línea 63) → `BindSaveManager()`; `OnDisable` (línea 70) y `OnDestroy` (línea 75) → `UnbindSaveManager()`. |

**Razón:** Los tres métodos existen con las firmas esperadas, están conectados al ciclo de vida (`OnEnable`/`OnDisable`/`Start`/`OnDestroy`) y `BindSaveManager` protege contra doble suscripción (`if (boundSaveManager == save) return;` + `UnbindSaveManager()` previo).

---

## (b) ExpansionManager — suscripción a OnLoadGame y ApplyInitialLockState al inicio de LoadFromSaveData

**Veredicto: REAL**

| Método | Archivo | Líneas | Observación |
|--------|---------|--------|-------------|
| `BindSaveManager()` | `ExpansionManager.cs` | 58-68 | Suscribe `boundSaveManager.OnLoadGame += HandleSaveLoaded` con guarda `if (boundSaveManager == save) return;` y `UnbindSaveManager()` previo. Sin doble suscripción. |
| `HandleSaveLoaded(SaveData data)` | `ExpansionManager.cs` | 79-82 | Invoca `LoadFromSaveData(data)`. |
| `Start()` | `ExpansionManager.cs` | 84-89 | Ejecuta `BindSaveManager(); ApplyInitialLockState(); SyncWithSaveData();` en ese orden. |
| `ApplyInitialLockState()` | `ExpansionManager.cs` | 100-112 | Bloquea por defecto todas las zonas de `allExpansions` mediante `GridManager.Instance.LockZoneArea(...)`. |
| `LoadFromSaveData(SaveData data)` | `ExpansionManager.cs` | 280-300 | Línea 282: `if (data == null || data.unlockedExpansions == null) return;`. Línea 284: `unlockedIDs.Clear();`. Línea 285: **`ApplyInitialLockState();`** (al inicio del cuerpo, tras el guard). Líneas 286-297: recorre `data.unlockedExpansions` y llama `ApplyExpansion(exp, isPurchase: false)` para **desbloquear** solo las compradas; si un `id` no se encuentra en `allExpansions` pero no está vacío, lo añade a `unlockedIDs` (líneas 293-296). |
| `SyncWithSaveData()` | `ExpansionManager.cs` | 326-332 | Llama `LoadFromSaveData(SaveManager.Instance.CurrentSave)` si hay save actual. |

**Razón:** `ExpansionManager` se suscribe a `OnLoadGame` (línea 66) y `LoadFromSaveData` llama a `ApplyInitialLockState()` al inicio de su cuerpo (línea 285), tras limpiar `unlockedIDs`. El flujo bloquea todas las zonas y luego desbloquea únicamente las compradas, por lo que:
- Las expansiones ya compradas **no quedan bloqueadas** al final (se desbloquean en el mismo recorrido).
- Si la lista está vacía (`Count == 0`) se ejecuta `ApplyInitialLockState` y no hay nada que desbloquear: la grilla queda bloqueada correctamente (nada comprado = todo bloqueado), no queda grilla bloqueada indebidamente.
- Si la lista es `null` retorna temprano (línea 282); `SaveData` inicializa `unlockedExpansions = new List<string>()` (`SaveData.cs` línea 571), por lo que el caso `null` es defensivo y no deja estado inconsistente.

---

## (c) WorldClockManager — BindSaveManager en OnEnable y Start (sin doble suscripción)

**Veredicto: REAL**

| Método | Archivo | Líneas | Observación |
|--------|---------|--------|-------------|
| `OnEnable()` | `WorldClockManager.cs` | 80-86 | Línea 84: `BindSaveManager();` (dentro de `if (Instance == this)`). |
| `Start()` | `WorldClockManager.cs` | 107-112 | Línea 109: `BindSaveManager();` (antes de `ReloadFromSave()`). |
| `BindSaveManager()` | `WorldClockManager.cs` | 114-121 | Línea 116: `if (save == boundSaveManager) return;` (evita doble suscripción). Línea 118: desvincula el anterior si existe. Línea 120: `+= HandleSaveLoaded`. |
| `HandleSaveLoaded(SaveData _)` | `WorldClockManager.cs` | 123-126 | Invoca `ReloadFromSave()`. |
| `OnDisable()` / `OnDestroy()` | `WorldClockManager.cs` | 88-105 | Ambos desvinculan `OnLoadGame -= HandleSaveLoaded` y ponen `boundSaveManager = null`. |

**Razón:** `BindSaveManager()` se invoca tanto en `OnEnable` (línea 84) como en `Start` (línea 109), y la implementación del método (líneas 114-121) impide una doble suscripción mediante la comparación `save == boundSaveManager` y la desvinculación previa del gestor anterior.

---

## (d) FarmingManager — tickCoroutine, hasStarted, StartTickRoutine (no dos corrutinas a la vez)

**Veredicto: REAL**

| Elemento | Archivo | Líneas | Observación |
|----------|---------|--------|-------------|
| `tickCoroutine` | `FarmingManager.cs` | 22 | `private Coroutine tickCoroutine;` |
| `hasStarted` | `FarmingManager.cs` | 23 | `private bool hasStarted;` |
| `StartTickRoutine()` | `FarmingManager.cs` | 75-81 | Línea 77: `if (tickCoroutine == null)` antes de `StartCoroutine(CentralizedFarmingTickRoutine());`. Evita iniciar dos corrutinas simultáneas. |
| `Start()` | `FarmingManager.cs` | 54-73 | Línea 56: `hasStarted = true;`. Línea 72: `StartTickRoutine();`. |
| `OnEnable()` | `FarmingManager.cs` | 37-43 | Línea 39: `if (hasStarted) { StartTickRoutine(); }`. |
| `OnDisable()` | `FarmingManager.cs` | 45-52 | Detiene `tickCoroutine` (`StopCoroutine`) y lo pone a `null`. |

**Razón:** `StartTickRoutine` tiene la guarda `if (tickCoroutine == null)` (línea 77), por lo que no es posible que coexistan dos corrutinas de tick a la vez. `tickCoroutine` y `hasStarted` están declarados (líneas 22-23) y usados coherentemente en `Start`, `OnEnable` y `OnDisable`.

---

## (e) CropPlot — IsHuertoUnlocked

**Veredicto: REAL**

| Elemento | Archivo | Líneas | Observación |
|----------|---------|--------|-------------|
| `HuertoExpansionId` | `CropPlot.cs` | 28 | `private const string HuertoExpansionId = "exp_crops";` |
| `IsHuertoUnlocked()` | `CropPlot.cs` | 30-48 | `private static bool IsHuertoUnlocked()`. Usa `ExpansionManager.Instance` y `expManager.IsExpansionUnlocked(HuertoExpansionId)` (líneas 32-36). Fallback a `SaveManager.ExistingInstance` / `save.unlockedExpansions` (líneas 38-44). Retorna `true` si no hay gestores activos (línea 47, para pruebas unitarias aisladas). |
| Uso en `InteractionPrompt` | `CropPlot.cs` | 24 | `!IsHuertoUnlocked() ? "Huerto bloqueado" : ...` |
| Uso en `CanInteract` | `CropPlot.cs` | 25 | `public bool CanInteract => IsHuertoUnlocked();` |

**Razón:** El método `IsHuertoUnlocked()` existe exactamente con ese nombre (línea 30), es `private static`, y contiene la lógica de desbloqueo del huerto vía `ExpansionManager` con fallback al `SaveData`. Es consultado por `InteractionPrompt` y `CanInteract` para permitir/denegar la interacción con la parcela.

---

## Conclusión

Cinco de cinco puntos revisados están **REAL** (confirmados en código fuente). No se encontró ningún falso positivo entre los puntos (a)-(e). Todos los métodos citados existen con las firmas, líneas y flujos de llamada descritos; las protecciones contra doble suscripción y doble corrutina están presentes; y `LoadFromSaveData` de `ExpansionManager` llama a `ApplyInitialLockState()` al inicio de su cuerpo, desbloqueando después solo las expansiones compradas.

**Archivo del reporte:** `Reports/L4_12/AGY/REV_GUARDAR_HUERTO.md` (este documento).  
**Archivos modificados:** ninguno (solo lectura).
