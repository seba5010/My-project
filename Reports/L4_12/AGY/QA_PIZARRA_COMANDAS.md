# QA_PIZARRA_COMANDAS — Informe de Revisión y Corrección

## 1. Alcance revisado
- `Assets/_Projet/Scripts/UI/OrderBoardUI.cs`
- `Assets/_Projet/Scripts/UI/OrderCardUI.cs`
- `Assets/_Projet/Scripts/UI/OrderBoardService.cs`
- `Assets/_Projet/Scripts/UI/OrderBoardInitializer.cs`
- `Assets/_Projet/Scripts/UI/EscapeRouter.cs` y `Assets/_Projet/Scripts/UI/HUDController.cs`
- Pruebas existentes: `OrderBoardQaEditModeTests.cs`, `OrderBoardServiceEditModeTests.cs`, `FixOrderCardTimerEditModeTests.cs`

## 2. Verificación de contratos (PC y Móvil)
- **Canvas y sortingOrder**: `OrderBoardInitializer.CreateProgrammaticOrderBoard()` crea `OrderBoardCanvas` (`ScreenSpaceOverlay`, `sortingOrder = 200`, `CanvasScaler` `1920x1080`, `matchWidthOrHeight = 0.5f`, `SafeAreaFitter`).
- **Aparición/desaparición y estados**: `OrderBoardService` suscribe a `OnCustomerOrdered`, `OnCustomerServed`, `OnCustomerLeft`, `OnDishReady` y `OnDishBurnt`, manteniendo estados `Pending`, `Cooking`, `Ready`, `Delivered` y `Cancelled`, con colores diferenciados en `OrderBoardUI.GetStateColor` y ordenamiento en `CompareByUrgency` (`patienceRemaining`, `orderTime`, `orderId`).
- **Barra de paciencia (R28)**: `OrderCardUI.UpdatePatienceDisplay()` ancla `anchorMin = anchorMax = pivot = anchoredPosition = Vector2.zero` y oculta la imagen cuando `ratio <= 0.001f`.
- **Icono de receta sin cuadros blancos (R27)**: `OrderCardUI.RefreshDisplay()` asigna `enabled = false` y `sprite = null` cuando `finishedDishSprite == null`.
- **Cierre y jerarquía**: `closeButton.transform.SetAsLastSibling()` en `SetupCloseButton()`, `Open()`, `RebuildOrderList()` y `RebuildWorkerList()`. Cierre mediante `backdropRoot` (dimmer `Button`), `EscapeRouter.Register(this, Close)` y `EscapeRouter.TryConsume(EscapePriority.Panel)`.
- **Scroll y límite de área**: `ScrollRect` vertical con `RectMask2D` en `Viewport` (`EnsureScrollMasks()`), tamaño responsivo `CalculateResponsivePanelSize` (`<= 520x720`).

## 3. Bugs confirmados y correcciones mínimas aplicadas
1. **Tarjetas fantasma y desincronización de estado en pizarra abierta (`OrderBoardUI.RefreshAllCards`)**:
   - *Hallazgo*: Cuando la pizarra permanecía abierta (`_isOpen == true`), `RefreshAllCards()` solo llamaba a `card.RefreshTimer()` sobre la copia en caché `_orderInfo`, sin validar si `OrderBoardService.Instance.GetActiveOrders()` había cambiado por retiros sin evento inmediato (ej. `Table.RemoveDinerOrder` en salida cortés / `ReceiveDish` marcando `isServed = true`) o cambios de estado (`Pending` <-> `Cooking` <-> `Ready`).
   - *Corrección*: `OrderBoardUI.RefreshAllCards()` compara `GetActiveOrders()` contra `_activeCards` (`Count`, `orderId`, `state`, `finishedDishSprite`) y ejecuta `RebuildOrderList()` si hay diferencias.
2. **Posible bloqueo de HUD / estado inicial si referencias se asignan tras `Awake` (`OrderBoardUI.cs`)**:
   - *Hallazgo*: En la creación programática, `OrderBoardInitializer` asigna `backdropRoot` y `panelRoot` después de `AddComponent<OrderBoardUI>()`, por lo que `Awake()` corría antes de tener dichas referencias, y `SetCanvasRaycasterEnabled` solo buscaba `GraphicRaycaster` en el mismo `GameObject`.
   - *Corrección*: Se extrajo `ApplyClosedVisualState()` y se invoca en `Awake()`, `Start()` (si `!_isOpen`), `HandleSceneLoaded` (escenas no restaurante) y `Close()`. `SetCanvasRaycasterEnabled` usa `GetComponent<GraphicRaycaster>() ?? GetComponentInParent<GraphicRaycaster>(true)`.
3. **Textos truncados de recetas largas (`OrderCardUI.RefreshDisplay`)**:
   - *Hallazgo*: `OrderCardUI.RefreshDisplay()` no forzaba `horizontalOverflow = HorizontalWrapMode.Wrap` ni `verticalOverflow = VerticalWrapMode.Overflow` en `recipeNameText`, dejando que instancias con valores por defecto de `Text` truncaran nombres largos.
   - *Corrección*: Se configuraron explícitamente `HorizontalWrapMode.Wrap` y `VerticalWrapMode.Overflow` en `OrderCardUI.RefreshDisplay()`.
4. **Reversión de tarjeta `Ready` al quemarse el plato (`OrderBoardService.OnDishBurntHandler`)**:
   - *Hallazgo*: `OnDishBurntHandler` retornaba temprano si `station.FinishedDish == null`, impidiendo revertir comandas `Ready` cuyo `readyDish` ya estuviera nulo o inseguro para esa receta.
   - *Corrección*: Si `burntDish == null`, se evalúa el fallback sobre órdenes `Ready` de la misma `recipeId` cuyo `readyDish` sea nulo o inseguro/no cocido (`!isCooked || !IsSafeToServe()`), manteniendo intactas las órdenes con otros platos sanos.
5. **Duplicados tras recarga**:
   - *Verificación*: Se confirmó que `OrderBoardService.GetOrderKey` (`CustomerSessionId + recipeID`), `PurgeStaleOrders()` y `RestoreOrderFromTable()` ya previenen duplicados al recargar/restaurar; se cubrió con prueba de regresión dedicada.

## 4. Pruebas EditMode agregadas y compilación
- Archivo creado: `Assets/_Projet/Scripts/Core/Editor/PizarraComandasEditModeTests.cs` (`[Category("QA_PIZARRA_COMANDAS")]`, 6 pruebas: `T1` a `T6`, sin `DontDestroyOnLoad`).
- Resultado de `python Reports/Dispatch/precompila.py`:
  - `Assembly-CSharp`: `0 errores`
  - `Assembly-CSharp-Editor`: `0 errores`
  - `Jugador-PC`: `0 errores`
  - `Jugador-Android`: `0 errores`
