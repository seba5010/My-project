# FIX_PASS97_C — Diagnóstico y Corrección de Fallas (Pasada 97)

- **Fecha**: 2026-12-22
- **Alcance**: 7 fallas asignadas en `Reports/L4_12/pass97/FALLAS.txt`.
- **Ejecución de Unity**: `NOT_RUN` (prohibición explícita en esta sesión; queda pendiente validación en EditMode Test Runner).

---

## Resumen Ejecutivo

Ninguna de las 7 fallas asignadas correspondió a un bug de lógica en el código de juego (`SaveManager.cs`, `BootManager.cs`, `MainMenuController.cs`, `PauseMenuUI.cs` y `PrologueVisualController.cs` quedaron sin cambios). Las 7 fallas se debieron a supuestos o preparación de estado en pruebas EditMode.

---

## Detalle por Falla

### 1. `SaveManagerLifecycleEditModeTests.CorruptPrimary_RestoresBackup_WithoutDeletingFiles`
- **Archivo**: `Assets/_Projet/Scripts/Save/Editor/SaveManagerLifecycleEditModeTests.cs`
- **Tipo**: Prueba con fixture incompleto (no es bug de `SaveManager.cs`).
- **Causa**: `SaveManager.LoadOrCreateData()` sí restauró el respaldo (`RestoredFromBackup == true`), pero el `SaveData` escrito en `backupPath` se construyó sin `economyPriceVersion = 1` (quedó en `0` por defecto). Al cargar el respaldo, `SaveManager.MigrateChileanEconomyIfNeeded()` migró legítimamente `coins` desde `888` al capital inicial CLP (`ChileEconomyPrices.InitialWorkingCapital = 250000`).
- **Arreglo**: Se agregó `economyPriceVersion = 1` al `SaveData` de respaldo en `CorruptPrimary_RestoresBackup_WithoutDeletingFiles` (representando un guardado actual con `CURRENT_SAVE_VERSION`). `SaveManager.cs` se mantuvo intacto para no romper la migración real de respaldos previos a CLP.

### 2. `FixCh06RadioEditModeTests.RadioManagers_StaticInstances_AreIndependentPerType`
- **Archivo**: `Assets/_Projet/Scripts/Core/Editor/FixCh06RadioEditModeTests.cs`
- **Tipo**: Preparación de fixture en Unity Test Runner (`System.Reflection.TargetException : Non-static method requires a target` en prueba y `TearDown`).
- **Causa**: En la pasada 97 (`editmode.xml:3449`), este caso se ejecutó desfasado respecto al resto del fixture con `fixture == null` en `Reflect.InvokeMethod`. Ambos tipos (`VillaDelChef.Narrative.CustomRadioManager` y `VillaDelChef.Phone.CustomRadioManager`) poseen `public static CustomRadioManager Instance`.
- **Arreglo**: Se añadió `[TestFixture]` a `FixCh06RadioEditModeTests` y se declaró `RadioManagers_StaticInstances_AreIndependentPerType()` como `public static void` (sin depender de instancia del fixture).

### 3. `SmokeDiaEditModeTests.DosClientesPaganYElCierreMuestraLasVentas`
- **Archivo**: `Assets/_Projet/Scripts/Core/Editor/SmokeDiaEditModeTests.cs`
- **Tipo**: Supuesto inválido en EditMode sobre `SceneManager.SetActiveScene` (línea 114).
- **Causa**: Tras `EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive)` en EditMode `-batchmode`, `SceneManager.SetActiveScene(sandbox)` devolvió `false` antes de abrir `02_Restaurant.unity`. Ni `sandbox` ni `source` necesitan ser la escena activa porque `RunService` busca estación y mesa en `source.GetRootGameObjects()`.
- **Arreglo**: Se reemplazaron las aserciones de `SetActiveScene` por `Assert.IsTrue(sandbox.IsValid() && sandbox.isLoaded)` y `Assert.IsTrue(source.IsValid() && source.isLoaded)`, moviendo `root` y `canvas` explícitamente a `sandbox` mediante `SceneManager.MoveGameObjectToScene`, y protegiendo la restauración en `finally` con `if (original.IsValid() && original.isLoaded)`.

### 4. `QaTransicionesEditModeTests.MainMenuController_RequestScene_LocksButtonsAndPreventsDoubleLoad`
- **Archivo**: `Assets/_Projet/Scripts/Core/Editor/QaTransicionesEditModeTests.cs`
- **Tipo**: Preparación de prueba en EditMode.
- **Causa**: Con `menu.visualController == null`, `MainMenuController.TransitionAndLoad()` avanzaba de inmediato hasta `SceneManager.LoadSceneAsync("03_Prologue")`, que falla en EditMode, ejecutando la rama `else` de recuperación que limpia `sceneTransitionRunning = false` y reactiva los botones.
- **Arreglo**: Se adjuntó `MainMenuVisualController` con un `transitionOverlay` (`Image`) y `fadeDuration = 0.25f` en `menu.visualController`, de modo que `TransitionAndLoad` ceda en `FadeToBlackRoutine()` antes de intentar `LoadSceneAsync` y mantenga bloqueados los botones y `sceneTransitionRunning == true` en EditMode.

### 5. `QaTransicionesEditModeTests.PauseMenuUI_SaveAndReturnToMenu_ResetsTimeScale_SavesAndHandlesMissingMenu`
- **Archivo**: `Assets/_Projet/Scripts/Core/Editor/QaTransicionesEditModeTests.cs`
- **Tipo**: Preparación de prueba en EditMode.
- **Causa**: La prueba buscaba `LoadOrCreateData` con `PrivateInstance` (cuando es `public`, devolviendo `null`), no asignaba `SaveManager._instance = saveMgr` ni restauraba `SaveManager._applicationQuitting = false` ni activaba `SaveManager.ForceIgnoreBatchModeForTests = true`, por lo que `SaveManager.Instance` era `null` y no se escribía `tempSavePath`.
- **Arreglo**: Se llamó `saveMgr.LoadOrCreateData()` directamente, se asignó `SaveManager._instance = saveMgr`, se activó/restauró `SaveManager.ForceIgnoreBatchModeForTests` y se limpió `_applicationQuitting` en `SetUp`/`TearDown`.

### 6. `QaTransicionesEditModeTests.MainMenuController_Start_ResetsTimeScale_MenuPaused_AndDoesNotDuplicateSaveManager`
- **Archivo**: `Assets/_Projet/Scripts/Core/Editor/QaTransicionesEditModeTests.cs`
- **Tipo**: Contaminación de estado estático entre pruebas.
- **Causa**: `SaveManager._applicationQuitting` podía quedar en `true` desde pruebas previas; cuando `_applicationQuitting == true`, `SaveManager.Instance` devuelve `null` aunque `_instance` esté asignado, provocando que `MainMenuController.Start()` creara un segundo `SaveManager`.
- **Arreglo**: Se restablece `SaveManager._applicationQuitting = false` y `SaveManager._instance = null` en `SetUp()` y `TearDown()` de `QaTransicionesEditModeTests`.

### 7. `QaPrologoUiEditModeTests.MissingSprites_DisableImagesWithoutWhitePlaceholder_AndKeepFlowUsable`
- **Archivo**: `Assets/_Projet/Scripts/Core/Editor/QaPrologoUiEditModeTests.cs`
- **Tipo**: Supuesto incompatible con la regla de negocio de `CharacterSO.HasCompleteOutfit`.
- **Causa**: `CreateCharacter("no_preview", withChefBlack: true, withPreview: false)` deja `blackChefPreview = null`. `CharacterSO.HasCompleteOutfit` exige `AnimatorFor(outfit) != null && PreviewFor(outfit) != null`, por lo que `PrologueController.UpdateOutfitDisplay()` deshabilita intencionalmente `chooseBlackOutfitBtn.interactable` para evitar seleccionar un atuendo incompleto, manteniendo utilizable `backFromOutfitBtn`.
- **Arreglo**: Se actualizó la prueba para verificar en el paso 2 que `characterPreviewImage.enabled == false` y `selectCharacterBtn.interactable == true`, y en el paso 4 que `blackUniformPreviewImage.enabled == false`, `whiteUniformPreviewImage.enabled == false`, `chooseBlackOutfitBtn.interactable == false` y `backFromOutfitBtn.interactable == true`.
