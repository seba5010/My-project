using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Building;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    public class BuildUI : MonoBehaviour
    {
        private static BuildUI _instance;
        public static BuildUI Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = Object.FindAnyObjectByType<BuildUI>(FindObjectsInactive.Include);
                }
                return _instance;
            }
            private set => _instance = value;
        }

        [Header("Catalog Items")]
        public List<FurnitureSO> catalogItems = new List<FurnitureSO>();

        [Header("UI References")]
        public GameObject panelRoot;
        public Transform itemsContainer;
        public GameObject furnitureCardPrefab;
        public Button rotateButton;
        public Button closeButton;
        public Button storageButton;

        public enum BuildFilter
        {
            Almacen,
            Disponibles,
            Todos,
            Comedor,
            Cocina,
            Pisos,
            Muros,
            Exterior
        }

        public BuildFilter currentFilter = BuildFilter.Todos;
        public Transform tabsContainer;

        // R4: permite conservar el scroll del catálogo cuando el repoblado no cambia de categoría.
        private bool catalogPopulatedOnce;
        private BuildFilter lastPopulatedFilter;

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
            VillaDelChef.Core.GameEvents.OnExpansionUnlocked += RefreshExpansion;
            VillaDelChef.Core.GameEvents.OnBuildModeToggled += HandleBuildModeToggled;
            VillaDelChef.Core.GameEvents.OnCoinsChanged += HandleCoinsChanged;
            VillaDelChef.Core.GameEvents.OnLevelUp += HandleLevelUp;
            SyncCatalogPlacementCollapse();
        }

        private void OnDisable()
        {
            VillaDelChef.Core.GameEvents.OnExpansionUnlocked -= RefreshExpansion;
            VillaDelChef.Core.GameEvents.OnBuildModeToggled -= HandleBuildModeToggled;
            VillaDelChef.Core.GameEvents.OnCoinsChanged -= HandleCoinsChanged;
            VillaDelChef.Core.GameEvents.OnLevelUp -= HandleLevelUp;
            if (contextualBar != null && contextualBar.activeSelf)
            {
                contextualBar.SetActive(false);
            }
        }

        private void HandleLevelUp(int _)
        {
            bool open = panelRoot != null ? panelRoot.activeInHierarchy : gameObject.activeInHierarchy;
            if (open && itemsContainer != null)
            {
                PopulateCatalog();
            }
        }

        private void HandleCoinsChanged(int _)
        {
            bool open = panelRoot != null ? panelRoot.activeInHierarchy : gameObject.activeInHierarchy;
            if (open && itemsContainer != null)
            {
                PopulateCatalog();
            }
        }

        private void RefreshExpansion(ExpansionSO expansion)
        {
            if (expansion != null && expansion.expansionID == "exp_crops" && itemsContainer != null)
                PopulateCatalog();
        }

        private void HandleBuildModeToggled(bool active)
        {
            if (BuildManager.Instance is var buildManagerRef && buildManagerRef != null) buildManagerRef.RefreshBuildGridOverlay();
            if (active)
            {
                PopulateCatalog();
            }
        }

        private void Start()
        {
            if (catalogItems == null || catalogItems.Count == 0)
            {
                catalogItems = new List<FurnitureSO>(Resources.LoadAll<FurnitureSO>("Furniture"));
            }
            if (rotateButton != null)
            {
                rotateButton.onClick.AddListener(OnRotateClicked);
                UIFontHelper.SetupButton(rotateButton);
            }
            if (closeButton != null)
            {
                closeButton.onClick.AddListener(OnCloseClicked);
                UIFontHelper.SetupButton(closeButton);
            }
            if (storageButton != null)
            {
                storageButton.onClick.RemoveListener(OpenStorageTab);
                storageButton.onClick.AddListener(OpenStorageTab);
                UIFontHelper.SetupButton(storageButton);
            }
            
            SetupCategoryTabs();
            // La primera pestaña ya abre el almacén: el botón de respaldo solo hace falta sin pestañas.
            if (storageButton == null && rotateButton != null && tabsContainer == null)
            {
                CreateFallbackStorageButton();
                storageButton.onClick.AddListener(OpenStorageTab);
                UIFontHelper.SetupButton(storageButton);
            }
            PopulateCatalog();
            if (closeButton != null) closeButton.transform.SetAsLastSibling();
        }

        private void SetupCategoryTabs()
        {
            if (panelRoot == null) return;
            if (tabsContainer != null && tabsContainer.childCount > 0) return;

            GameObject tabsGO = new GameObject("CategoryTabs", typeof(RectTransform));
            tabsGO.transform.SetParent(panelRoot.transform, false);
            tabsContainer = tabsGO.transform;

            RectTransform rt = tabsGO.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.04f, 0.88f);
            rt.anchorMax = new Vector2(0.96f, 1.14f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            HorizontalLayoutGroup hlg = tabsGO.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            string[] tabNames = new[] { "📦 ALMACÉN", "✦ DISPONIBLES", "✦ TODOS", "🪑 COMEDOR", "🍳 COCINA", "🪵 PISOS", "🧱 MUROS", "🌱 EXTERIOR" };
            BuildFilter[] filters = new[] { BuildFilter.Almacen, BuildFilter.Disponibles, BuildFilter.Todos, BuildFilter.Comedor, BuildFilter.Cocina, BuildFilter.Pisos, BuildFilter.Muros, BuildFilter.Exterior };

            for (int i = 0; i < tabNames.Length; i++)
            {
                BuildFilter f = filters[i];
                GameObject tabBtnGO = new GameObject($"Tab_{f}");
                tabBtnGO.transform.SetParent(tabsGO.transform, false);

                Image img = tabBtnGO.AddComponent<Image>();
                img.color = (f == currentFilter) ? new Color(0.85f, 0.65f, 0.25f, 0.95f) : new Color(0.25f, 0.18f, 0.12f, 0.90f);

                Button btn = tabBtnGO.AddComponent<Button>();
                btn.targetGraphic = img;
                UIFontHelper.SetupButton(btn, 1.05f, 0.95f);

                GameObject textGO = new GameObject("Label");
                textGO.transform.SetParent(tabBtnGO.transform, false);
                Text t = textGO.AddComponent<Text>();
                t.text = tabNames[i];
                Color tabTextColor = (f == currentFilter) ? new Color(0.15f, 0.10f, 0.05f) : Color.white;
                UIFontHelper.ApplyCozyStyle(t, 14, tabTextColor, true);
                t.alignment = TextAnchor.MiddleCenter;
                t.raycastTarget = false;

                RectTransform trt = textGO.GetComponent<RectTransform>();
                trt.anchorMin = Vector2.zero;
                trt.anchorMax = Vector2.one;
                trt.offsetMin = Vector2.zero;
                trt.offsetMax = Vector2.zero;

                btn.onClick.AddListener(() =>
                {
                    currentFilter = f;
                    RefreshTabsVisuals();
                    PopulateCatalog();
                });
            }
        }

        public void OpenStorageTab()
        {
            if (InventoryUI.IsBlockedByPhoneOrTutorial()) return;
            if (panelRoot != null && !panelRoot.activeSelf) panelRoot.SetActive(true);
            currentFilter = BuildFilter.Almacen;
            RefreshTabsVisuals();
            PopulateCatalog();
            if (closeButton != null) closeButton.transform.SetAsLastSibling();
        }

        private void CreateFallbackStorageButton()
        {
            if (rotateButton == null) return;
            GameObject btnGO = new GameObject("Btn_Almacen");
            btnGO.transform.SetParent(rotateButton.transform.parent, false);

            RectTransform rt = btnGO.AddComponent<RectTransform>();
            RectTransform rotateRt = rotateButton.GetComponent<RectTransform>();
            rt.anchorMin = rotateRt.anchorMin;
            rt.anchorMax = rotateRt.anchorMax;
            rt.pivot = rotateRt.pivot;
            float leftCandidate = rotateRt.anchoredPosition.x - 120f;
            if (leftCandidate >= 8f)
            {
                rt.sizeDelta = new Vector2(110f, rotateRt.sizeDelta.y);
                rt.anchoredPosition = new Vector2(leftCandidate, rotateRt.anchoredPosition.y);
            }
            else
            {
                // Si Rotar está pegado al borde izquierdo, apilar Almacén encima dentro del panel.
                rt.sizeDelta = new Vector2(110f, 36f);
                rt.anchoredPosition = new Vector2(rotateRt.anchoredPosition.x, rotateRt.anchoredPosition.y + rotateRt.sizeDelta.y * 0.5f + 22f);
            }

            Image img = btnGO.AddComponent<Image>();
            img.color = new Color(0.20f, 0.45f, 0.35f, 0.95f);

            storageButton = btnGO.AddComponent<Button>();
            storageButton.targetGraphic = img;

            GameObject tObj = new GameObject("Label");
            tObj.transform.SetParent(btnGO.transform, false);
            RectTransform trt = tObj.AddComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            Text txt = tObj.AddComponent<Text>();
            txt.text = "📦 ALMACÉN";
            UIFontHelper.ApplyCozyStyle(txt, 14, Color.white, true);
            txt.alignment = TextAnchor.MiddleCenter;
            txt.raycastTarget = false;
        }

        private void RefreshTabsVisuals()
        {
            if (tabsContainer == null) return;
            BuildFilter[] filters = new[] { BuildFilter.Almacen, BuildFilter.Disponibles, BuildFilter.Todos, BuildFilter.Comedor, BuildFilter.Cocina, BuildFilter.Pisos, BuildFilter.Muros, BuildFilter.Exterior };

            for (int i = 0; i < tabsContainer.childCount && i < filters.Length; i++)
            {
                Transform child = tabsContainer.GetChild(i);
                Image img = child.GetComponent<Image>();
                Text txt = child.GetComponentInChildren<Text>();
                bool active = (filters[i] == currentFilter);

                if (img != null) img.color = active ? new Color(0.85f, 0.65f, 0.25f, 0.95f) : new Color(0.25f, 0.18f, 0.12f, 0.90f);
                if (txt != null) txt.color = active ? new Color(0.15f, 0.10f, 0.05f) : Color.white;
            }
        }

        private void OnRotateClicked()
        {
            if (BuildManager.Instance is var buildManagerRef && buildManagerRef != null) buildManagerRef.RotateSelection();
        }

        private void OnCloseClicked()
        {
            if (BuildManager.Instance is var buildManagerRef && buildManagerRef != null) buildManagerRef.SetBuildMode(false);
            else if (panelRoot != null) panelRoot.SetActive(false);
        }

        public void PopulateCatalog()
        {
            if(catalogItems==null)catalogItems=new List<FurnitureSO>();
            foreach(var furniture in Resources.LoadAll<FurnitureSO>("Furniture"))
                if(furniture!=null&&!catalogItems.Exists(f=>f!=null&&f.furnitureID==furniture.furnitureID))catalogItems.Add(furniture);
            if (itemsContainer == null) return;

            if (itemsContainer is RectTransform content && content.parent != null)
            {
                if (panelRoot != null && content.parent == panelRoot.transform)
                {
                    var viewport = new GameObject("CatalogViewport", typeof(RectTransform),
                        typeof(Image), typeof(RectMask2D), typeof(ScrollRect))
                        .GetComponent<RectTransform>();
                    viewport.SetParent(content.parent, false);
                    viewport.SetSiblingIndex(content.GetSiblingIndex());
                    viewport.anchorMin = new Vector2(0f, 0.08f);
                    viewport.anchorMax = new Vector2(1f, 0.88f);
                    viewport.offsetMin = new Vector2(145f, 0f);
                    viewport.offsetMax = new Vector2(-145f, 0f);
                    viewport.GetComponent<Image>().color = Color.clear;
                    viewport.GetComponent<ScrollRect>().viewport = viewport;
                    content.SetParent(viewport, false);
                    content.sizeDelta = Vector2.zero;
                }

                ProductCardLayout.ConfigureGrid(content, ProductCardLayout.BuildSize);
                if (content.parent.TryGetComponent<ScrollRect>(out var scroll))
                    scroll.StopMovement();
                // R4: solo volver al tope cuando cambia la categoría; ConfigureGrid ya preserva anchoredPosition.y.
                bool filterChanged = !catalogPopulatedOnce || lastPopulatedFilter != currentFilter;
                if (filterChanged)
                    content.anchoredPosition = Vector2.zero;
                catalogPopulatedOnce = true;
                lastPopulatedFilter = currentFilter;
            }

            // DestroyImmediate compacta la lista de hijos al eliminar cada tarjeta.
            for (int i = itemsContainer.childCount - 1; i >= 0; i--)
            {
                var child = itemsContainer.GetChild(i);
                if (Application.isPlaying)
                    Destroy(child.gameObject);
                else
                    DestroyImmediate(child.gameObject);
            }

            int currentLevel = VillaDelChef.Progression.ProgressionManager.Instance != null 
                ? VillaDelChef.Progression.ProgressionManager.Instance.CurrentLevel 
                : 1;
            var economy = Economy.EconomyManager.Instance;

            var filteredItems = new List<FurnitureSO>();
            foreach (var item in catalogItems)
            {
                if (item != null && MatchesFilter(item, currentFilter) &&
                    (BuildManager.CanPurchaseFurniture(item.furnitureID) || BuildManager.HasPendingFurniture(item.furnitureID)))
                {
                    filteredItems.Add(item);
                }
            }

            // Segregación determinista (VDC-UAT-035): Almacén primero, disponibles después, bloqueados al final
            filteredItems.Sort((a, b) =>
            {
                bool aPending = BuildManager.HasPendingFurniture(a.furnitureID) && BuildManager.GetPendingCount(a.furnitureID) > 0;
                bool bPending = BuildManager.HasPendingFurniture(b.furnitureID) && BuildManager.GetPendingCount(b.furnitureID) > 0;
                if (aPending != bPending) return bPending.CompareTo(aPending);

                bool aLocked = !aPending && (a.unlockLevel > currentLevel);
                bool bLocked = !bPending && (b.unlockLevel > currentLevel);
                if (aLocked != bLocked) return aLocked.CompareTo(bLocked);

                if (a.unlockLevel != b.unlockLevel) return a.unlockLevel.CompareTo(b.unlockLevel);
                return a.cost.CompareTo(b.cost);
            });

            int matchedCount = 0;

            foreach (var item in filteredItems)
            {
                matchedCount++;
                bool hasPending = BuildManager.HasPendingFurniture(item.furnitureID);
                int pendingCount = BuildManager.GetPendingCount(item.furnitureID);
                bool isLocked = !hasPending && (item.unlockLevel > currentLevel);
                bool isUnaffordable = !hasPending && !isLocked && economy != null && !economy.HasCoins(item.cost);

                GameObject card = furnitureCardPrefab != null ? Instantiate(furnitureCardPrefab, itemsContainer) : new GameObject(item.furnitureName);
                if (furnitureCardPrefab == null)
                {
                    card.transform.SetParent(itemsContainer, false);
                    RectTransform crt = card.AddComponent<RectTransform>();
                    crt.sizeDelta = ProductCardLayout.BuildSize;
                    Image cBg = card.AddComponent<Image>();
                    cBg.color = isLocked
                        ? new Color(0.12f, 0.10f, 0.08f, 0.85f)
                        : (hasPending
                            ? new Color(0.14f, 0.28f, 0.20f, 0.95f)
                            : (isUnaffordable
                                ? new Color(0.18f, 0.12f, 0.12f, 0.88f)
                                : new Color(0.20f, 0.16f, 0.12f, 0.92f)));

                    bool isTuliluffy = !string.IsNullOrEmpty(item.furnitureID) && item.furnitureID.StartsWith("decor_tuliluffy_", System.StringComparison.Ordinal);
                    Sprite mysterySprite = (isTuliluffy && isLocked) ? Resources.Load<Sprite>("Decorations/Tuliluffy/tuliluffy_misterio") : null;

                    // Icon
                    GameObject iconGO = new GameObject("Icon");
                    iconGO.transform.SetParent(card.transform, false);
                    RectTransform irt = iconGO.AddComponent<RectTransform>();
                    irt.sizeDelta = new Vector2(48, 48);
                    irt.anchoredPosition = new Vector2(0f, 37f);
                    Image iconImg = iconGO.AddComponent<Image>();
                    // R27: icono canónico con fallback a FurnitureSO/StationSO; si no hay sprite, se oculta la Image.
                    Sprite icon = mysterySprite != null ? mysterySprite : ResolveItemSprite(item);
                    iconImg.sprite = icon;
                    iconImg.enabled = icon != null;
                    iconImg.preserveAspect = true;
                    iconImg.raycastTarget = false;
                    if (isLocked)
                    {
                        iconImg.color = (mysterySprite != null) ? Color.white : new Color(0.5f, 0.5f, 0.5f, 0.65f);
                    }
                    else if (isUnaffordable)
                    {
                        iconImg.color = new Color(0.60f, 0.60f, 0.60f, 0.72f);
                    }

                    // Name
                    GameObject nameGO = new GameObject("NameText", typeof(RectTransform));
                    nameGO.transform.SetParent(card.transform, false);
                    Text nt = nameGO.AddComponent<Text>();
                    nt.text = (isTuliluffy && isLocked) ? "??? (Variante Misteriosa)" : item.furnitureName;
                    UIFontHelper.ApplyCozyStyle(nt, 14, ProductCardLayout.Ink, true);
                    ProductCardLayout.ConfigureName(nt, -14f);

                    // Price / Lock Level Badge / Pending Badge
                    GameObject priceGO = new GameObject("PriceText");
                    priceGO.transform.SetParent(card.transform, false);
                    RectTransform prt = priceGO.AddComponent<RectTransform>();
                    prt.sizeDelta = new Vector2(260, 24);
                    prt.anchoredPosition = new Vector2(0f, -51f);
                    Text pt = priceGO.AddComponent<Text>();
                    pt.alignment = TextAnchor.MiddleCenter;
                    pt.raycastTarget = false;

                    if (hasPending && pendingCount > 0)
                    {
                        pt.text = $"📦 x{pendingCount} en Almacén";
                        UIFontHelper.ApplyCozyStyle(pt, 14, new Color(0.35f, 0.95f, 0.55f), true);
                    }
                    else if (isLocked)
                    {
                        pt.text = isTuliluffy ? $"🔒 Nivel {item.unlockLevel}" : $"🔒 Nivel {item.unlockLevel}";
                        UIFontHelper.ApplyCozyStyle(pt, 14, new Color(0.95f, 0.4f, 0.4f), true);
                    }
                    else if (isUnaffordable)
                    {
                        pt.text = $"{Economy.ChileanCurrency.Format(item.cost)} (Sin fondos)";
                        UIFontHelper.ApplyCozyStyle(pt, 14, new Color(0.95f, 0.45f, 0.45f), true);
                    }
                    else
                    {
                        pt.text = Economy.ChileanCurrency.Format(item.cost);
                        UIFontHelper.ApplyCozyStyle(pt, 14, new Color(1f, 0.85f, 0.35f), true);
                    }
                }

                Button selectBtn = card.GetComponent<Button>();
                if (selectBtn == null) selectBtn = card.AddComponent<Button>();
                UIFontHelper.SetupButton(selectBtn, 1.06f, 0.94f);
                selectBtn.onClick.AddListener(() =>
                {
                    if (isLocked)
                    {
                        bool isTul = !string.IsNullOrEmpty(item.furnitureID) && item.furnitureID.StartsWith("decor_tuliluffy_", System.StringComparison.Ordinal);
                        string msg = isTul 
                            ? $"¡Alcanza el Nivel {item.unlockLevel} para descubrir esta variante de Tuliluffy!"
                            : $"¡Requiere Nivel {item.unlockLevel}!";
                        if (FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.Show(msg, Vector3.zero, new Color(1f, 0.84f, 0.40f));
                        return;
                    }
                    if (BuildManager.Instance is var buildManagerRef && buildManagerRef != null) buildManagerRef.SelectFurnitureToBuild(item);
                });
            }

            if (currentFilter == BuildFilter.Almacen && matchedCount == 0)
            {
                GameObject emptyMsg = new GameObject("AlmacenVacioMsg");
                emptyMsg.transform.SetParent(itemsContainer, false);
                RectTransform emRt = emptyMsg.AddComponent<RectTransform>();
                emRt.anchorMin = new Vector2(0f, 1f);
                emRt.anchorMax = new Vector2(1f, 1f);
                emRt.pivot = new Vector2(0.5f, 1f);
                emRt.anchoredPosition = new Vector2(0f, -8f);
                emRt.sizeDelta = new Vector2(-24f, 120f);
                // R5: fuera del GridLayoutGroup para que no se recorte al tamaño de celda.
                emptyMsg.AddComponent<LayoutElement>().ignoreLayout = true;
                Image emBg = emptyMsg.AddComponent<Image>();
                emBg.color = new Color(0.18f, 0.14f, 0.10f, 0.92f);
                GameObject tObj = new GameObject("Text");
                tObj.transform.SetParent(emptyMsg.transform, false);
                RectTransform trt = tObj.AddComponent<RectTransform>();
                trt.anchorMin = Vector2.zero;
                trt.anchorMax = Vector2.one;
                trt.offsetMin = new Vector2(12, 6);
                trt.offsetMax = new Vector2(-12, -6);
                Text emTxt = tObj.AddComponent<Text>();
                bool cityAllowed = CityAccessConfig.IsCityAccessAllowed(out _);
                string cityHint = cityAllowed
                    ? "comprarlos en las tiendas de la plaza."
                    : "comprarlos en la tienda del teléfono.";
                emTxt.text = "📦 Tu almacén de objetos está vacío.\n\nPuedes almacenar mesas, sillas, puertas, pisos o muros con el botón 'Almacenar' o " + cityHint;
                UIFontHelper.ApplyCozyStyle(emTxt, 14, new Color(0.95f, 0.90f, 0.80f), true);
                emTxt.alignment = TextAnchor.MiddleCenter;
            }

            if (closeButton != null)
            {
                closeButton.transform.SetAsLastSibling();
            }
        }

        private void Update()
        {
            bool open = panelRoot != null ? panelRoot.activeInHierarchy : gameObject.activeInHierarchy;
            if (open && EscapeRouter.TryConsume(EscapePriority.Panel))
            {
                var bm = BuildManager.Instance;
                if (bm != null && bm.isBuildMode && (bm.selectedFurniture != null || bm.IsMovingExistingObject))
                {
                    bm.CancelSelection();
                }
                else
                {
                    OnCloseClicked();
                }
                return;
            }
            if (!open && (BuildManager.Instance == null || !BuildManager.Instance.isBuildMode))
            {
                if (contextualBar != null && contextualBar.activeSelf) contextualBar.SetActive(false);
                return;
            }
            SyncCatalogPlacementCollapse();
            UpdateContextualBar();
        }

        private bool catalogCollapsedForPlacement;
        private Color cachedPanelColor = new Color(0.10f, 0.10f, 0.14f, 0.95f);
        private bool hasCachedPanelColor;

        private void SyncCatalogPlacementCollapse()
        {
            var bm = BuildManager.Instance;
            bool shouldCollapse = bm != null && bm.isBuildMode &&
                (bm.selectedFurniture != null || bm.IsMovingExistingObject);
            if (shouldCollapse == catalogCollapsedForPlacement) return;
            catalogCollapsedForPlacement = shouldCollapse;

            if (itemsContainer != null)
            {
                Transform viewportRoot = itemsContainer.parent != null && itemsContainer.parent != panelRoot?.transform
                    ? itemsContainer.parent
                    : itemsContainer;
                if (viewportRoot != null) viewportRoot.gameObject.SetActive(!shouldCollapse);
            }
            if (tabsContainer != null)
            {
                tabsContainer.gameObject.SetActive(!shouldCollapse);
            }
            if (panelRoot != null && panelRoot.TryGetComponent<Image>(out var panelBg))
            {
                if (!hasCachedPanelColor)
                {
                    cachedPanelColor = panelBg.color;
                    hasCachedPanelColor = true;
                }
                panelBg.color = shouldCollapse ? Color.clear : cachedPanelColor;
                panelBg.raycastTarget = !shouldCollapse;
            }
        }

        private static Sprite ResolveItemSprite(FurnitureSO item)
        {
            if (item == null) return null;
            if (item.shopIcon != null) return item.shopIcon;
            if (item.spriteFront != null) return item.spriteFront;
            Sprite directional = item.GetDirectionalSprite(0, out _);
            if (directional != null) return directional;
            if (item.prefab != null)
            {
                var sr = item.prefab.GetComponentInChildren<SpriteRenderer>(true);
                if (sr != null && sr.sprite != null) return sr.sprite;
            }
            if (item.useExplicitCookingStation)
            {
                var stations = Resources.LoadAll<StationSO>("Stations");
                for (int i = 0; i < stations.Length; i++)
                {
                    var st = stations[i];
                    if (st != null && st.stationType == item.cookingStationType)
                    {
                        if (st.icon != null) return st.icon;
                        if (st.spriteFront != null) return st.spriteFront;
                    }
                }
            }
            return null;
        }

        private static bool IsEscapePressed()
        {
            return EscapeRouter.IsEscapePressedThisFrame();
        }

        private GameObject contextualBar;

        private void UpdateContextualBar()
        {
            bool isMoving = BuildManager.Instance != null && BuildManager.Instance.IsMovingExistingObject;
            if (!isMoving)
            {
                if (contextualBar != null && contextualBar.activeSelf)
                {
                    contextualBar.SetActive(false);
                }
                return;
            }

            if (contextualBar == null)
            {
                Canvas canvas = GetComponentInParent<Canvas>();
                if (canvas == null) return;

                contextualBar = new GameObject("Build_ContextualBar");
                // P3: mismo espacio que el BuildPanel (safe area) para no tapar la fila de pestañas.
                Transform barParent = panelRoot != null && panelRoot.transform.parent != null
                    ? panelRoot.transform.parent
                    : canvas.transform;
                contextualBar.transform.SetParent(barParent, false);

                RectTransform rt = contextualBar.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0f);
                rt.anchorMax = new Vector2(0.5f, 0f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.sizeDelta = new Vector2(440f, 52f);
                // Las pestañas del panel (170 px de alto) ocupan hasta y = 190.4; la barra va por encima.
                rt.anchoredPosition = new Vector2(0f, 200f);

                Image bg = contextualBar.AddComponent<Image>();
                bg.color = new Color(0.12f, 0.08f, 0.05f, 0.94f);

                HorizontalLayoutGroup hlg = contextualBar.AddComponent<HorizontalLayoutGroup>();
                hlg.spacing = 8;
                hlg.padding = new RectOffset(8, 8, 6, 6);
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = true;
                hlg.childForceExpandHeight = true;

                // 1. Botón Almacenar
                GameObject storeBtnGO = new GameObject("Btn_Almacenar");
                storeBtnGO.transform.SetParent(contextualBar.transform, false);
                Image storeImg = storeBtnGO.AddComponent<Image>();
                storeImg.color = new Color(0.18f, 0.48f, 0.32f, 0.95f);
                Button storeBtn = storeBtnGO.AddComponent<Button>();
                UIFontHelper.SetupButton(storeBtn, 1.05f, 0.95f);
                NewContextButtonText(storeBtnGO, "📦 ALMACENAR");
                storeBtn.onClick.AddListener(() =>
                {
                    if (BuildManager.Instance is var buildManagerRef && buildManagerRef != null) buildManagerRef.StoreCurrentMovingObject();
                });

                // 2. Botón Vender
                GameObject sellBtnGO = new GameObject("Btn_Vender");
                sellBtnGO.transform.SetParent(contextualBar.transform, false);
                Image sellImg = sellBtnGO.AddComponent<Image>();
                sellImg.color = new Color(0.65f, 0.40f, 0.15f, 0.95f);
                Button sellBtn = sellBtnGO.AddComponent<Button>();
                UIFontHelper.SetupButton(sellBtn, 1.05f, 0.95f);
                NewContextButtonText(sellBtnGO, "💰 VENDER");
                sellBtn.onClick.AddListener(() =>
                {
                    if (BuildManager.Instance is var buildManagerRef2 && buildManagerRef2 != null) buildManagerRef2.SellCurrentMovingObject();
                });

                // 3. Botón Cancelar
                GameObject cancelBtnGO = new GameObject("Btn_Cancelar");
                cancelBtnGO.transform.SetParent(contextualBar.transform, false);
                Image cancelImg = cancelBtnGO.AddComponent<Image>();
                cancelImg.color = new Color(0.45f, 0.18f, 0.18f, 0.95f);
                Button cancelBtn = cancelBtnGO.AddComponent<Button>();
                UIFontHelper.SetupButton(cancelBtn, 1.05f, 0.95f);
                NewContextButtonText(cancelBtnGO, "✕ CANCELAR");
                cancelBtn.onClick.AddListener(() =>
                {
                    if (BuildManager.Instance is var buildManagerRef3 && buildManagerRef3 != null) buildManagerRef3.CancelSelection();
                });
            }

            if (!contextualBar.activeSelf)
            {
                contextualBar.SetActive(true);
            }
        }

        private Text NewContextButtonText(GameObject parent, string text)
        {
            GameObject txtGO = new GameObject("Text");
            txtGO.transform.SetParent(parent.transform, false);
            RectTransform trt = txtGO.AddComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            Text t = txtGO.AddComponent<Text>();
            t.text = text;
            UIFontHelper.ApplyCozyStyle(t, 14, Color.white, true);
            t.alignment = TextAnchor.MiddleCenter;
            t.raycastTarget = false;
            return t;
        }

        private bool MatchesFilter(FurnitureSO item, BuildFilter filter)
        {
            switch (filter)
            {
                case BuildFilter.Almacen:
                    return BuildManager.HasPendingFurniture(item.furnitureID) && BuildManager.GetPendingCount(item.furnitureID) > 0;
                case BuildFilter.Disponibles:
                    int curLvl = VillaDelChef.Progression.ProgressionManager.Instance != null 
                        ? VillaDelChef.Progression.ProgressionManager.Instance.CurrentLevel 
                        : 1;
                    bool hasPend = BuildManager.HasPendingFurniture(item.furnitureID);
                    return hasPend || (item.unlockLevel <= curLvl);
                case BuildFilter.Todos:
                    return true;
                case BuildFilter.Comedor:
                    return item.category == FurnitureCategory.Mesa || item.category == FurnitureCategory.Silla;
                case BuildFilter.Cocina:
                    return KitchenModuleRules.IsKitchen(item);
                case BuildFilter.Pisos:
                    return item.category == FurnitureCategory.Piso;
                case BuildFilter.Muros:
                    return item.category == FurnitureCategory.Pared || KitchenModuleRules.IsDoor(item);
                case BuildFilter.Exterior:
                    return item.category == FurnitureCategory.Decoracion && !KitchenModuleRules.IsKitchen(item) && !KitchenModuleRules.IsDoor(item) || item.category == FurnitureCategory.Sembradero;
                default:
                    return true;
            }
        }
    }
}
