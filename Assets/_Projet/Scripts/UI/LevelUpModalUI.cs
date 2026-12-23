using System.Collections.Generic;
using VillaDelChef.ScriptableObjects;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Managers;

namespace VillaDelChef.UI
{
    public class LevelUpModalUI : MonoBehaviour
    {
        public static LevelUpModalUI Instance { get; private set; }

        [Header("UI Root")]
        public GameObject panelRoot;
        public Text levelNumberText;
        public Text rewardText;
        public Text descriptionText;
        public Button claimButton;

        private int pendingLevel;

        // En 02_Restaurant el propio objeto con este componente empieza inactivo.
        public static void Install(QuestHUDTrackerUI tracker)
        {
            var view = Object.FindAnyObjectByType<LevelUpModalUI>(FindObjectsInactive.Include);
            if (view == null || view.gameObject.scene != tracker.gameObject.scene) return;
            view.transform.SetParent(tracker.transform, false);
            if (!view.gameObject.activeSelf) view.gameObject.SetActive(true);
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            if (panelRoot == null) panelRoot = gameObject;
            ConfigureLayout();
            GameEvents.OnLevelUp += HandleLevelUp;
            Close();
        }

        private void OnDestroy()
        {
            GameEvents.OnLevelUp -= HandleLevelUp;
            if (Instance == this) Instance = null;
        }

        private static void Place(RectTransform rect, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void Label(Text label, int size, float y, float height)
        {
            if (label == null) return;
            Place(label.rectTransform, y, 396f, height);
            UIFontHelper.ApplyCozyStyle(label, size, new Color(0.20f, 0.12f, 0.08f), false);
            label.alignment = TextAnchor.MiddleCenter;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 14;
            label.resizeTextMaxSize = size;
        }

        public void ConfigureLayout()
        {
            if (panelRoot == null) panelRoot = gameObject;
            var rect = (RectTransform)panelRoot.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.sizeDelta = new Vector2(440f, 226f);
            var canvas = panelRoot.GetComponent<Canvas>();
            if (canvas == null) canvas = panelRoot.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 852;
            if (panelRoot.GetComponent<GraphicRaycaster>() == null) panelRoot.AddComponent<GraphicRaycaster>();
            var bg = panelRoot.GetComponent<Image>();
            if (bg != null)
            {
                bg.sprite = Resources.Load<Sprite>("UI/Panels/ui_parchment_9slice");
                bg.enabled = bg.sprite != null;
                bg.type = Image.Type.Sliced;
                bg.color = Color.white;
                // La superficie del panel sí bloquea el toque mientras está visible: un clic
                // sobre el pergamino no debe atravesarlo hacia la cocina o el HUD de atrás.
                // El panel se mantiene inactivo por defecto (AGENTS §4.6.1), así que no deja
                // bloqueadores fantasma cuando no se está usando.
                bg.raycastTarget = true;
            }
            Label(levelNumberText, 26, 12, 32);
            Label(rewardText, 18, 44, 26);
            Label(descriptionText, 17, 70, 88);
            if (claimButton != null)
            {
                Place((RectTransform)claimButton.transform, 162, 168, 48);
                var face = claimButton.GetComponent<Image>();
                if (face != null)
                {
                    face.sprite = Resources.Load<Sprite>("UI/Buttons/ui_button_success_9slice");
                    face.enabled = face.sprite != null;
                    face.type = Image.Type.Sliced;
                    claimButton.targetGraphic = face;
                }
                var label = claimButton.GetComponentInChildren<Text>(true);
                if (label != null)
                {
                    label.text = "Cerrar ×";
                    UIFontHelper.ApplyCozyStyle(label, 18, Color.white);
                    if (face == null || !face.enabled) claimButton.targetGraphic = label;
                }
                UIFontHelper.SetupButton(claimButton);
                claimButton.onClick.RemoveListener(Close);
                claimButton.onClick.AddListener(Close);
                claimButton.transform.SetAsLastSibling();
            }
            PositionPanel();
        }

        private void PositionPanel()
        {
            var rect = (RectTransform)panelRoot.transform;
            var tracker = QuestHUDTrackerUI.Instance;
            var toast = tracker != null ? tracker.rewardToastPanel : null;
            rect.anchoredPosition = toast != null
                ? toast.anchoredPosition - Vector2.up * (toast.rect.height + 8f)
                : new Vector2(-16f, -98f);
            if (rect.parent is RectTransform parent && parent.rect.width > 32f)
                rect.localScale = Vector3.one * Mathf.Min(1f, (parent.rect.width - 32f) / rect.rect.width);
        }

        public static string Describe(int level, IEnumerable<RecipeSO> recipes, System.Func<string, bool> unlocked)
        {
            var current = new List<string>();
            var next = new List<string>();
            if (recipes != null)
            {
                foreach (var recipe in recipes)
                {
                    if (recipe == null || recipe.hiddenInV1 || recipe.discoveryMode != RecipeDiscoveryMode.Automatico ||
                        string.IsNullOrWhiteSpace(recipe.recipeName)) continue;
                    bool known = unlocked != null && unlocked(recipe.recipeID);
                    if (recipe.unlockLevel == level && known) current.Add(recipe.recipeName);
                    if (recipe.unlockLevel == level + 1 && !known) next.Add(recipe.recipeName);
                }
            }
            string now = current.Count > 0 ? Summary(current) : "bonificación de nivel";
            string soon = next.Count > 0 ? Summary(next) : ChileanCurrency.Format((level + 1) * 5000) + " de bonificación";
            return $"Desbloqueaste: {now}\nEn nivel {level + 1}: {soon}";
        }

        private static string Summary(List<string> names)
        {
            return names.Count == 1 ? names[0] : $"{names[0]} y {names.Count - 1} más";
        }

        public void HandleLevelUp(int newLevel)
        {
            if (panelRoot == null) panelRoot = gameObject;
            int coins = newLevel * 5000;
            if (EconomyManager.Instance != null) EconomyManager.Instance.AddCoins(coins, CoinSource.Recompensa);
            // AudioManager ya escucha OnLevelUp. RecipeManager puede recibirlo después de esta vista.
            pendingLevel = newLevel;
            if (levelNumberText != null) levelNumberText.text = $"¡NIVEL {newLevel}!";
            if (rewardText != null) rewardText.text = $"+{ChileanCurrency.Format(coins)} de bonificación";
            panelRoot.SetActive(true);
            panelRoot.transform.SetAsLastSibling();
            if (claimButton != null) claimButton.transform.SetAsLastSibling();
        }

        private void LateUpdate()
        {
            if (!panelRoot.activeInHierarchy) return;
            PositionPanel();
            ApplyPendingDescription();
            if (EscapeRouter.TryConsume(EscapePriority.Dialog) ||
                (Input.GetMouseButtonDown(0) && !RectTransformUtility.RectangleContainsScreenPoint(
                    (RectTransform)panelRoot.transform, Input.mousePosition))) Close();
        }

        /// <summary>
        /// Rellena "Desbloqueaste: … / En nivel N+1: …" cuando RecipeManager ya procesó
        /// OnLevelUp (por eso se difiere a LateUpdate). Público para probarlo en EditMode.
        /// </summary>
        public void ApplyPendingDescription()
        {
            if (pendingLevel <= 0 || descriptionText == null) return;
            var manager = RecipeManager.Instance;
            descriptionText.text = manager != null
                ? Describe(pendingLevel, manager.allRecipes, manager.IsRecipeUnlocked)
                : Describe(pendingLevel, null, null);
            pendingLevel = 0;
        }

        public void Close()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
        }
    }
}
