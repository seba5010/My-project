# FIX_COSTO_POR_FRAME — Verificación y aplicación de cachés

**Alcance:** hallazgos confirmados 1 a 6 de `Reports/L4_12/AGY/AUDIT_COSTO_POR_FRAME.md`.
**Archivo de juego modificado:** `Assets/_Projet/Scripts/UI/CookStationUI.cs` (únicos cambios de código).
**No se tocaron:** `QuestSO.cs`, `SaveData.cs`, `SaveManager.cs`, escenas, arte, `.meta`, ni fórmulas de precios/tiempos. No se usó Git.

---

## 1. Verificación hallazgo por hallazgo

| # | Archivo / método | Verificación en código actual | Acción |
|---|------------------|-------------------------------|--------|
| 1 | `Workers/WorkerController.cs` — `Update` (`GetComponent<Rigidbody2D>`) | **Ya cacheado.** `navigationBody` se asigna en `Awake()` (línea 189) tras `EnsureNavigationPhysics()`. En `Update()` (línea 354) solo se llama `GetComponent<Rigidbody2D>()` si `navigationBody == null` (comprobación de nulo de Unity: si el componente se destruye, vuelve a resolver). No hay búsqueda por frame en condiciones normales. | Sin cambios. |
| 2 | `Workers/WorkerController.cs` — `LateUpdate` (`GetComponentInChildren<SpriteRenderer>`) | **Ya cacheado.** `characterRenderer` se asigna en `Awake()` (línea 184) y en `LateUpdate()` (líneas 372-376) solo se busca si es `null` y `characterRendererLookupExhausted == false`; si el renderer cacheado se destruye, la comparación de nulo de Unity reabre la búsqueda una vez. No hay búsqueda por frame en condiciones normales. | Sin cambios. |
| 3 | `Cooking/CookingStation.cs` — `Update` (`MiracleManager.Instance`) | **No ocurre cada frame (falso positivo como costo per-frame).** La línea 207 está dentro de `if (Time.unscaledTime >= _nextCookSpeedRefreshTime)` (líneas 205-210), que se refresca cada `0.25f` s mientras la estación está en `Cooking`. Se ejecuta 4 veces/s por estación, no cada frame. `MiracleManager.Instance` es una propiedad estática simple. | Sin cambios, según la regla de no modificar falsos positivos. Queda documentado por si se desea cachear más adelante (sería seguro con comprobación de nulo de Unity). |
| 4 | `Cooking/KitchenActor.cs` — `LateUpdate` (`player.GetComponent<SpriteRenderer>()`) | **Ya cacheado.** `playerSpriteRenderer` se asigna en `Awake()` (línea 81, `GetComponent<SpriteRenderer>()`). En `LateUpdate()` (líneas 812-822) solo se llama `player.GetComponent<SpriteRenderer>()` si `playerSpriteRenderer == null`; si el renderer cacheado se destruye, la comprobación de nulo de Unity vuelve a resolverlo. `player` solo se asigna en `Awake()`. No hay búsqueda por frame en condiciones normales. | Sin cambios. |
| 5 | `UI/CookStationUI.cs` — `Update` (`PlayerController.Instance`, `player.transform.position`, `DistanceToStation`) | **Confirmado.** Se leía `Characters.PlayerController.Instance` cada frame con la vista abierta y se accedía a `player.transform.position`; además `DistanceToStation` ejecutaba `stationTr.GetComponent<Collider2D>()` en cada frame (costo no listado explícitamente en el audit, pero en la misma ruta). | **Corregido** en `CookStationUI.cs`. |
| 6 | `UI/CookStationUI.cs` — `Update` (`KitchenActor.DefaultActor`) | **Confirmado.** Se resolvía `KitchenActor.DefaultActor` en cada frame con la vista abierta (incluye lectura de `Selected`, `PlayerController.Instance` y posible `TryGetComponent`). | **Corregido** en `CookStationUI.cs`. |
| 7 | `UI/BuildUI.cs` | Indicado explícitamente como fuera de alcance. | Sin cambios. |

---

## 2. Cambios realizados en `Assets/_Projet/Scripts/UI/CookStationUI.cs`

### Hallazgo 5 — Caché de jugador, transform y collider de estación
- Se agregaron campos privados:
  - `cachedPlayer` (`Characters.PlayerController`)
  - `cachedPlayerTransform` (`Transform`)
  - `cachedStationColliderTransform`, `cachedStationCollider`, `cachedStationColliderResolved`, `cachedStationHadCollider`
- `ResolveCachedPlayer()` resuelve `PlayerController.Instance` solo cuando `cachedPlayer == null` (nulidad de Unity: si el jugador se destruye o cambia de escena, vuelve a resolver) y mantiene `cachedPlayerTransform` sincronizado.
- `ResolveStationCollider(Transform)` cachea el `Collider2D` de la estación objetivo; se invalida si cambia el transform objetivo, si el collider cacheado fue destruido, o al abrir/cerrar el panel (`cachedStationColliderResolved = false` en `OpenForStation`, `OpenForAppliance` y `Close`).
- En `Update()` se usa `cachedPlayerTransform.position` en lugar de `player.transform.position` y se pasa el collider cacheado a `DistanceToStation(stationTr, playerPos, stationCollider)`.
- Se actualizó la firma privada `DistanceToStation` para recibir el `Collider2D` cacheado. Se verificó con grep que no tiene usos en `Assets/_Projet/Scripts/Core/Editor/` ni en otros scripts; el cálculo de distancia y el umbral `MaxStationDistance` no cambiaron.

### Hallazgo 6 — Caché de actor por defecto
- Se agregó el campo `cachedDefaultActor` (`KitchenActor`).
- `ResolveDefaultActorCached()` mantiene la misma semántica de `KitchenActor.DefaultActor`:
  - Si `KitchenActor.Selected` existe y está activo/habilitado, se devuelve (la lectura de `Selected` es una propiedad estática simple y permite reflejar de inmediato el cambio chef ↔ ayudante).
  - Si no hay selección activa, se reutiliza `cachedDefaultActor` siempre que siga vivo (`!= null` de Unity), `isActiveAndEnabled` y corresponda al jugador cacheado (`gameObject == cachedPlayer.gameObject`).
  - Si el actor cacheado se destruye/deshabilita, se despide el ayudante o cambia el jugador, la comprobación de nulo/identidad fuerza una nueva resolución con `KitchenActor.DefaultActor`.
- No se alteró el texto de estado (`role`, `status`, `actorLabel`) ni el resto del comportamiento.

---

## 3. Compilación / verificación

- No se ejecutó `python Reports/Dispatch/precompila.py`: esta sesión no dispone de herramienta de terminal/shell para lanzar el script. Los cambios son C# sintácticamente acotados (campos privados, tres métodos privados y llamadas equivalentes en `Update`), sin cambios de API pública ni firmas usadas por Editor.
- Revisión manual del bloque `Update` posterior a la edición: llaves balanceadas, misma lógica de cierre por distancia/estado y misma lógica de etiqueta de actor.

## 4. Pendientes / observaciones

- Hallazgo 7 (`BuildUI.cs`) queda pendiente según instrucción.
- Hallazgo 3 (`CookingStation.cs`) queda sin cambio por estar limitado a un intervalo de 0.25 s (no es costo por frame); si en el futuro se decide cachear `MiracleManager`, debe hacerse con comprobación de nulo de Unity.
- No se requirió editar otros archivos.
