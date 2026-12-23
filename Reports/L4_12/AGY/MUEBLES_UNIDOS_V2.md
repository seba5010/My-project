# MUEBLES_UNIDOS_V2

[Comparativa de las dos paredes a 3×](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/MueblesUnidos/lamina_paredes_v2.png)

## Revisión visual

Aprobé para revisión del director los 36 PNG de `Assets/_Projet/Resources/Furniture/Unidos/` después de inspeccionar ambas paredes a 3×. Hoy y V1 proceden de la lámina anterior. V2 es una composición desde los PNG, con apoyos y decoración aproximados. El especiero de x8 conserva la representación de referencia en la lámina y su objeto independiente en escena. No es una captura de Unity.

Recorté los frentes originales y ajusté por separado la profundidad de la cubierta, el cuerpo y los salientes. La cocina y el horno industrial pierden la cara lateral en la vista frontal. Los cantos toman píxeles del mesón de acero. El borde frontal queda a 28 px desde la base pintada y el posterior a 44 px. La base comienza a 0,06 celdas sobre el suelo. El apoyo de los aparatos queda a 30 px. Importación Single, 32 PPU según §4.7, Point, sin compresión.

Sur de x9 a x16 continuo, con mesón auxiliar en x14. El horno a leña conserva su silueta. En x19 se une el gabinete del escurridor al mostrador de dos casillas del catálogo. La vajilla se mantiene como prop independiente. Norte de x9 a x11 y de x14 a x17, con corte antes del congelador y del refrigerador. Molino y microondas comparten la línea de x21 y x22. Sin barra detrás de los muebles altos.

## Integración

- KitchenModuleJoin resuelve solo, izq, med y der por extremos de huella de la misma fila. Solo se unen frentes a 0°. Conserva el sprite de origen si falta el recurso. Las otras orientaciones mantienen su arte direccional.
- KitchenFurniturePresentation ajusta ancho y altura en el hijo visual. KitchenRunContinuity conserva el plano lógico de apoyo de las paredes y genera bases únicamente bajo aparatos independientes. Los aparatos montados utilizan su anfitrión.
- BuildManager recalcula las filas al retirar para mover, confirmar, cancelar, vender, almacenar, montar y restaurar. La escena 02_Restaurant, KitchenLayoutPlan, el generador y la reparación incluyen el mesón kitchen_worktop_compact de una plaza. Reutiliza los sprites direccionales y precios del mesón original. Se respetan las partidas con distribución guardada, sin insertar muebles sobre ellas.
- Pruebas EditMode en KitchenContinuityEditModeTests, KitchenPlanGeometryTests, DishRackSeatingEditModeTests y CharacterAndRestaurantVisualRegressionTests. Cubren sufijos, recurso ausente, altura y continuidad, separación al retirar, apoyos, huellas y presencia en escena.

## Verificación sin Unity

Compilación de juego y editor correcta con Roslyn C# 9, referencias y símbolos de los proyectos locales, incluyendo KitchenModuleJoin explícitamente. Comprobados 36 GUID de sprites distintos, perfil RGBA idéntico y opaco de 19 px en los cantos unidos, 15 huellas sin solapamiento, una sola posición (14,1) y 1308 identificadores únicos en escena.

Quedan pendientes la importación real, la ejecución de EditMode y la inspección en juego de apoyos, sockets y movimientos. No ejecuté Unity ni operaciones de control de versiones.
