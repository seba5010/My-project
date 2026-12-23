# FRAMES_SALTOS2 — Revisión corrección jump left/right (camilo, erin, rafa)

**Fecha:** 2026-12-19  
**Alcance:** Solo revisión (sin modificar Assets/, sin git, sin Unity).  
**Archivos revisados (fix):** `Reports/L4_12/FRAMES/fix_1219/{camilo,erin,rafa}/{nombre}_jump_{left,right}.anim`  
**Originales comparados:** `Assets/_Projet/Generated/CharacterSprites/{nombre}/Extended/Animations/{nombre}_jump_{left,right}.anim`  
**Meta hoja:** `Assets/_Projet/Generated/CharacterSprites/{nombre}/Extended/movimientos_extended_reconstructed.png.meta`

---

## 1) Comparación línea por línea (fix vs original)

Método: comparación manual línea a línea de los 82 líneas de cada par (mismo tamaño/estructura).

| Personaje | Clip | Líneas distintas | Qué cambia | `m_Name` (L9) | Resto idéntico |
|---|---|---:|---|---|---|
| camilo | `camilo_jump_left.anim` | 8 (L24,L26,L28,L30,L54,L55,L56,L57) | Solo `value:` de los 4 frames en `m_PPtrCurves` y sus 4 entradas espejo en `pptrCurveMapping` | Igual (`camilo_jump_left`) | Sí |
| camilo | `camilo_jump_right.anim` | 8 (L24,L26,L28,L30,L54,L55,L56,L57) | Solo referencias de sprite de los 4 frames | Igual (`camilo_jump_right`) | Sí |
| erin | `erin_jump_left.anim` | 8 (L24,L26,L28,L30,L54,L55,L56,L57) | Solo referencias de sprite de los 4 frames | Igual (`erin_jump_left`) | Sí |
| erin | `erin_jump_right.anim` | 8 (L24,L26,L28,L30,L54,L55,L56,L57) | Solo referencias de sprite de los 4 frames | Igual (`erin_jump_right`) | Sí |
| rafa | `rafa_jump_left.anim` | 8 (L24,L26,L28,L30,L54,L55,L56,L57) | Solo referencias de sprite de los 4 frames | Igual (`rafa_jump_left`) | Sí |
| rafa | `rafa_jump_right.anim` | 8 (L24,L26,L28,L30,L54,L55,L56,L57) | Solo referencias de sprite de los 4 frames | Igual (`rafa_jump_right`) | Sí |

**Conclusión diff:** En los 6 archivos cambia exclusivamente la referencia de sprite (`fileID`/GUID) de los 4 frames (y su mapeo duplicado). No cambia `m_Name`, settings (sampleRate 10, loop 0, stopTime 0.4), bindings, ni ningún otro campo. La GUID de textura se mantiene por personaje (`camilo=010cbf41aa16933499ea83bb56a6c9e7`, `erin=2e528d6ed150b3d4fbb54c33ef5404b8`, `rafa=13737dc6f256b5748997cbffdc9cafce`), coincidente con la GUID del `.meta` de su hoja.

---

## 2) Confirmación de fileIDs en el .meta de la hoja (rect / fila / columna)

Hoja: `movimientos_extended_reconstructed.png` (512x2048, 4 cols x 16 filas, celdas 128x128, pivot bottom-center).  
Fórmula: `col = x / 128`, `fila = 15 - (y / 128)`.

### Camilo (`movimientos_extended_reconstructed.png.meta`, GUID `010cbf4...`)

| fileID (anim) | Nombre sprite en meta | rect (x,y,w,h) | col | fila (15-y/128) | Usado en (fix) | Usado en (original) |
|---:|---|---:|---:|---:|---|---|
| -4946592349703336498 | `camilo_jump_left_00` | (0, 1152, 128, 128) | 0 | 6 | jump_right t=0 | jump_left t=0 |
| 3697602440806218294 | `camilo_jump_left_01` | (128, 1152, 128, 128) | 1 | 6 | jump_right t=0.1 | jump_left t=0.1 |
| 8966822596197001557 | `camilo_jump_left_02` | (256, 1152, 128, 128) | 2 | 6 | jump_right t=0.2 | jump_left t=0.2 |
| -6737206880236709525 | `camilo_jump_left_03` | (384, 1152, 128, 128) | 3 | 6 | jump_right t=0.3 | jump_left t=0.3 |
| 4193108332729388062 | `camilo_jump_right_00` | (0, 1024, 128, 128) | 0 | 7 | jump_left t=0 | jump_right t=0 |
| 147074462839369490 | `camilo_jump_right_01` | (128, 1024, 128, 128) | 1 | 7 | jump_left t=0.1 | jump_right t=0.1 |
| -2859481175924415444 | `camilo_jump_right_02` | (256, 1024, 128, 128) | 2 | 7 | jump_left t=0.2 | jump_right t=0.2 |
| -6464158810708437003 | `camilo_jump_right_03` | (384, 1024, 128, 128) | 3 | 7 | jump_left t=0.3 | jump_right t=0.3 |

### Erin (`movimientos_extended_reconstructed.png.meta`, GUID `2e528d6...`)

| fileID (anim) | Nombre sprite en meta | rect (x,y,w,h) | col | fila (15-y/128) | Usado en (fix) | Usado en (original) |
|---:|---|---:|---:|---:|---|---|
| -4632728625683992772 | `erin_jump_left_00` | (0, 1152, 128, 128) | 0 | 6 | jump_right t=0 | jump_left t=0 |
| -8877717399796876788 | `erin_jump_left_01` | (128, 1152, 128, 128) | 1 | 6 | jump_right t=0.1 | jump_left t=0.1 |
| 1165730351413579604 | `erin_jump_left_02` | (256, 1152, 128, 128) | 2 | 6 | jump_right t=0.2 | jump_left t=0.2 |
| -7392670819930328782 | `erin_jump_left_03` | (384, 1152, 128, 128) | 3 | 6 | jump_right t=0.3 | jump_left t=0.3 |
| -2942478346299510676 | `erin_jump_right_00` | (0, 1024, 128, 128) | 0 | 7 | jump_left t=0 | jump_right t=0 |
| 3985011041394734669 | `erin_jump_right_01` | (128, 1024, 128, 128) | 1 | 7 | jump_left t=0.1 | jump_right t=0.1 |
| 3971415232433212926 | `erin_jump_right_02` | (256, 1024, 128, 128) | 2 | 7 | jump_left t=0.2 | jump_right t=0.2 |
| -4821070198620063192 | `erin_jump_right_03` | (384, 1024, 128, 128) | 3 | 7 | jump_left t=0.3 | jump_right t=0.3 |

### Rafa (`movimientos_extended_reconstructed.png.meta`, GUID `13737dc...`)

| fileID (anim) | Nombre sprite en meta | rect (x,y,w,h) | col | fila (15-y/128) | Usado en (fix) | Usado en (original) |
|---:|---|---:|---:|---:|---|---|
| 6166473995592119538 | `rafa_jump_left_00` | (0, 1152, 128, 128) | 0 | 6 | jump_right t=0 | jump_left t=0 |
| -295385021766984750 | `rafa_jump_left_01` | (128, 1152, 128, 128) | 1 | 6 | jump_right t=0.1 | jump_left t=0.1 |
| -7481871182951394321 | `rafa_jump_left_02` | (256, 1152, 128, 128) | 2 | 6 | jump_right t=0.2 | jump_left t=0.2 |
| -7657699724426602875 | `rafa_jump_left_03` | (384, 1152, 128, 128) | 3 | 6 | jump_right t=0.3 | jump_left t=0.3 |
| -9003110947121639359 | `rafa_jump_right_00` | (0, 1024, 128, 128) | 0 | 7 | jump_left t=0 | jump_right t=0 |
| -1439646391065264304 | `rafa_jump_right_01` | (128, 1024, 128, 128) | 1 | 7 | jump_left t=0.1 | jump_right t=0.1 |
| -3932916170991045200 | `rafa_jump_right_02` | (256, 1024, 128, 128) | 2 | 7 | jump_left t=0.2 | jump_right t=0.2 |
| -5768180612126038711 | `rafa_jump_right_03` | (384, 1024, 128, 128) | 3 | 7 | jump_left t=0.3 | jump_right t=0.3 |

**Confirmación meta:** Los 24 fileIDs existen en sus respectivos `.meta`, con GUID de textura coincidente. Todos resuelven a sprites válidos (rect 128x128, alignment 7 / pivot bottom-center).

---

## 3) Veredicto: ¿la corrección es correcta?

| Personaje | Clip | Antes (original) apuntaba a | Después (fix) apunta a | ¿Correcto? |
|---|---|---|---|---|
| camilo | jump_left | fila 6, cols 0-3 (`camilo_jump_left_00..03`) | fila 7, cols 0-3 (`camilo_jump_right_00..03`) | **NO (según naming del meta)** |
| camilo | jump_right | fila 7, cols 0-3 (`camilo_jump_right_00..03`) | fila 6, cols 0-3 (`camilo_jump_left_00..03`) | **NO (según naming del meta)** |
| erin | jump_left | fila 6, cols 0-3 (`erin_jump_left_00..03`) | fila 7, cols 0-3 (`erin_jump_right_00..03`) | **NO (según naming del meta)** |
| erin | jump_right | fila 7, cols 0-3 (`erin_jump_right_00..03`) | fila 6, cols 0-3 (`erin_jump_left_00..03`) | **NO (según naming del meta)** |
| rafa | jump_left | fila 6, cols 0-3 (`rafa_jump_left_00..03`) | fila 7, cols 0-3 (`rafa_jump_right_00..03`) | **NO (según naming del meta)** |
| rafa | jump_right | fila 7, cols 0-3 (`rafa_jump_right_00..03`) | fila 6, cols 0-3 (`rafa_jump_left_00..03`) | **NO (según naming del meta)** |

**Dictamen:** La corrección realiza un **swap left↔right** (intercambia las dos filas de sprites entre los dos clips) de forma limpia y consistente en los 3 personajes. Sin embargo, el resultado **contradice la nomenclatura del spritesheet**: el clip `_jump_left` queda apuntando a los sprites nombrados `_jump_right` en el `.meta` (fila 7) y viceversa. Los originales sí coincidían con el naming del meta.

- Si la convención de naming del meta es la fuente de verdad (lo habitual en este proyecto: la hoja extended define `jump_left` en fila 6, `jump_right` en fila 7), entonces **la corrección está invertida y NO es correcta**.
- Solo sería correcta si el naming del meta estuviera invertido respecto al arte real; eso **no se puede confirmar sin inspección visual de los píxeles** (y no se ejecutó Unity). Con la evidencia disponible (meta + originales), la corrección empeora/ invierte la asignación.

**Recomendación:** No aplicar estos 6 archivos sobre `Assets/` tal cual. Antes de aplicar, validar visualmente en Unity/QA strip cuál fila (6 o 7) corresponde realmente al salto mirando a la izquierda para cada personaje; si el meta naming es correcto, los originales ya estaban bien y el fix debe descartarse. Si el meta naming está mal, habría que corregir también el naming del meta (lo cual implica tocar Assets, fuera de alcance de esta tarea).

---

## 4) Evidencia de referencia rápida

- Fila 6 (y=1152): nombre meta `*_jump_left_00..03`, cols 0-3.
- Fila 7 (y=1024): nombre meta `*_jump_right_00..03`, cols 0-3.
- El fix asigna fila 7 al clip `_left` y fila 6 al clip `_right` (swap total).
- Sin cambios fuera de referencias de sprite; `m_Name` preservado; GUID de hoja preservada.
