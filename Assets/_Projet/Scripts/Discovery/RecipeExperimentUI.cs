using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Inventory;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using K = VillaDelChef.UI.KitchenReferenceLayout;

namespace VillaDelChef.Discovery
{
    /// <summary>
    /// Modal funcional de experimentación culinaria.
    /// Presentación canónica en formato cuaderno de chef abierto (dos páginas simétricas).
    /// Flujo lógico continuo: 1. Ingredientes -> 2. Técnica -> 3. Olla de mezcla -> 4. Experimentar.
    /// </summary>
    public sealed class RecipeExperimentUI : MonoBehaviour
    {
        private static RecipeExperimentUI instance;
        private RectTransform ingredientGrid;
        private RectTransform techniqueGroup;
        private Text selectionTitleText;
        private Text selectionText;
        private Text feedbackText;
        private Text pageText;
        private Text techniqueSubtitleText;
        private Image resultIcon;
        private readonly Dictionary<string, int> selected = new Dictionary<string, int>();
        private readonly Dictionary<string, IngredientSO> allIngredients = new Dictionary<string, IngredientSO>();
        private List<IngredientSO> available = new List<IngredientSO>();
        private CookingMethod selectedMethod = CookingMethod.Horneado;
        private int page;
        private const int PAGE_SIZE = 12;

        private static readonly Color brown = new Color(0.56f, 0.36f, 0.19f);
        private static readonly Color inkDark = new Color(0.18f, 0.14f, 0.10f);

        private Text stationTitleText;
        private Image stationIcon;
        private Component targetStationComponent;

        private readonly CookingMethod[] methods = {
            CookingMethod.Ninguno,
            CookingMethod.Asado,
            CookingMethod.Frito,
            CookingMethod.Cocido,
            CookingMethod.Horneado
        };

        private readonly string[] labels = {
            "Mezclar",
            "Asar",
            "Freír",
            "Cocer",
            "Hornear"
        };

        public static void Open()
        {
            OpenForStation(null);
        }

        public static void OpenForStation(Component station)
        {
            if (instance != null)
            {
                instance.InitStation(station);
                instance.gameObject.SetActive(true);
                return;
            }
            var go = new GameObject("RecipeExperimentCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10000;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1350, 727);
            scaler.matchWidthOrHeight = 0.5f;
            var comp = go.AddComponent<RecipeExperimentUI>();
            comp.InitStation(station);
        }

        public void InitStation(Component station)
        {
            targetStationComponent = station;
            RefreshStationHeader();
            Refresh();
        }

        private void Awake()
        {
            instance = this;
            foreach (var ingredient in Resources.LoadAll<IngredientSO>("Ingredients"))
            {
                if (ingredient != null && !string.IsNullOrEmpty(ingredient.ingredientID) && !allIngredients.ContainsKey(ingredient.ingredientID))
                    allIngredients.Add(ingredient.ingredientID, ingredient);
            }
            Build();
        }

        internal static bool IsVisible => instance != null && instance.isActiveAndEnabled;
        private CookStationUI returnTo;
        private RectTransform book;
        private bool navigationDirty;
        private Button initialFocus;
        private void LateUpdate()
        {
            var events = UnityEngine.EventSystems.EventSystem.current;
            if (events == null) return;
            if (navigationDirty)
            {
                initialFocus = UIInputFocusGuard.BindKitchenButtons(book, "Prev");
                navigationDirty = false;
            }
            var current = events.currentSelectedGameObject;
            if (current == null || !current.activeInHierarchy || !current.transform.IsChildOf(transform))
                initialFocus?.Select();
            else if (current.TryGetComponent<Button>(out var button)) UIInputFocusGuard.MoveKitchenFocus(button);
        }

        internal static void ReturnToCookbook(CookStationUI cookbook)
        {
            if (instance != null) instance.returnTo = cookbook;
        }

        private void Update()
        {
            if (UIInputFocusGuard.KitchenBackPressed) { Close(); return; }
            if (book == null) return;
            var bounds = ((RectTransform)transform).rect;
            book.localScale = Vector3.one * Mathf.Min(1f, Mathf.Min(bounds.width / 1240f, bounds.height / 700f));
        }

        private void Close()
        {
            UIInputFocusGuard.KitchenClosed();
            gameObject.SetActive(false);
            if (instance == this) instance = null;
            if (returnTo != null)
            {
                if (targetStationComponent is Cooking.CookingStation station && station != null)
                    returnTo.OpenForStation(station);
                else if (targetStationComponent is Cooking.ApplianceWorkstation appliance && appliance != null)
                    returnTo.OpenForAppliance(appliance);
            }
            if (Application.isPlaying) Destroy(gameObject);
            else DestroyImmediate(gameObject);
        }

        private void OnEnable() { Refresh(); }
        private void OnDestroy() { if (instance == this) instance = null; }

        private void Build()
        {
            // Fondo oscuro de oclusión
            var veil = new GameObject("Backdrop", typeof(RectTransform), typeof(Image));
            veil.transform.SetParent(transform, false);
            var veilRect = veil.GetComponent<RectTransform>();
            veilRect.anchorMin = Vector2.zero;
            veilRect.anchorMax = Vector2.one;
            veilRect.offsetMin = Vector2.zero;
            veilRect.offsetMax = Vector2.zero;
            veil.GetComponent<Image>().color = new Color(0.05f, 0.04f, 0.05f, 0.82f);
            veil.GetComponent<Image>().raycastTarget = true;
            var backdrop = veil.AddComponent<Button>();
            backdrop.navigation = new Navigation { mode = Navigation.Mode.None };
            backdrop.onClick.AddListener(Close);

            // Panel Libro Central: 1200 x 660 px, centrado en pantalla (675, 363.5)
            var panel = K.Shape(transform, "ExperimentBook", 675, 363.5f, 1200, 660, KitchenGlyph.Rounded,
                new Color(0.95f, 0.86f, 0.65f), new Color(0.75f, 0.56f, 0.35f)).transform;

            book = (RectTransform)panel;
            book.anchorMin = book.anchorMax = new Vector2(0.5f, 0.5f);
            book.anchoredPosition = Vector2.zero;
            panel.GetComponent<Graphic>().raycastTarget = true;
            // 1. Título y Cierre
            K.Text(panel, "Title", 600, 34, 760, 36, "Cuaderno de Experimentos Culinarios", 26, inkDark, false);
            K.CloseButton(panel, "Close", 1145, 34, 42, Close);

            // Cinta de cabecera con el equipo activo
            K.Shape(panel, "StationBanner", 600, 74, 800, 36, KitchenGlyph.Rounded,
                new Color(1f, 0.96f, 0.88f), new Color(0.90f, 0.82f, 0.70f));
            stationIcon = K.Image(panel, "StationHeaderIcon", 240, 74, 30, 30, null);
            stationTitleText = K.Text(panel, "StationHeaderTitle", 600, 74, 680, 28, "Equipo: Cocina General", 17, inkDark, false);

            K.Text(panel, "Help", 600, 108, 1080, 22,
                "Combina hasta 8 ingredientes de tu despensa y selecciona la técnica culinaria para descubrir recetas.", 14, new Color(0.35f, 0.28f, 0.22f), false);

            // ==========================================
            // PÁGINA IZQUIERDA: 1. Ingredientes en Despensa
            // Centrada en X = 315, Y = 380, W = 540, H = 480
            // ==========================================
            K.Shape(panel, "LeftPaper", 315, 380, 540, 480, KitchenGlyph.Rounded,
                new Color(1f, 0.97f, 0.84f), new Color(0.95f, 0.90f, 0.78f));
            K.Text(panel, "IngredientsTitle", 315, 160, 500, 28, "1. Ingredientes en Despensa", 20, inkDark, false);

            // Cuadrícula de 12 ingredientes (3 filas x 4 columnas)
            ingredientGrid = K.Rect(panel, "IngredientsGrid", 315, 355, 510, 340);

            // Controles inferiores de la página izquierda
            pageText = K.Text(panel, "PageIndicator", 315, 548, 200, 22, "Página 1 de 1", 13, new Color(0.40f, 0.32f, 0.24f), false);
            K.Button(panel, "Prev", 135, 582, 125, 38, "◀ Anterior", () => { page = Math.Max(0, page - 1); Refresh(); }, K.Gold, K.Gold);
            K.Button(panel, "Clear", 315, 582, 160, 38, "Limpiar Mezcla", () => { selected.Clear(); Refresh(); }, new Color(0.88f, 0.70f, 0.50f), new Color(0.80f, 0.60f, 0.40f));
            K.Button(panel, "Next", 495, 582, 125, 38, "Siguiente ▶", () => { page++; Refresh(); }, K.Gold, K.Gold);

            // ==========================================
            // PÁGINA DERECHA: Técnica, Olla y Acción
            // Centrada en X = 885, Y = 380, W = 540, H = 480
            // ==========================================
            K.Shape(panel, "RightPaper", 885, 380, 540, 480, KitchenGlyph.Rounded,
                new Color(1f, 0.97f, 0.84f), new Color(0.95f, 0.90f, 0.78f));

            // Paso 2: Técnica Culinaria
            K.Text(panel, "TechniquesTitle", 885, 160, 500, 28, "2. Técnica Culinaria", 20, inkDark, false);
            techniqueSubtitleText = K.Text(panel, "TechniqueSubtitle", 885, 186, 500, 22, "Técnica del equipo", 13, new Color(0.38f, 0.30f, 0.22f), false);

            // Contenedor de botones de técnica dentro de la página derecha
            techniqueGroup = K.Rect(panel, "TechniqueButtons", 885, 238, 510, 80);

            // Paso 3: Olla / Bandeja de Mezcla Actual
            K.Shape(panel, "PotTray", 885, 342, 500, 86, KitchenGlyph.Rounded,
                new Color(0.92f, 0.85f, 0.72f), new Color(0.85f, 0.76f, 0.62f));
            selectionTitleText = K.Text(panel, "PotTitle", 885, 312, 480, 24, "3. Olla de Mezcla: 0 / 8 unidades", 15, inkDark, false);
            selectionText = K.Text(panel, "Selection", 885, 354, 480, 48, "Toca ingredientes de la despensa para agregarlos a la olla.", 14, new Color(0.40f, 0.32f, 0.24f), false);

            // Paso 4: Resultado, Consejo y Botón Principal
            K.Shape(panel, "ResultPlate", 685, 440, 88, 88, KitchenGlyph.Rounded,
                new Color(1f, 0.96f, 0.88f), new Color(0.85f, 0.78f, 0.68f));
            resultIcon = K.Image(panel, "ResultImage", 685, 440, 80, 80, null);
            feedbackText = K.Text(panel, "Feedback", 920, 440, 360, 68, "Prepara tu primera mezcla.", 14, inkDark, false);

            // Botón de Acción Principal dentro de la página derecha
            K.Button(panel, "Try", 885, 535, 460, 50, "¡EXPERIMENTAR MEZCLA!", Attempt, K.Green, new Color(0.42f, 0.68f, 0.20f), inkDark);

            RefreshStationHeader();
            Refresh();
        }

        private string GetStationDisplayName()
        {
            if (targetStationComponent is Cooking.CookingStation cs)
            {
                return cs.stationData != null ? cs.stationData.stationName : cs.stationType.ToString();
            }
            if (targetStationComponent is Cooking.ApplianceWorkstation aw)
            {
                return aw.Title;
            }
            if (targetStationComponent is Crafting.CraftingStation craft)
            {
                return craft.stationName;
            }
            return "Cocina General";
        }

        private string GetMethodDisplayName(CookingMethod method)
        {
            switch (method)
            {
                case CookingMethod.Ninguno: return "Mezclar en Frío";
                case CookingMethod.Asado: return "Asar a la Plancha/Parrilla";
                case CookingMethod.Frito: return "Freír en Aceite";
                case CookingMethod.Cocido: return "Cocer en Olla";
                case CookingMethod.Horneado: return "Hornear";
                default: return method.ToString();
            }
        }

        private void RefreshStationHeader()
        {
            if (stationTitleText == null) return;
            string stationName = GetStationDisplayName();
            Sprite stationSprite = null;

            if (targetStationComponent is Cooking.CookingStation cs)
            {
                stationSprite = cs.stationData != null && cs.stationData.spriteFront != null ? cs.stationData.spriteFront : (cs.stationData != null ? cs.stationData.icon : (cs.GetComponent<SpriteRenderer>() is var spriteRendererRef && spriteRendererRef != null ? spriteRendererRef.sprite : null));
            }
            else if (targetStationComponent is Cooking.ApplianceWorkstation aw)
            {
                stationSprite = aw.ApplianceSprite;
            }
            else if (targetStationComponent is Crafting.CraftingStation craft)
            {
                stationSprite = (craft.GetComponent<SpriteRenderer>() is var spriteRendererRef2 && spriteRendererRef2 != null ? spriteRendererRef2.sprite : null);
            }

            stationTitleText.text = "Equipo: " + stationName;
            if (stationIcon != null)
            {
                stationIcon.sprite = stationSprite;
                stationIcon.enabled = stationSprite != null;
            }
        }

        private void Refresh()
        {
            if (ingredientGrid == null || techniqueGroup == null) return;
            navigationDirty = true;
            var inventory = InventoryManager.Instance;
            available.Clear();
            if (inventory != null)
            {
                foreach (var ing in allIngredients.Values)
                {
                    if (inventory.GetItemCount(ing.ingredientID) > 0)
                        available.Add(ing);
                }
            }
            available.Sort((a, b) => string.CompareOrdinal(a.ingredientName, b.ingredientName));

            int maxPages = Mathf.Max(1, Mathf.CeilToInt((float)available.Count / PAGE_SIZE));
            page = Mathf.Clamp(page, 0, maxPages - 1);
            if (pageText != null)
            {
                pageText.text = available.Count > 0 ? $"Página {page + 1} de {maxPages}" : "Sin ingredientes disponibles";
            }

            K.Clear(ingredientGrid);
            if (available.Count == 0)
            {
                bool cityAllowed = CityAccessConfig.IsCityAccessAllowed(out _);
                string cityHint = cityAllowed
                    ? "Visita los puestos de la plaza o cosecha en tu huerto."
                    : "Compra ingredientes en la tienda del teléfono o en tu huerto.";
                K.Text(ingredientGrid, "EmptyMsg", 255, 170, 460, 60,
                    $"No tienes ingredientes en la despensa.\n{cityHint}", 14, new Color(0.45f, 0.38f, 0.30f), false);
            }
            else
            {
                int first = page * PAGE_SIZE;
                int countOnPage = Math.Min(first + PAGE_SIZE, available.Count);
                for (int i = first; i < countOnPage; i++)
                {
                    IngredientSO ingredient = available[i];
                    int idx = i - first;
                    int col = idx % 4;
                    int row = idx / 4;

                    float x = 64f + col * 127.5f;
                    float y = 57f + row * 113.3f;

                    int stocked = inventory != null ? inventory.GetItemCount(ingredient.ingredientID) : 0;
                    int current = selected.TryGetValue(ingredient.ingredientID, out int num) ? num : 0;

                    Color cardBg = current > 0 ? new Color(0.72f, 0.88f, 0.52f) : new Color(0.93f, 0.86f, 0.74f);
                    Color cardBorder = current > 0 ? new Color(0.30f, 0.55f, 0.18f) : brown;

                    var btn = K.Button(ingredientGrid, "Ingredient_" + idx, x, y, 116, 98, "", () => Add(ingredient), cardBg, cardBorder);

                    K.Image(btn.transform, "Icon", 58, 30, 44, 42, ingredient.icon);
                    K.Text(btn.transform, "Name", 58, 68, 110, 26, ingredient.ingredientName, 11, inkDark, false);

                    Color badgeColor = current > 0 ? new Color(0.20f, 0.45f, 0.12f) : new Color(0.45f, 0.38f, 0.30f);
                    K.Text(btn.transform, "Count", 88, 16, 44, 18, (current > 0 ? $"+{current} / " : "") + stocked, 10, badgeColor, false);
                }
            }

            // Auto-selección de la técnica adecuada si la actual no está permitida
            if (targetStationComponent != null && !RecipeExperimentService.IsTechniqueAllowedForStation(selectedMethod, targetStationComponent, out _))
            {
                foreach (var m in methods)
                {
                    if (RecipeExperimentService.IsTechniqueAllowedForStation(m, targetStationComponent, out _))
                    {
                        selectedMethod = m;
                        break;
                    }
                }
            }

            // Actualizar subtítulo de técnica
            if (techniqueSubtitleText != null)
            {
                if (targetStationComponent != null)
                {
                    techniqueSubtitleText.text = $"Estación: {GetStationDisplayName()}  •  Técnica activa: {GetMethodDisplayName(selectedMethod)}";
                }
                else
                {
                    techniqueSubtitleText.text = $"Mesa General  •  Técnica activa: {GetMethodDisplayName(selectedMethod)}";
                }
            }

            // Renderizar los 5 botones de técnica con orden perfecto (Fila 1: 3 botones, Fila 2: 2 botones)
            K.Clear(techniqueGroup);
            for (int i = 0; i < methods.Length; i++)
            {
                var method = methods[i];
                bool isAllowed = targetStationComponent == null || RecipeExperimentService.IsTechniqueAllowedForStation(method, targetStationComponent, out _);

                float btnX = i < 3 ? (85f + i * 170f) : (170f + (i - 3) * 170f);
                float btnY = i < 3 ? 20f : 58f;

                Color btnBg;
                Color btnBorder;
                string btnLabel;

                if (isAllowed)
                {
                    if (selectedMethod == method)
                    {
                        btnBg = K.Green;
                        btnBorder = K.Gold;
                        btnLabel = "✔ " + labels[i];
                    }
                    else
                    {
                        btnBg = new Color(0.92f, 0.85f, 0.72f);
                        btnBorder = brown;
                        btnLabel = labels[i];
                    }
                }
                else
                {
                    btnBg = new Color(0.60f, 0.58f, 0.55f, 0.40f);
                    btnBorder = new Color(0.40f, 0.38f, 0.36f);
                    btnLabel = "🔒 " + labels[i];
                }

                Color textColor = isAllowed ? inkDark : new Color(0.45f, 0.42f, 0.38f);
                K.Button(techniqueGroup, "Technique_" + i, btnX, btnY, 150, 36, btnLabel, () =>
                {
                    if (isAllowed)
                    {
                        selectedMethod = method;
                        Refresh();
                    }
                    else if (feedbackText != null && targetStationComponent != null)
                    {
                        RecipeExperimentService.IsTechniqueAllowedForStation(method, targetStationComponent, out string failReason);
                        feedbackText.text = failReason;
                    }
                }, btnBg, btnBorder, textColor);
            }

            // Resumen de la olla de mezcla
            int totalUnits = 0;
            var summaryList = new List<string>();
            foreach (var pair in selected)
            {
                if (pair.Value > 0)
                {
                    totalUnits += pair.Value;
                    if (allIngredients.TryGetValue(pair.Key, out var ing))
                    {
                        summaryList.Add($"{ing.ingredientName} x{pair.Value}");
                    }
                }
            }

            if (selectionTitleText != null)
            {
                selectionTitleText.text = $"3. Olla de Mezcla: {totalUnits} de 8 unidades máximas";
            }

            if (selectionText != null)
            {
                if (totalUnits == 0)
                {
                    selectionText.text = "Toca ingredientes de la despensa (izquierda) para agregarlos a la olla.";
                    selectionText.color = new Color(0.45f, 0.38f, 0.30f);
                }
                else
                {
                    selectionText.text = string.Join("   •   ", summaryList);
                    selectionText.color = inkDark;
                }
            }
        }

        private void Add(IngredientSO ingredient)
        {
            if (ingredient == null || InventoryManager.Instance == null) return;
            int current = selected.TryGetValue(ingredient.ingredientID, out int n) ? n : 0;
            int total = 0; foreach (var v in selected.Values) total += v;

            if (total >= 8 || current >= InventoryManager.Instance.GetItemCount(ingredient.ingredientID))
            {
                // Al tocar un elemento saturado se elimina de la mezcla, sin consumirlo.
                selected.Remove(ingredient.ingredientID);
            }
            else
            {
                selected[ingredient.ingredientID] = current + 1;
            }
            Refresh();
        }

        private void Attempt()
        {
            if (targetStationComponent == null)
            {
                feedbackText.text = "Acércate a un equipo de cocina físico para experimentar.";
                return;
            }
            var service = RecipeExperimentService.Instance;
            if (service == null)
            {
                feedbackText.text = "Aún no está listo el servicio de experimentación.";
                return;
            }
            var offered = new List<IngredientRequirement>();
            foreach (var pair in selected)
            {
                if (pair.Value > 0 && allIngredients.TryGetValue(pair.Key, out var ing))
                    offered.Add(new IngredientRequirement { ingredient = ing, amount = pair.Value });
            }

            ExperimentEvaluation result = service.TryExperiment(offered, selectedMethod, targetStationComponent);
            feedbackText.text = result.feedback + (result.gainedXP ? " (+2 XP por la primera pista)" : "");
            if (result.consumed) feedbackText.text += " (Insumos consumidos).";

            Sprite resultSprite = Resources.Load<Sprite>(result.spritePath);
            if (result.outcome == ExperimentOutcome.Descubierta && result.recipe != null)
                resultSprite = (result.recipe.finishedDishSprite is var spriteRef && spriteRef != null ? spriteRef : (result.recipe.icon is var spriteRef2 && spriteRef2 != null ? spriteRef2 : resultSprite));

            resultIcon.sprite = resultSprite;
            resultIcon.enabled = resultSprite != null;

            if (result.consumed) selected.Clear();
            Refresh();
        }
    }
}
