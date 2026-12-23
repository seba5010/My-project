# FRAMES_ARTE · 19 de diciembre de 2026

**Seis propuestas para revisión visual. Mantener Lucas fuera de la integración.** Las siete hojas están en [fix_1219](../FRAMES/fix_1219/) con el nombre `movimientos_rnormal_reconstructed.png` dentro de cada carpeta. Los PNG auxiliares en la raíz son diagnósticos de trabajo. Ningún archivo de Assets cambió durante esta intervención. No se ejecutó Unity.

## Lucas

La [comparación de Lucas](../FRAMES/fix_1219/lucas/qa_strip_lucas.png) muestra que en la hoja actual 20–23 miran a la izquierda y 28–31 a la derecha. La [copia con el volteo solicitado](../FRAMES/fix_1219/lucas/movimientos_rnormal_reconstructed.png) invierte exactamente los 128 píxeles de cada fila de 20–23 en X. **Ambos ciclos resultantes miran a la derecha.** Recomiendo conservar la hoja y los clips actuales de Assets.

Verifiqué los cuatro identificadores de cada clip contra el GUID `424c09fe7b7a670459e0251cd449a6c1` y los rectángulos del .meta. En `Assets/_Projet/Art/Animations/Characters/lucas/Normal`, Walk_Left usa 20–23 y Walk_Right usa 28–31. Los dos .anim preexistentes de staging intercambian esas referencias. Se conservaron intactos. La dirección efectiva en ejecución queda sin comprobar.

## Registro de cambios

Índices desde cero en orden de lectura. Cada tira compara la hoja actual de Generated con la propuesta. El encabezado verde indica una diferencia RGBA y el azul identifica una referencia sin cambios. La línea roja pasa por Y=121 detrás del personaje.

| Personaje y tira | Celdas modificadas respecto de Assets | Operación |
|---|---|---|
| [Elena](../FRAMES/fix_1219/elena/qa_strip_elena.png) | 9–14, 32–33, 35–42, 51, 55, 57, 59 | Retiré restos separados bajo las botas en 36–39 y bajé esas poses 9 px. Las demás indicadas bajaron 1 px. |
| [Marina](../FRAMES/fix_1219/marina/qa_strip_marina.png) | 0, 3–7, 15, 36–44, 46–50, 53, 56–59, 62 | Retiré restos inferiores en 48, 53 y 56–59. Bajé 40, 48 y 53 en 5, 7 y 8 px respectivamente. En 56–59 bajé 10, 10, 9 y 11 px. Las demás indicadas bajaron 1 px. |
| [Sofía](../FRAMES/fix_1219/sofia/qa_strip_sofia.png) | 5–13, 60–63 | Bajé 6 en 2 px y 8 en 3 px. Las demás indicadas bajaron 1 px. |
| [Mauricio](../FRAMES/fix_1219/mauricio/qa_strip_mauricio.png) | 58 | Bajé la pose de servicio 4 px. En 13, 57 y 59 la suela ya llegaba a la guía. |
| [Amelia](../FRAMES/fix_1219/amelia/qa_strip_amelia.png) | 8–23, 27–31 | Bajé 16 en 4 px, 22 en 3 px, 23 en 2 px y 8–15, 17–21 y 30–31 en 1 px. Recuperé únicamente el borde superior del sombrero con el perfil reflejado de 16, tres líneas en 27 y dos en 28–31. Conservé flor, cinta y cara. |
| [Bruno](../FRAMES/fix_1219/bruno/qa_strip_bruno.png) | 12–15, 21, 23, 29, 31 | Ajusté proporcionalmente la silueta por vecino más próximo, con ancho redondeado al píxel y base fija. Las 16 poses de marcha igualan la primera pose de reposo de su dirección. Frente 102 px, espalda 106 px y perfiles 100 px. |
| [Lucas](../FRAMES/fix_1219/lucas/qa_strip_lucas.png) | 20–23 | Volteo horizontal solo para revisión. Conservar 28–31 tal cual. |

## Comprobaciones y límites

- Contrasté las hojas con los respaldos de [17 de diciembre](../FRAMES/respaldo_integracion_2026-12-17/) y [18 de diciembre](../FRAMES/respaldo_integracion_2026-12-18/), y con el registro de [recuperación de perfiles](../FRAMES/HOJAS_CORTADAS.md). Los perfiles 20–31 de Elena, Marina y Sofía ya conservaban pelo, gorro y corona floral. La celda 16 de Marina y Sofía ya estaba limpia. En Mauricio, 28–31 y 36–39 ya incorporaban las reparaciones y 32–35 mostraban la coronilla redondeada. Conservé esos píxeles.
- Usé como apoyo la última fila visible con alfa de al menos 128/255 tras separar residuos bajo las suelas. Desplacé las poses completas, incluidos sus objetos, sin mover la cintura independientemente. El píxel semitransparente del borde puede extenderse bajo la guía. En Bruno medí la altura total con alfa mayor que cero.
- Reabrí las siete hojas y comparé 448 celdas. Las 94 diferencias corresponden a la tabla. Las otras 354 celdas son idénticas en RGBA. Cada hoja mantiene 512 × 2048, 4 columnas por 16 filas de 128 × 128 y canal alfa. Revisé visualmente las siete tiras. No se editaron metadatos, uniformes alternativos ni clips.
- Fuera de los defectos solicitados siguen visibles cortes superiores en Sofía de espaldas (12–15), en Elena en algunas acciones y en Mauricio al servir (57 y 59), así como restos oscuros bajo los zapatos de Mauricio en 32–35. En Amelia, 24–26 conservan el borde plano original del sombrero. La recuperación pedida empieza en 27.
