# VDC-L3-02 · Simulador económico de Editor

- **Tarjeta:** VDC-L3-02 (P0) — Simulador económico de Editor: ingreso por hora de servicio en cada nivel contra costos de expansiones, muebles e ingredientes; propuesta de curva y de recompensas de misión.
- **Agente:** subq (SubQ Savant 1.4 Free) · **Fecha:** 2026-12-17 · **Estado:** ENTREGADA_PARA_REVISION
- **Alcance:** solo código de Editor, tests EditMode e informes. Sin Unity, sin compilación, sin assets.

## 1. Archivos tocados

| Archivo | Tipo | Cambio |
|---|---|---|
| `Assets/_Projet/Scripts/Core/Editor/EconomySimulator.cs` | C# Editor | Extendido: menú QA, CSV, RESUMEN, misiones, curva de XP de `ProgressionManager`, mobiliario inicial y proyecciones de compra. Se conservó toda la API pública previa (`RunBatch`, `CollectInput`, `Simulate`, `BuildReport`, `DishStat`, `PricedItem`, `SimulationInput`, `LevelRow`, constantes). |
| `Assets/_Projet/Scripts/Core/Editor/EconomySimulatorEditModeTests.cs` | C# Tests | 11 pruebas nuevas con datos creados en la prueba, además de las 2 heredadas. |
| `Reports/L4_12/ECONOMIA/simulacion_economia.csv` | Dato | Tabla por nivel 1–20 (previsualización; el comando QA la regenera). |
| `Reports/L4_12/ECONOMIA/RESUMEN.md` | Informe | Resumen con fuentes citadas, hallazgos y propuestas de curva y recompensas (previsualización; el comando QA lo regenera). |
| `Reports/L4_12/AGY/VDC-L3-02.md` | Informe | Este documento. |
| `Assets/_Projet/Documentation/AI_SESSION_LOG.md` | Bitácora | Entrada agregada al final (solo agregar). |

No se tocó ningún `.png`, `.meta`, escena, `SaveData.cs`, `BuildManager`, `GridManager`, `GridObject`, `FurnitureSocketHost`, HUD móvil ni `QAGeometrico*`. Sin git.

## 2. Qué se hizo

`EconomySimulator` es un simulador de **solo lectura**: lee los ScriptableObjects reales con `AssetDatabase`, aplica en memoria los precios de `ChileEconomyPrices` (nunca `ApplyToLoadedResources`, que sí muta) y calcula para cada nivel 1–20:

- **Ingreso por hora de servicio con el mobiliario inicial** (4 mesas `table_wood` × 4 asientos; decisión del dueño, `AGENTS.md` regla 13.8). El caudal es `min(llegadas, cocina, asientos) × 60 %`.
- **Costo de ingredientes** por plato (resuelve insumos elaborados hacia atrás por su receta de preparación) y **margen** = precio efectivo − costo.
- **Horas de juego para pagar cada expansión y cada mueble**: al nivel de desbloqueo (costo / ingreso·h) y acumuladas desde el nivel 1 (capital inicial + ingreso acumulado nivel a nivel).
- **XP por hora frente a la XP del siguiente nivel**: `XP/h = XP media de los platos disponibles × platos/h`; horas al siguiente nivel = `GetExperienceRequiredForLevel(nivel) / XP/h`.

Entradas:

- `[MenuItem("Tools/Villa del Chef/QA/Simulador económico")]` → `RunEconomyBatch()`, método estático que escribe los dos artefactos y **no llama a `EditorApplication.Exit`** (R30). Hay una prueba por IL que lo verifica.
- Se conserva el menú heredado `Tools/Villa del Chef/Economia/Simular` → `RunBatch()` (informe MD dentro de Assets, comportamiento previo intacto).

## 3. Fuentes de datos (archivo:línea)

- `RecipeSO`: `RecipeSO.cs:54` (`requiredIngredients`), `:56` (`cookTimeSeconds`), `:66` (`sellPrice`), `:67` (`experienceReward`), `:68` (`unlockLevel`), `:70` (`hiddenInV1`).
- `IngredientSO`: `IngredientSO.cs:109` (`buyPrice`).
- `FurnitureSO`: `FurnitureSO.cs:84` (`cost`), `:86` (`unlockLevel`), `:71` (`maxDinersCapacity`).
- `ExpansionSO`: `ExpansionSO.cs:10` (`expansionID`), `:21` (`requiredRestaurantLevel`), `:22` (`costGold`).
- `QuestSO`: `QuestSO.cs:52` (`rewardCoins`), `:53` (`rewardXP`), `:54` (`rewardReputation`), `:107` (`requiredLevel`), `:118` (`category`).
- `ProgressionManager`: `ProgressionManager.cs:45-54` (`GetExperienceRequiredForLevel`, `180 + 200·(n−1) + 35·(n−1)²`).
- `ChileEconomyPrices`: `ChileEconomyPrices.cs:17` (capital inicial), `:110-113` (precios de expansión), `:259-271` (reescalado ×40 de recompensas).
- `CustomerManager`: `CustomerManager.cs:31-32` (llegada 8–18 s). `CustomerController`: `CustomerController.cs:63` (`eatingDuration = 6`).
- Datos de muebles/mesas: `Resources/Furniture/*.asset`; expansiones: `Resources/Expansions/*.asset`; misiones: `Resources/Quests/**/*.asset` (59); recetas: `Resources/Recipes/*.asset`.

## 4. Resultados de la previsualización (sin Unity)

Calculada con los mismos datos reales: columnas de margen/platos/h/ingreso de la corrida real previa del simulador (`Documentation/PlanLanzamiento/ECONOMIA_SIMULACION_V1.md`, 2026-12-15) y columnas nuevas calculadas de los assets (82 recetas, 59 misiones). Tabla completa en el CSV.

- **Ingreso/h:** $145.309 (N1) → $308.032 (N20). **XP/h:** 1.844 → 2.274 (casi plana). **XP exigida:** 180 → 16.615 (×92) ⇒ **horas por nivel: 0,10 h → 7,31 h**. La curva de XP actual se vuelve inalcanzable mientras la capacidad de servicio no crece.
- **Expansiones** (costo efectivo): `exp_crafting` $220.300 (nivel 4), `exp_crops` $300.000 (nivel 2), `exp_terrace` $359.100 (nivel 2), `exp_market` $551.600 (nivel 5). Horas acumuladas con capital inicial: 0,00 h / 0,70 h / 1,26 h / 2,03 h. Sin capital, `exp_crops` tarda 2,29 h al nivel 2. La meta 45–60 min se cumple solo si se cuenta el capital inicial.
- **Misiones:** Diaria con oro 1.500–1.800 → $40.000 efectivos (tope ×40) frente a Diaria con oro ≥2.000 → $2.200–3.800 sin reescalar: misma dificultad, hasta 18× de diferencia. Arcos: $4.400–14.000. Historia: $12.000–60.000.
- **Muebles:** catálogo del nivel 1 = $5.457.000 ≈ 37,5 h. El mobiliario es la compra menos alcanzable.

## 5. Propuestas (solo texto; ningún asset se modificó)

1. **Curva de XP:** XP propuesta = XP/h simulada × minutos objetivo (10–40 min por nivel), redondeada a 50: 350 (N1), 600 (N5), 900 (N10), 1.200 (N15), 1.550 (N20). Sustituye el crecimiento cuadrático por una curva acorde a la capacidad de servicio.
2. **Expansiones:** con `exp_crops` a nivel 2 y $131.290/h, la meta 45–60 min con capital implica $348.468–$381.290. Escalando todas por 1,22×: crops $370.000, terrace $450.000, crafting $280.000, market $680.000 (conserva el orden relativo actual).
3. **Recompensas de misión:** reemplazar el ×40 por valores explícitos = ingreso neto de N minutos al nivel requerido (5 Diaria / 8 Secundaria / 10 Comerciante / 15 Historia), acotado a $2.500–$40.000. Totales: Historia $557.800, Comerciante $538.100, Diaria $144.200, Secundaria $219.900.

## 6. Tests (EditMode, sin ejecutar)

`EconomySimulatorEditModeTests` (categoría `VDC_L3_02_ECONOMIA`), datos sintéticos creados en cada prueba:

- Heredadas: `BuildReport_WithSyntheticInput_ProducesTableAndProposal`, `BuildReport_WithProjectAssets_DoesNotThrow`.
- `Simulate_ComputesMarginsCostsAndXp_FromSyntheticDishes`
- `Seats_FollowInitialTables`
- `ExpansionHours_AppearOnlyFromUnlockLevel_AndEqualCostOverIncome`
- `Furniture_CostAtLevel_IsSummedAndConvertedToHours`
- `CumulativeHoursToAfford_UsesInitialCapitalAndAccumulatedIncome`
- `BuildCsv_HasHeaderAndOneRowPerLevel_WithExpansionColumns`
- `BuildEconomySummary_ContainsCitedSourcesAndProposalSections`
- `QuestProposal_ScalesWithCategoryMinutes_AndStaysInClamp`
- `EffectiveQuestCoins_ReplicatesCurrentClamp`
- `RealProgressionCurve_MatchesDocumentedFormula`
- `EconomySimulator_NeverCallsEditorApplicationExit` (escaneo de IL: R30)

**Unity EditMode: NOT_RUN** en esta sesión (regla del brief: no compilar ni ejecutar Unity).

## 7. Supuestos

- El modelo usa un solo cocinero y eficiencia 60 %; no modela ayudantes, propinas, sueldos, mermas ni reloj/frenesí.
- Los precios de ingredientes, platos, muebles y expansiones son los que `ChileEconomyPrices` aplica en tiempo de ejecución; el costo de expansión se lee por reflexión del diccionario privado `ExpansionPrices` con respaldo en `costGold` del asset (sin modificar `ChileEconomyPrices`).
- La previsualización de los CSV/RESUMEN no filtra descubrimiento ni maestría (el modelo completo sí) y usa redondeos propios; el comando QA dentro de Unity regenera ambos archivos con el modelo completo.

## 8. Pendientes

- Compilar y correr la suite EditMode (dirección).
- Ejecutar `Tools > Villa del Chef > QA > Simulador económico` en Unity para regenerar CSV y RESUMEN definitivos.
- Aprobación del dueño para cualquier cambio de precios o de curva; la integración de datos no la hace este simulador.
