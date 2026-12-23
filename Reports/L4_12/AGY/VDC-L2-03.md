# VDC-L2-03

## Fuentes de progreso

- Phone/PhoneShopService.cs:189,335,441 emite después de guardar la compra directa, cada línea entregada del carrito o el retiro. El evento de compra del tutorial conserva su momento original.
- Phone/PhoneShopService.cs:394 filtra por Entregado y normaliza el producto transportado sin modificar inventario ni SaveData. Los paquetes de versiones anteriores que ya dieron progreso al pagar carecen de una marca que permita distinguirlos y podrían volver a contar al retirar.
- Economy/EconomyManager.cs:191,206 conserva CoinSource y limita EarnCoins al saldo efectivamente acreditado. Managers/QuestManager.cs:1151,1630 ya identifica ambas recompensas.
- Core/Editor/QuestSourcesEditModeTests.cs:202,236 cubre estados e IDs del evento, recompensa, reembolso, venta, propina y límite de saldo. La prueba del teléfono invoca el emisor en memoria. Queda verificar el flujo de compra y retiro completo con partida de prueba.

Rutas relativas a Assets/_Projet/Scripts. Roslyn aislado de Unity 6000.6.2f1 compiló Assembly-CSharp y Assembly-CSharp-Editor sin errores, con advertencias. Sin ejecutar Unity ni EditMode.
