# Cocina modular V4: distribución y soportes físicos

La revisión mantiene la composición de cocina/restaurante y el menú aprobado. Los aparatos grandes usan huellas compactas; los pequeños descansan sobre muebles reales, con dos plazas por mesón 2×1.

Organiza primero lavado, cocción y frío al fondo. Coloca amasado/preparación en un extremo y los mesones de batidora/juguera, tostadora/cafetera y hervidor/microondas junto al pase, dejando los pasillos centrales libres. Escurridor y contenedores ocupan plazas de trabajo; cajonera, especiero y basurero son apoyos independientes. No es necesario colocar todo el catálogo simultáneamente. Equipos avanzados como horno industrial, molino o marmita pueden requerir otra distribución o expansión según la escena.

El plano histórico KitchenLayoutPlan conserva sus coordenadas para ordenar una cocina sin soportes equipados. Después de montar aparatos, rechaza ese reordenamiento masivo: usa Construir para trasladarlos entre mesas, retíralos y luego mueve las mesas. Así se evita separar un aparato de su soporte o mover un trabajo activo. El sistema no compra todo el catálogo ni sustituye los muebles del restaurante.

KitchenFurniturePresentation escala solo hijos visuales. Máximo normal 1.55 casillas; refrigerador 2.3; aparatos montados 0.8 de alto y 0.72 de ancho sobre su plaza. La base del soporte toca el suelo y cada aparato conserva un collider de clic separado. Las escalas son una calibración inicial pendiente de la escena real.

Las imágenes Cocina_Basica_V4.png y Catalogo_Direccional_V4.png son composiciones de diseño/inspección con los assets, no capturas de gameplay. Revisar medidas, personaje, acceso, sorting, montaje y rotación en Play. No se modifican escenas automáticamente al importar.

La documentación completa está en BASIC_KITCHEN_PACK_V4.md.

## Lote 01 (22 octubre 2026) — mesería, manteles y sillas; integración no destructiva

**Regla:** el orden propuesto aplica solo a NUEVA PARTIDA. Al continuar, cargar coordenadas, puertas, paredes y pisos guardados sin reposicionar muebles. En Construir, el jugador sigue pudiendo mover cada mueble, modificar muros y ampliar zonas desbloqueadas; no fijar coordenadas de forma permanente. Este lote NO cambia esas reglas ni altera guardados.

### Fuente verificada en Git

- `Art/Furniture/Tables/table_wood{,_back,_side}.png`, `table_round_wood{,_back,_side}.png`, `table_bistro_small{,_back,_side}.png`: recursos originales REUTILIZABLES, no se reemplazan.
- `Art/Furniture/Chairs/chair_wood{,_back,_side}.png`, `chair_cushion{,_back,_side}.png`: existentes, no se eliminan.
- `Resources/Furniture/table_wood.asset` = 2x2, nivel 1; `table_round_wood.asset` = 2x2, nivel 2; `table_bistro_small.asset` = 1x1, nivel 2.
- `Resources/Furniture/chair_wood.asset` = 1x1, nivel 1; `chair_cushion.asset` = 1x1, nivel 1.
- El nuevo arte tiene la forma de PNG **individual** de 256x256, 1 objeto por archivo y canal alfa. Cuatro propuestas de mesas son VISTA FRONTAL exclusivamente; seis sprites de silla tienen frontal, posterior y perfil. NO declarar vistas de mesa inexistentes como generadas.

### Plano inicial de comedor: coordenadas del GridManager, no píxeles de pantalla

`GridManager`: origen de grilla (-16,-12), `cellSize=1`, cocina actual `(8,1,16,6)` y comedor `(8,7,16,9)` en formato RectInt `(x,y,width,height)`. Consulta la escena real antes de aplicar.

La disposición base hallada en `BuildManager.EnsureStarterRestaurantSetup()` es:

| Mesa | origen (x,y) | huella | silla izquierda | silla derecha |
|---|---|---|---|---|
| 1 | (10,8) | 2x2 | (9,8) | (12,8) |
| 2 | (18,8) | 2x2 | (17,8) | (20,8) |
| 3 | (10,12) | 2x2 | (9,12) | (12,12) |
| 4 | (18,12) | 2x2 | (17,12) | (20,12) |

Son referencias de coordenadas existentes, no instrucciones para duplicar muebles. Verificar pies, `gridPosition`, `GetDirectionalSprite`, zonas y colisiones antes de instalar variantes. Mantener pasillo central de referencia x=13..16 libre, al menos un corredor desde la puerta a cada mesa y la entrada principal (14..17,16) expedita.

### Puerta interior y muro de cocina

El generador de escena tiene `Door_Kitchen` en (12,6), con `DoorController` y `BoxCollider2D.isTrigger=true`; los tramos existentes de pared separadora dejan un hueco mayor que la puerta. En el lote de puertas posterior se debe escoger un **único vano real** sobre y=6, ajustar físicamente pared, collider y navegación y revisar obstrucciones frente a `counter_delivery`. No mover ni duplicar esa puerta en el lote de mesas. El aspecto del concepto visual muestra puerta central, pero NO implica que la escena ya la tenga centrada.

### Orden de integración

1. Hacer backup del proyecto y guardados.
2. Importar el ZIP en una rama o copia; Unity `Tools > Villa del Chef > Lote 01 > 1 - Configurar 10 PNG`.
3. Revisar PNGs contra el arte original y corregir PPU/pivote visualmente; el importador usa 128 PPU como propuesta de escala (originales 32 PPU, menor resolución).
4. Las mesas nuevas son **propuestas frontales**, no sustituir la referencia de `spriteBack`, `spriteSideRight`, `spriteSideLeft` de una mesa sin generar y aprobar sus correspondientes vistas.
5. Opcional: `2 - Crear SOLO variantes de silla`; crea nuevos FurnitureSO basados en los originales, sin sobreescribir ninguno, conservando huella 1x1 y costes.
6. No fusionar sillas, macetas ni mesones en un único collider: las mesas decoradas son variantes *visuales*; separar planta si requiere movimiento propio.
7. Verificar en Play que no hay muebles duplicados, superpuestos, flotantes, sobre la calle o bloqueando el flujo cocina-comedor; y que `Continuar partida` no cambia nada.

### Criterios de aceptación

- 10 PNG RGBA 256x256 y un objeto o vista por archivo.
- Una sola instancia por mueble inicial, sin duplicar Bootstrap / escena / restauración de guardado.
- Al menos una celda transitable alrededor de cada agrupación de comedor; comprobar ruta real A* y ocupación de `GridManager`.
- `BoxCollider2D` y `GridObject` deben seguir correspondiendo a 2x2 para mesas grandes y 1x1 para sillas, no al área transparente del sprite.
- Nuevo juego ordenado; continuar conserva personalizaciones. No afirmar PASS sin Unity PlayMode.
