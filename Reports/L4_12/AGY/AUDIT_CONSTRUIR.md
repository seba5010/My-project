# Auditoría — Modo CONSTRUIR (BuildManager/BuildUI/GridManager/GridObject/Table/Chair)

**Fecha:** 2026-12-21  
**Alcance (solo lectura):** `Assets/_Projet/Scripts/Building/BuildManager.cs`, `Assets/_Projet/Scripts/UI/BuildUI.cs`, `Assets/_Projet/Scripts/Building/GridManager.cs`, `Assets/_Projet/Scripts/Building/GridObject.cs`, `Assets/_Projet/Scripts/Restaurant/Table.cs`, `Assets/_Projet/Scripts/Restaurant/Chair.cs` (+ referencias de integración: `Save/SaveManager.cs`, `Input/TouchInputManager.cs`, `NPC/ShopTransitionManager.cs`).  
**Método:** revisión estática de código (sin ejecutar Unity, sin modificar archivos de código/assets).  
**Reglas verificadas:** R15.3 (corredor central cocina y=2..4 prohibido), R18 (integridad restaurante), R37 (construcción solo en `02_Restaurant`), 4.7 (rotación visual por `ApplyRotationVisuals`, sin rotar Z del mueble).

## Resumen ejecutivo

- La validación de colocación base sí contempla ocupación/grilla/zona/desbloqueo/corredor de cocina y rutas críticas (`IsAreaAvailable`, `IsAreaInAllowedZones`, `IsAreaUnlocked`, `BlocksRestrictedPassage`, `ValidateNavigationSafety`). La rotación visual usa sprites/flip (`GridObject.ApplyRotationVisuals`, `BuildManager.UpdateGhostVisuals`) y mantiene `transform.rotation = Quaternion.identity` (cumple 4.7).
- Se detectaron bugs funcionales concretos en **persistencia del plano**, **mover/almacenar soportes con objetos montados**, **alcance de la restricción de escena** y **reembolso/consistencia económica**.

## Hallazgos

### 1) Plano puede quedar sin guardarse para siempre tras snapshot corrupto
- **Archivo/línea:** `Assets/_Projet/Scripts/Building/BuildManager.cs:1255-1256`, `1380-1402`; integración de guardado `Assets/_Projet/Scripts/Save/SaveManager.cs:1025-1029`.
- **Escenario:** existe un save con `hasSavedFurnitureLayout == true` y `placedFurniture` no vacío, pero `SanitizeFurnitureSnapshot(...)` devuelve 0 (entradas inválidas/duplicadas/corruptas). `RestoreFromSave` toma la rama `snapshot.Count == 0` y retorna en la línea 1396 **sin** volver a poner `furnitureLayoutInitialized = true` y dejando `snapshotCaptureBlocked = true`. Después, `PopulateSaveData` retorna temprano (`!furnitureLayoutInitialized`) y `SaveManager.SaveGame()` solo captura mobiliario si está en restaurante y el layout está inicializado. Resultado: el plano nunca vuelve a serializarse.
- **Severidad:** **Alta** (pérdida/silencio de persistencia del plano; “plano que no se guarda”).

### 2) Mover un mesón/host con objetos montados huérfana los aparatos al confirmar
- **Archivo/línea:** `Assets/_Projet/Scripts/Building/BuildManager.cs:569-570`, `576-593`, `724-731`, `970-989`, `933-940`.
- **Escenario:** el jugador entra en modo construir y mueve un `KitchenWorkSurface` o un mueble con `FurnitureSocketHost` que tiene aparatos/ocupantes montados. `StartMovingObject` guarda callbacks de remontaje (`RememberSupports`) pero inmediatamente desancla ocupantes (`DetachOccupantsBeforeRemoval` -> `DetachAll/DetachAllOccupants`) y oculta el host. Si el jugador **confirma** la nueva posición, `TryPlaceObject` reactiva el host, hace `restoreSupports.Clear()` y lo coloca sin remontar. Si cancela, sí ejecuta `restoreSupports` y remonta. Resultado: al mover y confirmar, los aparatos quedan desanclados/huérfanos (estado de espera de superficie) en vez de conservar su montaje.
- **Severidad:** **Alta** (bug funcional de mover; pérdida de estado de montaje).

### 3) “Almacenar” un mesón con aparatos montados no está bloqueado (vende/sí bloquea)
- **Archivo/línea:** `Assets/_Projet/Scripts/Building/BuildManager.cs:789-798` (venta bloquea), `849-893` (almacenar no bloquea).
- **Escenario:** un `KitchenWorkSurface` tiene microondas/procesador/molino montados. `SellObject` detecta `HasMounted`/sockets ocupados y muestra advertencia sin vender. `StoreObject` no hace esa validación: desancla ocupantes (`DetachOccupantsBeforeRemoval`), quita el host del grid y lo guarda en `pendingFurnitureToPlace`. Resultado: el host se almacena pero los aparatos montados quedan sueltos/huérfanos, comportamiento inconsistente y destructivo frente a la venta.
- **Severidad:** **Alta/Media** (inconsistencia funcional; huérfanos al retirar/almacenar).

### 4) La restricción de construcción no es “solo 02_Restaurant” y no se reaplica al cambiar de escena
- **Archivo/línea:** `Assets/_Projet/Scripts/Building/BuildManager.cs:238-247`, `259-274`; nombres de escena `Assets/_Projet/Scripts/NPC/ShopTransitionManager.cs:18-20`.
- **Escenario:** `IsBuildModeAllowedInActiveScene()` solo devuelve `false` para `05_Vicuna` y `04_ShopInterior`; cualquier otra escena activa devuelve `true` (p. ej. `00_Boot`, `01_MainMenu` u otra escena no contemplada). Además no hay suscripción a cambio de escena que fuerce `SetBuildMode(false)`. Resultado: el modo construir no queda estrictamente limitado a `02_Restaurant` (R37) y, si quedara activo, no hay guardia por transición de escena en este script.
- **Severidad:** **Media** (regla de ámbito incumplida; riesgo de estado inválido fuera de restaurante).

### 5) Venta reembolsa `sellPrice` sin tope frente al costo pagado
- **Archivo/línea:** `Assets/_Projet/Scripts/Building/BuildManager.cs:715-719` (compra descuenta `cost`), `776-781` (fallo de creación reembolsa `cost`), `835-839` (venta reembolsa `sellPrice`).
- **Escenario:** un mueble se compra por `cost` y luego se vende/mueve+vende; `SellObject` hace `EconomyManager.AddCoins(obj.furnitureData.sellPrice, VentaMueble)` sin validar `sellPrice <= cost` ni clamp. Si el ScriptableObject tiene `sellPrice` mayor que `cost` (dato inconsistente), el jugador obtiene ganancia artificial. Resultado: posible reembolso mayor que el precio.
- **Severidad:** **Media** (riesgo funcional/económico dependiente de datos; no hay defensa en código).

### 6) Mover una mesa desancla sillas y solo reengancha las adyacentes al nuevo lugar
- **Archivo/línea:** `Assets/_Projet/Scripts/Building/BuildManager.cs:576-583`, `751-757`, `977-989`; `Assets/_Projet/Scripts/Restaurant/Table.cs:561-636`; `Assets/_Projet/Scripts/Restaurant/Chair.cs:109-182`.
- **Escenario:** una mesa con sillas vinculadas se mueve. Al iniciar movimiento se ejecuta `UnlinkAllChairs()` (quita `attachedTable` de sillas y las saca de la lista). Al confirmar, solo la mesa colocada ejecuta `AutoDetectAdjacentChairs()` y vincula las sillas que estén adyacentes en la nueva posición; las sillas que quedaron en la posición anterior no reciben una re-detección automática. Al cancelar, también se re-detectan sillas adyacentes a la mesa restaurada. Resultado: tras mover una mesa lejos, pueden quedar sillas físicamente presentes pero desvinculadas (sin mesa) hasta que otro flujo las reprocesa.
- **Severidad:** **Media/Baja** (inconsistencia de vinculación; no se observó corrupción de clientes porque mover/venta se bloquea si hay ocupación/reserva).

## Controles verificados (sin bug concreto observado en lectura)

- **Compra por monedas/nivel (camino normal):** se valida expansión (`CanPurchaseFurniture`), nivel y `SpendCoins` antes de crear/colocar; si falla la creación se reembolsa `cost` (`BuildManager.cs:688-720, 776-781`).
- **Compra por monedas/nivel (countertop):** valida nivel y `SpendCoins` y reembolsa en fallo de creación/montaje (`BuildManager.cs:1588-1613`), pero no revalida `CanPurchaseFurniture` (ver hallazgo 5/nota de defensa).
- **Colocación ocupada/fuera de grilla (camino normal):** `GridManager.IsAreaAvailable` rechaza fuera de grilla, no desbloqueado, ocupado o no caminable (`GridManager.cs:258-278`); `UpdateGhostPosition` exige área disponible, zona permitida, desbloqueada, sin bloqueo de pasaje y navegación segura (`BuildManager.cs:626-660`); `TryPlaceObject` revalida seguridad de navegación (`662-681`).
- **Corredor central cocina y=2..4 (R15.3):** bloqueado por `BlocksRestrictedPassage/IsKitchenCentralCorridorCell` con constantes `KitchenCorridorMinY/MaxY = 2/4` (`BuildManager.cs:25-27, 387-417, 639, 2034`).
- **Rotación 4.7:** `ApplyRotationVisuals` cambia sprite/flip y fuerza `transform.rotation = Quaternion.identity`; `UpdateGhostVisuals` también usa sprite direccional y mantiene rotación identidad (`GridObject.cs:93-118`, `BuildManager.cs:1998-2020`). No se observa rotación Z para orientar muebles.
- **Cerrar modo construir / “mueble en mano”:** `SetBuildMode(false)` llama `CancelSelection()`; `CancelSelection()` restaura objeto en movimiento, limpia selección, destruye ghost y re-ejecuta soportes (`BuildManager.cs:259-273, 968-997`). `StoreCurrentMovingObject/SellCurrentMovingObject` también limpian estado de movimiento.
- **Mesa/silla ocupada:** mover/vender/almacenar bloquea mesa con `BlocksBuilding` y silla ocupada (`BuildManager.cs:556-565, 800-819, 853-871`). `Table.BlocksBuilding` considera reservado/sucio/limpieza/cliente/party/pedidos/platos/slots (`Table.cs:720-723`).

## Notas de cobertura

- No se ejecutó Unity ni pruebas EditMode/PlayMode (restricción del pedido).
- No se modificaron archivos de código/assets; solo se creó este informe.
- No se usaron comandos git de modificación (`commit/push/reset/checkout/clean/stash/add`).
