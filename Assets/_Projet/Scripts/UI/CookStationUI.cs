using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Cooking;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    public class CookStationUI : MonoBehaviour
    {
        private static CookStationUI _instance;
        public static CookStationUI Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = Object.FindAnyObjectByType<CookStationUI>(FindObjectsInactive.Include);
                }
                return _instance;
            }
            private set => _instance = value;
        }

        [Header("UI Root")]
        public GameObject panelRoot;
        public Text stationTitleText;
        public Transform recipeListContainer;
        public GameObject recipeCardPrefab;
        public Button closeButton;

        private CookingStation targetStation;

        private void Awake()
        {
            if (_instance == null)
            {
                _instance = this;
            }
            else if (_instance != this)
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            EnsureLayoutIntegrity();

            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(Close);
                closeButton.onClick.AddListener(Close);
            }

            if (panelRoot != null)
            {
                var img = panelRoot.GetComponent<Image>();
                if (img != null && (img.sprite == null || img.sprite.name == "Background"))
                {
                    Sprite menuSp = Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice");
                    if (menuSp != null)
                    {
                        img.sprite = menuSp;
                        img.type = Image.Type.Sliced;
                        img.color = Color.white;
                    }
                }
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
            if (stationTitleText != null)
            {
                RectTransform tRt = stationTitleText.rectTransform;
                tRt.anchorMin = new Vector2(0.5f, 1f);
                tRt.anchorMax = new Vector2(0.5f, 1f);
                tRt.pivot = new Vector2(0.5f, 1f);
                tRt.sizeDelta = new Vector2(500f, 44f);
                tRt.anchoredPosition = new Vector2(0f, -36f);
                stationTitleText.alignment = TextAnchor.MiddleCenter;
            }
        }

        public void OpenForStation(CookingStation station)
        {
            if (station == null || station.currentState != StationState.Idle) return;

            EnsureLayoutIntegrity();

            targetStation = station;
            if (stationTitleText != null)
            {
                stationTitleText.text = station.stationData != null ? station.stationData.stationName : station.stationType.ToString();
            }

            gameObject.SetActive(true);
            if (panelRoot != null) panelRoot.SetActive(true);
            PopulateRecipes();
        }

        public void Close()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            else gameObject.SetActive(false);
            targetStation = null;
        }

        private void PopulateRecipes()
        {
            if (recipeListContainer == null || targetStation == null || RecipeManager.Instance == null) return;

            // Clear old items
            foreach (Transform child in recipeListContainer)
            {
                Destroy(child.gameObject);
            }

            List<RecipeSO> recipes = RecipeManager.Instance.GetRecipesForStation(targetStation.stationType);

            foreach (var recipe in recipes)
            {
                CreateRecipeCard(recipe);
            }
        }

        private void CreateRecipeCard(RecipeSO recipe)
        {
            if (recipe == null) return;

            GameObject card = new GameObject($"Card_{recipe.recipeName}");
            card.transform.SetParent(recipeListContainer, false);

            RectTransform rt = card.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(660, 120);

            Image bg = card.AddComponent<Image>();
            bg.color = new Color(0.16f, 0.18f, 0.24f, 0.95f);

            // Visual Culinary Phases: Prep ➔ Finished Dish
            GameObject iconGO = new GameObject("Icon");
            iconGO.transform.SetParent(card.transform, false);
            RectTransform iconRT = iconGO.AddComponent<RectTransform>();
            Image iconImg = iconGO.AddComponent<Image>();
            if (recipe.icon != null) iconImg.sprite = recipe.icon;
            iconGO.AddComponent<FoodUIBounce>();

            if (recipe.cookingPhaseSprite != null && recipe.cookingPhaseSprite != recipe.icon)
            {
                // Prep phase miniature
                GameObject prepGO = new GameObject("PrepPhaseIcon");
                prepGO.transform.SetParent(card.transform, false);
                RectTransform prepRT = prepGO.AddComponent<RectTransform>();
                prepRT.sizeDelta = new Vector2(38, 38);
                prepRT.anchoredPosition = new Vector2(-295f, 6f);
                Image prepImg = prepGO.AddComponent<Image>();
                prepImg.sprite = recipe.cookingPhaseSprite;
                prepGO.AddComponent<FoodUIBounce>();

                // Flow arrow
                GameObject arrowGO = new GameObject("PhaseArrow");
                arrowGO.transform.SetParent(card.transform, false);
                RectTransform arrowRT = arrowGO.AddComponent<RectTransform>();
                arrowRT.sizeDelta = new Vector2(20, 20);
                arrowRT.anchoredPosition = new Vector2(-262f, 6f);
                Text arrowText = arrowGO.AddComponent<Text>();
                arrowText.text = "➔";
                arrowText.fontSize = 16;
                arrowText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                arrowText.alignment = TextAnchor.MiddleCenter;
                arrowText.color = new Color(1f, 0.85f, 0.4f);

                // Finished Dish icon
                iconRT.sizeDelta = new Vector2(46, 46);
                iconRT.anchoredPosition = new Vector2(-225f, 6f);

                // Subtitle: "Fases Culinarias"
                GameObject phaseLabelGO = new GameObject("PhaseLabel");
                phaseLabelGO.transform.SetParent(card.transform, false);
                RectTransform plRT = phaseLabelGO.AddComponent<RectTransform>();
                plRT.sizeDelta = new Vector2(130, 18);
                plRT.anchoredPosition = new Vector2(-260f, -32f);
                Text plText = phaseLabelGO.AddComponent<Text>();
                plText.text = "<color=#FFD700>Prep ➔ Servido</color>";
                plText.fontSize = 11;
                plText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                plText.alignment = TextAnchor.MiddleCenter;
                plText.supportRichText = true;
            }
            else
            {
                iconRT.sizeDelta = new Vector2(60, 60);
                iconRT.anchoredPosition = new Vector2(-260f, 0f);
            }

            // Name & Time & Profit & Mastery Stars
            int stars = RecipeMasteryManager.Instance != null ? RecipeMasteryManager.Instance.GetStars(recipe.recipeID) : 0;
            int servings = RecipeMasteryManager.Instance != null ? RecipeMasteryManager.Instance.GetServings(recipe.recipeID) : 0;
            int nextThreshold = RecipeMasteryManager.GetRequiredServingsForNextStar(stars);
            string starString = new string('★', stars) + new string('☆', 5 - stars);

            float effectiveCookTime = recipe.cookTimeSeconds;
            if (RecipeMasteryManager.Instance != null && stars >= 2)
            {
                effectiveCookTime = Mathf.Max(1f, effectiveCookTime * RecipeMasteryManager.Instance.GetCookTimeMultiplier(recipe.recipeID));
            }

            GameObject nameGO = new GameObject("NameText");
            nameGO.transform.SetParent(card.transform, false);
            RectTransform nameRT = nameGO.AddComponent<RectTransform>();
            nameRT.sizeDelta = new Vector2(350, 24);
            nameRT.anchoredPosition = new Vector2(-25f, 34f);
            Text nameText = nameGO.AddComponent<Text>();
            nameText.text = $"<b>{recipe.recipeName}</b>  <color=#FFD700>{starString}</color>  <color=#88CCFF>({effectiveCookTime:0.#}s)</color>  <color=#FFD700>+{recipe.sellPrice} Oro</color>";
            nameText.fontSize = 16;
            nameText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            nameText.alignment = TextAnchor.MiddleLeft;
            nameText.color = Color.white;
            nameText.supportRichText = true;

            // Mastery Info Line
            GameObject masteryGO = new GameObject("MasteryText");
            masteryGO.transform.SetParent(card.transform, false);
            RectTransform masteryRT = masteryGO.AddComponent<RectTransform>();
            masteryRT.sizeDelta = new Vector2(350, 18);
            masteryRT.anchoredPosition = new Vector2(-25f, 13f);
            Text masteryText = masteryGO.AddComponent<Text>();
            string rankLabel = RecipeMasteryManager.GetRankTitle(stars);
            string servingsText = stars >= 5 ? "40+ (Máximo)" : $"{servings}/{nextThreshold}";
            masteryText.text = $"<color=#FFD700>Dominio {stars}★</color> ({servingsText}) • <color=#FFEE88>{rankLabel}</color>";
            masteryText.fontSize = 11;
            masteryText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            masteryText.alignment = TextAnchor.MiddleLeft;
            masteryText.supportRichText = true;

            // Ingredients requirements breakdown
            bool hasAll = true;
            IngredientSO firstMissingIng = null;

            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            if (recipe.requiredIngredients != null)
            {
                foreach (var req in recipe.requiredIngredients)
                {
                    if (req.ingredient == null) continue;
                    int count = InventoryManager.Instance != null ? InventoryManager.Instance.GetItemCount(req.ingredient.ingredientID) : 0;
                    bool ok = count >= req.amount;
                    if (!ok)
                    {
                        hasAll = false;
                        if (firstMissingIng == null) firstMissingIng = req.ingredient;
                    }

                    string colorHex = ok ? "#55FF55" : "#FF6666";
                    string statusPrefix = ok ? "✓ " : "✗ ";
                    string stageTag = "";
                    switch (req.ingredient.preparationStage)
                    {
                        case PreparationStage.PeladoCortado: stageTag = " [Picado]"; break;
                        case PreparationStage.MolidoProcesado: stageTag = " [Molido]"; break;
                        case PreparationStage.CozinadoFinal: stageTag = " [Prep]"; break;
                    }
                    sb.Append($"<color={colorHex}>{statusPrefix}{req.ingredient.ingredientName}{stageTag} ({count}/{req.amount})</color>  ");
                }
            }

            GameObject reqGO = new GameObject("ReqText");
            reqGO.transform.SetParent(card.transform, false);
            RectTransform reqRT = reqGO.AddComponent<RectTransform>();
            reqRT.sizeDelta = new Vector2(350, 42);
            reqRT.anchoredPosition = new Vector2(-25f, -14f);
            Text reqText = reqGO.AddComponent<Text>();
            reqText.text = sb.ToString();
            reqText.fontSize = 12;
            reqText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            reqText.alignment = TextAnchor.MiddleLeft;
            reqText.supportRichText = true;

            // Action Button: Either "COCINAR" or "COMPRAR INGREDIENTE"
            GameObject btnGO = new GameObject("ActionButton");
            btnGO.transform.SetParent(card.transform, false);
            RectTransform btnRT = btnGO.AddComponent<RectTransform>();
            btnRT.sizeDelta = new Vector2(140, 48);
            btnRT.anchoredPosition = new Vector2(240f, 0f);

            Image btnImg = btnGO.AddComponent<Image>();
            btnImg.color = hasAll ? new Color(0.2f, 0.72f, 0.35f) : new Color(0.9f, 0.55f, 0.2f);

            Button btn = btnGO.AddComponent<Button>();

            GameObject btnTextGO = new GameObject("Text");
            btnTextGO.transform.SetParent(btnGO.transform, false);
            RectTransform btRT = btnTextGO.AddComponent<RectTransform>();
            btRT.anchorMin = Vector2.zero;
            btRT.anchorMax = Vector2.one;
            btRT.offsetMin = Vector2.zero;
            btRT.offsetMax = Vector2.zero;
            Text btnText = btnTextGO.AddComponent<Text>();
            btnText.fontSize = 15;
            btnText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            btnText.alignment = TextAnchor.MiddleCenter;
            btnText.color = Color.white;

            if (hasAll)
            {
                btnText.text = "🍳 COCINAR";
                btn.onClick.AddListener(() =>
                {
                    if (targetStation != null && targetStation.StartCooking(recipe))
                    {
                        Close();
                    }
                });
            }
            else
            {
                int price = firstMissingIng != null && firstMissingIng.buyPrice > 0 ? firstMissingIng.buyPrice : 10;
                btnText.text = $"+ Comprar\n(${price})";
                btn.onClick.AddListener(() =>
                {
                    if (firstMissingIng != null)
                    {
                        if (MarketUI.QuickBuy(firstMissingIng, 1))
                        {
                            PopulateRecipes();
                        }
                        else
                        {
                            Debug.LogWarning("[CookStationUI] Monedas insuficientes para comprar este ingrediente.");
                        }
                    }
                });
            }
        }
    }
}
