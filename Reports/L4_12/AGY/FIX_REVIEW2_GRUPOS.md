# FIX REVIEW2 - Grupos / afinidad / tutorial

Fecha: 2026-12-20
Alcance: corrección estática (sin ejecutar Unity ni pruebas) de hallazgos 3, 4 y 5 de `Reports/L4_12/AGY/REVIEW_CAMBIOS_2.md`.

## Hallazgos corregidos

### 3) Alta - grupo sin receta dejaba mesa reservada
- **Causa:** en `CustomerController.LeaveRestaurantRoutine()` la notificación al `CustomerPartyController` solo se hacía cuando `hadEaten == true`. En el caso de receta nula (el cliente sale por `LeaveRestaurantRoutine` sin comer), ningún miembro evaluaba el cierre del grupo y la mesa quedaba con `currentParty`/`isReserved`.
- **Fix:** al salir un miembro de grupo se notifica siempre a `partyController.NotifyMemberFinishedEating(this, hadEaten)` (si el grupo no está finalizado). La bandera `hadEaten` solo controla la afinidad; la evaluación de "todos se fueron" se ejecuta igual.
- **Efecto:** cuando todos los miembros abandonan (hayan comido o no), `CustomerPartyController` detecta que no quedan miembros pendientes (todos en `Leaving` o resueltos) y libera la reserva/mesa (`CancelPartyReservation` + `MarkDirty`).
- **Sin afinidad por no comer:** la notificación con `hadEaten == false` no suma afinidad.

### 4) Media - afinidad de "comer juntos" solo entre parejas que AMBAS comieron
- **Causa:** `CharacterAffinityService.OnMemberFinishedEating` otorgaba +2 a todos los pares del grupo cuando cualquier miembro terminaba, incluso si el otro no había comido (ej. B/C sin plato).
- **Fix:**
  - `CustomerController` expone `HadEatenMeal` (público, se pone en `true` al completar la comida/pago o al salir habiendo estado en `Eating/Paying`; se resetea en pool).
  - `LeaveRestaurantRoutine` marca `HadEatenMeal = true` si `hadEaten` es verdadero.
  - `CharacterAffinityService.OnMemberFinishedEating` retorna si el miembro que terminó no comió y solo aplica +2 a pares donde `mA.HadEatenMeal && mB.HadEatenMeal`.
  - `CustomerPartyController.NotifyMemberFinishedEating(..., bool hadEaten = true)` solo registra afinidad cuando `hadEaten` es `true`; siempre evalúa liberación del grupo.
- **Resultado:** en un trío A/B/C donde solo A comió, no se suma afinidad para B-C ni para pares con miembro que no comió.

### 5) Baja - flecha del tutorial hija de PhoneTab desplaza layout
- **Fix:** la flecha UI (`TutorialOpenArrow`) creada en `TutorialTargetIndicator.PointToUITransform` recibe `LayoutElement` con `ignoreLayout = true` (igual que la insignia), evitando que el `HorizontalLayoutGroup` de `PhoneTab` la mida o desplace icono/texto.

## Tests actualizados
- `Assets/_Projet/Scripts/Core/Editor/Qc06AffinityHooksEditModeTests.cs`
  - Se actualizó `QC06_NotifyMemberFinishedEating_CallsAffinityService_PerMember` para marcar ambos miembros como `HadEatenMeal = true` (regla: ambos deben haber comido).
  - **Nuevo:** `QC06_MemberLeavesWithoutRecipe_ReleasesPartyTableReservation` (caso de grupo que sale sin receta / sin comer: libera reserva/mesa y no suma afinidad).
  - **Nuevo:** `QC06_PartialService_OnlyBothEatenPairsGainAffinity` (trío A come, B/C no: no suma B-C ni pares con no-comidos).
  - Solo miembros públicos; cada variable declarada antes de uso.

## Verificación estática (grep)
- `HadEatenMeal` definido/reset/asignado en `CustomerController` y usado en `CharacterAffinityService`.
- `NotifyMemberFinishedEating(CustomerController member = null, bool hadEaten = true)` en `CustomerPartyController`.
- Llamadas de controlador: `NotifyMemberFinishedEating(this, HadEatenMeal)` (flujo pago) y `NotifyMemberFinishedEating(this, hadEaten)` (salida).
- `ignoreLayout = true` en flecha de tutorial (`TutorialTargetIndicator`).

## Restricciones respetadas
- No se tocó: `OrderBoardService.cs`, `OrderBoardInitializer.cs`, `RestaurantBootstrap.cs`.
- No se ejecutó Unity.
- No se realizaron acciones git (`commit/push/reset/checkout/clean/stash/add`), ni borrados, ni instalaciones, ni cambios de arte.
