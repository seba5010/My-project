# Auditoría de fotogramas · 17 de diciembre de 2026

**Entregada para revisión.** 36 personajes, 123 hojas y 7.872 celdas. Revisar primero los perfiles invertidos de Lucas, Tomás y Sebas, la ropa de chef de Mauricio y los cortes de Elena, Marina y Sofía.

## Alcance y lectura

Se cotejaron las 64 referencias normales por personaje con GUID e identificadores de CharacterSO. Se incluyeron las dos variantes de chef y Extended de 29 personajes. Los clips .anim referencian 35 hojas normales y las 87 adicionales. Se excluyeron las versiones normalized y siete duplicados con nombre propio sin vínculo normal. Cada .meta reconstruido confirmó de forma independiente 4 × 16 celdas de 128 × 128. Índices desde cero, de izquierda a derecha y de arriba abajo.

La línea roja de 1 px está detrás del personaje en Y=121. Marco rojo indica defecto visual, ámbar indica señal por revisar. La revisión visual combinó mosaicos reducidos con ampliaciones selectivas. Falta la aprobación humana de las tiras. Sin prueba en Unity.

No hubo celdas vacías, casi vacías (menos del 25 % de la mediana de su hoja) ni píxeles en el borde físico. Sí hay recortes ya incorporados al dibujo. Con alfa positivo, 7.640 bases llegan a Y=121 y 232 corresponden al vuelo de Extended en Y=111 o 99. La transparencia residual puede ocultar pies flotantes. No confirmé sustituciones de personaje ni cambios bruscos de ropa dentro de una misma acción. El muestreo no descarta defectos finos.

**Nico 9 y Mario 14.** En las tres hojas de pie, Nico pasa de Y=20 a 17 en la coronilla sólida y Mario de 20 a 21. Con alfa positivo sus coronillas permanecen en 16 y 20 respectivamente. Mario 14 no supera el umbral de 2 px. Ambos conservan la espalda y el vestuario. En Extended están sentándose de perfil y el descenso es coherente con la acción.

## Evidencia por personaje

| Personaje | Hojas | Celdas en rojo | Candidatos y comparativas |
|---|---|---:|---|
| [alex](alex.png) | [ 4 ](tiras/qa_strip_alex.png) | 10 | [extended](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix/alex/extended_comparativa.svg) · [rbchef](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix/alex/rbchef_comparativa.svg) |
| [amaro](amaro.png) | [ 4 ](tiras/qa_strip_amaro.png) | 1 | [extended](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix/amaro/extended_comparativa.svg) |
| [amelia](amelia.png) | [ 1 ](tiras/qa_strip_amelia.png) | 5 | — |
| [andrea](andrea.png) | [ 4 ](tiras/qa_strip_andrea.png) | 0 | — |
| [andres_arica](andres_arica.png) | [ 4 ](tiras/qa_strip_andres_arica.png) | 1 | [extended](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix/andres_arica/extended_comparativa.svg) |
| [bastian](bastian.png) | [ 4 ](tiras/qa_strip_bastian.png) | 0 | — |
| [belial](belial.png) | [ 4 ](tiras/qa_strip_belial.png) | 0 | — |
| [benja_bacaba](benja_bacaba.png) | [ 4 ](tiras/qa_strip_benja_bacaba.png) | 0 | — |
| [bruno](bruno.png) | [ 1 ](tiras/qa_strip_bruno.png) | 3 | — |
| [camilo](camilo.png) | [ 4 ](tiras/qa_strip_camilo.png) | 6 | [extended](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix/camilo/extended_comparativa.svg) |
| [carlos](carlos.png) | [ 4 ](tiras/qa_strip_carlos.png) | 0 | — |
| [conny](conny.png) | [ 4 ](tiras/qa_strip_conny.png) | 1 | [extended](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix/conny/extended_comparativa.svg) |
| [dafne](dafne.png) | [ 4 ](tiras/qa_strip_dafne.png) | 0 | — |
| [dana](dana.png) | [ 4 ](tiras/qa_strip_dana.png) | 0 | — |
| [diego_serena](diego_serena.png) | [ 4 ](tiras/qa_strip_diego_serena.png) | 6 | [extended](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix/diego_serena/extended_comparativa.svg) |
| [diego_vallenar](diego_vallenar.png) | [ 4 ](tiras/qa_strip_diego_vallenar.png) | 4 | [extended](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix/diego_vallenar/extended_comparativa.svg) |
| [duvan](duvan.png) | [ 4 ](tiras/qa_strip_duvan.png) | 12 | [rbchef](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix/duvan/rbchef_comparativa.svg) · [rnchef](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix/duvan/rnchef_comparativa.svg) |
| [elena](elena.png) | [ 1 ](tiras/qa_strip_elena.png) | 16 | — |
| [erin](erin.png) | [ 4 ](tiras/qa_strip_erin.png) | 6 | [extended](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix/erin/extended_comparativa.svg) |
| [jorge](jorge.png) | [ 4 ](tiras/qa_strip_jorge.png) | 4 | [extended](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix/jorge/extended_comparativa.svg) |
| [juan](juan.png) | [ 4 ](tiras/qa_strip_juan.png) | 0 | — |
| [lucas](lucas.png) | [ 1 ](tiras/qa_strip_lucas.png) | 15 | [rnormal](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix/lucas/rnormal_comparativa.svg) |
| [marina](marina.png) | [ 1 ](tiras/qa_strip_marina.png) | 18 | — |
| [mario](mario.png) | [ 4 ](tiras/qa_strip_mario.png) | 0 | — |
| [maty_hermano](maty_hermano.png) | [ 4 ](tiras/qa_strip_maty_hermano.png) | 0 | — |
| [mauricio](mauricio.png) | [ 4 ](tiras/qa_strip_mauricio.png) | 20 | [rnchef](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix/mauricio/rnchef_comparativa.svg) |
| [millaray](millaray.png) | [ 4 ](tiras/qa_strip_millaray.png) | 0 | — |
| [nico](nico.png) | [ 4 ](tiras/qa_strip_nico.png) | 9 | — |
| [nikol](nikol.png) | [ 4 ](tiras/qa_strip_nikol.png) | 0 | — |
| [rafa](rafa.png) | [ 4 ](tiras/qa_strip_rafa.png) | 6 | [extended](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix/rafa/extended_comparativa.svg) |
| [seba](seba.png) | [ 4 ](tiras/qa_strip_seba.png) | 8 | [extended](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix/seba/extended_comparativa.svg) · [rbchef](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix/seba/rbchef_comparativa.svg) · [rnchef](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix/seba/rnchef_comparativa.svg) |
| [sebas](sebas.png) | [ 4 ](tiras/qa_strip_sebas.png) | 18 | [rnormal](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix/sebas/rnormal_comparativa.svg) · [extended](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix/sebas/extended_comparativa.svg) · [rbchef](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix/sebas/rbchef_comparativa.svg) · [rnchef](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix/sebas/rnchef_comparativa.svg) |
| [sofia](sofia.png) | [ 1 ](tiras/qa_strip_sofia.png) | 15 | — |
| [tomas](tomas.png) | [ 1 ](tiras/qa_strip_tomas.png) | 5 | [rnormal](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix/tomas/rnormal_comparativa.svg) |
| [tori](tori.png) | [ 4 ](tiras/qa_strip_tori.png) | 18 | — |
| [zack](zack.png) | [ 4 ](tiras/qa_strip_zack.png) | 8 | [extended](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix/zack/extended_comparativa.svg) |

**215 celdas en rojo** contando cada uniforme por separado. Los candidatos son composiciones SVG autónomas con el PNG original incrustado, para abrir en navegador. Cada comparativa tiene al lado su archivo _candidato.svg de 512 × 2048 transparente. Lucas intercambia las filas de marcha. Los demás aplican reflejo horizontal solo a perfiles concretos. Revisar accesorios asimétricos antes de aceptar. No se reconstruyeron partes ausentes ni se sustituyeron gestos frontales ambiguos.

## Criterios automáticos

[Mediciones de las 7.872 celdas](mediciones.csv). Se midió la silueta con alfa positivo y con alfa mayor que 100. La variación vertical compara fotogramas consecutivos dentro de cada fila de cuatro. Una subida tiene signo negativo. Se señalan diferencias superiores a 2 px y bases sólidas por encima de Y=119. Se conserva el dato de salto aunque se excluya del marcado de altura. Sentarse, levantar cajas, alzar brazos y los sombreros pueden cambiar el extremo superior sin fallo anatómico.

Las islas se buscan por conectividad en una máscara reducida a 32 × 32 y se cuentan píxeles con alfa mayor que 40. Incluyen destellos intencionales. Se compararon medias RGB del torso central (diferencia mayor de 45), miniaturas de cabeza (más de 30) y perfiles enfrentados con y sin reflexión. Brazos y platos alteran el color medido. Estas señales orientan la inspección y no prueban identidad. El rojo prevalece sobre el ámbar. Alta indica corte o dirección incompatible, media indica discontinuidad visible y baja indica detalle menor.

## Hallazgos visuales

| Personaje | Hoja | Fotograma (fila, columna) | Defecto | Gravedad |
|---|---|---|---|---|
| [alex](alex.png) | extended | 25 (6, 1) | Perfil derecho en secuencia izquierda | Alta |
| [alex](alex.png) | extended | 26 (6, 2) | Perfil derecho en secuencia izquierda | Alta |
| [alex](alex.png) | rbchef | 20 (5, 0) | Perfil derecho en secuencia izquierda | Alta |
| [alex](alex.png) | rbchef | 21 (5, 1) | Perfil derecho en secuencia izquierda | Alta |
| [alex](alex.png) | rbchef | 22 (5, 2) | Perfil derecho en secuencia izquierda | Alta |
| [alex](alex.png) | rbchef | 23 (5, 3) | Perfil derecho en secuencia izquierda | Alta |
| [alex](alex.png) | rbchef | 24 (6, 0) | Mira a la izquierda en reposo derecho | Alta |
| [alex](alex.png) | rbchef | 25 (6, 1) | Mira a la izquierda en reposo derecho | Alta |
| [alex](alex.png) | rbchef | 26 (6, 2) | Mira a la izquierda en reposo derecho | Alta |
| [alex](alex.png) | rbchef | 27 (6, 3) | Mira a la izquierda en reposo derecho | Alta |
| [amaro](amaro.png) | extended | 13 (3, 1) | Giro a la izquierda al sentarse hacia la derecha | Alta |
| [amelia](amelia.png) | rnormal | 27 (6, 3) | Botas suspendidas y sombrero 7 px más arriba | Media |
| [amelia](amelia.png) | rnormal | 28 (7, 0) | Sombrero cortado en horizontal | Media |
| [amelia](amelia.png) | rnormal | 29 (7, 1) | Sombrero cortado en horizontal | Media |
| [amelia](amelia.png) | rnormal | 30 (7, 2) | Sombrero cortado en horizontal | Media |
| [amelia](amelia.png) | rnormal | 31 (7, 3) | Sombrero cortado en horizontal | Media |
| [andres_arica](andres_arica.png) | extended | 26 (6, 2) | Perfil derecho en secuencia izquierda | Alta |
| [bruno](bruno.png) | rnormal | 29 (7, 1) | Cambio de escala al caminar. La coronilla sube 11 y 3 px y baja 10 px | Alta |
| [bruno](bruno.png) | rnormal | 30 (7, 2) | Cambio de escala al caminar. La coronilla sube 11 y 3 px y baja 10 px | Alta |
| [bruno](bruno.png) | rnormal | 31 (7, 3) | Cambio de escala al caminar. La coronilla sube 11 y 3 px y baja 10 px | Alta |
| [camilo](camilo.png) | extended | 24 (6, 0) | Sentidos de salto lateral invertidos | Alta |
| [camilo](camilo.png) | extended | 25 (6, 1) | Sentidos de salto lateral invertidos | Alta |
| [camilo](camilo.png) | extended | 27 (6, 3) | Sentidos de salto lateral invertidos | Alta |
| [camilo](camilo.png) | extended | 28 (7, 0) | Sentidos de salto lateral invertidos | Alta |
| [camilo](camilo.png) | extended | 29 (7, 1) | Sentidos de salto lateral invertidos | Alta |
| [camilo](camilo.png) | extended | 31 (7, 3) | Sentidos de salto lateral invertidos | Alta |
| [conny](conny.png) | extended | 26 (6, 2) | Perfil derecho en secuencia izquierda | Alta |
| [diego_serena](diego_serena.png) | rnormal | 53 (13, 1) | Trazo horizontal separado sobre la cabeza | Baja |
| [diego_serena](diego_serena.png) | extended | 26 (6, 2) | Perfil derecho en secuencia izquierda | Alta |
| [diego_serena](diego_serena.png) | extended | 27 (6, 3) | Perfil derecho en secuencia izquierda | Alta |
| [diego_serena](diego_serena.png) | extended | 28 (7, 0) | Salto derecho empieza de perfil izquierdo y pasa a frontal | Alta |
| [diego_serena](diego_serena.png) | extended | 29 (7, 1) | Salto derecho empieza de perfil izquierdo y pasa a frontal | Alta |
| [diego_serena](diego_serena.png) | extended | 59 (14, 3) | Perfil derecho en secuencia izquierda | Alta |
| [diego_vallenar](diego_vallenar.png) | extended | 24 (6, 0) | Perfil derecho en secuencia izquierda | Alta |
| [diego_vallenar](diego_vallenar.png) | extended | 27 (6, 3) | Perfil derecho en secuencia izquierda | Alta |
| [diego_vallenar](diego_vallenar.png) | extended | 28 (7, 0) | Perfil izquierdo en salto derecho | Alta |
| [diego_vallenar](diego_vallenar.png) | extended | 31 (7, 3) | Perfil izquierdo en salto derecho | Alta |
| [duvan](duvan.png) | rbchef | 20 (5, 0) | Perfil derecho en secuencia izquierda | Alta |
| [duvan](duvan.png) | rbchef | 21 (5, 1) | Perfil derecho en secuencia izquierda | Alta |
| [duvan](duvan.png) | rbchef | 22 (5, 2) | Perfil derecho en secuencia izquierda | Alta |
| [duvan](duvan.png) | rbchef | 23 (5, 3) | Perfil derecho en secuencia izquierda | Alta |
| [duvan](duvan.png) | rbchef | 24 (6, 0) | Mira a la izquierda en reposo derecho | Alta |
| [duvan](duvan.png) | rbchef | 25 (6, 1) | Mira a la izquierda en reposo derecho | Alta |
| [duvan](duvan.png) | rbchef | 26 (6, 2) | Mira a la izquierda en reposo derecho | Alta |
| [duvan](duvan.png) | rbchef | 27 (6, 3) | Mira a la izquierda en reposo derecho | Alta |
| [duvan](duvan.png) | rnchef | 24 (6, 0) | Mira a la izquierda en reposo derecho | Alta |
| [duvan](duvan.png) | rnchef | 25 (6, 1) | Mira a la izquierda en reposo derecho | Alta |
| [duvan](duvan.png) | rnchef | 26 (6, 2) | Mira a la izquierda en reposo derecho | Alta |
| [duvan](duvan.png) | rnchef | 27 (6, 3) | Mira a la izquierda en reposo derecho | Alta |
| [elena](elena.png) | rnormal | 20 (5, 0) | Corte horizontal de pelo, gorro o corona en el perfil. Muy visible al avanzar a la derecha | Alta |
| [elena](elena.png) | rnormal | 21 (5, 1) | Corte horizontal de pelo, gorro o corona en el perfil. Muy visible al avanzar a la derecha | Alta |
| [elena](elena.png) | rnormal | 22 (5, 2) | Corte horizontal de pelo, gorro o corona en el perfil. Muy visible al avanzar a la derecha | Alta |
| [elena](elena.png) | rnormal | 23 (5, 3) | Corte horizontal de pelo, gorro o corona en el perfil. Muy visible al avanzar a la derecha | Alta |
| [elena](elena.png) | rnormal | 24 (6, 0) | Corte horizontal de pelo, gorro o corona en el perfil. Muy visible al avanzar a la derecha | Alta |
| [elena](elena.png) | rnormal | 25 (6, 1) | Corte horizontal de pelo, gorro o corona en el perfil. Muy visible al avanzar a la derecha | Alta |
| [elena](elena.png) | rnormal | 26 (6, 2) | Corte horizontal de pelo, gorro o corona en el perfil. Muy visible al avanzar a la derecha | Alta |
| [elena](elena.png) | rnormal | 27 (6, 3) | Corte horizontal de pelo, gorro o corona en el perfil. Muy visible al avanzar a la derecha | Alta |
| [elena](elena.png) | rnormal | 28 (7, 0) | Corte horizontal de pelo, gorro o corona en el perfil. Muy visible al avanzar a la derecha | Alta |
| [elena](elena.png) | rnormal | 29 (7, 1) | Corte horizontal de pelo, gorro o corona en el perfil. Muy visible al avanzar a la derecha | Alta |
| [elena](elena.png) | rnormal | 30 (7, 2) | Corte horizontal de pelo, gorro o corona en el perfil. Muy visible al avanzar a la derecha | Alta |
| [elena](elena.png) | rnormal | 31 (7, 3) | Corte horizontal de pelo, gorro o corona en el perfil. Muy visible al avanzar a la derecha | Alta |
| [elena](elena.png) | rnormal | 60 (15, 0) | Recorte superior del cabello y manos en la celebración | Alta |
| [elena](elena.png) | rnormal | 61 (15, 1) | Recorte superior del cabello y manos en la celebración | Alta |
| [elena](elena.png) | rnormal | 62 (15, 2) | Recorte superior del cabello y manos en la celebración | Alta |
| [elena](elena.png) | rnormal | 63 (15, 3) | Recorte superior del cabello y manos en la celebración | Alta |
| [erin](erin.png) | extended | 24 (6, 0) | Sentidos de salto lateral invertidos | Alta |
| [erin](erin.png) | extended | 25 (6, 1) | Sentidos de salto lateral invertidos | Alta |
| [erin](erin.png) | extended | 27 (6, 3) | Sentidos de salto lateral invertidos | Alta |
| [erin](erin.png) | extended | 28 (7, 0) | Sentidos de salto lateral invertidos | Alta |
| [erin](erin.png) | extended | 29 (7, 1) | Sentidos de salto lateral invertidos | Alta |
| [erin](erin.png) | extended | 31 (7, 3) | Sentidos de salto lateral invertidos | Alta |
| [jorge](jorge.png) | extended | 25 (6, 1) | Perfil derecho en secuencia izquierda | Alta |
| [jorge](jorge.png) | extended | 26 (6, 2) | Perfil derecho en secuencia izquierda | Alta |
| [jorge](jorge.png) | extended | 29 (7, 1) | Giro a la izquierda en salto derecho | Alta |
| [jorge](jorge.png) | extended | 30 (7, 2) | Giro a la izquierda en salto derecho | Alta |
| [lucas](lucas.png) | rnormal | 20 (5, 0) | Marchas izquierda y derecha intercambiadas | Alta |
| [lucas](lucas.png) | rnormal | 21 (5, 1) | Marchas izquierda y derecha intercambiadas | Alta |
| [lucas](lucas.png) | rnormal | 22 (5, 2) | Marchas izquierda y derecha intercambiadas | Alta |
| [lucas](lucas.png) | rnormal | 23 (5, 3) | Marchas izquierda y derecha intercambiadas | Alta |
| [lucas](lucas.png) | rnormal | 28 (7, 0) | Marchas izquierda y derecha intercambiadas | Alta |
| [lucas](lucas.png) | rnormal | 29 (7, 1) | Marchas izquierda y derecha intercambiadas | Alta |
| [lucas](lucas.png) | rnormal | 30 (7, 2) | Marchas izquierda y derecha intercambiadas | Alta |
| [lucas](lucas.png) | rnormal | 31 (7, 3) | Marchas izquierda y derecha intercambiadas | Alta |
| [lucas](lucas.png) | rnormal | 36 (9, 0) | Apoyo sólido 6 px por encima del piso | Media |
| [lucas](lucas.png) | rnormal | 38 (9, 2) | Apoyo sólido 6 px por encima del piso | Media |
| [lucas](lucas.png) | rnormal | 39 (9, 3) | Apoyo sólido 6 px por encima del piso | Media |
| [lucas](lucas.png) | rnormal | 60 (15, 0) | Pelo cortado en la celebración | Alta |
| [lucas](lucas.png) | rnormal | 61 (15, 1) | Pelo cortado en la celebración | Alta |
| [lucas](lucas.png) | rnormal | 62 (15, 2) | Pelo cortado en la celebración | Alta |
| [lucas](lucas.png) | rnormal | 63 (15, 3) | Pelo cortado en la celebración | Alta |
| [marina](marina.png) | rnormal | 11 (2, 3) | Suelas o base de la caja por encima del piso. Restos tenues debajo | Media |
| [marina](marina.png) | rnormal | 13 (3, 1) | Suelas o base de la caja por encima del piso. Restos tenues debajo | Media |
| [marina](marina.png) | rnormal | 20 (5, 0) | Corte horizontal de pelo, gorro o corona en el perfil. Muy visible al avanzar a la derecha | Alta |
| [marina](marina.png) | rnormal | 21 (5, 1) | Corte horizontal de pelo, gorro o corona en el perfil. Muy visible al avanzar a la derecha | Alta |
| [marina](marina.png) | rnormal | 22 (5, 2) | Corte horizontal de pelo, gorro o corona en el perfil. Muy visible al avanzar a la derecha | Alta |
| [marina](marina.png) | rnormal | 23 (5, 3) | Corte horizontal de pelo, gorro o corona en el perfil. Muy visible al avanzar a la derecha | Alta |
| [marina](marina.png) | rnormal | 24 (6, 0) | Corte horizontal de pelo, gorro o corona en el perfil. Muy visible al avanzar a la derecha | Alta |
| [marina](marina.png) | rnormal | 25 (6, 1) | Corte horizontal de pelo, gorro o corona en el perfil. Muy visible al avanzar a la derecha | Alta |
| [marina](marina.png) | rnormal | 26 (6, 2) | Corte horizontal de pelo, gorro o corona en el perfil. Muy visible al avanzar a la derecha | Alta |
| [marina](marina.png) | rnormal | 27 (6, 3) | Corte horizontal de pelo, gorro o corona en el perfil. Muy visible al avanzar a la derecha | Alta |
| [marina](marina.png) | rnormal | 28 (7, 0) | Corte horizontal de pelo, gorro o corona en el perfil. Muy visible al avanzar a la derecha | Alta |
| [marina](marina.png) | rnormal | 29 (7, 1) | Corte horizontal de pelo, gorro o corona en el perfil. Muy visible al avanzar a la derecha | Alta |
| [marina](marina.png) | rnormal | 30 (7, 2) | Corte horizontal de pelo, gorro o corona en el perfil. Muy visible al avanzar a la derecha | Alta |
| [marina](marina.png) | rnormal | 31 (7, 3) | Corte horizontal de pelo, gorro o corona en el perfil. Muy visible al avanzar a la derecha | Alta |
| [marina](marina.png) | rnormal | 51 (12, 3) | Suelas o base de la caja por encima del piso. Restos tenues debajo | Media |
| [marina](marina.png) | rnormal | 52 (13, 0) | Suelas o base de la caja por encima del piso. Restos tenues debajo | Media |
| [marina](marina.png) | rnormal | 54 (13, 2) | Suelas o base de la caja por encima del piso. Restos tenues debajo | Media |
| [marina](marina.png) | rnormal | 55 (13, 3) | Suelas o base de la caja por encima del piso. Restos tenues debajo | Media |
| [mario](mario.png) | rnormal | 14 (3, 2) | Apoyo sólido a Y=120. Diferencia de 1 px con el apoyo vecino, sin corte visible | Observación |
| [mario](mario.png) | rbchef | 14 (3, 2) | Apoyo sólido a Y=120. Diferencia de 1 px con el apoyo vecino, sin corte visible | Observación |
| [mario](mario.png) | rnchef | 14 (3, 2) | Apoyo sólido a Y=120. Diferencia de 1 px con el apoyo vecino, sin corte visible | Observación |
| [mauricio](mauricio.png) | rnormal | 13 (3, 1) | Suela suspendida y pelo recortado | Media |
| [mauricio](mauricio.png) | rnormal | 28 (7, 0) | Coronilla recortada y plana | Alta |
| [mauricio](mauricio.png) | rnormal | 29 (7, 1) | Coronilla recortada y plana | Alta |
| [mauricio](mauricio.png) | rnormal | 30 (7, 2) | Coronilla recortada y plana | Alta |
| [mauricio](mauricio.png) | rnormal | 31 (7, 3) | Coronilla recortada y plana | Alta |
| [mauricio](mauricio.png) | rnormal | 36 (9, 0) | Coronilla recortada y plana | Alta |
| [mauricio](mauricio.png) | rnormal | 37 (9, 1) | Coronilla recortada y plana | Alta |
| [mauricio](mauricio.png) | rnormal | 38 (9, 2) | Coronilla recortada y plana | Alta |
| [mauricio](mauricio.png) | rnormal | 39 (9, 3) | Coronilla recortada y plana | Alta |
| [mauricio](mauricio.png) | rnormal | 57 (14, 1) | Apoyo elevado al servir | Media |
| [mauricio](mauricio.png) | rnormal | 59 (14, 3) | Apoyo elevado al servir | Media |
| [mauricio](mauricio.png) | rbchef | 56 (14, 0) | Plato a la altura del cuello y cuerpo superpuesto | Alta |
| [mauricio](mauricio.png) | rnchef | 17 (4, 1) | Perfil derecho en secuencia izquierda | Alta |
| [mauricio](mauricio.png) | rnchef | 19 (4, 3) | Perfil derecho en secuencia izquierda | Alta |
| [mauricio](mauricio.png) | rnchef | 21 (5, 1) | Perfil derecho en secuencia izquierda | Alta |
| [mauricio](mauricio.png) | rnchef | 23 (5, 3) | Perfil derecho en secuencia izquierda | Alta |
| [mauricio](mauricio.png) | rnchef | 25 (6, 1) | Perfil izquierdo intercalado en secuencia derecha | Alta |
| [mauricio](mauricio.png) | rnchef | 27 (6, 3) | Perfil izquierdo intercalado en secuencia derecha | Alta |
| [mauricio](mauricio.png) | rnchef | 29 (7, 1) | Perfil izquierdo intercalado en secuencia derecha | Alta |
| [mauricio](mauricio.png) | rnchef | 31 (7, 3) | Perfil izquierdo intercalado en secuencia derecha | Alta |
| [nico](nico.png) | rnormal | 9 (2, 1) | Coronilla sólida sube 3 px y la suela queda 2 px sobre la guía. Misma identidad y dirección | Baja |
| [nico](nico.png) | rnormal | 22 (5, 2) | Cambio de altura al caminar de perfil. Revisar escala de la zancada | Media |
| [nico](nico.png) | rnormal | 23 (5, 3) | Cambio de altura al caminar de perfil. Revisar escala de la zancada | Media |
| [nico](nico.png) | rbchef | 9 (2, 1) | Coronilla sólida sube 3 px y la suela queda 2 px sobre la guía. Misma identidad y dirección | Baja |
| [nico](nico.png) | rbchef | 22 (5, 2) | Cambio de altura al caminar de perfil. Revisar escala de la zancada | Media |
| [nico](nico.png) | rbchef | 23 (5, 3) | Cambio de altura al caminar de perfil. Revisar escala de la zancada | Media |
| [nico](nico.png) | rnchef | 9 (2, 1) | Coronilla sólida sube 3 px y la suela queda 2 px sobre la guía. Misma identidad y dirección | Baja |
| [nico](nico.png) | rnchef | 22 (5, 2) | Cambio de altura al caminar de perfil. Revisar escala de la zancada | Media |
| [nico](nico.png) | rnchef | 23 (5, 3) | Cambio de altura al caminar de perfil. Revisar escala de la zancada | Media |
| [rafa](rafa.png) | extended | 24 (6, 0) | Sentidos de salto lateral invertidos | Alta |
| [rafa](rafa.png) | extended | 25 (6, 1) | Sentidos de salto lateral invertidos | Alta |
| [rafa](rafa.png) | extended | 27 (6, 3) | Sentidos de salto lateral invertidos | Alta |
| [rafa](rafa.png) | extended | 28 (7, 0) | Sentidos de salto lateral invertidos | Alta |
| [rafa](rafa.png) | extended | 29 (7, 1) | Sentidos de salto lateral invertidos | Alta |
| [rafa](rafa.png) | extended | 31 (7, 3) | Sentidos de salto lateral invertidos | Alta |
| [seba](seba.png) | extended | 11 (2, 3) | Perfil derecho en secuencia izquierda | Alta |
| [seba](seba.png) | extended | 57 (14, 1) | Perfil derecho en secuencia izquierda | Alta |
| [seba](seba.png) | extended | 58 (14, 2) | Gesto hacia la derecha en conversación izquierda | Media |
| [seba](seba.png) | extended | 59 (14, 3) | Perfil derecho en secuencia izquierda | Alta |
| [seba](seba.png) | rbchef | 19 (4, 3) | Perfil derecho en secuencia izquierda | Alta |
| [seba](seba.png) | rbchef | 23 (5, 3) | Perfil derecho en secuencia izquierda | Alta |
| [seba](seba.png) | rnchef | 19 (4, 3) | Perfil derecho en secuencia izquierda | Alta |
| [seba](seba.png) | rnchef | 23 (5, 3) | Perfil derecho en secuencia izquierda | Alta |
| [sebas](sebas.png) | rnormal | 44 (11, 0) | Cocina a la izquierda entre poses derechas | Alta |
| [sebas](sebas.png) | rnormal | 46 (11, 2) | Cocina a la izquierda entre poses derechas | Alta |
| [sebas](sebas.png) | extended | 20 (5, 0) | Alterna perfil y espalda durante el salto hacia arriba | Alta |
| [sebas](sebas.png) | extended | 22 (5, 2) | Alterna perfil y espalda durante el salto hacia arriba | Alta |
| [sebas](sebas.png) | extended | 23 (5, 3) | Alterna perfil y espalda durante el salto hacia arriba | Alta |
| [sebas](sebas.png) | extended | 24 (6, 0) | Perfil derecho en secuencia izquierda | Alta |
| [sebas](sebas.png) | extended | 26 (6, 2) | Perfil derecho en secuencia izquierda | Alta |
| [sebas](sebas.png) | extended | 27 (6, 3) | Perfil derecho en secuencia izquierda | Alta |
| [sebas](sebas.png) | extended | 28 (7, 0) | Salto frontal en la fila derecha | Alta |
| [sebas](sebas.png) | extended | 29 (7, 1) | Salto frontal en la fila derecha | Alta |
| [sebas](sebas.png) | extended | 30 (7, 2) | Salto frontal en la fila derecha | Alta |
| [sebas](sebas.png) | extended | 31 (7, 3) | Salto frontal en la fila derecha | Alta |
| [sebas](sebas.png) | extended | 57 (14, 1) | Perfil derecho en secuencia izquierda | Alta |
| [sebas](sebas.png) | extended | 59 (14, 3) | Perfil derecho en secuencia izquierda | Alta |
| [sebas](sebas.png) | rbchef | 44 (11, 0) | Cocina a la izquierda entre poses derechas | Alta |
| [sebas](sebas.png) | rbchef | 46 (11, 2) | Cocina a la izquierda entre poses derechas | Alta |
| [sebas](sebas.png) | rnchef | 44 (11, 0) | Cocina a la izquierda entre poses derechas | Alta |
| [sebas](sebas.png) | rnchef | 46 (11, 2) | Cocina a la izquierda entre poses derechas | Alta |
| [sofia](sofia.png) | rnormal | 16 (4, 0) | Fragmento de otra cabeza debajo de los zapatos | Alta |
| [sofia](sofia.png) | rnormal | 17 (4, 1) | Cambio vertical de 11 px en reposo junto al recorte de la corona | Media |
| [sofia](sofia.png) | rnormal | 18 (4, 2) | Cambio vertical de 11 px en reposo junto al recorte de la corona | Media |
| [sofia](sofia.png) | rnormal | 20 (5, 0) | Corte horizontal de pelo, gorro o corona en el perfil. Muy visible al avanzar a la derecha | Alta |
| [sofia](sofia.png) | rnormal | 21 (5, 1) | Corte horizontal de pelo, gorro o corona en el perfil. Muy visible al avanzar a la derecha | Alta |
| [sofia](sofia.png) | rnormal | 22 (5, 2) | Corte horizontal de pelo, gorro o corona en el perfil. Muy visible al avanzar a la derecha | Alta |
| [sofia](sofia.png) | rnormal | 23 (5, 3) | Corte horizontal de pelo, gorro o corona en el perfil. Muy visible al avanzar a la derecha | Alta |
| [sofia](sofia.png) | rnormal | 24 (6, 0) | Corte horizontal de pelo, gorro o corona en el perfil. Muy visible al avanzar a la derecha | Alta |
| [sofia](sofia.png) | rnormal | 25 (6, 1) | Corte horizontal de pelo, gorro o corona en el perfil. Muy visible al avanzar a la derecha | Alta |
| [sofia](sofia.png) | rnormal | 26 (6, 2) | Corte horizontal de pelo, gorro o corona en el perfil. Muy visible al avanzar a la derecha | Alta |
| [sofia](sofia.png) | rnormal | 27 (6, 3) | Corte horizontal de pelo, gorro o corona en el perfil. Muy visible al avanzar a la derecha | Alta |
| [sofia](sofia.png) | rnormal | 28 (7, 0) | Corte horizontal de pelo, gorro o corona en el perfil. Muy visible al avanzar a la derecha | Alta |
| [sofia](sofia.png) | rnormal | 29 (7, 1) | Corte horizontal de pelo, gorro o corona en el perfil. Muy visible al avanzar a la derecha | Alta |
| [sofia](sofia.png) | rnormal | 30 (7, 2) | Corte horizontal de pelo, gorro o corona en el perfil. Muy visible al avanzar a la derecha | Alta |
| [sofia](sofia.png) | rnormal | 31 (7, 3) | Corte horizontal de pelo, gorro o corona en el perfil. Muy visible al avanzar a la derecha | Alta |
| [tomas](tomas.png) | rnormal | 28 (7, 0) | Camina a la izquierda en la marcha derecha | Alta |
| [tomas](tomas.png) | rnormal | 29 (7, 1) | Camina a la izquierda en la marcha derecha | Alta |
| [tomas](tomas.png) | rnormal | 30 (7, 2) | Camina a la izquierda en la marcha derecha | Alta |
| [tomas](tomas.png) | rnormal | 31 (7, 3) | Camina a la izquierda en la marcha derecha | Alta |
| [tomas](tomas.png) | rnormal | 59 (14, 3) | Suelas suspendidas al servir | Media |
| [tori](tori.png) | rnormal | 9 (2, 1) | La cabeza oscila 5 px durante el paso de espalda | Media |
| [tori](tori.png) | rnormal | 10 (2, 2) | La cabeza oscila 5 px durante el paso de espalda | Media |
| [tori](tori.png) | rnormal | 11 (2, 3) | La cabeza oscila 5 px durante el paso de espalda | Media |
| [tori](tori.png) | rnormal | 24 (6, 0) | Restos finos sobre la gorra | Baja |
| [tori](tori.png) | rnormal | 26 (6, 2) | Restos finos sobre la gorra | Baja |
| [tori](tori.png) | rnormal | 27 (6, 3) | Restos finos sobre la gorra | Baja |
| [tori](tori.png) | rbchef | 9 (2, 1) | La cabeza oscila 5 px durante el paso de espalda | Media |
| [tori](tori.png) | rbchef | 10 (2, 2) | La cabeza oscila 5 px durante el paso de espalda | Media |
| [tori](tori.png) | rbchef | 11 (2, 3) | La cabeza oscila 5 px durante el paso de espalda | Media |
| [tori](tori.png) | rbchef | 24 (6, 0) | Restos finos sobre la gorra | Baja |
| [tori](tori.png) | rbchef | 26 (6, 2) | Restos finos sobre la gorra | Baja |
| [tori](tori.png) | rbchef | 27 (6, 3) | Restos finos sobre la gorra | Baja |
| [tori](tori.png) | rnchef | 9 (2, 1) | La cabeza oscila 5 px durante el paso de espalda | Media |
| [tori](tori.png) | rnchef | 10 (2, 2) | La cabeza oscila 5 px durante el paso de espalda | Media |
| [tori](tori.png) | rnchef | 11 (2, 3) | La cabeza oscila 5 px durante el paso de espalda | Media |
| [tori](tori.png) | rnchef | 24 (6, 0) | Restos finos sobre la gorra | Baja |
| [tori](tori.png) | rnchef | 26 (6, 2) | Restos finos sobre la gorra | Baja |
| [tori](tori.png) | rnchef | 27 (6, 3) | Restos finos sobre la gorra | Baja |
| [zack](zack.png) | extended | 24 (6, 0) | Perfil derecho en secuencia izquierda | Alta |
| [zack](zack.png) | extended | 25 (6, 1) | Perfil derecho en secuencia izquierda | Alta |
| [zack](zack.png) | extended | 26 (6, 2) | Perfil derecho en secuencia izquierda | Alta |
| [zack](zack.png) | extended | 27 (6, 3) | Perfil derecho en secuencia izquierda | Alta |
| [zack](zack.png) | extended | 28 (7, 0) | Salto frontal en la fila derecha | Alta |
| [zack](zack.png) | extended | 29 (7, 1) | Salto frontal en la fila derecha | Alta |
| [zack](zack.png) | extended | 30 (7, 2) | Salto frontal en la fila derecha | Alta |
| [zack](zack.png) | extended | 31 (7, 3) | Salto frontal en la fila derecha | Alta |
