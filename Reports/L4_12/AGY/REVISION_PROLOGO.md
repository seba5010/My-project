# REVISION_PROLOGO — Auditoría de código del prólogo (`03_Prologue`)

**Alcance (solo lectura):** `Assets/_Projet/Scripts/UI/PrologueController.cs`,
`Assets/_Projet/Scripts/UI/PrologueVisualController.cs` y
`Assets/_Projet/Scripts/Core/Editor/PrologoMejorasEditModeTests.cs`.
Contexto: `Reports/L4_12/AGY/FIX_PROLOGO.md` sobre `PROPUESTA_PROLOGO.md`.
No se ejecutó Unity. Se descarta todo hallazgo que no se demuestre por código.

---

## Riesgos solicitados — verificados en código (no son hallazgos)

| Riesgo pedido | Veredicto | Evidencia de código |
|---|---|---|
| Doble `LoadScene` | No presente | `CompletePrologueAndEnterRestaurant()` pone `isEnteringRestaurant = true` y desactiva botones antes de `TransitionToTargetScene` (`PrologueController.cs:968-983`); una segunda pulsación sale temprano. |
| Ciclo `prologueCompleted`/`hasStartedGame` | Cerrado | `Start()` pone `hasStartedGame = true` antes de `GetTargetGameplayScene()` (`PrologueController.cs:127-131`), que devuelve `02_Restaurant`/`05_Vicuna`, nunca `03_Prologue` cuando está completo (`SaveManager.cs:1160-1176`). |
| `Destroy` en modo edición | No aplica | `PrologueController` no tiene `[ExecuteInEditMode]`, por lo que `Awake`/`Destroy(this)` no ejecutan en el editor. |
| `NullReference` por referencias faltantes | Bajo | Todos los accesos a paneles, botones, textos e imágenes están nulo-gardeados (`ShowStep`, `UpdateMentorIntroDisplay`, `CompletePrologueAndEnterRestaurant`, `ApplyVisualThemeToPanels`, etc.). |

---

## Hallazgos (máximo 10, ordenados por severidad)

### 1. Alta — Callejón sin salida en el Paso 5 al fallar la validación de entrada

- **Archivo:línea:** `Assets/_Projet/Scripts/UI/PrologueController.cs:951-984` (validación `:958-966` y retorno sin cambiar de paso); el Paso 5 no recibe botón "Volver" en `EnsureEnhancedUIElements` (`:1004-1089`).
- **Escenario:** El jugador llega al Paso 5 (`welcomeStoryPanel`) con estado inconsistente (`SaveManager.Instance == null` → `saveData == null`, o personaje/uniforme que no pasa `CanEnterRestaurant`). Al pulsar "Abrir mi restaurante", `CompletePrologueAndEnterRestaurant` falla, solo escribe `Debug.LogError` y actualiza `welcomeStoryText`, pero no cambia de paso ni deshabilita nada. El Paso 5 solo tiene "Entrar" y "Saltar intro", y "Saltar intro" re-ejecuta la misma validación fallida → queda atrapado sin salida y sin recarga de escena.
- **Arreglo:** Añadir un botón "Volver" al panel del Paso 5 que retorne al Paso 4 (o 2). En la rama de fallo de `CanEnterRestaurant`, mostrar `failureReason` en UI visible y mantener el paso activo con ruta de salida, en lugar de silenciar la falla.

### 2. Alta — `PrologueVisualController` duplicado cuando ya existe uno en otro GameObject

- **Archivo:línea:** `Assets/_Projet/Scripts/UI/PrologueController.cs:97-110` (`Awake`); `Assets/_Projet/Scripts/UI/PrologueVisualController.cs:48-54` (`OnEnable`/`OnDisable`).
- **Escenario:** `Awake` solo comprueba `GetComponent<PrologueVisualController>() == null` en el GameObject propio. Si la escena ya tiene un `PrologueVisualController` en otro GameObject, se añade una segunda instancia en este. Ambas se suscriben a `PrologueController.OnStepChanged`, por lo que `HandleStepChanged` ejecuta `AnimatePanelOpen` dos veces por cambio de paso: dos corrutinas compiten escalando/alfando el mismo `RectTransform`/`CanvasGroup`, rompiendo el fade de entrada/salida del prólogo.
- **Arreglo:** Buscar un `PrologueVisualController` existente en escena antes de añadir uno (`FindObjectOfType`/reutilizar) y, si se añade un duplicado, destruirlo en vez de dejarlo suscrito.

### 3. Media — `PrologueVisualController` inicia fade-in aunque `Start()` redirija inmediatamente

- **Archivo:línea:** `Assets/_Projet/Scripts/UI/PrologueVisualController.cs:139-146` (`SetupTransitionOverlay` arranca `FadeFromBlackRoutine`); `Assets/_Projet/Scripts/UI/PrologueController.cs:120-137` (`Start` redirige cuando `prologueCompleted == true`).
- **Escenario:** Al cargar `03_Prologue` con prólogo ya completado, `Start()` redirige a `02_Restaurant`/`05_Vicuna` sin esperar, pero `Awake()` del visual controller ya arrancó una corrutina de fade-in de 0.25 s sobre `PrologueTransitionOverlay`. El jugador ve un parpadeo de negro/fondo antes de la carga; si la siguiente escena carga rápido, el overlay puede quedar en estado intermedio. Rompe la promesa de transición suave (Mejora 7).
- **Arreglo:** Cuando `Start()` vaya a redirigir (`prologueCompleted == true`), no iniciar el fade-in del visual controller (saltear `SetupTransitionOverlay` o desactivar el overlay) y llamar directo a `SceneManager.LoadScene`.

### 4. Media — `ApplyResponsiveLayout` clampa paneles sin reflujo ni scroll

- **Archivo:línea:** `Assets/_Projet/Scripts/UI/PrologueVisualController.cs:287-323` (`ApplyResponsiveLayout`, `ClampPanelSize`).
- **Escenario:** `ClampPanelSize` solo reduce `sizeDelta` del panel a `maxW/maxH` (`maxH = containerH * 0.86`), sin añadir `ScrollRect` ni reposicionar el contenido interno. En móvil vertical pequeño, `outfitSelectPanel` (base 980×680) u otros paneles pueden quedarse más bajos que su contenido, dejando botones/textos inaccesibles sin forma de desplazarse (Mejora 12 a medio implementar).
- **Arreglo:** Cuando `baseSize` exceda `maxH`, envolver el panel en un `ScrollRect` o escalar uniformemente su contenido; garantizar que `maxH` nunca reduzca el panel por debajo del alto mínimo de sus elementos.

### 5. Media-Baja — `PrologoMejorasEditModeTests` depende de assets de `Resources/Characters` y lanza carga de escena en EditMode

- **Archivo:línea:** `Assets/_Projet/Scripts/Core/Editor/PrologoMejorasEditModeTests.cs:157-160` (test 2 requiere un `CharacterSO` con `ChefBlack` completo: `Assert.That(candidate, Is.Not.Null)`); `:281-283` (test 9 requiere `andres_arica` con `ChefBlack` sí y `ChefWhite` no); `:165` (`InvokeMethod(controller, "OnEnterRestaurant")` → `CompletePrologueAndEnterRestaurant` → corrutina → `SceneManager.LoadScene("02_Restaurant")`).
- **Escenario:** Las pruebas 1, 2 y 9 fallan en el *setup* si el proyecto no tiene el/los assets exactos de personajes (frágil al entorno, no a la lógica). Además, el test 2 dispara una corrutina de `TransitionToScene` que tras el fade llama `SceneManager.LoadScene` dentro de EditMode, pudiendo recargar la escena del editor durante la suite.
- **Arreglo:** Crear los `CharacterSO` de prueba con `ScriptableObject.CreateInstance` e inyectarlos en `availableCharacters` por reflexión (como ya hace el fallback de `LoadAvailableCharacters`); y evitar la carga real de escena en el test 2 (stub de `PrologueVisualController` o interceptar `TransitionToScene`).

### 6. Media-Baja — `SkipIntro()` desde el Paso 0 falla en silencio sin feedback visual

- **Archivo:línea:** `Assets/_Projet/Scripts/UI/PrologueController.cs:951-966` (`CanEnterRestaurant` falla → solo `Debug.LogError`); `:961-964` (el texto de error en `welcomeStoryText` solo se escribe si `currentStep == 5`); `:571-619` (`SkipIntro`).
- **Escenario:** En el Paso 0 (Don Mateo), si `SkipIntro()` llega a `CompletePrologueAndEnterRestaurant` y la validación falla (`SaveManager` nulo, `saveData == null`, o personaje/uniforme inconsistente), el método solo registra `Debug.LogError` y **no** actualiza ningún texto (el bloque de feedback está condicionado a `currentStep == 5`). El jugador pulsa "Saltar intro"/"Empezar" y no ocurre nada, sin mensaje ni salida.
- **Arreglo:** Mostrar `failureReason` en un texto de error visible desde cualquier paso (reutilizar `nameErrorText` o un `Text` dedicado), y en `SkipIntro` asegurarse de preseleccionar un personaje con uniforme válido o redirigir al Paso 4 cuando no haya uniforme disponible.

---

**Nota de compatibilidad:** `Update()` (`PrologueController.cs:186-232`) ya cubre avance por tap/clic, `Enter`/`Space`/`Submit`, `JoystickButton0` y, bajo `ENABLE_INPUT_SYSTEM`, `Gamepad.current.buttonSouth`, con bloqueo de avance mientras se escribe el nombre (`UIInputFocusGuard.IsTextInputFocused && currentStep == 1`, `:189`). No se halló bug de avance accidental ni de táctil/gamepad en el código revisado.
