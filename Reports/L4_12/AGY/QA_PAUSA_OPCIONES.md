# QA_PAUSA_OPCIONES — Auditoría de Pausa, Opciones y SafeArea

- **Fecha**: 2026-12-22
- **Agente**: Antigravity (Gemini Hydrogen Medium)
- **Ámbito**: `Assets/_Projet/Scripts/UI/PauseMenuUI.cs`, `Assets/_Projet/Scripts/UI/SafeAreaController.cs`, `Assets/_Projet/Scripts/UI/SafeAreaFitter.cs`
- **Resoluciones evaluadas**: Móvil apaisado (`2400x1080` con notch/isla en ambas orientaciones `LandscapeLeft`/`LandscapeRight`, `1280x720`) y PC (`1920x1080`, `1280x720`).
- **Restricciones**: Sin ejecutar Unity, sin comandos `git` destructivos, sin tocar arte, escenas, `SaveData.cs` ni fórmulas.

---

## 1. Resumen de Verificación por Eje

| Eje | Estado | Evidencia `archivo:línea` |
| --- | --- | --- |
| Pausar detiene tiempo, música, SFX y radio; reanudar restaura todo | **CONFORME** | `PauseMenuUI.cs:799-847`, `PauseMenuUI.cs:109-113`, `AudioManager.cs:161-172`, `CustomRadioManager.cs:210-247` |
| Botón Atrás Android y ESC abren/cierran pausa sin congelar | **CORREGIDO (1 bug)** | `PauseMenuUI.cs:133-171`, `PauseMenuUI.cs:564-576` (guardia en `StartMovePadMode`) |
| Volver al menú principal guarda antes | **CONFORME** | `PauseMenuUI.cs:849-854` |
| Salir en PC guarda | **CONFORME** | `PauseMenuUI.cs:871-880` |
| Sliders de volumen se aplican y persisten | **CONFORME** | `PauseMenuUI.cs:313-316`, `PauseMenuUI.cs:690-791`, `PhoneUIController.Apps.cs:607-715` |
| SafeArea respeta notch e isla en ambas orientaciones apaisadas y al rotar | **CONFORME** | `SafeAreaController.cs:25-69`, `SafeAreaFitter.cs:13-59`, `PauseMenuUI.cs:209-214` |
| Fuentes mínimo 14 pt | **CONFORME** | `PauseMenuUI.cs:214,220,275,283,415,423,474,514,540,679,709` (rango `14–34 pt`) |
| Botones al frente y sin bloqueadores fantasma | **CONFORME** | `PauseMenuUI.cs:192,209-214,330,614,721-772` |

---

## 2. Hallazgos Detallados y Correcciones

### 2.1. Riesgo de bloqueo suave al entrar a edición táctil sin `MobileTouchControlsUI` (CORREGIDO)
- **Ubicación**: `Assets/_Projet/Scripts/UI/PauseMenuUI.cs:564-576` (`StartMovePadMode`).
- **Hallazgo**: `StartMovePadMode()` ocultaba `touchSettingsModalRoot` y `modalRoot` antes de comprobar `MobileTouchControlsUI.Instance != null`. Si el singleton táctil no estuviera presente en escena, el jugador quedaba con `isPaused = true` y `Time.timeScale = 0f` sin ningún modal ni botón visible para reanudar.
- **Corrección aplicada**: Se agregó guardia temprana `if (MobileTouchControlsUI.Instance == null) return;` al inicio de `StartMovePadMode()` antes de ocultar los paneles.

### 2.2. Revisión de corrida previa interrumpida
- **PauseMenuUI.cs**: Se verificó el estado completo de las modificaciones previas (`PauseReservePixels`, `VolverAlRestaurante`, `MusicVolumeRow` / `RadioVolumeRow`, `ReleasePause()` unificado en `OnDestroy`/`Resume`/`SaveAndReturnToMenu`/`QuitGame`, guardia `SaveManager.Instance`, `IsKitchenPanelOpen` con `UIInputFocusGuard.KitchenBlocksInput`, manejo de `isEditMode` con `Escape`). Llaves balanceadas (`86/86`), sin código truncado ni referencias rotas.
- **SafeAreaController.cs**: `OnEnable()`, guardia `Screen.width <= 0 || Screen.height <= 0` previa a lectura/cálculo, `Mathf.Clamp01` en las 4 anclas, detección en `Update` de cambios en `Screen.safeArea`, `Screen.width`, `Screen.height` y `Screen.orientation` (cubre rotación 180° entre `LandscapeLeft` y `LandscapeRight` donde ancho/alto no cambian pero el notch/isla cambia de lado). Llaves balanceadas (`7/7`).
- **SafeAreaFitter.cs**: `OnEnable()`, guardia `rectTransform == null` y `Screen.width <= 0 || Screen.height <= 0`, `Mathf.Clamp01` en las 4 anclas, detección en `Update` de `safeArea`, tamaño y `Screen.orientation`. Llaves balanceadas (`7/7`).

### 2.3. Verificación de layout en `2400x1080`, `1280x720` y PC
- `PauseCanvas` (`PauseMenuUI.cs:194-197`) usa `ScaleWithScreenSize` (`1920x1080`, `matchWidthOrHeight = 0.5f`).
  - En `2400x1080`: `scaleFactor ≈ 1.118`, alto lógico `≈ 966 px`.
  - `PauseModal` mide `580x560` centrado (`content` útil `392 px` de alto; suma de 6 filas + 5 espaciados = `366 px <= 392 px`).
  - `TouchSettingsModalRoot` (`ModalCard`) mide `620x620` centrado (`content` útil `472 px` de alto; suma de 8 filas + 7 espaciados = `400 px <= 472 px`).
  - En `1280x720`: `scaleFactor ≈ 0.667`, resolución lógica exacta `1920x1080`.
- `PauseSafeArea` (`PauseMenuUI.cs:209-221`) contiene `PauseButton` (`x: [-120, -16]`) y `VolverAlRestaurante` (`x: [-380, -136]`), sin solapamiento entre ambos (`16 px` de separación) y dentro del área segura.
- `modalRoot` se inicializa inactivo (`PauseMenuUI.cs:330`), evitando bloqueadores fantasma (regla 4.6.1). Todos los `Text` tienen `raycastTarget = false` (`PauseMenuUI.cs:614`) y tamaños `>= 14 pt` (mínimo observado `14 pt` en etiquetas/botones de `TouchSettingsModal`).

---

## 3. Pruebas y Estado de Compilación

- **Unity EditMode / PlayMode**: `NOT_RUN` (prohibición explícita de ejecutar Unity en esta sesión).
- **Verificación estática realizada**: Balance de llaves en los 3 archivos (`diff = 0`), verificación de símbolos referenciados (`AudioManager`, `CustomRadioManager`, `RestaurantDoorTrigger`, `ShopTransitionManager`, `PhoneUIController`, `MobileTouchControlsUI`, `UIInputFocusGuard`).
- **Suites recomendadas al ejecutar Unity**: `AudioRevisionEditModeTests`, `OwnerDecisionsEditModeTests`, `UiCocinaHudFixEditModeTests`, `MobileSafeAreaAndFallbackHudEditModeTests`, `L6_04_MovilidadEditModeTests`.
