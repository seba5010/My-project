# QA_INVENTARIO_UI — Auditoría de paneles INVENTARIO y ALMACÉN del dock

Fecha: 2026-12-22  
Ámbito: `Assets/_Projet/Scripts/UI/InventoryUI.cs`, `Assets/_Projet/Scripts/UI/BuildUI.cs`, `Assets/_Projet/Scripts/UI/HUDController.cs` (y lectura de `ProductCardLayout.cs`, `UIScrollHelper.cs`, `RestaurantSceneSetupEditor.cs`).

## 1. Hallazgos verificados (`archivo:linea`)

1. **Sin cierre por tecla `ESC` ni toque exterior en `INVENTARIO`**:
   - `Assets/_Projet/Scripts/UI/InventoryUI.cs:48-74` — No existía método `Update()` para cerrar con `Escape` ni backdrop interactivo para cerrar al tocar fuera del modal.
2. **Sin cierre por tecla `ESC` en `ALMACÉN` (`BuildUI`) y sin fallback de cierre si falta `BuildManager`**:
   - `Assets/_Projet/Scripts/UI/BuildUI.cs:252-255` — `OnCloseClicked()` dependía exclusivamente de `BuildManager.Instance != null`; si `BuildManager.Instance` era nulo, `panelRoot` quedaba abierto.
   - `Assets/_Projet/Scripts/UI/BuildUI.cs:456-459` — `Update()` no escuchaba `Escape` para cerrar el panel abierto.
   - Nota de diseño: `BuildUI` es una barra inferior de colocación en mundo donde el toque exterior sobre la grilla se usa para colocar/seleccionar muebles, por lo que no debe llevar backdrop bloqueador de pantalla completa; su cierre se realiza con `LISTO` o `ESC`.
3. **Botón cerrar sin `SetAsLastSibling()` en `BuildUI` (`ALMACÉN`)**:
   - `Assets/_Projet/Scripts/UI/BuildUI.cs:117-125`, `188-194`, `425-454` — `closeButton` nunca se enviaba al frente tras crear pestañas (`CategoryTabs`) o poblar el catálogo (`CatalogViewport`).
4. **Riesgo de apertura encima del Teléfono o del Tutorial**:
   - `Assets/_Projet/Scripts/UI/InventoryUI.cs:300-308` (`Open()`), `Assets/_Projet/Scripts/UI/BuildUI.cs:188-194` (`OpenStorageTab()`), `Assets/_Projet/Scripts/UI/HUDController.cs:87-105` y `739-751` (`OnStorageButtonClicked()` / `OnBuildButtonClicked()`) — No validaban `PhoneUIController.Instance.BlocksWorldInput` ni `TutorialUI.Instance` activo antes de abrir.
5. **Fallback de icono de mueble en `InventoryUI` (`AlmacenObjetos`)**:
   - `Assets/_Projet/Scripts/UI/InventoryUI.cs:415-416` — `CreateFurnitureCard()` solo leía `furn.shopIcon` sin respaldo a `furn.spriteFront` (a diferencia de `BuildUI.cs:354`).
6. **Barra contextual residual y `raycastTarget` en texto vacío**:
   - `Assets/_Projet/Scripts/UI/BuildUI.cs:64-68` — `OnDisable()` no desactivaba `contextualBar` si quedaba activa al cerrar.
   - `Assets/_Projet/Scripts/UI/InventoryUI.cs:166-175` — `emptyMessageText` no forzaba `raycastTarget = false`.

## 2. Criterios verificados sin bug (ya conformes en código)

- **Iconos sin cuadros blancos (`Image.enabled = false` + fallback `IngredientSO`)**:
  - `InventoryUI.cs:480-491` consulta `Resources.Load<IngredientSO>("Ingredients/" + ing.ingredientID)` si `ing.icon == null` y aplica `iconImg.enabled = icon != null;`.
  - `BuildUI.cs:354-356` aplica `iconImg.enabled = icon != null;`.
- **Nombres >= 250 px y >= 14 pt sin cortar en móvil apaisado (`2400x1080`, `1280x720`) y PC**:
  - `ProductCardLayout.cs:9, 36-56` define `CardWidth = 280f`, `Name` de `260f` px de ancho (`>= 250`), `HorizontalWrapMode.Wrap`, `resizeTextMinSize = 14`, `resizeTextForBestFit = true`.
  - `InventoryUI.cs:156, 232, 424, 437, 463, 498, 511` y `BuildUI.cs:163, 224, 367, 386, 391, 396, 451, 537` usan `>= 14 pt`.
- **Refresco por eventos sin recrear cada frame**:
  - `InventoryUI.cs:60, 69-74` suscribe `GameEvents.OnInventoryUpdated` y solo refresca si `IsOpen()`.
  - `BuildUI.cs:60-61, 76-83` y `BuildManager.cs:1000, 1182, 1957` refrescan bajo demanda al alternar modo o colocar/guardar muebles.
- **Scroll con `RectMask2D`**:
  - `ProductCardLayout.cs:31-32`, `UIScrollHelper.cs:56-85` y `BuildUI.cs:269` aseguran `RectMask2D` en el viewport.

## 3. Correcciones aplicadas

- `Assets/_Projet/Scripts/UI/InventoryUI.cs`:
  - Agregado `Inventory_Backdrop` (`EnsureBackdrop` / `SetBackdropActive`) con cierre por toque exterior y limpieza total (`SetActive(false)` + `raycastTarget = false`) al iniciar cerrado, en `Close()`, `OnDisable()` y `OnDestroy()`.
  - Agregado `Update()` con cierre por `Escape` (respetando `UIInputFocusGuard.HandleEscapeForTextFocus()`).
  - Agregado `IsBlockedByPhoneOrTutorial()` en `Open()` para impedir abrir sobre teléfono o tutorial.
  - Agregado fallback `furn.shopIcon != null ? furn.shopIcon : furn.spriteFront` en `CreateFurnitureCard()`, `emptyMessageText.raycastTarget = false`, y `closeButton.transform.SetAsLastSibling()` al final de `RefreshInventory()`.
- `Assets/_Projet/Scripts/UI/BuildUI.cs`:
  - Agregado `closeButton.transform.SetAsLastSibling()` en `Start()`, `OpenStorageTab()` y `PopulateCatalog()`.
  - Agregado bloqueo `InventoryUI.IsBlockedByPhoneOrTutorial()` en `OpenStorageTab()`.
  - Agregado cierre por `Escape` en `Update()`, respaldo `panelRoot.SetActive(false)` en `OnCloseClicked()` cuando no hay `BuildManager`, y desactivación de `contextualBar` en `OnDisable()`.
- `Assets/_Projet/Scripts/UI/HUDController.cs`:
  - Agregado guard `InventoryUI.IsBlockedByPhoneOrTutorial()` al abrir desde `inventoryButton`, `OnStorageButtonClicked()` y `OnBuildButtonClicked()`.
- `Assets/_Projet/Scripts/Core/Editor/QaInventarioUiEditModeTests.cs`:
  - Creada suite EditMode (`[Category("VDC_QA_INVENTARIO_UI")]`) con 6 pruebas cubriendo iconos sin cuadros blancos, fallback `spriteFront`, `2400x1080`/`1280x720`/`1920x1080`, `250 px`/`14 pt`/`RectMask2D`, `SetAsLastSibling`, toque exterior, limpieza de raycast cerrado, cierre sin `BuildManager`, bloqueo sobre Teléfono/Tutorial y presencia de `Escape`/`OnInventoryUpdated`.

## 4. Verificación

- Unity EditMode/PlayMode: `NOT_RUN` (prohibición explícita de ejecutar Unity).
- Verificación estática de sintaxis / balance de llaves en los archivos C# modificados y creados: ejecutada tras la última edición.
