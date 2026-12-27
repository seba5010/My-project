using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Building;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Progression;

namespace VillaDelChef.UI
{
    public class ExpansionUI : MonoBehaviour
    {
        [Header("UI Roots")]
        public GameObject panelRoot;
        public Button closeButton;
        public Button unlockButton;

        [Header("Display Elements")]
        public Image expansionIcon;
        public Text titleText;
        public Text descriptionText;
        public Text levelRequirementText;
        public Text costText;
        public Text xpRewardText;
        public Text unlockButtonText;

        private ExpansionSO currentExpansion;
        private int openedFrame;
        private static ExpansionUI visibleExpansion;
        internal static bool IsVisible => visibleExpansion != null && visibleExpansion.isActiveAndEnabled &&
            (visibleExpansion.panelRoot == null || visibleExpansion.panelRoot.activeInHierarchy);

        private void Awake()
        {
            if (panelRoot != null)
            {
                EnsureLayoutIntegrity();
            }

            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(Close);
                closeButton.onClick.AddListener(Close);
            }

        }

        public void EnsureLayoutIntegrity()
        {
            if (panelRoot == null)
            {
                if (closeButton != null) closeButton.gameObject.SetActive(false);
                return;
            }
            Transform root = panelRoot.transform;

            // 1. Close Button top-right anchor
            if (closeButton == null)
            {
                closeButton = (root.Find("CloseBtn") is var transformRef && transformRef != null ? transformRef.GetComponent<Button>() : null);
            }

            if (closeButton == null && panelRoot.activeInHierarchy)
            {
                GameObject closeBtnObj = new GameObject("CloseBtn", typeof(RectTransform), typeof(Image), typeof(Button));
                closeBtnObj.transform.SetParent(root, false);
                closeButton = closeBtnObj.GetComponent<Button>();
                closeButton.onClick.AddListener(Close);
            }

            if (closeButton != null)
            {
                RectTransform closeRt = closeButton.GetComponent<RectTransform>();
                if (closeRt != null)
                {
                    closeRt.anchorMin = new Vector2(1f, 1f);
                    closeRt.anchorMax = new Vector2(1f, 1f);
                    closeRt.pivot = new Vector2(1f, 1f);
                    closeRt.sizeDelta = new Vector2(48f, 48f);
                    closeRt.anchoredPosition = new Vector2(-14f, -14f);
                }

                Image img = closeButton.GetComponent<Image>();
                if (img != null)
                {
                    if (img.sprite == null)
                    {
                        img.sprite = (Resources.Load<Sprite>("UI/Buttons/ui_button_danger_9slice") is var spriteRef && spriteRef != null ? spriteRef
                                  : Resources.Load<Sprite>("UI/Buttons/ui_btn_kitchen_danger"));
                    }
                    if (img.sprite != null) img.type = Image.Type.Sliced;
                    else img.enabled = false;
                    img.color = new Color(0.92f, 0.25f, 0.25f, 1f);
                }

                Text txt = closeButton.GetComponentInChildren<Text>();
                if (txt == null)
                {
                    GameObject tObj = new GameObject("Text", typeof(RectTransform), typeof(Text), typeof(Shadow));
                    tObj.transform.SetParent(closeButton.transform, false);
                    RectTransform trt = tObj.GetComponent<RectTransform>();
                    trt.anchorMin = Vector2.zero;
                    trt.anchorMax = Vector2.one;
                    trt.offsetMin = Vector2.zero;
                    trt.offsetMax = Vector2.zero;
                    txt = tObj.GetComponent<Text>();
                    Shadow sh = tObj.GetComponent<Shadow>();
                    sh.effectColor = new Color(0.12f, 0.06f, 0.02f, 0.85f);
                    sh.effectDistance = new Vector2(1.5f, -1.5f);
                }

                UIFontHelper.SetupButton(closeButton, 1.10f, 0.90f);
                if (txt != null)
                {
                    txt.text = "✕";
                    UIFontHelper.ApplyCozyStyle(txt, 22, Color.white, true);
                    txt.alignment = TextAnchor.MiddleCenter;
                    txt.raycastTarget = false;
                }
                closeButton.transform.SetAsLastSibling();
            }

            // 2. Title top-center
            if (titleText != null)
            {
                RectTransform tRt = titleText.rectTransform;
                tRt.anchorMin = new Vector2(0.5f, 1f);
                tRt.anchorMax = new Vector2(0.5f, 1f);
                tRt.pivot = new Vector2(0.5f, 1f);
                tRt.sizeDelta = new Vector2(500f, 40f);
                tRt.anchoredPosition = new Vector2(0f, -36f);
                titleText.alignment = TextAnchor.MiddleCenter;
                UIFontHelper.ApplyCozyStyle(titleText, 22, new Color(1f, 0.90f, 0.40f), true);
            }
        }

        public void Open(ExpansionSO expansion)
        {
            if (expansion == null) return;
            // A también interactúa con el cartel. No reiniciar la confirmación al enviar el botón.
            if (currentExpansion == expansion && (panelRoot != null ? panelRoot : gameObject).activeInHierarchy) return;
            if (ExpansionManager.Instance != null) ExpansionManager.Instance.CashConfirmation.Clear();
            openedFrame = Time.frameCount;
            currentExpansion = expansion;
            visibleExpansion = this;
            if (panelRoot != null) panelRoot.SetActive(true);
            else gameObject.SetActive(true);
            EnsureLayoutIntegrity();

            RefreshUI();
            // El bootstrap asigna el botón después de Awake.
            if (unlockButton != null)
            {
                unlockButton.onClick.RemoveListener(OnUnlockClicked);
                unlockButton.onClick.AddListener(OnUnlockClicked);
                if (unlockButton.interactable) unlockButton.Select();
            }
        }

        private void Update()
        {
            bool open = panelRoot != null ? panelRoot.activeInHierarchy : gameObject.activeInHierarchy;
            if (open && openedFrame != Time.frameCount && EscapeRouter.TryConsume(EscapePriority.Dialog))
            {
                Close();
            }
        }

        public void Close()
        {
            if (ExpansionManager.Instance != null) ExpansionManager.Instance.CashConfirmation.Clear();
            if (panelRoot != null) panelRoot.SetActive(false);
            else gameObject.SetActive(false);

            currentExpansion = null;
            if (visibleExpansion == this) visibleExpansion = null;
        }

        private void RefreshUI()
        {
            if (currentExpansion == null) return;

            if (titleText != null)
            {
                titleText.text = currentExpansion.displayName;
                UIFontHelper.ApplyCozyStyle(titleText, 22, new Color(1f, 0.90f, 0.40f), true);
            }

            int currentLevel = (ProgressionManager.Instance != null) ? ProgressionManager.Instance.CurrentLevel : 1;
            bool levelMet = currentLevel >= currentExpansion.requiredRestaurantLevel;
            int totalStars = RecipeMasteryManager.Instance != null ? RecipeMasteryManager.Instance.GetTotalMasteryStars() : 0;
            bool starsMet = currentExpansion.requiredMasteryStars <= 0 || totalStars >= currentExpansion.requiredMasteryStars;

            int currentCoins = (EconomyManager.Instance != null) ? EconomyManager.Instance.Coins : 0;
            bool coinsMet = currentCoins >= currentExpansion.costGold;
            bool sellable = ExpansionCatalogGate.IsSellable(currentExpansion.expansionID);
            bool alreadyUnlocked = ExpansionManager.Instance != null &&
                ExpansionManager.Instance.IsExpansionUnlocked(currentExpansion.expansionID);
            bool canUnlock = !alreadyUnlocked && sellable && levelMet && coinsMet && starsMet;

            string warning = ExpansionManager.Instance != null ? ExpansionManager.Instance.CashConfirmation.Warning : null;
            string budgetWarning = null;
            if (warning == null && canUnlock)
            {
                int coinsAfter = currentCoins - currentExpansion.costGold;
                int comprometido = Presupuesto.Comprometido;
                if (coinsAfter >= 0 && coinsAfter < comprometido)
                {
                    budgetWarning = $"Después de pagar te quedan {ChileanCurrency.Format(coinsAfter)} y te vienen cuentas por {ChileanCurrency.Format(comprometido)}.";
                }
            }

            if (descriptionText != null)
            {
                descriptionText.text = warning ?? (budgetWarning != null
                    ? $"{currentExpansion.description}\n{budgetWarning}"
                    : currentExpansion.description);
                UIFontHelper.ApplyCozyStyle(descriptionText, 14,
                    (warning != null || budgetWarning != null) ? new Color(1f, 0.84f, 0.35f) : new Color(0.88f, 0.90f, 0.94f), true);
            }

            if (expansionIcon != null)
            {
                if (currentExpansion.icon != null)
                {
                    expansionIcon.sprite = currentExpansion.icon;
                    expansionIcon.gameObject.SetActive(true);
                }
                else
                {
                    expansionIcon.gameObject.SetActive(false);
                }
            }

            if (levelRequirementText != null)
            {
                string statusColor = levelMet ? "#44FF77" : "#FF5555";
                string reqText = $"Nivel requerido: <color={statusColor}>{currentExpansion.requiredRestaurantLevel}</color> (Tu nivel: {currentLevel})";
                if (currentExpansion.requiredMasteryStars > 0)
                {
                    string starColor = starsMet ? "#FFD700" : "#FF5555";
                    reqText += $"\n⭐ Maestría Culinaria: <color={starColor}>{currentExpansion.requiredMasteryStars}★</color> (Tienes {totalStars}★)";
                }
                levelRequirementText.text = reqText;
                UIFontHelper.ApplyCozyStyle(levelRequirementText, 14, Color.white, true);
            }

            if (costText != null)
            {
                string statusColor = coinsMet ? "#FFDD44" : "#FF5555";
                costText.text = $"Costo: <color={statusColor}>{Economy.ChileanCurrency.Format(currentExpansion.costGold)}</color>";
                UIFontHelper.ApplyCozyStyle(costText, 16, new Color(1f, 0.88f, 0.2f), true);
            }

            if (xpRewardText != null)
            {
                xpRewardText.text = $"+{currentExpansion.rewardXP} XP de Villa";
                UIFontHelper.ApplyCozyStyle(xpRewardText, 14, new Color(0.7f, 0.9f, 1f), true);
            }

            if (unlockButton != null)
            {
                // SetupButton fuerza interactable = true: debe ejecutarse ANTES de aplicar el gate.
                UIFontHelper.SetupButton(unlockButton, 1.06f, 0.94f);
                unlockButton.interactable = canUnlock;
            }

            if (unlockButtonText != null)
            {
                if (alreadyUnlocked)
                {
                    unlockButtonText.text = "✓ Ya Desbloqueada";
                }
                else if (!sellable)
                {
                    unlockButtonText.text = "🔒 Próximamente";
                }
                else if (!levelMet)
                {
                    unlockButtonText.text = "🔒 Nivel Insuficiente";
                }
                else if (!starsMet)
                {
                    unlockButtonText.text = "⭐ Maestría Insuficiente";
                }
                else if (!coinsMet)
                {
                    unlockButtonText.text = "🪙 Monedas Insuficientes";
                }
                else
                {
                    unlockButtonText.text = warning != null && ExpansionManager.Instance.CashConfirmation.Blocked ? "Revisar saldo"
                        : warning != null ? "Confirmar compra" : "✨ ¡Desbloquear Zona!";
                }
                UIFontHelper.ApplyCozyStyle(unlockButtonText, 16, Color.white, true);
                unlockButtonText.raycastTarget = false;
            }
        }

        private void OnUnlockClicked()
        {
            if (Time.frameCount == openedFrame) return;
            if (currentExpansion == null) return;
            if (ExpansionManager.Instance == null) return;

            bool success = ExpansionManager.Instance.UnlockExpansion(currentExpansion);
            if (success)
            {
                Close();
            }
            else
            {
                RefreshUI();
            }
        }
    }
}
