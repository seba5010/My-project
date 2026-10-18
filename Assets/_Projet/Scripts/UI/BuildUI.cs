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

        public enum BuildFilter
        {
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
            rt.anchorMin = new Vector2(0.12f, 0.88f);
            rt.anchorMax = new Vector2(0.85f, 1.12f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            HorizontalLayoutGroup hlg = tabsGO.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            string[] tabNames = new[] { "✦ TODOS", "🪑 COMEDOR", "🍳 COCINA", "🪵 PISOS", "🧱 MUROS", "🌱 EXTERIOR" };
            BuildFilter[] filters = new[] { BuildFilter.Todos, BuildFilter.Comedor, BuildFilter.Cocina, BuildFilter.Pisos, BuildFilter.Muros, BuildFilter.Exterior };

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

        private void RefreshTabsVisuals()
        {
            if (tabsContainer == null) return;
            BuildFilter[] filters = new[] { BuildFilter.Todos, BuildFilter.Comedor, BuildFilter.Cocina, BuildFilter.Pisos, BuildFilter.Muros, BuildFilter.Exterior };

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

            foreach (var item in catalogItems)
            {
                if (item == null) continue;
                if (!MatchesFilter(item, currentFilter)) continue;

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
                        : (hasPending ? new Color(0.14f, 0.24f, 0.18f, 0.95f) : new Color(0.20f, 0.16f, 0.12f, 0.92f));

                    // Icon
                    GameObject iconGO = new GameObject("Icon");
                    iconGO.transform.SetParent(card.transform, false);
                    RectTransform irt = iconGO.AddComponent<RectTransform>();
                    irt.anchorMin = new Vector2(0.5f, 0.62f);
                    irt.anchorMax = new Vector2(0.5f, 0.62f);
                    irt.sizeDelta = new Vector2(64, 64);
                    Image iconImg = iconGO.AddComponent<Image>();
                    iconImg.sprite = item.shopIcon;
                    iconImg.preserveAspect = true;
                    iconImg.raycastTarget = false;
                    if (isLocked) iconImg.color = new Color(0.5f, 0.5f, 0.5f, 0.65f);

                    // Name
                    GameObject nameGO = new GameObject("NameText");
                    nameGO.transform.SetParent(card.transform, false);
                    RectTransform nrt = nameGO.AddComponent<RectTransform>();
                    nrt.anchorMin = new Vector2(0f, 0.22f);
                    nrt.anchorMax = new Vector2(1f, 0.38f);
                    nrt.offsetMin = Vector2.zero;
                    nrt.offsetMax = Vector2.zero;
                    Text nt = nameGO.AddComponent<Text>();
                    nt.text = item.furnitureName;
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
                        pt.text = $"x{pendingCount} Pendiente";
                        UIFontHelper.ApplyCozyStyle(pt, 12, new Color(0.4f, 0.95f, 0.45f), true);
                    }
                    else if (isLocked)
                    {
                        pt.text = $"🔒 Nivel {item.unlockLevel}";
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
                        FloatingTextManager.Instance?.Show($"¡Requiere Nivel {item.unlockLevel}!", Vector3.zero, Color.red);
                        return;
                    }
                    BuildManager.Instance?.SelectFurnitureToBuild(item);
                });
            }
        }

        private bool MatchesFilter(FurnitureSO item, BuildFilter filter)
        {
            switch (filter)
            {
                case BuildFilter.Todos:
                    return true;
                case BuildFilter.Comedor:
                    return item.category == FurnitureCategory.Mesa || item.category == FurnitureCategory.Silla;
                case BuildFilter.Cocina:
                    return KitchenModuleRules.IsKitchen(item);
                case BuildFilter.Pisos:
                    return item.category == FurnitureCategory.Piso;
                case BuildFilter.Muros:
                    return item.category == FurnitureCategory.Pared;
                case BuildFilter.Exterior:
                    return item.category == FurnitureCategory.Decoracion&&!KitchenModuleRules.IsKitchen(item) || item.category == FurnitureCategory.Sembradero;
                default:
                    return true;
            }
        }
    }
}

