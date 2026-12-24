# YISUS_COMPLETO · Candidato para revisión

## Elección del molde

Comparé los ocho personajes propuestos. Elegí a Mario por el ancho de hombros, la complexión del torso, el pantalón holgado y la silueta del pelo oscuro con volumen. Su camiseta de manga corta permite conservar la posición de los brazos. Usé movimientos_rnormal_reconstructed de Mario para las tres prendas para evitar las franjas marrones de sus uniformes. Extended usa la hoja Extended de Mario.

## Arte

Los tres retratos RGBA de 1024 × 1536 mantienen el encuadre vertical de Gabriel, con 60 px de margen arriba y abajo. El normal conserva el vestuario de la fuente. Las chaquetas negra y blanca llevan doble botonadura y ribete dorado. En las hojas chibi adapté el flequillo de la fuente en las vistas frontales. Los perfiles y la espalda conservan la forma del pelo de Mario y los rasgos de perfil se parecen más al molde. Conviene revisarlos antes de aprobar.

## Verificación con PIL

Las cuatro hojas RGBA de 512 × 2048 tienen 4 columnas y 16 filas de 128 px. Comparé el límite inferior de las 256 celdas con Mario. Las 192 normales y de uniforme y 56 de Extended terminan en y=121 inclusive. Las ocho aéreas de Extended terminan en y=111 o 99, como el salto original. Las filas 4 y 5 de locomoción miran a la izquierda.

[Retratos](QA/yisus/retratos.png) · [Resumen de las tiras](QA/yisus/a.png) · [Muestra comparativa](QA/yisus/b.png)

Las tiras a 3× muestran 0, 4, 8, 12, 16, 20, 24 y 28 con guía roja bajo la última fila de apoyo. Cada par muestra Mario a la izquierda y Yisus a la derecha.

| Variante | Tira | Pares |
|---|---|---|
| Normal | [Ver](QA/yisus/qa_strip_rnormal.png) | [Comparar](QA/yisus/pares_rnormal.png) |
| Negra | [Ver](QA/yisus/qa_strip_rnchef.png) | [Comparar](QA/yisus/pares_rnchef.png) |
| Blanca | [Ver](QA/yisus/qa_strip_rbchef.png) | [Comparar](QA/yisus/pares_rbchef.png) |
| Extended | [Ver](QA/yisus/qa_strip_extended.png) | [Comparar](QA/yisus/pares_extended.png) |

Sin integración ni pruebas en Unity.
