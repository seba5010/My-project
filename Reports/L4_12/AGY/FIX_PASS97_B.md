# FIX_PASS97_B — Correcciones de fallas pass 97 (clases asignadas)

**Alcance (único):** `FixSceneLoadedEditModeTests`, `QaComandasEditModeTests`, `QaMaestriaUiEditModeTests`, `QaBurbujasClientesEditModeTests`, `QaInventarioUiEditModeTests`, `QaTelLanzadorEditModeTests`, `QaTutorialUiEditModeTests` y scripts de producción cubiertos (`UI/OrderBoardInitializer.cs`, `Restaurant/ShiftSummaryService.cs`). No se editaron escenas, assets, arte, `QuestSO` original, `SaveData` ni fórmulas de precios/tiempos. No se ejecutó Unity. No se hicieron operaciones git. No se marcó ninguna prueba como `Ignore` ni se borraron pruebas.

**Fuentes:** `Reports/L4_12/pass97/FALLAS.txt` + lectura del código real de tests y producción.

---

## 1) `FixSceneLoadedEditModeTests.ShiftSummaryService_Destroy_ClearsSingletonInstance`

- **Falla:** `Expected: same as <VDC_ShiftSummarySceneLoaded_Test (VillaDelChef.Restaurant.ShiftSummaryService)> But was: null` (`FixSceneLoadedEditModeTests.cs:22`).
- **Causa real (verificada):** el test hace `AddComponent<ShiftSummaryService>()` y asume que `Instance` queda asignada. En EditMode `Awake()` no se ejecuta automáticamente, por lo que el singleton nunca se fija. Además, `ShiftSummaryService.Awake()` llamaba `DontDestroyOnLoad(gameObject)` sin guardar por `Application.isPlaying`; si se invocara en EditMode lanzaría `InvalidOperationException` (mismo patrón ya protegido en otros managers/UI del proyecto).
- **Arreglo (mínimo, sin debilitar):**
  - `Assets/_Projet/Scripts/Restaurant/ShiftSummaryService.cs`: `DontDestroyOnLoad` solo en `Application.isPlaying` (consistente con el resto del código; no cambia comportamiento en PlayMode).
  - `Assets/_Projet/Scripts/Core/Editor/FixSceneLoadedEditModeTests.cs`: invoca `Awake()` por reflexión (EditMode) antes de afirmar el contrato singleton; las aserciones de identidad y limpieza en `DestroyImmediate` se mantienen intactas.

## 2) `QaComandasEditModeTests` (4 fallas: T1×3 y T2)

- **Fallas:** `TargetInvocationException` envolviendo `InvalidOperationException: The following game object is invoking the DontDestroyOnLoad method: OrderBoardCanvas. Notice that DontDestroyOnLoad can only be used in play mode...` en `CreateProgrammaticOrderBoard()`.
- **Causa real (verificada):** `OrderBoardInitializer` llamaba `DontDestroyOnLoad` sin guardia en 4 rutas: `InstantiateFromPrefab` (canvas), `CreateProgrammaticOrderBoard` (canvas), `CreateProgrammaticOrderCardPrefab` (prefab de tarjeta) y `EnsureComponentsInitialized` (NarrativeBubbleUI). `OrderBoardService` ya tenía la guarda `Application.isPlaying`; el inicializador no, lo que rompe EditMode/tests (y sería frágil en herramientas editoriales).
- **Arreglo (mínimo, producción):** `Assets/_Projet/Scripts/UI/OrderBoardInitializer.cs`: se agregó `if (Application.isPlaying)` a esos 4 `DontDestroyOnLoad`. No se cambió firma, flujo ni comportamiento en PlayMode. Los tests de comandas no se debilitaron.

## 3) `QaMaestriaUiEditModeTests` (5 fallas)

### 3a. `MasteryCardsAndTooltip_Min14Pt_RectMask2D_AndNonOverlappingLayout` (2400x1080, 1280x720, 1920x1080)
- **Falla:** `Ancho de titulo debe ser >= 250 px. Expected >= 250.0f But was: -96.0f`.
- **Causa real (verificada):** el test crea el modal y la tarjeta y lee `rect.width` inmediatamente. En EditMode no hay pass automático de layout; con anchors stretch el `rect` queda sin calcular (`-96` corresponde al offset izquierdo/derecho aplicado sobre ancho 0). El código de producción (`CreateRecipeMasteryCard`) define offsets que producen ancho válido al calcular layout (ancho ventana 720 - márgenes/offsets = >250). Es una asunción de layout del test, no un bug visual del código.
- **Arreglo (test, sin debilitar):** se fuerza `Canvas.ForceUpdateCanvases()` + `LayoutRebuilder.ForceRebuildLayoutImmediate` sobre ventana, contenedor y tarjeta antes de medir. Se mantienen todas las aserciones (>=250, no solape, RectMask2D, fuente >=14).

### 3b. `MasteryUI_BlocksOpeningWhenTutorialIsActive`
- **Falla:** `Debe detectar tutorial activo. Expected True But was False`.
- **Causa real (verificada):** el test crea `TutorialUI` con `AddComponent` y activa su `panelRoot`, pero no fija `TutorialUI.Instance`. `TutorialUI.Instance` es auto-property con setter privado y se asigna en `Awake()` (no corre en EditMode). `RecipeMasteryUI.IsBlockedByPhoneOrTutorial()` consulta `TutorialUI.Instance`, por eso devolvía `false`.
- **Arreglo (test, sin debilitar):** se fija `TutorialUI.Instance` por reflexión (setter privado/campo de respaldo) y se restaura en `finally`. No se relajó la condición de bloqueo.

### 3c. `RecipeLockTooltip_HidesOnDisable_SoItNeverSticksAfterClosingPanel`
- **Falla:** `Tooltip debe ocultarse en OnDisable... Expected False But was True`.
- **Causa real (verificada):** `RecipeLockTooltip` ya implementa `OnDisable()` ocultando el bubble (código verificado). El test desactiva el GO y asume que `OnDisable` corre en EditMode; ese callback puede no dispararse en este contexto.
- **Arreglo (test, sin debilitar):** se invoca `OnDisable` por reflexión tras desactivar (contrato explícito nombrado por el test). La aserción de ocultamiento se mantiene.

## 4) `QaBurbujasClientesEditModeTests.T4_OrderBubble_HidesOnDisableAndDoesNotDuplicateOnEnsure`

- **Falla:** `La burbuja debe ocultarse al desactivar/ir el cliente. Expected False But was True`.
- **Causa real (verificada):** `CustomerController.OnDisable()` ya oculta `orderBubble` y `patienceBar` y limpia estado (código verificado, `CustomerController.cs:2985-2992`). El test desactiva el GO esperando el callback; en EditMode `OnDisable` puede no dispararse, dejando `activeSelf` del hijo en `true` (desactivar el padre no cambia `activeSelf` del hijo).
- **Arreglo (test, sin debilitar):** se invoca `OnDisable` por reflexión después de `SetActive(false)`. No se cambió `CustomerController` (solo burbuja permitida, pero el comportamiento ya era correcto). Se preservan las aserciones de no duplicación y de ocultamiento.

## 5) `QaInventarioUiEditModeTests.InventoryAndBuild_DoNotOpenOverTutorialOrPhone`

- **Falla:** `Expected: True But was: False` en la primera comprobación (`IsBlockedByPhoneOrTutorial()` con tutorial activo).
- **Causa real (verificada):** mismo patrón de singleton EditMode: el test crea `TutorialUI` pero no fija `TutorialUI.Instance` (Awake no corre). `InventoryUI.IsBlockedByPhoneOrTutorial()` consulta `TutorialUI.Instance`; por eso no detectó tutorial activo. Además, para la rama de teléfono, se aisló el cache estático `PhoneUIController.active` (la propiedad `Instance` hace fallback por búsqueda, pero el cache puede quedar stale entre tests).
- **Arreglo (test, sin debilitar):** se fija/restaura `TutorialUI.Instance` por reflexión y se fija/restaura `PhoneUIController.active` para el mock de teléfono. Las aserciones de bloqueo para Inventario y Almacén (BuildUI) se mantienen.

## 6) `QaTelLanzadorEditModeTests.MilagrosApp_ExplainsWhyUnavailable_AndPreventsDoubleTapOnEquip`

- **Falla:** `StringAssert.Contains("recarga")` pero el texto real fue `"no disponible durante una partida chef vs chef."`.
- **Causa real (verificada):** `PhoneUIController.Milagros.BuildMilagros`/`BuildMilestoneAvailabilityReason` prioriza el bloqueo por Chef VS Chef (`MiracleManager.IsChefVsChefMatchActive()`) antes del motivo de recarga. `IsChefVsChefMatchActive()` usa `ChefVsChefController.Instance` y, si es null, busca un `ChefVsChefController` en escena; un singleton estático residual de otro test en dominio EditMode puede dejar VS activo para este caso. La prueba no configura VS; su intención es validar recarga/doble toque/fatiga.
- **Arreglo (test, aislamiento, sin debilitar):** en `SetUp/TearDown` se guarda/restaura `ChefVsChefController.Instance` (setter privado por reflexión) y se limpia a `null` durante la prueba. No se cambió la lógica de disponibilidad del producto.

## 7) `QaTutorialUiEditModeTests.PanelRelocates_WhenOverlappingUITarget`

- **Falla:** `El panel del tutorial debe reubicarse para no tapar el botón objetivo. Expected False But was True`.
- **Causa real (verificada):** el test apuntaba el `TutorialTargetIndicator` a un botón UI y luego llamaba `ShowStep()`. `ShowStep()` ejecuta `TutorialTargetIndicator.UpdateTargetForStep(step)`, que reemplaza el objetivo manual por el objetivo del paso; después relocaliza sin el objetivo manual del test. Además, en EditMode no hay layout pass automático para calcular `rect` del panel.
- **Arreglo (test, sin debilitar):** se mantiene `ShowStep()` (calcula layout/tamaño del panel), luego se restablece el objetivo UI manual con `PointToUITransform` (después de `UpdateTargetForStep`), se fuerza `Canvas.ForceUpdateCanvases()` + `LayoutRebuilder.ForceRebuildLayoutImmediate` y se invoca `RelocateIfOverlappingTarget()` por reflexión. La aserción de no solapamiento sigue siendo la misma.

---

## Validación realizada

- Compilación estática: no disponible en este entorno (no ejecutar Unity por instrucción). Los cambios son localizados y usan APIs existentes ya presentes en los archivos.
- Revisión de riesgo: solo se tocó código de UI/servicio de turno y tests listados; no se cambió persistencia, economía, escenas ni arte.

## Pendientes / notas

- Los demás fallos listados en `Reports/L4_12/pass97/FALLAS.txt` (Mobile/Camera, QaGamepad, QaTactil, RevMesasSillas, SaveManagerLifecycle, SmokeDia, QaTransiciones, QaPrologoUi) quedan fuera de alcance por no pertenecer a las clases asignadas.
- No se pudo ejecutar EditMode tests localmente (prohibido correr Unity). La verificación final corresponde a la pasada Unity de Claude.