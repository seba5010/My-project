# CHEF_TRES · Camilo, Seba y Sebas

19 de diciembre de 2026 · Candidatos para revisión del dueño

[Ver lámina de los seis uniformes](../../../_Drop_Archive/personajes%20nuevos/lamina_chef_camilo_seba_sebas.png)

## Entrega

Cada carpeta contiene seis PNG RGBA. Las 18 copias de `_Drop_Archive/personajes nuevos/chef_{id}/` se verificaron byte por byte contra [los candidatos](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/Personajes_Nuevos/).

| Archivo por vestuario | Uso | Dimensiones |
| --- | --- | --- |
| `{id}_rnchef.png` y `{id}_rbchef.png` | Referencias de cuerpo completo con fondo transparente | Camilo y Sebas 1024 × 1536, Seba 941 × 1672 |
| `retrato_rnchef.png` y `retrato_rbchef.png` | Misma ilustración centrada para previsualización, margen vertical de 60 px por lado | 1024 × 1536 |
| `movimientos_rnchef.png` y `movimientos_rbchef.png` | Hojas de juego, 4 columnas × 16 filas | 512 × 2048 |

Las tres Extended muestran acciones en ropa de calle. Se revisaron las 192 celdas y se mantuvieron sin variantes de chef.

## Decisiones de arte

Las ilustraciones se generaron a partir de las referencias normales de Friends, con Mario como modelo de chaqueta cruzada y delantal. Se compararon también los uniformes de Conny. El negro lleva ribete rojo y el blanco botones oscuros.

- **Camilo** conserva el pelo en punta, los lentes rectangulares y la medalla. La referencia conserva el gesto de victoria, el reloj, la pulsera y las zapatillas azules.
- **Seba** mantiene la gorra con emblema y los lentes sobre la visera porque identifican su silueta incluso de perfil. Conserva el aro. El teléfono aparece en la pose de referencia y deja las manos libres en las acciones de cocina.
- **Sebas** conserva el pelo ondulado, los lentes, los audífonos y el colgante azul. El reloj se aprecia en la referencia. Ambos personajes que llevaban mochila la dejan fuera del uniforme.

Para las hojas se recortaron las cabezas de cada rnormal reconstruida y se adaptaron cuerpos completos de los candidatos Jerry, Mike y Gabriel. Se ajustaron cuello, accesorios, ribetes, poses y escalas por fase. Se reutilizaron expresiones de otras fases cuando había interferencias de manos o utensilios. La última fase de marcha izquierda de Seba miraba a la derecha en el original. Se corrigió en ambos candidatos. Los pasos derechos de Seba usan el cuerpo izquierdo reflejado y su cabeza de perfil derecho.

## Verificación

Cada columna de las tres hojas normales presentó 16 bandas. Las seis hojas resultantes tienen 64 celdas distintas y completas cada una. En las 384 celdas coinciden los límites superior e inferior con los de la celda normal correspondiente, con alfa mayor que 50. Las coordenadas son locales desde arriba y empiezan en cero. La guía roja está en Y 121. Se conservaron las variaciones de hasta dos píxeles de los originales.

| Personaje | Apoyos por hoja | Guía roja, negro y blanco | Marcha izquierda y derecha |
| --- | --- | --- | --- |
| Camilo | 63 en 121 y 1 en 120 | [Tira](../../../Temp/QA_V2/chef_camilo/qa_strip_chef_camilo.png) | [128 px](../../../Temp/QA_V2/chef_camilo/caminata_128.png) |
| Seba | 48 en 121 y 16 en 120 | [Tira](../../../Temp/QA_V2/chef_seba/qa_strip_chef_seba.png) | [128 px](../../../Temp/QA_V2/chef_seba/caminata_128.png) |
| Sebas | 36 en 121, 27 en 120 y 1 en 119 | [Tira](../../../Temp/QA_V2/chef_sebas/qa_strip_chef_sebas.png) | [128 px](../../../Temp/QA_V2/chef_sebas/caminata_128.png) |

La revisión visual fue estática. Las hojas usan calzado oscuro de trabajo y simplifican los accesorios pequeños. El largo del delantal, los puños, las manos, los utensilios y la postura pueden variar entre fases y respecto de las ilustraciones. Conviene revisar en movimiento la continuidad de los pasos y la transición al levantar la caja después de la aprobación. No se ejecutó Unity ni se modificaron los archivos activos del juego. Los retratos siguen pendientes de enlace.
