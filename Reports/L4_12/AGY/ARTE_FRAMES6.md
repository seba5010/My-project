# ARTE_FRAMES6 — Extensión de chaqueta blanca y sombreado plano en `andres_arica` B40–B47 (`fix_1222`)

**Fecha:** 2026-12-22  
**Alcance:** Trabajo exclusivo sobre `Reports/L4_12/FRAMES/fix_1222/andres_arica/` (`movimientos_rbchef_candidata.png` y `qa_strip_andres_arica.png`), sin modificar archivos de producto en `Assets/`, escenas, `QuestSO`, ni ejecutar Unity o `git`.

---

## Defectos corregidos (revisión de `ARTE_FRAMES5`)

1. **Largo de chaqueta blanca (`B40–B47`):** En `ARTE_FRAMES5`, la chaqueta blanca terminaba en la cintura (`y=85`) porque `N40–N47` tenían delantal negro desde `y=86`, dejando todo negro desde la cintura hacia abajo. Tomando como referencia la diferencia entre `N16` y `B16` (donde la chaqueta blanca baja hasta mitad del muslo, `y=101..102`, con basta redondeada y pantalón negro desde `y=103`), se extendió la chaqueta blanca de `B40–B47` hasta `y=101` (`B40, B41, B43, B44, B45, B47`) y `y=102` (`B42, B46`, por el descenso de 2 px del ciclo), con basta curva redondeada en los bordes y contorno oscuro de 1 px (`(36, 31, 29)`), dejando únicamente el pantalón (`y=103..113`) y zapatos (`y=110..121`) en negro.
2. **Eliminación de trama tipo tablero (dither):** En lugar de mapear píxel a píxel el ruido de luminancia de `N40–N47`, se aplicó sombreado plano por zonas en 4 tonos muestreados de la mediana de `B16`:
   - Blanco principal: `(246, 244, 244)`
   - Gris muy claro: `(214, 208, 208)`
   - Gris claro: `(180, 173, 175)`
   - Gris medio de pliegue: `(131, 123, 125)`
   - Contorno de basta/borde: `(36, 31, 29)`
   Con iluminación consistente desde arriba a la izquierda tanto en `B40–B43` (mirando a la izquierda) como en `B44–B47` (mirando a la derecha), sombra proyectada bajo brazo/bowl, pliegue horizontal limpio en cintura y pliegue vertical suave en la falda de la chaqueta.
3. **Preservación estricta:** Bowl, comida, cuchara, manos, antebrazos, cara, oreja, arete y pelo permanecieron intactos pixel a pixel respecto a `ARTE_FRAMES5`.

---

## Verificación visual realizada

- Regenerada `Reports/L4_12/FRAMES/fix_1222/andres_arica/qa_strip_andres_arica.png` (`1292×2958`) actualizando la fila `B 40-47 DESPUES` (`1:1`, línea roja `Y=121`) y las filas `2X FILA 5` (`B40–B43`) y `2X FILA 6` (`B44–B47`) en `INSPECCION 2X` (`256×256`, línea roja `Y=242`).
- Inspección visual directa (`read_file` en alta resolución) de `qa_strip_andres_arica.png` y recorte `2x`: chaqueta blanca continua hasta mitad del muslo con basta redondeada coherente con `B16`, sombreado plano de 4 tonos sin dither ni ruido, iluminación desde arriba a la izquierda, apoyo sólido sobre `Y=121` / `Y=242` y bowl/manos/cuchara/cara/pelo sin alteraciones.
- Unity EditMode/PlayMode: `NOT_RUN` (fuera de alcance). Sin ejecución de `git` ni cambios en `Assets/` (salvo la entrada obligatoria en `AI_SESSION_LOG.md`), escenas ni `QuestSO`.
