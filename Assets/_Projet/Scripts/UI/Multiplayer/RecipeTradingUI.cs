using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Network;
using VillaDelChef.Network.Modes;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI.Multiplayer
{
    /// <summary>
    /// Interfaz modal de Intercambio de Recetas P2P conectada a RecipeTradingController.
    /// Permite ofrecer una receta desbloqueada, ver la propuesta rival, confirmar mutuamente o cancelar.
    /// </summary>
    [DefaultExecutionOrder(-40)]
    public class RecipeTradingUI : MonoBehaviour
    {
        public static RecipeTradingUI Instance { get; private set; }

        public bool Abierto => panelRoot != null && panelRoot.activeInHierarchy;

        private void Update() => ProcesarAtras();

        /// <summary>Atrás cierra igual que la X. El teléfono y la apuesta van encima: si están, les toca a ellos.</summary>
        public bool ProcesarAtras(bool? pulsado = null)
        {
            if (!Abierto || UIInputFocusGuard.IsPhoneBlockingWorld || ApuestaUI.Activa != null || !UIInputFocusGuard.TomarAtras(pulsado)) return false;
            Hide();
            return true;
        }

        public GameObject panelRoot;
        public Text localOfferText;
        public Text remoteOfferText;
        public Text statusText;
        public Transform recipesListContainer;
        public Button confirmButton;
        public Button cancelButton;
        public Button closeButton;

        private RecipeTradingController _boundController;
        private readonly List<GameObject> _recipeRows = new List<GameObject>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnEnable()
        {
            BindController();
        }

        private void OnDisable()
        {
            UnbindController();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public static RecipeTradingUI ShowTradingModal()
        {
            RecipeTradingUI ui = (Instance != null ? Instance : FindAnyObjectByType<RecipeTradingUI>(FindObjectsInactive.Include));
            if (ui == null)
            {
                Canvas canvas = UICanvasHelper.GetModalOverlayCanvas();
                GameObject go = new GameObject("RecipeTradingUI", typeof(RectTransform));
                if (canvas != null) go.transform.SetParent(canvas.transform, false);
                ui = go.AddComponent<RecipeTradingUI>();
            }
            ui.EnsureUIHierarchy();
            ui.gameObject.SetActive(true);
            if (ui.panelRoot != null) ui.panelRoot.SetActive(true);
            ui.BindController();
            ui.PopulateLocalUnlockedRecipes();
            ui.RefreshStateDisplay();
            return ui;
        }

        public void Hide()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        public void EnsureUIHierarchy()
        {
            if (panelRoot != null) return;

            if (transform.parent == null || transform.GetComponentInParent<Canvas>() == null)
            {
                Canvas canvas = UICanvasHelper.GetModalOverlayCanvas();
                if (canvas != null) transform.SetParent(canvas.transform, false);
            }

            RectTransform hostRt = (transform as RectTransform is var rectTransformRef && rectTransformRef != null ? rectTransformRef : gameObject.AddComponent<RectTransform>());
            hostRt.anchorMin = Vector2.zero;
            hostRt.anchorMax = Vector2.one;
            hostRt.offsetMin = Vector2.zero;
            hostRt.offsetMax = Vector2.zero;
            if (GetComponent<SafeAreaFitter>() == null) gameObject.AddComponent<SafeAreaFitter>();
            bool movil = MobileTouchControlsUI.IsMobilePlatform();

            GameObject modal = new GameObject("RecipeTradingModal", typeof(RectTransform), typeof(Image));
            modal.transform.SetParent(transform, false);
            RectTransform rt = modal.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(680f, 520f);

            Image bg = modal.GetComponent<Image>();
            bg.sprite = Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice");
            if (bg.sprite != null) bg.type = Image.Type.Sliced;
            bg.color = new Color(0.24f, 0.17f, 0.12f, 0.98f);
            panelRoot = modal;

            // Cabecera
            CreateText(modal.transform, "Title", "INTERCAMBIO DE RECETAS", 20,
                new Color(1f, 0.91f, 0.55f), true, new Vector2(0f, 226f), new Vector2(580f, 34f));

            closeButton = CreateButton(modal.transform, "CloseBtn", "X", new Vector2(1f, 1f),
                movil ? new Vector2(-36f, -36f) : new Vector2(-24f, -24f), movil ? new Vector2(64f, 64f) : new Vector2(48f, 48f),
                new Color(0.76f, 0.22f, 0.22f), Hide);

            // Comparativa Oferta Local vs Oferta Rival
            GameObject localBox = CreateOfferCard(modal.transform, "LocalOfferBox", new Vector2(-160f, 146f),
                "TU OFERTA", new Color(0.18f, 0.34f, 0.22f, 0.92f), out localOfferText);
            GameObject remoteBox = CreateOfferCard(modal.transform, "RemoteOfferBox", new Vector2(160f, 146f),
                "OFERTA RIVAL", new Color(0.26f, 0.24f, 0.38f, 0.92f), out remoteOfferText);

            statusText = CreateText(modal.transform, "StatusText", "Selecciona una receta desbloqueada para ofrecerla.",
                14, new Color(1f, 0.95f, 0.80f), false, new Vector2(0f, 76f), new Vector2(620f, 28f));

            // Lista scrollable de recetas desbloqueadas
            GameObject scrollGo = new GameObject("RecipesScroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(RectMask2D));
            scrollGo.transform.SetParent(modal.transform, false);
            RectTransform srt = scrollGo.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0.5f, 0.5f);
            srt.anchorMax = new Vector2(0.5f, 0.5f);
            srt.anchoredPosition = new Vector2(0f, -46f);
            srt.sizeDelta = new Vector2(620f, 200f);
            Image sbg = scrollGo.GetComponent<Image>();
            sbg.color = new Color(0.14f, 0.10f, 0.08f, 0.88f);

            GameObject content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            content.transform.SetParent(scrollGo.transform, false);
            RectTransform crt = content.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0f, 1f);
            crt.anchorMax = new Vector2(1f, 1f);
            crt.pivot = new Vector2(0.5f, 1f);
            crt.sizeDelta = new Vector2(0f, 0f);
            VerticalLayoutGroup vlg = content.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.padding = new RectOffset(8, 8, 8, 8);
            vlg.childControlWidth = true;
            vlg.childForceExpandWidth = true;
            vlg.childControlHeight = false;
            ContentSizeFitter csf = content.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ScrollRect sr = scrollGo.GetComponent<ScrollRect>();
            sr.content = crt;
            sr.viewport = srt;
            sr.horizontal = false;
            sr.vertical = true;
            recipesListContainer = content.transform;

            // Botones inferiores
            confirmButton = CreateButton(modal.transform, "ConfirmTradeBtn", "Confirmar Intercambio",
                new Vector2(0.5f, 0f), new Vector2(-115f, 36f), new Vector2(210f, movil ? 56f : 48f),
                new Color(0.22f, 0.56f, 0.28f), OnConfirmClicked);
            cancelButton = CreateButton(modal.transform, "CancelTradeBtn", "Cancelar",
                new Vector2(0.5f, 0f), new Vector2(115f, 36f), new Vector2(180f, movil ? 56f : 48f),
                new Color(0.64f, 0.24f, 0.22f), OnCancelClicked);

            closeButton.transform.SetAsLastSibling();
        }

        private static float AltoFilaReceta => MobileTouchControlsUI.IsMobilePlatform() ? 52f : 48f;

        public void PopulateLocalUnlockedRecipes()
        {
            if (recipesListContainer == null) return;
            foreach (GameObject row in _recipeRows)
            {
                if (row != null) Destroy(row);
            }
            _recipeRows.Clear();

            var recipes = new List<RecipeSO>();
            if (RecipeManager.Instance != null && RecipeManager.Instance.allRecipes != null)
            {
                foreach (RecipeSO r in RecipeManager.Instance.allRecipes)
                {
                    if (r != null && RecipeManager.Instance.IsRecipeUnlocked(r.recipeID))
                    {
                        recipes.Add(r);
                    }
                }
            }
            if (recipes.Count == 0)
            {
                foreach (RecipeSO r in Resources.LoadAll<RecipeSO>("Recipes"))
                {
                    if (r != null) recipes.Add(r);
                    if (recipes.Count >= 16) break;
                }
            }

            foreach (RecipeSO recipe in recipes)
            {
                string capturedId = recipe.recipeID;
                string capturedName = string.IsNullOrEmpty(recipe.recipeName) ? recipe.recipeID : recipe.recipeName;
                Button rowBtn = CreateButton(recipesListContainer, $"Offer_{capturedId}",
                    $"{capturedName}  ({ChileanCurrency.Format(recipe.sellPrice)})", new Vector2(0.5f, 0.5f), Vector2.zero,
                    new Vector2(590f, AltoFilaReceta), new Color(0.32f, 0.24f, 0.17f), () => OnOfferRecipeClicked(capturedId));
                LayoutElement le = rowBtn.gameObject.AddComponent<LayoutElement>();
                le.preferredHeight = AltoFilaReceta;
                _recipeRows.Add(rowBtn.gameObject);
            }
        }

        public void RefreshStateDisplay()
        {
            RecipeTradingController ctrl = GetOrCreateController();
            string localName = ResolveRecipeLabel(ctrl.LocalOfferedRecipeId);
            string remoteName = ResolveRecipeLabel(ctrl.OpponentOfferedRecipeId);

            if (localOfferText != null)
            {
                string badge = ctrl.LocalConfirmed ? " [CONFIRMADO]" : "";
                localOfferText.text = string.IsNullOrEmpty(ctrl.LocalOfferedRecipeId)
                    ? "Sin selección"
                    : $"{localName}{badge}";
            }
            if (remoteOfferText != null)
            {
                string badge = ctrl.OpponentConfirmed ? " [CONFIRMADO]" : "";
                remoteOfferText.text = string.IsNullOrEmpty(ctrl.OpponentOfferedRecipeId)
                    ? "Esperando rival..."
                    : $"{remoteName}{badge}";
            }
            if (confirmButton != null)
            {
                confirmButton.interactable = !string.IsNullOrEmpty(ctrl.LocalOfferedRecipeId) &&
                                             !string.IsNullOrEmpty(ctrl.OpponentOfferedRecipeId) &&
                                             !ctrl.LocalConfirmed;
            }
        }

        private RecipeTradingController GetOrCreateController()
        {
            if (RecipeTradingController.Instance != null) return RecipeTradingController.Instance;
            GameObject go = new GameObject("RecipeTradingController");
            return go.AddComponent<RecipeTradingController>();
        }

        private void BindController()
        {
            RecipeTradingController ctrl = GetOrCreateController();
            if (_boundController == ctrl) return;
            UnbindController();
            _boundController = ctrl;
            _boundController.OnOffersUpdated += HandleOffersUpdated;
            _boundController.OnConfirmationsUpdated += HandleConfirmationsUpdated;
            _boundController.OnTradeCompleted += HandleTradeCompleted;
            _boundController.OnTradeCancelled += HandleTradeCancelled;
        }

        private void UnbindController()
        {
            if (_boundController == null) return;
            _boundController.OnOffersUpdated -= HandleOffersUpdated;
            _boundController.OnConfirmationsUpdated -= HandleConfirmationsUpdated;
            _boundController.OnTradeCompleted -= HandleTradeCompleted;
            _boundController.OnTradeCancelled -= HandleTradeCancelled;
            _boundController = null;
        }

        private void OnOfferRecipeClicked(string recipeID)
        {
            RecipeTradingController ctrl = GetOrCreateController();
            if (ctrl.State == RecipeTradeState.Idle) ctrl.StartTradeSession();
            ctrl.OfferRecipe(recipeID);
            if (statusText != null)
            {
                statusText.text = $"Ofreciste: {ResolveRecipeLabel(recipeID)}";
            }
            RefreshStateDisplay();
        }

        private void OnConfirmClicked()
        {
            GetOrCreateController().ConfirmTrade();
            RefreshStateDisplay();
        }

        private void OnCancelClicked()
        {
            GetOrCreateController().CancelTrade("Intercambio cancelado por el chef");
            RefreshStateDisplay();
        }

        private void HandleOffersUpdated(string localId, string oppId) => RefreshStateDisplay();
        private void HandleConfirmationsUpdated(bool localConf, bool oppConf) => RefreshStateDisplay();

        private void HandleTradeCompleted(string receivedRecipeId)
        {
            if (statusText != null)
            {
                statusText.text = $"¡Intercambio completo! Nueva receta desbloqueada: {ResolveRecipeLabel(receivedRecipeId)}";
                statusText.color = new Color(0.55f, 1f, 0.55f);
            }
            PopulateLocalUnlockedRecipes();
            RefreshStateDisplay();
        }

        private void HandleTradeCancelled(string reason)
        {
            if (statusText != null)
            {
                statusText.text = $"Intercambio cancelado: {reason}";
                statusText.color = new Color(1f, 0.58f, 0.55f);
            }
            RefreshStateDisplay();
        }

        private static string ResolveRecipeLabel(string recipeId)
        {
            if (string.IsNullOrEmpty(recipeId)) return "-";
            RecipeSO so = RecipeManager.Instance != null ? RecipeManager.Instance.GetRecipeByID(recipeId) : null;
            if (so == null) so = Resources.Load<RecipeSO>($"Recipes/{recipeId}");
            return so != null && !string.IsNullOrEmpty(so.recipeName) ? so.recipeName : recipeId;
        }

        private static GameObject CreateOfferCard(Transform parent, string name, Vector2 anchoredPos, string title,
            Color tint, out Text valueText)
        {
            GameObject card = new GameObject(name, typeof(RectTransform), typeof(Image));
            card.transform.SetParent(parent, false);
            RectTransform rt = card.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(280f, 84f);

            Image bg = card.GetComponent<Image>();
            bg.sprite = (Resources.Load<Sprite>("UI/HUD/ui_badge_pill_wood") is var spriteRef && spriteRef != null ? spriteRef
                     : Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice"));
            if (bg.sprite != null) bg.type = Image.Type.Sliced;
            bg.color = tint;
            bg.raycastTarget = false;

            CreateText(card.transform, "Label", title, 13, new Color(1f, 0.90f, 0.58f), true,
                new Vector2(0f, 22f), new Vector2(260f, 22f));
            valueText = CreateText(card.transform, "Value", "Sin selección", 15, Color.white, true,
                new Vector2(0f, -12f), new Vector2(260f, 36f));
            return card;
        }

        private static Text CreateText(Transform parent, string name, string content, int size, Color color,
            bool bold, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            Text txt = go.GetComponent<Text>();
            txt.text = content;
            UIFontHelper.ApplyCozyStyle(txt, MobileTouchControlsUI.IsMobilePlatform() ? Mathf.Max(16, size) : size, color, bold);
            txt.alignment = TextAnchor.MiddleCenter;
            txt.raycastTarget = false;
            return txt;
        }

        private static Button CreateButton(Transform parent, string name, string label, Vector2 anchor,
            Vector2 anchoredPos, Vector2 size, Color color, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Image img = go.GetComponent<Image>();
            img.sprite = Resources.Load<Sprite>("UI/Buttons/ui_button_secondary_9slice");
            if (img.sprite != null) img.type = Image.Type.Sliced;
            img.color = color;

            Text txt = CreateText(go.transform, "Text", label, 15, Color.white, true, Vector2.zero, size);
            txt.rectTransform.anchorMin = Vector2.zero;
            txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.offsetMin = Vector2.zero;
            txt.rectTransform.offsetMax = Vector2.zero;

            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);
            UIFontHelper.SetupButton(btn, 1.05f, 0.95f);
            return btn;
        }
    }
}
