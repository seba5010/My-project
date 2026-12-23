# QA_TIENDA_TELEFONO — Revisión de la Tienda del Teléfono

**Fecha**: 2026-12-23  
**Ámbito**: `PhoneUIController.ShowShop`, `ShowCart`, `ExecutePurchase`, `ExecuteCartCheckout` y servicios asociados (`PhoneShopService`, `PhoneCartService`, `PhoneShopModels`, `PhoneMerchantPricing`, `PhoneParcelPickup`, `AudioManager`).  
**Restricciones aplicadas**: No se ejecutó Unity; no se modificaron `.asset`, `SaveData`, precios, fórmulas de economía, arte, escenas ni archivos excluidos (`CustomerController`, `Table`, `DeliveryCounter`, `CookingStation`, `CustomerManager`, `WorkerManager`, `CharacterSO`, `QuestManager`, `SaveData`).

---

## 1. Resumen Ejecutivo

La tienda del teléfono (`PhoneUIController.ShowShop` y `ShowCart` en `Assets/_Projet/Scripts/UI/PhoneUIController.cs`) y sus servicios (`PhoneShopService.cs`, `PhoneCartService.cs`, `PhoneShopModels.cs`) cumplen con la regla 11 y el contrato R27 de `AGENTS.md`. No se detectaron bugs funcionales reales en el código de producción; se amplió la suite de pruebas EditMode `Assets/_Projet/Scripts/Core/Editor/QaTiendaTelefonoEditModeTests.cs` (8 pruebas) para cubrir los 6 puntos de verificación solicitados sin llamar métodos `internal` desde el ensamblado Editor.

> **Nota de economía vigente (Chile 2026)**: `PhoneShopPricing.ParcelFlatFee` es `1500` (`$1.500`) en lugar del valor histórico `+5` mencionado en documentación previa; no se modificó por restricción de no alterar precios ni fórmulas de economía.

---

## 2. Verificación de los 6 Puntos QA

| # | Requisito QA | Estado | Evidencia en Código |
|---|---|---|---|
| 1 | Filtros por categoría muestran solo productos de esa categoría y sin cuadros blancos (R27) | OK | `PhoneUIController.ShowShop` (`CategoryRow`) + `FilterProducts` + `MatchesCategory` filtran `ProductGrid` por `Todos`, `Verduras`, `Carnes`, `Despensa`, `Condimentos` y `Procesados`. `ApplyShopIcon` usa fallback `Resources.Load<IngredientSO>("Ingredients/" + item.ingredientID)` y establece `image.enabled = icon != null;` para evitar cuadros blancos. |
| 2 | Selector de cantidad (`1`, `5`, `10`, `+`, `-`) no permite cantidades negativas ni comprar sin dinero suficiente | OK | `RenderSelectedProductCard` (`QtyRow`): `-` usa `Mathf.Max(1, quantity - 1)` (nunca `0` ni negativo), `+` usa `Mathf.Min(PhoneShopPricing.MaxQuantity, quantity + 1)`, y los chips `1`, `5`, `10` fijan esos valores. `ExecuteOrder` y `ExecuteCheckoutCart` validan `EconomyManager.Instance.HasCoins(cost)` antes de cobrar. |
| 3 | Entrega `Directo` cobra `+25%` y `Paquete Buzón` cobra cargo fijo una sola vez por pedido y el stock llega a la despensa una sola vez | OK | `PhoneShopPricing.TryGetTotal` aplica `DirectSurchargePercent = 25` en `Directo` y `ParcelFlatFee = 1500` en `Paquete`. En carrito multilínea (`PhoneCartService.TryGetTotals` y `PhoneShopService.ExecuteCheckoutCart`), `ParcelFlatFee` se descuenta en líneas posteriores a la primera (`sum > 0` / `specs.Count > 0`) cobrándose una sola vez por pedido. El stock en `Paquete` solo ingresa al retirar con `TryClaim`, que cambia `status = Entregado` y rechaza reclamos repetidos; en `Directo`, `purchaseLockUntil` (0.35 s) y `purchaseInProgress` evitan doble entrega. |
| 4 | Carrito multilínea cobra el total correcto, se vacía tras comprar y no cobra si la compra falla | OK | `PhoneCartService.TryGetTotals` y `PhoneShopService.ExecuteCheckoutCart` comparten el mismo cálculo por línea y descuento único de `ParcelFlatFee`. Al completar, `PhoneCartService.Clear()` vacía el carrito. Si falla `HasCoins`, `AddItem` o `SaveGame()`, `RollbackCheckout` revierte monedas, inventario, órdenes y restaura el carrito sin cobrar. |
| 5 | Stock actual mostrado coincide con el inventario | OK | `PhoneUIController.GetProductStock(item, CountInPantry, out isColdChain)` consulta `InventoryManager.Instance.GetItemCount` (sumando variante congelada si aplica cadena de frío) y lo muestra en `ProdCard_*` (`Tienes: X`) y `SelectedProductCard` (`Despensa: X un.`). |
| 6 | Suena `AudioManager.PlayCoin` al comprar | OK | `PhoneUIController.ExecutePurchase` (línea 2381) y `PhoneUIController.ExecuteCartCheckout` (línea 2597) invocan `AudioManager.Instance.PlayCoin()` únicamente cuando la compra/checkout resulta exitosa (`ok == true`). |

---

## 3. Pruebas EditMode (`QaTiendaTelefonoEditModeTests.cs`)

Archivo: `Assets/_Projet/Scripts/Core/Editor/QaTiendaTelefonoEditModeTests.cs` (`[Category("QA_TIENDA_TELEFONO")]`):

1. `FiltrosPorCategoria_MuestranLas6PildorasYFiltranCorrectamente` (incluye verificación de `ProductGrid` al pulsar `Pill_Verduras` y `Image.enabled == false` en `ProdCard_*/Icon` sin sprite).
2. `TarjetaSeleccionada_MuestraStockEnDespensaYSelectorCantidad` (incluye tope inferior `1` en `-` y rechazo sin dinero suficiente en `TryOrder`).
3. `EntregaDirectoVsPaquete_CompraInmediataYCobroExacto` (incluye rechazo de segundo `TryClaim` para garantizar llegada única a despensa).
4. `CarritoVariasLineas_CobroUnicoYRechazoSinDinero`
5. `DobleToqueUI_NoDuplicaCobroNiEntrega`
6. `RecargaPartida_ConservaInventarioDirectoYPaquetePendiente`
7. `PreciosChilenos_IconosSinCuadrosBlancosR27_YTextosLegibles`
8. `AudioPlayCoin_SuenaAlComprarYNoSiFalla`

**Nota de verificación**: No se ejecutó Unity en esta sesión por instrucción explícita; las pruebas usan APIs públicas y reflexión para miembros privados/internos. La compilación y ejecución en Unity Test Runner quedan pendientes de correrse en el editor.
