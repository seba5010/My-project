# Muebles: almacenar y vender

## Objetivo

El modo construcción debe ofrecer dos acciones distintas y reversibles:

- **Almacenar** retira el mueble del restaurante sin pagar ni devolver monedas. La unidad pasa a la bodega y puede colocarse nuevamente sin costo.
- **Vender** retira definitivamente el mueble y acredita su `sellPrice`. Requiere confirmación explícita.

Esta separación evita que reorganizar el restaurante se sienta como una penalización económica y permite probar distribuciones nuevas sin recomprar muebles.

## Modelo de datos recomendado

La bodega debe persistirse por `furnitureID` y cantidad, no como una lista de objetos visuales. El campo heredado `pendingFurnitureToPlace` ya representa unidades compradas aún no colocadas y puede migrarse a una estructura con cantidades, por ejemplo `StoredFurnitureEntry { furnitureID, amount }`.

Un mueble colocado conserva un `instanceID` único. Al almacenarlo se elimina su `PlacedFurnitureData` y se incrementa una unidad en bodega. Al volver a colocarlo se crea una nueva instancia física y se consume exactamente una unidad almacenada. No se cobra oro y nunca se duplican ambas representaciones a la vez.

## Flujo de almacenar

1. El jugador selecciona un mueble libre en modo construcción.
2. El sistema valida las mismas restricciones utilizadas para mover o vender: no puede haber comensales sentados, platos/reservas activas, procesos de cocina en curso ni aparatos montados sobre el mueble.
3. Se desvinculan mesa y sillas, o aparato y mesón, de forma segura.
4. Se libera la ocupación de grilla, se elimina el objeto activo y se incrementa la cantidad de bodega.
5. Se guarda la transacción una sola vez y el catálogo muestra `En bodega: N`.

La operación debe ser atómica: si no puede completarse el guardado o la desvinculación, el objeto permanece en su posición original y la bodega no cambia.

## Flujo de vender

1. El jugador elige **Vender** y ve nombre, precio de reventa y una advertencia de que la operación es definitiva.
2. Tras confirmar, se vuelven a comprobar las restricciones de uso.
3. Se libera grilla y relaciones, se elimina la instancia y se acredita una sola vez `sellPrice`.
4. El snapshot se marca como modificado y se guarda.

Una unidad almacenada también puede venderse desde la bodega: se reduce su cantidad y se acredita `sellPrice`, sin crear un objeto temporal en el mundo.

## Interfaz propuesta

Al tocar un mueble en construcción aparece una tarjeta compacta con **Mover**, **Rotar**, **Almacenar** y **Vender**. La bodega forma una pestaña del catálogo y prioriza los muebles disponibles sin costo. La acción de vender usa modal de confirmación; almacenar no necesita confirmación destructiva, pero sí una notificación breve de éxito.

## Invariantes y prevención de duplicados

- Una unidad existe en exactamente un estado: colocada o almacenada.
- Cada objeto colocado tiene un `instanceID` único y cada snapshot se sanea antes de reconstruirse.
- Guardar ignora referencias repetidas al mismo componente.
- Cargar elimina duplicados inequívocos por `instanceID`; en saves antiguos sin identidad, por `furnitureID`, celda, rotación y host/slot.
- Mover no crea ni consume inventario.
- Cancelar una mudanza restaura la misma instancia y su ocupación original.
- Vender acredita monedas sólo después de retirar correctamente la unidad.

## Pruebas de aceptación futuras

- Almacenar y recolocar una mesa conserva una sola unidad total.
- Guardar/cargar con muebles colocados y almacenados conserva cantidades e identidades.
- Dos llamadas de carga no crean una segunda mesa.
- Cancelar movimiento no añade unidades a la bodega.
- Vender desde mundo y desde bodega acredita exactamente una vez.
- Una mesa ocupada, estación trabajando o mesón con aparatos rechaza almacenar y vender.
