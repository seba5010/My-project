# Resultados EditMode - Villa del Chef - Story 40

**Fecha de ejecución**: 19/10/2026  
**Unity Version**: 6000.6.2f1  
**Proyecto**: D:\escritorio\My project  

---

## Resumen General

| Métrica | Valor |
|---------|-------|
| **Suites ejecutadas** | 2 |
| **Tests totales** | 13 |
| **PASS** | 13 |
| **FAIL** | 0 |
| **Errores de compilación** | 0 |
| **Veredicto** | ✅ **LISTO_PARA_PLAYMODE** |

---

## Suite 1: `VillaDelChef.EditorTests.StoryRecipeCatalog40EditModeTests`

| Parámetro | Valor |
|-----------|-------|
| **PID Unity** | 25764 |
| **Hora inicio (UTC)** | 2026-10-19 18:53:53Z |
| **Hora fin (UTC)** | 2026-10-19 18:53:53Z |
| **Duración (XML)** | 0.192 s |
| **Tests totales** | 2 |
| **PASS** | 2 |
| **FAIL** | 0 |
| **Inconclusive** | 0 |
| **Skipped** | 0 |

### Detalle de tests

| Test | Resultado | Duración |
|------|-----------|----------|
| `Catalog_HasFortyUniqueStoryAndRecipeIds` | ✅ PASS | 0.044 s |
| `Catalog_RecipesResolveToExistingScriptableObjects` | ✅ PASS | 0.111 s |

### Archivos de salida

- **XML**: `Assets\_Projet\Documentation\QA\Story40\OpenCode\20261019\editmode_story40.xml`
- **Log**: `Assets\_Projet\Documentation\QA\Story40\OpenCode\20261019\editmode_story40.log`

---

## Suite 2: `VillaDelChef.EditorTests.SaveMigrationEditModeTests`

| Parámetro | Valor |
|-----------|-------|
| **PID Unity** | 18760 |
| **Hora inicio (UTC)** | 2026-10-19 18:54:55Z |
| **Hora fin (UTC)** | 2026-10-19 18:54:56Z |
| **Duración (XML)** | 0.374 s |
| **Tests totales** | 11 |
| **PASS** | 11 |
| **FAIL** | 0 |
| **Inconclusive** | 0 |
| **Skipped** | 0 |

### Detalle de tests

| Test | Resultado | Duración |
|------|-----------|----------|
| `T1_CurrentVersionSave_LoadsWithoutRewritingFile` | ✅ PASS | 0.067 s |
| `T2_PreviousVersion_MigratesToCurrent_AndKeepsFeatureData` | ✅ PASS | 0.036 s |
| `T3_LegacyV1WithProgress_MigratesThroughAllSteps` | ✅ PASS | 0.033 s |
| `T3b_LegacyV1FreshState_DoesNotFakeProgress` | ✅ PASS | 0.031 s |
| `T4_TruncatedPrimaryWithValidBackup_RestoresBackup_AndPreservesIt` | ✅ PASS | 0.029 s |
| `T5_TruncatedPrimaryWithoutBackup_CreatesFreshDefault` | ✅ PASS | 0.011 s |
| `T6_TruncatedPrimaryAndBackup_CreatesFreshDefault` | ✅ PASS | 0.010 s |
| `T7_SaveGame_RotatesBackup_AndLeavesNoTempFile` | ✅ PASS | 0.046 s |
| `T8_SaveAndReload_RoundTripsQuestsHelperCartAndFurniture` | ✅ PASS | 0.027 s |
| `T9_MinimalJsonWithoutLists_LoadsWithNormalizedCollections` | ✅ PASS | 0.011 s |
| `T10_TestHarness_NeverTouchesRealPlayerSave` | ✅ PASS | 0.031 s |

### Archivos de salida

- **XML**: `Assets\_Projet\Documentation\QA\Story40\OpenCode\20261019\editmode_save.xml`
- **Log**: `Assets\_Projet\Documentation\QA\Story40\OpenCode\20261019\editmode_save.log`

---

## Observaciones y Advertencias (No Bloqueantes)

1. **YAML Parsing Errors**: Los archivos `.meta` de documentación (`diseno_servicio_narrativo.md.meta`, `plan_integracion_matriz_pruebas.md.meta`) tienen formato YAML inválido y GUID ausente. No afecta a los tests ni al código productivo.

2. **Infinite Import Loop Detection**: Los archivos de log generados (`editmode_story40.log`, `editmode_save.log`) están dentro de `Assets/` y Unity intenta importarlos repetidamente al modificarse durante la ejecución. Esto genera ruido en el log pero **no afecta la ejecución de tests ni los resultados**.

3. **Administrator Privileges Warning**: Unity detecta ejecución con privilegios de administrador. No bloquea la ejecución.

4. **Null Graphics Device**: Correcto para `-nographics` en batchmode.

---

## Conclusión

✅ **Todas las suites EditMode pasan sin errores**.  
✅ **No hay errores de compilación bloqueantes**.  
✅ **El proyecto está LISTO_PARA_PLAYMODE**.

Se puede proceder a la ejecución de pruebas PlayMode cuando se disponga de la cola NVIDIA.