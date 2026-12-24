# FIX_CABEZAS_CHEF · 23 de diciembre de 2026

[Lámina a 3×](lamina_fix_cabezas.png) · [Medición por celda](desfase_cabezas.csv) · [Script de medición](medir_cabezas.py.txt)

## Resultado

Se revisaron 640 poses de los cinco personajes en negro y blanco. Cambiaron 500 celdas. Se conservaron las poses que ya encajaban. Los perfiles se ajustaron por personaje, dirección y fase de acción, con transición en la nuca y el cuello. Se mantuvo la altura animada de la cabeza en marcha. Se retiró la capucha blanca de Tori, se cerraron huecos de pelo en Nikol y Millaray y se corrigieron bordes de nuca en Nico y Rafa. En las celdas 53 y 54 se recompuso la unión con la chaqueta de cada uniforme para eliminar los restos de cara del cuerpo donante al tomar la caja.

Media de |centro del cuello − centro de hombros| estimada en píxeles de origen, celdas 16–31, ambos colores, 32 muestras por fila.

| Personaje | Antes | Después | Celdas modificadas de 128 | Reposo izq. / der. en px |
|---|---:|---:|---:|---:|
| Nico | 1,42 | 0,58 | 64 | 6 / 3 |
| Nikol | 6,31 | 0,53 | 128 | 6 / 4 |
| Rafa | 3,30 | 0,46 | 76 | 6 / 6 |
| Tori | 1,17 | 0,77 | 128 | 4 / 4 |
| Millaray | 7,77 | 0,59 | 104 | 6 / 6 |
| **Media** | **4,00** | **0,59** | **500** | |

## Alcance y límites de la medición

El CSV contiene 2.880 registros de 15 personajes × 3 hojas × 64 celdas. Incluye los 13 solicitados más Mario y Conny como referencia. Cada fila indica dirección (f frente, b espalda, l izquierda, r derecha), centros X, diferencia con signo positivo hacia la derecha, fila Y de referencia, margen inferior y cambio de píxeles. El script se ejecuta desde la raíz con python Reports/L4_12/AGY/medir_cabezas.py.txt y reproduce el CSV byte por byte.

Los PNG carecen de articulaciones marcadas. En los perfiles intervenidos se estima el eje del cuello a partir de la banda de piel bajo la oreja y una corrección anatómica fija por personaje de 2, 6, 3, 2 y 7 px respectivamente hacia la nuca. Se mide el centro de la silueta del torso en seis filas bajo la mandíbula. En Nikol y Millaray se usa la manga blanca original como referencia común para separar el pelo de la ropa. En las demás vistas y referencias se aproxima el eje con la silueta inferior de la cabeza o la piel visible. El pelo largo, las gorras, los brazos levantados y los utensilios pueden sesgar los centros, especialmente en cocina. La comparación con rnormal es visual y por celda. No se impuso igualdad numérica de coordenadas entre poses de anatomía y ropa distintas.

Se midieron todas las celdas y se inspeccionaron muestras a 3× de las hojas normales y de chef. No se identificó el mismo defecto sistemático en Camilo, Seba, Sebas, Gabriel, Jerry, Luis, Luis Oscar ni Reinaldo. Se conservaron sus hojas y todas las rnormal. Las tiras con guía roja Y 122 están en Temp/QA_V2/{id}/qa_strip_{id}.png junto a revision_3x.png y cuellos_3x.png.

## Integración y controles

Se verificaron las 30 copias finales en Generated, Friends y Candidatos. En cada carpeta Personajes_Nuevos/chef_{id} se conservaron los originales con terminaciones _reconstructed_antes_cabezas, _friends_antes_cabezas y _antes_cabezas respectivamente.

Las diez hojas RGBA miden 512 × 2048 con 64 celdas de 128 × 128. Se comprobaron los 64 pivotes inferiores centrales por hoja sin editar metadatos ni rectángulos. Los últimos 28 renglones de cada celda son idénticos al original. El apoyo coincide con rnormal en las 640 poses tanto con alfa > 0 como con alfa > 50. Las caminatas 20–23 y 28–31 mantienen 6 px y los reposos conservan las excepciones de la tabla.

Revisión estática. Quedan sin comprobar la reproducción en movimiento y MainMenuAmbientDebugTests dentro de Unity. No se ejecutó el editor ni se modificó código del juego.
