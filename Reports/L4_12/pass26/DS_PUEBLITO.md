# DS_PUEBLITO — Análisis de acceso a mostradores del Pueblito Artesanal (paso 26)

**Tarea:** apoyo de solo lectura. No se modificó ningún `.cs`, escena, prefab, asset ni PNG. No se ejecutó Unity.
**Fuentes leídas:** `AGENTS.md`, últimas 300 líneas de `Assets/_Projet/Documentation/AI_SESSION_LOG.md`, `PROTOCOLO_DIRECCION_BITACORA.md` §13, `PLAN_LANZAMIENTO_JUGABILIDAD_2026_12.md`, `VicunaCity2026EditModeTests.cs` (BFS y `Manzanas2_CoberturaPorCuadraYAccesoDesdeGabrielaMistral`), `PlazaCompositionBuilder.VicunaCity2026.cs` (`OpenGate`, `Market`, `Place`, `BlockPlan`, `AddSolidBox`), `Reports/L4_12/pass26/RESUMEN_MANZANAS2.md`, `Reports/L4_12/pass26/editmode.xml` y `Assets/_Projet/Scenes/05_Vicuna.unity` (solo lectura de los objetos del patio).

## 0. Dato previo importante: la escena horneada usa x = 51, no x = 52

La tarjeta indica `x = 52, y = 64`, pero la escena horneada y el fallo real del test corresponden a **x = 51, y = 64**:

- En `05_Vicuna.unity`, `Landmark_Pueblito_de_los_Artesanos` está en `(51, 59.5)`; el lote de la fachada es `RectInt(48, 57, 6, 5)` (x 48..53, y 57..61).
- `OpenGate` deja `gate = RectInt(lot.x + 2, lot.y, 2, lot.height) = RectInt(50, 57, 2, 5)`; por tanto `gate.xMax = 52`.
- `Market()` hace `x = gate.xMax - 1 = 51`, `y = gate.yMax + 2 = 64`. El patio real es `court = RectInt(36, 64, 30, 22)`, es decir celdas **x 36..65, y 64..85**.
- En la escena, `Interior_puesto_pisco_dulces` tiene `m_LocalPosition = (62, 69.5)` y `m_Size = (6, 5)`; con `dx = 8` implica `x0 = 59 = 51 + 8`. Su mostrador calculado por el test es `(round(59+3), 67-1) = (62, 66)`, exactamente el mensaje de fallo de `pass26/editmode.xml`: `(62, 66) Expected: True But was: False`.
- Con la hipotética `x = 52`, el mismo código daría `(63, 66)` y no coincidiría con el XML. El cambio propuesto más abajo es relativo a `x`, así que funciona igual si en el futuro el lote se desplazara una celda.

## 1. Regla exacta de bloqueo del test

`BlockedCells(colliders, 0.35f)` expande cada `BoxCollider2D` con radio `0.35` y recorre:

```csharp
for (int x = Mathf.FloorToInt(center.x - half.x - radius) + 1; x < center.x + half.x + radius; x++)
    for (int y = Mathf.FloorToInt(center.y - half.y - radius) + 1; y < center.y + half.y + radius; y++)
        cells.Add(new Vector2Int(x, y));
```

Para un módulo `Place(t, new RectInt(x0, y0, w, h))` (colisionador de centro `(x0 + w/2, y0 + h/2)` y tamaño `(w, h)`):

- El extremo inferior cae en `x0 - 0.35`, cuyo `FloorToInt + 1` es `x0`.
- El extremo superior es estricto `x < x0 + w + 0.35`, así que incluye el entero `x0 + w`.

**Consecuencia:** cada módulo bloquea `(w + 1) × (h + 1)` celdas enteras: `x ∈ [x0, x0 + w]`, `y ∈ [y0, y0 + h]` (una columna y una fila extra al este/norte por el radio 0.35).

También bloquean las dos jambas de la fachada `Landmark_Pueblito_de_los_Artesanos` (mismo `GameObject`, dos colliders sólidos):

- Jamba izquierda: centro `(49, 59.5)`, tamaño `2×5` → celdas `x 48..50`, `y 57..62`.
- Jamba derecha: centro `(53, 59.5)`, tamaño `2×5` → celdas `x 52..54`, `y 57..62`.

Por eso el zaguán transitable queda solo en la **columna x = 51**, filas 57..64 (las celdas 50 y 52 quedan bloqueadas por las jambas vecinas).

## 2. Celdas bloqueadas por cada módulo de `Market()` (x = 51, y = 64)

`Module(t, dx, dy, w, h)` crea `RectInt(x + dx, y + dy, w, h)`. La tabla da el rectángulo continuo y las celdas enteras que bloquea `BlockedCells` (inclusive `x0..x0+w`, `y0..y0+h`):

| Módulo (orden en `Market`) | `RectInt` (x0, y0, w, h) | Celdas bloqueadas (x, y) |
|---|---|---|
| `roof[0]` telares | `(39, 83, 6, 3)` | x 39..45, y 83..86 |
| `stall` telares (`i=0`, dx=-12, dy=14) | `(39, 78, 6, 5)` | x 39..45, y 78..83 |
| `roof[1]` greda | `(48, 83, 6, 3)` | x 48..54, y 83..86 |
| `stall` greda (`i=1`, dx=-3, dy=14) | `(48, 78, 6, 5)` | x 48..54, y 78..83 |
| `roof[0]` lapislázuli | `(57, 83, 6, 3)` | x 57..63, y 83..86 |
| `stall` lapislázuli (`i=2`, dx=6, dy=14) | `(57, 78, 6, 5)` | x 57..63, y 78..83 |
| `stall` papayas (`i=3`, dx=-14, dy=3) | `(37, 67, 6, 5)` | x 37..43, y 67..72 |
| `stall` pisco y dulces (`i=4`, dx=8, dy=3) | `(59, 67, 6, 5)` | x 59..65, y 67..72 |
| `tree` pimiento (dx=-2, dy=6) | `(49, 70, 4, 6)` | x 49..53, y 70..76 |
| `lamp` izquierdo frontal (dx=-5, dy=0) | `(46, 64, 2, 4)` | x 46..48, y 64..68 |
| `bench` izquierdo (dx=-7, dy=9) | `(44, 73, 3, 2)` | x 44..47, y 73..75 |
| `flowers` izquierdo frontal (dx=-8, dy=0) | `(43, 64, 2, 2)` | x 43..45, y 64..66 |
| `flowers` izquierdo trasero (dx=-14, dy=10) | `(37, 74, 2, 2)` | x 37..39, y 74..76 |
| `lamp` izquierdo trasero (dx=-15, dy=15) | `(36, 79, 2, 4)` | x 36..38, y 79..83 |
| `lamp` derecho frontal (dx=3, dy=0) | `(54, 64, 2, 4)` | x 54..56, y 64..68 |
| `bench` derecho (dx=4, dy=9) | `(55, 73, 3, 2)` | x 55..58, y 73..75 |
| `flowers` derecho frontal (dx=6, dy=0) | `(57, 64, 2, 2)` | x 57..59, y 64..66 |
| `flowers` derecho trasero (dx=12, dy=10) | `(63, 74, 2, 2)` | x 63..65, y 74..76 |
| `lamp` derecho trasero (dx=13, dy=15) | `(64, 79, 2, 4)` | x 64..66, y 79..83 |

## 3. Mostradores calculados por el test

El test deriva cada mostrador de cada `Interior_puesto_*` como `(round(center.x), min.y - 1)`, con `min.y = y0`:

| Puesto | `RectInt` | Mostrador | ¿Bloqueado por su propio collider? | ¿Alcanzable hoy? |
|---|---|---|---|---|
| telares | `(39, 78, 6, 5)` | `(42, 77)` | No | Sí |
| greda | `(48, 78, 6, 5)` | `(51, 77)` | No | Sí |
| lapislázuli | `(57, 78, 6, 5)` | `(60, 77)` | No | Sí |
| papayas | `(37, 67, 6, 5)` | `(40, 66)` (la tarjeta decía 41 por asumir x=52) | No | **Sí** |
| pisco y dulces | `(59, 67, 6, 5)` | `(62, 66)` | No | **No** |

## 4. Qué encierra al mostrador `(62, 66)` y por qué falla

El mostrador `(62, 66)` está en la franja libre `y = 64..66` al este del patio, delante del puesto de pisco:

- **Norte:** el propio módulo `stall` pisco (`x 59..65, y 67..72`) bloquea toda salida hacia arriba desde la bolsa `x 60..65, y 64..66`.
- **Oeste inmediato:** `flowers` derecho frontal (`x 57..59, y 64..66`) cierra el paso entre la bolsa y las celdas `x 57..58`, que sí son alcanzables desde la fila `y = 69` (la lámpara derecha bloquea `x 54..56`, pero deja libres `x 57..58` en `y = 67..68`, y esas celdas conectan por `y = 69` con el corredor central `x 49..53`).
- **Oeste lejano:** `lamp` derecho frontal (`x 54..56, y 64..68`) impide entrar desde el corredor central por `y = 64..66`.
- **Este:** el patio termina en `x = 65`; la celda `x = 66` queda fuera del `court` reservado y está ocupada/bloqueada por los sólidos urbanos vecinos (el BFS del test solo permite hasta `x = 66` como margen, y el fallo real confirma que no hay paso por allí).
- **Sur:** `y = 63` queda fuera del patio y bloqueado por la edificación/vecindad; el único acceso pavimentado es el pasillo `x 50..51, y 62..63`.

En resumen: el módulo que **separa directamente** la bolsa del mostrador `(62, 66)` del resto del patio transitable es el `Module(flowers, 6, 0, 2, 2)` (maceta de lavanda derecha frontal, celdas `x 57..59, y 64..66`), combinado con la lámpara derecha `Module(lamp, 3, 0, 2, 4)` (`x 54..56, y 64..68`), el propio puesto `stall` de pisco (`x 59..65, y 67..72`) y el borde este del patio. El mostrador no está dentro del collider: está en la bolsa que forman esos módulos.

## 5. ¿El otro puesto bajo (papayas, mostrador en x 40/41) tiene el mismo problema?

**No, hoy es alcanzable.** El test recorre los mostradores en el orden de creación de los módulos y falla recién en `(62, 66)`; el de papayas se evalúa antes y pasa. La razón geométrica es que su bolsa sí tiene salida por el borde oeste del patio:

- Corredor central → `y = 69` → corredor izquierdo del árbol `x 44..48` (filas 70..76) → subir por `x = 48` (libre entre la banca `x 44..47` y el árbol `x 49..53`) → fila `y = 77` (abierta en todo el patio, el árbol termina en 76) → bajar por la columna `x = 36` (libre porque la lámpara trasera izquierda recién bloquea `x 36..38` en `y = 79..83`, y las flores traseras bloquean `x 37..39` en `y = 74..76`) → girar en `y = 66` hacia `x = 40`.
- La diferencia clave es que el patio real incluye la columna `x = 36` por el oeste (el margen de una celda existe dentro del patio), mientras que por el este el patio termina en `x = 65` y la columna `x = 66` queda fuera y bloqueada por el vecino.

Si se desplazara el patio a la hipotética `x = 52` (celdas 37..66), la misma geometría relativa deja `x = 37` libre al oeste y `x = 67` fuera al este, por lo que el análisis se mantiene: papayas alcanzable, pisco atrapado.

## 6. Cambio mínimo propuesto

No se elimina ningún módulo, no se cambia tamaño ni arte. Se propone **desplazar una sola celda hacia el norte el puesto de pisco y dulces** (`dy` de 3 a 4, solo para `i == 4`). En la práctica el `RectInt` pasa de `(59, 67, 6, 5)` a `(59, 68, 6, 5)` y sus celdas bloqueadas de `x 59..65, y 67..72` a `x 59..65, y 68..73`.

- El mostrador derivado por el test se mueve automáticamente de `(62, 66)` a `(62, 67)` (el test no tiene coordenadas fijas: las calcula desde el collider).
- La fila `y = 67` queda libre entre las flores frontales derechas (bloquean `y 64..66`) y el puesto desplazado (bloquea `y 68..73`). El camino es: zaguán `x = 51` → patio `y = 64..69` → corredor central → `y = 69` franja libre `x 54..58` (la lámpara derecha termina en `y = 68`) → subir por `x = 57` hasta `y = 67` → caminar al este por `y = 67` hasta `(62, 67)`.
- No invade el zaguán (columna 51 y 52, filas 57..64): el puesto queda en `x 59..65`.
- Permanece dentro del patio real (`x 36..65, y 64..85`) y también dentro del rango nominal de la tarjeta (`x 37..66`): rectángulo continuo `x 59..65, y 68..73`.
- No solapa otros módulos: la banca derecha ocupa `RectInt(55, 73, 3, 2)` (celdas x 55..57, y 73..74), las flores traseras derechas `RectInt(63, 74, 2, 2)` (x 63..64, y 74..75); el puesto reubicado ocupa celdas `x 59..64, y 68..72`, sin intersección. `Place()` lo validará con `Fits()` y pintará la misma textura `puesto_pisco_dulces` en la nueva posición.
- Los otros cuatro mostradores y el zaguán no cambian.

### Diff propuesto (NO aplicado)

Archivo: `Assets/_Projet/Scripts/Core/Editor/PlazaCompositionBuilder.VicunaCity2026.cs`, líneas 2108-2118 (función local `Market()`):

```diff
                     for (int i = 0; i < crafts.Length; i++)
                     {
                         var stall = Load("Art/Environment/Manzanas2/puesto_" + crafts[i]);
                         if (i < 3)
                         {
                             int dx = i * 9 - 12;
                             Module(roof[i % 2], dx, 19, 6, 3);
                             Module(stall, dx, 14, 6, 5);
                         }
-                        else Module(stall, i == 3 ? -14 : 8, 3, 6, 5);
+                        else Module(stall, i == 3 ? -14 : 8, i == 3 ? 3 : 4, 6, 5);
                     }
```

Alternativa equivalente de un solo eje (también validada en la simulación, menos recomendable porque depende del corredor del borde este): mover el mismo puesto una celda al oeste (`dx` 8 → 7, manteniendo `dy = 3`), lo que deja el mostrador en `(61, 66)` y lo conecta por la columna `x = 65` bordeando el puesto. Se recomienda la opción `dy = 4` porque abre directamente la fila `y = 67` sin depender del borde este.

## 7. Verificación realizada (sin Unity)

- Lectura del código real del test y del builder; lectura de la escena horneada para obtener posiciones y tamaños reales de `Landmark_Pueblito_de_los_Artesanos` e `Interior_puesto_*`.
- Simulación estática en JavaScript/Node (fuera de Unity) reimplementando exactamente `BlockedCells(..., 0.35f)`, los dos colliders de fachada y el BFS de `RunBfs` con límites `x 36..66, y 56..86`, modelando el borde del patio y el pasillo del zaguán:
  - Línea base (x=51): `papayas` `(40, 66)` alcanzable; `pisco` `(62, 66)` no alcanzable (reproduce el fallo del XML); `telares`, `greda` y `lapislázuli` alcanzables; zaguán `x = 51, y = 57..64` alcanzable.
  - Con `dy = 4` para pisco: los 5 mostradores alcanzables y no bloqueados; mostrador de pisco en `(62, 67)`; zaguán intacto; sin solapes y dentro del patio. También verificado con la hipotética x=52 (mostrador `(63, 67)`).
- No se ejecutó `Unity`, ni EditMode, ni bake de `05_Vicuna.unity`. No se creó ningún test nuevo. El siguiente paso es que quien tenga el turno de Unity aplique el diff, haga el bake de `05_Vicuna.unity` y corra `VicunaCity2026EditModeTests.Manzanas2_CoberturaPorCuadraYAccesoDesdeGabrielaMistral`.

## 8. Observación fuera de alcance

`Reports/L4_12/pass26/editmode.xml` muestra además otro fallo en `RestaurantFrontage_FacesPlazaWithProviders_NoOldHuertoRemnants_AndPlaza60x50HasNoAsphalt` (`No debe quedar galpon_huerto en 05_Vicuna`). No se analizó ni se tocó porque no pertenece a esta tarjeta de solo lectura.
