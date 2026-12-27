using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Building;
using VillaDelChef.Core;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    public class InventoryUI : MonoBehaviour
    {
        private static InventoryUI _instance;
        public static InventoryUI Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = Object.FindAnyObjectByType<InventoryUI>(FindObjectsInactive.Include);
                }
                return _instance;
            }
            private set => _instance = value;
        }

        [Header("UI Root")]
        public GameObject panelRoot;
        public Transform itemsContainer;
        public Button closeButton;
        public Text emptyMessageText;

        public enum InventoryTab
        {
            Ingredientes,
            AlmacenObjetos
        }

        public InventoryTab currentTab = InventoryTab.Ingredientes;
        private Transform tabsContainer;
        private GameObject backdropRoot;
        private Image backdropImage;
        private bool ownsBackdrop;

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

        private void OnEnable()
        {
            GameEvents.OnInventoryUpdated -= HandleInventoryUpdated;
            GameEvents.OnInventoryUpdated += HandleInventoryUpdated;
        }

        private void Start()
        {
            EnsureLayoutIntegrity();

            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(Close);
                closeButton.onClick.AddListener(Close);
            }

            GameEvents.OnInventoryUpdated -= HandleInventoryUpdated;
            GameEvents.OnInventoryUpdated += HandleInventoryUpdated;
        }

        private void OnDisable()
        {
            GameEvents.OnInventoryUpdated -= HandleInventoryUpdated;
            EscapeRouter.Unregister(this);
            SetBackdropActive(false);
        }

        private void OnDestroy()
        {
            EscapeRouter.Unregister(this);
            GameEvents.OnInventoryUpdated -= HandleInventoryUpdated;
            if (ownsBackdrop && backdropRoot != null)
            {
                if (Application.isPlaying) Destroy(backdropRoot);
                else DestroyImmediate(backdropRoot);
                backdropRoot = null;
                backdropImage = null;
            }
            if (_instance == this) _instance = null;
        }

        private void Update()
        {
            if (IsOpen() && EscapeRouter.TryConsume(EscapePriority.Panel, IsEscapePressed()))
            {
                Close();
            }
        }

        private static bool IsEscapePressed()
        {
            return EscapeRouter.IsEscapePressedThisFrame() || UIInputFocusGuard.IsGamepadBackPressed();
        }

        public static bool IsBlockedByPhoneOrTutorial()
        {
            if (PhoneUIController.Instance != null && PhoneUIController.Instance.BlocksWorldInput) return true;
            TutorialUI tut = TutorialUI.Instance;
            if (tut == null || !tut.isActiveAndEnabled) return false;
            GameObject tutRoot = tut.panelRoot != null ? tut.panelRoot : tut.gameObject;
            return tutRoot != null && tutRoot.activeInHierarchy;
        }

        private void HandleInventoryUpdated(string id, int count)
        {
            if (IsOpen())
            {
                RefreshInventory();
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
                    UIFontHelper.ApplyCozyStyle(txt, 22, Color.white, true);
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
                    tRt.anchoredPosition = new Vector2(0f, -36f);
                }
                Text titleText = titleTr.GetComponent<Text>();
                if (titleText != null)
                {
                    titleText.alignment = TextAnchor.MiddleCenter;
                    UIFontHelper.ApplyCozyStyle(titleText, 24, new Color(1f, 0.90f, 0.40f), true);
                }
            }

            // 3. Empty message center
            if (emptyMessageText != null)
            {
                RectTransform emRt = emptyMessageText.rectTransform;
                emRt.anchorMin = new Vector2(0.5f, 0.5f);
                emRt.anchorMax = new Vector2(0.5f, 0.5f);
                emRt.pivot = new Vector2(0.5f, 0.5f);
                emRt.anchoredPosition = Vector2.zero;
                emptyMessageText.alignment = TextAnchor.MiddleCenter;
                emptyMessageText.raycastTarget = false;
                UIFontHelper.ApplyCozyStyle(emptyMessageText, 16, new Color(0.85f, 0.85f, 0.85f, 0.9f), true);
            }

            // 4. Inventory Tabs (Insumos vs Almacén)
            SetupInventoryTabs(root);

            // 5. Inventory Scroll
            Transform scrollTr = root.Find("InventoryScroll");
            if (scrollTr != null)
            {
                RectTransform sRT = scrollTr.GetComponent<RectTransform>();
                if (sRT != null)
                {
                    sRT.anchorMin = new Vector2(0.05f, 0.05f);
                    sRT.anchorMax = new Vector2(0.95f, 0.76f);
                    sRT.offsetMin = Vector2.zero;
                    sRT.offsetMax = Vector2.zero;
                }
            }

            // 6. Ensure ScrollRect, Viewport, and ContentSizeFitter
            if (itemsContainer != null)
            {
                ProductCardLayout.ConfigureGrid(itemsContainer, ProductCardLayout.InventorySize);
            }

            EnsureBackdrop(root);
            SetBackdropActive(IsOpen());

            if (closeButton != null)
            {
                closeButton.transform.SetAsLastSibling();
            }
        }

        private void EnsureBackdrop(Transform root)
        {
            if (root == null || root.parent == null) return;
            if (backdropRoot == null)
            {
                Transform existing = root.parent.Find("Inventory_Backdrop");
                if (existing != null)
                {
                    backdropRoot = existing.gameObject;
                    backdropImage = backdropRoot.GetComponent<Image>();
                }
                else
                {
                    backdropRoot = new GameObject("Inventory_Backdrop", typeof(RectTransform), typeof(Image), typeof(Button));
                    backdropRoot.transform.SetParent(root.parent, false);
                    RectTransform brt = backdropRoot.GetComponent<RectTransform>();
                    brt.anchorMin = Vector2.zero;
                    brt.anchorMax = Vector2.one;
                    brt.offsetMin = Vector2.zero;
                    brt.offsetMax = Vector2.zero;

                    backdropImage = backdropRoot.GetComponent<Image>();
                    backdropImage.color = new Color(0f, 0f, 0f, 0.45f);
                    backdropImage.raycastTarget = false;

                    Button btn = backdropRoot.GetComponent<Button>();
                    btn.transition = Selectable.Transition.None;
                    btn.onClick.AddListener(Close);
                    ownsBackdrop = true;
                }
            }
        }

        private void SetBackdropActive(bool active)
        {
            if (backdropImage != null) backdropImage.raycastTarget = active;
            if (backdropRoot != null) backdropRoot.SetActive(active);
        }

        private void SetupInventoryTabs(Transform root)
        {
            if (tabsContainer != null) return;
            Transform existing = root.Find("InventoryTabs");
            if (existing != null)
            {
                tabsContainer = existing;
                return;
            }

            GameObject tabsGO = new GameObject("InventoryTabs");
            tabsGO.transform.SetParent(root, false);
            tabsContainer = tabsGO.transform;

            RectTransform trt = tabsGO.AddComponent<RectTransform>();
            trt.anchorMin = new Vector2(0.5f, 1f);
            trt.anchorMax = new Vector2(0.5f, 1f);
            trt.pivot = new Vector2(0.5f, 1f);
            trt.sizeDelta = new Vector2(440f, 36f);
            trt.anchoredPosition = new Vector2(0f, -82f);

            HorizontalLayoutGroup hlg = tabsGO.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            CreateInventoryTabButton("Tab_Insumos", "🍳 INSUMOS Y COMIDA", InventoryTab.Ingredientes);
            CreateInventoryTabButton("Tab_Almacen", "📦 ALMACÉN DE OBJETOS", InventoryTab.AlmacenObjetos);
        }

        private void CreateInventoryTabButton(string goName, string label, InventoryTab tab)
        {
            if (tabsContainer == null) return;
            GameObject btnGO = new GameObject(goName);
            btnGO.transform.SetParent(tabsContainer, false);

            Image img = btnGO.AddComponent<Image>();
            img.color = (tab == currentTab) ? new Color(0.85f, 0.65f, 0.25f, 0.95f) : new Color(0.22f, 0.18f, 0.14f, 0.90f);

            Button btn = btnGO.AddComponent<Button>();
            btn.targetGraphic = img;
            UIFontHelper.SetupButton(btn, 1.05f, 0.95f);

            GameObject textGO = new GameObject("Label");
            textGO.transform.SetParent(btnGO.transform, false);
            RectTransform trt = textGO.AddComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            Text t = textGO.AddComponent<Text>();
            t.text = label;
            Color textColor = (tab == currentTab) ? new Color(0.12f, 0.08f, 0.02f) : Color.white;
            UIFontHelper.ApplyCozyStyle(t, 14, textColor, true);
            t.alignment = TextAnchor.MiddleCenter;
            t.raycastTarget = false;

            btn.onClick.AddListener(() =>
            {
                currentTab = tab;
                RefreshInventory();
            });
        }

        private void RefreshInventoryTabVisuals()
        {
            if (tabsContainer == null) return;
            for (int i = 0; i < tabsContainer.childCount; i++)
            {
                Transform child = tabsContainer.GetChild(i);
                Image img = child.GetComponent<Image>();
                Text txt = child.GetComponentInChildren<Text>();
                bool active = (i == 0 && currentTab == InventoryTab.Ingredientes) || (i == 1 && currentTab == InventoryTab.AlmacenObjetos);

                if (img != null) img.color = active ? new Color(0.85f, 0.65f, 0.25f, 0.95f) : new Color(0.22f, 0.18f, 0.14f, 0.90f);
                if (txt != null) txt.color = active ? new Color(0.12f, 0.08f, 0.02f) : Color.white;
            }
        }

        public bool IsOpen()
        {
            // Panel hijo: el estado real lo dicta panelRoot, no el contenedor.
            if (panelRoot != null) return panelRoot.activeInHierarchy;
            return gameObject.activeInHierarchy;
        }

        public void Open()
        {
            if (!IsOpen() && (IsBlockedByPhoneOrTutorial() || CookStationUI.IsVisible)) return;
            if (OrderBoardUI.Instance != null && OrderBoardUI.Instance.panelRoot != null && OrderBoardUI.Instance.panelRoot.activeInHierarchy)
            {
                OrderBoardUI.Instance.Close();
            }
            gameObject.SetActive(true);
            if (panelRoot != null) panelRoot.SetActive(true);
            EnsureLayoutIntegrity(); // con el panel ya abierto: asi siempre se crea el boton de cierre
            SetBackdropActive(true);
            Transform root = panelRoot != null ? panelRoot.transform : transform;
            if (backdropRoot != null && root.parent != null)
            {
                backdropRoot.transform.SetAsLastSibling();
                root.SetAsLastSibling();
            }
            if (closeButton != null) closeButton.transform.SetAsLastSibling();
            EscapeRouter.Register(this, Close);
            RefreshInventory();
        }

        public void Close()
        {
            EscapeRouter.Unregister(this);
            SetBackdropActive(false);
            if (panelRoot != null) panelRoot.SetActive(false);
            else gameObject.SetActive(false);
        }

        public void Toggle()
        {
            if (IsOpen()) Close();
            else Open();
        }

        public void RefreshInventory()
        {
            if (itemsContainer == null) return;

            // P4: la destrucción de Unity es diferida; desactivar primero evita que el LayoutGroup
            // cuente las celdas viejas durante un frame (y en EditMode se destruyen al instante).
            var staleCards = new List<GameObject>();
            foreach (Transform child in itemsContainer) staleCards.Add(child.gameObject);
            foreach (var staleCard in staleCards)
            {
                staleCard.SetActive(false);
                if (Application.isPlaying) Destroy(staleCard);
                else DestroyImmediate(staleCard);
            }

            int populatedCount = 0;

            if (currentTab == InventoryTab.Ingredientes)
            {
                // Load all known ingredients (deduplicated by normalized ID to avoid alias duplicates like ing_meat / ing_carne_vacuno)
                IngredientSO[] allIngredients = Resources.LoadAll<IngredientSO>("Ingredients");
                if (InventoryManager.Instance != null && allIngredients != null)
                {
                    IReadOnlyDictionary<string, int> rawItems = InventoryManager.Instance.GetAllItems();
                    var selectedByNorm = new Dictionary<string, IngredientSO>();
                    foreach (var ing in allIngredients)
                    {
                        if (ing == null || string.IsNullOrWhiteSpace(ing.ingredientID)) continue;
                        string norm = InventoryManager.NormalizeItemID(ing.ingredientID);
                        if (string.IsNullOrEmpty(norm)) continue;
                        if (InventoryManager.Instance.GetItemCount(ing.ingredientID) <= 0) continue;

                        if (!selectedByNorm.ContainsKey(norm) || (rawItems != null && rawItems.ContainsKey(ing.ingredientID)))
                        {
                            selectedByNorm[norm] = ing;
                        }
                    }

                    foreach (var ing in selectedByNorm.Values)
                    {
                        int count = InventoryManager.Instance.GetItemCount(ing.ingredientID);
                        if (count > 0)
                        {
                            CreateItemCard(ing, count);
                            populatedCount++;
                        }
                    }
                }

                if (emptyMessageText != null)
                {
                    emptyMessageText.text = "🍳 No tienes ingredientes en la despensa.";
                    emptyMessageText.gameObject.SetActive(populatedCount == 0);
                }
            }
            else // AlmacenObjetos
            {
                var save = Save.SaveManager.Instance != null ? Save.SaveManager.Instance.CurrentSave : null;
                List<string> storedIDs = save != null ? save.pendingFurnitureToPlace : null;
                if (storedIDs != null && storedIDs.Count > 0)
                {
                    Dictionary<string, int> counts = new Dictionary<string, int>();
                    foreach (var id in storedIDs)
                    {
                        if (string.IsNullOrEmpty(id)) continue;
                        if (!counts.ContainsKey(id)) counts[id] = 0;
                        counts[id]++;
                    }

                    foreach (var kvp in counts)
                    {
                        FurnitureSO furn = (Resources.Load<FurnitureSO>($"Furniture/{kvp.Key}") is var furnitureSORef && furnitureSORef != null ? furnitureSORef
                                         : Resources.Load<FurnitureSO>(kvp.Key));
                        if (furn != null)
                        {
                            CreateFurnitureCard(furn, kvp.Value);
                            populatedCount++;
                        }
                    }
                }

                if (emptyMessageText != null)
                {
                    emptyMessageText.text = "📦 Tu almacén de objetos está vacío.\n\nPuedes almacenar mesas, sillas, puertas, pisos o muros desde el modo construcción o comprarlos en las tiendas.";
                    emptyMessageText.gameObject.SetActive(populatedCount == 0);
                }
            }

            RefreshInventoryTabVisuals();
            if (closeButton != null) closeButton.transform.SetAsLastSibling();
        }

        private void CreateFurnitureCard(FurnitureSO furn, int count)
        {
            GameObject cardGO = new GameObject($"Slot_Furn_{furn.furnitureID}");
            cardGO.transform.SetParent(itemsContainer, false);

            RectTransform rt = cardGO.AddComponent<RectTransform>();
            rt.sizeDelta = ProductCardLayout.InventorySize;

            Image bg = cardGO.AddComponent<Image>();
            bg.color = new Color(0.18f, 0.22f, 0.20f, 0.95f);

            // Icon
            GameObject iconGO = new GameObject("Icon");
            iconGO.transform.SetParent(cardGO.transform, false);
            RectTransform iconRT = iconGO.AddComponent<RectTransform>();
            iconRT.sizeDelta = new Vector2(58, 58);
            iconRT.anchoredPosition = new Vector2(0f, 58f);
            Image iconImg = iconGO.AddComponent<Image>();
            Sprite icon = furn.shopIcon != null ? furn.shopIcon : furn.spriteFront;
            iconImg.sprite = icon;
            iconImg.enabled = icon != null; // R27: nunca placeholder blanco
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            // Name
            GameObject nameGO = new GameObject("Name", typeof(RectTransform));
            nameGO.transform.SetParent(cardGO.transform, false);
            Text nameText = nameGO.AddComponent<Text>();
            nameText.text = furn.furnitureName;
            UIFontHelper.ApplyCozyStyle(nameText, 14, Color.white, true);
            ProductCardLayout.ConfigureName(nameText, 1f);

            // Count badge
            GameObject badgeGO = new GameObject("CountBadge");
            badgeGO.transform.SetParent(cardGO.transform, false);
            RectTransform badgeRT = badgeGO.AddComponent<RectTransform>();
            badgeRT.sizeDelta = new Vector2(260, 24);
            badgeRT.anchoredPosition = new Vector2(0f, -38f);
            Text countText = badgeGO.AddComponent<Text>();
            countText.text = $"x{count} en almacén";
            UIFontHelper.ApplyCozyStyle(countText, 14, new Color(0.35f, 0.95f, 0.55f), true);
            countText.alignment = TextAnchor.MiddleCenter;

            // Button Colocar
            GameObject btnGO = new GameObject("Btn_Colocar");
            btnGO.transform.SetParent(cardGO.transform, false);
            RectTransform btnRT = btnGO.AddComponent<RectTransform>();
            btnRT.sizeDelta = new Vector2(140, 28);
            btnRT.anchoredPosition = new Vector2(0f, -69f);
            Image btnImg = btnGO.AddComponent<Image>();
            btnImg.color = new Color(0.85f, 0.65f, 0.20f, 0.95f);
            Button btn = btnGO.AddComponent<Button>();
            UIFontHelper.SetupButton(btn, 1.05f, 0.95f);

            GameObject btnTxtGO = new GameObject("Text");
            btnTxtGO.transform.SetParent(btnGO.transform, false);
            RectTransform btrt = btnTxtGO.AddComponent<RectTransform>();
            btrt.anchorMin = Vector2.zero;
            btrt.anchorMax = Vector2.one;
            btrt.offsetMin = Vector2.zero;
            btrt.offsetMax = Vector2.zero;
            Text btnTxt = btnTxtGO.AddComponent<Text>();
            btnTxt.text = "🔨 COLOCAR";
            UIFontHelper.ApplyCozyStyle(btnTxt, 14, new Color(0.12f, 0.08f, 0.02f), true);
            btnTxt.alignment = TextAnchor.MiddleCenter;

            btn.onClick.AddListener(() =>
            {
                Close();
                if (BuildManager.Instance is var buildManagerRef && buildManagerRef != null) buildManagerRef.SetBuildMode(true);
                if (BuildManager.Instance is var buildManagerRef2 && buildManagerRef2 != null) buildManagerRef2.SelectFurnitureToBuild(furn);
            });
        }

        private void CreateItemCard(IngredientSO ing, int count)
        {
            GameObject cardGO = new GameObject($"Slot_{ing.ingredientName}");
            cardGO.transform.SetParent(itemsContainer, false);

            RectTransform rt = cardGO.AddComponent<RectTransform>();
            rt.sizeDelta = ProductCardLayout.InventorySize;

            Image bg = cardGO.AddComponent<Image>();
            bg.color = new Color(0.18f, 0.20f, 0.25f, 0.95f);

            // Icon
            GameObject iconGO = new GameObject("Icon");
            iconGO.transform.SetParent(cardGO.transform, false);
            RectTransform iconRT = iconGO.AddComponent<RectTransform>();
            iconRT.sizeDelta = new Vector2(64, 64);
            iconRT.anchoredPosition = new Vector2(0f, 58f);
            Image iconImg = iconGO.AddComponent<Image>();
            Sprite icon = ing.icon;
            if (icon == null && !string.IsNullOrEmpty(ing.ingredientID))
            {
                IngredientSO canonical = Resources.Load<IngredientSO>("Ingredients/" + ing.ingredientID);
                if (canonical != null) icon = canonical.icon;
            }
            iconImg.sprite = icon;
            iconImg.enabled = icon != null; // R27: nunca placeholder blanco
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            // Name
            GameObject nameGO = new GameObject("Name", typeof(RectTransform));
            nameGO.transform.SetParent(cardGO.transform, false);
            Text nameText = nameGO.AddComponent<Text>();
            nameText.text = ing.ingredientName;
            UIFontHelper.ApplyCozyStyle(nameText, 15, Color.white, true);
            ProductCardLayout.ConfigureName(nameText, 1f);

            // Count badge
            GameObject badgeGO = new GameObject("CountBadge");
            badgeGO.transform.SetParent(cardGO.transform, false);
            RectTransform badgeRT = badgeGO.AddComponent<RectTransform>();
            badgeRT.sizeDelta = new Vector2(260, 32);
            badgeRT.anchoredPosition = new Vector2(0f, -54f);
            Text countText = badgeGO.AddComponent<Text>();
            countText.text = $"x{count}";
            UIFontHelper.ApplyCozyStyle(countText, 18, new Color(1f, 0.88f, 0.25f), true);
            countText.alignment = TextAnchor.MiddleCenter;
            countText.raycastTarget = false;
        }
    }
}
