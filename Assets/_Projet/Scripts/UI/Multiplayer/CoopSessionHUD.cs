using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Network;
using VillaDelChef.Network.Modes;

namespace VillaDelChef.UI.Multiplayer
{
    /// <summary>
    /// Panel compacto de estado para sesión Cooperativa (CoopKitchenFusionService):
    /// muestra anfitrión, invitado, estado del ala oeste fusionada y botón de desconexión.
    /// </summary>
    public class CoopSessionHUD : MonoBehaviour
    {
        public static CoopSessionHUD Instance { get; private set; }

        public GameObject panelRoot;
        public Text titleText;
        public Text guestStatusText;
        public Text layoutSummaryText;
        public Button disconnectButton;

        private CoopKitchenFusionService _boundFusion;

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
            BindFusion();
            Refresh();
        }

        private void OnDisable()
        {
            UnbindFusion();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public static CoopSessionHUD ShowHUD()
        {
            CoopSessionHUD ui = (Instance != null ? Instance : FindAnyObjectByType<CoopSessionHUD>(FindObjectsInactive.Include));
            if (ui == null)
            {
                Canvas canvas = UICanvasHelper.GetModalOverlayCanvas();
                GameObject go = new GameObject("CoopSessionHUD", typeof(RectTransform));
                if (canvas != null) go.transform.SetParent(canvas.transform, false);
                ui = go.AddComponent<CoopSessionHUD>();
            }
            ui.EnsureUIHierarchy();
            ui.gameObject.SetActive(true);
            if (ui.panelRoot != null) ui.panelRoot.SetActive(true);
            ui.BindFusion();
            ui.Refresh();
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
            float ancho = movil ? 330f : 286f;

            GameObject card = new GameObject("CoopStatusPanel", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(transform, false);
            RectTransform rt = card.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(14f, -94f);
            rt.sizeDelta = movil ? new Vector2(354f, 176f) : new Vector2(310f, 152f);

            Image bg = card.GetComponent<Image>();
            bg.sprite = Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice");
            if (bg.sprite != null) bg.type = Image.Type.Sliced;
            bg.color = new Color(0.22f, 0.34f, 0.24f, 0.95f);
            bg.raycastTarget = false;
            panelRoot = card;

            titleText = CreateText(card.transform, "Title", "COCINA COOPERATIVA", movil ? 17 : 15,
                new Color(1f, 0.93f, 0.65f), true, new Vector2(0f, movil ? 66f : 54f), new Vector2(ancho, 24f));
            guestStatusText = CreateText(card.transform, "GuestStatus", "Esperando Chef Invitado...", movil ? 16 : 13,
                Color.white, false, new Vector2(0f, movil ? 38f : 28f), new Vector2(ancho, 24f));
            layoutSummaryText = CreateText(card.transform, "FusionSummary", "Ala Oeste (-13..0): en espera", movil ? 16 : 12,
                new Color(0.85f, 0.96f, 0.85f), false, new Vector2(0f, movil ? 10f : 2f), new Vector2(ancho, 24f));

            GameObject btnGo = new GameObject("DisconnectCoopBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(card.transform, false);
            RectTransform brt = btnGo.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.5f, 0f);
            brt.anchorMax = new Vector2(0.5f, 0f);
            brt.pivot = new Vector2(0.5f, 0f);
            brt.anchoredPosition = new Vector2(0f, 10f);
            brt.sizeDelta = movil ? new Vector2(240f, 52f) : new Vector2(200f, 48f);

            Image bImg = btnGo.GetComponent<Image>();
            bImg.sprite = (Resources.Load<Sprite>("UI/Buttons/ui_button_danger_9slice") is var spriteRef && spriteRef != null ? spriteRef
                       : Resources.Load<Sprite>("UI/Buttons/ui_button_secondary_9slice"));
            if (bImg.sprite != null) bImg.type = Image.Type.Sliced;
            bImg.color = new Color(0.75f, 0.25f, 0.22f, 1f);

            Text lbl = CreateText(btnGo.transform, "Text", "Desconectar Coop", movil ? 17 : 13, Color.white, true, Vector2.zero, new Vector2(200f, 30f));
            lbl.rectTransform.anchorMin = Vector2.zero;
            lbl.rectTransform.anchorMax = Vector2.one;
            lbl.rectTransform.offsetMin = Vector2.zero;
            lbl.rectTransform.offsetMax = Vector2.zero;

            disconnectButton = btnGo.GetComponent<Button>();
            disconnectButton.targetGraphic = bImg;
            disconnectButton.onClick.AddListener(OnDisconnectClicked);
            UIFontHelper.SetupButton(disconnectButton, 1.05f, 0.95f);
        }

        public void Refresh()
        {
            CoopKitchenFusionService fusion = CoopKitchenFusionService.Instance;
            MultiplayerManager mgr = MultiplayerManager.Instance;

            if (guestStatusText != null)
            {
                if (fusion != null && fusion.IsFusionActive)
                {
                    guestStatusText.text = $"Aliado conectado: {fusion.GuestChefName}";
                }
                else if (mgr != null && mgr.IsConnected)
                {
                    guestStatusText.text = $"Rol: {(mgr.Role == NetworkRole.Host ? "Anfitrión" : "Cliente")} | Esperando sincronización";
                }
                else
                {
                    guestStatusText.text = "Sala cooperativa lista";
                }
            }

            if (layoutSummaryText != null)
            {
                layoutSummaryText.text = fusion != null && fusion.IsFusionActive
                    ? $"Cocina fusionada activa ({fusion.MergedItemCount} estaciones)"
                    : "Ala Oeste (-13..0): esperando cocina aliada";
            }
        }

        private void BindFusion()
        {
            CoopKitchenFusionService fusion = CoopKitchenFusionService.Instance;
            if (fusion == null || _boundFusion == fusion) return;
            UnbindFusion();
            _boundFusion = fusion;
            _boundFusion.OnKitchenFusionStateChanged += HandleFusionChanged;
        }

        private void UnbindFusion()
        {
            if (_boundFusion == null) return;
            _boundFusion.OnKitchenFusionStateChanged -= HandleFusionChanged;
            _boundFusion = null;
        }

        private void HandleFusionChanged(bool active)
        {
            Refresh();
        }

        private void OnDisconnectClicked()
        {
            if (CoopKitchenFusionService.Instance is var coopKitchenFusionServiceRef && coopKitchenFusionServiceRef != null) coopKitchenFusionServiceRef.RestoreSoloKitchen();
            if (MultiplayerManager.Instance is var multiplayerManagerRef && multiplayerManagerRef != null) multiplayerManagerRef.DisconnectSession();
            Hide();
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
            UIFontHelper.ApplyCozyStyle(txt, size, color, bold);
            txt.alignment = TextAnchor.MiddleCenter;
            txt.raycastTarget = false;
            return txt;
        }
    }
}
