# FRAMES_RESTO ? 18 de diciembre de 2026

**215 rojas** de [la auditor?a](AUDITORIA_FRAMES.md). Hay 54 correcciones previas, 159 propuestas nuevas y dos celdas reservadas para decisi?n. Las 56 hojas son candidatas sin integrar. No se ejecut? Unity.

## Cruce por personaje y uniforme

?ndices desde cero. Comparaci?n RGBA contra [respaldo](respaldo_integracion_2026-12-17/) y candidatos del 17. Las cinco hojas normales de comerciantes y Mauricio coinciden con HojasCortadas y las cuatro celdas de Seba con FramesFix. Sin respaldo se toma la auditor?a como estado inicial. La ?ltima columna es un subconjunto de las pendientes actuales. rnormal es normal, rbchef blanco y rnchef negro. Extended agrupa acciones adicionales.

| Personaje | Hoja | Ya corregidas | Pendientes hoy | Sin aplicar en B |
|---|---|---|---|---|
| alex | extended | ? | 25, 26 | ? |
| alex | rbchef | ? | 20, 21, 22, 23, 24, 25, 26, 27 | ? |
| amaro | extended | ? | 13 | ? |
| amelia | rnormal | ? | 27, 28, 29, 30, 31 | ? |
| andres_arica | extended | ? | 26 | ? |
| bruno | rnormal | 29, 30, 31 | ? | ? |
| camilo | extended | ? | 24, 25, 27, 28, 29, 31 | ? |
| conny | extended | ? | 26 | ? |
| diego_serena | rnormal | ? | 53 | ? |
| diego_serena | extended | ? | 26, 27, 28, 29, 59 | ? |
| diego_vallenar | extended | ? | 24, 27, 28, 31 | ? |
| duvan | rbchef | ? | 20, 21, 22, 23, 24, 25, 26, 27 | ? |
| duvan | rnchef | ? | 24, 25, 26, 27 | ? |
| elena | rnormal | 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 60, 61, 62, 63 | ? | ? |
| erin | extended | ? | 24, 25, 27, 28, 29, 31 | ? |
| jorge | extended | ? | 25, 26, 29, 30 | ? |
| lucas | rnormal | ? | 20, 21, 22, 23, 28, 29, 30, 31, 36, 38, 39, 60, 61, 62, 63 | ? |
| marina | rnormal | 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31 | 11, 13, 51, 52, 54, 55 | ? |
| mauricio | rnormal | 28, 29, 30, 31 | 13, 36, 37, 38, 39, 57, 59 | ? |
| mauricio | rbchef | ? | 56 | ? |
| mauricio | rnchef | ? | 17, 19, 21, 23, 25, 27, 29, 31 | ? |
| nico | rnormal | ? | 9, 22, 23 | ? |
| nico | rbchef | ? | 9, 22, 23 | ? |
| nico | rnchef | ? | 9, 22, 23 | ? |
| rafa | extended | ? | 24, 25, 27, 28, 29, 31 | ? |
| seba | extended | ? | 11, 57, 58, 59 | ? |
| seba | rbchef | 19, 23 | ? | ? |
| seba | rnchef | 19, 23 | ? | ? |
| sebas | rnormal | ? | 44, 46 | ? |
| sebas | extended | ? | 20, 22, 23, 24, 26, 27, 28, 29, 30, 31, 57, 59 | 57, 59 |
| sebas | rbchef | ? | 44, 46 | ? |
| sebas | rnchef | ? | 44, 46 | ? |
| sofia | rnormal | 16, 17, 18, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31 | ? | ? |
| tomas | rnormal | ? | 28, 29, 30, 31, 59 | ? |
| tori | rnormal | ? | 9, 10, 11, 24, 26, 27 | ? |
| tori | rbchef | ? | 9, 10, 11, 24, 26, 27 | ? |
| tori | rnchef | ? | 9, 10, 11, 24, 26, 27 | ? |
| zack | extended | ? | 24, 25, 26, 27, 28, 29, 30, 31 | ? |

## Decisiones sin aplicar

**Bruno 28.** Conservar la marcha actual. La integraci?n anterior ya recuper? el paso completo con las mismas proporciones que 29?31.

![Bruno](opcion18_bruno.png)

**Elena 60?63.** Conservar los pu?os recuperados de la fuente de acciones en la integraci?n anterior. Revisar los extremos de ambas manos en 60 y 63.

![Elena](opcion18_elena.png)

**Sebas 57 y 59.** La opci?n B mantiene la mirada a la izquierda repitiendo 58. Se pierde el gesto de mano abierta. La hoja candidata conserva 56?59 intactos, incluido el giro a la derecha en 57 y 59.

![Sebas](opcion18_sebas.png)

## Reposo

[Antes](idle18_antes.csv) y [despu?s](idle18_despues.csv) con [medir_idle.py](../../Dispatch/tools/medir_idle.py) ejecutado en memoria mediante el lector de fix17, con cach? y rutas redirigidas. De 376 clips, 51 incumpl?an centroide < 2 px o cambio de silueta < 10 %. En la simulaci?n cumplen los 376. Entre los 25 del [informe previo](FRAMES_FIX.md), los dos de Bruno ya cumpl?an y se ajustaron los otros 23. Tambi?n se incluyeron reposos anteriores a?n sin integrar, Belial y filas afectadas por la auditor?a.

**Amaro normal requiere reenlace.** Sus clips leen 80 rect?ngulos de una fuente de 1365 ? 2048. Para el despu?s se simularon las cuatro direcciones con los ?ndices equivalentes de la reconstruida 512 ? 2048 y pivote inferior central. Sin reenlace seguir?an fallando Down, Up y Left aun sustituyendo los dem?s PNG. El A/B de Amaro compara las dos reconstruidas. Los CSV comparan la fuente activa con la propuesta.

**Belial normal** baja de 1,25 a 0,51 px de centroide m?ximo y de 5,5 a 2,9 % de silueta. Seba normal queda intacto. La m?trica s?lo compara m?scaras alfa > 100 contra el primer cuadro y no detecta cambios internos de cara o vestuario. Una pose fija por direcci?n eleva el torso 1 px en los cuadros centrales y mantiene los pies. Se reducen gestos y parpadeos. En Belial de negro la pose lateral conserva las piernas separadas.

| Personaje | Uniforme | Clip | De los 25 | Centroide px | Caja px | Cambio % |
|---|---|---|---|---|---|---|
| alex | ChefBlack | Idle_Right | ? | 1.71 ? 0.54 | 2 ? 1 | 12.3 ? 2.7 |
| amaro | Normal | Idle_Down | ? | 2.92 ? 0.47 | 1 ? 1 | 15.3 ? 2.4 |
| amaro | Normal | Idle_Left | S? | 2.14 ? 0.55 | 2 ? 1 | 8.3 ? 3.0 |
| amaro | Normal | Idle_Right | ? | 1.32 ? 1.63 | 1 ? 2 | 5.8 ? 9.5 |
| amaro | Normal | Idle_Up | ? | 1.9 ? 0.46 | 7 ? 1 | 11.9 ? 2.7 |
| amelia | Normal | Idle_Right | ? | 6.55 ? 0.55 | 7 ? 1 | 23.6 ? 3.4 |
| belial | ChefBlack | Idle_Down | ? | 0.83 ? 0.5 | 2 ? 1 | 4.4 ? 2.4 |
| belial | ChefBlack | Idle_Left | ? | 0.0 ? 0.54 | 0 ? 1 | 0.0 ? 2.9 |
| belial | ChefBlack | Idle_Right | ? | 1.26 ? 0.54 | 2 ? 1 | 6.0 ? 2.8 |
| belial | ChefBlack | Idle_Up | ? | 0.84 ? 0.48 | 3 ? 1 | 4.8 ? 2.3 |
| belial | ChefWhite | Idle_Down | ? | 0.76 ? 0.5 | 2 ? 1 | 4.7 ? 2.6 |
| belial | ChefWhite | Idle_Left | ? | 1.06 ? 0.57 | 1 ? 1 | 6.9 ? 3.4 |
| belial | ChefWhite | Idle_Right | ? | 0.56 ? 0.56 | 1 ? 1 | 3.2 ? 3.2 |
| belial | ChefWhite | Idle_Up | ? | 0.94 ? 0.47 | 2 ? 1 | 6.2 ? 2.7 |
| belial | Normal | Idle_Down | ? | 1.15 ? 0.48 | 1 ? 1 | 4.4 ? 2.6 |
| belial | Normal | Idle_Left | ? | 1.02 ? 0.51 | 1 ? 1 | 4.7 ? 2.9 |
| belial | Normal | Idle_Right | ? | 1.25 ? 0.51 | 2 ? 1 | 5.5 ? 2.7 |
| belial | Normal | Idle_Up | ? | 1.0 ? 0.47 | 1 ? 1 | 4.1 ? 2.4 |
| benja_bacaba | ChefBlack | Idle_Up | S? | 1.4 ? 0.48 | 2 ? 1 | 11.7 ? 2.3 |
| bruno | Normal | Idle_Left | S? | 0.53 ? 0.53 | 1 ? 1 | 2.8 ? 2.8 |
| bruno | Normal | Idle_Right | S? | 0.49 ? 0.49 | 1 ? 1 | 2.0 ? 2.0 |
| carlos | Normal | Idle_Right | S? | 2.51 ? 0.52 | 3 ? 1 | 11.4 ? 2.7 |
| dafne | ChefBlack | Idle_Right | S? | 2.27 ? 0.51 | 2 ? 1 | 7.5 ? 1.8 |
| dana | Normal | Idle_Right | ? | 2.11 ? 0.5 | 2 ? 1 | 13.8 ? 2.0 |
| diego_vallenar | ChefBlack | Idle_Left | S? | 2.59 ? 0.51 | 3 ? 1 | 7.7 ? 3.0 |
| diego_vallenar | ChefBlack | Idle_Right | S? | 2.07 ? 0.52 | 3 ? 1 | 7.6 ? 3.1 |
| duvan | ChefBlack | Idle_Down | S? | 1.14 ? 0.5 | 2 ? 1 | 11.5 ? 2.3 |
| duvan | ChefBlack | Idle_Left | S? | 0.82 ? 0.54 | 1 ? 1 | 10.1 ? 3.6 |
| duvan | ChefBlack | Idle_Right | ? | 2.31 ? 0.54 | 2 ? 1 | 9.7 ? 3.6 |
| duvan | ChefWhite | Idle_Left | ? | 1.41 ? 0.52 | 2 ? 1 | 16.6 ? 3.5 |
| duvan | ChefWhite | Idle_Right | ? | 1.24 ? 0.52 | 2 ? 1 | 7.8 ? 3.5 |
| duvan | Normal | Idle_Left | S? | 1.94 ? 0.5 | 1 ? 1 | 10.4 ? 3.0 |
| erin | ChefBlack | Idle_Up | ? | 1.14 ? 0.48 | 2 ? 1 | 12.3 ? 2.6 |
| erin | ChefWhite | Idle_Up | ? | 1.14 ? 0.48 | 2 ? 1 | 12.3 ? 2.6 |
| erin | Normal | Idle_Up | ? | 1.14 ? 0.48 | 2 ? 1 | 12.3 ? 2.6 |
| jorge | ChefBlack | Idle_Right | S? | 2.09 ? 0.51 | 2 ? 1 | 7.5 ? 2.7 |
| juan | ChefWhite | Idle_Right | S? | 2.34 ? 0.55 | 2 ? 1 | 10.5 ? 2.6 |
| juan | Normal | Idle_Right | S? | 2.24 ? 0.55 | 3 ? 1 | 5.9 ? 2.9 |
| marina | Normal | Idle_Up | ? | 7.85 ? 0.53 | 9 ? 1 | 23.1 ? 2.2 |
| mauricio | ChefBlack | Idle_Left | ? | 2.7 ? 0.53 | 1 ? 1 | 18.4 ? 2.7 |
| mauricio | ChefBlack | Idle_Right | ? | 3.0 ? 0.53 | 3 ? 1 | 19.4 ? 2.6 |
| mauricio | ChefWhite | Idle_Right | S? | 1.71 ? 0.51 | 3 ? 1 | 11.0 ? 2.8 |
| nico | ChefBlack | Idle_Right | ? | 3.11 ? 0.56 | 5 ? 1 | 12.5 ? 2.9 |
| nico | ChefBlack | Idle_Up | ? | 1.51 ? 0.48 | 3 ? 1 | 9.8 ? 2.7 |
| nico | ChefWhite | Idle_Right | ? | 3.11 ? 0.56 | 5 ? 1 | 12.5 ? 2.9 |
| nico | ChefWhite | Idle_Up | ? | 1.51 ? 0.48 | 3 ? 1 | 9.8 ? 2.7 |
| nico | Normal | Idle_Right | ? | 3.11 ? 0.56 | 5 ? 1 | 12.5 ? 2.9 |
| nico | Normal | Idle_Up | ? | 1.51 ? 0.48 | 3 ? 1 | 9.8 ? 2.7 |
| nikol | ChefBlack | Idle_Left | S? | 2.11 ? 0.51 | 1 ? 1 | 8.5 ? 2.2 |
| nikol | ChefBlack | Idle_Right | ? | 3.62 ? 0.51 | 3 ? 1 | 12.2 ? 2.3 |
| nikol | ChefWhite | Idle_Left | S? | 2.11 ? 0.51 | 1 ? 1 | 8.5 ? 2.2 |
| nikol | ChefWhite | Idle_Right | ? | 3.62 ? 0.51 | 3 ? 1 | 12.2 ? 2.3 |
| nikol | Normal | Idle_Left | S? | 2.11 ? 0.51 | 1 ? 1 | 8.5 ? 2.2 |
| nikol | Normal | Idle_Right | ? | 3.62 ? 0.51 | 3 ? 1 | 12.2 ? 2.3 |
| seba | Normal | Idle_Down | ? | 1.48 ? 1.48 | 2 ? 2 | 5.4 ? 5.4 |
| seba | Normal | Idle_Left | ? | 0.52 ? 0.52 | 1 ? 1 | 2.7 ? 2.7 |
| seba | Normal | Idle_Right | ? | 1.6 ? 1.6 | 2 ? 2 | 8.3 ? 8.3 |
| seba | Normal | Idle_Up | ? | 1.01 ? 1.01 | 1 ? 1 | 4.9 ? 4.9 |
| sebas | ChefBlack | Idle_Right | ? | 1.14 ? 0.52 | 4 ? 1 | 10.9 ? 2.7 |
| sebas | ChefWhite | Idle_Right | ? | 1.14 ? 0.52 | 4 ? 1 | 10.9 ? 2.7 |
| sebas | Normal | Idle_Right | ? | 1.14 ? 0.52 | 4 ? 1 | 10.9 ? 2.7 |
| sofia | Normal | Idle_Down | S? | 2.15 ? 0.49 | 2 ? 1 | 6.8 ? 1.8 |
| tomas | Normal | Idle_Right | S? | 2.67 ? 0.58 | 2 ? 1 | 9.1 ? 3.3 |
| tori | ChefBlack | Idle_Left | S? | 1.54 ? 0.51 | 3 ? 1 | 11.6 ? 2.4 |
| tori | ChefBlack | Idle_Right | ? | 4.97 ? 0.51 | 5 ? 1 | 14.8 ? 2.3 |
| tori | ChefBlack | Idle_Up | ? | 2.35 ? 0.47 | 5 ? 1 | 15.5 ? 2.3 |
| tori | ChefWhite | Idle_Left | S? | 1.54 ? 0.51 | 3 ? 1 | 11.6 ? 2.4 |
| tori | ChefWhite | Idle_Right | ? | 4.97 ? 0.51 | 5 ? 1 | 14.8 ? 2.3 |
| tori | ChefWhite | Idle_Up | ? | 2.35 ? 0.47 | 5 ? 1 | 15.5 ? 2.3 |
| tori | Normal | Idle_Left | S? | 1.54 ? 0.51 | 3 ? 1 | 11.6 ? 2.4 |
| tori | Normal | Idle_Right | ? | 4.97 ? 0.51 | 5 ? 1 | 14.8 ? 2.3 |
| tori | Normal | Idle_Up | ? | 2.35 ? 0.47 | 5 ? 1 | 15.5 ? 2.3 |
| zack | ChefWhite | Idle_Right | S? | 1.75 ? 0.55 | 3 ? 1 | 10.1 ? 2.8 |
| zack | Normal | Idle_Right | S? | 2.14 ? 0.54 | 2 ? 1 | 10.1 ? 2.7 |

## Hojas y tiras

Cada hoja se reabri? y verific? en RGBA, 4 ? 16 celdas de 128 px. Se trasladaron s?lo las celdas pendientes de FramesFix, con prioridad al reposo estabilizado. Diego Serena 53 pierde el trazo aislado superior, Nico 9 usa el apoyo com?n y Tori usa el perfil limpio 25. Se mantienen los intercambios de fases, reflejos y recuperaciones del 17 descritos en FRAMES_FIX. Revisar especialmente la gorra de Seba y los saltos reutilizados de Sebas. La l?nea roja est? detr?s en Y=121. Las tiras muestran los ?ndices que cambiaron. [Vista 1](qa18_0.png) ? [Vista 2](qa18_20.png) ? [Vista 3](qa18_40.png).

| Personaje | Hoja | Cambios RGBA | Archivos |
|---|---|---|---|
| belial | rnchef | 0, 1, 2, 3, 8, 9, 10, 11, 16, 17, 18, 19, 24, 25, 26, 27 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/belial/movimientos_rnchef_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/belial/qa_rnchef.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/belial/antes_despues_rnchef.png) |
| belial | rbchef | 1, 2, 3, 9, 10, 11, 16, 17, 18, 19 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/belial/movimientos_rbchef_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/belial/qa_rbchef.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/belial/antes_despues_rbchef.png) |
| belial | rnormal | 1, 2, 3, 9, 10, 11, 17, 18, 19, 25, 26, 27 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/belial/movimientos_rnormal_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/belial/qa_rnormal.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/belial/antes_despues_rnormal.png) |
| alex | extended | 25, 26 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/alex/movimientos_extended_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/alex/qa_extended.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/alex/antes_despues_extended.png) |
| alex | rbchef | 20, 21, 22, 23, 24, 25, 26, 27 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/alex/movimientos_rbchef_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/alex/qa_rbchef.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/alex/antes_despues_rbchef.png) |
| amaro | extended | 13 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/amaro/movimientos_extended_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/amaro/qa_extended.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/amaro/antes_despues_extended.png) |
| amelia | rnormal | 24, 25, 26, 27, 28, 29, 30, 31 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/amelia/movimientos_rnormal_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/amelia/qa_rnormal.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/amelia/antes_despues_rnormal.png) |
| andres_arica | extended | 26 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/andres_arica/movimientos_extended_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/andres_arica/qa_extended.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/andres_arica/antes_despues_extended.png) |
| camilo | extended | 24, 25, 27, 28, 29, 31 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/camilo/movimientos_extended_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/camilo/qa_extended.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/camilo/antes_despues_extended.png) |
| conny | extended | 26 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/conny/movimientos_extended_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/conny/qa_extended.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/conny/antes_despues_extended.png) |
| diego_serena | rnormal | 53 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/diego_serena/movimientos_rnormal_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/diego_serena/qa_rnormal.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/diego_serena/antes_despues_rnormal.png) |
| diego_serena | extended | 26, 27, 28, 29, 59 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/diego_serena/movimientos_extended_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/diego_serena/qa_extended.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/diego_serena/antes_despues_extended.png) |
| diego_vallenar | extended | 24, 27, 28, 31 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/diego_vallenar/movimientos_extended_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/diego_vallenar/qa_extended.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/diego_vallenar/antes_despues_extended.png) |
| duvan | rbchef | 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/duvan/movimientos_rbchef_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/duvan/qa_rbchef.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/duvan/antes_despues_rbchef.png) |
| duvan | rnchef | 1, 2, 3, 17, 18, 19, 24, 25, 26, 27 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/duvan/movimientos_rnchef_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/duvan/qa_rnchef.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/duvan/antes_despues_rnchef.png) |
| erin | extended | 24, 25, 27, 28, 29, 31 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/erin/movimientos_extended_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/erin/qa_extended.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/erin/antes_despues_extended.png) |
| jorge | extended | 25, 26, 29, 30 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/jorge/movimientos_extended_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/jorge/qa_extended.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/jorge/antes_despues_extended.png) |
| lucas | rnormal | 20, 21, 22, 23, 28, 29, 30, 31, 36, 38, 39, 60, 61, 62, 63 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/lucas/movimientos_rnormal_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/lucas/qa_rnormal.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/lucas/antes_despues_rnormal.png) |
| marina | rnormal | 8, 9, 10, 11, 13, 51, 52, 54, 55 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/marina/movimientos_rnormal_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/marina/qa_rnormal.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/marina/antes_despues_rnormal.png) |
| mauricio | rnormal | 13, 36, 37, 38, 39, 57, 59 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/mauricio/movimientos_rnormal_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/mauricio/qa_rnormal.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/mauricio/antes_despues_rnormal.png) |
| mauricio | rbchef | 24, 25, 26, 27, 56 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/mauricio/movimientos_rbchef_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/mauricio/qa_rbchef.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/mauricio/antes_despues_rbchef.png) |
| mauricio | rnchef | 16, 17, 18, 19, 21, 23, 24, 25, 26, 27, 29, 31 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/mauricio/movimientos_rnchef_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/mauricio/qa_rnchef.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/mauricio/antes_despues_rnchef.png) |
| nico | rnormal | 8, 9, 10, 11, 22, 23, 24, 25, 26, 27 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/nico/movimientos_rnormal_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/nico/qa_rnormal.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/nico/antes_despues_rnormal.png) |
| nico | rbchef | 8, 9, 10, 11, 22, 23, 24, 25, 26, 27 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/nico/movimientos_rbchef_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/nico/qa_rbchef.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/nico/antes_despues_rbchef.png) |
| nico | rnchef | 8, 9, 10, 11, 22, 23, 24, 25, 26, 27 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/nico/movimientos_rnchef_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/nico/qa_rnchef.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/nico/antes_despues_rnchef.png) |
| rafa | extended | 24, 25, 27, 28, 29, 31 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/rafa/movimientos_extended_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/rafa/qa_extended.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/rafa/antes_despues_extended.png) |
| seba | extended | 11, 57, 58, 59 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/seba/movimientos_extended_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/seba/qa_extended.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/seba/antes_despues_extended.png) |
| sebas | rnormal | 24, 25, 26, 27, 44, 46 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/sebas/movimientos_rnormal_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/sebas/qa_rnormal.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/sebas/antes_despues_rnormal.png) |
| sebas | extended | 20, 22, 23, 24, 26, 27, 28, 29, 30, 31 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/sebas/movimientos_extended_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/sebas/qa_extended.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/sebas/antes_despues_extended.png) |
| sebas | rbchef | 24, 25, 26, 27, 44, 46 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/sebas/movimientos_rbchef_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/sebas/qa_rbchef.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/sebas/antes_despues_rbchef.png) |
| sebas | rnchef | 24, 25, 26, 27, 44, 46 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/sebas/movimientos_rnchef_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/sebas/qa_rnchef.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/sebas/antes_despues_rnchef.png) |
| sofia | rnormal | 0, 1, 2, 3 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/sofia/movimientos_rnormal_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/sofia/qa_rnormal.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/sofia/antes_despues_rnormal.png) |
| tomas | rnormal | 24, 25, 26, 27, 28, 29, 30, 31, 59 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/tomas/movimientos_rnormal_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/tomas/qa_rnormal.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/tomas/antes_despues_rnormal.png) |
| tori | rnormal | 8, 9, 10, 11, 16, 17, 18, 19, 24, 25, 26, 27 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/tori/movimientos_rnormal_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/tori/qa_rnormal.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/tori/antes_despues_rnormal.png) |
| tori | rbchef | 8, 9, 10, 11, 16, 17, 18, 19, 24, 25, 26, 27 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/tori/movimientos_rbchef_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/tori/qa_rbchef.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/tori/antes_despues_rbchef.png) |
| tori | rnchef | 8, 9, 10, 11, 16, 17, 18, 19, 24, 25, 26, 27 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/tori/movimientos_rnchef_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/tori/qa_rnchef.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/tori/antes_despues_rnchef.png) |
| zack | extended | 24, 25, 26, 27, 28, 29, 30, 31 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/zack/movimientos_extended_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/zack/qa_extended.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/zack/antes_despues_extended.png) |
| alex | rnchef | 25, 26, 27 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/alex/movimientos_rnchef_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/alex/qa_rnchef.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/alex/antes_despues_rnchef.png) |
| amaro | rnormal | 1, 2, 3, 9, 10, 11, 17, 18, 19 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/amaro/movimientos_rnormal_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/amaro/qa_rnormal.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/amaro/antes_despues_rnormal.png) |
| benja_bacaba | rnchef | 8, 9, 10, 11 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/benja_bacaba/movimientos_rnchef_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/benja_bacaba/qa_rnchef.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/benja_bacaba/antes_despues_rnchef.png) |
| carlos | rnormal | 24, 25, 26, 27 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/carlos/movimientos_rnormal_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/carlos/qa_rnormal.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/carlos/antes_despues_rnormal.png) |
| dafne | rnchef | 24, 25, 26, 27 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/dafne/movimientos_rnchef_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/dafne/qa_rnchef.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/dafne/antes_despues_rnchef.png) |
| dana | rnormal | 25, 26, 27 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/dana/movimientos_rnormal_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/dana/qa_rnormal.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/dana/antes_despues_rnormal.png) |
| diego_vallenar | rnchef | 16, 17, 18, 19, 24, 25, 26, 27 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/diego_vallenar/movimientos_rnchef_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/diego_vallenar/qa_rnchef.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/diego_vallenar/antes_despues_rnchef.png) |
| duvan | rnormal | 17, 18, 19 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/duvan/movimientos_rnormal_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/duvan/qa_rnormal.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/duvan/antes_despues_rnormal.png) |
| erin | rnchef | 8, 9, 10, 11 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/erin/movimientos_rnchef_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/erin/qa_rnchef.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/erin/antes_despues_rnchef.png) |
| erin | rbchef | 8, 9, 10, 11 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/erin/movimientos_rbchef_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/erin/qa_rbchef.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/erin/antes_despues_rbchef.png) |
| erin | rnormal | 8, 9, 10, 11 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/erin/movimientos_rnormal_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/erin/qa_rnormal.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/erin/antes_despues_rnormal.png) |
| jorge | rnchef | 24, 25, 26, 27 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/jorge/movimientos_rnchef_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/jorge/qa_rnchef.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/jorge/antes_despues_rnchef.png) |
| juan | rbchef | 25, 26, 27 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/juan/movimientos_rbchef_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/juan/qa_rbchef.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/juan/antes_despues_rbchef.png) |
| juan | rnormal | 24, 25, 26, 27 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/juan/movimientos_rnormal_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/juan/qa_rnormal.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/juan/antes_despues_rnormal.png) |
| nikol | rnchef | 17, 18, 19, 24, 25, 26, 27 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/nikol/movimientos_rnchef_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/nikol/qa_rnchef.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/nikol/antes_despues_rnchef.png) |
| nikol | rbchef | 17, 18, 19, 24, 25, 26, 27 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/nikol/movimientos_rbchef_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/nikol/qa_rbchef.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/nikol/antes_despues_rbchef.png) |
| nikol | rnormal | 17, 18, 19, 24, 25, 26, 27 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/nikol/movimientos_rnormal_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/nikol/qa_rnormal.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/nikol/antes_despues_rnormal.png) |
| zack | rbchef | 25, 26, 27 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/zack/movimientos_rbchef_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/zack/qa_rbchef.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/zack/antes_despues_rbchef.png) |
| zack | rnormal | 24, 25, 26, 27 | [PNG](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/zack/movimientos_rnormal_reconstructed.png) ? [QA](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/zack/qa_rnormal.png) ? [A/B](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix2/zack/antes_despues_rnormal.png) |
