using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Managers;

namespace VillaDelChef.UI
{
    /// <summary>Responsive presentation of the existing HUD; does not own actions or game state.</summary>
    [DisallowMultipleComponent]
    public sealed class RestaurantHUDPresentation : MonoBehaviour
    {
        public bool IsConfigured { get; private set; }

        private HUDController hud;
        private DayNightClockUI clock;
        private Canvas canvas;
        private RectTransform root;
        private RectTransform topBar;
        private RectTransform levelPanel;
        private RectTransform moneyPanel;
        private RectTransform actionDock;
        private Text reputationCaption;
        private Image levelIcon;
        private Image coinIcon;
        private Image reputationIcon;
        private Sprite wood;
        private Sprite pill;
        private Sprite buttonWood;
        private Sprite buttonSuccess;
        private Sprite buttonDanger;
        private Sprite buttonPrimary;
        private Rect lastSafeArea;
        private Vector2Int lastSize;
        private float lastScale;
        private float unitsPerPixel;

        public void Configure(HUDController controller, DayNightClockUI clockWidget)
        {
            if (IsConfigured) return;
            hud = controller;
            clock = clockWidget;
            root = transform as RectTransform;
            if (root == null) root = GetComponent<RectTransform>();
            canvas = GetComponentInParent<Canvas>();
            if (canvas == null) canvas = GetComponent<Canvas>();
            if (hud == null || root == null || canvas == null || canvas.renderMode == RenderMode.WorldSpace) return;

            wood = Resources.Load<Sprite>("UI/HUD/ui_topbar_wood_plaque");
            pill = Resources.Load<Sprite>("UI/HUD/ui_badge_pill_wood")
                ?? Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice");
            buttonWood = Resources.Load<Sprite>("UI/Buttons/ui_button_secondary_9slice");
            buttonSuccess = Resources.Load<Sprite>("UI/Buttons/ui_button_success_9slice");
            buttonDanger = Resources.Load<Sprite>("UI/Buttons/ui_button_danger_9slice");
            buttonPrimary = Resources.Load<Sprite>("UI/Buttons/ui_button_primary_9slice");
            topBar = transform.Find("TopBar") as RectTransform;
            if (topBar == null) topBar = NewRect("TopBar", root);
            levelPanel = NewRect("LevelProgress", topBar);
            moneyPanel = NewRect("RestaurantWallet", topBar);
            actionDock = NewRect("RestaurantActionDock", root);

            Adopt(hud.levelText, levelPanel);
            Adopt(hud.coinsText, moneyPanel);
            Adopt(hud.reputationText, moneyPanel);
            if (hud.xpSlider != null) hud.xpSlider.transform.SetParent(levelPanel, false);
            if (hud.xpText != null) hud.xpText.transform.SetParent(levelPanel, false);
            levelIcon = NewIcon("LevelIcon", levelPanel, "UI/Icons/ui_icon_star_3d");
            coinIcon = NewIcon("PesoIcon", moneyPanel, "UI/Icons/ui_icon_coin_3d");
            reputationIcon = NewIcon("ReputationIcon", moneyPanel, "UI/Icons/ui_icon_heart_3d");
            reputationCaption = NewText("ReputationCaption", moneyPanel, "Reputación");

            ReparentButton(hud.openCloseButton, topBar);
            ReparentButton(hud.staffButton, topBar);
            ReparentButton(hud.masteryButton, topBar);
            ReparentButton(hud.buildModeButton, actionDock);
            ReparentButton(hud.inventoryButton, actionDock);
            ReparentButton(hud.questButton, actionDock);
            if (hud.marketButton != null)
            {
                hud.marketButton.gameObject.SetActive(false);
            }
            if (clock != null)
            {
                clock.transform.SetParent(topBar, false);
                clock.SetResponsiveLayoutManaged(true);
            }

            IsConfigured = true;
            ApplyLayout();
        }

        private void LateUpdate()
        {
            if (!IsConfigured) return;
            // Layout is rebuilt only when the screen, safe area or canvas scale changes.
            if (lastSafeArea != Screen.safeArea || lastSize.x != Screen.width || lastSize.y != Screen.height ||
                !Mathf.Approximately(lastScale, canvas.scaleFactor)) ApplyLayout();
        }

        private void ApplyLayout()
        {
            if (canvas == null) return;
            float scale = Mathf.Max(0.01f, canvas.scaleFactor);
            Rect safe = Screen.safeArea;
            ApplyLayoutForSize(safe.width, safe.height);
            lastSafeArea = safe;
            lastSize = new Vector2Int(Screen.width, Screen.height);
            lastScale = scale;
        }

        /// <summary>
        /// Layout determinista para pruebas de resolución. No depende de Screen.*
        /// y permite verificar la fila móvil y la reserva de la pestaña del teléfono.
        /// </summary>
        private void ApplyLayoutForSize(float width, float height)
        {
            if (!IsConfigured || canvas == null) return;

            float scale = Mathf.Max(0.01f, canvas.scaleFactor);
            unitsPerPixel = 1f / scale;
            bool stacked = width < 1100f || width < height;
            const float margin = 12f;
            const float gap = 8f;
            const float phoneTabReserve = 250f;
            float headerHeight = stacked ? 140f : 82f;

            Place(topBar, 0, 0, width, headerHeight);
            Skin(topBar, wood, Color.white);
            float levelWidth = stacked ? (width - margin * 2 - gap * 2) * 0.27f : 160f;
            float moneyWidth = stacked ? (width - margin * 2 - gap * 2) * 0.32f : 230f;
            float clockWidth = stacked
                ? Mathf.Clamp(width - margin * 2 - gap * 2 - levelWidth - moneyWidth, 120f, 205f)
                : 205f;
            Place(levelPanel, margin, 8, levelWidth, 64);
            Place(moneyPanel, margin + levelWidth + gap, 8, moneyWidth, 64);
            Skin(levelPanel, pill, Color.white);
            Skin(moneyPanel, pill, Color.white);
            LayoutCounters(levelWidth, moneyWidth);

            float controlsX = stacked ? margin : margin + levelWidth + moneyWidth + gap * 2 + 8;
            float controlsY = stacked ? 80f : 17f;
            float statusWidth = stacked ? (width - margin * 2 - gap * 2) / 3f : 156f;
            float staffWidth = stacked ? statusWidth : 140f;
            float masteryWidth = stacked ? statusWidth : 150f;
            LayoutButton(hud.openCloseButton, controlsX, controlsY, statusWidth, 48, 16);
            LayoutButton(hud.staffButton, controlsX + statusWidth + gap, controlsY, staffWidth, 48, 15);
            LayoutButton(hud.masteryButton, controlsX + statusWidth + staffWidth + gap * 2, controlsY, masteryWidth, 48, 15);
            LayoutClock(width - margin - clockWidth, 8, clockWidth);

            // El botón 'TIENDA' en el HUD es redundante con los puestos de la villa y el smartphone
            if (hud.marketButton != null) hud.marketButton.gameObject.SetActive(false);
            Button[] actions = { hud.buildModeButton, hud.inventoryButton, hud.questButton };
            if (stacked)
            {
                // La pestaña del teléfono (215 px + margen seguro) ocupa la esquina
                // inferior derecha. La fila de acciones termina antes de su área táctil.
                float dockWidth = Mathf.Max(0f, Mathf.Min(360f, width - margin * 2 - phoneTabReserve));
                float buttonWidth = Mathf.Max(0f, (dockWidth - gap * 2) / 3f);
                Place(actionDock, margin, height - margin - 56f, dockWidth, 56f);
                for (int i = 0; i < actions.Length; i++)
                    LayoutButton(actions[i], i * (buttonWidth + gap), 4f, buttonWidth, 48, 14);
            }
            else
            {
                Place(actionDock, width - margin - 164f, (height - 186f) * 0.5f, 164, 186);
                for (int i = 0; i < actions.Length; i++) LayoutButton(actions[i], 0, i * 64f, 164, 54, 15);
            }

            LayoutAuxiliaryWidgets(headerHeight);

            RestaurantOperatingState phase = RestaurantOperatingManager.Instance != null
                ? RestaurantOperatingManager.Instance.State : RestaurantOperatingState.Closed;
            ApplyOperatingPhase(phase);
        }

        private void LayoutAuxiliaryWidgets(float headerHeight)
        {
            // Los widgets de comandas y misión deben comenzar debajo de la barra
            // superior; de lo contrario tapan los botones de estado en móvil.
            float topOffset = (headerHeight + 8f) * unitsPerPixel;
            QuestHUDTrackerUI tracker = hud != null ? hud.GetComponentInChildren<QuestHUDTrackerUI>(true) : null;
            if (tracker != null) tracker.ApplyResponsiveLayout(topOffset);
            TableOrderNotesUI notes = hud != null ? hud.GetComponentInChildren<TableOrderNotesUI>(true) : null;
            if (notes != null) notes.ApplyResponsiveLayout(topOffset);
        }

        private void LayoutCounters(float levelWidth, float moneyWidth)
        {
            Place(levelIcon.rectTransform, 10, 7, 22, 22);
            Style(hud.levelText, 16, UIDesignTheme.ColorTextLight, true, TextAnchor.MiddleLeft);
            PlaceText(hud.levelText, 38, 5, levelWidth - 48, 26);
            if (hud.xpSlider != null)
            {
                Place(hud.xpSlider.transform as RectTransform, 10, 34, levelWidth - 20, 9);
                Image background = hud.xpSlider.transform.Find("Background")?.GetComponent<Image>();
                if (background != null) SetSkin(background, Resources.Load<Sprite>("UI/HUD/ui_xp_bar_bg"), Color.white);
                if (hud.xpSlider.fillRect != null)
                {
                    Image fill = hud.xpSlider.fillRect.GetComponent<Image>();
                    if (fill != null) SetSkin(fill, Resources.Load<Sprite>("UI/HUD/ui_xp_bar_fill"), Color.white);
                }
            }
            Style(hud.xpText, 14, UIDesignTheme.ColorTextLight, false, TextAnchor.MiddleLeft);
            PlaceText(hud.xpText, 10, 44, levelWidth - 20, 19);

            Place(coinIcon.rectTransform, 10, 6, 24, 24);
            Style(hud.coinsText, 16, new Color(1f, 0.91f, 0.51f), false, TextAnchor.MiddleLeft);
            PlaceText(hud.coinsText, 40, 5, moneyWidth - 50, 26);
            Place(reputationIcon.rectTransform, 12, 37, 18, 18);
            Style(reputationCaption, 14, UIDesignTheme.ColorTextLight, false, TextAnchor.MiddleLeft);
            PlaceText(reputationCaption, 36, 34, moneyWidth - 78, 24);
            Style(hud.reputationText, 14, UIDesignTheme.ColorTextLight, false, TextAnchor.MiddleRight);
            PlaceText(hud.reputationText, moneyWidth - 39, 34, 29, 24);
        }

        private void LayoutClock(float x, float y, float width)
        {
            if (clock == null) return;
            RectTransform clockRT = clock.transform as RectTransform;
            if (clockRT != null)
            {
                // La presentación responsive calcula el ancho disponible; no se
                // debe anclar fijo a la derecha porque en pantallas angostas
                // terminaría encima del panel de monedas.
                clockRT.anchorMin = clockRT.anchorMax = new Vector2(0f, 1f);
                clockRT.pivot = new Vector2(0f, 1f);
                clockRT.anchoredPosition = new Vector2(x, -y) * unitsPerPixel;
                clockRT.sizeDelta = new Vector2(width, 44f) * unitsPerPixel;
                clockRT.localScale = Vector3.one;
            }
            clock.clockBadgeBg = Skin(clockRT, pill, Color.white);
            Style(clock.iconText, 18, UIDesignTheme.ColorTextLight, false, TextAnchor.MiddleCenter);
            PlaceText(clock.iconText, 8, 7, 24, 26);
            Style(clock.timeText, 17, UIDesignTheme.ColorTextLight, false, TextAnchor.MiddleLeft);
            PlaceText(clock.timeText, 38, 5, Mathf.Max(0f, width - 48f), 28);
            Style(clock.dayText, 14, UIDesignTheme.ColorTextLight, false, TextAnchor.MiddleLeft);
            PlaceText(clock.dayText, 10, 34, Mathf.Max(0f, width - 20f), 24);
        }

        public void ApplyOperatingPhase(RestaurantOperatingState phase)
        {
            if (!IsConfigured || hud.openCloseButton == null) return;
            bool transitioning = phase == RestaurantOperatingState.Closing || phase == RestaurantOperatingState.Opening;
            Sprite skin = phase == RestaurantOperatingState.Open ? buttonSuccess : transitioning ? buttonPrimary : buttonDanger;
            ApplyButtonSkin(hud.openCloseButton, skin,
                transitioning ? UIDesignTheme.ColorTextDark : UIDesignTheme.ColorTextLight);
        }

        private void LayoutButton(Button button, float x, float y, float width, float height, int textPixels)
        {
            if (button == null) return;
            Place(button.transform as RectTransform, x, y, width, height);
            ApplyButtonSkin(button, buttonWood, UIDesignTheme.ColorTextLight);
            foreach (Text label in button.GetComponentsInChildren<Text>(true))
            {
                if (button == hud.staffButton) label.text = "PERSONAL";
                if (button == hud.masteryButton) label.text = "MAESTRÍA";
                Style(label, textPixels, UIDesignTheme.ColorTextLight, true, TextAnchor.MiddleCenter);
                RectTransform rect = label.rectTransform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = new Vector2(10, 5) * unitsPerPixel;
                rect.offsetMax = new Vector2(-10, -5) * unitsPerPixel;
            }
        }

        private void ApplyButtonSkin(Button button, Sprite sprite, Color textColor)
        {
            Image image = button.GetComponent<Image>();
            if (image != null)
            {
                SetSkin(image, sprite, Color.white);
                // Preserve the authored bevels, grain and rivets at their physical pixel size.
                if (sprite != null)
                    image.pixelsPerUnitMultiplier = canvas.referencePixelsPerUnit / Mathf.Max(1f, sprite.pixelsPerUnit)
                        * Mathf.Max(0.01f, canvas.scaleFactor);
                image.raycastTarget = true;
                Shadow shadow = image.GetComponent<Shadow>();
                if (shadow == null) shadow = image.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0.08f, 0.04f, 0.02f, 0.32f);
                shadow.effectDistance = new Vector2(0, -2f) * unitsPerPixel;
                shadow.useGraphicAlpha = true;
            }
            foreach (Text label in button.GetComponentsInChildren<Text>(true)) label.color = textColor;
        }

        private void Style(Text text, int pixels, Color color, bool cozy, TextAnchor alignment)
        {
            if (text == null) return;
            int size = Mathf.CeilToInt(pixels * unitsPerPixel);
            if (cozy) UIFontHelper.ApplyCozyStyle(text, size, color, true);
            else UIFontHelper.ApplyModernStyle(text, size, color, true);
            Shadow shadow = text.GetComponent<Shadow>();
            if (shadow != null) shadow.effectDistance = new Vector2(0.75f, -0.75f) * unitsPerPixel;
            text.resizeTextForBestFit = false;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
        }

        private void PlaceText(Text text, float x, float y, float width, float height)
        {
            if (text != null) Place(text.rectTransform, x, y, width, height);
        }

        private void Place(RectTransform rect, float x, float y, float width, float height)
        {
            if (rect == null) return;
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y) * unitsPerPixel;
            rect.sizeDelta = new Vector2(width, height) * unitsPerPixel;
            rect.localScale = Vector3.one;
        }

        private Image Skin(RectTransform rect, Sprite sprite, Color color)
        {
            Image image = rect.GetComponent<Image>();
            if (image == null) image = rect.gameObject.AddComponent<Image>();
            SetSkin(image, sprite, color);
            image.raycastTarget = false;
            return image;
        }

        private void SetSkin(Image image, Sprite sprite, Color color)
        {
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.color = color;
            if (sprite != null)
                image.pixelsPerUnitMultiplier = canvas.referencePixelsPerUnit / Mathf.Max(1f, sprite.pixelsPerUnit)
                    * Mathf.Max(0.01f, canvas.scaleFactor) * 2f;
        }

        private void Adopt(Text label, RectTransform parent)
        {
            if (label == null) return;
            Transform oldParent = label.transform.parent;
            label.transform.SetParent(parent, false);
            if (oldParent != null && oldParent != topBar && oldParent != root && oldParent.name.EndsWith("Badge"))
                oldParent.gameObject.SetActive(false);
        }

        private static void ReparentButton(Button button, RectTransform parent)
        {
            if (button != null) button.transform.SetParent(parent, false);
        }

        private static RectTransform NewRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        private static Image NewIcon(string name, Transform parent, string resource)
        {
            Image image = NewRect(name, parent).gameObject.AddComponent<Image>();
            image.sprite = Resources.Load<Sprite>(resource);
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        private static Text NewText(string name, Transform parent, string caption)
        {
            Text text = NewRect(name, parent).gameObject.AddComponent<Text>();
            text.text = caption;
            return text;
        }
    }
}
