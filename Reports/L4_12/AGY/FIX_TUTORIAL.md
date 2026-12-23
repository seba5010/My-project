# Villa del Chef · Tutorial de primera sesión

21 de diciembre de 2026. Revisión de `AUDIT_TUTORIAL.md` contra el código, los datos de ingredientes y la configuración de entrada. Se leyó el YAML de la escena sin modificarlo. No se ejecutó Unity.

## Compra y entrega

**H-01 confirmado.** El tomate de nivel 1 tiene como variante `ing_tomate_congelado`. La normalización de `InventoryManager` conserva el estado congelado. Tanto `ExecuteOrder` como `ExecuteCheckoutCart` guardan el ID transportado, mientras el recibo anuncia el solicitado. Además, consultar solo las existencias al comprar permitía que una unidad anterior adelantara el paso de un paquete en camino.

- `PhoneShopService.NotifyDeliveredIngredients` emite `GameEvents.OnPhoneShopDelivered` con el ID transportado y la cantidad tras el guardado exitoso. Solo se notifica un pedido entregado. Esto cubre Directo, cada línea del carrito y el retiro por `TryClaim`.
- `TutorialManager` escucha esa entrega, comprueba cantidad y existencias, y conserva las condiciones de paso 0 activo y huerto bloqueado. Con huerto sigue vigente la cosecha.
- `OnPhoneShopPurchased` conserva el ID solicitado que valida `FirstSessionSoloRestaurantePlayModeRunner`. Se mantiene `OnPhoneShopParcelClaimed`. Las misiones reciben el ID base.
- **Falso positivo del sufijo.** Ambos sufijos, `_congelado` y `_congelada`, miden 10 caracteres incluido el guion bajo. El recorte anterior no dejaba un guion residual. Además, la papa ya se traducía explícitamente a `ing_potato`. Se separaron las ramas para usar la longitud del sufijo correspondiente y se añadieron regresiones.

**M-02 confirmado en la guía.** La tienda ya tenía Directo por defecto y el carrito informaba de los 120 segundos. El paso inicial ahora explica que Directo permite avanzar al instante y Paquete requiere esperar 2 minutos y retirar en Paquetes. Se conservan la elección, los precios y los tiempos.

## Controles y presentación

**M-01 confirmado.** La escena no selecciona un primer botón y el panel carecía de atajos. `TutorialUI` reutiliza los clics de los botones. En escritorio muestra las combinaciones. En móvil conserva las etiquetas táctiles.

| Acción | Teclado | Mando |
| --- | --- | --- |
| Siguiente o Finalizar en cualquier paso activo | N | X, botón oeste |
| Avanzar en los dos pasos informativos sin otra selección de UI | Submit, Enter | A, botón sur |
| Saltar, dos pulsaciones en 3 segundos | Retroceso | LB |

Los atajos respetan `UIInputFocusGuard`, teléfono, pausa, panel de cocina, diálogo del ayudante y visibilidad. Se ignora el fotograma en que se muestra un paso. `PlayerController` reserva Enter/A para el mundo durante los pasos jugables y evita repetir la interacción del tutorial en el mundo al finalizar. No se fuerza la selección del EventSystem.

| Hallazgo | Verificación y cambio |
| --- | --- |
| L-01 | El HUD permite abrir antes del servicio. Se consulta `RestaurantOperatingManager.State` al construir el mensaje y se omite CERRADO cuando ya está abierto. |
| L-03 | Riesgo plausible por altura fija y truncado de uGUI. El panel superior mide la altura preferida de la instrucción y las etiquetas. En ancho reducido coloca los botones debajo. Falta comprobación visual. |
| L-05 | `CustomerController` parte de propina cero y la concede según condiciones. El mensaje confirma el cobro. Al abreviar también se eliminó la sugerencia de un huerto potencialmente bloqueado de L-02. |
| L-06 | `QuestManager.AreUnlockRequirementsMet` bloquea `story_01_abrir` durante el tutorial. El mensaje indica buscarla al terminar. No se alteraron activación ni recompensas. |
| L-07 | Saltar medía 90 × 26. Ambos botones tienen altura mínima de 52 unidades, ampliada según la escala del Canvas para alcanzar 44 píxeles. Se mantiene la confirmación. |
| L-09 | `NextStepFromButton` termina el tutorial en el último paso. La etiqueta ahora dice Finalizar. |

## Decisiones del dueño

- **L-04 confirmado.** `ChileEconomyPrices` configura 29.300 CLP de incorporación. `HelperIntroDialogUI.TryHireHelper` registra y reconcilia al ayudante sin descontar ese costo. Queda decidir si el primero es gratuito o debe cobrarse. Sin cambios.
- **L-08 confirmado como aviso incompleto.** `RestaurantExitDoorTrigger` comprueba primero el tutorial y después el acceso a la ciudad. `CityAccessConfig` usa Bloqueada por defecto. Terminar no garantiza acceso a Vicuña. Queda decidir la redacción. Sin cambios.

## Integración y verificación

No estaba disponible `Reports/L4_12/AGY/FIX_TELEFONO2.md`. Se revisaron directamente los cambios de dsh en los tres archivos. Se conservan Acelerar y las reversiones. Dos errores previos impedían compilar y se corrigieron de forma puntual.

- CS0165 en `PhoneUIController`. Se inicializa el mensaje de Acelerar por si la tienda es nula y se conserva el mensaje devuelto por el servicio.
- CS0426 en `ManualDeliveryQuestFixEditModeTests`. Se corrigieron dos referencias a `TableSurfaceSlot`, declarado en el espacio de nombres de restaurante. No se modificó `Table.cs`.

**Riesgo separado de saturación.** La sobrecarga de `AddItem` con cantidad real puede ingresar una parte antes de devolver una cantidad insuficiente. En ese caso el pedido directo o el retiro pueden fallar sin retirar la parte ingresada. El carrito todavía usa la sobrecarga sin cantidad real. Se deja para la revisión de transacciones de dsh. No se modificó `InventoryManager` ni la reversión.

Se ampliaron las pruebas EditMode en `Core/Editor/Lanz2EditModeTests.cs` y `Core/Editor/TutorialToStoryEditModeTests.cs`. Cubren pedidos reales del servicio con tomate congelado y lechuga fresca, carrito, retiro con existencias previas, fallo de guardado, variante ausente, huerto, IDs de misiones, estados de apertura, textos, foco, atajos, confirmación y geometría con texto grande. Se corrigió también una aserción que buscaba Vicuña con la ñ dañada.

Roslyn de .NET SDK 10.0.401 compiló `Assembly-CSharp` y `Assembly-CSharp-Editor` con salida 0 en ambos. Se reutilizaron referencias y símbolos de `RoslynHorno`, con listas de fuentes actualizadas y resultados en `Temp/RoslynTutorial`. Se verificó que las listas incluyen todos los C# de `Assets/_Projet`. Las pruebas se compilaron, sin ejecutar EditMode ni PlayMode. Quedan pendientes la validación visual, el tacto y el mando físico.
