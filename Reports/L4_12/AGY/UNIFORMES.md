# Uniformes de Friends · 19 de diciembre de 2026

Se editaron 68 clips. Cada original se copió antes de escribir en [respaldo_uniformes_1219](../FRAMES/respaldo_uniformes_1219/) conservando su ruta. Las [tiras QA](../FRAMES/uniformes_1219/) incluyen nueve comparativas *_qa.png con cuatro celdas antes y cuatro después por fila, a 128 × 128 sin escalar, con guía roja. Los índices parten de cero y se calcularon por rectángulo en los metadatos. Las imágenes *_fuente.png muestran la hoja original.

## Alcance en partida

Duvan y Mauricio ya tenían ambos atuendos y cada controlador usaba una hoja distinta. Sus 16 clips ChefBlack por personaje pasaron de rnchef a rbchef y sus 16 ChefWhite de rbchef a rnchef, conservando índices y tiempos. Se aplicó el mapeo solicitado solo a ellos. En el arte rbchef viste de blanco y rnchef de negro. Por tanto, en estos dos personajes la selección mostrará el color contrario al nombre del controlador y a los tooltips de CharacterSO.cs. No se agregaron atuendos ni se modificó la elegibilidad R18.

Los dos Diego tienen sus clips enlazados en CharacterExtendedAnimations. Sin embargo, CharacterExtendedAnimationPlayer.cs usa GetFrames de CharacterExtendedAnimationSetSO.cs y lee cuatro entradas consecutivas del arreglo frames del .asset. Esa ruta seguirá mostrando los saltos originales. Corregirla requiere autorización para modificar los dos .asset o la lectura en C#.

## Diagnóstico visual

| Personaje | Evidencia y decisión |
|---|---|
| [Alex](../FRAMES/uniformes_1219/alex_qa.png) | rbchef 16–23 izquierda y 24–31 derecha. Saltos 24–31 coherentes. |
| [Duvan](../FRAMES/uniformes_1219/duvan_qa.png) | Ambas hojas 16–31 coherentes. Solo cambio de uniforme. |
| [Mauricio](../FRAMES/uniformes_1219/mauricio_qa.png) | rnchef 16–31 coherente. Solo cambio de uniforme. |
| [Seba](../FRAMES/uniformes_1219/seba_qa.png) | Sentarse 8–15 y conversar 56–63 coherentes. En 58 abre los brazos y sigue mirando a la izquierda. |
| [Sebas](../FRAMES/uniformes_1219/sebas_qa.png) | FRAMES_SEBAS.md ausente al verificar. Revisión propia de rnormal, rnchef y rbchef. Cook_Left 40–43 y Cook_Right 44–47 correctos según rostro, mochila y cuenco. Salto 25 frontal, sin perfil contrario. |
| [Diego Serena](../FRAMES/uniformes_1219/diego_serena_qa.png) | jump_left 25 → 26. Falta un despegue izquierdo distinto, por lo que se sostiene la pose aérea izquierda durante dos claves. jump_right 28 → 31 reutiliza la flexión derecha. Conversación 59 correcta. |
| [Diego Vallenar](../FRAMES/uniformes_1219/diego_vallenar_qa.png) | Intercambio de las poses aéreas de tres cuartos 26 y 30 entre jump_left y jump_right. |
| [Jorge](../FRAMES/uniformes_1219/jorge_qa.png) | 24–31 mantienen el perfil en ambos saltos. |
| [Tori](../FRAMES/uniformes_1219/tori_qa.png) | Se verificaron los tres campos Animator de Resources/Characters/tori.asset y los 16 clips de cada controlador. Normal usa rnormal, ChefBlack rnchef y ChefWhite rbchef. Ninguno depende de movimientos.png sin sufijo. blackChefPreview está vacío, campo independiente del Animator. |

## Validación

Se releyeron 576 clips de nueve personajes. Los GUID y fileID resuelven a sprites de sus hojas, cada clip usa una sola hoja y las cuatro claves coinciden con la tabla de referencias. Se compararon los 68 cambios con sus respaldos excluyendo únicamente las referencias de sprite. Sin cambios en controladores, arte, metadatos, código o perfiles. Verificación estática y visual sin ejecutar Unity.
