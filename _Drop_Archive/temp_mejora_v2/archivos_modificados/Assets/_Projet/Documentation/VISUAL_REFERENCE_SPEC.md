# Referencia visual de cocina — V2

Fuente: las dos capturas entregadas por el usuario en esta conversación. Esta especificación corrige expresamente la propuesta inicial con tarjetas y paneles oscuros, rechazada por el usuario.

## Recetario: composición de la primera captura

El restaurante sigue siendo el fondo de la ventana. Solo se aplica una capa translúcida para atenuarlo. No se coloca el contenido dentro de una gran tarjeta de dashboard.

| Región | Tratamiento V2 | Coordenadas orientativas (1350 × 727) |
| --- | --- | --- |
| Cabecera | Marco cálido de cobre/madera, barras de parrilla verticales, título claro grande | centro 650,57; 740 × 103 |
| Cierre | Botón redondo gris/crema con X | 1018,33 |
| Guía | Medallón y globo claro con texto azul oscuro | medallón 755,162; globo 1067,172 |
| Ingredientes | Círculos grandes tipo plato, borde verde o rojo, icono, cantidad disponible/necesaria, check si alcanza | izquierda, centros aproximados 162,241 y 162,395 |
| Entradas | Flechas azules dirigidas al plato | desde los ingredientes hacia el centro |
| Estación y comida | Sprite de estación grande y plato terminado superpuesto | estación 667,395; plato 652,327 |
| Progreso de receta | Nombre, tres estrellas y tandas restantes para la siguiente | derecha, centro 1100,268–374 |
| Rendimiento y precio | Plato de servicio y moneda junto a cantidades reales | derecha, 1100,435–475 |
| Inicio | Flecha amarilla hacia botón verde grande con contorno amarillo | botón centro 718,514 |
| Duración | Reloj redondo azul, con agujas y texto de duración debajo | centro 496,516 |
| Elección de persona | Dos controles discretos debajo del inicio: chef y ayudante | centros 610,583 y 802,583 |
| Recetas | Platos flotantes, pequeño motivo de estación y reloj/duración; selección con halo | carrusel horizontal inferior, y=615–727 |

Los elementos usan datos reales de RecipeSO y StationSO. Las recetas permanecen como objetos individuales de una tanda: el UI muestra `1 plato por tanda`, no inventa `25 porciones`. Los ejemplos de la maqueta no reemplazan requisitos ni economía. No se añaden energía, gemas, compra de aceleración ni envío de recetas por correo.

Interacción:

1. Tocar un plato en el carrusel cambia la receta seleccionada; no consume inventario ni inicia la estación.
2. Ingredientes, cantidades, imagen grande, estrellas y reloj cambian juntos.
3. El botón central dice `¡Comenzar!` si se puede cocinar. Si falta stock o nivel, cambia su mensaje y queda deshabilitado.
4. Tocar el círculo de un ingrediente muestra información en el globo de guía. No lo gasta ni compra automáticamente.
5. La fila inferior se puede deslizar; las flechas laterales cambian el tramo visible.
6. Si hay más de dos ingredientes, la columna izquierda permite desplazamiento vertical para mantener círculos grandes.
7. El retrato usa el `portrait` del ayudante elegido, con fallback al protagonista. Si ese asset no existe, se muestra un medallón neutro `Chef`; no se inventa ni modifica el rostro de nadie.

## Preparación en el mundo: composición de la segunda captura

Todos los pasos visibles forman un arco por encima de la estación. Cada ingrediente tiene su círculo y el último círculo contiene un utensilio para terminar la preparación.

| Estado del paso | Apariencia | Interacción |
| --- | --- | --- |
| Futuro | Círculo pequeño, gris y atenuado | No recibe la acción de preparar |
| Actual | Círculo ampliado con borde dorado y flecha amarilla oscilante | Acepta un toque cuando el personaje ya llegó |
| Completado | Círculo visible con check verde | No repite el gasto ni la acción |
| Final | Utensilio propio del UI | Su toque termina la preparación y activa el débito atómico/cocción |

Los pasos se muestran en páginas de cinco cuando una receta es extensa. La página se determina por el paso actual: no elimina pasos de la receta. El avatar sigue caminando a la estación y la animación IsCooking se usa durante preparación.

Después:

- Cocinando: reloj circular azul con progreso en el borde y tiempo debajo. Sin panel rectangular flotante.
- Listo: burbuja del plato con borde verde y flecha amarilla. Tocar para ordenar su retirada física; se conserva la selección de chef/ayudante.
- Estropeado: burbuja del plato oscurecido y borde rojo. Tocar para ordenar limpieza.
- Limpiando: indicador temporal. No permite iniciar otra receta hasta quedar libre.

## Arte y adaptación de pantalla

Las formas de interfaz se dibujan mediante uGUI vectorial; no se recortan capturas de ChefVille para convertirlas en botones. Los iconos y sprites de comida/estación se leen del proyecto tal como existen. No se alteran originales, personajes ni spritesheets.

La composición del recetario se mantiene horizontal dentro del área segura, escalando a la pantalla. En móviles verticales se conserva la composición completa; debe verificarse su legibilidad en el dispositivo, sin transformar la interfaz nuevamente en tarjetas. Las burbujas del mundo se ajustan al ancho y a la zona segura.

## Criterios de aceptación

- [ ] Se reconoce inmediatamente la disposición de la primera captura: izquierda ingredientes, centro plato/estación, derecha maestría/recompensas, abajo inicio y carrusel.
- [ ] La escena del restaurante es visible detrás del recetario.
- [ ] El botón central tiene verde claro, marco amarillo y reloj al lado.
- [ ] Hay tres estrellas independientes y flechas de entrada/salida.
- [ ] La fila inferior cambia la receta central sin comenzar aún la cocción.
- [ ] Un ingrediente faltante cambia el borde y deshabilita Comenzar.
- [ ] La información de ingrediente aparece en el globo de guía.
- [ ] Ninguna cantidad del PNG sustituye datos reales de las recetas.
- [ ] Sobre la estación hay arco de círculos, no una tarjeta oscura.
- [ ] Se ve ingrediente actual, futuros y utensilio final.
- [ ] Flecha amarilla identifica el paso actual y sigue su avance.
- [ ] El paso no se puede realizar antes de que llegue el personaje.
- [ ] Tocar un paso futuro no adelanta la secuencia.
- [ ] Ingredientes se debitan una vez después de terminar con el utensilio.
- [ ] Se ve comida en las manos durante estación → mesón.
- [ ] Las pantallas pequeñas mantienen controles accesibles sin cortes.
- [ ] Cerrar y reabrir el recetario no duplica Canvas ni listeners.
- [ ] El guardado y el servicio a mesas siguen funcionando.

Estado: fuentes y maquetas revisados; compilación y criterios de juego real pendientes de Unity. La maqueta ilustra la composición, no demuestra el resultado del motor.


## Aplicación a otros aparatos y a la cocina del restaurante (V3)

Se conserva esta composición para los otros recetarios. El utensilio, verbo, ingredientes y destino se adaptan al tipo de elaboración; no se añaden tarjetas universales. La foto recibida el 17 de octubre motiva un ajuste del mobiliario del restaurante, separado del menú: KITCHEN_LAYOUT_DESIGN.md. El plano PNG es propuesta de distribución, no captura de ejecución.
