# MENU_PIES

- **Tarjeta**: MENU_PIES (llega por brief; se enmarca en `VDC-L4-12` "dejar verde la suite").
- **Agente**: subq-savant (SubQ Savant 1.4 Free).
- **Fecha**: 2026-12-17.
- **Restricciones respetadas**: sin ejecutar Unity, sin compilar, sin tocar escenas `.unity`, arte, PNG, `.meta` ni `SaveData.cs`; sin operaciones de Git (commit/push/reset/checkout/clean) y sin borrar archivos.
- **Coordinación**: no se tocaron `BuildManager`, `GridManager`, `GridObject`, `FurnitureSocketHost`, `SuperficiesEditModeTests`, HUD/táctil/misiones/level-up/day-summary (L4-03), `EconomySimulator` (L3-02), comerciantes (L3-04), `DiningLayoutPlan`, `RestaurantSceneSetupEditor` ni `QAGeometrico*`.

---

## A) `Menu_UsesCompleteDirectionalFramesOnThePavement` falla con `soleVsFeet=242`

### Diagnóstico

Diagnóstico reportado:

```
soleVsFeet=242, imageRect=(x:-64.00, y:0.00, width:128.00, height:128.00),
feet=(x:-64.00, y:0.00, width:128.00, height:128.00),
imageWorld=(0.00, 0.00, 0.00), feetWorld=(0.00, 0.00, 0.00),
visualRootAnchored=(0.00, -6.00).
```

- `01_MainMenu.unity` serializa el RectTransform raíz de `Canvas_MainMenu` con `m_LocalScale: {x: 0, y: 0, z: 0}`. Ese transform es conducido por el componente `Canvas` en runtime; en una escena de previsualización EditMode (`EditorSceneManager.OpenPreviewScene`) el Canvas no ejecuta su actualización y la escala queda en cero.
- Con escala cero, toda la cadena `localToWorld` de la jerarquía colapsa al origen: `TransformPoint` devuelve la traslación `(0,0,0)` y `InverseTransformPoint` sobre una matriz singular devuelve basura (`242`). Por eso `imageWorld` y `feetWorld` valen `(0,0,0)`.
- `imageRect == feetRect` es esperado: la `Image` se estira al `VisualRoot`, cuyo tamaño es el del `ActorRoot` (`128x128`, pivote inferior). No es un indicio de error de layout del actor.

### Veredicto: el fallo es de la PRUEBA, no del CÓDIGO

`AmbientCharacterActor` compensa correctamente las 6 filas transparentes bajo las suelas de las hojas `rnormal`:

- `rectTransform.pivot = (0.5, 0)` (pies del actor en el suelo).
- `visualRoot.anchoredPosition = (0, -6)`.
- La primera fila opaca del frame es la 6 (`first / 128 == 6`, aserción existente que se conserva).

Con matrices válidas: suela local = `+6`, desplazamiento del VisualRoot = `-6` → `soleVsFeet = 0`, es decir, los pies del chibi se apoyan exactamente en el pivote-pies del actor, y el actor camina sobre los waypoints del pavimento. `AmbientPath` y `AmbientObstacleZone` no intervienen en esta medición.

### Corrección (solo prueba)

`Assets/_Projet/Scripts/Core/Editor/MainMenuAmbientDebugTests.cs`:

- `SetUp` llama a `PreparePreviewCanvas()` tras abrir la escena de previsualización.
- `PreparePreviewCanvas()` localiza el `Canvas` raíz, ejecuta `Canvas.ForceUpdateCanvases()` y fija valores deterministas en su RectTransform raíz: `localScale = 1`, `localPosition = 0`, `sizeDelta = 1920x1080`. En batchmode no hay Game View que dimensione el canvas; esto reproduce el estado que el Canvas aplica en Play.
- La aserción `soleVsFeet == 0` se mantiene intacta: no se baja la exigencia.
- Cumplimiento de reglas: en el mensaje de diagnóstico se reemplazó `(image.transform.parent as RectTransform)?.anchoredPosition` por una comparación explícita `!= null` sobre el objeto Unity (nunca `?.` sobre objetos Unity).

No se modificó código de producción en A.

---

## B) `GameObject.Find` en `RecipeDiscoveryWorldBootstrap` puede duplicar contenedores

### Antes

`FindOrCreateContainer()` usaba `GameObject.Find(ContainerName)` (ignora objetos inactivos) y después un barrido de raíces con `Transform.Find` (solo hijos directos). Un contenedor inactivo o anidado a más de un nivel se duplicaba al volver a entrar a la escena.

### Ahora

`Assets/_Projet/Scripts/Discovery/RecipeDiscoveryWorldBootstrap.cs`:

- `FindOrCreateContainer()` pasa a ser público y usa `Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)`, que incluye inactivos.
- Filtra por nombre (`RecipeDiscovery_WorldCaches`) y por la escena activa, para no reutilizar contenedores de otras escenas cargadas ni de `DontDestroyOnLoad`.
- Solo crea un contenedor nuevo si no existe ninguno.

### Prueba nueva

`Assets/_Projet/Scripts/Core/Editor/Lanz2EditModeTests.cs` → `DiscoveryContainer_InactiveNestedContainer_IsReused`:

- Crea un contenedor `RecipeDiscovery_WorldCaches` inactivo y anidado a dos niveles bajo una raíz temporal.
- `Assert.AreSame(container.transform, FindOrCreateContainer())`: debe reutilizarse el inactivo, no crear un duplicado.
- Una segunda llamada debe devolver el mismo contenedor (idempotencia).
- La raíz temporal se destruye en `TearDown`.

---

## Archivos tocados

- `Assets/_Projet/Scripts/Core/Editor/MainMenuAmbientDebugTests.cs` (A)
- `Assets/_Projet/Scripts/Discovery/RecipeDiscoveryWorldBootstrap.cs` (B)
- `Assets/_Projet/Scripts/Core/Editor/Lanz2EditModeTests.cs` (B)
- `Reports/L4_12/LANZ/MENU_PIES.md` (este informe)
- `Assets/_Projet/Documentation/AI_SESSION_LOG.md` (una entrada al final)

Sin cambios en escenas `.unity`, PNG, `.meta`, `SaveData.cs` ni operaciones de Git.

## Supuestos

- En una escena de previsualización el `Canvas` no conduce su RectTransform raíz; fijar escala 1 y 1920x1080 no altera el contenido del menú y equivale al estado que el `Canvas` aplica en Play. En batchmode no hay Game View que lo dimensione.
- En la ejecución de pruebas en batchmode la escena activa no contiene otro contenedor homónimo. En ejecución interactiva con `02_Restaurant` abierta, `FindOrCreateContainer` podría resolver el contenedor real de esa escena (también es comportamiento válido: es el contenedor de la escena activa).

## Pendientes

- Compilar y ejecutar las suites EditMode en Unity (no se ejecutó Unity en esta sesión):
  - `MainMenuAmbientDebugTests.Menu_UsesCompleteDirectionalFramesOnThePavement`.
  - `Lanz2EditModeTests.DiscoveryContainer_InactiveNestedContainer_IsReused` (y la suite LANZ2 completa).

## Tests

- `MainMenuAmbientDebugTests.Menu_UsesCompleteDirectionalFramesOnThePavement`: sin cambios en sus aserciones; ahora mide sobre un Canvas con escala 1 y 1920x1080. Unity EditMode: `NOT_RUN` en esta sesión.
- `Lanz2EditModeTests.DiscoveryContainer_InactiveNestedContainer_IsReused` (NUEVO): Unity EditMode: `NOT_RUN` en esta sesión.
