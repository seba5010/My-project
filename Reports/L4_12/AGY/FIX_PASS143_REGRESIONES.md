# FIX_PASS143_REGRESIONES

## Servicio y cobro

Las trazas de pass143 apuntan a dos pruebas que sirven el plato con exactamente la mitad de la paciencia. CicloServicioCompleto usa 30 de 60 y JornadaSimulada usa maxPatience × 0,5 en ambos niveles.

En JornadaSimulada, la línea 211 verifica las monedas y la 212 verifica las dos solicitudes de guardado. La falla ocurre en la 213, que comprueba customersServedTotal. CustomerManager.HandleCustomerServed ignora el evento cuando satisfied es falso. El umbral estricto de TryPayForMeal excluía el 50 % y también provocaba la falla de CicloServicioCompleto en la línea 228.

En CustomerController.cs, satisfied ahora incluye el 50 %. Se conserva el cobro previo al evento y se mantienen los umbrales de propina. Al 50 % el cliente cuenta como satisfecho sin propina. Por debajo del 50 % sigue insatisfecho, sin propina ni recompensa positiva de reputación. Las pruebas de servicio y jornada quedaron intactas.

## Tomate fresco

PhoneShopService conserva ing_tomate en FreshDeliveryIngredientIDs. NotifyDeliveredIngredients exige estado Entregado y publica order.itemID. TutorialManager.HandlePhoneShopDelivered comprueba existencias de ese ID y cantidad positiva. Con el tutorial activo en el paso 0 y el huerto bloqueado, la entrega directa avanza a CookFirstDish. El paquete en tránsito espera hasta TryClaim aunque ya haya tomate en inventario.

En Lanz2EditModeTests.cs solo cambiaron los ID esperados en los dos casos directos y en la comprobación de inventario al reclamar el paquete, con y sin carrito. El tutorial ya aceptaba el ID real.

## Verificación

python Reports/Dispatch/precompila.py terminó con código 0 y cero errores en Assembly-CSharp, Assembly-CSharp-Editor, Jugador-PC y Jugador-Android. git diff --check pasó para ambos archivos C#. La revisión de los flujos fue estática. No se ejecutaron Unity ni las pruebas EditMode.
