# SERVICIO_E2E — runner PlayMode real del ciclo de servicio (Villa del Chef)

**Fecha:** 2026-12-19
**Alcance:** segundo runner PlayMode real en `02_Restaurant`, mismo patrón que
`FirstSessionSoloRestaurantePlayModeRunner` (`-executeMethod`, informe con PASS/FAIL por
etapa, `EditorApplication.Exit` solo en el runner raíz del lote).
**No se ejecutó Unity ni un compilador en este entorno** (la tarea lo prohíbe y esta sesión
no tiene shell): la validación es estática, releyendo cada línea editada y verificando por
grep cada miembro usado contra su declaración.

---

## PASO 0 — Terminar lo que quedó a medias

### Registro de DeepSeek (`Reports/L1_04/oc_SERVICIO_E2E_DS.log`)
El log fue revisado buscando líneas `Edit`/`Write`: el **único** cambio de código propio de
DeepSeek fue `Assets/_Projet/Scripts/Save/SaveManager.cs` (normalización de
`waitingDiners` en `NormalizeCollections`, hoy en `SaveManager.cs:889-891`). Está completo y
coherente con el resto del método. No creó el runner ni el informe.

`Reports/L4_12/AGY/REV_DEEPSEEK.md` señala una inconsistencia menor confirmada: `SaveData.NormalizeCollections()`
no normalizaba `waitingDiners`, `tableServings` ni `surfaceSlotHosts`, mientras que
`SaveManager.NormalizeCollections` sí. **Corregido** (ver «Bugs corregidos»).

### Registro de Codex (`Reports/L4_12/AGY/codex_servicio_e2e_out.txt`)
Alcanzó a: restaurar al cliente sentado que espera su plato (`CustomerController.CaptureWaitingDiner`/
`ResumeWaiting` + `CustomerManager.PopulateWaitingDiners/RestoreWaitingDiners`) y a corregir el
conteo de `DayStatsTracker` (`HandleQuestProgressMade`/`HandleCoinsEarned` con
`AdvancesAnyActiveQuest` y exclusión de `Reembolso`/`VentaMueble`). Ambos cambios están
completos en disco (revisados línea por línea). La lista completa de archivos tocados fue
revisada: `CustomerManager.cs` (corrige QC-01 con `SelectPartyTypes`, líneas 537-538),
`CustomerController.cs`, `SaveManager.cs`, `GameEvents.cs` (R34), `WorkerController.cs`,
`TutorialManager.cs`, `PhoneShopService.cs`, `DayStatsTracker.cs`, `DayStatsTrackerEditModeTests.cs`,
`Lanz2EditModeTests.cs`, `RestaurantPlayModeBatch.cs` y `FirstSessionSoloRestaurantePlayModeRunner.cs`.
Todos cierran correctamente y `Reports/L4_12/pass51/errores.txt` confirma «COMPILA» con
1348 pruebas (1344 pasan, 1 falla ajena ya resuelta, 3 omitidas).

`Reports/L4_12/pass51/errores.txt` además exige reemplazar el **esqueleto temporal**
`ServicioE2EPlayModeRunner.cs` (creado por el Director para compilar porque
`RestaurantPlayModeBatch.cs` ya lo referenciaba). **Eso es exactamente lo que se hizo**:
el esqueleto que lanzaba `NotImplementedException` fue sustituido por el runner real.

### Runner de primera sesión y TimeoutException en Inicialización
`RestaurantPlayModeBatch.Tick()` (líneas 139-141) ya informa exactamente qué falta antes del
timeout: `faltan=[{string.Join(", ", Missing())}]` con escena, frame y escala.
Verificación estática de que los singletons de `Missing()` son satisfacibles en
`02_Restaurant`:

| Singleton | Origen verificado |
| :-- | :-- |
| SaveManager, TutorialManager, QuestManager, CustomerManager, RecipeManager, InventoryManager, EconomyManager, BuildManager, DeliveryCounter, RestaurantOperatingManager | componentes serializados en `02_Restaurant.unity` (GUID buscado en la escena) |
| PhoneShopService | `RestaurantBootstrap.cs:545` → `PhoneUIController.EnsureInstalled()` → `PhoneUIController.cs:236` |
| KitchenActor.DefaultActor | `PlayerController.cs:91` agrega `KitchenActor` al jugador |

No se encontró un singleton imposible de satisfacer en la escena actual; si al correr vuelve
a fallar, el mensaje dirá cuál y en qué estado estaba.

---

## Runner construido

`Assets/_Projet/Scripts/Core/Editor/ServicioE2EPlayModeRunner.cs` (reemplaza el esqueleto).

- Se apoya en `RestaurantPlayModeBatch` (ya existente): es el lote raíz el que llama
  `EditorApplication.Exit`, abre `02_Restaurant`, escribe
  `Reports/L4_12/LANZ/servicio_e2e_playmode.txt` y re-entra en PlayMode por fases.
- El lote ya tenía el diseño de 3 fases (`Phase < 2`) y `SaveManager.LoadOrCreateData`
  ya leía el snapshot de `SessionState["VDC.Service.Snapshot"]` (`SaveManager.cs:363-372`).
  El runner es el que **escribe** ese snapshot al final de la fase 0.
- Como el lote llama `MoveNext()` sobre un iterador raíz (no es una corrutina de Unity),
  el runner ejecuta iteradores anidados con un pequeño ejecutor de pila (`RunNested`):
  `yield return Helper()` dentro de un helper funciona correctamente.
- Eventos observados: `GameEvents.OnCustomerServed`, `GameEvents.OnCustomerLeft` y
  `EconomyManager.OnCoinsEarned` (para auditar el desglose de monedas y `CoinSource`).

### Reparto por fases

| Fase | Escenarios |
| :-- | :-- |
| 0 (partida nueva en memoria) | 1 ciclo completo · 2 mesa sucia/bloqueo/limpieza jugador+ayudante · 3 grupo · 4 paciencia · preparación del guardado del 5 |
| 1 (carga del snapshot) | verificación del 5 + servicio del cliente restaurado · 6 tres clientes a la vez · 7 construcción durante el servicio |
| 2 (segunda carga del mismo snapshot) | idempotencia del 5: sin duplicados, sin doble recalentado, sin doble cobro y mesa sucia intacta |

### Escenarios y aserciones principales

1. **Ciclo completo de un cliente**: llega, se sienta, pide (`ConfirmOrderTaken`), se cocina
   de verdad (estación → preparación → cocción → retiro al mostrador), se entrega
   (`KitchenActor.RequestServeTable`), come, paga. Se audita: `CoinSource.Venta` == precio
   del plato (+ maestría), `CoinSource.Propina` == propinas, identidad
   `delta de monedas == suma del desglose`, `DayStatsTracker` (ingresos, propinas y comensales),
   y la comanda servida con su receta. Después: **el plato sucio queda en la mesa**, la mesa
   queda `Dirty` con `needsCleaning`, no ofrece sillas, y tras `Table.Interact()` (limpieza
   del jugador) vuelve a `Available`.
2. **Mesa sucia**: no admite clientes ni grupos, bloquea construcción y, con las demás mesas
   temporalmente reservadas, no se admite ningún cliente nuevo. Limpieza del jugador y del
   **ayudante contratado** (se instancia un `WorkerSO` real de `Resources/Workers` solo para
   la prueba y se despide al terminar). Sin reservas huérfanas en ninguna mesa y prueba
   directa de R19: `ReleaseReservations()` limpia `isCleaningReserved` e
   `isOrderTakingReserved` y cancela la tarea de cocina.
3. **Grupo de 2**: `TrySpawnCustomerParty(2)`, todos piden, todos comen y **cada uno paga su
   plato** (el diseño actual cobra por persona con bono de grupo en la propina), se van
   juntos publicando su salida, y la mesa queda sucia con **un plato sucio por comensal**.
4. **Paciencia**: cliente al que se le cocina el plato pero no se le sirve; al agotarse la
   paciencia recibe el evento con `satisfied = false`, no paga, la mesa se libera limpia y el
   plato cocinado **no queda huérfano** (sigue en el mostrador o pasó a refrigeración).
5. **Guardar/cargar a mitad de servicio**: al final de la fase 0 se guarda con un plato en el
   mostrador, un cliente sentado esperando y una mesa sucia con platos; el snapshot se
   escribe en `SessionState`. Las fases 1 y 2 verifican tras cargar: saldo idéntico (sin
   doble cobro), un único plato por receta (sin duplicados), `reheatCount` intacto (sin
   doble recalentado), cliente restaurado con la misma receta, mesa sucia aún sucia y con
   el mismo número de platos sucios. En la fase 1 además se sirve al cliente restaurado
   (pago real) y en la fase 2 se repite la carga para probar idempotencia.
6. **Tres clientes a la vez**: se fuerzan 3 mesas distintas, los tres piden, y cada plato se
   cocina y entrega a su cliente; el pago de cada uno se observa individualmente (si un
   plato se cruzara, el pago esperado de ese cliente nunca llegaría y el escenario falla).
   Además se comprueba que la comanda servida coincide con la receta pedida.
7. **Construcción durante el servicio**: con un cliente sentado, `SellObject` y
   `StartMovingObject` sobre su mesa deben quedar bloqueados sin reembolso, sin perder al
   cliente y sin activar el modo construcción; se repite con la mesa sucia con plato antes
   de limpiarla.

---

## Bugs corregidos

| ID | Archivo:línea | Problema | Corrección |
| :-- | :-- | :-- | :-- |
| SE-01 | `Assets/_Projet/Scripts/Save/SaveData.cs:550-552` | `NormalizeCollections()` no inicializaba `waitingDiners`, `tableServings` ni `surfaceSlotHosts`; un save viejo podía dejar `null` y fallar al restaurar el servicio en curso (inconsistencia con `SaveManager.NormalizeCollections`, `SaveManager.cs:889-891`). | Se agregaron las tres normalizaciones null-safe. |
| SE-02 | `Assets/_Projet/Scripts/Core/Editor/SaveDictionarySerializationTests.cs:341-358` | Sin cobertura de la normalización anterior. | Nuevo test EditMode `SaveData_NormalizeCollections_InitializesServiceLists`. |
| SE-03 | `Assets/_Projet/Scripts/Core/Editor/ServicioE2EPlayModeRunner.cs` | Esqueleto temporal del Director que lanzaba `NotImplementedException`; el lote ya lo referenciaba. | Runner real con los escenarios 1-7 en 3 fases de PlayMode. |

### Verificado sin cambios (ya corregido por pasadas anteriores de esta tarea)

- QC-01 (rama de afinidad romántica dejaba `selectedTypes` vacío): corregido en
  `CustomerManager.cs:537-538` con `SelectPartyTypes(selectedFriends)` y guarda de tamaño.
- QC-02 (padre del grupo destruido antes de que los miembros salieran):
  `CustomerPartyController.DetachDepartingMembers` (`CustomerPartyController.cs:236-242`) y
  desagüe de salida verificado por el escenario 3.
- QC-03 (grupo abandonado dejaba mesa `Available` con vajilla sucia):
  `DisbandPartyAndLeave` marca `MarkDirty` si hay platos servidos
  (`CustomerPartyController.cs:250-255`).
- Persistencia térmica del mostrador y plato huérfano (FIX_DESPACHO): verificado por los
  4 tests de `DespachoPersistenciaEditModeTests` en pass51.

---

## Observaciones sin cambio (documentadas, no son FAIL)

- `CustomerPartyController` documenta «propina grupal (+25%)», pero el cobro real suma
  **+2%** de bono social (`CustomerController.cs:1590-1593`). No se cambió ninguna fórmula
  de economía: el escenario 3 valida el comportamiento real (pago por persona) y no el
  comentario.
- Para que el E2E mida el servicio y no la logística, `CookForCustomer` abastece insumos
  (primero compra real por el teléfono y, si la cadena de frío entrega una variante
  congelada o falta un insumo intermedio, los agrega al inventario) y, si la receta elegida
  al azar no es preparable con la cocina actual, la reasigna a otra receta preparable del
  menú. La paciencia se da por amplia en los escenarios de servicio (el escenario 4 prueba
  la paciencia real).

---

## Cómo lanzar el runner

```
Unity.exe -batchmode -quit -projectPath "<ruta del proyecto>" \
  -executeMethod VillaDelChef.EditorTools.ServicioE2EPlayModeRunner.RunFromBatch \
  -logFile "<ruta del log>"
```

- Menú equivalente en el editor: `Tools > Villa del Chef > QA > Servicio E2E (PlayMode)`.
- Salida: `Reports/L4_12/LANZ/servicio_e2e_playmode.txt` (una línea `PASS <etapa> <detalle>`
  por aserción y `FAIL <etapa> | <motivo>` con el stack si algo falla).
- El proceso sale con código 0 si las 3 fases pasan y 2 si falla (lo controla
  `RestaurantPlayModeBatch`, único dueño de `EditorApplication.Exit`).

---

## Estado: qué quedó listo y qué falta

**Listo**
- Runner real de los 7 escenarios en 3 fases PlayMode, sin esqueleto ni `NotImplementedException`.
- Snapshot de guardado a mitad de servicio escrito por el runner y verificado en dos cargas.
- Normalización de las listas de servicio del save + test EditMode.
- Revisión de todos los archivos dejados a medias por DeepSeek/Codex: compilan y están completos.

**Falta (requiere correr Unity)**
- Ejecutar el runner en Unity 6 batch por el Director y devolver
  `Reports/L4_12/LANZ/servicio_e2e_playmode.txt`: si algún escenario falla, se corrige el código
  del juego (nunca debilitando la prueba) y se agrega prueba EditMode si aplica.
- No fue posible compilar con Roslyn en esta sesión (sin shell); la verificación de este
  entregable es estática. Cualquier error de compilación que aparezca al correr se corrige en
  la siguiente pasada con el log de Unity.

---

## Corrección pago (FIX_E2E_PAGO)

**Síntoma observado** (`Reports/L4_12/servicio_out.txt`): 27 PASS y luego
`FAIL Esc1: pago ... la comanda del cliente se sirvió con su receta` en
`ServicioE2EPlayModeRunner.cs` (antes línea ~796).

**Diagnóstico (¿bug del juego o del runner?)**

- `CustomerController.WaitEatPayAndLeave`: al terminar de comer y antes de acreditar el
  pago, el juego consume el plato con `assignedTable.MarkSlotEaten(this)` y
  `personalDish = null` (`CustomerController.cs:1721-1725`); recién después emite
  `GameEvents.TriggerCustomerServed(this, true)` (`CustomerController.cs:1763`).
- `Table.MarkSlotEaten` → `TransitionSlotToEmptyDirty` destruye el `DishInstance`
  (`Table.cs:1372-1412`): deja el plato vacío/sucio persistente y libera el objeto.
  `DinerOrderInfo.deliveredDish` queda apuntando a un `MonoBehaviour` destruido (null de Unity).
- La orden en sí permanece en `pendingDinerOrders` hasta la limpieza
  (`Table.FinishCleaning`, `Table.cs:1539`) o hasta la salida de un miembro de grupo
  (`CustomerController.cs:2462`; `CancelCustomerReservation` solo la retira en salidas
  sin consumo o fallos de camino, `Table.cs:815-817`).
- **Conclusión: el comportamiento del juego es correcto** (el comensal come, el plato se
  consume y la mesa queda sucia hasta limpiarse). El error era del runner: leía
  `table.pendingDinerOrders`/`deliveredDish` **después** del pago, cuando el plato entregado
  ya no existe como objeto Unity.

**Corrección aplicada** (`Assets/_Projet/Scripts/Core/Editor/ServicioE2EPlayModeRunner.cs`)

1. `ServeAndWaitPayment`: la `DinerOrderInfo` servida, el `recipeID` pedido y el `recipeID`
   del plato entregado se capturan **en el momento de la entrega** (tras completarse
   `RequestServeTable`, antes de esperar el pago). La aserción «la comanda del cliente se
   sirvió con su receta» se evalúa ahí; tras el pago se verifica sobre la captura
   (`servedOrder.isServed` y los IDs guardados), que sigue siendo válida aunque la mesa
   retire la orden o el plato se haya consumido.
2. Mismo patrón en Esc3: `party.members` se copiaba tarde, pero `CustomerPartyController` se
   destruye 3-5 s después de cerrar el servicio. Ahora se capturan `partyMemberCount` y
   `partyMembers` al reservarse la mesa y se usan en los bucles y en el conteo de platos sucios.
3. Esc6: la comprobación de `personalDish` tras el pago ahora tolera que el cliente ya se
   haya retirado (`!CustomerAlive(m) || m.personalDish == null`), evitando un
   `MissingReferenceException` por una carrera de un frame.

**Verificación**: estática (sin ejecutar Unity, como pide la tarea). Cada miembro usado
(`pendingDinerOrders`, `DinerOrderInfo.recipe/isServed/deliveredDish/customer`,
`DishInstance.recipeData`, `CustomerController.orderedDish/personalDish`, `party.members`)
fue localizado por grep en su declaración pública y cada línea editada se releyó. El juego
no se modificó: solo el runner de QA.

---

## Corrección grupo (FIX_E2E_GRUPO)

**Síntoma** (`Reports/L4_12/servicio2_out.txt`, 74 PASS): después de cocinar y pedir la
entrega del miembro 1 del grupo, `FAIL Esc3 miembro 1: entrega | TimeoutException:
Timeout esperando: cliente comiendo` (`ServicioE2EPlayModeRunner.WaitFor`).

### ¿El grupo come junto o cada uno al recibir su plato? (análisis del código)

**Cada comensal come en cuanto recibe su plato; el grupo solo se sincroniza para irse.**

- `CustomerController.ReceiveDish` (`CustomerController.cs:2324`) pasa al comensal a
  `CustomerState.Eating` de inmediato, sin consultar al grupo.
- `CustomerController.WaitEatPayAndLeave` (`CustomerController.cs:1542-1572`) hace la
  pausa de `eatingDuration` y el pago por miembro. `partyController.NotifyMemberServed`
  (`CustomerController.cs:1548`) solo informa al grupo.
- `Table.FulfillDinerOrder` (`Table.cs:918-936`) y
  `CustomerPartyController.NotifyMemberServed` (`CustomerPartyController.cs:179-198`)
  ponen la **mesa** en `TableState.Eating` cuando todos los pedidos están servidos: es
  estado visual de la mesa, no un bloqueo del comensal.
- La espera grupal existe recién al salir: `CustomerController.cs:1786-1791` espera
  `partyController.hasFinishedEating` después de pagar.
- `Table.tableCoordinatedDish` (`Table.cs:646`) y `partyCoordinatedDish`
  (`CustomerPartyController.cs:48`) solo armonizan **qué receta pide el acompañante**
  (`CustomerController.GetTableCompanionDish`/`RegisterTableLeadDish`,
  `CustomerController.cs:1970-2040`); no sincronizan el comer.

### Causa del fallo (supuesto del runner, no bug del juego)

`KitchenActor.RequestServeTable` (`KitchenActor.cs:185-223`) no sirve "al cliente que el
runner observa": recorre `table.pendingDinerOrders` y entrega el plato al **primer**
comensal cuyo pedido pendiente coincide con un plato listo del mostrador. El grupo armoniza
sus pedidos y `RecipeManager.ChooseOrderRecipe` da 35% de pedir exactamente lo mismo que el
acompañante (`RecipeManager.cs:510-525`), así que dos miembros pueden pedir el mismo plato:
el plato cocinado para el miembro 1 puede entregarse al miembro 2. El runner esperaba
"comiendo" en el miembro 1 y expiraba a los 20 s aunque el miembro 2 estuviera comiendo.

### Corrección aplicada (`ServicioE2EPlayModeRunner.cs`, solo QA)

1. Esc3 ahora **cocina todos los platos del grupo primero** (`CookForCustomer` por
   miembro) y **después sirve un plato por miembro** (`ServePartyDishAndWaitPayment`).
2. Tras cada entrega se identifica al **receptor real** (el miembro que salió de
   `WaitingForFood` hacia `Eating`/`Paying`, excluyendo a los ya auditados) y se audita su
   pago con `AuditDeliveryAndPayment` (comanda servida, plato entregado con su receta,
   venta, propina, monedas y `DayStatsTracker`), compartido con Esc1/Esc5/Esc6/Esc7.
3. Los eventos de servicio del grupo se registran aunque el pago llegue mientras se
   identifica al receptor (`partyServedCustomers`/`partyServedSatisfaction`,
   `TryGetPartyServed`), evitando perder el evento por una carrera de un frame.
4. `CookForCustomer` abre su etapa con `Begin(stage + ": cocina")`: antes la primera
   aserción de cocina heredaba la etapa anterior y el informe mostraba
   "miembro 2: comanda" en líneas del miembro 1.

### Sin colgarse si un miembro nunca es servido

- **En el juego**: el miembro no servido sigue en `WaitingForFood` con su paciencia
  (`CustomerController.AdvancePatience`, `CustomerController.cs:1822-1838`); al agotarse
  (`CustomerController.cs:1468-1499`) se llama a
  `CustomerPartyController.DisbandPartyAndLeave` (`CustomerPartyController.cs:244-269`),
  que cancela la reserva, marca la mesa sucia si hubo platos servidos y llama
  `LeaveRestaurant()` en cada miembro. Eso corta también (`StopAllCoroutines`) la espera
  `hasFinishedEating` del miembro que ya pagó (`CustomerController.cs:1786-1791`), así que
  el grupo termina por paciencia y no queda colgado.
- **En el runner**: todas las esperas son `WaitFor(..., timeout)`; una entrega que no
  llegue a nadie falla con "receptor del plato servido" en 20 s y el lote termina, nunca
  espera infinito.

### Revisión de Esc4-Esc7

- Esc4 (paciencia) no entrega platos: no aplica.
- Esc5 (cliente restaurado), Esc6 (tres clientes) y Esc7 (construcción) sirven con un solo
  comensal por mesa (`ServeAndWaitPayment`): `RequestServeTable(table)` es inequívoco en
  esas mesas y Esc6 además fuerza mesas distintas (`usedTables`). No requieren cambios.

**Verificación**: estática (sin ejecutar Unity ni compilador en esta sesión). Se releyó
cada línea editada del runner y cada miembro usado (`currentState`, `orderedDish`,
`maxPatience`, `assignedTable`, `pendingDinerOrders`, `DinerOrderInfo.customer/recipe/
isServed/deliveredDish`, `KitchenActor.DefaultActor/IsBusy/RequestServeTable`,
`party.members/targetTable`, `DayStatsTracker.Income/Tips/CustomersServed`) fue localizado
por grep en su declaración. No se modificó ninguna lógica del juego (Table,
CustomerController y CustomerPartyController quedan intactos): solo el runner de QA.
