# QA_MENU_PARTIDAS — Auditoría de Menú Principal y Flujo de Partidas (`01_MainMenu`)

**Fecha:** 2026-12-24  
**Alcance:** `Assets/_Projet/Scripts/UI/MainMenuController.cs`, relación de solo lectura con `Assets/_Projet/Scripts/Save/SaveManager.cs`, escena `Assets/_Projet/Scenes/01_MainMenu.unity` (solo lectura), y pruebas EditMode en `Assets/_Projet/Scripts/Core/Editor/MenuPartidasEditModeTests.cs`.

---

## 1. Hallazgos por Criterio de Auditoría

### a) Botón Continuar (`CanContinueGame`) y escena destino (`02_Restaurant` / `03_Prologue`)
- **Estado:** **OK (verificado en código)**
- `MainMenuController.Start()` instancia `SaveManager` si no existe y evalúa `SaveManager.Instance.CanContinueGame()` (`currentSaveData != null && currentSaveData.hasStartedGame`), ocultando y desactivando `continueButton` cuando no hay partida continuable.
- `OnContinueClicked()` consulta `SaveManager.Instance.GetTargetGameplayScene()`:
  - Si `hasStartedGame == true` y `currentSceneName` corresponde a escena urbana/tienda (`IsNonRestaurantGameplayScene`), redirige a `02_Restaurant` con `ShopTransitionManager.PendingInteriorEntry = true`.
  - Si `!prologueCompleted` y `03_Prologue` está disponible, devuelve `03_Prologue`.
  - En caso contrario, devuelve `02_Restaurant`.

### b) Nueva partida con partida existente (confirmación y cancelación segura)
- **Estado:** **OK con ajuste menor en modal de respaldo**
- `OnPlayClicked()` verifica `CanContinueGame()`. Si existe partida continuable, muestra `confirmNewGamePanel` (foco inicial en `cancelNewGameBtn`) o `ShowFallbackConfirmationModal()` con texto claro (`"¿Comenzar una nueva partida?\nSe perderá el progreso guardado actual."`).
- `CancelNewGame()` oculta el modal y no llama a `StartNewGame()` ni modifica `SaveData`.
- **Ajuste menor:** En `ShowFallbackConfirmationModal()`, se reemplazó `Destroy(modalGO)` por `if (Application.isPlaying) Destroy(modalGO); else DestroyImmediate(modalGO);` para paridad con `ShowSceneLoadError` y `HandleBackPressed` en EditMode.

### c) Reinicio completo en Nueva partida y limpieza de managers estáticos / colas de avisos
- **Estado:** **Bug confirmado y corregido en `MainMenuController.cs` y `HUDController.cs`**
- `SaveManager.StartNewGame()` (solo lectura) ya reinicia `SaveData` (`coins = ChileEconomyPrices.InitialWorkingCapital = 250000`, `level = 1`, `prologueCompleted = false`, `hasStartedGame = true`), limpia claves de tutorial y volumen legacy en `PlayerPrefs` (`ClearNewGameTutorialPreferences()`), y sincroniza `AudioManager` con `1f`.
- **Bug detectado:** `MainMenuController.StartNewGameAndLoad()` no limpiaba los managers estáticos ni las colas de avisos supervivientes de una sesión previa al iniciar una nueva partida desde `01_MainMenu`:
  - `DayStatsTracker` conservaba contadores de la jornada (`CustomersServed`, `Income`, etc.), su suscripción a `RestaurantOperatingManager` y su historial `VDC_DayHistory` en `PlayerPrefs`.
  - `EscapeRouter` y `UIInputFocusGuard` conservaban su pila `backStack` y marcas de frame consumido.
  - `OrderBoardService.Instance` (`DontDestroyOnLoad`) podía conservar órdenes activas (`SaveManager.IsNonRestaurantGameplayScene("01_MainMenu")` es `false`).
  - Colas de avisos en `HUDController`, `QuestHUDTrackerUI` y `NarrativeBubbleUI` no se vaciaban explícitamente.
  - `musicVolumeSlider` y `sfxVolumeSlider` en el menú no reflejaban los valores reseteados (`1f`).
- **Corrección mínima aplicada:**
  - En `Assets/_Projet/Scripts/UI/HUDController.cs`: se agregó `public void ClearNotificationQueue()`.
  - En `Assets/_Projet/Scripts/UI/MainMenuController.cs`: se agregó `ResetStaticAndNoticeStateForNewGame()` invocado desde `StartNewGameAndLoad()`, limpiando `DayStatsTracker` (`DetachOperatingManager`, `Reset`, `ClearDayHistory`), `EscapeRouter.ResetForTests()`, `UIInputFocusGuard.ReleaseTextFocus()`, `OrderBoardService.Instance?.ClearAllOrders()`, `HUDController.Instance?.ClearNotificationQueue()`, `QuestHUDTrackerUI.Instance?.HideRewardToast()` y `NarrativeBubbleUI.Instance?.ClearAll()`, además de sincronizar `musicVolumeSlider`/`sfxVolumeSlider` con `SetValueWithoutNotify`.

### d) Protección contra doble pulsación rápida en Continuar / Nueva partida
- **Estado:** **OK (verificado en código)**
- `RequestScene()` establece `sceneTransitionRunning = true` y ejecuta `SetTransitionButtonsInteractable(false)` de forma síncrona antes de iniciar `TransitionAndLoad()`.
- `OnContinueClicked()`, `OnPlayClicked()`, `ConfirmNewGame()` y `StartNewGameAndLoad()` retornan inmediatamente si `sceneTransitionRunning` es `true`.

### e) Tipografía mínima 14 pt, sin cuadros blancos y botón Atrás coherente
- **Estado:** **OK (verificado en escena y scripts)**
- Inspección de `Assets/_Projet/Scenes/01_MainMenu.unity`: todos los componentes `Text` tienen `fontSize >= 18` (mínimo observado: `18` pt). Las imágenes sin sprite (`TransitionOverlay`, `StartPrompt`) tienen colores explícitos no blancos (marrón oscuro y transparente); los paneles/botones tienen sprite asignado.
- En `MainMenuController.cs`, `MainMenuVisualController.cs` y `MainMenuJuiceController.cs`: todos los textos generados en runtime usan `>= 15` pt (mínimo `15` pt en subtítulo, `17-32` pt en botones y títulos) y fondos con color explícito (`ColorParchment`, `ColorWoodBase`, `ColorDanger`, etc.).
- `HandleBackPressed()` (vía `EscapeRouter.TryConsume(EscapePriority.Dialog)`) cierra en orden `sceneErrorModal` -> `optionsPanel` -> `creditsPanel` -> `confirmNewGamePanel` restaurando foco al botón principal; en raíz móvil cierra la aplicación y en PC mantiene el botón explícito `Salir`.

---

## 2. Archivos Modificados / Creados

1. [MainMenuController.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/MainMenuController.cs) — limpieza de managers estáticos/colas de avisos y sincronización de sliders en `StartNewGameAndLoad()`, y `DestroyImmediate` en `ShowFallbackConfirmationModal()` fuera de PlayMode.
2. [HUDController.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/HUDController.cs) — método público `ClearNotificationQueue()`.
3. [MenuPartidasEditModeTests.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/MenuPartidasEditModeTests.cs) — suite EditMode (`[Category("QA_MENU_PARTIDAS")]`) con `MockSaveManager`, ruta aislada, sin `DontDestroyOnLoad`, sin bucles `while`, y `TearDown` con `try/finally` restaurando campos estáticos reales.
4. [QA_MENU_PARTIDAS.md](file:///D:/escritorio/juego%20creado/My%20project/Reports/L4_12/AGY/QA_MENU_PARTIDAS.md) — este informe.

*No se modificaron `SaveManager.cs`, `SaveData.cs`, `QuestSO.cs`, fórmulas de economía, arte ni escenas.*

---

## 3. Verificación (`python Reports/Dispatch/precompila.py`)

```text
Assembly-CSharp: 0 errores (7 archivos nuevos)
Assembly-CSharp-Editor: 0 errores (159 archivos nuevos)
Jugador-PC: 0 errores (7 archivos nuevos)
Jugador-Android: 0 errores (7 archivos nuevos)
```

