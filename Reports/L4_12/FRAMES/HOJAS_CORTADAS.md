# HOJAS_CORTADAS · 17 de diciembre de 2026

Candidatos para revisión de Claude. Índices desde cero. A muestra el original y B el candidato. La línea roja marca Y=121 dentro de cada celda. Cada PNG conserva 512×2048 y 64 celdas de 128×128 en el mismo orden. Se conserva el pivote BottomCenter mediante los metadatos originales. Ningún reflejo ni retoque de logos.

## Celdas modificadas y verificadas

Las cuatro primeras de cada dirección son de reposo y las cuatro siguientes de marcha. Se recalibró el ciclo completo para evitar saltos entre poses sanas y cortadas. Se compararon los bytes RGBA de las 64 celdas por hoja tras guardar.

| Personaje | Índices | Archivos |
|---|---|---|
| sofia | 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31 | [Hoja](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/HojasCortadas/sofia/movimientos_rnormal_reconstructed.png) · [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/HojasCortadas/sofia/qa_rnormal.png) |
| elena | 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 60, 61, 62, 63 | [Hoja](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/HojasCortadas/elena/movimientos_rnormal_reconstructed.png) · [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/HojasCortadas/elena/qa_rnormal.png) |
| marina | 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31 | [Hoja](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/HojasCortadas/marina/movimientos_rnormal_reconstructed.png) · [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/HojasCortadas/marina/qa_rnormal.png) |
| bruno | 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31 | [Hoja](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/HojasCortadas/bruno/movimientos_rnormal_reconstructed.png) · [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/HojasCortadas/bruno/qa_rnormal.png) |
| mauricio | 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31 | [Hoja](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/HojasCortadas/mauricio/movimientos_rnormal_reconstructed.png) · [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/HojasCortadas/mauricio/qa_rnormal.png) |

## Procedencia y decisiones

- Los cuatro comerciantes carecen de carpeta Friends. Se recuperaron los mismos fotogramas de .gravitas/sessions/repair-merchant-npc-sprites-20261028/{personaje}_locomotion_raw.png mediante componentes alfa por pose. Sofía recupera la corona floral y pierde el fragmento bajo los pies. Marina recupera gorro y emblema. Elena recupera pelo y gafas. Bruno recupera pantalones y zapatos.
- Mauricio usa Art/Characters/Friends/mauricio/movimientos_rnormal.png. En 20–23 y 28–31 las suelas invaden el pelo en la propia fuente. Se injertó la coronilla de 16 y 24 respectivamente, ajustada al ancho de cada perfil. Bruno y Mauricio usan su primera pose por dirección con respiración de 1 px en los reposos laterales.
- FRAMES_FIX, Bruno 28–31 resuelto en candidato. Se incluyó 28 y la altura varía 2 px entre pasos. Elena 60–63 recupera cabeza y puños directamente de elena_actions_raw.png. Revisar las manos en B. Los otros tres casos corresponden a Seba, Sebas y Zack.
- Se inspeccionaron rbchef, rnchef y Extended de Mauricio sin hallar el mismo corte lateral. Los cuatro comerciantes solo tienen normal y un duplicado con nombre de personaje idéntico en RGBA. Entrega única por personaje.
- Para integrar, trasladar solo los índices listados si se combinan con FramesFix. Preservar sus arreglos independientes, especialmente Idle_Up de Marina. Las demás acciones quedan fuera de esta reparación de perfiles, salvo la celebración de Elena.

## Reposos

Reports/Dispatch/tools/medir_idle.py ejecutado en memoria para los cinco personajes con los clips y metadatos reales, redirigiendo la apertura del PNG normal al candidato en la segunda pasada. Se midieron 28 clips. Las columnas muestran original → candidato.

| Personaje | Atuendo | Clip | Centroide px | Caja px | Cambio % |
|---|---|---|---|---|---|
| bruno | Normal | Idle_Down | 0.58 → 0.58 | 2 → 2 | 3.9 → 3.9 |
| bruno | Normal | Idle_Left | 2.12 → 0.53 | 2 → 1 | 7.4 → 2.8 |
| bruno | Normal | Idle_Right | 2.43 → 0.49 | 2 → 1 | 7.9 → 2.0 |
| bruno | Normal | Idle_Up | 0.87 → 0.87 | 2 → 2 | 3.9 → 3.9 |
| elena | Normal | Idle_Down | 0.67 → 0.67 | 1 → 1 | 4.2 → 4.2 |
| elena | Normal | Idle_Left | 0.74 → 1.17 | 1 → 1 | 5.0 → 6.7 |
| elena | Normal | Idle_Right | 2.18 → 1.57 | 2 → 1 | 9.4 → 7.1 |
| elena | Normal | Idle_Up | 1.45 → 1.45 | 2 → 2 | 9.4 → 9.4 |
| marina | Normal | Idle_Down | 0.6 → 0.6 | 1 → 1 | 4.0 → 4.0 |
| marina | Normal | Idle_Left | 1.19 → 1.44 | 2 → 1 | 8.2 → 8.1 |
| marina | Normal | Idle_Right | 1.9 → 1.21 | 2 → 1 | 9.0 → 6.2 |
| marina | Normal | Idle_Up | 7.85 → 7.85 | 9 → 9 | 23.1 → 23.1 |
| mauricio | ChefBlack | Idle_Down | 0.89 → 0.89 | 1 → 1 | 4.5 → 4.5 |
| mauricio | ChefBlack | Idle_Left | 2.7 → 2.7 | 1 → 1 | 18.4 → 18.4 |
| mauricio | ChefBlack | Idle_Right | 3.0 → 3.0 | 3 → 3 | 19.4 → 19.4 |
| mauricio | ChefBlack | Idle_Up | 0.58 → 0.58 | 1 → 1 | 4.9 → 4.9 |
| mauricio | ChefWhite | Idle_Down | 0.48 → 0.48 | 2 → 2 | 5.7 → 5.7 |
| mauricio | ChefWhite | Idle_Left | 1.18 → 1.18 | 2 → 2 | 4.8 → 4.8 |
| mauricio | ChefWhite | Idle_Right | 1.71 → 1.71 | 3 → 3 | 11.0 → 11.0 |
| mauricio | ChefWhite | Idle_Up | 1.27 → 1.27 | 2 → 2 | 6.5 → 6.5 |
| mauricio | Normal | Idle_Down | 1.52 → 1.52 | 1 → 1 | 7.4 → 7.4 |
| mauricio | Normal | Idle_Left | 1.65 → 0.52 | 2 → 1 | 12.8 → 2.6 |
| mauricio | Normal | Idle_Right | 2.02 → 0.49 | 3 → 1 | 16.5 → 2.4 |
| mauricio | Normal | Idle_Up | 1.04 → 1.04 | 1 → 1 | 4.9 → 4.9 |
| sofia | Normal | Idle_Down | 2.15 → 2.15 | 2 → 2 | 6.8 → 6.8 |
| sofia | Normal | Idle_Left | 5.77 → 1.2 | 11 → 1 | 35.3 → 6.0 |
| sofia | Normal | Idle_Right | 1.59 → 0.82 | 4 → 1 | 6.6 → 4.6 |
| sofia | Normal | Idle_Up | 1.84 → 1.84 | 3 → 3 | 7.5 → 7.5 |

Los diez reposos laterales normales varían 1 px de caja. El centroide sube ligeramente en el izquierdo de Elena y Marina. Persisten valores previos en clips intactos, en particular Marina Idle_Up y Mauricio ChefBlack. Sin Unity ni integración.