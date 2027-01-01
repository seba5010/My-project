using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Economy;
using VillaDelChef.Network;
using VillaDelChef.Network.Modes;

namespace VillaDelChef.UI.Multiplayer
{
    /// <summary>
    /// Marcador en vivo para Chef VS Chef con jerarquía uGUI generada en runtime,
    /// barras comparativas de ingresos, temporizador, verificación de empate y cierre limpio.
    /// </summary>
    public class LiveSalesScoreboardUI : MonoBehaviour
    {
        public static LiveSalesScoreboardUI Instance { get; private set; }

        [Header("UI Elements")]
        public GameObject panelRoot;
        public Text timerText;
        public Text localSalesText;
        public Text opponentSalesText;
        public Text leadStatusText;
        public Image localBarFill;
        public Image opponentBarFill;
        public GameObject matchResultPanel;
        public Text matchWinnerText;
        public Button exitArenaButton;

        private ChefVsChefController _boundController;
        private int _lastLocalCoins;
        private int _lastOppCoins;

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
            TryBindControllerEvents();
        }

        private void OnDisable()
        {
            UnbindControllerEvents();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public static LiveSalesScoreboardUI ShowScoreboard()
        {
            LiveSalesScoreboardUI ui = (Instance != null ? Instance
                : FindAnyObjectByType<LiveSalesScoreboardUI>(FindObjectsInactive.Include));
            if (ui == null)
            {
                Canvas canvas = UICanvasHelper.GetModalOverlayCanvas();
                GameObject go = new GameObject("LiveSalesScoreboardUI", typeof(RectTransform));
                if (canvas != null) go.transform.SetParent(canvas.transform, false);
                ui = go.AddComponent<LiveSalesScoreboardUI>();
            }
            ui.EnsureUIHierarchy();
            if (ui.panelRoot != null) ui.panelRoot.SetActive(true);
            if (ui.matchResultPanel != null) ui.matchResultPanel.SetActive(false);
            ui.gameObject.SetActive(true);
            ui.TryBindControllerEvents();
            ui.RefreshDisplay(
                ChefVsChefController.Instance != null ? ChefVsChefController.Instance.LocalSalesCoins : 0,
                ChefVsChefController.Instance != null ? ChefVsChefController.Instance.OpponentSalesCoins : 0,
                ChefVsChefController.Instance != null ? ChefVsChefController.Instance.RemainingTime : ChefVsChefController.MatchDuration);
            return ui;
        }

        public void Hide()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            if (matchResultPanel != null) matchResultPanel.SetActive(false);
        }

        public void BindFields(Text timer, Text localSales, Text oppSales, Text leadStatus)
        {
            timerText = timer;
            localSalesText = localSales;
            opponentSalesText = oppSales;
            leadStatusText = leadStatus;
        }

        public void EnsureUIHierarchy()
        {
            if (timerText != null && localSalesText != null && opponentSalesText != null && leadStatusText != null)
            {
                return;
            }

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

            if (panelRoot == null)
            {
                GameObject banner = new GameObject("VS_TopBanner", typeof(RectTransform), typeof(Image));
                banner.transform.SetParent(transform, false);
                RectTransform brt = banner.GetComponent<RectTransform>();
                brt.anchorMin = new Vector2(0.5f, 1f);
                brt.anchorMax = new Vector2(0.5f, 1f);
                brt.pivot = new Vector2(0.5f, 1f);
                brt.anchoredPosition = new Vector2(0f, -90f);
                brt.sizeDelta = new Vector2(600f, 108f);

                Image bg = banner.GetComponent<Image>();
                bg.sprite = (Resources.Load<Sprite>("UI/HUD/ui_topbar_wood_plaque") is var spriteRef && spriteRef != null ? spriteRef
                         : Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice"));
                if (bg.sprite != null) bg.type = Image.Type.Sliced;
                bg.color = new Color(0.24f, 0.16f, 0.10f, 0.96f);
                bg.raycastTarget = false;
                panelRoot = banner;

                // Tarjeta izquierda: Chef Local
                GameObject leftCard = CreateScoreCard(banner.transform, "LocalCard",
                    new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(0f, 0.5f),
                    new Color(0.18f, 0.36f, 0.22f, 0.95f), "TU COCINA", out localSalesText, out localBarFill);

                // Tarjeta derecha: Rival
                GameObject rightCard = CreateScoreCard(banner.transform, "OpponentCard",
                    new Vector2(1f, 0.5f), new Vector2(-12f, 0f), new Vector2(1f, 0.5f),
                    new Color(0.45f, 0.19f, 0.19f, 0.95f), "RIVAL", out opponentSalesText, out opponentBarFill);

                // Centro: Temporizador y estado de ventaja
                GameObject centerCol = new GameObject("CenterClockCol", typeof(RectTransform));
                centerCol.transform.SetParent(banner.transform, false);
                RectTransform crt = centerCol.GetComponent<RectTransform>();
                crt.anchorMin = new Vector2(0.5f, 0.5f);
                crt.anchorMax = new Vector2(0.5f, 0.5f);
                crt.sizeDelta = new Vector2(190f, 92f);

                timerText = CreateCenteredText(centerCol.transform, "TimerText", "03:00", 26,
                    new Color(1f, 0.93f, 0.68f), true, new Vector2(0f, 16f), new Vector2(184f, 34f));
                leadStatusText = CreateCenteredText(centerCol.transform, "LeadStatusText", "Empate actual", 13,
                    Color.white, true, new Vector2(0f, -18f), new Vector2(184f, 34f));
                leadStatusText.horizontalOverflow = HorizontalWrapMode.Wrap;
                leadStatusText.verticalOverflow = VerticalWrapMode.Overflow;

                // Botón compacto para abandonar Arena VS
                exitArenaButton = CreateActionButton(banner.transform, "ExitVsBtn", "Salir",
                    new Vector2(0.5f, 0f), new Vector2(0f, -30f), new Vector2(110f, 28f),
                    new Color(0.55f, 0.22f, 0.22f, 1f), OnExitArenaClicked);

                // Panel de resultado final al concluir el duelo
                GameObject resPanel = new GameObject("MatchResultPanel", typeof(RectTransform), typeof(Image));
                resPanel.transform.SetParent(transform, false);
                RectTransform rrt = resPanel.GetComponent<RectTransform>();
                rrt.anchorMin = new Vector2(0.5f, 0.5f);
                rrt.anchorMax = new Vector2(0.5f, 0.5f);
                rrt.sizeDelta = new Vector2(460f, 240f);
                Image rbg = resPanel.GetComponent<Image>();
                rbg.sprite = Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice");
                if (rbg.sprite != null) rbg.type = Image.Type.Sliced;
                rbg.color = new Color(0.18f, 0.13f, 0.09f, 0.98f);
                matchResultPanel = resPanel;

                CreateCenteredText(resPanel.transform, "ResultHeader", "FIN DEL DUELO CHEF VS CHEF", 20,
                    new Color(1f, 0.88f, 0.52f), true, new Vector2(0f, 64f), new Vector2(420f, 36f));
                matchWinnerText = CreateCenteredText(resPanel.transform, "MatchWinnerText", "", 22,
                    Color.white, true, new Vector2(0f, 6f), new Vector2(420f, 68f));
                CreateActionButton(resPanel.transform, "CloseArenaResultBtn", "Volver al Restaurante",
                    new Vector2(0.5f, 0f), new Vector2(0f, 32f), new Vector2(240f, 44f),
                    new Color(0.22f, 0.52f, 0.30f, 1f), OnExitArenaClicked);
                resPanel.SetActive(false);
            }
        }

        public void HandleTimeUpdated(float remainingSeconds)
        {
            if (timerText == null) return;
            int totalSeconds = Mathf.Max(0, Mathf.CeilToInt(remainingSeconds));
            int mins = totalSeconds / 60;
            int secs = totalSeconds % 60;
            timerText.text = $"{mins:00}:{secs:00}";
        }

        public void HandleScoresUpdated(int localCoins, int oppCoins)
        {
            _lastLocalCoins = localCoins;
            _lastOppCoins = oppCoins;

            if (localSalesText != null)
            {
                localSalesText.text = ChileanCurrency.Format(localCoins);
            }
            if (opponentSalesText != null)
            {
                opponentSalesText.text = ChileanCurrency.Format(oppCoins);
            }

            float maxRef = Mathf.Max(1f, Mathf.Max(localCoins, oppCoins));
            if (localBarFill != null)
            {
                localBarFill.fillAmount = Mathf.Clamp01(localCoins / maxRef);
            }
            if (opponentBarFill != null)
            {
                opponentBarFill.fillAmount = Mathf.Clamp01(oppCoins / maxRef);
            }

            if (leadStatusText != null)
            {
                if (localCoins > oppCoins)
                {
                    leadStatusText.text = $"¡Vas liderando! ({ChileanCurrency.FormatGain(localCoins - oppCoins)})";
                    leadStatusText.color = new Color(0.55f, 0.98f, 0.55f);
                }
                else if (oppCoins > localCoins)
                {
                    leadStatusText.text = $"Rival liderando ({ChileanCurrency.FormatGain(oppCoins - localCoins)})";
                    leadStatusText.color = new Color(1f, 0.55f, 0.55f);
                }
                else
                {
                    leadStatusText.text = "Empate actual";
                    leadStatusText.color = new Color(1f, 0.92f, 0.52f);
                }
            }
        }

        public void RefreshDisplay(int localCoins, int oppCoins, float remainingSeconds)
        {
            HandleTimeUpdated(remainingSeconds);
            HandleScoresUpdated(localCoins, oppCoins);
        }

        private void HandleMatchEnded(string winnerId, bool isLocalWinner)
        {
            bool isTie = winnerId == "Tie" || winnerId == "Empate" || winnerId == "¡Empate técnico!";
            string summary = isTie
                ? "¡EMPATE TÉCNICO!"
                : (isLocalWinner ? "¡VICTORIA CULINARIA!" : "DERROTA");

            if (leadStatusText != null)
            {
                leadStatusText.text = summary;
                leadStatusText.color = isLocalWinner ? new Color(1f, 0.85f, 0.25f) : Color.white;
            }

            if (matchResultPanel != null)
            {
                matchResultPanel.SetActive(true);
                if (matchWinnerText != null)
                {
                    matchWinnerText.text = $"{summary}\nTú: {ChileanCurrency.Format(_lastLocalCoins)}  vs  Rival: {ChileanCurrency.Format(_lastOppCoins)}";
                }
            }
        }

        private void TryBindControllerEvents()
        {
            ChefVsChefController ctrl = ChefVsChefController.Instance;
            if (ctrl == null || _boundController == ctrl) return;

            UnbindControllerEvents();
            _boundController = ctrl;
            _boundController.OnTimeUpdated += HandleTimeUpdated;
            _boundController.OnScoresUpdated += HandleScoresUpdated;
            _boundController.OnMatchEnded += HandleMatchEnded;
        }

        private void UnbindControllerEvents()
        {
            if (_boundController == null) return;
            _boundController.OnTimeUpdated -= HandleTimeUpdated;
            _boundController.OnScoresUpdated -= HandleScoresUpdated;
            _boundController.OnMatchEnded -= HandleMatchEnded;
            _boundController = null;
        }

        private void OnExitArenaClicked()
        {
            ArenaVsRuntimeZone.ExitActiveArena();
            if (MultiplayerManager.Instance != null && MultiplayerManager.Instance.IsConnected)
            {
                MultiplayerManager.Instance.DisconnectSession();
            }
            Hide();
        }

        private static GameObject CreateScoreCard(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 pivot,
            Color tint, string title, out Text salesText, out Image fillImg)
        {
            GameObject card = new GameObject(name, typeof(RectTransform), typeof(Image));
            card.transform.SetParent(parent, false);
            RectTransform rt = card.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(182f, 84f);

            Image bg = card.GetComponent<Image>();
            bg.sprite = (Resources.Load<Sprite>("UI/HUD/ui_badge_pill_wood") is var spriteRef && spriteRef != null ? spriteRef
                     : Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice"));
            if (bg.sprite != null) bg.type = Image.Type.Sliced;
            bg.color = tint;
            bg.raycastTarget = false;

            CreateCenteredText(card.transform, "Title", title, 12, new Color(0.95f, 0.92f, 0.82f), true,
                new Vector2(0f, 24f), new Vector2(170f, 20f));
            salesText = CreateCenteredText(card.transform, "SalesText", "$0", 22, Color.white, true,
                new Vector2(0f, -2f), new Vector2(170f, 30f));

            GameObject barBg = new GameObject("BarBg", typeof(RectTransform), typeof(Image));
            barBg.transform.SetParent(card.transform, false);
            RectTransform brt = barBg.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.5f, 0f);
            brt.anchorMax = new Vector2(0.5f, 0f);
            brt.pivot = new Vector2(0.5f, 0f);
            brt.anchoredPosition = new Vector2(0f, 8f);
            brt.sizeDelta = new Vector2(156f, 8f);
            Image barBgImg = barBg.GetComponent<Image>();
            barBgImg.color = new Color(0.08f, 0.06f, 0.05f, 0.75f);
            barBgImg.raycastTarget = false;

            GameObject barFill = new GameObject("BarFill", typeof(RectTransform), typeof(Image));
            barFill.transform.SetParent(barBg.transform, false);
            RectTransform frt = barFill.GetComponent<RectTransform>();
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = Vector2.one;
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;
            fillImg = barFill.GetComponent<Image>();
            fillImg.sprite = VillaDelChef.UI.Casino.CasinoUICommon.Liso; // sin sprite, Filled se ve siempre lleno
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.color = new Color(1f, 0.85f, 0.30f, 1f);
            fillImg.raycastTarget = false;

            return card;
        }

        private static Text CreateCenteredText(Transform parent, string name, string content, int size, Color color,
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
            UIFontHelper.ApplyCozyStyle(txt, size, color, bold);
            txt.alignment = TextAnchor.MiddleCenter;
            txt.raycastTarget = false;
            return txt;
        }

        private static Button CreateActionButton(Transform parent, string name, string label, Vector2 anchor,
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

            Text txt = CreateCenteredText(go.transform, "Label", label, 15, Color.white, true, Vector2.zero, size);
            RectTransform trt = txt.rectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;

            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);
            UIFontHelper.SetupButton(btn, 1.05f, 0.94f);
            return btn;
        }
    }
}
