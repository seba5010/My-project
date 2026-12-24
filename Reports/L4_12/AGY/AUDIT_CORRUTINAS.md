# AUDIT_CORRUTINAS — Villa del Chef

**Informe de auditoría de corrutinas Unity — Riesgos a–d**

- **Repositorio:** `D:\escritorio\juego creado\My project`
- **Código revisado:** `Assets/_Projet/Scripts/` (857 archivos `.cs`)
- **Motor:** Unity 2022.3+, plantilla 2D
- **Alcance:** solo lectura sobre scripts. **No se modificó ningún script del juego**, ni se tocaron git, paquetes, arte, escenas, QuestSO, SaveData ni fórmulas de juego.
- **Elaborado por:** agente `lead` (auditoría L4_12/AGY)
- **Entregable:** este único archivo markdown.

---

## 1. Objetivo

Auditar el ciclo de vida de las corrutinas (`MonoBehaviour.StartCoroutine`) en los scripts del juego, agrupado por cuatro riesgos definidos:

| Riesgo | Descripción |
|--------|-------------|
| **a)** Corrutinas que sobreviven a `OnDisable`/`OnDestroy` sin `StopAllCoroutines()`/`StopCoroutine()` → acceso a `transform`/`gameObject` destruidos, `NullReferenceException`, eventos fantasma. |
| **b)** Campo `routine`/corrutina reasignado sin `StopCoroutine` previo, o misma corrutina iniciada dos veces sin detener la anterior → corrutinas huérfanas duplicadas. |
| **c)** `WaitForSeconds` (tiempo de juego, afectado por `timeScale`) en UI/toasts/typewriter que deberían ser `WaitForSecondsRealtime` → se congelan en pausa o se aceleran con `timeScale`. |
| **d)** `MonoBehaviour.Invoke`/`InvokeRepeating`/`CancelInvoke` → uso indebido de la API antigua de invocación diferida. |

---

## 2. Metodología

1. Búsqueda de `StartCoroutine` en `Assets/_Projet/Scripts/`: **122 coincidencias**.
2. Búsqueda de `StopCoroutine`, `StopAllCoroutines`, `Invoke`, `InvokeRepeating`, `CancelInvoke`.
3. Búsqueda de `WaitForSeconds` / `WaitForSecondsRealtime` y `timeScale`.
4. Lectura directa de `OnDisable`/`OnDestroy` de cada poseedor de corrutina relevante, verificación línea a línea de reasignación de campos `Coroutine` y de usos de `WaitForSeconds` en UI.
5. **Resultado del riesgo d:** 0 coincidencias de `Invoke`/`InvokeRepeating`/`CancelInvoke` → **NO APLICA** (confirmado).

---

## 3. Matriz de riesgos (resumen)

| Riesgo | Estado | Archivos principales implicados |
|--------|--------|---------------------------------|
| **a)** Supervivencia tras `OnDisable`/`OnDestroy` | **Activo** | `CustomerController.cs`, `CustomerPartyController.cs`, `KitchenActor.cs`, `MicrowaveStation.cs`, `DayNightVisualController.cs`, `CustomerManager.cs` |
| **b)** Reasignación / doble arranque sin parar previa | **Activo** | `KitchenActor.cs`, `CustomerController.cs`, `CustomerPartyController.cs`, `MicrowaveStation.cs` |
| **c)** `WaitForSeconds` de juego en UI | **Candidatos UI** | `NarrativeBubbleUI.cs`, `NPCConversationDialogueUI.cs` |
| **d)** `Invoke`/`InvokeRepeating`/`CancelInvoke` | **No aplica** | — |

---

## 4. Riesgo a) Corrutinas que sobreviven a `OnDisable` / `OnDestroy`

### 4.1 `CustomerController.cs` — Riesgo confirmado, alto

| Ubicación | Hallazgo |
|-----------|----------|
| `OnDisable` L3168–3175 | Solo desuscribe `WorkerManager.OnWorkersChanged`, retira al cliente de `_activeBubbleCustomers` y desactiva `orderBubble` / `patienceBar`. **No llama `StopAllCoroutines()` ni `StopCoroutine()`.** |
| `OnDestroy` L1373–1382 | No detiene corrutinas pendientes. |
| `WaitEatPayAndLeave` L1843 | Corrutina de ciclo del cliente con bucle basado en `Time.deltaTime` (L1850) y referencias parciales a `assignedTable`, `orderBubble`, `patienceBar`, `animator`, `transform`. |
| Inicio de la corrutina | `Setup` L1479 y `ResumeWaiting` L1827 (**sin detener previa**; véase riesgo b). |

**Riesgo concreto:** al desactivar o destruir el cliente, `WaitEatPayAndLeave` (y otras corrutinas de diálogo/salida) siguen ejecutándose y acceden a miembros ya destruidos (`transform`, `gameObject`, UI de burbuja/barra de paciencia), provocando `NullReferenceException` y eventos fantasma sobre un comensal que ya no existe.

**Propuesta:** añadir `StopAllCoroutines()` al inicio de `OnDisable` y `OnDestroy` (o guardar la `Coroutine` activa en un campo y llamar `StopCoroutine(campo)` justo antes de nulificar referencias).

### 4.2 `CustomerPartyController.cs` — Riesgo confirmado, alto

| Ubicación | Hallazgo |
|-----------|----------|
| Clase (340 líneas) | **No tiene `OnDisable` ni `OnDestroy`.** |
| `PartyLifecycleRoutine()` | Iniciada con `StartCoroutine` L137, sin control de corrutina previa ni detención al desactivar/destruir el party. |
| `DisbandPartyAndLeave` L318–338 | Llama `LeaveRestaurant()` a los miembros y `Destroy(gameObject, 5f)`. |

**Riesgo concreto:** la corrutina de ciclo de partido sobrevive a la destrucción del `GameObject` del partido (destruido con retardo de 5 s), ejecutando lógica sobre un grupo ya disuelto.

**Propuesta:** implementar `OnDisable`/`OnDestroy` con `StopAllCoroutines()` y, al llamar `Destroy(gameObject, 5f)`, asegurar que ninguna corrutina del party acceda a miembros tras la destrucción (guardia `this == null` o cancelación previa).

### 4.3 `KitchenActor.cs` — Riesgo confirmado, medio

| Ubicación | Hallazgo |
|-----------|----------|
| `OnDisable` L107–121 | Llama `CancelTask()` (detiene `routine` — **bien**), pero también arranca `ReturnAfterDisable(counter)` L117, una corrutina iniciada *durante* `OnDisable` que se ejecuta después de la desactivación (`yield return null` L122, luego comprueba `this == null` L125 — guardia aceptable, pero la corrutina sobrevive al menos un frame más allá de la desactivación). |
| `OnDestroy` | No hay `OnDestroy` con `StopAllCoroutines()`. |
| `CancelTask` L676–688 | Detiene `routine` correctamente cuando se invoca. |

**Riesgo concreto:** ejecución de lógica de devolución de plato (`ReturnCarriedDish`) tras desactivación/destrucción del actor; posible acceso a estado ya liberado si la guardia `this == null` no se aplica en todos los caminos.

**Propuesta:** no iniciar corrutinas desde `OnDisable`; añadir `StopAllCoroutines()` en `OnDestroy`; mantener el patrón de guardia `if (this == null ...) yield break;` al reanudar tras un `yield`.

### 4.4 `MicrowaveStation.cs` — Riesgo confirmado, medio

| Ubicación | Hallazgo |
|-----------|----------|
| Clase (131 líneas) | **No tiene `OnDisable` ni `OnDestroy`.** |
| `StartReheatingRoutine` L108–114 / `StartDefrostRoutine` L121–126 | Inician `WaitForProcessing(adapter, id, callback)` L98–102, que itera cada frame hasta que el electrodoméstico termine y luego invoca `callback`. |
| Inicio repetido | Ambos métodos inician la corrutina sin detener una previa (riesgo b también). |

**Riesgo concreto:** corrutinas huérfanas tras desactivar/destruir la estación de microondas; el `callback` puede ejecutarse sobre una instancia ya destruida, y múltiples solicitudes solapan corrutinas de espera.

**Propuesta:** añadir `OnDisable`/`OnDestroy` con `StopAllCoroutines()`; guardar la `Coroutine` de `WaitForProcessing` en un campo y detenerla antes de iniciar una nueva.

### 4.5 `DayNightVisualController.cs` — Riesgo confirmado, bajo

| Ubicación | Hallazgo |
|-----------|----------|
| `Start` L132 | `StartCoroutine(RefreshAfterSceneBootstrap())`. |
| `OnDisable` L118–123 | Solo desuscribe eventos de `GameEvents` (`OnClockTick`, `OnFurniturePlaced`, `OnCustomerArrived`). **No detiene la corrutina.** |

**Riesgo concreto:** bajo — `RefreshAfterSceneBootstrap` es de un solo disparo (descubrimiento inicial al arrancar la escena), pero técnicamente sobrevive a `OnDisable`.

**Propuesta:** detenerla en `OnDisable`, o añadir guardia `if (!isActiveAndEnabled) yield break;` tras cada `yield` dentro del iterador.

### 4.6 `CustomerManager.cs` — Riesgo confirmado, moderado

| Ubicación | Hallazgo |
|-----------|----------|
| `OnDisable` L122–130 | Solo nulifica `restoreRoutine` cuando `!gameObject.activeInHierarchy`; **no llama `StopCoroutine`.** |
| `OnDestroy` L396–411 | Detiene `restoreRoutine` y `spawnRoutine` correctamente (`StopCoroutine` + nulificación). |

**Riesgo concreto:** si el componente se deshabilita sin destruir el `GameObject`, `RestoreWaitingDiners`/`SpawnLoop` pueden seguir ejecutándose mientras el componente esté deshabilitado.

**Propuesta:** llamar `StopCoroutine(restoreRoutine)` / `StopCoroutine(spawnRoutine)` (o `StopAllCoroutines()`) en `OnDisable` antes de nulificar los campos.

### 4.7 Buenas prácticas encontradas (riesgo a mitigado)

| Archivo | Evidencia |
|---------|-----------|
| `WorkerController.cs` | `OnDisable` L209–212 y `OnDestroy` L214–217 llaman `ReleaseReservations()`, que ejecuta `StopCoroutine(activeTaskRoutine)` + `(task as IDisposable)?.Dispose()` (L219–229). `StartTask` guarda doble arranque L1346 (`if (activeTaskRoutine != null) return false;`). |
| `CharacterExtendedAnimationPlayer.cs` | `OnDisable` L142–145 llama `StopAndRestoreAnimator()` → `StopLoopOnly()`, que detiene `loopRoutine` (L125–130). |
| `NPCConversationDialogueUI.cs` | Detiene `typewriterRoutine` antes de reiniciarla (StopCoroutine previo al L422). |
| `QuestHUDTrackerUI.cs` | Usa `WaitForSecondsRealtime` y detiene la corrutina previa antes de reiniciar (L621/L641). |

---

## 5. Riesgo b) Campo `routine` reasignado sin `StopCoroutine` / doble arranque sin parar previa

| Archivo:línea | Hallazgo | Riesgo concreto |
|---------------|----------|-----------------|
| `KitchenActor.cs` L174, 229, 278, 432, 508, 591, 619, 639, 657 | `routine = StartCoroutine(...)` sin `StopCoroutine(routine)` previo. | Si se reasigna mientras otra corrutina de tarea está viva, la anterior queda huérfana y sigue ejecutando lógica de cocina/servicio sobre el actor. |
| `CustomerController.cs` L1827 (`ResumeWaiting`) | `StartCoroutine(WaitEatPayAndLeave(false))` sin detener previa; también `Setup` L1479. | Doble arranque del ciclo de comida/pago/salida del mismo cliente. |
| `CustomerPartyController.cs` L137 | `PartyLifecycleRoutine()` sin control de previa. | Corrutina de partido duplicada. |
| `MicrowaveStation.cs` L108–114, L121–126 | Inicio de `WaitForProcessing` sin detener previa. | Esperas de operación solapadas y callbacks duplicados. |
| `VendorScheduleController.cs` L117, 126, 234, 308, 336 *(pendiente de verificación detallada)* | Reasignación de rutinas de desplazamiento sin `StopCoroutine` previo. | Posibles rutinas de viaje huérfanas del vendedor. |
| `FrenzyUI.cs` L342 *(pendiente de verificación detallada)* | `pulseRoutine` reasignada sin guarda (L310 sí guarda). | Posible pulso de UI duplicado. |

**Revisado y sin hallazgo de riesgo b:**
- `WorkerController.cs`: `StartTask` retorna `false` si `activeTaskRoutine != null` (L1346).
- `DoorController.cs`: `_closeCoroutine` se detiene con `StopCoroutine` antes de reasignar y se protege con `_closeCoroutine == null` (L220–224, L248–254).
- `NPCConversationDialogueUI.cs`: detiene el typewriter antes de reiniciar.

**Propuesta general:** establecer la regla de que cualquier reasignación `campo = StartCoroutine(...)` vaya precedida de:

```csharp
if (campo != null) StopCoroutine(campo);
campo = StartCoroutine(...);
```

o usar un booleano de "ocupado" que rechace el arranque mientras exista una instancia en curso.

---

## 6. Riesgo c) `WaitForSeconds` de juego en UI que deberían ser `WaitForSecondsRealtime`

`WaitForSeconds` depende de `Time.timeScale`: si el juego está en pausa (`timeScale = 0`) la corrutina nunca avanza; si el tiempo se acelera, la UI se acelera con él. Los temporizadores de UI (burbujas, typewriter, toasts) deben usar `WaitForSecondsRealtime`.

| Archivo:línea | Hallazgo | Riesgo concreto | Propuesta |
|---------------|----------|-----------------|-----------|
| `NarrativeBubbleUI.cs` L229 | `new WaitForSeconds(0.15f)` entre mensajes de la cola de burbujas de UI (`ProcessQueue`). | La secuencia de burbujas narrativas se congela en pausa o se acelera con el tiempo de juego. | Cambiar a `WaitForSecondsRealtime(0.15f)`. |
| `NPCConversationDialogueUI.cs` L433 | `new WaitForSeconds(0.04f)` en `TypewriterRoutine`. | El mecanografiado del diálogo depende de `timeScale`. | Cambiar a `WaitForSecondsRealtime`. |
| `NPCConversationDialogueUI.cs` L435 | `new WaitForSeconds(0.012f)` en `TypewriterRoutine`. | Idem (pausa entre caracteres). | Cambiar a `WaitForSecondsRealtime`. |

**Revisado y sin hallazgo de riesgo c (ya correctos o no aplicable):**
- `PhoneUIController.cs`: **no inicia corrutinas** (0 coincidencias de `StartCoroutine`); el campo `toastRemaining` (L78) no es una corrutina de toast. No hay riesgo c ni a activo por corrutinas en este archivo (aunque su `OnDisable`/`OnDestroy` no llaman `StopAllCoroutines`, debe revisarse si en el futuro se añaden corrutinas).
- `WorkerSupplyMonitor.cs` L58, L62: ya usa `WaitForSecondsRealtime` y el `while` chequea `isActiveAndEnabled` (auto-terminante).
- `QuestHUDTrackerUI.cs` L621/L641: ya usa `WaitForSecondsRealtime` y detiene la corrutina previa antes de reiniciar.
- `BootManager.cs`, `TutorialUI.cs` (`Time.unscaledTime` L87): tiempo real correcto.
- Tiempo de juego **correcto** como `WaitForSeconds` (no cambiar): `MiseEnPlacePlanner.cs` (L596, 667, 672, 725, 729 — espera entre etapas de cocina), `CookingStation.cs` L202 (con guardia), `CustomerManager.cs`, `SaveManager.cs` L418, `FarmingManager.cs` L77 — estos dependen del tiempo de juego y deben permanecer así.

---

## 7. Riesgo d) `MonoBehaviour.Invoke` / `InvokeRepeating` / `CancelInvoke` — NO APLICA

Búsqueda de `Invoke(`, `InvokeRepeating(`, `CancelInvoke(` en `Assets/_Projet/Scripts/`: **0 coincidencias**. No existe uso de la API antigua de invocación diferida en el repositorio. No aplica.

---

## 8. Recomendaciones generales

1. **Regla de cierre en `OnDisable`/`OnDestroy`:** todo `MonoBehaviour` que inicie corrutinas debe llamar `StopAllCoroutines()` (o detener cada `Coroutine` guardada) en `OnDisable` y `OnDestroy`, antes de nulificar referencias a `transform`/`gameObject`/UI.
2. **Regla de reasignación:** antes de `campo = StartCoroutine(...)`, ejecutar `if (campo != null) StopCoroutine(campo);`.
3. **UI y tiempo:** todo temporizador de UI (burbujas, typewriter, toasts, animaciones de menú) debe usar `WaitForSecondsRealtime`, no `WaitForSeconds`.
4. **Guardia al reanudar:** las corrutinas que reanudan lógica tras `yield` deben comprobar `if (this == null || !isActiveAndEnabled) yield break;` (patrón ya visto en `KitchenActor.ReturnAfterDisable` L125).
5. **No iniciar corrutinas en `OnDisable`:** evitar arrancar nuevas corrutinas durante la desactivación (caso `KitchenActor.ReturnAfterDisable` L117).

---

## 9. Archivos revisados (evidencia de inspección)

- `Assets/_Projet/Scripts/Customers/CustomerController.cs` — `OnDisable` L3168–3175 (sin `StopAllCoroutines`), `OnDestroy` L1373–1382, `WaitEatPayAndLeave` L1843 / `Time.deltaTime` L1850, `Setup` L1479, `ResumeWaiting` L1827.
- `Assets/_Projet/Scripts/Customers/CustomerPartyController.cs` — sin `OnDisable`/`OnDestroy`, `PartyLifecycleRoutine()` L137, `DisbandPartyAndLeave` L318–338.
- `Assets/_Projet/Scripts/Cooking/KitchenActor.cs` — `OnDisable` L107–121, `ReturnAfterDisable` L122–127, `CancelTask` L676–688, reasignaciones de `routine` L174/229/278/432/508/591/619/639/657.
- `Assets/_Projet/Scripts/Cooking/MicrowaveStation.cs` — sin `OnDisable`/`OnDestroy`, `WaitForProcessing` L98–102, `StartReheatingRoutine` L108–114, `StartDefrostRoutine` L121–126.
- `Assets/_Projet/Scripts/Environment/DayNightVisualController.cs` — `StartCoroutine` L132, `OnDisable` L118–123.
- `Assets/_Projet/Scripts/Managers/CustomerManager.cs` — `OnDisable` L122–130, `OnDestroy` L396–411, `spawnRoutine`/`restoreRoutine`.
- `Assets/_Projet/Scripts/Workers/WorkerController.cs` — `OnDisable`/`OnDestroy` L209–217, `ReleaseReservations` L219–229, `StartTask` guardia L1346.
- `Assets/_Projet/Scripts/Characters/CharacterExtendedAnimationPlayer.cs` — `OnDisable` L142–145, `StopAndRestoreAnimator` L82–88, `LoopRoutine` L102–115.
- `Assets/_Projet/Scripts/UI/NPCConversationDialogueUI.cs` — `TypewriterRoutine` L422, `WaitForSeconds` L433 (0.04f) y L435 (0.012f).
- `Assets/_Projet/Scripts/UI/NarrativeBubbleUI.cs` — `ProcessQueue`, `WaitForSeconds(0.15f)` L229.
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs` — sin `StartCoroutine`; `OnDisable` L303–313 / `OnDestroy` L388–400 sin `StopAllCoroutines`; `toastRemaining` L78 no es corrutina.
- `Assets/_Projet/Scripts/UI/PhoneMessageUI.cs` — sin `StartCoroutine`; `OnDestroy` L222–225 solo nulifica `Instance`.
- `Assets/_Projet/Scripts/Cooking/MiseEnPlacePlanner.cs` — `WaitForSeconds` L596/667/672/725/729 (tiempo de juego, sin cambio).
- `Assets/_Projet/Scripts/Restaurant/DoorController.cs` — `_closeCoroutine` detenido antes de reasignar (L220–224, L248–254).

Total de archivos con `StartCoroutine` inspeccionados como parte del muestreo: 122 coincidencias en el repositorio; los no listados arriba corresponden a editor/tests (playmode runners, capture runners) o a corrutinas de corta duración ya protegidas.

---

## 10. Conclusión

Se confirman riesgos activos de las categorías **a)** y **b)** en `CustomerController`, `CustomerPartyController`, `KitchenActor`, `MicrowaveStation`, `DayNightVisualController` y `CustomerManager`, con archivo:línea precisos en este informe. La categoría **c)** tiene dos candidatos confirmados de UI (`NarrativeBubbleUI` L229, `NPCConversationDialogueUI` L433/L435) que deberían usar `WaitForSecondsRealtime`. La categoría **d)** no aplica.

**No se modificó ningún script del juego.** Este informe es solo lectura y las propuestas de cambio quedan a cargo del equipo de desarrollo.

---

*Fin del informe.*