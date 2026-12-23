# AUDIT_PRUEBAS_LENTAS — Informe de pruebas lentas (EditMode)

**Generado por:** proceso automático de auditoría (solo lectura)  
**Estado:** Informe únicamente. No se modifica ningún archivo del proyecto (inmutable).  
**Archivos fuente:**  
- XML de resultados: `Reports/L4_12/pass108/editmode.xml`  
- Clases de prueba: `Assets/_Projet/Scripts/Core/Editor/`

---

## 1. Resumen de la suite

| Métrica | Valor |
|---------|-------|
| Total de test-cases | 2308 |
| Pasados | 2291 |
| Fallidos | 9 |
| Omitidos | 8 |
| Duración total de la suite | **153.0112 s** |
| Suma de los Top 25 más lentos | **87.5367 s** (~57.2 % de la suite) |

> **Nota:** Todos los tiempos se expresan en segundos con separador decimal punto (`.`), como exige el estándar de este informe.

---

## 2. Top 25 — Pruebas EditMode más lentas (completo)

| Rank | Duración (s) | Clase | Método | Archivo de prueba |
|------:|-----------:|-------|--------|-------------------|
| 01 | 11.3048 | `VillaDelChef.Core.Editor.CharacterAndRestaurantVisualRegressionTests` | `EverySelectableCharacter_HasVisibleNormalPreviewAndWorldAnimation` | `CharacterAndRestaurantVisualRegressionTests.cs` |
| 02 | 6.3951 | `VillaDelChef.EditorTests.QaAyudanteContratacionEditModeTests` | `ChangeHelperFromStaffMenu_ReplacesWorker_AndReturnsPreviousFriendToPool` | `QaAyudanteContratacionEditModeTests.cs` |
| 03 | 5.8883 | `VillaDelChef.EditorTests.PlazaV3AndSectorsEditModeTests` | `SectorsV1_AndPlazaV3_HaveInteriorCollisions_GroundCoverage_NoMagenta_AndWalkableRoutes` | `PlazaV3AndSectorsEditModeTests.cs` |
| 04 | 5.3952 | `VillaDelChef.EditorTests.PolishedWorldMultiplayerMapTests` | `RestaurantScene_Storefronts_Props_Stations_And_CityWorld_AreAligned` | `PolishedWorldMultiplayerMapTests.cs` |
| 05 | 4.2885 | `VillaDelChef.EditorTests.SmokeDiaEditModeTests` | `DosClientesPaganYElCierreMuestraLasVentas` | `SmokeDiaEditModeTests.cs` |
| 06 | 4.1640 | `VillaDelChef.EditorTools.SceneCycleAuditD20EditModeTests` | `D20_01_SaveManager_NonRestaurantScenes_PreserveRestaurantSaveCollections` | `SceneCycleAuditD20EditModeTests.cs` |
| 07 | 3.9991 | `VillaDelChef.EditorTests.PlazaCompositionBuilderEditModeTests` | `RestaurantScene_PV3_LandmarksVisible_ContinuousGroundCoverage_AndNoMagentaMaterials` | `PlazaCompositionBuilderEditModeTests.cs` |
| 08 | 3.9142 | `VillaDelChef.EditorTests.SceneSplitR1EditModeTests` | `VicunaScene_ContainsRestaurantFacadeWithSolidR21ColliderAndDoorTrigger` | `SceneSplitR1EditModeTests.cs` |
| 09 | 3.6070 | `VillaDelChef.EditorTests.CharacterExtendedAnimationEditModeTests` | `AllExtendedSets_Expose64FramesAnd16FourFrameClips` | `CharacterExtendedAnimationEditModeTests.cs` |
| 10 | 3.3185 | `VillaDelChef.EditorTests.StorefrontScheduleAndColliderEditModeTests` | `RestaurantScene_Storefronts_ArePositionedAtY21_WithFullSolidCollider` | `StorefrontScheduleAndColliderEditModeTests.cs` |
| 11 | 3.0595 | `StorefrontScheduleAndColliderEditModeTests` | `RestaurantScene_Storefronts_ArePositionedInAuthoredPlaza_WithFullSolidCollider` | `StorefrontScheduleAndColliderEditModeTests.cs` |
| 12 | 2.8896 | `VicunaCity2026EditModeTests` | `Afueras1_CoberturaYRespetoDeVias` | `VicunaCity2026EditModeTests.cs` |
| 13 | 2.8214 | `MainMenuAmbientDebugTests` | `Menu_SoleCalibrationMatchesSourceIncludingPendingSheets` | `MainMenuAmbientDebugTests.cs` |
| 14 | 2.5301 | `PhoneCheckoutTransactionEditModeTests` | `T8_PhoneNavigation_BackPreservesCartAndClosesFromHome` | `PhoneCheckoutTransactionEditModeTests.cs` |
| 15 | 2.4003 | `VicunaCity2026EditModeTests` | `RestaurantFrontage_FacesPlazaWithProviders_NoOldHuertoRemnants_AndPlaza60x50HasNoAsphalt` | `VicunaCity2026EditModeTests.cs` |
| 16 | 2.3738 | `VicunaCity2026EditModeTests` | `Manzanas5_PlazoletasAccesiblesDesdeSuVereda` | `VicunaCity2026EditModeTests.cs` |
| 17 | 2.3161 | `VicunaCity2026EditModeTests` | `PoisInBlocks_NoDuplicateBusinessSignSprites_AndTodoMarkersClean` | `VicunaCity2026EditModeTests.cs` |
| 18 | 2.2774 | `VicunaCity2026EditModeTests` | `Manzanas2_CoberturaPorCuadraYAccesoDesdeGabrielaMistral` | `VicunaCity2026EditModeTests.cs` |
| 19 | 2.2645 | `ProductCardLayoutEditModeTests` | `Build_WrapsName_BetweenIconAndPrice` | `ProductCardLayoutEditModeTests.cs` |
| 20 | 2.2275 | `VicunaCity2026EditModeTests` | `TramaOsm_HasRequiredStreets_AndCityBuilderCreatesStreetSigns` | `VicunaCity2026EditModeTests.cs` |
| 21 | 2.1412 | `VicunaCity2026EditModeTests` | `NoGroundVoids_WalkableConnectivityBfs_AndMobileChunkCulling` | `VicunaCity2026EditModeTests.cs` |
| 22 | 2.0890 | `VicunaCity2026EditModeTests` | `Manzanas5_InteriorConTechosYCopasYTierraLimitada` | `VicunaCity2026EditModeTests.cs` |
| 23 | 1.9996 | `VicunaCity2026EditModeTests` | `Manzanas5_CuatroPatiosConPircasPorCuadra` | `VicunaCity2026EditModeTests.cs` |
| 24 | 1.9438 | `VicunaCity2026EditModeTests` | `Manzanas3_TechosConcentradosEnPocosBloquesPorCuadra` | `VicunaCity2026EditModeTests.cs` |
| 25 | 1.9283 | `VicunaCity2026EditModeTests` | `Manzanas1_FachadasSolidasFueraDeCalzadaYVereda` | `VicunaCity2026EditModeTests.cs` |

**Observación:** Los tests 12–25 pertenecen todos a `VicunaCity2026EditModeTests.cs` y concentran una parte importante del tiempo de la suite, lo que sugiere que esa clase se beneficiaría especialmente de un `OneTimeSetUp` compartido que siembre la ciudad mínima una sola vez.

---

## 3. Top 10 — Motivo de lentitud y arreglo sugerido (sin perder cobertura)

| Rank | Duración (s) | Prueba | Motivo de lentitud (1 línea) | Arreglo sugerido sin perder cobertura |
|------:|-----------:|--------|------------------------------|---------------------------------------|
| 01 | 11.3048 | `EverySelectableCharacter_HasVisibleNormalPreviewAndWorldAnimation` | `Resources.LoadAll<CharacterSO>("Characters")` carga todos los personajes y llama `GetPreviewSprite`/`GetAnimator` por cada uno. | Cachear resultado en `OneTimeSetUp` o cargar solo los subconjuntos necesarios por test. |
| 02 | 6.3951 | `ChangeHelperFromStaffMenu_ReplacesWorker_AndReturnsPreviousFriendToPool` | Abre `StaffMenuUI` (UI), hires/relevo con `InvokePrivate` y reflexión sobre paneles. | Reutilizar `StaffMenuUI` en `OneTimeSetUp`; evitar recrear UI por test. |
| 03 | 5.8883 | `SectorsV1_AndPlazaV3_HaveInteriorCollisions_GroundCoverage_NoMagenta_AndWalkableRoutes` | Construye escena completa: 8 tiendas + PlazaV3 + SectoresV1 desde ~259 filas CSV, recorre grilla cada 4u sobre WorldBounds y todos los renderers. | `OneTimeSetUp` para la escena; reducir paso de grilla o cachear `groundRenderers`. |
| 04 | 5.3952 | `RestaurantScene_Storefronts_Props_Stations_And_CityWorld_AreAligned` | Abre dos escenas completas (restaurante + ciudad) aditivamente y recorre `CollectAllTransforms` de ambas. | `OneTimeSetUp` para ambas escenas; reutilizar transforms en caché. |
| 05 | 4.2885 | `DosClientesPaganYElCierreMuestraLasVentas` | `[MaxTime(59000)]`, simula servicio completo: escena vacía, abre restaurante, añade ~10 managers + `DaySummaryUI`. | Reducir frames de espera (`AdvanceGameMinute` en bucle); usar `OneTimeSetUp` para escena. |
| 06 | 4.1640 | `D20_01_SaveManager_NonRestaurantScenes_PreserveRestaurantSaveCollections` | `EditorSceneManager.OpenScene(..., Single)` sobre `05_Vicuna.unity` o `04_ShopInterior.unity`. | Abrir escena una vez en `OneTimeSetUp`; no reabrir por test. |
| 07 | 3.9991 | `RestaurantScene_PV3_LandmarksVisible_ContinuousGroundCoverage_AndNoMagentaMaterials` | Abre escena del restaurante y recorre todos los root GO con `GetComponentsInChildren<Renderer>(true)` (magenta + cobertura). | `OneTimeSetUp` para escena; cachear renderers. |
| 08 | 3.9142 | `VicunaScene_ContainsRestaurantFacadeWithSolidR21ColliderAndDoorTrigger` | Llama `SplitScenes(mockRestaurantScene, mockCityScene)` y, si existe en disco, abre `05_Vicuna.unity` en modo single. | Mockear escenas o reabrir una sola vez en `OneTimeSetUp`. |
| 09 | 3.6070 | `AllExtendedSets_Expose64FramesAnd16FourFrameClips` | Itera todos `CharacterExtendedAnimationImporter.CharacterIds`, carga cada `.asset` con `AssetDatabase.LoadAssetAtPath` y recorre 16 clips con `AnimationUtility`. | Cachear assets cargados; limitar a subconjunto representativo. |
| 10 | 3.3185 | `RestaurantScene_Storefronts_ArePositionedAtY21_WithFullSolidCollider` | Delega a `RestaurantScene_Storefronts_ArePositionedInAuthoredPlaza_WithFullSolidCollider` (abre escena del restaurante). | Compartir escena abierta en `OneTimeSetUp` entre tests 10 y 11. |

---

## 4. Recomendaciones generales

1. **`OneTimeSetUp` compartido:** La mayoría de los tests lentos abren escenas, cargan assets de `Resources`/`AssetDatabase` o construyen entornos completos dentro de cada `[Test]`. Mover esa construcción a `OneTimeSetUp` (o a un helper compartido entre tests de la misma clase) es el arreglo de mayor impacto y no reduce cobertura, solo evita trabajo repetido.
2. **Cacheo de assets:** Los tests que usan `Resources.LoadAll`, `AssetDatabase.LoadAssetAtPath` o `GetComponentsInChildren<Renderer>(true)` sobre toda la escena deben cachear el resultado en campos estáticos/inicializados una vez.
3. **Clase `VicunaCity2026EditModeTests`:** Concentra 14 de los Top 25 (ranks 12–25). Un `SeedMinimalCityObjects()` reutilizado en `OneTimeSetUp` beneficiaría a todos ellos de golpe.
4. **Tests 10 y 11:** Comparten la misma escena de restaurante (`StorefrontScheduleAndColliderEditModeTests`); abriéndola una sola vez en `OneTimeSetUp` se eliminaría la duplicación de carga.
5. **No tocar coverage:** Ninguna de las sugerencias elimina aserciones; solo reutiliza infraestructura ya construida.

---

## 5. Alcance y notas del informe

- Este documento es **exclusivamente un informe de diagnóstico**. No se ha modificado ningún archivo del proyecto (ni `Assets/`, ni el XML original `Reports/L4_12/pass108/editmode.xml`, ni se ha realizado ningún commit).
- Los tiempos provienen del XML de ejecución `pass108/editmode.xml` y reflejan una única corrida de la suite EditMode; pueden variar entre entornos.
- Los arreglos sugeridos son recomendaciones de refactorización de pruebas; deben validarse ejecutando la suite tras cada cambio para confirmar que no hay regresiones ni pérdida de cobertura.

---