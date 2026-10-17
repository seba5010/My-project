# Cocina modular y proporciones — foto del usuario, 2026-10-17

La foto muestra aparatos muy grandes frente al personaje y al comedor, una línea de cocina poco conectada y falta de módulos de apoyo. Esta revisión adapta proporción y distribución sin sustituir los sprites existentes ni cambiar la interfaz V2 aprobada.

## Diseño

Se mantiene el restaurante: comedor de madera arriba y cocina ajedrezada abajo. Se usan los límites del generador actual: cocina x=8..23, y=1..6, 16 × 6 casillas. La línea del fondo reúne lavado, cocción y frío; la del frente reúne preparación y pase. Las filas y=2,3,4 quedan libres entre ambas. Hay conexiones laterales del pasillo al comedor. Las mesas y sillas conservan posiciones y arte.

Cocina_Ordenada_Propuesta.png es un plano de diseño que utiliza sprites del repositorio. No es una captura de Unity. Batidora y juguera aparecen como marcadores B/J porque no tienen arte oficial en la base revisada; otros crafteos se representan por su módulo en este plano.

| Módulo | Posición (x,y) | Huella compacta | Función |
| --- | --- | --- | --- |
| Fregadero | 8,1 | 2×1 | Lavado |
| Cocina | 10,1 | 2×1 | Cocer / elaborar insumos |
| Parrilla | 12,1 | 2×1 | Asar / ensamblar platos de parrilla |
| Horno | 14,1 | 2×1 | Hornear |
| Horno industrial | 16,1 | 2×1 | Hornear |
| Freidora | 18,1 | 1×1 | Freír |
| Refrigerador | 20,1 | 2×1 | Refrigerar |
| Congelador | 22,1 | 1×1 | Congelar / conservar |
| Mesa de amasado | 8,5 | 2×1 | Preparación de masas |
| Batidora | 10,5 | 1×1 | Mezclas sobre mesón |
| Juguera | 11,5 | 1×1 | Bebidas sobre mesón |
| Microondas | 12,5 | 1×1 | Recalentar/descongelar sobre mesón |
| Pase | 14,5 | 3×1 | Conexión con comedor |
| Procesador | 18,5 | 1×1 | Cortes y salsas |
| Molino | 19,5 | 1×1 | Molienda |
| Prensa | 20,5 | 1×1 | Elaboración láctea |
| Marmita | 21,5 | 1×1 | Elaboración dulce |

El plano ordena los aparatos que existen; no compra, genera ni elimina equipos faltantes. Los huecos sirven para crecimiento. Los muebles de batidora/juguera se crean cuando se asigna su arte.

## Escala y cuadrícula

KitchenModuleRules define huellas compactas; FurnitureSO expone GridWidth/GridDepth. GridObject, colocación, fantasma y ocupación usan las mismas medidas. Las dimensiones originales sizeX/sizeY permanecen en los assets para referencia. La cocina modular se habilita por defecto para categorías de cocina/crafteo/pase; el resto de mobiliario conserva dimensiones originales. En el Inspector se pueden fijar kitchenModuleWidth/Depth, o desactivar useKitchenModules para usar las medidas históricas (revisar colocación al cambiar este ajuste).

KitchenFurniturePresentation escala un hijo visual manteniendo la proporción del sprite y su base alineada al suelo. Utiliza límites de malla cacheados para reducir el efecto de márgenes transparentes. La altura máxima normal es 1.55 casillas, y la de refrigerador 2.3. Es una calibración inicial; confirmar contra la altura real del personaje en Play. Los aparatos pequeños usan un mesón existente como base y quedan elevados. Los colliders se ajustan a la huella de suelo, sin escalar el objeto raíz ni sus puntos de trabajo. El fantasma usa la misma presentación.

La orientación usa sprites direccionales y flipX; se evita girar mobiliario en Z, incluso en el fallback. No se cambian PNGs, PPU, filtrado ni compresión. Es necesario revisar las cuatro orientaciones y el arte direccional faltante de muebles legacy que solo tengan shopIcon.

## Aplicación

En restaurantes nuevos sin distribución guardada, BuildManager intenta ordenar los módulos iniciales con el plano. En partidas que ya guardaron distribución se mantienen las posiciones; se aplican las proporciones compactas al cargar. Esto reduce la huella de los aparatos legacy y puede dejar espacios libres que el jugador puede aprovechar en construcción.

Para una escena existente, abrir `Tools > Villa del Chef > Cocina modular > Plano y proporciones`. Permite ver las posiciones en Scene, ajustar proporciones y ordenar módulos con Undo. La operación valida todos los rectángulos antes de mover, rechaza obstáculos y módulos ocupados, y conserva IDs. No se fuerza una reorganización sobre mesas, personajes o trabajos activos. Si la escena usa otras dimensiones/origen de grilla, revisar el plano antes de aplicarlo.

## Aceptación visual y funcional (pendiente Unity)

- Cocina y parrilla dejan de dominar visualmente al comedor y al chef; refrigerador sigue siendo el equipo alto.
- Suelo, personajes, animaciones y comedor conservan identidad; ningún mueble aparece invertido.
- La base de todos los módulos toca el suelo; batidora/juguera/microondas descansan en una superficie.
- Los tres corredores centrales y accesos laterales permiten llegar a cada aparato, al pase y a las mesas.
- El área de clic, el fantasma, el collider y la ocupación coinciden al colocar y girar.
- Recetas, tiempos, recogida y guardado sobreviven al cambio de presentación.
- Cargar una partida conserva sus posiciones; ordenar manualmente puede deshacerse en Editor.

Se ha comprobado la geometría del plano y su conectividad en un modelo de cuadrícula, además de revisar el PNG de propuesta. Falta compilar, cargar la escena real y confirmar escalas, sorting, mallas, colisiones y recorrido de los personajes. No se modificaron escenas ni assets de arte remotos.
