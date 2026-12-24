# GANCHOS_SFX_SERVICIO

## Resumen
Se agregó infraestructura de SFX de servicio en `AudioManager` y se conectaron los ganchos faltantes usando eventos existentes y llamadas mínimas fuera de `Update`, sin tocar SaveData, fórmulas de precios/tiempos, arte, escenas ni el QuestSO original.

## Auditoría usada (solo lectura)
- `Reports/L4_12/AGY/AUDIT_SONIDOS_SERVICIO.md` (confirmada antes de cambiar código).

## Cambios realizados

### 1) `Assets/_Projet/Scripts/Managers/AudioManager.cs`
- Se agregó `enum ServiceSfx` en `VillaDelChef.Managers` con los 10 valores pedidos:
  - `CustomerArrived` (llegada cliente)
  - `CustomerSeated` (se sienta)
  - `DishBurnt` (plato quemado)
  - `DishServed` (plato servido)
  - `TipReceived` (propina)
  - `CustomerLeftHappy` (se va feliz)
  - `CustomerLeftAngry` (se va enojado)
  - `ParcelArrived` (paquete)
  - `RestaurantOpened` (abrir restaurante)
  - `RestaurantClosed` (cerrar restaurante)
- Se agregaron campos `AudioClip` serializados opcionales (`sfxCustomerArrived` ... `sfxRestaurantClosed`).
- Se agregó `public static string GetServiceSfxResourceName(ServiceSfx tipo)` con nombres determinísticos `sfx_{nombre}` (ej. `sfx_customer_arrived`).
- Se agregó `public void PlayServiceSfx(ServiceSfx tipo)`:
  - usa el clip serializado si existe;
  - si es `null`, intenta `Resources.Load<AudioClip>("Audio/SFX/" + resourceName)`;
  - si tampoco existe, retorna sin hacer nada y sin loggear error;
  - reproduce por `PlaySFX(...)`, por lo que respeta la pausa/silencio (`PlaybackPaused`) y no encola one-shots durante pausa.
- Se conectaron suscripciones por GameEvents (sin tocar scripts prohibidos):
  - `OnCustomerArrived` -> `CustomerArrived`
  - `OnDishBurnt` -> `DishBurnt`
  - `OnDishDelivered` -> `DishServed`
  - `OnCustomerServed(true)` -> `TipReceived` + `CustomerLeftHappy` (pago/servicio satisfactorio)
  - `OnCustomerServed(false)` -> `CustomerLeftAngry`
  - `OnPhoneShopParcelClaimed` -> `ParcelArrived`

### 2) `Assets/_Projet/Scripts/Customers/CustomerController.cs` (mínimo, fuera de `Update`)
- Se agregó **1 línea** en `SeatAtAssignedChair()` (método fuera de `Update`) para disparar `ServiceSfx.CustomerSeated` cuando el cliente se sienta.
- No se tocó `Update` ni otras lógicas/firmas/fórmulas.

### 3) `Assets/_Projet/Scripts/Managers/RestaurantOperatingManager.cs`
- Se agregó llamada a `ServiceSfx.RestaurantOpened` en `OpenRestaurant()` cuando la apertura se concreta.
- Se agregó llamada a `ServiceSfx.RestaurantClosed` en `CloseRestaurant()` cuando el cierre es iniciado por el usuario (transición real, no carga).

### 4) Prueba EditMode
- Creado: `Assets/_Projet/Scripts/Core/Editor/GanchosSfxServicioEditModeTests.cs`
- Cobertura:
  - `PlayServiceSfx` con clip `null` no lanza excepción ni emite logs de error/assert/exception para todos los valores del enum.
  - Cada valor de `ServiceSfx` tiene nombre de recurso no vacío, con prefijo `sfx_` y sin duplicados.

## Conexiones por evento/sitio (mapeo)
- Llegada de cliente: `GameEvents.OnCustomerArrived` (ya existente) -> `AudioManager`.
- Se sienta: `CustomerController.SeatAtAssignedChair()` (línea de llamada, fuera de `Update`).
- Plato quemado: `GameEvents.OnDishBurnt` (ya existente) -> `AudioManager`.
- Plato servido: `GameEvents.OnDishDelivered` (ya existente) -> `AudioManager`.
- Propina: `GameEvents.OnCustomerServed(true)` (pago/servicio satisfactorio) -> `AudioManager`.
- Se va feliz: `GameEvents.OnCustomerServed(true)` -> `AudioManager`.
- Se va enojado: `GameEvents.OnCustomerServed(false)` -> `AudioManager`.
- Paquete: `GameEvents.OnPhoneShopParcelClaimed` (retiro/buzón/entrega reclamada) -> `AudioManager`.
- Abrir/cerrar restaurante: `RestaurantOperatingManager.OpenRestaurant/CloseRestaurant`.

## Restricciones respetadas
- No se ejecutó Unity.
- No se hizo `git commit/push/reset/checkout/clean/stash/add`.
- No se borraron archivos, no se instalaron paquetes.
- No se tocó arte, escenas, `QuestSO` original, `SaveData` ni fórmulas de precios/tiempos.
- No se tocaron scripts en edición por Antigravity: `CookStationUI`, `PhoneUIController`, `CameraController2D`, `TouchInputManager`, `WorkerController`. `CustomerController` solo recibió 1 línea de llamada fuera de `Update`.
- No se cambió ninguna firma existente (solo se agregaron métodos/campos/enum nuevos).
- No se usaron APIs obsoletas de Unity 6.

## Verificación
- `python Reports/Dispatch/precompila.py`: **NO ejecutado en este entorno** porque la sesión no expone herramienta de shell/proceso (solo herramientas de edición/lectura/búsqueda/execute JS sandbox sin procesos). No pude obtener el resultado real de las 4 configuraciones.
- Verificación estática realizada:
  - Revisión de firmas/llamadas afectadas (`PlaySFX`, `GameEvents` existentes) por grep.
  - Confirmación de que `PlayServiceSfx` retorna en `null` sin log y pasa por `PlaySFX` (respeta pausa).
  - Test EditMode agregado con los dos casos pedidos.

## Pendientes / notas
- La auditoría marca también "paquete llega / listo para retirar" (sin evento de ready). Se conectó el hook concreto disponible (`OnPhoneShopParcelClaimed`, retiro en buzón). Agregar sonido en el momento "listo para retirar" requeriría tocar `PhoneShopService` o agregar evento en `GameEvents` (no listado/alcance cauteloso); queda pendiente si se desea ese punto exacto.
- Los clips `.wav/.ogg` aún no existen; al agregarlos en `Resources/Audio/SFX/` con los nombres `sfx_*` (o asignarlos en el Inspector) sonarán automáticamente.
- Pendiente real de validación: correr `python Reports/Dispatch/precompila.py` en un entorno con shell y ejecutar la prueba EditMode `GanchosSfxServicioEditModeTests` en Unity.
