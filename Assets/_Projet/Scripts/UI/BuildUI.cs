using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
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
            VillaDelChef.Core.GameEvents.OnBuildModeToggled += HandleBuildModeToggled;
        }

        private void OnDisable()
        {
            VillaDelChef.Core.GameEvents.OnBuildModeToggled -= HandleBuildModeToggled;
        }

        private void HandleBuildModeToggled(bool active)
        {
            BuildManager.Instance?.RefreshBuildGridOverlay();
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
            if (storageButton == null && rotateButton != null)
            {
                CreateFallbackStorageButton();
            }
            if (storageButton != null)
            {
                storageButton.onClick.RemoveListener(OpenStorageTab);
                storageButton.onClick.AddListener(OpenStorageTab);
                UIFontHelper.SetupButton(storageButton);
            }
            
            SetupCategoryTabs();
            PopulateCatalog();
        }

        private void SetupCategoryTabs()
        {
            if (panelRoot == null) return;
            if (tabsContainer != null && tabsContainer.childCount > 0) return;

            GameObject tabsGO = new GameObject("CategoryTabs");
            tabsGO.transform.SetParent(panelRoot.transform, false);
            tabsContainer = tabsGO.transform;

            RectTransform rt = tabsGO.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.08f, 0.88f);
            rt.anchorMax = new Vector2(0.92f, 1.12f);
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
                UIFontHelper.ApplyCozyStyle(t, 13, tabTextColor, true);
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
            if (panelRoot != null && !panelRoot.activeSelf) panelRoot.SetActive(true);
            currentFilter = BuildFilter.Almacen;
            RefreshTabsVisuals();
            PopulateCatalog();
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
            rt.sizeDelta = new Vector2(110f, rotateRt.sizeDelta.y);
            rt.anchoredPosition = new Vector2(rotateRt.anchoredPosition.x - 120f, rotateRt.anchoredPosition.y);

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
            UIFontHelper.ApplyCozyStyle(txt, 13, Color.white, true);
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
            BuildManager.Instance?.RotateSelection();
        }

        private void OnCloseClicked()
        {
            BuildManager.Instance?.SetBuildMode(false);
        }

        public void PopulateCatalog()
        {
            if(catalogItems==null)catalogItems=new List<FurnitureSO>();
            foreach(var furniture in Resources.LoadAll<FurnitureSO>("Furniture"))
                if(furniture!=null&&!catalogItems.Exists(f=>f!=null&&f.furnitureID==furniture.furnitureID))catalogItems.Add(furniture);
            if (itemsContainer == null) return;

            foreach (Transform child in itemsContainer)
            {
                Destroy(child.gameObject);
            }

            int currentLevel = VillaDelChef.Progression.ProgressionManager.Instance != null 
                ? VillaDelChef.Progression.ProgressionManager.Instance.CurrentLevel 
                : 1;

            var filteredItems = new List<FurnitureSO>();
            foreach (var item in catalogItems)
            {
                if (item != null && MatchesFilter(item, currentFilter))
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

                GameObject card = furnitureCardPrefab != null ? Instantiate(furnitureCardPrefab, itemsContainer) : new GameObject(item.furnitureName);
                if (furnitureCardPrefab == null)
                {
                    card.transform.SetParent(itemsContainer, false);
                    RectTransform crt = card.AddComponent<RectTransform>();
                    crt.sizeDelta = new Vector2(130, 130);
                    Image cBg = card.AddComponent<Image>();
                    cBg.color = isLocked 
                        ? new Color(0.12f, 0.10f, 0.08f, 0.85f)
                        : (hasPending ? new Color(0.14f, 0.28f, 0.20f, 0.95f) : new Color(0.20f, 0.16f, 0.12f, 0.92f));

                    bool isTuliluffy = !string.IsNullOrEmpty(item.furnitureID) && item.furnitureID.StartsWith("decor_tuliluffy_", System.StringComparison.Ordinal);
                    Sprite mysterySprite = (isTuliluffy && isLocked) ? Resources.Load<Sprite>("Decorations/Tuliluffy/tuliluffy_misterio") : null;

                    // Icon
                    GameObject iconGO = new GameObject("Icon");
                    iconGO.transform.SetParent(card.transform, false);
                    RectTransform irt = iconGO.AddComponent<RectTransform>();
                    irt.anchorMin = new Vector2(0.5f, 0.62f);
                    irt.anchorMax = new Vector2(0.5f, 0.62f);
                    irt.sizeDelta = new Vector2(64, 64);
                    Image iconImg = iconGO.AddComponent<Image>();
                    iconImg.sprite = (mysterySprite != null) ? mysterySprite : item.shopIcon;
                    iconImg.preserveAspect = true;
                    iconImg.raycastTarget = false;
                    if (isLocked)
                    {
                        iconImg.color = (mysterySprite != null) ? Color.white : new Color(0.5f, 0.5f, 0.5f, 0.65f);
                    }

                    // Name
                    GameObject nameGO = new GameObject("NameText");
                    nameGO.transform.SetParent(card.transform, false);
                    RectTransform nrt = nameGO.AddComponent<RectTransform>();
                    nrt.anchorMin = new Vector2(0f, 0.22f);
                    nrt.anchorMax = new Vector2(1f, 0.38f);
                    nrt.offsetMin = Vector2.zero;
                    nrt.offsetMax = Vector2.zero;
                    Text nt = nameGO.AddComponent<Text>();
                    nt.text = (isTuliluffy && isLocked) ? "??? (Variante Misteriosa)" : item.furnitureName;
                    Color nameColor = isLocked ? new Color(0.6f, 0.55f, 0.5f) : new Color(0.95f, 0.90f, 0.80f);
                    UIFontHelper.ApplyCozyStyle(nt, 11, nameColor, true);
                    nt.alignment = TextAnchor.MiddleCenter;
                    nt.raycastTarget = false;

                    // Price / Lock Level Badge / Pending Badge
                    GameObject priceGO = new GameObject("PriceText");
                    priceGO.transform.SetParent(card.transform, false);
                    RectTransform prt = priceGO.AddComponent<RectTransform>();
                    prt.anchorMin = new Vector2(0f, 0.04f);
                    prt.anchorMax = new Vector2(1f, 0.20f);
                    prt.offsetMin = Vector2.zero;
                    prt.offsetMax = Vector2.zero;
                    Text pt = priceGO.AddComponent<Text>();
                    pt.alignment = TextAnchor.MiddleCenter;
                    pt.raycastTarget = false;

                    if (hasPending && pendingCount > 0)
                    {
                        pt.text = $"📦 x{pendingCount} en Almacén";
                        UIFontHelper.ApplyCozyStyle(pt, 12, new Color(0.35f, 0.95f, 0.55f), true);
                    }
                    else if (isLocked)
                    {
                        pt.text = isTuliluffy ? $"🔒 Nivel {item.unlockLevel}" : $"🔒 Nivel {item.unlockLevel}";
                        UIFontHelper.ApplyCozyStyle(pt, 12, new Color(0.95f, 0.4f, 0.4f), true);
                    }
                    else
                    {
                        pt.text = Economy.ChileanCurrency.FormatCompact(item.cost);
                        UIFontHelper.ApplyCozyStyle(pt, 12, new Color(1f, 0.85f, 0.35f), true);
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
                        FloatingTextManager.Instance?.Show(msg, Vector3.zero, new Color(1f, 0.84f, 0.40f));
                        return;
                    }
                    BuildManager.Instance?.SelectFurnitureToBuild(item);
                });
            }

            if (currentFilter == BuildFilter.Almacen && matchedCount == 0)
            {
                GameObject emptyMsg = new GameObject("AlmacenVacioMsg");
                emptyMsg.transform.SetParent(itemsContainer, false);
                RectTransform emRt = emptyMsg.AddComponent<RectTransform>();
                emRt.sizeDelta = new Vector2(460, 90);
                Image emBg = emptyMsg.AddComponent<Image>();
                emBg.color = new Color(0.18f, 0.14f, 0.10f, 0.92f);
                GameObject tObj = new GameObject("Text");
                tObj.transform.SetParent(emptyMsg.transform, false);
                RectTransform trt = tObj.AddComponent<RectTransform>();
                trt.anchorMin = Vector2.zero;
                trt.anchorMax = Vector2.one;
                trt.offsetMin = new Vector2(12, 8);
                trt.offsetMax = new Vector2(-12, -8);
                Text emTxt = tObj.AddComponent<Text>();
                emTxt.text = "📦 Tu almacén de objetos está vacío.\n\nPuedes almacenar mesas, sillas, puertas, pisos o muros con el botón 'Almacenar' o comprarlos en las tiendas de la plaza.";
                UIFontHelper.ApplyCozyStyle(emTxt, 13, new Color(0.95f, 0.90f, 0.80f), true);
                emTxt.alignment = TextAnchor.MiddleCenter;
            }
        }

        private void Update()
        {
            UpdateContextualBar();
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
                contextualBar.transform.SetParent(canvas.transform, false);

                RectTransform rt = contextualBar.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0f);
                rt.anchorMax = new Vector2(0.5f, 0f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.sizeDelta = new Vector2(440f, 52f);
                rt.anchoredPosition = new Vector2(0f, 135f);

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
                    BuildManager.Instance?.StoreCurrentMovingObject();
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
                    BuildManager.Instance?.SellCurrentMovingObject();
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
                    BuildManager.Instance?.CancelSelection();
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
            UIFontHelper.ApplyCozyStyle(t, 13, Color.white, true);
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

