using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VillaDelChef.Characters;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Joystick virtual táctil para dispositivos móviles y tablets (A15).
    /// Permite controlar al protagonista mediante arrastre táctil en la zona inferior izquierda de la pantalla,
    /// conectado directamente al Rigidbody2D y Animator de PlayerController sin interferir con pan/pinch o UI.
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IDragHandler, IPointerDownHandler, IPointerUpHandler
    {
        public static VirtualJoystick Instance { get; private set; }

        [Header("Joystick Geometry")]
        [SerializeField] private RectTransform backgroundRT;
        [SerializeField] private RectTransform handleRT;
        [SerializeField] private Canvas targetCanvas;

        [Header("Tuning")]
        [Range(20f, 120f)]
        public float handleRange = 50f;
        public bool hideOnRelease = false;

        private Vector2 inputVector = Vector2.zero;
        public Vector2 InputVector => inputVector;

        private Vector2 defaultAnchoredPos;
        private CanvasGroup canvasGroup;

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

            if (!MobileTouchControlsUI.IsMobilePlatform())
            {
                gameObject.SetActive(false);
                return;
            }

            if (backgroundRT == null) backgroundRT = GetComponent<RectTransform>();
            if (targetCanvas == null) targetCanvas = GetComponentInParent<Canvas>();
            canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();

            if (backgroundRT != null)
            {
                defaultAnchoredPos = backgroundRT.anchoredPosition;
            }

            if (hideOnRelease && canvasGroup != null)
            {
                canvasGroup.alpha = 0.35f;
            }
        }

        private void OnEnable()
        {
            if (!MobileTouchControlsUI.IsMobilePlatform())
            {
                gameObject.SetActive(false);
            }
        }

        private void OnDisable()
        {
            ResetJoystick();
        }

        private void Update()
        {
            if (UIInputFocusGuard.BlocksWorldMovementAndCamera &&
                (inputVector.sqrMagnitude > 0f || (handleRT != null && handleRT.anchoredPosition.sqrMagnitude > 0f)))
            {
                ResetJoystick();
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) ResetJoystick();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus) ResetJoystick();
        }

        private void ResetJoystick()
        {
            inputVector = Vector2.zero;
            if (handleRT != null)
            {
                handleRT.anchoredPosition = Vector2.zero;
            }

            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.SetTouchInput(Vector2.zero);
            }

            if (hideOnRelease && canvasGroup != null)
            {
                canvasGroup.alpha = 0.35f;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (UIInputFocusGuard.BlocksWorldMovementAndCamera)
            {
                ResetJoystick();
                return;
            }
            if (hideOnRelease && canvasGroup != null)
            {
                canvasGroup.alpha = 0.85f;
            }
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (UIInputFocusGuard.BlocksWorldMovementAndCamera)
            {
                ResetJoystick();
                return;
            }
            if (backgroundRT == null || handleRT == null) return;

            Camera cam = targetCanvas != null && targetCanvas.renderMode == RenderMode.ScreenSpaceCamera ? targetCanvas.worldCamera : null;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(backgroundRT, eventData.position, cam, out Vector2 localPoint))
            {
                // Clamp handle to circular radius
                float distance = localPoint.magnitude;
                Vector2 dir = distance > 0.001f ? localPoint / distance : Vector2.zero;

                float clampedDistance = Mathf.Min(distance, handleRange);
                handleRT.anchoredPosition = dir * clampedDistance;

                inputVector = dir * (clampedDistance / handleRange);

                // Feed directly into PlayerController
                if (PlayerController.Instance != null)
                {
                    PlayerController.Instance.SetTouchInput(inputVector);
                }
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            ResetJoystick();
        }
    }
}
