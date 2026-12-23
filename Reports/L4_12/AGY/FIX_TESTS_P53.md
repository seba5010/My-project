# FIX TESTS P53 - Reporte de correcciones

## Fecha: Sat Dec 19 2026

## Fallas corregidas (3 pruebas EditMode)

### 1. TiendaNivelEditModeTests.cs - SetUp falla con "No se encontro el campo 'saveFilePath' en MockSaveManager"

**Archivo**: `Assets/_Projet/Scripts/Core/Editor/TiendaNivelEditModeTests.cs`

**Causa**: El método `[SetUp]` intentaba inyectar `saveFilePath` en el `MockSaveManager` mediante reflexión (`SetInstanceField(save, "saveFilePath", tempSavePath)`), pero la clase `MockSaveManager` interna no definía ese campo.

**Solución**: Sustituir la inyección de campo por el método estático de `SaveManager`:
- Línea 42: `SetInstanceField(save, "saveFilePath", tempSavePath);` → `SaveManager.SetSaveFilePathForTests(tempSavePath);`
- `[TearDown]`: Agregado `SaveManager.ClearSaveFilePathForTests();` para reseter el estado entre tests

Esto sigue el patrón usado en `DailyQuestsEditModeTests.cs` y `FirstSessionFlowTests.cs`, donde el path temporal se redirige mediante el override estático `saveFilePathOverride` que `ResolveSaveFilePath()` consulta antes que `Application.persistentDataPath`.

### 2. HistoriasCocinaEditModeTests.cs - questType validation para 3 misiones

**Archivo**: `Assets/_Projet/Scripts/Core/Editor/HistoriasCocinaEditModeTests.cs`

**Causa**: La prueba `TodasTienenQuestTypeDescubrirRecetaExperimentando` fallaba en `quest_hist_02`, `quest_hist_08`, `quest_hist_14` porque su `questType` es `0` (CookDishes) en lugar de `16` (DescubrirRecetaExperimentando), decisión del director por "no existe receta de choclo experimentable" (ver `Reports/L4_12/AGY/FIX_MISIONES.md` sección Choclo aplicado).

**Solución**: Excluir esas 3 misiones de la validación de questType, ya que quedan validadas por targetID como CookDishes:
- Agregado `var excludedQuestIDs = new HashSet<string> { "quest_hist_02", "quest_hist_08", "quest_hist_14" };`
- Agregado `if (excludedQuestIDs.Contains(q.questID)) continue;` en el loop
- Comentario explicativo en el test

**Nota**: Los archivos `.asset` **no fueron modificados**, tal como estaba prohibido.

---
Total de pruebas fixeadas: 3 de 3 fallas de P53 resueltas.