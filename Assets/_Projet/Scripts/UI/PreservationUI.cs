using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    public enum PreservationTab
    {
        Lavado = 0,
        Congelador = 1,
        Compost = 2
    }

    public class PreservationUI : MonoBehaviour
    {
        public static PreservationUI Instance { get; private set; }

        private GameObject panelRoot;
        private Text titleText;
        private Text subtitleText;
        private Transform contentContainer;
        private PreservationTab currentTab = PreservationTab.Lavado;

        private Button btnTabLavado;
        private Button btnTabCongelador;
        private Button btnTabCompost;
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
            GameEvents.OnFoodWashed += HandleFoodWashed;
            GameEvents.OnFoodFrozen += HandleFoodFrozen;
            GameEvents.OnFoodThawed += HandleFoodThawed;
            GameEvents.OnFoodSpoiled += HandleFoodSpoiled;
            GameEvents.OnColdStorageUpdated += HandleColdStorageUpdated;

            if (panelRoot != null) panelRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            GameEvents.OnFoodWashed -= HandleFoodWashed;
            GameEvents.OnFoodFrozen -= HandleFoodFrozen;
            GameEvents.OnFoodThawed -= HandleFoodThawed;
            GameEvents.OnFoodSpoiled -= HandleFoodSpoiled;
            GameEvents.OnColdStorageUpdated -= HandleColdStorageUpdated;
        }

        private void HandleFoodWashed(string rawItemID, string washedItemID, int amount) => RefreshCurrentTab();
        private void HandleFoodFrozen(string itemID, string frozenItemID, int amount) => RefreshCurrentTab();
        private void HandleFoodThawed(string frozenItemID, string thawedItemID, int amount) => RefreshCurrentTab();
        private void HandleFoodSpoiled(string itemID, int amount) => RefreshCurrentTab();
        private void HandleColdStorageUpdated() => RefreshCurrentTab();

        public void OpenTab(PreservationTab tab)
        {
            if(tab==PreservationTab.Compost)
            {
                VillaDelChef.Cooking.ApplianceWorkstation.OpenNearest(a=>a.Craft!=null&&a.Craft.stationType==CraftingStationType.Procesador);return;
            }
            VillaDelChef.Cooking.ApplianceWorkstation.OpenNearest(a=>tab==PreservationTab.Lavado?a.Object.GetComponent<VillaDelChef.Preservation.WashStation>()!=null:a.Object.GetComponent<VillaDelChef.Preservation.ColdStorageStation>()!=null&&a.IsFreezer);

        }

        public void Close()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        private void RefreshCurrentTab()
        {
            if (panelRoot == null || !panelRoot.activeSelf) return;

            ClearContent();

            switch (currentTab)
            {
                case PreservationTab.Lavado:
                    titleText.text = "💧 Fregadero: Lavado de Verduras";
                    subtitleText.text = "Lava verduras de la huerta para dejarlas brillantes, aumentar su duración un +50% y ganar bonos de higiene.";
                    PopulateWashTab();
                    break;

                case PreservationTab.Congelador:
                    titleText.text = "❄️ Conservación en Frío: Carnes & Verduras";
                    subtitleText.text = "Ultracongela ingredientes y platos; la conservación tiene límites y debe respetar sus fechas de caducidad.";
                    PopulateColdStorageTab();
                    break;

                case PreservationTab.Compost:
                    titleText.text = "🌱 Compostera: Abono Orgánico";
                    subtitleText.text = "Recicla alimentos descompuestos por temperatura ambiente en sacos de fertilizante orgánico para tu huerta.";
                    PopulateCompostTab();
                    break;
            }
        }

        private void ClearContent()
        {
            if (contentContainer == null) return;
            foreach (Transform child in contentContainer)
            {
                Destroy(child.gameObject);
            }
        }

        private void PopulateWashTab()
        {
            if (InventoryManager.Instance == null) return;

            string[] washCandidates = new[]
            {
                "ing_tomate", "ing_choclo", "ing_palta", "ing_cebolla", "ing_lettuce_cosechada", "ing_papa", "ing_zapallo", "ing_porotos"
            };

            bool foundAny = false;
            foreach (var rawID in washCandidates)
            {
                int count = InventoryManager.Instance.GetItemCount(rawID);
                if (count > 0)
                {
                    IngredientSO rawIng = Resources.Load<IngredientSO>($"Ingredients/{rawID}");
                    if (rawIng != null && rawIng.washedVariant != null)
                    {
                        foundAny = true;
                        CreateActionCard(
                            rawIng.icon,
                            rawIng.ingredientName,
                            $"En inventario: {count} un.",
                            $"💧 Lavar (+15% Higiene)",
                            new Color(0.2f, 0.6f, 0.9f),
                            () => { if (PreservationManager.Instance is var preservationManagerRef && preservationManagerRef != null) preservationManagerRef.WashIngredient(rawID, 1); }
                        );
                    }
                }
            }

            if (!foundAny)
            {
                CreateEmptyMessage("No tienes verduras sin lavar en tu inventario.\n¡Cosecha en la huerta o compra a Elena!");
            }
        }

        private static string StorageRestriction(VillaDelChef.Cooking.DishInstance dish)
        {
            if (dish == null || dish.recipeData == null) return "Plato no disponible.";
            if (dish.CanBeStored()) return null;
            return dish.reheatCount >= PreservationManager.MaxReheatCount
                ? "Este plato ya fue recalentado. No se puede refrigerar otra vez."
                : "El estado del plato impide refrigerarlo.";
        }

        private void PopulateColdStorageTab()
        {
            if (InventoryManager.Instance == null) return;
            bool foundAny = false;

            // 0. Platillos preparados sobrantes en el Mostrador de Entrega
            if (VillaDelChef.Restaurant.DeliveryCounter.Instance != null && VillaDelChef.Restaurant.DeliveryCounter.Instance.readyDishes.Count > 0)
            {
                foreach (var dish in VillaDelChef.Restaurant.DeliveryCounter.Instance.readyDishes)
                {
                    if (dish == null || dish.isReserved || dish.recipeData == null) continue;
                    var localDish = dish;
                    string restriction = StorageRestriction(localDish);
                    if (PreservationManager.Instance == null) restriction = "Refrigeración no disponible.";
                    string dressingText = localDish.appliedDressing != null ? $" + {localDish.appliedDressing.ingredientName}" : "";
                    foundAny = true;
                    CreateActionCard(
                        localDish.dishRenderer != null ? localDish.dishRenderer.sprite : localDish.recipeData.icon,
                        $"🍽️ {localDish.recipeData.recipeName}{dressingText}",
                        restriction ?? "Sobrante en mostrador. Guárdalo en el refrigerador.",
                        "❄️ Refrigerar Plato",
                        new Color(0.18f, 0.65f, 0.85f),
                        restriction != null ? null : (System.Action)(() =>
                        {
                            if (DeliveryCounter.TryStoreCounterDish(localDish)) return;
                            var feedback = FloatingTextManager.Instance;
                            if (feedback != null) feedback.ShowWarning(StorageRestriction(localDish) ?? "No se pudo refrigerar el plato.", Vector3.up);
                        })
                    );
                }
            }

            // 0.1 Platillos guardados en frío listos para recalentar en el microondas
            if (PreservationManager.Instance != null)
            {
                var stored = PreservationManager.Instance.GetStoredDishes();
                for (int i = 0; i < stored.Count; i++)
                {
                    var entry = stored[i];
                    RecipeSO rec = Resources.Load<RecipeSO>($"Recipes/{entry.recipeID}");
                    if (rec == null) continue;
                    foundAny = true;
                    var state = PreservationManager.EvaluatePreparedDishState(entry,
                        System.DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                    string stateDesc = state == VillaDelChef.Save.PreparedDishState.Frozen ? "🧊 Congelado" :
                        state == VillaDelChef.Save.PreparedDishState.Thawing ? "⏳ Descongelando" :
                        state == VillaDelChef.Save.PreparedDishState.Expired ? "⚠️ Caducado" : "❄️ Refrigerado";
                    string action = state == VillaDelChef.Save.PreparedDishState.Frozen ? "Descongelar" :
                        state == VillaDelChef.Save.PreparedDishState.Thawing ? "En proceso" :
                        state == VillaDelChef.Save.PreparedDishState.Expired ? "Descartar" : "♨️ Recalentar";
                    System.Action onClick = state == VillaDelChef.Save.PreparedDishState.Frozen
                        ? (System.Action)(() => { if (PreservationManager.Instance is var preservationManagerRef2 && preservationManagerRef2 != null) preservationManagerRef2.BeginThawPreparedDish(entry); })
                        : state == VillaDelChef.Save.PreparedDishState.Expired
                        ? (System.Action)(() => { if (PreservationManager.Instance is var preservationManagerRef3 && preservationManagerRef3 != null) preservationManagerRef3.DiscardExpiredPreparedDishes(); })
                        : state == VillaDelChef.Save.PreparedDishState.Chilled &&
                          PreservationManager.CanReheatPreparedDish(entry, System.DateTimeOffset.UtcNow.ToUnixTimeSeconds())
                        ? (System.Action)(() => { DeliveryCounter.TryReheatToCounter(entry); })
                        : null;
                    CreateActionCard(
                        rec.finishedDishSprite != null ? rec.finishedDishSprite : rec.icon,
                        $"🍲 {rec.recipeName} ({stateDesc})",
                        state == VillaDelChef.Save.PreparedDishState.Frozen
                            ? "Descongela este plato antes de calentarlo en el microondas."
                            : state == VillaDelChef.Save.PreparedDishState.Thawing
                            ? "Espera a que termine la descongelación para recalentarlo."
                            : state == VillaDelChef.Save.PreparedDishState.Expired
                            ? "Este plato ya no se puede servir."
                            : "Disponible para un único recalentamiento si conserva su calidad.",
                        action,
                        new Color(0.70f, 0.84f, 0.68f), onClick);
                }
            }

            // 1. Items to freeze (Raw meats & fresh vegetables)
            string[] freezeCandidates = new[]
            {
                // Carnes
                "ing_meat", "ing_carne_vacuno", "ing_carne_cerdo", "ing_carne_pollo", "ing_bacon",
                // Verduras
                "ing_tomate", "ing_tomate_lavado", "ing_choclo", "ing_choclo_lavado", "ing_palta", "ing_cebolla", "ing_lettuce_lavada", "ing_papa", "ing_zapallo"
            };

            foreach (var id in freezeCandidates)
            {
                int count = InventoryManager.Instance.GetItemCount(id);
                if (count > 0)
                {
                    IngredientSO ing = Resources.Load<IngredientSO>($"Ingredients/{id}");
                    if (ing != null && ing.frozenVariant != null)
                    {
                        foundAny = true;
                        CreateActionCard(
                            ing.icon,
                            ing.ingredientName,
                            $"Fresco a temp. ambiente: {count} un.",
                            $"❄️ Congelar (100% Preservación)",
                            new Color(0.1f, 0.65f, 0.85f),
                            () => { if (PreservationManager.Instance is var preservationManagerRef5 && preservationManagerRef5 != null) preservationManagerRef5.FreezeIngredient(id, 1); }
                        );
                    }
                }
            }

            // 2. Items to thaw (Frozen meats & frozen vegetables)
            string[] frozenCandidates = new[]
            {
                "ing_vacuno_congelado", "ing_cerdo_congelado", "ing_pollo_congelado",
                "ing_tomate_congelado", "ing_choclo_congelado", "ing_palta_congelada", "ing_cebolla_congelada", "ing_lettuce_congelada", "ing_papa_congelada", "ing_zapallo_congelado"
            };

            foreach (var fId in frozenCandidates)
            {
                int count = InventoryManager.Instance.GetItemCount(fId);
                if (count > 0)
                {
                    IngredientSO fIng = Resources.Load<IngredientSO>($"Ingredients/{fId}");
                    if (fIng != null)
                    {
                        foundAny = true;
                        CreateActionCard(
                            fIng.icon,
                            fIng.ingredientName,
                            $"Congelado: {count} un. (Cero deterioro)",
                            $"🔥 Descongelar para Cocinar",
                            new Color(0.9f, 0.45f, 0.2f),
                            () => { if (PreservationManager.Instance is var preservationManagerRef6 && preservationManagerRef6 != null) preservationManagerRef6.ThawIngredient(fId, 1); }
                        );
                    }
                }
            }

            if (!foundAny)
            {
                CreateEmptyMessage("No tienes alimentos perecederos, congelados ni platillos guardados en frío.\n¡Consigue carnes en la carnicería de Bruno o verduras en tu huerta!");
            }
        }

        private void PopulateCompostTab()
        {
            if (InventoryManager.Instance == null) return;

            int spoiledCount = InventoryManager.Instance.GetItemCount("ing_comida_descompuesta");
            int fertilizerCount = InventoryManager.Instance.GetItemCount("ing_fertilizante_organico");

            IngredientSO spoiledIng = Resources.Load<IngredientSO>("Ingredients/ing_comida_descompuesta");
            IngredientSO fertilizerIng = Resources.Load<IngredientSO>("Ingredients/ing_fertilizante_organico");

            CreateActionCard(
                spoiledIng != null ? spoiledIng.icon : null,
                "Comida Descompuesta por Calor",
                $"Desechos orgánicos acumulados: {spoiledCount} un.\n(Requiere 3x desechos para 1 saco de abono)",
                spoiledCount >= 3 ? "🌱 Compostar (+1 Abono)" : "Faltan Desechos",
                spoiledCount >= 3 ? new Color(0.2f, 0.7f, 0.3f) : Color.gray,
                () => { if (PreservationManager.Instance is var preservationManagerRef && preservationManagerRef != null) preservationManagerRef.RecycleSpoiledFoodToFertilizer(3); }
            );

            CreateActionCard(
                fertilizerIng != null ? fertilizerIng.icon : null,
                "Fertilizante Orgánico de Huerta",
                $"Sacos listos para usar en sembraderos: {fertilizerCount} un.\n¡Acelera el crecimiento de cultivos en un 50%!",
                "Huerta Fértil",
                new Color(0.4f, 0.5f, 0.2f),
                null
            );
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
            cardImg.color = new Color(0.98f, 0.95f, 0.88f, 0.98f);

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
            textRT.offsetMax = new Vector2(-170, -6);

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
            titleT.color = new Color(0.18f, 0.12f, 0.08f);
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
            detailT.color = new Color(0.32f, 0.26f, 0.20f);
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
                btnRT.anchoredPosition = new Vector2(-80, 0);
                btnRT.sizeDelta = new Vector2(140, 44);

                var btnImage = btnObj.GetComponent<Image>();
                btnImage.color = Color.Lerp(btnColor, Color.white, 0.78f);

                var btn = btnObj.GetComponent<Button>();
                btn.onClick.AddListener(() => { onClick.Invoke(); RefreshCurrentTab(); });

                GameObject btnTxtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
                btnTxtObj.transform.SetParent(btnObj.transform, false);
                var btnTxtRT = btnTxtObj.GetComponent<RectTransform>();
                btnTxtRT.anchorMin = Vector2.zero;
                btnTxtRT.anchorMax = Vector2.one;
                btnTxtRT.offsetMin = new Vector2(6f, 2f);
                btnTxtRT.offsetMax = new Vector2(-6f, -2f);
                var btnTxt = btnTxtRT.GetComponent<Text>();
                btnTxt.font = font;
                btnTxt.fontSize = UIFontHelper.ScaleFontSize(14, 14);
                btnTxt.fontStyle = FontStyle.Bold;
                btnTxt.alignment = TextAnchor.MiddleCenter;
                btnTxt.color = new Color(0.16f, 0.12f, 0.09f);
                btnTxt.text = btnLabel;
                btnTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
                btnTxt.verticalOverflow = VerticalWrapMode.Overflow;
                btnTxt.resizeTextForBestFit = true;
                btnTxt.resizeTextMinSize = 14;
                btnTxt.resizeTextMaxSize = UIFontHelper.ScaleFontSize(14, 14);
            }
        }

        private void CreateEmptyMessage(string msg)
        {
            if (contentContainer == null) return;
            Font font = UIFontHelper.GetCozyFont();

            GameObject emptyObj = new GameObject("EmptyMsg", typeof(RectTransform), typeof(Text));
            emptyObj.transform.SetParent(contentContainer, false);
            var txt = emptyObj.GetComponent<Text>();
            txt.font = font;
            txt.fontSize = UIFontHelper.ScaleFontSize(14, 14);
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = new Color(0.8f, 0.75f, 0.7f, 0.9f);
            txt.text = msg;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            emptyObj.GetComponent<RectTransform>().sizeDelta = new Vector2(460, 110);
        }

        private void EnsureUIHierarchy()
        {
            if (panelRoot != null) return;

            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) canvas = UICanvasHelper.FindInterfaceCanvas();
            if (canvas == null) return;

            Font font = UIFontHelper.GetCozyFont();

            panelRoot = new GameObject("PreservationModal_Panel", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            panelRoot.transform.SetParent(canvas.transform, false);

            var rootRT = panelRoot.GetComponent<RectTransform>();
            rootRT.anchorMin = new Vector2(0.5f, 0.5f);
            rootRT.anchorMax = new Vector2(0.5f, 0.5f);
            rootRT.sizeDelta = new Vector2(560, 520);
            rootRT.anchoredPosition = Vector2.zero;

            var bgImg = panelRoot.GetComponent<Image>();
            bgImg.color = new Color(0.12f, 0.09f, 0.07f, 0.95f);

            // Title
            GameObject titleObj = new GameObject("HeaderTitle", typeof(RectTransform), typeof(Text));
            titleObj.transform.SetParent(panelRoot.transform, false);
            titleText = titleObj.GetComponent<Text>();
            titleText.font = font;
            titleText.fontSize = UIFontHelper.ScaleFontSize(20, 14);
            titleText.fontStyle = FontStyle.Bold;
            titleText.alignment = TextAnchor.MiddleCenter;
            titleText.color = new Color(1f, 0.9f, 0.5f);
            titleText.text = "Sistema de Conservación & Higiene";
            var titleRT = titleObj.GetComponent<RectTransform>();
            titleRT.anchorMin = new Vector2(0.5f, 1f);
            titleRT.anchorMax = new Vector2(0.5f, 1f);
            titleRT.anchoredPosition = new Vector2(0, -32);
            titleRT.sizeDelta = new Vector2(500, 34);
            UIFontHelper.RegisterScaledText(titleText, 20, 14);

            // Subtitle
            GameObject subObj = new GameObject("HeaderSubtitle", typeof(RectTransform), typeof(Text));
            subObj.transform.SetParent(panelRoot.transform, false);
            subtitleText = subObj.GetComponent<Text>();
            subtitleText.font = font;
            subtitleText.fontSize = UIFontHelper.ScaleFontSize(14, 14);
            subtitleText.alignment = TextAnchor.MiddleCenter;
            subtitleText.color = new Color(0.85f, 0.85f, 0.85f);
            subtitleText.text = "Gestiona la frescura de tus ingredientes y evita que se descompongan.";
            subtitleText.horizontalOverflow = HorizontalWrapMode.Wrap;
            subtitleText.verticalOverflow = VerticalWrapMode.Overflow;
            var subRT = subObj.GetComponent<RectTransform>();
            subRT.anchorMin = new Vector2(0.5f, 1f);
            subRT.anchorMax = new Vector2(0.5f, 1f);
            subRT.anchoredPosition = new Vector2(0, -70);
            subRT.sizeDelta = new Vector2(500, 40);
            UIFontHelper.RegisterScaledText(subtitleText, 14, 14);

            // Tab bar
            GameObject tabBar = new GameObject("TabBar", typeof(RectTransform));
            tabBar.transform.SetParent(panelRoot.transform, false);
            var tabRT = tabBar.GetComponent<RectTransform>();
            tabRT.anchorMin = new Vector2(0.5f, 1f);
            tabRT.anchorMax = new Vector2(0.5f, 1f);
            tabRT.anchoredPosition = new Vector2(0, -114);
            tabRT.sizeDelta = new Vector2(510, 38);

            btnTabLavado = CreateTabButton(tabBar.transform, "💧 Fregadero (Lavar)", new Vector2(-170, 0), () => OpenTab(PreservationTab.Lavado));
            btnTabCongelador = CreateTabButton(tabBar.transform, "❄️ Congelador (Frío)", new Vector2(0, 0), () => OpenTab(PreservationTab.Congelador));
            btnTabCompost = CreateTabButton(tabBar.transform, "🌱 Compost (Abono)", new Vector2(170, 0), () => OpenTab(PreservationTab.Compost));

            // Content Scroll
            GameObject scrollObj = new GameObject("ContentScroll", typeof(RectTransform));
            scrollObj.transform.SetParent(panelRoot.transform, false);
            var scrollRT = scrollObj.GetComponent<RectTransform>();
            scrollRT.anchorMin = new Vector2(0f, 0f);
            scrollRT.anchorMax = new Vector2(1f, 1f);
            scrollRT.offsetMin = new Vector2(20, 60);
            scrollRT.offsetMax = new Vector2(-20, -142);

            GameObject containerObj = new GameObject("Container", typeof(RectTransform), typeof(VerticalLayoutGroup));
            containerObj.transform.SetParent(scrollObj.transform, false);
            contentContainer = containerObj.transform;

            var vlg = containerObj.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 8;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var contRT = containerObj.GetComponent<RectTransform>();
            contRT.anchorMin = new Vector2(0f, 1f);
            contRT.anchorMax = new Vector2(1f, 1f);
            contRT.pivot = new Vector2(0.5f, 1f);
            contRT.offsetMin = Vector2.zero;
            contRT.offsetMax = Vector2.zero;

            UIScrollHelper.EnsureScrollRectSetup(contentContainer, isGrid: false);

            // Close Button
            GameObject closeObj = new GameObject("CloseButton", typeof(RectTransform), typeof(Image), typeof(Button));
            closeObj.transform.SetParent(panelRoot.transform, false);
            var closeRT = closeObj.GetComponent<RectTransform>();
            closeRT.anchorMin = new Vector2(0.5f, 0f);
            closeRT.anchorMax = new Vector2(0.5f, 0f);
            closeRT.anchoredPosition = new Vector2(0, 30);
            closeRT.sizeDelta = new Vector2(180, 38);

            closeObj.GetComponent<Image>().color = new Color(0.6f, 0.2f, 0.15f);
            btnClose = closeObj.GetComponent<Button>();
            btnClose.onClick.AddListener(Close);

            GameObject closeTxt = new GameObject("Txt", typeof(RectTransform), typeof(Text));
            closeTxt.transform.SetParent(closeObj.transform, false);
            var ct = closeTxt.GetComponent<Text>();
            ct.font = font;
            ct.fontSize = UIFontHelper.ScaleFontSize(14, 14);
            ct.fontStyle = FontStyle.Bold;
            ct.alignment = TextAnchor.MiddleCenter;
            ct.color = Color.white;
            ct.text = "Cerrar Estación";
            closeTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(160, 34);
            UIFontHelper.RegisterScaledText(ct, 14, 14);
        }

        private Button CreateTabButton(Transform parent, string label, Vector2 pos, System.Action onClick)
        {
            Font font = UIFontHelper.GetCozyFont();

            GameObject btnObj = new GameObject("TabBtn_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
            btnObj.transform.SetParent(parent, false);
            var rt = btnObj.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(160, 38);

            btnObj.GetComponent<Image>().color = new Color(0.25f, 0.2f, 0.17f);
            var btn = btnObj.GetComponent<Button>();
            btn.onClick.AddListener(() => onClick.Invoke());

            GameObject txtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            txtObj.transform.SetParent(btnObj.transform, false);
            var txtRT = txtObj.GetComponent<RectTransform>();
            txtRT.anchorMin = Vector2.zero;
            txtRT.anchorMax = Vector2.one;
            txtRT.offsetMin = new Vector2(4f, 2f);
            txtRT.offsetMax = new Vector2(-4f, -2f);
            var txt = txtObj.GetComponent<Text>();
            txt.font = font;
            txt.fontSize = UIFontHelper.ScaleFontSize(14, 14);
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = new Color(1f, 0.95f, 0.85f);
            txt.text = label;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = 14;
            txt.resizeTextMaxSize = UIFontHelper.ScaleFontSize(14, 14);

            return btn;
        }
    }
}

