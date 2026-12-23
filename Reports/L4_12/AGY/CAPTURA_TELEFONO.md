# CAPTURA_TELEFONO — Corrección de PhoneAppsCaptureRunner

**Fecha:** 2026-12-19
**Archivo tocado:** `Assets/_Projet/Scripts/Core/Editor/PhoneAppsCaptureRunner.cs` (único archivo de código)
**Validación:** estática (Unity/compilador NO ejecutados por indicación de la tarea): se releyó cada línea y se grepeó la declaración y el namespace de cada miembro usado.

## Correccion

1. **Entra a PlayMode.** `RunFromBatch()` fija `EditorSceneManager.playModeStartScene = 02_Restaurant` y llama `EditorApplication.EnterPlaymode()`. Como entrar a PlayMode recarga el dominio, la clase es `[InitializeOnLoad]` y usa `SessionState` (`VDC.PhoneCapture.Pending`, `StartedAtTicks`) para reengancharse a `playModeStateChanged`/`update` tras la recarga y recién ahí capturar.

2. **No toca el guardado real.** Toda la sesión corre como partida en memoria, el mismo mecanismo de `RestaurantPlayModeBatch`/`ServicioE2EPlayModeRunner`: `SessionState.SetBool("VDC.FirstSession.Memory", true)` → `SaveManager.InMemoryFirstSession`, con el cual `SaveManager` nunca lee ni escribe `villadelchef_save.json` (tampoco en `OnApplicationQuit`). El tutorial completado y el nivel 3 se marcan **solo en memoria** escribiendo campos directos (`SaveData.tutorialCompleted/tutorialStep/level`, `TutorialManager.currentStep/isTutorialActive`, `ProgressionManager.currentLevel`); no se llama `CompleteTutorial`, `SkipTutorial`, `AddExperience`, `SaveGame` ni se fija `EconomyManager.Coins`. Como segunda barrera se deja el override de ruta aislada `Library/PhoneCapture/captura_telefono_save.json` (restaurado tras la recarga desde `SessionState`). Si la sesión no fuera de memoria, solo se oculta el panel del tutorial.

3. **Ingredientes reales.** Se eliminó `ing_chi`; se usa `ing_flour`, `ing_sal_mar` e `ing_tomate`, verificados en `Assets/_Projet/Resources/Ingredients/`.

4. **Captura correcta.** Corrutina hospedada en `PhoneUIController`: abre el teléfono (`TogglePhone`, porque los `ShowXxx` solo pueblan la pantalla si el panel está desplegado), invoca cada app, espera layout + revelado y captura con `ScreenCapture.CaptureScreenshotAsTexture()` justo después de `WaitForEndOfFrame`. La resolución real de cada captura se anota en `informe.txt` (el Game View puede no ser 1080x1920 aunque `-screen-width/height` sea 1080x1920) y no se bloquea la corrida por eso.

5. **Salida y timeout.** Timeout global de 6 minutos (`WatchTimeout` con la hora de inicio persistida en `SessionState`) que escribe el informe y sale. Al terminar: `EditorApplication.Exit(0)` si todo salió PASS, `1` si alguna app falló (R30: es el lanzador raíz).

## Detalle del conflicto de la bandera de memoria

Con `VDC.FirstSession.Memory = true`, `RestaurantPlayModeBatch` (`[InitializeOnLoad]`) también reaccionaría y lanzaría su escenario E2E de primera sesión en paralelo. Por eso, al recibir `PlayModeStateChange.EnteringPlayMode` (tras la recarga y antes de `EnteredPlayMode`), se desengancha **solo en runtime** su handler `StateChanged` de `playModeStateChanged` con un delegado equivalente (`Delegate.CreateDelegate` + `-=`); no se modifica su archivo. Si no se pudiera desenganchar, la corrida se aborta con FAIL en vez de arriesgar el guardado.

## Verificación final (sesión retomada)

La sesión se cortó justo al final; se releyó el archivo completo y se verificó que quedó cerrado y compilable:

- `PhoneAppsCaptureRunner.cs` tiene 506 líneas y termina con `#endif` (el `#if UNITY_EDITOR` de la línea 1 queda cerrado; llaves de clase y namespace balanceadas).
- Cada miembro usado fue grepeado contra su declaración real: `SaveManager.ExistingInstance/CurrentSave/InMemoryFirstSession/SetSaveFilePathForTests` (ns `VillaDelChef.Save`), `TutorialManager.Instance/currentStep/isTutorialActive` y `TutorialStep.Completed` (ns `VillaDelChef.Managers`), `ProgressionManager.Instance/currentLevel` (ns `VillaDelChef.Progression`), `InventoryManager.Instance/AddItem(string,int)` (ns `VillaDelChef.Inventory`), `TutorialUI.Instance/HideTutorialPanel()/panelRoot` y `PhoneUIController.Instance/EnsureInstalled()/IsOpenForTests/TogglePhone()/ForceClosePhone()` (ns `VillaDelChef.UI`), `RestaurantPlayModeBatch` (mismo namespace `VillaDelChef.EditorTools`, `StateChanged` private static accesible por reflexión).
- Las 17 apps existen como `public void ShowXxx()` sin parámetros en `PhoneUIController` (archivos `.cs` + parciales); la lista no incluye `ShowMusic` ni `ShowMultijugador`.
- Ingredientes confirmados en `Resources/Ingredients/`: `ing_flour`, `ing_sal_mar`, `ing_tomate`.
- Sin llamadas prohibidas: no hay `CompleteTutorial`, `SkipTutorial`, `AddExperience`, `SaveGame` ni asignación a `EconomyManager.Coins`/`PlayerPrefs` fuera de comentarios; `EditorApplication.Exit` solo aparece en `Finish()`.

## Salida

`Reports/QA_Capturas/telefono/00_restaurante.png` y `01_ShowHome.png` … `17_ShowAjustes.png` (sin Musica ni Multijugador) + `informe.txt` con PASS/FAIL por app, resolución del Game View y resumen.

**Lanzamiento:** `Unity.exe -projectPath <proyecto> -screen-width 1080 -screen-height 1920 -executeMethod VillaDelChef.EditorTools.PhoneAppsCaptureRunner.RunFromBatch` (sin `-batchmode` ni `-nographics`).

## Correccion RT (2026-12-19)

**Síntoma:** en la corrida del Director, `Reports/QA_Capturas/telefono/informe.txt` quedó con `FAIL 00_restaurante: ScreenCapture devolvió null` y `FAIL secuencia: PlayMode terminó antes de completar las capturas`.

**Causa raíz (dos problemas):**

1. `ScreenCapture.CaptureScreenshotAsTexture()` no es fiable en un editor lanzado por línea de comandos: el Game view no tiene foco y devuelve `null` (o lanza `CaptureScreenshotAsTexture() cannot be called outside of playmode` si se llama mientras se está saliendo de PlayMode).
2. PlayMode terminaba antes de tiempo: `RestaurantPlayModeBatch` (`[InitializeOnLoad]`) comparte la bandera de partida en memoria (`VDC.FirstSession.Memory`) y su escenario E2E de primera sesión corría en paralelo al nuestro; al fallar su primera aserción llamaba `EditorApplication.ExitPlaymode()`. Evidencia en `Reports/L4_12/LANZ/primera_sesion_playmode.txt` (TimeoutException/InvalidOperationException de `FirstSessionSoloRestaurantePlayModeRunner` + la traza de `CaptureScreenshotAsTexture()` fuera de playmode). La neutralización previa retiraba su handler de `playModeStateChanged`, pero tras la recarga de dominio volvía a suscribirse y su `Tick` de `EditorApplication.update` seguía avanzando el escenario.

**Correcciones aplicadas en `PhoneAppsCaptureRunner.cs`:**

1. **Render manual, sin `ScreenCapture`.** `CaptureScreenshot` ahora crea una `Camera` temporal (`QA_PhoneCapture_Camera`) copiando posición, rotación, `orthographic`, `orthographicSize`, clear flags/color, culling mask, clipping y depth de la `Camera.main` (fallback: cualquier cámara de la escena), con `targetTexture = RenderTexture(1080, 1920, 24, ARGB32)`.
2. **Canvas overlay incluidos en la foto.** Cada `Canvas` activo en `ScreenSpaceOverlay` (HUD, teléfono, etc.) se guarda en una pila `CanvasState`, se pasa a `ScreenSpaceCamera` con `worldCamera = cámara temporal` y `planeDistance = 1`, y se restaura exactamente a su estado original (renderMode, worldCamera, planeDistance) en el `finally`, haya foto o no.
3. **Captura y liberación.** `camera.Render()` → `RenderTexture.active = rt` → `Texture2D.ReadPixels` → `Apply` → `EncodeToPNG` → guarda el PNG; luego restaura `RenderTexture.active`, hace `Release()` de la RT y `DestroyImmediate` de RT, Texture2D y cámara temporal. Resolución fija `1080x1920` anotada en el informe (ya no depende del tamaño del Game view).
4. **Un fallo por app no termina la corrida.** Cada app corre en su propia sub-corrutina `CaptureApp` a través de `RunGuarded`, que atrapa cualquier excepción (incluida la que ocurra durante esperas anidadas), registra `FAIL` y devuelve el control a la secuencia para seguir con la siguiente app. La secuencia completa va a su vez envuelta en `CaptureSequence` (try/catch alrededor de `MoveNext`, porque C# prohíbe `yield` dentro de `try/catch`), de modo que `Finish()` siempre escribe el resumen.
5. **PlayMode se mantiene hasta terminar.** `NeutralizeRestaurantPlayModeBatch()` retira de nuevo el handler `StateChanged`, retira `Tick` de `EditorApplication.update` (por reflexión sobre el campo delegado, solo en esta sesión) y descarta el `scenario` armado. Se invoca en `ExitingEditMode` y se re-invoca en `EnteredPlayMode` (tras la recarga de dominio) antes de lanzar la secuencia, cubriendo cualquier orden de suscripción.

**Nota:** se conserva la corrección previa del Director sobre el nombre del estado (`PlayModeStateChange.ExitingEditMode`; `EnteringPlayMode` no existe y no se reintrodujo).

**Validación:** estática (Unity no ejecutado, por indicación de la tarea); cada miembro usado fue grepeado contra su declaración en el proyecto (p. ej. `FindObjectsByType<Canvas>(FindObjectsInactive, FindObjectsSortMode)` ya se usa en `QAGeometricoRestaurante.cs`, `PhoneUIController.cs` declara su canvas en `ScreenSpaceOverlay`, `RestaurantPlayModeBatch.Tick/scenario` existen como static private).
