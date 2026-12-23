# ARTE_DUVAN — Corrección candidata de Duvan (`fix_1222`)

**Fecha:** 2026-12-22  
**Alcance:** Trabajo exclusivo sobre hojas candidatas en `Reports/L4_12/FRAMES/fix_1222/duvan/` (`512×2048`, celdas `128×128`, pivote `BottomCenter`), sin modificar archivos de producto en `Assets/`, escenas, `QuestSO`, ni ejecutar Unity o `git`.

---

## 1. Diagnóstico y causa raíz

1. **Hoja chef negro (`Assets/_Projet/Generated/CharacterSprites/duvan/movimientos_rnchef_reconstructed.png`):**
   - **`N40–43` (`Cook_Left`) y `N44–47` (`Cook_Right`):** `N40, N42, N43` miraban hacia la **derecha** y `N41` presentaba un cuerpo pequeño superpuesto sobre otro par de piernas (botas a media altura). En `N44–47`, `N44` sostenía un teléfono, `N45–46` miraban a la **izquierda** (sobredimensionados a `h=111..112`) y `N47` tenía los brazos cruzados sin cocinar.
   - **`N57–58` (`CarryServe`):** El personaje con bandeja estaba superpuesto sobre otro par de piernas y conservaba un fragmento de mano en la cintura derecha.
2. **Hoja chef blanco (`Assets/_Projet/Generated/CharacterSprites/duvan/movimientos_rbchef_reconstructed.png`):**
   - **`B20–23` (`Walk_Left`), `B28–31` (`Walk_Right`) y `B40–43, B45–46` (`Cook`):** Las suelas quedaban suspendidas en `Y=114..116` por residuos aislados (`a < 128`) en `Y=121`.
   - **`B56–59` (`CarryServe`):** Recuperaban camiseta y pantalón corto de calle en lugar del uniforme de chef blanco.

---

## 2. Correcciones aplicadas en las candidatas

| Archivo candidato (`512×2048`) | Celdas | Qué se corrigió |
|---|---|---|
| `Reports/L4_12/FRAMES/fix_1222/duvan/movimientos_rnchef_candidata.png` | `N40–43` (`Cook_Left`) | Reemplazadas con las poses nativas hacia la izquierda `N45, N46` reescaladas (`Image.NEAREST`) a `h=103..104` (`y=19..20..121`, igualando a `N16` `h=104`) y los reflejos horizontales limpios de `N42, N43` (`h=103..104`, `y=18..19..121`). Eliminado el doble cuerpo de `N41` y unificada la orientación izquierda. |
| `Reports/L4_12/FRAMES/fix_1222/duvan/movimientos_rnchef_candidata.png` | `N44–47` (`Cook_Right`) | Pobladas con la secuencia limpia hacia la derecha: `N40` (`h=105`), el frame 2 extraído sin cortes de `Assets/_Projet/Art/Characters/Friends/duvan/movimientos_rnchef.png` (`col 1, y=1362..1494`, reescalado a `h=104`), `N42` (`h=103`) y `N43` (`h=104`), todos apoyados en `Y=121`. Eliminados el teléfono (`N44`), las poses hacia la izquierda (`N45–46`) y los brazos cruzados (`N47`). |
| `Reports/L4_12/FRAMES/fix_1222/duvan/movimientos_rnchef_candidata.png` | `N57–58` (`CarryServe`) | Reconstruidas desde la pose limpia de `Assets/_Projet/Art/Characters/Friends/duvan/movimientos_rnchef.png` (`col 1, y=1904..2032`), reescalada a `h=111` (`N57`, `y=11..121`) y `h=110` (`N58`, `y=12..121`), eliminando las piernas duplicadas y el fragmento de mano. |
| `Reports/L4_12/FRAMES/fix_1222/duvan/movimientos_rbchef_candidata.png` | `B20–23`, `B28–31`, `B40–47` | Eliminadas islas/residuos aislados (`< 40 px`) bajo las botas y alineadas todas las suelas exactamente a `Y=121`. |
| `Reports/L4_12/FRAMES/fix_1222/duvan/movimientos_rbchef_candidata.png` | `B56–59` (`CarryServe`) | Reconstruidas directamente desde `N56–59` de `movimientos_rnchef_candidata.png` recoloreando **únicamente la chaqueta** (`y=50..91`, con protección explícita del plato y comida) con la paleta blanca plana de `B00` (`(248,244,240)`, `(224,220,216)`, `(192,188,184)`) **sin dither**, conservando pantalón negro de chef, botas, cara, pelo, gorra y plato intactos. |

---

## 3. Verificación visual y medidas (`qa_strip_duvan.png`)

- Generada `Reports/L4_12/FRAMES/fix_1222/duvan/qa_strip_duvan.png` (`1320×3288`) con filas `ANTES`, `DESPUES` (1:1 con línea roja en `Y=121`), `MEDIDAS A -> D` y sección `INSPECCION 2X` (`256×256` con línea roja en `Y=242`).
- Inspección visual directa (`read_file` en alta resolución):
  - `N40–43` y `N44–47`: todas las poses miran en la dirección contractual (`Left` / `Right`), cocinan con bol y cuchara, sin cuerpos dobles, sin teléfono ni brazos cruzados, y apoyan en `Y=121`.
  - `N57–58`: silueta única limpia con bandeja, sin piernas duplicadas ni restos de mano, apoyando en `Y=121`.
  - `B20–23`, `B28–31`, `B40–47`: sin residuos flotantes bajo las botas, suelas alineadas en `Y=121`.
  - `B56–59`: chaqueta blanca continua y limpia, pantalón negro de chef, plato intacto y apoyo en `Y=121`.
- Unity EditMode/PlayMode: `NOT_RUN` (fuera de alcance). Sin ejecución de `git` ni modificaciones en `Assets/` (salvo la entrada obligatoria en `AI_SESSION_LOG.md`), escenas ni `QuestSO`.


---

## 4. Corrección 2 (`B56–59` sin ruido de tablero)

1. **Causa raíz detectada en revisión de Claude (`INSPECCION 2X`):**
   - En la iteración anterior de `movimientos_rbchef_candidata.png`, `B56–59` tenían un corte duro en `y=50..91` y umbrales por píxel sin suavizado de máscara, lo que dejaba la parte superior de los hombros/cuello y la parte inferior del delantal (`y=92..97`) en negro, además de motas oscuras y ruido tipo tablero blanco/negro en chaqueta y pantalón.
   - Verificado que `N56` y `N59` de `movimientos_rnchef_candidata.png` están limpias (silueta única, plato completo, apoyo en `Y=121`).
2. **Reconstrucción limpia aplicada:**
   - Reconstruidas `B56–59` directamente desde `N56–59` de `Reports/L4_12/FRAMES/fix_1222/duvan/movimientos_rnchef_candidata.png` conservando intactos silueta, cara, gorra, antebrazos, manos, plato/comida, pantalón negro (igual al de `B0`) y zapatos.
   - Recoloreada **únicamente la chaqueta y delantal completo** (desde el cuello `y=47/49` hasta la basta del delantal `y=97/98`, con línea de basta `(150, 146, 144)` y protección explícita del contorno exterior, contornos adyacentes a piel, piel del rostro/antebrazos y elipse del plato/comida) mediante luminancia suavizada `3×3` dentro de la máscara textil y cuantizada a 4 tonos planos de `B0` (`(250,244,240)`, `(238,233,229)`, `(212,207,203)`, `(176,171,168)`), **sin dither ni ruido de tablero**.
3. **Verificación visual (`qa_strip_duvan.png` `1320×3252`):**
   - Inspeccionada directamente en alta resolución (`1:1` con `Y=121` e `INSPECCION 2X` a `256×256` con `Y=242`): `B56–59` muestran chaqueta blanca continua y plana, pantalón negro limpio como en `B0`, sin motas ni ruido de tablero.
   - Unity EditMode/PlayMode: `NOT_RUN` (fuera de alcance). Sin ejecución de `git` ni modificaciones en `Assets/` (salvo la entrada en `AI_SESSION_LOG.md`), escenas ni `QuestSO`.