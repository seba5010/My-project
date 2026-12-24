# PRUEBAS_GUARDADO_IDA_VUELTA (L4_12/AGY)

## Objetivo
Agregar pruebas EditMode nuevas que verifiquen roundtrip de `SaveData` con `JsonUtility` (serializar y deserializar en memoria) sin perder datos clave, y cubrir un caso de save antiguo/minimal sin campos nuevos.

## Archivo tocado (único cambio de código)
- `Assets/_Projet/Scripts/Core/Editor/GuardadoIdaVueltaEditModeTests.cs` (nuevo)

No se modificó `SaveData.cs`, no se tocaron fórmulas, no se tocaron escenas/arte/QuestSO original, no se usó git.

## Pruebas agregadas
Categoría: `L4_12_GUARDADO_IDA_VUELTA`

1. `SaveData_JsonRoundTrip_PreservesRequestedCoreFields`
   - Crea un `SaveData` en memoria y llena campos solicitados:
     - oro/monedas: `coins`
     - nivel: `level`
     - XP: `experience`
     - inventario: `inventory` (2 entradas con `itemID` + `amount`)
     - expansiones desbloqueadas: `unlockedExpansions`
     - ayudante contratado: `selectedHelperCharacterID` (+ `helperChefOutfit`, `helperIntroTriggered` como evidencia de estado)
     - recetas aprendidas: `unlockedRecipes`
     - progreso del tutorial: `tutorialCompleted`, `tutorialStep`
     - escena/posición exterior: `currentSceneName`, `hasExteriorPosition`, `exteriorPosX/Y/Z`
   - `JsonUtility.ToJson` -> `JsonUtility.FromJson<SaveData>` y aserciones campo por campo.

2. `SaveData_MinimalLegacyJson_LoadsDefaultsWithoutException`
   - JSON mínimo legacy (sin campos nuevos): `{"saveVersion":1,"coins":500,"level":2,"experience":100,"tutorialCompleted":true,"tutorialStep":3}`.
   - Verifica que no lanza excepción al deserializar y al normalizar (`NormalizeCollections()`).
   - Confirma defaults seguros para campos ausentes: `currentSceneName == ""`, `hasExteriorPosition == false`, posición exterior en cero, listas no nulas/vacías (`inventory`, `unlockedExpansions`, `unlockedRecipes`), ayudante vacío.

3. `SaveData_EmptyJsonObject_LoadsDefaultsWithoutException`
   - JSON `{}`. No lanza excepción. Confirma defaults canónicos (incluye `coins == ChileEconomyPrices.InitialWorkingCapital`, sin tocar fórmula) y colecciones no nulas.

4. `SaveData_DictionaryBackedFields_RoundTripThroughSerializationCallback`
   - Observación defensiva: `Dictionary` no lo serializa JsonUtility directamente; `SaveData` usa `ISerializationCallbackReceiver` + listas backing. Se verifica roundtrip de `merchantRelationships` y `storyEpisodes` (campos reales existentes) para confirmar que el mecanismo funciona.

## Restricciones respetadas
- Sin escritura al save real en disco ni a `persistentDataPath` (solo `JsonUtility` en memoria; no se instancia `SaveManager` real ni se usa temp path).
- Sin `DontDestroyOnLoad`.
- Sin tocar `SaveData.cs` ni fórmulas.
- Miembros accedidos son públicos.
- No se ejecutó Unity.

## Hallazgos / nota de serialización
- **No se detectaron campos solicitados que no serialicen** en el roundtrip JSON revisado: todos los campos pedidos son campos públicos serializables (primitivos, string, bool, listas de tipos `[Serializable]`).
- **Observación (no bug, ya manejado):** los `Dictionary<string, ...>` públicos de `SaveData` no son serializables por JsonUtility por sí mismos, pero `SaveData` implementa `ISerializationCallbackReceiver` (`SaveData_Serialization.cs`) y los respalda en listas serializadas; el roundtrip de prueba pasó por esa ruta. No se cambió nada.
- **Corrección local durante redacción de la prueba (no producto):** el primer borrador usó nombres inexistentes (`storyId/currentState/StoryState`) para `StoryEpisodeState`; se verificó contra `Assets/_Projet/Scripts/StoryEpisodes/StoryEpisodeDefinitions.cs` y se corrigió a los campos reales (`story_id`, `status`, `EpisodeStatus`) antes de cerrar.

## Precompilación (`python Reports/Dispatch/precompila.py`)
- **No ejecutada desde este agente**: el entorno de ejecución disponible no expone shell/comandos de sistema (solo herramientas edit/read/glob/grep/write/execute JS restringido), por lo que no pude invocar `python`/`dotnet` directamente.
- **Verificación estática realizada**: revisión manual de firmas/tipos usados (`SaveData` campos públicos, `InventoryItemEntry`, `CharacterOutfit`, `ChileEconomyPrices.InitialWorkingCapital`, `StoryEpisodeState`/`EpisodeStatus`, `NormalizeCollections()`), y el archivo sigue el patrón de las suites EditMode existentes (`#if UNITY_EDITOR`, NUnit, namespace `VillaDelChef.EditorTests`).
- **Acción requerida por CI/usuario local**: correr `python Reports/Dispatch/precompila.py` y confirmar 0 errores. Si reporta un error, el único archivo a ajustar es `Assets/_Projet/Scripts/Core/Editor/GuardadoIdaVueltaEditModeTests.cs`.

## Estado
- Pruebas escritas: **SÍ**.
- Cambios fuera del archivo de tarea: **NO** (solo este test + este informe).
- Precompila 0 errores: **PENDIENTE DE EJECUCIÓN EN ENTORNO CON PYTHON/DOTNET** (ver nota arriba).
