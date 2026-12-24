using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    public enum MicrowaveTab
    {
        Recalentar = 0,
        Descongelar = 1,
        GuardarMostrador = 2
    }

    /// <summary>
    /// Interfaz de usuario para la estación de Microondas Digital.
    /// Permite recalentar platillos fríos conservados, descongelar carnes y verduras en 1 segundo,
    /// y enviar comida sobrante del mostrador al refrigerador para que nunca se desperdicie.
    /// </summary>
    public class MicrowaveUI : MonoBehaviour
    {
        public static MicrowaveUI Instance { get; private set; }

        private GameObject panelRoot;
        private CanvasGroup canvasGroup;
        private Text titleText;
        private Text subtitleText;
        private Transform contentContainer;
        private MicrowaveTab currentTab = MicrowaveTab.Recalentar;
        private MicrowaveStation activeStation;

        private Button btnTabRecalentar;
        private Button btnTabDescongelar;
        private Button btnTabGuardar;
        private Button btnClose;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            EnsureUIHierarchy();
            GameEvents.OnDishStoredInCold += HandleDishStored;
            GameEvents.OnDishReheated += HandleDishReheated;
            GameEvents.OnFoodDefrostedInMicrowave += HandleFoodDefrosted;
            GameEvents.OnColdStorageUpdated += HandleColdStorageUpdated;

            if (panelRoot != null) panelRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            GameEvents.OnDishStoredInCold -= HandleDishStored;
            GameEvents.OnDishReheated -= HandleDishReheated;
            GameEvents.OnFoodDefrostedInMicrowave -= HandleFoodDefrosted;
            GameEvents.OnColdStorageUpdated -= HandleColdStorageUpdated;
        }

        private void HandleDishStored(Save.StoredPreparedDishEntry entry) => RefreshCurrentTab();
        private void HandleDishReheated(RecipeSO recipe, bool frozen) => RefreshCurrentTab();
        private void HandleFoodDefrosted(string fId, string tId) => RefreshCurrentTab();
        private void HandleColdStorageUpdated() => RefreshCurrentTab();

        public void OpenForMicrowave(MicrowaveStation station, MicrowaveTab tab = MicrowaveTab.Recalentar)
        {
            VillaDelChef.Cooking.ApplianceWorkstation.Ensure(station).Interact();

        }

        public void Close()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            activeStation = null;
        }

        public void RefreshCurrentTab()
        {
            if (panelRoot == null || !panelRoot.activeSelf) return;

            ClearContent();

            switch (currentTab)
            {
                case MicrowaveTab.Recalentar:
                    titleText.text = "♨️ Microondas: Recalentar Platillos Fríos";
                    subtitleText.text = "Devuelve a tus platillos refrigerados su calor óptimo, volutas de vapor humeante y el 100% de su valor comercial.";
                    PopulateReheatTab();
                    break;

                case MicrowaveTab.Descongelar:
                    titleText.text = "⚡ Microondas: Descongelamiento Rápido";
                    subtitleText.text = "Descongela carnes y verduras ultracongeladas al instante (1.4s) para cocinarlas de inmediato en hornos y fogones.";
                    PopulateDefrostTab();
                    break;

                case MicrowaveTab.GuardarMostrador:
                    titleText.text = "❄️ Conservar Sobrantes en Frío";
                    subtitleText.text = "¿Se fue un cliente y quedó un plato en el mostrador? Guárdalo en el refrigerador o congelador para no perderlo.";
                    PopulateCounterLeftoversTab();
                    break;
            }
        }

        private void ClearContent()
        {
            if (contentContainer == null) return;
            for (int i = contentContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(contentContainer.GetChild(i).gameObject);
            }
        }

        private void PopulateReheatTab()
        {
            if (PreservationManager.Instance == null) return;

            var storedDishes = PreservationManager.Instance.GetStoredDishes();
            if (storedDishes == null || storedDishes.Count == 0)
            {
                CreateEmptyMessage("No tienes platillos guardados en frío.\nSi un cliente se va y queda un plato en el mostrador, guárdalo aquí desde la pestaña 'Conservar Sobrantes'.");
                return;
            }

            // H-17: solo ofrecer recalentar lo que CanReheatPreparedDish acepta
            // (frío/descongelado y con recalentados disponibles).
            long nowUtc = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var reheatable = new List<StoredPreparedDishEntry>();
            foreach (var entry in storedDishes)
            {
                if (PreservationManager.CanReheatPreparedDish(entry, nowUtc)) reheatable.Add(entry);
            }
            if (reheatable.Count == 0)
            {
                CreateEmptyMessage("Ningún platillo puede recalentarse ahora.\nLos congelados deben descongelarse primero y los ya recalentados deben enfriarse.");
                return;
            }

            // Botón de recalentado por lote si hay más de 1 platillo listo para recalentar
            if (reheatable.Count > 1)
            {
                CreateActionCard(
                    null,
                    "♨️ Recalentar Todos los Platillos",
                    $"Restaura simultáneamente los {reheatable.Count} platos conservados en frío y déjalos humeantes para servir.",
                    "♨️ Calentar Todos",
                    new Color(0.95f, 0.55f, 0.15f),
                    () =>
                    {
                        var list = new System.Collections.Generic.List<StoredPreparedDishEntry>(reheatable);
                        foreach (var entry in list)
                        {
                            DeliveryCounter.TryReheatToCounter(entry);
                        }
                        RefreshCurrentTab();
                    }
                );
            }

            for (int i = 0; i < reheatable.Count; i++)
            {
                var entry = reheatable[i];
                RecipeSO recipe = Resources.Load<RecipeSO>($"Recipes/{entry.recipeID}");
                if (recipe != null)
                {
                    string stateDesc = entry.isFrozen ? "🧊 Ultracongelado (0% Deterioro)" : "❄️ Refrigerado (Frío)";
                    string dressingText = !string.IsNullOrEmpty(entry.appliedDressingID) ? " | Con aderezo especial" : "";

                    CreateActionCard(
                        recipe.finishedDishSprite != null ? recipe.finishedDishSprite : recipe.icon,
                        recipe.recipeName,
                        $"{stateDesc}{dressingText}\n¡Restaura volutas de vapor y sirve al siguiente comensal!",
                        "♨️ Calentar al Vapor (2s)",
                        new Color(0.95f, 0.55f, 0.15f),
                        () =>
                        {
                            if (activeStation != null)
                            {
                                activeStation.StartReheatingRoutine(entry, RefreshCurrentTab);
                            }
                            else
                            {
                                DeliveryCounter.TryReheatToCounter(entry);
                                RefreshCurrentTab();
                            }
                        }
                    );
                }
            }
        }

        private void PopulateDefrostTab()
        {
            if (InventoryManager.Instance == null) return;

            var frozenItems = new System.Collections.Generic.HashSet<string>(new[]
            {
                "ing_vacuno_congelado", "ing_cerdo_congelado", "ing_pollo_congelado",
                "ing_tomate_congelado", "ing_choclo_congelado", "ing_palta_congelada",
                "ing_cebolla_congelada", "ing_lettuce_congelada", "ing_papa_congelada", "ing_zapallo_congelado"
            });

            if (InventoryManager.Instance != null)
            {
                foreach (var pair in InventoryManager.Instance.GetAllItems())
                {
                    if (pair.Value > 0)
                    {
                        if (pair.Key.Contains("congelad"))
                        {
                            frozenItems.Add(pair.Key);
                        }
                        else
                        {
                            IngredientSO ing = Resources.Load<IngredientSO>($"Ingredients/{pair.Key}");
                            if (ing != null && (ing.preservationState == PreservationState.Congelado || ing.thawedVariant != null))
                            {
                                frozenItems.Add(pair.Key);
                            }
                        }
                    }
                }
            }

            var availableFrozen = new System.Collections.Generic.List<string>();
            foreach (var fId in frozenItems)
            {
                if (InventoryManager.Instance.GetItemCount(fId) > 0)
                {
                    availableFrozen.Add(fId);
                }
            }

            if (availableFrozen.Count > 1)
            {
                int totalUnits = 0;
                foreach (var fId in availableFrozen) totalUnits += InventoryManager.Instance.GetItemCount(fId);

                CreateActionCard(
                    null,
                    "⚡ Descongelar Todo el Inventario",
                    $"Descongela en una sola ráfaga rápida los {totalUnits} insumos ({availableFrozen.Count} tipos) para dejarlos listos para cocinar.",
                    "⚡ Descongelar Todo",
                    new Color(0.15f, 0.75f, 0.95f),
                    () =>
                    {
                        foreach (var fId in availableFrozen)
                        {
                            int count = InventoryManager.Instance != null ? InventoryManager.Instance.GetItemCount(fId) : 0;
                            if (count > 0)
                            {
                                if (PreservationManager.Instance is var preservationManagerRef && preservationManagerRef != null) preservationManagerRef.QuickDefrostInMicrowave(fId, count);
                            }
                        }
                        RefreshCurrentTab();
                    }
                );
            }

            bool foundAny = false;
            foreach (var fId in availableFrozen)
            {
                int count = InventoryManager.Instance.GetItemCount(fId);
                if (count > 0)
                {
                    foundAny = true;
                    IngredientSO fIng = Resources.Load<IngredientSO>($"Ingredients/{fId}");
                    string ingName = fIng != null ? fIng.ingredientName : fId;
                    Sprite icon = fIng != null ? fIng.icon : null;

                    string localFId = fId;
                    CreateActionCard(
                        icon,
                        ingName,
                        $"En inventario: {count} un. congeladas.\nDescongelar para usar en recetas calientes de inmediato.",
                        "⚡ Descongelar Rápido (1s)",
                        new Color(0.15f, 0.75f, 0.95f),
                        () =>
                        {
                            if (activeStation != null)
                            {
                                activeStation.StartDefrostRoutine(localFId, RefreshCurrentTab);
                            }
                            else
                            {
                                if (PreservationManager.Instance is var preservationManagerRef2 && preservationManagerRef2 != null) preservationManagerRef2.QuickDefrostInMicrowave(localFId, 1);
                                RefreshCurrentTab();
                            }
                        }
                    );
                }
            }

            if (!foundAny)
            {
                CreateEmptyMessage("No tienes ingredientes congelados en tu inventario.\n¡Puedes congelar carnes y verduras en el Arcón Congelador o pedir pedidos online en el Teléfono!");
            }
        }

        private void PopulateCounterLeftoversTab()
        {
            var available = DeliveryCounter.Instance != null
                ? DeliveryCounter.Instance.readyDishes.FindAll(d => d != null && !d.isReserved && d.recipeData != null)
                : new List<DishInstance>();
            if (available.Count == 0)
            {
                CreateEmptyMessage("El mostrador de entrega no tiene platos sobrantes en este momento.\nTodo está limpio y despachado.");
                return;
            }

            // Batch save button if multiple
            if (available.Count > 1)
            {
                CreateActionCard(
                    null,
                    "📦 Guardar Todos los Platos Sobrantes",
                    $"Transfiere los {available.Count} platos del mostrador al Refrigerador de una sola vez.",
                    "❄️ Refrigerar Todos",
                    new Color(0.2f, 0.65f, 0.45f),
                    () =>
                    {
                        if (DeliveryCounter.Instance != null) DeliveryCounter.Instance.StoreAllUnclaimedDishesInColdStorage(false);
                        RefreshCurrentTab();
                    }
                );
            }

            foreach (var dish in available)
            {
                if (dish == null || dish.recipeData == null) continue;
                var localDish = dish;
                string dressingText = localDish.appliedDressing != null ? $" + {localDish.appliedDressing.ingredientName}" : "";

                CreateActionCard(
                    localDish.dishRenderer != null ? localDish.dishRenderer.sprite : localDish.recipeData.icon,
                    $"🍽️ {localDish.recipeData.recipeName}{dressingText}",
                    "Platillo listo en mostrador. Guárdalo para que no pierda frescura.",
                    "❄️ Guardar en Frío",
                    new Color(0.15f, 0.65f, 0.85f),
                    () =>
                    {
                        DeliveryCounter.TryStoreCounterDish(localDish);
                        RefreshCurrentTab();
                    }
                );
            }
        }

        private void CreateActionCard(Sprite icon, string title, string detail, string btnLabel, Color btnColor, System.Action onClick)
        {
            if (contentContainer == null) return;

            Font font = UIFontHelper.GetCozyFont();

            GameObject card = new GameObject("Card_" + title, typeof(RectTransform), typeof(Image));
            card.transform.SetParent(contentContainer, false);
            var cardRT = card.GetComponent<RectTransform>();
            cardRT.sizeDelta = new Vector2(500, 88);

            var cardImg = card.GetComponent<Image>();
            cardImg.color = new Color(0.16f, 0.13f, 0.12f, 0.9f);

            // Icon
            if (icon != null)
            {
                GameObject iconObj = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                iconObj.transform.SetParent(card.transform, false);
                var iconRT = iconObj.GetComponent<RectTransform>();
                iconRT.anchorMin = new Vector2(0f, 0.5f);
                iconRT.anchorMax = new Vector2(0f, 0.5f);
                iconRT.anchoredPosition = new Vector2(36, 0);
                iconRT.sizeDelta = new Vector2(48, 48);

                var img = iconObj.GetComponent<Image>();
                img.sprite = icon;
                img.preserveAspect = true;
            }

            // Text column
            GameObject textCol = new GameObject("TextCol", typeof(RectTransform));
            textCol.transform.SetParent(card.transform, false);
            var textRT = textCol.GetComponent<RectTransform>();
            textRT.anchorMin = new Vector2(0f, 0f);
            textRT.anchorMax = new Vector2(1f, 1f);
            textRT.offsetMin = new Vector2(75, 6);
            textRT.offsetMax = new Vector2(-180, -6);

            GameObject titleObj = new GameObject("Title", typeof(RectTransform), typeof(Text));
            titleObj.transform.SetParent(textCol.transform, false);
            var titleRT = titleObj.GetComponent<RectTransform>();
            titleRT.anchorMin = new Vector2(0f, 0.5f);
            titleRT.anchorMax = new Vector2(1f, 1f);
            titleRT.offsetMin = new Vector2(0f, 2f);
            titleRT.offsetMax = new Vector2(0f, -2f);
            var titleT = titleObj.GetComponent<Text>();
            titleT.font = font;
            titleT.fontSize = UIFontHelper.ScaleFontSize(15, 14);
            titleT.fontStyle = FontStyle.Bold;
            titleT.color = new Color(1f, 0.95f, 0.85f);
            titleT.text = title;
            titleT.alignment = TextAnchor.LowerLeft;
            titleT.horizontalOverflow = HorizontalWrapMode.Wrap;
            titleT.verticalOverflow = VerticalWrapMode.Overflow;
            titleT.resizeTextForBestFit = true;
            titleT.resizeTextMinSize = 14;
            titleT.resizeTextMaxSize = UIFontHelper.ScaleFontSize(15, 14);

            GameObject detailObj = new GameObject("Detail", typeof(RectTransform), typeof(Text));
            detailObj.transform.SetParent(textCol.transform, false);
            var detailRT = detailObj.GetComponent<RectTransform>();
            detailRT.anchorMin = new Vector2(0f, 0f);
            detailRT.anchorMax = new Vector2(1f, 0.5f);
            detailRT.offsetMin = new Vector2(0f, 2f);
            detailRT.offsetMax = new Vector2(0f, -2f);
            var detailT = detailObj.GetComponent<Text>();
            detailT.font = font;
            detailT.fontSize = UIFontHelper.ScaleFontSize(14, 14);
            detailT.color = new Color(0.85f, 0.8f, 0.72f);
            detailT.text = detail;
            detailT.alignment = TextAnchor.UpperLeft;
            detailT.horizontalOverflow = HorizontalWrapMode.Wrap;
            detailT.verticalOverflow = VerticalWrapMode.Overflow;

            // Action Button
            if (onClick != null)
            {
                GameObject btnObj = new GameObject("ActionButton", typeof(RectTransform), typeof(Image), typeof(Button));
                btnObj.transform.SetParent(card.transform, false);
                var btnRT = btnObj.GetComponent<RectTransform>();
                btnRT.anchorMin = new Vector2(1f, 0.5f);
                btnRT.anchorMax = new Vector2(1f, 0.5f);
                btnRT.anchoredPosition = new Vector2(-95, 0);
                btnRT.sizeDelta = new Vector2(165, 44);

                var btnImg = btnObj.GetComponent<Image>();
                btnImg.color = btnColor;

                var btn = btnObj.GetComponent<Button>();
                btn.onClick.AddListener(() => onClick());

                GameObject btnTextObj = new GameObject("BtnText", typeof(RectTransform), typeof(Text));
                btnTextObj.transform.SetParent(btnObj.transform, false);
                var btnTextRT = btnTextObj.GetComponent<RectTransform>();
                btnTextRT.anchorMin = Vector2.zero;
                btnTextRT.anchorMax = Vector2.one;
                btnTextRT.offsetMin = new Vector2(6f, 2f);
                btnTextRT.offsetMax = new Vector2(-6f, -2f);

                var btnT = btnTextObj.GetComponent<Text>();
                btnT.font = font;
                btnT.fontSize = UIFontHelper.ScaleFontSize(14, 14);
                btnT.fontStyle = FontStyle.Bold;
                btnT.alignment = TextAnchor.MiddleCenter;
                btnT.color = Color.white;
                btnT.text = btnLabel;
                btnT.horizontalOverflow = HorizontalWrapMode.Wrap;
                btnT.verticalOverflow = VerticalWrapMode.Overflow;
                btnT.resizeTextForBestFit = true;
                btnT.resizeTextMinSize = 14;
                btnT.resizeTextMaxSize = UIFontHelper.ScaleFontSize(14, 14);
            }
        }

        private void CreateEmptyMessage(string msg)
        {
            if (contentContainer == null) return;
            Font font = UIFontHelper.GetCozyFont();

            GameObject emptyObj = new GameObject("EmptyMsg", typeof(RectTransform), typeof(Text));
            emptyObj.transform.SetParent(contentContainer, false);
            var rt = emptyObj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(480, 110);

            var t = emptyObj.GetComponent<Text>();
            t.font = font;
            t.fontSize = UIFontHelper.ScaleFontSize(14, 14);
            t.alignment = TextAnchor.MiddleCenter;
            t.color = new Color(0.9f, 0.85f, 0.75f, 0.8f);
            t.text = msg;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
        }

        private void EnsureUIHierarchy()
        {
            if (panelRoot != null) return;

            Canvas mainCanvas = UICanvasHelper.FindInterfaceCanvas();
            if (mainCanvas == null)
            {
                GameObject canvasGO = new GameObject("MainCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                mainCanvas = canvasGO.GetComponent<Canvas>();
                mainCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = canvasGO.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;
            }

            Font font = UIFontHelper.GetCozyFont();

            // Panel Root
            panelRoot = new GameObject("MicrowaveUIPanel", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            panelRoot.transform.SetParent(mainCanvas.transform, false);
            var rootRT = panelRoot.GetComponent<RectTransform>();
            rootRT.anchorMin = new Vector2(0.5f, 0.5f);
            rootRT.anchorMax = new Vector2(0.5f, 0.5f);
            rootRT.sizeDelta = new Vector2(560, 520);

            var rootImg = panelRoot.GetComponent<Image>();
            rootImg.color = new Color(0.11f, 0.09f, 0.08f, 0.96f);

            canvasGroup = panelRoot.GetComponent<CanvasGroup>();

            // Title
            GameObject titleObj = new GameObject("Title", typeof(RectTransform), typeof(Text));
            titleObj.transform.SetParent(panelRoot.transform, false);
            var titleRT = titleObj.GetComponent<RectTransform>();
            titleRT.anchorMin = new Vector2(0.5f, 1f);
            titleRT.anchorMax = new Vector2(0.5f, 1f);
            titleRT.anchoredPosition = new Vector2(0, -28);
            titleRT.sizeDelta = new Vector2(520, 36);

            titleText = titleObj.GetComponent<Text>();
            titleText.font = font;
            titleText.fontSize = UIFontHelper.ScaleFontSize(18, 14);
            titleText.fontStyle = FontStyle.Bold;
            titleText.alignment = TextAnchor.MiddleCenter;
            titleText.color = new Color(1f, 0.85f, 0.4f);
            titleText.text = "♨️ Microondas Digital Profesional";
            UIFontHelper.RegisterScaledText(titleText, 18, 14);

            // Subtitle
            GameObject subObj = new GameObject("Subtitle", typeof(RectTransform), typeof(Text));
            subObj.transform.SetParent(panelRoot.transform, false);
            var subRT = subObj.GetComponent<RectTransform>();
            subRT.anchorMin = new Vector2(0.5f, 1f);
            subRT.anchorMax = new Vector2(0.5f, 1f);
            subRT.anchoredPosition = new Vector2(0, -62);
            subRT.sizeDelta = new Vector2(500, 40);

            subtitleText = subObj.GetComponent<Text>();
            subtitleText.font = font;
            subtitleText.fontSize = UIFontHelper.ScaleFontSize(14, 14);
            subtitleText.alignment = TextAnchor.MiddleCenter;
            subtitleText.color = new Color(0.85f, 0.8f, 0.72f);
            subtitleText.text = "Recalienta platillos conservados en frío o descongela carnes y verduras al instante.";
            subtitleText.horizontalOverflow = HorizontalWrapMode.Wrap;
            subtitleText.verticalOverflow = VerticalWrapMode.Overflow;
            UIFontHelper.RegisterScaledText(subtitleText, 14, 14);

            // Close Button
            GameObject closeObj = new GameObject("BtnClose", typeof(RectTransform), typeof(Image), typeof(Button));
            closeObj.transform.SetParent(panelRoot.transform, false);
            var closeRT = closeObj.GetComponent<RectTransform>();
            closeRT.anchorMin = new Vector2(1f, 1f);
            closeRT.anchorMax = new Vector2(1f, 1f);
            closeRT.anchoredPosition = new Vector2(-22, -22);
            closeRT.sizeDelta = new Vector2(34, 34);

            var closeImg = closeObj.GetComponent<Image>();
            closeImg.color = new Color(0.7f, 0.2f, 0.2f);
            btnClose = closeObj.GetComponent<Button>();
            btnClose.onClick.AddListener(Close);

            GameObject closeTxtObj = new GameObject("X", typeof(RectTransform), typeof(Text));
            closeTxtObj.transform.SetParent(closeObj.transform, false);
            var closeTxtRT = closeTxtObj.GetComponent<RectTransform>();
            closeTxtRT.anchorMin = Vector2.zero;
            closeTxtRT.anchorMax = Vector2.one;
            closeTxtRT.offsetMin = Vector2.zero;
            closeTxtRT.offsetMax = Vector2.zero;
            var closeT = closeTxtObj.GetComponent<Text>();
            closeT.font = font;
            closeT.fontSize = UIFontHelper.ScaleFontSize(18, 14);
            closeT.fontStyle = FontStyle.Bold;
            closeT.alignment = TextAnchor.MiddleCenter;
            closeT.color = Color.white;
            closeT.text = "✕";
            UIFontHelper.RegisterScaledText(closeT, 18, 14);

            // Tabs Bar
            GameObject tabsBar = new GameObject("TabsBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            tabsBar.transform.SetParent(panelRoot.transform, false);
            var tabsRT = tabsBar.GetComponent<RectTransform>();
            tabsRT.anchorMin = new Vector2(0.5f, 1f);
            tabsRT.anchorMax = new Vector2(0.5f, 1f);
            tabsRT.anchoredPosition = new Vector2(0, -106);
            tabsRT.sizeDelta = new Vector2(520, 38);

            var tabsHLG = tabsBar.GetComponent<HorizontalLayoutGroup>();
            tabsHLG.spacing = 8f;
            tabsHLG.childAlignment = TextAnchor.MiddleCenter;
            tabsHLG.childForceExpandHeight = true;
            tabsHLG.childForceExpandWidth = true;

            btnTabRecalentar = CreateTabButton(tabsBar.transform, "♨️ Recalentar", font, () => SwitchTab(MicrowaveTab.Recalentar));
            btnTabDescongelar = CreateTabButton(tabsBar.transform, "⚡ Descongelar", font, () => SwitchTab(MicrowaveTab.Descongelar));
            btnTabGuardar = CreateTabButton(tabsBar.transform, "❄️ Guardar Sobrantes", font, () => SwitchTab(MicrowaveTab.GuardarMostrador));
            UpdateTabVisuals();

            // Scroll View & Content Container
            GameObject scrollObj = new GameObject("ScrollView", typeof(RectTransform), typeof(ScrollRect), typeof(Image));
            scrollObj.transform.SetParent(panelRoot.transform, false);
            var scrollRT = scrollObj.GetComponent<RectTransform>();
            scrollRT.anchorMin = new Vector2(0f, 0f);
            scrollRT.anchorMax = new Vector2(1f, 1f);
            scrollRT.offsetMin = new Vector2(18, 18);
            scrollRT.offsetMax = new Vector2(-18, -132);

            var scrollImg = scrollObj.GetComponent<Image>();
            scrollImg.color = new Color(0.08f, 0.07f, 0.06f, 0.6f);

            var scrollRect = scrollObj.GetComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;

            // Content
            GameObject contentObj = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentObj.transform.SetParent(scrollObj.transform, false);
            var contentRT = contentObj.GetComponent<RectTransform>();
            contentRT.anchorMin = new Vector2(0f, 1f);
            contentRT.anchorMax = new Vector2(1f, 1f);
            contentRT.pivot = new Vector2(0.5f, 1f);
            contentRT.sizeDelta = new Vector2(0, 0);

            var vlg = contentObj.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.padding = new RectOffset(6, 6, 6, 6);
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = contentObj.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.content = contentRT;
            contentContainer = contentObj.transform;
        }

        private Button CreateTabButton(Transform parent, string label, Font font, System.Action onClick)
        {
            GameObject btnObj = new GameObject("TabBtn_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
            btnObj.transform.SetParent(parent, false);

            var img = btnObj.GetComponent<Image>();
            img.color = new Color(0.24f, 0.2f, 0.17f);

            var btn = btnObj.GetComponent<Button>();
            btn.onClick.AddListener(() => onClick());

            GameObject textObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            textObj.transform.SetParent(btnObj.transform, false);
            var textRT = textObj.GetComponent<RectTransform>();
            textRT.anchorMin = Vector2.zero;
            textRT.anchorMax = Vector2.one;
            textRT.offsetMin = new Vector2(4f, 2f);
            textRT.offsetMax = new Vector2(-4f, -2f);

            var t = textObj.GetComponent<Text>();
            t.font = font;
            t.fontSize = UIFontHelper.ScaleFontSize(14, 14);
            t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = new Color(1f, 0.9f, 0.8f);
            t.text = label;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 14;
            t.resizeTextMaxSize = UIFontHelper.ScaleFontSize(14, 14);

            return btn;
        }

        private void SwitchTab(MicrowaveTab tab)
        {
            currentTab = tab;
            UpdateTabVisuals();
            RefreshCurrentTab();
        }

        private void UpdateTabVisuals()
        {
            Color activeColor = new Color(0.95f, 0.55f, 0.15f);
            Color inactiveColor = new Color(0.24f, 0.2f, 0.17f);
            if (btnTabRecalentar != null && btnTabRecalentar.image != null)
                btnTabRecalentar.image.color = currentTab == MicrowaveTab.Recalentar ? activeColor : inactiveColor;
            if (btnTabDescongelar != null && btnTabDescongelar.image != null)
                btnTabDescongelar.image.color = currentTab == MicrowaveTab.Descongelar ? activeColor : inactiveColor;
            if (btnTabGuardar != null && btnTabGuardar.image != null)
                btnTabGuardar.image.color = currentTab == MicrowaveTab.GuardarMostrador ? activeColor : inactiveColor;
        }
    }
}

