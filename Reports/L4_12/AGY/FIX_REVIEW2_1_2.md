# Villa del Chef · Correcciones 1 y 2 de la segunda revisión

20 de diciembre de 2026

1. **Arranque y restauración.** `OrderBoardInitializer` escucha `sceneLoaded` desde antes de la primera escena. Al cargar `02_Restaurant` crea o reutiliza el servicio antes de resolver la interfaz, incluso sin prefab. Al inicializarse, el servicio recupera las comandas pendientes de las mesas activas sin repetir `OnCustomerOrdered`.
2. **Entrega y pago.** `GetActiveOrders()` y `TryGetOrder()` devuelven copias. La entrega oculta el pedido de la lista activa. Al pagar, `OnCustomerServed` registra `Delivered` y emite `OnOrderFinalized` una sola vez. La salida retira la entrada sin volver a emitir el resultado.

**Pruebas.** En `OrderBoardServiceEditModeTests`, T11 usa `ReceiveDish` con pedidos nuevos y restaurados, consulta dos veces antes del pago y comprueba el resultado tras repetir el evento de pago y registrar la salida. T12 cubre la inicialización tardía. La clase usa solo miembros públicos del juego.

**Roslyn.** `Assembly-CSharp` compiló con 0 errores y 45 advertencias. `Assembly-CSharp-Editor` compiló contra ese ensamblado con 0 errores y 0 advertencias. Ninguna advertencia corresponde a los archivos modificados. No se ejecutaron Unity ni las pruebas EditMode.
