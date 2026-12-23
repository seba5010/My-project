# MUEBLES_FUSION · 18 de diciembre

[Lámina de composición](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/MueblesFusion/lamina_fusion.png) · [Aparatos 4×](qa_fus0.png) · [Amasado 4×](qa_fus1.png) · [Mesones 4×](qa_fus2.png) · [Despacho y olla 4×](qa_fus3.png)

## Presentación

KitchenModuleJoin ordena los frentes modulares a 0° por fila y coordenada X. Empareja por huella de izquierda a derecha cocinas, freidoras, fregaderos, hornos industriales y parrillas. En grupos impares queda un aparato independiente al final. Las dos mitades siguen en sus respectivos KitchenVisual, con sus colisionadores, recetas, estados y guardado individuales. Las otras orientaciones conservan la presentación direccional. Los sufijos par_izq y par_der admiten _ext cuando el canto exterior conecta con otro mueble. Los tipos distintos comparten únicamente la continuidad V2.

Mesones normales y compactos comparten familia. Amasado y despacho tienen cada uno su propia serie. par_med prolonga la cubierta sin patas interiores. Las herramientas, el saco y los platos quedan en el primer tramo. Conservé el dibujo del director como fuente. KitchenRunContinuity usa el cálculo nuevo en cada refresco de BuildManager, incluida la retirada durante la reconstrucción del plano.

## Objetos y cocción

El frente de Art y las variantes de stove_01 quedan sin olla incorporada. Cada frente genera un hijo Olla. La escena contiene tres decoraciones antiguas bajo el grupo de estaciones. KitchenSurfaceAnchor y KitchenFurniturePresentation suprimen su renderizado por nombre, también si están en sockets. Se conservan los objetos serializados, los sockets y las herramientas funcionales. La batidora, los recipientes y la vajilla siguen separados porque sus bases no los dibujan. El congelador frontal conserva su geometría y usa acero satinado. El horno a leña queda intacto.

La hoja olla.png tiene 17 celdas de 32 × 32. El cuadro 00 mantiene la tapa cerrada. Cooking reproduce 01–08 a 9 fps con burbujas, tapa móvil y vapor corto translúcido. Burnt usa 09–16 con humo oscuro. Los demás estados vuelven a 00. Se consulta CookingStation.State o ApplianceWorkstation.State. Se prefiere la hornilla derecha para la comida y el orden de la olla se limita a 8.

## Verificación

Revisé la composición por tramos a 4×. Corregí la separación de los cajones, las patas intermedias, los quemadores y el encuadre del congelador. checksprites.py verificó 35 variantes Single y una hoja Multiple, 36 GUID distintos, PPU 32, Point y compresión desactivada. Los metadatos de arte existentes se conservaron.

Roslyn C# 9 compiló Assembly-CSharp y Assembly-CSharp-Editor sin errores. KitchenContinuityEditModeTests incluye parejas en orden inverso, dos componentes de cocción, independencia de ollas, separación, tipos distintos, reposo, ciclo y retorno al terminar. No ejecuté Unity ni EditMode. Quedan pendientes la importación, las pruebas y la comprobación en juego del anclaje, la comida y los movimientos. La lámina se compuso con PNG.
