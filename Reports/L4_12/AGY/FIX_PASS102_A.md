# FIX_PASS102_A — QaTiendaTelefonoEditModeTests y WorkerTaskSafetyEditModeTests

## Resumen
Se corrigieron las 6 fallas asignadas del pase 102 (`Reports/L4_12/pass102/editmode.xml`) modificando exclusivamente los dos archivos de pruebas EditMode, sin tocar `WorkerController.cs`, `Workers/`, `CustomerController.cs`, `SaveData`, fórmulas de economía, arte ni escenas.

---

## 1. `QaTiendaTelefonoEditModeTests.cs` (4 fallas)

### Pruebas afectadas
1. `EntregaDirectoVsPaquete_CompraInmediataYCobroExacto` (línea 210): `"La partida aún no termina de cargar. Intenta nuevamente."`
2. `CarritoVariasLineas_CobroUnicoYRechazoSinDinero` (línea 253): `"La partida aún no termina de cargar. Intenta nuevamente."`
3. `DobleToqueUI_NoDuplicaCobroNiEntrega` (línea 269): `Expected: 8750 / But was: 10000` (con salida `[Teléfono de la Villa] La partida aún no termina de cargar. Intenta nuevamente.`)
4. `RecargaPartida_ConservaInventarioDirectoYPaquetePendiente` (línea 277): `Expected: True / But was: False`

### Causa raíz
- En `PhoneShopService.EnsureData(out string error)` (`Assets/_Projet/Scripts/Phone/PhoneShopService.cs`), la validación exige que `Data != null && EconomyManager.Instance != null && InventoryManager.Instance != null`; si cualquiera es `null`, retorna `false` con el mensaje `"La partida aún no termina de cargar. Intenta nuevamente."`.
- `EconomyManager.Instance` (`Assets/_Projet/Scripts/Economy/EconomyManager.cs`) dejó de ser una auto-propiedad (`<Instance>k__BackingField`) y pasó a respaldarse en el campo privado estático `_instance` (y si `_instance == null`, busca con `FindAnyObjectByType<EconomyManager>()`, que no encuentra GameObjects inactivos).
- En `QaTiendaTelefonoEditModeTests.SetUp()` y `ResetSingletons()`, el `GameObject` de `EconomyManager` se crea inactivo (`SetActive(false)`) y la prueba intentaba asignar y limpiar el singleton con `SetAutoPropertySingleton(typeof(EconomyManager), ...)`, lo que dejaba `EconomyManager._instance` en `null`. Por ello `EconomyManager.Instance` devolvía `null` y `PhoneShopService.TryOrder` / `TryCheckoutCart` rechazaban todas las compras.

### Corrección aplicada
- En `Assets/_Projet/Scripts/Core/Editor/QaTiendaTelefonoEditModeTests.cs`:
  - `SetUp()`: se reemplazó `SetAutoPropertySingleton(typeof(EconomyManager), economyManager)` por `SetStaticField(typeof(EconomyManager), "_instance", economyManager)`.
  - `ResetSingletons()`: se reemplazó `SetAutoPropertySingleton(typeof(EconomyManager), null)` por `SetStaticField(typeof(EconomyManager), "_instance", null)`.

---

## 2. `WorkerTaskSafetyEditModeTests.cs` (2 fallas)

### Pruebas afectadas
1. `H06_ReturnDishWithoutDeliveryCounter_ExitsAndRefundsTheDish` (línea 123): `"Precondición: reserva de toma de orden. Expected: True / But was: False"`
2. `H07_AbortedTask_ReleasesReservationsAndReturnsToIdle` (línea 167): `"Precondición: reserva de toma de orden. Expected: True / But was: False"`

### Causa raíz
- En el pase anterior (`Reports/L4_12/AGY/FIX_PASS101_C.md`), `WorkerController.TryReserveOrderTaking(Table, CustomerController)` pasó a validar correctamente `customer.currentState == CustomerState.WaitingForOrderTaking`.
- En `WorkerTaskSafetyEditModeTests.cs`, `H06_ReturnDishWithoutDeliveryCounter_ExitsAndRefundsTheDish` y `H07_AbortedTask_ReleasesReservationsAndReturnsToIdle` creaban un `CustomerController` cuyo estado por defecto es `CustomerState.Entering` y llamaban a `worker.TryReserveOrderTaking(table, customer)` sin colocar al cliente en `CustomerState.WaitingForOrderTaking`.

### Corrección aplicada
- En `Assets/_Projet/Scripts/Core/Editor/WorkerTaskSafetyEditModeTests.cs`:
  - Se añadió `customer.currentState = CustomerState.WaitingForOrderTaking;` antes de `worker.TryReserveOrderTaking(table, customer)` tanto en `H06_ReturnDishWithoutDeliveryCounter_ExitsAndRefundsTheDish` como en `H07_AbortedTask_ReleasesReservationsAndReturnsToIdle`.

---

## Verificaciones realizadas (sin ejecutar Unity)
- Inspección de `EconomyManager.cs`: `private static EconomyManager _instance;` (línea 41).
- Inspección de `CustomerController.cs`: `public enum CustomerState` y `public CustomerState currentState` son públicos.
- Verificación sin uso de `GetInstanceID` en los archivos modificados.
- Archivos modificados:
  - `Assets/_Projet/Scripts/Core/Editor/QaTiendaTelefonoEditModeTests.cs`
  - `Assets/_Projet/Scripts/Core/Editor/WorkerTaskSafetyEditModeTests.cs`
  - `Reports/L4_12/AGY/FIX_PASS102_A.md`
