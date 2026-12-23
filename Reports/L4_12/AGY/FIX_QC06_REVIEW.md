# FIX QC-06 (Review 2026-12-20) — Hallazgos 6 y 7

## Alcance
- Sin Unity.
- No se tocó `BuildManager.cs`, arte, escenas ni configuración.
- No se ejecutaron comandos git de commit/push/reset/checkout/clean/stash/add.

## Hallazgo 6 — No sumar afinidad de "comer juntos" si el miembro no comió
**Problema:** en `CustomerController.LeaveRestaurantRoutine()` se llamaba a `partyController.NotifyMemberFinishedEating(this)` durante la salida de un miembro de grupo aunque `hadEaten` fuera `false` (abandono por paciencia sin comer). Eso otorgaba +2 por miembro al disolverse el grupo.

**Corrección:**
- `Assets/_Projet/Scripts/Customers/CustomerController.cs`
  - En la rama de salida de miembros de grupo, la notificación ahora se hace solo cuando `hadEaten == true`:
  - `if (hadEaten && partyController != null && !partyController.hasFinishedEating) { partyController.NotifyMemberFinishedEating(this); }`
- Se mantiene la semántica existente de finalización del grupo: `CustomerPartyController.NotifyMemberFinishedEating(...)` ya considera como "done" a miembros en `CustomerState.Leaving`, por lo que no se bloquea el cierre de la partida.

## Hallazgo 7 — Bono de sentarse para TODAS las parejas una sola vez
**Problema:** `OnMemberSeated` en `CharacterAffinityService` solo aplicaba bono cuando `party.isSeated` ya era `true` y lo daba entre el miembro que llegaba y los demás, dejando fuera parejas según el orden de llegada (en trío A,B,C solo A-C y B-C; en grupo grande faltaban parejas).

**Corrección:**
- `Assets/_Projet/Scripts/Customers/CustomerPartyController.cs`
  - `NotifyMemberSeated` detecta la transición `!wasSeated && isSeated` (grupo completamente sentado).
  - Solo en esa transición llama a `CharacterAffinityService.OnPartyFullySeated(this)`.
  - No se aplica bono antes de que el grupo esté completo y no se duplica en notificaciones posteriores.
- `Assets/_Projet/Scripts/Save/CharacterAffinityService.cs`
  - Se reemplaza `OnMemberSeated(CustomerController)` por `OnPartyFullySeated(CustomerPartyController)`.
  - El método aplica `ModifyAffinity(+1)` a **todas las parejas** del grupo (`i < j`) una sola vez, con guardas nulas y de `isSeated`.
- Verificación por grep: no quedan referencias a `OnMemberSeated` en `.cs`.

## Tests actualizados/agregados
Archivo: `Assets/_Projet/Scripts/Core/Editor/Qc06AffinityHooksEditModeTests.cs` (solo miembros públicos de test, variables declaradas antes de uso).

- Actualizado mensaje de `QC06_NotifyMemberSeated_CallsAffinityService_WhenPartyBecomesFullySeated` para reflejar `OnPartyFullySeated`.
- Agregado `QC06_SeatedAffinityBonus_AppliesToAllPairsOnce_WhenGroupBecomesFullySeated`:
  - Trío A/B/C; tras sentar A y B no hay bono; al sentar C (grupo completo) todas las parejas reciben +1 (A-B, A-C, B-C).
  - Repetir notificación no duplica el bono.
- Agregado `QC06_DisbandWithoutEating_DoesNotGrantFinishedEatingAffinity`:
  - Grupo sentado (+1 precondición), luego ambos miembros pasan a `Leaving` y se llama `DisbandPartyAndLeave()` sin notificar comida.
  - La afinidad no aumenta (no se suma bono de "comer juntos").

## Validación estática realizada
- Revisión manual de los flujos modificados en `CustomerController`, `CustomerPartyController` y `CharacterAffinityService`.
- `grep` de símbolos usados/renombrados (`OnPartyFullySeated`, ausencia de `OnMemberSeated`, `seatedMembers`, estados `Leaving/WaitingForFood`).
- No se ejecutaron tests de Unity/EditMode (Unity no ejecutado por instrucción).
