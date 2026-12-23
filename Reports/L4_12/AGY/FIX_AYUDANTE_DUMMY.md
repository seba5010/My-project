# Fix H10/H13 — Ayudante dummy (Worker_Tomas) y `workerBlockReasons`

- **Fecha**: 2026-12-21
- **Alcance**: solo H10 y H13 de `Reports/L4_12/AGY/AUDIT_AYUDANTE.md`.
- **Sin Unity ejecutada**. Sin compilación/tests en runtime.
- **Sin tocar**: `WorkerController.cs`, `CustomerManager.cs`, `StaffMenuUI.cs`, escenas `.unity`, arte/assets, ni operaciones git.

## H10 — Worker_Tomas (dummy/mono) podía convivir con el ayudante real

**Causa (confirmada en código):**
- `RestaurantBootstrap.EnsurePlayerAvatarAndHelper()` buscaba el dummy con `GameObject.Find("Worker_Tomas")` / `"Worker_Helper"`.
- `GameObject.Find` no encuentra objetos inactivos; `Worker_Tomas` está inactivo en `02_Restaurant.unity`, por lo que el bloque de sanidad no lo encontraba.
- Además la lógica era inversa: si había ayudante contratado hacía `SetActive(true)` sobre el objeto de escena (dummy) y lo reposicionaba, pudiendo convivir con el ayudante real instanciado por `ApplyHelperToRestaurant`.
- Esto violaba la regla 4.5 de `AGENTS.md`: nunca instanciar/mostrar dummy dentro del restaurante; si no hay ayudante contratado no debe quedar NPC en cocina.

**Corrección aplicada (`RestaurantBootstrap.cs`, único archivo de runtime tocado):**
- Se reemplazó el bloque por `DisableRestaurantSceneDummyWorkers()`.
- Nuevo método público estático `DisableRestaurantSceneDummyWorkers()` + helper interno `DisableSceneWorkerByNameIfDummy(string)`.
- La búsqueda usa `Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)`, por lo que detecta también objetos inactivos (no requiere tocar la escena).
- Siempre desactiva `Worker_Tomas` dummy de escena.
- Para `Worker_Helper` solo desactiva si **no** es un `WorkerController` real gestionado por `WorkerManager.activeWorkers` (evita apagar el ayudante real spawneado por `WorkerManager.SpawnWorker`).
- No se borra ni modifica el sprite/asset de Tomás (`worker_tomas` / `npc_tomas` / `worker_helper` quedan reservados).
- No se activa ningún dummy cuando hay ayudante contratado.

## H13 — `workerBlockReasons` se serializaba pero nunca se escribía

**Diagnóstico:**
- El campo existe en `SaveData` (`workerId -> WorkerBlockReason (int)`) y se serializa/migra, pero nadie lo escribía.
- El punto de reporte en runtime es `WorkerController.ReportBlockReason()` (`currentBlockReason/currentBlockContext`), pero `WorkerController.cs` está prohibido por alcance de otros agentes.
- Había un lugar natural fuera de `WorkerController`: el hook de guardado `SaveManager.OnSaveGame` (mismo patrón ya usado por `CharacterAffinityService`).

**Corrección aplicada (`WorkerManager.cs`, único otro archivo de runtime tocado):**
- `WorkerManager` ahora se suscribe a `SaveManager.OnSaveGame` en `Awake` y se desuscribe en `OnDestroy` (simétrico con `OnLoadGame`).
- Nuevo método público estático `SyncWorkerBlockReasonsToSave(SaveData data, IList<WorkerController> workers)`.
- En guardado se limpia y reconstruye `data.workerBlockReasons` con el `currentBlockReason` actual de cada worker activo que tenga `workerData.workerID` válido.
- No se inventa lógica de gameplay ni de detección de bloqueo: solo se persiste el estado ya reportado por `WorkerController`.
- No se modifica el esquema de `SaveData` (solo persiste el `int` de razón que ya soporta el schema).

**Límite documentado (sin inventar lógica):**
- No se persiste `context` porque el schema actual (`Dictionary<string,int>`) no lo contempla.
- La escritura ocurre en el momento de guardado (hook natural). El reporte en tiempo real sigue siendo responsabilidad de `WorkerController.ReportBlockReason()` (archivo no tocado).

## Tests EditMode añadidos

Archivo: `Assets/_Projet/Scripts/Core/Editor/WorkerManagerDummyAndBlockReasonTests.cs`

- `DisableSceneWorkerByNameIfDummy_DisablesActiveWorkerTomasDummy`
- `DisableSceneWorkerByNameIfDummy_KeepsInactiveWorkerTomasInactive`
- `DisableSceneWorkerByNameIfDummy_DoesNotDisableManagedWorkerHelper`
- `DisableRestaurantSceneDummyWorkers_DisablesTomasAndUnmanagedHelper`
- `SyncWorkerBlockReasonsToSave_WritesCurrentReasonByWorkerId`
- `SyncWorkerBlockReasonsToSave_ClearsStaleEntriesAndHandlesNullWorkers`
- `SyncWorkerBlockReasonsToSave_IgnoresWorkersWithoutValidId`

Notas de tests: miembros públicos, variables locales declaradas explícitamente antes de uso, limpieza con `DestroyImmediate`.

## Archivos modificados/creados

- Modificado: `Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs` (H10)
- Modificado: `Assets/_Projet/Scripts/Managers/WorkerManager.cs` (H13)
- Creado: `Assets/_Projet/Scripts/Core/Editor/WorkerManagerDummyAndBlockReasonTests.cs`
- Creado: `Reports/L4_12/AGY/FIX_AYUDANTE_DUMMY.md` (este informe)

## No realizado (por restricción)

- No se tocó `WorkerController.cs`, `CustomerManager.cs`, `StaffMenuUI.cs`.
- No se ejecutó Unity ni se compilaron tests.
- No se modificó `02_Restaurant.unity` ni assets de arte.
- No se realizaron operaciones git.
