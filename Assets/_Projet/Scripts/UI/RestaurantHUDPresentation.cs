using System.Collections.Generic;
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
        private float lastPauseReserve;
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
            pill = (Resources.Load<Sprite>("UI/HUD/ui_badge_pill_wood") is var spriteRef && spriteRef != null ? spriteRef
                : Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice"));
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
            if (hud.storageButton != null) ReparentButton(hud.storageButton, actionDock);
            ReparentButton(hud.inventoryButton, actionDock);
            if (hud.questButton != null)
            {
                hud.questButton.gameObject.SetActive(false);
            }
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

        public void RefreshLayout()
        {
            if (IsConfigured) ApplyLayout();
        }

        private void LateUpdate()
        {
            if (!IsConfigured) return;
            // Layout is rebuilt only when the screen, safe area or canvas scale changes.
            if (lastSafeArea != Screen.safeArea || lastSize.x != Screen.width || lastSize.y != Screen.height ||
                !Mathf.Approximately(lastScale, canvas.scaleFactor) ||
                !Mathf.Approximately(lastPauseReserve, PauseMenuUI.PauseReservePixels(canvas.scaleFactor))) ApplyLayout();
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

            const float margin = 12f;
            const float gap = 8f;
            // La pestaña del teléfono vive en unidades de referencia (215 px + 24 de margen):
            // la reserva se convierte a píxeles de pantalla con la escala del canvas para que
            // no se solapen en pantallas de alta densidad.
            float phoneTabReserve = 250f * Mathf.Max(0.01f, canvas.scaleFactor);
            float scale = Mathf.Max(0.01f, canvas.scaleFactor);
            unitsPerPixel = 1f / scale;
            float pauseReserve = lastPauseReserve = PauseMenuUI.PauseReservePixels(scale);
            float minSingleRowWidth = margin * 2 + 160f + 230f + 436f + 205f + pauseReserve + gap * 4;
            bool isMobile = MobileTouchControlsUI.IsMobilePlatform();
            bool stacked = width < 1100f || width < height || (isMobile && width < minSingleRowWidth);
            float headerHeight = stacked ? 140f : 82f;

            Place(topBar, 0, 0, width, headerHeight);
            Skin(topBar, wood, Color.white);
            float available = width - pauseReserve - margin * 2 - gap * 2;
            float levelWidth = stacked ? available * 0.27f : 160f;
            float moneyWidth = stacked ? available * 0.32f : 230f;
            float clockWidth = stacked
                ? Mathf.Min(available - levelWidth - moneyWidth, 205f)
                : 205f;
            Place(levelPanel, margin, 8, levelWidth, 64);
            Place(moneyPanel, margin + levelWidth + gap, 8, moneyWidth, 64);
            Skin(levelPanel, pill, Color.white);
            Skin(moneyPanel, pill, Color.white);
            LayoutCounters(levelWidth, moneyWidth);

            float statusWidth = stacked ? (width - margin * 2 - gap * 2) / 3f : 150f;
            float staffWidth = stacked ? statusWidth : 135f;
            float masteryWidth = stacked ? statusWidth : 135f;
            float opsWidth = statusWidth + staffWidth + masteryWidth + gap * 2;
            float controlsX = stacked ? margin : (width - opsWidth) * 0.5f;
            if (!stacked && controlsX < margin + levelWidth + moneyWidth + gap * 2)
            {
                controlsX = margin + levelWidth + moneyWidth + gap * 2;
            }
            float controlsY = stacked ? 80f : 17f;
            LayoutButton(hud.openCloseButton, controlsX, controlsY, statusWidth, 48, 16);
            LayoutButton(hud.staffButton, controlsX + statusWidth + gap, controlsY, staffWidth, 48, 15);
            LayoutButton(hud.masteryButton, controlsX + statusWidth + staffWidth + gap * 2, controlsY, masteryWidth, 48, 15);

            // Mantener la fila y el dock de escritorio. El reloj cabe en el espacio restante.
            if (!stacked && !isMobile)
                clockWidth = Mathf.Min(clockWidth, Mathf.Max(120f, width - margin - pauseReserve - controlsX - opsWidth - gap));
            float clockX = width - margin - pauseReserve - clockWidth;
            LayoutClock(clockX, 8, clockWidth);

            // El botón 'TIENDA' en el HUD es redundante con los puestos de la villa y el smartphone
            if (hud.marketButton != null) hud.marketButton.gameObject.SetActive(false);
            // El botón 'MISIONES' en el dock de acciones se desactiva permanentemente:
            // las misiones se gestionan exclusivamente desde la app Misiones en el smartphone
            // y mediante el widget de seguimiento flotante de la esquina superior.
            if (hud.questButton != null) hud.questButton.gameObject.SetActive(false);

            var actionList = new List<Button>();
            if (hud.buildModeButton != null) actionList.Add(hud.buildModeButton);
            if (hud.storageButton != null) actionList.Add(hud.storageButton);
            if (hud.inventoryButton != null) actionList.Add(hud.inventoryButton);

            Button[] actions = actionList.ToArray();
            if (stacked || isMobile)
            {
                // En móvil / pantalla apilada: Dock horizontal en la base con ancho controlado
                // para dejar libre el joystick a la izquierda y el botón de acción / teléfono a la derecha.
                // R28/regla 11: en 20:9 (2400x1080) también es una única fila inferior, no una
                // columna lateral, aunque el ancho supere los 1400 px.
                float leftReserve = isMobile ? 176f * scale : margin * 2;
                float dockWidth = Mathf.Min(460f, Mathf.Max(0f, width - leftReserve - phoneTabReserve));
                float buttonWidth = actions.Length > 0
                    ? Mathf.Max(0f, (dockWidth - gap * (actions.Length - 1)) / (float)actions.Length)
                    : dockWidth;
                // Centrado en móvil respetando las reservas de joystick (izquierda) y pestaña del teléfono (derecha).
                float dockX = isMobile
                    ? Mathf.Clamp((width - dockWidth) * 0.5f, leftReserve, Mathf.Max(leftReserve, width - phoneTabReserve - dockWidth))
                    : margin;
                Place(actionDock, dockX, height - margin - 56f, dockWidth, 56f);
                for (int i = 0; i < actions.Length; i++)
                    LayoutButton(actions[i], i * (buttonWidth + gap), 4f, buttonWidth, 48, actions.Length > 3 ? 14 : 15);
            }
            else
            {
                // En PC de escritorio: Dock compacto vertical a la derecha,
                // orden CONSTRUIR -> ALMACÉN -> INVENTARIO sin invadir la calle.
                float dockWidth = 144f;
                float dockHeight = actions.Length * 56f;
                float dockY = Mathf.Max(110f, (height - dockHeight) * 0.52f);
                Place(actionDock, width - margin - dockWidth, dockY, dockWidth, dockHeight);
                for (int i = 0; i < actions.Length; i++)
                    LayoutButton(actions[i], 0, i * 56f, dockWidth, 48, 15);
            }

            LayoutAuxiliaryWidgets(headerHeight, stacked);

            RestaurantOperatingState phase = RestaurantOperatingManager.Instance != null
                ? RestaurantOperatingManager.Instance.State : RestaurantOperatingState.Closed;
            ApplyOperatingPhase(phase);
        }

        private void LayoutAuxiliaryWidgets(float headerHeight, bool stacked)
        {
            // Los widgets de comandas y misión deben comenzar debajo de la barra
            // superior; en móvil apilado se separan 8px (140+8=148px para pruebas P0);
            // en escritorio se añade 16px (82+16=98px) para garantizar 0 solape con el nivel/topbar.
            // La barra se coloca en píxeles físicos (Place divide por scaleFactor), así que
            // el offset se convierte a unidades de referencia del canvas para que el
            // tracker quede debajo de ella en cualquier densidad de pantalla (R28).
            float topOffset = (stacked ? (headerHeight + 8f) : (headerHeight + 16f)) * unitsPerPixel;
            QuestHUDTrackerUI tracker = hud != null ? hud.GetComponentInChildren<QuestHUDTrackerUI>(true) : null;
            if (tracker == null) tracker = QuestHUDTrackerUI.Instance;
            if (tracker != null) tracker.ApplyResponsiveLayout(topOffset);
            TableOrderNotesUI notes = hud != null ? hud.GetComponentInChildren<TableOrderNotesUI>(true) : null;
            if (notes == null) notes = TableOrderNotesUI.Instance;
            if (notes != null)
            {
                // R14/R28: ambos widgets comparten la esquina superior derecha. Las
                // comandas se apilan debajo de la tarjeta de misión para no solaparse
                // con ella (antes compartían exactamente el mismo anclaje).
                float notesTopOffset = topOffset + QuestHUDTrackerUI.CardHeight + 8f;
                notes.ApplyResponsiveLayout(notesTopOffset);
            }

            // El banner de avisos del HUD vive arriba al centro, debajo de la barra
            // superior y de la columna de misiones (tarjeta + toast) para no taparla
            // ni invadir el reloj o PAUSA (regla 22 / R14).
            if (hud != null)
            {
                float notificationOffset = topOffset;
                if (tracker != null && tracker.IsVisible)
                {
                    float toastHeight = tracker.rewardToastPanel != null ? tracker.rewardToastPanel.rect.height : 0f;
                    notificationOffset = topOffset + QuestHUDTrackerUI.CardHeight + 8f + toastHeight + 8f;
                }
                hud.ApplyNotificationPlacement(notificationOffset);
            }
        }

        private void LayoutCounters(float levelWidth, float moneyWidth)
        {
            EnsureSubCanvas(levelPanel);
            EnsureSubCanvas(moneyPanel);
            Place(levelIcon.rectTransform, 10, 7, 24, 24);
            Style(hud.levelText, 16, UIDesignTheme.ColorTextDark, true, TextAnchor.MiddleLeft);
            PlaceText(hud.levelText, 38, 5, levelWidth - 48, 26);
            if (hud.xpSlider != null)
            {
                Place(hud.xpSlider.transform as RectTransform, 10, 34, levelWidth - 20, 9);
                Image background = (hud.xpSlider.transform.Find("Background") is var transformRef && transformRef != null ? transformRef.GetComponent<Image>() : null);
                if (background != null) SetSkin(background, Resources.Load<Sprite>("UI/HUD/ui_xp_bar_bg"), Color.white);
                if (hud.xpSlider.fillRect != null)
                {
                    Image fill = hud.xpSlider.fillRect.GetComponent<Image>();
                    if (fill != null) SetSkin(fill, Resources.Load<Sprite>("UI/HUD/ui_xp_bar_fill"), Color.white);
                }
            }
            Style(hud.xpText, 14, UIDesignTheme.ColorTextDark, false, TextAnchor.MiddleCenter);
            // R28.4 / VDC_TextScale: caja más alta y sin truncado vertical para que Texto Grande no recorte el XP.
            PlaceText(hud.xpText, 10, 44, levelWidth - 20, 20);
            if (hud.xpText != null) hud.xpText.verticalOverflow = VerticalWrapMode.Overflow;

            Place(coinIcon.rectTransform, 10, 6, 24, 24);
            Style(hud.coinsText, 16, new Color(0.35f, 0.20f, 0.04f), false, TextAnchor.MiddleLeft);
            PlaceText(hud.coinsText, 38, 5, moneyWidth - 48, 26);
            Place(reputationIcon.rectTransform, 10, 36, 20, 20);
            Style(reputationCaption, 14, UIDesignTheme.ColorTextDark, false, TextAnchor.MiddleLeft);
            PlaceText(reputationCaption, 34, 34, 75, 24);
            Style(hud.reputationText, 14, new Color(0.18f, 0.35f, 0.12f), false, TextAnchor.MiddleRight);
            PlaceText(hud.reputationText, 112, 34, moneyWidth - 122, 24);
        }

        private void LayoutClock(float x, float y, float width)
        {
            if (clock == null) return;
            RectTransform clockRT = clock.transform as RectTransform;
            EnsureSubCanvas(clockRT);
            if (clockRT != null)
            {
                // La presentación responsive calcula el ancho disponible; no se
                // debe anclar fijo a la derecha porque en pantallas angostas
                // terminaría encima del panel de monedas.
                clockRT.anchorMin = clockRT.anchorMax = new Vector2(0f, 1f);
                clockRT.pivot = new Vector2(0f, 1f);
                clockRT.anchoredPosition = new Vector2(x, -y) * unitsPerPixel;
                clockRT.sizeDelta = new Vector2(width, 64f) * unitsPerPixel;
                clockRT.localScale = Vector3.one;
            }
            clock.clockBadgeBg = Skin(clockRT, pill, Color.white);
            Style(clock.iconText, 18, UIDesignTheme.ColorTextDark, false, TextAnchor.MiddleCenter);
            PlaceText(clock.iconText, 10, 8, 24, 24);
            Style(clock.timeText, 17, UIDesignTheme.ColorTextDark, false, TextAnchor.MiddleLeft);
            PlaceText(clock.timeText, 38, 6, Mathf.Max(0f, width - 48f), 26);
            Style(clock.dayText, 14, UIDesignTheme.ColorTextDark, false, TextAnchor.MiddleCenter);
            PlaceText(clock.dayText, 8, 35, Mathf.Max(0f, width - 16f), 22);
        }

        public void ApplyOperatingPhase(RestaurantOperatingState phase)
        {
            if (!IsConfigured || hud.openCloseButton == null) return;
            bool transitioning = phase == RestaurantOperatingState.Closing || phase == RestaurantOperatingState.Opening;
            Sprite skin = phase == RestaurantOperatingState.Open ? buttonSuccess : transitioning ? buttonPrimary : buttonDanger;
            ApplyButtonSkin(hud.openCloseButton, skin, UIDesignTheme.ColorTextDark);

            string statusText;
            switch (phase)
            {
                case RestaurantOperatingState.Opening: statusText = "ABRIENDO"; break;
                case RestaurantOperatingState.Open: statusText = "ABIERTO"; break;
                case RestaurantOperatingState.Closing: statusText = "CERRANDO"; break;
                default: statusText = "CERRADO"; break;
            }
            foreach (Text label in hud.openCloseButton.GetComponentsInChildren<Text>(true))
            {
                label.text = statusText;
                Style(label, 16, UIDesignTheme.ColorTextDark, true, TextAnchor.MiddleCenter);
                RectTransform rect = label.rectTransform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = new Vector2(4, 2) * unitsPerPixel;
                rect.offsetMax = new Vector2(-4, -2) * unitsPerPixel;
            }
        }

        private void LayoutButton(Button button, float x, float y, float width, float height, int textPixels)
        {
            if (button == null) return;
            Place(button.transform as RectTransform, x, y, width, height);
            ApplyButtonSkin(button, buttonWood, UIDesignTheme.ColorTextDark);
            foreach (Text label in button.GetComponentsInChildren<Text>(true))
            {
                if (button == hud.staffButton) label.text = "PERSONAL";
                if (button == hud.masteryButton) label.text = "MAESTRÍA";
                Style(label, textPixels, UIDesignTheme.ColorTextDark, true, TextAnchor.MiddleCenter);
                RectTransform rect = label.rectTransform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = new Vector2(4, 2) * unitsPerPixel;
                rect.offsetMax = new Vector2(-4, -2) * unitsPerPixel;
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
            float fontMultiplier = MobileTouchControlsUI.IsMobilePlatform() ? 1.25f : 1.0f;
            int size = Mathf.Max(14, Mathf.RoundToInt(pixels * fontMultiplier));
            if (cozy) UIFontHelper.ApplyCozyStyle(text, size, color, false);
            else UIFontHelper.ApplyModernStyle(text, size, color, false);
            Shadow shadow = text.GetComponent<Shadow>();
            if (shadow != null)
            {
                shadow.effectColor = new Color(0.95f, 0.90f, 0.82f, 0.6f);
                shadow.effectDistance = new Vector2(0.75f, -0.75f) * unitsPerPixel;
            }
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

        private static void EnsureSubCanvas(RectTransform rt)
        {
            if (rt == null) return;
            Canvas sub = rt.GetComponent<Canvas>();
            if (sub == null) sub = rt.gameObject.AddComponent<Canvas>();
            sub.overrideSorting = false;
            sub.pixelPerfect = false;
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
            image.enabled = image.sprite != null;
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
