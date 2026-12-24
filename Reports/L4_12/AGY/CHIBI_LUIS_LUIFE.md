# Luis y Luife · Revisión chibi

[Lámina a 2×](lamina_chibi_luis_luife.png) · [320 mediciones](CHIBI_LUIS_LUIFE_medidas.csv) · [Tira de Luis](../../../Temp/QA_V2/luis/qa_strip_luis.png) · [Tira de Luife](../../../Temp/QA_V2/luife/qa_strip_luife.png)

La lámina compara las celdas 0, 4, 16, 20–23, 24 y 28–31. Las tiras muestran calle, chef negro, chef blanco y Extended de arriba abajo. La línea roja marca Y 122.

## Calibración

Medí las 64 celdas normales de cada referencia con alfa superior a 50. Estimé el cuello por el mínimo ancho entre el 38 y el 53 % de altura, penalizando la distancia al 46 % con 0,18 veces el cuadrado de la distancia en píxeles. Para hombros usé la mediana del ancho visible entre 8 y 12 filas bajo ese punto. Pelo, manos y utensilios pueden ampliar la silueta.

| Modelo | Cabeza / altura | Hombros visibles en px |
|---|---:|---:|
| Mario | 44,12 % | 46,28 |
| Conny | 45,51 % | 57,67 |
| Camilo | 46,86 % | 46,80 |
| Nico | 45,68 % | 43,14 |
| Rafa | 41,02 % | 41,39 |
| Media | 44,64 % | 47,06 |

Usé la media como guía para el cuello y el ancho frontal. Las proporciones varían según la pose. Reescalé por separado cabeza y cuerpo de Luis, incluida Extended que medía 111 px de pie. Para Luife generé nuevas vistas de cabeza, reflejé el perfil derecho y ajusté el encaje sobre la ropa original. Conservé las poses de paso y zancada de cada personaje. Luife comparte expresión facial entre acciones y la gráfica de su polera sigue siendo pequeña.

## Entrega y controles

Luis queda actualizado en Generated/CharacterSprites/luis. Guardé los cuatro originales en la carpeta candidata luis con sufijo _antes_chibi. Comprobé igualdad byte a byte de los cuatro .meta antes y después, con 64 rectángulos en orden y pivotes (0.5, 0) por hoja.

Luife sigue como candidato en Personajes_Nuevos/luife y en _Drop_Archive/personajes nuevos/luife/generado. Ambas ubicaciones conservan las versiones _chibi_v1. Verifiqué los respaldos antes de escribir y las copias finales tras escribir.

Revisé las tiras y comprobé las 512 celdas de las ocho hojas RGBA de 512 × 2048. Las seis hojas principales miden 101–102 px de figura con seis píxeles inferiores libres. En 16–31 también cumplen el rango superior y el límite de ancho de coronilla de MainMenuAmbientDebugTests. Extended conserva la altura variable al sentarse y los márgenes de 16 y 28 px en el aire durante el salto. No ejecuté Unity. Queda pendiente la aprobación visual del dueño.
