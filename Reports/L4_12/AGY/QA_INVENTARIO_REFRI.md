# QA_INVENTARIO_REFRI — Auditoría de Código (Panel INVENTARIO, Refrigerador y Congelador)

- **Fecha**: 2026-12-24
- **Alcance**: Auditoría estática de código (sin ejecución de Unity) sobre el panel `INVENTARIO` del dock (`InventoryUI`, `InventoryManager`), la UI de refrigerador/congelador (`ColdStorageStation`, `ApplianceWorkstation`, `CookStationUI`, `PreservationUI`, `PreservationManager`) y la exclusión mutua / enrutamiento (`EscapeRouter`, `PhoneUIController`, `OrderBoardUI`, `HUDController`, `ProductCardLayout`, `UIScrollHelper`).

---

## 1. Resumen por Criterio Auditado

### a) Regla R27 (sin cuadros blancos, fallback `IngredientSO.icon`, textos sin truncar, `RectMask2D` en scroll)
- **`InventoryUI.cs`**:
  - `CreateItemCard`: consulta `ing.icon` y hace fallback a `Resources.Load<IngredientSO>("Ingredients/" + ing.ingredientID)?.icon`; asigna `iconImg.enabled = icon != null`.
  - `CreateFurnitureCard`: usa `furn.shopIcon ?? furn.spriteFront` y asigna `iconImg.enabled = icon != null`.
  - `ProductCardLayout.ConfigureName`: asigna `260 px` de ancho (`CardWidth - 20f`, >= 250 px), `HorizontalWrapMode.Wrap`, `resizeTextForBestFit = true` con `resizeTextMinSize = 14`.
  - `EnsureLayoutIntegrity` llama a `ProductCardLayout.ConfigureGrid` -> `UIScrollHelper.EnsureScrollRectSetup`, que asegura `ScrollRect` y `RectMask2D` en el viewport.
- **`CookStationUI.cs`** (UI activa de refrigerador y congelador vía `ColdStorageStation` -> `ApplianceWorkstation.Interact()` -> `CookStationUI.OpenForAppliance()`):
  - `ResolveIngredientIcon` hace fallback a `Resources.Load<IngredientSO>("Ingredients/" + ingredient.ingredientID)?.icon`.
  - `K.Image`, `MobileImage` y `stationImage` asignan `enabled = sprite != null`.
  - `DishCarousel`, `IngredientViewport`, `mobileViewport` y `RecipeCarousel` cuentan con `RectMask2D`.
- **`PreservationUI.cs`** *(Hallazgo corregido)*:
  - `CreateActionCard` solo crea el objeto `Icon` cuando `icon != null` (sin cuadros blancos).
  - **Bug confirmado**: `EnsureUIHierarchy()` creaba `ContentScroll` sin `ScrollRect` ni `RectMask2D`, y `Container` sin `ContentSizeFitter`.
  - **Fix mínimo**: se añadió `UIScrollHelper.EnsureScrollRectSetup(contentContainer, isGrid: false);` en `PreservationUI.EnsureUIHierarchy()`.

### b) Botón cerrar (`SetAsLastSibling`), cierre por dimmer y `EscapeRouter`, exclusión mutua con teléfono, pizarra y cocina
- **`InventoryUI.cs`**:
  - `closeButton.transform.SetAsLastSibling()` se invoca en `EnsureLayoutIntegrity()`, `Open()` y `RefreshInventory()`.
  - Dimmer (`Inventory_Backdrop`) con `Button` conectado a `Close()`, y `EscapeRouter.Register(this, Close)` / `EscapeRouter.Unregister(this)` en `Open()` / `Close()` y `TryConsume(EscapePriority.Panel, ...)` en `Update()`.
  - **Bug confirmado (OnDisable)**: `InventoryUI.OnDisable()` no llamaba a `EscapeRouter.Unregister(this)`. Corregido agregando `EscapeRouter.Unregister(this);`.
- **Exclusión mutua** *(Bugs confirmados y corregidos)*:
  - **Bug confirmado (`InventoryUI.Open`)**: No bloqueaba apertura cuando `CookStationUI.IsVisible` estaba activo ni cerraba `OrderBoardUI` (pizarra) si estaba abierta.
    - **Fix**: `if (!IsOpen() && (IsBlockedByPhoneOrTutorial() || CookStationUI.IsVisible)) return;` y cierre explícito de `OrderBoardUI.Instance.Close()` si `panelRoot.activeInHierarchy`.
  - **Bug confirmado (`PhoneUIController.TogglePhone` / `OpenToView`)**: Cerraba `CookStationUI` y `StaffMenuUI`, pero dejaba `InventoryUI` abierto.
    - **Fix**: agregado `if (InventoryUI.Instance != null && InventoryUI.Instance.IsOpen()) InventoryUI.Instance.Close();` al abrir el teléfono.
  - **Bug confirmado (`OrderBoardUI.Open`)**: No cerraba `InventoryUI` al abrir la pizarra.
    - **Fix**: agregado `if (InventoryUI.Instance != null && InventoryUI.Instance.IsOpen()) InventoryUI.Instance.Close();`.
  - **Bug confirmado (`CookStationUI.OpenForStation` / `OpenForAppliance`)**: No cerraba `InventoryUI` ni `OrderBoardUI` al abrir cocina/refrigerador/congelador.
    - **Fix**: cierre de `InventoryUI` y `OrderBoardUI` si estaban abiertos.

### c) Coherencia al guardar/cargar, sin negativos al consumir, congelados vs frescos separados
- **`InventoryManager.cs`**:
  - `LoadFromSaveOrDefaults()` y `SyncToSave()` colapsan entradas válidas por `NormalizeItemID`, ignorando `amount <= 0` o `itemID` vacío/nulo.
  - `HasIngredients()` y `ConsumeIngredients()` validan stock suficiente y desborde antes de descontar; `RemoveItem()` verifica `GetItemCountNormalized(itemID) < amount`, impidiendo negativos.
  - `NormalizeItemID()` mantiene separados frescos y congelados (ej. `ing_tomate` -> `tomate` vs `ing_tomate_congelado` -> `tomate_congelado`).
- **`PreservationManager.cs` & `ApplianceWorkstation.cs`**:
  - `coldStorage` diferencia entradas por `(NormalizeItemID(itemID), isFrozen)` tanto al cargar (`LoadColdStorageFromSaveData`) como al almacenar (`StoreInColdStorage`) y retirar (`HasColdItem`, `RetrieveColdItemForProduction`).

### d) No bloqueo del HUD tras cerrar (`raycastTarget` y `CanvasGroup`)
- **`InventoryUI.cs`**:
  - `SetBackdropActive(false)` desactiva `backdropImage.raycastTarget = false` y `backdropRoot.SetActive(false)` en `Close()` y `OnDisable()`.
- **`CookStationUI.cs`**:
  - `Close()` desactiva `view` (`Canvas` independiente con `sortingOrder = 10000`) y notifica `UIInputFocusGuard.KitchenClosed()`.

---

## 2. Archivos Modificados y Creados

- [InventoryUI.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/InventoryUI.cs): `EscapeRouter.Unregister(this)` en `OnDisable()`, bloqueo por `CookStationUI.IsVisible` y cierre de `OrderBoardUI` en `Open()`.
- [PhoneUIController.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/PhoneUIController.cs): cierre de `InventoryUI` en `TogglePhone()` y `OpenToView()`.
- [OrderBoardUI.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/OrderBoardUI.cs): cierre de `InventoryUI` en `Open()`.
- [CookStationUI.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/CookStationUI.cs): cierre de `InventoryUI` y `OrderBoardUI` en `OpenForStation()` y `OpenForAppliance()`.
- [PreservationUI.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/PreservationUI.cs): `UIScrollHelper.EnsureScrollRectSetup(contentContainer, isGrid: false)` en `EnsureUIHierarchy()`.
- [InventarioRefriEditModeTests.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/InventarioRefriEditModeTests.cs): suite EditMode con mock de `SaveManager` (sin `DontDestroyOnLoad`, sin `while` sin límite) cubriendo R27, `RectMask2D`, `SetAsLastSibling`, cierre por dimmer/`EscapeRouter`, no bloqueo de HUD, exclusión mutua y coherencia de inventario/frío.

---

## 3. Verificación

- Por instrucción expresa (`NO ejecutes Unity`), no se ejecutó el Test Runner de Unity en esta sesión; las pruebas quedan listas para ejecutarse en EditMode dentro de `Assets/_Projet/Scripts/Core/Editor/InventarioRefriEditModeTests.cs`.
