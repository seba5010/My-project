# ARTE_ICONOS_RECETAS — Candidatos de Iconos Finales (H-04)

**Fecha:** 2026-12-22  
**Contexto:** `Reports/L4_12/PENDIENTES_LANZAMIENTO.md` §C y `Reports/L4_12/AGY/AUDIT_RECETAS_DATOS.md` §H-04.  
**Estado:** `ENTREGADA_PARA_REVISION` (candidatos en `Reports/L4_12/ICONOS_RECETAS/`, sin tocar `Assets/`, escenas ni `QuestSO`).

---

## 1. Diagnóstico de Assets Actuales

Inspeccionados los `.asset` en `Assets/_Projet/Resources/Recipes/`:

| Receta | Nombre | Sprite actual (`icon`, `cookingPhaseSprite`, `finishedDishSprite`) | Ingredientes en `.asset` | Estación (`requiredStation`) |
|---|---|---|---|---|
| `rec_cafe.asset` | Café de Filtro | `ing_leche.png` (`b843c9ac32214ac3bbb373932bf4477e`) | `ing_agua_potable` (1), `ing_cafe_molido` (1) | `4` (Cafetera) |
| `rec_tostadas.asset` | Tostadas | `65_loafbread.png` (`13772b4429730af4ab63c10011d9fdaa`) | `ing_bread` (1) | `14` (Tostadora) |
| `rec_bebida_manzana.asset` | Jugo de Manzana | `apple_red.png` (`053b1536ade995e4e8e797bb20f4c25e`) | `ing_apple` (2) | `13` (Juguera) |

---

## 2. Candidatos Generados

Todos los candidatos se renderizaron en lienzo `256×256` RGBA con iluminación direccional arriba-izquierda, 5–8+ tonos por material, sombra de contacto inferior y contorno cálido oscuro, reducidos a `64×64` RGBA mediante `Image.Resampling.LANCZOS`, siguiendo la referencia canónica `Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_completo_italiano.png` (Reglas 5, 6 y 7 de `AGENTS.md`).

1. **`Reports/L4_12/ICONOS_RECETAS/cand_rec_cafe.png`** (`64×64` RGBA, `1465` valores RGBA únicos)
   - Taza cerámica crema con banda terracota y platillo a juego en perspectiva 3/4, diferenciada de `rec_te.png` (porcelana floral azul).
   - Café oscuro con anillo de crema dorado, arco especular en la superficie líquida, sombra de contacto bajo el platillo y tres volutas de vapor caliente ascendente.
2. **`Reports/L4_12/ICONOS_RECETAS/cand_rec_tostadas.png`** (`64×64` RGBA, `1408` valores RGBA únicos)
   - Tabla artesanal de madera noble biselada 3D con veta cálida, dos rebanadas de pan tostado dorado y crujiente superpuestas con corteza oscura, textura porosa de miga tostada, trozo de mantequilla derritiéndose con brillo especular, migas sobre la tabla, sombra de contacto y vapor sutil de pan recién tostado.
3. **`Reports/L4_12/ICONOS_RECETAS/cand_rec_bebida_manzana.png`** (`64×64` RGBA, `1367` valores RGBA únicos)
   - Vaso de cristal cónico con base gruesa refractiva, jugo de manzana ámbar-dorado luminoso retroiluminado, dos cubos de hielo translúcidos, burbujas efervescentes, reflejos especulares verticales en el vidrio, rodaja de manzana roja fresca en el borde superior derecho y sombra de contacto (sin vapor, al ser bebida fría).

---

## 3. Verificación Visual Comparativa

- **Lámina:** `Reports/L4_12/ICONOS_RECETAS/lamina_recetas.png` (`1216×740` RGBA).
- Muestra cada candidato a `1×` (`64×64`), `4×` (`256×256` `NEAREST`) sobre fondo claro y `4×` sobre fondo oscuro (HUD / Recetario) junto a `rec_completo_italiano.png` (`4×`).
- Inspeccionada visualmente en alta resolución: bordes superiores elípticos limpios en taza y vaso, densidad de detalle y contraste cromático coherentes con `rec_completo_italiano.png`.

---

## 4. Pendientes para Integración (Requiere Aprobación del Dueño)

- Revisar `Reports/L4_12/ICONOS_RECETAS/lamina_recetas.png` y aprobar los tres candidatos.
- Tras aprobación: copiar a `Assets/_Projet/Art/Food/InUse/PreparedDishes/` con contrato Pixel Art (`PPU = 16`, `FilterMode = Point`, `Compression = None`), actualizar `icon`, `cookingPhaseSprite` y `finishedDishSprite` en `rec_cafe.asset`, `rec_tostadas.asset` y `rec_bebida_manzana.asset` (y `craft_cafe.asset` / `craft_bebida_manzana.asset` si aplica).

---

## 5. Corrección 2 — Rehacer `cand_rec_tostadas.png` (Revisión de Claude)

**Motivo:** `cand_rec_cafe.png` y `cand_rec_bebida_manzana.png` fueron aprobados sin cambios. `cand_rec_tostadas.png` resultaba plano frente a `rec_completo_italiano.png` por tener siluetas cuadradas y color amarillo uniforme.

**Mejoras aplicadas en `Reports/L4_12/ICONOS_RECETAS/cand_rec_tostadas.png` (`64×64` RGBA, `1495` valores RGBA únicos, pipeline `256×256` -> `64×64` `LANCZOS`):**
- **Tabla de madera 3D:** Perspectiva 3/4 con canto biselado extruido, vetas orgánicas, bisel iluminado arriba-izquierda, migas tostadas y sombra de contacto inferior.
- **Dos rebanadas con volumen real:** Silueta de pan de molde/hogaza abombada con borde irregular (no cuadrada), grosor 3D visible en la corteza inferior/lateral, corteza café tostada oscura con puntos irregulares de tueste y marcas diagonales de tostado sobre la miga.
- **Miga porosa y texturizada:** Gradiente cálido dorado-ámbar con ~95 alvéolos/poros de pan sombreados (interior tostado oscuro y labio de luz abajo-derecha) en 5–8+ tonos por material.
- **Mantequilla derritiéndose + toque chileno:** Rebanada frontal con trozo 3D de mantequilla, brillo especular blanco-crema, charco derretido translúcido y un hilo que escurre sobre el canto frontal; rebanada trasera con cucharada de mermelada roja brillante con semillas y reflejos especulares, más vapor sutil ascendente.
- **Verificación visual:** `Reports/L4_12/ICONOS_RECETAS/lamina_recetas.png` (`1216×740`) regenerada manteniendo intactos `cand_rec_cafe.png` y `cand_rec_bebida_manzana.png`, inspeccionada a `1×` y `4×` sobre fondo claro y oscuro junto a `rec_completo_italiano.png`.
