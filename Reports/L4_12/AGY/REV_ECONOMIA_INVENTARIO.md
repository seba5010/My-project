# REV_ECONOMIA_INVENTARIO

## Alcance
- Revisados (únicos editables): `Assets/_Projet/Scripts/Economy/EconomyManager.cs`, `ChileanCurrency.cs`, `ChileEconomyPrices.cs`, `MerchantStall.cs`, `MusicTasteTipPolicy.cs`, `OperatingCashConfirmation.cs`, `Assets/_Projet/Scripts/Inventory/InventoryManager.cs`.
- No ejecuté Unity. No se cambió `SaveData`, ni fórmulas/precios/tiempos (incl. `ChileEconomyPrices.InitialWorkingCapital = 250000`).
- Verificación de firmas/usos en `Assets/_Projet/Scripts/Core/Editor/` antes de cambios: `AddCoins`/`SpendCoins`/`RecordServiceIncome` tienen usos extensos (tests y runners) y no se cambiaron firmas; `AddItem`/`RemoveItem` solo aparecen en `InventoryLoadSanityEditModeTests.cs` y no se cambiaron firmas.

## Hallazgos verificados

### 1) Economía — evento espurio en saturación (corregido)
- **Evidencia:** `EconomyManager.AddCoins` sumaba con saturación, pero aun cuando `credited == 0` (cartera ya en `int.MaxValue`) escribía save y disparaba `GameEvents.TriggerCoinsChanged` (`Assets/_Projet/Scripts/Economy/EconomyManager.cs:240-258` antes del cambio).
- **Riesgo real:** evento de "oro cambiado" sin cambio real de saldo; contradice "gastar y ganar disparan OnGoldChanged una vez" en el caso borde de saturación.
- **Corrección mínima:** si `credited <= 0` retorna sin persistir/disparar evento/quest progress (`EconomyManager.cs:240-263`).

### 2) Economía — `RecordServiceIncome` emitía componentes sin crédito real en saturación (corregido)
- **Evidencia:** `RecordServiceIncome` calculaba total y llamaba `AddCoins`, pero siempre emitía `RaiseCoinsEarned` por venta/propina/otro al final, incluso si la cartera no podía acreditar nada (`Assets/_Projet/Scripts/Economy/EconomyManager.cs:265-296` antes del cambio).
- **Riesgo real:** eventos de ingreso sin cambio real de monedas en overflow/saturación (borde extremo).
- **Corrección mínima:** captura `previousCoins`, y si `coins <= previousCoins` no emite eventos de componentes (`EconomyManager.cs:265-304`). Los acumuladores contables conservan el registro (sin tocar fórmulas ni precios).

### 3) Inventario — `AddItem(out addedAmount)` aceptaba IDs con normalización vacía (corregido)
- **Evidencia:** `AddItem(string,int)` rechazaba `NormalizeItemID(itemID)` vacío (`Assets/_Projet/Scripts/Inventory/InventoryManager.cs:185-198`), pero la sobrecarga `AddItem(string,int,out int)` solo validaba whitespace y no la normalización (`InventoryManager.cs:206-226` antes del cambio). Ejemplo: `"ing_"` normaliza a `""` (`NormalizeItemID`, `InventoryManager.cs:122-166`).
- **Riesgo real:** la sobrecarga podía aceptar un ID inválido, reportar éxito parcial/falso positivo y disparar evento para una clave que luego `SyncToSave`/`MergeIntoCanonicalInventory` descarta por ser inválida (`InventoryManager.cs:321-373`).
- **Corrección mínima:** misma guarda `NormalizeItemID(itemID)` en la sobrecarga out (`InventoryManager.cs:206-229`).

### 4) Inventario — evento/persistencia espuria al no agregar nada por saturación (corregido)
- **Evidencia:** `AddItem(string,int)` siempre hacía `SyncToSave()` y `TriggerInventoryUpdated` aun si la suma saturada no agregaba unidades reales (`InventoryManager.cs:185-198` antes del cambio).
- **Riesgo real:** evento espurio de inventario sin cambio real (borde de saturación `int.MaxValue`).
- **Corrección mínima:** calcula `addedAmount` y solo sincroniza/dispara evento cuando `addedAmount > 0`; mantiene `return true` por compatibilidad con el test existente de saturación (`InventoryManager.cs:185-204`).

## Verificaciones sin bug (falso positivo / ya cubierto)
- **Monedas nunca negativas:** `SpendCoins` rechaza saldo insuficiente (`EconomyManager.cs:309-321`); `AddCoins` ignora montos <= 0 y satura a `int.MaxValue` (`240-263`); `LoadFromSaveData`/`RestoreCoinsSnapshot`/`RestoreReputationSnapshot` clampean a >= 0 (`221-233,343-367`); `ModifyReputation` clampa a >= 0 (`374-382`).
- **Gastar/ganar dispara OnGoldChanged una vez por operación real:** `SpendCoins` dispara una sola vez (`319`); `AddCoins` una sola vez (`260`); `RecordServiceIncome` suprime broadcast consolidado y usa `AddCoins` una vez (`288-304`) => 1 `TriggerCoinsChanged` por ingreso real.
- **Compras rechazadas no descuentan (lado Economía):** `SpendCoins` es atómico (comprueba saldo antes de descontar). Los flujos de compra revisados (`MarketUI`, `PhoneShopService`, `VendorController`, `BuildManager`) siguen patrón check/spend + rollback con `AddCoins(Reembolso)` si falla entrega; no hay cambio necesario en Economía/Inventario.
- **Propinas/pagos de clientes suman una sola vez:** `CustomerController` llama `RecordServiceIncome` una vez (`Assets/_Projet/Scripts/Customers/CustomerController.cs:1928`); `RecordServiceIncome` acredita una vez.
- **Agregar/quitar no deja cantidades negativas ni entradas 0 visibles:** `AddItem` rechaza <=0/ID inválido; `RemoveNormalized` elimina clave cuando <=0 (`InventoryManager.cs:288-312`); `SyncToSave` reconstruye canónico y descarta inválidos/<=0 (`347-373`); `LoadFromSaveOrDefaults` fusiona con `MergeIntoCanonicalInventory` (`86-115`).
- **Apilado por ID consistente (base/lavado/congelado) sin duplicar:** normalización elimina prefijos/diacríticos/alias (`NormalizeItemID`, `122-166`) y apila por clave normalizada (`FindExistingNormalizedKey`, `MergeIntoCanonicalInventory`, `AddItem`/`GetItemCountNormalized`). Base/lavado/congelado quedan como IDs normalizados distintos (`tomate`, `tomate_lavado`, `tomate_congelado`) y no se mezclan.
- **Guardar/cargar conserva monedas e inventario exactos:** Economía sincroniza `CurrentSave.coins/reputation` en mutaciones y carga en `LoadFromSaveData`; Inventario sincroniza lista canónica en `SyncToSave` y recarga/mergea en `LoadFromSaveOrDefaults`.

## Pruebas agregadas (EditMode)
- `Assets/_Projet/Scripts/Core/Editor/EconomyInventoryHardeningEditModeTests.cs`
  - Gasto rechazado no descuenta ni dispara `OnCoinsChanged`.
  - Ganancia/gasto real disparan `OnCoinsChanged` una vez.
  - Monto negativo/saturación no vuelve saldo negativo ni dispara evento espurio.
  - `RecordServiceIncome` suma una vez y no emite evento en saturación sin crédito real.
  - Inventario apila por ID normalizado, separa base/lavado/congelado, rechaza ID inválido (`ing_` también en overload out), no deja entradas 0/negativas y conserva persistencia exacta/recarga sin duplicar.

## Pendientes fuera de alcance (no modificados)
- `Assets/_Projet/Scripts/UI/MarketUI.cs:480-502`: `QuickBuy` usa `AddItem` (bool) y no distingue agregado parcial en saturación extrema (`int.MaxValue`); podría reembolsar/validar con overload `out`. No lo cambié por estar fuera de Economía/Inventario.
- Ningún cambio en `SaveData`, fórmulas/precios/tiempos, escenas, arte ni QuestSO.
