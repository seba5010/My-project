# QA_MESAS_GRUPOS

## Alcance
- Auditoría en código (sin ejecutar Unity) de:
  - `Assets/_Projet/Scripts/Restaurant/Table.cs`
  - `Assets/_Projet/Scripts/Restaurant/Chair.cs`
  - `Assets/_Projet/Scripts/Customers/CustomerPartyController.cs`
  - `Assets/_Projet/Scripts/Managers/CustomerManager.cs`
- Contraste con AGENTS.md 4.6 y decisiones:
  - mesa 1x1 hasta 2 comensales, 2x2 hasta 4, larga 6 a 8;
  - sillas vinculadas a la mesa más cercana hasta su capacidad;
  - máximo 2 clientes simultáneos en niveles 1 y 2.

## Verificación por punto

### a) Un grupo no se sienta en mesa con menos sillas libres que integrantes ni comparte mesa con otro grupo
- `Table.CanAccommodateParty(int)` rechaza si la mesa está reservada/sucia/en limpieza/no disponible, si `partySize > Capacity`, o si hay menos sillas libres que integrantes (`Table.cs`).
- `Table.ReserveForParty(...)` vuelve a validar con `CanAccommodateParty`, marca `isReserved`, pone estado `Reserved` y ocupa solo sillas libres hasta `partySize`. Si no alcanza, el llamador cancela.
- `CustomerPartyController.PartyLifecycleRoutine()` obtiene mesa con `FindBestTableForParty()`, reserva, y si `assignedChairs.Count < PartySize` cancela la reserva y disuelve el grupo.
- `CustomerManager` solo admite grupos cuando `HasAvailableTableForParty(pSize)` y `TrySpawnCustomerParty(pSize)` pasan (admisión atómica por tamaño).
- `CustomerPartyController.FindBestTableForParty(int)` elige la mesa compatible de menor capacidad que pueda acomodar al grupo completo.
- **Resultado:** confirmado en código; no se observó ruta de asiento que comparta mesa reservada/ocupada o que reserve menos sillas que integrantes.

### b) Al irse el grupo se liberan todas las sillas y la reserva de limpieza
- `CustomerPartyController.ReleaseReservation()` llama a `Table.CancelPartyReservation(this)` y marca sucia la mesa solo cuando hubo servicio real.
- `DisbandPartyAndLeave()` libera reserva, limpia asignaciones y ordena salida de miembros originales.
- `Table.CancelPartyReservation(...)` elimina pedidos pendientes del grupo, libera ocupación de todas las sillas de la mesa, limpia `isReserved` e `isOrderTakingReserved`, y decide estado final (Dirty/WaitingFood/Available).
- **Bug confirmado y corregido (mínimo):** al cancelar un grupo en la rama no-sucia, podía quedar `currentCustomer` apuntando a un miembro del grupo y/o una `isCleaningReserved` huérfana. Eso podía dejar la mesa bloqueada (`BlocksBuilding` true) o con reserva de limpieza atascada.
- **Fix:** en `CancelPartyReservation` se limpia `currentCustomer` si pertenecía al grupo y, en la rama que vuelve a disponible/espera sin suciedad activa, se limpia `isCleaningReserved` y se fuerza `currentCustomer = null`.

### c) El límite de 2 clientes cuenta integrantes de grupo y no solo grupos
- `CustomerManager.ActiveCustomerCount` cuenta controladores activos en `activeCustomers` (cada integrante de grupo es un `CustomerController`).
- `CustomerManager.SpawnLimit` devuelve `min(2, maxSimultaneousCustomers)` cuando el nivel es <= 2.
- `CanAdmitCustomers(int count)` rechaza cuando `count > SpawnLimit - ActiveCustomerCount`.
- `TrySpawnCustomerParty` y `CreateSingleCustomerInstance` pasan por `CanAdmitCustomers`, por lo que grupos/individuales respetan el cupo por integrante.
- **Resultado:** confirmado en código; no se aplicó cambio.

### d) Vender o mover una mesa con comensales sentados no deja clientes flotando ni sillas reservadas para siempre
- `BuildManager` bloquea vender/almacenar/mover mesas con `Table.BlocksBuilding` (y también sillas ocupadas o con mesa bloqueada). No se editó `BuildManager` por estar fuera de alcance.
- `Table.BlocksBuilding` bloquea si hay estado no disponible, reserva, limpieza, cliente/grupo actual, pedidos pendientes, platos/servicio o sillas ocupadas.
- **Resultado:** la acción de vender/mover queda bloqueada en código para mesas ocupadas/reservadas/sucias; no se observó camino de mover/vender mesa con comensales sentados en los métodos auditados.
- **Bug confirmado lateral (mínimo, dentro de Table.cs):** `CancelCustomerReservation` removía el pedido antes de validar que la mesa no pertenecía a un grupo/otro cliente. Podía borrar un `pendingDinerOrder` de un miembro de grupo activo. Se reordenaron las guardas para salir antes en mesas de grupo o dueño distinto.

## Cambios aplicados
- `Assets/_Projet/Scripts/Restaurant/Table.cs`
  - `CancelPartyReservation`: limpia referencia de `currentCustomer` del grupo y evita reserva de limpieza huérfana al liberar a estado no sucio.
  - `CancelCustomerReservation`: guarda primero contra mesas con `currentParty` o dueño distinto antes de remover pedido.
- `Assets/_Projet/Scripts/Core/Editor/MesasGruposEditModeTests.cs` (nuevo)
  - Prueba capacidad 1x1/2x2/3x2/4x2.
  - Prueba que grupo no comparte mesa ni reserva sin sillas libres.
  - Prueba que cancelar grupo libera sillas y no deja reserva de limpieza atascada.
  - Prueba que cancelar grupo sin servicio deja mesa disponible y sin referencia de cliente.
  - Prueba que `CancelCustomerReservation` no borra pedido de grupo activo.
  - Prueba que el límite de nivel 1-2 cuenta integrantes (`ActiveCustomerCount`) y rechaza el tercer cliente.
  - Usa `MockSaveManager` (override de `SaveData/CurrentSave/MarkDirty/SaveGame`), sin `DontDestroyOnLoad`, sin `while` sin límite.

## No cambiado / fuera de alcance
- No se tocaron `QuestSO.cs`, `SaveData.cs`, arte, escenas, prefabs, ni fórmulas de precios/tiempos.
- No se ejecutó Unity ni tests (entorno sin ejecución Unity aquí).
- No se realizaron comandos git.
- `BuildManager.cs` no se modificó; solo se auditó para la ruta de vender/mover.

## Riesgos / pendientes
- No pude ejecutar EditMode tests en Unity en este entorno; la compilación real queda pendiente de correr por Claude/Unity.
- La prueba de límite usa reflexión para `SpawnLimit`/`CanAdmitCustomers` (métodos privados existentes) para validar la regla sin depender de BuildManager/tablas.
- Si se desea cobertura adicional de integración runtime, convendría un test/playmode separado para el flujo completo de `CustomerPartyController.Setup` + `CustomerController` (evitado aquí por efectos de corrutina/IA en EditMode).
