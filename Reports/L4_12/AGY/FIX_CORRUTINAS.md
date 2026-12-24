# FIX_CORRUTINAS — Villa del Chef

**Informe de verificación y corrección de corrutinas Unity (auditoría `AUDIT_CORRUTINAS.md`)**

- **Repositorio:** `D:\escritorio\juego creado\My project`
- **Informe auditado:** `Reports/L4_12/AGY/AUDIT_CORRUTINAS.md`
- **Alcance ejecutado:** verificación en código de los riesgos **a, b, c y d** y correcciones mínimas y seguras únicamente en los puntos confirmados como bug real.
- **Restricciones respetadas:** no se ejecutó Unity; no se tocaron `SaveManager.cs`, `QuestSO.cs`, `SaveData.cs`, fórmulas de precios/tiempos, arte, escenas, paquetes ni git (sin commit/push/reset/checkout/clean/stash/add). No se eliminó ningún archivo. No se añadieron bucles `while` sin cota.

---

## 1. Resumen ejecutivo

| Riesgo / Hallazgo | Veredicto | Acción |
|---|---|---|
| **a)** Corrutinas que sobreviven a `OnDisable`/`OnDestroy` (`CustomerController`, `CustomerPartyController`, `KitchenActor`, `MicrowaveStation`, `DayNightVisualController`, `CustomerManager`) | **Falso positivo en su mayoría** (semántica de corrutinas de Unity + verificación de call sites) | Sin cambios en `OnDisable`/`OnDestroy` de esos scripts |
| **b)** `CustomerController` — doble arranque de ciclo en `Setup` / `ResumeWaiting` / `AssignPartySeat` | **Confirmado** | Corregido con seguimiento y detención de corrutinas + limpieza en pool |
| **b)** `CustomerPartyController` — doble arranque de `PartyLifecycleRoutine` y rutina viva tras disolución | **Confirmado** (defensivo) | Corregido con campo `partyLifecycleRoutine` y detención previa |
| **b)** `KitchenActor` — reasignación de `routine` sin `StopCoroutine` | **Falso positivo** | Sin cambios |
| **b)** `MicrowaveStation` — arranques superpuestos de `WaitForProcessing` | **Falso positivo** | Sin cambios |
| **c)** `WaitForSeconds` en `NarrativeBubbleUI` y `NPCConversationDialogueUI` | **No es bug** (deben usar tiempo de juego) | Sin cambios |
| **d)** `Invoke`/`InvokeRepeating`/`CancelInvoke` | **Afirmación "0 coincidencias" inexacta**; uso aislado en runner QA | Sin cambios |

**Archivos modificados (solo 2):**
1. `Assets/_Projet/Scripts/Customers/CustomerController.cs`
2. `Assets/_Projet/Scripts/Customers/CustomerPartyController.cs`

---

## 2. Verificación por riesgo

### 2.1 Riesgo a) — supervivencia de corrutinas a `OnDisable`/`OnDestroy`

**Semántica de Unity aplicada:** las corrutinas de un `MonoBehaviour` se detienen automáticamente cuando el `GameObject` se desactiva (`SetActive(false)`) o se destruye (`Destroy`). Solo sobrevivirían si se deshabilita exclusivamente el componente (`enabled = false`) manteniendo el `GameObject` activo.

Se auditaron los call sites de los scripts señalados (`CustomerController`, `CustomerPartyController`, `KitchenActor`, `MicrowaveStation`, `DayNightVisualController`, `CustomerManager`) y el flujo de pool (`ObjectPoolManager`):

- **No se encontró ningún código que deshabilite únicamente el componente** manteniendo activo el `GameObject` para estos scripts. El pool desactiva el `GameObject` completo (`SetActive(false)`), lo que detiene automáticamente las corrutinas.
- **Clientes en pool:** `CustomerController` ya detenía corrutinas en `OnReturnToPool`/`DespawnCustomer`; se reforzó además `OnSpawnFromPool` (ver §3) para evitar arrastrar corrutinas de una vida anterior al reutilizar la instancia.
- **`KitchenActor.ReturnAfterDisable`:** se confirmó que arranca desde `OnDisable` de forma intencional, porque el actor se deshabilita mientras transporta un plato a `DeliveryCounter`. La corrutina está protegida con `this == null || isActiveAndEnabled || !suspendedCarriers.Contains(this)` y cubierta por la prueba existente `DespachoPersistenciaEditModeTests.DisableWithDish_KeepsOneSavedPortionUntilCounterReturn`. No se modificó.
- **`DayNightVisualController`:** `RefreshAfterSceneBootstrap` es de disparo único al inicio de escena; el `OnDisable` que solo desuscribe eventos de `GameEvents` no constituye bug real bajo la semántica de desactivación de `GameObject`. No se modificó.
- **`CustomerManager`:** `OnDestroy` ya detiene `restoreRoutine` y `spawnRoutine`. Su `OnDisable` no detiene corrutinas si solo se deshabilita el componente, pero no existe call site en producción que haga eso; se documenta como observación pendiente (fuera del alcance editado) en §5.
- **`CustomerPartyController`:** al no tener `OnDisable`/`OnDestroy`, su corrutina se detiene automáticamente al destruirse el `GameObject` (incluido el `Destroy(..., 3f/5f)` diferido, que destruye el objeto y con ello detiene la corrutina). No fue necesario añadir `OnDisable`/`OnDestroy`; sí se corrigió el doble arranque (riesgo b).

**Conclusión:** no se realizaron cambios por riesgo a).

### 2.2 Riesgo b) — reasignación / doble arranque sin detener la corrutina previa

#### Confirmado: `CustomerController.cs`
- `Setup(...)` (líneas ~1418-1498) iniciaba `CustomerLifecycleRoutine()` sin detener una corrutina previa del mismo cliente reutilizado.
- `ResumeWaiting(...)` (líneas ~1813-1848) iniciaba `WaitEatPayAndLeave(false)` sin detener la previa; la auditoría original cita `ResumeWaiting` y `Setup`.
- `AssignPartySeat(...)` (líneas ~1607-1608) iniciaba `PartySeatRoutine(chair)` sin detener la previa.
- Riesgo real: doble ciclo de comida/pago/salida sobre el mismo cliente (especialmente al reanudar partida o reutilizar instancias del pool).

**Corrección aplicada:**
- Se añadieron campos `Coroutine lifecycleRoutine`, `partySeatRoutine`, `waitEatPayRoutine`.
- Se añadió el helper `StopTrackedRoutines()` que detiene y nulifica las tres corrutinas rastreadas.
- `Setup(...)` llama a `StopTrackedRoutines()` al inicio y guarda `lifecycleRoutine = StartCoroutine(CustomerLifecycleRoutine())`.
- `AssignPartySeat(...)` llama a `StopTrackedRoutines()` antes de guardar `partySeatRoutine = StartCoroutine(PartySeatRoutine(chair))`.
- `ResumeWaiting(...)` llama a `StopTrackedRoutines()` y guarda `waitEatPayRoutine = StartCoroutine(WaitEatPayAndLeave(false))`.
- `OnSpawnFromPool()`, `OnReturnToPool()` y `DespawnCustomer()` ejecutan `StopAllCoroutines()` y nulifican los tres campos rastreados.
- **No se cambió ninguna firma de método público/internal** (las pruebas por reflexión sobre `WaitEatPayAndLeave` siguen siendo compatibles).

#### Confirmado: `CustomerPartyController.cs`
- `Setup(...)` (líneas ~137-139) iniciaba `PartyLifecycleRoutine()` sin control de una instancia previa.
- Al disolver o terminar el grupo, la rutina de ciclo podía seguir viva hasta la destrucción diferida del `GameObject`.

**Corrección aplicada:**
- Se añadió el campo `private Coroutine partyLifecycleRoutine`.
- `Setup(...)` detiene la corrutina previa (si existe) antes de iniciar y asignar la nueva.
- `NotifyMemberFinishedEating(...)` y `DisbandPartyAndLeave()` detienen y nulifican `partyLifecycleRoutine` antes de liberar reserva / desvincular miembros.

#### Falso positivo: `KitchenActor.cs`
- Los puntos donde se hace `routine = StartCoroutine(...)` (líneas ~174, 229, 278, 432, 508, 591, 619, 639, 657) están todos detrás de guardas de ocupado (`Begin`/`Available`/`IsBusy`) o de `RequestDeposit` con chequeo `IsBusy`.
- `FinishTask` y `CancelTask` detienen y limpian `routine`; `CancelTask` se invoca además desde `OnDisable`.
- No se encontró un camino que arranque dos corrutinas de tarea en paralelo para el mismo actor.
- **Sin cambios.**

#### Falso positivo: `MicrowaveStation.cs`
- `StartReheatingRoutine` / `StartDefrostRoutine` llaman a `adapter.RequestStart(...)`, que pasa por `KitchenActor.RequestAppliance(...)` → `target.Check(op, starting: true)` (exige `State == Idle`) y `Reserve(...)` (exige `TaskOwner == null`).
- Una segunda solicitud simultánea es rechazada antes de iniciar la corrutina en el mismo `GameObject`; al desactivarse/destruirse el `GameObject` la corrutina se detiene automáticamente.
- **Sin cambios.**

### 2.3 Riesgo c) — `WaitForSeconds` en UI

- **`NarrativeBubbleUI.cs`** (`ProcessQueue`, `new WaitForSeconds(0.15f)`): es la pausa entre mensajes de burbujas narrativas del mundo. Debe congelarse con la pausa del juego (`Time.timeScale = 0`); cambiarla a `WaitForSecondsRealtime` haría que el diálogo avance mientras el jugador está en pausa, de forma incoherente con el resto del juego.
- **`NPCConversationDialogueUI.cs`** (`TypewriterRoutine`, `WaitForSeconds(0.04f)` y `WaitForSeconds(0.012f)`): el efecto máquina de escribir del diálogo modal también debe detenerse en pausa.
- **Decisión:** conservar `WaitForSeconds` en ambos scripts. **Sin cambios** (no son bugs reales; la propuesta de la auditoría no se aplicó por incoherencia de diseño).

### 2.4 Riesgo d) — `Invoke` / `InvokeRepeating` / `CancelInvoke`

- La afirmación de la auditoría de "0 coincidencias" es **inexacta**: existe al menos un uso en `Assets/_Projet/Scripts/Validation/TestVicunaQARunner.cs` (`Invoke("QuitGame", 2.0f)`), usado como ayuda de autocierre de un runner de QA.
- No es un bug de corrutinas de producción ni está en el alcance de los scripts auditados; se deja intacto y se documenta la corrección al inventario del informe de auditoría.

---

## 3. Detalle de cambios realizados

### `Assets/_Projet/Scripts/Customers/CustomerController.cs`
- Nuevos campos (zona de campos de corrutina, ~L137-139):
  - `private Coroutine lifecycleRoutine;`
  - `private Coroutine partySeatRoutine;`
  - `private Coroutine waitEatPayRoutine;`
- Nuevo helper `StopTrackedRoutines()` (~L1411-1416).
- `OnSpawnFromPool()` (~L1222-1228): `StopAllCoroutines()` + reseteo de los tres campos.
- `OnReturnToPool()` (~L1290-1296): reseteo de los tres campos tras `StopAllCoroutines()` ya existente.
- `DespawnCustomer()` (~L3051-3057): reseteo de los tres campos tras `StopAllCoroutines()` ya existente.
- `Setup(...)` (~L1420, L1497): `StopTrackedRoutines()` al inicio; guarda `lifecycleRoutine`.
- `AssignPartySeat(...)` (~L1607-1608): `StopTrackedRoutines()`; guarda `partySeatRoutine`.
- `ResumeWaiting(...)` (~L1815, L1847): `StopTrackedRoutines()`; guarda `waitEatPayRoutine`.

### `Assets/_Projet/Scripts/Customers/CustomerPartyController.cs`
- Nuevo campo `private Coroutine partyLifecycleRoutine;` (~L52).
- `Setup(...)` (~L138-139): detiene `partyLifecycleRoutine` previa antes de iniciar y la guarda.
- `NotifyMemberFinishedEating(...)` (~L292) y `DisbandPartyAndLeave()` (~L325): detienen y nulifican `partyLifecycleRoutine`.

---

## 4. Estado de compilación / pruebas

- **No se pudo ejecutar `python Reports/Dispatch/precompila.py`**: el entorno de esta sesión no expone ninguna herramienta de shell/ejecución de procesos (solo lectura/escritura/edición de archivos y búsqueda). Se intentó también mediante un subagente y confirmó que tampoco dispone de shell. Queda pendiente de ejecución local por el propietario/CI.
- **No se ejecutó Unity ni la suite de EditMode/PlayMode** (fuera de alcance / entorno sin runtime de Unity).
- **Revisión manual realizada:** se releyeron íntegramente las secciones editadas de ambos scripts; las llaves, firmas y llamadas son sintácticamente consistentes y las firmas públicas/internal no cambiaron. No se detectaron referencias a campos eliminados ni cambios en lógica de gameplay/precios/tiempos.
- **Nota:** los cambios son aditivos y defensivos; en el peor caso un `StopCoroutine` sobre una corrutina ya terminada es seguro en Unity y los campos se limpian en los puntos de reset/pool.

---

## 5. Observaciones pendientes (fuera de alcance, no modificadas)

1. **`Assets/_Projet/Scripts/Managers/CustomerManager.cs`**: en `OnDisable` no se llama `StopCoroutine(restoreRoutine)`/`StopCoroutine(spawnRoutine)` cuando se deshabilita solo el componente; además `spawnRoutine` puede quedar con un handle obsoleto si el `GameObject` se desactiva (la corrutina se detiene automáticamente, pero el campo no se nulifica en `OnDisable`). No existe call site de componente-only disable en producción, por lo que no se consideró bug activo. Si en el futuro se deshabilita el componente sin desactivar el `GameObject`, conviene añadir `StopCoroutine`/`StopAllCoroutines()` y nulificar campos en `OnDisable`.
2. **`Assets/_Projet/Scripts/Environment/DayNightVisualController.cs`**: `OnDisable` no detiene `RefreshAfterSceneBootstrap` (disparo único tras `Start`). No es bug bajo desactivación de `GameObject`; evaluar solo si se prevé deshabilitar el componente en caliente.
3. **`VendorScheduleController.cs`** y **`FrenzyUI.cs`**: la auditoría los marca como "pendientes de verificación detallada". No fueron solicitados en el alcance de esta pasada ni se modificaron; queda pendiente su verificación.
4. **`TestVicunaQARunner.cs`**: uso de `Invoke("QuitGame", 2.0f)` en runner de validación QA; inocuo para producción, fuera de alcance.

---

## 6. Archivos tocados

| Archivo | Tipo de cambio |
|---|---|
| `Assets/_Projet/Scripts/Customers/CustomerController.cs` | Seguimiento y detención de corrutinas de ciclo/asiento/espera; reseteo en pool/despawn |
| `Assets/_Projet/Scripts/Customers/CustomerPartyController.cs` | Seguimiento y detención de `PartyLifecycleRoutine` |
| `Reports/L4_12/AGY/FIX_CORRUTINAS.md` | Este informe |

**Sin cambios:** `KitchenActor.cs`, `MicrowaveStation.cs`, `NarrativeBubbleUI.cs`, `NPCConversationDialogueUI.cs`, `DayNightVisualController.cs`, `CustomerManager.cs`, `SaveManager.cs`, `QuestSO.cs`, `SaveData.cs`, escenas y arte.

---

*Fin del informe.*
