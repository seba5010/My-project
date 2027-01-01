# Revisión 284: un día de trabajo en el restaurante

Revisión solo por lectura de código. No se ejecutó nada ni se cambió código del juego. Rutas relativas a `Assets/_Projet/Scripts`.

## Fallas confirmadas

### 1. La venta se pierde si el jugador sale con un cliente comiendo o esperando la cuenta (alta)

**Dónde**
- `UI/PauseMenuUI.cs:1032`: guarda y carga el menú principal sin cobrar.
- `Managers/CustomerManager.cs:417`: `OnDestroy` devuelve los clientes al pool sin cobrar.
- `Economy/RestaurantPayments.cs:309-315`: `ChargeWaitingTables` solo se llama al pausar o cerrar la app, y solo cobra `Bill == Waiting` o `Writing`.
- `Customers/CustomerController.cs:2146`: solo se guarda al comensal en `WaitingForFood`.
- `NPC/RestaurantExitDoorTrigger.cs:146`: mismo caso al salir a la ciudad (nivel 5).

**Caso A (menú principal)**
1. Se sirve un plato. El cliente está comiendo o pidiendo la cuenta.
2. El jugador abre la pausa, elige guardar y volver al menú.
3. Al continuar la partida, la mesa aparece sucia (`Restaurant/Table.cs:2089`) y el cliente ya no está.

**Caso B (cerrar la app)**
1. El cliente está en los 6 s en que come, todavía con `Bill == None`.
2. El jugador cierra o minimiza el juego y el sistema mata la app.
3. `ChargeWaitingTables` lo salta y no se guarda como comensal.

**Qué pasa:** se gastaron los ingredientes y no entra el pago, la propina, la experiencia ni la maestría.
**Qué debería pasar:** quien ya recibió su plato paga antes de guardar, como ya se hace al minimizar con la cuenta pedida.

**Arreglo mínimo**
- En `ChargeWaitingTables`, cobrar a todo el que esté en `currentState == CustomerState.Eating`. Ese estado cubre también la espera de la cuenta y la escritura de la boleta.
- Hacerlo accesible desde fuera y llamarlo en `PauseMenuUI` y en `RestaurantExitDoorTrigger` antes de `SaveGame()`.
- No moverlo a `OnDestroy`: ahí el guardado ya se hizo y los objetos se están destruyendo.
- Si el guardado falla y el jugador se queda, esos clientes ya habrán pagado y se irán. Es aceptable, pero conviene saberlo.

### 2. Un plato que termina de cocinarse con el juego cerrado no cuenta para la misión (baja)

**Dónde:** `Cooking/CookingStation.cs:589` (`RestoreStationState`). El progreso de `CookDishes` y `RecordCookedDish` solo ocurren en `OnCookingFinished` (línea 434).

**Caso**
1. Hay una misión de cocinar una receta.
2. El jugador pone el plato al fuego y sale antes de que esté listo.
3. Vuelve cuando el tiempo ya pasó: la estación se restaura directo como plato listo.
4. Lo retira y lo sirve.

**Qué pasa:** la misión no avanza. Tampoco se enlaza el plato a las misiones de entrega de recetas de descubrimiento automático.
**Qué debería pasar:** cuenta igual que si hubiera terminado con el juego abierto.

**Arreglo mínimo:** si `e.isCooking` era verdadero, el plato quedó listo al restaurar y no está quemado, dejar una marca pendiente. Aplicarla en `RestorePendingQuestLinks`, cuando `QuestManager.QuestsLoaded` sea verdadero, con `RecordCookedDish(finishedDish)` y `TriggerQuestProgressMade(QuestType.CookDishes, …)`.

## Dudosas (no las doy por fallas)

- **Grupos al guardar y volver:** `CaptureWaitingDiner` excluye a los grupos (`CustomerController.cs:2146`). Un grupo que esperaba comida desaparece al recargar. No se pierde un pago de algo ya consumido fuera del caso 1, y puede ser una decisión para no complicar el guardado.
- **Extra por cobrar a mano:** `quickTip` de `RestaurantPayments` vive solo en memoria. Tras recargar, el efectivo pendiente se conserva, pero `COBRAR` ya no da el extra. El monto es chico.

## Revisado sin encontrar fallas

- **Mesas, sillas y estaciones:** no se puede mover, vender ni guardar una mesa, silla, estación o mesón en uso. Al despedir o cambiar al ayudante se sueltan sus reservas antes de destruirlo.
- **Cierre con gente adentro:** quien come paga, quien espera se va y libera su mesa.
- **Cocina:** los ingredientes se descuentan al confirmar, no al empezar a preparar. Las elaboraciones de la mesa de amasado se restauran aunque no estén en el catálogo de crafting.
- **Caja y banco:** efectivo y tarjeta pendientes quedan en la partida. Los cierres diarios del banco y las cuentas no se repiten el mismo día.
- **Trabados:** las rutas de clientes y ayudante tienen reintentos con límite y salida sin teletransporte.
- **Eventos:** en las carpetas pedidas no encontré suscripciones a `GameEvents` sin su desuscripción.

La revisión cubre los recorridos de arriba. No leí línea por línea los archivos de planificación, diálogos, reseñas ni los cálculos de banco y préstamos.

## ARREGLOS (2026-12-27)

### 1. Venta perdida al salir: arreglada
- `RestaurantPayments.CobrarMesasServidas()` cobra a todos los que están en `Eating` (comiendo, cuenta pedida o escribiéndose) con `RequestClosingExit()`: mismo pago, propina, experiencia, boleta y estadísticas. El cliente queda saliendo, así que una segunda llamada no cobra. En VS de arena no hace nada. Reemplaza a `ChargeWaitingTables`.
- Se llama antes de guardar en: volver al menú, "salir" del menú de pausa, puerta a la ciudad, minimizar (`OnApplicationPause`), perder el foco (`OnApplicationFocus`, nuevo) y cerrar (`Application.wantsToQuit` y `OnApplicationQuit`).
- Orden frente a `SaveManager`: en los avisos del sistema la caja cobra y guarda ella misma, así da igual si `SaveManager` guardó antes. `wantsToQuit` llega antes de cualquier `OnApplicationQuit`. Si aun así `SaveManager` ya cerró la partida, no cobra (no quedaría guardado).
- Si guardar falla al volver al menú, el jugador se queda con esos clientes ya cobrados y saliendo: no se cobra dos veces.
- Grupos: paga cada integrante que ya tenía su comida, como hoy.

**Para decidir:** por el aviso de foco, en PC (y en el editor) cambiar de ventana hace que quienes comen paguen y se vayan de inmediato; en Android puede pasar con un diálogo de permisos o la barra de notificaciones. Si no se quiere, basta quitar `OnApplicationFocus` de `RestaurantPayments` (en Android la pausa ya cubre minimizar).

**Otros caminos que descargan el restaurante:** cargar partida y partida nueva solo se hacen desde el menú principal, al que se llega por la pausa (ya cobra; partida nueva además borra todo). La pelea del VS (Junta3) es una capa sobre la misma escena y no descarga nada. No encontré otro camino que pierda ventas.

### 2. Plato terminado con el juego cerrado: arreglado
- Al restaurar una estación guardada cocinando y que ya está lista, se anota una vez en la misión de cocinar y en `RecordCookedDish`. Al volver a guardar queda como listo, así que no se repite.
- El registro de platos (`dishesCookedTotal`) ya se sumaba al dejar el plato en el mesón; no se dispara otro aviso. Los insumos no pasan por el mesón, así que para ellos sí se avisa al restaurar.
- Un plato que se quemó con el juego cerrado no cuenta.
- `QuestManager.Start`: la suscripción al avance de misiones va ahora antes de cargarlas; si no, el aviso se perdía.
- Visto y **no tocado**: con el juego abierto, `dishesCookedTotal` suma dos veces cada plato de mesón (al terminar en la estación y al dejarlo en el mesón, porque `pendingDishReady` sigue en `true`).

### 3. Grupos esperando comida: sin cambios
`CaptureWaitingDiner` no guarda grupos, así que al recargar el grupo desaparece. Ingredientes: no se pierde lo que aún no se cocinaba; lo cocinado sigue en la estación, en el mesón o en la mano del chef. Lo ya servido en esa mesa queda como vajilla sucia (a esos integrantes ahora sí se les cobra). Reputación: no hay castigo. Se pierde la venta, propina y experiencia de quienes todavía no recibían su plato.

### Pruebas
- `Core/Editor/VentaAlSalirEditModeTests.cs` (6 casos: comiendo, cuenta pedida, escribiéndose, sin comida, dos llamadas, grupo).
- `precompila.py`: Assembly-CSharp, Jugador-PC, Jugador-Android y Assembly-CSharp-Editor con 0 errores.
- **No probado:** las pruebas no se ejecutaron (sin Unity); tampoco minimizar/cerrar en un aparato real, el orden de los avisos, ni el caso 2 (no tiene prueba).
