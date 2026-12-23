# REV_CRUZADO_RESUMEN — Revisión cruzada QA_RESUMEN_DIA

- **Fecha**: 2026-12-23
- **Revisor**: Codex (revisión cruzada estática, sin ejecutar Unity)
- **Alcance revisado**: `DayStatsTracker.cs`, `DaySummaryUI.cs`, `EconomyManager.cs`, `PhoneShopService.cs`, `MarketUI.cs`, `VendorController.cs`, `QaResumenDiaEditModeTests.cs` y suscriptores/eventos relacionados con gasto.
- **Restricciones respetadas**: no Unity, no git, no cambios en arte/escenas/SaveData/QuestSO/fórmulas de precios o tiempos. No se tocaron `CustomerManager`, `WorkerController`, `KitchenActor`, `Table.cs` ni `SaveData`.

## 1) Cambio clave revisado: `CoinSpendSource.Compra` en compras

### Verificación de emisores
- `PhoneShopService.cs`: pasa `CoinSpendSource.Compra` en compra directa (línea ~299), checkout de carrito (línea ~456) y aceleración express de paquete (línea ~696). OK.
- `MarketUI.cs`: pasa `CoinSpendSource.Compra` en compra individual (línea ~469) y `QuickBuy` (línea ~498). OK.
- `VendorController.cs`: pasa `CoinSpendSource.Compra` en compra a vendedor NPC (línea ~375). OK.
- Otros `SpendCoins(...)` revisados (no compras de insumos del teléfono/mercado): `BuildManager` usa overload 1-arg (sin fuente), `ExpansionManager` usa 1-arg, `KitchenEquipmentView` usa 1-arg, `FastTravelStop` usa 1-arg, `CropPlot` usa `CoinSpendSource.Siembra`. `MoteCartVendor` ya usaba `CoinSpendSource.Compra` por defecto (`spendSource = CoinSpendSource.Compra`) y no fue parte del diff reportado; su conteo como compra es consistente.

### Suscriptores de `EconomyManager.OnCoinsSpent`
Búsqueda en `Assets/_Projet/Scripts`: **solo 1 suscriptor real**.
- `DayStatsTracker.cs` se suscribe/desuscribe en `Initialize()` (líneas 84/90) y filtra en `HandleCoinsSpent`: `if (amount <= 0 || source != CoinSpendSource.Compra) return; PurchaseExpenses += amount;`.
- `EconomyManager.cs` declara y dispara el evento de forma resiliente (R34, try/catch por listener). No hay otros suscriptores.

### Eventos/dependencias por fuente de gasto (misiones, logros, estadísticas, maestría)
- `EconomyManager.LastSpendSource/LastSpendAmount`: solo se asignan en `SpendCoins(int, CoinSpendSource)` y se leen en tests EditMode (`HuertoFix2EditModeTests`, `QaHuertoEditModeTests`, `L6_04B_InteraccionesPlazaEditModeTests`). No hay lógica de gameplay que tome decisiones por `LastSpendSource`.
- `QuestManager`: no escucha `OnCoinsSpent` ni `LastSpendSource`; su progreso de compras/colección usa `GameEvents.TriggerQuestProgressMade(...)` (p. ej. `MarketUI` dispara `CollectIngredients` tras compra exitosa, igual que antes). No hay doble conteo por la nueva fuente.
- Maestría/logros: no se encontraron suscriptores de `OnCoinsSpent` ni lecturas de fuente de gasto.
- `DayStatsTracker` es la única estadística que depende de la fuente de gasto y solo suma `Compra`.

**Conclusión del cambio de fuente**: no hay doble conteo por suscriptores múltiples de `OnCoinsSpent`. El cambio no altera la deducción de monedas (el overload con fuente delega en `SpendCoins(int)` y solo luego registra fuente + emite evento).

## 2) Bug real encontrado y corregido (mínimo)

### Bug: rollback de PhoneShopService no compensaba `PurchaseExpenses`
**Evidencia**:
- `DayStatsTracker` suma `PurchaseExpenses` cuando recibe `OnCoinsSpent` con `CoinSpendSource.Compra`.
- `PhoneShopService` ahora gasta con `CoinSpendSource.Compra` (correcto), pero sus rollbacks por fallo de inventario/guardado usaban `EconomyManager.RestoreCoinsSnapshot(previousCoins)`.
- `RestoreCoinsSnapshot` solo restaura saldo y dispara `OnCoinsChanged`; **no emite** `CoinSource.Reembolso` ni toca `DayStatsTracker`. Por tanto, una compra del teléfono que fallara después del cobro (entrega directa fallida, carrito fallido, save fallido, o express fallido al guardar) dejaba el dinero restaurado pero **inflaba `Gastos de compras`** del resumen.
- `MarketUI` y `VendorController` sí hacían rollback correcto con `AddCoins(..., CoinSource.Reembolso)`, y `DayStatsTracker.HandleCoinsEarned` ya descuenta reembolsos de `PurchaseExpenses` (`Mathf.Max(0, PurchaseExpenses - amount)`).

**Corrección mínima aplicada** (`PhoneShopService.cs`):
- Compra directa (fallo de entrega y fallo de guardado): reemplazado `RestoreCoinsSnapshot(previousCoins)` por `AddCoins(cost, CoinSource.Reembolso)`.
- Checkout carrito (`RollbackCheckout`): calcula `refund = previousCoins - Coins` y usa `AddCoins(refund, CoinSource.Reembolso)`; mantiene fallback a snapshot solo si no hay delta positivo (defensivo).
- Envío express (fallo de guardado): reemplazado `RestoreCoinsSnapshot(previousCoins)` por `AddCoins(ExpressAccelerationCost, CoinSource.Reembolso)`.

**Por qué es seguro**: `AddCoins` con `CoinSource.Reembolso` no dispara progreso de misión `EarnCoins` (EconomyManager lo excluye), sí dispara `OnCoinsEarned` para que `DayStatsTracker` reste el gasto revertido, y restaura el saldo. No cambia precios/tiempos/fórmulas ni SaveData.

## 3) DayStatsTracker — revisión

- **PurchaseExpenses**: se inicializa/resetea en `Reset()`; se persiste en historial (`DayHistoryEntry.purchaseExpenses`); se descuenta con `CoinSource.Reembolso`; se suma solo con `CoinSpendSource.Compra`. OK.
- **AngryCustomers**: se incrementa solo cuando `satisfied == false`; `CustomersServed` solo cuando `satisfied == true`. OK.
- **Deduplicación de sesión**: usa `seenCustomerSessions` con `CustomerSessionId` para clientes `CustomerController`; evita doble conteo en grupos/recalentados. OK.
- **hasOpenedInCurrentService**: se arma al adjuntar manager (`Open => true`) y en transiciones: `Open` => true + `Reset()`; `Closed` después de servicio activo y habiendo abierto => registra historial y pasa a false. Evita registrar día fantasma/resumen sin apertura. OK.
- **Reinicio/recarga**: `Initialize()` es idempotente, re-suscribe eventos y re-adjunta `RestaurantOperatingManager.Instance`. `AttachOperatingManager` reemplaza manager anterior si cambia. Esto soporta recarga de escena con manager nuevo.

**Observación (no corregida, riesgo bajo)**: tanto `DayStatsTracker` como `DaySummaryUI` marcan `openedInCurrentService` solo cuando el estado actual al adjuntar es `Open` (no `Closing`). Si se adjuntaran por primera vez durante `Closing`, podrían perder ese cierre. No se observó ruta concreta en código que haga esto en bootstrap normal (`TryAutoBindOperatingManager` se ejecuta en OnEnable/Start y reintenta), y cambiarlo tocaría la semántica del bug ya corregido ("no mostrar si arrancaba en Closing sin abrir"). Lo dejo como observación.

## 4) DaySummaryUI — revisión

- **openedInCurrentService / lastShownDay**: evita mostrar si nunca abrió y evita doble mostrar por mismo `DayOfPlaythrough` (usa `WorldClockManager.Instance.DayOfPlaythrough` cuando existe). `lastShownDay` se inicializa en `-1` en instancia nueva. OK.
- **Cierre normal**: en transición `Open/Closing -> Closed` con `openedInCurrentService == true`, marca false, valida día y llama `Show()`. OK.
- **Apertura**: en `Open` marca `openedInCurrentService = true`, limpia `latestShiftSummary` y oculta si visible. OK.
- **Después de recargar partida**: `DaySummaryUI` es MonoBehaviour de escena (nueva instancia => `lastShownDay = -1`). En `OnEnable/Start` hace `EnsureUI()`, suscribe resumen de turno y auto-bindea `RestaurantOperatingManager` (con reintento en Update). Si la partida recargada entra en un día normal y el manager transiciona `Open -> Closing -> Closed`, la condición de mostrar se cumple. También evita reaparecer dos veces en el mismo día.
- **No pausa/bloqueo**: `Show/Hide` no tocan `Time.timeScale`; `Hide` desactiva panel y catcher exterior.

## 5) Pruebas/compilación

- No ejecuté Unity/Test Runner (pedido explícito).
- Verifiqué por inspección estática que el fix usa APIs existentes (`EconomyManager.AddCoins(int, CoinSource)`, `CoinSource.Reembolso`) y tipos ya importados en `PhoneShopService`.
- La prueba `QaResumenDiaEditModeTests.ContadoresDelDia_CuadranIngresosPropinasGastosComprasAtendidosYEnojados` cubre compra + reembolso y sigue siendo coherente con el comportamiento corregido.
- **Prueba faltante recomendada (pendiente, no la agregué fuera de lo pedido)**: caso EditMode donde un gasto `CoinSpendSource.Compra` se revierte con `AddCoins(..., CoinSource.Reembolso)` en flujo tipo teléfono/carrito (o simulando rollback) para asegurar que `PurchaseExpenses` vuelve a 0; y/o caso de compra telefónica fallida si se expone un hook de prueba.

## Archivos tocados por esta revisión cruzada

- `Assets/_Projet/Scripts/Phone/PhoneShopService.cs` — fix mínimo de rollback para no inflar `PurchaseExpenses`.
- `Reports/L4_12/AGY/REV_CRUZADO_RESUMEN.md` — este informe.
