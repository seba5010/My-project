# Villa del Chef · Correcciones de la pasada 78

El XML de entrada en `Reports/L4_12/pass78/editmode.xml:2` registra 1640 casos, 1630 aprobados, 5 fallidos y 5 omitidos. Las rutas de código y datos siguientes son relativas a `Assets/_Projet/`. Líneas posteriores a los cambios.

## Cinco fallas

- **Selección de personaje (1)**. `Scripts/UI/PrologueController.cs:814` dice «Este personaje no tiene ropa de chef. Usará ropa de calle.» para personajes sin uniforme. Se conserva la comprobación de `Scripts/Core/Editor/StreetClothesPlayerSelectionTests.cs:47-50`.
- **Carrito (2)**. `Scripts/Core/Editor/EconomiaPrimeraHoraEditModeTests.cs:125` espera «Directo $551 vs Paquete $1.940 (+2 min)» en Directo y Paquete. Coincide con `Scripts/Phone/PhoneShopService.cs:366`. Se mantienen precios, tiempo y fórmula.
- **Nivel del comerciante (1)**. `Scripts/Core/Editor/VendorRelationshipAndArcLevelEditModeTests.cs:440-442` marca el tutorial completo en el guardado en memoria. La visita a Vicuña ocurre después del tutorial según R37. La prueba mantiene los avisos de nivel 4 y 7 y exige poder aceptar al llegar al 4 (`VendorRelationshipAndArcLevelEditModeTests.cs:252-281`). Dar prioridad al nivel durante el tutorial contradiría `Scripts/Core/Editor/MisionesN15FixEditModeTests.cs:153-167`, que exige ocultar las ofertas y devolver nivel 0 mientras dure el bloqueo.
- **Cierre del arco (1)**. La línea 307 original fallaba en la aceptación, antes de comprobar el HUD. En `Scripts/Core/Editor/VendorRelationshipAndArcLevelEditModeTests.cs:304-332` se acepta el encargo de Elena con el tutorial terminado. Después se simula un tutorial activo con un gestor aislado y se comprueba que una oferta de Bruno antes disponible queda bloqueada. Se exige que el encargo de Elena se complete y el aviso mencione a Elena y al Kuchen de Manzana.

Se conservó la lógica de producción. `Scripts/Managers/QuestManager.cs:521-526,568-572,625-627` restringe ofertas y aceptación. El cobro comprueba el progreso en `QuestManager.cs:1217-1222,1321-1326` y el cierre invoca el aviso en `QuestManager.cs:1428-1433,1522-1533` sin consultar el bloqueo de ofertas.

## Plan de tareas chicas

- **A. Construir**. `Scripts/UI/BuildUI.cs:260-285` crea una sola zona de recorte para las tarjetas bajo el panel. Reserva 145 unidades por lado para los botones, deja las pestañas fuera de la máscara y permite columnas flexibles. Cada recarga detiene la inercia y vuelve al inicio. Usa `Scripts/UI/UIScrollHelper.cs:13-91`.
- **B. Papaya**. `Resources/Ingredients/ing_papaya_entera.asset:16` muestra «Papaya fresca» y `Resources/Recipes/rec_dulce_papaya_elqui.asset:16` muestra «Dulce de Papaya». `Scripts/Core/Editor/Lote05FoodCatalogSetup.cs:46,81-82` replica los nombres y la descripción de la receta de la línea 44. El último argumento de `Scripts/Progression/ReputationMilestones.cs:85` alimenta únicamente el texto del HUD (`rewardText`, líneas 41-52). Se actualizó esa etiqueta. Se mantienen los identificadores y referencias.
- **C. Huerto**. `Scripts/Core/RestaurantBootstrap.cs:1954` usa `RestoreState` con la hora actual al crear la parcela de respaldo tras el tutorial. Evita sonido y evento de siembra manual (`Scripts/Farming/CropPlot.cs:186-218`). Se conserva el cultivo maduro del tutorial en la línea 1950 y el registro de la parcela en 1958-1959.

## Verificación

Roslyn del SDK .NET 10.0.401 con los archivos de respuesta de `Library/Bee/artifacts/1900b0aE.dag/` y salidas redirigidas a `Temp/Pass78Roslyn/`. Editor usó la referencia de runtime recién compilada. Los archivos .rsp y .log quedan en esa carpeta.

| Ensamblado | Fuentes | Errores | Advertencias | Salida |
|---|---:|---:|---:|---:|
| Assembly-CSharp | 385 | 0 | 8 | 0 |
| Assembly-CSharp-Editor | 327 | 0 | 0 | 0 |

Las advertencias corresponden a líneas ajenas a los cambios. Se cotejaron los seis bloques del plan con los archivos finales. La revisión de espacios con Git señaló un espacio final preexistente en `Scripts/Core/RestaurantBootstrap.cs:1555`, que se dejó intacto.

Unity queda a cargo de Claude. Falta repetir EditMode, recorrer el catálogo con rueda y arrastre, cambiar de filtro y verificar ROTAR y LISTO con al menos 420 unidades de ancho de panel. Comprobar también las etiquetas de papaya y la creación procedural del huerto sin sonido, seguida de una siembra manual con sonido.
