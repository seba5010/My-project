# Simulación económica VDC-L3-02

**Generado por `EconomySimulator.BuildEconomySummary` el 2026-12-18 11:07. Solo lectura: no se modificó ningún asset.**

Meta de la tarjeta: **primera expansión comprable entre 45 y 60 minutos de juego** (plan de lanzamiento §2 y tarjeta VDC-L3-02).

## 1. Fuentes de datos (archivo:línea)

Tipos y campos usados por el simulador, verificados en el código:

- `RecipeSO`: `Assets/_Projet/Scripts/ScriptableObjects/RecipeSO.cs:54` (ingredientes), `:56` (tiempo de cocción), `:66` (precio de venta), `:67` (XP), `:68` (nivel de desbloqueo), `:70` (oculta en V1).
- `IngredientSO`: `Assets/_Projet/Scripts/ScriptableObjects/IngredientSO.cs:109` (precio de compra por porción).
- `FurnitureSO`: `Assets/_Projet/Scripts/ScriptableObjects/FurnitureSO.cs:84` (costo), `:86` (nivel), `:71` (capacidad de comensales de la mesa).
- `ExpansionSO`: `Assets/_Projet/Scripts/ScriptableObjects/ExpansionSO.cs:10` (ID), `:21` (nivel requerido), `:22` (costo del asset).
- `QuestSO`: `Assets/_Projet/Scripts/ScriptableObjects/QuestSO.cs:52` (oro), `:53` (XP), `:54` (reputación), `:107` (nivel requerido), `:118` (categoría).
- `ProgressionManager`: `Assets/_Projet/Scripts/Progression/ProgressionManager.cs:45` (curva de XP por nivel).
- `ChileEconomyPrices`: `Assets/_Projet/Scripts/Economy/ChileEconomyPrices.cs:17` (capital inicial), `:110` (precios de expansión), `:259` (reescalado ×40 de recompensas).
- `CustomerManager`: `Assets/_Projet/Scripts/Managers/CustomerManager.cs:31` (intervalo de llegada de clientes).
- `CustomerController`: `Assets/_Projet/Scripts/Customers/CustomerController.cs:63` (duración de la comida).
- 4 mesas iniciales humildes: `AGENTS.md` regla 13.8 (decisión del dueño).

## 2. Supuestos del modelo

- Precios en CLP según `ChileEconomyPrices`, calculados en memoria (platos, porciones, muebles y expansiones).
- Platos de cliente = recetas con `outputIngredient` nulo, sin `hiddenInV1`, con descubrimiento automático y sin requisitos de maestría; nivel = `unlockLevel` real del asset.
- Llegada de clientes: un cliente cada 13 s (`CustomerManager` 8–18 s, sin multiplicadores de reputación, frenesí ni reloj).
- Cocina de un solo cocinero: ciclo = cocción + preparaciones intermedias (+8 s por paso) + 20 s de servicio; eficiencia del jugador 60%.
- Mobiliario inicial: 4 mesas × 4 asientos = 16 asientos; rotación = ciclo + comida (6 s) + pago (5 s).
- Margen = precio del plato − costo de insumos (insumos elaborados se costean por su receta de preparación). Sin propinas (10 % sugerido, voluntario), sueldos ni mermas.
- Capital inicial: $250.000. Las proyecciones de compra lo suman al ingreso acumulado.
- Datos leídos: 68 platos, 5 expansiones, 78 muebles, 79 misiones.

## 3. Tabla por nivel

| Nivel | Platos | Precio medio | Costo ingr. medio | Margen medio | Platos/h | Ingreso/h | Costo ingr./h | XP/h | XP sig. nivel | Horas a sig. nivel |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 1 | 20 | $1.900 | $616 | $737 | 73,6 | $54.245 | $45.360 | 1844,6 | 180 | 0,1 h |
| 2 | 23 | $1.893 | $612 | $740 | 75,1 | $55.597 | $45.993 | 1888,1 | 415 | 0,2 h |
| 3 | 28 | $1.850 | $600 | $700 | 75,5 | $52.867 | $45.288 | 1915,1 | 720 | 0,4 h |
| 4 | 32 | $2.025 | $657 | $1.000 | 74,9 | $74.913 | $49.209 | 1975,8 | 1095 | 0,6 h |
| 5 | 37 | $2.018 | $655 | $954 | 74,1 | $70.729 | $48.517 | 2037,2 | 1540 | 0,8 h |
| 6 | 40 | $2.021 | $656 | $1.131 | 72,3 | $81.791 | $47.393 | 2019 | 2055 | 1 h |
| 7 | 43 | $2.183 | $708 | $1.388 | 70,9 | $98.461 | $50.258 | 2055,9 | 2640 | 1,3 h |
| 8 | 45 | $2.299 | $746 | $1.593 | 69,5 | $110.639 | $51.828 | 2051,2 | 3295 | 1,6 h |
| 9 | 50 | $2.458 | $798 | $1.706 | 67,9 | $115.838 | $54.173 | 2111,2 | 4020 | 1,9 h |
| 10 | 53 | $2.538 | $824 | $1.792 | 67,2 | $120.311 | $55.329 | 2134,9 | 4815 | 2,3 h |
| 11 | 55 | $2.615 | $849 | $1.981 | 66,7 | $132.114 | $56.633 | 2145,3 | 5680 | 2,6 h |
| 12 | 59 | $2.642 | $858 | $2.049 | 66,3 | $135.900 | $56.919 | 2168,2 | 6615 | 3,1 h |
| 13 | 60 | $2.680 | $871 | $2.133 | 65,5 | $139.593 | $56.989 | 2163,3 | 7620 | 3,5 h |
| 14 | 61 | $2.743 | $891 | $2.273 | 65,2 | $148.225 | $58.110 | 2179,6 | 8695 | 4 h |
| 15 | 63 | $2.862 | $930 | $2.374 | 64,2 | $152.371 | $59.692 | 2214,2 | 9840 | 4,4 h |
| 16 | 64 | $2.903 | $943 | $2.448 | 63,5 | $155.541 | $59.916 | 2211,6 | 11055 | 5 h |
| 17 | 65 | $2.967 | $964 | $2.570 | 62,9 | $161.768 | $60.669 | 2217,6 | 12340 | 5,6 h |
| 18 | 66 | $3.012 | $979 | $2.642 | 62,7 | $165.652 | $61.360 | 2224,9 | 13695 | 6,2 h |
| 19 | 67 | $3.084 | $1.002 | $2.769 | 62,2 | $172.267 | $62.352 | 2228,9 | 15120 | 6,8 h |
| 20 | 68 | $3.114 | $1.012 | $2.800 | 62 | $173.448 | $62.675 | 2235,9 | 16615 | 7,4 h |

## 4. Expansiones: costo y horas de juego para pagarlas

| Expansión | Nivel | Costo del asset | Costo efectivo CLP | Horas al desbloquear | Horas al nivel 20 | Horas acumuladas desde nivel 1 (con capital inicial) |
|---|---:|---:|---:|---:|---:|---:|
| `exp_crops` | 2 | $30.000 | $300.000 | 5,4 h | 1,7 h | 1,2 h |
| `exp_terrace` | 2 | $35.910 | $359.100 | 6,5 h | 2,1 h | 2 h |
| `exp_crafting` | 4 | $22.030 | $220.300 | 2,9 h | 1,3 h | 0 h |
| `exp_market` | 5 | $55.160 | $551.600 | 7,8 h | 3,2 h | 4,3 h |
| `exp_kitchen` | 2 | $47.630 | $476.300 | 8,6 h | 2,7 h | 4,3 h |

El costo efectivo es el de `ChileEconomyPrices` cuando el ID está definido ahí (`ChileEconomyPrices.cs:110-113`); si no, el `costGold` del asset.

## 5. Muebles: costo y horas de juego para pagar cada uno

| Mueble | Nivel | Costo | Horas al desbloquear |
|---|---:|---:|---:|
| `floor_checker_retro` | 1 | $10.400 | 0,2 h |
| `floor_planks_pine` | 1 | $11.700 | 0,2 h |
| `plant_flores_jardinera` | 1 | $11.700 | 0,2 h |
| `plant_lavanda` | 1 | $11.700 | 0,2 h |
| `plant_potted` | 1 | $11.700 | 0,2 h |
| `plant_rosas_rojas` | 1 | $11.700 | 0,2 h |
| `floor_cobblestone` | 1 | $13.000 | 0,2 h |
| `floor_terracotta` | 1 | $13.700 | 0,3 h |
| `kitchen_ingredient_containers` | 1 | $15.600 | 0,3 h |
| `wall_brick_red` | 1 | $15.600 | 0,3 h |
| `wall_kitchen_brick` | 1 | $15.600 | 0,3 h |
| `wall_kitchen_partition` | 1 | $15.600 | 0,3 h |
| `wall_navy_blue` | 1 | $15.600 | 0,3 h |
| `wall_plaster_white` | 1 | $15.600 | 0,3 h |
| `wall_sage_green` | 1 | $15.600 | 0,3 h |
| `wall_warm_terracotta` | 1 | $15.600 | 0,3 h |
| `wall_wood_rustic` | 1 | $15.600 | 0,3 h |
| `floor_wood_oak` | 1 | $16.900 | 0,3 h |
| `decor_tuliluffy_terracota` | 1 | $18.200 | 0,3 h |
| `chair_wood` | 1 | $18.900 | 0,3 h |
| `floor_wood_walnut` | 1 | $18.900 | 0,3 h |
| `kitchen_spice_shelf` | 1 | $18.900 | 0,3 h |
| `kitchen_dish_rack` | 1 | $20.800 | 0,4 h |
| `kitchen_waste_bin` | 1 | $22.800 | 0,4 h |
| `station_hervidor` | 1 | $22.800 | 0,4 h |
| `chair_terrace_wicker` | 1 | $29.300 | 0,5 h |
| `crop_plot` | 1 | $29.300 | 0,5 h |
| `station_tostadora` | 1 | $29.300 | 0,5 h |
| `floor_marble_carrara` | 1 | $29.900 | 0,6 h |
| `chair_cushion` | 1 | $31.900 | 0,6 h |
| `door_kitchen_wood` | 1 | $42.300 | 0,8 h |
| `table_round` | 1 | $44.900 | 0,8 h |
| `station_juguera` | 1 | $51.400 | 0,9 h |
| `table_wood` | 1 | $51.400 | 0,9 h |
| `station_batidora` | 1 | $52.100 | 1 h |
| `door_kitchen_rustic` | 1 | $55.300 | 1 h |
| `table_terrace_wicker` | 1 | $55.300 | 1 h |
| `kitchen_drawer_cabinet` | 1 | $77.400 | 1,4 h |
| `counter_delivery` | 1 | $81.300 | 1,5 h |
| `kitchen_worktop` | 1 | $81.300 | 1,5 h |
| `station_cafetera` | 1 | $117.100 | 2,2 h |
| `station_molino` | 1 | $117.100 | 2,2 h |
| `station_freidora` | 1 | $146.400 | 2,7 h |
| `door_restaurant_double` | 1 | $149.700 | 2,8 h |
| `station_fregadero` | 1 | $159.400 | 2,9 h |
| `grill_01` | 1 | $201.700 | 3,7 h |
| `stove_01` | 1 | $312.400 | 5,8 h |
| `station_horno` | 1 | $318.900 | 5,9 h |
| `station_refrigerador` | 1 | $357.900 | 6,6 h |
| `station_horno_stone` | 1 | $533.600 | 9,8 h |
| `plant_girasoles` | 2 | $11.700 | 0,2 h |
| `plant_monstera` | 2 | $11.700 | 0,2 h |
| `plant_rosas_rosadas` | 2 | $11.700 | 0,2 h |
| `plant_vinedo_trellis` | 2 | $11.700 | 0,2 h |
| `wall_kitchen_aqua` | 2 | $15.600 | 0,3 h |
| `wall_kitchen_steel` | 2 | $15.600 | 0,3 h |
| `wall_kitchen_stone` | 2 | $15.600 | 0,3 h |
| `chair_bar_stool` | 2 | $25.600 | 0,5 h |
| `table_bistro_small` | 2 | $35.900 | 0,6 h |
| `chair_cushion_emerald` | 2 | $43.200 | 0,8 h |
| `table_round_wood` | 2 | $52.800 | 0,9 h |
| `door_kitchen_bistro` | 2 | $62.300 | 1,1 h |
| `station_mesaamasado` | 2 | $84.300 | 1,5 h |
| `station_microondas` | 2 | $84.300 | 1,5 h |
| `door_kitchen_steel` | 2 | $106.300 | 1,9 h |
| `station_prensalactea` | 2 | $190.500 | 3,4 h |
| `station_congelador` | 2 | $315.100 | 5,7 h |
| `chair_cushion_sapphire` | 3 | $43.200 | 0,8 h |
| `table_dining_white` | 3 | $87.100 | 1,6 h |
| `station_procesador` | 3 | $91.500 | 1,7 h |
| `station_marmitadulce` | 3 | $106.100 | 2 h |
| `station_horno_industrial` | 3 | $1.171.000 | 22,1 h |
| `decor_tuliluffy_azul` | 4 | $18.200 | 0,2 h |
| `decor_tuliluffy_crema` | 7 | $18.200 | 0,2 h |
| `decor_tuliluffy_verde` | 9 | $18.200 | 0,2 h |
| `decor_tuliluffy_madera` | 10 | $18.200 | 0,2 h |
| `decor_tuliluffy_roja` | 12 | $18.200 | 0,1 h |
| `decor_tuliluffy_flor` | 15 | $18.200 | 0,1 h |

## 6. Misiones: recompensas actuales y propuesta

Recompensa efectiva actual: `ChileEconomyPrices` reescala en tiempo de ejecución `rewardCoins ×40` con tope 2.500–40.000 CLP cuando el valor es menor a 2.000 (`ChileEconomyPrices.cs:259-271`).

- **Historia** (35): oro actual del asset $476.870; efectivo ×40 $627.800; propuesto $665.200.
- **Comerciante** (21): oro actual del asset $3.910; efectivo ×40 $156.400; propuesto $257.000.
- **Diaria** (12): oro actual del asset $26.400; efectivo ×40 $256.400; propuesto $58.200.
- **Secundaria** (11): oro actual del asset $2.600; efectivo ×40 $104.000; propuesto $88.500.

| Misión | Tipo | Categoría | Nivel | Oro actual (asset) | Efectivo ×40 | Propuesta CLP |
|---|---|---|---:|---:|---:|---:|
| `quest_hist_01` | DescubrirRecetaExperimentando | Historia | 1 | $150 | $6.000 | $13.600 |
| `quest_hist_02` | DescubrirRecetaExperimentando | Historia | 1 | $120 | $4.800 | $13.600 |
| `story_01_abrir` | ServeCustomers | Historia | 1 | $12.000 | $12.000 | $13.600 |
| `story_02_completo` | CookDishes | Historia | 1 | $14.000 | $14.000 | $13.600 |
| `story_03_elena` | StartMerchantMission | Historia | 1 | $15.000 | $15.000 | $13.600 |
| `quest_hist_03` | DescubrirRecetaExperimentando | Historia | 2 | $200 | $8.000 | $13.900 |
| `quest_hist_04` | DescubrirRecetaExperimentando | Historia | 2 | $180 | $7.200 | $13.900 |
| `story_04_huerta` | HarvestCrops | Historia | 2 | $16.000 | $16.000 | $13.900 |
| `story_05_tomas` | StartMerchantMission | Historia | 2 | $18.000 | $18.000 | $13.900 |
| `quest_hist_05` | DescubrirRecetaExperimentando | Historia | 3 | $250 | $10.000 | $13.300 |
| `quest_hist_06` | DescubrirRecetaExperimentando | Historia | 3 | $220 | $8.800 | $13.300 |
| `story_06_reputacion` | ServeCustomers | Historia | 3 | $20.000 | $20.000 | $13.300 |
| `story_07_bruno` | StartMerchantMission | Historia | 3 | $25.000 | $25.000 | $13.300 |
| `quest_hist_07` | DescubrirRecetaExperimentando | Historia | 4 | $160 | $6.400 | $18.800 |
| `quest_hist_08` | DescubrirRecetaExperimentando | Historia | 4 | $140 | $5.600 | $18.800 |
| `quest_hist_09` | DescubrirRecetaExperimentando | Historia | 4 | $210 | $8.400 | $18.800 |
| `story_08_sofia` | StartMerchantMission | Historia | 4 | $28.000 | $28.000 | $18.800 |
| `quest_hist_10` | DescubrirRecetaExperimentando | Historia | 5 | $190 | $7.600 | $17.700 |
| `quest_hist_11` | DescubrirRecetaExperimentando | Historia | 5 | $200 | $8.000 | $17.700 |
| `story_09_ampliar` | UnlockExpansion | Historia | 5 | $35.000 | $35.000 | $17.700 |
| `story_10_lucas` | StartMerchantMission | Historia | 5 | $38.000 | $38.000 | $17.700 |
| `quest_hist_12` | DescubrirRecetaExperimentando | Historia | 6 | $230 | $9.200 | $20.500 |
| `quest_hist_13` | DescubrirRecetaExperimentando | Historia | 6 | $170 | $6.800 | $20.500 |
| `quest_hist_14` | DescubrirRecetaExperimentando | Historia | 6 | $150 | $6.000 | $20.500 |
| `story_11_maestria` | ReachTotalMasteryStars | Historia | 6 | $42.000 | $42.000 | $20.500 |
| `story_12_marina` | StartMerchantMission | Historia | 6 | $45.000 | $45.000 | $20.500 |
| `quest_hist_15` | DescubrirRecetaExperimentando | Historia | 7 | $220 | $8.800 | $24.700 |
| `quest_hist_16` | DescubrirRecetaExperimentando | Historia | 7 | $200 | $8.000 | $24.700 |
| `quest_hist_17` | DescubrirRecetaExperimentando | Historia | 7 | $210 | $8.400 | $24.700 |
| `story_13_amelia` | StartMerchantMission | Historia | 7 | $50.000 | $50.000 | $24.700 |
| `quest_hist_18` | DescubrirRecetaExperimentando | Historia | 8 | $240 | $9.600 | $27.700 |
| `quest_hist_19` | DescubrirRecetaExperimentando | Historia | 8 | $180 | $7.200 | $27.700 |
| `story_14_arcos` | CompleteMerchantMission | Historia | 8 | $55.000 | $55.000 | $27.700 |
| `quest_hist_20` | DescubrirRecetaExperimentando | Historia | 9 | $250 | $10.000 | $29.000 |
| `story_15_gran_cena` | ServeCustomers | Historia | 9 | $60.000 | $60.000 | $29.000 |
| `quest_elena_01` | CollectIngredients | Comerciante | 1 | $110 | $4.400 | $9.100 |
| `quest_elena_02` | CookDishes | Comerciante | 2 | $160 | $6.400 | $9.300 |
| `quest_elena_03` | CollectIngredients | Comerciante | 2 | $240 | $9.600 | $9.300 |
| `quest_tomas_01` | CookDishes | Comerciante | 2 | $110 | $4.400 | $9.300 |
| `quest_tomas_02` | CraftItems | Comerciante | 2 | $170 | $6.800 | $9.300 |
| `quest_bruno_01` | CollectIngredients | Comerciante | 3 | $120 | $4.800 | $8.900 |
| `quest_bruno_02` | CraftItems | Comerciante | 3 | $170 | $6.800 | $8.900 |
| `quest_tomas_03` | CookDishes | Comerciante | 3 | $250 | $10.000 | $8.900 |
| `quest_bruno_03` | CookDishes | Comerciante | 4 | $260 | $10.400 | $12.500 |
| `quest_sofia_01` | ServeCustomers | Comerciante | 4 | $120 | $4.800 | $12.500 |
| `quest_sofia_02` | CraftItems | Comerciante | 4 | $180 | $7.200 | $12.500 |
| `quest_lucas_01` | BuyFurniture | Comerciante | 5 | $130 | $5.200 | $11.800 |
| `quest_lucas_02` | BuyFurniture | Comerciante | 5 | $190 | $7.600 | $11.800 |
| `quest_sofia_03` | EarnCoins | Comerciante | 5 | $280 | $11.200 | $11.800 |
| `quest_lucas_03` | UnlockExpansion | Comerciante | 6 | $270 | $10.800 | $13.700 |
| `quest_marina_01` | CollectIngredients | Comerciante | 6 | $120 | $4.800 | $13.700 |
| `quest_marina_02` | CraftItems | Comerciante | 6 | $180 | $7.200 | $13.700 |
| `quest_amelia_01` | BuyFurniture | Comerciante | 7 | $130 | $5.200 | $16.500 |
| `quest_marina_03` | CookDishes | Comerciante | 7 | $270 | $10.800 | $16.500 |
| `quest_amelia_02` | CookDishes | Comerciante | 8 | $200 | $8.000 | $18.500 |
| `quest_amelia_03` | ServeCustomers | Comerciante | 8 | $250 | $10.000 | $18.500 |
| `daily_01_serve_3` | ServeCustomers | Diaria | 1 | $1.500 | $40.000 | $4.600 |
| `daily_02_earn_5000` | EarnCoins | Diaria | 1 | $1.500 | $40.000 | $4.600 |
| `daily_03_cook_completo` | CookDishes | Diaria | 1 | $1.800 | $40.000 | $4.600 |
| `daily_04_cook_pan_amasado` | CookDishes | Diaria | 1 | $1.800 | $40.000 | $4.600 |
| `daily_05_harvest_tomate` | HarvestCrops | Diaria | 1 | $1.600 | $40.000 | $4.600 |
| `daily_06_cook_ensalada` | CookDishes | Diaria | 1 | $1.800 | $40.000 | $4.600 |
| `daily_07_serve_6` | ServeCustomers | Diaria | 2 | $2.200 | $2.200 | $4.700 |
| `daily_09_harvest_any` | HarvestCrops | Diaria | 2 | $2.000 | $2.000 | $4.700 |
| `daily_08_cook_sopaipillas` | CookDishes | Diaria | 3 | $2.400 | $2.400 | $4.500 |
| `daily_10_cook_ave_palta` | CookDishes | Diaria | 3 | $2.800 | $2.800 | $4.500 |
| `daily_11_earn_15000` | EarnCoins | Diaria | 4 | $3.200 | $3.200 | $6.300 |
| `daily_12_serve_10` | ServeCustomers | Diaria | 5 | $3.800 | $3.800 | $5.900 |
| `quest_amelia_kitchen` | CookDishes | Secundaria | 1 | $220 | $8.800 | $7.300 |
| `quest_bake_pizzas` | CookDishes | Secundaria | 1 | $220 | $8.800 | $7.300 |
| `quest_bruno_grill` | CookDishes | Secundaria | 1 | $240 | $9.600 | $7.300 |
| `quest_earn_coins` | EarnCoins | Secundaria | 1 | $250 | $10.000 | $7.300 |
| `quest_elena_garden` | HarvestCrops | Secundaria | 1 | $180 | $7.200 | $7.300 |
| `quest_harvest_strawberries` | HarvestCrops | Secundaria | 1 | $160 | $6.400 | $7.300 |
| `quest_lucas_terrace` | UnlockExpansion | Secundaria | 1 | $350 | $14.000 | $7.300 |
| `quest_serve_burgers` | CookDishes | Secundaria | 1 | $200 | $8.000 | $7.300 |
| `quest_sofia_prestige` | EarnCoins | Secundaria | 1 | $300 | $12.000 | $7.300 |
| `quest_tomas_flour` | CraftItems | Secundaria | 1 | $200 | $8.000 | $7.300 |
| `quest_marina_salmon` | CookDishes | Secundaria | 9 | $280 | $11.200 | $15.500 |

Propuesta: recompensa = ingreso neto de N minutos al nivel requerido (5 min Diaria, 8 min Secundaria, 10 min Comerciante, 15 min Historia), redondeada a 100 y acotada a $2.500–$40.000.

## 7. Propuesta de curva

### 7.1 XP por nivel

| Nivel | XP actual | XP/h simulada | Minutos objetivo | XP propuesta |
|---:|---:|---:|---:|---:|
| 1 | 180 | 1844,6 | 10 | 350 |
| 2 | 415 | 1888,1 | 12 | 400 |
| 3 | 720 | 1915,1 | 13 | 450 |
| 4 | 1095 | 1975,8 | 14 | 500 |
| 5 | 1540 | 2037,2 | 16 | 550 |
| 6 | 2055 | 2019 | 18 | 650 |
| 7 | 2640 | 2055,9 | 19 | 700 |
| 8 | 3295 | 2051,2 | 20 | 700 |
| 9 | 4020 | 2111,2 | 22 | 800 |
| 10 | 4815 | 2134,9 | 24 | 900 |
| 11 | 5680 | 2145,3 | 25 | 900 |
| 12 | 6615 | 2168,2 | 26 | 950 |
| 13 | 7620 | 2163,3 | 28 | 1050 |
| 14 | 8695 | 2179,6 | 30 | 1100 |
| 15 | 9840 | 2214,2 | 31 | 1150 |
| 16 | 11055 | 2211,6 | 32 | 1200 |
| 17 | 12340 | 2217,6 | 34 | 1300 |
| 18 | 13695 | 2224,9 | 36 | 1350 |
| 19 | 15120 | 2228,9 | 37 | 1400 |
| 20 | 16615 | 2235,9 | 38 | 1450 |

La XP propuesta apunta a sesiones de 10–40 min por nivel (el nivel 2 en 10–12 min según el plan) usando la XP/h real simulada.

### 7.2 Expansiones

- Primera expansión `exp_crops` (nivel 2): con $55.597/h, la meta 45–60 min con capital inicial implica un costo de $291.697–$305.597 (hoy $300.000).
- Si se mide desde cero sin capital: costo = ingreso/h × 0,75–1,0 h = $41.697–$55.597.
- Escalando todas las expansiones por el mismo factor (1×) para conservar su orden actual:

| Expansión | Costo actual | Costo propuesto |
|---|---:|---:|
| `exp_crops` | $300.000 | $300.000 |
| `exp_terrace` | $359.100 | $360.000 |
| `exp_crafting` | $220.300 | $220.000 |
| `exp_market` | $551.600 | $550.000 |
| `exp_kitchen` | $476.300 | $480.000 |

Esta propuesta es orientativa. Cualquier cambio de precio requiere aprobación del dueño y una partida de prueba. El simulador no modifica assets.
