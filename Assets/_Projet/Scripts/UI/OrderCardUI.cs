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
        private Image _cardBackground;

        public OrderBoardService.ActiveOrderInfo OrderInfo => _orderInfo;

        public void Initialize(OrderBoardService.ActiveOrderInfo orderInfo, OrderBoardUI boardUI)
        {
            _orderInfo = orderInfo;
            _boardUI = boardUI;
            _cardBackground = GetComponent<Image>();

            SetupButton();
            RefreshDisplay();
        }

        private void SetupButton()
        {
            if (viewTableButton != null)
            {
                viewTableButton.onClick.RemoveAllListeners();
                viewTableButton.onClick.AddListener(OnViewTableClicked);
                ExteriorUITheme.Current?.ApplyButton(viewTableButton, ExteriorUIButtonStyle.Action);
                UIFontHelper.SetupButton(viewTableButton, 1.05f, 0.95f);
                
                var btnText = viewTableButton.GetComponentInChildren<Text>();
                if (btnText != null) 
                {
                    UIFontHelper.ApplyCozyStyle(btnText, 14, ExteriorUITheme.Ink, true);
                    btnText.text = "Ver mesa";
                }
                
                // Accesibilidad: altura mínima 44px
                var layoutElement = viewTableButton.GetComponent<LayoutElement>();
                if (layoutElement == null) layoutElement = viewTableButton.gameObject.AddComponent<LayoutElement>();
                layoutElement.minHeight = 44f;
                layoutElement.preferredHeight = 44f;
            }
        }

        private void OnViewTableClicked()
        {
            _boardUI?.OnViewTableClicked(_orderInfo.table);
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
                tableNumberText.text = $"Mesa {_orderInfo.TableNumber}";
                UIFontHelper.ApplyCozyStyle(tableNumberText, 16, textColorNormal, true);
            }

            // Nombre del cliente
            if (customerNameText != null)
            {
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
                dishSpriteImage.enabled = false;
            }

            // Nombre de la receta
            if (recipeNameText != null)
            {
                recipeNameText.text = _orderInfo.RecipeName;
                UIFontHelper.ApplyCozyStyle(recipeNameText, 15, textColorNormal, true);
            }

            UpdateStateDisplay();
            UpdatePatienceDisplay();
            UpdatePriorityDisplay();
        }

        private void UpdateStateDisplay()
        {
            if (_orderInfo == null) return;

            if (stateText != null)
            {
                stateText.text = _orderInfo.StateText;
                UIFontHelper.ApplyCozyStyle(stateText, 14, textColorNormal, true);
            }

            // Indicador de color por estado
            if (stateColorIndicator != null && _boardUI != null)
            {
                stateColorIndicator.color = _boardUI.GetStateColor(_orderInfo.state);
            }

            ExteriorUITheme theme = ExteriorUITheme.Current;
            if (_cardBackground != null && theme != null)
            {
                Sprite stateSprite = _orderInfo.state == OrderBoardService.OrderState.Delivered
                    ? theme.orderCompleted
                    : _orderInfo.state == OrderBoardService.OrderState.Cancelled
                        ? theme.orderCancelled
                        : _orderInfo.PatienceRatio <= 0.30f ? theme.orderUrgent : theme.orderNormal;
                ExteriorUITheme.ApplySliced(_cardBackground, stateSprite, true);
            }
        }

        private void UpdatePatienceDisplay()
        {
            if (_orderInfo == null) return;

            if (patienceTimeText != null)
            {
                patienceTimeText.text = _orderInfo.PatienceTimeText;
                
                // Cambiar color si paciencia crítica (< 30%)
                Color patienceColor = _orderInfo.PatienceRatio < 0.3f ? textColorWarning : textColorNormal;
                UIFontHelper.ApplyCozyStyle(patienceTimeText, 14, patienceColor, true);
            }

            // Barra de paciencia (opcional)
            if (patienceFillImage != null)
            {
                patienceFillImage.fillAmount = _orderInfo.PatienceRatio;
                
                // Color de la barra según paciencia
                if (_orderInfo.PatienceRatio > 0.5f)
                {
                    patienceFillImage.color = Color.Lerp(Color.yellow, new Color(0.2f, 0.85f, 0.35f), (_orderInfo.PatienceRatio - 0.5f) * 2f);
                }
                else
                {
                    patienceFillImage.color = Color.Lerp(new Color(0.95f, 0.25f, 0.2f), Color.yellow, _orderInfo.PatienceRatio * 2f);
                }
            }
        }

        private void UpdatePriorityDisplay()
        {
            if (_orderInfo == null || priorityText == null) return;

            priorityText.text = $"Pri: {_orderInfo.PriorityScore}";
            UIFontHelper.ApplyCozyStyle(priorityText, 12, new Color(0.4f, 0.3f, 0.2f, 1f), false);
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
