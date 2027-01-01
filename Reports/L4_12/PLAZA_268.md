# PLAZA_268 — Piezas Nuevas de Plaza Gabriela Mistral y Profundidad 2D

## Archivos tocados

- `Assets/_Projet/Scripts/Core/Editor/PlazaCompositionBuilder.PlazaNueva.cs` (NUEVO):
  - Lectura de `Assets/_Projet/Documentation/PlanLanzamiento/Arte/Plaza/plaza_piezas_nuevas.json` vía `JsonUtility` con campo `@base`.
  - Configuración de importadores (`PPU = 16`, `FilterMode.Point`, sin compresión, pivote `BottomCenter` para piezas y sus variantes `_dawn`/`_sunset`/`_night`/`_night_lit`/`_night_unlit`, y pivote `Center` para `plaza_pileta` y sus variantes).
  - Construcción de `Plaza_pileta` en `(56, 27)` con `sortingOrder = -4` y `PolygonCollider2D` ovalado de 24 puntos (`7.2 x 5.6`).
  - Construcción de cada pieza como `Plaza_{pieza}_{indice:D2}` en su grupo (`Vegetacion`, `Mobiliario`, `Hito`, `Luz`) con hijo `Visual` en `(0, -@base, 0)`, `WireTimeOfDayVariants`, `BoxCollider2D` sólido `(ancho, fondo)` con centro `(0, fondo/2)` cuando `ancho > 0`, y `StreetLampController` en `farol_alto`.
- `Assets/_Projet/Scripts/Core/Editor/PlazaCompositionBuilder.PlazaV3AndSectors.cs` (EDITADO):
  - En `BuildPlazaV3InScene`, cuando existen `plaza_piezas_nuevas.json` y sus sprites en `Art/Environment/PlazaNueva`, se omite `Pedestal_Mistral` y se reemplazan `BuildPlazaV3MeadowTrees`, las buganvilias de esquina, `BuildPlazaV3BenchesAndUtilities` y `BuildPlazaV3RingLamps` por `BuildPlazaNuevaInScene`, conservando los métodos antiguos como respaldo y sin tocar césped, senderos, anillos, vereda, explanada, escenario protegido, los 8 puestos ni `BuildPlazaV3TodoArtMarkers`.
- `Assets/Settings/Renderer2D.asset` (EDITADO):
  - `m_TransparencySortMode: 3` (`CustomAxis`) manteniendo `m_TransparencySortAxis: {x: 0, y: 1, z: 0}`.
- `Assets/_Projet/Scripts/Urban/StreetLampController.cs` (EDITADO):
  - `NightGlow` se ordena detrás del poste (`Mathf.Min(5, lampRenderer.sortingOrder - 1)`) y no sobrescribe el sprite cuando el objeto ya tiene `WindowLightController` (para respetar `_dawn`, `_sunset`, `_night_lit` y `_night_unlit`).
- `Assets/_Projet/Scripts/Characters/PlayerController.cs`, `Assets/_Projet/Scripts/Urban/VicunaPedestrianSpawner.cs`, `Assets/_Projet/Scripts/NPC/NPCController.cs`, `Assets/_Projet/Scripts/Urban/VehiculoCiudad.cs`, `Assets/_Projet/Scripts/Urban/TerminalVehiculoTinteNocturno.cs`, `Assets/_Projet/Scripts/Core/Editor/PlazaCompositionBuilder.Terminal.cs` (EDITADOS):
  - Asignado `spriteSortPoint = SpriteSortPoint.Pivot` en el `SpriteRenderer` del jugador, peatones/clientes en ciudad, NPCs de calle y vehículos, sin alterar `GetDepthSortingOrder` ni el orden del restaurante.
- `Assets/_Projet/Scripts/UI/Casino/CasinoUICommon.cs`, `TragamonedasUI.cs`, `JuntaYGanaUI.cs` (EDITADOS):
  - Agregado `CasinoUICommon.Quitar(Object o)` (`Destroy` en PlayMode, `DestroyImmediate` en EditMode) y reemplazadas todas las llamadas directas a `Destroy` en ambas pantallas.
- `Assets/_Projet/Scripts/Core/Editor/PlazaV3AndSectorsEditModeTests.cs` (EDITADO):
  - Ajustado `PlazaV3_NoDecorativeSpriteRenderer_InsideOvalRingsOrDiagonalsWidth` para ignorar `NightGlow`/`GroundPuddle` y `Plaza_palomas_` (sin collider) y evaluar la posición base del objeto padre.
  - Agregada la prueba `PlazaNueva_TodasLasPiezasDelJson_SinColisionEnSenderos_MemorialYVariantes`.

## Cómo se resolvió la profundidad

1. **`Renderer2D.asset`**: Se activó `m_TransparencySortMode = 3` (`CustomAxis`) con eje `(0, 1, 0)`. De este modo, todos los renderers que comparten el mismo `sortingOrder` se dibujan de atrás hacia adelante según su coordenada Y (menor Y = más al frente).
2. **`SortingGroup` en piezas con altura**: Como el `Visual` está desplazado hacia abajo en `(0, -@base, 0)` para que la sombra dibujada bajo la base del PNG no eleve el objeto, usar `SpriteSortPoint.Pivot` directamente sobre `Visual` habría ordenado por `y - base` en vez de `y`. Al colocar un `SortingGroup` con `sortingOrder = 6` en el objeto padre `Plaza_{pieza}_{idx}` (ubicado en `(x, y)`), Unity ordena todo el conjunto contra el jugador/NPCs/vehículos usando la posición `(x, y)` del padre. Dentro del `SortingGroup`, el `Visual` mantiene `sortingOrder = 6` y `spriteSortPoint = Pivot`, y en los faroles `NightGlow` (orden 5) y `GroundPuddle` (orden 3) quedan siempre detrás del poste.
3. **Piezas planas y personajes**: `cantero_*`, `lavanda*`, `pasto_*` y `palomas` quedan en `sortingOrder = 5` (siempre detrás de `6`). El jugador, peatones, NPCs de calle y vehículos mantienen su `sortingOrder` actual (`GetDepthSortingOrder` devuelve `6` para `y >= 0.4` en la plaza) con `spriteSortPoint = SpriteSortPoint.Pivot`, comparando exactamente por los pies.

## Lo que quedó dudoso / pendiente

- **Compilación y ejecución de pruebas**: Al estar prohibida la consola y la apertura de Unity en esta sesión, no se ejecutó Unity ni se re-horneó `05_Vicuna.unity` (`BuildVicunaCity2026Batch()`). Queda pendiente compilar en Unity y correr `PlazaV3AndSectorsEditModeTests`, `CiudadCallesEditModeTests`, `CiudadVivaEditModeTests`, `VicunaCity2026EditModeTests` y `CasinoEditModeTests`.
- **Existencia de archivos PNG en `PlazaNueva/`**: No se inspeccionó el disco vía consola; `HasPlazaNuevaAssets` verifica en tiempo de ejecución del builder si `plaza_pileta.png` y cada `plaza_{pieza}.png` existen en `Assets/_Projet/Art/Environment/PlazaNueva/`.
- **Nombre de `Plaza_pileta`**: Se usó `Plaza_pileta` (en lugar de `Pileta`) para respetar la regla existente de `PlazaV3_HasDiagonalsAndOvalRingsWalkable_NoCrossAxes_NoNorthwestPileta_AndTodoMarkersWithoutSprites` que prohíbe un objeto llamado exactamente `"Pileta"` (la vieja pileta del cuadrante noroeste).
