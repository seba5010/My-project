# ARTE_DIEGO_SERENA — Corrección candidata de Diego Serena (`fix_1222`)

**Fecha:** 2026-12-22  
**Alcance:** Trabajo exclusivo sobre hojas candidatas en `Reports/L4_12/FRAMES/fix_1222/diego_serena/` (`512×2048`, celdas `128×128`, pivote `BottomCenter`), sin modificar archivos de producto en `Assets/`, escenas, `QuestSO`, ni ejecutar Unity o `git`.

---

## 1. Diagnóstico y causa raíz

1. **Hoja chef blanco (`Assets/_Projet/Generated/CharacterSprites/diego_serena/movimientos_rbchef_reconstructed.png`, celdas `B00–B63`):**
   - La hoja blanca original había sido generada recolorando `movimientos_rnchef_reconstructed.png` únicamente dentro de una banda vertical acotada (`y = 65..102`).
   - Como consecuencia, en todas las filas quedó una franja negra horizontal en la parte superior de la chaqueta (hombros, cuello y parte alta del pecho, `y = 50..72`), y en las poses de cocina y servicio (`B32–35`, `B40–47`, `B56–59`) el blanco invadió el bol metálico y el plato.
2. **Hoja normal (`Assets/_Projet/Generated/CharacterSprites/diego_serena/movimientos_rnormal_reconstructed.png`, celdas `R56–R59`):**
   - `R56–R59` (`CarryServe`) estaban sobreescaladas (`h = 112..114` frente a `h = 102` en `R00` y `h = 108` en `R24`) y presentaban un corte plano en la coronilla (`y = 8`) en `R56` y `R57` heredado de `movimientos_rnormal_normalized.png`.
3. **Hoja extendida (`Assets/_Projet/Generated/CharacterSprites/diego_serena/Extended/movimientos_extended_reconstructed.png`, celdas `E24–E31`, `Jump`):**
   - `E25` (`Jump_Left` ascendente) era idéntica a `E29` y miraba a la derecha; `E28` (`Jump_Right` salida) miraba a la izquierda.

---

## 2. Correcciones aplicadas en las candidatas

| Archivo candidato (`512×2048`) | Celdas | Qué se corrigió |
|---|---|---|
| `Reports/L4_12/FRAMES/fix_1222/diego_serena/movimientos_rbchef_candidata.png` | `B00–B63` | Reconstrucción completa desde `movimientos_rnchef_reconstructed.png` (`N00–N63`) mediante segmentación por componentes conexos de tela oscura (`lum 16..72`, `chroma < 24`, `y = 48..y_bot`) y vecindad de ribetes rojos del cuello/puños, recoloreando **únicamente la chaqueta y delantal** con la paleta blanca plana de 4 tonos de `B00` (`(232,230,227)`, `(212,209,205)`, `(184,180,176)`, `(146,141,138)`), **sin dither**. Se eliminó por completo la franja negra superior y se preservaron intactos pelo, cara, contornos, pantalones, zapatos, bol metálico, cuchara y plato. |
| `Reports/L4_12/FRAMES/fix_1222/diego_serena/movimientos_rnormal_candidata.png` | `R56–R59` | Reescaladas proporcionalmente (`Image.NEAREST`) para igualar la escala de reposo (`R56/R59`: `h=105/103`, `y=17..121` / `19..121`; `R57/R58`: `h=108/107`, `y=14..121` / `15..121`) manteniendo los pies apoyados en `Y=121`. Restaurada la coronilla redondeada de `R56` desde `R00` y de `R57` desde `R24`. |
| `Reports/L4_12/FRAMES/fix_1222/diego_serena/movimientos_extended_candidata.png` | `E25`, `E28` | `E25` (`Jump_Left` ascendente) generada mediante reflejo horizontal limpio de `E29` (`h=89`, `y=22..110`), creando una fase ascendente izquierda propia distinta del ápice `E26`. `E28` (`Jump_Right` salida) generada mediante reflejo horizontal limpio de `E24` (`h=85`, `y=36..120`) mirando a la derecha. |

---

## 3. Verificación visual y medidas (`qa_strip_diego_serena.png`)

- Generada `Reports/L4_12/FRAMES/fix_1222/diego_serena/qa_strip_diego_serena.png` (`1180×4186`) con filas `ANTES` y `DESPUES` (1:1 con línea roja en `Y=121`), medidas `h` e `y0..y1` por celda, y sección `INSPECCION 2X` (`256×256` con línea roja en `Y=242`).
- Inspección visual directa (`read_file` en alta resolución):
  - `B00–B63`: chaqueta blanca continua desde el cuello/hombros hasta la basta en todas las direcciones y acciones; cero franja negra superior y cero blanco sobre bol o plato.
  - `R56–R59`: coronilla redondeada recuperada en `R56` y `R57`, escala coherente con `R00`/`R24` y apoyo exacto en `Y=121`.
  - `E24–E31`: ciclo `Jump_Left` (`24, 25, 26, 27`) y `Jump_Right` (`28, 29, 30, 31`) con 4 fases distintas y orientación coherente en cada dirección.
- Unity EditMode/PlayMode: `NOT_RUN` (fuera de alcance). Sin ejecución de `git` ni modificaciones en `Assets/` (salvo la entrada obligatoria en `AI_SESSION_LOG.md`), escenas ni `QuestSO`.
