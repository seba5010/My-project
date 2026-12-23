# VDC-L6-04B — Interacciones autónomas de la Plaza (banca y carrito de mote)

2026-12-17 · OpenCode (DeepSeek) · ENTREGADA_PARA_REVISION

## Archivos tocados

Rutas relativas a `Assets/_Projet/Scripts/`:

- `Urban/BenchSitPoint.cs` (nuevo) — componente autónomo para sentarse en una banca de la plaza.
- `Urban/MoteCartVendor.cs` (nuevo) — componente autónomo del carrito de mote con huesillos.
- `Economy/EconomyManager.cs` (edición aditiva) — origen de gasto, evento y último gasto registrado.
- `Core/Editor/L6_04B_InteraccionesPlazaEditModeTests.cs` (nuevo) — 3 pruebas EditMode.
- `Assets/_Projet/Documentation/AI_SESSION_LOG.md` — solo se agregó la entrada final de esta entrega.
- `Reports/L4_12/L6_04/RESUMEN_L6_04B.md` (este informe).

Sin cambios en escenas, arte, `.meta`, `SaveData.cs`, builders ni archivos prohibidos por la tarjeta.

## Qué se hizo

### Banca (`Urban/BenchSitPoint.cs`)

- Implementa `VillaDelChef.Interaction.IInteractable` (`IInteractable.cs:5`), igual que las demás interacciones del mundo, y usa `[DisallowMultipleComponent]` + `[RequireComponent(typeof(Collider2D))]`.
- API pública: `Sit(PlayerController)` (`BenchSitPoint.cs:78`), `StandUp()` (`:106`), `Interact()` (`:57`), `IsPlayerSeated`, `SeatedPlayer` y `SitDirection`.
- Al sentarse captura la posición previa, mueve al jugador al asiento (`seatAnchor` opcional o el propio transform más `seatOffset`), pone `Rigidbody2D.linearVelocity` en cero, llama a `SetTouchInput(Vector2.zero)` (`PlayerController.cs:52`) y desactiva `PlayerController.enabled` para bloquear su `Update`/`FixedUpdate` sin modificar `PlayerController.cs`.
- Mientras está sentado, `Update` congela cualquier residuo de velocidad o entrada táctil y detecta levantarse por:
  - movimiento en teclado/WASD/flechas, gamepad (stick/dpad) o `touchMoveInput` superando `standInputThreshold`;
  - interacción con `E`, `Return`, `JoystickButton0` o botón Sur del gamepad;
  - nueva llamada a `Interact()` (toque en la banca o botón táctil de acción, que invoca `PlayerController.TryInteractWithNearby()` aun con el componente desactivado).
- Se ignora la entrada durante el mismo frame en que se sentó (`seatedFrame`) para que la pulsación que inició el asiento no lo levante de inmediato.
- Respeta `UIInputFocusGuard.IsTextInputFocused` y `PhoneUIController.BlocksWorldInput`.
- Al levantarse (o en `OnDisable`, sin teletransportar) restaura `PlayerController.enabled = true`, limpia la entrada táctil y, si `restorePositionOnStand` está activo, devuelve al jugador a `preSitPosition`.
- Animación: agrega u obtiene `CharacterExtendedAnimationPlayer` en el jugador, lo vincula con `Bind(characterId, SpriteRenderer, Animator)` (`CharacterExtendedAnimationPlayer.cs:24`) resolviendo el ID desde `CharacterAppearanceController.CurrentCharacter` o, como respaldo, `SaveManager.ExistingInstance.CurrentSave.selectedPlayerCharacterID`. Si existe el set Extended del personaje, ejecuta `PlayOneShot(CharacterExtendedAction.Sit, sitDirection, holdLastFrame: true)` (`:35`); al levantarse detiene la corrutina y llama a `StopAndRestoreAnimator()` (`:71`). Si no hay set disponible, simplemente no reproduce animación especial.

### Carrito de mote (`Urban/MoteCartVendor.cs`)

- Implementa `IInteractable`; `InteractionPrompt` muestra nombre y precio en CLP.
- Precio serializado `priceClp = 1500` (`DefaultPriceClp`, `MoteCartVendor.cs:31`), origen de gasto serializado `spendSource = CoinSpendSource.Compra` y ruta de receta `Recipes/rec_mote_huesillos`.
- `Interact()` (`:50`) llama a `TryBuyOne(out message)`, reproduce `AudioManager.Instance?.PlayCoin()` (`AudioManager.cs:261`) solo si hubo compra y muestra el resultado con `HUDController.NotifyPlayer(message, noticeDuration)` (`HUDController.cs:332`), que es el aviso compacto de esquina; no crea modales ni UI.
- `TryBuyOne` (`:73`) resuelve el ID canónico con `Resources.Load<RecipeSO>("Recipes/rec_mote_huesillos")` (`RecipeSO.cs:44`, respaldo `rec_mote_huesillos`), verifica saldo con `HasCoins`, cobra con `EconomyManager.SpendCoins(priceClp, spendSource)` y agrega una unidad con `InventoryManager.AddItem(itemID, 1)` (`InventoryManager.cs:135`). Si el inventario no pudiera recibir el ítem tras el cobro, revierte con `RestoreCoinsSnapshot(previousCoins)` (`EconomyManager.cs:291`). Con saldo insuficiente devuelve `false` sin cobrar ni agregar, y entrega un mensaje de aviso. En éxito llama a `SaveManager.ExistingInstance?.MarkDirty()`.
- No se usa `ChileEconomyPrices` (que asigna 1000 a `mote_huesillos`): se respeta el precio por defecto de 1500 CLP solicitado en la tarjeta.

### Origen de gasto en economía (`Economy/EconomyManager.cs`)

- Se agregó el enum `CoinSpendSource` (`Otro`, `Compra`, `Construccion`, `Viaje`, `Siembra`, `Mejora`) en `EconomyManager.cs:27`, sin alterar `CoinSource`.
- Se agregaron `LastSpendSource` (`:76`), `LastSpendAmount` (`:79`), el evento `OnCoinsSpent` (`:92`) y el invocador resiliente `RaiseCoinsSpent` (`:126`) siguiendo el patrón R34 (recorre `GetInvocationList`, omite objetos Unity destruidos y aísla excepciones).
- `SpendCoins(int)` ahora delega en `SpendCoins(int, CoinSpendSource)` (`:260`, `:269`) con `Otro`, conservando exactamente el comportamiento previo para todos los llamadores existentes. El saldo insuficiente o monto `<= 0` mantiene la semántica anterior.

## Pruebas creadas

`Core/Editor/L6_04B_InteraccionesPlazaEditModeTests.cs` (namespace `VillaDelChef.Tests`, categoría `VDC_L6_04B`):

1. `SentarseBloqueaElMovimientoYLevantarseLoLibera` (`:71`) — verifica que `Sit` marca `IsPlayerSeated`, desactiva `PlayerController` y mueve al asiento; que `Interact()` de nuevo lo levanta, reactiva el componente y restaura la posición previa.
2. `ComprarMoteDescuentaElPrecioExactoYAgregaUnaUnidad` (`:91`) — con 5000 CLP verifica precio por defecto 1500, saldo final 3500, `GetItemCount("rec_mote_huesillos") == 1`, `LastSpendSource == Compra`, `LastSpendAmount == 1500` y mensaje no vacío.
3. `ComprarMoteSinDineroNoDescuentaNiAgrega` (`:107`) — con 0 CLP verifica fallo, saldo intacto, inventario en 0 y mensaje no vacío.

Las pruebas usan `EconomyManager` e `InventoryManager` en GameObjects temporales, fijan `coins` por reflexión (sin tocar archivo de guardado) y destruyen todo en `TearDown`. En EditMode `SaveManager.Instance` devuelve `null`, por lo que no se escribe el guardado real.

## Supuestos

- El precio canónico solicitado para el carrito es 1500 CLP por defecto y queda serializado para ajustarse en escena.
- La compra entrega la receta/plato canónico `rec_mote_huesillos` en el inventario (el mismo ID de `Resources/Recipes/rec_mote_huesillos.asset`); no se genera arte nuevo.
- El jugador puede levantarse de la banca con cualquier entrada de movimiento, con nueva interacción o si la banca se desactiva. El botón táctil de acción y el tap sobre el collider siguen funcionando porque `PlayerController.TryInteractWithNearby()` es un método público accesible aunque el componente esté desactivado.
- Al sentarse se conserva la postura visual mediante la animación Extended `Sit` si el personaje tiene su set en `Resources/CharacterExtendedAnimations`; si no existe, el controlador se bloquea igualmente.
- No se ejecutó compilación Roslyn externa ni pruebas porque esta sesión no dispone de terminal. La verificación realizada fue lectura y revisión estática de firmas, namespaces y usos.

## Pendientes / no realizado

- **Unity/EditMode: NOT_RUN.** No se compiló ni se ejecutaron las pruebas en Unity; queda pendiente la corrida real en la sesión licenciada.
- **Integración en escena pendiente:** los componentes `BenchSitPoint` y `MoteCartVendor` no se colocaron en `05_Vicuna.unity` (escena prohibida para esta tarjeta). Claude debe agregarlos a los GameObjects de bancas y al carrito de mote con un `Collider2D`, y opcionalmente asignar `seatAnchor`.
- No se tocó `InventoryUI`: si el listado/detalle de inventario actual no resuelve visualmente platos por ID `rec_mote_huesillos`, su presentación queda como revisión/ajuste posterior fuera de este alcance.
- Sin cambios de arte, PNG, escenas, `SaveData.cs`, builders ni `.meta`.
