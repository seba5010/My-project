# ARTE_FRAMES5 — Reconstrucción limpia de `andres_arica` B40–B47 desde N40–N47 (`fix_1222`)

**Fecha:** 2026-12-22  
**Alcance:** Trabajo exclusivo sobre las hojas candidatas en `Reports/L4_12/FRAMES/fix_1222/` (`512×2048`, celdas `128×128`), sin modificar archivos de producto en `Assets/`, escenas, `QuestSO`, ni ejecutar Unity o `git`.

---

## Diagnóstico de los 6 personajes en `fix_1222/`

1. **`andres_arica` (`B40–B47` en `movimientos_rbchef_candidata.png`):** Confirmada la fragmentación reportada en la revisión de `ARTE_FRAMES4` (borde del bowl cortado, cuchara y antebrazo con píxeles sueltos y huecos en `INSPECCION 2X` filas 5 y 6). Las celdas equivalentes `N40–N47` de `movimientos_rnchef_candidata.png` están íntegras y comparten exactamente la misma pose y silueta (`y=16..121`).
2. **Resto de personajes (`andrea`, `bastian`, `dafne`, `diego_vallenar`, `mauricio`):** Inspeccionadas sus `qa_strip_*.png` a `2x` y verificadas sus celdas de cocción (`32–47`) en `fix_1222/`: no presentan poses fragmentadas ni cortes en bowl/cuchara/antebrazo (solo islas de `1–3 px` de suavizado en bordes), por lo que no requirieron reconstrucción desde hoja negra.

---

## Reconstrucción realizada en `andres_arica` (`B40–B47`)

- **Base geométrica idéntica (`N40–N47`):** Copiadas exactamente las celdas `N40–N47` (`movimientos_rnchef_candidata.png`) conservando sin alteraciones cara, cabello, arete, manos, antebrazo, bowl, cuchara y silueta completa.
- **Recoloración exclusiva de chaqueta desde paleta `B16`:**
  - Mapeados los tonos neutros oscuros de la chaqueta negra (`lum 14..52`) a la rampa de chaqueta blanca de `B16` (`lum 152..250`, tonos blancos con sombreado gris claro neutro-frío), preservando el sombreado por luminancia y los contornos oscuros (`lum < 14`).
  - Los ribetes rojos del cuello y puño de `N40–N47` fueron mapeados al detalle gris claro de costura/puño de la chaqueta blanca (`lum 168..212`).
- **Ajuste de pantalón y zapatos respecto a `B16`:**
  - **Zapatos (`y=107..121`):** En `N40–N47` eran beige/crema (`lum ~100..200`), mientras que en `B16` son negros (`lum 10..65`). Recolorados a calzado negro conservando el sombreado por luminancia.
  - **Pantalón/delantal (`y=86..106`):** Ajustados al negro profundo de `B16` (`lum 15..46`), coherente también con `B32–B35`.

---

## Verificación visual realizada

- Regenerada `Reports/L4_12/FRAMES/fix_1222/andres_arica/qa_strip_andres_arica.png` (`1292×2958`) actualizando la fila `B 40-47 DESPUES` (`1:1`, línea roja `Y=121`) y las filas `2X FILA 5` (`B40–B43`) y `2X FILA 6` (`B44–B47`) en `INSPECCION 2X` (`256×256`, línea roja `Y=242`).
- Inspección visual directa (`read_file` en alta resolución) de `qa_strip_andres_arica.png`: bowl, cuchara, manos y antebrazo completamente continuos y nítidos; chaqueta blanca sin restos negros ni rojos; pantalón y zapatos negros alineados a `B16`; apoyo sólido sobre `Y=121` / `Y=242`.
- Unity EditMode/PlayMode: `NOT_RUN` (fuera de alcance). Sin ejecución de `git` ni cambios en `Assets/` (salvo la entrada obligatoria en `AI_SESSION_LOG.md`), escenas ni `QuestSO`.
