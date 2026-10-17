# Cocina básica V4: instrumentos, lógica y arte

> Integración local y recuperación tras el apagado: consultar
> [KITCHEN_V4_INTEGRATION_REPORT.md](KITCHEN_V4_INTEGRATION_REPORT.md)
> para los resultados reales de Unity, las correcciones y las limitaciones.

Paquete para `seba5010/My-project`, base `499c87b676c56843599fd007056c62cbcaeec37f`. Continúa la cocina física y la interfaz de referencia V2/V3.

## Contenido exacto

26 elementos catalogados: cinco aparatos, quince utensilios/conjuntos reutilizables y seis muebles de apoyo. Incluye **23 PNG nuevos con cuatro vistas cada uno: 92 sub-sprites**. Mesón, cajonera y especiero reutilizan el arte direccional que ya está en Git. No se reemplazan texturas originales.

Cada atlas nuevo es 2×2: arriba izquierda frente/sur, arriba derecha espalda/norte, abajo izquierda perfil derecho/este, abajo derecha perfil izquierdo/oeste. Los .meta importan cuatro sprites, PPU 16, Point, sin mipmaps ni compresión. El importador general se ajusta solo para permitir Multiple en la carpeta BasicPack. La orientación intercambia sprites; no gira muebles en Z. Los PNG son nuevas propuestas generadas con el arte actual como referencia de estilo; confirmar su ajuste visual dentro de la escena.

## Catálogo

| N.º | Elemento | Uso implementado | Arte |
| ---: | --- | --- | --- |
| 1 | Batidora de pedestal | Batir dos mezclas de repostería; salida al inventario. | stand_mixer.png (frente/espalda/derecha/izquierda) |
| 2 | Juguera/licuadora | Preparar tres bebidas; chef/ayudante las traslada al pase. | blender.png (frente/espalda/derecha/izquierda) |
| 3 | Tostadora | Tostadas de pan; retirar en 60 s o limpiar si se queman. | toaster.png (frente/espalda/derecha/izquierda) |
| 4 | Cafetera | Café de filtro, con agua potable y café molido; llevar al pase. | coffee_maker.png (frente/espalda/derecha/izquierda) |
| 5 | Hervidor eléctrico | Agua hervida como insumo e infusión de té como bebida. | kettle.png (frente/espalda/derecha/izquierda) |
| 6 | Tabla de picar | Apoyo visible al cortar o pelar ingredientes. | cutting_board.png (frente/espalda/derecha/izquierda) |
| 7 | Cuchillo de chef | Paso de corte; aparece en el personaje durante la preparación. | chef_knife.png (frente/espalda/derecha/izquierda) |
| 8 | Olla con tapa | Cocción y mezclas calientes; aparece sobre la zona de trabajo. | lidded_pot.png (frente/espalda/derecha/izquierda) |
| 9 | Sartén | Preparación con sartén, según el perfil o requisitos de la receta. | frying_pan.png (frente/espalda/derecha/izquierda) |
| 10 | Espátula y cuchara | Remover y preparar frituras; conjunto reutilizable. | spatula_spoon.png (frente/espalda/derecha/izquierda) |
| 11 | Cucharón | Paso de cocción/caldo, después de la olla. | ladle.png (frente/espalda/derecha/izquierda) |
| 12 | Pinzas | Parrilla y tostadas; utensilio del personaje. | tongs.png (frente/espalda/derecha/izquierda) |
| 13 | Boles de mezcla | Recipientes sobre la zona de preparación de mezclas. | mixing_bowls.png (frente/espalda/derecha/izquierda) |
| 14 | Colador | Lavado y prensado/escurrido como paso de preparación. | colander.png (frente/espalda/derecha/izquierda) |
| 15 | Rallador y pelador | Pelado previo de verduras enteras lavadas en las recetas de preparación nuevas. | grater_peeler.png (frente/espalda/derecha/izquierda) |
| 16 | Batidor manual | Paso de batido después del bol de mezcla. | hand_whisk.png (frente/espalda/derecha/izquierda) |
| 17 | Rodillo | Paso de amasado con rodillo. | rolling_pin.png (frente/espalda/derecha/izquierda) |
| 18 | Jarra y cucharas medidoras | Medición para masas, bebidas, café y hervidor. | measuring_set.png (frente/espalda/derecha/izquierda) |
| 19 | Balanza de cocina | Pesado de molienda y masas sobre la zona de trabajo. | kitchen_scale.png (frente/espalda/derecha/izquierda) |
| 20 | Bandeja y molde | Preparación de horneado: bandeja y molde reutilizables. | baking_set.png (frente/espalda/derecha/izquierda) |
| 21 | Mesón de trabajo | Mesa real 2×1, dos plazas; ocupa suelo y se guarda por instancia. | Existente: station_prep_table_steel (frente/espalda/perfil; oeste invertido) |
| 22 | Mueble con cajones | Acceso físico al catálogo del kit de utensilios. | Existente: counter_service_steel (frente/espalda/perfil; oeste invertido) |
| 23 | Estante de especias | Acceso al kit de utensilios; apoyo visual, sin recetas de especias inventadas. | Existente: shelf_kitchen_spices (frente/espalda/perfil; oeste invertido) |
| 24 | Escurridor | Sobre mesón; consulta del kit. Apoyo visual de secado, sin un sistema nuevo de suciedad. | dish_rack.png (frente/espalda/derecha/izquierda) |
| 25 | Basurero | El personaje retira el contador de residuos de tandas quemadas limpiadas. | waste_bin.png (frente/espalda/derecha/izquierda) |
| 26 | Contenedores de ingredientes | Sobre mesón; permite comprar agua potable, café molido y hojas de té. | ingredient_containers.png (frente/espalda/derecha/izquierda) |

## Aparatos y recetario

La selección del personaje funciona como en V3: seleccionar chef o ayudante, tocar aparato, elegir receta, caminar hasta él y completar los círculos de ingredientes/utensilios. El inventario se valida otra vez y se consume una sola vez al finalizar la preparación. Durante el temporizador el aparato está ocupado. Después se solicita la recogida física. Los insumos van al inventario; platos y bebidas viajan en manos del personaje al pase con reserva de plaza. Los círculos se paginan de cinco en cinco cuando hay varios utensilios.

El menú exige el CraftingStationType exacto. Batidora: dos mezclas; juguera: tres bebidas; tostadora: tostadas; cafetera: café de filtro; hervidor: agua hervida y té. Los recetarios de molino, amasado, procesador, prensa, marmita, lavado, frío y los aparatos calientes existentes conservan sus filtros. El horno industrial acepta también el recetario del horno común.

Tostadas: 8 s de cocción y 60 s para retirar. Después quedan quemadas, no se pueden recoger, y el chef/ayudante debe caminar y limpiar durante 2 s. Los ingredientes gastados no regresan. El estado quemado y la edad de espera se guardan, incluido el tiempo sin conexión. Las recetas de mezclas, jugos, café, té y agua no reciben quemado artificial; el flag de deterioro es configurable por crafteo.

Los nuevos suministros se compran desde los contenedores: agua 2 monedas, café molido 6, té 4. Son precios y tiempos iniciales de balance. El hervidor produce agua hervida para la infusión. Los iconos de alimentos nuevos se reutilizan provisionalmente; las cuatro vistas nuevas corresponden a instrumentos y muebles, no a nuevos platos ilustrados.

## Mesones reales

KitchenWorkSurface es un GridObject independiente, con FurnitureSO, collider, ocupación 2×1, ID propio y dos plazas. El microondas histórico, los cinco aparatos nuevos, el escurridor y los contenedores se montan sobre un soporte. No ocupan una segunda capa de suelo ni sobrescriben la ocupación del mesón. Su navegación usa el perímetro completo de ese soporte, mientras su collider de tipo trigger permite seleccionar cada aparato sin bloquear al personaje. La selección prioriza el aparato montado frente al soporte cuando se superponen.

En Construir > Cocina, apunta a un mesón con plaza libre para instalarlo. Si apuntas a suelo válido sin un mesón, el kit crea una base real incluida en el precio del aparato. El fantasma muestra la base y valida su huella, zona, desbloqueo y navegación. Una base adicional puede comprarse por separado; su venta vale cero para evitar convertir bases incluidas en monedas. La elección de plaza libre sigue el orden del mesón.

Puedes mover o vender un aparato cuando esté libre. Cancelar el movimiento conserva la plaza original. Para mover/vender una mesa debes retirar antes sus aparatos; un trabajo o una recogida activa bloquea la operación. Los soportes vacíos quedan disponibles para reutilizar.

Al cargar partidas anteriores, primero se vinculan trabajos con el ID de instancia original y después se buscan/crean soportes. Si hace falta otro sitio válido, se usa el más próximo que pase las comprobaciones. Si la cocina está completamente llena, el objeto se conserva pendiente de soporte, con aviso: despeja espacio y muévelo a un mesón. No se permite iniciar producción sin soporte.

## Utensilios y apoyos

Los quince utensilios/conjuntos son un kit inicial reutilizable, no ingredientes consumibles ni quince máquinas con menús iguales. KitchenToolSO enlaza sus cuatro vistas. Cada receta puede especificar requiredToolIDs; si no lo hace se usa el perfil de elaboración. Cada utensilio añade un paso visible a la preparación, aparece en manos del chef o sobre la estación según su tipo y registra usos en el guardado. Tabla, olla, bol, balanza, bandeja y medidores se muestran sobre la zona de trabajo.

Cajonera, especiero y escurridor permiten caminar hasta ellos y consultar el kit. El escurridor representa el apoyo de secado; no añade un sistema de higiene o durabilidad. El basurero vacía solo el contador de residuos procedente de limpiar tandas quemadas. Los contenedores abren la compra de los tres suministros nuevos; no regalan ingredientes ni borran stock.

## Guardado e integración

SaveData v7 añade host/plaza a cada mueble, instanceID a los trabajos, kit/usos y residuos. Las restauraciones buscan ID antes de usar coordenadas heredadas: dos aparatos en la misma mesa conservan trabajos separados. Los enums anteriores conservan sus números; los nuevos tipos se agregan al final. Se restauran soportes antes que aparatos y el montaje evita registrar ocupación de suelo por duplicado.

Los once FurnitureSO de aparatos/apoyos vienen creados en Resources/Furniture y se agregan al catálogo aunque la escena tuviera una lista serializada antigua. Los apoyos aparecen en la pestaña Cocina. No hay que asignar a mano los cuatro sprites de los cinco aparatos. Los utensilios están en Resources/KitchenTools y los PNG en Art/Kitchen/BasicPack.

## Verificación en Unity

1. Aplicar un solo parche compatible, importar y verificar compilación. No hay Unity ni compilador C# en el entorno que preparó este ZIP.
2. Ejecutar Tools > Villa del Chef > QA > Validar instrumentos V4 y Producción > Auditar catálogo, fuera de Play.
3. En una escena vacía, QA > Probar plazas de mesón V4 (escena vacía). Comprueba capacidad, exclusión, desmontaje, navegación y que los aparatos no alteran la ocupación del soporte.
4. En Play, colocar dos aparatos en un mesón, intentar un tercero, girar cada uno 0/90/180/270, iniciar ambos trabajos, guardar/cargar mientras comparten mesa y recoger con personajes distintos. Confirmar que no se duplica ni cruza la producción.
5. Mover/cancelar/vender aparatos libres; rechazar mover mesa equipada o aparato ocupado. Probar auto-base en sitio libre y rechazo si bloquea zona o circulación.
6. Completar las cuatro recetas nuevas; comprar insumos desde contenedores. Quemar tostadas, salir durante la espera, cargar, limpiar y vaciar residuos en basurero.
7. Revisar proporciones respecto al chef, sorting, clics de aparatos y colisiones en las cuatro orientaciones, más Android. El catálogo visual es una previsualización de assets, no una captura del juego ejecutado.

Se comprobaron sintaxis C#, contratos de datos y referencias, atlas y parches fuera de Unity. Las auditorías de Editor y el recorrido real quedan preparados para ejecutar en el proyecto.
