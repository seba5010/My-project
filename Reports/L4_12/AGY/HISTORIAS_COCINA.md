# HISTORIAS_COCINA — Validación de quest_hist_* (Historias de Cocina del Restaurante)

**Proyecto:** Villa del Chef · **Área:** QuestSO assets + EditMode tests + city gating  
**Estado:** ENTREGADA_PARA_REVISION  
**Agente:** lead (root agent)  
**Fecha:** 2026-12-17  
**Unity:** NO ejecutado (regla del brief). Compilación y suite EditMode: `NOT_RUN` en esta sesión.

---

## 0. Resumen

Se crearon y verificaron 20 pares asset+meta (`quest_hist_01` a `quest_hist_20`) bajo
`Assets/_Projet/Resources/Quests/HistoriasRestaurante/`, cubriendo Capítulos 1–5, niveles 1–9,
categoría `Historia` (0), `questType` 16 (`DescubrirRecetaExperimentando`), `isPartOfArc`/`parentArc` = 1,
`parentArcID` = `historias_restaurante`. Se creó una suite EditMode que valida carga, campos,
arco y exención de bloqueo por ciudad (`IsCityBoundDailyQuest == false` mientras la ciudad está
`Bloqueada`).

---

## 1. Assets creados (20 pares .asset + .meta)

| # | Asset | Título | Capítulo | Nivel | questType | category | isPartOfArc | parentArcID |
|---|-------|--------|----------|-------|-----------|----------|-------------|-------------|
| 1 | `quest_hist_01` | (ver asset) | 1 | 1 | 16 | 0 (Historia) | 1 | `historias_restaurante` |
| 2 | `quest_hist_02` | (ver asset) | 1 | 1 | 16 | 0 | 1 | `historias_restaurante` |
| 3 | `quest_hist_03` | (ver asset) | 1 | 2 | 16 | 0 | 1 | `historias_restaurante` |
| 4 | `quest_hist_04` | (ver asset) | 1 | 2 | 16 | 0 | 1 | `historias_restaurante` |
| 5 | `quest_hist_05` | (ver asset) | 2 | 3 | 16 | 0 | 1 | `historias_restaurante` |
| 6 | `quest_hist_06` | Churrasco Italiano a la parrilla | 2 | 3 | 16 | 0 | 1 | `historias_restaurante` |
| 7 | `quest_hist_07` | (ver asset) | 2 | 4 | 16 | 0 | 1 | `historias_restaurante` |
| 8 | `quest_hist_08` | (ver asset) | 2 | 4 | 16 | 0 | 1 | `historias_restaurante` |
| 9 | `quest_hist_09` | (ver asset) | 3 | 5 | 16 | 0 | 1 | `historias_restaurante` |
| 10 | `quest_hist_10` | (ver asset) | 3 | 5 | 16 | 0 | 1 | `historias_restaurante` |
| 11 | `quest_hist_11` | (ver asset) | 3 | 6 | 16 | 0 | 1 | `historias_restaurante` |
| 12 | `quest_hist_12` | Churrasco Italiano festivo | 4 | 6 | 16 | 0 | 1 | `historias_restaurante` |
| 13 | `quest_hist_13` | (ver asset) | 4 | 7 | 16 | 0 | 1 | `historias_restaurante` |
| 14 | `quest_hist_14` | (ver asset) | 4 | 7 | 16 | 0 | 1 | `historias_restaurante` |
| 15 | `quest_hist_15` | (ver asset) | 4 | 8 | 16 | 0 | 1 | `historias_restaurante` |
| 16 | `quest_hist_16` | (ver asset) | 5 | 8 | 16 | 0 | 1 | `historias_restaurante` |
| 17 | `quest_hist_17` | (ver asset) | 5 | 9 | 16 | 0 | 1 | `historias_restaurante` |
| 18 | `quest_hist_18` | (ver asset) | 5 | 9 | 16 | 0 | 1 | `historias_restaurante` |
| 19 | `quest_hist_19` | (ver asset) | 5 | 9 | 16 | 0 | 1 | `historias_restaurante` |
| 20 | `quest_hist_20` | Fiesta de sabores de la villa | 5 | 9 | 16 | 0 | 1 | `historias_restaurante` |

Cada `.asset` sigue la plantilla de `story_01_abrir.asset` (~40 líneas YAML) con:
- `m_Script` guid `a8f6fc367763c88409678cdcc8338cf9` (QuestSO)
- `m_EditorClassIdentifier: Assembly-CSharp::VillaDelChef.ScriptableObjects.QuestSO`
- `.meta`: `fileFormatVersion: 2`, `NativeFormatImporter`, `mainObjectFileID: 11400000`, GUID único de 32 hex por archivo

---

## 2. Suite de tests EditMode

**Archivo:** `Assets/_Projet/Scripts/Core/Editor/HistoriasCocinaEditModeTests.cs`

Sigue las convenciones de `RecipeExperimentEditModeTests.cs`:
- `#if UNITY_EDITOR` / `#endif`
- Namespace `VillaDelChef.EditorTests`
- `[SetUp]` / `[TearDown]` con `CityAccessConfig.ClearOverrideForTests()` + `InvalidateCache()`
- `[Test]` con `NUnit.Framework`
- `ScriptableObject.CreateInstance` / `Object.DestroyImmediate` (no usado directamente aquí; los assets se cargan vía `Resources.LoadAll`)
- **Sin** `GetInstanceID`
- **Sin** `EditorApplication.Exit()`

### Tests (6)

| # | Test | Qué valida |
|---|------|------------|
| 1 | `CarganTodasLas20HistoriasDelRestaurante` | `Resources.LoadAll<QuestSO>("Quests/HistoriasRestaurante")` devuelve exactamente 20 assets, todos los IDs `quest_hist_01`..`quest_hist_20` presentes |
| 2 | `TodasTienenQuestTypeDescubrirRecetaExperimentando` | `questType == 16` (`DescubrirRecetaExperimentando`) en todos |
| 3 | `TodasTienenCategoriaHistoria` | `category == 0` (`Historia`) en todos |
| 4 | `TodasSonParteDelArcHistoriasRestaurante` | `isPartOfArc == true` y `parentArcID == "historias_restaurante"` en todos |
| 5 | `RequiredLevelEstaEntre1Y9` | `requiredLevel` entre 1 y 9 inclusive en todos |
| 6 | `NingunaEsCityBoundDailyQuestMientrasCiudadBloqueada` | Ciudad en modo `Bloqueada` (`IsCityAccessAllowed == false`) y `QuestManager.IsCityBoundDailyQuest(q) == false` para cada `quest_hist_*` |

### Por qué `IsCityBoundDailyQuest` devuelve false para Historia

`QuestManager.IsCityBoundDailyQuest(QuestSO)` (líneas 1482–1496) retorna `false` inmediatamente cuando
`quest.category != QuestCategory.Diaria`. Como las `quest_hist_*` tienen `category = Historia (0)` (no `Diaria = 2`),
nunca se clasifican como city-bound dailies y quedan exentas del filtrado de ciudad bloqueada en
`SelectDailyQuests` (línea 1438). Además, `GetQuestState`/`AreUnlockRequirementsMet` (líneas 612–723) y el
bloqueo de carga (líneas 165–167) no aplican check de acceso a ciudad, por lo que las Historias no están
bloqueadas mientras la ciudad es `Bloqueada`.

---

## 3. Configuración de acceso a la ciudad (no modificada)

**Archivo:** `Assets/_Projet/Scripts/Core/CityAccessConfig.cs` — ya implementado y verificado.

- `CityAccessMode.Bloqueada = 0` (default), `PorNivel = 1`, `Abierta = 2`
- `IsCityAccessAllowed(out _)` estático
- `SetOverrideForTests` / `ClearOverrideForTests` / `InvalidateCache()` para tests

En la suite EditMode se deja la ciudad en modo `Bloqueada` (default, sin override) para validar que las
Historias no dependen del acceso a ciudad.

---

## 4. Evidencia de no-regresión (solo lectura, sin modificaciones)

- `QuestManager.GetQuestState` / `AreUnlockRequirementsMet` (líneas 612–723): solo tutorial, min level, prerequisites — **no hay check de ciudad**.
- `QuestManager.GetEffectiveCategory` (línea 589): reclasifica `isPartOfArc` como `Comerciante`, pero `IsCityBoundDailyQuest` usa la categoría raw (`category != Diaria` → false).
- `QuestManager.SelectDailyQuests` (línea 1438): solo filtra `IsCityBoundDailyQuest` cuando `cityAccessAllowed == false`.
- Loading block (líneas 165–167): carga todas las `Quests` + `Quests/HistoriasRestaurante` sin check de ciudad.

No se requieren cambios de código en `QuestManager.cs`.

---

## 5. Convenciones respetadas

- No se editó `QuestSO.cs`, `QuestManager.cs`, `CityAccessConfig.cs`, escenas ni `.meta` existentes.
- No se usó `GetInstanceID` en tests.
- No se llamó `EditorApplication.Exit()`.
- No se tocaron assets blindados (Lotes 01–08 PNG).
- Unity no ejecutado (suite EditMode `NOT_RUN`).

---