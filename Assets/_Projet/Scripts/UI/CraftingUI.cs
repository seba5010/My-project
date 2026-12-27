using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Crafting;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    public class CraftingUI : MonoBehaviour
    {
        private static CraftingUI _instance;
        public static CraftingUI Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = Object.FindAnyObjectByType<CraftingUI>(FindObjectsInactive.Include);
                }
                return _instance;
            }
            private set => _instance = value;
        }

        [Header("UI Root")]
        public GameObject panelRoot;
        public Text titleText;
        public Text subtitleText;
        public Button closeButton;

        [Header("Recipe Selection View")]
        public GameObject recipeSelectionView;
        public Transform recipesContainer;
        public GameObject recipeCardPrefab;

        [Header("Active Crafting View")]
        public GameObject activeCraftingView;
        public Image activeProductIcon;
        public Text activeProductNameText;
        public Image progressBarFill;
        public Text progressTimerText;
        public Button speedUpButton;
        public Button collectButton;

        private CraftingStation currentStation;
        private float tickTimer = 0f;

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

            if (speedUpButton != null)
            {
                speedUpButton.onClick.AddListener(() =>
                {
                    if (currentStation != null)
                    {
                        currentStation.SpeedUpInstantly();
                        RefreshStationView();
                    }
                });
            }

            if (collectButton != null)
            {
                collectButton.onClick.AddListener(() =>
                {
                    if (currentStation != null)
                    {
                        currentStation.CollectCraftedItem();
                        Close();
                    }
                });
            }

            GameEvents.OnInventoryUpdated += HandleInventoryUpdated;
        }

        private void OnDestroy()
        {
            GameEvents.OnInventoryUpdated -= HandleInventoryUpdated;
            if (_instance == this) _instance = null;
        }

        private void HandleInventoryUpdated(string id, int count)
        {
            if (IsOpen() && currentStation != null && currentStation.currentState == CraftingState.Idle)
            {
                PopulateRecipes();
            }
        }

        private void Update()
        {
            if (IsOpen() && EscapeRouter.TryConsume(EscapePriority.Panel))
            {
                Close();
                return;
            }

            if (IsOpen() && currentStation != null)
            {
                if (currentStation.currentState == CraftingState.Crafting)
                {
                    tickTimer += Time.deltaTime;
                    if (tickTimer >= 0.1f)
                    {
                        tickTimer = 0f;
                        UpdateProgressVisuals();
                    }
                }
                else if (currentStation.currentState == CraftingState.ReadyToCollect)
                {
                    if (activeCraftingView != null && !collectButton.gameObject.activeSelf)
                    {
                        RefreshStationView();
                    }
                }
            }
        }

        public bool IsOpen()
        {
            // Panel hijo: el estado real lo dicta panelRoot, no el contenedor.
            if (panelRoot != null) return panelRoot.activeInHierarchy;
            return gameObject.activeInHierarchy;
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

            if (closeButton == null && IsOpen())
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
                tRt.sizeDelta = new Vector2(600f, 36f);
                tRt.anchoredPosition = new Vector2(0f, -28f);
                titleText.alignment = TextAnchor.MiddleCenter;
                UIFontHelper.ApplyCozyStyle(titleText, 22, new Color(1f, 0.90f, 0.40f), true);
            }

            if (subtitleText != null)
            {
                RectTransform stRt = subtitleText.rectTransform;
                stRt.anchorMin = new Vector2(0.5f, 1f);
                stRt.anchorMax = new Vector2(0.5f, 1f);
                stRt.pivot = new Vector2(0.5f, 1f);
                stRt.sizeDelta = new Vector2(600f, 30f);
                stRt.anchoredPosition = new Vector2(0f, -60f);
                subtitleText.alignment = TextAnchor.MiddleCenter;
                UIFontHelper.ApplyCozyStyle(subtitleText, 14, new Color(0.85f, 0.88f, 0.92f), true);
            }
        }

        public void OpenForStation(CraftingStation station)
        {
            VillaDelChef.Cooking.ApplianceWorkstation.Ensure(station).Interact();

        }

        public void Close()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            else gameObject.SetActive(false);
            currentStation = null;
        }

        public void RefreshStationView()
        {
            if (currentStation == null) return;

            if (currentStation.currentState == CraftingState.Idle)
            {
                if (recipeSelectionView != null) recipeSelectionView.SetActive(true);
                if (activeCraftingView != null) activeCraftingView.SetActive(false);
                if (subtitleText != null) subtitleText.text = "Selecciona un insumo para procesar:";
                PopulateRecipes();
            }
            else
            {
                if (recipeSelectionView != null) recipeSelectionView.SetActive(false);
                if (activeCraftingView != null) activeCraftingView.SetActive(true);

                var recipe = currentStation.currentRecipe;
                if (recipe != null)
                {
                    if (activeProductIcon != null)
                    {
                        activeProductIcon.sprite = recipe.icon;
                        activeProductIcon.enabled = recipe.icon != null;
                    }
                    if (activeProductNameText != null)
                    {
                        activeProductNameText.text = $"{recipe.recipeName} x{recipe.resultAmount}";
                    }
                }

                bool isReady = (currentStation.currentState == CraftingState.ReadyToCollect);
                if (collectButton != null) collectButton.gameObject.SetActive(isReady);
                if (speedUpButton != null) speedUpButton.gameObject.SetActive(!isReady);

                if (subtitleText != null)
                {
                    subtitleText.text = isReady ? "¡Elaboración completada! Toca para recolectar." : "Procesando ingredientes...";
                }

                UpdateProgressVisuals();
            }
        }

        private void UpdateProgressVisuals()
        {
            if (currentStation == null) return;

            float progress = currentStation.GetProgress();
            if (progressBarFill != null)
            {
                progressBarFill.fillAmount = progress;
            }

            if (progressTimerText != null)
            {
                if (currentStation.currentState == CraftingState.ReadyToCollect)
                {
                    progressTimerText.text = "¡LISTO!";
                }
                else
                {
                    int remaining = Mathf.CeilToInt(currentStation.GetRemainingSeconds());
                    progressTimerText.text = $"Tiempo restante: {remaining}s";
                }
            }
        }

        public void PopulateRecipes()
        {
            if (recipesContainer == null || currentStation == null) return;

            foreach (Transform child in recipesContainer)
            {
                Destroy(child.gameObject);
            }

            List<CraftingRecipeSO> recipes = CraftingManager.Instance != null
                ? CraftingManager.Instance.GetRecipesForStation(currentStation.stationType)
                : new List<CraftingRecipeSO>();

            if (recipes.Count == 0)
            {
                if (subtitleText != null) subtitleText.text = "No hay recetas disponibles para esta estación.";
                return;
            }

            foreach (var r in recipes)
            {
                if (r == null) continue;
                CreateRecipeRow(r);
            }
        }

        private void CreateRecipeRow(CraftingRecipeSO recipe)
        {
            GameObject card = BuildDefaultCraftCard(recipe);
            card.transform.SetParent(recipesContainer, false);
        }

        private GameObject BuildDefaultCraftCard(CraftingRecipeSO recipe)
        {
            GameObject card = new GameObject($"Card_{recipe.craftID}", typeof(RectTransform), typeof(Image));
            RectTransform rt = card.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(520, 80);

            Image bg = card.GetComponent<Image>();
            bg.color = new Color(0.18f, 0.16f, 0.22f, 0.95f);

            // Icon
            GameObject iconObj = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconObj.transform.SetParent(card.transform, false);
            RectTransform iconRt = iconObj.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0, 0.5f);
            iconRt.anchorMax = new Vector2(0, 0.5f);
            iconRt.sizeDelta = new Vector2(52, 52);
            iconRt.anchoredPosition = new Vector2(38, 0);

            Image iconImg = iconObj.GetComponent<Image>();
            if (recipe.icon != null) iconImg.sprite = recipe.icon;
            iconImg.enabled = recipe.icon != null;

            // Name & Output Amount
            GameObject nameObj = new GameObject("Name", typeof(RectTransform), typeof(Text));
            nameObj.transform.SetParent(card.transform, false);
            Text nameT = nameObj.GetComponent<Text>();
            nameT.text = $"{recipe.recipeName} x{recipe.resultAmount}";
            UIFontHelper.ApplyCozyStyle(nameT, 16, Color.white, true);
            nameT.raycastTarget = false;
            RectTransform nameRt = nameObj.GetComponent<RectTransform>();
            nameRt.anchorMin = new Vector2(0, 0.5f);
            nameRt.anchorMax = new Vector2(0, 0.5f);
            nameRt.sizeDelta = new Vector2(250, 26);
            nameRt.anchoredPosition = new Vector2(200, 14);

            // Requirements line (e.g. "Trigo x2")
            string reqText = "";
            bool hasAll = true;
            if (recipe.requiredIngredients != null)
            {
                foreach (var req in recipe.requiredIngredients)
                {
                    if (req.ingredient == null) continue;
                    int playerHas = InventoryManager.Instance != null ? InventoryManager.Instance.GetItemCount(req.ingredient.ingredientID) : 0;
                    if (playerHas < req.amount) hasAll = false;
                    reqText += $"{req.ingredient.ingredientName}: {playerHas}/{req.amount}   ";
                }
            }

            GameObject reqObj = new GameObject("Reqs", typeof(RectTransform), typeof(Text));
            reqObj.transform.SetParent(card.transform, false);
            Text reqT = reqObj.GetComponent<Text>();
            reqT.text = reqText;
            Color reqCol = hasAll ? new Color(0.4f, 0.95f, 0.45f) : new Color(0.95f, 0.45f, 0.45f);
            UIFontHelper.ApplyCozyStyle(reqT, 14, reqCol, true);
            reqT.raycastTarget = false;
            RectTransform reqRt = reqObj.GetComponent<RectTransform>();
            reqRt.anchorMin = new Vector2(0, 0.5f);
            reqRt.anchorMax = new Vector2(0, 0.5f);
            reqRt.sizeDelta = new Vector2(250, 26);
            reqRt.anchoredPosition = new Vector2(200, -15);

            // Time text
            GameObject timeObj = new GameObject("Time", typeof(RectTransform), typeof(Text));
            timeObj.transform.SetParent(card.transform, false);
            Text timeT = timeObj.GetComponent<Text>();
            timeT.text = $"⏱ {recipe.craftTimeSeconds}s";
            UIFontHelper.ApplyCozyStyle(timeT, 14, new Color(0.7f, 0.85f, 1f), true);
            timeT.raycastTarget = false;
            RectTransform timeRt = timeObj.GetComponent<RectTransform>();
            timeRt.anchorMin = new Vector2(1, 0.5f);
            timeRt.anchorMax = new Vector2(1, 0.5f);
            timeRt.sizeDelta = new Vector2(70, 28);
            timeRt.anchoredPosition = new Vector2(-135, 0);

            // Produce Button
            GameObject btnObj = new GameObject("ProduceBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            btnObj.transform.SetParent(card.transform, false);
            RectTransform btnRt = btnObj.GetComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(1, 0.5f);
            btnRt.anchorMax = new Vector2(1, 0.5f);
            btnRt.sizeDelta = new Vector2(85, 48);
            btnRt.anchoredPosition = new Vector2(-52, 0);

            Image btnImg = btnObj.GetComponent<Image>();
            btnImg.color = hasAll ? new Color(0.2f, 0.65f, 0.35f) : new Color(0.4f, 0.4f, 0.4f);

            Button btn = btnObj.GetComponent<Button>();
            btn.interactable = hasAll;
            UIFontHelper.SetupButton(btn, 1.06f, 0.94f);

            GameObject btnTxtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            btnTxtObj.transform.SetParent(btnObj.transform, false);
            Text btnT = btnTxtObj.GetComponent<Text>();
            btnT.text = "Elaborar";
            UIFontHelper.ApplyCozyStyle(btnT, 15, Color.white, true);
            btnT.alignment = TextAnchor.MiddleCenter;
            btnT.raycastTarget = false;
            btnTxtObj.GetComponent<RectTransform>().sizeDelta = btnRt.sizeDelta;

            btn.onClick.AddListener(() =>
            {
                if (currentStation != null && currentStation.StartCrafting(recipe))
                {
                    RefreshStationView();
                }
            });

            return card;
        }
    }
}

