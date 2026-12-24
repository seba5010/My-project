using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.UI;
using VillaDelChef.Restaurant;
using VillaDelChef.Customers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Tarjeta individual de una orden en la Pizarra de Comandas.
    /// Layout: nº mesa, cliente(s), sprite plato, receta, estado, paciencia MM:SS, prioridad, botón "Ver mesa".
    /// </summary>
    public class OrderCardUI : MonoBehaviour
    {
        [Header("UI Elements")]
        public Text tableNumberText;
        public Text customerNameText;
        public Image dishSpriteImage;
        public Text recipeNameText;
        public Text stateText;
        public Text patienceTimeText;
        public Image patienceFillImage;      // Barra de paciencia (opcional)
        public Text priorityText;
        public Button viewTableButton;
        public Image stateColorIndicator;    // Pequeño indicador de color por estado

        [Header("Visual")]
        public Color textColorNormal = new Color(0.15f, 0.1f, 0.05f, 1f);
        public Color textColorWarning = new Color(0.85f, 0.3f, 0.15f, 1f);

        private OrderBoardService.ActiveOrderInfo _orderInfo;
        private OrderBoardUI _boardUI;
        private int _lastPatienceSecond = -1;
        private bool _lastPatienceWarning;
        private float _lastPatienceRatio = -1f;
        private bool _hasCachedPatience;
        private OrderBoardService.OrderState _lastOrderState;
        private bool _hasCachedState;

        public OrderBoardService.ActiveOrderInfo OrderInfo => _orderInfo;

        public void Initialize(OrderBoardService.ActiveOrderInfo orderInfo, OrderBoardUI boardUI)
        {
            _orderInfo = orderInfo;
            _boardUI = boardUI;
            _hasCachedPatience = false;
            _hasCachedState = false;
            _lastPatienceSecond = -1;
            _lastPatienceRatio = -1f;

            SetupButton();
            RefreshDisplay();
        }

        private void SetupButton()
        {
            if (viewTableButton != null)
            {
                viewTableButton.onClick.RemoveAllListeners();
                viewTableButton.onClick.AddListener(OnViewTableClicked);
                UIFontHelper.SetupButton(viewTableButton, 1.05f, 0.95f);
                
                var btnText = viewTableButton.GetComponentInChildren<Text>();
                if (btnText != null) 
                {
                    btnText.alignment = TextAnchor.MiddleCenter;
                    var rt = btnText.rectTransform;
                    rt.anchorMin = Vector2.zero;
                    rt.anchorMax = Vector2.one;
                    rt.offsetMin = Vector2.zero;
                    rt.offsetMax = Vector2.zero;
                    UIFontHelper.ApplyCozyStyle(btnText, 14, textColorNormal, true);
                    btnText.text = "Ver mesa";
                }
                
                // Accesibilidad: altura mínima 36px
                var layoutElement = viewTableButton.GetComponent<LayoutElement>();
                if (layoutElement == null) layoutElement = viewTableButton.gameObject.AddComponent<LayoutElement>();
                layoutElement.minHeight = 36f;
                layoutElement.preferredHeight = 36f;
            }
        }

        private void OnViewTableClicked()
        {
            if (_boardUI != null) _boardUI.OnViewTableClicked(_orderInfo.table);
        }

        public void RefreshTimer()
        {
            if (_orderInfo == null) return;

            // Actualizar paciencia restante desde el cliente real
            if (_orderInfo.customer != null)
            {
                _orderInfo.patienceRemaining = _orderInfo.customer.currentPatience;
            }

            UpdatePatienceDisplay();
            UpdateStateDisplay();
        }

        private void RefreshDisplay()
        {
            if (_orderInfo == null) return;

            // Número de mesa
            if (tableNumberText != null)
            {
                tableNumberText.alignment = TextAnchor.MiddleLeft;
                tableNumberText.text = $"Mesa {_orderInfo.TableNumber}";
                UIFontHelper.ApplyCozyStyle(tableNumberText, 16, textColorNormal, true);
            }

            // Nombre del cliente
            if (customerNameText != null)
            {
                customerNameText.alignment = TextAnchor.MiddleLeft;
                customerNameText.text = _orderInfo.CustomerName;
                UIFontHelper.ApplyCozyStyle(customerNameText, 14, textColorNormal, false);
            }

            // Sprite del plato
            if (dishSpriteImage != null && _orderInfo.finishedDishSprite != null)
            {
                dishSpriteImage.sprite = _orderInfo.finishedDishSprite;
                dishSpriteImage.preserveAspect = true;
                dishSpriteImage.enabled = true;
            }
            else if (dishSpriteImage != null)
            {
                dishSpriteImage.sprite = null;
                dishSpriteImage.enabled = false;
            }

            // Nombre de la receta
            if (recipeNameText != null)
            {
                recipeNameText.alignment = TextAnchor.MiddleCenter;
                recipeNameText.horizontalOverflow = HorizontalWrapMode.Wrap;
                recipeNameText.verticalOverflow = VerticalWrapMode.Overflow;
                recipeNameText.text = _orderInfo.RecipeName;
                UIFontHelper.ApplyCozyStyle(recipeNameText, 14, textColorNormal, true);
            }

            UpdateStateDisplay();
            UpdatePatienceDisplay();
            UpdatePriorityDisplay();
        }

        private void UpdateStateDisplay()
        {
            if (_orderInfo == null) return;
            if (_hasCachedState && _lastOrderState == _orderInfo.state) return;

            _lastOrderState = _orderInfo.state;
            _hasCachedState = true;

            if (stateText != null)
            {
                stateText.alignment = TextAnchor.MiddleRight;
                stateText.text = _orderInfo.StateText;
                UIFontHelper.ApplyCozyStyle(stateText, 14, textColorNormal, true);
            }

            // Indicador de color por estado
            if (stateColorIndicator != null && _boardUI != null)
            {
                stateColorIndicator.color = _boardUI.GetStateColor(_orderInfo.state);
            }
        }

        private void UpdatePatienceDisplay()
        {
            if (_orderInfo == null) return;

            float ratio = _orderInfo.PatienceRatio;
            if (float.IsNaN(ratio) || float.IsInfinity(ratio)) ratio = 0f;
            ratio = Mathf.Clamp01(ratio);

            int displaySecond = _orderInfo.patienceRemaining <= 0f ? 0 : Mathf.FloorToInt(_orderInfo.patienceRemaining);
            bool isWarning = ratio < 0.3f;

            if (patienceTimeText != null && (!_hasCachedPatience || _lastPatienceSecond != displaySecond || _lastPatienceWarning != isWarning))
            {
                patienceTimeText.alignment = TextAnchor.MiddleRight;
                patienceTimeText.text = _orderInfo.PatienceTimeText;

                // Cambiar color si paciencia crítica (< 30%)
                Color patienceColor = isWarning ? textColorWarning : textColorNormal;
                if (!_hasCachedPatience)
                {
                    UIFontHelper.ApplyCozyStyle(patienceTimeText, 15, patienceColor, true);
                }
                else
                {
                    patienceTimeText.color = patienceColor;
                }
            }

            // Barra de paciencia (opcional). Umbral pequeño para evitar writes redundantes
            // en refrescos de 0.25s cuando la variación visual es imperceptible.
            bool ratioChanged = !_hasCachedPatience
                || Mathf.Abs(_lastPatienceRatio - ratio) >= 0.002f
                || (ratio <= 0.001f && _lastPatienceRatio > 0.001f)
                || (ratio >= 0.999f && _lastPatienceRatio < 0.999f);
            if (patienceFillImage != null && ratioChanged)
            {
                bool shouldEnable = ratio > 0.001f;
                if (patienceFillImage.enabled != shouldEnable)
                    patienceFillImage.enabled = shouldEnable;

                if (patienceFillImage.type == Image.Type.Filled)
                {
                    patienceFillImage.fillAmount = ratio;
                }
                else
                {
                    RectTransform fillRect = patienceFillImage.rectTransform;
                    // R28.3: anclar en Vector2.zero para que el ancho dinámico no desborde.
                    fillRect.anchorMin = Vector2.zero;
                    fillRect.anchorMax = Vector2.zero;
                    fillRect.pivot = Vector2.zero;
                    fillRect.anchoredPosition = Vector2.zero;
                    RectTransform parentRect = fillRect.parent as RectTransform;
                    float maxWidth = parentRect != null && parentRect.rect.width > 0f ? parentRect.rect.width : 120f;
                    float targetWidth = ratio * maxWidth;
                    float targetHeight = Mathf.Max(2f, fillRect.sizeDelta.y);
                    if (Mathf.Abs(fillRect.sizeDelta.x - targetWidth) > 0.5f || Mathf.Abs(fillRect.sizeDelta.y - targetHeight) > 0.01f)
                        fillRect.sizeDelta = new Vector2(targetWidth, targetHeight);
                }

                // Color de la barra según paciencia
                if (ratio > 0.5f)
                {
                    patienceFillImage.color = Color.Lerp(Color.yellow, new Color(0.2f, 0.85f, 0.35f), (ratio - 0.5f) * 2f);
                }
                else
                {
                    patienceFillImage.color = Color.Lerp(new Color(0.95f, 0.25f, 0.2f), Color.yellow, ratio * 2f);
                }
            }

            _lastPatienceSecond = displaySecond;
            _lastPatienceWarning = isWarning;
            _lastPatienceRatio = ratio;
            _hasCachedPatience = true;
        }

        private void UpdatePriorityDisplay()
        {
            if (_orderInfo == null || priorityText == null) return;

            priorityText.alignment = TextAnchor.MiddleRight;
            priorityText.text = $"Pri: {_orderInfo.PriorityScore}";
            UIFontHelper.ApplyCozyStyle(priorityText, 14, new Color(0.4f, 0.3f, 0.2f, 1f), false);
        }

        private void OnDestroy()
        {
            if (viewTableButton != null)
            {
                viewTableButton.onClick.RemoveListener(OnViewTableClicked);
            }
        }
    }
}