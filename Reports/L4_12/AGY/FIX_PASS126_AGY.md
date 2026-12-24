# FIX_PASS126_AGY

## Resumen
Corrección mínima de las 6 fallas reportadas en `Reports/L4_12/pass126/fallas_detalle.txt` tras la pasada Unity 126.
En todos los casos, el código de producción es correcto y la falla radicaba en los mocks o invocación de ciclo de vida en los tests EditMode. No se modificó código de producción, `SaveData.cs`, `QuestSO.cs`, arte, escenas ni fórmulas de economía.

## Diagnóstico y Correcciones

### 1) `InventarioRefriEditModeTests.InventoryUI_MutualExclusion_Phone_OrderBoard_And_CookStation`
- **Lado del fallo**: Prueba (mock incompleto).
- **Causa**: `orderGo` se creaba con `orderGo.SetActive(false)` y nunca se activaba después de asignar `orderBoard.panelRoot = orderPanel`. Al llamar `orderBoard.Open()`, `orderPanel.activeSelf` pasaba a `true`, pero `orderPanel.activeInHierarchy` seguía siendo `false` porque su padre `orderGo` estaba inactivo. En consecuencia, `InventoryUI.Open()` (que comprueba `OrderBoardUI.Instance.panelRoot.activeInHierarchy`) no detectaba la pizarra como visible en jerarquía.
- **Corrección**: En `Assets/_Projet/Scripts/Core/Editor/InventarioRefriEditModeTests.cs`, se activó `orderGo.SetActive(true)` tras configurar `orderBoard.panelRoot` y `OrderBoardUI.Instance`.

### 2) `PanelPersonalEditModeTests` (2 fallas)
- **Lado del fallo**: Prueba (ciclo de vida EditMode).
- **Causa**:
  - `CloseByEscapeRouter_Dimmer_AndOnDisable_NeverLeavesHudBlocker`: `staff.gameObject.SetActive(false)` en EditMode no invoca automáticamente `OnDisable()`, por lo que `StaffMenuUI.OnDisable()` (que llama a `Close()`) no se ejecutaba y `menuRoot` permanecía activo.
  - `Coexistence_BlockedByPauseBuildPhoneKitchen_AndClosesSiblingHudPanels`: `staffGo.AddComponent<StaffMenuUI>()` en EditMode no invoca automáticamente `OnEnable()`, por lo que `StaffMenuUI` nunca se suscribía a `GameEvents.OnBuildModeToggled` antes de disparar `GameEvents.TriggerBuildModeToggled(true)`.
- **Corrección**: En `Assets/_Projet/Scripts/Core/Editor/PanelPersonalEditModeTests.cs`, se invocó `InvokeInstance(staff, "OnDisable")` tras `staff.gameObject.SetActive(false)` en la primera prueba, e `InvokeInstance(staff, "OnEnable")` tras `AddComponent<StaffMenuUI>()` (más `OnDisable` al cierre para limpiar la suscripción) en la segunda prueba.

### 3) `RecetasMaestriaEditModeTests.T3_ClientMenu_HidesApplianceRecipesWithoutAppliance_AndShowsWhenPlaced`
- **Lado del fallo**: Prueba (ciclo de vida EditMode).
- **Causa**: `RecipeManager.HasAvailableStationFor(rCocina)` consulta `CookingStation.allActiveStations`, lista que se puebla en `CookingStation.OnEnable()`. El test añadía `CookingStation` (`cocina`) con `AddComponent<CookingStation>()` sin invocar `OnEnable()`, dejando `allActiveStations` vacío. Por ello, `menu.Contains(rCocina)` devolvía `false` ya en la primera aserción (`Assert.IsTrue(menu.Contains(rCocina))`).
- **Corrección**: En `Assets/_Projet/Scripts/Core/Editor/RecetasMaestriaEditModeTests.cs`, se añadió `InvokeLifecycle(cocina, "OnEnable");` inmediatamente después de configurar `cocina.stationType = StationType.Cocina;`.

### 4) `ReglasConstruccionEditModeTests` (2 fallas)
  - `MovingAndSelling_LeaveNoPhantomOccupiedCells`
  - `Section46_ChairsLinkToNearestTableUpToCapacity_AndUnlinkOnMoveOrSell`
- **Lado del fallo**: Prueba (coordenada enviada a `BuildManager.UpdateHoverPosition`).
- **Causa**: `BuildManager.UpdateHoverPosition(Vector3 worldPos)` convierte `worldPos` mediante `GridManager.WorldToGrid(worldPos)` (`FloorToInt`) para obtener la celda de origen `currentHoverGrid`. Sin embargo, la prueba calculaba `worldPos` pasando el tamaño del mueble (`grid.GridToWorld(origin, 2, 2)` / `grid.GridToWorld(origin, so.GridWidth, so.GridDepth)`), lo que sumaba `+1.0f` en X e Y al centro de una mesa `2x2` y provocaba que `WorldToGrid` resolviera `(11, 11)` en lugar de `(10, 10)` (y `(15, 11)`/`(19, 11)` al mover). La mesa se colocaba correctamente, pero una celda desplazada, dejando `grid.GetCell(10, 10).occupyingObject` en `null`.
- **Corrección**: En `Assets/_Projet/Scripts/Core/Editor/ReglasConstruccionEditModeTests.cs`, se cambió `grid.GridToWorld(origin, so.GridWidth, so.GridDepth)` en `TryPlaceAt` y las llamadas `grid.GridToWorld(new Vector2Int(...), 2, 2)` en los movimientos a `grid.GridToWorld(...)` (tamaño de celda 1x1 por defecto, correspondiente a la celda origen).

## Verificación
- Se revisó `Reports/L4_12/AGY/REV_REGLAS_CONSTRUCCION.md` (sin conflictos con `exp_market`, ya que los tests usan `ZoneType.Dining`).
- Precompilación ejecutada con `python Reports/Dispatch/precompila.py`: **0 errores** en las 4 configuraciones (`Assembly-CSharp`, `Assembly-CSharp-Editor`, `Jugador-PC`, `Jugador-Android`).
