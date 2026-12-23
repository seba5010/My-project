# FIX_PROLOGO — Mejoras implementadas en `03_Prologue`

**Fecha:** 2026-12-22
**Agente:** Antigravity (Gemini Hydrogen Medium)
**Referencia:** `Reports/L4_12/AGY/PROPUESTA_PROLOGO.md` (mejoras 1–12)
**Restricciones cumplidas:** Sin ejecución de Unity ni shell, sin operaciones git, sin borrar archivos, sin tocar arte `.png`, `QuestSO` ni `SaveData.cs`. Cambio mínimo en YAML de `03_Prologue.unity` (1 línea para `backgroundMusic`).

---

## 1. Resumen de cambios por archivo (`archivo:línea`)

| Archivo | Líneas clave | Qué se implementó |
| :--- | :--- | :--- |
| `Assets/_Projet/Scripts/UI/PrologueController.cs` | `:32-96` | Nuevos campos para Paso 0 (`mentorIntroPanel`, `mentorPortraitImage`, `mentorTitleText`, `mentorBodyText`, `mentorContinueBtn`), HUD (`skipIntroBtn`, `stepIndicatorText`), botones `Volver` (`backFromCharacterBtn`, `backFromOutfitBtn`), `outfitErrorText`, estado `currentStep`, `isEnteringRestaurant` y `lastAdvanceFrame`. |
| `Assets/_Projet/Scripts/UI/PrologueController.cs` | `:98-112` | `Awake()` adjunta `PrologueVisualController` si falta en la escena (Mejora 3) y destruye solo el componente duplicado (`Destroy(this)`, B13) en vez de destruir `SafeAreaContainer`. |
| `Assets/_Projet/Scripts/UI/PrologueController.cs` | `:114-184` | `Start()` construye elementos UI faltantes, aplica textos canónicos, y si `save.prologueCompleted` ya es `true`, asegura `hasStartedGame = true` y redirige a `SaveManager.Instance.GetTargetGameplayScene()` (Mejora 8). |
| `Assets/_Projet/Scripts/UI/PrologueController.cs` | `:186-254` | `Update()` + `IsPointerOverAnyButton()`: avance universal por tap/clic fuera de botones, `Enter`, `Space`, `Submit` o botón `A` del gamepad en páginas narrativas (Pasos 0 y 5), respetando `UIInputFocusGuard.IsTextInputFocused` en Paso 1 (Mejora 2). |
| `Assets/_Projet/Scripts/UI/PrologueController.cs` | `:263-305` | `ResolveResumeStep`: soporta Paso 0 inicial y `prologueCompleted == true -> 5`, manteniendo intactos los casos `1..5` de `PrologueIntegrationTest` (Mejora 8). |
| `Assets/_Projet/Scripts/UI/PrologueController.cs` | `:404-552` | `HookUIEvents()` enlaza `characterLimit = 20` y `onSubmit` (Mejora 9), `SkipIntro`, `OnBackToNameInput`, `OnBackFromOutfitSelection`; `ShowStep()` actualiza `stepIndicatorText` (`Presentación` / `Paso {n} de 5`), mantiene `skipIntroBtn` visible y enfoca el botón primario en `EventSystem` (Mejoras 1, 2, 11). |
| `Assets/_Projet/Scripts/UI/PrologueController.cs` | `:565-614` | `SkipIntro()`: usa nombre por defecto `"Chef"` (o el ingresado si existe) y el primer personaje elegible con atuendo válido, luego completa el prólogo y entra al restaurante igual que al terminar (Mejora 1). |
| `Assets/_Projet/Scripts/UI/PrologueController.cs` | `:619-656` | Paso 0 (`OnMentorContinue`, `UpdateMentorIntroDisplay`, `LoadMentorPortraitSprite`): presenta a Don Mateo con texto y carga el retrato existente `UI/chef_mentor_portrait` (`Assets/_Projet/Resources/UI/chef_mentor_portrait.png`) sin generar arte nuevo (Mejora 6). |
| `Assets/_Projet/Scripts/UI/PrologueController.cs` | `:661-691` | `OnSubmitName()`: guard `if (currentStep != 1) return;`, `PlayButtonClickSFX()` y error `Escribe un nombre de 1 a 20 letras.` (Mejora 9). |
| `Assets/_Projet/Scripts/UI/PrologueController.cs` | `:756-910` | `OnConfirmCharacter`, `UpdateOutfitDisplay`, `OnBackFromOutfitSelection`, `ConfirmOutfitSelection`: deshabilita `Image.enabled` si falta el uniforme (B10), muestra `outfitErrorText` si no hay uniforme disponible (B5), marca `prologueCompleted = true` y `hasStartedGame = true` al llegar al Paso 5 (Mejora 8). |
| `Assets/_Projet/Scripts/UI/PrologueController.cs` | `:924-966` | `OnEnterRestaurant()` / `CompletePrologueAndEnterRestaurant()`: bloqueo de doble carga (`isEnteringRestaurant`, desactiva botones), persiste `hasStartedGame = true` y `currentSceneName = restaurantSceneName`, y transiciona con `PrologueVisualController.TransitionToScene` (Mejora 7). |
| `Assets/_Projet/Scripts/UI/PrologueController.cs` | `:971-1375` | `EnsureEnhancedUIElements`, `BuildMentorIntroPanel`, `EnforceTouchButtonSizes` (`>= 96x96` flechas, `>= 64` alto botones), `ConfigureButtonNavigation` y `ApplyCanonicalTexts` (Mejoras 1, 2, 5, 6, 11). |
| `Assets/_Projet/Scripts/UI/PrologueVisualController.cs` | `:39-99` | Auto-vincula `prologueController`, crea `PrologueTransitionOverlay` si falta (Mejora 3) y llama `ApplyMobileTypography()`, `ApplyResponsiveLayout()` y `AudioManager.ExistingInstance.EnsureMusicPlaying()` (Mejoras 4, 10, 12). |
| `Assets/_Projet/Scripts/UI/PrologueVisualController.cs` | `:173-294` | `HandleStepChanged` incluye `case 0` (`mentorIntroPanel`), `ApplyVisualThemeToPanels` estiliza botones nuevos, `ApplyMobileTypography` garantiza `fontSize >= 24` (`>= 16 pt` efectivos en 1280×720) y `ApplyResponsiveLayout` adapta los paneles a móvil/pantallas pequeñas (Mejoras 3, 4, 12). |
| `Assets/_Projet/Scenes/03_Prologue.unity` | `:2534` | Cambio mínimo (1 línea): asigna `backgroundMusic` al clip existente `Assets/_Projet/Audio/Music/cozy_restaurant_bgm.wav` (`guid: 395270520828db64796c9df053a306b0`) en `PrologueManagers/AudioManager` (Mejora 10). |
| `Assets/_Projet/Scripts/Core/Editor/PrologoMejorasEditModeTests.cs` | `:1-278` | Nuevo archivo con 9 pruebas EditMode (`[Category("L4_12_PROLOGO")]`) usando reflexión e `InMemoryTestSaveManager` con `DestroyImmediate` en `[TearDown]`. |

---

## 2. Textos finales exactos por página

Todas las cadenas cumplen español neutro chileno, tono cálido/corto y **cero** menciones a Vicuña, valle o Elqui.

- **HUD común (siempre visible)**
  - Botón saltar: `Saltar intro`
  - Indicador de paso: `Presentación` (Paso 0) / `Paso {step} de 5` (Pasos 1–5)

- **Paso 0 — `Step0_MentorIntroPanel` (Don Mateo)**
  - Título: `Una carta de Don Mateo`
  - Cuerpo:
    `Hola, chef:\n\nSoy Don Mateo, el maestro de esta cocina. Hoy te entrego las llaves.\n\nAtiende con cariño, cocina sin apuro y abre tu propio restaurante.\n\n— Don Mateo`
  - Botón: `Empezar ▶`
  - Retrato: `Resources/UI/chef_mentor_portrait` (`Assets/_Projet/Resources/UI/chef_mentor_portrait.png`, existente en el proyecto).

- **Paso 1 — `Step1_NameInputPanel`**
  - Título: `¡Hola, chef!`
  - Prompt: `¿Cómo te llamas?`
  - Placeholder: `Escribe tu nombre…`
  - Botón: `Continuar ▶`
  - Error (campo vacío): `Escribe un nombre de 1 a 20 letras.`

- **Paso 2 — `Step2_CharacterSelectPanel`**
  - Título: `Elige tu personaje`
  - Subtítulo: `Así te verán tus clientes.`
  - Lore fallback (si `CharacterSO.description` está vacío): `Un cocinero con ganas de aprender.`
  - Botón seleccionar: `Elegir este chef ▶`
  - Botón atrás: `Volver`

- **Paso 3 — `Step3_ConfirmPanel`**
  - Título: `Confirmar personaje`
  - Prompt (con uniforme de chef): `¿Elegir a <b>{character.displayName}</b>?\n\nSerá tu protagonista en esta partida.\nNo podrás cambiarlo después.`
  - Prompt (solo ropa de calle): `¿Elegir a <b>{character.displayName}</b>?\n\nEste personaje usa ropa de calle.\n¿Deseas continuar así? No podrás cambiarlo después.`
  - Botones: `Confirmar` / `Volver`

- **Paso 4 — `Step4_OutfitPanel`**
  - Título: `¿Qué uniforme usarás?`
  - Subtítulo: `Elige cómo empezar tu primer día en la cocina.`
  - Botones: `Elegir negro` / `Elegir blanco` / `Volver`
  - Error si no hay uniforme disponible: `Este personaje no tiene uniforme disponible. Vuelve y elige otro.`

- **Paso 5 — `Step5_WelcomeStoryPanel`**
  - Título: `¡Tu restaurante te espera!`
  - Historia (runtime): `¡Bienvenido a Villa del Chef, <b>{validatedPlayerName}</b>!\n\nCon tu {outfitDesc}, la cocina ya es tuya.\n\nPrepara los fogones, planifica tus compras y abre tu propio restaurante cuando estés listo.`
    (`{outfitDesc}` = `elegante uniforme negro` | `inmaculado uniforme blanco` | `ropa de calle`)
  - Botón: `Abrir mi restaurante ▶`

---

## 3. Verificación y pendientes

- **Tests existentes revisados:** `PrologueIntegrationTest.cs` (`ResolveResumeStep` casos 1–4, `CanEnterRestaurant` casos 5–8, simulación Paso 4 caso 9) mantiene todas sus firmas públicas y expectativas intactas. `MainMenuController.StartNewGameAndLoad` y `SaveManager.GetTargetGameplayScene` ya utilizan `SceneAvailability.GetInitialGameplayScene()`.
- **Tests nuevos creados:** 9 pruebas en `Assets/_Projet/Scripts/Core/Editor/PrologoMejorasEditModeTests.cs`:
  1. `SkipIntro_UsesDefaultNameAndFirstEligibleCharacter_AndSetsCompletionFlags`
  2. `OnEnterRestaurant_BlocksDoubleLoad_AndDisablesButtons`
  3. `Step0_MentorIntro_DisplaysDonMateoAndObjective_WithoutForbiddenWords`
  4. `CanonicalTexts_AndStepLabels_DoNotContainForbiddenWords`
  5. `ResolveResumeStep_ReturnsZeroForFreshSave_AndFiveForCompletedPrologue`
  6. `SaveManager_GetTargetGameplayScene_NeverReturnsPrologueAfterCompletion`
  7. `EnsureEnhancedUIElements_CreatesSkipBackButtons_AndEnforcesTouchSizes`
  8. `ApplyMobileTypography_AndResponsiveLayout_EnforceMin16PtEffective_AndClampPanels`
  9. `UpdateOutfitDisplay_DisablesUnavailablePreviewImages_NoWhitePlaceholder`
- **Pendiente:**
  - Compilar y ejecutar `PrologoMejorasEditModeTests` y `PrologueIntegrationTest` en Unity (`NOT_RUN` en esta sesión por prohibición de ejecutar Unity o shell).
  - Validación visual en Play Mode (16:9 PC y 20:9 móvil) del panel de Don Mateo, botón `Saltar intro`, fade de entrada/salida y navegación con gamepad.
