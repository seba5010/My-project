# Villa del Chef — Segunda revisión de cambios

20 de diciembre de 2026 · Revisión estática de los tres cambios y sus llamadas. Sin ejecutar Unity, compilar ni correr pruebas. Las rutas abreviadas parten de `Assets/_Projet/Scripts/`.

**Cinco hallazgos.** Dos de severidad alta, dos media y uno baja. No detecté errores de compilación por inspección. La restauración conserva una sola tarjeta por sesión y receta, pero hay dos rutas que producen **cero** eventos `OnOrderFinalized`.

## 1. Alta — El arranque normal puede omitir el servicio de comandas

**Ubicación** · `Customers/CustomerController.cs:1454-1460`, `UI/OrderBoardInitializer.cs:17-48,158-172,567-574`, `ProjectSettings/EditorBuildSettings.asset:8-16`.

**Escenario** · Iniciar desde `00_Boot`, continuar desde el menú y recuperar un comensal que espera comida. El inicializador se ejecuta una vez tras cargar la primera escena y sale si no es el restaurante. No se suscribe a las cargas posteriores. Tampoco encontré una instancia serializada del servicio en escenas o prefabs. Incluso arrancando directamente en el restaurante, la ruta sin prefab crea la interfaz y termina sin llamar a `EnsureComponentsInitialized`. No encontré el prefab `Resources/UI/OrderBoardCanvas` en Assets.

**Impacto** · La mesa conserva el pedido, pero con `Instance == null` se omite la restauración sin reintento. No hay suscriptor del tablero que publique el resultado al servir. Las notas del HUD pueden ocultar el fallo porque leen la mesa directamente (`UI/TableOrderNotesUI.cs:287-307`). Es una dependencia previa que el cambio de reanudación deja sin resolver.

## 2. Media — Consultar el tablero mientras el cliente come impide finalizar la comanda

**Ubicación** · `UI/OrderBoardService.cs:157-178,197-203,216-223,358-370`, `Restaurant/Table.cs:919,1038`, `Customers/CustomerController.cs:1564-1578,1769`.

**Escenario** · Con el servicio inicializado, restaurar la comanda, entregar el plato y abrir una estación antes del pago. La mesa ya tiene `isServed = true`. La estación consulta `GetActiveOrders()` al abrir y cada 0,15 s (`UI/CookStationUI.cs:270`, `Assets/VillaDelChef/UIEnhancement/Scripts/KitchenVisualOverlayAddon.cs:41,114-133`). Esa lectura cambia el estado a `Delivered` sin emitir el resultado.

**Impacto** · Al pagar, el manejador de `OnCustomerServed` descarta la orden ya marcada. Al salir, el segundo manejador la elimina sin emitir. Se pierde el pedido servido en el resumen de turno (`Restaurant/ShiftSummaryService.cs:60,91-99,110-119`). Este fallo de la proyección también afecta a pedidos nuevos. Sin esa lectura intermedia, el servicio emite una vez y la salida no repite el evento.

La prueba T10 (`Core/Editor/OrderBoardServiceEditModeTests.cs:226-241`) dispara directamente el evento de servicio. Omite la entrega real y la consulta entre entrega y pago.

## 3. Alta — Un grupo sin recetas disponibles deja la mesa reservada

**Ubicación** · `Customers/CustomerController.cs:1350-1367,2465-2480`, `Customers/CustomerPartyController.cs:246-269,285-297`, `Restaurant/Table.cs:724-726,753-755,771-773,785-805`.

**Escenario** · Abrir sin estaciones compatibles con recetas desbloqueadas y sin platos listos. La admisión comprueba espacio y apertura (`Managers/CustomerManager.cs:414-419`). Si se sienta una pareja y la carta disponible está vacía, ambos obtienen una receta nula (`Managers/RecipeManager.cs:304-315,502-504,616-619`). Cada uno sale directamente por `LeaveRestaurantRoutine`, sin pasar por la disolución que sí se usa al agotar la paciencia.

**Impacto** · Con `hadEaten == false` ninguno vuelve a evaluar si todos se fueron. Aunque se desocupen las sillas, permanecen `currentParty` e `isReserved`. La mesa deja de admitir clientes y bloquea construcción. La condición que reconoce a miembros en `Leaving` solo funciona si alguien invoca la comprobación. La nueva guarda eliminó esa última llamada en esta ruta.

## 4. Media — Una salida con servicio parcial aún concede afinidad a dos personas sin plato

**Ubicación** · `Customers/CustomerController.cs:1502-1504,2330,2415,2476-2478`, `Customers/CustomerPartyController.cs:241-243,301-306`, `Save/CharacterAffinityService.cs:424-443`.

**Escenario** · En un trío A, B y C, servir solo a A justo antes de que B agote la paciencia. B disuelve el grupo mientras A sigue en `Eating`. La salida de A cuenta como comida terminada y el servicio de afinidad recorre todas las parejas, incluida B–C.

**Impacto** · B y C obtienen +2 por compartir comida aunque ninguno recibió plato. Lejos de los límites de puntuación, eso neutraliza el −2 del abandono para esa pareja (`Save/CharacterAffinityService.cs:323-334`). La guarda corrige el abandono sin ningún plato, pero deja este caso parcial. La prueba de disolución pone a ambos miembros en `Leaving` de antemano y evita ejecutar la rutina de salida (`Core/Editor/Qc06AffinityHooksEditModeTests.cs:163-165`).

## 5. Baja — La flecha puede aparecer dentro de la pestaña del teléfono

**Ubicación** · `UI/TutorialTargetIndicator.cs:193-196,212-223`, `UI/PhoneUIController.cs:830-851,856-866,878-880`.

**Escenario** · Paso 0, huerto bloqueado y teléfono cerrado. La flecha se añade como hija directa de `PhoneTab` sin excluirla del `HorizontalLayoutGroup`. Al recalcular la fila, uGUI controla la posición incluso con el control de tamaño desactivado. Puede colocarla dentro del botón y desplazar el icono y el texto. Con icono, los hijos, separaciones y márgenes requieren 244 unidades para un ancho de 215. La insignia sí usa `ignoreLayout`.

**Impacto** · La indicación visual puede invadir la pestaña en una reconstrucción del diseño. La flecha tiene `raycastTarget = false`, por lo que no intercepta el toque. No comprobé el aspecto en pantalla.

## Comprobaciones sin fallo

- **Tarjeta única.** `ResumeWaiting` registra la orden sin volver a emitir `OnCustomerOrdered`. Si después llega ese evento mientras sigue pendiente, ambos caminos usan la misma clave de sesión y receta y actualizan la entrada existente. Tras la entrega se ignoran las órdenes servidas (`Customers/CustomerController.cs:1452-1459`, `UI/OrderBoardService.cs:136-153,254-262,304-346`).
- **Paso 0 → 1.** `ShowStep` llama a `UpdateTargetForStep`, que primero ejecuta `Hide()`. Apaga la flecha de interfaz y cancela el refresco del teléfono incluso si falta la cocina. No encontré una ruta que la deje pegada en esa transición (`UI/TutorialUI.cs:620-624`, `UI/TutorialTargetIndicator.cs:333-340,356-358,393-414`).
- **Afinidad al sentarse.** El conjunto de miembros evita contar dos veces un asiento. Solo la transición a grupo completo dispara el recorrido de parejas con `i < j`. El abandono por paciencia sin ningún plato libera la reserva por `DisbandPartyAndLeave` y ya no concede el bono de comida (`Customers/CustomerPartyController.cs:71-80,291-306`, `Save/CharacterAffinityService.cs:396-416`).
