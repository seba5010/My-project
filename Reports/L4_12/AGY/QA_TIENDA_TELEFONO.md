# QA_TIENDA_TELEFONO — Auditoría de Tienda del Teléfono (R11 y R27)

**Fecha:** 2026-12-24  
**Ámbito:** `PhoneUIController.ShowShop`, `PhoneShopService`, `PhoneCartService`, `PhoneShopModels` y `TiendaTelefonoEditModeTests.cs`  
**Restricciones respetadas:** Sin ejecución de Unity, sin comandos git destructivos/commit/push, sin tocar `SaveData.cs`, `SaveManager.cs`, `QuestSO.cs`, arte, escenas, precios ni fórmulas.

---

## 1. Resumen Ejecutivo

Se auditó el flujo completo de la Tienda Online del teléfono (`PhoneUIController.ShowShop`, `PhoneShopService`, `PhoneCartService` y `PhoneShopModels`) frente a la regla **R11** y el contrato uGUI **R27** de `AGENTS.md`.

- **Bugs de producción encontrados:** **0** (la lógica de filtros, stock en tarjeta destacada, selector de cantidades, recargos, doble cobro, carrito multilínea, `AudioManager.PlayCoin`, persistencia/reclamo único de paquetes, bloqueo por nivel y R27 ya se encuentra correctamente implementada).
- **Mejoras en pruebas (`Assets/_Projet/Scripts/Core/Editor/TiendaTelefonoEditModeTests.cs`):**
  - `ResetSingletons()` ahora destruye instancias previas con `DestroyImmediate` antes de crear/activar los singletons de prueba.
  - `TearDown()` envuelto en bloque `try { ... } finally { ... }` para garantizar limpieza de singletons, archivos temporales y verificación de integridad del save real.
  - Añadidos 3 casos nuevos de prueba (`NivelMayorBloqueado_RechazadoEnCompraDirectaYCarrito`, `SelectorCantidadUI_NoBajaDeUnoYNoCobraSiFaltaOro`, `TodasCategoriasR11YContratosR27_PresentesYSinProductosHuerfanos`).
- **Precompilación (`python Reports/Dispatch/precompila.py`):** **0 errores** en los 4 ensamblados (`Assembly-CSharp`, `Assembly-CSharp-Editor`, `Jugador-PC`, `Jugador-Android`).

---

## 2. Matriz de Verificación en Código

| # | Requisito Auditado | Estado | Evidencia en Código |
|---|---|---|---|
| 1 | **Filtros R11 (`Todos`, `Verduras`, `Carnes`, `Despensa`, `Condimentos`, `Procesados`) y cero productos sin categoría** | **PASS** | `PhoneUIController.ShowShop` (L1873-1878) crea las 6 píldoras. `MatchesCategory` (L2337-2416) clasifica los ingredientes y excluye procesados/aderezos/conservas de `Verduras` y `Carnes`. Verificación estática sobre los **131** `IngredientSO` comprables en `Assets/_Projet/Resources/Ingredients/`: **0** sin categoría. |
| 2 | **Tarjeta destacada muestra stock actual de despensa y se actualiza al comprar** | **PASS** | `RenderSelectedProductCard` (L1942-1994) consulta `GetProductStock(item, CountInPantry, out bool isColdChain)` y muestra `"Despensa: X un."` o `"Sin stock en despensa"`. Al confirmar compra directa, `ExecutePurchase` (L2439-2441) invoca `ShowShop()`, re-renderizando la tarjeta con el stock actualizado. |
| 3 | **Selector de cantidad (`-`, `1`, `5`, `10`, `+`) no permite `<= 0` ni exceder el oro disponible al comprar** | **PASS** | `-` usa `Mathf.Max(1, quantity - 1)` (L2019); `+` usa `Mathf.Min(PhoneShopPricing.MaxQuantity, quantity + 1)` (L2032); los chips `1`, `5`, `10` son positivos. Cuando `coins < total`, el botón pasa a `ShopStyle.LowBalance` (L2068) y `PhoneShopService.ExecuteOrder` (L299-303) rechaza con `EconomyManager.Instance.HasCoins(cost)` sin cobrar ni entregar. `PhoneShopPricing.TryGetTotal` y `PhoneCartService.Add` rechazan cantidades `<= 0` o `> MaxQuantity` (20). |
| 4 | **Entrega `Directo` (+25%) y `Paquete` (+tarifa fija según código actual)** | **PASS** | En `PhoneShopModels.cs`: `DirectSurchargePercent = 25` (`(subtotal * 25 + 99) / 100`, L76-78) y `ParcelFlatFee = 1500` (L61; cifra vigente de economía CLP 2026 en código, no modificada; `AGENTS.md` R11 conserva la referencia histórica `+5🪙`). |
| 5 | **Comprar directo y agregar al carrito no cobran dos veces** | **PASS** | `ExecutePurchase` aplica lock temporal `purchaseLockUntil` (0.35 s, L2432-2433) y `PhoneShopService.TryOrder` usa `purchaseInProgress` (L269-282). El botón `+ Al Carrito` solo llama a `PhoneCartService.Add` (L2072), que no interactúa con `EconomyManager`. `ExecuteCartCheckout` usa `checkoutLockUntil` (0.5 s) y `TryCheckoutCart` usa `purchaseInProgress` (L384-397). |
| 6 | **Carrito multilínea suma bien, se vacía al pagar y no cobra si falta oro** | **PASS** | `PhoneCartService.TryGetTotals` (L125-175) y `PhoneShopService.ExecuteCheckoutCart` (L410-446) aplican `ParcelFlatFee` una sola vez por carrito (descontándolo en líneas adicionales). Si `!HasCoins((int)total)`, aborta sin cobrar ni limpiar. Tras éxito, `PhoneCartService.Clear()` (L492) vacía el carrito; si `SaveGame()` falla, revierte monedas, inventario, pedidos y carrito (`RollbackCheckout`). |
| 7 | **Suena `AudioManager.PlayCoin`** | **PASS** | `ExecutePurchase` (L2439) y `ExecuteCartCheckout` (L2655) ejecutan `audioManagerRef.PlayCoin()` cuando la compra tiene éxito. |
| 8 | **Paquetes del buzón llegan una sola vez al inventario y sobreviven a guardar/recargar** | **PASS** | `ExecuteOrder` con `PhoneDeliveryMode.Paquete` persiste `PhoneShopOrder` con `status = EnCamino` y `availableAtUtc = now + 120` en `Data.phoneShopOrders` sin agregar al inventario. `TryClaim` -> `ExecuteClaim` (L624-662) verifica `status == ListoParaRetirar`, agrega al inventario, cambia a `Entregado` y guarda; reclamos posteriores retornan `false`. |
| 9 | **Productos con nivel de desbloqueo mayor no se pueden comprar** | **PASS** | `RebuildVisibleCatalog` (L118) oculta ítems sin stock cuyo `unlockLevel > effectiveLevel`. `ExecuteOrder` (L291), `ExecuteCheckoutCart` (L420) y `PhoneCartService.TryGetTotals` (L149) bloquean la compra si `GetEffectivePlayerLevel() < item.unlockLevel`. |
| 10 | **Sin cuadros blancos ni textos cortados (R27)** | **PASS** | `ApplyShopIcon` (L2182-2194) consulta `Ingredients/{id}` como fallback y asigna `image.enabled = icon != null` (evita cuadros blancos). `PhoneUIController` agrega `RectMask2D` en `screenArea` (L999) y `viewport` (L1010). `ProductGrid` usa `cellSize.x = 280` (92% = 257.6 px >= 250 px) con `resizeTextForBestFit = true`, y `SelectedProductCard` fija `NameCol.minWidth = 250` con `FitShopText`. |

---

## 3. Verificación de Compilación

Comando ejecutado después de la última edición en `Assets/_Projet/Scripts/Core/Editor/TiendaTelefonoEditModeTests.cs`:

```text
python Reports/Dispatch/precompila.py
```

Resultado:
- `Assembly-CSharp`: **0 errores**
- `Assembly-CSharp-Editor`: **0 errores**
- `Jugador-PC`: **0 errores**
- `Jugador-Android`: **0 errores**
