# Revisión 6 · Ayudante de Villa del Chef

21 de diciembre de 2026 · Revisión estática del árbol de trabajo compartido. Leí los informes FIX_AYUDANTE_ID, FIX_AYUDANTE_DUMMY, FIX_AYUDANTE_RUTINAS y FIX_AYUDANTE_2, los cambios integrados, las pruebas y el registro existente de pass62. No ejecuté Unity, compilación ni pruebas. Las rutas de C# parten de `Assets/_Projet/Scripts/`.

**Resultado.** El bloqueo de compilación de H06 reapareció en la última versión leída. Encontré dos problemas de integración, uno de ellos con riesgo de perder un plato, y un problema de preparación de una prueba EditMode. Sigue pendiente H03, ya descrito en la auditoría anterior. No encontré una llamada por fotograma a `ResolveByID`.

## Hallazgos de integración

### 1. Alta · El relevo puede destruir el plato que el ayudante lleva a la mesa

**Ubicación.** `Managers/WorkerManager.cs:127-142,225-231`, `Workers/WorkerController.cs:191-194,228-241,1074-1087`, `Restaurant/DeliveryCounter.cs:257,281-285,398-403,591-603`.

**Escenario.** Mientras el ayudante camina del mostrador a la mesa con un plato, retirarlo desde Personal o contratar a otro Friend. H04 y la reconciliación de H09 pasan por `DespawnWorker`. Este devuelve antes de desactivar al personaje únicamente el plato de `KitchenActor.CarriedDish`. En una entrega autónoma el plato está en `WorkerController.carryingDish` y es hijo del ayudante o de su soporte.

**Impacto.** La primera devolución de ese plato sucede dentro de `OnDisable`, durante `SetActive(false)`. El mostrador lo agrega a la lista y acto seguido intenta cambiarle el padre. Unity puede rechazar ese cambio mientras se desactiva la jerarquía. Si queda unido al ayudante, se destruye con él y la referencia destruida sigue contando para `HasSpace()`. El propio `Cooking/KitchenActor.cs:72-100` ya contempla esta restricción. La secuencia de llamadas está verificada en código. Falta reproducir el efecto en el motor.

El orden del guardado importa. Al contratar, `UI/HelperIntroDialogUI.cs:477-484` reconcilia y después guarda. Al retirar, `UI/StaffMenuUI.cs:250-254` hace lo mismo. Si el plato se destruye al final del fotograma, un guardado posterior lo omite porque `Restaurant/DeliveryCounter.cs:158-163,178-184` descarta referencias destruidas y el anterior ayudante ya salió de la lista.

**Corrección sugerida.** Liberar la tarea y devolver también el plato autónomo con el objeto aún activo, antes de retirarlo de la lista y desactivarlo. Comprobar tras un fotograma que queda exactamente un plato válido en el mostrador, que la comanda vuelve a estar disponible y que se conserva la capacidad correcta, incluso con desborde.

### 2. Media · Una selección inválida figura como contrato activo y excluye a un cliente

**Ubicación.** `Save/SaveData_Chapters.cs:71-83`, `Managers/WorkerManager.cs:205-217,225-233`, `UI/StaffMenuUI.cs:129-130,168-173,218-221`, `Managers/CustomerManager.cs:166-180,202-204,411-424`.

**Escenario.** Cargar una partida antigua con protagonista Alex y `selectedHelperCharacterID = "zack"`. El recurso existe y permite aparecer como cliente, pero tiene `selectableAsHelper: 0` en `Assets/_Projet/Resources/Characters/zack.asset:15-19`. H02 devuelve contrato falso y H09 retira al trabajador.

**Impacto.** Personal resuelve el recurso directamente y muestra «Ayudante de Cocina Activo». El filtro de nuevas llegadas excluye a Zack y la restauración omite su comanda si estaba esperando. Si era una comanda narrativa, entra en el descarte de pedidos sin restaurar.

**Corrección sugerida.** Consultar `SaveData.ResolveHelper()` también al construir la ficha y los dos filtros de clientes. Comparar las variantes de identidad solo contra el contrato válido. Cubrir en una misma prueba la ausencia del trabajador, la ficha sin contrato y la admisión de Zack como comensal.

## Pruebas y compilación

### 3. Media · La prueba H10 no establece el gestor que consulta el código real

**Ubicación.** `Core/Editor/WorkerManagerDummyAndBlockReasonTests.cs:43-61`, `Managers/WorkerManager.cs:12-14,29-34`, `Core/RestaurantBootstrap.cs:891-902`.

**Escenario.** Ejecutar en EditMode y en una escena vacía la prueba que protege al `Worker_Helper` gestionado. Añade un gestor con `AddComponent` y registra el trabajador en su lista local. El componente carece de ejecución en edición y la prueba no inicializa `WorkerManager.Instance`, que se asigna en `Awake`.

**Impacto.** El filtro consulta ese singleton, por lo que puede desactivar al trabajador de la prueba y fallar `Assert.IsTrue(isActive)`. Es un problema del montaje de la prueba, sin evidencia de que H10 apague al ayudante gestionado en juego.

**Corrección sugerida.** Aislar, asignar y restaurar el singleton como en `Core/Editor/FirstHelperEditModeTests.cs:67,85,100,149`. Limpiar los objetos en un bloque de salida garantizada.

### 4. Bloqueante · CS0246 en la prueba H06

**Ubicación.** `Core/Editor/WorkerTaskSafetyEditModeTests.cs:2-14,86`, versión con última escritura local del 21-12-2026 a las 10:48:44. `Assembly-CSharp-Editor.csproj:113` incluye este archivo.

**Escenario.** Al compilar las pruebas del editor, la declaración y `AddComponent<DishInstance>()` necesitan el tipo de `Cooking/DishInstance.cs:6-8`. Comprobé que una versión intermedia tenía `using VillaDelChef.Cooking;`. En la última lectura, el archivo importa `VillaDelChef.Customers` y vuelve a faltar `VillaDelChef.Cooking`. Tampoco encontré una importación global ni otro tipo del mismo nombre en Assets.

**Impacto.** La referencia sin resolver bloquea la compilación del ensamblado de editor y el inicio de las pruebas. `Reports/L4_12/pass62/step2.log:1408-1410` confirma el mismo CS0246 en la anterior línea 79. El diagnóstico de la línea 86 es estático. No ejecuté una nueva compilación. Se recomienda restituir `using VillaDelChef.Cooking;` o calificar ambos usos del tipo.

**Reflexión verificada y resuelta.** En `Core/Editor/WorkerTaskSafetyEditModeTests.cs:89-95,118-124` se usan directamente los miembros públicos del trabajador. El método auxiliar de ciclo de vida admite `BindingFlags.Public` y `BindingFlags.NonPublic` en las líneas 185-190. Los accesos estáticos no públicos que quedan en las líneas 40 y 195 corresponden al indicador privado de cierre y a campos internos de los singleton. No queda un fallo por buscar los miembros públicos del ayudante únicamente como privados.

## Interacción previa que sigue abierta

### 5. Media · H03 · CH04 no cuenta las entregas reales

**Ubicación.** En `Narrative/ChapterEventBridge.cs:107-112` el único emisor de `TriggerOrderServed` envía siempre `false`. En `Narrative/Chapters/Chapter04_HelperFriend.cs:25,143-148,161-173,230-239` se exige además un `currentHelper` que el relevo no asigna.

**Escenario.** Contratar al primer Friend, dejar que sirva diez pedidos y retirarlo mientras avanza el reloj.

**Impacto.** Contratar da los 20 puntos de H02, pero las diez entregas no activan el desbloqueo. El tiempo sigue sumando incluso sin contrato. Es un defecto previo, independiente de la limpieza de reservas. Conviene acreditar al autor de la entrega aceptada una sola vez y condicionar el tiempo al servicio efectivo.

## Rendimiento y controles sin hallazgos adicionales

- **Identidad.** `ScriptableObjects/CharacterSO.cs:221-237` descarta entradas vacías, intenta la carga directa y recorre `Resources.LoadAll` solo si falla. No encontré una ruta por fotograma. La reconciliación ocurre en arranque, carga y acciones de Personal. `UI/StaffMenuUI.cs:143-155` solo ajusta el panel. `Managers/CustomerManager.cs:209-217,308-355,395-413,531` elige clientes tras una espera. Un intento de grupo fallido seguido por uno individual puede repetir la resolución en esa llegada. El getter de H02 resuelve de nuevo al consultar el progreso, sin consumidor por fotograma localizado.
- **H10 y H13.** `Assets/_Projet/Scenes/02_Restaurant.unity:6408-6413,14725-14726` tiene a Tomás inactivo y la lista inicial vacía. `Core/RestaurantBootstrap.cs:855-864,872-895` reconcilia antes de filtrar y respeta al trabajador registrado. Los dos recorridos globales son de arranque. En la versión integrada, `Managers/WorkerManager.cs:42-58,258-284` suscribe los eventos en `Start` y reconstruye los motivos por ID antes de serializar en `Save/SaveManager.cs:1067,1088` y `Save/SaveData_Serialization.cs:133`. Son datos de diagnóstico. No encontré un consumidor que los use para bloquear al nuevo ayudante.
- **H06–H08.** En `Workers/WorkerController.cs:201-262,1182-1216,1237-1281,1310-1314,1412-1442` la devolución sin mostrador termina, la finalización libera reservas y el iterador principal dispone los hijos al cancelar. La espera ante un mostrador lleno sigue siendo intencional. El riesgo del punto 1 ocurre al retirar el objeto durante el transporte.
