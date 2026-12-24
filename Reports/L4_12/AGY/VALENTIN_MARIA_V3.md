# Valentín y María V3 · candidatos para revisión

[Vista a 128 px](QA/valentin_maria_v3/final.png) · [Comparativa](QA/valentin_maria_v3/comparativa.png) · [Medidas por celda](QA/valentin_maria_v3/medidas.csv)

## Entrega

En `Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/Personajes_Nuevos/`, las carpetas `maria/` y `valentin/` contienen movimientos_rnormal.png (calle), movimientos_rnchef.png (negro con ribete rojo) y movimientos_rbchef.png (blanco con delantal negro). Verifiqué cada respaldo con sufijo _chibi_v2.png byte a byte antes de sustituir la hoja activa y comprobé la copia final. No hubo integración ni ejecución de Unity.

## Método y diferencias

Usé las hojas reconstruidas de Dana y Belial en Assets/_Projet/Generated/CharacterSprites como guías de secuencia, dirección y pisada. Comparé con Conny. Los seis retratos coinciden con los de las carpetas generado del archivo. Apliqué la nota de proporciones incluida en el encargo.

El método fue una adaptación del molde. Generé vistas nuevas a partir de los retratos y las referencias, separé cuerpo, extremidades y accesorios y recompuse las poses con ajustes por fila y cuadro. Medí el apoyo de los moldes para la marcha y reutilicé recortes de los utensilios y objetos de Dana. No conservé literalmente el cuerpo original bajo un repintado. Cambian la amplitud de las zancadas, el gesto de manos, la inclinación al cargar y algunas posiciones de objetos. Los rostros mantienen una expresión estable incluso al celebrar. Hay poses repetidas. El pivote previsto sigue en el centro inferior de la celda, sin editar metadatos.

## Control visual y medidas

384 celdas RGBA en seis hojas de 512 × 2048, cada una con 4 × 16 cuadros de 128 × 128. Medí el rectángulo de alfa visible, incluidos objetos. Las poses erguidas miden 102–105 px. Al recoger la caja, las celdas 52, 53 y 54 miden 100, 88 y 94 px respectivamente. Todas dejan seis filas transparentes bajo el último píxel visible, incluido el bloque 16–31. La cabeza ocupa aproximadamente 39–41 px de coronilla a mentón en posición frontal.

Revisé unión de cuello y cabeza, perfiles, espalda, colores, pisada y accesorios. María conserva sus lentes redondos y pelo ondulado. Valentín lleva el pelo descubierto. Corregí bordes del bol, manos, elevación de pies y orientaciones de cocina. La revisión es de imágenes estáticas. Queda pendiente la aprobación visual del dueño.

Cada tira muestra candidato, molde y Conny a 2× con guía roja en Y 122. Las vistas review_ muestran los 64 cuadros a escala real recortando márgenes transparentes. Los archivos auxiliares en QA incluyen pruebas intermedias. Las imágenes final, qa_ y review_ corresponden a la entrega.

| Personaje | Calle | Negro | Blanco |
|---|---|---|---|
| María | [Tira](QA/valentin_maria_v3/qa_maria_rnormal.png) | [Tira](QA/valentin_maria_v3/qa_maria_rnchef.png) | [Tira](QA/valentin_maria_v3/qa_maria_rbchef.png) |
| Valentín | [Tira](QA/valentin_maria_v3/qa_valentin_rnormal.png) | [Tira](QA/valentin_maria_v3/qa_valentin_rnchef.png) | [Tira](QA/valentin_maria_v3/qa_valentin_rbchef.png) |
