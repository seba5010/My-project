# QA_DECISIONES_DUENO

## Alcance
- Verificación estática en código (sin ejecutar Unity) de 7 decisiones del dueño.
- Solo se agregó 1 prueba EditMode nueva para la decisión sin cobertura previa.
- No se modificó lógica de gameplay, SaveData, fórmulas de precios/tiempos, arte, escenas, QuestSO original, ni los archivos prohibidos (`MiracleManager`, `CharacterMiracleAura`, `MiracleHUDButton`, `RecipeMasteryUI`, `RecipeManager`).

## Resultado por decisión

### (1) La paciencia del cliente baja más lento (multiplicador 0,6) mientras la cocina está trabajando en su pedido
- **Estado:** CUMPLE.
- **Evidencia:**
  - `Assets/_Projet/Scripts/Customers/CustomerController.cs:108` define `kitchenDecayMultiplier = 1f`.
  - `Assets/_Projet/Scripts/Customers/CustomerController.cs:2158-2193` `IsOrderInProgress()` detecta trabajo real del pedido: reserva de entrega del mismo cliente/plato, estaciones de cocina cocinando la receta, `ApplianceWorkstation` cocinando (no storage), plato en manos del actor/worker.
  - `Assets/_Projet/Scripts/Customers/CustomerController.cs:2209-2213` aplica `kitchenDecayMultiplier = IsOrderInProgress() ? 0.6f : 1f` y lo multiplica en el decaimiento de paciencia.
- **Prueba existente:** `Assets/_Projet/Scripts/Core/Editor/OwnerDecisionsEditModeTests.cs` (`Patience_OnlyMatchingCookingRecipeSlowsDecay`, `Patience_CraftingAndReheatingCountButStorageDoesNot`, `Patience_CarriersAndIndividualDeliveryReservation`).
- **Acción:** no se agregó prueba (ya existe).

### (2) En niveles 1 y 2 hay como máximo 2 clientes a la vez
- **Estado:** CUMPLE.
- **Evidencia:**
  - `Assets/_Projet/Scripts/Managers/CustomerManager.cs:572-580` `SpawnLimit` devuelve `level <= 2 ? Mathf.Min(2, maxSimultaneousCustomers) : maxSimultaneousCustomers`.
  - `Assets/_Projet/Scripts/Managers/CustomerManager.cs:582-588` `CanAdmitCustomers` rechaza cuando `count > SpawnLimit - ActiveCustomerCount`.
  - `Assets/_Projet/Scripts/Managers/CustomerManager.cs:443` el bucle de spawn solo admite si `ActiveCustomerCount < SpawnLimit`.
- **Prueba existente:** `Assets/_Projet/Scripts/Core/Editor/OwnerDecisionsEditModeTests.cs` (`Admission_RespectsLevelAndWholeParty`).
- **Acción:** no se agregó prueba (ya existe).

### (3) La pausa silencia la música y la radio y al salir de la pausa vuelven
- **Estado:** CUMPLE.
- **Evidencia:**
  - `Assets/_Projet/Scripts/UI/PauseMenuUI.cs:873-893` `Pause()` pone `Time.timeScale = 0f`, llama `CustomRadioManager.SetMenuPaused(true)`, marca `AudioManager.MenuPaused = true`, pausa música y SFX (`PauseMusic`/`PauseSFX`).
  - `Assets/_Projet/Scripts/UI/PauseMenuUI.cs:895-921` `ReleasePause()/Resume()` restaura `Time.timeScale = 1f`, quita pausa de menú/radio, llama `ResumeMusic()`/`ResumeSFX()` y re-muestra botón de pausa.
  - `Assets/_Projet/Scripts/Managers/AudioManager.cs:161-171` define `MenuPaused`/`PlaybackPaused`; `PauseMusic`/`ResumeMusic`/`PauseSFX`/`ResumeSFX` (líneas ~356-386) respetan el estado de pausa/radio en segundo plano.
  - `Assets/_Projet/Scripts/Phone/CustomRadioManager.cs` expone `SetMenuPaused` y reanuda/pausa la fuente de radio según estado (usado por PauseMenuUI y probado).
- **Prueba existente:** `Assets/_Projet/Scripts/Core/Editor/OwnerDecisionsEditModeTests.cs` (`Pause_BlocksTrackEndAndPreservesManualPauseAndVolumes`, `Pause_ResumesSamePositionForActiveSource`).
- **Acción:** no se agregó prueba (ya existe).

### (4) El capital inicial es 250.000 (ChileEconomyPrices.InitialWorkingCapital)
- **Estado:** CUMPLE.
- **Evidencia:**
  - `Assets/_Projet/Scripts/Economy/ChileEconomyPrices.cs:17` `InitialWorkingCapital = 250000`.
  - `Assets/_Projet/Scripts/Save/SaveData.cs:275` `coins` por defecto usa `ChileEconomyPrices.InitialWorkingCapital`.
  - `Assets/_Projet/Scripts/Save/SaveManager.cs:627,1384` fuerza/migra capital de trabajo inicial al mínimo canónico.
  - `Assets/_Projet/Scripts/Economy/EconomyManager.cs:53` valor inicial serializado usa `ChileEconomyPrices.InitialWorkingCapital`.
- **Prueba existente:** `Assets/_Projet/Scripts/Core/Editor/ChileEconomy2026EditModeTests.cs` (`NewSaveStartsWithChileanWorkingCapital`, y también migración/anchors relacionados).
- **Acción:** no se agregó prueba (ya existe).

### (5) El comedor inicial tiene 4 mesas table_wood con sillas chair_wood
- **Estado:** CUMPLE.
- **Evidencia:**
  - `Assets/_Projet/Scripts/Building/DiningLayoutPlan.cs:24-30` versión 2 del plano; `StarterTableFurnitureId = "table_wood"`, `StarterChairFurnitureId = "chair_wood"`.
  - `Assets/_Projet/Scripts/Building/DiningLayoutPlan.cs:164-204` define exactamente 4 mesas (`table_1..table_4`) y 4 sillas por mesa (16 total), todas con IDs de madera por defecto.
  - `Assets/_Projet/Scripts/Core/Editor/RestaurantSceneSetupEditor.cs:2561-2608` `ApplyDiningPlan` instancia las 4 mesas del plan, carga `Furniture/{spec.furnitureId}` (`table_wood`) y sillas `chair_wood` (`seat.furnitureId`), usando sprite `Tables/table_wood.png`.
- **Prueba existente:** `Assets/_Projet/Scripts/Core/Editor/DiningLayoutPlanEditModeTests.cs` (`Tables_MatchOwnerDecisionFourTableLayout`, `Tables_UseHumbleStarterFurniture_AndFourChairs`, `AsciiMap_ShowsFourTablesSixteenChairsAndClearDoorways`).
- **Acción:** no se agregó prueba (ya existe).

### (6) El horno a leña station_horno no se puede comprar antes de desbloquear exp_crops
- **Estado:** CUMPLE (la implementación también bloquea `station_horno_stone`, consistente con la misma familia de horno a leña).
- **Evidencia:**
  - `Assets/_Projet/Scripts/Building/BuildManager.cs:449-455` `CanPurchaseFurniture` devuelve `cropsUnlocked || (id != "station_horno" && id != "station_horno_stone")`, donde `cropsUnlocked` depende de `ExpansionManager.IsExpansionUnlocked("exp_crops")`.
  - `Assets/_Projet/Scripts/Building/BuildManager.cs:460-463,922` bloquea compra/colocación cuando no se puede comprar.
  - `Assets/_Projet/Scripts/UI/BuildUI.cs:341` el UI sólo habilita compra si `CanPurchaseFurniture` o hay pendiente ya colocado.
- **Prueba existente:** `Assets/_Projet/Scripts/Core/Editor/QaExpansionesEditModeTests.cs` (`WoodFiredOven_UnlocksOnlyWithExpCrops`).
- **Acción:** no se agregó prueba (ya existe).

### (7) Los precios de expansión están entre 220.000 y 550.000
- **Estado:** **NO CUMPLE (hallazgo alto).**
- **Evidencia:**
  - `Assets/_Projet/Scripts/Economy/ChileEconomyPrices.cs:127-130` define `ExpansionPrices`:
    - `exp_crafting = 220300` (OK)
    - `exp_crops = 300000` (OK)
    - `exp_kitchen = 476300` (OK)
    - `exp_market = 551600` (**FUERA DE RANGO**, > 550.000)
    - `exp_terrace = 359100` (OK)
  - El parser `Map` (líneas 132-142) separa por `;`, salto de línea y retorno; por eso la falta de `;` entre `exp_kitchen` y `exp_market` no rompe el parseo. El incumplimiento real es el valor de `exp_market`.
  - `Assets/_Projet/Scripts/Economy/ChileEconomyPrices.cs:378-382` aplica estos precios a `ExpansionSO` cargados.
- **Prueba existente:** no había prueba que validara el rango 220.000-550.000 para todas las expansiones configuradas.
- **Acción:** se agregó prueba EditMode que codifica la decisión del dueño (quedará en rojo mientras exista el valor fuera de rango): `Assets/_Projet/Scripts/Core/Editor/OwnerDecisionsQaEditModeTests.cs`.

## Hallazgos altos
1. **[ALTO] Precio de expansión fuera del rango aprobado por el dueño.** `exp_market` cuesta `551600` CLP en `ChileEconomyPrices.ExpansionPrices` (`Assets/_Projet/Scripts/Economy/ChileEconomyPrices.cs:129`), superior al máximo decidido de `550000`. No se cambió código por instrucción ("si alguna NO se cumple, no la cambies"); se reporta y se dejó prueba guardarraíl.

## Archivos tocados
- `Assets/_Projet/Scripts/Core/Editor/OwnerDecisionsQaEditModeTests.cs` (nuevo, test EditMode para decisión 7).
- `Reports/L4_12/AGY/QA_DECISIONES_DUENO.md` (este informe).

## Nota de verificación
- No se ejecutó Unity/EditMode tests (prohibido por la tarea). La prueba nueva está diseñada para ejecutarse en EditMode por Claude/Unity.
