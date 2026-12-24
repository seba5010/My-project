# Informe CARGA_PERSONAJES_LAZY

## Objetivo
Reducir el uso de memoria en Android evitando que las pantallas y sistemas del restaurante ejecuten `Resources.LoadAll<CharacterSO>("Characters")` (lo que cargaba en memoria las hojas de sprites de los 41 personajes simultáneamente).

## Artefactos Creados

1. **[gen_character_index.py](file:///D:/escritorio/juego%20creado/My%20project/Reports/Dispatch/gen_character_index.py)**
   - Script Python que lee todos los `.asset` en `Assets/_Projet/Resources/Characters/` (41 archivos) y genera `character_index.json`.
   - Ejecutado: `python Reports/Dispatch/gen_character_index.py` -> generó `Assets/_Projet/Resources/Characters/character_index.json` con **41 personajes**.

2. **[character_index.json](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Resources/Characters/character_index.json)**
   - Índice liviano con los campos: `id`, `displayName`, `selectableAsPlayer`, `selectableAsHelper`, `selectableAsCustomer`.

3. **[CharacterCatalog.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Characters/CharacterCatalog.cs)** (`VillaDelChef.Characters.CharacterCatalog`, clase estática)
   - Lee `Resources.Load<TextAsset>("Characters/character_index")`. Si el índice falta o falla el parseo, cae a `Resources.LoadAll<CharacterSO>("Characters")` como fallback.
   - `GetIds(CharacterFilter)` y `GetIds(Predicate<CharacterIndexEntry>)`: filtran IDs sin cargar `CharacterSO` ni texturas.
   - `Load(string id)`: carga con `Resources.Load<CharacterSO>` y caché en diccionario case-insensitive (`_cache`), con fallback por `characterID`/`name` si es un guardado antiguo.
   - `Release(string id)`: remueve el personaje del caché.
   - `ReleaseAllExcept(IEnumerable<string> ids)`: limpia el caché excepto los IDs indicados y llama a `Resources.UnloadUnusedAssets()`.

4. **[CharacterCatalogEditModeTests.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/CharacterCatalogEditModeTests.cs)**
   - Pruebas EditMode (`[Category("VDC_CHARACTER_CATALOG")]`):
     - `CharacterIndexJson_MatchesAllCharacterSOsAndFlagsExactly`
     - `CharacterCatalog_Load_ReturnsCorrectAssetAndCachesIt`
     - `CharacterCatalog_Filters_MatchCharacterSOFlags`
     - `CharacterCatalog_ReleaseAndReleaseAllExcept_UpdatesCache`

## Migraciones Realizadas (Alcance Restaurante)

Se mantuvo intacto `ShopInteriorController` y `VicunaPedestrianSpawner` (ciudad).

1. **[CharacterSO.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/ScriptableObjects/CharacterSO.cs#L221-L224)** (`ResolveByID`): delega a `CharacterCatalog.Load(id)`.
2. **[PlayerController.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Characters/PlayerController.cs#L206-L228)**: usa `CharacterCatalog.Load(playerCharID)` y fallback con `CharacterCatalog.GetIds(CharacterFilter.Player)`.
3. **[RestaurantBootstrap.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs#L790-L812)**: usa `CharacterCatalog.Load(playerCharID)` y fallback con `CharacterCatalog.GetIds(CharacterFilter.Player)`.
4. **[PhoneUIController.Apps.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/PhoneUIController.Apps.cs#L288-L292)**: `ResolveActiveHelperForPhone` usa `CharacterCatalog.Load(helperID)`.
5. **[HelperIntroDialogUI.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/HelperIntroDialogUI.cs#L267-L303)**: `GetEligibleHelperFriends` filtra primero con `CharacterCatalog.GetIds(CharacterFilter.Helper)`, excluye `playerID` antes de cargar y llama `CharacterCatalog.Load(id)` solo para candidatos.
6. **[AmbientCharacterSpawner.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/MainMenu/AmbientCharacterSpawner.cs#L170-L195)**: `LoadAvailableFriends` itera `CharacterCatalog.GetIds(CharacterFilter.All)`, omite `"juan"` antes de cargar y carga vía `CharacterCatalog.Load(id)`.
7. **[CustomerManager.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Managers/CustomerManager.cs)**:
   - Se eliminó `Resources.LoadAll<CharacterSO>("Characters")` en `Start()` (línea 97) y en `GetEligibleFriends()` (línea 552).
   - `PopulateWaitingDiners` resuelve `entry.characterID` vía `CharacterCatalog.Load`.
   - `SelectEligibleFriendAppearance` y `TrySpawnCustomerParty` seleccionan primero desde `GetEligibleFriendIds()` (usando `CharacterFilter.Customer` y excluyendo protagonista/ayudante/clientes activos) y cargan únicamente los personajes elegidos (1 para cliente individual, `partySize` para grupos). Si `availableFriends` fue poblado manualmente en Inspector/tests, respeta esa lista.
8. **[PrologueController.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/PrologueController.cs)**:
   - `LoadAvailableCharacters` carga solo los IDs con `CharacterCatalog.GetIds(CharacterFilter.Player)` manteniendo la lista `availableCharacters` dimensionada para compatibilidad con el selector/tests.
   - `PreloadCarouselWindow(centerIndex)` carga únicamente el personaje visible (`center`) y sus vecinos (`prev`, `next`), limpiando las referencias fuera de ventana y llamando `CharacterCatalog.ReleaseAllExcept(keepIds)`.

## Verificación de Compilación (`precompila.py`)

- Comando ejecutado: `python Reports/Dispatch/precompila.py`
- Resultado en `Assembly-CSharp`: **0 errores** en `CharacterCatalog.cs` y en los 8 archivos migrados.
- Único error reportado en el proyecto (preexistente y fuera de alcance):
  - `Assets\_Projet\Scripts\ScriptableObjects\CharacterExtendedAnimationSetSO.cs(28,70): error CS0619: 'Object.GetInstanceID()' está obsoleto: 'Use GetEntityId instead.'`
  - Al detenerse `precompila.py` en ese error de `Assembly-CSharp`, no avanzó a los pasos siguientes del script (`Assembly-CSharp-Editor`, `Jugador-PC`, `Jugador-Android`).
- Verificación de `LoadAll` en los 9 archivos de personajes/restaurante: `Resources.LoadAll<CharacterSO>("Characters")` solo permanece en las rutas de fallback de `CharacterCatalog.cs`.
