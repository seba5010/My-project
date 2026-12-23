# FIX_FORMATO_DINERO

Formateador oficial: `Assets/_Projet/Scripts/Economy/ChileanCurrency.cs` (`Format` → `$1.500`, `FormatGain` → `+$1.500`).
Alcance revisado: `Assets/_Projet/Scripts` completo, excluyendo `Narrative/Chapters/` y carpetas `Editor/`.
No se ejecutó Unity (queda para Claude). No se tocaron montos, fórmulas, claves de guardado, IDs ni logs internos (`Debug.Log`).

## Cambios en código de producción

| Archivo:línea ANTES | ANTES | Archivo:línea DESPUÉS | DESPUÉS |
| :--- | :--- | :--- | :--- |
| `Assets/_Projet/Scripts/UI/DaySummaryUI.cs:400` | `incomeText.text = $"Ingresos: ${income}";` | `Assets/_Projet/Scripts/UI/DaySummaryUI.cs:401` | `incomeText.text = $"Ingresos: {ChileanCurrency.Format(income)}";` |
| `Assets/_Projet/Scripts/UI/DaySummaryUI.cs:406` | `tipsText.text = $"Propinas: ${tips}";` | `Assets/_Projet/Scripts/UI/DaySummaryUI.cs:407` | `tipsText.text = $"Propinas: {ChileanCurrency.Format(tips)}";` |
| `Assets/_Projet/Scripts/UI/QuestHUDTrackerUI.cs:607` | `$"+{quest.rewardCoins} oro   +{quest.rewardXP} XP\n..."` | `Assets/_Projet/Scripts/UI/QuestHUDTrackerUI.cs:608` | `$"+{ChileanCurrency.Format(quest.rewardCoins)} oro   +{quest.rewardXP} XP\n..."` |
| `Assets/_Projet/Scripts/UI/KitchenEquipmentView.cs:33` | `item.ingredientName+" · "+item.buyPrice+" monedas"` | `Assets/_Projet/Scripts/UI/KitchenEquipmentView.cs:33` | `item.ingredientName+" · "+ChileanCurrency.Format(item.buyPrice)` |
| `Assets/_Projet/Scripts/UI/CookStationUI.cs:719` | `$"${recipe.sellPrice:N0}"` | `Assets/_Projet/Scripts/UI/CookStationUI.cs:719` | `VillaDelChef.Economy.ChileanCurrency.Format(recipe.sellPrice)` |
| `Assets/_Projet/Scripts/UI/Multiplayer/LiveSalesScoreboardUI.cs:202` | `localSalesText.text = $"${localCoins:N0}";` | `Assets/_Projet/Scripts/UI/Multiplayer/LiveSalesScoreboardUI.cs:203` | `localSalesText.text = ChileanCurrency.Format(localCoins);` |
| `Assets/_Projet/Scripts/UI/Multiplayer/LiveSalesScoreboardUI.cs:206` | `opponentSalesText.text = $"${oppCoins:N0}";` | `Assets/_Projet/Scripts/UI/Multiplayer/LiveSalesScoreboardUI.cs:207` | `opponentSalesText.text = ChileanCurrency.Format(oppCoins);` |
| `Assets/_Projet/Scripts/UI/Multiplayer/LiveSalesScoreboardUI.cs:223` | `$"¡Vas liderando! (+${(localCoins - oppCoins):N0})"` | `Assets/_Projet/Scripts/UI/Multiplayer/LiveSalesScoreboardUI.cs:224` | `$"¡Vas liderando! ({ChileanCurrency.FormatGain(localCoins - oppCoins)})"` |
| `Assets/_Projet/Scripts/UI/Multiplayer/LiveSalesScoreboardUI.cs:228` | `$"Rival liderando (+${(oppCoins - localCoins):N0})"` | `Assets/_Projet/Scripts/UI/Multiplayer/LiveSalesScoreboardUI.cs:229` | `$"Rival liderando ({ChileanCurrency.FormatGain(oppCoins - localCoins)})"` |
| `Assets/_Projet/Scripts/UI/Multiplayer/LiveSalesScoreboardUI.cs:263` | `$"...Tú: ${_lastLocalCoins:N0}  vs  Rival: ${_lastOppCoins:N0}"` | `Assets/_Projet/Scripts/UI/Multiplayer/LiveSalesScoreboardUI.cs:264` | `$"...Tú: {ChileanCurrency.Format(_lastLocalCoins)}  vs  Rival: {ChileanCurrency.Format(_lastOppCoins)}"` |
| `Assets/_Projet/Scripts/UI/Multiplayer/RecipeTradingUI.cs:204` | `$"{capturedName}  (${recipe.sellPrice:N0})"` | `Assets/_Projet/Scripts/UI/Multiplayer/RecipeTradingUI.cs:205` | `$"{capturedName}  ({ChileanCurrency.Format(recipe.sellPrice)})"` |
| `Assets/_Projet/Scripts/UI/PhoneUIController.cs:3293` | `("$" + (…SaveData?.coins…).ToString("N0"))` | `Assets/_Projet/Scripts/UI/PhoneUIController.cs:3293` | `ChileanCurrency.Format((…SaveData?.coins…) ?? 0)` |
| `Assets/_Projet/Scripts/NPC/ShopInteriorController.cs:1460` | `coinsTxt.text = $"🪙 ${currentCoins:N0}";` | `Assets/_Projet/Scripts/NPC/ShopInteriorController.cs:1460` | `coinsTxt.text = $"🪙 {ChileanCurrency.Format(currentCoins)}";` |
| `Assets/_Projet/Scripts/Urban/FastTravelStop.cs:62` | `"Micro / Colectivo ($" + baseFare + " CLP)\n[Tocar]"` | `Assets/_Projet/Scripts/Urban/FastTravelStop.cs:62` | `"Micro / Colectivo (" + ChileanCurrency.Format(baseFare) + " CLP)\n[Tocar]"` |
| `Assets/_Projet/Scripts/Urban/FastTravelStop.cs:181` | `"Necesitas $" + fare + " CLP para viajar en micro."` | `Assets/_Projet/Scripts/Urban/FastTravelStop.cs:181` | `"Necesitas " + ChileanCurrency.Format(fare) + " CLP para viajar en micro."` |
| `Assets/_Projet/Scripts/Urban/FastTravelStop.cs:215` | `"Llegaste a " + destination.displayName + " (-$" + fare + " CLP)"` | `Assets/_Projet/Scripts/Urban/FastTravelStop.cs:215` | `"Llegaste a " + destination.displayName + " (-" + ChileanCurrency.Format(fare) + " CLP)"` |
| `Assets/_Projet/Scripts/Economy/ChileEconomyPrices.cs:347-348` | `quest.requiredAmount.ToString("N0", CultureInfo.GetCultureInfo("es-CL"))` + `$"Reúne {amount} monedas en ventas del restaurante."` | `Assets/_Projet/Scripts/Economy/ChileEconomyPrices.cs:347-348` | `string amount = ChileanCurrency.Format(quest.requiredAmount);` + `quest.description = quest.hintText = $"Reúne {amount} en ventas del restaurante.";` |

También se agregó `using VillaDelChef.Economy;` donde faltaba (sin cambio de lógica): `DaySummaryUI.cs:3`, `QuestHUDTrackerUI.cs:5`, `LiveSalesScoreboardUI.cs:3`, `RecipeTradingUI.cs:4`.

## Pruebas EditMode actualizadas (solo el valor esperado del texto)

| Archivo:línea | ANTES | DESPUÉS |
| :--- | :--- | :--- |
| `Assets/_Projet/Scripts/Core/Editor/QaComandasEditModeTests.cs:227` | `Assert.AreEqual("Ingresos: $1500", summary.IncomeText.text);` | `Assert.AreEqual("Ingresos: $1.500", summary.IncomeText.text);` |
| `Assets/_Projet/Scripts/Core/Editor/SmokeDiaEditModeTests.cs:241` | `Assert.AreEqual($"Ingresos: ${DayStatsTracker.Income}", summary.IncomeText.text);` | `Assert.AreEqual($"Ingresos: {ChileanCurrency.Format(DayStatsTracker.Income)}", summary.IncomeText.text);` |
| `Assets/_Projet/Scripts/Core/Editor/QuestTrackerEditModeTests.cs:219` | `StringAssert.Contains("+250 oro", toastMessage);` | `StringAssert.Contains("+$250 oro", toastMessage);` |

## Revisados y NO modificados (verificación / falsos positivos)

- `Core/Editor/QaComandasEditModeTests.cs:229` — `"Propinas: $200"`: `Format(200)` = `$200`, sin separador de miles, el texto no cambia.
- `Core/Editor/ArenaVsMatchEditModeTests.cs:83-84` — ya esperaba `"$1.500"` / `"$1.000"`; con `ChileanCurrency.Format` el marcador ahora es determinista (antes dependía de la cultura del equipo).
- `Core/Editor/EconomiaPrimeraHoraEditModeTests.cs:133-134` — `StringAssert.Contains("25.000"/"32.000", quest.description)` sigue cumpliéndose con `$25.000` / `$32.000`.
- `Core/Editor/EconomiaPrimeraHoraEditModeTests.cs:125` — `"Directo $551 vs Paquete $1.940 (+2 min)"`: `PhoneShopService` ya usa `ChileanCurrency`.
- `UI/CookStationUI.cs:876` y `PhoneUIController.cs` (líneas 613, 1520, 1566, …) — ya usaban `ChileanCurrency`.
- `UI/VendorUI.cs`, `UI/MarketUI.cs`, `UI/BuildUI.cs`, `UI/ExpansionUI.cs`, `UI/CropSelectionUI.cs`, `Urban/MoteCartVendor.cs`, `Phone/PhoneShopService.cs`, `Customers/CustomerController.cs`, `Farming/CropPlot.cs`, `Managers/ExpansionManager.cs`, `Economy/OperatingCashConfirmation.cs` — ya formateados con `ChileanCurrency`.
- `UI/PhoneUIController.cs:3328` — `customersTotal.ToString("N0")` es conteo de comensales, no dinero.
- `UI/FloatingTextManager.cs:269-274` — estrellas/XP, no dinero (`ShowGold` ya usa `FormatGain`).
- Comentarios con montos (`MusicTasteTipPolicy.cs:275`, `CustomerController.cs:1923`) y logs internos (`VendorController`, `MarketUI`, `Chapter21_SistemaEconomia` en Narrative/Chapters, `EconomySimulator.Money` en Editor): fuera de alcance, sin cambio.

## Pendientes

Ninguno para este alcance. No se requirió editar archivos no listados por la tarea.
