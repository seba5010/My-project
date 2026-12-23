# REV_CRUZADO_ICEMAN_SUBQ · Villa del Chef · 23/12/2026

Revisión estática de los cuatro informes QA y sus cambios en runtime y EditMode.

## Pedidos cocinables

Corregido un falso aviso en CustomerController. KitchenActor y WorkerController reservan conjuntamente plato y comanda antes de caminar. RecipeManager.IsReadyForOrder excluye los platos reservados. Si se reservaba el último y ya no era posible preparar otro, IsRecipeOrderable podía devolver false durante la entrega.

CanWarnMissingOrder exige ahora cliente activo esperando comida, sin vencimiento ni plato personal y con comanda propia pendiente en la mesa, sin reserva ni entrega. Se conserva la exclusión de grupos y el intervalo de 12 segundos de tiempo de juego por cliente. El aviso puede repetirse si persiste el bloqueo y distintos clientes pueden coincidir. No encontré repetición por frame. ReceiveDishFrom cambia a Eating y OnReturnToPool detiene las corrutinas y reinicia el temporizador. La nueva prueba cubre elegibilidad, ausencia de comanda, entrega reservada, servicio, inactividad y temporizador futuro.

La prueba de paciencia calculaba un resultado local con Mathf.Max. Ahora llama a AdvancePatience y exige vencimiento único. La suite aísla y restaura los registros de estaciones que antes vaciaba al terminar.

## Rendimiento por frame

CustomerController, KitchenActor y WorkerController conservan el yield en sus bucles físicos y comparten por clase una instrucción WaitForFixedUpdate estática de solo lectura. No contiene datos del actor ni duración mutable. Sin fallo identificado. Las guardas de fuente ahora exigen las carpetas, los tres archivos con el yield cacheado y al menos un método por frame. Recuento estático de 12 métodos. No se midieron tiempos ni asignaciones en dispositivo.

## Textos

Contrastados UnifiedMusicHub, LocalMusicImportService, PhoneShopService, PhoneCartService, PhoneUIController.Multijugador, CoopSessionHUD y StoryCampaignUI. Los mensajes, títulos y etiquetas no cambian IDs de producto, enums ni datos de red. CreateSpecialItem sí incorpora el título traducido al nombre dinámico Special_Especial_… del GameObject. No encontré búsquedas ni comparaciones dependientes del nombre anterior ni de los textos sustituidos en el código o las pruebas C# revisadas. Sin cambios.

## Mostrador y entrega

Revisados PlaceDish, CountPendingServings, IsRecipeStillNeeded, ReleaseServingReservations, RecoverOrphanServingDish, ReleaseReservations y TryPreserveCarriedDish. El recuento excluye pedidos ya servidos o con reserva propia. No encontré otro defecto claro de ejecución en esos cambios.

En DeliveryCounterServingSafetyEditModeTests sustituí condiciones redundantes por la retirada del mismo plato sin almacenamiento y la liberación de la comanda. El caso de otro cliente ahora dispone de conservación y mesa registrada, y comprueba la demanda. La prueba de capacidad ejercita TryReserveKitchenSlot con mostrador lleno y después de liberar espacio. No simula navegación ni la corrutina completa de recogida.

## Verificación

python Reports/Dispatch/precompila.py terminó con 0 errores en Assembly-CSharp, Assembly-CSharp-Editor, Jugador-PC y Jugador-Android. No se ejecutaron Unity ni las pruebas EditMode. La precompilación comprueba compilación, no comportamiento en juego.
