# Villa del Chef · Revisión de código de juego del 20 de diciembre de 2026

**8 hallazgos, 4 de severidad alta y 4 de severidad media.** Priorizaría proteger el respaldo y comprobar la recuperación de platos y comandas antes de continuar una partida real.

Revisión estática con `git status`, `git log`, `git diff` y lectura de los archivos actuales. El último commit visible es `4c358f1e` del 16 de diciembre. El diff acumula varios días y no permite fechar cada cambio. Revisé los flujos solicitados, incluido `RuntimeLifecycle.cs` sin seguimiento. Distingo los problemas de integración cuando el fallo también depende de código anterior. Sin ejecución de Unity ni de pruebas. Las referencias relativas parten de `Assets/_Projet/Scripts/`.

## Severidad alta

### 1. Un guardado principal vacío pero válido como JSON reemplaza el respaldo bueno

**`Save/SaveManager.cs:345-358,398-415,521-527,777-781,821-834`**

Con un principal que contiene `{}` y un `.bak` válido, `ReadSave` acepta el objeto, lo interpreta como versión 1 y marca la partida como iniciada. La carga no lanza una excepción y nunca llega a la recuperación del respaldo. La migración persiste los valores iniciales y antes copia el principal vacío sobre el `.bak`. La copia previa a la migración también procede del principal vacío. Se pierde la vía automática de recuperar el progreso incluso sin pulsar Guardar.

### 2. El plato que lleva el chef desaparece al continuar con mobiliario guardado

**`Restaurant/DeliveryCounter.cs:122-128,184-213,560-572` · `Building/BuildManager.cs:138-149,170-173,1425-1444,1497-1505` · `Cooking/KitchenActor.cs:689-706`**

Guardar con un plato en manos de un `KitchenActor`, el mostrador vacío y `hasSavedFurnitureLayout = true`. Al continuar, el mostrador de escena ejecuta `Start`, reconstruye el plato como hijo suyo y vacía `kitchenCarriedDishes`. Un fotograma después, el constructor destruye ese mostrador móvil y crea otro. El segundo lee ambas listas vacías porque el primero nunca trasladó la entrada a `deliveryCounterDishes`. El siguiente guardado consolida la pérdida. El mostrador original está activo y es móvil en `Assets/_Projet/Scenes/02_Restaurant.unity:26676-26718`.

### 3. Un solo mueble sin resolver impide recuperar comensales y guardar el servicio posterior

**`Building/BuildManager.cs:1370-1371,1397-1425,1477-1486` · `Managers/CustomerManager.cs:114-115,135-141` · `Save/SaveManager.cs:899-920`**

Continuar una partida antigua con mesas válidas y un mueble cuyo identificador ya no resuelva el catálogo. Se reconstruye la parte disponible, pero `complete` queda en falso y `FurnitureLayoutInitialized` nunca se activa. La corrutina de comensales espera indefinidamente mientras la de nuevas llegadas puede funcionar al abrir. Los guardados posteriores omiten estaciones, mostrador, mesas, comensales, superficies y trabajos. El jugador puede gastar ingredientes y guardar el inventario actualizado sin conservar los platos producidos. El bloqueo pensado para preservar el plano se extiende a todo el servicio.

### 4. QC-05 queda desconectado en el arranque del juego

**`StoryEpisodes/StoryEpisodeService.cs:19,37-49,71-75,84-98` · `Customers/CustomerController.cs:1296-1316` · `Managers/CustomerManager.cs:165-170` · `Core/RestaurantBootstrap.cs:242-285`**

Al abrir el restaurante y sentar a un cliente individual elegible, la activación exige que exista `StoryEpisodeService.Instance`. La propiedad solo se asigna en `Awake`. No encontré creación del componente en el código de juego ni referencias a su GUID `8c30ac659db97e14586e2d0db7976130` en escenas o prefabs de Assets. Con el arranque disponible se omite la selección narrativa y tampoco se instala el manejador de salida ni se descartan las órdenes irrecuperables. Es una brecha de integración previa que impide que opere la corrección revisada.

## Severidad media

### 5. Una comanda recuperada existe en la mesa y falta en el tablero

**`Managers/CustomerManager.cs:158-161` · `Customers/CustomerController.cs:1452-1459,1847-1851` · `UI/OrderBoardService.cs:136-177,288`**

Con el tablero activo, guardar mientras un cliente individual espera comida y continuar en una sesión nueva. `ResumeWaiting` registra el pedido en la mesa y marca `orderEventPublished = true` sin incorporarlo al tablero. La única llamada a `RegisterOrUpdateOrder` está en el manejador de `OnCustomerOrdered`. El tablero omite la tarjeta y, al servir, no encuentra una entrada de esa sesión para emitir `OnOrderFinalized`. La mesa sí permite atender al cliente. Conviene reconstruir la entrada sin volver a acreditar una comanda nueva.

### 6. QC-06 recompensa a una pareja que se marcha sin comer

**`Customers/CustomerController.cs:1496-1498,2343-2346,2407-2414,2459-2471` · `Customers/CustomerPartyController.cs:231-237,279-301` · `Save/CharacterAffinityService.cs:299-326,419-439`**

Sentar a dos clientes y dejar vencer la paciencia del primero sin servir ningún plato. El servicio fallido resta 2 puntos. Al disolver el grupo, cada miembro con mesa asignada llama a `NotifyMemberFinishedEating` durante la salida aunque `hadEaten` sea falso. El conjunto evita repetir al mismo miembro, pero los dos son distintos. Cada llamada suma 2 a la pareja. Lejos de los límites de puntuación, el abandono deja **+2 netos** incluso sin contar el bono por sentarse.

### 7. QC-06 asigna el bono por sentarse según el orden de llegada

**`Customers/CustomerPartyController.cs:69-74` · `Save/CharacterAffinityService.cs:394-411`**

En un trío que se sienta en orden A, B, C, las llamadas de A y B se descartan porque `party.isSeated` sigue en falso. Al llegar C solo se procesan A–C y B–C. A–B recibe cero aun compartiendo mesa. Cambiar únicamente quién llega último cambia la relación que queda fuera. En un grupo de ocho se premian 7 de las 28 parejas.

### 8. Restaurar el mostrador vuelve a publicar platos guardados como recién cocinados

**`Restaurant/DeliveryCounter.cs:184-209,248-265` · `Building/BuildManager.cs:148-149,1425-1444` · `Narrative/ChapterEventBridge.cs:145-151` · `Narrative/Chapters/Chapter01_02_PrimerFuego.cs:107-114,153-163`**

Con CH01 completo, el puente de eventos y CH02 inicializados, continuar con un plato listo en `deliveryCounterDishes`. Tanto `AddDish` como la ruta de desborde emiten `OnDishReady` al restaurar. El puente lo convierte en `OnRecipeCooked` y CH02 incrementa su contador sin una nueva cocción. Con plano guardado, el mostrador reconstruido vuelve a leer la misma lista, por lo que el evento puede emitirse dos veces en la misma carga. El origen es la publicación durante la restauración, independientemente del número de suscripciones.

## Resto del alcance

No identifiqué otro fallo concreto atribuible a las guardas de cierre de `RuntimeLifecycle`, pool, clientes, cocina, trabajadores, mostrador, sockets, teléfono y guardado. En `LanDiscoveryBeacon.cs:85-90` el cambio condiciona la persistencia a que sea raíz. No usa `RuntimeLifecycle`. Tampoco encontré una doble suscripción demostrable, una regresión funcional del mesón norte o un bloqueo de interacción por los iconos ocultos y el contraste del teléfono. La posición y legibilidad visual quedan sin validar en ejecución.

En QG-09 ambas cargas aplican el límite de 28 800 segundos al valor de `OfflineSecondsElapsed`. QG-10 delega la normalización en `SaveData` y QG-11 conserva el valor verdadero de cualquiera de las dos grafías de campaña. El hallazgo 1 ocurre antes de poder distinguir una partida antigua legítima de un objeto sin datos de juego.
