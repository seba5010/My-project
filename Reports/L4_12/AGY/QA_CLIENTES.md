# QA_CLIENTES - Informe de Bugs del Flujo de Clientes (CustomerController, CustomerManager, CustomerPartyController, Table, Chair)

## Contexto
- Proyecto: Villa del Chef (Unity 6, 2D)
- Enfoque: ciclo de vida completo del comensal — entrada por `Entrance_DoubleDoors (16,15)`, búsqueda de mesa/silla, grupos (`CustomerPartyController`), comanda, paciencia, comer, pagar, propina y salida; y los dos síntomas explícitos del encargo: **mesas/sillas nunca liberadas** y **esperas infinitas / sillas mal orientadas**.
- Reglas consultadas: AGENTS.md reglas 13, 16, 31 y secciones 4.5, 4.6, 4.6.1 y 4.7.
- Estado: ciudad `05_Vicuna` bloqueada; objetivo = restaurante jugable y ordenado para lanzamiento.
- Método: **revisión estática de código solamente**. No se ejecutó Unity, no se modificó ningún archivo de código ni de arte, no se hizo git. Este informe es el único archivo escrito.
- Archivos leídos (íntegros o por bloques): `CustomerController.cs` (2688 l.), `CustomerManager.cs` (608 l.), `CustomerPartyController.cs` (259 l.), `Table.cs`, `Chair.cs`, `DiningLayoutPlan.cs`, `GridPathfinding.cs`, `ObjectPoolManager.cs`, `OrderBoardService.cs`, `ReviewService.cs`, `RestaurantOperatingManager.cs`, `ServiceRecoveryPresenter.cs`, `CharacterAffinityService.cs`, `StoryEpisodeService.cs`, `RestaurantBootstrap.cs`.

> **Nota de estabilidad del código**: durante esta revisión `Assets/_Projet/Scripts/Managers/CustomerManager.cs` fue modificado por otro proceso (pasó de 563 a 608 líneas y apareció el bloque `AFINIDAD_ROMANCE` en `TrySpawnCustomerParty`). **Todas las referencias línea:archivo de este informe fueron re-verificadas contra el contenido actual de los archivos al momento de redactar** (CustomerManager leído en las líneas 43-164, 205-284, 330-544 y 590-608).

---

## Resumen de Hallazgos

| ID | Severidad | Archivo | Síntoma |
| :-- | :--- | :--- | :--- |
| QC-01 | **BLOQUEANTE** | `CustomerManager.cs` | Excepción `ArgumentOutOfRangeException` en la rama de parejas enamoradas que **mata el `SpawnLoop`**: no vuelven a entrar clientes hasta reabrir el restaurante. |
| QC-02 | **GRAVE** | `CustomerPartyController.cs` | El GameObject **padre** del grupo se destruye a los 3 s / 5 s mientras los miembros siguen caminando: desaparecen a mitad de camino y **nunca emiten `OnCustomerLeft`**. |
| QC-03 | **GRAVE** | `CustomerPartyController.cs` / `Table.cs` | Un grupo abandonado tras haber comido deja la mesa en `Available` **con vajilla sucia y sin `needsCleaning`**: la mesa nunca pasa por limpieza. |
| QC-04 | **MENOR** | `ServiceRecoveryPresenter.cs` | `ExecuteNotifyPolitely` libera **todas** las sillas de una mesa de grupo; `ExecutePostponeWithoutPenalty` fuerza `Reserved` sin liberador. Hoy solo invocado desde tests. |
| QC-05 | **MENOR** | `StoryEpisodeService.cs` | `OnCustomerLeftHandler` es un no-op comentado: la salida del cliente nunca cierra episodios. |
| QC-06 | **MENOR** | `CharacterAffinityService.cs` | Tres ganchos de afinidad (`ComputeBaseAffinity`, `OnMemberSeated`, `OnMemberFinishedEating`) **nunca se llaman desde runtime**; solo crecen por entrega/servicio. |
| QC-07 | **MENOR** | `Table.cs` / `Chair.cs` | Sillas que superan `Capacity` o quedan sin mesa adyacente no se orientan ni se vinculan (modo construcción). |

**Sospechas no verificadas** (señaladas como SOSPECHA en cada hallazgo y consolidadas al final): carrera entre reservas de mesa, retención de entradas huérfanas en `activeCustomers`, y comportamiento de las dos llamadas `Destroy` sobre el mismo objeto.

---

## Bugs Identificados

### QC-01: La rama de parejas "Enamorados" deja `selectedTypes` vacío y mata el bucle de spawn de clientes — BLOQUEANTE

**Evidencia archivo:línea:**
- `Assets/_Projet/Scripts/Managers/CustomerManager.cs` línea 440-465: bloque `// AFINIDAD_ROMANCE: para grupos de 2, priorizar parejas Enamorados o Pareja` que calcula `enamoredIdxA/enamoredIdxB` con `affinity.GetAffinity(...) >= 90`.
- `CustomerManager.cs` líneas 467-482: si hay par elegido, **solo** llena `selectedFriends` (líneas 469-470) y remueve esos dos de `friends`; **no toca `selectedTypes`**.
- `CustomerManager.cs` líneas 484-492: el único llenado de `selectedTypes` está dentro de `for (int i = selectedFriends.Count; i < partySize; i++)`. Con la rama romántica, `selectedFriends.Count == 2 == partySize` → **el bucle no ejecuta ni una vez** → `selectedTypes` queda vacío.
- `CustomerManager.cs` línea 504: `var member = InstantiateCustomer(selectedTypes[i], selectedFriends[i], true);` → `selectedTypes[0]` con lista vacía lanza `ArgumentOutOfRangeException`.
- `CustomerManager.cs` línea 248: `if (HasAvailableTableForParty(pSize) && TrySpawnCustomerParty(pSize))` está dentro de `SpawnLoop()` (línea 213) **sin `try/catch`**; una excepción en una corutina de Unity termina la corutina.
- `CustomerManager.cs` líneas 114 y 134-135: `SpawnLoop` solo se reinicia en `Start()` y al reabrir el restaurante (`HandleOperatingStateChanged`).
- `Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs` líneas 322-328: el singleton `CharacterAffinityService` **siempre se crea** en el arranque → la condición de la línea 443 (`Instance != null`) se cumple en toda partida normal.
- `Assets/_Projet/Scripts/Save/CharacterAffinityService.cs` líneas 109-114 (`GetAffinity`) y 134-143 (`ModifyAffinity`, clamp -100..100): el umbral 90 es alcanzable (etapa Enamorados 90..99 / Pareja 100).

**Descripción:**
El bloque de romance añadido a `TrySpawnCustomerParty` selecciona dos `CharacterSO` pero nunca selecciona los dos `CustomerSO` correspondientes, porque asume (incorrectamente) que el bucle posterior rellenará lo que falte. Como el bucle arranca en `selectedFriends.Count` y termina en `partySize`, con un grupo de 2 ya completo no se ejecuta. El acceso a `selectedTypes[i]` lanza `ArgumentOutOfRangeException`, que escapa por el `finally` de la propia función (el `finally` limpia `partyObj`, pero **no traga la excepción**) y llega sin capturar a `SpawnLoop`.

**Impacto:**
- **Ningún cliente nuevo entra** mientras el restaurante permanezca abierto: la corutina `SpawnLoop` muere y solo se recrea al reabrir (`HandleOperatingStateChanged`) o al recargar la escena.
- Los comensales ya presentes continúan su ciclo (comen, pagan, se van), así que el fallo se manifiesta como "el restaurante se queda vacío y no entra nadie", no como congelamiento total.
- El `partyObj` huérfano sí se destruye (línea 523), por lo que no queda GameObject zombi; el daño es la pérdida del bucle de spawn.

**Cómo reproducirlo:**
1. Editar el save (`villadelchef_save.json`) para que `characterAffinityScores` contenga una clave de par con valor ≥ 90 (p. ej. `"idA|idB": 95`), o bien jugar hasta que dos Friends acumulen afinidad ≥ 90 (crece +2..5 por servicio y +3 por entrega de plato preferido entre miembros de la misma mesa: `CharacterAffinityService.cs` 288-329 y 335-374).
2. Cargar `02_Restaurant.unity`, abrir el restaurante.
3. Esperar a que salga el dado de grupo (`partyChance = 0.35`, `CustomerManager.cs` 242-243) con `SelectPartySize() == 2`.
4. **Resultado esperado (bug):** en la consola aparece `ArgumentOutOfRangeException: Index was out of range...` apuntando a `CustomerManager.cs:504`, y a partir de ese instante **no vuelve a entrar ningún cliente** hasta reabrir el restaurante.
5. Comprobar con un log temporal en `SpawnLoop` que la corutina ya no itera.

**Corrección propuesta:**
1. En la rama `if (enamoredIdxA >= 0 && enamoredIdxB >= 0)` (líneas 467-482), **añadir también los tipos**:
   ```csharp
   var typeA = SelectCustomerType();
   var typeB = SelectCustomerType();
   if (typeA == null || typeB == null) return false;
   selectedFriends.Add(friends[enamoredIdxA]);
   selectedFriends.Add(friends[enamoredIdxB]);
   selectedTypes.Add(typeA);
   selectedTypes.Add(typeB);
   ```
2. Defensa en profundidad antes del bucle de instanciación: `if (selectedTypes.Count != partySize || selectedFriends.Count != partySize) return false;` (línea ~497).
3. Blindar el bucle de spawn con `try/catch` + `Debug.LogError` alrededor de la llamada a `TrySpawnCustomerParty` en `SpawnLoop` (línea 248), en línea con la resiliencia del bus de eventos R34: una excepción puntual de admisión no debe detener el flujo de clientes de toda la sesión.
4. Añadir test EditMode que, con una afinidad ≥ 90 inyectada y `partySize == 2`, verifique que `TrySpawnCustomerParty` devuelve `true` sin lanzar excepción.

**SOSPECHA:** No ejecuté Unity ni la partida; la deducción del fallo es por lectura de código. La consecuencia exacta "sin clientes hasta reabrir" depende de que `HandleOperatingStateChanged` sea el único reinicio, que es lo que muestra el código (líneas 114 y 134-135).

---

### QC-02: El padre del grupo se destruye antes de que los comensales terminen de salir — GRAVE

**Evidencia archivo:línea:**
- `Assets/_Projet/Scripts/Customers/CustomerPartyController.cs` línea 94: `m.transform.SetParent(transform, true);` → **todos los miembros son hijos del GameObject del grupo**.
- `CustomerPartyController.cs` líneas 219-232: cuando todos terminaron, `targetTable.CancelPartyReservation(this); targetTable.MarkDirty(); if (Application.isPlaying) Destroy(gameObject, 3f);` (línea 231).
- `CustomerPartyController.cs` líneas 235-257: `DisbandPartyAndLeave()` llama `m.LeaveRestaurant()` a cada miembro y luego `Destroy(gameObject, 5f)` (línea 256).
- `Assets/_Projet/Scripts/Customers/CustomerController.cs` línea 1727: el **último** miembro en pagar llama `partyController.NotifyMemberFinishedEating(this)` **antes** de `LeaveRestaurantRoutine()` (línea 1729) → el temporizador de 3 s arranca **en el instante en que ese miembro parte hacia la salida**, no cuando llega.
- `CustomerController.cs` líneas 2424-2432: la salida requiere `WalkToRoutine(exitGridPos)` y solo **después** emite `GameEvents.TriggerCustomerLeft(this)` (2431) y `DespawnCustomer()` (2432).
- `CustomerController.cs` línea 105 (`moveSpeed = 2.5f`) y línea 2597 (`moveSpeed * Time.fixedDeltaTime`) → 2,5 casillas/s; además puede perder hasta 1,5 s por bloqueo (línea 2604) y 0,3 s por cada replan (línea 2624).
- `Assets/_Projet/Scripts/Building/DiningLayoutPlan.cs` líneas 164-204: mesas en (11,9), (19,9), (11,12), (19,12) con sillas en y = 8..14; salida en (16,15) (`DiningLayoutPlan.cs` 44 y `CustomerManager.cs` 76-81).
- `Assets/_Projet/Scripts/Core/ObjectPoolManager.cs` líneas 147-184: `Despawn` solo reparenta y desactiva **si** se llega a la salida; si el objeto muere antes, no hay retorno al pool.

**Descripción:**
Los comensales del grupo permanecen parentados al GameObject `CustomerParty_SizeN` durante toda su vida. El controlador del grupo se destruye con un retardo fijo de 3 s (o 5 s en disolución) contado desde que **el último miembro inicia la salida**, pero el trayecto silla → umbral `(16,15)` para las mesas del sur (sillas en (10,9), (10,10), (11,8), (12,8)) son 10-12 casillas → 4-5 s a 2,5 casillas/s, sin contar desvíos de `GridPathfinding` ni bloqueos. Al destruir el padre, Unity destruye también a los hijos: el comensal **desaparece a mitad de camino** y su corutina muere con él, por lo que nunca se ejecutan las líneas 2431-2432.

**Impacto:**
- **Pérdida visual**: el comensal se evapora en pleno pasillo (sin animación de despedida ni retorno al pool).
- **`GameEvents.OnCustomerLeft` no se emite** para ese miembro, con consecuencias en suscripciones verificadas:
  - `CustomerManager.HandleCustomerLeft` (`CustomerManager.cs` 529-536) no retira la entrada → `activeCustomers` acumula referencias destruidas (el conteo se salva porque filtra `customer != null` en líneas 48-57, pero la lista crece sin límite en sesiones largas).
  - `ReviewService.OnCustomerLeftHandler` (`ReviewService.cs` 163-185) no genera la reseña negativa del 15 % → **sesgo a favor del jugador** en reputación.
  - `ChapterEventBridge.HandleCustomerLeft` no recibe el evento → progresión narrativa perdida.
  - `OrderBoardService.OnCustomerLeftHandler` (`OrderBoardService.cs` 182-209) no limpia `_activeOrders`; las entradas solo se purgan al cargar escena (`OrderBoardService.cs` 82-91 → `PurgeStaleOrders` 111-132). El tablero **no muestra** cartas huérfanas porque filtra por estado `Pending/Cooking/Ready` (líneas 225-229), así que el impacto aquí es de memoria, no visual.
- `DespawnCustomer()` no se ejecuta → el objeto no vuelve al pool (`ObjectPoolManager.Despawn`), se pierde una instancia reutilizable y el pool cae a `Instantiate` (funcional, solo rendimiento).

**Cómo reproducirlo:**
1. Cargar `02_Restaurant.unity` y abrir el restaurante.
2. Dejar entrar un grupo de 2-4 que se siente en **Mesa 1 (11,9)** o **Mesa 2 (19,9)** (las del sur, más lejanas del umbral).
3. Servir y esperar a que todos paguen; observar el instante en que el último miembro termina de pagar.
4. **Resultado esperado (bug):** ~3 s después, el comensal que aún camina hacia (16,15) desaparece en seco a mitad del trayecto; en la consola **no** aparece el ciclo normal de salida y, al revisar, `CustomerManager.Instance.activeCustomers` contiene referencias destruidas.
5. Repetir con `DisbandPartyAndLeave` (agotar la paciencia de un miembro) para ver el caso de los 5 s.

**Corrección propuesta:**
1. **No destruir el padre mientras haya miembros vivos.** Opciones (cualquiera de las tres es válida):
   - Desparentar antes de destruir: en `NotifyMemberFinishedEating`/`DisbandPartyAndLeave`, recorrer `members` y hacer `m.transform.SetParent(null)` antes de `Destroy(gameObject, ...)`.
   - Auto-destrucción por contador: que cada miembro llame `partyController.NotifyMemberRemoved(this)` al despawnear y destruir el GameObject del grupo cuando `members` quede vacío.
   - Esperar confirmación: reemplazar el retardo fijo por una corutina que haga `while (members.Any(m => m != null && m.currentState != ...)) yield return null;` y luego `Destroy()`.
2. Garantizar que **siempre** se emita `GameEvents.TriggerCustomerLeft` antes de que el objeto desaparezca (envolver la salida en `try/finally` dentro de `LeaveRestaurantRoutine` o emitir el evento desde `OnDestroy` de `CustomerController` cuando `currentState == Leaving`).
3. Añadir en `CustomerManager.HandleCustomerLeft` una poda defensiva: `activeCustomers.RemoveAll(c => c == null)` en `Update`, para que el listado no crezca aunque falle un evento.
4. Test de regresión: grupo en Mesa 1 que termina de comer; assert de que todos los miembros alcanzan `TriggerCustomerLeft` y que `activeCustomers` queda vacía.

**SOSPECHA:** No medí en runtime el tiempo real de la caminata (no ejecuté Unity); el cálculo 10-12 casillas ÷ 2,5 casillas/s ≈ 4-5 s proviene de `DiningLayoutPlan` + `moveSpeed`. Para las mesas del norte (sillas en y = 13/14, ~5-7 casillas) el trayecto queda en el límite de 3 s: el bug puede no manifestarse ahí en cada partida.

---

### QC-03: Grupo abandonado tras comer deja la mesa `Available` con vajilla sucia y sin requisito de limpieza — GRAVE

**Evidencia archivo:línea:**
- `CustomerController.cs` línea 1443: ante paciencia agotada de un miembro → `partyController.DisbandPartyAndLeave()`.
- `CustomerPartyController.cs` líneas 240-244: `DisbandPartyAndLeave` hace `targetTable.CancelPartyReservation(this); targetTable = null;` **antes** de que los demás miembros ejecuten su salida.
- `CustomerPartyController.cs` líneas 219-230: `NotifyMemberFinishedEating` solo ejecuta `CancelPartyReservation` + `MarkDirty()` cuando `targetTable != null` → tras la disolución **ya no está disponible** (`targetTable = null`), así que **nadie marca la mesa sucia**.
- `CustomerController.cs` líneas 2410-2420: en la rama de grupo (`isParty || isPartyMember`) explícitamente **no** se llama `assignedTable.MarkDirty()` ("CustomerPartyController gestiona el estado Dirty cuando todos los miembros terminen"), delegando en un código que ya no puede hacerlo.
- `CustomerController.cs` líneas 2383-2387: `if (hadEaten && assignedTable != null) assignedTable.MarkSlotEaten(this);` → sí convierte los platos en **vajilla sucia visual** (`Table.cs` 1361-1384 → `TransitionSlotToEmptyDirty`, `Table.cs` 1386-1414).
- `Table.cs` líneas 769-790 (`CancelPartyReservation`): elimina los pedidos del grupo (775) y, como ya no queda pedido pendiente, fija `tableState = Available` en la línea 787.
- `Table.cs` líneas 1462-1467 (`MarkDirty`): es el **único** sitio que pone `needsCleaning = true`; sin esa llamada la mesa jamás entrará en cola de limpieza (`FinishCleaning`, `Table.cs` 1515-1534, nunca será invocado).

**Descripción:**
Si un miembro del grupo agota la paciencia mientras **otros miembros ya están comiendo**, se disuelve el grupo. Los miembros que comieron pasan por `MarkSlotEaten` (platos se convierten en vajilla sucia) pero, al ser grupo, delegan el `MarkDirty` en `CustomerPartyController`, que en ese momento ya limpió `targetTable`. Resultado: la mesa queda en `TableState.Available` con `needsCleaning = false` y platos sucios sobre la superficie.

**Impacto:**
- La mesa se ofrece de inmediato a nuevos comensales que se sientan **encima de la vajilla sucia** de otro grupo (rompe la regla visual "flujo Sims" documentada en `CustomerController.cs` 2385).
- La mesa **nunca entra en limpieza**: ni el ayudante ni el jugador recibirán la tarea, porque `needsCleaning` es `false`. Se pierde el ciclo de limpieza/reputación previsto para esa mesa.
- No hay bloqueo de sillas (se liberan en `CancelPartyReservation`, líneas 779-782), por eso el error es de estado/visual y no de congelamiento.

**Cómo reproducirlo:**
1. Cargar `02_Restaurant.unity`, abrir el restaurante y sentar un grupo de 2+.
2. Servir el plato a **un** miembro (rápido) y dejar sin servir el de otro miembro con paciencia corta (o manipular `currentPatience` de ese miembro a un valor bajo desde un test temporal).
3. Esperar a que el miembro no servido agote la paciencia → `DisbandPartyAndLeave`.
4. **Resultado esperado (bug):** los miembros que comieron se van dejando **platos/platos vacíos sucios** en la mesa, la mesa aparece como `Available` (otros clientes se sientan ahí) y `needsCleaning` sigue en `false`: ningún actor intentará limpiarla.

**Corrección propuesta:**
1. En `DisbandPartyAndLeave`, antes de poner `targetTable = null`, evaluar si algún miembro ya comió y en ese caso llamar `targetTable.MarkDirty()`:
   ```csharp
   if (targetTable != null)
   {
       bool someoneAte = members.Exists(m => m != null && m.hasFinishedEating || ...); // o flag por miembro
       targetTable.CancelPartyReservation(this);
       if (someoneAte) targetTable.MarkDirty();
       targetTable = null;
   }
   ```
   (más simple: comprobar `targetTable.HasAnyActiveServingVisuals()` — `Table.cs` 1416-1426 — antes de cancelar).
2. Alternativa en `Table.CancelPartyReservation`: si al cancelar quedan slots `Served`/`EmptyDirty`, degradar a `Dirty` + `needsCleaning = true` en lugar de `Available`.
3. Test de regresión: disolver un grupo con miembros ya servidos y assert `table.tableState == TableState.Dirty && table.needsCleaning`.

**SOSPECHA:** No verifiqué en runtime la frecuencia de este caso; requiere que un miembro agote paciencia mientras otro ya está en estado `Eating` (posible cuando los platos del grupo tienen tiempos de preparación muy distintos).

---

### QC-04: `ServiceRecoveryPresenter` puede liberar sillas de toda una mesa de grupo y forzar `Reserved` sin liberador — MENOR

**Evidencia archivo:línea:**
- `Assets/_Projet/Scripts/UI/ServiceRecoveryPresenter.cs` líneas 526-531 (`ExecuteNotifyPolitely`): `_currentCustomer.assignedTable.CancelCustomerReservation(_currentCustomer);` seguido de `ReleaseTableReference()`.
- `Assets/_Projet/Scripts/Restaurant/Table.cs` líneas 803-831 (`CancelCustomerReservation`): como en las mesas de grupo `currentCustomer == null`, la condición de la línea 816 se cumple siempre → pone `isReserved = false`, `tableState = Available`, `needsCleaning = false` y `SetOccupied(false)` **a todas las sillas** (826-829), incluso las de comensales de grupo aún sentados.
- `ServiceRecoveryPresenter.cs` líneas 497-501 (`ExecutePostponeWithoutPenalty`): `_currentCustomer.assignedTable.tableState = TableState.Reserved; ... isReserved = true;` sin registrar `currentCustomer` ni dejar un camino de liberación explícito.
- `ServiceRecoveryPresenter.cs` línea 432 y 506-535: rutas de acción del modal de rescate.

**Descripción:**
Si el modal de rescate de servicio actúa sobre un comensal de **grupo**, `CancelCustomerReservation` interpreta la mesa como "reserva individual vacía" y resetea por completo la mesa, liberando sillas que están ocupadas por otros miembros del mismo grupo (permite que otro cliente se siente sobre un comensal ya sentado). `ExecutePostponeWithoutPenalty`, por su parte, deja la mesa en `Reserved` sin que nadie la libere de forma explícita (se recupera solo si el cliente llega a `MarkDirty` al irse).

**Cómo reproducirlo:**
1. Invocar `ServiceRecoveryPresenter.ShowRecoveryOptions(...)` con `_currentCustomer` apuntando a un miembro de grupo sentado (hoy solo alcanzable desde `ServiceRecoveryPresenterEditModeTests`, ver SOSPECHA).
2. Elegir la opción "avisar amablemente" (`NotifyPolitely`).
3. **Resultado esperado (bug):** todas las sillas de la mesa quedan `isOccupied = false` y la mesa pasa a `Available` mientras el resto del grupo sigue sentado.

**Corrección propuesta:**
1. En `ExecuteNotifyPolitely`, usar la ruta correcta por tipo de cliente: si `_currentCustomer.isPartyMember || _currentCustomer.isParty`, delegar en `partyController.DisbandPartyAndLeave()`; si no, mantener `CancelCustomerReservation`.
2. En `ExecutePostponeWithoutPenalty`, no sobrescribir `tableState` a ciegas: extender la reserva solo si la mesa está `Reserved`/`Occupied` de ese mismo cliente (`currentCustomer == _currentCustomer`), o directamente limitarse a ampliar la paciencia.
3. Añadir guarda al inicio de ambos métodos: `if (_currentCustomer == null || _currentCustomer.isParty) return;` hasta que exista la ruta de grupo.

**SOSPECHA (importante):** `grep` sobre `Assets/_Projet/Scripts` muestra que `ServiceRecoveryPresenter.ShowRecoveryOptions` **no es invocado desde ningún código de runtime**, solo desde `ServiceRecoveryPresenterEditModeTests`. Es decir, hoy el flujo es inalcanzable para el jugador; lo reporto porque es un arma cargada para cuando se conecte el modal.

---

### QC-05: `StoryEpisodeService.OnCustomerLeftHandler` es un no-op — MENOR

**Evidencia archivo:línea:**
- `Assets/_Projet/Scripts/StoryEpisodes/StoryEpisodeService.cs` líneas 893-901: el manejador está suscrito (`OnCustomerLeft += OnCustomerLeftHandler`, línea 69) pero su cuerpo entero está comentado con `// Implementación pendiente de integración en CustomerController`.
- `StoryEpisodeService.cs` líneas 884-891: mismo patrón en el handler hermano.
- `CustomerController.cs` líneas 2362-2365: solo el caso `abandonedOrder` (se fue sin recibir la comida) llama `CompleteByOrderId(..., false)`.

**Descripción:**
Los episodios de historia vinculados a un cliente nunca se marcan como fallidos cuando ese cliente se va por otra vía (p. ej. grupo disuelto, fallo de ruta, salida tras comer). En la práctica el episodio puede quedar "activo" hasta que otro evento lo cierre.

**Impacto:** progresión narrativa que no avanza ni se cierra de forma predecible; sin efecto sobre mesas/sillas.

**Cómo reproducirlo:**
1. Activar un episodio de historia para un cliente (`StoryEpisodeService.Activate`).
2. Hacer que ese cliente salga sin llegar al punto de `abandonedOrder` (p. ej. disolviendo su grupo).
3. **Resultado esperado (bug):** el episodio sigue abierto (`StoryEpisodeService` no recibe ninguna notificación).

**Corrección propuesta:** implementar el cuerpo usando el campo que el propio `CustomerController` ya expone (`currentEpisodeOrderId`, accesible desde `CustomerController.cs` líneas 1011-1012 y 2375) llamando `CompleteByOrderId(customer.currentEpisodeOrderId, false)`; o desuscribir el handler si se decide que la salida nunca cierra episodios.

**SOSPECHA:** No verifiqué en runtime si algún otro sistema cierra esos episodios de forma indirecta.

---

### QC-06: Tres ganchos de afinidad nunca se ejecutan desde runtime — MENOR

**Evidencia archivo:línea:**
- `Assets/_Projet/Scripts/Save/CharacterAffinityService.cs` línea 208 (`ComputeBaseAffinity`): comentario "llamado desde CustomerManager", pero `grep` de `ComputeBaseAffinity` en todo `Assets/_Projet` solo devuelve su definición → **nadie lo llama**.
- `CharacterAffinityService.cs` línea 380 (`OnMemberSeated`): único resultado en el grep → nunca invocado (el que sí se invoca es `CustomerPartyController.NotifyMemberSeated`, `CustomerPartyController.cs` 69-74, que no llama al servicio).
- `CharacterAffinityService.cs` línea 405 (`OnMemberFinishedEating`): único resultado → nunca invocado.
- `CharacterAffinityService.cs` líneas 77-78: solo están suscritos `OnDishDelivered` y `OnCustomerServed`.
- `CharacterAffinityService.cs` líneas 221-231: la afinidad base máxima calculada sería 65 (30 gustos + 30 comidas + 5 arquetipo), pero nunca se almacena.
- `CustomerManager.cs` líneas 440-465: el bloque `AFINIDAD_ROMANCE` depende justo de esos puntajes (ver QC-01).

**Descripción:**
La afinidad solo crece con los deltas de entrega (+3) y servicio (+2..5 / -2). Sin la afinidad base ni los impulsos por sentarse/comer, llegar al umbral 90 exige decenas de comidas de la **misma pareja en la misma mesa**, lo que hace muy raro (y tardío) el disparador de parejas enamoradas… que es justamente el que revienta con QC-01.

**Impacto:** la mecánica de relaciones avanza mucho más lento de lo diseñado; además reduce (pero no elimina) la frecuencia del bloqueo QC-01.

**Cómo reproducirlo:**
1. Inspeccionar `CharacterAffinityService` en una partida con varias comidas de grupo: `GetAffinity` seguirá en valores bajos aunque los personajes compartan mesa repetidamente.
2. Comparar con el diseño documentado en `ComputeBaseAffinity` (que exige 65 puntos "gratis" al formar pareja).

**Corrección propuesta:**
1. Llamar `ComputeBaseAffinity(...)` al formar la pareja en `CustomerPartyController.Setup`/`PartyLifecycleRoutine` (con `store: true`).
2. Suscribir `OnMemberSeated` desde `CustomerPartyController.NotifyMemberSeated` y `OnMemberFinishedEating` desde `NotifyMemberFinishedEating`.
3. Revisar si el umbral 90 del bloque `AFINIDAD_ROMANCE` sigue siendo el correcto una vez corregido el flujo (y, por supuesto, corregir QC-01).

---

### QC-07: Sillas sin vincular quedan mal orientadas o huérfanas (modo construcción) — MENOR

**Evidencia archivo:línea:**
- `Assets/_Projet/Scripts/Restaurant/Table.cs` líneas 522-541 (`RegisterChair`): si `chairs.Count >= Capacity` devuelve `false` en la línea 534 → esa silla **no** recibe `UpdateChairFacing` (líneas 531/538) ni entra en `chairs`.
- `Assets/_Projet/Scripts/Restaurant/Chair.cs` líneas 92-115 (`AutoDetectAdjacentTable`): se ancla a la **primera** mesa vecina que acepte (recorre cardinales y diagonales en orden fijo), sin elegir la más cercana.
- `Chair.cs` líneas 14-21: si `attachedTable` sigue en `null` tras `Start`, la silla conserva la rotación con la que fue colocada.
- `Assets/_Projet/Scripts/Building/DiningLayoutPlan.cs` líneas 179-204 y 320-330: el plano canónico solo usa 4 sillas por mesa (igual que `Capacity`), por lo que el caso no aparece en el layout inicial.

**Descripción:**
En el plano inicial del comedor no hay conflicto, pero al construir/mover mobiliario el jugador puede colocar una quinta silla contigua a una mesa llena (no se vincula ni se orienta) o una silla diagonalmente contigua a dos mesas (se ancla a la primera que aparezca en el escaneo, que puede no ser la esperada). En ambos casos la silla queda con una orientación que no corresponde a la mesa a la que finalmente se sienta el cliente.

**Cómo reproducirlo:**
1. Modo construcción sobre `02_Restaurant.unity`: colocar una 5ª silla pegada a una mesa `table_wood` ya con 4 sillas.
2. Colocar una silla en la celda diagonal compartida entre dos mesas separadas por 1 casilla.
3. **Resultado esperado (bug):** la silla extra mantiene la rotación de colocación (puede quedar de espaldas a la mesa) y/o se asocia a la mesa equivocada; el comensal se sienta mirando al lado contrario.

**Corrección propuesta:**
1. En `Chair.AutoDetectAdjacentTable`, recorrer las 8 celdas vecinas **ordenadas por distancia al centro de la mesa** (`Table.gridPosition` + tamaño/2) en lugar de un orden fijo de arrays.
2. Permitir que una silla de más capacidad se oriente igualmente: llamar `UpdateChairFacing` aunque `RegisterChair` devuelva `false` por capacidad (o registrar en una lista de "sillas visuales no asignables").
3. Añadir test que, para cada `ChairSpec` de `DiningLayoutPlan.Chairs`, verifique `chair.rotationDegrees == DiningLayoutPlan.RotationDegreesFor(spec.side)` **después** de `Chair.Start` (el test actual `BuildAdjacencyEditModeTests.cs` 291-301 solo comprueba la rotación de colocación, previa a `UpdateChairFacing`).

---

## Puntos verificados SIN hallazgo (descartados)

1. **Orientación de sillas en el layout canónico**: `DiningLayoutPlan.RotationDegreesFor` (North=0, East=270, South=180, West=90, líneas 320-330) **coincide exactamente** con lo que calcula `Chair.UpdateChairFacing` (Chair.cs 65-86) para las 16 sillas del plano (mesas en (11,9)/(19,9)/(11,12)/(19,12), centros 11.5/19.5 × 9.5/12.5). Además `Table.RegisterChair` re-orienta las sillas ya serializadas (comentario de fix en Table.cs 527-531). **No encontré sillas mal orientadas en el estado inicial del restaurante.**
2. **Esperas infinitas**: no encontré ningún estado sin techo:
   - Comanda: timeout de 25 s con auto-confirmación (`CustomerController.cs` 1370-1383).
   - Comida: paciencia con `AdvancePatience` y `patienceTimeoutHandled` (`CustomerController.cs` 1412-1446, 1759-1774).
   - Caminata: máximo 3 replans + detección de bloqueo a 1,5 s (`CustomerController.cs` 2567-2625); el fallo libera la reserva sin teletransportar (1177-1201 y 1236-1240).
   - Grupo sin mesa: espera 0,2 s + 4 s y se retira (`CustomerPartyController.cs` 106-122); si `ReserveForParty` devuelve menos sillas que el tamaño, cancela y se va (128-133).
3. **Entrada/salida**: `entranceGridPos`/`exitGridPos` migrados a `(16,15)` (`CustomerManager.cs` 74-81), coherente con `DiningLayoutPlan.EntranceThreshold` (x 14..17, y 15) y con `CustomerEntranceProbe` (líneas 41-44). No hay apariciones fuera del edificio.
4. **Liberación de mesas/sillas en los flujos normales**: cliente individual (reserva en `CustomerController.cs` 1166-1169; liberación en 1185-1192, 2416-2419 y `ReleaseTableReference` 1049-1064); grupo normal (`NotifyMemberFinishedEating` 219-232 → `CancelPartyReservation` + `MarkDirty`); limpieza (`Table.FinishCleaning` 1515-1534 limpia `pendingDinerOrders`, `isReserved`, `needsCleaning`). No encontré mesas permanentemente reservadas en los caminos felices.
5. **Desconteo de clientes**: `ActiveCustomerCount` filtra referencias destruidas e inactivas (`CustomerManager.cs` 48-57), por lo que las huérfanas de QC-02 no bloquean la admisión ni el cierre del restaurante (`RestaurantOperatingManager.cs` 115-126).
6. **Tablero de comandas**: `GetActiveOrders` filtra por estado (`OrderBoardService.cs` 225-229) y hay purga al cargar escena (`OrderBoardService.cs` 82-91, 111-132); no vi cuadrados blancos ni cartas visibles huérfanas por este flujo.
7. **`TryBeginPayment`** (1777-1782) solo falla si `paymentCommitted` ya fue consumido en la misma vida del cliente, y se reinicia en cada `Setup`/`OnSpawnFromPool`/`OnReturnToPool` (955, 1006, 1130): no produce clientes atascados en `Paying`.

---

## Sospechas consolidadas (NO verificadas en runtime)

1. **QC-01 / QC-02 / QC-03**: toda la severidad se dedujo por lectura; no ejecuté Unity ni reproduje los casos en partida (la consigna prohíbe ejecutar Unity). Los tiempos de caminata y las probabilidades de disparo son estimaciones de código.
2. **Carrera entre reservas de mesa**: `TrySpawnCustomerParty` y `CustomerLifecycleRoutine` hacen check-then-act sobre `CanAccommodateParty`/`GetFirstAvailableChair` sin candado. Por lectura parece seguro (las secciones críticas no ceden entre `yield` y los spawns pasan por `admittingCustomers`), pero **no lo probé con dos grupos simultáneos**.
3. **Doble llamada a `Destroy` sobre el mismo GameObject**: `DisbandPartyAndLeave` agenda `Destroy(gameObject, 5f)` y, si los miembros pasan por `NotifyMemberFinishedEating` con `targetTable` aún no anulado, se podría agendar además `Destroy(gameObject, 3f)` (`CustomerPartyController.cs` 231 y 256). El orden resultante de Unity con dos agendas no está documentado; no lo verifiqué.
4. **`ServiceRecoveryPresenter`** (QC-04): confirmado por grep que no está conectado al runtime hoy; el riesgo es latente.
5. **`StoryEpisodeService`** (QC-05): no descarté que otro sistema cierre los episodios de forma indirecta.
6. **Retención de referencias huérfanas** en `activeCustomers` (derivada de QC-02): sé que no afecta al conteo, pero no medí el crecimiento de la lista en una sesión larga.

---

## Prioridad sugerida de arreglo

1. **QC-01** (BLOQUEANTE) — corrige la rama `AFINIDAD_ROMANCE` + guarda de conteo + `try/catch` en `SpawnLoop`. Es de las pocas regresiones que pueden dejar un servicio completo del juego (entradas de clientes) caído en una partida guardada.
2. **QC-02** (GRAVE) — desparentar/confirmar antes de destruir el grupo y garantizar `TriggerCustomerLeft`.
3. **QC-03** (GRAVE) — marcar la mesa sucia al disolver un grupo que ya comió.
4. **QC-06** y **QC-07** (MENOR) — conectar los ganchos de afinidad y robustecer el registro de sillas.
5. **QC-04** y **QC-05** (MENOR) — corregir antes de conectar el modal de rescate y de dar por cerrada la integración de episodios.
