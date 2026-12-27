using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    public class MarketUI : MonoBehaviour
    {
        private static MarketUI _instance;
        public static MarketUI Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = Object.FindAnyObjectByType<MarketUI>(FindObjectsInactive.Include);
                }
                return _instance;
            }
            private set => _instance = value;
        }

        [Header("UI Root")]
        public GameObject panelRoot;
        public Transform itemsContainer;
        public Button closeButton;
        public Text merchantGreetingText;

        public enum MarketFilter
        {
            Todos,
            Carnes,
            Vegetales,
            Despensa,
            Procesados
        }

        public MarketFilter currentFilter = MarketFilter.Todos;
        public Transform tabsContainer;

        private float purchaseLockUntil;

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

        private void OnDestroy()
        {
            GameEvents.OnCoinsChanged -= HandleCoinsChanged;
            if (_instance == this) _instance = null;
        }

        private void Start()
        {
            EnsureLayoutIntegrity();

            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(Close);
                closeButton.onClick.AddListener(Close);
            }

            GameEvents.OnCoinsChanged += HandleCoinsChanged;
        }

        private void HandleCoinsChanged(int coins)
        {
            if (IsOpen())
            {
                RefreshMarket();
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
                    closeRt.sizeDelta = new Vector2(46f, 46f);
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
                    UIFontHelper.ApplyCozyStyle(txt, 22, new Color(0.18f, 0.12f, 0.08f), true);
                    txt.alignment = TextAnchor.MiddleCenter;
                    txt.raycastTarget = false;
                }
            }

            // 2. Title top-center
            Transform titleTr = root.Find("Title");
            if (titleTr != null)
            {
                RectTransform tRt = titleTr.GetComponent<RectTransform>();
                if (tRt != null)
                {
                    tRt.anchorMin = new Vector2(0.5f, 1f);
                    tRt.anchorMax = new Vector2(0.5f, 1f);
                    tRt.pivot = new Vector2(0.5f, 1f);
                    tRt.sizeDelta = new Vector2(500f, 44f);
                    tRt.anchoredPosition = new Vector2(0f, -16f);
                }
                Text titleText = titleTr.GetComponent<Text>();
                if (titleText != null)
                {
                    titleText.alignment = TextAnchor.MiddleCenter;
                    UIFontHelper.ApplyCozyStyle(titleText, 24, new Color(1f, 0.90f, 0.40f), true);
                }
            }

            // 3. Ensure ScrollRect, Viewport, and ContentSizeFitter
            if (itemsContainer != null)
            {
                ProductCardLayout.ConfigureGrid(itemsContainer, ProductCardLayout.MarketSize);
            }

            // 4. Category Tabs Setup (ChefVille photo 5 style)
            EnsureCategoryTabs(root);
        }

        private void EnsureCategoryTabs(Transform root)
        {
            if (tabsContainer == null)
            {
                Transform existingTabs = root.Find("CategoryTabs");
                if (existingTabs != null) tabsContainer = existingTabs;
            }

            if (tabsContainer == null)
            {
                GameObject tabsGO = new GameObject("CategoryTabs", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                tabsGO.transform.SetParent(root, false);
                tabsContainer = tabsGO.transform;

                RectTransform tRt = tabsGO.GetComponent<RectTransform>();
                tRt.anchorMin = new Vector2(0.05f, 1f);
                tRt.anchorMax = new Vector2(0.95f, 1f);
                tRt.pivot = new Vector2(0.5f, 1f);
                tRt.anchoredPosition = new Vector2(0f, -64f);
                tRt.sizeDelta = new Vector2(0f, 44f);

                HorizontalLayoutGroup hlg = tabsGO.GetComponent<HorizontalLayoutGroup>();
                hlg.spacing = 8;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = true;
                hlg.childForceExpandHeight = true;

                CreateCategoryTab(MarketFilter.Todos, "TODOS");
                CreateCategoryTab(MarketFilter.Carnes, "🥩 CARNES");
                CreateCategoryTab(MarketFilter.Vegetales, "🥕 VEGETALES");
                CreateCategoryTab(MarketFilter.Despensa, "🌾 DESPENSA");
                CreateCategoryTab(MarketFilter.Procesados, "🍯 PROCESADOS");
            }

            UpdateTabVisuals();
        }

        private void CreateCategoryTab(MarketFilter filter, string label)
        {
            GameObject btnGO = new GameObject($"Tab_{filter}", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGO.transform.SetParent(tabsContainer, false);

            Image img = btnGO.GetComponent<Image>();
            img.color = (filter == currentFilter) ? new Color(0.85f, 0.65f, 0.2f) : new Color(0.2f, 0.22f, 0.28f);

            Button btn = btnGO.GetComponent<Button>();
            btn.onClick.AddListener(() => SetFilter(filter));
            UIFontHelper.SetupButton(btn, 1.05f, 0.95f);

            GameObject textGO = new GameObject("Label", typeof(RectTransform), typeof(Text));
            textGO.transform.SetParent(btnGO.transform, false);
            RectTransform trt = textGO.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(4f, 2f);
            trt.offsetMax = new Vector2(-4f, -2f);

            Text t = textGO.GetComponent<Text>();
            t.text = label;
            UIFontHelper.ApplyCozyStyle(t, 14, new Color(0.18f, 0.12f, 0.08f), true);
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 14;
            t.resizeTextMaxSize = Mathf.Max(14, UIFontHelper.ScaleFontSize(14));
            t.raycastTarget = false;
        }

        public void SetFilter(MarketFilter filter)
        {
            currentFilter = filter;
            UpdateTabVisuals();
            RefreshMarket();
        }

        private void UpdateTabVisuals()
        {
            if (tabsContainer == null) return;
            foreach (Transform child in tabsContainer)
            {
                var img = child.GetComponent<Image>();
                bool isActive = child.name == $"Tab_{currentFilter}";
                if (img != null)
                {
                    img.color = isActive ? new Color(0.88f, 0.68f, 0.22f) : new Color(0.2f, 0.23f, 0.28f);
                }
                // P2: la etiqueta también cambia de color para mantener contraste en pestañas inactivas.
                Text lbl = child.GetComponentInChildren<Text>(true);
                if (lbl != null)
                {
                    lbl.color = isActive ? new Color(0.18f, 0.12f, 0.08f) : Color.white;
                }
            }
        }

        private bool MatchesFilter(IngredientSO ing)
        {
            if (ing == null || !ing.IsPurchasable) return false;

            switch (currentFilter)
            {
                case MarketFilter.Carnes:
                    return ing.category == IngredientCategory.Carnico || ing.meatType != MeatType.None;
                case MarketFilter.Vegetales:
                    return ing.category == IngredientCategory.Cultivable;
                case MarketFilter.Despensa:
                    return ing.category == IngredientCategory.Comprable;
                case MarketFilter.Procesados:
                    return ing.category == IngredientCategory.Procesado || ing.category == IngredientCategory.Conserva || ing.category == IngredientCategory.Aderezo;
                default:
                    return true;
            }
        }

        private void Update()
        {
            if (IsOpen() && EscapeRouter.TryConsume(EscapePriority.Panel))
            {
                Close();
            }
        }

        public bool IsOpen()
        {
            // panelRoot puede ser un hijo del GameObject que contiene este componente.
            // Usar gameObject.activeSelf como fallback directo marcaba el panel como
            // abierto incluso estando cerrado, rompiendo Toggle().
            if (panelRoot != null) return panelRoot.activeInHierarchy;
            return gameObject.activeInHierarchy;
        }

        public void Open()
        {
            // Un solo panel de tienda visible a la vez.
            if (VendorUI.Instance != null) VendorUI.Instance.Close();

            EnsureLayoutIntegrity();
            gameObject.SetActive(true);
            if (panelRoot != null) panelRoot.SetActive(true);
            RefreshMarket();
        }

        public void Close()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            else gameObject.SetActive(false);
        }

        public void Toggle()
        {
            if (IsOpen()) Close();
            else Open();
        }

        public void RefreshMarket()
        {
            if (itemsContainer == null) return;

            foreach (Transform child in itemsContainer)
            {
                Destroy(child.gameObject);
            }

            IngredientSO[] allIngredients = Resources.LoadAll<IngredientSO>("Ingredients");
            if (allIngredients != null)
            {
                foreach (var ing in allIngredients)
                {
                    if (ing == null || !ing.IsPurchasable) continue;
                    if (!MatchesFilter(ing)) continue;
                    CreateMarketCard(ing);
                }
            }
        }

        private void CreateMarketCard(IngredientSO ing)
        {
            GameObject cardGO = new GameObject($"Market_{ing.ingredientName}");
            cardGO.transform.SetParent(itemsContainer, false);

            RectTransform rt = cardGO.AddComponent<RectTransform>();
            rt.sizeDelta = ProductCardLayout.MarketSize;

            Image bg = cardGO.AddComponent<Image>();
            bg.color = new Color(0.16f, 0.18f, 0.23f, 0.95f);

            // Icon
            GameObject iconGO = new GameObject("Icon");
            iconGO.transform.SetParent(cardGO.transform, false);
            RectTransform iconRT = iconGO.AddComponent<RectTransform>();
            iconRT.sizeDelta = new Vector2(56, 56);
            iconRT.anchoredPosition = new Vector2(0f, 62f);
            Image iconImg = iconGO.AddComponent<Image>();
            Sprite icon = ing.icon;
            if (icon == null && !string.IsNullOrEmpty(ing.ingredientID))
            {
                IngredientSO canonical = Resources.Load<IngredientSO>("Ingredients/" + ing.ingredientID);
                if (canonical != null) icon = canonical.icon;
            }
            iconImg.sprite = icon;
            iconImg.enabled = icon != null; // R27: nunca placeholder blanco

            // Name
            GameObject nameGO = new GameObject("Name", typeof(RectTransform));
            nameGO.transform.SetParent(cardGO.transform, false);
            Text nameText = nameGO.AddComponent<Text>();
            nameText.text = ing.ingredientName;
            UIFontHelper.ApplyCozyStyle(nameText, 14, ProductCardLayout.Ink, true);
            ProductCardLayout.ConfigureName(nameText, 6f);

            // Stock badge (current in inventory)
            int currentStock = InventoryManager.Instance != null ? InventoryManager.Instance.GetItemCount(ing.ingredientID) : 0;
            GameObject stockGO = new GameObject("Stock");
            stockGO.transform.SetParent(cardGO.transform, false);
            RectTransform stockRT = stockGO.AddComponent<RectTransform>();
            stockRT.sizeDelta = new Vector2(260, 24);
            stockRT.anchoredPosition = new Vector2(0f, -34f);
            Text stockText = stockGO.AddComponent<Text>();
            stockText.text = $"Tienes: {currentStock}";
            UIFontHelper.ApplyCozyStyle(stockText, 14, new Color(0.75f, 0.85f, 0.95f), true);
            stockText.alignment = TextAnchor.MiddleCenter;
            stockText.raycastTarget = false;

            // Buy Button
            GameObject buyBtnGO = new GameObject("BuyBtn");
            buyBtnGO.transform.SetParent(cardGO.transform, false);
            RectTransform btnRT = buyBtnGO.AddComponent<RectTransform>();
            btnRT.sizeDelta = new Vector2(140, 36);
            btnRT.anchoredPosition = new Vector2(0f, -70f);

            int price = ing.buyPrice;
            bool canAfford = EconomyManager.Instance != null && EconomyManager.Instance.HasCoins(price);

            Image btnImg = buyBtnGO.AddComponent<Image>();
            btnImg.color = canAfford ? new Color(0.2f, 0.65f, 0.35f) : new Color(0.4f, 0.4f, 0.45f);

            Button buyBtn = buyBtnGO.AddComponent<Button>();
            UIFontHelper.SetupButton(buyBtn, 1.05f, 0.95f);
            // P1: SetupButton fuerza interactable = true; el estado de compra se aplica después.
            buyBtn.interactable = canAfford;

            GameObject btnTextGO = new GameObject("Text");
            btnTextGO.transform.SetParent(buyBtnGO.transform, false);
            RectTransform btRT = btnTextGO.AddComponent<RectTransform>();
            btRT.anchorMin = Vector2.zero;
            btRT.anchorMax = Vector2.one;
            btRT.offsetMin = Vector2.zero;
            btRT.offsetMax = Vector2.zero;
            Text btnText = btnTextGO.AddComponent<Text>();
            btnText.text = $"Comprar {ChileanCurrency.FormatCompact(price)}";
            UIFontHelper.ApplyCozyStyle(btnText, 14, new Color(0.18f, 0.12f, 0.08f), true);
            btnText.alignment = TextAnchor.MiddleCenter;
            btnText.raycastTarget = false;

            buyBtn.onClick.AddListener(() =>
            {
                BuyItem(ing, price);
            });
        }

        public void BuyItem(IngredientSO ing, int price)
        {
            if (ing == null) return;

            if (!ing.IsPurchasable)
            {
                Debug.LogWarning($"[MarketUI] '{ing.ingredientID}' no es comprable (descompuesto o sin precio).");
                return;
            }
            if (EconomyManager.Instance == null || InventoryManager.Instance == null)
            {
                Debug.LogWarning("[MarketUI] Subsistema de economía o inventario no disponible.");
                return;
            }

            if (!EconomyManager.Instance.HasCoins(price))
            {
                Debug.LogWarning("[MarketUI] No tienes suficientes monedas.");
                return;
            }

            // Igual que la tienda del teléfono (UAT-049): un doble evento del mismo
            // clic no debe comprar dos unidades.
            if (Time.unscaledTime < purchaseLockUntil) return;
            purchaseLockUntil = Time.unscaledTime + 0.30f;

            if (!EconomyManager.Instance.SpendCoins(price, CoinSpendSource.Compra))
            {
                Debug.LogWarning("[MarketUI] Falló la deducción de monedas.");
                return;
            }

            bool added = InventoryManager.Instance.TryAddPurchase(ing.ingredientID, 1);
            if (!added)
            {
                EconomyManager.Instance.AddCoins(price, CoinSource.Reembolso);
                Debug.LogError($"[MarketUI] Inventario no pudo almacenar '{ing.ingredientID}'. Rollback efectuado.");
                return;
            }

            if (AudioManager.Instance is var audioManagerRef && audioManagerRef != null) audioManagerRef.PlayCoin();
            GameEvents.TriggerQuestProgressMade(QuestType.CollectIngredients, ing.ingredientID, 1);
            RefreshMarket();
        }

        public static bool QuickBuy(IngredientSO ing, int amount = 1)
        {
            if (ing == null || amount <= 0 || !ing.IsPurchasable) return false;
            if (EconomyManager.Instance == null || InventoryManager.Instance == null) return false;

            int unitPrice = ing.buyPrice;
            if (unitPrice > int.MaxValue / amount) return false;
            int totalPrice = unitPrice * amount;

            if (!EconomyManager.Instance.HasCoins(totalPrice)) return false;
            if (!EconomyManager.Instance.SpendCoins(totalPrice, CoinSpendSource.Compra)) return false;

            bool added = InventoryManager.Instance.TryAddPurchase(ing.ingredientID, amount);
            if (!added)
            {
                EconomyManager.Instance.AddCoins(totalPrice, CoinSource.Reembolso);
                Debug.LogError($"[MarketUI] Falló la entrega de '{ing.ingredientID}'. Reembolsando {totalPrice} monedas.");
                return false;
            }

            if (AudioManager.Instance is var audioManagerRef && audioManagerRef != null) audioManagerRef.PlayCoin();
            GameEvents.TriggerQuestProgressMade(QuestType.CollectIngredients, ing.ingredientID, amount);
            return true;
        }
    }
}
