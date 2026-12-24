# Valentín, Luife y María en proporción chibi

[Ver lámina](lamina_tres_nuevos_chibi.png) · [Mediciones de las cuatro referencias](CHIBI_medidas.csv)

## Entrega para revisión

Cada personaje tiene calle, chef blanco, chef negro y Extended en Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/Personajes_Nuevos/{id}/ y en _Drop_Archive/personajes nuevos/{carpeta}/generado/. Las versiones anteriores se conservaron con sufijo _realista en ambos destinos. Los retratos, los .meta y las hojas integradas quedaron intactos.

## Medidas y criterio

Medí las 64 celdas normales de cada referencia. Coordenadas locales desde arriba a la izquierda. El alto usa alfa superior a 50 y el margen usa cualquier alfa positivo. La cabeza se estima buscando el estrechamiento próximo a la mandíbula según el modelo. El ancho visible es la mediana de cinco líneas bajo el cuello e incluye pelo, brazos y accesorios. Los ojos son candidatos de contraste en la zona facial, sin coordenadas en vistas de espalda. Gorras, flequillos, gestos y objetos pueden sesgar estas estimaciones.

| Referencia | Alto celda 0 | Mediana alto | Cabeza estimada | Ancho visible estimado |
|---|---:|---:|---:|---:|
| Mario | 102 | 106 | 48 | 47 |
| Conny | 102 | 106 | 46 | 59 |
| Reinaldo | 111 | 111 | 50 | 42 |
| Gabriel | 111 | 111 | 49 | 35,5 |

Elegí 106 px en la celda 0 para los tres, con la coronilla en Y 16 y la suela en Y 121. Reproporcioné los dibujos aprobados con una transformación continua por franjas, ampliando cabeza y cara y acortando torso y piernas. La transición pasa por la mandíbula y el cuello. El objetivo de cabeza es de 46 a 49 px. La caminata alterna dos píxeles de altura.

## QA

Verifiqué 768 celdas y la igualdad de las copias. Las 12 hojas RGBA miden 512 × 2048 con 4 × 16 celdas de 128 px. En 16–31 comprobé margen inferior de 6 px, extremo superior dentro del rango del test y menos de 32 píxeles con alfa superior a 80 en la primera línea visible. Extended conserva el desplazamiento de salto.

Comparación de calle a 2× con las siete figuras en cada índice, en [0–15](CHIBI_2x_00_15.png), [16–31](CHIBI_2x_16_31.png), [32–47](CHIBI_2x_32_47.png) y [48–63](CHIBI_2x_48_63.png).

Tiras con línea roja en Y 122, de izquierda a derecha calle, blanco, negro y Extended. [Valentín](../../../Temp/QA_V2/valentin/qa_strip_valentin.png) · [Luife](../../../Temp/QA_V2/luife/qa_strip_luife.png) · [María](../../../Temp/QA_V2/maria/qa_strip_maria.png).

## Diferencias pendientes de revisión

En las filas laterales 5 y 7 reordené las columnas originales a 3, 0, 1, 2 para situar las zancadas abiertas en la segunda y cuarta fase. La primera transición tiene los pies más juntos que Reinaldo. Las zancadas abiertas comparten parte del dibujo y el paso de espalda conserva la amplitud limitada del original. No hay equivalencia anatómica exacta cuadro a cuadro. La ampliación suaviza algunos rasgos faciales. Revisé imágenes estáticas y tiras reducidas. No ejecuté Unity ni comprobé la reproducción en el juego.
