# AMARO_RIGHT · 18 de diciembre de 2026

Se integró únicamente el PNG normal reconstruido de Amaro después de verificar el [respaldo](respaldo_amaro_right/movimientos_rnormal_reconstructed.png). Para reposo totalmente inmóvil se conservó la pose 24 completa y se replicó en 25–27. Se verificó igualdad RGBA fuera de esas tres celdas e identidad del archivo integrado con el candidato.

Revisión visual de la [comparación](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/amaro/antes_despues_rnormal_v2.png) y la [tira](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/amaro/qa_rnormal_v2.png). Suelas completas sobre la guía roja local Y=121, cabeza estable, sin redibujo ni parches sobre insignias.

## Medición y vínculo pendiente

Se usó Reports/Dispatch/tools/medir_idle.py en memoria limitado a amaro/Normal, sustituyendo las referencias de entrada por las documentadas en FIX_RESTAURANTE2 para medir la reconstruida (GUID 410f297dd945b8440b0a3dcb72c570c6). Se mantuvieron los cálculos originales.

| Hoja reconstruida | Centroide px | Caja px | Cambio |
|---|---:|---:|---:|
| Right antes | 1,63 | 2 | 9,5 % |
| Right candidato e integrado | 0 | 0 | 0,0 % |

Down 2,4 %, Up 2,7 % y Left 3,0 % sin cambios.

El Idle_Right.anim en disco aún referencia Art/Characters/Friends/amaro/movimientos_rnormal.png (GUID fbd1e438a6849be49993723014fbcb08), con 5,8 % usando sus referencias reales. El efecto en ese clip requiere recuperar el reenlace a 24–27. No se modificaron clips ni metadatos ni se ejecutó Unity.
