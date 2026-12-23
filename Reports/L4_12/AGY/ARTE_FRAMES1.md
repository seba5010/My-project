# ARTE_FRAMES1 — Recomposición de frames de cocina (fix_1222)

**Fecha:** 2026-12-22  
**Alcance:** Sección A, fila Alta primera de `Reports/L4_12/AGY/REVISION_FRAMES_COCINA.md`.  
**Estado:** 6 de 6 personajes completados como candidatos nuevos en `Reports/L4_12/FRAMES/fix_1222/` (ningún original en `Assets/` modificado).

---

## Resumen de entregables

| Personaje | Hojas candidatas (512×2048) | Tira QA (Y=121) | Celdas modificadas | Estado |
|---|---|---|---|---|
| `andres_arica` | `movimientos_rnchef_candidata.png`, `movimientos_rbchef_candidata.png` | `qa_strip_andres_arica.png` | N: 32–35, 40–47 · B: 32–35, 40–47 | COMPLETO |
| `mauricio` | `movimientos_rnchef_candidata.png` | `qa_strip_mauricio.png` | N: 32–47 | COMPLETO |
| `andrea` | `movimientos_rbchef_candidata.png` | `qa_strip_andrea.png` | B: 32–39 | COMPLETO |
| `bastian` | `movimientos_rbchef_candidata.png` | `qa_strip_bastian.png` | B: 32, 36–39 | COMPLETO |
| `dafne` | `movimientos_rbchef_candidata.png` | `qa_strip_dafne.png` | B: 32–36 | COMPLETO |
| `diego_vallenar` | `movimientos_rbchef_candidata.png` | `qa_strip_diego_vallenar.png` | B: 32–35 | COMPLETO |

---

## Detalle antes / después por personaje y celda

### 1. `andres_arica` (N y B)
- **Antes:**
  - `N32–35` y `B32–35` (`Cook_Down`): El torso de cocina estaba superpuesto sobre `Idle_Down`, dejando un segundo par de manos de reposo a ambos lados de la cintura. (El informe citaba `32`; se corrigieron `32–35` porque las cuatro celdas del ciclo presentaban el mismo defecto).
  - `N40–43` y `N44–47` (`Cook_Left` / `Cook_Right`): Presentaban manos de reposo colgando bajo el torso, orientación invertida (izquierda mirando a derecha y viceversa) y desajuste de escala en `N44–47`.
  - `B40–47` (`Cook_Left` / `Cook_Right`): Combinaban torso negro de `N` sobre piernas/delantal blancos de `B`, con manos de reposo colgando debajo e inversión lateral.
- **Después:**
  - `N32–35`: Extraídos de cuerpo completo desde `Friends/andres_arica/movimientos_rnchef.png` fila 6, altura normalizada a `102 px` (alineada con `N0`), pies en `Y=121`.
  - `N40–43`: Extraídos de cuerpo completo desde `Friends/andres_arica/movimientos_rnchef.png` fila 8 mirando a la izquierda, altura `106 px` (alineada con `N16`), pies en `Y=121`.
  - `N44–47`: Reflejo horizontal (`FLIP_LEFT_RIGHT`) de `N40–43` mirando a la derecha, misma escala (`106 px`) y apoyo en `Y=121`.
  - `B32–35`: Extraídos de cuerpo completo desde `Friends/andres_arica/movimientos_rbchef.png` fila 5 (chaqueta blanca), altura `102 px` (alineada con `B0`), pies en `Y=121`.
  - `B40–47`: Recompuestos sobre la base limpia `B16` (retirando el brazo colgante de reposo) con los brazos/manos/bol/cuchara de `N40–43` sin invadir la chaqueta blanca ni el delantal; `B44–47` por reflejo horizontal de `B40–43`.

### 2. `mauricio` (N)
- **Antes:**
  - `N32–39`: Torso pequeño de cocina pegado encima del cuerpo de reposo (doble torso y doble par de piernas/manos).
  - `N40–47`: Doble cuerpo en `40, 42–45, 47`, cambios bruscos de escala (`41, 46`) y mezcla de orientaciones izquierda/derecha dentro de ambos ciclos.
- **Después:**
  - `N32–35` (`Cook_Down`): Extraídos de cuerpo completo desde `Friends/mauricio/movimientos_rnchef.png` fila 8 (`y=868..977`), altura `102 px` (`N0`), pies en `Y=121`.
  - `N36–39` (`Cook_Up`): Extraídos de cuerpo completo desde fila 9 (`y=977..1083`), altura `106 px` (`N8`), pies en `Y=121`.
  - `N40–43` (`Cook_Left`): Extraídos de cuerpo completo desde fila 10 (`y=1083..1191`), todos mirando a la izquierda, altura `106 px` (`N16`), pies en `Y=121`.
  - `N44–47` (`Cook_Right`): Extraídos de cuerpo completo desde fila 11 (`y=1191..1302`), todos mirando a la derecha, altura `106 px` (`N16`), pies en `Y=121`.

### 3. `andrea` (B)
- **Antes:** `B32–39` presentaban corte horizontal en la cintura y brazos/manos de reposo sobresaliendo debajo de ambos lados.
- **Después:** Extraídos de cuerpo completo desde `Friends/andrea/movimientos_rbchef.png` fila 5 (`B32–35`, `102 px`) y fila 6 (`B36–39`, `106 px`), sin cortes ni manos extra, pies en `Y=121`.

### 4. `bastian` (B)
- **Antes:** `B32` mostraba un torso pequeño superpuesto sobre `Idle_Down` (más pequeño que `B33–35`); `B36–39` mostraban doble torso con brazos de reposo sobresaliendo.
- **Después:** `B32` extraído desde `Friends/bastian/movimientos_rbchef.png` fila 6 col 0 a `106 px` (igualando escala de `B33–35`); `B36–39` extraídos de cuerpo completo desde fila 7 (`106 px`), pies en `Y=121`.

### 5. `dafne` (B)
- **Antes:** `B32–35` presentaban corte horizontal en la cintura con manos y cabello de `Idle_Down` debajo; `B36` presentaba doble cuerpo en `Cook_Up`.
- **Después:** `B32–35` extraídos de cuerpo completo desde `Friends/dafne/movimientos_rbchef.png` fila 8 (`102 px`); `B36` extraído de cuerpo completo desde fila 9 col 0 (`106 px`, igualando `B37–39`), pies en `Y=121`.

### 6. `diego_vallenar` (B)
- **Antes:** `B32–35` presentaban brazos y manos de `Idle_Down` debajo del torso que cocina.
- **Después:** `B32–35` extraídos de cuerpo completo desde `Friends/diego_vallenar/movimientos_rbchef.png` fila 8 (`102 px`), pies en `Y=121`.
