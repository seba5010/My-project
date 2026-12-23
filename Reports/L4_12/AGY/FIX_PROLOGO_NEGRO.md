# FIX_PROLOGO_NEGRO — Carga segura de escena desde Prólogo (`PrologueVisualController`)

- **Fecha**: 2026-12-22
- **Agente**: Antigravity (Gemini Hydrogen Medium)
- **Estado**: `ENTREGADA_PARA_REVISION`

## 1. Problema original
En `Assets/_Projet/Scripts/UI/PrologueVisualController.cs`, `FadeToBlackAndLoadRoutine(string sceneName)` fundía `transitionOverlay` a negro (`alpha = 1f`) y llamaba directamente a `SceneManager.LoadScene(sceneName)` sin verificar si la escena estaba incluida en el build ni gestionar fallos de carga, ni evitar ejecuciones concurrentes si el usuario pulsaba dos veces. Si la escena destino faltaba o fallaba la carga, el jugador quedaba atrapado en pantalla negra sin salida.

## 2. Cambios realizados
1. **`Assets/_Projet/Scripts/UI/PrologueVisualController.cs`**:
   - **Verificación previa antes de fundir** (`ResolveLoadableScene`): valida con `SceneAvailability.CanLoad(requestedScene)` antes de iniciar el fade a negro. Si no está disponible, registra `Debug.LogWarning` claro e intenta en orden las escenas de respaldo `02_Restaurant` y `01_MainMenu`.
   - **Carga asíncrona con respaldo ante `null`** (`TryLoadWithFallback` + `BeginLoadSceneAsync`): reemplaza `SceneManager.LoadScene` por `SceneManager.LoadSceneAsync` (con hook `#if UNITY_EDITOR` `LoadSceneAsyncForTests` para pruebas EditMode). Si `LoadSceneAsync` devuelve `null`, registra `Debug.LogWarning` y aplica la misma cadena de respaldo (`02_Restaurant` → `01_MainMenu`).
   - **Recuperación visual e interactiva** (`RestoreOverlayAndRetryButton`): si ninguna escena está disponible o todas devuelven `null` en `LoadSceneAsync`, devuelve `transitionOverlay` a transparente (`alpha = 0f`, `SetActive(false)`), reactiva y deja visible/interactable el botón de continuar (`enterRestaurantBtn`, además de `backFromWelcomeBtn` y `skipIntroBtn`) y reinicia el estado de entrada en `PrologueController`.
   - **Guardia anti-doble ejecución**: bandera privada `isTransitioning` en `TransitionToScene` y `FadeToBlackAndLoadRoutine` que ignora pulsaciones repetidas mientras hay una transición en curso, y se libera únicamente si falla toda la cadena de carga para permitir reintentar.
2. **`Assets/_Projet/Scripts/UI/PrologueController.cs`**:
   - Añadido método `internal void ResetEntryStateForRetry()` para limpiar `isEnteringRestaurant` y rehabilitar `enterRestaurantBtn`, `backFromWelcomeBtn` y `skipIntroBtn` cuando `PrologueVisualController` cancela la transición tras fallo de todas las escenas.
3. **`Assets/_Projet/Scripts/Core/Editor/PrologoCargaSeguraEditModeTests.cs`** (NUEVO):
   - Suite EditMode con 6 pruebas NUnit usando reflexión sobre miembros privados y hooks de prueba (`SceneAvailability.CanLoadForTests` y `PrologueVisualController.LoadSceneAsyncForTests`), sin ejecutar `Awake`/`Start`:
     - `EscenaDestinoDisponible_FundeANegroYCargaConLoadSceneAsync`
     - `EscenaDestinoAusente_UsaRespaldoRestauranteYRegistraWarning`
     - `RestauranteTambienAusente_UsaRespaldoMainMenu`
     - `NingunaEscenaDisponible_RestauraOverlayTransparenteYBotonContinuar`
     - `LoadSceneAsyncDevuelveNull_AplicaRespaldo_YSiTodosFallanRestauraUI`
     - `DoblePulsacionTransitionToScene_EvitaDobleEjecucion`

## 3. Verificación y límites
- **Unity EditMode / PlayMode**: `NOT_RUN` (prohibido ejecutar Unity en esta tarea; la compilación y ejecución de `PrologoCargaSeguraEditModeTests` queda pendiente para la corrida de revisión).
- **Restricciones respetadas**: Sin ejecución de Unity, sin comandos `git`, sin borrar archivos, sin tocar arte, escenas, `QuestSO.cs` ni los scripts de otros agentes.
