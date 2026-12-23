# SALTOS_CUADROS · 19 de diciembre

Corrección de las poses 3 de salto en camilo, erin y rafa, e inversión total de filas 6/7 en dafne. Se editó solo referencia de sprite (fileID) en los clips `.anim` y en el arreglo `frames` del `.asset`; nada más. Millaray no se tocó.

- Clips: `Assets/_Projet/Generated/CharacterSprites/{nombre}/Extended/Animations/{nombre}_jump_left.anim` y `_jump_right.anim` (curva `m_Sprite` y `pptrCurveMapping`).
- Asset: `Assets/_Projet/Resources/CharacterExtendedAnimations/{nombre}.asset`, `frames` índices 24–27 (`jump_left`) y 28–31 (`jump_right`), contando desde cero.
- fileIDs obtenidos de los `movimientos_extended_reconstructed.png.meta` de cada personaje.
- Respaldos: `Reports/L4_12/FRAMES/respaldo_cuadros_1219/{nombre}/` (2 `.anim` + 1 `.asset` por personaje).

Nomenclatura: L0n = `{nombre}_jump_left_0n` (fila 6), R0n = `{nombre}_jump_right_0n` (fila 7).

## Antes / después por clip

### Camilo

| Clip | Antes | Después |
|---|---|---|
| `camilo_jump_left` | L00, L01, L02, L03 | L00, L01, **R02**, L03 |
| `camilo_jump_right` | R00, R01, R02, R03 | R00, R01, **L02**, R03 |

### Erin

| Clip | Antes | Después |
|---|---|---|
| `erin_jump_left` | L00, L01, L02, L03 | L00, L01, **R02**, L03 |
| `erin_jump_right` | R00, R01, R02, R03 | R00, R01, **L02**, R03 |

### Rafa

| Clip | Antes | Después |
|---|---|---|
| `rafa_jump_left` | L00, L01, L02, L03 | L00, L01, **R02**, L03 |
| `rafa_jump_right` | R00, R01, R02, R03 | R00, R01, **L02**, R03 |

### Dafne (filas 6 y 7 invertidas por completo)

| Clip | Antes | Después |
|---|---|---|
| `dafne_jump_left` | L00, L01, L02, L03 | R00, R01, R02, R03 |
| `dafne_jump_right` | R00, R01, R02, R03 | L00, L01, L02, L03 |

### Millaray (sin cambios, solo reporte)

| Clip | Referencias actuales | Estado |
|---|---|---|
| `millaray_jump_left` | L00, L01, L02, L03 | Coincide con `millaray.asset` frames 24–27 |
| `millaray_jump_right` | R00, R01, R02, R03 | Coincide con `millaray.asset` frames 28–31 |

No se modificó ningún archivo de Millaray. Su `.anim` y su `.asset` ya coinciden entre sí. La observación visual previa de SALTOS_ASSET.md (segunda pose del salto izquierdo mirando a la derecha) proviene del arte de la fila 6, no de una referencia cruzada; se deja tal cual por instrucción.

## Verificación tras la edición

Se releyeron los 12 archivos editados (8 `.anim` y 4 `.asset`). En cada `.anim`, la curva de tiempo y `pptrCurveMapping` contienen las mismas 4 referencias, y coinciden una a una y en orden con los `frames` 24–31 de su `.asset`:

| Personaje | jump_left (.anim = .asset) | jump_right (.anim = .asset) |
|---|---|---|
| camilo | L00, L01, R02, L03 | R00, R01, L02, R03 |
| erin | L00, L01, R02, L03 | R00, R01, L02, R03 |
| rafa | L00, L01, R02, L03 | R00, R01, L02, R03 |
| dafne | R00, R01, R02, R03 | L00, L01, L02, L03 |

Los respaldos se comprobaron conservando los valores originales (primer frame, último frame y las 4 referencias de cada salto en su posición previa). No se ejecutó Unity; revisión estática de YAML.
