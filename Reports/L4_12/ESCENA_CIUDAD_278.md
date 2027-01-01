# ESCENA_CIUDAD_278 — Ciudad_Base reconocida como escena de ciudad

## Objetivo
Corregir las comparaciones restantes contra `05_Vicuna` para que la ciudad de Vicuña pueda jugarse por secciones en `Ciudad_Base` (`CiudadSecciones.EscenaBase`), sin abrir la ciudad al público ni alterar el lanzamiento.

## Criterio aplicado
- **Consultar si estoy en la ciudad:** `CiudadSecciones.EsEscenaCiudad(nombreEscena)` (acepta `05_Vicuna` y `Ciudad_Base`).
- **Cargar la ciudad:** método único `ShopTransitionManager.EscenaCiudadParaCargar()` (`Ciudad_Base` si `SceneAvailability.CanLoad(CiudadSecciones.EscenaBase)`, si no `05_Vicuna`).
- **Guardado:** la ciudad se persiste siempre con el nombre canónico `05_Vicuna` para mantener compatibilidad con guardados existentes; `GetTargetGameplayScene()` sigue redirigiendo cualquier guardado urbano a `02_Restaurant`.

## Archivos tocados

### `Assets/_Projet/Scripts/Characters/PlayerController.cs`
- `VelocidadParaEscena(string)` usa `EsEscenaCiudad`, por lo que `Ciudad_Base` recibe la velocidad exterior igual que `05_Vicuna`.
- Nuevo helper puro `ResolverLimitesCaminataEscena(...)`: en ciudad usa `CameraController2D.TryGetCityBounds` o cae a `CiudadSecciones.LimitesCentro` (`Rect.MinMaxRect`) con margen `0.5`; respeta `limitesPropios`; conserva el ajuste histórico fuera de la ciudad (`max.x < 70f`).
- `Start()` detecta la ciudad con `EsEscenaCiudad(gameObject.scene.name)`.

### `Assets/_Projet/Scripts/Input/CameraController2D.cs`
- `Start()` reconoce cualquier escena de ciudad con `EsEscenaCiudad`.
- En ciudad usa `TryGetCityBounds` o el respaldo `LimitesCentro`, y en ambos casos marca `useCustomBounds = true` para evitar el reinicio posterior a límites pequeños (`maxBounds`).

### `Assets/_Projet/Scripts/Managers/CustomerManager.cs`
- La comprobación de escena de ciudad usa `CiudadSecciones.EsEscenaCiudad`, por lo que en `Ciudad_Base` no se generan comensales de mesa.

### `Assets/_Projet/Scripts/Save/SaveManager.cs`
- **Único cambio en este archivo:** `IsNonRestaurantGameplayScene` (líneas 1324–1330) ahora reconoce `Ciudad_Base` mediante `CiudadSecciones.EsEscenaCiudad(sceneName)`.
- No se modificó ninguna otra parte de `SaveManager.cs` (`GetTargetGameplayScene` se verificó sin cambios).

### `Assets/_Projet/Scripts/Discovery/RecipeDiscoveryWorldBootstrap.cs`
- `GetSpotSpecs` calcula `isCity` con `EsEscenaCiudad`; `Ciudad_Base` recibe los mismos 2 escondites de ciudad que `05_Vicuna`.

### `Assets/_Projet/Scripts/NPC/ChefMatiasWorldBootstrap.cs`
- `EnsureChefMatiasInScene` acepta cualquier escena de ciudad.
- La comprobación de duplicados se limita a los objetos raíz de la escena cargada y el nuevo `NPC_Chef_Matias` se mueve a esa escena, evitando duplicados o fugas entre escenas aditivas.

### `Assets/_Projet/Scripts/Urban/CityPropColliderBootstrap.cs`
- `EnsureForScene` acepta restaurante o cualquier escena de ciudad.
- Itera solo los `GetRootGameObjects()` de la escena recibida y busca `Wall_Top_Left`/`Wall_Top_Right` localmente; se eliminaron búsquedas globales (`FindObjectsByType`/`GameObject.Find`).

### `Assets/_Projet/Scripts/NPC/ShopTransitionManager.cs`
- Nuevo `EscenaCiudadParaCargar()` como fuente única para cargar la ciudad.
- `SyncCurrentSceneToSave` normaliza cualquier escena de ciudad a `05_Vicuna`; ignora escenas no jugables.
- `PrepareTransitionToCity` guarda `ReturnSceneName = EscenaCiudadParaCargar()` y sincroniza el guardado con `05_Vicuna`.
- `ConsumePendingSpawnPosition` reconoce destinos de ciudad (incluido retorno heredado con `05_Vicuna`) cuando la escena activa también es de ciudad o la escena normalizada coincide; conserva el respaldo de posición exterior guardada.
- `ExitShop` normaliza destinos vacíos, de tienda o de ciudad mediante `EscenaCiudadParaCargar()`.
- `ExitRestaurantToVicuna` usa `EscenaCiudadParaCargar()`, valida `CanEnterUrbanScene(...)` y rechaza la salida si la escena activa ya es de ciudad (mantiene la última consulta de sondeo en `05_Vicuna` cuando la ciudad está bloqueada).
- `ResolverEscenaRetorno` se mantuvo intacto para conservar el contrato de `EntrarLocalesEditModeTests`.

### `Assets/_Projet/Scripts/NPC/RestaurantExitDoorTrigger.cs`
- `TryExitToVicuna` comprueba disponibilidad con `SceneAvailability.CanLoad(ShopTransitionManager.EscenaCiudadParaCargar())`.

### `Assets/_Projet/Scripts/Core/Editor/EscenaCiudadBaseEditModeTests.cs` (NUEVO)
Suite EditMode `[Category("ESCENA_CIUDAD")]` con 7 pruebas:
1. `VelocidadParaEscena_CiudadBaseYVicuna_UsaVelocidadExterior`
2. `LimitesCaminata_CiudadBase_PermitenTodoVicunaCentro`
3. `SaveManager_IsNonRestaurantGameplayScene_ReconoceCiudadBase`
4. `EscenaCiudadParaCargar_PrefiereCiudadBase_SiEstaDisponible`
5. `SyncCurrentSceneToSave_CiudadBase_PersisteVicunaCanonica`
6. `TransicionCiudad_CiudadBase_ConsumeSpawnYNormalizaRetornoHeredado`
7. `Discovery_GetSpotSpecs_CiudadBase_EquivaleAVicuna`

La suite aísla `SceneAvailability.CanLoadForTests` y `SaveManager._instance` por reflexión (restaurados en `TearDown`), usa un mock polimórfico de `SaveManager` (R19) para no escribir la partida real y llama `ShopTransitionManager.ResetTransitionStateForTests()`.

## Restricciones respetadas
- Sin consola, sin ejecutar Unity, sin git, sin instalar nada y sin borrar archivos.
- No se tocó arte (`.png`/`.meta`), escenas `.unity`, JSON de `Resources`, `QuestSO.cs`, `SaveData.cs` ni fórmulas económicas.
- `CityAccessConfig` sin cambios: la ciudad sigue bloqueada para el público.
- Lanzamiento sin cambios: la lista de escenas de inicio no se modificó.
- `SaveManager.cs` solo se editó en `IsNonRestaurantGameplayScene`.

## Verificación
- Revisión estática de firmas, espacios de nombres y acceso a miembros usados por los scripts y las pruebas.
- Los dos `private const CitySceneName` que quedaron sin uso en `ChefMatiasWorldBootstrap.cs` y `RecipeDiscoveryWorldBootstrap.cs` se dejaron como están (no afectan la compilación).
- **Unity / compilación / pruebas EditMode: `NOT_RUN`** en esta sesión (prohibido ejecutar consola o abrir Unity).

## Pendientes para Unity
- Compilar el proyecto y ejecutar `EscenaCiudadBaseEditModeTests` (`[Category("ESCENA_CIUDAD")]`), además de las suites de regresión ya verificadas estáticamente: `QaLanzamientoSinCiudadEditModeTests`, `AndroidSoloRestauranteEditModeTests`, `EntrarLocalesEditModeTests`, `SceneSplitR1EditModeTests`, `QaInterioresEditModeTests`, `PasosInteriorEditModeTests` y las pruebas de guardado ida/vuelta.
