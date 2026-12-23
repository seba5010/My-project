# MUEBLES_LADOS · 18 de diciembre de 2026

[Lámina revisada a 4×](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/MueblesLados/lamina_lados.png) · [Respaldo previo](../MUEBLES/respaldo_lados_1218/)

## Arte e integración

La lámina compara sur, este, oeste y norte de los 18 muebles y muestra tres mesones unidos. Se compuso con PNG, con los frentes y reversos ajustados al espacio de referencia. Se revisó por tramos a 4× y se corrigieron quemadores, bóveda de greda, molino, procesador, amasado, microondas, vajilla y carrito.

Se integraron 33 vistas individuales y 96 variantes de columna. Se respaldaron los 16 laterales individuales existentes y las fichas previas conservando sus rutas desde Assets. Papelera y escurridor conservan sus atlas para frente y reverso. Ambos y el congelador reutilizan la derecha con flipX. Los demás tienen izquierda propia. Se mantuvieron los .meta existentes. Los nuevos sprites usan Single, 32 PPU, Point y sin compresión. En el carrito las excepciones por plataforma están desactivadas.

Se completaron frente y reverso vacíos de cocina, fregadero y refrigerador. Se enlazaron FurnitureSO y StationSO, incluyendo mesa de preparación de acero y mesón compacto. El carrito de escena era decorativo. Se añadió cart_service_wood al catálogo por Resources con huella 1×1, nivel 1 y valores provisionales de 2280 y 1140 para compra y reventa, tomados de la ficha de apoyo. La decoración ya serializada sigue intacta.

## Construcción

GridObject mantiene la rotación del transform en identidad. FurnitureSO elige el sprite y el reflejo. GridObject y BuildManager ya intercambiaban GridWidth y GridDepth. KitchenFurniturePresentation ajusta las piezas laterales al paso de 32 px, con el canto a 28 px y el pie a 0,06 casillas. El anclaje usa la huella para que el recorte del zócalo no desplace los objetos.

KitchenRunContinuity reúne las filas para KitchenModuleJoin. Se ordena por X y luego de norte a sur. Se exige la misma orientación y contacto exacto por huella. Mesones normales y compactos, amasado y despacho prolongan la cubierta. Cocina, freidora, parrilla, horno industrial y fregadero forman parejas por familia con tramos exteriores cuando hay más vecinos. Los componentes siguen independientes. Los aparatos montados se apoyan en su anfitrión. Los muebles exentos y el horno de leña mantienen sus perfiles individuales como en la presentación frontal. Se mantienen las animaciones existentes a 0°. Los laterales son estáticos.

## Comprobaciones

- Roslyn C# 9 compiló Assembly-CSharp y Assembly-CSharp-Editor sin errores mediante [roslyn_lados.py](../MUEBLES/roslyn_lados.py).
- [code_lados.py](../MUEBLES/code_lados.py) verificó 129 PNG integrados, sus GUID únicos, las referencias de los 18 muebles y la reconstrucción RGBA exacta de las diez parejas. Usa [lados.py](../MUEBLES/lados.py) y [tail_lados.py](../MUEBLES/tail_lados.py) para reproducir la lámina.
- KitchenContinuityEditModeTests incluye 90° y 270°, orientación sin giro físico, reflejo de papelera, huella 1×2, columna desordenada, separación y pareja de freidoras.
- No se abrió ni ejecutó Unity. Quedan sin verificar la importación, la ejecución de EditMode y la presentación en juego con accesorios y colisionadores. No se modificaron escenas.
