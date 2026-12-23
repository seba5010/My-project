# Villa del Chef · Papa, té y comandas

22 de diciembre de 2026. Las referencias de línea corresponden a la copia de trabajo verificada. Los archivos de juego están bajo `Assets/_Projet/` salvo el complemento visual indicado.

## H-03 · Papa

- Corregí `Resources/Ingredients/ing_papa_congelada.asset:28`. Al descongelar se obtiene `ing_potato`, incluso para existencias congeladas anteriores. La referencia inversa de `ing_potato.asset:27` conserva la cadena de frío. La papa lavada ya existente puede congelarse de nuevo mediante `ing_papa_lavada.asset:27`.
- Verifiqué la selección de variante en `Scripts/Phone/PhoneShopService.cs:222,307,438` para pedidos individuales y carrito. Tanto `Scripts/Managers/PreservationManager.cs:374,379,694,712` como `Scripts/Cooking/ApplianceWorkstation.cs:110` usan la referencia corregida. No hizo falta cambiar la tienda ni la conservación.
- El GUID de salida coincide con `Resources/Recipes/prep_asar_ing_potato.asset:28`, `prep_cocer_ing_potato.asset:28`, `prep_freir_ing_potato.asset:28`, `Resources/CraftingRecipes/craft_flour.asset:22` y `craft_sauce.asset:22`.

## H-02 · Infusión de té

- Actualicé la descripción de `Resources/Recipes/rec_te.asset:43`. El recetario la muestra en `Scripts/UI/PhoneUIController.RecipeBook.cs:297` e indica dónde comprar el aparato en las líneas 172 y 300. El hervidor se compra en Construir y se coloca sobre un mesón según `Resources/Furniture/station_hervidor.asset:24,45`.
- El teléfono vende agua potable y hojas de té desde nivel 1 según `Resources/Ingredients/ing_agua_potable.asset:50-52`, `ing_te_seco.asset:50-52` y el filtro de `Scripts/Phone/PhoneShopService.cs:76,120-123,171-181`. Conservé el agua hervida como producto intermedio sin precio de compra.
- En el hervidor, hervir una unidad de agua potable y recoger el resultado (`Resources/CraftingRecipes/craft_hervir_agua.asset:22,29-36`). En el mismo aparato, combinarla con una unidad de hojas (`craft_te.asset:22,29-36`). Los ingredientes y el plato de salida coinciden con `Resources/Recipes/rec_te.asset:26-31`. No se modificaron los crafteos, las fórmulas ni los tiempos.

## Rendimiento · Hallazgo 1

- `Assets/VillaDelChef/UIEnhancement/Scripts/KitchenVisualOverlayAddon.cs:59,132-166` se suscribe al activarse y se desuscribe al desactivarse. Al abrir y al recibir `OnOrdersChanged` obtiene una copia de la lista. Con la lista vacía no hay consultas periódicas.
- `Scripts/UI/OrderBoardService.cs:370-399` comprueba el ticket sin crear un predicado por comanda. Con pedidos activos, cada 0,15 s se actualizan la paciencia y la presentación sobre la copia local. Solo se reordena si cambió la prioridad. Se vuelve a consultar la lista si la mesa registró una reserva, entrega o baja sin evento. `GetActiveOrders` conserva las copias independientes en la línea 226.
- `Scripts/UI/OrderBoardUI.cs:204-208,289,341-361,393-402` actualiza el contador al reconstruir la lista por apertura o evento. El refresco de los temporizadores ya no cuenta las tarjetas por frame ni sobrescribe el mensaje de lista vacía.
- Se mantiene el evento con campo de respaldo en `OrderBoardService.cs:28` y el aislamiento R34 por suscriptor en las líneas 438-465. Contratos de regresión en `OrderPresentationEditModeTests.cs:87,151` y `SceneCycleAuditD20EditModeTests.cs:245-261`.

## Verificación y pendientes

- Verifiqué 14 enlaces de los assets contra los GUID de sus archivos de metadatos. Roslyn compiló 385 fuentes de ejecución y 327 de Editor con cero errores. Hubo 53 advertencias de ejecución y ninguna de Editor. No se omitió ningún error de `CustomerController.cs`. Respuestas y registros locales en `Temp/PapaTeRoslyn/`.
- La compilación de Editor detectó tres accesos directos a un campo interno de otro ensamblado en `PrologoMejorasEditModeTests.cs`. Para compilar la suite completa adapté esos accesos en las líneas 24-25, 39, 55 y 231 al patrón de reflexión de `AndroidSoloRestauranteEditModeTests.cs:16-17`. Se conserva la visibilidad de `SceneAvailability.cs:17`.
- Pendiente en Unity a cargo de Claude. Ejecutar los cinco casos de `Scripts/Core/Editor/PapaTeOrdenesFixEditModeTests.cs:67,90,120,141` y las suites `OrderPresentationEditModeTests`, `OrderBoardServiceEditModeTests`, `KitchenUIAddonEditModeTests`, `SceneCycleAuditD20EditModeTests` y `PrologoMejorasEditModeTests`. Los casos de ingredientes simulan la recepción en inventario con el catálogo y la variante reales. Quedan por probar el cobro y retiro por buzón, la recogida física en el hervidor y la lectura de la ficha en móvil. Medir asignaciones del banner con el Profiler. No se ejecutó Unity.
