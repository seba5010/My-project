# FIX_PASS107_MISIONES

## Alcance
- Reporte de pass 107 revisado: `Reports/L4_12/pass107/editmode.xml`.
- Fallas objetivo (2):
  - `VillaDelChef.EditorTests.FirstSessionFlowTests.FirstSession_NewSave_TutorialEvents_Story01Claim_ReachesLevel2` (línea 288)
  - `VillaDelChef.EditorTests.QaTelMisionesRecetarioEditModeTests.CityLockedQuest_IsNotClaimableInPhoneMissions` (línea 231)
- No se ejecutó Unity.
- No se editó `QuestSO.cs` ni `SaveData` ni fórmulas de precios/tiempos.
- No se hicieron cambios en arte/escenas/prefabs.

## Hallazgos

### 1) FirstSessionFlowTests.FirstSession_NewSave_TutorialEvents_Story01Claim_ReachesLevel2
- **Síntoma (XML):** `readyToClaimFired` era `False` al esperar `OnQuestReadyToClaim` al alcanzar 3/3 (`story_01_abrir`).
- **Código de producción revisado:** `QuestManager.ApplyQuestProgress` (`Assets/_Projet/Scripts/Managers/QuestManager.cs`) tiene una defensa intencional anti-duplicado por frame:
  - guarda `lastProgressFrame/type/target/amount/linked` y retorna si llega el mismo progreso en el mismo frame (comentario "Defensa ante doble emisión del mismo progreso en el mismo frame").
  - `IsReadyToClaim` y el disparo de `GameEvents.TriggerQuestReadyToClaim` siguen correctos.
- **Validación cruzada:** la defensa está cubierta por `QuestClaimFlowEditModeTests.DuplicateQuestProgressEvent_SameFrame_DoesNotDoubleCount` (`[Category("QA_MISIONES_COBRO")]`), que espera que un evento duplicado en el mismo frame NO cuente dos veces.
- **Causa real:** el test simulaba 3 servicios en un `for` dentro del mismo frame de EditMode (`Time.frameCount` no avanza). Cada iteración disparaba `TriggerQuestProgressMade(ServeCustomers, "", 1)` con los mismos parámetros; la defensa anti-duplicado (correcta para doble emisión real) colapsaba las iteraciones 2 y 3. El test no representaba eventos distintos en frames/eventos separados.
- **Clasificación:** bug en la prueba por incompatibilidad con la defensa anti-duplicado same-frame (no en producción). No se debilitó la intención: sigue exigiendo 3 servicios => misión lista para cobrar.

**Cambio aplicado (mínimo, solo test):**
- `Assets/_Projet/Scripts/Core/Editor/FirstSessionFlowTests.cs`
  - Se resetea el guard de dedupe (`lastProgressFrame = -1` vía reflexión) después de cada progreso simulado del loop, para modelar servicios/progresos distintos en EditMode.
  - Se agregó helper privado `ResetQuestProgressDedupeGuard(QuestManager)`.
  - No se cambió ninguna aserción ni el flujo esperado.

### 2) QaTelMisionesRecetarioEditModeTests.CityLockedQuest_IsNotClaimableInPhoneMissions
- **Síntoma (XML):** la tarjeta `QuestCard_daily_city_bound` era `null` al abrir la pestaña Diarias con ciudad bloqueada.
- **Código de producción revisado:** `PhoneUIController.Missions.cs`
  - `CanClaimMissionInPhone` retorna `false` si ciudad bloqueada y misión diaria de ciudad (`IsCityBoundDailyQuest`).
  - `GetClaimableMissionsCount` excluye esas misiones.
  - `GetPendingDailyMissionsCount` excluye esas misiones ("no cuentan como pendientes imposibles").
  - `FilterMissionsForTab` (pestaña Diarias) oculta explícitamente diarias de ciudad no completadas cuando la ciudad está bloqueada (`if (!q.isCompleted && IsCityAccessLockedForPhone() && QuestManager.IsCityBoundDailyQuest(q.questData)) break;`).
- **Validación cruzada:** `QuestClaimFlowEditModeTests.CityBoundDailyQuest_WhenCityLocked_IsNotCountedAsPending` (`[Category("QA_MISIONES_COBRO")]`) ya afirma el comportamiento intencional: no cuenta como pendiente y no aparece en la lista pendiente/filtrada.
- **Causa real:** expectativa desactualizada en el test. El test asumía el comportamiento anterior ("la card aparece pero sin botón Cobrar"), pero la corrección QA_MISIONES_COBRO fijó el comportamiento más seguro/consistente: la diaria de mapa/ciudad bloqueada se oculta de la lista de Diarias y no es cobrable.
- **Clasificación:** bug en la prueba (expectativa contradictoria con el comportamiento QA_MISIONES_COBRO ya cubierto por otro test). No se debilitó la seguridad: se mantienen asserts de "no cobrable" y "conteo cobrable = 0", y se actualiza la expectativa UI para exigir que no aparezca en la lista.

**Cambio aplicado (mínimo, solo test):**
- `Assets/_Projet/Scripts\Core/Editor\QaTelMisionesRecetarioEditModeTests.cs`
  - Se reemplazó `Assert.IsNotNull(card)` + ausencia de botón por `Assert.IsNull(card, ...)` alineado con `FilterMissionsForTab` y con `QuestClaimFlowEditModeTests`.
  - Se conservaron las aserciones centrales: `IsCityBoundDailyQuest == true`, `CanClaimMissionInPhone == false`, `GetClaimableMissionsCount == 0`.

## Archivos modificados
- `Assets/_Projet/Scripts/Core/Editor/FirstSessionFlowTests.cs`
- `Assets/_Projet/Scripts/Core/Editor/QaTelMisionesRecetarioEditModeTests.cs`
- `Reports/L4_12/AGY/FIX_PASS107_MISIONES.md` (este informe)

## No modificado (por restricción / no necesario)
- `QuestSO.cs` (prohibido)
- `SaveData` (prohibido)
- `QuestManager.cs` (sin cambio; defensa anti-duplicado es intencional y está cubierta)
- `PhoneUIController*.cs` (sin cambio; filtro/claim de ciudad bloqueada es intencional y está cubierto)

## Riesgo residual / pendiente
- No ejecuté EditMode/PlayMode en Unity (restricción del encargo). Queda pendiente correr al menos:
  - `VillaDelChef.EditorTests.FirstSessionFlowTests`
  - `VillaDelChef.EditorTests.QaTelMisionesRecetarioEditModeTests`
  - `VillaDelChef.EditorTests.QuestClaimFlowEditModeTests` (regresión de la defensa anti-duplicado y filtro de ciudad bloqueada)
- Si en runtime real aparecieran dobles emisiones de `OnQuestProgressMade` con parámetros idénticos en frames distintos (no el caso cubierto), la defensa actual solo cubre el mismo frame; no lo observé en código y no lo cambié por ser fuera de alcance/riesgoso.
