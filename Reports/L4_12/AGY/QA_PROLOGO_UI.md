# QA_PROLOGO_UI — Auditoría y Correcciones de `03_Prologue`

- **Fecha**: 2026-12-22
- **Agente**: Antigravity (Gemini Hydrogen Medium)
- **Estado**: ENTREGADA_PARA_REVISION
- **Alcance permitido**: `Assets/_Projet/Scripts/UI/PrologueController.cs`, `Assets/_Projet/Scripts/UI/PrologueVisualController.cs` y pruebas EditMode nuevas en `Assets/_Projet/Scripts/Core/Editor/QaPrologoUiEditModeTests.cs`.

---

## 1. Hallazgos en Código (con `archivo:linea`)

### 1.1 Contraste roto en botones estilizados sobre madera/oscuro (BUG REAL)
- **Ubicación**: `Assets/_Projet/Scripts/UI/PrologueVisualController.cs:486-500` (`StyleButton`)
- **Detalle**: `StyleButton(Button btn, Color baseColor)` asignaba `img.color = baseColor` cuando `img.sprite == null` (por ejemplo `skipIntroBtn` con `ColorWoodBase` `#5C381E`, `mentorContinueBtn` con `ColorSuccess`, `backFromCharacterBtn`/`backFromOutfitBtn`/`backFromWelcomeBtn` con `ColorWoodBase`, `prevCharacterBtn`/`nextCharacterBtn` con `ColorWoodDark`) y luego sobrescribía incondicionalmente `btnText.color = UIDesignTheme.ColorTextDark` (`#2A160A`), dejando texto marrón muy oscuro sobre botones oscuros y también sobrescribiendo textos blancos sobre sprites de botones de `03_Prologue.unity`.
- **Corrección**: En `StyleButton`, cuando se aplica `baseColor` sin sprite se evalúa su luminancia (`0.299*r + 0.587*g + 0.114*b < 0.55f`) para usar `UIDesignTheme.ColorTextLight` en fondos oscuros y `UIDesignTheme.ColorTextDark` en claros; cuando hay sprite, se preserva el texto claro existente (`r,g,b > 0.8f`).

### 1.2 Posible doble disparo en `Update()` al seleccionar `Saltar intro` con Enter / Gamepad A (BUG REAL)
- **Ubicación**: `Assets/_Projet/Scripts/UI/PrologueController.cs:183-213` (`Update`)
- **Detalle**:
  1. En los pasos narrativos `0` y `5`, `Update()` verificaba `EventSystem.current.currentSelectedGameObject == backFromWelcomeBtn.gameObject`, pero no comprobaba `skipIntroBtn.gameObject`. Si el jugador navegaba con teclado/gamepad hasta `skipIntroBtn` (enlazado vía `selectOnUp = skipIntroBtn`) y pulsaba `Enter` o botón `A` (`buttonSouth`/`JoystickButton0`), `EventSystem` ejecutaba `SkipIntro()` y `Update()` podía disparar además `OnMentorContinue()` o `OnEnterRestaurant()` en el mismo cuadro.
  2. Bajo `#if ENABLE_INPUT_SYSTEM`, `skipPressed` comprobaba `gamepad.startButton.wasPressedThisFrame` pero no `Keyboard.current.escapeKey.wasPressedThisFrame`.
- **Corrección**: Se añadió el chequeo de `skipIntroBtn.gameObject` en el guard de `EventSystem.current.currentSelectedGameObject` para `advanceKey`, y se incorporó `Keyboard.current.escapeKey.wasPressedThisFrame` bajo `#if ENABLE_INPUT_SYSTEM`.

### 1.3 Orden de apilado de `skipIntroBtn` y `raycastTarget` en fondo (BUG REAL)
- **Ubicaciones**:
  - `Assets/_Projet/Scripts/UI/PrologueController.cs:401-405` (`ShowStep`)
  - `Assets/_Projet/Scripts/UI/PrologueVisualController.cs:111-118` (`SetupBackgroundAspectFitter`)
- **Detalle**:
  1. `EnsureEnhancedUIElements()` crea `skipIntroBtn` antes que `BuildMentorIntroPanel()`, dejando al panel del paso 0 como hermano posterior en la jerarquía.
  2. `SetupBackgroundAspectFitter()` no forzaba `villaBackgroundImage.raycastTarget = false` (a diferencia de `atmosphericOverlayImage` y `transitionOverlay`).
- **Corrección**: `ShowStep()` ahora llama a `skipIntroBtn.transform.SetAsLastSibling()`, y `SetupBackgroundAspectFitter()` fuerza `villaBackgroundImage.raycastTarget = false`.

---

## 2. Puntos Verificados Sin Defectos Bloqueantes

- **Tipografía móvil (`2400x1080` y `1280x720`) y PC (`1920x1080`)**: `PrologueVisualController.ApplyMobileTypography()` (`PrologueVisualController.cs:354-396`) calcula `minRefFontSize = Mathf.Max(24, Mathf.CeilToInt(16f / Mathf.Max(0.5f, scale)))`. Con el `CanvasScaler` de `03_Prologue.unity` (`1920x1080`, `matchWidthOrHeight = 0.5f`), a `1280x720` (`scale = 0.6667`) garantiza `24 * 0.6667 = 16 pt` efectivos, y a `2400x1080` (`scale ≈ 1.118`) garantiza `>= 26.8 pt` efectivos. `ApplyResponsiveLayout()` (`PrologueVisualController.cs:401-429`) escala paneles proporcionalmente sin recortar textos (`HorizontalWrapMode.Wrap`).
- **Avance por toque sin doble salto**: `PrologueController.Update()` (`PrologueController.cs:181, 215-236`) y `ShowStep()` (`PrologueController.cs:388`) actualizan `lastAdvanceFrame = Time.frameCount`, bloqueando dos avances en el mismo cuadro, y `IsPointerOverAnyButton()` (`PrologueController.cs:239-256`) evita disparar `tapAnywhere` al pulsar cualquier `Button`.
- **Sin pantalla negra ante sprites/clips/escenas faltantes**:
  - `LoadMentorPortraitSprite()`, `UpdateCharacterDisplay()` y `UpdateOutfitDisplay()` deshabilitan `Image.enabled` si el sprite es nulo (sin placeholders blancos).
  - `AudioManager.ExistingInstance` se verifica contra `null` antes de reproducir música o clics.
  - `PrologueVisualController.FadeToBlackAndLoadRoutine()` (`PrologueVisualController.cs:176-288`) resuelve respaldo `02_Restaurant` -> `01_MainMenu` y si falla restaura el overlay (`alpha = 0`, `SetActive(false)`) y habilita reintento (`ResetEntryStateForRetry()`).
- **Carga única de `02_Restaurant` y no repetición en partidas guardadas**:
  - `SkipIntro()`, `OnEnterRestaurant()` y `CompletePrologueAndEnterRestaurant()` bloquean reentradas mediante `isEnteringRestaurant`, deshabilitan `enterRestaurantBtn`/`skipIntroBtn`/`backFromWelcomeBtn`, y `PrologueVisualController.TransitionToScene()` bloquea con `isTransitioning`.
  - `PrologueController.Start()` (`PrologueController.cs:113-126`) detecta `save.prologueCompleted == true` y redirige inmediatamente a `manager.GetTargetGameplayScene()` (`02_Restaurant`) sin iniciar el prólogo.
- **Botón atrás de Android**: `KeyCode.Escape` activa `SkipIntro()` en `Update()` sin invocar `Application.Quit()`, evitando el cierre de la app.

---

## 3. Pruebas y Verificación

- **Pruebas EditMode añadidas**: `Assets/_Projet/Scripts/Core/Editor/QaPrologoUiEditModeTests.cs` (`[Category("VDC_QA_PROLOGO_UI")]`) con cobertura para `2400x1080`, `1280x720`, `1920x1080`, no bloqueo por raycasts de fondo, orden de `skipIntroBtn`, contraste de botones oscuros, no doble carga en `SkipIntro` / reingreso con `prologueCompleted = true`, y sprites faltantes.
- **Ejecución en Unity**: `NOT_RUN` (prohibición explícita de ejecutar Unity en esta sesión).
