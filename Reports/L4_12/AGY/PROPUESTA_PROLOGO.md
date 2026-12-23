# PROPUESTA DE MEJORA DEL PRÓLOGO (`03_Prologue`)

> **Encargo**: describir con precisión la intro actual y proponer mejoras priorizadas para una primera impresión cozy en móvil y PC.
> **Modo**: solo lectura. No se ejecutó Unity, no se modificó código, escena, arte, `QuestSO` ni ningún asset. El único archivo escrito es este informe.
> **Fecha**: 2026-12-22
> **Archivos inspeccionados**: `Assets/_Projet/Scripts/UI/PrologueController.cs`, `Assets/_Projet/Scripts/UI/PrologueVisualController.cs`, `Assets/_Projet/Scripts/Core/Editor/PrologueIntegrationTest.cs`, `Assets/_Projet/Scenes/03_Prologue.unity` (YAML completo), más lecturas de contexto en `MainMenuController.cs`, `SaveManager.cs`, `SaveData.cs`, `TutorialManager.cs`, `AudioManager.cs` y `RestaurantSceneSetupEditor.cs`.

---

## 1. QUÉ MUESTRA HOY LA INTRO

### 1.1. Rol real de la escena

Hoy `03_Prologue` **no es una intro narrativa ni una cinemática**: es un **asistente de creación de identidad en 5 páginas** dentro de una sola escena. No hay video, Timeline, diálogo de historia ni presentación de personajes del mundo. La secuencia arranca directamente preguntando el nombre del jugador.

- Una sola escena: `Assets/_Projet/Scenes/03_Prologue.unity`.
- Cinco paneles uGUI que `PrologueController.ShowStep(int)` activa/desactiva (`PrologueController.cs:282-312`).
- Al abrir, solo el **Paso 1** está activo; los pasos 2–5 están desactivados en el YAML.
- Fondo estático: dos `SpriteRenderer` pixel art (`Scenery_Left`, `Scenery_Right`) más un velo cálido semitransparente (`BackgroundShade`).
- No aparece ningún NPC, mentor ni personaje del restaurante. Los únicos "personajes" son las vistas previas del protagonista que el jugador elige entre los `CharacterSO` de `Resources/Characters` (36 assets a la fecha).

### 1.2. Páginas y textos exactos

Los textos marcados **(YAML)** son los serializados en la escena; los marcados **(runtime)** son los que `PrologueController` sobrescribe al mostrar el paso.

#### Paso 1 — `Step1_NameInputPanel` (activo al iniciar)

| Elemento | Texto | Tamaño |
| :--- | :--- | :--- |
| `Title` | `¡BIENVENIDO A VILLA DEL CHEF!` **(YAML)** | 34 |
| `Prompt` | `Hola... ¿cómo te llamas, nuevo Chef?` **(YAML)** | 24 |
| `InputField` placeholder | `Ingresa tu nombre...` **(YAML)** | 20 itálica |
| `SubmitBtn` | `CONTINUAR ▶` **(YAML)** | 18 negrita, BestFit 11–22 |
| `ErrorText` | vacío; se rellena con `Por favor ingresa un nombre para tu Chef.` **(runtime)** | 18 |

- El `InputField` no tiene límite de caracteres en escena (`m_CharacterLimit: 0`). El código recorta a 20 caracteres solo al enviar (`PrologueController.cs:326-329`).
- Enter en el campo dispara `OnSubmitName()` mediante `onEndEdit` (solo si el keycode es `Return`/`KeypadEnter`, `PrologueController.cs:264-270`).

#### Paso 2 — `Step2_CharacterSelectPanel`

| Elemento | Texto | Tamaño |
| :--- | :--- | :--- |
| `Title` | `ELIGE A TU PROTAGONISTA` **(YAML)** | 34 |
| `Subtitle` | `Ropa casual — Este aspecto te identificará como habitante de la villa` **(YAML)** | 18 |
| `CharName` | `Nombre de Personaje` **(YAML)** → `CharacterSO.displayName` **(runtime)** | 28 |
| `CharLore` | `Descripción` **(YAML)** → `CharacterSO.description` o `Un entusiasta cocinero listo para hacer historia.` **(runtime)** | 16 |
| `SelectBtn` | `ELEGIR ESTE CHEF ▶` **(YAML)** | 18 negrita |
| `PrevBtn` / `NextBtn` | `◀` / `▶` **(YAML)**, botones de 70×70 | 18 negrita |

- La vista previa usa el sprite de ropa normal (`CharacterOutfit.Normal`) estricto, sin fallback a uniforme de chef (`PrologueController.cs:361-382`).
- El selector se llena desde `Resources/Characters`, filtrando `selectableAsPlayer == true` y `HasCompleteOutfit(Normal)` (`PrologueController.cs:232-257`).
- Si no encuentra ninguno, crea un `CharacterSO` temporal "Alex" **sin sprites ni uniformes**, lo que puede provocar un callejón sin salida (ver §3).

#### Paso 3 — `Step3_ConfirmPanel`

| Elemento | Texto | Tamaño |
| :--- | :--- | :--- |
| `Title` | `CONFIRMAR PROTAGONISTA` **(YAML)** | 32 |
| `Prompt` | `¿Estás seguro?\n\nEste será el protagonista de tu historia.\nNo podrás cambiarlo durante esta partida.` **(YAML)** | 22 |
| `Prompt` | `¿Elegir a <b>{nombre}</b>?\n\nEste será el protagonista de tu historia.\nNo podrás cambiarlo durante esta partida.` **(runtime)** | 22 |
| `Prompt` (ropa de calle) | `¿Elegir a <b>{nombre}</b>?\n\nEste personaje no tiene ropa de chef. ¿Deseas continuar con su ropa de calle?\n\nNo podrás cambiarlo durante esta partida.` **(runtime)** | 22 |
| `ConfirmBtn` / `BackBtn` | `CONFIRMAR` / `VOLVER` **(YAML)** | 18 negrita |

#### Paso 4 — `Step4_OutfitPanel`

| Elemento | Texto | Tamaño |
| :--- | :--- | :--- |
| `Title` | `¿QUÉ UNIFORME DE CHEF QUIERES USAR?` **(YAML)** | 34 |
| `Subtitle` | `Elige tu vestimenta para trabajar dentro de la cocina del restaurante` **(YAML)** | 18 |
| Tarjeta negra | `UNIFORME NEGRO` + botón `ELEGIR CHEF NEGRO` | 24 / 18 |
| Tarjeta blanca | `UNIFORME BLANCO` + botón `ELEGIR CHEF BLANCO` | 24 / 18 |

- Cada tarjeta muestra la vista previa del uniforme (`rnchef` / `rbchef`) solo si el personaje tiene ese conjunto completo; si no, el botón queda deshabilitado (`PrologueController.cs:451-487`).
- **No hay botón de volver** en este paso.

#### Paso 5 — `Step5_WelcomeStoryPanel`

| Elemento | Texto | Tamaño |
| :--- | :--- | :--- |
| `Title` | `¡LAS PUERTAS SE ABREN!` **(YAML)** | 36 |
| `Story` | `¡Bienvenido a Villa del Chef!\n\nLas mesas están puestas, la huerta tiene sus primeros brotes y los clientes comenzarán a llegar pronto.\n\nPrepara tus fogones para deleitar al valle.` **(YAML)** | 22 |
| `Story` | `¡Bienvenido a Villa del Chef, <b>{nombre}</b>!\n\nCon tu {uniforme}, el restaurante está listo para su preparación.\n\nRevisa la cocina, planifica tus compras y abre cuando lo decidas.` **(runtime)** | 22 |
| `EnterBtn` | `ENTRAR AL RESTAURANTE 🍽️` **(YAML)** | 18 negrita |

`{uniforme}` se sustituye por `elegante uniforme negro`, `inmaculado uniforme blanco` o `ropa de calle` (`PrologueController.cs:522-541`).

### 1.3. Personajes y sprites que usa

**Personajes**

- No hay ningún personaje fijo en escena: ni Don Mateo, ni clientes, ni ayudante. Las imágenes de personaje (`CharacterImage`, `BlackImg`, `WhiteImg`) están **vacías en el YAML** y se rellenan en runtime desde el `CharacterSO` seleccionado.
- El pool es dinámico: 36 `CharacterSO` en `Assets/_Projet/Resources/Characters` (por ejemplo `alex`, `andres_arica`, `millaray`, `sofia`, `tomas`…), filtrados en runtime.

**Fondo**

- `Scenery_Left`: sprite `Assets/esenario/esenario.png` (GUID `6c08b60a06054454dbbac7d9856d5d80`).
- `Scenery_Right`: sprite `Assets/esenario/ecenario lado derecho.png` (GUID `f09682cd2e396ee4d9bf73dabc486ee9`).
- Ambos a escala 2.4, `y = 4.5`, `sortingOrder = -100`, sobre una cámara ortográfica (`size = 5`) con fondo sólido `RGB(0.12, 0.14, 0.18)`.
- Los dos PNG viven en `Assets/esenario/`, **fuera de `Assets/_Projet/`**.

**UI**

- Paneles: `ui_panel_kitchen_menu.png`, `ui_panel_parchment.png`.
- Botones: `ui_btn_kitchen_wood.png`, `ui_btn_kitchen_success.png`, `ui_btn_kitchen_primary.png`.
- Velo: `BackgroundShade` sin sprite, color `RGB(0.12, 0.08, 0.04)` con alfa 0.40.
- Tipografía: fuente integrada de Unity (Arial/LegacyRuntime, `fileID 10102`). No hay fuente cozy personalizada ni TextMeshPro: todo es `UnityEngine.UI.Text` legacy.

### 1.4. Duración

- **No hay duración fija ni temporizadores**: la intro dura lo que el jugador tarde en completar los 5 pasos. No hay auto-avance, ni esperas animadas, ni tiempo máximo.
- Estimación: **35–60 s** para un jugador que escribe su nombre y elige rápido; **90–120 s o más** si compara personajes o lee con calma.
- No hay forma de saltarla. La única acción "hacia atrás" es `VOLVER` en el Paso 3.

### 1.5. Cómo se avanza o se salta

| Entrada | Estado actual |
| :--- | :--- |
| **Ratón** | Funciona mediante uGUI (`GraphicRaycaster` + `StandaloneInputModule`): clic en botones e `InputField`. |
| **Táctil** | Funciona como puntero uGUI. El `InputField` abre el teclado nativo (`m_HideMobileInput: 0`). No hay joystick virtual ni botón de acción: no se necesita en esta escena. |
| **Teclado** | Escribir el nombre y Enter lo envía (condicionado a `Return`/`KeypadEnter`). La navegación UI usa los ejes por defecto `Horizontal`/`Vertical`/`Submit`/`Cancel`. |
| **Gamepad** | **No hay soporte efectivo.** El `EventSystem` no tiene `firstSelectedGameObject` (`03_Prologue.unity:2238`), no hay enlaces de navegación explícitos y no existe mapeo de `A`/`Enter` a "avanzar". En el Paso 1 el `InputField` queda seleccionado por código; en los pasos 2–5 no hay foco. |
| **Saltar** | **No existe.** No hay botón "Saltar", ni ESC, ni atajo de teclado. |
| **Tap para avanzar** | No existe: solo funcionan los botones concretos. |

### 1.6. Música y sonido

- **No hay música propia de la intro.** El `AudioManager` de la escena (`PrologueManagers`) tiene todos sus campos nulos (`musicSource`, `backgroundMusic`, SFX…, `03_Prologue.unity:2532-2543`).
- `AudioManager.AutoResolveClips()` solo autorresuelve SFX; `backgroundMusic` no se resuelve solo (`AudioManager.cs:126-139`).
- No hay SFX conectados a los botones del prólogo.
- Si el jugador viene del menú principal, el `AudioManager` persistente puede seguir reproduciendo la música del menú; la intro no la cambia ni la detiene.

### 1.7. Cómo termina: qué guarda y a dónde va

Al pulsar `ENTRAR AL RESTAURANTE 🍽️` (`PrologueController.OnEnterRestaurant`, `PrologueController.cs:546-575`):

1. Valida con `CanEnterRestaurant(...)`: personaje no nulo, consistencia con la identidad bloqueada y uniforme completo. Si falla, **solo escribe un `Debug.LogError` y no hace nada visible para el jugador**.
2. Escribe en `SaveData`:
   - `playerName = {nombre validado}`
   - `selectedPlayerCharacterID = {characterID confirmado}`
   - `selectedChefOutfit = {uniforme elegido}`
   - `playerCharacterLocked = true`
   - `prologueCompleted = true`
   - `prologueStep = 5`
   - `restaurantOpen = false` (el restaurante inicia cerrado)
3. Llama a `SaveManager.Instance.SaveGame()` (escribe `villadelchef_save.json`).
4. Carga `02_Restaurant`:
   - Si existiera un `PrologueVisualController` en el mismo GameObject, haría fade a negro de 0.25 s.
   - Como **no existe en la escena**, ejecuta directamente `SceneManager.LoadScene("02_Restaurant")`, sin fade.

**No** escribe `hasStartedGame = true` ni `currentSceneName = "02_Restaurant"` en este método.

### 1.8. Cómo se llega a la intro

- `01_MainMenu` → botón **JUGAR** sin partida activa: `MainMenuController.StartNewGameAndLoad()` llama a `SaveManager.StartNewGame()` (reinicia el guardado) y carga `03_Prologue` (`MainMenuController.cs:358-363`).
- Si hay partida activa, JUGAR pide confirmación antes de borrar.
- **CONTINUAR** usa `SaveManager.GetTargetGameplayScene()` (`SaveManager.cs:1160-1176`): si no hay partida, no ha empezado o `prologueCompleted == false`, vuelve a `03_Prologue`; si el prólogo está completo, va a `02_Restaurant` o `05_Vicuna`.

Flujo resumido:

```text
MainMenu (JUGAR) ──► 03_Prologue [1 Nombre → 2 Personaje → 3 Confirmar → 4 Uniforme → 5 Bienvenida] ──► 02_Restaurant (tutorial)
MainMenu (CONTINUAR) ──► 03_Prologue si prologueCompleted == false │ 02_Restaurant / 05_Vicuna si == true
```

---

## 2. MEJORAS PROPUESTAS (12, PRIORIZADAS)

Criterio de prioridad: **P0** = primera impresión / bloqueo de flujo; **P1** = calidad narrativa y robustez; **P2** = pulido.

### 1. [P0] Ritmo acotado a 60–90 s con salto siempre visible

- **Archivo/método**: `PrologueController.cs` → nuevos campos `skipButton`, `stepLabel` y método `SkipIntro()`; `ShowStep()` para refrescar `stepLabel`; `PrologueVisualController.cs` → `HandleStepChanged()` para el nuevo paso inicial.
- **Qué cambia**:
  - Botón `Saltar intro` siempre visible (arriba a la derecha, dentro del safe area), no solo en la portada.
  - Indicador discreto `Paso {n} de 5` para que el jugador sepa cuánto falta.
  - Regla: saltar desde un paso de identidad lleva al inicio del siguiente paso pendiente (o al restaurante si la identidad ya está completa); nunca borra ni reescribe datos ya confirmados.
  - Ritmo objetivo: apertura de Don Mateo 6–10 s + nombre 10 s + personaje 15 s + confirmación 3 s + uniforme 5 s + despedida 5 s ≈ **45–75 s**; tope recomendado 90 s.
- **Texto exacto**: `Saltar intro`; `Paso {n} de 5`.
- **Requiere arte**: No. Se reutilizan los botones existentes.

### 2. [P0] Avance universal: tap, clic, `A`/Enter y foco correcto

- **Archivo/método**: `PrologueController.cs` → nuevo `Update()` (o `OnAdvanceInput()`) y `ShowStep()`; `03_Prologue.unity` → `EventSystem.m_FirstSelected` y navegación de botones.
- **Qué cambia**:
  - En páginas narrativas (portada de Don Mateo y despedida), un tap/clic fuera de los botones, `Enter`, `Space` o el botón `A` del gamepad avanzan.
  - En pasos de elección, no se avanza por accidente: `A`/Enter activan el botón primario enfocado.
  - Al entrar a cada paso, seleccionar el botón primario (`EventSystem.current.SetSelectedGameObject(...)`) para que el gamepad y el teclado tengan foco desde el primer frame.
  - Respetar `UIInputFocusGuard` si hay un teclado virtual abierto.
- **Texto exacto**: `Continuar ▶` en la portada narrativa.
- **Requiere arte**: No.

### 3. [P0] Conectar `PrologueVisualController` a la escena

- **Archivo/método**: `03_Prologue.unity` → añadir el componente a `SafeAreaContainer` y cablear `transitionOverlay`, `villaBackgroundImage` (opcional), `overlayAlpha` y `fadeDuration`; verificar `PrologueVisualController.Awake/Start` y `PrologueController.OnEnterRestaurant`.
- **Qué cambia**:
  - Hoy todo `PrologueVisualTheme` es código muerto en esta escena: no hay fade de entrada, no hay animación de apertura de paneles, no hay fade de salida y la transición final es un corte seco.
  - Con el componente conectado, la intro entra desde negro (0.25 s), los paneles aparecen con escala 0.96→1 y alfa 0→1, y la salida al restaurante hace fade a negro antes de cargar.
  - Si no se quiere tocar la escena, alternativa: eliminar el `GetComponent<PrologueVisualController>()` de `OnEnterRestaurant` y centralizar el fade en `PrologueController`.
- **Texto exacto**: no aplica.
- **Requiere arte**: No. Se reutiliza el overlay existente.

### 4. [P0] Legibilidad móvil: mínimo 16 pt efectivos

- **Archivo/método**: `PrologueVisualController.cs` → nuevo `ApplyMobileTypography()` llamado al final de `ApplyVisualThemeToPanels()`; `03_Prologue.unity` → `CanvasScaler` y tamaños de texto si se prefiere fijarlos en escena.
- **Qué cambia**:
  - Hoy el cuerpo está en 16–18 y los botones en BestFit 11–22, con `CanvasScaler` 1920×1080 y `match = 0.5` (`03_Prologue.unity:1311-1322`). En un teléfono 1280×720 el tamaño efectivo cae a ~10.7–12 px.
  - Regla propuesta: piso de **16 px efectivos** para textos secundarios y **20–22 px** para cuerpo y botones; títulos 36–40.
  - Implementación sugerida: `foreach (var t in panel.GetComponentsInChildren<Text>(true)) { t.fontSize = Mathf.Max(t.fontSize, 20); if (t.resizeTextForBestFit) t.resizeTextMinSize = Mathf.Max(16, t.resizeTextMinSize); }`, más un test en 1280×720 y 1920×1080.
  - Mantener contraste cálido oscuro sobre pergamino.
- **Texto exacto**: no aplica (es tamaño).
- **Requiere arte**: No. Opcional: fuente TTF cozy (no es arte, es fuente).

### 5. [P1] Textos más cálidos, cortos y sin "valle", "Vicuña" ni "Elqui"

- **Archivo/método**: `RestaurantSceneSetupEditor.cs::SetupPrologueScene()` (textos serializados) y `PrologueController.cs::UpdateWelcomeStoryDisplay()` / `GetCharacterConfirmationMessage()` / `OnSubmitName()` (textos runtime).
- **Qué cambia**: reemplazar los textos largos y administrativos por frases cortas, en español chileno neutro, útiles también si la intro se graba en video.

| Hoy | Propuesto |
| :--- | :--- |
| `¡BIENVENIDO A VILLA DEL CHEF!` | `¡Hola, chef!` |
| `Hola... ¿cómo te llamas, nuevo Chef?` | `¿Cómo te llamas?` |
| `Ingresa tu nombre...` | `Escribe tu nombre…` |
| `CONTINUAR ▶` | `Continuar ▶` |
| `Por favor ingresa un nombre para tu Chef.` | `Escribe un nombre de 1 a 20 letras.` |
| `ELIGE A TU PROTAGONISTA` | `Elige tu personaje` |
| `Ropa casual — Este aspecto te identificará como habitante de la villa` | `Así te verán tus clientes.` |
| `Un entusiasta cocinero listo para hacer historia.` | `Un cocinero con ganas de aprender.` |
| `¿QUÉ UNIFORME DE CHEF QUIERES USAR?` | `¿Qué uniforme usarás?` |
| `Elige tu vestimenta para trabajar dentro de la cocina del restaurante` | `Elige cómo empezar tu primer día en la cocina.` |
| `¡LAS PUERTAS SE ABREN!` | `¡Tu restaurante te espera!` |
| `ENTRAR AL RESTAURANTE 🍽️` | `Abrir mi restaurante ▶` (evita el emoji: el texto legacy puede no tener glifo) |

- **Requiere arte**: No.

### 6. [P1] Presentar a Don Mateo y el objetivo: "abre tu propio restaurante"

- **Archivo/método**: `RestaurantSceneSetupEditor.cs::SetupPrologueScene()` → nuevo `Step0_MentorIntroPanel`; `PrologueController.cs` → campo `mentorIntroPanel`, `mentorText`, `mentorContinueBtn` y `ShowStep(0)`; `PrologueVisualController.cs::HandleStepChanged()` → `case 0`.
- **Qué cambia**: una sola tarjeta de apertura, antes del nombre, con Don Mateo y el objetivo del juego. Se puede reutilizar el panel de pergamino y el botón primario ya existentes.
- **Texto exacto propuesto**:
  - Título: `Una carta de Don Mateo`
  - Cuerpo: `Hola, {nombre}:\n\nSoy Don Mateo, el chef de esta cocina. Hoy te la entrego a ti.\n\nAtiende a los clientes, cocina con calma y haz crecer tu propio restaurante.\n\n— Don Mateo`
  - Botón: `Empezar`
- **Requiere arte**: **Sí, opcional**, para el retrato de Don Mateo (no existe hoy ningún asset `mateo`). La tarjeta funciona solo con texto sin arte nuevo.

### 7. [P1] Transición suave al tutorial y blindaje contra doble carga

- **Archivo/método**: `PrologueController.cs::OnEnterRestaurant()`; `PrologueVisualController.cs::TransitionToScene()` / `FadeToBlackAndLoadRoutine()`.
- **Qué cambia**:
  - Añadir guard de reentrada: `private bool isEntering;` → `if (isEntering) return; isEntering = true; enterRestaurantBtn.interactable = false;`.
  - Escribir también `saveData.hasStartedGame = true;` y `saveData.currentSceneName = restaurantSceneName;`.
  - Hacer siempre el fade (aunque el visual controller falte, con un fallback de overlay o un fundido simple).
  - Mantener `restaurantOpen = false` y no repetir el mensaje de bienvenida: el tutorial de `02_Restaurant` (`TutorialManager.Start`) debe arrancar con la primera acción, no con otro discurso.
- **Texto exacto**: no aplica (salvo `Abriendo las puertas…` durante 0.5 s si se desea feedback).
- **Requiere arte**: No.

### 8. [P1] Cerrar el ciclo de `prologueCompleted` y la reanudación

- **Archivo/método**: `PrologueController.cs::Start()`, `ResolveResumeStep()`, `ConfirmOutfitSelection()`, `OnEnterRestaurant()`; actualizar las expectativas de `PrologueIntegrationTest.cs`.
- **Qué cambia**:
  - Hoy `prologueCompleted` solo se marca al pulsar el botón final (`PrologueController.cs:561`). Si el jugador cierra la app en el Paso 5, CONTINUAR lo devuelve al prólogo.
  - Hoy `ResolveResumeStep()` devuelve 1 cuando `prologueCompleted == true` (`PrologueController.cs:144`): un jugador que ya completó la intro y vuelve a entrar **reinicia el formulario** y puede sobrescribir su identidad, porque `OnConfirmCharacter()` escribe `selectedPlayerCharacterID` y `playerCharacterLocked` sin consultar el bloqueo (`PrologueController.cs:416-441`).
  - Propuesta: marcar `prologueCompleted = true` al llegar al Paso 5; si la escena se carga con el prólogo ya completo, redirigir a `GetTargetGameplayScene()` o mostrar solo un resumen con `Continuar` (identidad bloqueada, sin edición).
- **Texto exacto**: no aplica.
- **Requiere arte**: No.

### 9. [P1] Nombre de jugador robusto en móvil

- **Archivo/método**: `PrologueController.cs::HookUIEvents()` / `OnSubmitName()`; `03_Prologue.unity` → `InputField.m_CharacterLimit` y `m_OnSubmit`.
- **Qué cambia**:
  - Enlazar `nameInputField.onSubmit` a `OnSubmitName()` en vez de depender de `Input.GetKeyDown(Return)` dentro de `onEndEdit` (en iOS/Android el botón "Listo" no siempre reporta `Return`).
  - Poner `m_CharacterLimit: 20` en el `InputField` para que el límite sea visible mientras se escribe (hoy es 0 y el recorte es silencioso).
  - Evitar doble envío con un guard `if (currentStep != 1) return;`.
  - Mensaje de error exacto: `Escribe un nombre de 1 a 20 letras.`
- **Texto exacto**: `Escribe un nombre de 1 a 20 letras.`
- **Requiere arte**: No.

### 10. [P1] Música y SFX suaves de la intro

- **Archivo/método**: `03_Prologue.unity` → `AudioManager.backgroundMusic`; `PrologueVisualController.cs` → `Start()` para `PlayMusic()` y `PrologueController.cs` para `PlayButtonClick()` en botones.
- **Qué cambia**:
  - Reutilizar la pista existente `Assets/_Projet/Audio/Music/cozy_restaurant_bgm.wav` (no hace falta crear audio nuevo).
  - Bajar el volumen en la portada y subirlo suavemente al entrar al restaurante, o cortar con fade de 0.4 s al cargar `02_Restaurant` para que el AudioManager del restaurante tome el relevo.
  - Añadir `button_click.wav` a `Continuar`, `Elegir`, `Confirmar` y `Entrar`.
- **Texto exacto**: no aplica.
- **Requiere arte**: No. Reutiliza audio existente.

### 11. [P2] Botones táctiles grandes, navegación clara y "Volver" donde falta

- **Archivo/método**: `03_Prologue.unity` → RectTransforms de `PrevBtn`, `NextBtn`, `ChooseBlackBtn`, `ChooseWhiteBtn`, `BackBtn`; `PrologueController.cs::ShowStep()` y `HookUIEvents()`.
- **Qué cambia**:
  - Flechas de 70×70 → mínimo 88×88 (o 96×96) para cumplir un área táctil cómoda.
  - Botones de tarjeta de uniforme de 280×50 → alto ≥ 64.
  - Añadir `Volver` en el Paso 2 (al nombre) y en el Paso 4 (a la selección de personaje): hoy el Paso 4 no tiene salida.
  - Definir navegación explícita (`SelectOnUp/Down/Left/Right`) para gamepad/teclado.
- **Texto exacto**: `Volver`.
- **Requiere arte**: No.

### 12. [P2] Layout responsive para móvil vertical y pantallas pequeñas

- **Archivo/método**: `03_Prologue.unity` → RectTransforms de `Step1..Step5`; `PrologueVisualController.cs` → nuevo `ApplyResponsiveLayout()` en `Start()`.
- **Qué cambia**:
  - Los paneles tienen tamaños fijos de 760×480, 900×640, 980×680 y 800×500 bajo un `CanvasScaler` de 1920×1080. En pantallas pequeñas o verticales se desbordan.
  - Propuesta: ancho máximo `min(980, 92% del safe area)`, alto adaptable con `VerticalLayoutGroup` o `ScrollRect` para el Paso 2/4, y texto que envuelva sin truncarse.
  - Mantener el fondo de escenario cubriendo la pantalla y el velo cálido.
- **Texto exacto**: no aplica.
- **Requiere arte**: No.

---

## 3. BUGS Y RIESGOS DETECTADOS

| # | Severidad | Hallazgo | Evidencia | Consecuencia | Fix sugerido |
| :-- | :--- | :--- | :--- | :--- | :--- |
| B1 | **Alta** | `PrologueVisualController` no está en la escena ni se agrega por código. | `03_Prologue.unity:1498-1536` (SafeAreaContainer solo tiene `PrologueController` + `SafeAreaFitter`); no hay referencias al componente en ningún `.cs` salvo su propio archivo y `PrologueController.cs:566`. | El theming, las animaciones, el fade de entrada y el fade de salida nunca se ejecutan; el paso al restaurante es un corte seco. | Conectar el componente en escena (mejora 3) o eliminar la dependencia muerta. |
| B2 | **Alta** | `prologueCompleted` solo se marca en `OnEnterRestaurant()`. | `PrologueController.cs:546-575`. | Si el jugador cierra la app en el Paso 5, CONTINUAR lo devuelve al prólogo. | Marcar al llegar al Paso 5 y redirigir si ya está completo (mejora 8). |
| B3 | **Alta** | `OnEnterRestaurant()` no escribe `hasStartedGame` ni `currentSceneName`. | `PrologueController.cs:557-564`; `SaveManager.GetTargetGameplayScene()` `SaveManager.cs:1160-1165`. | Si el prólogo se ejecuta sin `StartNewGame()` (escena directa, migración o futuro flujo de lanzamiento), tras completarlo CONTINUAR puede volver a `03_Prologue` aunque `prologueCompleted == true`. | Escribir `hasStartedGame = true` y `currentSceneName = "02_Restaurant"` (mejora 7). |
| B4 | **Alta** | Doble carga / doble guardado al pulsar `Entrar` dos veces. | `PrologueController.cs:546-575`: no hay guard ni se desactiva el botón. | Dos `SaveGame()` y dos `SceneManager.LoadScene()`; puede dejar transiciones a medias o errores de carga. | Guard `isEntering` + botón no interactuable (mejora 7). |
| B5 | **Alta** | Fallo silencioso al entrar y callejón sin salida en el Paso 4. | `PrologueController.cs:551-555` solo loguea; `LoadAvailableCharacters()` crea un "Alex" sin sprites (`:249-256`); `UpdateOutfitDisplay()` deja ambos uniformes deshabilitados (`:461-486`) sin botón atrás. | El jugador puede quedar atrapado en el Paso 4 sin mensaje visible, o pulsar Entrar y que no pase nada. | Mostrar error en UI, deshabilitar la selección de personajes sin uniforme y añadir `Volver` en el Paso 4. |
| B6 | **Alta** | Sin foco para gamepad/teclado después del Paso 1. | `03_Prologue.unity:2238` (`m_FirstSelected: {fileID: 0}`); no hay `SetSelectedGameObject` en `PrologueController`. | `A`/Enter no avanza en los pasos 2–5; la intro no es jugable con gamepad. | Foco por paso + navegación explícita (mejora 2/11). |
| B7 | **Media** | Tipografía por debajo de 16 pt efectivos en móvil. | `03_Prologue.unity:1311-1322` (1920×1080, match 0.5); textos de 16–18 y BestFit mínimo 11. | Textos pequeños e ilegibles en 720p/móviles. | Mejora 4. |
| B8 | **Media** | No se puede saltar la intro. | No existe botón ni método `Skip` en `PrologueController`; el YAML no contiene texto "Saltar". | En la segunda partida o al grabar video, hay que repetir todo el flujo. | Mejora 1. |
| B9 | **Media** | `InputField` sin límite y envío móvil frágil. | `03_Prologue.unity:2830` (`m_CharacterLimit: 0`); `PrologueController.cs:264-270` depende de `Input.GetKeyDown(Return)`. | El recorte a 20 es silencioso; el botón "Listo" del teclado móvil puede no enviar. | Mejora 9. |
| B10 | **Media** | Cuadros blancos en las tarjetas de uniforme no disponibles. | `PrologueController.cs:468-481` asigna `sprite = null` pero no `enabled = false`; `BlackImg`/`WhiteImg` son `Image` blancas en escena (`03_Prologue.unity`, componentes `&2109449037` y `&1236435752`). | Si un personaje no tiene uniforme blanco/negro, se ve un rectángulo blanco en lugar de nada. | `imagen.enabled = disponible;` (y el test debería comprobar `enabled`, no solo `sprite`). |
| B11 | **Media** | `AudioManager` vacío en la escena. | `03_Prologue.unity:2532-2543`; `AudioManager.cs:75-118`. | La intro no tiene música ni SFX propios; si la escena se lanza sola, este manager vacío se vuelve el singleton persistente. | Asignar `cozy_restaurant_bgm` y SFX, o no incluir `AudioManager` en la escena y usar el persistente. |
| B12 | **Baja** | El test de integración puede tocar el guardado real y viola la regla R30. | `PrologueIntegrationTest.cs:21-24` llama `EditorApplication.Exit(1)`; `:280` invoca `OnOutfitChosen` → `ConfirmOutfitSelection` → `SaveManager.Instance.SaveGame()` (`PrologueController.cs:511-516`), y el `finally` solo restaura el `SaveData` en memoria. | El archivo `villadelchef_save.json` puede quedar con `prologueStep = 5` y uniforme cambiado tras correr el test. | No llamar `Exit` desde la suite; usar un `SaveManager` mock/sandbox y restaurar también el archivo. |
| B13 | **Baja** | `PrologueController.Instance` duplicado destruye el GameObject completo. | `PrologueController.cs:74-78` (`Destroy(gameObject)`). | Un duplicado del componente borraría todo el `SafeAreaContainer` (toda la UI del prólogo). | Destruir solo el componente duplicado (`Destroy(this)`), como hace `SaveManager`. |
| B14 | **Baja** | Fondo dependiente de `Assets/esenario/` (fuera de `_Projet`). | `03_Prologue.unity:1935, 2494`; `RestaurantSceneSetupEditor.cs:3346-3348`. | Rompe la convención de carpeta y el fondo se pierde si esos PNG se mueven o se limpian. | Mover el par de sprites a un subdirectorio estable de `Assets/_Projet/Art/...` y actualizar referencias. |
| B15 | **Baja** | Emoji `🍽️` en texto legacy. | `03_Prologue.unity:4920`. | Con Arial/LegacyRuntime puede renderizar un cuadro de glifo faltante. | Cambiar a `Abrir mi restaurante ▶`. |

### Cobertura de tests actual

`PrologueIntegrationTest` valida bien `ResolveResumeStep` y `CanEnterRestaurant` (9 pruebas), pero **no cubre**: la escritura final del guardado, el flag `prologueCompleted`, el doble clic de entrada, el botón Saltar, el foco de gamepad, la tipografía móvil ni el cableado de `PrologueVisualController` en la escena.

---

## 4. RESUMEN EJECUTIVO

- Hoy la "intro" es un **formulario de identidad de 5 pasos**, sin narrativa, sin mentor, sin música, sin salto y sin fade; dura lo que el jugador tarde (35–120 s) y termina cargando `02_Restaurant` tras escribir en el save `prologueCompleted = true`, `prologueStep = 5` y `restaurantOpen = false`.
- Las mejoras de mayor impacto y menor coste son: **saltar siempre**, **avance tap/clic/A/Enter**, **conectar el controlador visual**, **subir la tipografía móvil** y **reescribir los textos**.
- La presentación de Don Mateo y el objetivo se puede hacer con texto sobre los paneles existentes; el retrato es arte nuevo opcional.
- Los riesgos más serios no son visuales: son el ciclo de `prologueCompleted`/`hasStartedGame` (puede devolver al jugador al prólogo), el doble `LoadScene` y los callejones sin salida del Paso 4.

*Informe generado en modo solo lectura; no se ejecutó Unity ni se modificó ningún asset del juego.*
