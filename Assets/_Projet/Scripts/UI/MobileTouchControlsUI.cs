using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VillaDelChef.Characters;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Controles táctiles en pantalla exclusivos para dispositivos móviles y tablets.
    /// Incluye:
    /// 1. Joystick virtual analógico con diseño auténtico Pixel Art (16 PPU, Point Filter).
    /// 2. Botón circular táctil de acción con diseño Pixel Art culinario (sartén chisporroteante).
    /// 3. Sistema de versatilidad de reposicionamiento libre (mover el pad donde el usuario quiera con persistencia).
    /// 4. Control dinámico de opacidad/transparencia y modo flotante vs fijo.
    /// 5. En PC (escritorio), este componente y sus opciones se desactivan automáticamente.
    /// 6. En el celular se esconden al usar un teclado o un mando y vuelven al tocar la pantalla (<see cref="EntradaActual"/>).
    /// </summary>
    public class MobileTouchControlsUI : MonoBehaviour
    {
        public static MobileTouchControlsUI Instance { get; private set; }

        public static bool simulateMobileInEditor = false;

        [Header("Touch Joystick References")]
        public RectTransform joystickBase;
        public RectTransform joystickKnob;
        public CanvasGroup joystickCanvasGroup;

        [Header("Action Button References")]
        public RectTransform actionButtonRect;
        public CanvasGroup actionButtonCanvasGroup;
        public Button actionButton;

        [Header("Tuning")]
        public float joystickRadius = 48f;
        private Vector2 inputVector = Vector2.zero;
        public Vector2 InputVector => inputVector;

        [Header("Settings and Customization")]
        public float currentOpacity = 0.85f;
        public bool isFloatingMode = false;
        /// <summary>La pantalla "MIS CONTROLES" está abierta.</summary>
        public bool isEditMode => MisControlesUI.Abierta;

        private Canvas targetCanvas;
        private float alfaAccion = DisposicionControles.AlfaDeFabrica;
        private GameObject floatingTouchAreaGO;

        /// <summary>En el celular la interfaz del restaurante se dibuja un cuarto más grande: a tamaño de PC las letras medían menos de 1 mm.</summary>
        public const float EscalaInterfazMovil = 1.25f;
        /// <summary>Hasta cuánto puede crecer una ventana para llenar la pantalla del celular.</summary>
        public static float MaxEscalaVentana => IsMobilePlatform() ? 1.6f : 1f;

#if UNITY_STANDALONE && DEVELOPMENT_BUILD && !UNITY_EDITOR
        private static readonly bool simularMovil = Array.IndexOf(System.Environment.GetCommandLineArgs(), "-simular-movil") >= 0;
#endif

        public static bool IsMobilePlatform()
        {
#if UNITY_EDITOR
            return simulateMobileInEditor;
#elif UNITY_STANDALONE && DEVELOPMENT_BUILD
            return simularMovil; // -simular-movil: revisar en el PC la interfaz del celular
#elif UNITY_STANDALONE || UNITY_STANDALONE_WIN || UNITY_STANDALONE_OSX || UNITY_STANDALONE_LINUX
            return false;
#else
            return Application.isMobilePlatform || SystemInfo.deviceType == DeviceType.Handheld;
#endif
        }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            targetCanvas = GetComponentInParent<Canvas>();

            // En PC standalone sin pantalla táctil, desactivar inmediatamente para no mostrar controles
            if (!IsMobilePlatform())
            {
                gameObject.SetActive(false);
                return;
            }

            BuildUIIfMissing();
            LoadPreferences();
        }

        private void OnEnable()
        {
            if (!IsMobilePlatform())
            {
                gameObject.SetActive(false);
            }
        }

        private void OnDisable()
        {
            ResetJoystickState();
        }

        private bool escondidos;

        /// <summary>
        /// El joystick y el botón de acción se esconden al construir, porque el pie de la pantalla es de la barra de muebles,
        /// y mientras se juegue con teclado o mando.
        /// </summary>
        private void EsconderSiNoHacenFalta()
        {
            var build = VillaDelChef.Building.BuildManager.Instance;
            bool hide = isEditMode || (build != null && build.isBuildMode) || !EntradaActual.EsPantalla;
            if (hide == escondidos) return;
            escondidos = hide;
            if (hide) ResetJoystickState();
            foreach (CanvasGroup group in new[] { joystickCanvasGroup, actionButtonCanvasGroup })
            {
                if (group == null) continue;
                group.alpha = hide ? 0f : group == actionButtonCanvasGroup ? alfaAccion : currentOpacity;
                group.blocksRaycasts = !hide;
                group.interactable = !hide;
            }
            if (floatingTouchAreaGO != null && floatingTouchAreaGO.TryGetComponent(out Image area)) area.raycastTarget = !hide;
        }

        private void Update()
        {
            EsconderSiNoHacenFalta();
            if (UIInputFocusGuard.BlocksWorldMovementAndCamera &&
                (inputVector.sqrMagnitude > 0f || (joystickKnob != null && joystickKnob.anchoredPosition.sqrMagnitude > 0f)))
            {
                ResetJoystickState();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Asegura la existencia e instalación de los controles táctiles en el Canvas especificado.
        /// R28.1: en PC (no móvil) los controles quedan siempre ocultos y no se crea ninguna instancia.
        /// F1: los controles se instalan dentro del contenedor con SafeAreaFitter (si existe) para
        /// respetar el área segura en móviles con notch/isla dinámica.
        /// </summary>
        public static MobileTouchControlsUI EnsureInstalled(Canvas canvas)
        {
            if (!IsMobilePlatform())
            {
                // R28.1: aunque los controles ya estuvieran instalados antes (p. ej. si Awake
                // todavía no se ejecutó y la referencia Instance no estaba registrada, o si la
                // plataforma cambió en caliente), en PC deben quedar ocultos.
                HideInstalledControls();
                return null;
            }

            if (canvas == null)
            {
                canvas = UICanvasHelper.FindInterfaceCanvas();
            }

            if (Instance != null)
            {
                Instance.gameObject.SetActive(true);
                Instance.AttachToSafeArea(canvas);
                Instance.BuildUIIfMissing();
                Instance.LoadPreferences();
                return Instance;
            }

            if (canvas == null) return null;

            RectTransform safeParent = ResolveSafeAreaParent(canvas);
            GameObject go = new GameObject("MobileTouchControlsUI", typeof(RectTransform), typeof(MobileTouchControlsUI));
            go.transform.SetParent(safeParent != null ? safeParent : canvas.transform, false);

            var rect = go.GetComponent<RectTransform>();
            StretchToParent(rect);

            // Si no hay contenedor de safe area en la escena, el propio root se ajusta.
            if (safeParent == null && go.GetComponent<SafeAreaFitter>() == null)
            {
                go.AddComponent<SafeAreaFitter>();
            }

            var ctrl = go.GetComponent<MobileTouchControlsUI>();
            ctrl.BuildUIIfMissing();
            ctrl.LoadPreferences();

            // Registrar la instancia para no depender de que Awake se ejecute (EditMode o
            // creación previa a la activación del objeto).
            if (Instance == null) Instance = ctrl;
            return ctrl;
        }

        private void AttachToSafeArea(Canvas canvas)
        {
            if (canvas == null) canvas = targetCanvas;
            if (canvas == null) return;

            RectTransform safeParent = ResolveSafeAreaParent(canvas);
            RectTransform selfRect = transform as RectTransform;
            if (selfRect == null) return;

            if (safeParent != null)
            {
                if (transform.parent != safeParent)
                    transform.SetParent(safeParent, false);

                SafeAreaFitter selfFitter = GetComponent<SafeAreaFitter>();
                if (selfFitter != null)
                {
                    if (Application.isPlaying) Destroy(selfFitter);
                    else DestroyImmediate(selfFitter);
                }

                StretchToParent(selfRect);
                return;
            }

            // Sin contenedor de safe area: asegurar que el root se auto-ajuste al área segura.
            if (GetComponent<SafeAreaFitter>() == null)
                gameObject.AddComponent<SafeAreaFitter>();
        }

        private static RectTransform ResolveSafeAreaParent(Canvas canvas)
        {
            if (canvas == null) return null;

            if (canvas.GetComponent<SafeAreaFitter>() != null)
                return canvas.transform as RectTransform;

            Transform named = canvas.transform.Find("SafeAreaContainer");
            if (named is RectTransform namedRect && namedRect.GetComponent<SafeAreaFitter>() != null)
                return namedRect;

            SafeAreaFitter[] fitters = canvas.GetComponentsInChildren<SafeAreaFitter>(true);
            for (int i = 0; i < fitters.Length; i++)
            {
                SafeAreaFitter fitter = fitters[i];
                if (fitter == null) continue;
                if (fitter.GetComponent<MobileTouchControlsUI>() != null) continue;
                RectTransform rt = fitter.transform as RectTransform;
                if (rt == null) continue;
                if (rt.GetComponentInParent<MobileTouchControlsUI>() != null) continue;
                // Preferir contenedores directos del canvas para evitar modales/overlays.
                if (rt.parent == canvas.transform) return rt;
            }

            if (named is RectTransform namedFallback) return namedFallback;
            return null;
        }

        private static void StretchToParent(RectTransform rect)
        {
            if (rect == null) return;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        /// <summary>
        /// R28.1: oculta cualquier control táctil ya presente en escena cuando no estamos en móvil.
        /// Cubre el caso en que la referencia estática aún no estaba registrada (Awake pendiente),
        /// garantizando que ningún pad quede visible en PC.
        /// </summary>
        private static void HideInstalledControls()
        {
            if (Instance != null && Instance.gameObject != null)
            {
                Instance.gameObject.SetActive(false);
            }

            MobileTouchControlsUI[] installed = UnityEngine.Object.FindObjectsByType<MobileTouchControlsUI>(FindObjectsInactive.Include);
            for (int i = 0; i < installed.Length; i++)
            {
                MobileTouchControlsUI controls = installed[i];
                if (controls == null) continue;
                if (controls.gameObject.activeSelf) controls.gameObject.SetActive(false);
            }
        }

        public void BuildUIIfMissing()
        {
            if (targetCanvas == null) targetCanvas = GetComponentInParent<Canvas>();

            // 1. JOYSTICK VIRTUAL PIXEL ART (Abajo Izquierda por defecto)
            if (joystickBase == null)
            {
                GameObject baseGO = new GameObject("JoystickBase", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
                baseGO.transform.SetParent(transform, false);
                joystickBase = baseGO.GetComponent<RectTransform>();
                joystickBase.anchorMin = Vector2.zero;
                joystickBase.anchorMax = Vector2.zero;
                joystickBase.pivot = new Vector2(0f, 0f);
                joystickBase.anchoredPosition = new Vector2(36f, 36f);
                joystickBase.sizeDelta = new Vector2(128f, 128f);

                Image baseImg = baseGO.GetComponent<Image>();
                Sprite baseSprite = Resources.Load<Sprite>("UI/Touch/ui_touch_joystick_base");
                if (baseSprite != null)
                {
                    baseImg.sprite = baseSprite;
                    baseImg.type = Image.Type.Simple;
                }
                baseImg.color = Color.white;
                baseImg.raycastTarget = true;

                joystickCanvasGroup = baseGO.GetComponent<CanvasGroup>();
                joystickCanvasGroup.alpha = currentOpacity;

                // Knob
                GameObject knobGO = new GameObject("JoystickKnob", typeof(RectTransform), typeof(Image));
                knobGO.transform.SetParent(baseGO.transform, false);
                joystickKnob = knobGO.GetComponent<RectTransform>();
                joystickKnob.anchorMin = new Vector2(0.5f, 0.5f);
                joystickKnob.anchorMax = new Vector2(0.5f, 0.5f);
                joystickKnob.pivot = new Vector2(0.5f, 0.5f);
                joystickKnob.anchoredPosition = Vector2.zero;
                joystickKnob.sizeDelta = new Vector2(64f, 64f);

                Image knobImg = knobGO.GetComponent<Image>();
                Sprite knobSprite = Resources.Load<Sprite>("UI/Touch/ui_touch_joystick_knob");
                if (knobSprite != null)
                {
                    knobImg.sprite = knobSprite;
                }
                knobImg.color = Color.white;
                knobImg.raycastTarget = false;

                // Hook drag trigger en la base
                var trigger = baseGO.AddComponent<JoystickPointerTrigger>();
                trigger.Init(this);
            }

            // 2. BOTÓN CIRCULAR DE ACCIÓN PIXEL ART (Abajo Derecha)
            if (actionButtonRect == null)
            {
                GameObject btnGO = new GameObject("MobileActionButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(CanvasGroup));
                btnGO.transform.SetParent(transform, false);
                actionButtonRect = btnGO.GetComponent<RectTransform>();
                actionButtonRect.anchorMin = new Vector2(1f, 0f);
                actionButtonRect.anchorMax = new Vector2(1f, 0f);
                actionButtonRect.pivot = new Vector2(1f, 0f);
                // Encima del botón del teléfono (18 + 132) con un respiro de 12.
                actionButtonRect.anchoredPosition = new Vector2(-40f, PhoneUIController.TabBottom + PhoneUIController.TabHeight + 12f);
                actionButtonRect.sizeDelta = new Vector2(80f, 80f);

                Image btnImg = btnGO.GetComponent<Image>();
                Sprite actionSprite = Resources.Load<Sprite>("UI/Touch/ui_touch_action_button");
                if (actionSprite != null)
                {
                    btnImg.sprite = actionSprite;
                }
                btnImg.color = Color.white;
                btnImg.raycastTarget = true;

                actionButtonCanvasGroup = btnGO.GetComponent<CanvasGroup>();
                actionButtonCanvasGroup.alpha = currentOpacity;

                actionButton = btnGO.GetComponent<Button>();
                actionButton.transition = Selectable.Transition.ColorTint;
                actionButton.onClick.AddListener(OnActionButtonClicked);

                var juice = btnGO.AddComponent<ActionTouchFeedback>();
                juice.Init(actionButtonRect);
            }
        }

        public void LoadPreferences()
        {
            Vector2 area = Area;
            if (AreaUtil(area)) DisposicionControles.Migrar(area);
            currentOpacity = DisposicionControles.Leer(IdControl.Joystick).Alfa;
            alfaAccion = DisposicionControles.Leer(IdControl.Accion).Alfa;
            isFloatingMode = PlayerPrefs.GetInt("TouchPad_IsFloating", 0) == 1;

            AplicarDisposicion();
            AplicarAlfa();
            UpdateFloatingTouchArea();
        }

        private Vector2 Area => transform is RectTransform rt ? rt.rect.size : Vector2.zero;
        private static bool AreaUtil(Vector2 area) => area.x >= 200f && area.y >= 200f;

        /// <summary>Pone el joystick y el botón de acción donde y del tamaño que se eligió.</summary>
        public void AplicarDisposicion()
        {
            Vector2 area = Area;
            if (!AreaUtil(area) || joystickBase == null || actionButtonRect == null) return;

            Rect joy = DisposicionControles.Resolver(IdControl.Joystick, DisposicionControles.Leer(IdControl.Joystick), area);
            joystickBase.sizeDelta = joy.size;
            joystickBase.anchoredPosition = joy.position;
            if (joystickKnob != null) joystickKnob.sizeDelta = joy.size * 0.5f;
            joystickRadius = joy.width * 0.375f;

            Rect accion = DisposicionControles.Resolver(IdControl.Accion, DisposicionControles.Leer(IdControl.Accion), area);
            actionButtonRect.sizeDelta = accion.size;
            actionButtonRect.anchoredPosition = new Vector2(accion.xMax - area.x, accion.yMin);

            var milagro = UnityEngine.Object.FindAnyObjectByType<MiracleHUDButton>();
            if (milagro != null) milagro.ApplyPlatformAnchorPosition(true);
        }

        private void OnRectTransformDimensionsChange() => AplicarDisposicion();

        /// <summary>Lo que ocupan los controles, medido desde abajo a la izquierda del área.</summary>
        internal Rect[] Ocupados()
        {
            if (joystickBase == null || actionButtonRect == null) return Array.Empty<Rect>();
            Vector2 accion = actionButtonRect.anchoredPosition, medida = actionButtonRect.sizeDelta;
            return new[]
            {
                new Rect(joystickBase.anchoredPosition, joystickBase.sizeDelta),
                new Rect(new Vector2(Area.x + accion.x - medida.x, accion.y), medida)
            };
        }

        private void AplicarAlfa()
        {
            if (joystickCanvasGroup != null) joystickCanvasGroup.alpha = escondidos ? 0f : currentOpacity;
            if (actionButtonCanvasGroup != null) actionButtonCanvasGroup.alpha = escondidos ? 0f : alfaAccion;
        }

        public void SetOpacity(float alpha, bool save = true)
        {
            currentOpacity = alfaAccion = Mathf.Clamp(alpha, 0.20f, 1.0f);
            AplicarAlfa();

            if (save)
            {
                foreach (IdControl id in DisposicionControles.DelRestaurante)
                {
                    var ajuste = DisposicionControles.Leer(id);
                    ajuste.Alfa = currentOpacity;
                    DisposicionControles.Guardar(id, ajuste);
                }
                PlayerPrefs.Save();
            }
        }

        public void SetFloatingMode(bool floating, bool save = true)
        {
            isFloatingMode = floating;
            if (save)
            {
                PlayerPrefs.SetInt("TouchPad_IsFloating", isFloatingMode ? 1 : 0);
                PlayerPrefs.Save();
            }
            UpdateFloatingTouchArea();
        }

        public void SetPosition(Vector2 pos, bool save = true)
        {
            if (joystickBase != null)
            {
                joystickBase.anchoredPosition = pos;
                ClampJoystickPosition();
            }

            if (save && joystickBase != null && AreaUtil(Area))
            {
                var ajuste = DisposicionControles.Leer(IdControl.Joystick);
                ajuste.Movido = true;
                ajuste.Fraccion = DisposicionControles.Fraccion(joystickBase.anchoredPosition + joystickBase.sizeDelta * 0.5f, Area);
                DisposicionControles.Guardar(IdControl.Joystick, ajuste);
                PlayerPrefs.Save();
            }
        }

        public void ResetToDefaultPosition()
        {
            var ajuste = DisposicionControles.Leer(IdControl.Joystick);
            ajuste.Movido = false;
            DisposicionControles.Guardar(IdControl.Joystick, ajuste);
            PlayerPrefs.Save();
            if (joystickBase != null) joystickBase.anchoredPosition = new Vector2(36f, 36f);
            AplicarDisposicion();
        }

        public void ClampJoystickPosition()
        {
            if (joystickBase == null) return;
            // F1: limitar al rect raíz de los controles (safe area cuando exista) para no
            // permitir que el joystick quede en zonas inseguras del dispositivo.
            RectTransform boundsRect = transform as RectTransform;
            if (boundsRect == null && targetCanvas != null) boundsRect = targetCanvas.GetComponent<RectTransform>();
            float maxW = boundsRect != null ? boundsRect.rect.width : 1920f;
            float maxH = boundsRect != null ? boundsRect.rect.height : 1080f;

            float clampedX = Mathf.Clamp(joystickBase.anchoredPosition.x, 10f, Mathf.Max(10f, maxW - joystickBase.sizeDelta.x - 10f));
            float clampedY = Mathf.Clamp(joystickBase.anchoredPosition.y, 10f, Mathf.Max(10f, maxH - joystickBase.sizeDelta.y - 10f));
            joystickBase.anchoredPosition = new Vector2(clampedX, clampedY);
        }

        /// <summary>Abre la pantalla "MIS CONTROLES" (tamaño, lugar y transparencia).</summary>
        public void StartEditMode(Action onFinished = null)
        {
            ResetJoystickState();
            MisControlesUI.Abrir(onFinished);
        }

        public void EndEditMode(bool saveChanges) => MisControlesUI.Cerrar(saveChanges);

        private void UpdateFloatingTouchArea()
        {
            if (isFloatingMode)
            {
                if (floatingTouchAreaGO == null)
                {
                    floatingTouchAreaGO = new GameObject("FloatingTouchArea", typeof(RectTransform), typeof(Image));
                    floatingTouchAreaGO.transform.SetParent(transform, false);
                    floatingTouchAreaGO.transform.SetAsFirstSibling();

                    var rect = floatingTouchAreaGO.GetComponent<RectTransform>();
                    rect.anchorMin = Vector2.zero;
                    rect.anchorMax = new Vector2(0.48f, 1f); // Mitad izquierda de la pantalla
                    rect.offsetMin = Vector2.zero;
                    rect.offsetMax = Vector2.zero;

                    var img = floatingTouchAreaGO.GetComponent<Image>();
                    img.color = new Color(0f, 0f, 0f, 0f); // 100% transparente
                    img.raycastTarget = true;

                    var trigger = floatingTouchAreaGO.AddComponent<FloatingTouchTrigger>();
                    trigger.Init(this);
                }
                floatingTouchAreaGO.SetActive(true);
            }
            else
            {
                if (floatingTouchAreaGO != null) floatingTouchAreaGO.SetActive(false);
            }
        }

        public void HandleFloatingPointerDown(PointerEventData eventData)
        {
            if (isEditMode) return;
            if (UIInputFocusGuard.BlocksWorldMovementAndCamera)
            {
                ResetJoystickState();
                return;
            }
            if (joystickBase == null) return;

            Camera cam = targetCanvas != null && targetCanvas.renderMode == RenderMode.ScreenSpaceCamera ? targetCanvas.worldCamera : null;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(GetComponent<RectTransform>(), eventData.position, cam, out Vector2 localPoint))
            {
                // El punto viene medido desde el pivote del área; el joystick, desde su esquina inferior izquierda.
                joystickBase.anchoredPosition = localPoint - ((RectTransform)transform).rect.min - joystickBase.sizeDelta * 0.5f;
                ClampJoystickPosition();
                HandleJoystickDown(eventData);
            }
        }

        public void HandleJoystickDown(PointerEventData eventData)
        {
            if (isEditMode) return;
            if (UIInputFocusGuard.BlocksWorldMovementAndCamera)
            {
                ResetJoystickState();
                return;
            }
            if (joystickCanvasGroup != null) joystickCanvasGroup.alpha = 1.0f;
            HandleJoystickDrag(eventData);
        }

        public void HandleJoystickDrag(PointerEventData eventData)
        {
            if (joystickBase == null || joystickKnob == null) return;

            if (UIInputFocusGuard.BlocksWorldMovementAndCamera)
            {
                ResetJoystickState();
                return;
            }

            Camera cam = targetCanvas != null && targetCanvas.renderMode == RenderMode.ScreenSpaceCamera ? targetCanvas.worldCamera : null;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(joystickBase, eventData.position, cam, out Vector2 localPoint))
            {
                Vector2 center = joystickBase.sizeDelta * 0.5f;
                Vector2 offset = localPoint - center;

                float dist = offset.magnitude;
                Vector2 dir = dist > 0.001f ? offset / dist : Vector2.zero;

                float clamped = Mathf.Min(dist, joystickRadius);
                joystickKnob.anchoredPosition = dir * clamped;

                inputVector = dir * (clamped / joystickRadius);

                if (PlayerController.Instance != null)
                {
                    PlayerController.Instance.SetTouchInput(inputVector);
                }
            }
        }

        public void HandleJoystickUp(PointerEventData eventData)
        {
            if (isEditMode) return;
            ResetJoystickState();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) ResetJoystickState();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus) ResetJoystickState();
        }

        private void ResetJoystickState()
        {
            inputVector = Vector2.zero;
            if (joystickKnob != null) joystickKnob.anchoredPosition = Vector2.zero;

            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.SetTouchInput(Vector2.zero);
            }

            if (joystickCanvasGroup != null) joystickCanvasGroup.alpha = currentOpacity;
        }

        private void OnActionButtonClicked()
        {
            if (isEditMode) return;
            if (UIInputFocusGuard.BlocksWorldMovementAndCamera) return;
            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.TryInteractWithNearby();
            }
        }

        private class JoystickPointerTrigger : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
        {
            private MobileTouchControlsUI owner;

            public void Init(MobileTouchControlsUI ctrl)
            {
                owner = ctrl;
            }

            public void OnPointerDown(PointerEventData eventData)
            {
                if (owner != null) owner.HandleJoystickDown(eventData);
            }

            public void OnDrag(PointerEventData eventData)
            {
                if (owner != null) owner.HandleJoystickDrag(eventData);
            }

            public void OnPointerUp(PointerEventData eventData)
            {
                if (owner != null) owner.HandleJoystickUp(eventData);
            }
        }

        private class FloatingTouchTrigger : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
        {
            private MobileTouchControlsUI owner;

            public void Init(MobileTouchControlsUI ctrl)
            {
                owner = ctrl;
            }

            public void OnPointerDown(PointerEventData eventData)
            {
                if (eventData != null && eventData.pointerCurrentRaycast.isValid)
                {
                    var go = eventData.pointerCurrentRaycast.gameObject;
                    if (go != null && go != gameObject && go.GetComponentInParent<Button>() != null)
                    {
                        return;
                    }
                }
                if (owner != null) owner.HandleFloatingPointerDown(eventData);
            }

            public void OnDrag(PointerEventData eventData)
            {
                if (owner != null) owner.HandleJoystickDrag(eventData);
            }

            public void OnPointerUp(PointerEventData eventData)
            {
                if (owner != null) owner.HandleJoystickUp(eventData);
            }
        }

        private class ActionTouchFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
        {
            private RectTransform target;
            private Vector3 originalScale;

            public void Init(RectTransform rt)
            {
                target = rt;
                originalScale = rt.localScale;
            }

            public void OnPointerDown(PointerEventData eventData)
            {
                if (target != null) target.localScale = originalScale * 0.90f;
            }

            public void OnPointerUp(PointerEventData eventData)
            {
                if (target != null) target.localScale = originalScale;
            }
        }
    }
}
