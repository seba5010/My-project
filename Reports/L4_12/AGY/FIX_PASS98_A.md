# FIX_PASS98_A — Diagnóstico y Corrección de 8 Fallas EditMode (Pass 98)

Fecha: 2026-12-22
Agente: Antigravity (Gemini Hydrogen Medium)
Fuente de fallas: `Reports/L4_12/pass98/FALLAS.txt`

---

## Resumen

De las 8 fallas asignadas de la pasada 98:
- **1 bug real de producción** (`BuildUI.SetupCategoryTabs` asignaba `tabsContainer = tabsGO.transform` antes de `AddComponent<RectTransform>()`, dejando `tabsContainer` apuntando al `Transform` destruido al reemplazarse por `RectTransform`).
- **7 supuestos de pruebas EditMode** (ciclo de vida `Awake` que no corre automáticamente en EditMode, comportamiento de `GetComponentsInChildren<Graphic>(false)` sobre un root inactivo, instancia `SaveManager` residual de pruebas previas en la misma sesión, flujo de `PauseMenuUI.SaveAndReturnToMenu` cuando la escena destino no está disponible, y `LogAssert.Expect` faltante para un `Debug.LogError` esperado).

---

## Detalle por falla

### 1. `QaAtrasAndroidEditModeTests.EscapeRouter_DialogOpen_BlocksLowerPrioritiesUntilDialogConsumes`
- **Clasificación**: Supuesto EditMode (`Awake()` no corre automáticamente al llamar `AddComponent<DaySummaryUI>()`).
- **Causa**: `DaySummaryUI.Instance` se asigna en `DaySummaryUI.Awake()` (`Assets/_Projet/Scripts/UI/DaySummaryUI.cs:68-70`). En EditMode quedaba `null`, por lo que `EscapeRouter.IsAnyDialogOpen()` devolvía `false`.
- **Arreglo**: En `Assets/_Projet/Scripts/Core/Editor/QaAtrasAndroidEditModeTests.cs`, se invoca `Awake` por reflexión sobre `DaySummaryUI` tras `AddComponent<DaySummaryUI>()` y se limpia `DaySummaryUI.Instance` en `TearDown()`.

### 2. `QaAtrasAndroidEditModeTests.EscapeRouter_InventoryOpen_BlocksPauseAndWorldPriorities`
- **Clasificación**: Supuesto EditMode (`Awake()` no corre automáticamente al llamar `AddComponent<InventoryUI>()`).
- **Causa**: `InventoryUI._instance` se asigna en `InventoryUI.Awake()` (`Assets/_Projet/Scripts/UI/InventoryUI.cs:48-50`). En EditMode quedaba `null` y `UIInputFocusGuard.IsModalBlockingWorld` leía `_instance == null`, devolviendo `false`.
- **Arreglo**: En `Assets/_Projet/Scripts/Core/Editor/QaAtrasAndroidEditModeTests.cs`, se invoca `Awake` por reflexión sobre `InventoryUI` tras `AddComponent<InventoryUI>()` y se limpia `InventoryUI._instance` en `TearDown()`.

### 3. `QaCatalogoConstruirEditModeTests.CategoryTabs_RectMask2D_CloseButtonLastSibling_AndMobileLayouts`
- **Clasificación**: **Bug real de producción** en `BuildUI.cs`.
- **Causa**: En `Assets/_Projet/Scripts/UI/BuildUI.cs:148-152` (`SetupCategoryTabs()`), se creaba `new GameObject("CategoryTabs")`, se guardaba `tabsContainer = tabsGO.transform;` y luego se llamaba `tabsGO.AddComponent<RectTransform>()`. En Unity, agregar `RectTransform` a un `GameObject` destruye el `Transform` previo, dejando `tabsContainer` como referencia destruida (`MissingReferenceException` al leer `buildUI.tabsContainer.childCount`).
- **Arreglo**: En `Assets/_Projet/Scripts/UI/BuildUI.cs:148-152`, se crea `new GameObject("CategoryTabs", typeof(RectTransform))` directamente y se obtiene `tabsGO.GetComponent<RectTransform>()`, manteniendo intacta la referencia `tabsContainer`.

### 4. `QaCatalogoConstruirEditModeTests.SelectingFurnitureToPlace_CollapsesCatalogOverlay_SoPlacementZoneIsNotBlocked`
- **Clasificación**: Supuesto EditMode (`Awake()` no corre automáticamente en `BuildManager`).
- **Causa**: `BuildManager.Instance` se asigna en `BuildManager.Awake()` (`Assets/_Projet/Scripts/Building/BuildManager.cs:112-121`). En EditMode `BuildManager.Instance` era `null`, por lo que `BuildUI.SyncCatalogPlacementCollapse()` evaluaba `bm == null` y no colapsaba el catálogo.
- **Arreglo**: En `Assets/_Projet/Scripts/Core/Editor/QaCatalogoConstruirEditModeTests.cs`, se invoca `BuildManager.Awake()` por reflexión al crear `BuildManager` y se limpia `BuildManager.Instance` en `TearDown()`.

### 5. `QaDialogosFlotantesEditModeTests.HelperIntroDialog_PresentationMin16Pt_TouchButtons_NoWhitePortrait_AndCloseCleansRaycasts`
- **Clasificación**: Supuesto EditMode sobre `GetComponentsInChildren<Graphic>(false)`.
- **Causa**: En `HelperIntroDialogUI.CreateFallbackModal()`, el componente `HelperIntroDialogUI` reside en el mismo `GameObject` que `modalRoot` y su `Image` de fondo. Al llamar `RejectStrangerOffer()` -> `HideTransient()`, `modalRoot.SetActive(false)` desactiva todo el objeto (`activeInHierarchy == false`), pero `dialog.GetComponentsInChildren<Graphic>(false)` aún devuelve el `Graphic` del objeto raíz.
- **Arreglo**: En `Assets/_Projet/Scripts/Core/Editor/QaDialogosFlotantesEditModeTests.cs`, la aserción verifica `activeGraphics[i].gameObject.activeInHierarchy && activeGraphics[i].raycastTarget` es `false`, comprobando que ningún gráfico activo en jerarquía mantenga `raycastTarget = true`.

### 6. `QaTransicionesEditModeTests.MainMenuController_Start_ResetsTimeScale_MenuPaused_AndDoesNotDuplicateSaveManager`
- **Clasificación**: Supuesto de aislamiento entre pruebas en una misma sesión EditMode.
- **Causa**: `MainMenuController.Start()` (`Assets/_Projet/Scripts/UI/MainMenuController.cs:67-71`) verifica `if (SaveManager.Instance == null)` antes de crear uno nuevo; con `_instance = existingSave` no duplica `SaveManager`. Sin embargo, la prueba contaba el total global `FindObjectsByType<SaveManager>(FindObjectsInactive.Include).Length == 1`, fallando (`2`) si otra prueba previa en la corrida dejó un `SaveManager` en escena.
- **Arreglo**: En `Assets/_Projet/Scripts/Core/Editor/QaTransicionesEditModeTests.cs`, se registra `saveCountBeforeStart` tras crear `existingSave` y se verifica tanto `Assert.AreSame(existingSave, SaveManager.Instance)` como que la cantidad total de `SaveManager` no se incremente tras `MainMenuController.Start()`.

### 7. `QaTransicionesEditModeTests.PauseMenuUI_SaveAndReturnToMenu_ResetsTimeScale_SavesAndHandlesMissingMenu`
- **Clasificación**: Supuesto de prueba respecto al flujo de error de `PauseMenuUI.SaveAndReturnToMenu()`.
- **Causa**: En `Assets/_Projet/Scripts/UI/PauseMenuUI.cs:909-918`, cuando `SceneAvailability.CanLoad("01_MainMenu")` es `false`, el juego guarda, libera el flag `isReturningToMenu`, reactiva `saveMenuButton`, actualiza el subtítulo de error y retorna manteniendo la pausa abierta (`IsPaused == true`) para no despausar el mundo detrás del modal aún visible. La prueba asumía que `IsPaused`, `Time.timeScale` y `AudioManager.MenuPaused` se limpiaban en ese mismo retorno fallido sin salir del menú de pausa.
- **Arreglo**: En `Assets/_Projet/Scripts/Core/Editor/QaTransicionesEditModeTests.cs`, se valida que al fallar `01_MainMenu` se libera `isReturningToMenu` manteniendo la pausa activa, y luego se invoca `Resume()` para comprobar que al salir de la pausa `PauseMenuUI.IsPaused == false`, `Time.timeScale == 1f` y `AudioManager.MenuPaused == false`.

### 8. `QaPrologoUiEditModeTests.MissingSprites_DisableImagesWithoutWhitePlaceholder_AndKeepFlowUsable`
- **Clasificación**: Supuesto de prueba (`Debug.LogError` esperado sin `LogAssert.Expect`).
- **Causa**: La prueba asigna intencionalmente un personaje sin preview Normal (`no_preview`) y llama `controller.ShowStep(2)`, lo que dispara `Debug.LogError("[PrologueController] El personaje 'no_preview' no tiene preview Normal visible.")` en `Assets/_Projet/Scripts/UI/PrologueController.cs:809`.
- **Arreglo**: En `Assets/_Projet/Scripts/Core/Editor/QaPrologoUiEditModeTests.cs`, se agrega `UnityEngine.TestTools.LogAssert.Expect(LogType.Error, "[PrologueController] El personaje 'no_preview' no tiene preview Normal visible.");` inmediatamente antes de `controller.ShowStep(2);`.

---

## Verificación

- Unity EditMode/PlayMode: **NOT_RUN** (prohibición de ejecutar Unity en esta sesión).
- Chequeo estático en los 6 archivos `.cs` editados: balance de llaves `{}` (`diff = 0`), `0` ocurrencias de `GetInstanceID`, `0` usos de `[Ignore]`.
