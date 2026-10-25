using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Panel de Maestría Culinaria que muestra el catálogo de recetas conocidas,
    /// sus estrellas de dominio (0 a 5★), servicios exitosos y bonificaciones activas.
    /// Diseñado con Viewport y RectMask2D para contener el scroll dentro de la ventana modal.
    /// </summary>
    public class RecipeMasteryUI : MonoBehaviour
    {
        private static RecipeMasteryUI _instance;
        public static RecipeMasteryUI Instance
        {
            get
            {
                if (_instance == null)
                {
#if UNITY_2023_1_OR_NEWER
                    _instance = Object.FindAnyObjectByType<RecipeMasteryUI>(FindObjectsInactive.Include);
#else
                    _instance = Object.FindObjectOfType<RecipeMasteryUI>();
#endif
                }
                return _instance;
            }
            private set => _instance = value;
        }

        public enum MasteryTab
        {
            PlatosAprendidos = 0,
            PistasDescubrimiento = 1
        }

        [Header("UI Roots")]
        public GameObject panelRoot;
        public Button closeButton;
        public Transform listContainer;
        public Text totalStarsText;
        public Text masteredCountText;
        public Button tabLearnedButton;
        public Button tabCluesButton;
        private MasteryTab currentTab = MasteryTab.PlatosAprendidos;

        private void Awake()
        {
            if (_instance == null)
            {
                _instance = this;
            }
            else if (_instance != this)
            {
                Destroy(gameObject);
                return;
            }
        }

        public bool IsOpen => (panelRoot != null && panelRoot.activeSelf) || gameObject.activeSelf;

        private void Start()
        {
            EnsureLayoutIntegrity();

            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(Close);
                closeButton.onClick.AddListener(Close);
            }
            Close();
        }

        private void Update()
        {
            if (!IsOpen) return;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Close();
            }
        }

        public void EnsureLayoutIntegrity()
        {
            Transform root = panelRoot != null ? panelRoot.transform : transform;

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

                RectTransform closeRt = closeButton.GetComponent<RectTransform>();
                closeRt.anchorMin = new Vector2(1f, 1f);
                closeRt.anchorMax = new Vector2(1f, 1f);
                closeRt.pivot = new Vector2(1f, 1f);
                closeRt.sizeDelta = new Vector2(46f, 46f);
                closeRt.anchoredPosition = new Vector2(-14f, -14f);

                Image img = closeButton.GetComponent<Image>();
                img.color = new Color(0.92f, 0.25f, 0.25f, 1f);

                GameObject tObj = new GameObject("Text", typeof(RectTransform), typeof(Text), typeof(Shadow));
                tObj.transform.SetParent(closeButton.transform, false);
                RectTransform trt = tObj.GetComponent<RectTransform>();
                trt.anchorMin = Vector2.zero;
                trt.anchorMax = Vector2.one;
                trt.offsetMin = Vector2.zero;
                trt.offsetMax = Vector2.zero;
                UIFontHelper.SetupButton(closeButton, 1.10f, 0.90f);
                Text txt = tObj.GetComponent<Text>();
                if (txt != null)
                {
                    txt.text = "✕";
                    UIFontHelper.ApplyCozyStyle(txt, 22, Color.white, true);
                    txt.alignment = TextAnchor.MiddleCenter;
                    txt.raycastTarget = false;
                }
            }

            // Quitar botón «Experimentar» de Maestría según directiva del usuario.
            // La experimentación es estrictamente física en estaciones de cocina (CookStationUI).
            Transform rogueExpBtn = root.Find("OpenExperimentationButton");
            if (rogueExpBtn != null)
            {
                Destroy(rogueExpBtn.gameObject);
            }

            // Asegurar que listContainer cuente con ScrollRect y RectMask2D si proviene de prefab existente
            if (listContainer != null)
            {
                Transform parent = listContainer.parent;
                if (parent != null && parent.GetComponent<RectMask2D>() == null && parent.GetComponent<Mask>() == null)
                {
                    parent.gameObject.AddComponent<RectMask2D>();
                }
                var vlg = listContainer.GetComponent<VerticalLayoutGroup>();
                if (vlg != null)
                {
                    vlg.childForceExpandWidth = true;
                    vlg.childForceExpandHeight = false;
                    vlg.childControlWidth = true;
                    vlg.childControlHeight = false;
                }
                var csf = listContainer.GetComponent<ContentSizeFitter>();
                if (csf != null)
                {
                    csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                }
            }
        }

        public void Toggle()
        {
            if (panelRoot != null && panelRoot.activeSelf)
            {
                Close();
            }
            else
            {
                Open();
            }
        }

        public void Open()
        {
            EnsureLayoutIntegrity();
            if (panelRoot != null) panelRoot.SetActive(true);
            else gameObject.SetActive(true);

            RefreshUI();
        }

        public void Close()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            else gameObject.SetActive(false);
        }

        public void SwitchTab(MasteryTab tab)
        {
            currentTab = tab;
            RefreshUI();
        }

        /// <summary>
        /// Valida si una receta corresponde a un platillo final servible en el restaurante.
        /// Excluye materias primas, insumos de procesamiento intermedio (outputIngredient != null)
        /// y recetas de prueba o con precio nulo.
        /// </summary>
        public static bool IsServableDish(RecipeSO recipe)
        {
            if (recipe == null || string.IsNullOrEmpty(recipe.recipeID)) return false;
            if (recipe.outputIngredient != null) return false;
            if (recipe.sellPrice <= 0) return false;
            if (recipe.recipeID.StartsWith("test_", System.StringComparison.OrdinalIgnoreCase)) return false;
            return true;
        }

        public void RefreshUI()
        {
            if (RecipeMasteryManager.Instance == null || RecipeManager.Instance == null) return;

            int totalStars = RecipeMasteryManager.Instance.GetTotalMasteryStars();
            int masteredCount = RecipeMasteryManager.Instance.GetMasteredRecipesCount();

            if (totalStarsText != null)
            {
                totalStarsText.text = $"⭐ Estrellas de Maestría Totales: <color=#FFD700>{totalStars}</color>";
            }

            if (masteredCountText != null)
            {
                masteredCountText.text = $"🏆 Platos con Maestría Máxima (5★): <color=#55FF55>{masteredCount}</color>";
            }

            if (listContainer != null)
            {
                // Limpiar tarjetas anteriores
                for (int i = listContainer.childCount - 1; i >= 0; i--)
                {
                    Destroy(listContainer.GetChild(i).gameObject);
                }

                var recipes = RecipeManager.Instance.allRecipes;
                if (recipes != null)
                {
                    int renderedCount = 0;
                    foreach (var r in recipes)
                    {
                        if (!IsServableDish(r)) continue;

                        bool isUnlocked = RecipeManager.Instance.IsRecipeUnlocked(r.recipeID);

                        if (currentTab == MasteryTab.PlatosAprendidos)
                        {
                            if (isUnlocked)
                            {
                                CreateRecipeMasteryCard(r, true);
                                renderedCount++;
                            }
                        }
                        else // MasteryTab.PistasDescubrimiento
                        {
                            if (!isUnlocked)
                            {
                                CreateRecipeClueCard(r);
                                renderedCount++;
                            }
                        }
                    }

                    if (renderedCount == 0)
                    {
                        CreateEmptyStateCard(currentTab == MasteryTab.PlatosAprendidos
                            ? "Aún no has dominado ningún platillo final.\n¡Aprende recetas y sírvelas a tus clientes para ganar estrellas!"
                            : "¡Felicitaciones! Has descubierto todas las recetas secretas de la villa.");
                    }
                }
            }
        }

        private void CreateEmptyStateCard(string message)
        {
            GameObject emptyCard = new GameObject("EmptyStateCard");
            emptyCard.transform.SetParent(listContainer, false);
            RectTransform rt = emptyCard.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(620, 80);
            Image bg = emptyCard.AddComponent<Image>();
            bg.color = new Color(0.15f, 0.14f, 0.20f, 0.85f);

            GameObject textGO = new GameObject("EmptyText");
            textGO.transform.SetParent(emptyCard.transform, false);
            RectTransform trt = textGO.AddComponent<RectTransform>();
            trt.sizeDelta = new Vector2(580, 60);
            trt.anchoredPosition = Vector2.zero;
            Text txt = textGO.AddComponent<Text>();
            txt.text = message;
            UIFontHelper.ApplyCozyStyle(txt, 14, new Color(0.85f, 0.82f, 0.75f), true);
            txt.alignment = TextAnchor.MiddleCenter;
            txt.raycastTarget = false;
        }

        private void CreateRecipeMasteryCard(RecipeSO recipe, bool isUnlocked)
        {
            int stars = RecipeMasteryManager.Instance != null ? RecipeMasteryManager.Instance.GetStars(recipe.recipeID) : 0;
            int servings = RecipeMasteryManager.Instance != null ? RecipeMasteryManager.Instance.GetServings(recipe.recipeID) : 0;
            int nextThreshold = RecipeMasteryManager.GetRequiredServingsForNextStar(stars);

            GameObject card = new GameObject($"MasteryCard_{recipe.recipeID}");
            card.transform.SetParent(listContainer, false);

            RectTransform rt = card.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(620, 96);

            Image bg = card.AddComponent<Image>();
            // Estado 3: Platillo dominado (5★) vs Estado 2: En progreso (1-4★) vs Estado 1: Aprendido sin estrellas (0★)
            if (stars >= 5) bg.color = new Color(0.24f, 0.20f, 0.10f, 0.98f);
            else if (stars > 0) bg.color = new Color(0.16f, 0.20f, 0.30f, 0.95f);
            else bg.color = new Color(0.16f, 0.16f, 0.20f, 0.92f);

            // Icono del plato
            GameObject iconGO = new GameObject("Icon");
            iconGO.transform.SetParent(card.transform, false);
            RectTransform iconRt = iconGO.AddComponent<RectTransform>();
            iconRt.sizeDelta = new Vector2(56, 56);
            iconRt.anchoredPosition = new Vector2(-260f, 0f);
            Image img = iconGO.AddComponent<Image>();
            if (recipe.icon != null) img.sprite = recipe.icon;
            img.color = isUnlocked ? Color.white : new Color(0.4f, 0.4f, 0.4f, 0.8f);

            // Texto de Nombre y Estrellas
            GameObject titleGO = new GameObject("Title");
            titleGO.transform.SetParent(card.transform, false);
            RectTransform titleRt = titleGO.AddComponent<RectTransform>();
            titleRt.sizeDelta = new Vector2(400, 26);
            titleRt.anchoredPosition = new Vector2(-15f, 24f);
            Text titleText = titleGO.AddComponent<Text>();
            string starString = new string('★', stars) + new string('☆', 5 - stars);
            string stateBadge = stars >= 5 
                ? "<color=#55FF55>[¡DOMINADO!]</color>" 
                : (stars > 0 ? $"<color=#88CCFF>[Progreso {stars}★]</color>" : "<color=#DDAA77>[Sin Estrellas]</color>");
            titleText.text = $"<b>{recipe.recipeName}</b>  <color=#FFD700>{starString}</color> {stateBadge}";
            UIFontHelper.ApplyCozyStyle(titleText, 16, Color.white, true);
            titleText.alignment = TextAnchor.MiddleLeft;
            titleText.raycastTarget = false;

            // Barra de progreso, tandas técnicas y servicios
            GameObject detailGO = new GameObject("Detail");
            detailGO.transform.SetParent(card.transform, false);
            RectTransform detailRt = detailGO.AddComponent<RectTransform>();
            detailRt.sizeDelta = new Vector2(400, 44);
            detailRt.anchoredPosition = new Vector2(-15f, -12f);
            Text detailText = detailGO.AddComponent<Text>();
            int kitchenBatches = RecipeManager.Instance != null ? RecipeManager.Instance.GetCompletedBatches(recipe.recipeID) : 0;
            int techStars = VillaDelChef.Cooking.CookingRules.MasteryStars(kitchenBatches);
            string techStarStr = new string('★', techStars) + new string('☆', 3 - techStars);

            string progressInfo = stars >= 5 
                ? "<color=#55FF55>★ Nivel Máximo de Maestría (40+ servidos)</color>" 
                : $"Servicios a Clientes: <color=#88CCFF>{servings}</color> / {nextThreshold} para la próxima estrella";

            string rankTitle = RecipeMasteryManager.GetRankTitle(stars);
            detailText.text = $"{progressInfo}  <color=#CCCCCC>| Dominio en estación: <color=#FFDD44>{techStarStr}</color> ({kitchenBatches} tandas)</color>\nBono Activo: <color=#FFDD44>{rankTitle}</color>";
            UIFontHelper.ApplyCozyStyle(detailText, 11, new Color(0.85f, 0.85f, 0.85f), true);
            detailText.alignment = TextAnchor.MiddleLeft;
            detailText.supportRichText = true;
            detailText.raycastTarget = false;
        }

        private void CreateRecipeClueCard(RecipeSO recipe)
        {
            GameObject card = new GameObject($"ClueCard_{recipe.recipeID}");
            card.transform.SetParent(listContainer, false);

            RectTransform rt = card.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(620, 86);

            Image bg = card.AddComponent<Image>();
            bg.color = new Color(0.14f, 0.13f, 0.17f, 0.90f);

            // Icono silueta
            GameObject iconGO = new GameObject("Icon");
            iconGO.transform.SetParent(card.transform, false);
            RectTransform iconRt = iconGO.AddComponent<RectTransform>();
            iconRt.sizeDelta = new Vector2(48, 48);
            iconRt.anchoredPosition = new Vector2(-260f, 0f);
            Image img = iconGO.AddComponent<Image>();
            if (recipe.icon != null) img.sprite = recipe.icon;
            img.color = new Color(0.35f, 0.35f, 0.40f, 0.65f);

            // Título: Estado 4 (Secreto por Descubrir) vs Estado 5 (Bloqueado por Nivel/Requisito)
            bool isSecret = recipe.discoveryMode != RecipeDiscoveryMode.Automatico;
            string badge = isSecret 
                ? "<color=#BB88FF>📜 [Secreto por Descubrir]</color>" 
                : "<color=#FF7777>🔒 [Bloqueado por Requisitos]</color>";

            GameObject titleGO = new GameObject("Title");
            titleGO.transform.SetParent(card.transform, false);
            RectTransform titleRt = titleGO.AddComponent<RectTransform>();
            titleRt.sizeDelta = new Vector2(400, 24);
            titleRt.anchoredPosition = new Vector2(-15f, 18f);
            Text titleText = titleGO.AddComponent<Text>();
            titleText.text = $"<color=#AAAAAA>{recipe.recipeName}</color> {badge}";
            UIFontHelper.ApplyCozyStyle(titleText, 15, Color.white, true);
            titleText.alignment = TextAnchor.MiddleLeft;
            titleText.raycastTarget = false;

            // Pista o Requisito de desbloqueo
            GameObject clueGO = new GameObject("Clue");
            clueGO.transform.SetParent(card.transform, false);
            RectTransform clueRt = clueGO.AddComponent<RectTransform>();
            clueRt.sizeDelta = new Vector2(420, 34);
            clueRt.anchoredPosition = new Vector2(-15f, -12f);
            Text clueText = clueGO.AddComponent<Text>();

            string hint = "Se desbloquea explorando la villa y conversando con los habitantes.";
            if (recipe.discoveryMode == RecipeDiscoveryMode.Experimentacion)
            {
                hint = $"🧪 Se descubre experimentando en {recipe.requiredStation} (Técnica: {recipe.experimentMethod}).";
            }
            else if (recipe.discoveryMode == RecipeDiscoveryMode.Fragmentos || recipe.discoveryMode == RecipeDiscoveryMode.ExperimentoOFragmentos)
            {
                hint = $"📜 Requiere encontrar {recipe.requiredDiscoveryFragments} fragmentos de recetas ocultos en el valle.";
            }
            else if (recipe.unlockLevel > 1)
            {
                hint = $"⭐ Requiere alcanzar el Nivel {recipe.unlockLevel} de restaurante.";
            }

            clueText.text = $"<i>{hint}</i>";
            UIFontHelper.ApplyCozyStyle(clueText, 12, new Color(0.75f, 0.72f, 0.65f), true);
            clueText.alignment = TextAnchor.MiddleLeft;
            clueText.raycastTarget = false;
        }

        /// <summary>
        /// Crea una ventana modal procedural de respaldo con Viewport y RectMask2D,
        /// asegurando que el contenido quede 100% confinado dentro de la ventana.
        /// </summary>
        public static RecipeMasteryUI CreateFallbackModal()
        {
            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
            if (canvas == null) return null;

            GameObject modalGO = new GameObject("Modal_RecipeMastery");
            modalGO.transform.SetParent(canvas.transform, false);

            RectTransform rt = modalGO.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(720, 520);

            Image bg = modalGO.AddComponent<Image>();
            bg.color = new Color(0.10f, 0.12f, 0.18f, 0.98f);

            var ui = modalGO.AddComponent<RecipeMasteryUI>();
            ui.panelRoot = modalGO;

            // Encabezado
            GameObject headerGO = new GameObject("Header");
            headerGO.transform.SetParent(modalGO.transform, false);
            RectTransform hRt = headerGO.AddComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0.5f, 1f);
            hRt.anchorMax = new Vector2(0.5f, 1f);
            hRt.pivot = new Vector2(0.5f, 1f);
            hRt.sizeDelta = new Vector2(500, 36);
            hRt.anchoredPosition = new Vector2(0, -14);
            Text hText = headerGO.AddComponent<Text>();
            hText.text = "⭐ MAESTRÍA CULINARIA DE LA VILLA";
            UIFontHelper.ApplyCozyStyle(hText, 20, new Color(1f, 0.88f, 0.2f), true);
            hText.alignment = TextAnchor.MiddleCenter;

            // Resumen de estrellas
            GameObject summaryGO = new GameObject("Summary");
            summaryGO.transform.SetParent(modalGO.transform, false);
            RectTransform sRt = summaryGO.AddComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.5f, 1f);
            sRt.anchorMax = new Vector2(0.5f, 1f);
            sRt.pivot = new Vector2(0.5f, 1f);
            sRt.sizeDelta = new Vector2(600, 24);
            sRt.anchoredPosition = new Vector2(0, -50);
            Text sText = summaryGO.AddComponent<Text>();
            sText.text = "";
            UIFontHelper.ApplyCozyStyle(sText, 13, Color.white, true);
            sText.alignment = TextAnchor.MiddleCenter;
            sText.supportRichText = true;
            ui.totalStarsText = sText;

            // Barra de pestañas fijas: Platos Dominados vs Pistas
            GameObject tabsGO = new GameObject("TabsBar");
            tabsGO.transform.SetParent(modalGO.transform, false);
            RectTransform tabRt = tabsGO.AddComponent<RectTransform>();
            tabRt.anchorMin = new Vector2(0.5f, 1f);
            tabRt.anchorMax = new Vector2(0.5f, 1f);
            tabRt.pivot = new Vector2(0.5f, 1f);
            tabRt.sizeDelta = new Vector2(640, 34);
            tabRt.anchoredPosition = new Vector2(0, -78);

            // Botón Tab 1
            GameObject b1GO = new GameObject("TabLearned", typeof(RectTransform), typeof(Image), typeof(Button));
            b1GO.transform.SetParent(tabsGO.transform, false);
            RectTransform b1Rt = b1GO.GetComponent<RectTransform>();
            b1Rt.anchoredPosition = new Vector2(-150, 0);
            b1Rt.sizeDelta = new Vector2(240, 30);
            b1GO.GetComponent<Image>().color = new Color(0.24f, 0.35f, 0.28f, 0.95f);
            ui.tabLearnedButton = b1GO.GetComponent<Button>();
            ui.tabLearnedButton.onClick.AddListener(() => ui.SwitchTab(MasteryTab.PlatosAprendidos));

            GameObject b1T = new GameObject("Text", typeof(RectTransform), typeof(Text));
            b1T.transform.SetParent(b1GO.transform, false);
            Text t1 = b1T.GetComponent<Text>();
            t1.text = "⭐ Platos Dominados";
            UIFontHelper.ApplyCozyStyle(t1, 13, Color.white, true);
            t1.alignment = TextAnchor.MiddleCenter;

            // Botón Tab 2
            GameObject b2GO = new GameObject("TabClues", typeof(RectTransform), typeof(Image), typeof(Button));
            b2GO.transform.SetParent(tabsGO.transform, false);
            RectTransform b2Rt = b2GO.GetComponent<RectTransform>();
            b2Rt.anchoredPosition = new Vector2(150, 0);
            b2Rt.sizeDelta = new Vector2(240, 30);
            b2GO.GetComponent<Image>().color = new Color(0.28f, 0.24f, 0.35f, 0.95f);
            ui.tabCluesButton = b2GO.GetComponent<Button>();
            ui.tabCluesButton.onClick.AddListener(() => ui.SwitchTab(MasteryTab.PistasDescubrimiento));

            GameObject b2T = new GameObject("Text", typeof(RectTransform), typeof(Text));
            b2T.transform.SetParent(b2GO.transform, false);
            Text t2 = b2T.GetComponent<Text>();
            t2.text = "📜 Pistas y Secretos";
            UIFontHelper.ApplyCozyStyle(t2, 13, Color.white, true);
            t2.alignment = TextAnchor.MiddleCenter;

            // Scroll View & Content Container con VIEWPORT y RECTMASK2D
            GameObject scrollGO = new GameObject("ScrollContainer");
            scrollGO.transform.SetParent(modalGO.transform, false);
            RectTransform scRt = scrollGO.AddComponent<RectTransform>();
            scRt.anchorMin = new Vector2(0.5f, 0f);
            scRt.anchorMax = new Vector2(0.5f, 1f);
            scRt.pivot = new Vector2(0.5f, 0.5f);
            scRt.sizeDelta = new Vector2(660, 0);
            scRt.offsetMin = new Vector2(-330, 20);
            scRt.offsetMax = new Vector2(330, -120);

            ScrollRect sr = scrollGO.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;

            // Viewport con RectMask2D
            GameObject viewportGO = new GameObject("Viewport");
            viewportGO.transform.SetParent(scrollGO.transform, false);
            RectTransform vpRt = viewportGO.AddComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.one;
            vpRt.sizeDelta = Vector2.zero;
            vpRt.pivot = new Vector2(0.5f, 0.5f);
            viewportGO.AddComponent<RectMask2D>();

            GameObject contentGO = new GameObject("Content");
            contentGO.transform.SetParent(viewportGO.transform, false);
            RectTransform cRt = contentGO.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 1f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(0.5f, 1f);
            cRt.sizeDelta = new Vector2(0, 800);

            VerticalLayoutGroup vlg = contentGO.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8;
            vlg.padding = new RectOffset(4, 4, 4, 4);
            vlg.childForceExpandHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childControlHeight = false;
            vlg.childControlWidth = true;

            ContentSizeFitter csf = contentGO.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            sr.viewport = vpRt;
            sr.content = cRt;
            ui.listContainer = contentGO.transform;

            ui.EnsureLayoutIntegrity();
            ui.RefreshUI();
            return ui;
        }
    }
}
