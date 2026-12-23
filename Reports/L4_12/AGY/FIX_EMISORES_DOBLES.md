# FIX_EMISORES_DOBLES

## Alcance
- Tarea: verificar sección 3 de `Reports/L4_12/AGY/REV_CRUZADO_DEDUPE.md` y corregir solo doble emisión real confirmada.
- No se ejecutó Unity.
- No se modificaron: `QuestSO.cs`, `SaveData`, `WorldClockManager`, archivos de pruebas de noche/despensa/misiones de otros agentes, arte, escenas.
- No se hizo `git commit/push/reset/checkout/clean/stash/add`.

## Casos verificados (código actual)

### 1) BuildManager `BuyFurniture` (líneas 1011 y 1978)
- `Assets/_Projet/Scripts/Building/BuildManager.cs:1011` está en `TryPlaceObject()` (colocación normal en grilla).
- `Assets/_Projet/Scripts/Building/BuildManager.cs:1978` está en `TryPlaceCountertop()` (colocación de aparato sobre mesón/host).
- `TryPlaceObject()` retorna temprano a `TryPlaceCountertop()` cuando el mueble es aparato de encimera:
  - `BuildManager.cs:891` → `if (KitchenModuleRules.IsCounterAppliance(selectedFurniture)) return TryPlaceCountertop();`
- Por tanto, una misma acción de compra/colocación toma **una sola rama**:
  - aparato de encimera: emite en 1978 (vía `TryPlaceCountertop`) y no llega a 1011;
  - mueble normal: emite en 1011 (vía `TryPlaceObject`) y no pasa por `TryPlaceCountertop`.
- **Conclusión:** no hay doble emisión real por la misma compra/colocación. **Sin cambio.**

### 2) EconomyManager `EarnCoins` + "otro emisor por el mismo cobro"
- Emisor real de `EarnCoins` en código de producción: solo `Assets/_Projet/Scripts/Economy/EconomyManager.cs:261` dentro de `CreditCoins()`.
- Búsqueda `EarnCoins` en `Assets/_Projet/Scripts`: el resto son definiciones/comentarios, lógica de quests, o pruebas/editor (`CoinSourceRefundEditModeTests`, `FirstSessionFlowTests`, etc.), sin otro `TriggerQuestProgressMade(EarnCoins...)` de gameplay.
- `RecordServiceIncome()` (línea 269+) acredita una vez con `CreditCoins(totalAmount, CoinSource.Otro, broadcastEarned: false)` y luego solo emite `RaiseCoinsEarned` por desglose; no dispara `EarnCoins` por separado. El `EarnCoins` sale una sola vez desde `CreditCoins()`.
- `AddCoins()` acredita por `CreditCoins()` una sola vez.
- **Conclusión:** no se confirmó segundo emisor para el mismo cobro/crédito. **Sin cambio.**

### 3) RecipeMasteryManager líneas 381-386 "en la misma estrella"
- `Assets/_Projet/Scripts/Managers/RecipeMasteryManager.cs:356-360`: `OnStarUpgraded(...)` solo se llama cuando `newStars > previousStars`.
- `RecordSuccessfulServing()` además deduplica por token de transacción (líneas 331-339).
- Dentro de `OnStarUpgraded()`:
  - 381: `QuestType.ReachRecipeStars` (tipo distinto)
  - 382: `QuestType.ReachTotalMasteryStars` (tipo distinto)
  - 386: `QuestType.MasterRecipe` (tipo distinto, solo si `newStars >= 5`)
- Son progresos de **tipos diferentes** emitidos intencionalmente en el mismo upgrade real; no son la misma misión/progreso emitido dos veces.
- **Conclusión:** no hay doble emisión real del mismo progreso. **Sin cambio.**

### 4) MarketUI líneas 484 y 509 "en la misma compra"
- `Assets/_Projet/Scripts/UI/MarketUI.cs:484` está en `BuyItem()` (método de instancia, usado por el botón de la card; compra 1 unidad).
- `Assets/_Projet/Scripts/UI/MarketUI.cs:509` está en `QuickBuy()` (método estático utilitario).
- Búsqueda `QuickBuy(` en `Assets/_Projet/Scripts`: solo aparece su definición en `MarketUI.cs:488`; no hay callers en código.
- `BuyItem()` no llama a `QuickBuy()`; `QuickBuy()` no llama a `BuyItem()`. Una compra por UI usa `BuyItem()`.
- **Conclusión:** no hay ruta de una misma compra que dispare ambos métodos. **Sin cambio.**

## Cambios de código
- Ninguno (no se confirmó doble emisión real en los 4 casos).

## Pruebas EditMode agregadas
- Ninguna (la tarea pide agregar prueba por cada doble emisión corregida; no hubo correcciones).

## Riesgo residual (ya conocido)
- Sigue vigente el riesgo señalado en `REV_CRUZADO_DEDUPE.md` sección 3: eventos sin `originID` no se deduplican por el nuevo esquema. Esta pasada solo verificó los 4 casos solicitados y no introdujo cambios por ausencia de doble emisión confirmada.
