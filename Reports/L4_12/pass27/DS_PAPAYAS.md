# DS_PAPAYAS — Acceso al mostrador de papayas tras MANZANAS3 (paso 27)

**Tarea:** análisis de solo lectura y diff propuesto, sin aplicar. No se modificó ningún `.cs`, escena, prefab, asset ni PNG. No se ejecutó Unity ni ningún comando de Git.

**Fuentes leídas:** `AGENTS.md`, últimas 300 líneas de `Assets/_Projet/Documentation/AI_SESSION_LOG.md`, tarjeta/rol en `Assets/_Projet/Documentation/PLAN_LANZAMIENTO_JUGABILIDAD_2026_12.md`, `Reports/L4_12/pass26/DS_PUEBLITO.md`, `Reports/L4_12/pass27/RESUMEN_MANZANAS3.md`, `Reports/L4_12/pass27/editmode.xml`, `Assets/_Projet/Scripts/Core/Editor/VicunaCity2026EditModeTests.cs` (`RunBfs`, `BlockedCells`, `Manzanas2_CoberturaPorCuadraYAccesoDesdeGabrielaMistral`) y `Assets/_Projet/Scripts/Core/Editor/PlazaCompositionBuilder.VicunaCity2026.cs` (`OpenGate`, `Place`, `Market`, `BlockPlan`), además de lectura puntual de `Assets/_Projet/Scenes/05_Vicuna.unity`.

## 1. Fallo actual y geometría horneada

`Reports/L4_12/pass27/editmode.xml` falla en:

```text
(40, 66) Expected: True But was: False
VicunaCity2026EditModeTests.Manzanas2_CoberturaPorCuadraYAccesoDesdeGabrielaMistral
```

El test deriva los mostradores dinámicamente de cada `Interior_puesto_*` como `(round(center.x), min.y - 1)`. En la escena horneada `05_Vicuna.unity`:

- `Interior_puesto_papayas` está en `(40, 69.5)`, tamaño `6×5` → `RectInt(37, 67, 6, 5)`, celdas bloqueadas `x 37..43, y 67..72`, mostrador `(40, 66)`.
- `Interior_puesto_pisco_dulces` está en `(62, 70.5)`, tamaño `6×5` → `RectInt(59, 68, 6, 5)`, celdas bloqueadas `x 59..65, y 68..73`, mostrador `(62, 67)`. Confirma que el arreglo previo de pisco (`dy = 4`, análisis `DS_PUEBLITO`) está presente y operativo.

Con `x = 51, y = 64` (`Market()`: `x = gate.xMax - 1`, `y = gate.yMax + 2`), el patio es `court = RectInt(36, 64, 30, 22)`, celdas transitables `x 36..65, y 64..85`. El test hace BFS desde `(51, 56)` con límites `x 36..66, y 56..86` y radio `0.35`.

## 2. Regla de bloqueo y causa raíz

`BlockedCells(colliders, 0.35f)` expande cada `BoxCollider2D` y recorre `x` desde `FloorToInt(minX - 0.35) + 1` hasta `< maxX + 0.35` (igual para `y`). Para un módulo `RectInt(x0, y0, w, h)`, eso bloquea **`(w + 1) × (h + 1)` celdas enteras**: `x0..x0+w`, `y0..y0+h`.

Las jambas de `Landmark_Pueblito_de_los_Artesanos` (`OpenGate`) bloquean `x 48..50` y `x 52..54` en `y 57..62`, dejando el zaguán en la columna `x = 51` (`y 57..64` libre). Los techos de las manzanas al sur, en `y = 63` con alto `2`, bloquean la fila `y 64` en `x 37..50` y `x 54..64`, por lo que la entrada al patio es la columna `x = 51`.

El mostrador de papayas `(40, 66)` queda en una bolsa formada por:

- **Norte:** el propio puesto de papayas (`x 37..43, y 67..72`).
- **Noreste:** flores frontales izquierdas (`RectInt(43, 64, 2, 2)` → `x 43..45, y 64..66`) y lámpara frontal izquierda (`RectInt(46, 64, 2, 4)` → `x 46..48, y 64..68`).
- **Sur / este del bolsillo:** techos de MANZANAS3 en `y = 63` bloquean `y 64` en `x 37..50`.
- **Oeste:** colisión filtrada de los vecinos MANZANAS3 contra el borde `x = 36`, que la ocupación previa usaba como única columna de descenso al bolsillo (`x 36..42, y 65..66`).

Colliders observados en la escena horneada al oeste del patio que invaden `x = 36` al aplicar radio `0.35`:

| Objeto (centro y tamaño en escena) | Celdas bloqueadas que afectan `x = 36` |
|---|---|
| `Interior_tejado_manzana_ocre` `(34, 66.5)` `4×1` | `x 32..36, y 66..67` |
| `Interior_pirca_baja_vertical` `(35.5, 68.5)` `1×3` | `x 35..36, y 67..70` |
| `Interior_tejado_manzana_ocre` `(33.5, 71)` `5×2` | `x 31..36, y 70..72` |
| `Interior_pirca_baja_vertical` `(35.5, 73.5)` `1×3` | `x 35..36, y 72..75` |
| `Interior_pirca_baja_vertical` `(35.5, 78.5)` `1×3` | `x 35..36, y 77..80` |
| `Interior_pirca_baja_recta` `(35.5, 80.5)` `1×1` | `x 35..36, y 80..81` |

Con eso, la columna `x = 36` queda bloqueada en `y 66..75` y `y 77..81`; el bolsillo `x 36..42, y 65..66` pierde su salida oeste y el mostrador `(40, 66)` queda inalcanzable. El cambio MANZANAS3 no eliminó módulos: apiló los nuevos colliders contra el borde del patio y la expansión de `0.35` los hizo invadir la celda interior `x = 36`. El mostrador de pisco `(62, 67)` no se ve afectado porque su `dy = 4` deja libre la fila `y = 67` y el corredor central conecta con ella por `y = 69` y las columnas `x 57..58`.

## 3. Cambio propuesto (mínimo, solo interior del patio)

Subir el puesto de papayas una fila (`dy 3 → 4`), igual que el criterio ya aplicado a pisco:

```diff
--- a/Assets/_Projet/Scripts/Core/Editor/PlazaCompositionBuilder.VicunaCity2026.cs
+++ b/Assets/_Projet/Scripts/Core/Editor/PlazaCompositionBuilder.VicunaCity2026.cs
@@
-                        // Pisco y dulces sube una fila para que su mostrador no quede encerrado
-                        // entre las flores frontales, la lámpara y el borde este (análisis DS_PUEBLITO).
-                        else Module(stall, i == 3 ? -14 : 8, i == 3 ? 3 : 4, 6, 5);
+                        // Los dos puestos bajos suben una fila para que sus mostradores abran
+                        // a un pasillo interior (y=67) sin depender de los bordes del patio
+                        // (análisis DS_PUEBLITO y DS_PAPAYAS).
+                        else Module(stall, i == 3 ? -14 : 8, 4, 6, 5);
```

Consecuencias:

- Papayas pasa a `RectInt(37, 68, 6, 5)`: celdas bloqueadas `x 37..43, y 68..73`; mostrador calculado por el test `(40, 67)` (el test no necesita cambios porque lo deriva dinámicamente).
- Pisco conserva exactamente `dy = 4` y `(62, 67)`.
- No se elimina ni reemplaza ningún módulo.
- El nuevo rectángulo está dentro de `court` (`x 36..65, y 64..85`), no tiene solape continuo con otros módulos ni intersección de celdas bloqueadas con ellos.
- El zaguán `x = 51, y 57..64` no cambia.
- La fila `y = 67` queda libre en `x 37..45`, abriendo un pasillo interior al mostrador `(40, 67)` desde el corredor central, sin depender de `x = 36`.

## 4. Verificación en simulación

Se reimplementaron en JavaScript la regla exacta de `BlockedCells(..., 0.35f)` y el BFS de `RunBfs` (límites `x 36..66, y 56..86`, inicio `(51, 56)`). Se modelaron los módulos de `Market()`, las dos jambas de la fachada, los vecinos MANZANAS3 observados al oeste/sur/este y el sellado exterior de la manzana (celdas `y 56..63` bloqueadas salvo la columna `x = 51`), equivalente al efecto de las parcelas `Manzana_` vecinas y los límites que impiden rodear el edificio en la escena real.

Resultado base (papayas `dy = 3`, pisco `dy = 4`):

| Mostrador | Coordenada | Estado |
|---|---|---|
| telares | `(42, 77)` | alcanzable (ruta 31 celdas) |
| greda | `(51, 77)` | alcanzable (ruta 28 celdas) |
| lapislázuli | `(60, 77)` | alcanzable (ruta 31 celdas) |
| papayas | `(40, 66)` | **NO alcanzable** |
| pisco y dulces | `(62, 67)` | alcanzable (ruta 27 celdas) |
| zaguán `x = 51, y 57..64` | — | OK |

Esto reproduce exactamente el único fallo real del XML.

Resultado con el cambio propuesto (`papayas dy = 4`):

| Mostrador | Coordenada | Estado |
|---|---|---|
| telares | `(42, 77)` | alcanzable (ruta 31 celdas) |
| greda | `(51, 77)` | alcanzable (ruta 28 celdas) |
| lapislázuli | `(60, 77)` | alcanzable (ruta 31 celdas) |
| papayas | `(40, 67)` | **alcanzable** (ruta 27 celdas) |
| pisco y dulces | `(62, 67)` | alcanzable (ruta 27 celdas) |
| zaguán `x = 51, y 57..64` | — | OK |

Ruta interior simulada a papayas (27 celdas):

```text
(51,56) → (51,57) → … → (51,69) → (50,69) → … → (45,69) → (45,68) → (45,67) → (44,67) → … → (40,67)
```

Pruebas de robustez adicionales:

- **Bloqueando toda la columna `x = 36` (`y 56..86`):** el caso base sigue fallando solo en `(40, 66)`; el propuesto mantiene los 5 mostradores y el zaguán alcanzables (papayas por ruta interior de 27 celdas).
- **Sin vecinos MANZANAS3 al oeste (patio con borde oeste abierto):** el caso base logra alcanzar `(40, 66)` solo rodeando por `x = 36` (ruta larga de 50 celdas), mientras el propuesto alcanza `(40, 67)` por la ruta interior de 27 celdas. Confirma que el arreglo no depende de la variabilidad de los alrededores del patio.
- **Bloqueando ambas columnas `x = 36` y `x = 65`:** el propuesto mantiene los 5 mostradores y el zaguán alcanzables.
- **Diferencia de celdas bloqueadas base → propuesto:** se liberan `x 37..43, y 67` (7 celdas) y se añaden `x 37..43, y 73` (7 celdas); el resto no cambia. El nuevo bloque de celdas no intersecta ningún otro bloqueo.

## 5. Supuestos, límites y pendientes

- La simulación es estática y no reemplaza la ejecución real de Unity. El sellado exterior modela las parcelas `Manzana_`/vecindad que en el test real bloquean el rodeo exterior; no fue necesario enumerar cada collider urbano lejano porque el patio está cerrado salvo el zaguán y la propuesta usa únicamente su interior.
- No se ejecutó Unity ni se hornearon escenas. No se modificó ningún `.cs`, escena, `.meta`, prefab ni PNG; no se generó arte nuevo.
- **Pendiente para revisión:** aplicar el diff en `PlazaCompositionBuilder.VicunaCity2026.cs`, hornear `05_Vicuna.unity` y ejecutar en la sesión licenciada de Unity la prueba EditMode `Manzanas2_CoberturaPorCuadraYAccesoDesdeGabrielaMistral` (y la suite afectada). No se tocó `AI_SESSION_LOG.md` más allá de la entrada de bitácora de esta tarea.
