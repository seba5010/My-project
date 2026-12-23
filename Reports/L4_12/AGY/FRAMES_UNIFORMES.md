# FRAMES_UNIFORMES.md - Análisis de Defectos de Hojas por Uniforme

**Fecha**: 2026-12-19  
**Personajes analizados**: duvan, mauricio, sebas, seba, andres_arica, belial  
**Método**: Revisión de carpetas `Assets/_Projet/Generated/CharacterSprites/{char}` y `Assets/_Projet/Art/Animations/Characters/{char}`, más `grep` de `rnchef`/`rbchef` en `Assets/_Projet/Scripts`

---

## 1. duvan

**Ubicación**: `Assets/_Projet/Generated/CharacterSprites/duvan/`  
**Archivos**: `movimientos_rbchef_reconstructed.png`, `movimientos_rnchef_reconstructed.png`, `movimientos_rnormal_*.png`, `Extended/`  
**Art folder**: `Assets/_Projet/Art/Animations/Characters/duvan/` — Directorios: `Normal/`, `ChefBlack/`, `ChefWhite/`  
**Code reference**: `CharacterPipelineEditor.cs:281-282` — parsea `movimientos_rnchef.png` y `movimientos_rbchef.png`; `CharacterSO.cs:119-121` — define tooltips de controller Negro/Blanco

**Defecto**: El personaje tiene **ambas** variantes de uniforme de chef (`rbchef` y `rnchef`) en el mismo controller. El `REV_PERSONAJES.md` (línea 42) reporta: "Controlador chef mixto: rbchef + rnchef en mismo personaje". El CSV también señala "Perfil derecho en secuencia izquierda (rbchef: filas 20-27, rnchef: 24-27, Alta)" y "Mira izquierda en reposo derecho (rbchef: filas 24-27, Alta".

**¿Afecta al juego?** Sí. El controller mixto hace que el Animator pueda seleccionar el clip equivocado, mostrando el uniforme incorrecto durante gameplay. Los problemas de perfil (derecha cuando debería ser izquierda) afectan la dirección de mirada y movimiento del personaje, lo cual impacta la IA de desplazamiento y la visualización en tiempo real.

**Corrección mínima exacta**: Eliminar una de las dos variantes de chef. **Decisión**: Asignar **únicamente `rnchef` (ChefNegro)** o **`rbchef` (ChefBlanco)** según el diseño del personaje. Si el personaje debe cambiar de uniforme en tiempo de juego, esa lógica debe implementarse de forma explícita y no dejarla como configuration mixto accidental. Borrar el archivo/`carta` sobrante de la carpeta `Assets/_Projet/Generated/CharacterSprites/duvan/` y actualizar el controller Animator para referenciar solo una de las dos hojas. Conservar `rnormal` + `movimientos_rnormal` como sheet base.

**Gravedad real**: Media-Alta

---

## 2. mauricio

**Ubicación**: `Assets/_Projet/Generated/CharacterSprites/mauricio/`  
**Archivos**: Igual estructura que duvan (3 variantes + Extended)  
**Art folder**: `Assets/_Projet/Art/Animations/Characters/mauricio/` — Normal, ChefBlack, ChefWhite  
**Code reference**: Mismo `CharacterPipelineEditor.cs:281-282` y `CharacterSO.cs:119-121`

**Defecto**: Múltiples problemas críticos reportados en `REV_PERSONAJES.md` (línea 51):
- "Múltiples zonas above Y=119" — la base del sprite está 1+ píxel por encima de la línea de suelo (Y=119 reference), haciendo que los pies floten.
- "Coronilla recortada y plana" (filas 28-39)
- "Suela suspendida y pelo recortado" (fila 13)
- "Apoyo elevado al servir" (filas 57-59)
- "Perfil derecho en secuencia izquierda (rnchef: filas 17-19, 21-23, 25-27, 29-31, Alta)"
- "Perfil izquierdo intercalado en secuencia derecha (rnchef: filas 25-27, 27-29, 29-31, Alta)"
- "Controlador rbchef/rnchef mixto en mismo personaje"

**¿Afecta al juego?** Sí, críticamente. El Y-position incorrecto (base above Y=119) significa que el sprite de los pies no colisiona correctamente con el suelo; los "pies floating" son un problema visual y de colisión real. Los problemas de perfil indican direcciones de walk invertidas. El controller mixto rbchef/rnchef agrava la confusión de qué uniforme mostrar. Esto afecta tanto al arte como a la lógica de movimiento.

**Corrección mínima exacta**: 
1. **Fijar el Y-offset del sprite sheet** en `Assets/_Projet/Generated/CharacterSprites/mauricio/` para que la base del personaje alinee exactamente con Y=119 (la línea de suelo reference en QA). Los píxeles sobrantes deben recortarse o trasladarse al sheet base.
2. **Eliminar una variante de chef** del controller — mantener **únicamente `rnchef`** o **únicamente `rbchef`**, no ambos. El `REV_PERSONAJES.md` línea 155 nota: "CSV muestra mediciones para `mauricio,rnormal` pero el reporte de hallazgos menciona problemas de `rnchef` y `rbchef` perfil issues. Es probable que mauricio tenga las 3 variantes configuradas pero con arte defectuoso en todas ellas."
3. **Revisar los archivos PNG** en sí mismos: el arte (corte de coronilla, suela suspendida) es un problema del asset PNG original en `Assets/_Projet/Art/Animations/Characters/mauricio/`. Los PNGs son intocables por la regla 7.1 de AGENTS.md, pero el *meta* y el cálculo de PPU/offset pueden ajustarse para corregir la posición Y en Unity sin modificar el PNG físico.

**Gravedad real**: Crítica

---

## 3. sebas

**Ubicación**: `Assets/_Projet/Generated/CharacterSprites/sebas/`  
**Archivos**: `movimientos_rbchef_reconstructed.png`, `movimientos_rnchef_reconstructed.png`, `movimientos_rnormal_*.png`, `Extended/` (y `Extended/Animations/`)  
**Art folder**: `Assets/_Projet/Art/Animations/Characters/sebas/` — Normal, ChefBlack, ChefWhite  
**Code reference**: `UniversalCharacterReconstructionEditor.cs:149-156` — `Sheet(id, "rnchef")` y `Sheet(id, "rbchef")`; `CharacterPipelineEditor.cs:281-282`. El `REV_PERSONAJES.md` línea 57 detalla los problemas.

**Defecto**: El personaje tiene **4 variantes** de hoja (`rnormal` + `extended` + `rbchef` + `rnchef`), lo cual es inusual. `REV_PERSONAJES.md` línea 57 reporta:
- "Cocina a la izquierda entre poses derechas (rnormal: filas 44-46, rbchef: 44-46, rnchef: 44-46, Alta)" — el animator está mostrando perfil izquierdo cuando debería mostrar derecho en cocinar.
- "Alterna perfil y espalda durante salto (extended: filas 20-23, Alta)" — rigging issue: durante el salto el sprite cambia entre perfil y espalda de forma inesperada.
- "Salto frontal en fila derecha (extended: filas 28-31, Alta)"
- "Profile/back alternation during jump indicates rigging issue"

**¿Afecta al juego?** Sí, alta gravedad. Los states del Animator están conflictivos: el personaje puede reproducir la animación de cocina mostrando el perfil incorrecto, o el salto puede mostrarse como frontal en lugar de lateral. El rigging issue significa que el skeleton/animation setup no está consistente entre las variantes. Esto hace que el comportamiento del personaje sea impredecible en gameplay.

**Corrección mínima exacta**: 
1. **Limpiar el Animator Controller** — remover states duplicadas o conflictivas. Decidir el rol del personaje: si es **Player/Helper**, asignar **únicamente una variante de chef** (rnchef O rbchef) y remover la otra. Si es **Cliente**, mantener solo `rnormal` + `movimientos_rnormal` y remover `rbchef`/`rnchef` del controller.
2. **Si sebas es Player/Helper**: Mantener el controller con **solo una** de las dos variantes de chef (elección de diseño, no mixto). Borrar el archivo de la variante sobrante.
3. **Si sebas es Cliente**: Remover `rbchef_reconstructed.png` y `movimientos_rnchef_reconstructed.png` del folder `Assets/_Projet/Generated/CharacterSprites/sebas/`. El personaje debe usar exclusivamente `rnormal` + `movimientos_rnormal`.
4. **Verificar el Y-offset** en el mismo sebas sheet — los "áreas above Y=119" también deben corregirse alineando la base con la línea de suelo.

**Gravedad real**: Alta

---

## 4. seba (distinto de sebas)

**Ubicación**: `Assets/_Projet/Generated/CharacterSprites/seba/`  
**Archivos**: `movimientos_rbchef_reconstructed.png`, `movimientos_rnchef_reconstructed.png`, `movimientos_rnormal_*.png`, `Extended/`  
**Art folder**: `Assets/_Projet/Art/Animations/Characters/seba/` — Normal, ChefBlack, ChefWhite  
**Code reference**: Mismo `CharacterSO.cs` y `CharacterPipelineEditor.cs`  
**REV_PERSONAJES.md línea 56**: "seba: ~15%, ⚠️ Extended profile issues, extended + rbchef + rnchef (3 variants), - Perfil derecho en secuencia izquierda (extended: filas 11, 57-59, Alta), - Gesto hacia derecha en conversación izquierda (extended: fila 58, Media)"

**Defecto**: 3 variantes (`extended` + `rbchef` + `rnchef`). El problema es en la hoja `extended`: "Perfil derecho en secuencia izquierda" significa que los frames de perfil están mapeados inversamente (derecha cuando debería ser izquierda). "Gesto hacia derecha en conversación izquierda" idéntico problema en frames de conversación.

**¿Afecta al juego?** Parte sí. Para el personaje del jugador, direcciones de perfil invertidas son visualmente notorias y afectan la percepción de control. No es un bug de colisión, pero rompe la expectativa de que "mirar a la derecha" se corresponda con el input visual. Media gravedad porque el personaje sigue siendo jugable, pero con arte incorrecto.

**Corrección mínima exacta**: 
1. **Reordenar los frames en la hoja `Extended`** — el cálculo de celdas usa `cellWidth = texture.width / 4` y `cellHeight = texture.height / 16` (CHARACTERS.md §3). El problema de "derecha/izquierda invertido" sugiere que el order de frames en la grid 4×16 está swapped horizontalmente. Corregir el mapeo de índices de celda en el código o reimportar el sheet con el order correcto de sprites.
2. **Definir uniforme de chef consistente** — asignar **`rnchef` O `rbchef`** y eliminar la variante sobrante de la carpeta `Assets/_Projet/Generated/CharacterSprites/seba/`. No mantener ambos sin necesidad.
3. **Verificar que `movimientos_rnormal.png`**, `movimientos_rnchef.png` y `movimientos_rbchef.png` tengan el order de frames consistente (fila 1-4: Down, fila 5-8: Left, fila 9-12: Up, fila 13-16: Right según CHARACTERS.md §4).

**Gravedad real**: Media

---

## 5. andres_arica

**Ubicación**: `Assets/_Projet/Generated/CharacterSprites/andres_arica/`  
**Archivos**: `movimientos_rbchef_reconstructed.png`, `movimientos_rnchef_reconstructed.png`, `movimientos_rnormal_*.png`  
**Art folder**: `Assets/_Projet/Art/Animations/Characters/andres_arica/` — Normal, ChefBlack, ChefWhite  
**Code reference**: `GameDataValidatorEditor.cs:274` — "NOMENCLATURA AMBIGUA DETECTADA"; `CHARACTERS.md §3` — define `rbnormal` no estándar; `CharacterSO.cs:11-14` — claves oficiales rnormal/rnchef/rbchef  
**REV_PERSONAJES.md línea 30**: "andres_arica: ~15%, ⚠️ Base Y=119-120 (1px sobre guía), rnormal + rbnormal (no estándar), - Perfil derecho en secuencia izquierda (extended: fila 26), - `rbnormal` no es `rbchef` (convención violada)"

**Defecto**: Dos problemas:
1. El CSV/lista reporta `rbnormal` en lugar de `rbchef`. `CHARACTERS.md` sección 2 define las claves oficiales: `rnchef` = Ropa Negra de Chef, `rbchef` = Ropa Blanca de Chef. `rbnormal` **no es una clave válida** según la convención.
2. La base Y está 1px sobre la guía (Y=119-120 vs Y=119 reference), minúsculo pero técnico.

**¿Afecta al juego?** Essencialmente **solo nombre**. El archivo `rbnormal.png` no sigue la convención oficial, pero si el codebase lo lee correctamente, el sprite puede seguir funcionando. El offset de 1px en Y es estético y no rompe colisiones. El problema real es la violación de la convención de nombres establecida en `CHARACTERS.md §2` y `AGENTS.md Regla 4.5`.

**Corrección mínima exacta**: 
1. **Renombrar `rbnormal` a `rbchef`** en la carpeta `Assets/_Projet/Generated/CharacterSprites/andres_arica/` y en `Assets/_Projet/Art/Animations/Characters/andres_arica/`. Esto hace que la nomenclatura coincida con `CHARACTERS.md §3`: preview `<personaje>_rbchef.png` y spritesheet `movimientos_rbchef.png`.
2. Si el personaje **no** debe tener uniforme de chef blanco, **eliminar** `movimientos_rbchef_reconstructed.png` y `movimientos_rnchef_reconstructed.png` y mantener solo `rnormal` + `movimientos_rnormal`. El `andres_arica` está catalogado como cliente (CSV línea 122: "andres_arica: rnormal + rbnormal (no rnchef/rbchef) - **Cliente**"), así que la corrección más coherente es remover las variantes de chef que no corresponden a su rol.
3. Ajustar el Y-offset base en 1px si se desea perfeccionamiento estético, pero esto no es bloqueante.

**Gravedad real**: Media (principalmente convenio de nombres)

---

## 6. belial

**Ubicación**: `Assets/_Projet/Generated/CharacterSprites/belial/`  
**Archivos**: `movimientos_rbchef_reconstructed.png`, `movimientos_rnchef_normalized.png`, `movimientos_rnchef_reconstructed.png`, `movimientos_rnormal_*.png`, `Extended/`  
**Art folder**: `Assets/_Projet/Art/Animations/Characters/belial/` — Normal, ChefBlack, ChefWhite  
**Code reference**: `CharacterSO.cs:119-121` — define tooltips de controller Negro/Blanco; `UniversalCharacterReconstructionEditor.cs:149-156` — `Sheet(id, "rnchef")` y `Sheet(id, "rbchef")`  
**REV_PERSONAJES.md línea 32**: "belial: ~15%, ✅ Base Y=121, rnormal/rnchef/rbchef (3 variants), - Movimiento singular 'movimiento_rnormal' vs 'movimientos_rnormal' (inconsistencia naming), Baja"

**Defecto**: Único defecto reportado es el **nombre**: `'movimiento_rnormal'` (singular) en lugar de `'movimientos_rnormal'` (plural), que es la convención establecida en `CHARACTERS.md §3` donde todos los sheets animados usan el sufijo plural `movimientos_`. Este es el único personaje en el reporte con este problema de nomenclatura aislada.

**¿Afecta al juego?** **No**. Es puramente un problema de nomenclatura. El controller Animator y los clips están asignados correctamente; el nombre del archivo solo no sigue la convención estándar. No hay problemas de Y-position, perfil, corte de cabello, ni confusión de uniformes. El personaje funciona correctamente en gameplay.

**Corrección mínima exacta**: 
1. **Renombrar `movimiento_rnormal.png` a `movimientos_rnormal.png`** en `Assets/_Projet/Generated/CharacterSprites/belial/` (y en `Assets/_Projet/Art/Animations/Characters/belial/` si el archivo existe con nombre singular).
2. Actualizar cualquier referencia en el `Animator Controller` o editor scripts si es necesario, pero el clip en sí ya está asignado correctamente; solo cambia el nombre de archivo.
3. Verificar consistencia: los otros clips del personaje ya usan `movimientos_` (plural), por lo que este cambio deja el set coherente.

**Gravedad real**: Baja

---

## Resumen Ejecutivo

| Personaje | Defecto Principal | Afecta Juego? | Gravedad Real | Corrección Mínima |
|-----------|-------------------|---------------|---------------|-------------------|
| **duvan** | Controller mixto rbchef+rnchef | Sí | Media-Alta | Eliminar una variante de chef; asignar una sola |
| **mauricio** | Y-position incorrecto + mixto rbchef/rnchef + arte cortado | Sí | Crítica | Fijar Y-offset a 119; eliminar variante de chef sobrante |
| **sebas** | 4 variantes conflictivas + animator rigging issues | Sí | Alta | Limpiar controller; definir rol único; remover variants sobrantes |
| **seba** | Profile direction inverted en extended | Parcial | Media | Reordenar frames en extended; definir uniforme único |
| **andres_arica** | `rbnormal` en vez de `rbchef` | No (solo nombre) | Media | Renombrar a `rbchef` o remover variantes de chef |
| **belial** | `movimiento_rnormal` vs `movimientos_rnormal` | No | Baja | Renombrar archivo a convención plural |

---
*Reporte generado a partir de análisis de spritesheets, convención CHARACTERS.md y AGENTS.md Regla 4.5. Archivo:LINEA referencia la ubicación del defecto o la convención violada.*