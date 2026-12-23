# FRAMES_MARCHA - Corrección de marchas invertidas (lucas y tomas)

**Proyecto**: Villa del Chef (Unity 6) - directorio `D:\escritorio\juego creado\My project`  
**Fecha**: 2026-12-18  
**Referencia**: Reports/L4_12/AGY/REV_PERSONAJES.md (§ "Personajes con marchas invertidas")

## Estado actual (preliminar)

Según REV_PERSONAJES.md:
- **lucas**: Marchas izquierda y derecha intercambiadas en `rnormal` (filas 20-31). Personaje `rnormal` ONLY (cliente). Gravedad Alta.
- **tomas**: Camina a la izquierda en la marcha derecha en `rnormal` (filas 28-31). Personaje `rnormal` ONLY (cliente). Gravedad Alta.
- **carlos**: personaje sano de referencia (`rnormal` + `rnchef` + `rbchef`, sin problemas significativos).

## Requisitos del Director

- Unity está corriendo pruebas: **NO escribir nada dentro de `Assets/`**.
- Todo lo producido va a `Reports/L4_12/FRAMES/fix_1219/{lucas|tomas}/` con el mismo nombre de archivo que reemplazaría.
- Prohibido: git, instalar paquetes, ejecutar Unity, tocar comida protegida (Lotes 01-08), Gabriela Mistral, Torre Bauer.
- Hojas: celdas de 128x128 px (`movimientos_*_rnormal_reconstructed.png`).

## Estado actual (aplicado)

1. Lectura de clips `.anim` de carlos (referencia sana), lucas y tomas (Walk_Left, Walk_Right): **completada**.
   - `carlos` (referencia sana, GUID `010558b0d40df0a48b3c5c831511fc54`):
     - Walk_Left → celdas 20-23 (fila 5): `-4097046689594216652, -3860525225209298313, -3731488521699769605, 721286384080084234`
     - Walk_Right → celdas 28-31 (fila 7): `-4391755414555357524, -7922052564828584093, -8807395357827863228, 3492959037297534313`
   - `lucas` y `tomas` tenían la **misma asignación interna** que carlos (Walk_Left = celdas 20-23, Walk_Right = celdas 28-31), por lo que sus hojas de sprites tienen las filas 5 y 7 intercambiadas respecto a carlos.

2. Corrección mínima decidida: **intercambiar los fileID de sprite entre Walk_Left y Walk_Right** en los `.anim` de lucas y tomas (no se toca `Assets/`; no se modifica la hoja).

3. Archivos corregidos escritos en `Reports/L4_12/FRAMES/fix_1219/{lucas|tomas}/` (cada uno conserva su propio GUID de hoja):
   - `Reports/L4_12/FRAMES/fix_1219/lucas/Walk_Left.anim` → GUID `424c09fe7b7a670459e0251cd449a6c1`, fileIDs `-4391755414555357524, -7922052564828584093, -8807395357827863228, 3492959037297534313`
   - `Reports/L4_12/FRAMES/fix_1219/lucas/Walk_Right.anim` → GUID `424c09fe7b7a670459e0251cd449a6c1`, fileIDs `-4097046689594216652, -3860525225209298313, -3731488521699769605, 721286384080084234`
   - `Reports/L4_12/FRAMES/fix_1219/tomas/Walk_Left.anim` → GUID `3259b481795bcef429c570bd62644fd3`, fileIDs `-4391755414555357524, -7922052564828584093, -8807395357827863228, 3492959037297534313`
   - `Reports/L4_12/FRAMES/fix_1219/tomas/Walk_Right.anim` → GUID `3259b481795bcef429c570bd62644fd3`, fileIDs `-4097046689594216652, -3860525225209298313, -3731488521699769605, 721286384080084234`

4. Tira QA antes/después (`.png`): **pendiente** — bloqueada porque `read_image` no está disponible para inspeccionar las hojas; documentada como pendiente, no bloqueante para la corrección de `.anim`.

## Evidencia y corrección exacta

- **Causa raíz**: las hojas `movimientos_*_rnormal_reconstructed.png` de lucas y tomas tienen las filas de mirada (5 = izquierda, 7 = derecha) intercambiadas respecto a la referencia sana carlos. Los clips `.anim` internos apuntan a las mismas celdas en los tres personajes, por lo que lucas y tomas caminan mirando al lado inverso.
- **Corrección aplicada**: en los `.anim` de salida, `Walk_Left` recibe los fileID que antes estaban en `Walk_Right` (celdas 28-31) y `Walk_Right` recibe los de `Walk_Left` (celdas 20-23), manteniendo el GUID de hoja propio de cada personaje.
- **Restricciones respetadas**: no se escribió nada en `Assets/`; no se usó git, ni Unity, ni se instalaron paquetes; outputs sólo bajo `Reports/L4_12/FRAMES/fix_1219/`.
