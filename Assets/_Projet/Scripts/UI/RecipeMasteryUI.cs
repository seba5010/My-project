using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Panel de Maestría Culinaria que muestra el catálogo de recetas conocidas,
    /// sus estrellas de dominio (0 a 5), servicios exitosos y bonificaciones activas.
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

        [Header("UI Roots")]
        public GameObject panelRoot;
        public Button closeButton;
        public Transform listContainer;
        public Text totalStarsText;
        public Text masteredCountText;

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

            // Acción para acceder al laboratorio desde el recetario/maestría existente.
            // Usa recursos y botones ya implementados en KitchenReferenceLayout.
            if (root.Find("OpenExperimentationButton") == null)
            {
                KitchenReferenceLayout.Button(root, "OpenExperimentationButton", 90f, 43f, 160f, 43f,
                    "Experimentar", () => VillaDelChef.Discovery.RecipeExperimentUI.Open(),
                    KitchenReferenceLayout.Gold, KitchenReferenceLayout.Gold);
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
                    foreach (var r in recipes)
                    {
                        if (r != null)
                        {
                            CreateRecipeMasteryCard(r);
                        }
                    }
                }
            }
        }

        private void CreateRecipeMasteryCard(RecipeSO recipe)
        {
            bool isUnlocked = RecipeManager.Instance != null && RecipeManager.Instance.IsRecipeUnlocked(recipe.recipeID);
            int stars = RecipeMasteryManager.Instance != null ? RecipeMasteryManager.Instance.GetStars(recipe.recipeID) : 0;
            int servings = RecipeMasteryManager.Instance != null ? RecipeMasteryManager.Instance.GetServings(recipe.recipeID) : 0;
            int nextThreshold = RecipeMasteryManager.GetRequiredServingsForNextStar(stars);

            GameObject card = new GameObject($"MasteryCard_{recipe.recipeID}");
            card.transform.SetParent(listContainer, false);

            RectTransform rt = card.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(620, 96);

            Image bg = card.AddComponent<Image>();
            bg.color = isUnlocked ? new Color(0.18f, 0.20f, 0.28f, 0.95f) : new Color(0.12f, 0.12f, 0.15f, 0.85f);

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
            string lockTag = isUnlocked ? "" : " <color=#FF6666>[Bloqueado]</color>";
            titleText.text = $"<b>{recipe.recipeName}</b>{lockTag}  <color=#FFD700>{starString}</color>";
            UIFontHelper.ApplyCozyStyle(titleText, 16, Color.white, true);
            titleText.alignment = TextAnchor.MiddleLeft;
            titleText.raycastTarget = false;

            // Barra de progreso y servicios
            GameObject detailGO = new GameObject("Detail");
            detailGO.transform.SetParent(card.transform, false);
            RectTransform detailRt = detailGO.AddComponent<RectTransform>();
            detailRt.sizeDelta = new Vector2(400, 38);
            detailRt.anchoredPosition = new Vector2(-15f, -12f);
            Text detailText = detailGO.AddComponent<Text>();
            string progressInfo = stars >= 5 
                ? "<color=#55FF55>★ Nivel Máximo Alcanzado (40+ servidos)</color>" 
                : $"Servicios: <color=#88CCFF>{servings}</color> / {nextThreshold} para la próxima estrella";

            string rankTitle = RecipeMasteryManager.GetRankTitle(stars);
            detailText.text = $"{progressInfo}\nBono Activo: <color=#FFDD44>{rankTitle}</color>";
            UIFontHelper.ApplyCozyStyle(detailText, 12, new Color(0.85f, 0.85f, 0.85f), true);
            detailText.alignment = TextAnchor.MiddleLeft;
            detailText.supportRichText = true;
            detailText.raycastTarget = false;
        }

        /// <summary>
        /// Crea una ventana modal procedural de respaldo si la escena no tiene un GameObject prefijado en Canvas.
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
            rt.sizeDelta = new Vector2(700, 480);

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
            hRt.sizeDelta = new Vector2(500, 40);
            hRt.anchoredPosition = new Vector2(0, -15);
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
            sRt.sizeDelta = new Vector2(600, 26);
            sRt.anchoredPosition = new Vector2(0, -56);
            Text sText = summaryGO.AddComponent<Text>();
            sText.text = "";
            UIFontHelper.ApplyCozyStyle(sText, 14, Color.white, true);
            sText.alignment = TextAnchor.MiddleCenter;
            sText.supportRichText = true;
            ui.totalStarsText = sText;

            // Scroll View & Content Container
            GameObject scrollGO = new GameObject("ScrollContainer");
            scrollGO.transform.SetParent(modalGO.transform, false);
            RectTransform scRt = scrollGO.AddComponent<RectTransform>();
            scRt.anchorMin = new Vector2(0.5f, 0.5f);
            scRt.anchorMax = new Vector2(0.5f, 0.5f);
            scRt.pivot = new Vector2(0.5f, 0.5f);
            scRt.sizeDelta = new Vector2(640, 360);
            scRt.anchoredPosition = new Vector2(0, -30);

            ScrollRect sr = scrollGO.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;

            GameObject contentGO = new GameObject("Content");
            contentGO.transform.SetParent(scrollGO.transform, false);
            RectTransform cRt = contentGO.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 1f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(0.5f, 1f);
            cRt.sizeDelta = new Vector2(0, 800);

            VerticalLayoutGroup vlg = contentGO.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8;
            vlg.childForceExpandHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childControlHeight = false;
            vlg.childControlWidth = true;

            ContentSizeFitter csf = contentGO.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            sr.content = cRt;
            ui.listContainer = contentGO.transform;

            ui.EnsureLayoutIntegrity();
            ui.RefreshUI();
            return ui;
        }
    }
}
