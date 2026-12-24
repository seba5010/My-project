# FIX_PASS125B_AGY

Corrección de las 5 fallas asignadas de la pasada Unity 125b (`Reports/L4_12/pass125b/fallas_detalle.txt`), sin ejecutar Unity y sin modificar `QuestSO.cs`, `SaveData.cs` ni fórmulas de economía.

## Resumen de Diagnóstico y Correcciones

### 1) `PanelPersonalEditModeTests` (x4 fallas en `SetUp`/`TearDown` y `Coexistence_BlockedByPauseBuildPhoneKitchen_AndClosesSiblingHudPanels`)
- **Ubicación del error**: Prueba (`Assets/_Projet/Scripts/Core/Editor/PanelPersonalEditModeTests.cs`).
- **Causa raíz**: En `Assets/_Projet/Scripts/UI/PauseMenuUI.cs`, `IsPaused` es una propiedad calculada (`public static bool IsPaused => instance != null && instance.isPaused;`), no una auto-propiedad con `<IsPaused>k__BackingField`. La prueba llamaba a `SetStaticPropertyBacking(typeof(PauseMenuUI), "IsPaused", ...)` y fallaba al no existir dicho backing field.
- **Corrección mínima**: Se agregaron `SetPauseState(bool)` y `RestorePauseState(PauseMenuUI, bool)` en `PanelPersonalEditModeTests.cs` usando reflexión (`BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public` y `BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public`) para soportar `<IsPaused>k__BackingField`, propiedad escribible o el par real `PauseMenuUI.instance` + `isPaused` (creando una instancia temporal controlada cuando se requiere `IsPaused == true` y restaurando en `TearDown`).

### 2) `PizarraComandasEditModeTests.T3_ClosedBoard_DoesNotBlockHud_AndCloseWorksByButtonDimmerAndEscapeRouter`
- **Ubicación del error**: Código de producción (`Assets/_Projet/Scripts/UI/OrderBoardUI.cs`).
- **Bug real**: En `OrderBoardUI.Close()`, la primera línea era `if (!_isOpen) return;`. Cuando la pizarra se construye/cablea programáticamente después de `AddComponent<OrderBoardUI>()` (donde `Awake()` ya se ejecutó antes de asignar `panelRoot`, `backdropRoot` y `panelCanvasGroup`), o cuando se invoca `Close()` de forma defensiva estando `_isOpen == false`, el método retornaba sin aplicar el estado visual cerrado. Esto dejaba `panelCanvasGroup.blocksRaycasts` en su valor por defecto (`true`) bloqueando el HUD.
- **Corrección mínima**: En `OrderBoardUI.Close()`, cuando `!_isOpen`, ahora se invoca `ApplyClosedVisualState()` antes de retornar, garantizando que `panelRoot`, `backdropRoot`, `workersPanelRoot`, `panelCanvasGroup.blocksRaycasts` y `GraphicRaycaster` queden desactivados.

### 3) `RecetasMaestriaEditModeTests` (`T3` y `T4`)
- **Ubicación del error**: Prueba (`Assets/_Projet/Scripts/Core/Editor/RecetasMaestriaEditModeTests.cs`).
- **Causa raíz T3 (`T3_ClientMenu_HidesApplianceRecipesWithoutAppliance_AndShowsWhenPlaced`)**: La prueba dependía de `Resources.LoadAll<CraftingRecipeSO>("CraftingRecipes")` sin aislar `CraftingManager` en `ResetStaticSingletons()` ni proveer un `CraftingManager` controlado con la receta de cafetera para el `RecipeSO` sintético `rCafe`, y agregaba un `GridObject` redundante junto a `CraftingStation` (que ya hereda de `GridObject`).
- **Corrección mínima T3**: Se resetea `CraftingManager` en `ResetStaticSingletons()` y en `T3` se crea un `CraftingManager` local con una `CraftingRecipeSO` para `rCafe` (`CraftingStationType.Cafetera`), usando directamente `ApplianceWorkstation.Ensure(craftStation)`.
- **Causa raíz T4 (`T4_VendorRecipePurchase_UnlocksWithoutRecipeManagerAndBlocksDoubleCharge`)**: `EconomyManager` inicializa su campo `coins` con el capital inicial del juego (`250000`), y `T4` llamaba `economy.AddCoins(500, CoinSource.Otro)` sin cargar el mock de guardado (`economy.LoadFromSaveData(saveMgr.CurrentSave)`), resultando en `250500 - 100 = 250400`.
- **Corrección mínima T4**: Se reemplazó `economy.AddCoins(500, CoinSource.Otro)` por `economy.LoadFromSaveData(saveMgr.CurrentSave)` para inicializar `economy.Coins` desde `CreateMockSave(coins: 500, level: 5)` sin alterar el capital inicial del juego.

### 4) `CocinaUiEditModeTests.PhoneOpening_ClosesCookStationUI`
- **Ubicación del error**: Prueba (`Assets/_Projet/Scripts/Core/Editor/CocinaUiEditModeTests.cs`).
- **Causa raíz**: `PhoneOpening_ClosesCookStationUI` pasaba `typeof(PhoneUIController)` al constructor de `EditModeStaticScope`, el cual busca un campo estático `<Instance>k__BackingField`, `_instance`, `instance` o `Instance`. En `PhoneUIController.cs`, la propiedad `Instance` respalda en el campo estático privado `active`, lanzando `MissingFieldException`.
- **Corrección mínima**: En `PhoneOpening_ClosesCookStationUI`, se usa `new EditModeStaticScope()` (aislando `GameEvents`) y se guarda/restaura el campo estático `PhoneUIController.active` mediante reflexión en un bloque `try/finally`.

### 5) `CharacterAndRestaurantVisualRegressionTests.PrologueSelector_RendersEverySelectableCharacterPreview`
- **Ubicación del error**: Prueba (`Assets/_Projet/Scripts/Core/Editor/CharacterAndRestaurantVisualRegressionTests.cs`).
- **Causa raíz**: La prueba comparaba `availableCharacters.Count` contra `CharacterExtendedAnimationImporter.CharacterIds.Length` (34), pero `PrologueController.LoadAvailableCharacters()` excluye intencionalmente `"juan"` en partidas nuevas (dejando 33 personajes seleccionables).
- **Corrección mínima**: Se derivó la cantidad esperada dinámicamente desde `VillaDelChef.Characters.CharacterCatalog.GetIds(VillaDelChef.Characters.CharacterFilter.Player)` excluyendo `"juan"`, sin usar literales fijos ni modificar el carrusel.
