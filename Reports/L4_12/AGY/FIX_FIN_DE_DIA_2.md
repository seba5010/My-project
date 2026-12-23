# FIX_FIN_DE_DIA_2 — L4-12 (Hallazgos 7 y 8)

**Fecha:** 2026-12-21  
**Alcance:** corrección mínima de los hallazgos 7 y 8 de `Reports/L4_12/AGY/AUDIT_FIN_DE_DIA.md`.  
**Restricciones respetadas:** no se ejecutó Unity; no se tocaron `SaveManager.cs`, `BuildManager.cs` ni `OrderBoardService.cs`; no se usaron comandos git destructivos (`commit/push/reset/checkout/clean/stash/add`); no se borraron archivos; no se instaló nada; no se tocó arte.

## Hallazgo 7 — `DayStatsTracker.Initialize()` no re-suscribía eventos si `initialized` ya era `true`

**Archivo:** `Assets/_Projet/Scripts/Managers/DayStatsTracker.cs`

**Cambio mínimo:** `Initialize()` ahora hace la suscripción de forma idempotente:
- Desuscribe `HandleCustomerServed`, `HandleQuestProgressMade`, `HandleMiracleActivated` y `HandleCoinsEarned` antes de volver a suscribirlos.
- Vuelve a suscribirlos y marca `initialized = true`.

Esto repara suscripciones perdidas tras recargas/desuscripciones parciales cuando `initialized` ya era `true`, sin duplicar handlers (el patrón `-=`/`+=` evita duplicados).

**Miembros verificados con grep:** `GameEvents.OnCustomerServed`, `GameEvents.OnQuestProgressMade`, `MiracleManager.OnMiracleActivated`, `EconomyManager.OnCoinsEarned`, `HandleCustomerServed`, `HandleQuestProgressMade`, `HandleMiracleActivated`, `HandleCoinsEarned`, `Initialize`, `AttachOperatingManager`.

## Hallazgo 8 — cierre completo (`Closing -> Closed`) no guardaba al completar

**Archivo:** `Assets/_Projet/Scripts/Managers/RestaurantOperatingManager.cs`

**Cambio mínimo:**
- Se agregó `private int lastPersistFrame = -1;` para rastrear el último frame en que se guardó.
- `PersistState()` registra `lastPersistFrame = Time.frameCount` después de `SaveGame()` (solo cuando efectivamente hay `SaveManager` + `SaveData`).
- `CompleteCloseIfEmpty()`, al completar la transición `Closing -> Closed`, llama `SaveManager.Instance?.SaveGame()` una sola vez y solo si `lastPersistFrame != Time.frameCount` (null-safe, sin doble guardado en el mismo frame).

Esto cubre el caso donde la admisión ya se había persistido al entrar en `Closing` (mismo `isOpen=false`, sin cambio de admisión) pero faltaba un guardado explícito al cierre completo.

**Miembros verificados con grep:** `CompleteCloseIfEmpty`, `PersistState`, `SaveGame`, `SaveManager.Instance`, `SetOperatingPhase`, `RestaurantOperatingState.Closing/Closed`, `HasActiveCustomers`, `ReevaluateOperatingState`, `lastPersistFrame`, `Time.frameCount`.

## Tests EditMode agregados

**Archivo:** `Assets/_Projet/Scripts/Core/Editor/FinDeDiaFix2EditModeTests.cs`  
**Categoría:** `VDC_L4_12_FIN_DE_DIA_FIX2`

1. `DayStatsTracker_Initialize_ReparaSuscripcionesCuandoInitializedYaEraTrue`  
   Simula suscripciones perdidas con `initialized` ya en `true` (limpia los eventos estáticos), confirma que los contadores no suben antes de reparar, llama `Initialize()` y verifica que `CustomersServed`, `QuestsProgressed` y `MiraclesUsed` vuelven a recibir eventos.
2. `DayStatsTracker_Initialize_NoDuplicaSuscripcionesAlReparar`  
   Llama `Initialize()` repetidas veces y verifica que cada evento incrementa una sola vez.
3. `RestaurantOperatingManager_CompletarCierre_GuardaUnaVezAlPasarDeClosingAClosed`  
   Abre restaurante, lo cierra con cliente activo (`Open -> Closing`, guarda 1 vez), simula frontera de frame (`lastPersistFrame = -1`) y llama `ReevaluateOperatingState()` tras retirar clientes; verifica transición a `Closed` y exactamente 1 guardado adicional por el cierre completo.
4. `RestaurantOperatingManager_CompletarCierre_NoGuardaDosVecesEnElMismoFrame`  
   Mismo flujo pero sin cambiar de frame: verifica que el cierre completo no genera un segundo guardado en el mismo frame.

Notas de tests:
- Solo usan miembros públicos de producción para las acciones/asserts (`Initialize`, `OpenRestaurant`, `CloseRestaurant`, `ReevaluateOperatingState`, `State`, contadores de `DayStatsTracker`, eventos `GameEvents.Trigger*`).
- Todas las variables están declaradas antes de usarse.
- No usan corrutinas ni `WaitForEndOfFrame` (compatibles con EditMode).
- Usan `MockSaveManager` (override de `CurrentSave/SaveData/MarkDirty`, sin tocar `SaveManager.cs`) y ruta de guardado de prueba aislada (`SetSaveFilePathForTests`).

## Validación

- **Grep:** confirmado que los miembros modificados/usados existen en los archivos objetivo.
- **Unity/tests:** no ejecutados (restricción del pedido: no ejecutar Unity).
- **Compilación en Unity:** no verificada por la misma restricción; cambios limitados y alineados con APIs existentes.

## Archivos tocados

- `Assets/_Projet/Scripts/Managers/DayStatsTracker.cs`
- `Assets/_Projet/Scripts/Managers/RestaurantOperatingManager.cs`
- `Assets/_Projet/Scripts/Core/Editor/FinDeDiaFix2EditModeTests.cs` (nuevo test)
- `Reports/L4_12/AGY/FIX_FIN_DE_DIA_2.md` (este informe)
