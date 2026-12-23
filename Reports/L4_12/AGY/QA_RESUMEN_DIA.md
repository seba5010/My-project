# QA_RESUMEN_DIA — Revisión y Corrección del Resumen del Día

- **Fecha**: 2026-12-23
- **Alcance**: `DayStatsTracker`, `DaySummaryUI`, emisores de gastos de compras (`PhoneShopService`, `MarketUI`, `VendorController`) y pruebas EditMode en `QaResumenDiaEditModeTests`.
- **Nota de ejecución**: Por instrucción explícita (`NO ejecutes Unity`), no se ejecutó el editor ni el Test Runner de Unity en esta sesión; las correcciones y pruebas EditMode fueron verificadas por inspección de código.

---

## Hallazgos y Correcciones

### 1. Ingresos, propinas, gastos de compras, clientes atendidos y clientes enojados
- **Bug encontrado 1 (Faltaba `PurchaseExpenses` / gastos de compras)**:
  - `DayStatsTracker` no estaba suscrito a `EconomyManager.OnCoinsSpent` ni acumulaba gastos de compras, y `DaySummaryUI` no mostraba el campo.
  - Además, `PhoneShopService` (3 puntos), `MarketUI` (2 puntos) y `VendorController` (1 punto) llamaban a `EconomyManager.SpendCoins(amount)` sin pasar `CoinSpendSource.Compra`, por lo que `EconomyManager.OnCoinsSpent` no se emitía para esas compras.
  - **Corrección**:
    - En [DayStatsTracker.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Managers/DayStatsTracker.cs): se agregó `PurchaseExpenses`, suscripción idempotente a `EconomyManager.OnCoinsSpent` filtrando `CoinSpendSource.Compra`, descuento en `CoinSource.Reembolso` (con piso `0`), reinicio en `Reset()` y persistencia opcional en `DayHistoryEntry`.
    - En [PhoneShopService.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Phone/PhoneShopService.cs), [MarketUI.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/MarketUI.cs) y [VendorController.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/NPC/VendorController.cs): se pasó `CoinSpendSource.Compra` en las llamadas a `SpendCoins`.
- **Bug encontrado 2 (Faltaba `AngryCustomers` / clientes que se fueron enojados)**:
  - `DayStatsTracker.HandleCustomerServed(object customer, bool satisfied)` ignoraba el caso `satisfied == false` y `DaySummaryUI` no mostraba clientes que se fueron enojados.
  - **Corrección**:
    - En [DayStatsTracker.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Managers/DayStatsTracker.cs): se agregó `AngryCustomers` (incrementado cuando `satisfied == false`) y se añadió deduplicación por `CustomerSessionId` (`seenCustomerSessions`, limpiado en `Reset()`) cuando `customer` es `CustomerController` con sesión válida, evitando contar dos veces la misma sesión de comensal (en grupos o al recalentar platos).
    - En [DaySummaryUI.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/DaySummaryUI.cs): se agregaron los textos `PurchaseExpensesText` (`Gastos de compras: ...`) y `AngryCustomersText` (`Se fueron enojados: ...`).

### 2. Unicidad diaria y no aparición si el local no abrió
- **Bug encontrado**:
  - `DaySummaryUI.HandleOperatingPhaseChanged` mostraba el resumen cada vez que se pasaba de `Open`/`Closing` a `Closed`, lo que permitía:
    1. Mostrar el resumen si el restaurante reabría y cerraba dos veces en el mismo día (`WorldClockManager.DayOfPlaythrough`).
    2. Mostrar el resumen si `RestaurantOperatingManager` arrancaba en `Closing` por comensales pendientes de una sesión previa y pasaba a `Closed` sin haber abierto en el turno actual.
- **Corrección**:
  - En [DaySummaryUI.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/DaySummaryUI.cs): se agregaron `openedInCurrentService` y `lastShownDay` (comparado contra `WorldClockManager.Instance.DayOfPlaythrough` cuando existe), garantizando que el resumen solo aparezca si el local abrió y como máximo una vez por día.
  - En [DayStatsTracker.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Managers/DayStatsTracker.cs): se agregó `hasOpenedInCurrentService` para no registrar un día fantasma en el historial si nunca abrió.

### 3. Cierre sin pausa ni bloqueo de clics
- **Verificación**:
  - `DaySummaryUI.Show()` y `DaySummaryUI.Hide()` no modifican `Time.timeScale`.
  - `DaySummaryUI.Hide()` desactiva tanto `panelRect` como `outsideCloseButton` (el catcher de toque exterior), y al quedar `IsVisible == false`, `EscapeRouter` deja de considerarlo un diálogo abierto.

### 4. Móvil vertical y horizontal (textos caben, >= 14 pt, sin cuadros blancos)
- **Bug encontrado**:
  - `DaySummaryUI.Show()` fijaba una altura estática de `290f` con `bottomY = 116f` siempre que `Application.isMobilePlatform` o `availableWidth < 1100f`, lo que en móvil horizontal (`availableHeight` ~390–450 px) empujaba la cabecera y el botón `CloseBtn` fuera de pantalla.
  - En móvil vertical angosto (~360–420 px), la grilla fija de 2 columnas reducía cada celda a ~130 px, provocando saltos de línea con solapamiento vertical.
- **Corrección**:
  - En [DaySummaryUI.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/DaySummaryUI.cs): se agregó `ApplyResponsiveLayout(availableWidth, availableHeight)` que usa 1 columna cuando `panelWidth < 560f` (móvil vertical) y 2 columnas x 5 filas cuando `panelWidth >= 560f`, ajusta `bottomY` en `shortLandscape` (`availableHeight < 540f`) y limita la altura total del panel al alto disponible. Todos los textos mantienen `MinFontSize = 14` y los fondos usan colores `UIDesignTheme` (sin cuadros blancos).

### 5. Historial de días anteriores acotado
- **Verificación**:
  - `DayStatsTracker.RecordDayHistory` y `DayStatsTracker.LoadDayHistory` mantienen el tope estricto `MaxHistoryDays = 7` en `PlayerPrefs` (`VDC_DayHistory`), y `seenCustomerSessions` se limpia en `Reset()` al abrir un nuevo turno.

---

## Archivos Modificados y Creados

- [DayStatsTracker.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Managers/DayStatsTracker.cs)
- [DaySummaryUI.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/DaySummaryUI.cs)
- [PhoneShopService.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Phone/PhoneShopService.cs)
- [MarketUI.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/MarketUI.cs)
- [VendorController.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/NPC/VendorController.cs)
- [QaResumenDiaEditModeTests.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/QaResumenDiaEditModeTests.cs) (nuevo)
- [QA_RESUMEN_DIA.md](file:///D:/escritorio/juego%20creado/My%20project/Reports/L4_12/AGY/QA_RESUMEN_DIA.md) (este informe)
