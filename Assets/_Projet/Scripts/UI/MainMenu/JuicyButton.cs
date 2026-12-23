using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VillaDelChef.Managers;

namespace VillaDelChef.UI.MainMenu
{
    /// <summary>
    /// Componente de microinteracción y retroalimentación táctil jugosa (Juice).
    /// Brinda animación suave de escala (hover/press), brillo sutil y sonido táctil.
    /// Compatible con ratón PC y toques móviles (Fase 7.UI / GDD Sección 25 y 27).
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class JuicyButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        [Header("Juice Configuration")]
        [SerializeField] private float hoverScale = 1.04f;
        [SerializeField] private float pressScale = 0.94f;
        [SerializeField] private float springSpeed = 16f;
        public bool playClickSound = true;

        [Header("Glow & Pulse")]
        [SerializeField] private bool enablePulseGlow = false;
        [SerializeField] private Graphic targetGraphic;
        [SerializeField] private Color glowColor = new Color(1.0f, 0.85f, 0.35f, 1.0f);

        private Button button;
        private RectTransform rectTransform;
        private Vector3 targetScale = Vector3.one;
        private Vector3 originalScale = Vector3.one;
        private bool isPointerInside = false;
        private bool isPressed = false;
        private Color originalGraphicColor = Color.white;

        private void Awake()
        {
            button = GetComponent<Button>();
            rectTransform = GetComponent<RectTransform>();
            if (rectTransform != null)
            {
                originalScale = rectTransform.localScale;
                if (originalScale.sqrMagnitude <= 0.0001f) originalScale = Vector3.one;
            }
            targetScale = originalScale;

            if (targetGraphic == null)
            {
                targetGraphic = GetComponent<Graphic>();
            }

            if (targetGraphic != null)
            {
                originalGraphicColor = targetGraphic.color;
            }
        }

        public void Configure(float hover, float press, bool playSound = true)
        {
            hoverScale = hover;
            pressScale = press;
            playClickSound = playSound;
        }

        /// <summary>
        /// Actualiza la escala base de referencia para animaciones de juice.
        /// Necesario cuando un layout responsive o safe area modifica localScale dinámicamente.
        /// </summary>
        public void SetBaseScale(Vector3 scale)
        {
            if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
            originalScale = scale.sqrMagnitude > 0.0001f ? scale : Vector3.one;
            if (!isPressed && !isPointerInside)
            {
                targetScale = originalScale;
                if (rectTransform != null) rectTransform.localScale = originalScale;
            }
        }

        private void OnEnable()
        {
            if (rectTransform != null && originalScale.sqrMagnitude <= 0.0001f)
            {
                originalScale = rectTransform.localScale.sqrMagnitude > 0.0001f ? rectTransform.localScale : Vector3.one;
            }
            targetScale = originalScale;
            if (rectTransform != null) rectTransform.localScale = originalScale;
            isPointerInside = false;
            isPressed = false;
        }

        private bool CanInteract
        {
            get
            {
                if (button == null) button = GetComponent<Button>();
                if (button == null) return false;
                if (!button.enabled || !button.interactable) return false;
                if (Application.isPlaying) return button.IsActive() && button.IsInteractable();
                return button.gameObject.activeInHierarchy;
            }
        }

        private void OnDisable()
        {
            isPressed = false;
            isPointerInside = false;
            targetScale = originalScale;
            if (rectTransform != null) rectTransform.localScale = originalScale;
            if (enablePulseGlow && targetGraphic != null) targetGraphic.color = originalGraphicColor;
        }

        private void Update()
        {
            if (!CanInteract)
            {
                isPointerInside = false;
                isPressed = false;
                targetScale = originalScale;
                if (rectTransform != null) rectTransform.localScale = originalScale;
                if (enablePulseGlow && targetGraphic != null) targetGraphic.color = originalGraphicColor;
                return;
            }
            // Interpolación elástica suave de escala hacia el target
            if (rectTransform != null)
            {
                rectTransform.localScale = Vector3.Lerp(rectTransform.localScale, targetScale, 1f - Mathf.Exp(-springSpeed * Time.unscaledDeltaTime));
            }

            // Pulso de resplandor sutil si está habilitado y el botón es interactuable
            if (enablePulseGlow && targetGraphic != null && CanInteract)
            {
                float t = (Mathf.Sin(Time.unscaledTime * 3.5f) + 1f) * 0.5f;
                targetGraphic.color = Color.Lerp(originalGraphicColor, glowColor, t * 0.35f);
            }
        }

        public void SetPulseGlow(bool enable, Color? color = null)
        {
            if (enable && !enablePulseGlow && targetGraphic != null) originalGraphicColor = targetGraphic.color;
            enablePulseGlow = enable;
            if (color.HasValue) glowColor = color.Value;
            if (!enable && targetGraphic != null)
            {
                targetGraphic.color = originalGraphicColor;
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!CanInteract) return;
            isPointerInside = true;
            if (!isPressed)
            {
                targetScale = originalScale * hoverScale;
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            isPointerInside = false;
            if (!isPressed)
            {
                targetScale = originalScale;
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!CanInteract || (eventData != null && eventData.button != PointerEventData.InputButton.Left)) return;
            isPressed = true;
            targetScale = originalScale * pressScale;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            isPressed = false;
            targetScale = CanInteract && isPointerInside ? (originalScale * hoverScale) : originalScale;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (CanInteract && playClickSound)
            {
                if (AudioManager.Instance is var audioManagerRef && audioManagerRef != null) audioManagerRef.PlayButtonClick();
            }
        }
    }
}
