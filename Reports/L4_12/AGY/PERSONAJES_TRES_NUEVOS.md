# Valentín, Luife y María · Candidatos V2

23 de diciembre de 2026 · Pendientes de aprobación visual

[Lámina para revisión](lamina_tres_nuevos.png) · [Escala a 128 px](tres_escala.png) · [Carpetas de candidatos](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/Personajes_Nuevos/)

## Entrega

Cada carpeta contiene siete PNG RGBA. Los tres retratos de cuerpo completo de 1024 × 1536 con margen vertical de 60 px sirven también como referencias grandes. Siguen el nombre del personaje con los sufijos rnormal, rbchef y rnchef. Las tres hojas movimientos_ usan esos mismos sufijos. Extended/movimientos_extended_reconstructed.png contiene las cuatro acciones en ropa normal, como en Gabriel y Luis.

Verifiqué las 21 copias byte a byte en las carpetas generado de _Drop_Archive/personajes nuevos. La copia negra de Luife se llama luife_rnchef_codex.png. Su retrato se recortó y centró a partir del original de Antigravity, que conserva el peinado, los lentes rectangulares y los audífonos. El original quedó intacto. Conservé el ribete claro de esa referencia y usé rojo en las poses de chef negro.

Recorté los originales de calle sin fondo ni sombra. Generé las otras referencias de uniforme y las poses por vestuario, separé las figuras por columna y ajusté las fases a partir de poses clave. Los retratos nuevos de chef se ampliaron desde las ilustraciones de conjunto. En Valentín destacan el delantal de mezclilla, el reloj y el colgante. En Luife, la gráfica amarilla y gris y los shorts cargo. En María, el pelo largo, los lentes redondos, la pulsera y el estampado. Los emblemas se simplifican a escala de juego y pueden variar entre poses.

## Control visual y dimensional

| Personaje | Tira con piso rojo | Marcha izquierda y derecha | Comparación con Mario, Conny y Gabriel |
| --- | --- | --- | --- |
| valentin | [256 celdas](../../../Temp/QA_V2/valentin/qa_strip_valentin.png) | [24 poses](../../../Temp/QA_V2/valentin/caminata_128.png) | [Tres vestuarios](../../../Temp/QA_V2/valentin/comparativa_conny_valentin.png) |
| luife | [256 celdas](../../../Temp/QA_V2/luife/qa_strip_luife.png) | [24 poses](../../../Temp/QA_V2/luife/caminata_128.png) | [Tres vestuarios](../../../Temp/QA_V2/luife/comparativa_conny_luife.png) |
| maria | [256 celdas](../../../Temp/QA_V2/maria/qa_strip_maria.png) | [24 poses](../../../Temp/QA_V2/maria/caminata_128.png) | [Tres vestuarios](../../../Temp/QA_V2/maria/comparativa_conny_maria.png) |

Las tiras y comparativas tienen copia en generado. El orden de la tira es calle, negro, blanco y Extended. La comparativa repite Mario, Conny, Gabriel y candidato por vestuario.

- Las 576 figuras principales miden 111 px con alfa superior a 50. En 682 × 2048 los centros X son 85, 256, 426 y 597. Cada banda de 128 px va de Y 9 a 119 inclusive para la figura, desde arriba. Se siguió a Gabriel. Las reconstruidas de Mario y Conny apoyan en 121 y tienen proporciones de cabeza distintas.
- Las 192 celdas Extended miden 128 × 128 en 512 × 2048. El apoyo es Y 121 salvo los saltos, con secuencia 121, 111, 99, 121. Cada personaje tiene 256 celdas distintas por contenido de píxeles.
- Revisé las tiras en conjunto y las 72 poses laterales a 128 px. Reemplacé las bandejas con restos de la caja y el paso que parecía un saludo. Los perfiles derechos son reflejos. Las dos zancadas abiertas comparten dibujo con ajustes de apoyo, amplitud y sombreado. La marcha de espalda y las acciones de espalda con objetos ocultos tienen movimiento limitado. Conviene evaluar el cambio de pierna, las manos y la continuidad del pelo en reproducción.

La revisión fue estática. No ejecuté Unity ni integré los candidatos en el juego.
