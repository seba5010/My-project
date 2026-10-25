# Auditoría final de siluetas de personajes — 2026-10-25

## Resultado

**PASS** para los 29 personajes, 87 vestuarios y 5.568 frames canónicos.

- Ningún frame toca o sobrepasa los cuatro márgenes seguros.
- Ninguna locomoción contiene una segunda isla alfa grande que indique cabeza, torso o extremidad separada por un corte de atlas.
- La escala por pose coincide con la plantilla maestra, con tolerancia máxima de 2 px.
- `Normal`, `ChefBlack` y `ChefWhite` mantienen una escala coherente por identidad.
- Las acciones `Cocina`, `Recoger`, `Transportar` y `Celebrar` conservan cuerpo y utilería dentro de la celda.
- Unity enlazó las 87 hojas sin fallos: 5.568 sprites, 1.392 clips y 5.568 keyframes.

## Contrato geométrico validado

| Propiedad | Valor |
|---|---:|
| Celda canónica | 128 × 128 px |
| Línea de piso exclusiva | Y = 122 |
| Margen inferior transparente | 6 px |
| Margen seguro superior/lateral | 4 px |
| Tolerancia de altura | ±2 px |
| Estados por vestuario | 16 |
| Frames por vestuario | 64 |

Las alturas no se fuerzan a un único tamaño. Se conservan las alturas específicas de la plantilla: 84–118 px según dirección, postura y acción; por ejemplo, `Recoger` permanece agachado y `Celebrar` puede ocupar el máximo seguro.

## Reparaciones quirúrgicas aplicadas

- Segmentación por geometría real para hojas heterogéneas de 10, 13, 15 y 16 filas.
- Partición de primer plano para los atlas con filas solapadas, especialmente Mauricio.
- Recomposición anatómica de 126 poses parciales con piernas de la misma identidad y altura de cabeza estable.
- Recuperación de locomoción completa de Erin sin cabezas o torsos separados.
- Restauración de orientaciones ausentes en hojas compactas sin importar mochilas o ropa casual al uniforme de chef.
- Reconstrucción de reposos laterales desde el ciclo lateral del mismo uniforme.
- Protección del cabello largo de Andrea, Dana, Millaray y Nikol durante la transferencia de uniforme.
- Composición específica de la caminata norte de Dana: cabello largo completo, torso del uniforme correcto y pies animados.
- Corrección de utilería y acciones puntuales en Benja, Duván, Jorge, Juan, Nico, Zack y otros casos documentados en el informe de reconstrucción.
- Conservación del plato en los ciclos `Transportar` y de cajas/utensilios en `Recoger` y `Cocina`.

## Revisión por personaje

Cada fila fue revisada en la tira visual final con los 16 estados, cuatro muestras y los tres vestuarios. La línea roja marca el piso y el recuadro cian marca el área segura.

| Personaje | Silueta | Escala | Acciones/utilería | Resultado |
|---|---|---|---|---|
| Alex | Completa | Canónica | Completa | PASS |
| Amaro | Completa | Canónica | Completa | PASS |
| Andrea | Completa | Canónica | Completa | PASS |
| Andrés Arica | Completa | Canónica | Completa | PASS |
| Bastián | Completa | Canónica | Completa | PASS |
| Belial | Completa | Canónica | Completa | PASS |
| Benja Bacaba | Completa | Canónica | Completa | PASS |
| Camilo | Completa | Canónica | Completa | PASS |
| Carlos | Completa | Canónica | Completa | PASS |
| Conny | Completa | Canónica | Completa | PASS |
| Dafne | Completa | Canónica | Completa | PASS |
| Dana | Completa | Canónica | Completa | PASS |
| Diego Serena | Completa | Canónica | Completa | PASS |
| Diego Vallenar | Completa | Canónica | Completa | PASS |
| Duván | Completa | Canónica | Completa | PASS |
| Erin | Completa | Canónica | Completa | PASS |
| Jorge | Completa | Canónica | Completa | PASS |
| Juan | Completa | Canónica | Completa | PASS |
| Mario | Completa | Canónica | Completa | PASS |
| Maty Hermano | Completa | Canónica | Completa | PASS |
| Mauricio | Completa | Canónica | Completa | PASS |
| Millaray | Completa | Canónica | Completa | PASS |
| Nico | Completa | Canónica | Completa | PASS |
| Nikol | Completa | Canónica | Completa | PASS |
| Rafa | Completa | Canónica | Completa | PASS |
| Seba | Completa | Canónica | Completa | PASS |
| Sebas | Completa | Canónica | Completa | PASS |
| Tori | Completa | Canónica | Completa | PASS |
| Zack | Completa | Canónica | Completa | PASS |

## Evidencia reproducible

- `character_reconstruction_report.json`: procedencia y decisiones por cada una de las 87 hojas.
- `character_silhouette_validation.json`: puerta geométrica independiente; 5.568/5.568 frames y 0 fallos.
- `visual_strips/qa_strip_{personaje}.png`: 29 tiras visuales persistentes revisadas tras la última modificación.
- `source_layouts/`: geometría de entrada utilizada para cada personaje y vestuario.
- `unity_relink_validation.csv`: 87/87 filas `PASS` después del reimportado final.
- `Logs/CharacterReconstruction/unity_rebuild_20261025_final.log`: salida de Unity, retorno 0 y mensaje final `PASS: 29 personajes reconstruidos y auditados`.

Comandos de reproducción:

```powershell
python Assets/_Projet/Scripts/Core/Editor/Tools/reconstruct_character_frames.py
python Assets/_Projet/Scripts/Core/Editor/Tools/validate_character_silhouettes.py
```

La validación de Unity se ejecuta mediante `VillaDelChef.Core.Editor.UniversalCharacterReconstructionEditor.RebuildAndValidate`.

## Protección de fuentes

- No se modificó ningún PNG fuente de `Assets/_Projet/Art/Characters/Friends/`.
- No se modificaron alimentos protegidos ni assets de Tomas/mono.
- Los resultados se escribieron únicamente en `Generated/CharacterSprites`, animaciones/recursos enlazados y documentación QA autorizada.
- No se realizó commit ni push.
