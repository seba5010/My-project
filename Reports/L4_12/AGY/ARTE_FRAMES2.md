# ARTE_FRAMES2 — Corrección de escala (cabeza/ojos/cuerpo) y uniforme B40–47 (fix_1222)

**Fecha:** 2026-12-22  
**Alcance:** Corrección de los 2 puntos rechazados por Claude sobre `Reports/L4_12/FRAMES/fix_1222/` (sin modificar ningún original en `Assets/`):
1. Escala proporcional de cabeza, línea de ojos, coronilla y altura total respecto al reposo de la misma dirección (`00` Down, `08` Up, `16` Left/Right), con pies en `Y=121`.
2. Recomposición limpia de `andres_arica` `B40–47` con chaqueta blanca completa (botones y mangas blancas coherentes, sin parches ni mezcla negra).
3. Fila extra de medidas (`MEDIDAS A -> D`: `bh` cuerpo, `hh` cabeza, `ey` ojos) en las 6 tiras QA.

---

## Resumen de entregables actualizados

| Personaje | Hojas candidatas (512×2048) | Tira QA con fila de medidas | Celdas intervenidas |
|---|---|---|---|
| `andres_arica` | `movimientos_rnchef_candidata.png`, `movimientos_rbchef_candidata.png` | `qa_strip_andres_arica.png` | N: 32–35, 40–47 · B: 32–35, 40–47 |
| `mauricio` | `movimientos_rnchef_candidata.png` | `qa_strip_mauricio.png` | N: 32–47 |
| `andrea` | `movimientos_rbchef_candidata.png` | `qa_strip_andrea.png` | B: 32–39 |
| `bastian` | `movimientos_rbchef_candidata.png` | `qa_strip_bastian.png` | B: 32, 36–39 |
| `dafne` | `movimientos_rbchef_candidata.png` | `qa_strip_dafne.png` | B: 32–36 |
| `diego_vallenar` | `movimientos_rbchef_candidata.png` | `qa_strip_diego_vallenar.png` | B: 32–35 |

---

## Medidas Antes (`A`) → Después (`D`) por personaje

> Convención: `bh` = alto total del cuerpo (`y1 - y0`), `hh` = alto de cabeza/pelo hasta mentón/cuello, `ey` = coordenada `Y` de ojos (`-1` en vistas de espalda `08` / `36–39`), `y1` = borde inferior de pies (`122` = último píxel opaco en `Y=121`).

### 1. `andres_arica` (N y B)
- **Qué se corrigió:**
  - En las fuentes `Friends/andres_arica/`, las filas de cocina tenían una proporción cabeza/cuerpo ~20–30% mayor que el reposo (`00`/`16`). Se escaló cada pose de cocina por la proporción exacta de su cabeza (`target_hh / src_hh`) alineada a la coronilla del reposo (`y0=20` en Down, `y0=16` en Left/Right) y se compuso sobre las piernas limpias de `N0`/`N16`/`B0` hasta `Y=121`.
  - **B40–47 (uniforme blanco de perfil):** Se tomó como base íntegra `B16` (chaqueta blanca completa con botones, delantal y calzado negros), se limpió únicamente la mano colgante lateral de reposo y se añadieron el bol, cuchara, manos y manga blanca (recoloreada a la paleta blanca de `B16` sin mezclar chaqueta negra ni dejar bloques blancos); `B44–47` por reflejo horizontal de `B40–43`.
- **Medidas clave:**
  - `N0` ref: `bh=102, hh=47, ey=52, y1=122` → `N32–35`: `bh=102, hh=47–52, ey=50–51, y1=122`.
  - `N16` ref: `bh=106, hh=50, ey=51, y1=122` → `N40–47`: `bh=106, hh=53–54, y1=122` (`N44–47` antes era `bh=114`).
  - `B0` ref: `bh=102, hh=50, ey=53, y1=122` → `B32–35`: `bh=102, hh=52, ey=52–55, y1=122`.
  - `B16` ref: `bh=106, hh=47, ey=48, y1=122` → `B40–47`: `bh=106, hh=53–54, ey=46–48, y1=122` (ojos alineados visualmente con `B16` a `Y=46–48`).

### 2. `mauricio` (N)
- **Qué se corrigió:**
  - `N32–35` (`Cook_Down`), `N36–39` (`Cook_Up`), `N40–47` (`Cook_Left`/`Cook_Right`) escalados por cabeza/ancho de cabeza respecto a `N0` (`bh=102, hh=51, ey=54`), `N8` (`bh=106`) y `N16` (`bh=106, hh=48, ey=48`), con puente de pantalón limpio sin manos colgantes y calzado apoyado en piso.
- **Medidas clave:**
  - `N32–35`: `bh=99–100, hh=49–50, ey=52–53, y1=121`.
  - `N36–39`: `bh=104, hh=36–42, y1=121`.
  - `N40–47`: `bh=102–103, hh=41–52, ey=43–45, y1=120` (antes `44–47` eran `bh=113, hh=51–57`).

### 3. `andrea` (B)
- **Qué se corrigió:** `B32–35` escalados a cabeza de `B0` (`bh=102, hh=49, ey=52`) y `B36–39` escalados al ancho de cabeza de `B8` (`bh=106`).
- **Medidas clave:** `B32–35`: `bh=100–101, hh=50–51, ey=54–55, y1=121` · `B36–39`: `bh=104–105, hh=31, y1=121`.

### 4. `bastian` (B)
- **Qué se corrigió:** Detectado que `Friends/bastian/movimientos_rbchef.png` tiene **13 filas reales** (no 16): fila 6 es `Cook_Down` y fila 7 es `Cook_Up`. Se escaló por ancho de gorra/cabeza (inmune a la sombra de la visera) respecto a `B0` (`bh=102`) y `B8` (`bh=106`).
- **Medidas clave:** `B32`: `bh=100, hh=13, ey=35, y1=121` · `B36–39`: `bh=103–104, hh=38–39, y1=121`.

### 5. `dafne` (B)
- **Qué se corrigió:** `B32–35` escalados a cabeza de `B0` (`bh=102, hh=52, ey=50`) y `B36` al ancho de cabeza de `B8` (`bh=106`).
- **Medidas clave:** `B32–35`: `bh=100, hh=50–51, ey=52–54, y1=121` · `B36`: `bh=105, hh=49, y1=121`.

### 6. `diego_vallenar` (B)
- **Qué se corrigió:** `B32–35` escalados a cabeza de `B0` (`bh=102, hh=41, ey=41`).
- **Medidas clave:** `B32–35`: `bh=101, hh=40–41, ey=41–45, y1=121`.

---

## Pendientes
- Revisión visual 1:1 de Claude / propietario sobre las 6 `qa_strip_*.png` actualizadas en `Reports/L4_12/FRAMES/fix_1222/` antes de autorizar cualquier integración a `Assets/_Projet/Generated/CharacterSprites/`.
- En `bastian`, `B33–35` originales de `reconstructed.png` siguen en `bh=106` (no se tocaron porque el alcance era `B32, 36–39`); si se desea alinear todo el ciclo a `bh=102`, se pueden procesar con la misma fila 6 de `Friends`.
