# FIX_PASS83 (AGY)

## Alcance
Solo se editaron los 4 archivos permitidos:
- `Assets/_Projet/Scripts/Managers/PreservationManager.cs`
- `Assets/_Projet/Scripts/Core/Editor/PreservacionLoteFrioEditModeTests.cs`
- `Assets/_Projet/Scripts/UI/HUDController.cs`
- `Assets/_Projet/Scripts/Core/Editor/HUDRestosEditModeTests.cs`

No se tocó arte, escenas, `QuestSO` original, `SaveData`, fórmulas de precios/tiempos, ni otros archivos. No se ejecutó Unity ni se usaron comandos git.

## Hallazgos verificados en código

### 1) `PreservacionLoteFrioEditModeTests.ContadorHuerfano_SePodaAlLlegarStockACeroAntesDelTick`
- **Real (no falso positivo):** `PreservationManager` se suscribe a `GameEvents.OnInventoryUpdated` en `OnEnable()` (`BindInventoryEvents()`), y en EditMode `OnEnable/Awake/Start` no corren al hacer `AddComponent` en un `MonoBehaviour` normal. La prueba creaba el manager con `AddComponent` y asumía la suscripción activa por comentario, por eso el contador huérfano no se podaba al llegar el stock a 0.
- **Ruta de inventario verificada:** `InventoryManager.RemoveItem` dispara `GameEvents.TriggerInventoryUpdated(key, current)` con el conteo nuevo tras remover (incluye 0). `InventoryManager.ConsumeIngredients` también dispara con el conteo nuevo después de la transacción completa. La ruta de evento es correcta.
- **Lógica real del manager verificada:** `HandleInventoryUpdated` poda el contador solo cuando `newCount <= 0` y `IsPerishableStillTracked(itemID)` es falso (no queda stock en inventario ni en frío). Esto respeta la antigüedad de lotes fríos.

### 2) `HUDRestosEditModeTests.FallbackStorageButton_AnchorsClearOfJoystickPhoneTabActionAndDock`
- **Real (no falso positivo):** `HUDController.CreateFallbackStorageButton()` creaba el botón anclado abajo-centro `(0.5,0)`, pero luego llamaba `RefreshResponsiveLayout()`. `RestaurantHUDPresentation.ApplyLayoutForSize()` incluye `hud.storageButton` en la lista de acciones del dock y lo re-layouta con `LayoutButton()/Place()`, que fuerzan anclas `(0,1)` y coordenadas de dock. Además en el flujo real de `Start()` el fallback se creaba antes de `presentation.Configure()`, y `Configure()` reparenta `hud.storageButton` al dock si existe.
- **Criterio aplicado (FIX_HUD2/R28):** el botón fallback de reserva debe quedar abajo al centro, lejos del joystick, de la pestaña del teléfono, del botón de acción y del dock. Se corrige el código (no la expectativa).

## Cambios aplicados

### `Assets/_Projet/Scripts/Managers/PreservationManager.cs`
- `Start()` ahora llama `BindInventoryEvents()` además de `BindSaveManager()` (idempotente). Mantiene la suscripción real en ciclo de juego y endurece el caso defensivo sin cambiar lógica de negocio.

### `Assets/_Projet/Scripts/Core/Editor/PreservacionLoteFrioEditModeTests.cs`
- `CreateEnv()`: comentario corregido y se invoca `BindInventoryEvents()` por reflexión porque `OnEnable` no corre en EditMode para `AddComponent`.
- `ContadorHuerfano_SePodaAlLlegarStockACeroAntesDelTick`: invoca explícitamente `BindInventoryEvents()` por reflexión antes de consumir por inventario, simulando la suscripción del ciclo real. La expectativa de la prueba se mantiene (era la correcta).

### `Assets/_Projet/Scripts/UI/HUDController.cs`
- Se movió la creación del fallback de almacén a después de `presentation.Configure(...)` en `Start()`, evitando que `Configure()` lo absorba/reparentee al dock.
- `CreateFallbackStorageButton()` ya no llama `RefreshResponsiveLayout()` (que lo metía al dock y lo reanclaba a `(0,1)`). Ahora aplica layout canónico standalone abajo-centro.
- Se extrajo `ApplyFallbackStorageButtonLayout(RectTransform)` con anclas `(0.5,0)`, pivot `(0.5,0)`, `anchoredPosition (0,80)`, `sizeDelta (100,48)`.
- Se añadió `storageButtonIsFallback` y `LateUpdate()` que re-aplica el layout canónico solo para el fallback, para resistir re-layouts posteriores de la presentación en juego real sin afectar el botón de almacén de escena.
- No se cambió la firma pública existente.

### `Assets/_Projet/Scripts/Core/Editor/HUDRestosEditModeTests.cs`
- Sin cambios. La expectativa ya validaba el criterio canónico solicitado (abajo-centro y sin solape con joystick/pestaña teléfono/botón acción/dock).

## Nota de riesgo residual
- `RestaurantHUDPresentation` (no editable por alcance) sigue incluyendo `hud.storageButton` en su lista de acciones cuando existe; para el fallback esto se mitiga al crearlo después de `Configure()`, no llamar `RefreshResponsiveLayout()` y re-aplicar layout en `LateUpdate()`. El botón de almacén de escena (caso normal) no se marca como fallback y mantiene el comportamiento actual.
- No ejecuté tests/Unity (restricción del encargo).
