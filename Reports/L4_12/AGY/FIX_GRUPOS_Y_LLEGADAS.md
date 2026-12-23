# FIX_GRUPOS_Y_LLEGADAS

**Fecha:** 2026-12-23
**Tarea:** cerrar los pendientes de `QA_GRUPOS_CLIENTES.md` §2.5 (mesa servida que quedaba `Available`) y `MUSICA_AFINIDAD_COMENSALES.md` (preferencia leve de llegada por género musical).
**Restricciones respetadas:** sin ejecutar Unity; sin git de escritura; sin borrar archivos; sin tocar arte, escenas, `SaveData`, `QuestSO`, fórmulas de precios/tiempos, `Phone/` ni radio.

## Archivos editados

| Archivo | Cambio |
| :--- | :--- |
| `Assets/_Projet/Scripts/Restaurant/Table.cs` | `CancelPartyReservation` marca la mesa sucia si ya hubo servicio; nuevo helper privado `HasServedTableState`. |
| `Assets/_Projet/Scripts/Managers/CustomerManager.cs` | `SelectCustomerType` aplica la preferencia musical; nuevo helper privado estático `ApplyMusicPreferenceWeight`. |
| `Assets/_Projet/Scripts/Economy/MusicTasteTipPolicy.cs` | Nueva constante `ArrivalGenreWeightMultiplier = 1.25f`. |
| `Assets/_Projet/Scripts/Core/Editor/FixGruposYLlegadasEditModeTests.cs` | Pruebas nuevas (categoría `VDC_FIX_GRUPOS_LLEGADAS`). |
| `Reports/L4_12/AGY/FIX_GRUPOS_Y_LLEGADAS.md` | Este informe. |

`ServiceRecoveryPresenter.cs` no requirió cambios: la corrección se centralizó en `Table` para cubrir cualquier cancelación externa de la reserva.

## 1) Mesa de grupo servida que quedaba `Available`

### Diagnóstico verificado en código

- `ServiceRecoveryPresenter.ReleaseOnlyAffectedGroupMember` llama `table.CancelPartyReservation(table.currentParty)` cuando ya no queda otro miembro activo.
- `Table.CancelPartyReservation` limpiaba `currentParty/isReserved`, liberaba sillas y dejaba la mesa `Available` o `WaitingFood` según las comandas pendientes, **sin mirar los puestos ya servidos** (`surfaceSlots`, `placedDishes`, `servedDish`).
- Después, `CustomerPartyController.ReleaseReservation` retorna de inmediato porque `targetTable.currentParty != this`, por lo que nunca llegaba a ejecutar su `MarkDirty` de respaldo.
- Resultado: mesa `Available` con vajilla servida, reutilizable por clientes nuevos antes de limpiarse.

### Corrección

En `Table.CancelPartyReservation`, antes de remover las comandas del grupo:

1. Se calcula `hadService = HasServedTableState()` (plato servido, platos colocados, alguna plaza ocupada o comanda ya entregada).
2. Tras liberar la reserva y las sillas, si la mesa no estaba ya `Dirty/Cleaning` y **no quedan comandas sin servir de otros comensales**, se llama `MarkDirty()` en lugar de forzar `Available`.
3. Si quedan comandas sin servir (caso mixto excepcional), se conserva `WaitingFood` para no interrumpir el servicio ajeno; la mesa no queda reservada.

`MarkDirty` deja `needsCleaning = true`, transiciona las plazas a `EmptyDirty` y libera sillas, de modo que `StartCleaning` → `FinishCleaning` la devuelve a `Available`. La mesa nunca queda reservada para siempre: `currentParty`, `isReserved` e `isOrderTakingReserved` se limpian antes.

Sin servicio previo el comportamiento es idéntico al anterior (la mesa vuelve a `Available`), por lo que los flujos de reserva fallida y las pruebas existentes (`T4`, `T9`, `MesasHuerfanas`) conservan su resultado.

## 2) Preferencia leve de llegada según la música

- En `CustomerManager.SelectCustomerType` se consulta **una vez por llegada** (no por frame) `MusicTasteTipPolicy.IsRadioPlaybackEffective(out playingGenre)`, que cubre Radio Elqui (`UnifiedMusicHub`) y la música del equipo (`DeviceNowPlayingService`) y solo devuelve `true` con género conocido.
- Para cada tipo elegible se llama `ApplyMusicPreferenceWeight(w, playingGenre, c)`:
  - Si el peso es 0 (tipo bloqueado por reputación), permanece 0: la música no desbloquea arquetipos.
  - Resuelve gustos con `MusicTasteTipPolicy.ResolveGenres(null, customer)` (CustomerSO → respaldo de arquetipo).
  - Si `IsGenreCompatible(playingGenre, preferredGenres)`, multiplica por `ArrivalGenreWeightMultiplier` (1.25x).
- Sin música, sin género conocido, sin gustos o sin coincidencia el peso no cambia.
- No se altera la admisión: `SpawnLimit` sigue limitando a 2 clientes en niveles 1 y 2 (`CanAdmitCustomers` es la única puerta), y el reparto de tipos no crea instancias extra.

## Pruebas nuevas

`Assets/_Projet/Scripts/Core/Editor/FixGruposYLlegadasEditModeTests.cs`:

1. `RescateDePedido_UltimoMiembroDeGrupo_MesaQuedaSuciaYLimpia`: reproduce la llamada real a `ServiceRecoveryPresenter.ReleaseOnlyAffectedGroupMember` con un puesto servido; exige `Dirty + needsCleaning`, sillas libres y ciclo de limpieza hasta `Available`.
2. `CancelacionDeGrupoSinServicio_MesaQuedaDisponible`: sin servicio no se ensucia la mesa.
3. `PesoDeLlegada_GeneroMusicalConocido_PrefiereTiposAfines`: jazz sube el peso de un arquetipo Gourmet, rock no, sin música no cambia y peso 0 sigue 0.
4. `PesoDeLlegada_GustosDelCustomerSO_PrioritariosSobreArquetipo`: el gusto explícito del `CustomerSO` manda sobre el respaldo del arquetipo.
5. `MultiplicadorDeLlegada_EsLeve`: la constante es mayor que 1 y como máximo 1.5.

Todos los miembros usados se verificaron con `grep`: `Table.ReserveForParty/CancelPartyReservation/StartCleaning/FinishCleaning/surfaceSlots/currentParty/isReserved/needsCleaning/tableState/chairs`, `TableSurfaceSlot.slotId/servingState/IsOccupied`, `TableSlotServingState`, `Chair.isOccupied/attachedTable`, `CustomerPartyController.members/assignedChairs`, `CustomerController.assignedTable/assignedChair/partyController/isPartyMember`, `CustomerSO.archetype/preferredMusicGenres`, `MusicTasteTipPolicy.ArrivalGenreWeightMultiplier/ResolveGenres/IsGenreCompatible/IsRadioPlaybackEffective`. Los métodos privados (`ServiceRecoveryPresenter.ReleaseOnlyAffectedGroupMember`, `CustomerManager.ApplyMusicPreferenceWeight`) se invocan por reflexión con `Assert.IsNotNull` previo. No se usa `GetInstanceID` y todas las variables están declaradas.

## Verificación y pendientes

- **Estado de ejecución:** `NOT_RUN` (sin Unity en esta sesión). Las pruebas quedan listas para que Claude las corra en EditMode/batchmode.
- El `.meta` del archivo de prueba nuevo lo generará Unity al importar; no se creó a mano.
- Los dos informes de origen (`QA_GRUPOS_CLIENTES.md`, `MUSICA_AFINIDAD_COMENSALES.md`) no se editaron por restricción de archivos de esta tarea; sus pendientes quedan cubiertos por este informe.
- Sigue documentado (fuera de alcance) que `Table.MarkDirty` no limpia `currentParty` cuando lo invoca un tercero directamente; en la ruta corregida la reserva se limpia antes de `MarkDirty`, por lo que no se reproduce.
