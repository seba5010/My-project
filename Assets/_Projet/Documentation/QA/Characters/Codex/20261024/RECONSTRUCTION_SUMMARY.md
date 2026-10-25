# Reconstrucción canónica de personajes — 2026-10-24

## Alcance terminado

- 29 identidades revisadas.
- 71 vestuarios fuente reconstruidos de forma no destructiva.
- 4.544 cuadros canónicos: 64 cuadros por vestuario, en hojas RGBA de 512×2048 px.
- 16 estados por vestuario: reposo y caminata en cuatro direcciones, cocina en cuatro direcciones, pensar, recoger, transportar/servir y celebrar.
- 1.136 clips de Unity reconstruidos y enlazados (16 por vestuario), con 4 keyframes por clip.

Los PNG originales de `Assets/_Projet/Art/Characters/Friends/` no fueron modificados. Los resultados viven en `Assets/_Projet/Generated/CharacterSprites/` y pueden regenerarse con `reconstruct_character_frames.py`.

## Reparaciones aplicadas

- Segmentación por geometría real de cada hoja; no se asumieron 64 cuadros ni una cuadrícula homogénea en las fuentes.
- Recomposición anatómica de 153 cuadros de medio cuerpo usando las piernas de reposo de la misma identidad y vestuario.
- Corrección de columnas desplazadas, cuadros ampliados, zapatos/cabezas de celdas vecinas y acciones semánticamente mal asignadas.
- Recuperación de nueve vestuarios heredados que conservaban controladores antiguos fuera de la primera pasada.
- En ocho atlas heredados cuyos personajes se solapaban físicamente entre filas, transferencia de uniforme sobre el movimiento canónico limpio de la misma identidad. No se mezclaron cuerpos ni rostros de personajes distintos.
- Tomas/el mono, los alimentos protegidos y todos los assets fuente quedaron intactos.

## Excepciones documentadas

Las fuentes de Andrés Arica blanco no contienen tres direcciones independientes de cocina, y las de Dana negro/blanco no contienen cocina norte. Esos cinco estados usan una pose de cocina existente del mismo personaje y vestuario —con utensilio visible y espejo lateral cuando corresponde— para evitar cuadros vacíos o una falsa vuelta a reposo.

## Evidencia

- `character_reconstruction_report.json`: procedencia, geometría, recomposiciones y fallback por vestuario.
- `unity_relink_validation.csv`: 71/71 filas `PASS`, 64 sprites, 16 clips y 64 keyframes por vestuario.
- `source_layouts/`: matriz visual etiquetada de cada fuente heterogénea.
- `Temp/QA_V2/{personaje}/qa_strip_{personaje}.png`: tira visual con línea roja de piso.
- Auditoría geométrica final: 71 hojas, 4.544 cuadros, 0 vacíos y 0 alertas de escala, ancho o alineación de piso.
- `dotnet build Assembly-CSharp.csproj`: 0 errores, 0 advertencias.
- `dotnet build Assembly-CSharp-Editor.csproj`: 0 errores, 0 advertencias.

No se realizó commit ni push. La autorización visual del usuario sigue siendo obligatoria antes de cualquiera de esas acciones.
