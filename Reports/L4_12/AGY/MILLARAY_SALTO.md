# Millaray · Saltos laterales

[Lámina QA a escala 1:1](../FRAMES/millaray_salto_qa.png) con ocho recortes de 128 × 128 px. La línea roja marca el piso. Filas y columnas contadas desde cero.

| Fase | Fila 6 · jump_left | Fila 7 · jump_right |
|---|---|---|
| Impulso | L00 mira a la izquierda, agachada | R00 mira a la derecha, agachada |
| Ascenso | L01 mira a la derecha en tres cuartos, con el pelo hacia la izquierda | R01 mira a la derecha, de perfil |
| Punto alto | L02 casi frontal, ligeramente hacia la derecha, ojos cerrados | R02 frontal, ojos cerrados y brazos elevados |
| Aterrizaje | L03 mira a la izquierda, agachada | R03 mira a la derecha, agachada |

La segunda pose izquierda, L01 (`frames[25]`, fileID `6477296813707275914`), apunta al lado contrario. R01 (`8266528923980659195`) también mira a la derecha. El intercambio usado en Camilo mantendría el error. Las únicas poses inequívocamente izquierdas son de suelo y sustituirían el ascenso por otra flexión.

Verifiqué el GUID y los fileID de `frames[24..31]` en `millaray.asset` contra la hoja, las claves y las tablas de referencias de ambos clips. Coinciden en orden L00–L03 y R00–R03. Falta una pose de ascenso hacia la izquierda para corregir el salto mediante una sola referencia.

Conservé el asset y los clips originales sin cambios. No se necesitó respaldo. Revisión estática sin ejecutar Unity.

## Corrección

**Antes.** L01 (fila 6, columna 1) miraba a la derecha durante el ascenso. Guardé el [original](../FRAMES/respaldo_millaray_1219/movimientos_extended_reconstructed.png) antes de editarlo.

**Después.** L01 mira a la izquierda en la [lámina actualizada a 128 px por celda](../FRAMES/millaray_salto_qa.png). Es el espejo horizontal exacto de R01 (fila 7, columna 1), incluido el alfa. El pie sigue llegando a y = 111 desde arriba, contando desde cero.

Verifiqué píxel por píxel la hoja guardada de 512 × 2048 RGBA. Las otras 63 celdas coinciden con el respaldo. No encontré una copia en Resources. Las referencias permanecen intactas.

| Hoja | SHA-256 |
|---|---|
| Original | 8491192a91f266cacccd5f1e92577914c032c3e7a76bc74bbd23f20d63e16d35 |
| Corregida | 2a70c0659df992f231d5ac8efef5f060b327340cff2bccebd846f4d847aea63a |
