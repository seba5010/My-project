# FIX_COINSOURCE

Agente: opencode
Fecha: 2026-12-18
Proyecto: Villa del Chef (Unity 6)

## Diagnóstico

`EconomyManager.AddCoins(int amount, CoinSource source = CoinSource.Otro)` usaba `Otro`
por defecto. Los reembolsos (cancelar construcción, deshacer compra) y la venta de muebles
llamaban `AddCoins` sin origen, por lo que:

- avanzaban misiones `EarnCoins` (`TriggerQuestProgressMade`), y
- se contabilizaban como ingreso en los consumidores de `OnCoinsEarned`.

`CoinSource.Reembolso` ya existía. Se agregó `CoinSource.VentaMueble` al **final** del enum
para no alterar los valores serializados existentes.

## Archivos y líneas cambiadas

### `Assets/_Projet/Scripts/Economy/EconomyManager.cs`
- L21-23: `CoinSource.VentaMueble` agregado al final del enum (después de `Reembolso`).
- L208: la condición que emite progreso `EarnCoins` ahora excluye también `VentaMueble`
  (ya excluía `Recompensa` y `Reembolso`).

### `Assets/_Projet/Scripts/Building/BuildManager.cs`
- L739: reversión de compra directa al fallar la colocación → `CoinSource.Reembolso`.
- L799: venta de mueble (`SellObject`) → `CoinSource.VentaMueble`.
- L1558: reversión de compra de encimera al fallar la creación → `CoinSource.Reembolso`.
- L1567: reversión de compra de encimera al fallar el montaje → `CoinSource.Reembolso`.

### `Assets/_Projet/Scripts/UI/MarketUI.cs`
- L460: rollback de compra cuando el inventario no almacena → `CoinSource.Reembolso`.
- L484: rollback de compra rápida cuando falla la entrega → `CoinSource.Reembolso`.

### `Assets/_Projet/Scripts/Managers/DayStatsTracker.cs`
- L244: guarda explícita en `HandleCoinsEarned`; `Reembolso` y `VentaMueble` no suman
  a `Income` ni a `Tips` (antes ya quedaban fuera por el `switch`, ahora es intencional y a prueba de futuros casos).

### `Assets/_Projet/Scripts/Core/Editor/CoinSourceRefundEditModeTests.cs` (nuevo)
- Test EditMode `RefundAndFurnitureSale_DoNotAdvanceEarnCoins_ButDishSaleDoes`:
  - `AddCoins(50, Reembolso)` acredita saldo pero no emite progreso `EarnCoins`.
  - `AddCoins(30, VentaMueble)` acredita saldo pero no emite progreso `EarnCoins`.
  - `AddCoins(120, Venta)` (venta de plato) sí emite progreso `EarnCoins` por 120.

## Notas

- `VendorController.cs` ya usaba `CoinSource.Reembolso` en sus devoluciones (L393, L401, L440); no se tocó.
- No se modificaron `.asset`, `.meta`, escenas, arte, `ChileEconomyPrices.cs`, `TutorialManager.cs`,
  `LevelUpModalUI.cs` ni `QuestManager.cs`.
- No se ejecutó Unity (indicación de la tarea). Los cambios son de firma/argumento y el nuevo
  test sigue el patrón de `QuestSourcesEditModeTests`.
