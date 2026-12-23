# Villa del Chef · Auditoría de cocina de nivel 1

Revisión estática del 22 de diciembre de 2026. **12 hallazgos, 4 de severidad alta y 8 de severidad media.** Alta indica que se bloquea una acción, se pierde una preparación o se comunica una conservación falsa que puede causar pérdida del plato. Media indica una interrupción recuperable, información incompleta o una acción sin respuesta clara.

Los escenarios se deducen del código. No se ejecutó Unity ni se inspeccionaron escenas. Las rutas de scripts parten de `Assets/_Projet/Scripts/`. El caso base es el Completo Italiano de nivel 1, con cinco ingredientes y parrilla (`../Resources/Recipes/rec_completo_italiano.asset:15-37`, `ScriptableObjects/StationSO.cs:10`). Para iniciar se presupone que hay insumos y equipo. Se priorizó horizontal por `ProjectSettings/ProjectSettings.asset:61-64`. Ratón y toque directo comparten la entrada a la estación en `Input/TouchInputManager.cs:643-696`. El botón táctil de acción delega en la misma búsqueda de proximidad que el mando (`UI/MobileTouchControlsUI.cs:655-661`, `Characters/PlayerController.cs:454-485`).

## 01 · Alta · El mando abre la estación sin dar foco al recetario

**Escenario con gamepad.** 1. Con el foco de uGUI vacío y la parrilla como único objetivo cercano, pulsar A. 2. Intentar elegir una receta con la cruceta y confirmar con A. 3. El panel no selecciona ningún botón y el controlador vuelve a interactuar con la parrilla, reconstruyendo la selección inicial. Incluso iniciando con ratón, el controlador se desactiva y las burbujas manuales tampoco reciben foco al habilitarse.

**Evidencia.** `Characters/PlayerController.cs:243-255,272-287,481-485`, `UI/CookStationUI.cs:256-278,460-464`, `Cooking/KitchenActor.cs:132-135,152-171`, `UI/KitchenStationView.cs:84-90,150-157`. El avance automático se reserva al ayudante.

**Arreglo 1.** Seleccionar la tarjeta activa al abrir, limitar la navegación al panel y suspender las acciones del mundo mientras esté abierto.  
**Arreglo 2.** Transferir el foco al paso habilitado al llegar y tras cada avance, con confirmar y volver gestionados por la UI.

## 02 · Alta · ESC cierra la consulta y cancela la preparación

**Escenario con ratón y teclado.** 1. Iniciar con el chef y completar un paso. 2. Pulsar la estación en preparación para consultar el panel. 3. Seguir la indicación de cerrar usando ESC. La misma pulsación cancela la tarea del chef seleccionado y devuelve la estación a reposo. La X conserva el avance. Los ingredientes aún no se han consumido.

**Evidencia.** `Input/TouchInputManager.cs:693-696`, `UI/CookStationUI.cs:284-289,310-316,516`, `Cooking/KitchenActor.cs:589-607,700-707`, `Cooking/CookingStation.cs:294-300,345-355`.

**Arreglo 1.** Dar prioridad al panel superior para consumir ESC durante todo el fotograma, independientemente del orden de los Update.  
**Arreglo 2.** Ejecutar CancelTask solo si la pulsación empezó sin modal o se activó la cancelación explícita de la estación.

## 03 · Media · Un clic interior cierra el recetario horizontal

**Escenario con ratón o táctil.** 1. Abrir la parrilla. 2. Pulsar sobre la imagen grande del plato en el centro, fuera de los botones. 3. La imagen y el fondo opaco dejan pasar el evento al fondo de pantalla completa, que ejecuta Close. Se pierde la selección al volver a abrir.

**Evidencia.** `UI/CookStationUI.cs:125-145,275-278,310`, `UI/KitchenReferenceLayout.cs:18-22,29-32`. El fondo exterior recibe raycasts y las formas e imágenes interiores los ignoran. El complemento también deja pasar el puntero (`Assets/VillaDelChef/UIEnhancement/Scripts/KitchenVisualOverlayAddon.cs:58,74-76`).

**Arreglo 1.** Habilitar la recepción de raycasts en CookbookBackground, detrás de los controles y sin acción de cierre.  
**Arreglo 2.** Mantener RestaurantDim como cierre solo fuera del libro y comprobar que X y ESC siguen disponibles.

## 04 · Media · Experimentar solo cierra con la X

**Escenario con ratón, táctil o teclado.** 1. Abrir la estación y elegir Experimentar. 2. Tocar el margen exterior. 3. Probar ESC. El fondo intercepta el toque sin cerrar y el cuaderno carece de manejador de ESC. La pausa solo comprueba el panel de cocina, que ya se cerró.

**Evidencia.** `UI/CookStationUI.cs:165,571-576`, `Discovery/RecipeExperimentUI.cs:64-81,102-124`, `UI/PauseMenuUI.cs:141-162`. Incumple AGENTS.md §4.6.1.

**Arreglo 1.** Unificar X, ESC, volver del mando y toque en Backdrop en una función de cierre con prioridad sobre pausa.  
**Arreglo 2.** Capturar los clics interiores en ExperimentBook y devolver el foco a la estación al salir.

## 05 · Media · R27 recorta el último nombre de ingrediente

**Escenario con ratón o táctil horizontal.** 1. Elegir Completo Italiano. 2. Desplazarse hasta el último ingrediente para revisar qué falta. 3. El contenido termina en 770 unidades (5 × 154). El quinto nombre se centra en 776 (80 + 4 × 154 + 80) y ocupa de 763 a 789. Incluso al final del recorrido, 19 de las 26 unidades de la caja quedan fuera de la máscara. El ancho es 220 frente al mínimo de 250 de R27.

**Evidencia.** `UI/CookStationUI.cs:517-536`, `UI/KitchenReferenceLayout.cs:13-16,23-26`, `AGENTS.md:175-176`. El cálculo verifica el recorte de la caja, sin estimar glifos por fuente.

**Arreglo 1.** Calcular la altura del contenido desde el borde inferior del último nombre más un margen y conservar RectMask2D.  
**Arreglo 2.** Reservar 250 unidades de ancho como mínimo para cada nombre y ajustar la separación entre filas según su altura.

## 06 · Media · El siguiente paso parece activo mientras descarta toques

**Escenario con táctil o ratón.** 1. Esperar a que llegue el chef. 2. Pulsar el primer círculo. 3. En el siguiente fotograma, pulsar el nuevo círculo dorado antes de 0,4 s. La vista lo habilita y pide tocarlo, pero la estación ignora la acción sin respuesta. Hay que repetirla.

**Evidencia.** `UI/KitchenStationView.cs:150-165`, `Cooking/CookingStation.cs:289-293`, `Cooking/ApplianceWorkstation.cs:296`. Ambas implementaciones aplican la espera internamente.

**Arreglo 1.** Exponer la disponibilidad real del paso, incluida la espera entre pulsaciones, en el contrato de presentación.  
**Arreglo 2.** Activar el botón, el indicador dorado y el texto de acción juntos cuando la estación acepte la entrada.

## 07 · Media · El límite de preparación vence aunque se siga avanzando

**Escenario con ratón o táctil.** 1. Llegar a la parrilla y dejar un paso pendiente. 2. Completar otro paso a los 85 s, manteniendo al menos uno pendiente. 3. Al llegar a 90 s acumulados de juego, la rutina sale sin aviso y libera la estación. El contador llamado idleTimeout nunca se reinicia al avanzar. En aparatos ocurre lo mismo.

**Evidencia.** `Cooking/KitchenActor.cs:152-175,423-439,602-607`, `Cooking/CookingStation.cs:345-355`, `Cooking/ApplianceWorkstation.cs:375-379`, `UI/KitchenStationView.cs:160-165`.

**Arreglo 1.** Reiniciar el contador de inactividad al cambiar PreparationStep en ambas rutinas.  
**Arreglo 2.** Avisar antes de vencer y explicar al cancelar que se puede reiniciar sin haber gastado los ingredientes.

## 08 · Media · La recogida con mostrador lleno da dos diagnósticos

**Escenario con ratón, táctil o interacción cercana del mando.** 1. Llenar el mostrador con platos válidos. 2. Con chef libre y camino despejado, pedir retirar un plato listo. 3. Falla la reserva antes de retirar. Se emiten «Mesón lleno» y «Chef ocupado, sin ruta o mesón lleno». El plato sigue en la estación y, si admite deterioro, el tiempo de gracia sigue corriendo.

**Evidencia.** `Cooking/KitchenActor.cs:177-187,752-756`, `Restaurant/DeliveryCounter.cs:271-283`, `Cooking/CookingStation.cs:216-221,360-365`. La reserva previa protege el plato. La segunda advertencia pierde la causa conocida.

**Arreglo 1.** Devolver el motivo preciso de rechazo de RequestCollect y emitir un solo aviso.  
**Arreglo 2.** Para capacidad agotada, indicar «Mostrador lleno. Sirve o guarda un plato y vuelve a retirar» junto al tiempo restante.

## 09 · Media · El segundo intento de depósito puede fallar en silencio

**Escenario con ratón, táctil o mando.** 1. Tras recoger, interrumpir el traslado al mostrador para conservar el plato en mano. 2. Interactuar con el mostrador con espacio y ruta inicialmente válida. 3. Si una celda deja de ser transitable o se supera el límite de 8 s en una celda, el reintento termina sin aviso. El chef conserva el plato. La primera entrega automática sí explica el fallo.

**Evidencia.** `Cooking/KitchenActor.cs:207-215,527-547,615-632,675-697`, `Restaurant/DeliveryCounter.cs:19-34`. Interact solo informa si RequestDeposit rechaza el inicio. El fallo posterior ocurre dentro de DepositRoutine.

**Arreglo 1.** Reutilizar la respuesta de la entrega automática al fallar la caminata o el depósito del reintento.  
**Arreglo 2.** Indicar que el plato sigue en mano y cómo reintentar, manteniendo la liberación de la reserva en FinishTask.

## 10 · Media · La descongelación desaparece y Recalentar no aparece al terminar

**Escenario con ratón o táctil.** 1. Guardar un plato en el congelador e iniciar Descongelar en el microondas. 2. Volver a abrirlo antes de 60 s. El aparato ya está libre y la porción en descongelación queda fuera del catálogo. 3. Mantenerlo abierto sin otros cambios de inventario, nivel o frío. Al cumplirse el minuto, el panel no vuelve a consultar el estado. Reabrirlo sí ofrece Recalentar.

**Evidencia.** `Cooking/ApplianceWorkstation.cs:121-140,305-321`, `Managers/PreservationManager.cs:20,474-482,498-506,523-542`, `UI/CookStationUI.cs:58-63,296-305,311-329`. El evento se emite al comenzar. El paso a refrigerado se evalúa al consultar y no emite otro evento.

**Arreglo 1.** Conservar la porción visible durante la descongelación con el tiempo restante y la acción deshabilitada.  
**Arreglo 2.** Al vencer el plazo, reevaluar la porción y actualizar la tarjeta a Recalentar sin exigir cerrar el panel.

## 11 · Alta · Los platos caducados en frío quedan sin acción de descarte

**Escenario común a las tres entradas.** 1. Refrigerar un plato y dejar pasar sus 48 h de conservación. 2. Consultar refrigerador, microondas y papelera. 3. La entrada sigue almacenada. El catálogo frío ofrece retirar ingredientes y guardar platos, el microondas excluye caducados y la papelera recorre solo el inventario de ingredientes. El botón Descartar pertenece a una pestaña antigua que OpenTab ya no muestra.

**Evidencia.** `Managers/PreservationManager.cs:18-19,474-482,514-520,545-555`, `UI/PreservationUI.cs:55,74-91,207-228`, `UI/MicrowaveUI.cs:80-84`, `Cooking/ApplianceWorkstation.cs:116-151`, `Restaurant/WasteBinFunction.cs:28-38,46-62`. El descarte de platos inseguros del mostrador es independiente (`Restaurant/DeliveryCounter.cs:243-273`).

**Arreglo 1.** Mostrar los caducados en el catálogo de frío activo, con cantidad y acción explícita «Descartar todos los caducados».  
**Arreglo 2.** Confirmar el alcance antes de llamar a DiscardExpiredPreparedDishes y mostrar cuántas porciones se retiraron.

## 12 · Alta · El congelador promete detener el deterioro pese al límite de siete días

**Escenario con ratón o táctil.** 1. Depositar un plato fresco y guardarlo en el congelador. 2. Leer «Ultracongelador (Detenido al 100%)». 3. Volver al cumplirse siete días desde el guardado. La evaluación marca el plato como caducado y ya no se ofrece descongelarlo. El aviso induce a conservarlo más allá del plazo.

**Evidencia.** `Managers/PreservationManager.cs:18-20,514-520,586-607`, `Cooking/ApplianceWorkstation.cs:124-139`. El vencimiento usa segundos UTC y se fija al guardar.

**Arreglo 1.** Sustituir el mensaje por «Plato congelado. Caduca en 7 días» calculando el plazo desde el vencimiento guardado.  
**Arreglo 2.** Mostrar la fecha límite en la opción de descongelar para que el jugador pueda decidir cuándo usarlo.

## Comprobaciones complementarias

La cocción activa tiene anillo y cuenta atrás (`UI/KitchenStationView.cs:176-181`). La retirada normal lleva el plato al mostrador automáticamente (`Cooking/KitchenActor.cs:177-215`). El plato quemado se limpia desde la estación y una cancelación de limpieza vuelve a Burnt, donde se puede reintentar (`Cooking/CookingStation.cs:236-243,333-350`). No se verificó una ocupación permanente en esos recorridos.

Los iconos de ingrediente y plato revisados se desactivan cuando falta el sprite (`UI/KitchenReferenceLayout.cs:29-32`, `UI/CookStationUI.cs:516,773-776`). No se confirmó un cuadro blanco. Las menciones al mando en fases posteriores describen interacciones de proximidad una vez alcanzado ese estado, sin suponer que el flujo completo pueda terminarse solo con mando.
