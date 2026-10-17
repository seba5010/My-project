# Cocina por estaciones y traslado al mesón

> Estado local de integración V4 (17-10-2026): el guardado vigente es v7.
> Los resultados de compilación, importación, Play, regresión y revisión visual
> están en [KITCHEN_V4_INTEGRATION_REPORT.md](KITCHEN_V4_INTEGRATION_REPORT.md).
> Las secciones V2/V3 y su matriz describen la entrega original del paquete.

Fecha: 16 de octubre de 2026 (Chile). Estado: revisión V2 ajustada a las capturas; pendiente compilar y jugar en Unity.
Base revisada: seba5010/My-project, main, commit 499c87b676c56843599fd007056c62cbcaeec37f.

## Qué cambia

Antes, CookingStation.CollectFinishedDish añadía el plato inmediatamente a DeliveryCounter. Ahora el chef o un ayudante reserva la estación, camina hacia ella, retira el plato, lo lleva en sus manos y lo deposita en el mesón. Desde allí continúa el servicio automático existente del ayudante a los comensales.

El circuito es: estación libre → personaje en camino → preparación por ingredientes → cocción autónoma → listo para retirar → traslado → mesón → servicio existente a la mesa. Si el plato permanece demasiado tiempo sobre la estación: estropeado → desplazamiento del personaje → limpieza → estación libre.

## Controles

1. Tocar una estación libre abre su recetario, filtrado por tipo de estación. Elegir el plato en el carrusel inferior actualiza la receta grande del centro; no inicia la cocción todavía. Se ven iconos reales de ingredientes, disponible/necesario, plato terminado, duración, precio y maestría. Las recetas por desbloquear indican el nivel.
2. Elegir Chef o Ayudante en el recetario, o tocar al personaje en el mundo antes de abrirlo. Por defecto se usa el protagonista elegido en la partida. Si el ayudante está atendiendo una mesa, no se interrumpe su trabajo: elegir al chef o esperar.
3. Pulsar PREPARAR. El personaje se desplaza usando la cuadrícula y el A* existentes. No comienza a cocinar desde lejos.
4. Sobre la estación aparecen todos los pasos en círculos: ingredientes más utensilio final. Los pasos futuros se atenúan, el activo se amplía y los completados muestran un check. Para recetas extensas se muestran grupos de cinco pasos, avanzando al grupo actual. Tocar cada ingrediente en orden y después el círculo del utensilio para terminar la preparación. Después del último paso se valida y consume toda la lista de una sola vez. Las representaciones de picar/mezclar usan IsCooking del Animator existente.
5. Durante la cocción, el personaje queda disponible para otra tarea. La estación muestra comida en proceso, vapor y una cuenta regresiva.
6. Al estar listo se muestra el plazo de retirada. Se puede tocar primero el plato/estación y después elegir quién lo retira, o seleccionar al personaje antes. Pulsar RETIRAR AL MESÓN para dar la orden.
7. El personaje reserva espacio antes de ir a buscar el plato. El temporizador de deterioro continúa durante su recorrido. Solo se retira si aún está disponible al llegar. Se ve el plato transportado hasta el mesón; el ayudante usa luego su servicio existente a las mesas.
8. Si se bloquea el regreso, el personaje conserva el plato. Despejar la ruta, seleccionar a ese personaje y tocar el mesón para reintentar. Escape cancela la tarea actual; una comida en las manos se conserva para reintentar su entrega. En preparación también existe el botón Cancelar.
9. Para comida estropeada, elegir un personaje y pulsar LIMPIAR. Debe caminar y limpiar durante 2 segundos. No se cobra energía ni monedas por limpiar.

## Decisiones de adaptación a Villa del Chef

Estos parámetros son decisiones propias de esta implementación, no afirmaciones sobre las reglas históricas exactas de ChefVille. El video no pudo recuperarse. Se usaron las dos capturas proporcionadas y el relato del usuario como referencias visuales y funcionales.

- Se mantiene la decisión del proyecto de no incorporar energía.
- No se modifican sprites, rostros, proporciones ni las hojas de personajes. Los gráficos de comida y estación proceden de los assets ya existentes. No se gira mobiliario nuevo en Z.
- El recetario V2 sigue la composición de las capturas: restaurante visible bajo un oscurecimiento, cabecera de parrilla enmarcada, círculos grandes de ingredientes a la izquierda con cantidades y checks, flechas azules hacia estación/plato centrales, maestría y recompensas a la derecha, reloj y botón verde con borde amarillo debajo y carrusel inferior de platos. En el mundo se muestran las burbujas de ingredientes y la del utensilio al mismo tiempo, formando un arco; el paso activo se amplía e ilumina con una flecha amarilla. Se eliminan las tarjetas rectangulares y los paneles oscuros de la propuesta anterior.
- Se usan las estaciones y recetas actuales. No se agregan Wok, nuevas tiendas ni nuevos modelos de hornos sin sus datos y arte.
- Se mantiene 1 plato por tanda, compatible con los pedidos individuales existentes. No se anuncia un lote de 25 porciones cuando el modelo actual no lo soporta.
- La maestría se registra una vez al completar la entrega física al mesón: 3, 8 y 20 tandas acumuladas desbloquean 1, 2 y 3 estrellas. Cada estrella reduce 5% el tiempo de futuras cocciones; no altera la tanda que ya está cocinando. Traslados posteriores de ese mismo plato no suman de nuevo.
- No se implementan envío de recetas por correo, nuevas monedas ni recompensas por porciones inexistentes.

## Estados y garantías

| Estado | Ingredientes consumidos | Acción disponible |
| --- | --- | --- |
| Idle (0) | No | Abrir recetario |
| Preparing (3) | No | Tocar ingredientes o cancelar |
| Cooking (1) | Sí, una sola vez | Ver cuenta regresiva |
| DishReady (2) | Sí | Elegir actor y retirar |
| Burnt (4) | Sí, perdidos | Elegir actor y limpiar |
| Cleaning (5) | Ya perdidos | Esperar al personaje |

Los valores antiguos 0, 1 y 2 se conservan. La estación y el actor se reservan por tarea; el mesón reserva capacidad para cada traslado. La IA de camarero no disputa el mismo ayudante mientras cumple una orden de cocina. Los requisitos duplicados de un ingrediente se suman antes de autorizar el gasto. Las notificaciones de inventario se emiten después del débito completo.

No se permite mover o vender una cocina con trabajo pendiente ni un mesón con platos o cupos reservados. Una ruta que se bloquea aborta el avance; no se usa teletransporte para completar tareas normales.

## Configuración por receta

- `cookTimeSeconds`: duración base.
- `collectionGraceSeconds`: ventana de retiro. Si es 0, se calcula el máximo entre 60 segundos y el doble de la duración efectiva de cocción.
- `canSpoilOnStation`: si es falso, esa receta puede esperar en la estación indefinidamente.
- Los campos nuevos tienen valores iniciales para assets existentes; revisar en Inspector después de importar.

## Guardado y recuperación

SaveData pasa a versión 5 con campos aditivos. Se guardan duración efectiva, tiempo de comida lista, ventana de retiro, estado estropeado, maestría y platos que transporta KitchenActor. Los guardados anteriores se leen sin exigir campos nuevos. La ventana de deterioro no se reinicia al cargar.

Una preparación incompleta todavía no consume ingredientes y se cancela al cargar. Una limpieza incompleta vuelve al estado estropeado. Los platos que estaban siendo transportados se recuperan sobre el mesón al cargar, usando el búfer de desborde existente si hace falta; no se intenta reanudar una ruta antigua que podría haber cambiado. Desactivar un personaje durante un transporte usa recuperación segura al mesón cuando este existe. Son excepciones de recuperación, no el comportamiento normal visible del traslado.

La pausa de la aplicación guarda y, al volver, aplica el tiempo transcurrido a las cocinas de la escena. Se conserva el comportamiento del resto de los subsistemas.

## Archivos principales

- CookingStation: estados, validación, preparación, retiro, deterioro, limpieza y persistencia.
- KitchenActor (nuevo): selección, exclusión de tareas, recorridos, transporte y recuperación.
- KitchenStationView (nuevo): información y botones sobre la estación.
- CookStationUI: una receta seleccionada en gran formato, carrusel inferior de platos, círculos de ingredientes, guía, reloj, botón verde y selección de actor.
- KitchenReferenceLayout / KitchenReferenceGraphic: composición y formas UI vectoriales (círculos, bordes, estrellas, flechas y utensilio) sin modificar sprites existentes.
- DeliveryCounter: reservas de capacidad, depósito físico y recuperación sin pérdida por aforo.
- WorkerController / PlayerController / TouchInputManager: conectan al personaje elegido y conservan el servicio existente.
- InventoryManager: transacción completa y requisitos duplicados.
- RecipeManager / CookingRules: maestría y reglas compartidas.
- SaveData / SaveManager: datos aditivos y pausa móvil.
- BuildManager: evita mover/vender objetos que contienen comida o reservas.
- KitchenFlowValidation: 18 comprobaciones para ejecutar en Unity Editor.

## Verificación realizada aquí

Se analizaron los fuentes C# descargados y modificados con un parser de C#: sin errores de sintaxis. Se verificó que el parche se aplica sobre las copias base revisadas y reconstruye exactamente los archivos preparados. No hay Unity ni compilador C# en este entorno: no se ejecutaron Play Mode, builds de Android, los 18 checks del Editor ni pruebas visuales de los Animator. Una revisión de sintaxis no demuestra compilación ni funcionamiento del juego.

## Validación obligatoria en Unity

Abrir una escena vacía fuera de Play y ejecutar `Tools > Villa del Chef > QA > Validate Kitchen Flow Rules`. Después abrir `00_Boot` y probar el circuito en la escena real. La herramienta no se ejecuta si encuentra managers de guardado o inventario activos, para no alterar una partida.

| Caso | Resultado esperado | Estado |
| --- | --- | --- |
| Inicio con personaje elegido | Chef y ayudante conservan identidad y atuendo | Pendiente Unity |
| Receta en otra estación / bloqueada / sin inventario | No inicia y no gasta ingredientes | Pendiente Unity |
| Preparar ingredientes y doble pulsación rápida | Un paso por toque válido, una sola tanda y un solo débito | Pendiente Unity |
| Dos estaciones compiten por el último ingrediente | Una cocina; la otra cancela sin gasto parcial | Pendiente Unity |
| Chef y ayudante solicitan el mismo plato | Solo uno lo reserva y retira | Pendiente Unity |
| Retirar con mesón lleno | No recoge ni pierde el plato; muestra aviso | Pendiente Unity |
| Dos traslados y un solo cupo libre | Solo uno reserva el cupo | Pendiente Unity |
| Ruta de ida bloqueada | Sin teletransporte ni consumo al preparar | Pendiente Unity |
| Ruta de vuelta bloqueada | Mantiene comida en manos; permite reintento tocando mesón | Pendiente Unity |
| Ayudante atendiendo una mesa | No se interrumpe por una orden nueva de cocina | Pendiente Unity |
| Comida se estropea durante caminata de recogida | No se sirve ni se retira; permite limpieza | Pendiente Unity |
| Limpiar y cancelar limpieza | Requiere llegar; cancelar conserva estado estropeado | Pendiente Unity |
| Guardar/cargar cocinando, listo y estropeado | Se mantienen tiempos y no hay duplicación | Pendiente Unity |
| Guardar/cargar transportando con mesón lleno | Recupera el plato una sola vez en búfer de mesón | Pendiente Unity |
| Pausar y volver / cerrar y volver | Aplica tiempo offline a cocción y deterioro | Pendiente Unity |
| Mover/vender cocina o mesón con trabajo | Se rechaza mientras tenga comida o reservas | Pendiente Unity |
| Maestría 3/8/20 y volver a trasladar el mismo plato | Estrellas correctas y sin volver a contar ese plato | Pendiente Unity |
| UI en PC y Android vertical/horizontal | Texto legible, botones tocables y sin cubrir controles | Pendiente Unity |
| Servicio a grupo con pedidos distintos | El sistema existente entrega a cada comensal correcto | Pendiente Unity |

## Corrección visual V2

La indicación posterior del usuario rechaza la interfaz de tarjetas propia y pide seguir las capturas. La V2 reemplaza esa composición. `VISUAL_REFERENCE_SPEC.md` detalla cada región y su aceptación. Los PNG son maquetas de composición que usan sprites del repositorio y datos ilustrativos; no son capturas de Unity. El código toma ingredientes, precios, tiempos y recetas de los ScriptableObjects reales, sin sustituirlos por los ejemplos del PNG.

## Alcance de la entrega

Se entrega un parche revisable y fuentes modificados. No se han hecho commits, push ni cambios remotos. AGENTS.md exige revisión visual y autorización expresa antes de commit/push. Esta entrega no declara terminado ni validado al 100% el juego; los resultados pendientes de Unity no se sustituyen por una afirmación de éxito.


## Extensión V3 — electrodomésticos y cocina modular

La versión de guardado vigente de esta propuesta es 6. ALL_APPLIANCES_PRODUCTION.md amplía la interacción a crafteo y conservación, incorpora salidas intermedias y filtros por elaboración. PRODUCTION_CATALOG.md / Catalogo_Produccion.csv catalogan 101 elaboraciones de receta, 28 conversiones adicionales y cuatro acciones contextuales. KITCHEN_LAYOUT_DESIGN.md incorpora la foto posterior del usuario: huellas compactas, escala de hijos visuales, aparatos pequeños sobre mesón y plano con pasillo central. Estas extensiones conservan la composición de interfaz V2.
