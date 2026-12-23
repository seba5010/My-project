# FIX_AYUDANTE_CAPA

## Contexto

- Reporte leído: `Reports/L4_12/AGY/LEGIBILIDAD.md` (sección personaje).
- Captura indicada: `Reports/L4_12/JUEGO_DUENO/captura_dueno_1612_mario.png` (no legible por el modelo; se usó la descripción de `LEGIBILIDAD.md`).
- Causa confirmada en código: el jugador calculaba profundidad por pies en `LateUpdate`, pero el ayudante (`WorkerController`) no actualizaba `sortingOrder` por Y. Además `WorkerManager` inicializa ayudantes sin prefab con `sortingOrder = 5`.
- No se ejecutó Unity. No se editaron escenas, `.meta`, arte, `.asset`, ni los archivos prohibidos.

## Cambios

### 1) Fórmula reutilizable de profundidad (jugador)

- Archivo: `Assets/_Projet/Scripts/Characters/PlayerController.cs`
- Antes (líneas 286-294): `LateUpdate` calculaba inline `depthOrder = Mathf.RoundToInt(-transform.position.y * 10f) + 10; spriteRenderer.sortingOrder = Mathf.Max(6, depthOrder);`
- Después (líneas 286-302): se extrajo la función pública reutilizable y `LateUpdate` la usa.
  - `GetDepthSortingOrder(float worldY)` (línea 290): `return Mathf.Max(6, Mathf.RoundToInt(-worldY * 10f) + 10);`
  - `LateUpdate` (línea 295): `spriteRenderer.sortingOrder = GetDepthSortingOrder(transform.position.y);` (línea 300)

### 2) Ayudante usa la misma fórmula por pies cada frame

- Archivo: `Assets/_Projet/Scripts/Workers/WorkerController.cs`
- Antes: no existía `LateUpdate`; el renderer solo recibía valores puntuales (p. ej. `WorkerManager` asignaba `sortingOrder = 5` al crear helper sin prefab).
- Después (líneas 317-324): se agregó `LateUpdate` que actualiza el sorting del ayudante con la misma función del jugador.
  - `characterRenderer.sortingOrder = VillaDelChef.Characters.PlayerController.GetDepthSortingOrder(transform.position.y);` (línea 322)

Esto aplica al ayudante y a cualquier NPC de cocina que use `WorkerController` (camina entre muebles con este controlador). `CustomerController` ya usaba la misma fórmula por pies.

### 3) KitchenActor reutiliza la misma función (caso jugador ocupado)

- Archivo: `Assets/_Projet/Scripts/Cooking/KitchenActor.cs`
- Antes (línea 606): `playerSpriteRenderer.sortingOrder = Mathf.Max(6, Mathf.RoundToInt(-transform.position.y * 10f) + 10);`
- Después (línea 606): `playerSpriteRenderer.sortingOrder = PlayerController.GetDepthSortingOrder(transform.position.y);`

`KitchenActor` solo actualiza este bloque cuando `IsBusy && player != null`; el caso del ayudante queda cubierto por `WorkerController.LateUpdate`.

## Confirmación de orden frente a muebles (fórmula)

Con `sortingOrder = max(6, round(-y * 10) + 10)`:

- Pared norte (`y = -6.5`) => `75`
- Pasillo (`y = -9.5` a `-7.5`) => `105` a `85`
- Pared sur (`y = -10.5`) => `115`

Resultado: en el pasillo (`y` entre `-9.5` y `-7.5`) el ayudante queda **delante** de los muebles de la pared norte (85..105 > 75) y **detrás** de los muebles de la pared sur cuando está arriba de ellos (85..105 < 115). Jugador y ayudante en la misma posición obtienen el mismo valor.

## Prueba EditMode agregada

- Archivo: `Assets/_Projet/Scripts/Core/Editor/WorkerDepthSortingEditModeTests.cs`
- `WorkerAndPlayer_SamePosition_SameDepthSorting_AndCorridorIsBetweenNorthAndSouthWalls`:
  - instancia `PlayerController` y `WorkerController` en la misma posición (`y = -8.5`, pasillo),
  - invoca `LateUpdate` de ambos,
  - verifica igualdad de `sortingOrder` entre jugador y ayudante,
  - verifica igualdad con la fórmula canónica,
  - verifica que el orden en pasillo es mayor que pared norte (`y = -6.5`) y menor que pared sur (`y = -10.5`).
- `GetDepthSortingOrder_MatchesExpectedCorridorAndWallValues`: valida los valores esperados (75/95/115) y la relación pasillo-muros.

## Regla 10 / alcance

- No se agregaron halos ni cambios visuales de iluminación.
- Cambios limitados a código de profundidad de personajes y test EditMode.
- Sin cambios en escenas, prefabs, meta, arte, assets, ni archivos prohibidos.
