# Valentín · segunda propuesta chibi

[Ver lámina](lamina_chibi_valentin.png) · [Comparación a 2×](CHIBI_VALENTIN_2x.png) · [Pasos a 2×](CHIBI_VALENTIN_pasos.png) · [Tira con suelo rojo](../../../Temp/QA_V2/valentin/qa_strip_valentin.png)

## Dibujo y movimiento

Dibujé cabezas nuevas a escala de juego, con raya castaña, ojos con brillo, sombras de mejilla y expresiones de celebración y conversación. Para cuerpos y accesorios partí de las hojas _realista de Valentín, de 682 × 2048 y 512 × 2048 en Extended. Recompuse torso y piernas por separado con muestreo de píxel cercano. Reforcé las sombras, costuras, insignia y colgante del delantal. Las dos fases abiertas de perfil se alternan con apoyos cortos en 20–23 y 28–31.

## Medidas

[320 observaciones](CHIBI_VALENTIN_medidas.csv) de Mario, Camilo, Nico, Rafa y Seba. El alto usa alfa mayor que 50. Estimé la mandíbula por el estrechamiento entre el 38 y el 51 % del alto, el ancho por la mediana de cinco líneas bajo el cuello y los ojos por contraste con la piel. X es el centro de los píxeles candidatos e Y se mide desde la coronilla. Dejé vacías las espaldas y las detecciones inciertas. Hay 228 observaciones oculares de referencia. Los brazos, accesorios y gestos influyen en estas aproximaciones.

| Media | Alto | Cabeza | Ancho de hombros visible | Altura ocular |
|---|---:|---:|---:|---:|
| Elenco | 105,64 px | 43,90 % | 44,09 px | 33,06 % |
| Valentín calle | 101,80 px | 43,72 % | 40,77 px | 32,41 % |

Prioricé el rango solicitado de 101–102 px en las tres hojas principales. La celda 0 mide 102 px con 43 px de hombros y ojos a 33 px. Las proporciones son aproximadas, con menor ancho medio en el conjunto de poses.

## Verificación y entrega

Cuatro hojas RGBA de 512 × 2048, 4 × 16 celdas de 128. Revisé las tiras y comparaciones estáticas a 2×. En las 192 celdas principales comprobé el último píxel en Y 121, la coronilla en Y 20 o 21 y menos de 32 píxeles visibles en la primera línea. Extended conserva el salto y la postura sentada. No ejecuté Unity ni evalué la animación en tiempo real.

Candidatas en Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/Personajes_Nuevos/valentin/ y copias idénticas verificadas en _Drop_Archive/personajes nuevos/Valentin/generado/. Ambas carpetas conservan las cuatro hojas anteriores con sufijo _chibi_v1. Sin integración ni cambios en retratos o archivos .meta.
