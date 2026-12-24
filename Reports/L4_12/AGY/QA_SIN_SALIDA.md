# QA_SIN_SALIDA — Villa del Chef

Revisión estática del 24 de diciembre de 2026. Rutas de código relativas a `Assets/_Projet/Scripts/`. Las líneas corresponden al árbol local revisado. No se ejecutó Unity. Los riesgos se deducen del código y no se reprodujeron en partida.

## A. Gastar el saldo en muebles o expansiones

**Riesgo condicional.** Se puede vender mobiliario por su valor de reventa limitado al coste (Building/BuildManager.cs:1200-1204). Una silla de madera devuelve 945 según ../Resources/Furniture/chair_wood.asset:28-29. No se garantiza que queden muebles prescindibles con valor. Las recompensas de eventos dependen del evento y de si ya se cobraron (Managers/SeasonManager.cs:256-280).

El huerto requiere desbloqueo y permite recoger un cultivo maduro (Farming/CropPlot.cs:289-296). Sembrar exige pagar si la semilla tiene coste (238-248). Los doce archivos de ../Resources/Crops/ tienen coste positivo, por ejemplo crop_apple.asset:20. Cooking/ProductionContracts.cs:85-92 rechaza recetas vacías. Los ingredientes cosechados pueden suplir existencias, pero no encontré una vía garantizada desde inventario vacío, sin cultivos ni saldo.

**Cambio.** La advertencia permitía insistir. Bajo el umbral existente de 10.000, ahora se rechaza la compra si ninguna receta evaluable puede cubrirse con existencias y compra directa de lo faltante. Se agrupan requisitos repetidos y se reutiliza la cotización del teléfono (Economy/OperatingCashConfirmation.cs:25-98, Phone/PhoneShopService.cs:293-294). La comprobación se aplica antes del cobro en Building/BuildManager.cs:953-964,1034-1035,2068 y Managers/ExpansionManager.cs:192-197. UI/ExpansionUI.cs:180-186,269-270 distingue el bloqueo de la confirmación.

## B. Caducidad de ingredientes

**Riesgo si se pierde la última receta viable y falta dinero.** La caducidad ambiental retira una unidad por ciclo y la desconexión permite perder hasta tres unidades en total (Managers/PreservationManager.cs:248-278,330-350). El cambio compara la posibilidad de abastecer un plato antes y después de la retirada. Se omite solo la pérdida que eliminaría la última opción y se reduce el lote desconectado unidad por unidad (241-246,272-273,345-346). Esto puede prolongar la conservación de esa reserva mientras falte dinero. No se cambiaron tasas, precios ni fórmulas. No recupera alimentos perdidos anteriormente.

## C. Vender la última estación

**Riesgo directo para el mostrador y condicionado para cocina y frío.** Restaurant/DeliveryCounter.cs:159-178 destruye duplicados y limpia la instancia al destruirse. Managers/RecipeManager.cs:394-399 filtra pedidos según estación disponible, salvo platos listos. Otras estaciones podrían permitir otras recetas. El frío ralentiza el deterioro (Managers/PreservationManager.cs:301-320), sin evidencia de que perder el refrigerador por sí solo paralice todo el servicio.

Se protege el conjunto inicial solicitado al vender y también al guardar para evitar retirar el mismo equipo por otra vía (Building/BuildManager.cs:1122-1145,1247-1250). Se admite otra cocina del mismo tipo u otro refrigerador activo, excluyendo congeladores (2326-2333). El mostrador es único. Se permite moverlos. Guardar ya permitía recolocar desde almacén (1298,1008-1010), por lo que esta restricción es preventiva.

## D. Cerrar y reabrir con clientes

**Recuperación prevista.** Managers/RestaurantOperatingManager.cs:151-182 pasa a Closing con clientes y permite volver a abrir desde ese estado (136-147). Si se mantiene el cierre, solicita salida y puede forzar la partida (108-133). Al vaciarse comprueba la restauración de comensales antes de cerrar (184-205). Sin cambios. Falta observar en juego la reapertura durante una salida ya iniciada.

## E. Final del tutorial

**Sin bloqueo obligatorio identificado.** Managers/TutorialManager.cs:471-474,526-540 completa también al saltar, entrega 15.000 si existe EconomyManager, recarga misiones y guarda sin exigir un pago. No se comprobó que alcance para cualquier objetivo opcional posterior. Sin cambios.

## F. Bloquear puertas o clientes

**Prevención existente.** Building/BuildManager.cs:415-443 reserva el corredor y los vanos, incluido x=13, y=5..7. La colocación definitiva valida la navegación antes de aceptar (985-1000). Simula la huella y comprueba rutas del mostrador y la entrada a mesas, acceso a cocina y conectividad de puntos críticos (2557-2650,2733-2758,2932-2968). Sin cambios. La comparación de conectividad no repara aislamientos previos. Falta contrastar los recorridos con colisionadores reales.

## Alcance y verificación

La protección económica depende de que haya gestores y recetas evaluables (Economy/OperatingCashConfirmation.cs:59-98). Si faltan, permite continuar para evitar bloquear la inicialización. Esto importa al cargar, dado que la caducidad desconectada ocurre en Start (Managers/PreservationManager.cs:81-86). La estimación usa compra directa y puede ser conservadora si hay alternativas por buzón, elaboración intermedia o cosecha. No garantiza que un cliente pida ese plato ni rescata partidas ya insolventes.

Se amplió Core/Editor/EconomiaPrimeraHoraEditModeTests.cs:122-127 para cubrir la insistencia con caja vacía y la reposición. Prueba compilada, sin ejecutar. El comando `python Reports/Dispatch/precompila.py` terminó con código 0 y cero errores en Assembly-CSharp, Assembly-CSharp-Editor, Jugador-PC y Jugador-Android.
