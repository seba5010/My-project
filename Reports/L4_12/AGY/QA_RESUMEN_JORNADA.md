# QA_RESUMEN_JORNADA — Auditoría de Resumen al Cerrar el Día

**Fecha**: 2026-12-24  
**Ámbito**: `DaySummaryUI`, `DayStatsTracker`, `EconomyManager`, `RestaurantOperatingManager`, `PhoneUIController`, `CookStationUI`, `EscapeRouter`, `ChileanCurrency` (solo análisis estático y edición de código; Unity no fue ejecutado por restricción de la tarea).

---

## 1. Hallazgos por Requisito

### a) Cuadre contable con `EconomyManager` y prevención de doble conteo
- **Estado inicial**:
  - `EconomyManager.RecordServiceIncome(dishSale, regularTip, musicTip, otherBonuses, source)` acumulaba `totalDishSales`, `totalRegularTips`, `totalMusicTips` y `totalOtherBonuses`, y emitía `OnCoinsEarned` con `CoinSource.Venta`, `CoinSource.Propina` (`regularTip + musicTip`) y `CoinSource.Otro` (`otherBonuses`).
  - `DayStatsTracker` registraba `Income` (`Venta`), `Tips` (`Propina`), `PurchaseExpenses` (`Compra` menos `Reembolso`) y `CustomersServed` (deduplicado por `CustomerSessionId`).
  - **Gap/Bug 1**: `DaySummaryUI` no mostraba **Propina musical** (`EconomyManager.TotalMusicTips`) ni **Bonos** (`EconomyManager.TotalOtherBonuses`).
  - **Gap/Bug 2**: Al recargar partida (`EconomyManager.LoadFromSaveData`), se llamaba `ResetAccounting()` en `EconomyManager`, pero no se reiniciaba `DayStatsTracker.Reset()`, pudiendo quedar contadores estáticos residuales de la sesión previa.
  - Reabrir el panel (`DaySummaryUI.Show()`) solo lee valores actuales y formatea cadenas; no duplica sumas.
- **Corrección mínima**:
  - Se agregaron `musicTipsText` (`MusicTipsText`) y `otherBonusesText` (`OtherBonusesText`) en `DaySummaryUI` leyendo `EconomyManager.Instance.TotalMusicTips` y `TotalOtherBonuses`, manteniendo `TipsText` (`Propinas`) con el total combinado (`regularTip + musicTip`) para compatibilidad con las pruebas existentes.
  - Se agregó `DayStatsTracker.Reset()` dentro de `EconomyManager.LoadFromSaveData(SaveData)`.

### b) `ResetAccounting()` al abrir el día siguiente y preservación de monedas
- **Estado inicial**:
  - **Bug confirmado**: `EconomyManager.ResetAccounting()` solo se llamaba en `LoadFromSaveData` y `RestoreReputationSnapshot`, **nunca** al abrir el restaurante para el día siguiente (`RestaurantOperatingManager.OpenRestaurant()`). Como consecuencia, `TotalDishSales`, `TotalRegularTips`, `TotalMusicTips` y `TotalOtherBonuses` se acumulaban entre jornadas.
  - `ResetAccounting()` únicamente pone en `0` los cuatro acumuladores contables (`totalDishSales`, `totalRegularTips`, `totalMusicTips`, `totalOtherBonuses`) y no modifica `coins`.
- **Corrección mínima**:
  - En `RestaurantOperatingManager.OpenRestaurant()`, tras `SetOperatingPhase(RestaurantOperatingState.Open)`, se invoca `EconomyManager.Instance?.ResetAccounting()`. La guarda de `OpenRestaurant()` (`if (State == Open || State == Opening) return;`) garantiza una única ejecución por apertura.

### c) Reglas R27 y 4.6.1, `EscapeRouter`, HUD y exclusión mutua
- **R27 y 4.6.1**:
  - Sin cuadros blancos en `DaySummaryUI`: todas las imágenes usan colores explícitos de `UIDesignTheme` o transparencia `alpha = 0` (`OutsideCloseCatcher`).
  - Textos con `MinFontSize = 14`, `HorizontalWrapMode.Wrap` y `VerticalOverflow = Overflow` en métricas y línea `Mañana:`. Se ajustó la altura de `DaySummaryPanel` en `ApplyResponsiveLayout` (`490f` en columna única y `340f` en 2 columnas) para alojar las 12 métricas sin truncamiento.
  - Botón cerrar (`CloseBtn`) ejecuta `transform.SetAsLastSibling()` en `EnsureUI()`, `Show()` y `RefreshContent()`.
  - Al cerrar (`Hide()`), tanto `panelRect` como `outsideCloseButton` quedan desactivados (`SetActive(false)`), por lo que no bloquean el HUD ni `EscapeRouter.IsAnyDialogOpen()` ni `UIInputFocusGuard.IsModalBlockingWorld`.
- **`EscapeRouter` (Bug menor)**:
  - `DaySummaryUI` consumía `EscapeRouter.TryConsume(EscapePriority.Dialog)` en `Update()`, pero no se registraba en la pila LIFO (`EscapeRouter.Register(this, Hide)` / `Unregister(this)`). Se agregó registro en `Show()` y desregistro en `Hide()`, `OnDisable()` y `OnDestroy()`.
- **Exclusión mutua con Teléfono y Cocina (Bug confirmado)**:
  - `DaySummaryUI.Show()` no cerraba `PhoneUIController` ni `CookStationUI` si estaban abiertos, ni `PhoneUIController.TogglePhone()` / `OpenToView()` ni `CookStationUI.OpenForStation()` / `OpenForAppliance()` cerraban `DaySummaryUI` si estaba visible.
  - **Corrección mínima**: Se agregó cierre mutuo en `DaySummaryUI.Show()`, `PhoneUIController.TogglePhone()`, `PhoneUIController.OpenToView()` y `CookStationUI.OpenForStation()` / `OpenForAppliance()`.

### d) Formato de moneda chilena (`ChileanCurrency`)
- Verificado en `DaySummaryUI.RefreshContent()` y `PhoneUIController.Apps.cs` (`ShowMiDia`): todos los montos monetarios (`Ingresos`, `Propinas`, `Propina musical`, `Bonos`, `Gastos de compras`, `Saldo`, historial) utilizan `ChileanCurrency.Format(...)` de manera coherente.

---

## 2. Archivos Modificados y Creados

- [RestaurantOperatingManager.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Managers/RestaurantOperatingManager.cs): llamada a `EconomyManager.Instance?.ResetAccounting()` al abrir jornada.
- [EconomyManager.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Economy/EconomyManager.cs): llamada a `DayStatsTracker.Reset()` en `LoadFromSaveData`.
- [DaySummaryUI.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/DaySummaryUI.cs): campos `MusicTipsText` y `OtherBonusesText`, ajuste de layout de 12 métricas, registro en `EscapeRouter` y exclusión mutua con `PhoneUIController` y `CookStationUI`.
- [PhoneUIController.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/PhoneUIController.cs): cierre de `DaySummaryUI` al abrir el teléfono (`TogglePhone` / `OpenToView`).
- [CookStationUI.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/CookStationUI.cs): cierre de `DaySummaryUI` al abrir estación o electrodoméstico.
- [ResumenJornadaEditModeTests.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/ResumenJornadaEditModeTests.cs): nueva suite EditMode con `MockSaveManager`, sin `DontDestroyOnLoad`, sin `while` sin límite y con reflexión exacta.

---

## 3. Verificación
- **Compilación / Ejecución en Unity**: No ejecutada (prohibido ejecutar Unity en esta tarea). Se verificó por inspección directa de firmas, tipos y referencias en código fuente.
