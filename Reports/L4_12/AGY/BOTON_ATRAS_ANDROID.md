# BOTON_ATRAS_ANDROID

## Alcance
- Tarea: unificar botón Atrás Android / `Escape` en restaurante (`02_Restaurant`) y menú (`01_MainMenu`) con comportamiento único y predecible.
- Restricciones respetadas: sin git, sin Unity, sin arte/escenas/SaveData/fórmulas, sin paquetes. Cambios mínimos en scripts de UI/router + prueba EditMode solicitada.
- No se creó `BackButtonRouter.cs` porque ya existía un gestor central (`Assets/_Projet/Scripts/UI/EscapeRouter.cs`); se extendió ese gestor.

## Hallazgos verificados (código)
- `EscapeRouter.cs` ya centralizaba consumo por frame (`TryConsume`, `WasConsumedThisFrame`) y prioridad de modales; evitaba dobles cierres por frame pero no exponía una pila LIFO explícita de paneles.
- `PauseMenuUI.cs` ya abría/cerraba pausa con `EscapeRouter` y respetaba modales superiores (`HasHigherPriorityModalOpen` / frame consumido). Mantiene el caso “sin paneles abiertos => abre/cierra pausa”.
- `PhoneUIController.cs` ya consumía Escape con prioridad Phone y hacía navegación atrás (subvista -> Inicio -> cerrar teléfono). Correcto para no abrir pausa en el mismo gesto.
- Paneles de restaurante ya usaban `EscapeRouter.TryConsume` (inventario, construir, misiones, comandas, maestría, etc.), evitando cierre doble por frame.
- Bug real encontrado: `MultiplayerLobbyUI.cs` leía `Input.GetKeyDown(KeyCode.Escape)` directo y cerraba sin router/consumo de frame. Podía competir con otros handlers.
- Riesgo real encontrado: `UIInputFocusGuard.KitchenBackPressed` no comprobaba modales de prioridad superior a Cocina; `CookStationUI`/`RecipeExperimentUI` dependían de esa propiedad. Se añadió guarda de prioridad superior.

## Cambios realizados
- `Assets/_Projet/Scripts/UI/EscapeRouter.cs`
  - Se agregó pila LIFO de paneles (`Register`, `Unregister`, `ClearBackStack`, `BackStackCount`, `PeekBackStack`, `HandleBackPress`).
  - `HandleBackPress` consume una sola pulsación, libera foco de texto si aplica, y cierra solo el panel superior registrado; si no hay paneles devuelve `false` para que el llamador pueda abrir/cerrar pausa.
  - `ResetForTests` limpia también la pila (compatible con pruebas existentes).
- `Assets/_Projet/Scripts/UI/Multiplayer/MultiplayerLobbyUI.cs`
  - Escape pasa por `EscapeRouter.TryConsume(EscapePriority.Panel)`.
  - Registro/desregistro en pila al mostrar/ocultar/destruir.
- `Assets/_Projet/Scripts/UI/UIInputFocusGuard.cs`
  - `KitchenBackPressed` ahora respeta `EscapeRouter.HasHigherPriorityModalOpen(EscapePriority.Kitchen)`.
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs`
  - Registro/desregistro en pila al abrir/cerrar/forzar cierre; acción de back navega atrás (subvista/home/cerrar).
- `Assets/_Projet/Scripts/UI/InventoryUI.cs`
  - Registro/desregistro en pila en abrir/cerrar/destruir.
- `Assets/_Projet/Scripts/UI/QuestUI.cs`
  - Registro/desregistro en pila en abrir/cerrar/destruir.
- `Assets/_Projet/Scripts/UI/OrderBoardUI.cs`
  - Registro/desregistro en pila en abrir/cerrar/destruir.
- `Assets/_Projet/Scripts/UI/StoryCampaignUI.cs`
  - Registro/desregistro en pila en abrir/cerrar/destruir.

## Prueba EditMode agregada
- `Assets/_Projet/Scripts/Core/Editor/BackButtonRouterEditModeTests.cs`
  - Cubre orden LIFO (cierra el superior primero).
  - Cubre que una pulsación cierra solo un panel por frame y pulsaciones secuenciales cierran uno por uno.
  - Cubre caso “sin paneles” => `HandleBackPress` devuelve `false` y no consume frame (el llamador puede abrir/cerrar pausa).
  - Cubre registro/re-registro y desregistro manteniendo orden.

## Compatibilidad / riesgo
- Se mantuvo la API existente de `EscapeRouter` (`TryConsume`, `WasConsumedThisFrame`, `HasHigherPriorityModalOpen`, `ConsumeEscape`) para no romper paneles ya cableados ni pruebas existentes.
- La pila convive con el sistema distribuido actual: los paneles registran en pila; las rutas existentes que ya consumen Escape siguen consumiendo por frame, por lo que no se cierra doble.

## Verificación
- No ejecuté Unity (pedido del usuario).
- Intenté ejecutar `python Reports/Dispatch/precompila.py` desde este entorno, pero la herramienta `execute` disponible es un runtime JS restringido (no shell/Python). No pude correr el precompile aquí.
- Revisión estática manual: sin `GetInstanceID`/`FindObjectOfType` nuevos; sin cambios a SaveData/fórmulas/arte/escenas/QuestSO; firmas públicas existentes preservadas.

## Pendiente (fuera de alcance seguro / coordinación)
- No cableé registro de pila en todos los diálogos/paneles secundarios para evitar tocar demasiados archivos en paralelo; los que ya usan `EscapeRouter.TryConsume` mantienen la guarda de un solo cierre por frame y prioridad.
- Ejecutar en Unity/CI: `Reports/Dispatch/precompila.py` y las pruebas EditMode, incluyendo `BackButtonRouterEditModeTests` y `QaAtrasAndroidEditModeTests`.
