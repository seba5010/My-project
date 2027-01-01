using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI.MainMenu;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Panel de Maestría Culinaria que muestra el catálogo de recetas conocidas,
    /// sus estrellas de dominio (0 a 5★), servicios exitosos y bonificaciones activas.
    /// Diseñado con escalado responsivo para cualquier pantalla/orientación, Viewport con RectMask2D,
    /// sorting order prioritario y anclaje estricto a Screen Space Canvas para prevenir distorsiones en World Space.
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
        public RectTransform windowTransform;
        public GameObject backdrop;
        public Button closeButton;
        public ScrollRect scrollRect;
        public Transform listContainer;
        public Text totalStarsText;
        public Text masteredCountText;
        public Button tabLearnedButton;
        public Button tabCluesButton;
        public Text tabLearnedText;
        public Text tabCluesText;

        private MasteryTab currentTab = MasteryTab.PlatosAprendidos;

        // Caché de adaptación a pantalla para evitar recalcular innecesariamente en cada frame
        private Rect _lastSafeArea;
        private Vector2Int _lastScreenSize;
        private float _lastScaleFactor = -1f;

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

            EnsureCanvasIntegrity();
            SubscribeEvents();
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
            if (_instance == this) _instance = null;
        }

        private void OnDisable()
        {
            SetBackdropActive(false);
        }

        private void SubscribeEvents()
        {
            UnsubscribeEvents();
            GameEvents.OnRecipeMasteryUpgraded += HandleMasteryUpgraded;
            GameEvents.OnCustomerServed += HandleCustomerServed;
            GameEvents.OnDishReady += HandleDishReady;
            GameEvents.OnProductionBatchRecorded += HandleProductionBatchRecorded;
            GameEvents.OnLevelUp += HandleLevelUp;
        }

        private void UnsubscribeEvents()
        {
            GameEvents.OnRecipeMasteryUpgraded -= HandleMasteryUpgraded;
            GameEvents.OnCustomerServed -= HandleCustomerServed;
            GameEvents.OnDishReady -= HandleDishReady;
            GameEvents.OnProductionBatchRecorded -= HandleProductionBatchRecorded;
            GameEvents.OnLevelUp -= HandleLevelUp;
        }

        private void HandleMasteryUpgraded(string recipeID, int newStars)
        {
            if (IsOpen) RefreshUI();
        }

        private void HandleCustomerServed(object customer, bool satisfied)
        {
            if (IsOpen) RefreshUI();
        }

        private void HandleDishReady(object dishInstance)
        {
            if (IsOpen) RefreshUI();
        }

        private void HandleProductionBatchRecorded(string recipeID)
        {
            if (IsOpen) RefreshUI();
        }

        private void HandleLevelUp(int newLevel)
        {
            if (IsOpen) RefreshUI();
        }

        public bool IsOpen => panelRoot != null ? panelRoot.activeInHierarchy : gameObject.activeInHierarchy;

        public static bool IsBlockedByPhoneOrTutorial()
        {
            if (PhoneUIController.Instance != null && PhoneUIController.Instance.BlocksWorldInput) return true;
            TutorialUI tut = TutorialUI.Instance;
            if (tut == null || !tut.isActiveAndEnabled) return false;
            GameObject tutRoot = tut.panelRoot != null ? tut.panelRoot : tut.gameObject;
            return tutRoot != null && tutRoot.activeInHierarchy;
        }

        private void Start()
        {
            EnsureCanvasIntegrity();
            EnsureLayoutIntegrity();

            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(Close);
                closeButton.onClick.AddListener(Close);
                closeButton.transform.SetAsLastSibling();
            }

            if (backdrop == null)
            {
                Transform root = panelRoot != null ? panelRoot.transform : transform;
                Transform bd = root.Find("Backdrop");
                if (bd == null && root.parent != null) bd = root.parent.Find("Backdrop");
                if (bd != null) backdrop = bd.gameObject;
            }
            if (backdrop != null)
            {
                Button bdBtn = backdrop.GetComponent<Button>();
                if (bdBtn != null)
                {
                    bdBtn.transition = Selectable.Transition.None;
                    bdBtn.onClick.RemoveListener(Close);
                    bdBtn.onClick.AddListener(Close);
                }
                SetBackdropActive(IsOpen);
            }
            // Si se creó y abrió en el mismo clic, Start no debe cerrarlo (el primer toque no hacía nada).
            if (!openedOnce) Close();
        }

        private void Update()
        {
            if (!IsOpen) return;
            if (EscapeRouter.TryConsume(EscapePriority.Panel, IsEscapePressed()))
            {
                Close();
            }
        }

        private static bool IsEscapePressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame == true) return true;
#endif
            return Input.GetKeyDown(KeyCode.Escape);
        }

        private Canvas layoutCanvas;
        private Transform layoutRoot, layoutParent;

        private void LateUpdate()
        {
            if (!IsOpen) return;
            Transform root = panelRoot != null ? panelRoot.transform : transform;
            if (layoutCanvas == null || root != layoutRoot || root.parent != layoutParent ||
                layoutCanvas.renderMode != RenderMode.ScreenSpaceOverlay || !root.IsChildOf(layoutCanvas.transform))
                EnsureCanvasIntegrity();
            float currentScale = layoutCanvas != null && layoutCanvas.rootCanvas != null
                ? Mathf.Max(0.01f, layoutCanvas.rootCanvas.scaleFactor)
                : 1f;
            if (layoutCanvas == null || Screen.safeArea != _lastSafeArea ||
                Screen.width != _lastScreenSize.x || Screen.height != _lastScreenSize.y ||
                !Mathf.Approximately(currentScale, _lastScaleFactor))
            {
                AdaptToScreen(false);
            }
        }

        /// <summary>
        /// Garantiza que el modal esté anidado estrictamente en un Canvas de pantalla (Screen Space Overlay),
        /// reparentándolo automáticamente si se encuentra en un Canvas de Mundo o Camera.
        /// </summary>
        public void EnsureCanvasIntegrity()
        {
            Transform root = panelRoot != null ? panelRoot.transform : transform;

            // Si el GameObject raíz tiene un Canvas propio que rompe el escalado de overlay, removerlo
            layoutRoot = root;
            layoutParent = root.parent;
            layoutCanvas = null;
            Canvas ownCanvas = root.GetComponent<Canvas>();
            if (ownCanvas != null && !ownCanvas.isRootCanvas)
            {
                Destroy(ownCanvas);
                GraphicRaycaster gr = root.GetComponent<GraphicRaycaster>();
                if (gr != null) Destroy(gr);
            }

            Canvas currentCanvas = root.GetComponentInParent<Canvas>();
            if (currentCanvas == null || UICanvasHelper.IsWorldSpace(currentCanvas) || currentCanvas.renderMode == RenderMode.ScreenSpaceCamera)
            {
                Canvas screenCanvas = UICanvasHelper.GetModalOverlayCanvas();
                if (screenCanvas != null && screenCanvas != currentCanvas)
                {
                    root.SetParent(screenCanvas.transform, false);
                    RectTransform rt = root as RectTransform;
                    if (rt != null)
                    {
                        rt.anchorMin = Vector2.zero;
                        rt.anchorMax = Vector2.one;
                        rt.offsetMin = Vector2.zero;
                        rt.offsetMax = Vector2.zero;
                        rt.localScale = Vector3.one;
                    }
                }
            }
        }

        /// <summary>
        /// Adapta dinámicamente la ventana modal para ajustarse a cualquier resolución (4K, 1080p, móviles, safe area).
        /// Solo recalcula si hubo un cambio efectivo en la resolución o safe area para óptimo rendimiento.
        /// </summary>
        public void AdaptToScreen(bool force = false)
        {
            if (windowTransform == null)
            {
                Transform root = panelRoot != null ? panelRoot.transform : transform;
                windowTransform = root.Find("Window") as RectTransform;
                if (windowTransform == null) windowTransform = root as RectTransform;
            }

            if (windowTransform == null) return;

            if (force || layoutCanvas == null || !windowTransform.IsChildOf(layoutCanvas.transform))
                layoutCanvas = windowTransform.GetComponentInParent<Canvas>();
            Canvas canvas = layoutCanvas;
            if (canvas == null) return;

            float scaleFactor = canvas.rootCanvas != null ? Mathf.Max(0.01f, canvas.rootCanvas.scaleFactor) : 1f;
            Rect safe = Screen.safeArea;
            Vector2Int currentScreen = new Vector2Int(Screen.width, Screen.height);

            if (!force && safe == _lastSafeArea && currentScreen == _lastScreenSize && Mathf.Approximately(scaleFactor, _lastScaleFactor))
            {
                return;
            }

            if (UICanvasHelper.IsWorldSpace(canvas)) return;
            _lastSafeArea = safe;
            _lastScreenSize = currentScreen;
            _lastScaleFactor = scaleFactor;

            // En un canvas ScreenSpaceOverlay con CanvasScaler (1920x1080):
            // La resolución lógica en unidades de canvas es Screen / scaleFactor
            float safeLogicalWidth = safe.width / scaleFactor;
            float safeLogicalHeight = safe.height / scaleFactor;

            const float baseWidth = 1024f;
            const float baseHeight = 590f;
            const float margin = 24f;

            float maxScale = MobileTouchControlsUI.MaxEscalaVentana;
            float fitScale = Mathf.Min(maxScale, (safeLogicalWidth - margin) / baseWidth, (safeLogicalHeight - margin) / baseHeight);
            fitScale = Mathf.Clamp(fitScale, 0.45f, maxScale);

            windowTransform.localScale = Vector3.one * fitScale;
            windowTransform.sizeDelta = new Vector2(baseWidth, baseHeight);
            windowTransform.anchoredPosition = Vector2.zero;

            MainMenuController.ClampPanelToParent(windowTransform, 16f);
        }

        public void EnsureLayoutIntegrity()
        {
            Transform root = panelRoot != null ? panelRoot.transform : transform;

            if (windowTransform == null)
            {
                windowTransform = root.Find("Window") as RectTransform;
                if (windowTransform == null) windowTransform = root as RectTransform;
            }

            if (closeButton == null && windowTransform != null)
            {
                closeButton = (windowTransform.Find("CloseBtn") is var transformRef && transformRef != null ? transformRef.GetComponent<Button>() : null);
            }
            if (closeButton == null)
            {
                closeButton = (root.Find("CloseBtn") is var transformRef2 && transformRef2 != null ? transformRef2.GetComponent<Button>() : null);
            }

            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(Close);
                closeButton.onClick.AddListener(Close);
                RectTransform closeRt = closeButton.GetComponent<RectTransform>();
                if (closeRt != null) closeRt.sizeDelta = new Vector2(Mathf.Max(56f, closeRt.sizeDelta.x), Mathf.Max(56f, closeRt.sizeDelta.y));
                Image closeImg = closeButton.GetComponent<Image>();
                if (closeImg != null && closeImg.sprite == null)
                {
                    Sprite closeSprite = Resources.Load<Sprite>("UI/Buttons/ui_button_danger_9slice");
                    if (closeSprite != null) { closeImg.sprite = closeSprite; closeImg.type = Image.Type.Sliced; closeImg.color = Color.white; }
                }
                closeButton.transform.SetAsLastSibling();
            }

            if (backdrop == null)
            {
                Transform bd = root.Find("Backdrop");
                if (bd == null && root.parent != null) bd = root.parent.Find("Backdrop");
                if (bd != null) backdrop = bd.gameObject;
            }
            if (backdrop != null)
            {
                Button bdBtn = backdrop.GetComponent<Button>();
                if (bdBtn != null)
                {
                    bdBtn.transition = Selectable.Transition.None;
                    bdBtn.onClick.RemoveListener(Close);
                    bdBtn.onClick.AddListener(Close);
                }
                SetBackdropActive(IsOpen);
            }

            // Quitar botón «Experimentar» de Maestría según directiva del usuario.
            Transform rogueExpBtn = (windowTransform != null ? windowTransform : root).Find("OpenExperimentationButton");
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

            ApplyCozyWindowStyle();
        }

        private void ApplyCozyWindowStyle()
        {
            if (windowTransform == null) return;
            Image winImg = windowTransform.GetComponent<Image>();
            Sprite wood = Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice");
            if (winImg != null && wood != null)
            {
                winImg.sprite = wood;
                winImg.type = Image.Type.Sliced;
                winImg.color = Color.white;
            }

            Transform innerTr = windowTransform.Find("ParchmentInner");
            if (innerTr == null)
            {
                GameObject innerGO = new GameObject("ParchmentInner", typeof(RectTransform), typeof(Image));
                innerGO.transform.SetParent(windowTransform, false);
                innerGO.transform.SetAsFirstSibling();
                RectTransform innerRt = innerGO.GetComponent<RectTransform>();
                innerRt.anchorMin = Vector2.zero;
                innerRt.anchorMax = Vector2.one;
                innerRt.offsetMin = new Vector2(18f, 18f);
                innerRt.offsetMax = new Vector2(-18f, -18f);
                Image innerImg = innerGO.GetComponent<Image>();
                Sprite parchment = Resources.Load<Sprite>("UI/Panels/ui_parchment_9slice");
                if (parchment != null) { innerImg.sprite = parchment; innerImg.type = Image.Type.Sliced; innerImg.color = Color.white; }
                else innerImg.color = new Color(0.96f, 0.92f, 0.82f, 0.98f);
                innerImg.raycastTarget = false;
            }

            var header = windowTransform.Find("Header")?.GetComponent<Text>();
            if (header != null) UIFontHelper.ApplyCozyStyle(header, 30, new Color(0.20f, 0.12f, 0.08f), true);
            if (totalStarsText != null)
            {
                UIFontHelper.ApplyCozyStyle(totalStarsText, 20, new Color(0.20f, 0.12f, 0.08f), true);
                totalStarsText.horizontalOverflow = HorizontalWrapMode.Wrap;
                totalStarsText.verticalOverflow = VerticalWrapMode.Overflow;
            }
            if (tabLearnedText != null) UIFontHelper.ApplyCozyStyle(tabLearnedText, 20, new Color(0.20f, 0.12f, 0.08f), true);
            if (tabCluesText != null) UIFontHelper.ApplyCozyStyle(tabCluesText, 20, new Color(1f, 0.95f, 0.85f), true);

            if (closeButton != null)
            {
                RectTransform closeRt = closeButton.GetComponent<RectTransform>();
                if (closeRt != null) closeRt.sizeDelta = new Vector2(Mathf.Max(56f, closeRt.sizeDelta.x), Mathf.Max(56f, closeRt.sizeDelta.y));
            }
        }

        public void Toggle()
        {
            if (IsOpen)
            {
                Close();
            }
            else
            {
                Open();
            }
        }

        private void SetBackdropActive(bool active)
        {
            if (backdrop == null) return;
            Image bdImg = backdrop.GetComponent<Image>();
            if (bdImg != null) bdImg.raycastTarget = active;
            backdrop.SetActive(active);
        }

        private bool openedOnce;

        public void Open()
        {
            if (IsBlockedByPhoneOrTutorial()) return;
            openedOnce = true;

            EnsureCanvasIntegrity();
            EnsureLayoutIntegrity();

            if (panelRoot != null) panelRoot.SetActive(true);
            else gameObject.SetActive(true);

            SetBackdropActive(true);
            AdaptToScreen(true);
            UpdateTabVisuals();
            RefreshUI();
            ScrollToTop();
            if (closeButton != null) closeButton.transform.SetAsLastSibling();
        }

        public void Close()
        {
            SetBackdropActive(false);
            if (panelRoot != null) panelRoot.SetActive(false);
            else gameObject.SetActive(false);
        }

        public void SwitchTab(MasteryTab tab)
        {
            currentTab = tab;
            UpdateTabVisuals();
            RefreshUI();
            ScrollToTop();
        }

        public void ScrollToTop()
        {
            if (scrollRect != null)
            {
                scrollRect.verticalNormalizedPosition = 1f;
            }
        }

        private void UpdateTabVisuals()
        {
            if (tabLearnedButton != null)
            {
                var img = tabLearnedButton.GetComponent<Image>();
                if (img != null)
                {
                    if (img.sprite != null) img.color = currentTab == MasteryTab.PlatosAprendidos ? Color.white : new Color(0.78f, 0.72f, 0.64f, 1f);
                    else img.color = currentTab == MasteryTab.PlatosAprendidos ? new Color(0.24f, 0.42f, 0.28f, 1f) : new Color(0.18f, 0.20f, 0.26f, 0.85f);
                }
                if (tabLearnedText != null) tabLearnedText.color = new Color(0.20f, 0.12f, 0.08f);
            }

            if (tabCluesButton != null)
            {
                var img = tabCluesButton.GetComponent<Image>();
                if (img != null)
                {
                    if (img.sprite != null) img.color = currentTab == MasteryTab.PistasDescubrimiento ? Color.white : new Color(0.78f, 0.72f, 0.64f, 1f);
                    else img.color = currentTab == MasteryTab.PistasDescubrimiento ? new Color(0.40f, 0.28f, 0.52f, 1f) : new Color(0.18f, 0.20f, 0.26f, 0.85f);
                }
                if (tabCluesText != null) tabCluesText.color = new Color(1f, 0.95f, 0.85f);
            }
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
                totalStarsText.text = $"⭐ Estrellas de Maestría Totales: <color=#8A5A10>{totalStars}</color>    |    🏆 Platos con Maestría Máxima (5★): <color=#2F7A2F>{masteredCount}</color>";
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
                    GameObject child = listContainer.GetChild(i).gameObject;
                    if (Application.isPlaying) Destroy(child);
                    else DestroyImmediate(child);
                }

                var recipes = RecipeManager.Instance.allRecipes;
                if (recipes != null)
                {
                    int renderedCount = 0;
                    foreach (var r in recipes)
                    {
                        if (!IsServableDish(r)) continue;

                        bool isUnlocked = RecipeManager.Instance.IsRecipeUnlocked(r.recipeID);
                        if (r.hiddenInV1 && !isUnlocked) continue; // Recetario V1: no listar ocultas pendientes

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

            if (closeButton != null) closeButton.transform.SetAsLastSibling();
        }

        private void CreateEmptyStateCard(string message)
        {
            GameObject emptyCard = new GameObject("EmptyStateCard", typeof(RectTransform), typeof(Image));
            emptyCard.transform.SetParent(listContainer, false);
            RectTransform rt = emptyCard.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0, 100);
            Image bg = emptyCard.GetComponent<Image>();
            Sprite cardSprite = Resources.Load<Sprite>("UI/Panels/ui_parchment_9slice");
            if (cardSprite != null) { bg.sprite = cardSprite; bg.type = Image.Type.Sliced; bg.color = new Color(1f, 0.98f, 0.93f, 1f); }
            else bg.color = new Color(0.96f, 0.92f, 0.82f, 0.95f);

            GameObject textGO = new GameObject("EmptyText", typeof(RectTransform), typeof(Text));
            textGO.transform.SetParent(emptyCard.transform, false);
            RectTransform trt = textGO.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(16, 10);
            trt.offsetMax = new Vector2(-16, -10);
            Text txt = textGO.GetComponent<Text>();
            txt.text = message;
            UIFontHelper.ApplyCozyStyle(txt, 20, new Color(0.20f, 0.12f, 0.08f), true);
            txt.alignment = TextAnchor.MiddleCenter;
            txt.raycastTarget = false;
        }

        private static Sprite ResolveRecipeIcon(RecipeSO recipe)
        {
            if (recipe == null) return null;
            Sprite icon = recipe.icon != null ? recipe.icon : recipe.finishedDishSprite;
            if (icon == null && recipe.outputIngredient != null)
            {
                if (recipe.outputIngredient.icon != null)
                {
                    icon = recipe.outputIngredient.icon;
                }
                else if (!string.IsNullOrEmpty(recipe.outputIngredient.ingredientID))
                {
                    IngredientSO canonical = Resources.Load<IngredientSO>("Ingredients/" + recipe.outputIngredient.ingredientID);
                    if (canonical != null) icon = canonical.icon;
                }
            }
            if (icon == null && !string.IsNullOrEmpty(recipe.recipeID))
            {
                icon = Resources.Load<Sprite>("Food/InUse/PreparedDishes/" + recipe.recipeID)
                    ?? Resources.Load<Sprite>("Food/InUse/PreparedDishes/" + recipe.recipeID + "_dish")
                    ?? Resources.Load<Sprite>("Food/InUse/" + recipe.recipeID);
                if (icon == null)
                {
                    IngredientSO ing = Resources.Load<IngredientSO>("Ingredients/" + recipe.recipeID);
                    if (ing != null) icon = ing.icon;
                }
            }
            return icon;
        }

        private void CreateRecipeMasteryCard(RecipeSO recipe, bool isUnlocked)
        {
            int stars = RecipeMasteryManager.Instance != null ? RecipeMasteryManager.Instance.GetStars(recipe.recipeID) : 0;
            int servings = RecipeMasteryManager.Instance != null ? RecipeMasteryManager.Instance.GetServings(recipe.recipeID) : 0;
            int nextThreshold = RecipeMasteryManager.GetRequiredServingsForNextStar(stars);

            GameObject card = new GameObject($"MasteryCard_{recipe.recipeID}", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(listContainer, false);

            RectTransform rt = card.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0, 168);

            Image bg = card.GetComponent<Image>();
            Sprite cardSprite = Resources.Load<Sprite>("UI/Panels/ui_parchment_9slice");
            if (cardSprite != null) { bg.sprite = cardSprite; bg.type = Image.Type.Sliced; bg.color = new Color(1f, 0.98f, 0.93f, 1f); }
            else bg.color = new Color(0.96f, 0.92f, 0.82f, 0.98f);

            Outline outline = card.AddComponent<Outline>();
            outline.effectColor = stars >= 5 ? new Color(0.80f, 0.62f, 0.18f, 0.55f) : new Color(0.45f, 0.30f, 0.16f, 0.28f);
            outline.effectDistance = new Vector2(1f, -1f);

            // Icono del plato (anclado a la izquierda)
            GameObject iconGO = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGO.transform.SetParent(card.transform, false);
            RectTransform iconRt = iconGO.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0f, 0.5f);
            iconRt.anchorMax = new Vector2(0f, 0.5f);
            iconRt.pivot = new Vector2(0f, 0.5f);
            iconRt.anchoredPosition = new Vector2(18f, 0f);
            iconRt.sizeDelta = new Vector2(64, 64);
            Image img = iconGO.GetComponent<Image>();
            img.sprite = ResolveRecipeIcon(recipe);
            img.enabled = img.sprite != null; // R27: nunca placeholder blanco
            img.preserveAspect = true;
            img.color = isUnlocked ? Color.white : new Color(0.4f, 0.4f, 0.4f, 0.8f);

            string dishName = !string.IsNullOrEmpty(recipe.recipeName) ? recipe.recipeName : recipe.recipeID;

            // Fila 1: Título y Estrellas
            GameObject titleGO = new GameObject("Title", typeof(RectTransform), typeof(Text));
            titleGO.transform.SetParent(card.transform, false);
            RectTransform titleRt = titleGO.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0f, 1f);
            titleRt.anchorMax = new Vector2(1f, 1f);
            titleRt.pivot = new Vector2(0f, 1f);
            titleRt.offsetMin = new Vector2(96f, -52f);
            titleRt.offsetMax = new Vector2(-16f, -10f);

            Text titleText = titleGO.GetComponent<Text>();
            string starString = new string('★', stars) + new string('☆', 5 - stars);
            string stateBadge = stars >= 5
                ? "<color=#2F7A2F>[¡DOMINADO!]</color>"
                : (stars > 0 ? $"<color=#7A4A12>[Progreso {stars}★]</color>" : "<color=#6A4A2A>[Sin Estrellas]</color>");
            titleText.text = $"{dishName}  <color=#B8860B>{starString}</color> {stateBadge}";
            UIFontHelper.ApplyCozyStyle(titleText, 22, new Color(0.20f, 0.12f, 0.08f), true);
            titleText.alignment = TextAnchor.MiddleLeft;
            titleText.horizontalOverflow = HorizontalWrapMode.Wrap;
            titleText.verticalOverflow = VerticalWrapMode.Truncate;
            titleText.resizeTextForBestFit = true;
            titleText.resizeTextMinSize = 16;
            titleText.resizeTextMaxSize = UIFontHelper.ScaleFontSize(24);
            titleText.raycastTarget = false;

            // Fila 2: Detalle y progreso textual
            GameObject detailGO = new GameObject("Detail", typeof(RectTransform), typeof(Text));
            detailGO.transform.SetParent(card.transform, false);
            RectTransform detailRt = detailGO.GetComponent<RectTransform>();
            detailRt.anchorMin = new Vector2(0f, 0f);
            detailRt.anchorMax = new Vector2(1f, 1f);
            detailRt.pivot = new Vector2(0f, 0.5f);
            detailRt.offsetMin = new Vector2(96f, 30f);
            detailRt.offsetMax = new Vector2(-16f, -56f);

            Text detailText = detailGO.GetComponent<Text>();
            int kitchenBatches = RecipeManager.Instance != null ? RecipeManager.Instance.GetCompletedBatches(recipe.recipeID) : 0;
            int techStars = VillaDelChef.Cooking.CookingRules.MasteryStars(kitchenBatches);
            string techStarStr = new string('★', techStars) + new string('☆', 3 - techStars);

            string progressInfo = stars >= 5
                ? "<color=#2F7A2F>★ Nivel Máximo de Maestría (40+ servidos)</color>"
                : $"Servicios a Clientes: <color=#7A4A12>{servings}</color> / {nextThreshold} para la próxima estrella";

            string rankTitle = RecipeMasteryManager.GetRankTitle(stars);
            detailText.text = $"{progressInfo}  <color=#5A4632>| Estación: <color=#8A5A10>{techStarStr}</color> ({kitchenBatches} tandas)</color>\nBono Activo: <color=#7A4A12>{rankTitle}</color>";
            UIFontHelper.ApplyCozyStyle(detailText, 20, new Color(0.20f, 0.12f, 0.08f), true);
            detailText.alignment = TextAnchor.UpperLeft;
            detailText.supportRichText = true;
            detailText.horizontalOverflow = HorizontalWrapMode.Wrap;
            detailText.verticalOverflow = VerticalWrapMode.Truncate;
            detailText.resizeTextForBestFit = true;
            detailText.resizeTextMinSize = 16;
            detailText.resizeTextMaxSize = UIFontHelper.ScaleFontSize(20);
            detailText.raycastTarget = false;

            // Fila 3: Mini Barra de Progreso Visual Cómoda
            GameObject barTroughGO = new GameObject("ProgressBarTrough", typeof(RectTransform), typeof(Image));
            barTroughGO.transform.SetParent(card.transform, false);
            RectTransform troughRt = barTroughGO.GetComponent<RectTransform>();
            troughRt.anchorMin = new Vector2(0f, 0f);
            troughRt.anchorMax = new Vector2(1f, 0f);
            troughRt.pivot = new Vector2(0f, 0f);
            troughRt.offsetMin = new Vector2(96f, 10f);
            troughRt.offsetMax = new Vector2(-16f, 22f);
            Image troughImg = barTroughGO.GetComponent<Image>();
            troughImg.color = new Color(0.72f, 0.64f, 0.52f, 0.55f);
            troughImg.raycastTarget = false;

            GameObject barFillGO = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            barFillGO.transform.SetParent(barTroughGO.transform, false);
            RectTransform fillRt = barFillGO.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.pivot = new Vector2(0f, 0.5f);
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;

            float fillRatio = stars >= 5 ? 1f : (nextThreshold > 0 ? Mathf.Clamp01((float)servings / nextThreshold) : 0f);
            fillRt.anchorMax = new Vector2(fillRatio, 1f);

            Image fillImg = barFillGO.GetComponent<Image>();
            fillImg.color = stars >= 5
                ? new Color(0.95f, 0.82f, 0.25f, 0.95f)
                : new Color(0.35f, 0.68f, 0.35f, 0.95f);
            fillImg.raycastTarget = false;
        }

        private void CreateRecipeClueCard(RecipeSO recipe)
        {
            bool isExperimentalSecret = recipe.discoveryMode == RecipeDiscoveryMode.Experimentacion ||
                                        recipe.discoveryMode == RecipeDiscoveryMode.ExperimentoOFragmentos;
            bool isSecret = recipe.discoveryMode != RecipeDiscoveryMode.Automatico;

            GameObject card = new GameObject($"ClueCard_{recipe.recipeID}", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(listContainer, false);

            RectTransform rt = card.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0, isExperimentalSecret ? 170f : 140f);

            Image bg = card.GetComponent<Image>();
            Sprite cardSprite = Resources.Load<Sprite>("UI/Panels/ui_parchment_9slice");
            if (cardSprite != null) { bg.sprite = cardSprite; bg.type = Image.Type.Sliced; bg.color = new Color(0.98f, 0.95f, 0.88f, 1f); }
            else bg.color = new Color(0.94f, 0.90f, 0.80f, 0.96f);
            Outline outline = card.AddComponent<Outline>();
            outline.effectColor = new Color(0.45f, 0.30f, 0.16f, 0.25f);
            outline.effectDistance = new Vector2(1f, -1f);

            if (isExperimentalSecret)
            {
                // Placa cuadrada pergamino detrás de la silueta para darle contraste sobre la tarjeta oscura.
                GameObject plateGO = new GameObject("IconPlate", typeof(RectTransform), typeof(Image));
                plateGO.transform.SetParent(card.transform, false);
                RectTransform plateRt = plateGO.GetComponent<RectTransform>();
                plateRt.anchorMin = new Vector2(0f, 0.5f);
                plateRt.anchorMax = new Vector2(0f, 0.5f);
                plateRt.pivot = new Vector2(0f, 0.5f);
                plateRt.anchoredPosition = new Vector2(8f, 0f);
                plateRt.sizeDelta = new Vector2(60f, 60f);
                Image plateImg = plateGO.GetComponent<Image>();
                plateImg.color = new Color(0.86f, 0.78f, 0.62f, 1f);
                plateImg.raycastTarget = false;
            }

            // Icono silueta (anclado a la izquierda)
            GameObject iconGO = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGO.transform.SetParent(card.transform, false);
            RectTransform iconRt = iconGO.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0f, 0.5f);
            iconRt.anchorMax = new Vector2(0f, 0.5f);
            iconRt.pivot = new Vector2(0f, 0.5f);
            iconRt.anchoredPosition = new Vector2(18f, 0f);
            iconRt.sizeDelta = new Vector2(64, 64);
            Image img = iconGO.GetComponent<Image>();
            img.sprite = ResolveRecipeIcon(recipe);
            img.enabled = img.sprite != null; // R27: nunca placeholder blanco
            img.preserveAspect = true;
            img.color = isExperimentalSecret
                ? new Color(0.10f, 0.08f, 0.08f, 0.92f)
                : new Color(0.35f, 0.35f, 0.40f, 0.65f);

            string badge = isSecret
                ? "<color=#BB88FF>📜 [Secreto por Descubrir]</color>"
                : "<color=#FF7777>🔒 [Bloqueado por Requisitos]</color>";

            string dishName = isExperimentalSecret
                ? "???"
                : (!string.IsNullOrEmpty(recipe.recipeName) ? recipe.recipeName : recipe.recipeID);

            GameObject titleGO = new GameObject("Title", typeof(RectTransform), typeof(Text));
            titleGO.transform.SetParent(card.transform, false);
            RectTransform titleRt = titleGO.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0f, 1f);
            titleRt.anchorMax = new Vector2(1f, 1f);
            titleRt.pivot = new Vector2(0f, 1f);
            titleRt.offsetMin = new Vector2(96f, -52f);
            titleRt.offsetMax = new Vector2(-16f, -10f);

            Text titleText = titleGO.GetComponent<Text>();
            titleText.text = $"<color=#5A3A1A>{dishName}</color>  {badge}";
            UIFontHelper.ApplyCozyStyle(titleText, 22, new Color(0.20f, 0.12f, 0.08f), true);
            titleText.alignment = TextAnchor.MiddleLeft;
            titleText.horizontalOverflow = HorizontalWrapMode.Wrap;
            titleText.verticalOverflow = VerticalWrapMode.Truncate;
            titleText.resizeTextForBestFit = true;
            titleText.resizeTextMinSize = 16;
            titleText.resizeTextMaxSize = UIFontHelper.ScaleFontSize(24);
            titleText.raycastTarget = false;

            GameObject clueGO = new GameObject("Clue", typeof(RectTransform), typeof(Text));
            clueGO.transform.SetParent(card.transform, false);
            RectTransform clueRt = clueGO.GetComponent<RectTransform>();
            clueRt.anchorMin = new Vector2(0f, 0f);
            clueRt.anchorMax = new Vector2(1f, 1f);
            clueRt.pivot = new Vector2(0f, 0f);
            clueRt.offsetMin = new Vector2(96f, 10f);
            clueRt.offsetMax = new Vector2(-16f, -56f);

            Text clueText = clueGO.GetComponent<Text>();
            string stationLabel = FormatStationName(recipe.requiredStation);
            string hint = $"⭐ Requiere Nivel {Mathf.Max(1, recipe.unlockLevel)} · Estación: {stationLabel}.";
            if (isExperimentalSecret)
            {
                string adivinanza = VillaDelChef.Discovery.PistasExperimento.Adivinanza(recipe);
                string tecnica = VillaDelChef.Discovery.PistasExperimento.NombreTecnica(recipe.experimentMethod);
                hint = $"{adivinanza}\nEstación: {stationLabel} · Técnica: {tecnica}";
            }
            else if (recipe.discoveryMode == RecipeDiscoveryMode.Fragmentos)
            {
                hint = $"📜 Requiere encontrar {recipe.requiredDiscoveryFragments} fragmentos de recetas ocultos en el restaurante.";
            }
            else if (RecipeManager.Instance != null && !RecipeManager.Instance.CanUnlockRecipe(recipe, out string lockReason) && !string.IsNullOrWhiteSpace(lockReason))
            {
                hint = $"🔒 {lockReason} · Estación: {stationLabel}";
            }
            else if (recipe.unlockLevel > 1)
            {
                hint = $"⭐ Requiere alcanzar el Nivel {recipe.unlockLevel} de restaurante · Estación: {stationLabel}.";
            }

            clueText.text = $"<i>{hint}</i>";
            UIFontHelper.ApplyCozyStyle(clueText, 20, new Color(0.20f, 0.12f, 0.08f), true);
            clueText.alignment = TextAnchor.UpperLeft;
            clueText.horizontalOverflow = HorizontalWrapMode.Wrap;
            clueText.verticalOverflow = VerticalWrapMode.Truncate;
            clueText.resizeTextForBestFit = true;
            clueText.resizeTextMinSize = 16;
            clueText.resizeTextMaxSize = UIFontHelper.ScaleFontSize(20);
            clueText.raycastTarget = false;
        }

        private static string FormatStationName(StationType station)
        {
            switch (station)
            {
                case StationType.None: return "Cocina general";
                case StationType.Cocina: return "Cocina a gas";
                case StationType.Parrilla: return "Parrilla";
                case StationType.Horno: return "Horno";
                case StationType.Freidora: return "Freidora";
                case StationType.Cafetera: return "Cafetera";
                case StationType.MesaPreparacion: return "Mesa de preparación";
                case StationType.Refrigerador: return "Refrigerador";
                case StationType.MesaEntrega: return "Mesa de entrega";
                case StationType.Fregadero: return "Fregadero";
                case StationType.Congelador: return "Congelador";
                case StationType.Microondas: return "Microondas";
                case StationType.HornoIndustrial: return "Horno industrial";
                case StationType.Batidora: return "Batidora";
                case StationType.Juguera: return "Juguera";
                case StationType.Tostadora: return "Tostadora";
                case StationType.Hervidor: return "Hervidor";
                default: return station.ToString();
            }
        }

        /// <summary>
        /// Crea o recupera la ventana modal procedural en el Canvas de pantalla adecuado,
        /// con atenuador de fondo oscuro, adaptación responsiva y Viewport con RectMask2D.
        /// </summary>
        public static RecipeMasteryUI CreateFallbackModal()
        {
            if (IsBlockedByPhoneOrTutorial()) return null;

            if (Instance != null)
            {
                Instance.EnsureCanvasIntegrity();
                Instance.EnsureLayoutIntegrity();
                Instance.Open();
                return Instance;
            }

            Canvas canvas = UICanvasHelper.GetModalOverlayCanvas();
            if (canvas == null) return null;

            // Raíz de pantalla completa (contiene el backdrop y la ventana centrada)
            GameObject modalGO = new GameObject("Modal_RecipeMastery", typeof(RectTransform));
            modalGO.transform.SetParent(canvas.transform, false);

            RectTransform rootRt = modalGO.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
            rootRt.localScale = Vector3.one;

            var ui = modalGO.AddComponent<RecipeMasteryUI>();
            ui.panelRoot = modalGO;
            ui.openedOnce = true; // nace abierto: Start no debe cerrarlo
            _instance = ui;

            // 1. Backdrop atenuador oscuro de pantalla completa (clic afuera para cerrar sin destellos)
            GameObject backdropGO = new GameObject("Backdrop", typeof(RectTransform), typeof(Image), typeof(Button));
            backdropGO.transform.SetParent(modalGO.transform, false);
            RectTransform bdRt = backdropGO.GetComponent<RectTransform>();
            bdRt.anchorMin = Vector2.zero;
            bdRt.anchorMax = Vector2.one;
            bdRt.offsetMin = Vector2.zero;
            bdRt.offsetMax = Vector2.zero;
            Image bdImg = backdropGO.GetComponent<Image>();
            bdImg.color = new Color(0f, 0f, 0f, 0.65f);
            bdImg.raycastTarget = true;
            Button bdBtn = backdropGO.GetComponent<Button>();
            bdBtn.transition = Selectable.Transition.None;
            bdBtn.onClick.AddListener(ui.Close);
            ui.backdrop = backdropGO;

            // 2. Ventana Modal Centrada (Window)
            GameObject windowGO = new GameObject("Window", typeof(RectTransform), typeof(Image), typeof(Outline));
            windowGO.transform.SetParent(modalGO.transform, false);
            RectTransform winRt = windowGO.GetComponent<RectTransform>();
            winRt.anchorMin = new Vector2(0.5f, 0.5f);
            winRt.anchorMax = new Vector2(0.5f, 0.5f);
            winRt.pivot = new Vector2(0.5f, 0.5f);
            winRt.sizeDelta = new Vector2(1024f, 590f);
            winRt.anchoredPosition = new Vector2(0f, -10f);

            Image winImg = windowGO.GetComponent<Image>();
            Sprite wood = Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice");
            if (wood != null) { winImg.sprite = wood; winImg.type = Image.Type.Sliced; winImg.color = Color.white; }
            else winImg.color = new Color(0.96f, 0.92f, 0.82f, 0.98f);
            winImg.raycastTarget = true;

            Outline winOutline = windowGO.GetComponent<Outline>();
            winOutline.effectColor = new Color(0.45f, 0.30f, 0.16f, 0.35f);
            winOutline.effectDistance = new Vector2(2f, -2f);

            GameObject innerGO = new GameObject("ParchmentInner", typeof(RectTransform), typeof(Image));
            innerGO.transform.SetParent(windowGO.transform, false);
            RectTransform innerRt = innerGO.GetComponent<RectTransform>();
            innerRt.anchorMin = Vector2.zero;
            innerRt.anchorMax = Vector2.one;
            innerRt.offsetMin = new Vector2(18f, 18f);
            innerRt.offsetMax = new Vector2(-18f, -18f);
            Image innerImg = innerGO.GetComponent<Image>();
            Sprite parchment = Resources.Load<Sprite>("UI/Panels/ui_parchment_9slice");
            if (parchment != null) { innerImg.sprite = parchment; innerImg.type = Image.Type.Sliced; innerImg.color = Color.white; }
            else innerImg.color = new Color(0.96f, 0.92f, 0.82f, 0.98f);
            innerImg.raycastTarget = false;

            ui.windowTransform = winRt;

            // 3. Encabezado
            GameObject headerGO = new GameObject("Header", typeof(RectTransform), typeof(Text));
            headerGO.transform.SetParent(windowGO.transform, false);
            RectTransform hRt = headerGO.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(0.5f, 1f);
            hRt.sizeDelta = new Vector2(0, 52f);
            hRt.anchoredPosition = new Vector2(0, -24f);
            Text hText = headerGO.GetComponent<Text>();
            hText.text = "⭐ MAESTRÍA CULINARIA DE LA VILLA";
            UIFontHelper.ApplyCozyStyle(hText, 30, new Color(0.20f, 0.12f, 0.08f), true);
            hText.alignment = TextAnchor.MiddleCenter;

            // 4. Resumen de estrellas
            GameObject summaryGO = new GameObject("Summary", typeof(RectTransform), typeof(Text));
            summaryGO.transform.SetParent(windowGO.transform, false);
            RectTransform sRt = summaryGO.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0f, 1f);
            sRt.anchorMax = new Vector2(1f, 1f);
            sRt.pivot = new Vector2(0.5f, 1f);
            sRt.sizeDelta = new Vector2(-40f, 44f);
            sRt.anchoredPosition = new Vector2(0, -74f);
            Text sText = summaryGO.GetComponent<Text>();
            sText.text = "";
            UIFontHelper.ApplyCozyStyle(sText, 20, new Color(0.20f, 0.12f, 0.08f), true);
            sText.alignment = TextAnchor.MiddleCenter;
            sText.supportRichText = true;
            sText.horizontalOverflow = HorizontalWrapMode.Wrap;
            sText.verticalOverflow = VerticalWrapMode.Overflow;
            ui.totalStarsText = sText;

            // 5. Botón de Cierre ('✕')
            GameObject closeBtnGO = new GameObject("CloseBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            closeBtnGO.transform.SetParent(windowGO.transform, false);
            RectTransform closeRt = closeBtnGO.GetComponent<RectTransform>();
            closeRt.anchorMin = new Vector2(1f, 1f);
            closeRt.anchorMax = new Vector2(1f, 1f);
            closeRt.pivot = new Vector2(1f, 1f);
            closeRt.sizeDelta = new Vector2(56f, 56f);
            closeRt.anchoredPosition = new Vector2(-16f, -16f);

            Image closeImg = closeBtnGO.GetComponent<Image>();
            Sprite closeSprite = Resources.Load<Sprite>("UI/Buttons/ui_button_danger_9slice");
            if (closeSprite != null) { closeImg.sprite = closeSprite; closeImg.type = Image.Type.Sliced; closeImg.color = Color.white; }
            else closeImg.color = new Color(0.85f, 0.25f, 0.25f, 1f);
            ui.closeButton = closeBtnGO.GetComponent<Button>();
            ui.closeButton.onClick.AddListener(ui.Close);
            UIFontHelper.SetupButton(ui.closeButton, 1.10f, 0.90f);

            GameObject closeTxtGO = new GameObject("Text", typeof(RectTransform), typeof(Text), typeof(Shadow));
            closeTxtGO.transform.SetParent(closeBtnGO.transform, false);
            RectTransform cTxtRt = closeTxtGO.GetComponent<RectTransform>();
            cTxtRt.anchorMin = Vector2.zero;
            cTxtRt.anchorMax = Vector2.one;
            cTxtRt.offsetMin = Vector2.zero;
            cTxtRt.offsetMax = Vector2.zero;
            Text closeTxt = closeTxtGO.GetComponent<Text>();
            closeTxt.text = "✕";
            UIFontHelper.ApplyCozyStyle(closeTxt, 22, Color.white, true);
            closeTxt.alignment = TextAnchor.MiddleCenter;

            // 6. Barra de pestañas fijas
            GameObject tabsGO = new GameObject("TabsBar", typeof(RectTransform));
            tabsGO.transform.SetParent(windowGO.transform, false);
            RectTransform tabRt = tabsGO.GetComponent<RectTransform>();
            tabRt.anchorMin = new Vector2(0f, 1f);
            tabRt.anchorMax = new Vector2(1f, 1f);
            tabRt.pivot = new Vector2(0.5f, 1f);
            tabRt.sizeDelta = new Vector2(-80f, 56f);
            tabRt.anchoredPosition = new Vector2(0, -124f);

            // Tab 1: Platos Dominados
            GameObject b1GO = new GameObject("TabLearned", typeof(RectTransform), typeof(Image), typeof(Button));
            b1GO.transform.SetParent(tabsGO.transform, false);
            RectTransform b1Rt = b1GO.GetComponent<RectTransform>();
            b1Rt.anchorMin = new Vector2(0.5f, 0.5f);
            b1Rt.anchorMax = new Vector2(0.5f, 0.5f);
            b1Rt.pivot = new Vector2(0.5f, 0.5f);
            b1Rt.anchoredPosition = new Vector2(-190f, 0);
            b1Rt.sizeDelta = new Vector2(340f, 52f);
            Image b1Img = b1GO.GetComponent<Image>();
            Sprite tabSprite = Resources.Load<Sprite>("UI/Buttons/ui_button_primary_9slice");
            if (tabSprite != null) { b1Img.sprite = tabSprite; b1Img.type = Image.Type.Sliced; b1Img.color = Color.white; }
            else b1Img.color = new Color(0.24f, 0.42f, 0.28f, 1f);
            ui.tabLearnedButton = b1GO.GetComponent<Button>();
            ui.tabLearnedButton.onClick.AddListener(() => ui.SwitchTab(MasteryTab.PlatosAprendidos));
            UIFontHelper.SetupButton(ui.tabLearnedButton, 1.05f, 0.95f);

            GameObject b1T = new GameObject("Text", typeof(RectTransform), typeof(Text));
            b1T.transform.SetParent(b1GO.transform, false);
            RectTransform b1TRt = b1T.GetComponent<RectTransform>();
            b1TRt.anchorMin = Vector2.zero;
            b1TRt.anchorMax = Vector2.one;
            b1TRt.offsetMin = new Vector2(8f, 4f);
            b1TRt.offsetMax = new Vector2(-8f, -4f);
            Text t1 = b1T.GetComponent<Text>();
            t1.text = "⭐ Platos Dominados";
            UIFontHelper.ApplyCozyStyle(t1, 20, new Color(0.20f, 0.12f, 0.08f), true);
            t1.alignment = TextAnchor.MiddleCenter;
            ui.tabLearnedText = t1;

            // Tab 2: Pistas y Secretos
            GameObject b2GO = new GameObject("TabClues", typeof(RectTransform), typeof(Image), typeof(Button));
            b2GO.transform.SetParent(tabsGO.transform, false);
            RectTransform b2Rt = b2GO.GetComponent<RectTransform>();
            b2Rt.anchorMin = new Vector2(0.5f, 0.5f);
            b2Rt.anchorMax = new Vector2(0.5f, 0.5f);
            b2Rt.pivot = new Vector2(0.5f, 0.5f);
            b2Rt.anchoredPosition = new Vector2(190f, 0);
            b2Rt.sizeDelta = new Vector2(340f, 52f);
            Image b2Img = b2GO.GetComponent<Image>();
            Sprite tabSprite2 = Resources.Load<Sprite>("UI/Buttons/ui_button_secondary_9slice");
            if (tabSprite2 != null) { b2Img.sprite = tabSprite2; b2Img.type = Image.Type.Sliced; b2Img.color = Color.white; }
            else b2Img.color = new Color(0.18f, 0.20f, 0.26f, 0.85f);
            ui.tabCluesButton = b2GO.GetComponent<Button>();
            ui.tabCluesButton.onClick.AddListener(() => ui.SwitchTab(MasteryTab.PistasDescubrimiento));
            UIFontHelper.SetupButton(ui.tabCluesButton, 1.05f, 0.95f);

            GameObject b2T = new GameObject("Text", typeof(RectTransform), typeof(Text));
            b2T.transform.SetParent(b2GO.transform, false);
            RectTransform b2TRt = b2T.GetComponent<RectTransform>();
            b2TRt.anchorMin = Vector2.zero;
            b2TRt.anchorMax = Vector2.one;
            b2TRt.offsetMin = new Vector2(8f, 4f);
            b2TRt.offsetMax = new Vector2(-8f, -4f);
            Text t2 = b2T.GetComponent<Text>();
            t2.text = "📜 Pistas y Secretos";
            UIFontHelper.ApplyCozyStyle(t2, 20, new Color(1f, 0.95f, 0.85f), true);
            t2.alignment = TextAnchor.MiddleCenter;
            ui.tabCluesText = t2;

            // 7. Contenedor con Scroll y Máscara
            GameObject scrollGO = new GameObject("ScrollContainer", typeof(RectTransform), typeof(ScrollRect));
            scrollGO.transform.SetParent(windowGO.transform, false);
            RectTransform scRt = scrollGO.GetComponent<RectTransform>();
            scRt.anchorMin = Vector2.zero;
            scRt.anchorMax = Vector2.one;
            scRt.offsetMin = new Vector2(28f, 28f);
            scRt.offsetMax = new Vector2(-28f, -188f);

            ScrollRect sr = scrollGO.GetComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 25f;
            ui.scrollRect = sr;

            // Viewport
            GameObject viewportGO = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
            viewportGO.transform.SetParent(scrollGO.transform, false);
            RectTransform vpRt = viewportGO.GetComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = Vector2.zero;
            vpRt.offsetMax = Vector2.zero;

            // Content
            GameObject contentGO = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGO.transform.SetParent(viewportGO.transform, false);
            RectTransform cRt = contentGO.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 1f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(0.5f, 1f);
            cRt.sizeDelta = new Vector2(0, 100);

            VerticalLayoutGroup vlg = contentGO.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 8;
            vlg.padding = new RectOffset(4, 4, 4, 4);
            vlg.childForceExpandHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childControlHeight = false;
            vlg.childControlWidth = true;

            ContentSizeFitter csf = contentGO.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            sr.viewport = vpRt;
            sr.content = cRt;
            ui.listContainer = contentGO.transform;

            ui.EnsureLayoutIntegrity();
            ui.RefreshUI();
            ui.AdaptToScreen(true);
            ui.ScrollToTop();
            if (ui.closeButton != null) ui.closeButton.transform.SetAsLastSibling();
            return ui;
        }
    }
}
