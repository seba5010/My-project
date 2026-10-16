using UnityEngine;
using UnityEngine.UI;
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

        private void Awake()
        {
            EnsureLayoutIntegrity();

            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(Close);
                closeButton.onClick.AddListener(Close);
            }

            if (unlockButton != null)
            {
                unlockButton.onClick.RemoveListener(OnUnlockClicked);
                unlockButton.onClick.AddListener(OnUnlockClicked);
            }
        }

        public void EnsureLayoutIntegrity()
        {
            Transform root = panelRoot != null ? panelRoot.transform : transform;

            // 1. Close Button top-right anchor
            if (closeButton == null)
            {
                closeButton = root.Find("CloseBtn")?.GetComponent<Button>();
            }

            if (closeButton == null)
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
                    closeRt.sizeDelta = new Vector2(46f, 46f);
                    closeRt.anchoredPosition = new Vector2(-14f, -14f);
                }

                Image img = closeButton.GetComponent<Image>();
                if (img != null)
                {
                    if (img.sprite == null)
                    {
                        img.sprite = Resources.Load<Sprite>("UI/Buttons/ui_button_danger_9slice")
                                  ?? Resources.Load<Sprite>("UI/Buttons/ui_btn_kitchen_danger");
                    }
                    if (img.sprite != null) img.type = Image.Type.Sliced;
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

                if (txt != null)
                {
                    txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
                    txt.text = "X";
                    txt.fontSize = 22;
                    txt.fontStyle = FontStyle.Bold;
                    txt.color = Color.white;
                    txt.alignment = TextAnchor.MiddleCenter;
                    txt.raycastTarget = false;
                }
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
            }
        }

        public void Open(ExpansionSO expansion)
        {
            if (expansion == null) return;
            EnsureLayoutIntegrity();
            currentExpansion = expansion;

            if (panelRoot != null) panelRoot.SetActive(true);
            else gameObject.SetActive(true);

            RefreshUI();
        }

        public void Close()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            else gameObject.SetActive(false);

            currentExpansion = null;
        }

        private void RefreshUI()
        {
            if (currentExpansion == null) return;

            if (titleText != null)
            {
                titleText.text = currentExpansion.displayName;
            }

            if (descriptionText != null)
            {
                descriptionText.text = currentExpansion.description;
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

            int currentLevel = (ProgressionManager.Instance != null) ? ProgressionManager.Instance.CurrentLevel : 1;
            bool levelMet = currentLevel >= currentExpansion.requiredRestaurantLevel;
            int totalStars = RecipeMasteryManager.Instance != null ? RecipeMasteryManager.Instance.GetTotalMasteryStars() : 0;
            bool starsMet = currentExpansion.requiredMasteryStars <= 0 || totalStars >= currentExpansion.requiredMasteryStars;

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
            }

            int currentCoins = (EconomyManager.Instance != null) ? EconomyManager.Instance.Coins : 0;
            bool coinsMet = currentCoins >= currentExpansion.costGold;
            if (costText != null)
            {
                string statusColor = coinsMet ? "#FFDD44" : "#FF5555";
                costText.text = $"Costo: <color={statusColor}>{Economy.ChileanCurrency.Format(currentExpansion.costGold)}</color>";
            }

            if (xpRewardText != null)
            {
                xpRewardText.text = $"+{currentExpansion.rewardXP} XP de Villa";
            }

            bool canUnlock = levelMet && coinsMet && starsMet;
            if (unlockButton != null)
            {
                unlockButton.interactable = canUnlock;
            }

            if (unlockButtonText != null)
            {
                if (!levelMet)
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
                    unlockButtonText.text = "✨ ¡Desbloquear Zona!";
                }
            }
        }

        private void OnUnlockClicked()
        {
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
