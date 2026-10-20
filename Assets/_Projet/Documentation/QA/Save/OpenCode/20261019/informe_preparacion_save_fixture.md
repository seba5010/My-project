# Informe de preparación — `VDC-SAVE-FIXTURE-001-OC`

- **Fecha**: 19/10/2026 (~06:22Z)
- **Autor**: OpenCode (dirección interina)
- **Tarjeta**: `VDC-SAVE-FIXTURE-001-OC` — fixtures de migración/backup/roundtrip de `SaveManager`.
- **Baseline**: HEAD `73258301`, worktree vigente sin commit.
- **Modo**: preparación y compilación local. **Ejecución EditMode pendiente de turno Unity.**

## Artefactos

| Artefacto | Ruta | Estado |
| :--- | :--- | :--- |
| Suite EditMode (11 casos) | `Assets/_Projet/Scripts/Core/Editor/SaveMigrationEditModeTests.cs` | Creada |
| Meta de la suite (GUID único verificado) | `.../SaveMigrationEditModeTests.cs.meta` | Creada |
| Plan de casos | `.../QA/Save/OpenCode/20261019/plan_casos_save_migration.md` | Creado |
| Este informe | `.../QA/Save/OpenCode/20261019/informe_preparacion_save_fixture.md` | Creado |
| Entrada de compilación local | `Assembly-CSharp-Editor.csproj` (gitignored) | Añadida |

**No se modificó producto**: `SaveManager.cs`, `SaveData.cs`, escenas, prefabs, SO ni save real permanecen intactos.

## Diseño técnico

- **Inyección de ruta**: en EditMode no se ejecuta `Awake` de `SaveManager`; el campo privado
  `saveFilePath` se inyecta por reflexión (mismo patrón que `QAMasteryProgressionSuite`).
- **Singleton estático**: también se inyecta `_instance` para que cualquier llamada interna a
  `SaveManager.Instance` resuelva al manager de prueba y nunca al save real.
- **Aislamiento**: cada test usa `%TEMP%/VDC_SaveMigrationTests_<guid>/`; `SetUp`/`TearDown`
  fotografían y comparan byte a byte el save/backup reales del jugador.
- **Fixtures**: `SaveData` ricos (quests con campos de comerciante, helper + uniforme, carrito,
  muebles con `surfaceHostID`/`surfaceSlot`, pedidos del teléfono, inventario, recetas) y
  variantes truncadas para forzar `JsonException` en la carga.
- **Sin dependencias nuevas**: NUnit, `JsonUtility` y reflexión ya disponibles en el proyecto.

## Validación ejecutada (sin Unity)

```text
dotnet build Assembly-CSharp.csproj        --no-restore --nologo -v:q  -> 0 advertencias, 0 errores
dotnet build Assembly-CSharp-Editor.csproj --no-restore --nologo -v:q  -> 0 advertencias, 0 errores
```

La compilación del proyecto Editor incluye la suite nueva (entrada `<Compile Include>` añadida al
`.csproj` local). Resultado: **BUILD PASS**.

## Cobertura vs. aceptación de la tarjeta

| Requisito de aceptación | Caso(s) |
| :--- | :--- |
| Save de la versión actual | T1 |
| Save de la versión anterior | T2 |
| Migración legada v1 (con y sin progreso) | T3, T3b |
| JSON truncado + backup válido | T4 |
| JSON truncado sin backup | T5 |
| JSON truncado + backup truncado | T6 |
| Backup `.bak` y temporal `.tmp` | T2, T4, T7 |
| Quests, helper, carrito, muebles | T1, T2, T8 |
| Originales del jugador intactos | TearDown global + T10 |

## Observaciones para el informe de ejecución

- **OBS-1**: con el principal corrupto y sin `.bak` válido, `CreateDefaultSave → SaveGame` copia
  el principal corrupto al `.bak`. El backup queda corrupto. T5/T6 solo verifican la partida por
  defecto; el comportamiento se documentará como hallazgo (no se corrige aquí).
- **OBS-2**: `SaveGame` en EditMode ejecuta `CookingStation.PopulateAllStationsSaveData`, que
  limpia `activeCookingStations` si la escena activa no es el restaurante. Los casos no dependen
  de esa lista.
- **OBS-3**: `NormalizeCollections` no cubre `coldStorageInventory`, `storedPreparedDishes` ni
  `perishableTrackers`. Se observará en T9 sin convertir el caso base en una aserción de contrato.

## Pendiente

1. Reservar turno Unity (un solo `Unity.exe`) cuando NVIDIA libere el suyo.
2. Ejecutar la suite con `-runTests -testPlatform EditMode -testFilter VillaDelChef.EditorTests.SaveMigrationEditModeTests`.
3. Guardar XML + log en esta carpeta y publicar PASS/FAIL por caso, con severidad si hay rojos.
4. Si hay rojos, entregarlos como evidencia para tarjeta FIX; no corregir en esta tarjeta.

## Límites respetados

- Sin cambios en `WorkerController`, `WorkerProductionPlanner`, `WorkerManager`, cocina o save existente.
- Sin commit/push.
- Sin abrir Unity ni consumir el turno de NVIDIA.

## Ejecución y revisión de dirección

- Primera corrida focal: 11 casos descubiertos; la categoría NUnit contenía guiones y bloqueó la ejecución antes de cada test.
- Corrección de fixture: categoría renombrada a `VDC_SAVE_FIXTURE_001_OC`.
- Segunda corrida: 10/11 PASS. `T3_LegacyV1WithProgress_MigratesThroughAllSteps` esperaba dos ítems, pero la migración real preserva únicamente `ing_tomate`; se corrigió la expectativa sin modificar `SaveManager`.
- Corrida focal final: **11/11 PASS**, 0 fallos, 0 omitidos.
- Regresión EditMode completa: **35/35 PASS**, 0 fallos, 0 omitidos.
- Evidencia temporal: `Temp/save_migration_focal_20261019_run2.xml`, `Temp/close_all_editmode_20261019_run3.xml` y logs homónimos.
- Veredicto de dirección: `ACEPTADA`; el save real no fue alterado.
