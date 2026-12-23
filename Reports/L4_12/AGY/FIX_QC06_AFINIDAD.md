# FIX_QC06_AFINIDAD

## Hallazgo atendido
QC-06 (`Reports/L4_12/AGY/QA_CLIENTES.md`): tres ganchos de `CharacterAffinityService` estaban definidos pero nunca se conectaban al runtime (`ComputeBaseAffinity`, `OnMemberSeated`, `OnMemberFinishedEating`), por lo que la afinidad solo subía por los eventos de entrega/servicio.

## Cambios aplicados

### `Assets/_Projet/Scripts/Customers/CustomerPartyController.cs`
- `NotifyMemberSeated(CustomerController member)`: tras marcar al miembro como sentado y actualizar `isSeated`, se conecta el hook con null-check:
  - `VillaDelChef.Save.CharacterAffinityService.Instance?.OnMemberSeated(member);`
- `NotifyMemberFinishedEating(CustomerController member = null)`: al registrar un miembro nuevo (dedupe por `HashSet.Add` + pertenencia al grupo), se conecta el hook con null-check:
  - `VillaDelChef.Save.CharacterAffinityService.Instance?.OnMemberFinishedEating(member);`
- `Setup(...)`: se agregó `InitializePartyAffinity()` en la inicialización de la relación del grupo (antes de iniciar la rutina de vida).
- `InitializePartyAffinity()` (nuevo método privado): para cada par de miembros del grupo, si el servicio existe y no hay afinidad previa (`HasAffinity == false`), calcula la base con `ComputeBaseAffinity(..., store: true)`. No sobrescribe afinidades existentes y no cambia fórmulas/valores.

## Restricciones respetadas
- Sin cambios en valores ni fórmulas de afinidad dentro de `CharacterAffinityService`.
- Null-checks en todos los puntos de conexión (`Instance` puede no existir; miembros/characterAppearance pueden ser null).
- No se tocaron archivos prohibidos por coordinación: `SaveManager.cs`, `SaveData*.cs`, `Table.cs`, `Chair.cs`, `ServiceRecoveryPresenter.cs`, `StoryEpisodeService.cs`, `PhoneUIController*.cs`.
- No se tocaron arte/PNG ni QuestSO.
- No se ejecutó Unity ni se usaron comandos git.

## Prueba EditMode agregada
`Assets/_Projet/Scripts/Core/Editor/Qc06AffinityHooksEditModeTests.cs` (`VDC_L4_12_QC06`)
- `QC06_NotifyMemberSeated_CallsAffinityService_WhenPartyBecomesFullySeated`: verifica que el hook se ejecuta al completar el asiento del grupo y aplica el +1 esperado por la fórmula existente.
- `QC06_NotifyMemberFinishedEating_CallsAffinityService_PerMember`: verifica conexión por miembro y que no duplica por notificación repetida del mismo miembro.
- `QC06_InitializePartyAffinity_ComputesBaseAffinity_WhenRelationMissing`: verifica inicialización de relación base cuando no existe.
- `QC06_InitializePartyAffinity_DoesNotOverwriteExistingAffinity`: verifica que no se sobrescribe afinidad existente.

## Verificación estática (sin Unity)
- Revisión de símbolos usados por grep: `OnMemberSeated`, `OnMemberFinishedEating`, `ComputeBaseAffinity`, `HasAffinity/SetAffinity/GetAffinity`, `CharacterAffinityService.Instance`, `CustomerController.characterAppearance/customerData/partyController/isPartyMember/OnSpawnFromPool`, `CharacterSO.characterID/displayName`, `SaveManager.ExistingInstance`.
- La compilación real en Unity no fue ejecutada (prohibido por encargo); queda pendiente de ejecución por Claude.
