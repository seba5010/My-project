# Villa del Chef · Correcciones de la revisión 6

21 de diciembre de 2026. Las rutas de C# parten de `Assets/_Projet/Scripts/`.

## 1. Relevo durante el reparto

- `Managers/WorkerManager.cs:127-148` mantiene la devolución de `KitchenActor.CarriedDish` y llama a `ReleaseReservations()` antes de quitar al trabajador de la lista y desactivarlo. Así, `Workers/WorkerController.cs:201-241` libera la comanda y devuelve `carryingDish` con la jerarquía activa, incluido el desborde.
- `Core/Editor/WorkerTaskSafetyEditModeTests.cs:67-111` inicializa el mostrador explícitamente. Con espacio y con el mostrador lleno, observa que el plato cambia de padre mientras el ayudante sigue activo y registrado. Tras la destrucción inmediata comprueba la reserva, la unicidad del plato y la capacidad.

## 2. Contrato inválido y admisión de clientes

- `UI/StaffMenuUI.cs:218-226` consulta `ResolveHelper()` para la ficha y las acciones de Personal. `Managers/CustomerManager.cs:391-406` reúne las identidades del protagonista y del ayudante válido. La restauración de comandas en `Managers/CustomerManager.cs:166-171` y las nuevas llegadas en `Managers/CustomerManager.cs:419-428` comparten ese filtro.
- `Core/Editor/FirstHelperEditModeTests.cs:184-214` cubre a Alex con Zack seleccionado, sin trabajador ni ficha activa, con Zack disponible como cliente. Comprueba el filtro de restauración y las variantes de identidad de un contrato válido. No simula la carga completa de mesas y sillas.

## 3. Aislamiento de H10

- `Core/Editor/WorkerManagerDummyAndBlockReasonTests.cs:44-73` conserva la instancia previa, aísla y asigna el gestor de prueba por reflexión y restaura el singleton y limpia los objetos en `finally`.

## 5. H03 y entregas de CH04

- `Workers/WorkerController.cs:1144`, `Cooking/KitchenActor.cs:287` y `Customers/CustomerController.cs:254` identifican al repartidor en las tres rutas de entrega. `Customers/CustomerController.cs:2293-2342` conserva la entrada anterior y emite el evento de `Core/GameEvents.cs:92-94` solo al aceptar el plato y pasar a comer.
- `Narrative/ChapterEventBridge.cs:109-132` acredita el pedido al aceptar el plato. El cobro y el abandono conservan los eventos de cliente, receta y resultado de los demás capítulos. `Managers/WorkerManager.cs:207-214` verifica que el autor sea el trabajador activo del contrato vigente.
- `Narrative/Chapters/Chapter04_HelperFriend.cs:72-75`, `Narrative/Chapters/Chapter04_HelperFriend.cs:141-190` y `Narrative/Chapters/Chapter04_HelperFriend.cs:210-216` evitan suscripciones duplicadas, actualizan el guardado en cada entrega y minuto de servicio, y desbloquean CH04 al décimo pedido. El reloj solo suma con el ayudante contratado, registrado y habilitado.
- `Core/Editor/FirstHelperEditModeTests.cs:217-314` cubre entrega manual, rechazo duplicado, trabajador ajeno, diez entregas, reinicialización, inactividad, retiro, cobro y abandono. Suscribe explícitamente el puente y limpia los eventos en `finally`.

## Verificación

Compilé con Roslyn del SDK .NET 10.0.401 usando copias de los archivos de respuesta de Bee en `Temp/Review6Roslyn/`. Verifiqué la inclusión de los doce archivos modificados y sus dependencias, incluido `VillaDelChef.Cooking` en `Core/Editor/WorkerTaskSafetyEditModeTests.cs:8`. El editor se compiló contra la referencia recién generada del juego.

- `Assembly-CSharp` compiló con cero errores y cuatro advertencias fuera de los cambios, dos en `Core/RestaurantBootstrap.cs:882`, una en `Managers/DayStatsTracker.cs:53` y otra en `Save/SaveData_CharacterAffinity.cs:19`.
- `Assembly-CSharp-Editor` compiló con cero errores y cero advertencias.

No ejecuté Unity ni las pruebas EditMode. Queda sin comprobar en PlayMode la destrucción diferida al final del fotograma. No modifiqué `InventoryManager.cs`, `BuildManager.cs` ni arte.
