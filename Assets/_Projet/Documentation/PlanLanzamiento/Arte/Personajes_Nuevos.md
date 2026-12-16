# Gabriel, Jerry y Luis Oscar · 16 de diciembre de 2026

Candidatos pendientes de aprobación visual del dueño. Cada carpeta de `Candidatos/Personajes_Nuevos/{id}/` contiene siete PNG RGBA. Los identificadores son `gabriel`, `jerry` y `luis_oscar`.

## Origen y decisiones

Los originales de `_Drop_Archive/personajes nuevos/` miden 1086 × 1448. Para los retratos de calle eliminé el gris y la sombra del suelo por máscara con Pillow y NumPy. Centré la figura completa con escala proporcional en 1024 × 1536 y 60 px de margen vertical por lado. Conservé la ropa y la pose originales.

Los retratos de chef combinan la cabeza original con prendas y poses de Diego Vallenar para Gabriel, Mario para Jerry y Mauricio para Luis Oscar. Adapté cuello y accesorios. El gorro bajo plisado es nuevo por solicitud del dueño. Conny y Mario llevan la cabeza descubierta. La variante negra usa ribetes rojos y la blanca botones oscuros.

Para las hojas usé poses de Amaro en calle y Extended y de Jorge en cocina, con adaptación de pantalones, caras, pelo, accesorios y uniformes. Reconstruí el blanco de las últimas cuatro filas desde el negro por defectos en la referencia blanca. Los perfiles y las espaldas son interpretaciones a partir del elenco. Comparten rasgos, especialmente bajo el gorro. Revisar parecido, gestos, detalles de puños, rodillas y transiciones de caminata en reproducción antes de aprobar. Se repiten algunas poses de reposo. La coincidencia de escala se refiere a la altura total, incluido el gorro, y al apoyo. La posición de los ojos y la anchura del pelo varían.

## Medición y control

- Retratos `{id}_rnormal.png`, `{id}_rnchef.png` y `{id}_rbchef.png`. Hojas principales con los mismos sufijos y prefijo `movimientos_`.
- Las tres referencias de Conny presentan 16 bandas de alfa por hoja y cuatro columnas en 682 × 2048. Paso horizontal de 170,5 px. Centros elegidos en X = 85, 256, 426, 597. Paso vertical de 128 px. Conny ocupa aproximadamente 110–112 px. Los candidatos ocupan 111 px con apoyo en Y = 119 desde arriba, contando desde cero.
- Filas 0–7 en pares de reposo y marcha de frente, espalda, izquierda y derecha. Filas 8–11 de cocina en ese orden. Siguen reflexión, recoger caja, servir y celebrar. Cada fila contiene cuatro fases. Se usaron cuerpos completos.
- `Extended/movimientos_extended_reconstructed.png` en ropa de calle, 512 × 2048, celdas de 128 × 128. Sit, Jump, Eat y Talk ocupan cuatro filas cada una en el mismo orden cardinal. Apoyo en Y = 121. Las dos fases aéreas por dirección terminan en Y = 111 y 99 como en Conny.
- Revisé los retratos y las tiras con línea roja y corregí máscaras, apoyos y solapamientos. Verifiqué 768 celdas con alfa > 50, 744 apoyos y 24 fases aéreas. Las tiras `Temp/QA_V2/{id}/qa_strip_{id}.png` muestran las cuatro hojas de izquierda a derecha. Las láminas `comparativa_conny_{id}.png` en la misma carpeta alternan Conny y el candidato con una fase por fila.

## Integración después de la aprobación

1. Trasladar copias aprobadas a las rutas de Friends y Generated. Preparar .meta como Sprite, 16 PPU, Point, sin compresión, alphaIsTransparency = 1, Single para retratos y Multiple para hojas. Para las principales extraer ventanas de 128 px centradas en las X indicadas y ajustar el apoyo al normalizar. Evitar acumular el redondeo de 170,5.
2. En Extended definir los 64 rectángulos Unity `(col * 128, (15 - row) * 128, 128, 128)` y pivote BottomCenter (0.5, 0).
3. Crear clips y controladores, enlazar retratos y secuencias en cada CharacterSO y probar giros, cocina, servicio y acciones Extended en Unity. Respetar la exclusión dinámica de protagonista y ayudante del grupo de clientes. No se definieron rasgos de CustomerSO.
4. No se abrió Unity ni se modificaron referencias activas. Falta la validación en movimiento y en escena.
