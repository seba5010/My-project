# REV_CRUZADO_ATRAS_LAZY

## Resumen ejecutivo
Revisión cruzada de los cambios del día en:
1. **Botón Atrás (`EscapeRouter`) y registros en paneles UI**.
2. **Carga perezosa de personajes (`CharacterCatalog` y consumidores)**.

Se encontraron **3 bugs reales en el flujo de Botón Atrás** (dos de fuga/purga de referencias destruidas en la pila LIFO y uno de re-registro al navegar subvistas del teléfono) y **0 regresiones reales en la carga perezosa de personajes**. Se aplicaron correcciones mínimas en `EscapeRouter.cs` y `PhoneUIController.cs`, y se agregó una prueba EditMode en `BackButtonRouterEditModeTests.cs`.

---

## 1. Revisión: Botón Atrás (`EscapeRouter` y paneles)

### Hallazgos verificados
- **Registro sin duplicados (`EscapeRouter.Register`)**: Correcto. Llama a `Unregister(owner)` (comparación `ReferenceEquals`) antes de insertar en `backStack`, moviendo al dueño al tope sin duplicar entradas.
- **Pausa con Escape en PC sin paneles (`PauseMenuUI.ProcessEscapeAndBack`)**: Correcto. Cuando `!isPaused`, consulta `EscapeRouter.TryConsume(EscapePriority.Pause)` (que respeta `HasHigherPriorityModalOpen`) y abre la pausa si no hay paneles ni modales abiertos. `EscapeRouter.HandleBackPress` también devuelve `false` sin consumir el frame cuando la pila está vacía.
- **Registros en paneles (`InventoryUI`, `QuestUI`, `OrderBoardUI`, `StoryCampaignUI`, `MultiplayerLobbyUI`)**: Correctos. Cada uno registra en `Open`/`Show` y desregistra en `Close`/`Hide` y en `OnDestroy`.
- **Navegación del teléfono (`PhoneUIController`)**: Correcta por la ruta `Update()` -> `EscapeRouter.TryConsume(EscapePriority.Phone)` -> `NavigateBack()` (subvista -> `Inicio` -> cerrar con `TogglePhone()` -> `Unregister`).

### Bugs reales encontrados y corregidos
1. **Fuga de `PhoneUIController` en `OnDestroy()`** (`Assets/_Projet/Scripts/UI/PhoneUIController.cs`):
   - `OnDestroy()` no llamaba `EscapeRouter.Unregister(this)`, a diferencia del resto de paneles. Si el teléfono se destruía estando abierto (p. ej. cambio de escena), quedaba registrado en `backStack`.
   - **Fix**: agregado `EscapeRouter.Unregister(this);` al inicio de `OnDestroy()`.
2. **Purga ineficaz de `MonoBehaviour` destruidos en `EscapeRouter`** (`Assets/_Projet/Scripts/UI/EscapeRouter.cs`):
   - `BackPanelEntry.Owner` es de tipo `object`. En C# de Unity, `owner == null` sobre `System.Object` no invoca el operador sobrecargado `UnityEngine.Object.op_Equality`, por lo que `HandleBackPress()` y `PeekBackStack()` consideraban vivo a un `MonoBehaviour` destruido sin `Unregister`, bloqueando la apertura de pausa o invocando `OnBack` sobre un objeto muerto.
   - **Fix**: agregado helper `IsOwnerAlive(object owner)` (`owner != null && !(owner is UnityEngine.Object unityObj && unityObj == null)`) usado en `PeekBackStack()` y en la purga de `HandleBackPress()`.
3. **Desregistro prematuro en `PhoneUIController.HandleBackButtonClose()` vía `HandleBackPress()`** (`Assets/_Projet/Scripts/UI/PhoneUIController.cs`):
   - `HandleBackPress()` extrae la entrada superior antes de invocar `OnBack`. Si el teléfono estaba en una subvista, `HandleBackButtonClose()` llamaba a `NavigateBack()` (retrocediendo a `Inicio` con `opened == true`), dejando el teléfono abierto pero fuera de `backStack`.
   - **Fix**: tras `NavigateBack()`, si `opened` sigue siendo `true`, vuelve a ejecutar `EscapeRouter.Register(this, HandleBackButtonClose)`.

### Prueba EditMode agregada
- `Assets/_Projet/Scripts/Core/Editor/BackButtonRouterEditModeTests.cs`:
  - `DestroyedMonoBehaviourOwner_IsPurged_AndDoesNotBlockPause`: verifica que un `MonoBehaviour` destruido sin `Unregister` es purgado en `PeekBackStack()` y `HandleBackPress()`, no invoca `OnBack`, no consume el frame y deja la pila en 0 para que Atrás pueda abrir la pausa.

---

## 2. Revisión: Carga perezosa de personajes (`CharacterCatalog` y consumidores)

### Verificaciones realizadas (sin regresiones)
- **Protección del jugador y ayudante en uso**:
  - `CustomerManager.CollectProtectedCharacterIds()` protege `save.selectedPlayerCharacterID`, `save.selectedHelperCharacterID`, `playerAppearance.CurrentCharacter` (`characterID` y `name`), `workerAppearance.CurrentCharacter`, `workerData.workerID` (sin prefijo `worker_`) y todos los clientes activos.
  - `CustomerManager.ReleaseAllActiveCustomersToPool()` y `ReleaseCustomerCharacterIfUnused()` comprueban `!protectedIds.Contains(...)` (comparación `OrdinalIgnoreCase`) antes de llamar a `CharacterCatalog.Release(...)`.
  - `CharacterCatalog.PruneCacheExcept()` (usado por `TrimUnused` y `ReleaseAllExcept`) conserva toda entrada cuya clave, `characterID` o `name` coincida en `OrdinalIgnoreCase` con `keepIds`.
  - `PrologueController.PreloadCarouselWindow()` incluye `selectedCharacter.characterID` en `keepIds` antes de `ReleaseAllExcept`.
- **Conteo de los 41 personajes (intro / ayudante / menú)**:
  - `Assets/_Projet/Resources/Characters/character_index.json` contiene **41 personajes** totales (`selectableAsPlayer`: 34, `selectableAsHelper`: 33, `selectableAsCustomer`: 34).
  - `PrologueController.LoadAvailableCharacters()` usa `CharacterCatalog.GetIds(CharacterFilter.Player)` (los 34 elegibles para jugador).
  - `HelperIntroDialogUI.GetEligibleHelperFriends()` usa `CharacterCatalog.GetIds(CharacterFilter.Helper)` (los 33 elegibles para ayudante, excluyendo al jugador y exigiendo uniforme de chef completo).
  - `AmbientCharacterSpawner.LoadAvailableFriends()` usa `CharacterCatalog.GetIds(CharacterFilter.All)` (los 41, filtrando `juan` y verificando `HasMenuFrames`).
  - `PhoneUIController.Apps.cs` resuelve el ayudante vía `CharacterCatalog.Load(helperID)`.
- **Compatibilidad con saves antiguos (`characterID` en otra capitalización o nombre de asset)**:
  - `CharacterCatalog.Load(string id)` usa diccionarios `_entryById` y `_cache` con `StringComparer.OrdinalIgnoreCase`, reintenta `Resources.Load` con `entry.id` canónico cuando difiere en mayúsculas/minúsculas, y como último recurso recorre `Resources.LoadAll<CharacterSO>("Characters")` comparando `characterID` y `name` con `StringComparison.OrdinalIgnoreCase`.
  - `CharacterSO.ResolveByID(string id)` delega directamente en `CharacterCatalog.Load(id)`.

---

## 3. Verificación (`precompila.py`)
- Comando ejecutado: `python Reports/Dispatch/precompila.py`
- Resultado tras los cambios finales (**código de salida `0`** en las 4 configuraciones):
  - `Assembly-CSharp: 0 errores (6 archivos nuevos)`
  - `Assembly-CSharp-Editor: 0 errores (99 archivos nuevos)`
  - `Jugador-PC: 0 errores (6 archivos nuevos)`
  - `Jugador-Android: 0 errores (6 archivos nuevos)`
- Nota: Unity no se ejecutó (restricción explícita de la tarea); la nueva prueba EditMode queda lista para ejecutarse en Unity Test Runner.
