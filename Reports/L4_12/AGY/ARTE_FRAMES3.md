# ARTE_FRAMES3 — Limpieza de residuos, islas desconectadas y tiras QA 2x (`fix_1222`)

**Fecha:** 2026-12-22  
**Alcance:** Limpieza quirúrgica exclusiva en `Reports/L4_12/FRAMES/fix_1222/` sobre las hojas candidatas (512×2048, celdas 128×128) de los 6 personajes asignados, sin modificar ningún original en `Assets/`, escenas, `QuestSO` ni ejecutar comandos `git`:
1. Eliminación de componentes de píxeles desconectados de la silueta principal (`< 40 px`, tanto a `alpha >= 1` como a `alpha >= 64` con limpieza de halo `< 40` excluyendo coronilla `y <= 18` y calzado `y >= 118`) y arcos finos (`<= 2 px`) sueltos de brazos en reposo en `y = 88..99`.
2. Cierre de manchas blancas / huecos transparentes de fondo dentro del contorno (cintura, cadera y bajo el bowl) mediante relleno con paleta de tela neutra vecina sin tocar la silueta principal, ropa, manos ni utensilios.
3. Regeneración de las 6 `qa_strip_*.png` conservando `ANTES` (desde `*_reconstructed.png` en solo lectura), `DESPUES` (1:1 con línea roja en `Y=121`), `MEDIDAS A -> D` (`bh`, `hh`, `ey`) y una sección nueva `INSPECCION 2X - CELDAS CORREGIDAS` a `256×256` (`Image.NEAREST`, línea roja en `Y=242`).

---

## Resumen por personaje

| Personaje | Hojas actualizadas (`512×2048`) | Tira QA regenerada (con fila `2x`) | Celdas limpiadas | Qué se corrigió |
|---|---|---|---|---|
| `andres_arica` | `movimientos_rnchef_candidata.png`, `movimientos_rbchef_candidata.png` | `qa_strip_andres_arica.png` (`1292×2958`) | N: `32–35`, `40–47` · B: `32–35`, `40–47` | **N32–35:** eliminada isla desconectada (`1 px` a `alpha>=1`, `14 px` a `alpha>=64`), `8 px` de arcos laterales y cierre de micro-grietas bajo el bowl (`68 + 63 px` en dos pasadas). **N40–47:** eliminados `48 px` de arcos residuales en cadera/espalda y cerrados los huecos de fondo blanco en la cadera (`x=75..88` / `39..52, y=96..103`) y bajo el bowl (sin restos marrones de mano en reposo). **B32–35:** eliminadas las motas laterales (`7 px` a `alpha>=64`) y `47 px` de arcos sueltos de brazos en reposo, más cierre del hueco bajo el codo/bowl. **B40–47:** preservada la chaqueta blanca íntegra sin manchas oscuras, con relleno neutro en micro-grietas de contorno (`88 px`). |
| `mauricio` | `movimientos_rnchef_candidata.png` | `qa_strip_mauricio.png` (`1292×1782`) | N: `32–47` | **N32–39:** cierre puntual de `8 px` en costura de cintura; sin islas sueltas (`0`). **N40–47:** eliminados `2 px` de arco residual, cerrados `22` píxeles de huecos internos y `249 + 24 px` de grietas blancas de fondo entre torso/bowl y pantalón negro con tela oscura neutra. |
| `andrea` | `movimientos_rbchef_candidata.png` | `qa_strip_andrea.png` (`1292×918`) | B: `32–39` | Sin islas desconectadas (`0`). Cerrados `24 + 8 px` de micro-grietas de fondo blanco en la costura bajo el bowl/cintura preservando el uniforme blanco y el cabello. |
| `bastian` | `movimientos_rbchef_candidata.png` | `qa_strip_bastian.png` (`1164×918`) | B: `32, 36–39` | Sin islas desconectadas (`0`). Cerrados `2 + 3 px` de micro-grietas de fondo blanco en la costura de cintura bajo el bowl de `B32`. |
| `dafne` | `movimientos_rbchef_candidata.png` | `qa_strip_dafne.png` (`1164×918`) | B: `32–36` | Sin islas desconectadas (`0`). Eliminado `1 px` de arco suelto lateral en cintura; silueta principal intacta. |
| `diego_vallenar` | `movimientos_rbchef_candidata.png` | `qa_strip_diego_vallenar.png` (`1164×642`) | B: `32–35` | Sin islas desconectadas (`0`). Cerrados `149 + 24 px` de grietas de fondo blanco en la costura entre el bowl/delantal y el pantalón oscuro. |

---

## Verificación realizada
- Inspección visual directa (`read_file` en alta resolución) de las 6 `qa_strip_*.png` regeneradas en `Reports/L4_12/FRAMES/fix_1222/<id>/`, verificando la desaparición de manchas blancas junto a la cadera y bajo el bowl en `andres_arica` `N40–47`, motas en `B32–35`, integridad de la chaqueta blanca en `B40–47`, continuidad de cintura en `mauricio` `N40–47` y `diego_vallenar` `B32–35`, y alineación de pies sobre la línea roja (`Y=121` en 1:1 y `Y=242` en 2x).
- **Sin cambios fuera de alcance:** no se modificaron archivos en `Assets/`, escenas `.unity`, `QuestSO` ni se ejecutó `git` o Unity.
