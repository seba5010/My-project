# PRUEBAS_ECONOMIA

## Alcance
- Tarea: `PRUEBAS_ECONOMIA` (L4_12 / AGY).
- Archivo de pruebas creado: `Assets/_Projet/Scripts/Core/Editor/EconomiaDecisionesEditModeTests.cs`.
- No se ejecutó Unity.
- No se modificó producción, SaveData, fórmulas de precios/tiempos, arte, escenas ni el QuestSO original.
- No se usó reflexión (`BindingFlags` / `Public|NonPublic|Instance`), no se usó `DontDestroyOnLoad`, no se escribió el save real.

## Decisiones fijadas por prueba

### 1) Capital inicial 250000 en partida nueva
- **Estado:** se cumple hoy.
- **Evidencia en código:**
  - `ChileEconomyPrices.InitialWorkingCapital = 250000` (`Assets/_Projet/Scripts/Economy/ChileEconomyPrices.cs`).
  - `SaveData.coins` inicializa con `VillaDelChef.Economy.ChileEconomyPrices.InitialWorkingCapital` (`Assets/_Projet/Scripts/Save/SaveData.cs`).
  - `EconomyManager.coins` serializado por defecto usa `ChileEconomyPrices.InitialWorkingCapital` (`Assets/_Projet/Scripts/Economy/EconomyManager.cs`).
  - Migración CLP aplica piso `Math.Max(Math.Max(0, data.coins), VillaDelChef.Economy.ChileEconomyPrices.InitialWorkingCapital)` (`SaveManager.MigrateChileanEconomyIfNeeded`).
- **Prueba:** `CapitalInicial_PartidaNueva_Es250000CLP` valida constante y `new SaveData().coins`.

### 2) Precios de las 4 expansiones entre 220300 y 551600 tal como están hoy
- **Estado:** se cumple hoy en el precio runtime efectivo.
- **Evidencia en código/assets:**
  - Mapa canónico runtime `ChileEconomyPrices.ExpansionPrices`: `exp_crafting:220300`, `exp_crops:300000`, `exp_terrace:359100`, `exp_kitchen:476300`, `exp_market:551600` (`ChileEconomyPrices.cs`).
  - `ApplyToLoadedResources()` aplica ese mapa a `ExpansionSO.costGold` antes de cargar escenas (`RuntimeInitializeOnLoadMethod(BeforeSceneLoad)`).
  - Las 4 expansiones vendibles por gate son `exp_crafting`, `exp_crops`, `exp_terrace`, `exp_market`. `exp_kitchen` existe pero `ExpansionCatalogGate.IsSellable` la excluye (`KitchenExpansionSellable=false`) hasta tener sala interior.
- **Valores efectivos fijados (4 vendibles):**
  - `exp_crafting` = 220.300 CLP
  - `exp_crops` = 300.000 CLP
  - `exp_terrace` = 359.100 CLP
  - `exp_market` = 551.600 CLP
- **Prueba:** `ExpansionesVendibles_PreciosEntre220300y551600_TalComoHoy` carga los assets, aplica `ApplyToLoadedResources()` y verifica IDs, vendibilidad, valores exactos y rango 220.300-551.600. También fija que `exp_kitchen` conserva 476.300 CLP pero no está a la venta.
- **Discrepancia observada (no corregida, no bloquea la decisión runtime):** los `.asset` en `Assets/_Projet/Resources/Expansions/` tienen `costGold` serializado previo (22030/30000/35910/55160/47630), 10x menor que el mapa canónico; el runtime los sobrescribe por `ApplyToLoadedResources()`. No se cambió producción/assets por alcance de la tarea.

### 3) Máximo 2 clientes simultáneos en niveles 1 y 2
- **Estado:** se cumple hoy en código.
- **Evidencia en código:**
  - `CustomerManager.maxSimultaneousCustomers = 5` (techo global por defecto).
  - `SpawnLimit`: `return level <= 2 ? Mathf.Min(2, maxSimultaneousCustomers) : maxSimultaneousCustomers;`
  - `CanAdmitCustomers` usa `SpawnLimit` para bloquear admisión.
- **Prueba:** `ClientesSimultaneos_Niveles1y2_Maximo2_PorCodigoCanonico` fija el contrato de fuente (sin reflexión). 
- **Cobertura runtime existente (referencia):** `OwnerDecisionsEditModeTests.Admission_RespectsLevelAndWholeParty` y `QaProgresionEditModeTests.CustomerManager_Levels1And2_MaxTwoCustomers` ya ejercitan el comportamiento; usan reflexión, por lo que esta tarea no las duplica con ese mecanismo.

### 4) Paciencia multiplicada por 0.6 mientras la cocina trabaja el pedido del cliente
- **Estado:** se cumple hoy.
- **Evidencia en código:**
  - `CustomerController.IsOrderInProgress()` detecta trabajo activo del pedido (reserva de entrega, `CookingStation` cocinando la receta, `ApplianceWorkstation` cocinando la receta, actor/worker llevando el plato).
  - `AdvancePatience()` recalcula cada ~0.25s: `kitchenDecayMultiplier = IsOrderInProgress() ? 0.6f : 1f;` y aplica `scaledDeltaTime * miracleMult * phaseMult * kitchenDecayMultiplier * ...`
- **Prueba:** `Paciencia_SeMultiplicaPor0_6_MientrasLaCocinaTrabajaElPedido` crea objetos inactivos en memoria (sin `Awake/Start` manuales, sin reflexión), registra una `CookingStation` cocinando y verifica:
  - misma receta en estado `Cooking` => caída al 60% (`*0.6`).
  - receta distinta en cocina => caída normal (`*1.0`).
  - misma receta pero estación en `DishReady` => caída normal (`*1.0`).

### 5) Comedor inicial con 4 mesas `table_wood`
- **Estado:** se cumple hoy en el plano canónico.
- **Evidencia en código:**
  - `DiningLayoutPlan` (versión 2, decisión del dueño 2026-12-17): `StarterTableFurnitureId = "table_wood"`, `StarterChairFurnitureId = "chair_wood"`, 4 `TableSpec` (`table_1..table_4`, todas 2x2, `table_wood` por defecto), 16 `ChairSpec` (`chair_wood`).
  - `RestaurantSceneSetupEditor.ApplyDiningPlan` consume `DiningLayoutPlan.Tables/Chairs` y asigna sprite `Tables/table_wood.png` a cada mesa.
  - `BuildManager` también usa `Furniture/table_wood` y `DiningLayoutPlan` para el comedor inicial.
- **Prueba:** `ComedorInicial_Tiene4Mesas_TableWood_SegunPlanoCanonico` valida el plano canónico: 4 mesas, IDs `table_wood`, tamaño 2x2, 16 sillas `chair_wood`.

## Hallazgos / pendientes (sin cambios de producción)
1. **Discrepancia asset vs mapa CLP (baja, runtime ya corregido):** los `ExpansionSO` en disco tienen `costGold` antiguo (x10 menor), mientras `ChileEconomyPrices.ApplyToLoadedResources()` aplica el valor canónico al iniciar. No se tocó ningún asset.
2. **Cobertura runtime de admisión sin reflexión limitada:** no se pudo ejecutar `SpawnLimit/CanAdmitCustomers` en esta prueba sin reflexión porque son privados y el montaje completo requiere singletons con setters privados. Se dejó contrato de fuente + referencia a pruebas existentes que sí cubren runtime.
3. **No verificado en ejecución Unity:** pruebas compilables por inspección, pero no corridas aquí (restricción de tarea).

## Verificación local realizada
- Revisión estática de código/fuentes relevantes con lectura directa y `grep`.
- Confirmación de valores reales en:
  - `ChileEconomyPrices.cs`
  - `SaveData.cs`, `SaveManager.cs`, `EconomyManager.cs`
  - `ExpansionSO` assets + `ExpansionCatalogGate.cs`
  - `CustomerManager.cs`, `CustomerController.cs`
  - `DiningLayoutPlan.cs`, `RestaurantSceneSetupEditor.cs`, `BuildManager.cs`
- No se ejecutaron tests en Unity.
