# Simulación de varios días (14 días) — VDC-BALANCE-001

## Objetivo

Agregar una prueba NUnit EditMode que simule 14 días de juego con los datos reales de `Resources` para tres perfiles de jugador:

- **Lento**: 6 clientes/día.
- **Normal**: 12 clientes/día.
- **Rápido**: 20 clientes/día.

Los tres parten con el capital inicial canónico (`ChileEconomyPrices.InitialWorkingCapital = 250000` CLP). La prueba imprime una tabla por día (`Día | Dinero | Nivel | Expansiones`) con `TestContext.WriteLine` y, si los datos reales violan alguna condición de salud económica, llama a `Assert.Ignore` con el detalle de todos los problemas detectados, **sin modificar datos de balance**.

## Archivos tocados

1. **`Assets/_Projet/Scripts/Core/Editor/SimulacionVariosDiasEditModeTests.cs`** (nuevo)
   - Clase `SimulacionVariosDiasEditModeTests`, categoría `VDC_BALANCE_001`, namespace `VillaDelChef.EditorTests`, envuelta en `#if UNITY_EDITOR`.
   - Un único `[Test]`: `Simular_14Dias_JugadoresLentoNormalYRapido_ConDatosReales`.
2. **`Reports/L4_12/AGENTES/SIMULACION_DIAS.md`** (nuevo)
   - Este informe.

## Qué hace la prueba y qué datos reales usa

- Aplica precios CLP canónicos en memoria con `ChileEconomyPrices.ApplyToLoadedResources()` (idempotente, mismo patrón que `EconomyBalanceSimulationTests` / `ChileEconomy2026EditModeTests`). No edita `.asset` ni `.meta`.
- Carga con `Resources.LoadAll`:
  - `Recipes` (`RecipeSO`)
  - `Ingredients` (`IngredientSO`)
  - `Customers` (`CustomerSO`)
  - `Expansions` (`ExpansionSO`)
- Usa `ProgressionManager.GetExperienceRequiredForLevel(int)` (método público real) desde un `GameObject` inactivo temporal destruido en `finally`; no invoca `AddExperience`, no instancia `SaveManager` real ni carga escenas. El bucle de subida de nivel replica únicamente la lógica pública de consumo de XP de `AddExperience`.
- **Oferta elegible por nivel** (modelo determinista de valor esperado uniforme):
  - Recetas: `outputIngredient == null`, `!hiddenInV1`, `discoveryMode == Automatico`, `unlockLevel <= nivel`, sin prefijo `prep_` y sin prerrequisitos de maestría activos (`requiredMasteryRecipeID` vacío, `requiredMasteryStars == 0`, `requiredTotalMasteryStars == 0`).
  - Clientes: `unlockLevel <= nivel` (con el mismo fallback que `CustomerManager.SelectCustomerType` si ninguno cumple).
- **Ingresos y costos por día**:
  - Venta media = promedio de `recipe.sellPrice` de las recetas elegibles.
  - Costo medio de ingredientes = promedio de `Σ line.ingredient.buyPrice * line.amount` (misma base que usa `ChileEconomyPrices.GetDishPrice`).
  - Propina media esperada (servicio satisfecho) = `precioMedio * ChileEconomyPrices.SuggestedTipPercent / 100.0 * media(tipProbability * tipMultiplier)` de los clientes elegibles; redondeada con `MidpointRounding.AwayFromZero`.
  - XP media por cliente = media de `recipe.experienceReward` + media de `customer.bonusXP` (equivalente a `CustomerController`, que suma ambos).
  - Dinero del día = `clientesPorDia * (precioMedio + propinaMedia - costoMedio)`.
- **Compra de expansiones**: solo expansiones vendibles según `ExpansionCatalogGate.IsSellable`, ordenadas por `requiredRestaurantLevel`, `costGold` y `expansionID`. Se compran cuando el nivel alcanza `requiredRestaurantLevel` y el dinero cubre `costGold`; se descuenta `costGold` y se suma `rewardXP` (con subida de nivel inmediata), igual que `ExpansionManager.UnlockExpansion`.

## Condiciones que disparan `Assert.Ignore`

Se acumulan todos los problemas y se lanza un único `Assert.Ignore` con el listado si ocurre cualquiera de estas condiciones:

1. **Dinero negativo**: cualquier perfil termina un día con dinero `< 0`.
2. **Jugador Normal sin nivel 2 al día 3**: el registro del día 3 del jugador Normal tiene nivel `< 2` (o falta el registro).
3. **Plato vendido bajo el costo de sus ingredientes**: alguna receta no `prep_` con `outputIngredient == null` cumple `recipe.sellPrice < Σ ingredient.buyPrice * amount` (se revisan todas las recetas cargadas, incluso las no elegibles para venta automática; se listan hasta 10 ejemplos).
4. **Expansión inalcanzable en 14 días para el jugador Rápido**: al día 14 el jugador Rápido no compró todas las expansiones vendibles. El detalle incluye costo total, gasto realizado, ingreso neto acumulado, dinero final, nivel final y cada expansión faltante con la causa (si le faltó nivel o cuánto dinero le faltó).

También se llama a `Assert.Ignore` si faltan datos reales para simular (recetas/ingredientes/clientes/expansiones vacíos, o sin expansiones vendibles) o si algún día no hay recetas/clientes elegibles.

## Observaciones de los datos reales revisados

- **`exp_kitchen` no es vendible**: `ExpansionCatalogGate.KitchenExpansionSellable = false`, por lo que la simulación de compras la excluye (aunque el asset `exp_kitchen.asset` existe con costo 476,300 CLP).
- **Costo total de las 4 expansiones vendibles**: `exp_crops` 300,000 + `exp_terrace` 359,100 + `exp_crafting` 220,300 + `exp_market` 551,600 = **1,431,000 CLP**, frente a un capital inicial de 250,000 CLP. Es probable que el jugador Rápido (280 clientes en 14 días) no logre comprar las 4 y la prueba termine en `Assert.Ignore`; eso sería un hallazgo real de balance, no se tocaron precios para evitarlo.
- **Estrellas de maestría no simuladas**: la compra de expansiones solo evalúa nivel + dinero. En el juego real `ExpansionManager.CanUnlockExpansion` también exige `requiredMasteryStars` (1, 1, 6 y 12 según la expansión), que esta simulación no modela; por ello la simulación es optimista respecto de la maestría y solo puede subestimar bloqueos, no inventarlos.
- **Recetas excluidas de la oferta automática**: se filtran recetas ocultas en V1, con `discoveryMode` distinto de `Automatico`, con prerrequisitos de maestría y `prep_*`. No se simulan descubrimientos, misiones ni estaciones; la oferta es la del menú automático elegible por nivel.
- **No se simulan**: misiones/recompensas, sueldos de ayudantes, mermas, bonos de propina por comanda manual/fiesta, multiplicadores de maestría o milagros, ni la preferencia de platos de cada cliente. Es un modelo determinista de valor esperado, no una partida real.

## Bloqueo y lo que no se pudo comprobar

- **No se ejecutó Unity ni se compiló** (estaba prohibido ejecutar Unity). Por lo tanto no se pudo comprobar:
  - que el archivo compile sin errores en Unity 6000.6 / C# 9;
  - el resultado real de la prueba (si pasa o queda en `Assert.Ignore`) ni los valores exactos de las tablas;
  - que el tiempo real de ejecución sea menor a 5 segundos (la prueba solo recorre 14 días × 3 perfiles con promedios sobre Resources cargados, por lo que debería ser muy rápida, pero no se midió).
- La verificación de tipos, métodos y campos usados se hizo por lectura e inspección de los scripts y assets existentes (`ProgressionManager`, `ChileEconomyPrices`, `ExpansionCatalogGate`, `RecipeSO`, `IngredientSO`, `CustomerSO`, `ExpansionSO`, `ExpansionManager`, `CustomerController`, `CustomerManager`).
- No se hicieron operaciones de git de escritura, no se borraron ni movieron archivos, no se tocaron `.png`, `.meta`, escenas, `ProjectSettings`, ni scripts de balance o UI.
