# REV_CUZADO_AGY — Revisión cruzada crítica de los cambios de Antigravity (2026-12-22)

- **Revisor**: SubQ Savant 1.4 Free (OpenCode)
- **Alcance revisado**: `REV_EXPANSIONES`, `REV_HUERTO` (+ `FIX_HUERTO2`), `REV_TURNO_DIA`, `REV_GRUPOS`, `REV_LUZ_COCINA`, `QA_TIENDA_TELEFONO`, `QA_PAUSA_OPCIONES`.
- **Método**: lectura cruzada informe ↔ código actual, con verificación de cada afirmación `archivo:línea`, búsqueda de regresiones, `NullReference`, cobros dobles/faltantes y comparación con las pruebas existentes de `Assets/_Projet/Scripts/Core/Editor/`.
- **Restricciones respetadas**: sin ejecutar Unity, sin `git`, sin tocar arte, escenas, `SaveData`, precios ni fórmulas. No hubo shell disponible en esta sesión (solo lectura/edición de archivos).
- **Nota de concurrencia**: durante esta revisión otros agentes editaron en paralelo `CustomerController.cs` y `RevGruposEditModeTests.cs`. Los veredictos reflejan el **estado final leído del árbol**, no una foto congelada del inicio.

---

## 0. Veredicto resumido por cambio

| Informe | Cambio | Veredicto | Evidencia |
| :--- | :--- | :--- | :--- |
| REV_EXPANSIONES | `SyncSceneRoomsAndCamera()` al final de `LoadFromSaveData` sin emitir evento | **OK** | `ExpansionManager.cs:237-280` |
| REV_EXPANSIONES | `unlockedIDs` / `activeSigns` con `StringComparer.OrdinalIgnoreCase` | **OK** | `ExpansionManager.cs:22-23, 244` |
| REV_EXPANSIONES | Guardia de nulos en `RegisterSign` | **OK** | `ExpansionManager.cs:72-87` |
| REV_EXPANSIONES | `IsPurchasedInRuntime` ya no cae a `isUnlocked` si hay gestores | **OK** | `RestaurantExpansionRoom.cs:65-83` |
| REV_EXPANSIONES | Respaldo `SaveData` en `ExpansionRoomController.Start` | **OK (defensivo)** | `ExpansionRoomController.cs:49-69` |
| REV_EXPANSIONES | Guardia en `OnExpansionPurchased` si el cartel está inactivo | **OK** | `ExpansionSign.cs:91-108` |
| REV_HUERTO | Compuerta `exp_crops` en interacción siembra/cosecha/fertilizante | **OK** | `CropPlot.cs:24-47, 168-177, 224-226, 273, 139-141` |
| REV_HUERTO | `Math.Max(0L, …)` en cálculos de tiempo offline | **OK** | `CropPlot.cs:130, 209, 255` |
| REV_HUERTO | `UpdateVisuals` respeta `ReadyToHarvest` y evita división por cero | **OK** | `CropPlot.cs:306-352` (322-327) |
| REV_HUERTO | `RestoreState(null, …)` limpia timestamp y fertilizante | **OK** | `CropPlot.cs:253-271` |
| FIX_HUERTO2 | `RegisterPlot` conserva `plotIndex` válido y único | **OK** | `FarmingManager.cs:103-133` |
| FIX_HUERTO2 | `RestorePlotFromSave` prioriza `plotIndex` y usa grid como respaldo | **OK (con matiz)** | `FarmingManager.cs:192-215` |
| FIX_HUERTO2 | Cobro único de `seedCost` centralizado en `Plant` | **OK** | `CropPlot.cs:224-251`, `CropSelectionUI.cs:428-448` |
| REV_TURNO_DIA | `-=` preventivo en `RestaurantOperatingManager.OnEnable` | **OK** | `RestaurantOperatingManager.cs:49-61` |
| REV_TURNO_DIA | `-=` preventivo en `ShiftSummaryService.OnEnable` | **OK** | `ShiftSummaryService.cs:99-107` |
| REV_GRUPOS | `PartySeatRoutine` no deja al comensal congelado si no hay grupo | **Corregido** (ya en el árbol) | `CustomerController.cs:1419-1436` |
| REV_GRUPOS | Guarda `isDisbanding/hasFinishedEating` antes de buscar mesa | **OK** | `CustomerPartyController.cs:166-213` (179) |
| REV_LUZ_COCINA | `Station_CookingFX` detrás de la estación y con alpha suave | **OK** | `CookingStation.cs:98-153` |
| REV_LUZ_COCINA | Comida en cocción sin socket en `sortingOrder >= 9` | **OK** | `CookingStation.cs:444-457` |
| REV_LUZ_COCINA | `runningFX` del microondas / `activeFX` del taller detrás | **OK** | `MicrowaveStation.cs:36-84`, `CraftingStation.cs:52-80` |
| REV_LUZ_COCINA | Limpieza nocturna de `Station_NightEmber`/`LightHalo` | **OK** | `DayNightVisualController.cs:505-532` |
| QA_TIENDA_TELEFONO | Nombre/precio ≥ 14 pt, badge 96x24, respaldo `CardBgLight` | **OK** | `PhoneUIController.cs:2110, 2126-2132, 2163-2166, 2184, 2208` |
| QA_PAUSA_OPCIONES | Guardia temprana en `StartMovePadMode` | **OK** | `PauseMenuUI.cs:564-576` |

Sin **problemas** de producción abiertos por estos cambios. Las observaciones de menor impacto y los pendientes de pruebas se detallan en la sección 8.

---

## 1. REV_EXPANSIONES

Archivos revisados: `ExpansionManager.cs`, `RestaurantExpansionRoom.cs`, `ExpansionRoomController.cs`, `ExpansionSign.cs` (y `ExpansionUI.cs`/`ExpansionCatalogGate.cs` como contexto de solo lectura).

1. **Sincronización al cargar (`ExpansionManager.cs:237-280`) — OK.**
   `LoadFromSaveData` termina en `SyncSceneRoomsAndCamera()`, que aplica `ApplyLockState(..., notifyCamera: false)` a todos los `RestaurantExpansionRoom` y `ExpansionRoomController` (incluidos inactivos) y luego llama `RefreshInteriorRoomBounds()` si `dynamicRoomBounds`. No emite `GameEvents.OnExpansionUnlocked`, por lo que preserva la expectativa de `ExpansionesEditModeTests.ExpansionManager_LoadFromSaveData_DoesNotTriggerPurchaseEvent` (`ExpansionesEditModeTests.cs:248-273`). `RefreshInteriorRoomBounds` solo considera `room.IsUnlocked` (`CameraController2D.cs:388-410`), que es lo que `ApplyLockState` actualiza.
2. **Diccionarios insensibles a mayúsculas (`ExpansionManager.cs:22-23`) y búsqueda (`:244`) — OK.** Coherente entre registro, búsqueda y save.
3. **`RegisterSign` (`ExpansionManager.cs:72-87`) — OK.** Guarda nulos y oculta el cartel ya comprado.
4. **`IsPurchasedInRuntime` (`RestaurantExpansionRoom.cs:65-83`) — OK.** Ahora la ausencia en manager y save devuelve `false` si existe cualquiera de los dos; el campo serializado `isUnlocked` solo se usa sin gestores. No rompe `Room_Start_ResolvesPurchaseFromSaveDataWhenExpansionManagerIsAbsent` (`ExpansionesEditModeTests.cs:152-170`), que pasa porque el save mock contiene `exp_test_room`.
5. **`ExpansionRoomController.Start` (`ExpansionRoomController.cs:49-69`) — OK (defensivo).** Verificado que **no existe ningún `ExpansionRoomController` en `02_Restaurant.unity`**: la escena contiene solo 4 `RestaurantExpansionRoom` (`02_Restaurant.unity:6930, 20523, 22371, 23700`). El arreglo es correcto pero hoy no se ejercita en el juego; el bucle de `SyncSceneRoomsAndCamera` sobre estos controladores es un no-op en la escena actual.
6. **`OnExpansionPurchased` (`ExpansionSign.cs:91-108`) — OK.** La guardia `!gameObject.activeInHierarchy` evita el error de `StartCoroutine` en objetos inactivos.
7. **Cobros dobles/faltantes de expansión — OK.** `UnlockExpansion` (`ExpansionManager.cs:182-229`) revalida con `CanUnlockExpansion` (incluye `unlockedIDs`, catálogo, nivel, monedas y maestría), pasa por `OperatingCashConfirmation` y descuenta una sola vez `SpendCoins(exp.costGold)` antes de `ApplyExpansion`/evento. `ExpansionUI.OnUnlockClicked` cierra el modal tras el éxito (`ExpansionUI.cs:255-270`), sin segunda invocación. `ExpansionCatalogGate` sigue bloqueando `exp_kitchen` (`ExpansionCatalogGate.cs:18-31`) y la carga de saves antiguos no pasa por la compuerta.

## 2. REV_HUERTO + FIX_HUERTO2

Archivos revisados: `CropPlot.cs`, `FarmingManager.cs`, `CropSelectionUI.cs`.

1. **Compuerta del huerto (`CropPlot.cs:24-47`) — OK.** Se aplica en `CanInteract`, `InteractionPrompt`, `OnInteract` (168-177), `Plant` (224-226), `Harvest` (273) y `ApplyFertilizer` (139-141). Nota de UX: con `CanInteract == false`, `TouchInputManager.cs:788` no invoca la interacción, por lo que el aviso "Desbloquea el Huerto primero" solo aparece si `Interact()` se llama por otra vía; el bloqueo en sí es correcto.
2. **Tiempo offline y visuales (`CropPlot.cs:130, 209, 255, 323`) — OK.** `Math.Max(0L, …)` en los cuatro cálculos; `UpdateVisuals` fija `progress = 1f` con `ReadyToHarvest` o duración `<= 0f`.
3. **`RestoreState` (`CropPlot.cs:253-271`) — OK.** Con `crop == null` reinicia `plantTimestampSeconds` y `isFertilized`.
4. **`RegisterPlot` (`FarmingManager.cs:103-133`) — OK.** Conserva índices únicos y reasigna solo si faltan o colisionan. `QAValidationSuiteR01R13` (R04, parcelas 1/2/3) sigue cumpliéndose: con índices por defecto 0 y 0, la segunda toma 1, y al liberar la 0 la tercera reutiliza 0.
5. **`RestorePlotFromSave` (`FarmingManager.cs:192-215`) — OK con matiz.** La prioridad por `plotIndex` resuelve las 3 parcelas de fila 2 en `(0,0)`. Matiz: en saves antiguos el `plotIndex` guardado era el asignado en orden de `Start()`, no el de escena; si difieren, los cultivos pueden **permutarse** entre parcelas (al ser ambos conjuntos `0..5`, la correspondencia sigue siendo biyectiva: no se duplican ni se pierden). No es un fallo del cambio, pero el informe no lo menciona.
6. **Cobro único de semilla (`CropPlot.cs:224-251` + `CropSelectionUI.cs:428-448`) — OK.** Ya no hay `SpendCoins` en `CropSelectionUI`; la ruta de respaldo sin UI también cobra, y `Plant` valida saldo y devuelve `false` sin cerrar el modal. Confirmado que no hay otro llamador de producción de `Plant` (`grep` en `Assets/_Projet/Scripts`).
7. **`HuertoFix2EditModeTests`**: los 4 casos corresponden al código actual. Riesgos de fragilidad de entorno (no fallos de producción): `Requirement3*` (línea 224) asume `ExpansionManager.Instance == null`, porque `IsHuertoUnlocked` prioriza el manager sobre el save; `CleanupScene` (34-56) destruye todos los `SaveManager`/`Canvas` de la escena abierta.
8. **`HarvestBridgeEditModeTests.HarvestReportsCropAndQuantityExactlyOnce` (`HarvestBridgeEditModeTests.cs:40-71`)**: puede fallar si el entorno de pruebas tiene un `ExpansionManager` o un `SaveManager` con save sin `exp_crops`, porque `Harvest` ahora está condicionado por `IsHuertoUnlocked`. En escena vacía (CI batch) pasa. Es un riesgo de fragilidad introducido por la compuerta, no un fallo en runtime de juego.

## 3. REV_TURNO_DIA

Archivos revisados: `RestaurantOperatingManager.cs`, `ShiftSummaryService.cs`, `DayStatsTracker.cs`, `DaySummaryUI.cs` (solo lectura).

1. **`RestaurantOperatingManager.OnEnable/OnDisable` (`RestaurantOperatingManager.cs:49-61`) — OK.** `-=` antes de `+=`; idempotente ante re-habilitaciones.
2. **`ShiftSummaryService.OnEnable/OnDisable` (`ShiftSummaryService.cs:99-125`) — OK.** Mismo patrón para `OrderBoardService.OnOrderFinalized` y `SceneManager.sceneLoaded`; `AttachOperatingManager` (219-230) ya era idempotente por `ReferenceEquals`.
3. **Apertura/cierre y resumen (`RestaurantOperatingManager.cs:94-208`, `ShiftSummaryService.cs:132-199`, `DayStatsTracker.cs:63-281`) — OK.** Verificado: el cierre deja de admitir y espera a los presentes; `RecordOutcome` deduplica por `outcomeId`; `CloseShiftImmediate` es idempotente; `DayStatsTracker` se suscribe de forma idempotente y solo cuenta `Venta`/`Propina`.
4. **`RevTurnoDiaEditModeTests.cs`** (5 pruebas): compila contra miembros existentes (`SaveManager.SetSaveFilePathForTests`, `DayStatsTracker.LoadDayHistory`, `WorldClockManager.CurrentMinutesOfDay`, `ReevaluateOperatingState`). Observación (no fallo): `WorldClock_PausedAndZeroTimeScale_FreezesClock` (`:230-244`) no demuestra el congelamiento por `timeScale` de forma estricta, porque en EditMode `Time.deltaTime` es ~0 y el reloj no avanzaría aunque no se comprobara la escala; la comprobación de `isClockPaused` sí es válida.
5. **Discrepancia de referencias**: el informe cita `SpawnLimit` en `CustomerManager.cs:480-495`, pero el código está en `CustomerManager.cs:554-570`; y `OnEnable` en `RestaurantOperatingManager.cs:45-52` está en `49-61`. El contenido existe, la línea citada no es la actual.

## 4. REV_GRUPOS

Archivos revisados: `CustomerController.cs`, `CustomerPartyController.cs`, `CustomerManager.cs` (solo lectura), `Table.cs` (solo lectura).

1. **`PartySeatRoutine` (`CustomerController.cs:1419-1436`) — CORREGIDO (ya en el árbol).** Regresión real detectada durante la revisión: la primera versión del cambio usaba `yield return StartCoroutine(LeaveRestaurantRoutine())`, lo que hacía que `MoveNext()` devolviera `true` y rompía `ServicioFlujoFixEditModeTests.Finding10_PartySeatRoutine_WithNullChairAndTable_ExitsSafely` (`ServicioFlujoFixEditModeTests.cs:299-310`, `Assert.IsFalse(moved)`). El árbol actual ya contiene la corrección mínima: `else StartCoroutine(LeaveRestaurantRoutine());` (línea 1424), que inicia la salida sin anidar la corrutina y deja `moved == false`. `RevGruposEditModeTests.T7` (`:271-287`) también sigue cumpliéndose porque `currentState = Leaving` se fija antes del primer yield (`CustomerController.cs:2675`).
   - La rama `!reached` (`CustomerController.cs:1431-1436`) conserva `yield return StartCoroutine(...)`; no hay prueba existente que dependa de ella y el comensal también sale, por lo que no se tocó.
2. **`PartyLifecycleRoutine` (`CustomerPartyController.cs:166-213`) — OK.** La guarda `if (isDisbanding || hasFinishedEating) yield break;` (línea 179) se evalúa antes de `eligibleTable == null` (181), evitando logs y disoluciones repetidas tras la espera de 4 s.
3. **Cobros de grupo — OK (sin cambio).** El pago sigue por integrante con `paymentCommitted` (`CustomerController.cs:2077-2082`) y no hay cobro paralelo en `CustomerPartyController`. Se mantiene el pendiente económico heredado documentado en `REV_LOOP_SERVICIO.md` (integrante interrumpido por disolución puede salir sin pagar), que está fuera de la restricción de no alterar fórmulas.
4. **`RevGruposEditModeTests.cs`** (7 pruebas): T6 (`:238-268`) usaba antes `PropertyInfo.SetValue` sobre `ProgressionManager.CurrentLevel`/`RestaurantOperatingManager.IsOpen` (propiedades sin setter → `ArgumentException` garantizada). El árbol actual usa campos privados (`currentLevel`, `isOpen`) y `State` con setter privado vía reflexión: correcto. Riesgo de entorno (no de producción): T1/T6 dependen de que no exista otro `BuildManager`/`CustomerManager`/`RestaurantOperatingManager` en la escena abierta al correr en el editor.

## 5. REV_LUZ_COCINA

Archivos revisados: `CookingStation.cs`, `MicrowaveStation.cs`, `CraftingStation.cs`, `DayNightVisualController.cs`, `TimedLightProp.cs` (solo lectura).

1. **`EnsureCookingFX` (`CookingStation.cs:98-153`) — OK.** Sincroniza `sortingLayerID`, mantiene `sortingOrder = estación - 1` tanto al crear como al auto-corregir instancias preexistentes, y limita alpha a 0.35 (`<= 0.45`). Cumple `DayNightLightingEditModeTests.CookingStation_CookingFX_RendersBehindStationAndPreservesVisibility` (`DayNightLightingEditModeTests.cs:340-374`).
2. **Comida en cocción sin socket (`CookingStation.cs:444-457`) — OK.** `Mathf.Max(9, body + 1)` garantiza `>= 9` y hereda la capa de la estación.
3. **`MicrowaveStation` (`MicrowaveStation.cs:36-84`) y `CraftingStation` (`CraftingStation.cs:52-80`) — OK.** Fuerzan capa/orden/alpha solo sobre los `SpriteRenderer` hijos del FX; no alteran el sprite base de la estación.
4. **Limpieza nocturna (`DayNightVisualController.cs:505-532`) — OK.** Elimina `Station_NightEmber` y `LightHalo` residuales en `CookingStation`, `ApplianceWorkstation`, `CraftingStation` y `KitchenWorkSurface`. Los halos de velas cuelgan de la vela (nieto), no del mesón, por lo que no se destruyen decoraciones legítimas. Cumple `KitchenStations_HaveNoForegroundHalosAtNight` (`DayNightLightingEditModeTests.cs:376-402`).
5. **`RevLuzCocinaEditModeTests.cs`** (5 pruebas): las aserciones coinciden con los valores reales del código (`station - 1`, alpha `<= 0.45`, `>= 9`, overlay `enabled = false`).

## 6. QA_TIENDA_TELEFONO

Archivo revisado: `PhoneUIController.cs` (Tienda/Carrito) y `PhoneUIController.Missions.cs` (solo lectura).

1. **Nombre y precio de tarjeta (`PhoneUIController.cs:2163-2166, 2184`) — OK.** `ScaleFontSize(15, 14)` con `resizeTextMinSize = 14` cumple R28. `priceTxt` también.
2. **Badge de stock (`:2126-2132`) — OK.** 96x24, texto vía `AddFullText`, que ya fuerza mínimo 15 pt (`:3596`), por lo que el 11 del argumento no baja de 15.
3. **Sin cuadros blancos (`:2110, 2208`) — OK.** Con `cardSprite == null`, `ApplySprite` pinta `CardBgLight`; es una mejora respecto de `Color.white`, aunque `CardBgLight` sea claro (el sprite del ingrediente/icono ya se desactiva si falta, `:2099-2100`).
4. **Layout (`:1802-1814`) — OK.** Celda 280 px → 257,6 px útiles de nombre (`>= 250`), 1 columna. Observación menor: la banda del nombre (0.35–0.54) roza 0.01 (≈2 px) la banda del precio (0.22–0.36), pero al centrarse los textos no hay colisión de glifos.
5. **Pruebas existentes**: ninguna aserción en `Assets/_Projet/Scripts/Core/Editor/` depende de los valores previos (11 pt, badge 74x20 ni `Color.white`); `ProductCardLayoutEditModeTests` no toca tarjetas del teléfono.

## 7. QA_PAUSA_OPCIONES

Archivo revisado: `PauseMenuUI.cs`.

1. **`StartMovePadMode` (`PauseMenuUI.cs:564-576`) — OK.** La guardia `MobileTouchControlsUI.Instance == null` se ejecuta antes de ocultar `touchSettingsModalRoot`/`modalRoot`, evitando la pausa sin modal ni botón de reanudar. Coherente con `UpdateTouchSettingsView` (`:543-545`), que ya tenía la misma guardia.
2. **Integridad de pausa/audio (`PauseMenuUI.cs:799-836`) — OK.** `Pause()` fija `Time.timeScale = 0f` y pausa música/SFX/radio; `ReleasePause()` restaura una sola vez y es llamado desde `Resume`, `OnDestroy`, `SaveAndReturnToMenu` y `QuitGame` (`:109-113, 838-879`). Las suites existentes (`AudioRevisionEditModeTests`, `OwnerDecisionsEditModeTests`) invocan `Pause`/`ReleasePause` directamente y no dependen de `StartMovePadMode`.

---

## 8. Observaciones de menor impacto y pendientes (no corregidos)

1. **Discrepancia entre informe y código en la compuerta del huerto** — `CropPlot.cs:30-47`: `REV_HUERTO` describe "respaldo en `SaveManager.ExistingInstance.CurrentSave`", pero el código hace `return` con el resultado del manager y solo consulta el save cuando el manager no existe. En runtime no es demostrable como bug porque `SaveManager` carga la partida en su `Awake` antes de los `Start` y ambos gestores quedan sincronizados; se documenta por no ser un fallo verificado (regla de no cambiar sin verificación).
2. **Fragilidad de pruebas por singletons de escena** (no afecta CI batch con escena vacía, sí a ejecución en editor con `02_Restaurant` abierto): `HarvestBridgeEditModeTests.cs:60`, `HuertoFix2EditModeTests.cs:224`, `RevGruposEditModeTests.cs` T1/T6. Recomendación: aislar/limpiar `ExpansionManager.Instance` en `SetUp`.
3. **Saves antiguos con `plotIndex` reasignado** — `FarmingManager.cs:201`: posible permutación de cultivos entre parcelas al migrar (biyección, sin duplicar ni perder). Pendiente de validación con un save real.
4. **`RevTurnoDiaEditModeTests` prueba de reloj débil** (`:230-244`): en EditMode `Time.deltaTime ≈ 0`, por lo que la aserción pasa aunque `timeScale` no congelara nada. Se sugiere inyectar un `deltaTime` o invocar `AdvanceGameMinute` para una prueba discriminante.
5. **Referencias de línea desactualizadas** en varios informes (p. ej. `CustomerManager.cs:480-495` → real `554-570`; `RestaurantOperatingManager.cs:45-52` → real `49-61`; `ExpansionCatalogGate.cs:16` → real `18`). El contenido existe; conviene no usar esos números como fuente de verdad.

## 9. Cambios fuera de alcance

- No se detectaron cambios de producción fuera del alcance declarado en los informes revisados. Se contrastó con las entradas de `AI_SESSION_LOG.md:1849-2050` de cada tarea, que coinciden con los informes.
- No hay `git` disponible en esta sesión para un diff exacto; la verificación es por lectura del árbol + bitácora.
- Nota: durante la revisión otro agente modificó `CustomerController.cs:1424` y `RevGruposEditModeTests.cs` (ambos dentro del ámbito revisado). No se editó ningún archivo de código en esta revisión: el único bug real encontrado ya estaba corregido en el árbol al cierre.

## 10. Verificación

- **Unity EditMode/PlayMode**: `NOT_RUN` (prohibición explícita; sin Unity en esta sesión).
- **Compilación**: no ejecutada en esta sesión (sin shell). Los informes declaran Roslyn PASS para REV_TURNO_DIA, REV_GRUPOS y REV_LUZ_COCINA; REV_EXPANSIONES y QA_TIENDA solo declaran verificación estática. Las APIs usadas por REV_EXPANSIONES (`FindObjectsByType`, `dynamicRoomBounds`, `RefreshInteriorRoomBounds`, `ApplyLockState`) existen en el árbol (Unity 6000.6.2f1).
- **Estático**: revisión cruzada de cada `archivo:línea` citado en los informes contra el código actual, búsqueda de llamadores de las firmas tocadas (`Plant`, `Harvest`, `PartySeatRoutine`, `LoadFromSaveData`, `TryBeginPayment`) en `Assets/_Projet/Scripts/Core/Editor/`.
