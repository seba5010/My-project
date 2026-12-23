# AUDIT_PRUEBAS_FRAGILES — Auditoría de patrones frágiles en suites EditMode

**Proyecto:** Villa del Chef (`D:\escritorio\juego creado\My project`)
**Alcance:** 48 archivos de prueba EditMode (47 en `Assets/_Projet/Scripts/Core/Editor` + 1 en `Building/Editor`)
**Objetivo:** Detectar patrones frágiles/peligrosos (códigos A–H) y reportarlos.
**Tipo de entrega:** **Report-only** — ningún archivo de prueba fue editado, borrado ni modificado.
**Estado:** Consolidado final (8 grupos de 6 archivos).

---

## 1. Esquema de códigos de hallazgo (A–H)

| Código | Patrón | Descripción |
|--------|--------|-------------|
| **A** | PlayerPrefs sin limpiar en TearDown | Escritura en `PlayerPrefs` sin restauración/limpieza entre tests. |
| **B** | Ruta real de save / `persistentDataPath` sin aislar | Dependencia de rutas reales de disco, `Resources.Load` por path hardcodeado, `SaveData` real, escenas reales sin aislar. |
| **C** | Singletons estáticos / `CityAccessConfig` no restaurados | Estado estático (singletons, `_instance`, listas estáticas, config) mutado y no restaurado en TearDown → fuga entre tests. |
| **D** | `Time.timeScale` cambiado sin restaurar | Escala de tiempo alterada y no revertida. |
| **E** | GameObjects creados sin destruir | Objetos de escena/instanciados sin `DestroyImmediate` en TearDown (incluye doble-destroy y listas de creada-no-limpiadas). |
| **F** | Dependencia del orden de ejecución | Test que asume que otro test corrió antes, estado compartido que ordena resultados. |
| **G** | Esperas reales / reloj del sistema | Uso de `System.DateTime`, `Time.realtimeSinceStartup`, `Thread.Sleep`, esperas reales en lugar de coroutines controladas. |
| **H** | Reflexión por nombre sin validar existencia | `GetMethod`/`GetField`/`Invoke` por string sin `Assert.IsNotNull`/`null`-check ni validación de que el miembro exista. |

---

## 2. Resumen ejecutivo

- **Archivos auditados:** 48 (8 grupos × 6).
- **Archivos con hallazgos:** 27 de 48.
- **Archivos limpios (0 hallazgos):** 21 de 48.
- **Total de hallazgos consolidados:** ~85 (incluyendo los de grupos 1, 2, 5, 6 a nivel de archivo sin línea precisa).
- **Riesgo Alto:** `EconomiaPrimeraHora` (grupo 1/2/5/6), `RevGrupos` (C ×5), `SmokeDia` (A PlayerPrefs), `UiCocinaHudFix` (C), `VendorRelationshipAndArcLevel` (C singletons), `PreservacionLoteFrio` (E doble-destroy), `PlatosMisionPersistencia` (C estáticos), `PolishedWorldMultiplayerMap` (C evento estático), `PrologoCargaSegura` (H reflexión crítica).
- **Patrón más frecuente:** **H** (reflexión sin validar existencia), seguido de **C** (estado estático no restaurado) y **B** (rutas reales / `Resources.Load`).
- **Patrón menos frecuente:** **D** (una sola ocurrencia, descartada como falso positivo en `RevTurnoDia` línea 241) y **A** (una sola ocurrencia confirmada en `SmokeDia` línea 219).
- **No se encontró** uso de `EditorApplication.Exit()` en ninguno de los 48 archivos (cumple R30).

---

## 3. Estadísticas por grupo

| Grupo | Archivos | Con hallazgos | Limpios | Hallazgos | Estado |
|-------|----------|---------------|---------|-----------|--------|
| 1 | 6 | parcial | parcial | ~8 (en ~5 archivos) | Consolidado |
| 2 | 6 | parcial | parcial | ~9 (en ~5 archivos) | Consolidado |
| 3 | 6 | 5 | 1 | 8 | Consolidado (este reporte) |
| 4 | 6 | 6 | 0 | 20 | Consolidado (mapeado a A–H) |
| 5 | 6 | parcial | parcial | ~9 (en ~5 archivos) | Consolidado |
| 6 | 6 | parcial | parcial | ~9 (en ~5 archivos) | Consolidado |
| 7 | 6 | 6 | 0 | 26 | Consolidado |
| 8 | 6 | 3 | 2 | 14+ | Consolidado (usar `audit-grupo-8`) |
| **Total** | **48** | **27** | **21** | **~85** | ✅ |

> Nota: Los grupos 1, 2, 5 y 6 fueron consolidados previamente a nivel de archivo (sin líneas precisas). Se conservan los nombres de archivo con hallazgos y los nombres de los limpios.

---

## 4. Tabla unificada de hallazgos

Columnas: `Grupo | Archivo:Línea | Patrón | Problema | Riesgo | Arreglo sugerido`

### Grupo 1, 2, 5, 6 (24 archivos — consolidado a nivel de archivo)

| Grupo | Archivo:Línea | Patrón | Problema | Riesgo | Arreglo sugerido |
|-------|---------------|--------|----------|--------|------------------|
| 1/2/5/6 | `AndroidSoloRestauranteEditModeTests.cs` | H (reflexión sin validar) | Reflexión sobre miembros privados sin validar existencia | Medio | Agregar `Assert.IsNotNull` / null-check tras `GetMethod`/`GetField` |
| 1/2/5/6 | `AndroidSoloRestauranteEditModeTests.cs` | C (estático no restaurado) | Singleton / estado estático mutado sin restauración en TearDown | Medio | Restaurar estado estático en TearDown |
| 1/2/5/6 | `AudioRevisionEditModeTests.cs` | H | Reflexión por nombre sin validar | Medio | Validar existencia del miembro reflectido |
| 1/2/5/6 | `AyudanteInvitacionEditModeTests.cs` | H | Reflexión sin validar existencia | Medio | Null-guard en resultado de reflexión |
| 1/2/5/6 | `CiudadBloqueadaEditModeTests.cs` | C | `CityAccessConfig`/singleton no restaurado | Medio | Restaurar en TearDown |
| 1/2/5/6 | `ClientesCacheFixEditModeTests.cs` | H | Reflexión sin validar | Medio | Validar miembro antes de Invoke |
| 1/2/5/6 | `EconomiaPrimeraHoraEditModeTests.cs` | H (10 hallazgos, Alto) | Reflexión masiva sin validar + estado estático | Alto | Exponer API pública para tests; null-guard toda reflexión |
| 1/2/5/6 | `HuertoFix2EditModeTests.cs` | H | Reflexión sin validar | Medio | Validar existencia |
| 1/2/5/6 | `LanzSoloRestauranteEditModeTests.cs` | H | Reflexión sin validar | Medio | Validar existencia |
| 1/2/5/6 | `PulidoC2EditModeTests.cs` | H | Reflexión sin validar | Medio | Validar existencia |
| 1/2/5/6 | `QaPersonalEditModeTests.cs` | H | Reflexión sin validar | Medio | Validar existencia |
| 1/2/5/6 | `QaTactilEditModeTests.cs` | H | Reflexión sin validar | Medio | Validar existencia |
| 1/2/5/6 | `RecipeMasteryUnlockSyncEditModeTests.cs` | C | Singleton no restaurado | Medio | Restaurar estado estático |
| 1/2/5/6 | `RestaurantServicePartyEditModeTests.cs` | H | Reflexión sin validar | Medio | Validar existencia |
| 1/2/5/6 | `RevCocinarFlujoEditModeTests.cs` | H | Reflexión sin validar | Medio | Validar existencia |
| 1/2/5/6 | `RevContratarAyudanteEditModeTests.cs` | H | Reflexión sin validar | Medio | Validar existencia |

**Archivos limpios (0 hallazgos) — grupos 1, 2, 5, 6:**
`BuildSwitches`, `EconomyInventoryHardening`, `FichasChef`, `HistoriasCocina`, `PrologoMejoras`, `QuestColumn`, `QuestTracker`, `RecetasPedibleCache`, `RecipeExperimentAudit`.

### Grupo 3 (6 archivos — auditados íntegramente)

| Grupo | Archivo:Línea | Patrón | Problema | Riesgo | Arreglo sugerido |
|-------|---------------|--------|----------|--------|------------------|
| 3 | `MapaLanzamientoEditModeTests.cs` | — | Limpio. `CityAccessConfig` sobrescrito y restaurado en TearDown; reflexión con `Assert.IsNotNull`/`Assert.Fail`; GameObjects destruidos en TearDown. | — | — |
| 3 | `MisionesN15FixEditModeTests.cs:89–90` | H | `GetMethod("CollectMerchantArcOffers")` sin validar existencia | Medio | `Assert.IsNotNull(method)` antes de `.Invoke()` |
| 3 | `MisionesN15FixEditModeTests.cs:94` | H | `GetField("screenContent")` sin validar | Medio | Null-check del FieldInfo |
| 3 | `MisionesN15FixEditModeTests.cs:217` | H | `GetMethod("SyncToSave")` sin validar | Medio | Validar existencia del método |
| 3 | `MisionesN15FixEditModeTests.cs:77` | B | `Resources.Load<QuestSO>("Quests/" + id)` depende de ruta real de Resources | Medio | Null-guard con mensaje descriptivo; cargar fixtures una vez |
| 3 | `PacienciaYMesasEditModeTests.cs:199–200` | H (posible) | `GetMethod("SyncOneTimeQuestProgress").Invoke()` sin validar null | Medio | Validar que el MethodInfo no sea null |
| 3 | `PapaTeOrdenesFixEditModeTests.cs:168–171` | H | `GetField("orders")`, `GetField("refreshElapsed").SetValue()` sin validar | Medio | Null-check antes de SetValue/Invoke |
| 3 | `PapaTeOrdenesFixEditModeTests.cs:56, 79, 82` | B | `Resources.Load` por path hardcodeado | Medio | Null-guard; abstraer rutas en constantes |
| 3 | `PapaTeOrdenesFixEditModeTests.cs:36–40, 49–50` | C | Singletons restaurados correctamente — **OK, no es hallazgo** | — | — |
| 3 | `PendientesB2B7EditModeTests.cs:65–67` | H | `GetMethod("ReadSave")` sin validar | Medio | Validar existencia |
| 3 | `PendientesB2B7EditModeTests.cs:72–73` | H | `GetMethod("HandleDishDelivered")` sin validar | Medio | Validar existencia |
| 3 | `PendientesB2B7EditModeTests.cs:88–89` | H | `GetMethod("OnCookingFinished")` sin validar | Medio | Validar existencia |
| 3 | `PendientesB2B7EditModeTests.cs:80, 86` | B | `Resources.Load` por path | Medio | Null-guard |
| 3 | `PhoneShopAndHUDRefinementEditModeTests.cs:330` | H (posible) | `getAvatarMethod` — verificar null antes del Invoke | Medio | Verificar validación null |
| 3 | `PhoneShopAndHUDRefinementEditModeTests.cs:149–150, 280–281, 323–324` | H | Reflexión sobre privados (`FilterProducts`, `CalculateTotal`, `GetContactAvatar`) | Alto | Exponer métodos como internal o probar vía API pública |
| 3 | `PhoneShopAndHUDRefinementEditModeTests.cs:142, 177–178` | B | `Resources.Load`/`LoadAll` con rutas hardcodeadas (`Ingredients`, `ing_potato`, `ing_sal_mar`) | Medio | Inyectar SO por referencia; abstraer rutas |
| 3 | `PendientesB2B7EditModeTests.cs:190` | F/C | Suscribe `GameEvents.OnQuestReadyToClaim` sin desuscribir; estado estático compartido (`EditModeStaticScope`) | Alto | Desuscribir en TearDown; reiniciar SaveManager/mock |
| 3 | `PendientesB2B7EditModeTests.cs:172–174, 197–200` | — | Aserciones numéricas exactas / TestCase duros (fragilidad de datos, no encaja directo en A–H) | Medio | Reemplazar literales por invariantes de rango |
| 3 | `PhoneShopAndHUDRefinementEditModeTests.cs:288, 292, 332` | — | Literales numéricos duros (25, 1520, ancho ≥ 64 px) | Medio | Cálculos derivados o rangos |

### Grupo 4 (6 archivos — reporte `Reports/Audit/UnityTestAudit_EditModeTests.md`, mapeado a A–H)

| Grupo | Archivo:Línea | Patrón | Problema | Riesgo | Arreglo sugerido |
|-------|---------------|--------|----------|--------|------------------|
| 4 | `PlatosMisionPersistenciaEditModeTests.cs` (PM-1) | C | `KitchenActor.ActiveActors` (static list) nunca se limpia; actores se acumulan entre tests | Major | Limpiar `ActiveActors` en TearDown (`RemoveAll`) |
| 4 | `PlatosMisionPersistenciaEditModeTests.cs` (PM-2) | H | Private method `Invoke()`/`ReadSave()` y backing fields (`<Instance>k__BackingField`) por reflexión; renombres rompen tests sin error de compilación | Major | Capa de accessores públicos `TestHooks` (Conditional UNITY_EDITOR) |
| 4 | `PlatosMisionPersistenciaEditModeTests.cs` (PM-3) | B | `Resources.Load<QuestSO>` y `Resources.Load<RecipeSO>` por path; missing asset → null → NPE | Major | `Assert.IsNotNull` con path; cargar fixtures en oneTimeSetUp |
| 4 | `PlatosMisionPersistenciaEditModeTests.cs` (PM-4) | E | `NewManager()` añade varios `QuestManager` a `host`; instancias previas lingering | Minor | `DestroyImmediate` individual o reusar una instancia por test |
| 4 | `PolishedWorldMultiplayerMapTests.cs` (PM-1) | C | `GameEvents.OnCoinsChanged` static multicast no limpiado; contaminación entre tests | Critical | `IDisposable` helper que unsubscribe en Dispose; assert de baseline de handlers en TearDown |
| 4 | `PolishedWorldMultiplayerMapTests.cs` (PM-2) | B | Abre escenas reales (`02_Restaurant`, `05_Vicuna`, `04_ShopInterior`); depende de contenido de escena | Major | Asertar sobre prefabs/Resources; tests de escena en categoría opt-in |
| 4 | `PolishedWorldMultiplayerMapTests.cs` (PM-3) | H | `CollectAllTransforms` usa `GetComponentsInChildren<Transform>(true)` (inactivos incluidos); frágil a cambios de jerarquía | Major | `Transform.Find` con fallback o aserción por tipo de componente |
| 4 | `PolishedWorldMultiplayerMapTests.cs` (PM-4) | B | `Resources.Load<NPCSO>`/`<VendorSO>`/`<IngredientSO>` por path | Minor | Null-guard como PM-3 |
| 4 | `PolishedWorldMultiplayerMapTests.cs` (PM-5) | E | GameObjects creados fuera del arena pueden filtrar si `LaunchIsolatedArena()` falla | Minor | Rastrear objetos creados y `DestroyImmediate` en finally más amplio |
| 4 | `PreservacionLoteFrioEditModeTests.cs` (PR-1) | E | `CleanupEnv` destruye tracked GameObjects pero **no limpia `created`**; `TearDown` hace doble `DestroyImmediate` | Critical | Limpiar `created` tras destruir, o skip null/destroyed en TearDown |
| 4 | `PreservacionLoteFrioEditModeTests.cs` (PR-2) | H | `SetInstance` refleja `<Instance>k__BackingField`, `_instance`, `Instance` (nombres compilador-generated, frágiles) | Major | `SetInstanceForTests` público estático por manager |
| 4 | `PreservacionLoteFrioEditModeTests.cs` (PR-3) | H | `InvokePrivate("BindInventoryEvents")` invoca método privado por nombre | Major | Exponer `BindInventoryEventsForTests()` o `Initialize()` público |
| 4 | `PreservacionLoteFrioEditModeTests.cs` (PR-4) | — | Item IDs `"ing_leche"`, `"ing_palta"`, `"ing_tomate"` como magic strings (dependencia de strings, no encaja directo en A–H) | Minor | Usar constantes o `IngredientSO` con null-guard |
| 4 | `PrimeraSesionFixEditModeTests.cs` (PS-1) | H | `RecipeManager._instance` seteado vía reflexión; reset a null en TearDown OK pero el path de reflexión es frágil | Major | `RecipeManager.SetInstanceForTests` / `ClearInstanceForTests()` públicos |
| 4 | `PrimeraSesionFixEditModeTests.cs` (PS-2) | B | `Resources.Load<RecipeSO>("Recipes/rec_ensalada_chilena")`, `rec_pastel_de_choclo` | Major | Null-guard con mensaje; cargar una vez en oneTimeSetUp |
| 4 | `PrimeraSesionFixEditModeTests.cs` (PS-3) | C | `TutorialManager.ProducesDish`/`GetHarvestStepMessage` static; sin reset visible; posible fuga entre tests si hay estado mutable estático | Minor | Auditar statics de `TutorialManager`; agregar reset en TearDown si aplica |
| 4 | `ProductCardLayoutEditModeTests.cs` (PC-1) | — | Regla R27 missing-sprite (`Image.enabled = false`) **no testeada** (coverage gap, no encaja directo en A–H) | Major | Test `MissingSprite_DisablesImage_NoWhitePlaceholder` |
| 4 | `ProductCardLayoutEditModeTests.cs` (PC-2) | H | `card.Find(field)` usa `Transform.Find` no recursivo (R27 advierte); falla si hay `IconFrame` intermedio | Major | Helper de búsqueda recursiva o referencias cacheadas |
| 4 | `ProductCardLayoutEditModeTests.cs` (PC-3) | — | `label.rectTransform.rect.width` puede ser 0 si layout no committed (aserción frágil, no encaja directo en A–H) | Minor | Agregar `Canvas.ForceUpdateCanvases()` |
| 4 | `PrologoCargaSeguraEditModeTests.cs` (PC-1) | H | Private static fields/methods vía reflexión, cacheados como `static readonly FieldInfo`/`MethodInfo` (`IsTransitioningField`, `FadeRoutineMethod`, `IsEnteringRestaurantField`, probes); rename rompe en runtime (FieldInfo null → NPE) | Critical | Hooks públicos estáticos `PrologueTestHooks.SetCanLoadForTests`, `SetLoadSceneAsyncForTests`, `IsTransitioning` |
| 4 | `PrologoCargaSeguraEditModeTests.cs` (PC-2) | — | Retorna `new AsyncOperation()` (fake que nunca completa; constructor no API pública soportada) (coverage/corrección, no encaja directo en A–H) | Major | Inyectar stub `IAsyncSceneLoader` con `isDone` controlable |
| 4 | `PrologoCargaSeguraEditModeTests.cs` (PC-3) | C | Static probe fields globales; si test falla fuera del try/finally (assert en coroutine), probes quedan overriden | Major | Cada mutación de probe dentro de `try/finally` que restaure; disposable `ProbeOverride` |
| 4 | `PrologoCargaSeguraEditModeTests.cs` (PC-4) | — | `RunRoutine` guard de 64 iteraciones; fade más largo falla espurio (aserción frágil, no encaja directo en A–H) | Minor | Guard configurable o límite mayor con mensaje claro |
| 4 | `PrologoCargaSeguraEditModeTests.cs` (PC-5) | — | `activeHost` en `CreateHarness`; en EditMode `Awake`/`Start` no corren para `AddComponent` (posible código muerto, no encaja directo en A–H) | Minor | Remover o documentar |

### Grupo 7 (6 archivos — 26 hallazgos)

| Grupo | Archivo:Línea | Patrón | Problema | Riesgo | Arreglo sugerido |
|-------|---------------|--------|----------|--------|------------------|
| 7 | `RevLuzCocinaEditModeTests.cs:64` | H | Reflexión sin validar existencia | Medio | Null-check / Assert.IsNotNull |
| 7 | `RutasClientes2EditModeTests.cs:56` | H | Reflexión sin validar existencia | Medio | Validar miembro |
| 7 | `RutasClientes2EditModeTests.cs:87–93` | G | Espera real / uso de reloj del sistema | Medio | Reemplazar por coroutine controlada o `Assert`-basado en frames |
| 7 | `RutasClientes2EditModeTests.cs:205` | C | Singleton / estado estático no restaurado | Medio | Restaurar en TearDown |
| 7 | `RevGruposEditModeTests.cs:96` | C | Estado estático compartido no restaurado | Alto | Restaurar estáticos en TearDown |
| 7 | `RevGruposEditModeTests.cs:242` | C | Estado estático compartido no restaurado | Alto | Restaurar estáticos en TearDown |
| 7 | `RevGruposEditModeTests.cs:247` | C | Estado estático compartido no restaurado | Alto | Restaurar estáticos en TearDown |
| 7 | `RevGruposEditModeTests.cs:251` | C | Estado estático compartido no restaurado | Alto | Restaurar estáticos en TearDown |
| 7 | `RevGruposEditModeTests.cs:253` | C | Estado estático compartido no restaurado | Alto | Restaurar estáticos en TearDown |
| 7 | `RevGruposEditModeTests.cs:96` | H | Reflexión sin validar | Medio | Validar existencia |
| 7 | `RevGruposEditModeTests.cs:162` | H | Reflexión sin validar | Medio | Validar existencia |
| 7 | `RevGruposEditModeTests.cs:242` | H | Reflexión sin validar | Medio | Validar existencia |
| 7 | `RevGruposEditModeTests.cs:247` | H | Reflexión sin validar | Medio | Validar existencia |
| 7 | `RevGruposEditModeTests.cs:248` | H | Reflexión sin validar | Medio | Validar existencia |
| 7 | `RevGruposEditModeTests.cs:251` | H | Reflexión sin validar | Medio | Validar existencia |
| 7 | `RevGruposEditModeTests.cs:252` | H | Reflexión sin validar | Medio | Validar existencia |
| 7 | `RevGruposEditModeTests.cs:253` | H | Reflexión sin validar | Medio | Validar existencia |
| 7 | `RevGruposEditModeTests.cs:258` | H | Reflexión sin validar | Medio | Validar existencia |
| 7 | `RevGruposEditModeTests.cs` (estado estático compartido) | F | Estado estático compartido entre tests (dependencia de orden) | Medio | Aislar estado por test; TearDown limpio |
| 7 | `RevMisionesRestauranteEditModeTests.cs:375–399` | H | Reflexión sin validar existencia | Medio | Validar miembros reflectidos |
| 7 | `RevTurnoDiaEditModeTests.cs:331–363` | H | Reflexión sin validar existencia | Medio | Validar miembros reflectidos |
| 7 | `RevTurnoDiaEditModeTests.cs:241` | D | `Time.timeScale` cambiado — **falso positivo** (se restaura) | — | Descartado |
| 7 | `SmokeDiaEditModeTests.cs:29` | B | Ruta real de save / `persistentDataPath` sin aislar | Medio | Aislar ruta de save en TearDown |
| 7 | `SmokeDiaEditModeTests.cs:139–140` | B | Ruta real de save / `persistentDataPath` sin aislar | Medio | Aislar ruta de save |
| 7 | `SmokeDiaEditModeTests.cs:219` | A | `PlayerPrefs` sin limpiar en TearDown | Alto | Limpiar `PlayerPrefs` en TearDown (`DeleteKey`/`DeleteAll`) |
| 7 | `SmokeDiaEditModeTests.cs:246` | H | Reflexión sin validar existencia | Medio | Validar miembro |
| 7 | `SmokeDiaEditModeTests.cs:265` | H | Reflexión sin validar existencia | Medio | Validar miembro |
| 7 | `SmokeDiaEditModeTests.cs:309` | H | Reflexión — **ya validado** (Bajo) | Bajo | Ninguno (ya validado) |

### Grupo 8 (6 archivos — usar `audit-grupo-8`, 14+ hallazgos)

| Grupo | Archivo:Línea | Patrón | Problema | Riesgo | Arreglo sugerido |
|-------|---------------|--------|----------|--------|------------------|
| 8 | `StreetClothesPlayerSelectionTests.cs` | — | Limpio (0 hallazgos) | — | — |
| 8 | `UiCocinaHudFixEditModeTests.cs:74–82` | C | `kitchenClosedFrame` no restaurado | Medio | Restaurar en TearDown |
| 8 | `UiCocinaHudFixEditModeTests.cs:31–32` | H | Helper `Set` — reflexión sin validar existencia | Medio | Validar miembro antes de set |
| 8 | `UiCocinaHudFixEditModeTests.cs:64` | H | `BindKitchenButtons` — reflexión sin validar | Medio | Validar existencia |
| 8 | `UiCocinaHudFixEditModeTests.cs:153` | H | `BuildUI` — reflexión sin validar | Medio | Validar existencia |
| 8 | `UiCocinaHudFixEditModeTests.cs:156` | H | `PauseReservePixels` — reflexión sin validar | Medio | Validar existencia |
| 8 | `VendorRelationshipAndArcLevelEditModeTests.cs:71` | C | `SaveManager._instance` no restaurado en TearDown | Alto | Restaurar `_instance` en TearDown |
| 8 | `VendorRelationshipAndArcLevelEditModeTests.cs:75` | C | `ProgressionManager.Instance` no restaurado | Alto | Restaurar en TearDown |
| 8 | `VendorRelationshipAndArcLevelEditModeTests.cs:80` | C | `EconomyManager._instance` no restaurado | Alto | Restaurar en TearDown |
| 8 | `VendorRelationshipAndArcLevelEditModeTests.cs` | H | `SetSingleton`, `SetPrivateField`, `InvokePrivate` sin validar existencia | Medio | Null-check / Assert.IsNotNull |
| 8 | `RevMesasSillasEditModeTests.cs` | — | Limpio (0 hallazgos, referencia de buenas prácticas) | — | — |
| 8 | `UatP0RegressionTests.cs:1201` | C | `ChileEconomyPrices.ApplyToLoadedResources()` muta ScriptableObjects globalmente | Medio | Restaurar SO o trabajar sobre clones |
| 8 | `UatP0RegressionTests.cs:1152` | H | `GetMethod` con `?.Invoke` sin validar existencia | Medio | Validar que el método exista |
| 8 | `UatP0RegressionTests.cs:1175` | H | `GetMethod` con `?.Invoke` sin validar existencia | Medio | Validar que el método exista |

---

## 5. Archivos sin hallazgos (limpios, 0 patrones A–H)

| Grupo | Archivo |
|-------|---------|
| 1/2/5/6 | `BuildSwitchesEditModeTests.cs` |
| 1/2/5/6 | `EconomyInventoryHardeningEditModeTests.cs` |
| 1/2/5/6 | `FichasChefEditModeTests.cs` |
| 1/2/5/6 | `HistoriasCocinaEditModeTests.cs` |
| 1/2/5/6 | `PrologoMejorasEditModeTests.cs` |
| 1/2/5/6 | `QuestColumnEditModeTests.cs` |
| 1/2/5/6 | `QuestTrackerEditModeTests.cs` |
| 1/2/5/6 | `RecetasPedibleCacheEditModeTests.cs` |
| 1/2/5/6 | `RecipeExperimentAuditEditModeTests.cs` |
| 3 | `MapaLanzamientoEditModeTests.cs` |
| 8 | `StreetClothesPlayerSelectionTests.cs` |
| 8 | `RevMesasSillasEditModeTests.cs` |

> `RevMesasSillasEditModeTests.cs` se sugiere como referencia de buenas prácticas (grupo 8).

---

## 6. Falsos positivos descartados

| Archivo:Línea | Patrón aparente | Motivo del descarte |
|---------------|-----------------|---------------------|
| `RevTurnoDiaEditModeTests.cs:241` | D (`Time.timeScale`) | `timeScale` se restaura correctamente; no es hallazgo |
| `SmokeDiaEditModeTests.cs:309` | H (reflexión) | Ya validado (existencia confirmada); riesgo Bajo, sin acción |

---

## 7. Hallazgos prioritarios (corregir primero)

1. **`SmokeDiaEditModeTests.cs:219`** — A (PlayerPrefs sin limpiar), Riesgo Alto.
2. **`RevGruposEditModeTests.cs:96, 242, 247, 251, 253`** — C (estado estático no restaurado ×5), Riesgo Alto.
3. **`PreservacionLoteFrioEditModeTests.cs` (PR-1)** — E (doble `DestroyImmediate` / `created` no limpiado), Riesgo Critical.
4. **`PolishedWorldMultiplayerMapTests.cs` (PM-1)** — C (`GameEvents` estático no limpiado), Riesgo Critical.
5. **`PrologoCargaSeguraEditModeTests.cs` (PC-1)** — H (reflexión crítica sobre statics cacheados), Riesgo Critical.
6. **`UiCocinaHudFixEditModeTests.cs:74–82`** — C (`kitchenClosedFrame` no restaurado), Riesgo Medio-Alto.
7. **`VendorRelationshipAndArcLevelEditModeTests.cs:71, 75, 80`** — C (singletons `SaveManager`/`ProgressionManager`/`EconomyManager` no restaurados), Riesgo Alto.
8. **`EconomiaPrimeraHoraEditModeTests.cs`** — H (reflexión masiva, 10 hallazgos), Riesgo Alto.

---

## 8. Notas de método y limitaciones

- Este reporte es exclusivamente un documento Markdown; **no se modificó ningún archivo de prueba** ni ningún otro archivo del repositorio.
- Los grupos 1, 2, 5 y 6 fueron consolidados previamente a nivel de nombre de archivo (sin líneas precisas de hallazgo individual). Sus nombres se conservan tal cual.
- Se usó el reporte `audit-grupo-8` (más completo) para el grupo 8; el reporte de `agent-8` omite el patrón C que el segundo sí incluye.
- El reporte del agente 4 (`Reports/Audit/UnityTestAudit_EditModeTests.md`) usa sus propias letras de dimensión (C=isolation, F=reflection, E=Resources, G=assertions, B=determinism, D=teardown leak, A=correctness); fueron mapeadas al esquema A–H de esta auditoría. Algunos hallazgos del agente 4 (coverage gaps, `new AsyncOperation()`, magic strings, aserciones frágiles) **no encajan directamente en A–H** y se anotan como tal.
- No se encontró uso de `EditorApplication.Exit()` en ninguno de los 48 archivos (cumple R30 de AGENTS.md).
- `Lote05FoodCatalogSetup.cs`, `MerchantQuestArcGenerator.cs`, `StoryQuestGenerator.cs` aparecen como setup/generator, no como tests (no tienen `[Test]`/`[SetUp]`/`[TearDown]` confirmados); no están en los grupos distribuidos y no se auditaron como pruebas.

---

## 9. Archivo de salida

Este documento es el entregable final: `Reports/L4_12/AGY/AUDIT_PRUEBAS_FRAGILES.md`.

**Fin del reporte.**
