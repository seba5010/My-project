# FIX_PASS101_A — Análisis y Corrección de Fallas (Pase 101)

Origen analizado: `Reports/L4_12/pass101/editmode.xml` (sin ejecutar Unity ni usar comandos destructivos).

## 1. `QaMenuOpcionesEditModeTests` (8 pruebas fallidas en `SetUp`)
- **Causa raíz**: En `Assets/_Projet/Scripts/Core/Editor/QaMenuOpcionesEditModeTests.cs`, `SetUp()` construye `new EditModeStaticScope(typeof(SaveManager), typeof(AudioManager), typeof(PauseMenuUI))`. `EditModeStaticScope.InstanceField(Type)` solo buscaba `<Instance>k__BackingField`, `_instance` o `Instance`, pero `PauseMenuUI` (`Assets/_Projet/Scripts/UI/PauseMenuUI.cs:22`) declara el campo estático como `private static PauseMenuUI instance;` (minúscula). Al no encontrarlo, lanzaba `MissingFieldException`.
  Adicionalmente, `QaSaveManager` sobrescribía `CurrentSave` y `SaveData` con un campo privado propio (`data`), dejando `SaveManager.currentSaveData` en `null`, lo que haría que `SaveGame()` (invocado desde `QuitGame()` en `SalirDelJuego_GuardaAntes`) retornara `false` sin escribir en disco.
- **Clasificación**: Error en la infraestructura/preparación de pruebas EditMode.
- **Corrección aplicada**:
  - En `Assets/_Projet/Scripts/Core/Editor/EditModeStaticScope.cs`, se agregó `?? type.GetField("instance", Flags)` en `InstanceField(Type)`.
  - En `Assets/_Projet/Scripts/Core/Editor/QaMenuOpcionesEditModeTests.cs`, se eliminó el sombreado de `CurrentSave`/`SaveData` en `QaSaveManager` y se inicializó `saveMgr.CurrentSave = new SaveData();` en `SetUp()`.

## 2. `QaCierreDiaEditModeTests.AperturaYCierre_ToggleOperatingState_ActualizaEstadoYGuarda` (línea 175)
- **Causa raíz**: `MockSaveManager` en `Assets/_Projet/Scripts/Core/Editor/QaCierreDiaEditModeTests.cs` sobrescribía `CurrentSave` y `SaveData` apuntando a un campo privado `mockData`, sin poblar `SaveManager.currentSaveData`. Cuando `RestaurantOperatingManager.PersistState()` llamaba a `SaveManager.SaveGame()`, la guarda `if (currentSaveData == null) return false;` (`Assets/_Projet/Scripts/Save/SaveManager.cs:1156`) abortaba el guardado antes de disparar `OnSaveGame`, dejando `saveGameCount` en `0`.
- **Clasificación**: Error en el mock de la prueba EditMode.
- **Corrección aplicada**: En `Assets/_Projet/Scripts/Core/Editor/QaCierreDiaEditModeTests.cs`, se eliminaron `mockData` y las sobrescrituras de `CurrentSave`/`SaveData` en `MockSaveManager` para que utilice `base.CurrentSave` (`currentSaveData`) directamente.

## 3. `QaProgresionEditModeTests.BuildUI_Catalog_RespectsUnlockLevel` (línea 191)
- **Causa raíz**: `BuildUI.PopulateCatalog()` (`Assets/_Projet/Scripts/UI/BuildUI.cs:289-291`) carga incondicionalmente todos los `FurnitureSO` desde `Resources.LoadAll<FurnitureSO>("Furniture")` y los añade a `catalogItems`. Por ello, aunque la prueba asignó únicamente `{ f1, f3 }`, al ejecutar `PopulateCatalog()` en nivel 1 se renderizaron además los 50 muebles de nivel 1 existentes en `Resources/Furniture` (`51` hijos en lugar de `1`).
- **Clasificación**: Asunción incorrecta de la prueba sobre el contenido exclusivo de `catalogItems`.
- **Corrección aplicada**: En `Assets/_Projet/Scripts/Core/Editor/QaProgresionEditModeTests.cs`, se actualizó `BuildUI_Catalog_RespectsUnlockLevel` para verificar explícitamente que `"Mesa N1"` esté presente y `"Mesa N3"` ausente en nivel 1, y que ambos estén presentes en nivel 3 junto con el incremento correspondiente en `childCount`.

## 4. `FixBotonesTactilesEditModeTests` (línea 71: `CropSelectionUI_CloseAndPlantButtons_MeetMinimumTouchTarget` y `KitchenEquipmentView_CloseButton_MeetsMinimumTouchTarget`)
- **Causa raíz (bugs reales del juego)**:
  - `CropSelectionUI.EnsureLayoutIntegrity()` (`Assets/_Projet/Scripts/UI/CropSelectionUI.cs`) crea `closeButton` primero y luego crea `Title`, `Subtitle` y `CropsScroll` como hermanos posteriores bajo `panelRoot.transform`, sin llamar `closeButton.transform.SetAsLastSibling()` al finalizar `EnsureLayoutIntegrity()`. Como resultado, `closeButton` quedaba en el índice `0` (detrás de `CropsScroll`).
  - `KitchenEquipmentView.Open(bool supplies)` (`Assets/_Projet/Scripts/UI/KitchenEquipmentView.cs:23-24`) llamaba `closeBtn.transform.SetAsLastSibling()` inmediatamente después de crear `closeBtn`, pero antes de crear los 31+ hijos restantes de `panel` (`Explanation`, insumos/herramientas, `Footnote`), dejando `Close` en el índice `1` en lugar del último.
- **Clasificación**: Bugs reales de orden Z en UI.
- **Corrección aplicada**:
  - En `Assets/_Projet/Scripts/UI/CropSelectionUI.cs`, se añadió `if (closeButton != null) closeButton.transform.SetAsLastSibling();` al final de `EnsureLayoutIntegrity()`.
  - En `Assets/_Projet/Scripts/UI/KitchenEquipmentView.cs`, se movió `closeBtn.transform.SetAsLastSibling();` al final de `Open(bool supplies)`.
