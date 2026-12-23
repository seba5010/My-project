# REV_MENU_BOOT

## Alcance
- Revisión de código (sin ejecutar Unity) para flujo de arranque/menú de lanzamiento Android + PC.
- Archivos permitidos editados: `Assets/_Projet/Scripts/UI/MainMenuController.cs`, `Assets/_Projet/Scripts/UI/MainMenu/MainMenuVisualController.cs`, `Assets/_Projet/Scripts/UI/MainMenu/MainMenuJuiceController.cs`.
- `Assets/_Projet/Scripts/Core/BootManager.cs` revisado: sin bug real encontrado (no se modificó).
- Restricciones respetadas: sin cambios en escenas, arte, SaveData, fórmulas de precios/tiempos, QuestSO, ni firmas públicas; no se ejecutó Unity; no se usaron comandos git.

## Flujo verificado (código)

### 1) Arranque en frío / save corrupto o vacío
- `BootManager.cs:20-36` crea `SaveManager` si falta y carga `01_MainMenu`.
- `SaveManager` (solo lectura, verificado) maneja carga segura: `SaveManager.cs:468-559` intenta JSON principal, si falla intenta backup y si ambos fallan/persisten corruptos cae a `CreateDefaultSave()`; `CreateDefaultSave()` deja `hasStartedGame = false` (`SaveManager.cs:1297-1307`). `CanContinueGame()` solo es true con `hasStartedGame` (`SaveManager.cs:1225-1228`). `HasSaveFile()` solo mira existencia del archivo (`SaveManager.cs:198-203`).
- **Hallazgo real (riesgo de corrida directa de escena):** `MainMenuController.cs` usaba `HasSaveFile()` cuando no existía `SaveManager.Instance`; un archivo corrupto/vacío existente podía hacer visible/interactuable Continuar antes de la validación real de carga.
- **Corrección mínima:** `MainMenuController.cs:54-60` crea `SaveManager` defensivamente en `Start()` (mismo patrón de boot) para que la carga/corrupt fallback se ejecute antes de consultar estado.

### 2) Botón Continuar visible solo si hay partida
- **Hallazgo real:** `MainMenuController.cs:78-85` (original) solo seteaba `interactable`, no visibilidad.
- **Corrección mínima:** `MainMenuController.cs:80-89` calcula `canContinue` con `CanContinueGame()` (o `HasSaveFile()` solo como fallback defensivo) y aplica `continueButton.gameObject.SetActive(canContinue)` + `interactable`.

### 3) Nueva partida con partida existente pide confirmación
- Verificado OK en código: `MainMenuController.cs:257-293` (`OnPlayClicked`) si `canContinue` muestra `confirmNewGamePanel` o fallback modal; solo inicia partida directa cuando no hay partida. `ConfirmNewGame()` (`:303-307`) ejecuta `StartNewGameAndLoad()`; `CancelNewGame()` (`:309-314`) cierra.
- `StartNewGameAndLoad()` (`:391-398`) usa `SceneAvailability.GetInitialGameplayScene()` y `SaveManager.StartNewGame()` antes de cargar. `StartNewGame()` de SaveManager (solo lectura, `:1266-1295`) resetea datos y marca `hasStartedGame=true/prologueCompleted=false` antes de guardar.
- No se cambió la lógica de confirmación; solo se añadió foco seguro de gamepad al abrir/cerrar confirmación (`:279-286`, `:309-314`, `:559-583`).

### 4) Botones con toque, ratón y gamepad
- Toque/ratón: botones Unity UI con `JuicyButton` (`JuicyButton.cs`) y callbacks `onClick` en `MainMenuController`.
- **Hallazgo real (gamepad/teclado):** no había selección por defecto para navegación con Submit/D-pad al mostrar prompt ni al revelar menú.
- **Corrección mínima:** `MainMenuVisualController.cs:3` agrega `UnityEngine.EventSystems`; `:153-158` selecciona `startPromptButton` al mostrar prompt; `:259`, `:281-306` seleccionan botón por defecto al revelar menú (prefiere `Continue` activo/interactuable, luego `Play`, luego primer botón activo). `MainMenuController.cs:441-456` selecciona botones al abrir/cerrar opciones/créditos/confirmación fallback.

### 5) Botón atrás de Android en el menú
- **Hallazgo real:** no existía manejo de `Escape` (back Android). Riesgo UX: back sin respuesta en modales/menú raíz.
- **Corrección mínima:** `MainMenuController.cs:413-439` captura `KeyCode.Escape` (back Android) en `Update()`. Prioridad: cerrar Opciones -> cerrar Créditos -> cancelar confirmación -> en Android salir con `OnQuitClicked()`; en PC no fuerza salida (queda botón Salir). No congela (solo cierra modal o llama quit).

### 6) Salir en PC
- Verificado OK: `MainMenuController.cs:110-116` muestra `quitButton` solo en no-móvil y conecta `OnQuitClicked()` (`:637-641`, `Application.Quit()`).

### 7) Sin botones a ciudad / funciones bloqueadas de lanzamiento
- **Hallazgo real:** `MainMenuController.cs:60-95,300-358` (original) creaba fallback de `MULTIJUGADOR` y abría `MultiplayerLobbyUI.ShowLobby()` (multijugador bloqueado para lanzamiento 1.0). También no protegía contra botón serializado en escena.
- **Corrección mínima:** `MainMenuController.cs:91-97` elimina creación/wiring fallback y oculta/desactiva `multiplayerButton` si existe (`SetActive(false)`, `interactable=false`, sin listener). Métodos `OnMultiplayerClicked/CreateFallbackMultiplayerButton` se mantienen (sin cambio de firma) pero ya no se usan por el flujo de arranque.
- Chef VS Chef/Spotify: no se encontraron referencias en scripts del menú (`grep` en `Assets/_Projet/Scripts/UI/MainMenu*` y `MainMenuController.cs`). Sin acción.
- Nota (sin cambio, fuera de archivos permitidos): `OnContinueClicked()` restaura escena por `SaveManager.GetTargetGameplayScene()` (`SaveManager.cs:1230-1247`); si una partida guardada ya estaba en `05_Vicuna` y `CityAccessConfig` la permite, Continuar la restaura. Esto es restauración de partida, no atajo de menú a ciudad bloqueada; cambiarlo requeriría tocar SaveManager (no permitido).

### 8) Música del menú no se duplica al volver del juego
- Verificado como **falso positivo** en código: `MainMenuJuiceController.cs:125-131` llama `EnsureMusicPlaying()`; `AudioManager` (solo lectura, `AudioManager.cs:324-333`) solo reproduce si `musicSource` no está sonando (`!musicSource.isPlaying`) y asigna clip/loop antes de `Play()`. No hay `Play()` duplicado cuando ya suena.
- No se cambió `AudioManager` ni lógica de audio.

### 9) Fuentes mínimo 14 pt
- Verificado en código modificado/menú: tamaños explícitos encontrados >= 15 pt (`MainMenuController.cs` 18/20/22; `MainMenuVisualController.cs` 18; `MainMenuJuiceController.cs` 15/17/18/19/20/21/22/32).
- No se detectaron `fontSize < 14` en `Assets/_Projet/Scripts/UI/MainMenu/`.
- **Pendiente de validación visual/escena (no editable aquí):** textos serializados en `01_MainMenu.unity` u objetos de escena no creados por estos scripts podrían tener tamaños distintos; no se modificaron escenas.

## Hallazgos no corregidos / falsos positivos
- `BootManager.cs`: sin bug real encontrado para los casos pedidos. Carga SaveManager, fija 60 FPS y va a `01_MainMenu`.
- Duplicación de música: falso positivo por guarda `!isPlaying` en `AudioManager.EnsureMusicPlaying()`.
- Confirmación de nueva partida: ya existía (panel + fallback). No se reescribió.

## Correcciones aplicadas (resumen)
- `MainMenuController.cs`: init defensiva de SaveManager; Continuar visible solo con save válido; bloqueo de multijugador en menú; back Android/Escape con cierre de modales y salida móvil; foco gamepad en modales/fallback.
- `MainMenuVisualController.cs`: foco por defecto para gamepad/teclado en prompt y menú revelado.
- `MainMenuJuiceController.cs`: compatibilidad Unity 2022.3 para `FindObjectOfType` (`#if UNITY_2023_1_OR_NEWER`) evitando API no guardada.

## Validación ejecutada
- Inspección estática de código y `grep` de usos/riesgos en los archivos permitidos.
- No se ejecutaron tests ni Unity (restricción de la tarea).
- **Pendiente externo:** compilar/ejecutar en Unity (Android/PC) y validar en dispositivo: back Android real, navegación gamepad en build, y estado visual de botones en escena `01_MainMenu`.
