# Fix Pruebas Fragiles 2 — L4_12 AGY

Alcance: hallazgos **C** (estado estático/singletons/CityAccessConfig no restaurados en TearDown) y **E** (objetos creados sin destruir o destruidos dos veces) de **riesgo medio** en archivos de `Assets/_Projet/Scripts/Core/Editor/` listados en `Reports/L4_12/AGY/AUDIT_PRUEBAS_FRAGILES.md`, excluyendo los archivos indicados por la tarea y los 9 ya corregidos.

Restricciones respetadas: no se ejecutó Unity; no se usó git; no se borraron archivos; no se tocaron arte/escenas/QuestSO/SaveData/fórmulas; no se cambió lo que verifican las pruebas ni sus valores esperados; no se borraron pruebas ni se marcaron Ignore; no se tocó código de juego. Solo se editaron archivos de prueba listados abajo.

## Corregido

### 1) `Assets/_Projet/Scripts/Core/Editor/AndroidSoloRestauranteEditModeTests.cs` (C medio)
- **Hallazgo auditado:** C — singleton/estado estático mutado sin restauración en TearDown (riesgo medio, grupo 1/2/5/6).
- **Verificación en código:** el test ya restauraba `SceneAvailability.CanLoadForTests` (`LoadProbe`), pero no respaldaba/restauraba estado estático de `ShopTransitionManager` (`IsTransitioning`, `PendingInteriorEntry`, `_hasReturnPosition`, `_returnSceneName`, `_returnPosition`). Los casos que consultan/ejecutan `ExitRestaurantToVicuna`/`EnterShop` dependen de ese estado estático y podían contaminarse entre tests.
- **Cambio mínimo (líneas 15-62 del archivo actualizado):**
  - Se agregaron campos de respaldo por reflexión (`IsTransitioningProp`, `PendingEntryProp`, `HasReturnField`, `ReturnSceneField`, `ReturnPosField`) y variables `previous*`.
  - `SetUp` guarda los valores previos de esos miembros estáticos antes de instalar el probe.
  - `TearDown` restaura `LoadProbe` y todos los campos/propiedades estáticas respaldadas (`SetValue` por respaldo; propiedades con null-check defensivo).
- **No se cambió:** ningún `Assert`, valor esperado, flujo de prueba ni firma.

### 2) `Assets/_Projet/Scripts/Core/Editor/UatP0RegressionTests.cs` (C medio)
- **Hallazgo auditado:** `UatP0RegressionTests.cs:1201` — C — `ChileEconomyPrices.ApplyToLoadedResources()` muta ScriptableObjects globalmente (riesgo medio).
- **Verificación en código:** `Economy_FurnitureAndEquipmentPrices_ScaledProportionallyAcrossTiers_VDC_UAT_042` (líneas ~1197-1241) cargaba SOs de `Resources/Furniture/`, llamaba `ChileEconomyPrices.ApplyToLoadedResources()` y verificaba costos/precios; no restauraba `cost`/`sellPrice` mutados en memoria de EditMode.
- **Cambio mínimo (líneas 1196-1272 del archivo actualizado):**
  - Se capturan `cost` y `sellPrice` originales de `chair_wood`, `table_wood`, `crop_plot`, `station_batidora`, `stove_01`, `station_horno_industrial` antes de aplicar precios.
  - Se envolvió la aplicación + aserciones en `try/finally`.
  - `finally` restaura `cost` y `sellPrice` originales con chequeo de null por SO.
- **No se cambió:** ninguna aserción, valor esperado, nombre de test, carga de recursos ni llamada a `ChileEconomyPrices.ApplyToLoadedResources()`.

## Verificados como falso positivo / ya cubiertos (sin cambio)

- `Assets/_Projet/Scripts/Core/Editor/CiudadBloqueadaEditModeTests.cs` (C medio reportado): `SetUp`/`TearDown` ya respaldan y restauran `SceneAvailability.CanLoadForTests`, `ShopTransitionManager.PendingInteriorEntry`, `_hasReturnPosition`, `_returnSceneName`, PlayerPrefs (`VDC_ShopHasReturn` y coordenadas), limpian `CityAccessConfig` con `ClearOverrideForTests()` y destruyen objetos creados (`SaveManager` host y `CityAccessConfig`). No se observó fuga C pendiente de riesgo medio.
- `Assets/_Projet/Scripts/Core/Editor/RecipeMasteryUnlockSyncEditModeTests.cs` (C medio reportado): `SetUp`/`TearDown` ya respaldan/restauran singletons estáticos (`SaveManager._instance`, `RecipeManager._instance`, `RecipeMasteryManager._instance`) y la lista estática `CookingStation.allActiveStations`; además destruye todos los `Object` creados. No se observó fuga C pendiente de riesgo medio.
- `Assets/_Projet/Scripts/Core/Editor/RutasClientes2EditModeTests.cs` (C medio reportado en línea 205): el test asigna `GridManager.Instance = null` en un caso, pero `TearDown` ya restaura `GridManager.Instance` y `BuildManager.Instance` y destruye todos los GameObjects creados. La línea señalada no deja fuga sin restaurar.

## No tocados por exclusión / fuera de alcance

- Excluidos explícitamente por la tarea: `SaveManagerLifecycleEditModeTests`, `SmokeDiaEditModeTests`, `FixCh06RadioEditModeTests`, `QaTransicionesEditModeTests`, `QaPrologoUiEditModeTests`, `QaGamepadEditModeTests`, `QaTactilEditModeTests`, `MobileAndCameraQualityEditModeTests`, `MobileLayoutEditModeTests`, `MobilePassL403EditModeTests`, `RevMesasSillasEditModeTests`.
- Excluidos por "9 ya corregidos" (según `Reports/L4_12/AGY/FIX_PRUEBAS_FRAGILES.md` y contexto de tarea): `PrologoCargaSeguraEditModeTests`, `EconomiaPrimeraHoraEditModeTests`, `UiCocinaHudFixEditModeTests`, `PlatosMisionPersistenciaEditModeTests`, `RevGruposEditModeTests` (más los otros 4 ya corregidos no nombrados en ese archivo; no se tocaron).
- No corregidos por no ser C/E de riesgo medio: hallazgos H (reflexión), B, D, F, G y C/E marcados como Alto/Crítico/Menor en el audit (ej. `VendorRelationshipAndArcLevelEditModeTests` C Alto; `PendientesB2B7EditModeTests` F/C Alto; `PolishedWorldMultiplayerMapTests` C Crítico/E Menor; `PreservacionLoteFrioEditModeTests` E Crítico; `PrimeraSesionFixEditModeTests` C Menor).
- Observación pendiente (no editada por exclusión "ya corregidos"): `UiCocinaHudFixEditModeTests.cs` aún no restaura `UIInputFocusGuard.kitchenClosedFrame` en TearDown (C medio reportado por audit), pero el archivo figura entre los 5 corregidos previamente; se deja para el dueño de ese lote para evitar conflicto paralelo.

## Búsqueda de firmas/usos (requisito)

- No se cambiaron firmas de métodos. No se realizó reemplazo de firmas en código de juego. La verificación se hizo por inspección directa de los tests y de los símbolos estáticos usados (`ShopTransitionManager.*`, `SceneAvailability.CanLoadForTests`, `ChileEconomyPrices.ApplyToLoadedResources`).
