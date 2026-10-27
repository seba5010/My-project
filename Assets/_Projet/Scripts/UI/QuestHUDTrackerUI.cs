using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Widget de Seguimiento Activo de Misiones en el HUD.
    /// Muestra en tiempo real la misión activa, su objetivo y barra de progreso.
    /// Permite al jugador monitorear sus objetivos sin tener que abrir el menú cada vez.
    /// </summary>
    public class QuestHUDTrackerUI : MonoBehaviour
    {
        public static QuestHUDTrackerUI Instance { get; private set; }

        [Header("UI References")]
        public RectTransform trackerCard;
        public Text headerText;
        public Text titleText;
        public Text progressText;
        public Slider progressBar;
        public Image progressFill;
        public Button cardButton;

        private float topOffset = 98f;

        public bool IsVisible => trackerCard != null && trackerCard.gameObject.activeSelf;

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

            EnsureLayout();
        }

        private void Start()
        {
            GameEvents.OnQuestProgressMade += HandleQuestProgress;
            GameEvents.OnQuestCompleted += HandleQuestCompleted;
            GameEvents.OnQuestReadyToClaim += HandleQuestReadyToClaim;
            GameEvents.OnMerchantMissionStarted += HandleMissionStarted;

            RefreshDisplay();
        }

        private void OnDestroy()
        {
            GameEvents.OnQuestProgressMade -= HandleQuestProgress;
            GameEvents.OnQuestCompleted -= HandleQuestCompleted;
            GameEvents.OnQuestReadyToClaim -= HandleQuestReadyToClaim;
            GameEvents.OnMerchantMissionStarted -= HandleMissionStarted;

            if (Instance == this) Instance = null;
        }

        public static QuestHUDTrackerUI EnsureInstalled(HUDController hud = null)
        {
            if (Instance != null) return Instance;

            var existing = UnityEngine.Object.FindAnyObjectByType<QuestHUDTrackerUI>(FindObjectsInactive.Include);
            if (existing != null)
            {
                Instance = existing;
                existing.EnsureLayout();
                return existing;
            }

            Transform parent = hud != null ? hud.transform : null;
            if (parent == null)
            {
                Canvas mainCanvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
                if (mainCanvas != null) parent = mainCanvas.transform;
            }

            GameObject go = new GameObject("QuestHUDTrackerUI", typeof(RectTransform));
            if (parent != null) go.transform.SetParent(parent, false);

            var comp = go.AddComponent<QuestHUDTrackerUI>();
            Instance = comp;
            comp.EnsureLayout();
            return comp;
        }

        public void EnsureLayout()
        {
            // El componente se instala como hijo del HUD o Canvas. Su propio RectTransform
            // debe cubrir la pantalla completa para que la tarjeta se ancle a la
            // esquina superior izquierda y no quede centrada.
            RectTransform rootRect = transform as RectTransform;
            if (rootRect != null)
            {
                rootRect.anchorMin = Vector2.zero;
                rootRect.anchorMax = Vector2.one;
                rootRect.offsetMin = Vector2.zero;
                rootRect.offsetMax = Vector2.zero;
            }

            if (trackerCard != null) return;

            var cardGO = new GameObject("TrackerCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            cardGO.transform.SetParent(transform, false);
            trackerCard = (RectTransform)cardGO.transform;
            trackerCard.anchorMin = new Vector2(0f, 1f);
            trackerCard.anchorMax = new Vector2(0f, 1f);
            trackerCard.pivot = new Vector2(0f, 1f);
            trackerCard.sizeDelta = new Vector2(280, 112);
            trackerCard.anchoredPosition = new Vector2(16, -this.topOffset);
            trackerCard.gameObject.SetActive(false);

            var bg = cardGO.GetComponent<Image>();
            bg.sprite = Resources.Load<Sprite>("UI/Panels/ui_parchment_9slice")
                     ?? Resources.Load<Sprite>("VillaDelChef/UIEnhancement/Panels/panel_parchment_9slice");
            if (bg.sprite != null) bg.type = Image.Type.Sliced;
            bg.color = new Color(0.98f, 0.96f, 0.92f, 0.96f);
            bg.raycastTarget = true;

            cardButton = cardGO.GetComponent<Button>();
            cardButton.targetGraphic = bg;
            cardButton.onClick.AddListener(OnCardClicked);
            UIFontHelper.SetupButton(cardButton, 1.02f, 0.98f);

            // Borde ornamental de madera con 18px de marco perimetral
            var borderGO = new GameObject("WoodBorder", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            borderGO.transform.SetParent(trackerCard, false);
            var bRt = (RectTransform)borderGO.transform;
            bRt.anchorMin = Vector2.zero;
            bRt.anchorMax = Vector2.one;
            bRt.offsetMin = new Vector2(-2, -2);
            bRt.offsetMax = new Vector2(2, 2);
            var bImg = borderGO.GetComponent<Image>();
            bImg.sprite = Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice")
                       ?? Resources.Load<Sprite>("VillaDelChef/UIEnhancement/Panels/frame_wood_9slice");
            if (bImg.sprite != null) bImg.type = Image.Type.Sliced;
            bImg.color = new Color(0.60f, 0.42f, 0.28f, 0.90f);
            bImg.raycastTarget = false;
            borderGO.transform.SetAsFirstSibling();

            // Icono de Pergamino a la izquierda
            var iconGO = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            iconGO.transform.SetParent(trackerCard, false);
            var iconRt = (RectTransform)iconGO.transform;
            iconRt.anchorMin = new Vector2(0, 0.5f);
            iconRt.anchorMax = new Vector2(0, 0.5f);
            iconRt.pivot = new Vector2(0.5f, 0.5f);
            iconRt.sizeDelta = new Vector2(28, 28);
            iconRt.anchoredPosition = new Vector2(24, 0);
            var iconText = iconGO.GetComponent<Text>();
            iconText.text = "📜";
            iconText.fontSize = 20;
            iconText.alignment = TextAnchor.MiddleCenter;
            iconText.raycastTarget = false;

            // Header "MISIÓN ACTIVA" / "¡RECOMPENSA LISTA!"
            var headGO = new GameObject("Header", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text), typeof(Shadow));
            headGO.transform.SetParent(trackerCard, false);
            var headRt = (RectTransform)headGO.transform;
            headRt.anchorMin = new Vector2(0, 1);
            headRt.anchorMax = new Vector2(1, 1);
            headRt.pivot = new Vector2(0, 1);
            headRt.offsetMin = new Vector2(44, -26);
            headRt.offsetMax = new Vector2(-12, -8);
            headerText = headGO.GetComponent<Text>();
            headerText.text = "MISIÓN ACTIVA";
            UIFontHelper.ApplyCozyStyle(headerText, 12, new Color(0.78f, 0.48f, 0.10f), true);
            headerText.alignment = TextAnchor.MiddleLeft;
            headerText.raycastTarget = false;

            // Título de la Misión
            var titleGO = new GameObject("Title", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            titleGO.transform.SetParent(trackerCard, false);
            var titleRt = (RectTransform)titleGO.transform;
            titleRt.anchorMin = new Vector2(0, 1);
            titleRt.anchorMax = new Vector2(1, 1);
            titleRt.pivot = new Vector2(0, 1);
            titleRt.offsetMin = new Vector2(44, -50);
            titleRt.offsetMax = new Vector2(-12, -28);
            titleText = titleGO.GetComponent<Text>();
            UIFontHelper.ApplyCozyStyle(titleText, 15, new Color(0.18f, 0.12f, 0.08f), false);
            UIFontHelper.ApplyShadow(titleText, new Color(0.95f, 0.90f, 0.82f, 0.80f), new Vector2(1f, -1f));
            titleText.alignment = TextAnchor.MiddleLeft;
            titleText.raycastTarget = false;

            // Objetivo y progreso
            var progGO = new GameObject("ProgressText", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            progGO.transform.SetParent(trackerCard, false);
            var progRt = (RectTransform)progGO.transform;
            progRt.anchorMin = new Vector2(0, 1);
            progRt.anchorMax = new Vector2(1, 1);
            progRt.pivot = new Vector2(0, 1);
            progRt.offsetMin = new Vector2(44, -72);
            progRt.offsetMax = new Vector2(-12, -52);
            progressText = progGO.GetComponent<Text>();
            UIFontHelper.ApplyCozyStyle(progressText, 12, new Color(0.30f, 0.22f, 0.16f), false);
            progressText.alignment = TextAnchor.MiddleLeft;
            progressText.raycastTarget = false;

            // Barra de progreso elegante (14 px de altura, con separación de bordes)
            var sliderGO = new GameObject("ProgressBar", typeof(RectTransform), typeof(Slider));
            sliderGO.transform.SetParent(trackerCard, false);
            var sRt = (RectTransform)sliderGO.transform;
            sRt.anchorMin = new Vector2(0, 0);
            sRt.anchorMax = new Vector2(1, 0);
            sRt.pivot = new Vector2(0, 0);
            sRt.offsetMin = new Vector2(44, 12);
            sRt.offsetMax = new Vector2(-12, 26);

            progressBar = sliderGO.GetComponent<Slider>();
            progressBar.interactable = false;
            progressBar.transition = Selectable.Transition.None;

            var bgBarGO = new GameObject("Bg", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            bgBarGO.transform.SetParent(sliderGO.transform, false);
            var bgRt = (RectTransform)bgBarGO.transform;
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = bgRt.offsetMax = Vector2.zero;
            var bImg2 = bgBarGO.GetComponent<Image>();
            bImg2.color = new Color(0.82f, 0.78f, 0.72f);
            bImg2.raycastTarget = false;

            var fillArea = new GameObject("FillArea", typeof(RectTransform));
            fillArea.transform.SetParent(sliderGO.transform, false);
            var faRt = (RectTransform)fillArea.transform;
            faRt.anchorMin = Vector2.zero;
            faRt.anchorMax = Vector2.one;
            faRt.offsetMin = faRt.offsetMax = Vector2.zero;

            var fillGO = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            fillGO.transform.SetParent(fillArea.transform, false);
            var fRt = (RectTransform)fillGO.transform;
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.offsetMin = fRt.offsetMax = Vector2.zero;
            progressFill = fillGO.GetComponent<Image>();
            progressFill.color = new Color(0.22f, 0.68f, 0.32f);
            progressFill.raycastTarget = false;

            progressBar.fillRect = fRt;
            progressBar.minValue = 0f;
            progressBar.maxValue = 1f;

            ApplyResponsiveLayout(topOffset);
        }

        /// <summary>
        /// Coloca la tarjeta debajo de la barra superior. El offset se expresa
        /// en unidades del canvas del HUD.
        /// </summary>
        public void ApplyResponsiveLayout(float topOffset)
        {
            this.topOffset = Mathf.Max(0f, topOffset);

            RectTransform rootRect = transform as RectTransform;
            if (rootRect != null)
            {
                rootRect.anchorMin = Vector2.zero;
                rootRect.anchorMax = Vector2.one;
                rootRect.offsetMin = Vector2.zero;
                rootRect.offsetMax = Vector2.zero;
            }

            if (trackerCard == null) return;

            trackerCard.anchorMin = trackerCard.anchorMax = new Vector2(0f, 1f);
            trackerCard.pivot = new Vector2(0f, 1f);

            float availableWidth = rootRect != null ? rootRect.rect.width : 0f;
            float cardWidth = availableWidth > 0f
                ? Mathf.Min(280f, Mathf.Max(200f, availableWidth - 32f))
                : 280f;
            trackerCard.sizeDelta = new Vector2(cardWidth, 112f);
            trackerCard.anchoredPosition = new Vector2(16f, -this.topOffset);
        }

        public void RefreshDisplay()
        {
            EnsureLayout();

            if (QuestManager.Instance == null)
            {
                SetTrackerVisible(false);
                return;
            }

            ActiveQuest primaryQuest = GetPrimaryActiveQuest();
            if (primaryQuest == null || primaryQuest.questData == null)
            {
                SetTrackerVisible(false);
                return;
            }

            SetTrackerVisible(true);

            var qData = primaryQuest.questData;
            if (titleText != null)
            {
                titleText.text = string.IsNullOrEmpty(qData.title) ? "Misión en curso" : qData.title;
            }

            int current = primaryQuest.currentProgress;
            int required = Mathf.Max(1, qData.requiredAmount);
            float ratio = Mathf.Clamp01((float)current / required);
            bool readyToClaim = QuestManager.Instance != null && QuestManager.Instance.IsReadyToClaim(primaryQuest);

            if (headerText != null)
            {
                string context = primaryQuest.isPartOfArc
                    ? "MISIÓN DE HISTORIA"
                    : (!string.IsNullOrEmpty(primaryQuest.merchantID) ? "ENCARGO" : "MISIÓN ACTIVA");
                headerText.text = readyToClaim ? "¡RECOMPENSA LISTA!" : context;
                headerText.color = readyToClaim
                    ? new Color(0.85f, 0.55f, 0.08f)
                    : new Color(0.78f, 0.48f, 0.10f);
            }

            if (progressText != null)
            {
                if (readyToClaim)
                {
                    progressText.text = "¡Objetivo cumplido! Abre MISIONES para reclamar.";
                }
                else
                {
                    string description = string.IsNullOrEmpty(qData.description)
                        ? "Completa el objetivo"
                        : qData.description;
                    string target = ResolveTargetLabel(qData);
                    if (!string.IsNullOrEmpty(target) && description.IndexOf(target) < 0)
                        description += " · " + target;
                    progressText.text = $"{description}  <b><color=#1B5E20>({current}/{required})</color></b>";
                }
            }

            if (progressBar != null)
            {
                progressBar.value = ratio;
            }

            if (progressFill != null)
            {
                progressFill.color = (readyToClaim || ratio >= 1f)
                    ? new Color(0.96f, 0.74f, 0.18f) // Dorado completo
                    : new Color(0.22f, 0.68f, 0.32f); // Verde progreso
            }
        }

        private void SetTrackerVisible(bool visible)
        {
            if (trackerCard == null) return;
            bool changed = trackerCard.gameObject.activeSelf != visible;
            trackerCard.gameObject.SetActive(visible);
            if (changed) HUDController.Instance?.RefreshResponsiveLayout();
        }

        private static string ResolveTargetLabel(QuestSO quest)
        {
            if (quest == null || string.IsNullOrEmpty(quest.targetID)) return "";

            switch (quest.questType)
            {
                case QuestType.CookDishes:
                case QuestType.ServeCustomers:
                case QuestType.MasterRecipe:
                case QuestType.ReachRecipeStars:
                    RecipeSO recipe = Resources.Load<RecipeSO>("Recipes/" + quest.targetID);
                    return recipe != null ? recipe.recipeName : "";

                case QuestType.HarvestCrops:
                case QuestType.CollectIngredients:
                    IngredientSO ingredient = Resources.Load<IngredientSO>("Ingredients/" + quest.targetID);
                    return ingredient != null ? ingredient.ingredientName : "";

                default:
                    return "";
            }
        }

        private ActiveQuest GetPrimaryActiveQuest()
        {
            if (QuestManager.Instance == null || QuestManager.Instance.activeQuests == null) return null;

            // Prioridad absoluta: una recompensa pendiente de cobro.
            foreach (var q in QuestManager.Instance.activeQuests)
            {
                if (QuestManager.Instance.IsReadyToClaim(q)) return q;
            }

            // Luego, misiones de arco aceptadas y en curso
            foreach (var q in QuestManager.Instance.activeQuests)
            {
                if (q != null && !q.isCompleted && q.isPartOfArc && q.isAccepted)
                {
                    return q;
                }
            }

            // O cualquier misión activa no completada
            foreach (var q in QuestManager.Instance.activeQuests)
            {
                if (q != null && !q.isCompleted)
                {
                    return q;
                }
            }

            return null;
        }

        private void HandleQuestProgress(QuestType type, string target, int amount)
        {
            RefreshDisplay();
        }

        private void HandleQuestCompleted(QuestSO quest)
        {
            RefreshDisplay();
        }

        private void HandleQuestReadyToClaim(QuestSO quest)
        {
            RefreshDisplay();
        }

        private void HandleMissionStarted(string merchantID, string missionID)
        {
            RefreshDisplay();
        }

        private void OnCardClicked()
        {
            if (PhoneUIController.Instance != null)
            {
                PhoneUIController.Instance.OpenToView(PhoneUIController.View.Misiones);
                return;
            }

            if (QuestUI.Instance != null)
            {
                QuestUI.Instance.Toggle();
            }
        }
    }
}
