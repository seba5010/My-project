# Plan de casos — `VDC-SAVE-FIXTURE-001-OC` (SaveManager v1..v7)

- **Fecha**: 19/10/2026
- **Autor**: OpenCode (dirección interina)
- **Sujeto bajo prueba**: `Assets/_Projet/Scripts/Save/SaveManager.cs` (`LoadOrCreateData`, `MigrateSaveIfNeeded`, `SaveGame`, backup `.bak`, temporal `.tmp`, restauración).
- **Suite**: `Assets/_Projet/Scripts/Core/Editor/SaveMigrationEditModeTests.cs` (EditMode, NUnit).
- **Modo**: diagnóstico. No se corrige producto; los defectos se reportan como hallazgos para tarjeta FIX.

## Regla de aislamiento (invariante global)

1. `SetUp` fotografía en memoria la existencia y bytes del save real del jugador
   (`Application.persistentDataPath/villadelchef_save.json` y su `.bak`).
2. Cada test escribe **solo** en un directorio temporal propio
   (`%TEMP%/VDC_SaveMigrationTests_<guid>/`), inyectado por reflexión en
   `SaveManager.saveFilePath`.
3. `TearDown` compara byte a byte los archivos reales: cualquier cambio invalida el test.
4. El caso `T10` verifica explícitamente ese invariante.

## Casos

| ID | Escenario | Fixture | Resultado esperado |
| :--- | :--- | :--- | :--- |
| **T1** | Save de la versión actual (v7) | `CreateRichSave(7)`: quests con campos de comerciante, helper, carrito, muebles, timestamps | Carga correcta; **el archivo no se reescribe** (bytes idénticos); tiempo offline ≈ 35 s; `RestoredFromBackup=false` |
| **T2** | Save de la versión anterior (v6) | `CreateRichSave(6)` | Migra a v7; conserva quests, helper, carrito y muebles; `.bak` queda con el contenido v6 |
| **T3** | Save legado v1 **con** progreso | v1, nivel 3, 500 monedas, inventario | Migra v1→v2→v3→v7 sin reiniciar: `hasStartedGame`, `starterItemsGranted`, `prologueCompleted`, `playerName="Chef"`, `selectedPlayerCharacterID="alex"`, `restaurantOpen` |
| **T3b** | Save legado v1 **sin** progreso | v1, nivel 1, 250 monedas, sin listas | No fabrica progreso: `hasStartedGame=false`, `prologueCompleted=false`, `restaurantOpen=false` |
| **T4** | Principal truncado + `.bak` válido | v7 válido en `.bak`; principal cortado a 1/3 | Restaura el `.bak`; al autoguardar **no** sobrescribe el `.bak` válido con el principal corrupto; el principal rehabilitado conserva los datos |
| **T5** | Principal truncado **sin** backup | principal cortado a 1/4 | Crea partida por defecto (200 monedas) y la persiste en disco |
| **T6** | Principal y `.bak` truncados | ambos cortados a 1/5 | Crea partida por defecto (200 monedas) |
| **T7** | Rotación de backup y `.tmp` | Secuencia: primer guardado → 999 → 1000 | 1.er guardado sin `.bak`; 2.º guarda el estado previo; 3.º `.bak` = estado inmediatamente anterior; no queda `.tmp`; `isSaveDirty=false` |
| **T8** | Roundtrip completo | Partida por defecto editada: monedas, helper + uniforme, quest de comerciante, línea de carrito, mueble con rotación | Guardar y recargar conserva todos los valores (incluidos `relationshipChange`, `merchantArcProgress`, `isAccepted`) |
| **T9** | JSON mínimo sin listas | `{"saveVersion":7,"coins":321,"level":2}` | Carga sin excepción y normaliza colecciones (`inventory`, `quests`, `phoneCartItems`, `placedFurniture`, `deliveryCounterDishes`, `activeCookingStations`) |
| **T10** | Invariante de aislamiento | Guardado en ruta temporal con 987654 monedas | Los archivos reales del jugador siguen intactos |

## Cómo se ejecutará (turno Unity pendiente)

Desde una terminal liberada y con las comillas del `-projectPath` (lección NVIDIA):

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe" -batchmode -nographics `
  -projectPath "D:\escritorio\My project" `
  -runTests -testPlatform EditMode `
  -testFilter "VillaDelChef.EditorTests.SaveMigrationEditModeTests" `
  -testResults "<ruta>\save_migration_results.xml" -logFile "<ruta>\save_migration_editmode.log" -quit
```

## Observaciones anticipadas (a confirmar o descartar en la corrida real)

- **OBS-1**: tras una carga fallida sin `.bak` válido, `CreateDefaultSave → SaveGame` copia el principal corrupto al `.bak`; el backup queda corrupto. No se asserta en estos casos (T5/T6 solo verifican la partida por defecto); se documentará en el informe de ejecución.
- **OBS-2**: `SaveGame` en EditMode ejecuta la sincronización de estaciones de cocina (`PopulateAllStationsSaveData`), que en escena no-restaurante limpia `activeCookingStations`. Los casos no dependen de esa lista.
- **OBS-3**: `NormalizeCollections` no normaliza `coldStorageInventory`, `storedPreparedDishes` ni `perishableTrackers`; si `JsonUtility` no ejecutara inicializadores de campo, un save mínimo podría dejarlas `null`. Se observará con T9 (la aserción de esas tres listas quedó fuera del caso base).

## Estado

- Fuente: **PREPARADA** (19/10/2026, build local 0/0).
- Ejecución EditMode: **PENDIENTE DE TURNO UNITY**.
