using System;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.UI;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Componente tarjeta opción individual para ServiceRecoveryPresenter.
    /// Muestra: icono, título, descripción, botón de selección.
    /// Accesibilidad: icono + texto, no solo color. Botones 44-48px mínimo.
    /// </summary>
    public class ServiceRecoveryOptionUI : MonoBehaviour
    {
        [Header("UI Elements")]
        public Image iconImage;
        public Text titleText;
        public Text descriptionText;
        public Button selectButton;
        public Image buttonBackground;
        public Image disabledOverlay;
        public Text buttonText;
        public GameObject checkmarkIcon;

        [Header("Visual Config")]
        public Color availableColor = new Color(0.36f, 0.22f, 0.12f, 1f); // ColorWoodBase
        public Color unavailableColor = new Color(0.45f, 0.4f, 0.35f, 1f);
        public Color selectedColor = new Color(0.31f, 0.55f, 0.23f, 1f); // ColorSuccess
        public Color hoverColor = new Color(0.5f, 0.3f, 0.15f, 1f);
        public Color textColorAvailable = new Color(0.165f, 0.086f, 0.039f, 1.0f); // ColorTextDark
        public Color textColorUnavailable = new Color(0.7f, 0.65f, 0.6f, 1f);
        public float minButtonHeight = 48f;

        private ServiceRecoveryPresenter.RecoveryOption _option;
        private ServiceRecoveryPresenter _presenter;
        private int _optionIndex;
        private bool _isSelected = false;

        public void Initialize(ServiceRecoveryPresenter.RecoveryOption option, ServiceRecoveryPresenter presenter, int index)
        {
            _option = option;
            _presenter = presenter;
            _optionIndex = index;

            SetupVisuals();
            SetupButton();
            UpdateAvailabilityVisual();
        }

        private void SetupVisuals()
        {
            // Icono
            if (iconImage != null && !string.IsNullOrEmpty(_option.iconName))
            {
                var sprite = (Resources.Load<Sprite>($"UI/Icons/{_option.iconName}") is var spriteRef && spriteRef != null ? spriteRef
                    : Resources.Load<Sprite>($"UI/Phone/{_option.iconName}"));
                if (sprite != null)
                {
                    iconImage.sprite = sprite;
                    iconImage.enabled = true;
                    iconImage.preserveAspect = true;
                }
                else
                {
                    iconImage.enabled = false;
                }
            }
            else if (iconImage != null)
            {
                iconImage.enabled = false;
            }

            // Título
            if (titleText != null)
            {
                titleText.text = _option.title;
                UIFontHelper.ApplyCozyStyle(titleText, 16, _option.isAvailable ? textColorAvailable : textColorUnavailable, true);
            }

            // Descripción
            if (descriptionText != null)
            {
                descriptionText.text = _option.description;
                UIFontHelper.ApplyCozyStyle(descriptionText, 14, _option.isAvailable ? textColorAvailable : textColorUnavailable, false);
            }

            // Checkmark inicialmente oculto
            if (checkmarkIcon != null)
            {
                checkmarkIcon.SetActive(false);
            }
        }

        private void SetupButton()
        {
            if (selectButton != null)
            {
                selectButton.onClick.RemoveAllListeners();
                selectButton.onClick.AddListener(OnSelectClicked);
                UIFontHelper.SetupButton(selectButton);

                // Asegurar altura mínima táctil
                var layoutElement = selectButton.GetComponent<LayoutElement>();
                if (layoutElement == null) layoutElement = selectButton.gameObject.AddComponent<LayoutElement>();
                layoutElement.minHeight = minButtonHeight;
                layoutElement.preferredHeight = minButtonHeight;

                if (buttonText != null)
                {
                    buttonText.text = _option.isAvailable ? "Seleccionar" : "No disponible";
                    UIFontHelper.ApplyCozyStyle(buttonText, 14, _option.isAvailable ? Color.white : textColorUnavailable, true);
                }
            }

            // Fondo del botón
            if (buttonBackground != null)
            {
                buttonBackground.color = _option.isAvailable ? availableColor : unavailableColor;
            }

            // Overlay de deshabilitado
            if (disabledOverlay != null)
            {
                disabledOverlay.gameObject.SetActive(!_option.isAvailable);
                disabledOverlay.color = new Color(0.1f, 0.1f, 0.1f, 0.5f);
            }
        }

        private void OnSelectClicked()
        {
            if (!_option.isAvailable) return;

            if (_presenter != null) _presenter.OnOptionSelected(_optionIndex);
        }

        private void UpdateAvailabilityVisual()
        {
            if (selectButton != null)
            {
                selectButton.interactable = _option.isAvailable;
            }

            if (buttonBackground != null)
            {
                buttonBackground.color = _isSelected ? selectedColor : (_option.isAvailable ? availableColor : unavailableColor);
            }

            if (buttonText != null)
            {
                buttonText.text = _isSelected ? "✓ Seleccionado" : (_option.isAvailable ? "Seleccionar" : "No disponible");
                UIFontHelper.ApplyCozyStyle(buttonText, 14, _option.isAvailable ? Color.white : textColorUnavailable, true);
            }

            if (disabledOverlay != null)
            {
                disabledOverlay.gameObject.SetActive(!_option.isAvailable && !_isSelected);
            }

            if (checkmarkIcon != null)
            {
                checkmarkIcon.SetActive(_isSelected);
            }

            if (titleText != null)
            {
                UIFontHelper.ApplyCozyStyle(titleText, 16, _option.isAvailable ? textColorAvailable : textColorUnavailable, true);
            }

            if (descriptionText != null)
            {
                UIFontHelper.ApplyCozyStyle(descriptionText, 14, _option.isAvailable ? textColorAvailable : textColorUnavailable, false);
            }
        }

        public void SetSelected(bool selected)
        {
            _isSelected = selected;
            UpdateAvailabilityVisual();
        }

        public void SetAvailable(bool available)
        {
            _option.isAvailable = available;
            UpdateAvailabilityVisual();
        }

        private void OnDestroy()
        {
            if (selectButton != null)
            {
                selectButton.onClick.RemoveListener(OnSelectClicked);
            }
        }
    }
}
