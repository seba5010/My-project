# ARTE_FRAMES4 — Corrección de restos de uniforme y limpieza 2x (`fix_1222`)

**Fecha:** 2026-12-22  
**Alcance:** Corrección quirúrgica exclusiva en `Reports/L4_12/FRAMES/fix_1222/` sobre las hojas candidatas (`512×2048`, celdas `128×128`) y regeneración de las 6 tiras QA con sección `INSPECCION 2X`, sin modificar archivos de producto en `Assets/`, escenas, `QuestSO` ni ejecutar `git` o Unity.

---

## Correcciones realizadas por personaje y celda

| Personaje | Hojas actualizadas (`512×2048`) | Tira QA regenerada (con fila `2x`) | Celdas corregidas | Qué se corrigió |
|---|---|---|---|---|
| `andres_arica` | `movimientos_rbchef_candidata.png` (y verificada `movimientos_rnchef_candidata.png`) | `qa_strip_andres_arica.png` (`1292×2958`) | B: `40–47` | **B40–43 y espejo B44–47:** Recompuestas sobre la base limpia de `B16` (chaqueta blanca continua con sombreado gris claro, cuello, botones, delantal, pantalón y calzado) eliminando el brazo colgante izquierdo de `B16` y superponiendo únicamente bowl, cuchara y manos con su contorno oscuro de `N40–43` (sin copiar píxeles negros de chaqueta/cuello ni huecos entre el bowl y la chaqueta). Eliminado también el residuo gris detrás de la pierna trasera. `N32–35`, `N40–47` y `B32–35` verificadas limpias a `2x`. |
| `mauricio` | `movimientos_rnchef_candidata.png` | `qa_strip_mauricio.png` (`1292×1782`) | N: `36–47` | **N36–39:** Eliminadas las manos colgantes de la pose de reposo `08` que sobresalían en ambos costados de la cintura/pantalón (`y = 90..105`, `x <= 47` y `x >= 81`) y puntos grises flotantes; cerradas las muescas blancas en la costura de cadera. **N40–47:** Eliminada la mano de reposo que colgaba bajo el bowl (`y = 91..105`) rellenando con tela oscura del pantalón y cerrando los huecos blancos en la costura de cintura/delantal (`N44–47` espejadas limpias desde `N40–43`). `N32–35` verificadas limpias a `2x`. |
| `andrea` | `movimientos_rbchef_candidata.png` | `qa_strip_andrea.png` (`1292×918`) | B: `32–39` | **B32–39:** Cerradas las muescas blancas horizontales en la costura de cintura/cadera (`y = 91..98`) entre el torso/cabello/delantal y el pantalón blanco de reposo, manteniendo el contorno continuo. |
| `bastian` | `movimientos_rbchef_candidata.png` | `qa_strip_bastian.png` (`1164×918`) | B: `32, 36–39` | **B32:** Eliminado el fragmento de mano de reposo que asomaba a la derecha bajo el bowl (`y = 93..100, x = 71..82`) y cerrada la muesca blanca entre el bowl/delantal y el pantalón oscuro. **B36–39:** Suavizada la costura lateral de cadera (`y = 92..98`) sin muescas blancas. |
| `dafne` | `movimientos_rbchef_candidata.png` | `qa_strip_dafne.png` (`1164×918`) | B: `32–36` | **B32–35:** Eliminados los restos laterales de brazos de reposo bajo el bowl (`y = 93..101`, `x <= 46` y `x >= 81`) y cerradas las micro-muescas de cintura. **B36:** Eliminadas las dos pestañas marrones/negras horizontales que sobresalían a izquierda y derecha del pantalón (`x <= 45`, `x >= 82`), restaurando la silueta limpia del pantalón desde `B08` y cerrando el puente de costura en `y = 91..96`. |
| `diego_vallenar` | `movimientos_rbchef_candidata.png` | `qa_strip_diego_vallenar.png` (`1164×642`) | B: `32–35` | **B32–35:** Eliminado el bloque vertical oscuro/marrón residual a la izquierda del bowl (`x <= 49, y = 83..97`) manteniendo intactos el bowl, el brazo y la manga blanca; puenteada la transición blanca del delantal al pantalón oscuro (`y = 91..96`). |

---

## Verificación realizada
- Regeneradas las 6 `qa_strip_*.png` en `Reports/L4_12/FRAMES/fix_1222/<id>/` con las filas `ANTES`, `DESPUES` (1:1, línea roja `Y=121`), `MEDIDAS A -> D` y `INSPECCION 2X` (`256×256`, línea roja `Y=242`).
- Inspección visual directa (`read_file` en alta resolución) de las 6 tiras QA completas, confirmando la ausencia de manchas negras en `andres_arica` `B40–47`, ausencia de restos de manos/brazos y huecos blancos en los 6 personajes, y alineación consistente sobre la línea roja del piso.
- Unity EditMode: `NOT_RUN` (fuera de alcance). Sin cambios en `Assets/` (salvo la entrada obligatoria en `AI_SESSION_LOG.md`), escenas, `QuestSO` ni `git`.
