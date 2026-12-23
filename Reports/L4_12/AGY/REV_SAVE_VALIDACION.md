# Revisión — criterio de validación de save (SaveManager)

**Fecha:** 2026-12-20  
**Alcance (solo lectura):** `Assets/_Projet/Scripts/Save/SaveManager.cs`, `Assets/_Projet/Scripts/Save/SaveData.cs` (+ parciales), `Reports/L4_12/AGY/FIX_REVIEW_1_4_8.md`, `Assets/_Projet/Scripts/Core/Editor/SaveAndDishRecoveryEditModeTests.cs`.  
**Restricción:** no se ejecutó Unity; no se modificaron archivos de código. Esta revisión es una segunda opinión sobre el cambio descrito en el punto 1 del fix.

## 1) Qué cambió (según diff lógico observado)

- `SaveManager.ReadSave` (`SaveManager.cs:383-400`) ya no acepta cualquier JSON que deserialice: exige `HasSavedStats(json) || HasSavedProgress(data)`. Si no hay señal, lanza `FormatException("Save sin datos de juego")`.
- `HasSavedStats` (`SaveManager.cs:359-369`) usa un sondeo `SaveStats` con centinelas `int.MinValue` y `JsonUtility.FromJsonOverwrite`: considera válida la presencia explícita de `coins`, `level`, `experience`, `reputation`, `currentDay`, `gameDay` o `gameTimeMinutes` (incluso con valor `0`).
- `HasSavedProgress` (`SaveManager.cs:371-381`) acepta progreso/identidad reconocido (campaña/capítulos, tutorial/prólogo, nombre/characterID, clientes servidos, inventario/muebles/quests/crops/vendors/crafting/expansions/recipes, estaciones activas, platos en mostrador/cargados).
- `TryUpdateBackup` (`SaveManager.cs:828-846`) ya no rota un principal a `.bak` si falla la validación: si no hay stats, exige `ReadSave(json)` completo antes de `File.Copy`.
- `LoadOrCreateData` (`SaveManager.cs:434-494`) intenta principal; si falla, intenta `.bak`; si ambos fallan/no existen, cae a `CreateDefaultSave()`.
- Test añadido: `SaveAndDishRecoveryEditModeTests.cs` cubre `{}`, metadata sola, campos anidados/arrays vacíos (rechazo), respaldo legado sin versión con `currentDay/coins`, y caso `coins:0` sin versión.

## 2) Casos preguntados explícitamente

| Caso | Resultado con el criterio nuevo | Evidencia |
|---|---|---|
| Partida nueva recién creada y guardada sin jugar (`CreateDefaultSave` / `StartNewGame`) | **No es falso positivo.** El save serializado por `JsonUtility.ToJson` incluye stats (`coins=250000`, `level=1`, `experience=0`, `reputation=10`, `currentDay=1`, `gameDay=1`, `gameTimeMinutes=540`, etc.). | `SaveManager.cs:1141-1165` (default con `InitialWorkingCapital`), `SaveManager.cs:1121-1139` (`StartNewGame` guarda), `SaveData.cs:266-279` (defaults). |
| Save antiguo de versiones previas con campos distintos | **Probablemente aceptado si conserva nombres de stats antiguos** (`coins/level/experience/reputation/currentDay` bastan; no exige `gameDay/gameTimeMinutes`). **Riesgo real si el “campo distinto” implica falta de esas claves y progreso sólo en campos no contemplados** (ver hallazgo H1). | `SaveManager.cs:359-369` (cualquier stat basta), `SaveManager.cs:571-599` (migración v2 ya asume `coins/level/...`), `SaveData.cs:266-279`. |
| Jugador con 0 monedas | **No es falso positivo.** La detección es por presencia de clave (`!= int.MinValue`), no por “> 0”. El test lo cubre. | `SaveManager.cs:359-369`, `SaveAndDishRecoveryEditModeTests.cs:76-89` (`{"coins":0,"economyPriceVersion":1}` se migra y conserva 0). |
| Save sin `.bak` | **Carga normal si el principal es válido.** Si el principal es inválido y no hay `.bak`, no hay bucle: cae a `CreateDefaultSave()` y reescribe un save nuevo. | `SaveManager.cs:434-494`, `SaveManager.cs:1141-1165`. |

## 3) Hallazgos

### H1 (Media) — `HasSavedProgress` es incompleto: puede rechazar un save legítimo sólo cuando el JSON está “parcial” (sin claves de stats) pero sí trae otro progreso real

- **Dónde:** `SaveManager.cs:371-381`.
- **Qué falta (ejemplos concretos):** no se consideran `hasStartedGame`, `starterItemsGranted`, `starterLayoutInitialized`, `playerCharacterLocked`, `restaurantOpen`, `currentSceneName`/`hasExteriorPosition`, `pendingFurnitureToPlace`, `tableServings`, `waitingDiners`, `surfaceSlotHosts`, `applianceJobs`, `coldStorageInventory`, `storedPreparedDishes`, `perishableTrackers`, `kitchenToolsOwned`/`kitchenToolUses`, `recipeMastery`, `dailyQuestIDs`/`dailyCompletedQuestIDs`/`dailyStreak`, `campaignObjectives`/`campaignState` (no vacío), `storyEpisodes`/`regularCustomers`/`notebookPages`/`reviews`/`villageMessages`/`radioHeadlines`/`albumPostals`, `merchantRelationships`/`merchantStoryChapters`, `workerPolicies`/`workerBlockReasons`, `unlockedMiracles`/`miraclePoints`, `recipeBookFavorites`, `phoneCartItems`/`phoneShopOrders`, `characterAffinityScores`.
- **Por qué hoy el riesgo práctico es bajo:** los saves producidos por `SaveGame()` (`SaveManager.cs:1016`) serializan el `SaveData` completo, por lo que las 7 claves de stats normalmente estarán presentes y `HasSavedStats` aceptará antes. La brecha se manifiesta en JSONs artificialmente parciales o corrupción “quirúrgica” que conserve cola de progreso pero pierda claves de stats.
- **Escenario concreto:** JSON válido con `{"hasStartedGame":true,"tableServings":[...],"pendingFurnitureToPlace":["mesa_01"]}` pero sin `coins/level/experience/reputation/currentDay/gameDay/gameTimeMinutes` ⇒ `ReadSave` lanza “Save sin datos de juego” (`SaveManager.cs:390-391`) y se descarta el principal. Es un falso positivo de validación (el contenido sí indica partida/progreso), aunque sea un caso de corrupción parcial.
- **Escenario concreto (capítulo/narrativa):** `{"saveVersion":16,"campaignState":"InProgress","campaignObjectives":[...]}` sin stats ni los campos actualmente chequeados ⇒ rechazado por el mismo motivo.
- **Nota:** la propia prueba usa `{"hasStartedGame":true,"inventory":[],"other":{"coins":42}}` como caso inválido (`SaveAndDishRecoveryEditModeTests.cs:41-47`); eso confirma que `hasStartedGame` no se considera señal suficiente.

### H2 (Baja) — Principal inválido + `.bak` ausente: se recupera creando default, pero se pierde el archivo principal corrupto

- **Dónde:** `LoadOrCreateData` (`SaveManager.cs:434-494`, especialmente 492-494) + `CreateDefaultSave` (`SaveManager.cs:1141-1165`) + `SaveGame` (`SaveManager.cs:1028-1057`).
- **Escenario concreto:** existe `villadelchef_save.json` con `{}` / basura parcial y **no** existe `.bak`. `LoadOrCreateData` rechaza el principal, no encuentra backup y llama `CreateDefaultSave()`, que hace `SaveGame()`. `SaveGame()` intenta `TryUpdateBackup()`; como el principal en disco sigue siendo inválido, `TryUpdateBackup()` no lo copia (lanza/captura) y luego el principal se reemplaza por el save por defecto.
- **Impacto:** no hay bucle; el jugador queda con partida por defecto (comportamiento seguro). Pero los bytes del principal corrupto se pierden sin copia forense (`.corrupt`/`.bad`). Si el archivo contenía datos recuperables manualmente o si la invalidación fuera un falso positivo futuro, no queda rastro del principal original.

### H3 (Baja) — Principal inválido + `.bak` inválido: no hay bucle, pero se destruye el principal y se conserva sólo el `.bak` inválido

- **Dónde:** `SaveManager.cs:466-494`, `SaveManager.cs:828-846`, `SaveManager.cs:1141-1165`.
- **Escenario concreto:** principal = `{}` (inválido por criterio nuevo), `.bak` = JSON también inválido. Se intenta principal (falla), se intenta `.bak` (falla), se crea default. `TryUpdateBackup()` no promueve el principal inválido a `.bak`; `SaveGame()` sobrescribe el principal con el default nuevo. Resultado: principal = default nuevo, `.bak` = inválido antiguo (intacto), sin bucle.
- **Evaluación contra lo pedido:** “no se entre en bucle” se cumple. “No se pierda nada” se cumple sólo parcialmente: el `.bak` inválido no se pisa, pero el principal inválido sí se pierde. Si ambos eran inválidos por el criterio nuevo (no por JSON roto), la pérdida es definitiva.

### H4 (Informativa) — Aceptación por presencia de stats depende de nombres exactos; el fallback por progreso no cubre semántica de “juego iniciado”

- **Dónde:** `SaveManager.cs:359-369`, `SaveManager.cs:371-381`.
- **Detalle:** `HasSavedStats` solo reconoce `coins/level/experience/reputation/currentDay/gameDay/gameTimeMinutes`. No reconoce alias antiguos (no se observan en el código actual) ni otras stats (`customersServedTotal` está sólo en progreso, no en stats). `HasSavedProgress` tampoco reconoce `hasStartedGame`.
- **Escenario concreto:** save antiguo/ajeno con nomenclatura distinta para moneda/nivel y sin los campos de progreso chequeados sería rechazado. Con la evidencia actual del repo no vi alias legacy de moneda/nivel, pero el validador no tiene tolerancia de nombres alternos.

## 4) Puntos que sí quedan bien cubiertos

- `coins:0` se acepta (presencia, no magnitud). `SaveManager.cs:359-369` + test `SaveAndDishRecoveryEditModeTests.cs:76-89`.
- Guardado nuevo/default incluye stats completas; no debería ser rechazado. `SaveManager.cs:1141-1165`, `SaveData.cs:266-279`.
- `{}` / metadata sin datos de juego / stats anidadas fuera de raíz ya no se aceptan ni rotan a `.bak`. `SaveAndDishRecoveryEditModeTests.cs:41-60`.
- No se observó ruta de bucle: `LoadOrCreateData` no reintenta recursivamente; `CreateDefaultSave()` guarda una vez; `TryUpdateBackup()` captura excepciones y no reintenta. `SaveManager.cs:412-494`, `828-846`, `1141-1165`.
- La restauración desde `.bak` evita rotar el `.bak` con `RestoredFromBackup` (`SaveManager.cs:830`, `1069`).

## 5) Conclusión

El cambio arregla el falso positivo grave de `{}`/metadata (antes podía deserializarse a defaults y pasar como save válido). **No veo falsos positivos para los dos casos “normales” preguntados**: jugador con 0 monedas y partida nueva recién creada/guardada sin jugar.

Los riesgos reales quedan en bordes: (1) **saves parciales/corruptos** que perdieron las claves de stats pero conservan progreso sólo en campos no incluidos en `HasSavedProgress` (falso positivo posible de la validación nueva); (2) cuando principal y backup son inválidos (o no hay backup) **no hay bucle**, pero el principal corrupto se sobrescribe y no se conserva copia forense.
