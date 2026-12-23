# FIX_QC07_QC04 — Correcciones QC-07 y QC-04

## Alcance
Corrección mínima solicitada (sin tocar arte/PNG, QuestSO, SaveData, Radio Elqui ni ejecutar Unity).

## QC-07 — Table.cs / Chair.cs (sillas huérfanas / mesa llena)

**Problema**
- `Table.RegisterChair()` rechazaba por capacidad sin orientar ni vincular, y no había retry al liberar capacidad.
- `Chair.AutoDetectAdjacentTable()` usaba orden fijo de vecinos, no elegía la mesa más cercana y, si no lograba vincular, dejaba la silla sin orientación por defecto válida.

**Cambios**
- `Chair.AutoDetectAdjacentTable()`:
  - recopila mesas adyacentes únicas (8 vecinos) y las ordena por distancia al centro de la mesa (más cercana primero);
  - intenta registrar en ese orden;
  - si ninguna mesa acepta (todas llenas), deja la silla **desvinculada** pero **orientada hacia la mesa adyacente más cercana** (`UpdateChairFacing`);
  - si no hay mesa adyacente, deja la silla **desvinculada** con orientación frontal por defecto válida (`ApplyRotationVisuals(0)`), respetando regla 4.7 (nunca rotar transform en Z).
  - limpia referencias obsoletas (`attachedTable` no registrada).
- `Chair.Start()/Setup()`: garantizan orientación por defecto cuando la silla queda sin mesa (`EnsureDefaultFacingWhenUnlinked`).
- `Table.RegisterChair()`: si la mesa está llena, no vincula, pero orienta la silla huérfana hacia esa mesa como fallback seguro.
- `Table.AutoDetectAdjacentChairs()`: cuando la mesa está llena, en vez de cortar, pide a sillas huérfanas adyacentes reevaluar su mesa más cercana (`chair.AutoDetectAdjacentTable()`), permitiendo vinculación a otra mesa con capacidad u orientación a la más cercana.
- `Table.UnregisterChair()`: al liberar capacidad (y sin destrucción), reintenta adopción de sillas adyacentes huérfanas (`AutoDetectAdjacentChairs()`), cubriendo el caso “reintentar vincularse cuando se libera capacidad”.
- El caso “mover/colocar mesa” queda cubierto por `Table.Setup()` → `AutoDetectAdjacentChairs()`.

**Cumplimiento AGENTS 4.7**
- No se rota `transform` en Z; se usa `ApplyRotationVisuals(...)` / `UpdateWorldPosition()`.

## QC-04 — ServiceRecoveryPresenter.cs (rescate en grupo)

**Problema**
- `ExecuteNotifyPolitely()` liberaba toda la mesa de grupo vía `CancelCustomerReservation()` y luego `ReleaseTableReference()`.
- `ExecutePostponeWithoutPenalty()` dejaba la mesa en `Reserved` sin liberador.

**Cambios**
- `ExecuteNotifyPolitely()`:
  - si es mesa/grupo (`isPartyMember`/`isParty`/`currentParty`), solo libera el pedido y la **silla del cliente afectado** (`ReleaseOnlyAffectedGroupMember`); no cancela/resetea la mesa completa mientras queden miembros activos;
  - si era el último miembro activo, cancela la reserva de grupo/cliente de forma segura;
  - si no es grupo, mantiene `CancelCustomerReservation()`.
- `ExecutePostponeWithoutPenalty()`:
  - mantiene extensión de paciencia y reserva inmediata;
  - agrega `ReleaseReservationWhenCustomerLeavesOrExpires(...)` (corutina) que vigila y libera la reserva cuando el cliente **expira paciencia** o **se va** (`Leaving`/inactivo), evitando `Reserved` huérfano.
  - la liberación valida contexto (misma mesa/cliente o contexto de grupo) para no pisar mesas reutilizadas.

## Pruebas EditMode agregadas
Archivo: `Assets/_Projet/Scripts/Core/Editor/Qc07Qc04ServiceAndChairEditModeTests.cs`

- `QC07_ChairWithoutAdjacentTable_DefaultFrontAndUnlinked`
- `QC07_FullTable_ExtraChairStaysUnlinkedButFacesNearestTable`
- `QC07_CapacityFrees_OrphanChairRetriesAndLinks`
- `QC07_TableSetupMove_AdoptsOrphanChairNearby`
- `QC04_NotifyPolitely_OnGroup_ReleasesOnlyAffectedMemberChair`
- `QC04_PostponeWithoutPenalty_ReleasesReservationWhenCustomerLeaves`

## Validación
- No se ejecutó Unity (por instrucción).
- Revisión estática de sintaxis/llaves/usings en archivos tocados (balance de llaves verificado por inspección del diff y estructura de métodos).
- No se modificó formato de guardado, no se tocaron PNG/arte/QuestSO, no se hicieron operaciones git.
