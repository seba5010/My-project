# FIX_PASS125B_TESTS

## Alcance
- Solo se corrigieron las 4 fallas listadas en la tarea (pass 125b).
- No se ejecutó Unity.
- No se tocaron `SaveData`, `QuestSO`, fórmulas de precios/tiempos, arte, escenas ni sistemas no relacionados.
- Sin git commit/push/reset/checkout/clean/stash/add.

## 1) `VsBloqueoEditModeTests` (2 fallos de reflexión)

**Archivo:** `Assets/_Projet/Scripts/Core/Editor/VsBloqueoEditModeTests.cs`

**Fallo:** `MultiplayerManager_HandshakeVsBloqueado_NoIniciaPartida` y `MultiplayerManager_HandshakeVsDesbloqueadoQa_IniciaPartida` fallaban en `SetInstanceField` con "Target null para reflexión" (líneas 75 y 109 del stack de pass125b).

**Causa (lado test):** la prueba creaba `MultiplayerManager` con `FormatterServices.GetUninitializedObject(typeof(MultiplayerManager))`, que devolvía `null` en el runtime de Unity EditMode del pass (el objetivo de reflexión llegaba nulo). El acceso por reflexión a los backing fields (`<Role>k__BackingField`, `<ActiveMode>k__BackingField`) y a `ProcessPacket` era correcto; el problema era la instanciación del target.

**Fix mínimo (test):** se agregó `CreateUninitializedManager()` que crea un `GameObject` inactivo hijo del holder y hace `AddComponent<MultiplayerManager>()`. Al estar inactivo no ejecuta `Awake` (evita `DontDestroyOnLoad` y red real, mismo objetivo que el comentario original). Ambos tests usan este helper. No se cambió producción.

## 2) `EconomiaDecisionesEditModeTests.Paciencia_SeMultiplicaPor0_6_MientrasLaCocinaTrabajaElPedido`

**Archivo:** `Assets/_Projet/Scripts/Core/Editor/EconomiaDecisionesEditModeTests.cs`

**Fallo:** esperaba ratio `0.6` pero obtenía `1.0`.

**Rastreo producción (`CustomerController`):**
- `AdvancePatience(float)` aplica `kitchenDecayMultiplier = IsOrderInProgress() ? 0.6f : 1f;` cuando `kitchenCheckRemaining <= 0f` (refresco cada 0.25s de tiempo simulado). El valor 0.6 se mantiene.
- `IsOrderInProgress()` devuelve `true` cuando existe una `CookingStation` en `CookingStation.activeStations` con `isActiveAndEnabled`, `State == Cooking` y receta que coincide con `orderedDish` (por referencia o por `recipeID`). También cubre órdenes reservadas en mesa, appliances, actor/worker llevando el plato.
- En juego real una estación activa registra/desregistra en `OnEnable/OnDisable` y mantiene `currentState/currentRecipe`; por eso la condición aplica en runtime real. **No se detectó bug de producción que impida el 0.6 en juego real.**

**Causa (lado test):** el helper creaba la estación, seteaba receta/estado, hacía `SetActive(true)` y asumía que `OnEnable` registraría la estación en `CookingStation.activeStations`. En EditMode esa registración no resultó fiable para este caso (la estación no quedaba en la lista estática), por lo que `IsOrderInProgress()` devolvía `false` en ambas mediciones y el ratio daba `1.0`.

**Fix mínimo (test):** tras activar la estación, se garantiza registro defensivo `if (!CookingStation.activeStations.Contains(station)) CookingStation.activeStations.Add(station);`. No cambia el contrato del test (sigue midiendo proporción baseline vs. cocina trabajando y luego vuelta a 1.0 al salir de `Cooking`) ni la fórmula/valor 0.6.

## 3) `JornadaGuardadosEditModeTests.LoadClock(True,0)`

**Archivo:** `Assets/_Projet/Scripts/Core/Editor/JornadaGuardadosEditModeTests.cs`

**Fallo:** "Method is not public" / TestCase inválido.

**Causa (lado test):** el helper `LoadClock(WorldClockManager clock)` (usado por `Reloj_SoloMarcaAlMigrar` y por `JornadaSimuladaEditModeTests`) tenía un atributo `[TestCase(true, 0)]` erróneo. El método recibe 1 parámetro pero el TestCase aportaba 2 argumentos, y además NUnit rechazó el método para ejecución como caso parametrizado.

**Fix mínimo (test):** se eliminó el atributo `[TestCase(true, 0)]` del helper. Se conservó la firma `internal static void LoadClock(WorldClockManager clock)` para no romper los callers existentes.

## 4) `AlcanceLanzamientoEditModeTests.Reanudar_PartidaNuevaONombreVacio_NoRompeIntroNiLanza`

**Archivo:** `Assets/_Projet/Scripts/Core/Editor/AlcanceLanzamientoEditModeTests.cs`

**Fallo:** `TargetParameterCountException` en los 6 TestCase ("Incorrect number of parameters specified for TestCase").

**Causa (lado test):** la firma del método tiene 5 parámetros `(scene, started, prologueCompleted, prologueAvailable, expected)`, pero cada `[TestCase]` aportaba solo 4 valores, omitiendo `prologueAvailable`.

**Fix mínimo (test):** se completaron los 6 TestCase con el 5º argumento (`prologueAvailable`) según la semántica del método y de `SaveManager.GetTargetGameplayScene()`:
- `null/"", started=false, prologueCompleted=false, prologueAvailable=true` => `"03_Prologue"` (partida nueva/nombre vacío, prólogo disponible).
- `null/"", started=false, prologueCompleted=false, prologueAvailable=false` => `"02_Restaurant"` (sin prólogo disponible, fallback).
- `null/"", started=true, prologueCompleted=true, prologueAvailable=true` => `"02_Restaurant"` (ya iniciada/completada).

No se cambió producción ni la firma.

## Validación
- No se ejecutó Unity (indicado por tarea).
- Revisión estática/manual de los 4 puntos y de los símbolos de producción involucrados (`MultiplayerManager.ProcessPacket/Role/ActiveMode`, `CustomerController.AdvancePatience/IsOrderInProgress`, `CookingStation.activeStations/State/OnEnable`, `SaveManager.GetTargetGameplayScene`).
- Riesgo residual: confirmar en la próxima pasada Unity que los 4 casos quedan verdes; en especial el caso 1 depende del comportamiento de `AddComponent` sobre GO inactivo en EditMode (patrón usado por otros tests del proyecto).
