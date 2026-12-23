# Luis Óscar y Luis · Revisión de arte V2

19 de diciembre de 2026 · Candidatos pendientes de aprobación del dueño

[Lámina de los dos personajes](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/Personajes_Nuevos/lamina_luis_oscar.png)

## Entrega

En `Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/Personajes_Nuevos/`, cada carpeta contiene tres retratos RGBA de 1024 × 1536, tres hojas principales RGBA de 682 × 2048 y una hoja Extended RGBA de 512 × 2048. Los retratos usan el prefijo del personaje y las hojas principales usan `movimientos_`. Los sufijos son `rnormal`, `rnchef` y `rbchef`. La cuarta hoja se encuentra en `Extended/movimientos_extended_reconstructed.png`.

- **Luis Óscar**. Sustituí los siete PNG de `luis_oscar/` a partir de `_Drop_Archive/personajes nuevos/luis oscar/oscar_rnormal.png`. Antes copié la versión previa en `luis_oscar/_v1_anterior/` y verifiqué que los siete PNG fueran idénticos byte por byte. Al revisar la copia, sus archivos .meta ya tenían identificadores distintos de los originales. Conservé los .meta del candidato en su sitio.
- **Luis**. Creé `luis/` a partir de `_Drop_Archive/personajes nuevos/luis/luis_rnormal.png`. Mantuve la gorra con parche porque su visera deja visibles los lentes y el pelo ondulado. La barba y el bigote permanecen visibles. El texto Uppi aparece en la polera y en las dos chaquetas.

## Criterio visual

Recorté los retratos de calle de los originales, sin fondo ni sombra horneada, con 60 px de margen vertical a cada lado. Para los uniformes usé chaquetas cruzadas negras con ribete rojo o blancas con botones oscuros. Dejé a Óscar sin gorro para conservar el degradado y los aros. La cadena queda visible con el cuello abierto de calle.

Generé figuras completas por vestuario con las poses V2 como guía. Separé las figuras por valles de transparencia y ajusté la escala por pose. Las espaldas y perfiles son interpretaciones de las vistas entregadas. Los perfiles derechos derivan de los izquierdos, con ajustes locales del bordado. Corregí lentes ausentes, pasos laterales y una zapatilla oscura de Óscar. El tamaño del bordado, las manos y los utensilios pueden variar entre fases. En perfil el texto queda reducido a pocos píxeles.

## Control de calidad

Medí 16 bandas en cada referencia de Conny. Verifiqué los 512 fotogramas finales con alfa superior a 50, por columna, sin celdas vacías ni recortes en los bordes. Las coordenadas locales se cuentan desde cero y desde arriba.

| Hoja | Distribución | Altura y apoyo |
| --- | --- | --- |
| Principales | Centros X 85, 256, 426 y 597. Paso vertical 128 | 384 figuras de 111 px con apoyo Y 119 |
| Extended | 4 × 16 celdas de 128 × 128 | 112 apoyos Y 121 y 16 fases aéreas Y 111 o 99 |

Las principales alternan reposo y marcha de frente, espalda, izquierda y derecha en las filas 0–7. Siguen cocina en las cuatro direcciones, reflexión, caja, servicio y celebración. Extended sigue el mismo orden cardinal para sentarse, saltar, comer y conversar en ropa de calle. La altura varía con la flexión y el salto. La secuencia de apoyo del salto es 121, 111, 99 y 121.

Revisé las tiras con línea roja, la comparación con Conny y las caminatas izquierda y derecha en celdas de 128 px de los tres vestuarios. Las tiras muestran calle, chef negro, chef blanco y Extended. Las comparativas alternan Conny y el candidato. Óscar tiene 256 celdas distintas. Luis tiene 250 distintas y seis repeticiones de reposo lateral para conservar los lentes.

| Personaje | Tira completa | Escala | Marcha lateral |
| --- | --- | --- | --- |
| Luis Óscar | [Tira](../../../Temp/QA_V2/luis_oscar/qa_strip_luis_oscar.png) | [Conny](../../../Temp/QA_V2/luis_oscar/comparativa_conny_luis_oscar.png) | [128 px](../../../Temp/QA_V2/luis_oscar/caminata_128.png) |
| Luis | [Tira](../../../Temp/QA_V2/luis/qa_strip_luis.png) | [Conny](../../../Temp/QA_V2/luis/comparativa_conny_luis.png) | [128 px](../../../Temp/QA_V2/luis/caminata_128.png) |

La revisión fue estática. Quedan pendientes la aprobación artística y la prueba de continuidad en reproducción. No ejecuté Unity ni integré archivos en Friends, Generated o Resources.
