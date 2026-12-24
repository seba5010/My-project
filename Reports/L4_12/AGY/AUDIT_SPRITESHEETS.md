# Auditoría Detallada de Spritesheets de Movimiento (`AUDIT_SPRITESHEETS`)

- **Fecha**: 2026-12-23
- **Alcance**: 139 hojas de movimiento (8,896 celdas) — 41 personajes en `Assets/_Projet/Generated/CharacterSprites/{id}/` (109 hojas `*_reconstructed.png` de `512x2048`) y 3 candidatos en `Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/Personajes_Nuevos/{luife,valentin,maria}/` (30 hojas `movimientos_*.png`).
- **Métricas completas**: [audit_spritesheets.csv](file:///D:/escritorio/juego%20creado/My%20project/Reports/L4_12/AGY/audit_spritesheets.csv)
- **Láminas comparativas 3x NEAREST**: `Reports/L4_12/AGY/audit_sprites/{id}.png`

---

## 1. Línea Base del Elenco Aprobado (`mario`, `conny`, `camilo`, `nico`, `rafa`, `dana`, `belial`)

Mediana calculada sobre celdas `0..31` de `movimientos_rnormal_reconstructed.png` (alfa > 50):

| Métrica | Mediana Aprobada | Rango Observado Normal |
| --- | ---: | --- |
| Altura de figura (`height`) | `105.0 px` | `102..110 px` (idle ~102, caminata ~106–110) |
| Margen inferior (`16..31`) | `6.0 px` | `6 px` estricto |
| Largo de cuello (`neck_len_px` / `nl4`) | `1.0 px` / `6.0 px` | `0..9.5 px` (0 en pelo largo; 4–5 px en `mario`/`camilo`) |
| Fracción cabeza/figura (`head_frac`) | `0.433` | `0.385..0.577` |
| Desfase X cabeza-hombros (frente/espalda) | `1.00 px` | `0.50..2.25 px` |

> **Nota sobre falsos positivos descartados tras revisión visual a 3x**: En vistas de perfil (`r4..r7`) y en personajes con pelo largo, gorro o mochila (`amelia`, `conny`, `dana`, `duvan`, `elena`, `jorge`, `juan`, `marina`, `mauricio`, `millaray`, `nikol`, `seba`, `sebas`, `zack`), la métrica automática de `HOFF` (desfase X) y `NECK` (estrechamiento bajo el pelo/cuello de camisa) se dispara por el volumen de la mochila o la silueta del cabello. Todos esos casos fueron revisados a 3x y **descartados** cuando la anatomía real era correcta.

---

## 2. Hallazgos Confirmados (Ordenados por Gravedad)

| Gravedad | Personaje | Hoja | Celdas | Defecto | Evidencia | Arreglo sugerido |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **CRÍTICA** | `cand_luife`, `cand_valentin`, `cand_maria` | `*_realista.png` (9 hojas) | `0..63` | Formato y proporción no-chibi incompatibles | Dimensiones `682x2048` (no `512x2048`), `height=111 px`, `bm=8 px` en `16..31`, proporción realista | Descartar variantes `*_realista.png` del pipeline jugable; usar solo las versiones chibi `512x2048`. |
| **CRÍTICA** | `gabriel`, `jerry`, `luis_oscar`, `reinaldo` | `rnormal`, `rnchef`, `rbchef` (12 hojas) | `0..31` | Proporción semi-realista (no chibi), sin rebote de caminata y filas 4/5 invertidas | `height=111 px` constante (`w_dh=0`), cabeza pequeña respecto al cuerpo (`gabriel` con cuello largo `12–13 px`, `reinaldo` `10 px` en perfil). En `c16` (`r4`) miran a la derecha mientras `mario` mira a la izquierda (`r4`/`r5` invertidas). | Reescalar/reconstruir a proporción chibi (`102–106 px`), añadir rebote vertical de caminata y corregir orientación de fila 4 (izq) y fila 5 (der). |
| **CRÍTICA** | `andres_arica` | `rnormal`, `rnchef`, `rbchef` | `r0`, `r1c0`, `r2`, `r4`, `r5` (`c1..c4, c9, c17..c20`) | Filas congeladas y caminata derecha duplicada de izquierda | `rnormal`: `r0` y `r2` estáticas (`STATIC_ROW`), `c4==c0`. En las 3 hojas: `c17..c19` duplicados consecutivos de `c16` y `c20==c16` (`CROSS_ROW_DUP`: camina mirando a la izquierda en fila derecha). | Generar los 4 frames reales de caminata derecha (`c20..c23`) espejando/redibujando desde izquierda y restaurar animación en `r0`, `r2` y `r4`. |
| **CRÍTICA** | `bastian` | `rnchef`, `rbchef` | `16..20`, `22`, `30` | Caminata congelada, fila derecha duplicada y margen inferior incorrecto | `c17..c19` son `WALK_CONSEC_DUP` de `c16`, `c20==c16` (`CROSS_ROW_DUP`: mira a la izquierda en fila 5), `rbchef` tiene `bm=8 px` en `16..27` (`rnchef` `bm=7` en `c22,c30`). | Regenerar fases de caminata izquierda (`16..19`) y derecha (`20..23`) y bajar sprite 2 px para `bm=6`. |
| **CRÍTICA** | `benja_bacaba` | `rnchef`, `rbchef` | `16..31` | Caminata congelada, fila derecha duplicada y personaje flotando | `c17..c19` son `WALK_CONSEC_DUP` de `c16`, `c20==c16` (`CROSS_ROW_DUP`), y `bm=8 px` en casi toda la caminata (`16..27`). | Regenerar frames de caminata en ambas direcciones y alinear pies a `bm=6 px`. |
| **CRÍTICA** | `andrea` | `rbchef` (y `rnchef`) | `16..20`, `22`, `30` | Caminata derecha/izquierda rota en `rbchef` y salto brusco en `rnchef` | `rbchef`: `c17..c19` duplicados de `c16`, `c20==c16` (`CROSS_ROW_DUP`), `bm=7` en `22..23, 30..31`. `rnchef`: `walk_dh=6` en `c25,c27` y `bm=7` en `c30`. | Regenerar caminata de `rbchef` (`r4`, `r5`) y suavizar salto de altura en `rnchef`. |
| **ALTA** | `cand_luife` | `movimientos_rnormal.png`, `rnchef.png`, `rbchef.png` (y `*_chibi_v1.png`) | `0..31` | **Cuello demasiado largo y delgado** | Confirmado visualmente a 3x: `neck_len_px=7–13 px` (`rnormal` 8–10.5 px, `rbchef` 9–13 px), `height=108 px`. En `*_chibi_v2.png` mejora (`4.5–5.5 px`, `H=102`), aunque en `rnormal_chibi_v2` mantiene mano pegada al cuello/audífonos. | Usar `*_chibi_v2` como base y corregir brazo derecho en `rnormal_chibi_v2` para que repose natural sin tapar cuello. |
| **ALTA** | `amaro` | `rnormal`, `rnchef`, `rbchef` | `r0`, `r2`, `c17..c20` | Filas idle estáticas, caminata derecha duplicada y artefacto gris en cintura | `r0` y `r2` son `STATIC_ROW`; en `rnchef` y `rbchef` `c20==c16` (`CROSS_ROW_DUP`), `c17..c19` duplicados y aparece un bulto gris detrás de la cadera en `c20`. | Limpiar artefacto gris detrás de la cadera en `rnchef`/`rbchef` y generar caminata derecha real (`c20..c23`). |
| **ALTA** | `carlos` | `rnchef`, `rbchef`, `rnormal` | `16..31` | Caminata derecha duplicada en chef y margen inferior inconsistente | `rnchef`/`rbchef`: `c20==c16`, `c17==c16`, `bm=7..8 px`. `rnormal`: `bm` oscila entre `5, 6, 7, 8, 9 px` en `16..31`. | Regenerar fila 5 (`c20..c23`) en `rnchef`/`rbchef` y normalizar `bm=6 px` en las 3 hojas. |
| **ALTA** | `dana` | `rnchef`, `rbchef` | `16..20` | Caminata congelada y fila derecha duplicada de izquierda en variantes chef | `c17..c19` son `WALK_CONSEC_DUP` de `c16` y `c20==c16` (`CROSS_ROW_DUP` mirando a la izquierda). (`rnormal` está limpio). | Regenerar filas `r4` y `r5` en `rnchef` y `rbchef` usando `rnormal` como referencia de pose. |
| **ALTA** | `cand_valentin` | `movimientos_*.png` y `*_chibi_v1.png` | `c20`, `0..31` | Orientación repetida en `r5` (`c20` mira a la izquierda) y cuello largo en `chibi_v1` | En `rnormal`/`rbchef` `c20` mira a la izquierda igual que `c16` (y `rnormal c20` muestra talón fantasma atrás). `*_chibi_v1` tiene cuello largo (`10 px`). | Corregir orientación de `r5` (`c20..c23` hacia la derecha) y descartar `*_chibi_v1`. |
| **ALTA** | `cand_maria` | `movimientos_*.png` y `*_chibi_v1.png` | `c20..c23` | Orientación repetida en `r5` (mira a la izquierda) y desplazamiento X amplio | En `rnormal`/`rbchef` `c20` mira a la izquierda igual que `c16`; `W_DCX=6.5–7.5 px` en `chibi_v1` por vuelo de pelo. | Espejar/redibujar `r5` (`c20..c23`) mirando a la derecha y centrar pivote de caminata. |
| **MEDIA** | `diego_serena` | `rbchef` (y `rnchef`) | `16..23` | Restos de chaqueta oscura en cuello/pecho de filipina blanca y `bm=7` | En `rbchef c16, c17, c20` se ven píxeles oscuros/cafés de la chaqueta normal sobre el pecho superior blanco; `bm=7 px` en `c16, c20`. | Limpiar restos de chaqueta normal en pecho de `rbchef` y ajustar `bm=6 px`. |
| **MEDIA** | `diego_vallenar` | `rbchef`, `rnchef` | `c21`, `c26`, `c20` | Mancha gris en mano/cadera (`rbchef c21`) y duplicado consecutivo (`rnchef c26`) | `rbchef c21` tiene ligero emborronamiento gris en el borde de la filipina; `rnchef c26==c25` y `bm=7`. | Limpiar contorno de `rbchef c21`, diferenciar `rnchef c26` y ajustar `bm=6`. |
| **MEDIA** | `juan` | `rnormal`, `rnchef`, `rbchef` | `16..31` | Desalineación vertical en caminata (`bm=5..9 px`) | En `rnormal` el margen inferior varía `5, 6, 7, 8, 9 px` en `16..31`; `c26==c25` en `rbchef`. | Alinear todos los pies de `16..31` a `bm=6 px`. |
| **MEDIA** | `mauricio` | `rnchef`, `rbchef`, `rnormal` | `16..31` | Margen inferior inconsistente (`5..8 px`) y frames duplicados | `rnchef`: `bm=5` en `16..23` y `7` en `28..31`; `rbchef`: `bm=8` en `16..23`; `c18==c17` y `c26==c25`. | Normalizar `bm=6 px` en `16..31` y restaurar paso intermedio en `c18, c26`. |
| **MEDIA** | `sebas` | `rnormal`, `rnchef`, `rbchef` | `16..23` | Margen inferior elevado (`bm=7..8 px`) en caminata lateral | `bm=7` en `16..19` y `bm=8` en `20..21` en las 3 hojas (`c26==c25` en `rnormal`). | Bajar frames `16..23` 1–2 px para fijar `bm=6 px`. |
| **MEDIA** | `tori` | `rnormal`, `rnchef`, `rbchef` | `16..31` | Margen inferior bajo (`bm=5 px`) en fila 4 y ligero alargamiento de cuello en `rbchef` | `bm=5 px` en `16..23` de las 3 hojas; en `rbchef c16, c20` la cabeza se ve ligeramente elevada sobre la filipina blanca. | Subir 1 px los frames con `bm=5` a `bm=6` y asentar 1–2 px la cabeza en `rbchef` lateral. |
| **MEDIA** | `alex` | `rnormal`, `rnchef`, `rbchef` | `16..31` | Margen inferior `bm=7 px` en varias celdas de caminata | `rnormal` (6 celdas), `rbchef` (3 celdas), `rnchef` (2 celdas) con `bm=7` y `c26==c25` en `rnchef`. | Bajar 1 px las celdas con `bm=7` para cumplir `bm=6 px`. |
| **MEDIA** | `luis` | `rnormal`, `rnchef`, `rbchef` | `c17`, `c25` | Frame consecutivo duplicado en caminata (`c17==c16`, `c25==c24`) | Arte visual y logo `Uppi` muy limpios, pero `c17==c16` y `c25==c24` provocan micro-pausa al caminar. | Generar variación de paso en `c17` y `c25`. |
| **BAJA** | `amelia` | `rnormal` | `16..23`, `26` | Margen inferior `bm=10` en `c16` y `bm=7` en `18..23` | `c16` flota 4 px (`bm=10`), `18..23` `bm=7`, `c26==c25`. Arte facial/pelo correcto. | Bajar `c16` 4 px y `18..23` 1 px hasta `bm=6 px`. |
| **BAJA** | `belial`, `nico`, `nikol`, `seba`, `zack` | `rnormal`, `rnchef`, `rbchef` | `16..31` | Variaciones menores de `bm` (`5` o `7 px`) y 1–2 duplicados `c18/c26` | `belial` (`bm=5/7`), `nico` (`bm=7` en 4 celdas), `nikol` (`bm=7` en `c23,c29`), `seba` (`bm=7` en 5 celdas), `zack` (`bm=7` en `rnormal`). | Ajustar ±1 px al piso (`bm=6 px`) en las celdas puntuales. |
| **BAJA** | `camilo`, `conny`, `lucas`, `millaray`, `rafa`, `bruno`, `jorge`, `tomas` | `rnormal` / chef | 1–3 celdas en `16..31` | Micro-observación de ±1 px (`bm=7`) o 1 duplicado `c18`/`c26` | `camilo` (`c23:bm=7`), `millaray` (`c18:bm=7`), `conny` (1 celda `bm=7`), `rafa` (`c16,17,20:bm=7`), `lucas` (`c29:bm=7`), `jorge` (`rnchef c16:bm=7`), `bruno` (`c18,26` dup), `tomas` (`c26` dup). | Opcional: ajustar 1 px a `bm=6` en esas celdas puntuales. |

---

## 3. Personajes SIN Problemas

Los siguientes personajes pasaron todas las métricas estructurales, de proporciones, de margen inferior (`bm=6` en `16..31`) y la revisión visual a 3x sin defectos ni alertas reales:

1. **`elena`** (`movimientos_rnormal_reconstructed.png`)
2. **`erin`** (`rnormal`, `rnchef`, `rbchef`)
3. **`marina`** (`movimientos_rnormal_reconstructed.png`)
4. **`mario`** (`rnormal`, `rnchef`, `rbchef` — referencia aprobada)
5. **`maty_hermano`** (`rnormal`, `rnchef`, `rbchef`)
6. **`sofia`** (`movimientos_rnormal_reconstructed.png`)
