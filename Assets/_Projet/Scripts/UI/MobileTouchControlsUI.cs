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
        public bool isEditMode = false;

        private Canvas targetCanvas;
        private Vector2 editOriginalPosition = new Vector2(36f, 36f);
        private Action onEditFinishedCallback;
        private GameObject editOverlayGO;
        private GameObject floatingTouchAreaGO;

        public static bool IsMobilePlatform()
        {
#if UNITY_EDITOR
            return simulateMobileInEditor;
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

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Asegura la existencia e instalación de los controles táctiles en el Canvas especificado.
        /// R28.1: en PC (no móvil) los controles quedan siempre ocultos y no se crea ninguna instancia.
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

            if (Instance != null)
            {
                Instance.gameObject.SetActive(true);
                Instance.BuildUIIfMissing();
                Instance.LoadPreferences();
                return Instance;
            }

            if (canvas == null)
            {
                canvas = UICanvasHelper.FindInterfaceCanvas();
            }

            if (canvas == null) return null;

            GameObject go = new GameObject("MobileTouchControlsUI", typeof(RectTransform), typeof(MobileTouchControlsUI));
            go.transform.SetParent(canvas.transform, false);

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var ctrl = go.GetComponent<MobileTouchControlsUI>();
            ctrl.BuildUIIfMissing();
            ctrl.LoadPreferences();

            // Registrar la instancia para no depender de que Awake se ejecute (EditMode o
            // creación previa a la activación del objeto).
            if (Instance == null) Instance = ctrl;
            return ctrl;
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
                actionButtonRect.anchoredPosition = new Vector2(-46f, 100f);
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
            currentOpacity = PlayerPrefs.GetFloat("TouchPad_Opacity", 0.85f);
            float posX = PlayerPrefs.GetFloat("TouchPad_PosX", 36f);
            float posY = PlayerPrefs.GetFloat("TouchPad_PosY", 36f);
            isFloatingMode = PlayerPrefs.GetInt("TouchPad_IsFloating", 0) == 1;

            if (joystickBase != null)
            {
                joystickBase.anchoredPosition = new Vector2(posX, posY);
            }

            SetOpacity(currentOpacity, false);
            UpdateFloatingTouchArea();
        }

        public void SetOpacity(float alpha, bool save = true)
        {
            currentOpacity = Mathf.Clamp(alpha, 0.20f, 1.0f);
            if (joystickCanvasGroup != null) joystickCanvasGroup.alpha = currentOpacity;
            if (actionButtonCanvasGroup != null) actionButtonCanvasGroup.alpha = currentOpacity;

            if (save)
            {
                PlayerPrefs.SetFloat("TouchPad_Opacity", currentOpacity);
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

            if (save && joystickBase != null)
            {
                PlayerPrefs.SetFloat("TouchPad_PosX", joystickBase.anchoredPosition.x);
                PlayerPrefs.SetFloat("TouchPad_PosY", joystickBase.anchoredPosition.y);
                PlayerPrefs.Save();
            }
        }

        public void ResetToDefaultPosition()
        {
            SetPosition(new Vector2(36f, 36f), true);
        }

        public void ClampJoystickPosition()
        {
            if (joystickBase == null) return;
            RectTransform canvasRect = targetCanvas != null ? targetCanvas.GetComponent<RectTransform>() : null;
            float maxW = canvasRect != null ? canvasRect.rect.width : 1920f;
            float maxH = canvasRect != null ? canvasRect.rect.height : 1080f;

            float clampedX = Mathf.Clamp(joystickBase.anchoredPosition.x, 10f, Mathf.Max(10f, maxW - joystickBase.sizeDelta.x - 10f));
            float clampedY = Mathf.Clamp(joystickBase.anchoredPosition.y, 10f, Mathf.Max(10f, maxH - joystickBase.sizeDelta.y - 10f));
            joystickBase.anchoredPosition = new Vector2(clampedX, clampedY);
        }

        /// <summary>
        /// Inicia el modo de edición interactivo en pantalla que permite al jugador
        /// arrastrar libremente el pad con el dedo a cualquier coordenada.
        /// </summary>
        public void StartEditMode(Action onFinished = null)
        {
            isEditMode = true;
            onEditFinishedCallback = onFinished;
            if (joystickBase != null) editOriginalPosition = joystickBase.anchoredPosition;

            // Asegurar controles visibles al 100% durante edición
            if (joystickCanvasGroup != null) joystickCanvasGroup.alpha = 1.0f;

            CreateEditOverlay();
        }

        public void EndEditMode(bool saveChanges)
        {
            if (!isEditMode) return;
            isEditMode = false;

            if (saveChanges && joystickBase != null)
            {
                PlayerPrefs.SetFloat("TouchPad_PosX", joystickBase.anchoredPosition.x);
                PlayerPrefs.SetFloat("TouchPad_PosY", joystickBase.anchoredPosition.y);
                PlayerPrefs.Save();
            }
            else if (!saveChanges && joystickBase != null)
            {
                joystickBase.anchoredPosition = editOriginalPosition;
            }

            if (editOverlayGO != null)
            {
                Destroy(editOverlayGO);
                editOverlayGO = null;
            }

            SetOpacity(currentOpacity, false);

            var cb = onEditFinishedCallback;
            onEditFinishedCallback = null;
            cb?.Invoke();
        }

        private void CreateEditOverlay()
        {
            if (editOverlayGO != null) Destroy(editOverlayGO);

            editOverlayGO = new GameObject("TouchEditOverlay", typeof(RectTransform));
            editOverlayGO.transform.SetParent(transform, false);
            var rect = editOverlayGO.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            // Marco verde guía sobre el joystick
            if (joystickBase != null)
            {
                GameObject frameGO = new GameObject("EditFrame", typeof(RectTransform), typeof(Image));
                frameGO.transform.SetParent(joystickBase.transform, false);
                var fRect = frameGO.GetComponent<RectTransform>();
                fRect.anchorMin = Vector2.zero;
                fRect.anchorMax = Vector2.one;
                fRect.offsetMin = new Vector2(-8f, -8f);
                fRect.offsetMax = new Vector2(8f, 8f);

                Image fImg = frameGO.GetComponent<Image>();
                fImg.color = new Color(0.24f, 0.88f, 0.42f, 0.45f);
                fImg.raycastTarget = false;

                // Texto indicativo
                GameObject lblGO = new GameObject("EditLabel", typeof(RectTransform), typeof(Text));
                lblGO.transform.SetParent(frameGO.transform, false);
                var lRect = lblGO.GetComponent<RectTransform>();
                lRect.anchorMin = new Vector2(0f, 1f);
                lRect.anchorMax = new Vector2(1f, 1f);
                lRect.pivot = new Vector2(0.5f, 0f);
                lRect.anchoredPosition = new Vector2(0f, 6f);
                lRect.sizeDelta = new Vector2(180f, 28f);

                Text lbl = lblGO.GetComponent<Text>();
                UIFontHelper.ApplyCozyStyle(lbl, 14, new Color(0.40f, 1.0f, 0.55f), true);
                lbl.text = "[ ARRASTRAR AQUI ]";
                lbl.alignment = TextAnchor.MiddleCenter;
            }

            // Barra flotante superior
            GameObject barGO = new GameObject("EditTopBar", typeof(RectTransform), typeof(Image));
            barGO.transform.SetParent(editOverlayGO.transform, false);
            var barRect = barGO.GetComponent<RectTransform>();
            barRect.anchorMin = new Vector2(0.5f, 1f);
            barRect.anchorMax = new Vector2(0.5f, 1f);
            barRect.pivot = new Vector2(0.5f, 1f);
            barRect.anchoredPosition = new Vector2(0f, -24f);
            barRect.sizeDelta = new Vector2(620f, 54f);

            Image barImg = barGO.GetComponent<Image>();
            barImg.color = new Color(0.12f, 0.16f, 0.22f, 0.94f);

            // Texto de instrucción
            GameObject titleGO = new GameObject("EditTitle", typeof(RectTransform), typeof(Text));
            titleGO.transform.SetParent(barGO.transform, false);
            var tRect = titleGO.GetComponent<RectTransform>();
            tRect.anchorMin = new Vector2(0f, 0f);
            tRect.anchorMax = new Vector2(0.48f, 1f);
            tRect.offsetMin = new Vector2(14f, 0f);
            tRect.offsetMax = Vector2.zero;
            Text tText = titleGO.GetComponent<Text>();
            UIFontHelper.ApplyCozyStyle(tText, 14, new Color(1.0f, 0.92f, 0.65f), true);
            tText.text = "Arrastra el pad con el dedo";
            tText.alignment = TextAnchor.MiddleLeft;

            // Botón GUARDAR
            CreateEditBarButton(barGO.transform, "SaveBtn", "✓ GUARDAR", new Vector2(140f, 38f),
                new Vector2(0.64f, 0.5f), new Color(0.18f, 0.58f, 0.28f), () => EndEditMode(true));

            // Botón CENTRAR
            CreateEditBarButton(barGO.transform, "ResetBtn", "↺ POR DEFECTO", new Vector2(130f, 38f),
                new Vector2(0.86f, 0.5f), new Color(0.45f, 0.36f, 0.25f), () => ResetToDefaultPosition());

            // Botón CANCELAR
            CreateEditBarButton(barGO.transform, "CancelBtn", "✕", new Vector2(44f, 38f),
                new Vector2(0.97f, 0.5f), new Color(0.68f, 0.22f, 0.18f), () => EndEditMode(false));
        }

        private void CreateEditBarButton(Transform parent, string name, string label, Vector2 size, Vector2 anchor, Color color, Action onClick)
        {
            GameObject btnGO = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            btnGO.transform.SetParent(parent, false);
            var rect = btnGO.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;

            Image img = btnGO.GetComponent<Image>();
            img.color = color;

            Button btn = btnGO.GetComponent<Button>();
            btn.onClick.AddListener(() => onClick?.Invoke());

            GameObject txtGO = new GameObject("Text", typeof(RectTransform), typeof(Text));
            txtGO.transform.SetParent(btnGO.transform, false);
            var tRect = txtGO.GetComponent<RectTransform>();
            tRect.anchorMin = Vector2.zero;
            tRect.anchorMax = Vector2.one;
            tRect.offsetMin = Vector2.zero;
            tRect.offsetMax = Vector2.zero;

            Text txt = txtGO.GetComponent<Text>();
            UIFontHelper.ApplyCozyStyle(txt, 14, Color.white, true);
            txt.text = label;
            txt.alignment = TextAnchor.MiddleCenter;
        }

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
            if (joystickBase == null) return;

            Camera cam = targetCanvas != null && targetCanvas.renderMode == RenderMode.ScreenSpaceCamera ? targetCanvas.worldCamera : null;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(GetComponent<RectTransform>(), eventData.position, cam, out Vector2 localPoint))
            {
                joystickBase.anchoredPosition = localPoint - joystickBase.sizeDelta * 0.5f;
                ClampJoystickPosition();
                HandleJoystickDown(eventData);
            }
        }

        public void HandleJoystickDown(PointerEventData eventData)
        {
            if (isEditMode) return;
            if (joystickCanvasGroup != null) joystickCanvasGroup.alpha = 1.0f;
            HandleJoystickDrag(eventData);
        }

        public void HandleJoystickDrag(PointerEventData eventData)
        {
            if (joystickBase == null || joystickKnob == null) return;

            if (isEditMode)
            {
                // En modo edición, arrastrar mueve la base del joystick por la pantalla
                Vector2 delta = eventData.delta / (targetCanvas != null ? targetCanvas.scaleFactor : 1f);
                joystickBase.anchoredPosition += delta;
                ClampJoystickPosition();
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
