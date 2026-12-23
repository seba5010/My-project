# ARTE_DANA — Corrección candidata de Dana (`fix_1222`)

**Fecha:** 2026-12-22  
**Alcance:** Trabajo exclusivo sobre hojas candidatas en `Reports/L4_12/FRAMES/fix_1222/dana/` (`512×2048`, celdas `128×128`, pivote `BottomCenter`), sin modificar archivos de producto en `Assets/`, escenas, `QuestSO`, ni ejecutar Unity o `git`.

---

## 1. Diagnóstico y causa raíz

1. **Hoja extendida (`Assets/_Projet/Generated/CharacterSprites/dana/Extended/movimientos_extended_reconstructed.png`, celdas `E48–E63`, acción `Talk`):**
   - La fuente `.gravitas/sessions/extended-friend-actions-20261028/dana_eat_talk_raw.png` (`887×1774`) fue segmentada originalmente con división fija (`1774 / 8 = 221.75 px`), recortando la parte inferior de `Talk_Down` (`y=901..1123`), `Talk_Up` (`y=1139..1361`) y `Talk_Left` (`y=1373..1594`), y arrastrando los zapatos recortados de `Talk_Left` (`y=1553..1594`) hacia la parte superior de `Talk_Right` (`E60–E63`, encima del cabello).
   - Además, la fila `Talk_Right` (`y=1596..1773`) ya termina truncada en los muslos al borde inferior de `dana_eat_talk_raw.png`.
2. **Hojas chef (`movimientos_rnchef_reconstructed.png` y `movimientos_rbchef_reconstructed.png`, celdas `40–47`, `Cook_Left` y `Cook_Right`):**
   - Las celdas `40–42` miran a la derecha (`bh=105..106`) y `43` mira a la izquierda (`bh=105..106`).
   - Las celdas `44–46` miran a la izquierda (`bh=113..114`, sobreescaladas) y `47` mira a la derecha (`bh=113..114`, sobreescalada).

---

## 2. Correcciones aplicadas en las candidatas

| Archivo candidato (`512×2048`) | Celdas | Qué se corrigió |
|---|---|---|
| `Reports/L4_12/FRAMES/fix_1222/dana/movimientos_extended_candidata.png` | `E48–E59` | Re-segmentación por columna desde los valles alfa reales de `dana_eat_talk_raw.png` (`901..1123`, `1139..1361`, `1373..1594`), recuperando piernas, tatuajes, calcetines y zapatos completos, escalados a la altura de reposo (`R00=102`, `R08=106`, `R16=106`) con apoyo en `Y=120..121`. |
| `Reports/L4_12/FRAMES/fix_1222/dana/movimientos_extended_candidata.png` | `E60–E63` | Re-segmentación limpia desde `y=1596..1773` (eliminando los zapatos flotantes encima del pelo), escalada a la misma proporción que `Talk_Left` (`106/219`) y compuesta con piernas y calzado derechos de `movimientos_rnormal_reconstructed.png` (`R24`, `y=97..123, x=48..81`), alineando pies en `Y=121`. |
| `Reports/L4_12/FRAMES/fix_1222/dana/movimientos_rnchef_candidata.png` | `N40–N47` | Reordenación pose por pose **sin espejo**: `Cook_Left` (`40–43`) = `[orig 44, orig 45, orig 46, orig 43]` (todas mirando a la izquierda) y `Cook_Right` (`44–47`) = `[orig 40, orig 41, orig 42, orig 47]` (todas mirando a la derecha). Reescaladas `orig 44, 45, 46, 47` de `bh=113..114` a `bh=104..106` para igualar escala, cara, pelo y apoyo (`Y=120..121`) con la pose de reposo (`16` y `orig 43`). |
| `Reports/L4_12/FRAMES/fix_1222/dana/movimientos_rbchef_candidata.png` | `B40–B47` | Misma reordenación pose por pose **sin espejo** (`40–43` mirando a la izquierda, `44–47` mirando a la derecha) y normalización de escala de `orig 44, 45, 46, 47` (`bh=113..114` -> `bh=104..106`) con apoyo en `Y=120..121`. |

---

## 3. Verificación visual y medidas (`qa_strip_dana.png`)

- Generada `Reports/L4_12/FRAMES/fix_1222/dana/qa_strip_dana.png` (`1180×4806`) con filas `ANTES`, `DESPUES` (1:1 con línea roja `Y=121`), `MEDIDAS A -> D` (`bh`, `hh`, `y1`) e `INSPECCION 2X` (`256×256` con línea roja `Y=242` para las 8 filas corregidas).
- Inspección visual directa (`read_file` en alta resolución):
  - `E48–E59`: pies y zapatos completos sin recortes apoyados en `Y=120..121` (`Y=242` a `2x`).
  - `E60–E63`: sin zapatos flotantes sobre el cabello; unión limpia entre vestido/torso y piernas/calzado derechos en `Y=121`.
  - `N40–N47` y `B40–B47`: orientación consistente por fila (izquierda en `40–43`, derecha en `44–47`), escala uniforme (`bh=103..106`) y mano dominante/utensilios preservados sin espejos.
- Unity EditMode/PlayMode: `NOT_RUN` (fuera de alcance). Sin ejecución de `git` ni modificaciones en `Assets/` (salvo la entrada obligatoria en `AI_SESSION_LOG.md`), escenas ni `QuestSO`.
