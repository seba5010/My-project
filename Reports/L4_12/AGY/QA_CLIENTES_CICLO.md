# QA_CLIENTES_CICLO — Revisión, Corrección y Pruebas del Ciclo de Clientes

## 1. Alcance Revisado
Se auditó el ciclo completo del comensal en `02_Restaurant` sin modificar valores de balance, `SaveData`, escenas, arte, `TutorialManager` ni `PrologueController`:
- [CustomerManager.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Managers/CustomerManager.cs): aparición, `SpawnLimit` (máximo 2 clientes simultáneos en niveles 1 y 2), `CanAdmitCustomers` con restaurante cerrado, y admisión de grupos.
- [CustomerPartyController.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Customers/CustomerPartyController.cs): búsqueda de mesa única compatible (`FindBestTableForParty`), reserva de sillas, seguimiento de miembros y liberación/ensuciado de mesa.
- [CustomerController.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Customers/CustomerController.cs): entrada por `Entrance_DoubleDoors` (`entranceGridPos`), búsqueda y asiento en silla, pedido, paciencia (`AdvancePatience` con factor `0.6f` mientras la cocina trabaja el pedido, sin decaer en pausa ni al comer), comida, cobro único (`TryBeginPayment`), propina y salida feliz o enojado.
- [Table.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Restaurant/Table.cs) y [Chair.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Restaurant/Chair.cs): ocupación, reservas individuales/grupales, cancelación y limpieza.
- Pruebas existentes consultadas para evitar duplicación: `ServiceLoopEditModeTests.cs`, `FixGruposYLlegadasEditModeTests.cs`, `RestaurantServicePartyEditModeTests.cs`, `RevGruposEditModeTests.cs`, `Qc07Qc04ServiceAndChairEditModeTests.cs`, `RutasClientes2EditModeTests.cs`, `ServicioCompletoEditModeTests.cs` y `ServicioFlujoFixEditModeTests.cs`.

## 2. Hallazgos y Correcciones Mínimas Aplicadas
1. **Cliente solitario sin silla asignada (`CustomerController.CustomerLifecycleRoutine`)**:
   - *Hallazgo*: si `foundTable.GetFirstAvailableChair()` devolvía `null`, igualmente reservaba la mesa (`ReserveForCustomer`) y continuaba hacia la silla nula.
   - *Corrección*: en [CustomerController.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Customers/CustomerController.cs), si `assignedChair == null`, se aborta la reserva y se ejecuta `LeaveRestaurantRoutine()`.
2. **Miembro de grupo con silla o mesa nula (`CustomerController.PartySeatRoutine`)**:
   - *Hallazgo*: la guarda usaba `chair == null && assignedTable == null`, permitiendo que un miembro con `chair == null` y `assignedTable != null` caminara hacia la mesa sin silla.
   - *Corrección*: en [CustomerController.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Customers/CustomerController.cs), la guarda pasó a `if (chair == null || assignedTable == null)`.
3. **Cancelación de reserva individual sobre mesa de grupo (`Table.CancelCustomerReservation`)**:
   - *Hallazgo*: la guarda `if (currentCustomer != null && currentCustomer != customer) return;` dejaba pasar llamadas cuando `currentCustomer == null` en una mesa reservada por un grupo (`currentParty != null`), pudiendo liberar sus sillas y estado.
   - *Corrección*: en [Table.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Restaurant/Table.cs), se añadió `if (currentParty != null) return;`.

## 3. Comportamientos Verificados Sin Bugs
- **Restaurante cerrado**: `CustomerManager.SpawnLoop` y `CanAdmitCustomers` validan `RestaurantOperatingManager.Instance != null && RestaurantOperatingManager.Instance.IsOpen`.
- **Tope nivel 1 y 2**: `CustomerManager.SpawnLimit` restringe a `Mathf.Min(2, maxSimultaneousCustomers)` para `level <= 2`, y `CanAdmitCustomers(count)` impide que un grupo o individuo supere el cupo.
- **Paciencia**: `AdvancePatience` retorna `false` fuera de `CustomerState.WaitingForFood` (no baja en `Eating`, `Paying` ni `Leaving`) y no descuenta con `scaledDeltaTime <= 0f` (pausa). Aplica `kitchenDecayMultiplier = 0.6f` cuando `IsOrderInProgress()` es verdadero.
- **Cobro y propina**: `TryBeginPayment()` usa `paymentCommitted` (reiniciado en `Setup`, `OnSpawnFromPool` y `OnReturnToPool`) evitando cobros duplicados.
- **Grupo en una sola mesa**: `CustomerPartyController.PartyLifecycleRoutine` reserva una única `targetTable` con capacidad suficiente y asigna sillas de esa misma mesa.

## 4. Pruebas Agregadas
Se creó [ClientesCicloEditModeTests.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/ClientesCicloEditModeTests.cs) (`[Category("QA_CLIENTES_CICLO")]`) con 7 pruebas EditMode:
- `ClosedRestaurant_RejectsSingleAndPartyAdmission`
- `Level1_NeverExceedsTwoSimultaneousCustomers`
- `Patience_DoesNotDecayWhileEatingOrPaused`
- `Patience_Applies06FactorWhileKitchenWorksOrder`
- `CancelCustomerReservation_DoesNotClearActivePartyTable`
- `PartySeatRoutine_WithNullChairAndValidTable_LeavesWithoutSitting`
- `OccupiedChairsTable_IsNotReturnedAsAvailableForSoloOrParty`

## 5. Verificación (`python Reports/Dispatch/precompila.py`)
- **Ejecución 1** (antes de ajustar el helper de `CharacterSO` en el test):
  - `Assembly-CSharp`: **0 errores** (confirma compilación limpia de `CustomerController.cs` y `Table.cs`).
  - `Assembly-CSharp-Editor`: 2 errores en `ClientesCicloEditModeTests.cs` (`normalWalkController` / `RuntimeAnimatorController()`), corregidos a `normalAnimator = Track(new AnimatorOverrideController())`.
- **Ejecución 2** (tras corregir `ClientesCicloEditModeTests.cs`):
  - `Assembly-CSharp`: 4 errores en `Assets/_Projet/Scripts/UI/PrologueController.cs` (líneas 226, 239, 597, 598: `ResetSkipConfirmation`, `OnSkipIntroPressed`), archivo fuera de alcance por restricción explícita ("no toques TutorialManager ni PrologueController (iceman trabaja ahi)"). Al detenerse en `Assembly-CSharp`, `precompila.py` no llegó a compilar `Assembly-CSharp-Editor` en esta segunda corrida.
