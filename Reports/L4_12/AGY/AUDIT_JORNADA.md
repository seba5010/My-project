# AUDIT_JORNADA — Villa del Chef

**Tarea:** auditoría de código en modo **SOLO LECTURA**. No se editó ningún archivo. Sin git, sin cambios a SaveData, fórmulas ni arte.
**Objetivo:** verificar integridad de la "jornada" (apertura/cierre de restaurante, transición de día, persistencia de dinero/hora/día, duplicación de eventos del reloj y clientes al cerrar).
**Reporte:** `Reports/L4_12/AGY/AUDIT_JORNADA.md`
**Estado:** borrador final — pendiente de revisión del autor.

---

## 1. Alcance y archivos auditados

| Archivo | Rol en la auditoría |
|---|---|
| `Assets/_Projet/Scripts/Managers/RestaurantOperatingManager.cs` | Apertura/cierre, `PersistState()`, `SaveGame()` al cerrar |
| `Assets/_Projet/Scripts/Managers/CustomerManager.cs` | Spawn de clientes, `CanAdmitCustomers()`, despawn al cerrar/salir, `SaveGame()` por cliente atendido |
| `Assets/_Projet/Scripts/Managers/WorldClockManager.cs` | Reloj, avance de día, `TriggerClockTick`/`TriggerNewDay`, `SyncToSave()` |
| `Assets/_Projet/Scripts/Managers/SaveManager.cs` | `SaveGame()` atómico, `MarkDirty()`/`RequestSaveSoon()` (debounce 1.5 s), `FinishSession()`/`OnApplicationQuit()` |
| `Assets/_Projet/Scripts/Save/SaveData.cs` | Campos `coins`, `restaurantOpen`, `currentDay`, `gameDay`, `gameTimeMinutes` |
| `Assets/_Projet/Scripts/Core/GameEvents.cs` | `SafeInvoke` (R34): `GetInvocationList()`, salto de `target == null`, try-catch por listener |
| `Assets/_Projet/Scripts/Managers/DayStatsTracker.cs` | Historial de 7 días en PlayerPrefs (no toca SaveData) |
| `Assets/_Projet/Scripts/NPC/RestaurantExitDoorTrigger.cs` | Liberación de clientes al salir a la ciudad |

---

## 2. Hallazgos verificados (falsos positivos descartados)

Cada uno se verificó contra el código antes de descartarlo.

### FP-1 — "El dinero no se guarda al cerrar / al cambiar de día" — DESCARTADO
**Evidencia:**
- `CloseRestaurant()` → `SetOperatingPhase()` → cuando cambia la admisión (`isOpen`), llama `PersistState()` (`RestaurantOperatingManager.cs:209`), que escribe `SaveData.restaurantOpen = isOpen` y ejecuta `SaveGame()` (`:216-224`).
- Si hay clientes activos, el cierre va a fase `Closing` y al vaciarse `CompleteCloseIfEmpty()` ejecuta `PersistState()` de nuevo (`:150-168`).
- `SaveGame()` serializa `SaveData` completo, incluido `coins` (`SaveData.cs:275` = `InitialWorkingCapital`).
- `HandleCustomerServed()` llama `SaveGame()` tras cada cliente atendido (`CustomerManager.cs:431, 435`), con el cobro ya aplicado.
- `restaurantOpen` se restaura al arrancar (`RestaurantOperatingManager.cs:74`: `isOpen = SaveData.restaurantOpen`).
- Salida de la aplicación: `OnApplicationQuit()` → `FinishSession()` → `SaveLifecycleSnapshot()` → `SaveGame()` (`SaveManager.cs:499-511`).

**Veredicto:** dinero y estado de abierto/cerrado persisten correctamente al cierre y al cambio de día. No hay pérdida de dinero al cerrar jornada.

### FP-2 — "Clientes sentados para siempre al cerrar el restaurante" — DESCARTADO (comportamiento por diseño)
**Evidencia:**
- `CloseRestaurant()` con clientes activos pone fase `Closing` y no `Closed` (`RestaurantOperatingManager.cs:124`); el mensaje de registro dice: "Los comensales actuales completarán su ciclo".
- `HandleOperatingStateChanged(false)` y `HandleOperatingPhaseChanged(Closed)` solo hacen `TrimUnusedCharacterCache(force: true)`; **no despawan clientes activos** (`CustomerManager.cs:292-325`). Los clientes existentes terminan su ciclo normal (comen, pagan, se van).
- Limpieza explícita existe: `ReleaseAllActiveCustomersToPool()` (`CustomerManager.cs:335-394`) se invoca en `OnDestroy` (si no está quitando, `:414`) y al salir por la puerta de salida a la ciudad (`RestaurantExitDoorTrigger.cs:139`). Devuelve clientes al pool, cancela reservas de party y libera IDs de `CharacterCatalog`.

**Veredicto:** no hay abandono permanente; es diseño intencional (cierre ordenado, no despawn forzado). Se deja como nota de diseño (ver §3, OBS-4).

### FP-3 — "El día avanza dos veces por cambio de jornada" — DESCARTADO
**Evidencia:**
- `AdvanceGameMinute()` (`WorldClockManager.cs:108-122`) solo incrementa `currentDay` al cruzar `1440` minutos (`:113-114`) y lanza **un solo** `GameEvents.TriggerNewDay(currentDay)` (`:117`) por cambio de día.
- `TriggerNewDay` se lanza una única vez por minuto de cambio, no por frame ni por escena.
- Suscriptores de `OnNewDay` en producción: solo `QuestManager.cs` (par suscribir/desuscribir correcto; los demás son tests). Sin duplicación obvia.

**Veredicto:** avance de día correcto, una sola vez por jornada.

### FP-4 — "OnClockTick se duplica al cambiar de escena (02_Restaurant ↔ 05_Vicuna ↔ 04_ShopInterior)" — DESCARTADO
**Evidencia:**
- `WorldClockManager` es singleton con `DontDestroyOnLoad` en `Awake()` (`:64-75`); si ya existe una instancia, `Destroy(gameObject)` (`:73`), por lo que no sobreviven duplicados.
- `Start()` se ejecuta una sola vez en la vida del objeto (`:82-88`) y dispara `TriggerClockTick()` una vez en `:86`; `EvaluateInterval(suppressEvents: true)` evita eventos de franja al arranque.
- Los ticks recurrentes solo vienen de `AdvanceGameMinute()` (`:121`), uno por minuto de juego.

**Veredicto:** no hay re-disparo ni duplicación de ticks por cambio de escena.

### FP-5 — "Se admiten clientes con el restaurante cerrado" — DESCARTADO
**Evidencia:** `SpawnLoop()` y `CanAdmitCustomers()` chequean `IsOpen` antes de admitir (`CustomerManager.cs`); el cierre bloquea nuevas admisiones inmediatamente.

---

## 3. Observaciones reales (sin bloqueador de alta severidad)

### OBS-1 — `SaveGame()` síncrono y completo por cada cliente atendido (rendimiento en móvil)
**Archivo:línea:** `CustomerManager.cs:431` y `:435`
**Descripción:** `HandleCustomerServed()` ejecuta `SaveManager.Instance.SaveGame()` tras cada cliente satisfeito. `SaveGame()` es atómico (archivo tmp + validación + backup + `CommitTempSave`, `SaveManager.cs:1244-1367`). En móvil una escritura completa por servicio puede generar micro-hitches.
**Gravedad:** media (rendimiento) / baja (funcionalidad).
**Corrección sugerida:** diferir al mecanismo existente `MarkDirty()` + `RequestSaveSoon()` (debounce 1.5 s, `SaveManager.cs:97-119`, `TickSaveSoon()` en `:376-410`), reservando `SaveGame()` síncrono solo para casos críticos (ej. desbloqueo de ayudante en `:431`).

### OBS-2 — Doble `SaveGame()` al cerrar con clientes activos
**Archivo:línea:** `RestaurantOperatingManager.cs:209` y `:167`
**Descripción:** Al cerrar con clientes, `Open → Closing` ya dispara `PersistState()` → `SaveGame()` (`:209`, por cambio de admisión). Cuando se va el último cliente, `CompleteCloseIfEmpty()` ejecuta `PersistState()` → `SaveGame()` de nuevo (`:167`, protegido por `lastPersistFrame`). Es redundante pero inofensivo (guardado atómico, no hay corrupción).
**Gravedad:** baja.
**Corrección sugerida:** unificar: guardar solo al completar `Closing → Closed` (o confiar en `SaveLifecycleSnapshot()` al salir y en el guardado por cliente atendido).

### OBS-3 — `WorldClockManager.LoadClockFromSave()` marca el save sucio al arrancar
**Archivo:línea:** `WorldClockManager.cs:312-313`
**Descripción:** Al cargar, fuerza `save.worldClockInitialized = true` y llama `SyncToSave()`, que invoca `SaveManager.Instance.MarkDirty()` (`:346`), disparando un guardado diferido innecesario justo al iniciar la partida.
**Gravedad:** baja.
**Corrección sugerida:** evitar `MarkDirty()`/`SyncToSave()` en `LoadClockFromSave()` a menos que haya cambios reales; el reloj se persiste normalmente vía `AdvanceGameMinute()` y al salir.

### OBS-4 — No hay despawn forzado de clientes al cerrar (diseño, documentar)
**Archivo:línea:** `CustomerManager.cs:319-325`; `ReleaseAllActiveCustomersToPool()` en `:335`
**Descripción:** Al cierre los clientes activos permanecen en escena hasta terminar su ciclo; no se invoca `ReleaseAllActiveCustomersToPool()` en `HandleOperatingPhaseChanged(Closed)`. Si algún cliente se "atasca" (sin lógica de salida), permanecería sentado con el restaurante cerrado.
**Gravedad:** baja (por diseño; bajo riesgo).
**Corrección sugerida:** si se desea cierre inmediato, llamar `ReleaseAllActiveCustomersToPool()` en `HandleOperatingPhaseChanged(Closed)` tras permitir que los clientes en trámite paguen; o añadir un watchdog que fuerce salida de clientes atascados tras X minutos cerrado.

---

## 4. Conclusión

No se encontraron errores de alta severidad en la jornada:
- **Dinero:** se guarda al cerrar (`PersistState()` → `SaveGame()`), tras cada servicio y al salir de la aplicación.
- **Día/reloj:** avanza una vez por jornada (`1440` min), `OnNewDay` sin duplicación, `OnClockTick` no se duplica al cambiar escena (singleton `DontDestroyOnLoad`).
- **Clientes:** no se admiten con restaurante cerrado; al cerrar completan su ciclo y se liberan al salir de escena o al destruir el manager.

Cuatro observaciones de baja/mediana severidad (OBS-1 a OBS-4) se listan en §3 como mejoras opcionales, ninguna bloquea el cierre de jornada ni la persistencia.

---
**Metodología:** auditoría estática de lectura sobre `Assets/_Projet/Scripts/`. Cada hallazgo sospechado se verificó contra el código fuente antes de descartarlo (FP-1 a FP-5) o publicarlo como observación (OBS-1 a OBS-4). Sin modificaciones al repositorio.
