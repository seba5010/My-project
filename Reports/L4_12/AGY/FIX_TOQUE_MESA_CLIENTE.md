# FIX_TOQUE_MESA_CLIENTE

## Objetivo
Reducir el riesgo reportado en `Reports/L4_12/AGY/AUDIT_PRIMEROS_10_MIN.md` (riesgo #5): en móvil, tocar la mesa no hacía la misma acción contextual que tocar al cliente sentado, lo que podía hacer sentir que “no responde” al tomar pedido o servir.

## Evidencia revisada (código)

- `Assets/_Projet/Scripts/Input/TouchInputManager.cs`
  - `HandleTap()` resuelve el toque de mundo con `PickKitchenCollider()`.
  - `PickKitchenCollider()` prioriza `KitchenActor` (100) y `CustomerController` (95) sobre objetos de mesa genéricos (30), pero si el toque cae sobre la mesa y no sobre el collider del cliente, el objetivo resultante es la mesa.
  - R32 ya se respeta: `IsTouchOverUI(...)` / `touchStartedOnUI` / `mouseStartedOnUI` bloquean gestos que comienzan sobre UI; `IsWorldGestureBlocked()` y `UIInputFocusGuard.KitchenBlocksInput` bloquean gestos del mundo. No se modificó este comportamiento.
  - El fallback de mesa sucia al final de `HandleTap()` es legado para mesas no-`IInteractable`; `Table` implementa `IInteractable`, así que el camino real es `Table.Interact()`.

- `Assets/_Projet/Scripts/UI/MobileTouchControlsUI.cs`
  - El botón de acción táctil llama a `PlayerController.TryInteractWithNearby()` (sin cambios).

- `Assets/_Projet/Scripts/Characters/PlayerController.cs`
  - `TryInteractWithNearby()` elige el `IInteractable` cercano con `CanInteract` y llama `Interact()` (sin cambio de firma). No prioriza cliente sobre mesa por tipo; por eso la paridad en `Table.Interact()` también cubre este camino.

- `Assets/_Projet/Scripts/Customers/CustomerController.cs`
  - `Interact()` ya maneja contexto del cliente: `DecidingOrder` (feedback), `WaitingForOrderTaking` (tomar comanda), `Eating` (conversación), `WaitingForFood` (entregar plato en mano si coincide, o pedir servicio desde mostrador, o recordatorio).
  - `CanInteract` incluye `WaitingForFood`, `WaitingForOrderTaking`, `DecidingOrder`, `Eating`. No incluye `Paying`.

- `Assets/_Projet/Scripts/Restaurant/Table.cs`
  - Antes: `Interact()` solo limpiaba mesa sucia, tomaba pedido pendiente o llamaba `RequestServeTable()` si había pedidos sin servir.
  - Hueco confirmado: si el jugador llevaba el plato correcto en la mano y tocaba la mesa, no se hacía la entrega directa como al tocar el cliente; caía en `RequestServeTable()`, que falla si el actor ya está ocupado/cargando (`KitchenActor.Available` es falso con plato en mano).

## Cambio mínimo aplicado

Archivo modificado (único código de gameplay tocado):
- `Assets/_Projet/Scripts/Restaurant/Table.cs`

Cambio:
- `Table.Interact()` mantiene la limpieza de mesa sucia como acción de mesa.
- Para el resto de casos contextuales, delega al comensal sentado correcto mediante `GetInteractionTargetCustomer()` y luego llama a `target.Interact()`.
- Prioridad de selección del cliente: `WaitingForOrderTaking` > `WaitingForFood` cuyo `orderedDish` coincide con el plato que lleva el actor por defecto > otro `WaitingForFood` > `DecidingOrder` > `Eating`.
- Si no hay cliente contextual válido, conserva fallback previo `HasUnservedOrders()` -> `KitchenActor.DefaultActor.RequestServeTable(this)`.
- No se cambiaron firmas públicas.

Por qué cubre el bug:
- Tocar mesa con pedido pendiente: delega al cliente y toma comanda (misma acción).
- Tocar mesa con cliente esperando comida y jugador llevando plato correcto: delega al cliente y se usa el camino directo de entrega de `CustomerController.Interact()` (mismo que tocar cliente).
- Tocar mesa con cliente esperando comida sin plato en mano: delega al cliente; este intenta despacho desde mostrador o muestra recordatorio, misma respuesta contextual.
- Tocar mesa sucia: sigue limpiando la mesa.
- Cobrar: no hay interacción manual de cobro; el pago es automático en el flujo del cliente (`Paying` no es `CanInteract`). No se inventó comportamiento.

## R32 / restricciones

- R32 respetado: no se tocó `TouchInputManager` ni la guarda de UI; los toques que empiezan sobre UI siguen sin ir al mundo.
- No se tocaron: `TutorialManager`, `TutorialUI`, `PhoneUIController`, `SaveData`, `CustomerManager`, `WorkerController`, `OrderBoard`.
- No se tocaron arte, escenas, prefabs, `QuestSO` original, precios/tiempos ni fórmulas.
- No se ejecutó Unity.
- No se usaron comandos git destructivos ni commits.

## Prueba EditMode añadida

Archivo nuevo de prueba:
- `Assets/_Projet/Scripts/Core/Editor/TableCustomerTapParityEditModeTests.cs`

Casos:
1. `Table_Interact_TakesOrder_WhenCustomerWaitingForOrderTaking` — tocar mesa toma comanda igual que cliente y deja foco de jugador.
2. `Table_Interact_TakesOrder_ForPartyMemberWaitingForOrderTaking` — tocar mesa toma comanda de miembro de grupo sentado.
3. `Table_Interact_CleansDirtyTable_BeforeDelegatingToCustomer` — mesa sucia se limpia y no consume la acción de pedido pendiente del cliente.

Todos los tests incluyen `using` explícitos y no usan APIs de PlayMode.

## Validación ejecutada

- Revisión estática de código y flujo de toque/acción.
- `diagnostics` de LSP no disponible en este entorno (`typescript-language-server` no instalado), por lo que no hay diagnóstico LSP que reportar.
- No se ejecutaron tests en Unity (limitación pedida por la tarea).

## Riesgos / notas

- El delegado selecciona un cliente por prioridad determinista; en mesas de grupo con varios `WaitingForFood`, si el jugador lleva un plato que coincide con un comensal específico se prioriza ese comensal. Si lleva un plato que no coincide, se delega al primer `WaitingForFood` encontrado y `CustomerController.Interact()` aplica su lógica normal (intentar entrega/recordatorio), que es el mismo comportamiento que tocar ese cliente.
- `PlayerController.TryInteractWithNearby()` sigue sin priorizar por tipo cliente/mesa, pero al seleccionar una mesa ahora la acción queda delegada al cliente correcto.
- No se agregó prueba de entrega con plato en mano porque requiere montar `KitchenActor/DeliveryCounter` y flujo más amplio; la ruta corregida es la misma llamada `target.Interact()` ya cubierta por código existente de cliente.
