# FIX_TERRAZA - Alineación de `ExpansionSO.gridBounds` con las habitaciones interiores

**Fecha**: 2026-12-19
**Agente**: opencode (PROGRAMAR con cuidado)
**Informe de origen**: `Reports/L4_12/AGY/FIX_EXPANSIONES.md:96`
**Unity**: NO ejecutado (sin batchmode ni playtest). La prueba EditMode queda para que el propietario la corra.

---

## 1. Resumen ejecutivo

- **Causa raíz**: los `gridBounds` de los `.asset` fueron generados para el layout antiguo (ciudad alrededor del restaurante) por `AssetDatabasePopulator.cs:1065-1075`, no para las habitaciones interiores R37 de `02_Restaurant.unity`.
- **Corregidos**: `exp_terrace`, `exp_crafting` y `exp_market` (solo los números de `gridBounds`, nada más de cada archivo).
- **Verificado y sin tocar**: `exp_crops`; cubre por completo el piso interior del Huerto y no solapa ninguna otra zona (ver §4.4).
- **Prueba nueva**: `Assets/_Projet/Scripts/Core/Editor/ExpansionBoundsEditModeTests.cs` (categoría `VDC_EXPANSIONES`).

---

## 2. Datos canónicos de la grilla

- `GridManager.cs:44-47` y valores serializados en `02_Restaurant.unity:15029-15032`:
  - `gridWidth = 32`, `gridHeight = 24`, `cellSize = 1`, `gridOrigin = (-16, -12)`.
- `GridManager.cs:51-55` (escena `:15033-15047`):
  - Cocina: `RectInt(8, 1, 16, 6)` → celdas x 8..23, y 1..6.
  - Comedor: `RectInt(8, 7, 16, 9)` → celdas x 8..23, y 7..15.
  - Mercado: `RectInt(0, 19, 32, 5)` → celdas x 0..31, y 19..23.
- **Conversión mundo → grilla** (celda unitaria): `gx = worldX + 16`, `gy = worldY + 12`.
- **Convención de rectángulo**: `RectInt(floor(gxMin), floor(gyMin), ceil(gxMax) - floor(gxMin), ceil(gyMax) - floor(gyMin))`, es decir, cobertura exterior completa de la huella de la habitación: nunca queda una celda de la sala sin desbloquear.

---

## 3. Habitaciones verificadas en `02_Restaurant.unity`

`roomBounds` es el dato autoritativo de cada `RestaurantExpansionRoom`; el piso interior se verificó contra él.

| Habitación | `roomBounds` (mundo) | Líneas escena | Transform de la sala | Piso interior (centro / tamaño → mundo) | Piso en grilla |
|---|---|---|---|---|---|
| `Room_Huerto` (`exp_crops`) | (-16, -5.5, 7, 10) | 22323-22328 | (-8.5, -0.5) | (-12, -0.5) / 6x8 → x -15..-9, y -4.5..3.5 | x 1..7, y 7.5..15.5 |
| `Room_Terraza` (`exp_terrace`) | (-9, 6, 7, 5.5) | 7148-7153 | (-5.5, 5) — línea 7120 | (-5.5, 8.25) / 5x4.5 → x -8..-3, y 6..10.5 | x 8..13, y 18..22.5 |
| `Room_Taller` (`exp_crafting`) | (9, -2, 6.5, 6.5) | 20475-20480 | (8.5, 1.25) | (11.75, 1.25) / 5.5x4.5 → x 9..14.5, y -1..3.5 | x 25..30.5, y 11..15.5 |
| `Room_Mercado` (`exp_market`) | (9, -11.5, 6.5, 9) | 23652-23657 | (8.5, -4.2) | (11.75, -7) / 5.5x7 → x 9..14.5, y -10.5..-3.5 | x 25..30.5, y 1.5..8.5 |

Los cuatro pisos caen estrictamente dentro de su `roomBounds`, lo que confirma que la huella de la sala (no solo el piso) es la referencia correcta para `gridBounds`.

---

## 4. Resultado por expansión (antes → después)

### 4.1 `exp_terrace` (Terraza) - CORREGIDO

- Huella en grilla: x -9+16=7 .. -2+16=14; y 6+12=18 .. 11.5+12=23.5.
- Cálculo: `x = floor(7) = 7`, `y = floor(18) = 18`, `width = ceil(14) - 7 = 7`, `height = ceil(23.5) - 18 = 6`.
- **Antes**: `(0, 7, 6, 9)` → celdas x 0..5, y 7..15 (caía sobre el Huerto: 54 celdas dentro de `exp_crops`).
- **Después**: `(7, 18, 7, 6)` → celdas x 7..13, y 18..23 (cubre la Terraza; yMax = 24 = gridHeight).

### 4.2 `exp_crafting` (Taller) - CORREGIDO

- Huella en grilla: x 9+16=25 .. 15.5+16=31.5; y -2+12=10 .. 4.5+12=16.5.
- Cálculo: `(floor(25), floor(10), ceil(31.5)-25, ceil(16.5)-10)` = `(25, 10, 7, 7)`.
- **Antes**: `(18, 16, 14, 3)` → celdas x 18..31, y 16..18 (sobre el ala noreste del edificio / muro superior, no sobre el Taller).
- **Después**: `(25, 10, 7, 7)` → celdas x 25..31, y 10..16.

### 4.3 `exp_market` (Mercado) - CORREGIDO

- Huella en grilla: x 25 .. 31.5; y -11.5+12=0.5 .. -2.5+12=9.5.
- Cálculo: `(floor(25), floor(0.5), ceil(31.5)-25, ceil(9.5)-0)` = `(25, 0, 7, 10)`.
- **Antes**: `(26, 0, 6, 16)` → celdas x 26..31, y 0..15: cubría el Mercado **y** el Taller enteros (el Taller ocupa y 10..16) y dejaba fuera la columna x 25.
- **Después**: `(25, 0, 7, 10)` → celdas x 25..31, y 0..9 (tope exacto con el Taller en y = 10, sin solaparse).

### 4.4 `exp_crops` (Huerto) - VERIFICADO, SIN CAMBIOS

- Huella en grilla: x 0 .. 7; y 6.5 .. 16.5 → cobertura estricta `(0, 6, 7, 11)`.
- **Actual**: `(0, 6, 8, 10)` → celdas x 0..7, y 6..15. Contiene el piso interior completo del Huerto (x 1..6, y 7.5..15.5), no solapa ninguna otra expansión ni la cocina/comedor. Difiere de la cobertura estricta en una columna de muro al este y una fila de muro al norte, diferencia sin efecto funcional.
- Se dejó intacto por la regla de la tarea: editar únicamente los `gridBounds` que estén mal, y por coherencia con el informe previo que lo daba por alineado con el Huerto.

### 4.5 Resumen

| Expansión | Antes (x, y, w, h) | Después (x, y, w, h) |
|---|---|---|
| `exp_crops` | (0, 6, 8, 10) | (0, 6, 8, 10) — sin cambios |
| `exp_terrace` | (0, 7, 6, 9) | **(7, 18, 7, 6)** |
| `exp_crafting` | (18, 16, 14, 3) | **(25, 10, 7, 7)** |
| `exp_market` | (26, 0, 6, 16) | **(25, 0, 7, 10)** |

---

## 5. Verificación de solapes con los valores nuevos

Rectángulos finales (xMin..xMax, yMin..yMax):

- `exp_crops`: x 0..7, y 6..15
- `exp_terrace`: x 7..13, y 18..23
- `exp_crafting`: x 25..31, y 10..16
- `exp_market`: x 25..31, y 0..9
- Cocina: x 8..23, y 1..6 · Comedor: x 8..23, y 7..15

Resultado: **0 solapes**. `exp_crops` toca a `exp_terrace` en la columna x = 7 pero en filas disjuntas; `exp_market` toca a `exp_crafting` en la fila y = 10 (bordes compartidos, ninguna celda común). Ninguna expansión toca cocina ni comedor. Con los valores antiguos, `exp_terrace` y `exp_crops` compartían 54 celdas (x 0..5, y 7..15), lo que la nueva prueba detecta.

---

## 6. Prueba EditMode agregada

**Archivo**: `Assets/_Projet/Scripts/Core/Editor/ExpansionBoundsEditModeTests.cs` (categoría `VDC_EXPANSIONES`)

| Prueba | Cubre |
|---|---|
| `ExpansionGridBounds_AreInsideGridAndDoNotOverlapRooms` | Carga los 4 `ExpansionSO` desde `Resources/Expansions/`, exige `width/height > 0`, que cada rectángulo esté dentro de la grilla 32x24, que no se solapen entre sí (par a par) y que no invadan la cocina (`GridManager.kitchenBounds`) ni el comedor (`GridManager.diningBounds`). |

Detalles de implementación:

- Usa `RectInt.Overlaps(RectInt)` (API de `UnityEngine`, ya empleada en `PlazaCompositionBuilder.VicunaCity2026.cs:2622`); los bordes compartidos no cuentan como solape.
- Instancia un `GridManager` de prueba y lee `kitchenBounds`/`diningBounds`/`gridWidth`/`gridHeight` directamente de sus campos públicos declarados en `GridManager.cs:44-55` (sin invocar `Awake`, igual que el resto de suites EditMode).
- `ExpansionSO` se resuelve desde el namespace contenedor `VillaDelChef.EditorTests` (la clase vive en `VillaDelChef`, `ExpansionSO.cs:4`).

---

## 7. Observaciones (no corregidas, fuera del alcance)

1. **`AssetDatabasePopulator.cs:1065-1075` sigue generando los valores antiguos**. Si el propietario ejecuta `Tools > Villa del Chef > Populate ScriptableObjects Database`, los `.asset` volverían a los valores previos (terrace `(0,7,6,9)`, crafting `(18,16,14,3)`, market `(26,0,6,16)`) y la prueba nueva fallaría. No se tocó el populator porque la tarea limita las ediciones a los `gridBounds` de los `.asset` y a la prueba.
2. **`GameDataValidatorEditor.cs:217-222`** marca error si `gridBounds.yMax > 19` ("invade la zona Market pública"). La Terraza real está al norte del edificio (grilla y 18..23), por lo que su rectángulo correcto entra en conflicto con esa regla heredada del layout antiguo. `marketBounds` solo clasifica celdas en `02_Restaurant` (`GridManager.cs:55,102`) y `05_Vicuna` no tiene `GridManager`; no se editó el validador por estar fuera del alcance autorizado.
3. **`exp_kitchen`** (`(2,1,6,6)`) no se incluyó en la prueba: no es vendible (`ExpansionCatalogGate`) y sus bounds dormidos tocan una fila de `exp_crops` en y = 6.
4. **Unity no ejecutado**: la compilación y la ejecución de la prueba quedan pendientes en el editor del propietario.

---

## 8. Archivos tocados

- `Assets/_Projet/Resources/Expansions/exp_terrace.asset` (solo `gridBounds`)
- `Assets/_Projet/Resources/Expansions/exp_crafting.asset` (solo `gridBounds`)
- `Assets/_Projet/Resources/Expansions/exp_market.asset` (solo `gridBounds`)
- `Assets/_Projet/Scripts/Core/Editor/ExpansionBoundsEditModeTests.cs` (nuevo)
- `Reports/L4_12/AGY/FIX_TERRAZA.md` (este informe)

No se ejecutó git, no se borraron ni movieron archivos, no se tocaron escenas, `.meta`, arte, otros `.asset` ni los scripts prohibidos (`SaveData.cs`, `SaveManager.cs`, `CustomerController.cs`, `Table.cs`, `KitchenActor.cs`, `TutorialManager.cs`, `Scripts/Backend`).
