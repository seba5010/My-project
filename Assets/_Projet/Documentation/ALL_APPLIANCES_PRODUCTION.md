# Elaboración por electrodoméstico — V3

Esta revisión extiende la mecánica de parrilla aprobada a cocina, hornos, freidora, amasado, molienda, procesado, prensa, marmita, lavado, congelado, refrigerado y microondas. Prepara también batidora y juguera con recetarios separados. Mantiene la composición visual V2; no introduce otro diseño de menú.

## Interacción compartida

Elegir chef/ayudante → tocar aparato libre → elegir receta compatible → comprobar nivel e ingredientes exactos → personaje camina → tocar ingredientes iluminados en orden y utensilio final → consumo atómico → temporizador → tocar resultado → personaje lo recoge.

Los platos/bebidas terminados reservan espacio y se transportan al pase. Harinas, masas, salsas, cortes y mezclas se recogen en inventario; su icono aparece brevemente en manos del personaje. Si no hay cupo, ruta o actor disponible, el resultado permanece en la estación. Una ruta de vuelta bloqueada conserva el plato en manos para reintentar en el mesón.

Los utensilios y verbos cambian con el aparato: moler, amasar, picar, prensar, mezclar, batir, licuar, lavar, congelar y recalentar. Los crafteos y la conservación no heredan quemado de parrilla. Los procesos calientes de CookingStation sí respetan la configuración canSpoilOnStation. No se añade energía.

## Filtrado y datos

RecipeSO mantiene requiredStation y añade outputIngredient/outputAmount para elaborar insumos intermedios sin servirlos a clientes. CraftingRecipeSO mantiene sus valores de estación históricos 0..6 y añade Batidora=7/Juguera=8, salida de ingrediente/plato y availableInRecipeBook. StationType conserva 0..11 y añade 12/13.

Los menús se filtran por contrato de datos, no por nombre de plato. Solo existe una compatibilidad adicional explícita: HornoIndustrial acepta recetas de Horno. Se muestran recetas bloqueadas con el motivo; el nivel o la falta de stock no cambian la familia del recetario. Se vuelve a validar al terminar la preparación para evitar que dos aparatos gasten el mismo inventario.

PRODUCTION_CATALOG.md y Catalogo_Produccion.csv documentan 101 elaboraciones, 28 conversiones adicionales y 4 acciones contextuales. Incluyen ingredientes por ID y etapa, cantidad de salida, segundos base, nivel, destino y estado. La disponibilidad real también depende de tener colocado el aparato y disponer de ingredientes.

Se añaden recetas de cocción para los enlaces roastedVariant/friedVariant/boiledVariant y cortes nextStage que faltaban. No se convierten todas las relaciones en recetas arbitrarias. Las variantes lavadas se mantienen como entradas diferentes. Las definiciones de bebida alimentan el resultado del crafteo de juguera; no se cuentan como otra acción independiente.

Pino y caldo se trasladan del recetario de Procesador a Cocina con las mismas entradas, cantidad, duración y XP. Los crafteos antiguos se conservan ocultos para restaurar tandas ya iniciadas. No se cambian los ingredientes originales poco habituales de harina y salsa; están anotados en el catálogo.

## Batidora y juguera

Los assets de receta ya están incluidos: dos mezclas de batidora y tres bebidas de juguera. También se prepara un queque de chocolate que usa la mezcla intermedia y un crafteo de queso para prensa. Los tiempos, precios y recetas nuevos son balance inicial revisable.

Faltan sprites oficiales de frente, espalda y perfil para los dos muebles nuevos. `Tools > Villa del Chef > Producción > Configurar batidora o juguera` permite asignarlos y crear FurnitureSO/StationSO sin sobrescribir assets existentes. El oeste usa perfil invertido, según AGENTS.md. Se omite la creación de muebles invisibles o con arte de otro aparato. Los dos insumos nuevos, las tres bebidas y el queque reutilizan iconos existentes provisionalmente; necesitan arte final propio. No se han reemplazado texturas del proyecto.

## Conservación y guardado

Lavado/congelado generan operaciones desde variantes y recetas explícitas sin duplicar la misma conversión. Frío permite guardar y retirar ingredientes por identidad y tipo de almacenamiento. Los platos se retiran físicamente del pase para guardarlos. Microondas consume una entrada de plato guardado identificada por storageID, espera y exige recogida física; no entrega directamente al pase.

SaveData pasa a versión 6 con applianceJobs y storageID aditivos. Las tandas de CraftingStation conservan la duración efectiva; los otros aparatos conservan resultado pendiente, operación, fecha de fin y estado listo. Preparaciones sin débito se cancelan al cargar. Se conserva el mecanismo de recuperación de platos transportados de V2. La maestría se acredita una sola vez por tanda; guardar/recalentar no vuelve a contarla.

## Integración y comprobación en Unity

1. Aplicar el parche adecuado indicado en LEEME.md; no aplicar el parche completo y el incremental juntos.
2. Abrir Unity y resolver primero cualquier error de compilación. Aquí solo se ha revisado sintaxis C#, datos y parches.
3. Ejecutar `Tools > Villa del Chef > Producción > Auditar catálogo`, fuera de Play. Revisa referencias, IDs, enums persistidos y recetarios por estación con el adaptador real. El auditor no modifica recetas.
4. Configurar los sprites de batidora y juguera con la ventana anterior. Confirmar PPU 16, Point y sin compresión. El editor no sobrescribe una configuración existente.
5. Revisar KITCHEN_LAYOUT_DESIGN.md para proporciones y distribución.
6. Probar los casos de la tabla siguiente desde 00_Boot y repetir en Android vertical/horizontal.

| Caso | Resultado esperado | Estado |
| --- | --- | --- |
| Abrir molino/batidora/juguera/horno | Cada recetario muestra solo su elaboración; horno industrial acepta horneado | Pendiente Unity |
| Tomate entero/lavado/picado | Cada requisito usa su ID; no se sustituyen automáticamente | Pendiente Unity |
| Dos actores/aparatos y último ingrediente | Una tanda consume; la otra falla sin débito parcial | Pendiente Unity |
| Doble toque preparar/recoger | Una tanda y una salida; sin doble XP/maestría | Pendiente Unity |
| Harina/masa/salsa/carne cocida | Recogida física, salida al inventario, nunca pedido de cliente | Pendiente Unity |
| Bebida/plato final | Transporte físico y reserva de cupo en pase | Pendiente Unity |
| Guardar plato, recalentar y recoger | Una sola identidad; no duplica ni reaplica maestría | Pendiente Unity |
| Refrigerado y congelado del mismo ingrediente | Retira del depósito correcto | Pendiente Unity |
| Guardar/cerrar/abrir en cada aparato | Recupera entrada consumida como una sola salida pendiente | Pendiente Unity |
| Trabajo legacy de pino/caldo en procesador | Se puede terminar y recoger; nuevas tandas solo en Cocina | Pendiente Unity |
| Mover/vender aparato preparando/procesando/listo | Bloqueado hasta liberar tarea/salida | Pendiente Unity |
| Chef/ayudante ocupado sirviendo | Conserva exclusión de órdenes y servicio de V2 | Pendiente Unity |

No hay Unity ni compilador C# disponible en el entorno de preparación. No se han ejecutado estos checks del Editor, Play Mode, Animator, compilación ni APK. El ZIP contiene fuentes y parches revisables; no un juego compilado. No se hicieron commit/push.


## Ampliación V4

Las referencias anteriores a arte pendiente y mesones puramente visuales corresponden a V3. V4 incluye cuatro vistas por aparato, soportes físicos y utensilios reutilizables. Añade tostadora/cafetera/hervidor con recetas y provisiones comprables, y quemado configurable por crafteo (activado en tostadas). El catálogo actualizado y BASIC_KITCHEN_PACK_V4.md describen el comportamiento vigente.
