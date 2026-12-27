using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.UIEnhancement
{
    /// <summary>
    /// Capa visual aditiva. Se instala en el Canvas que CookStationUI YA crea.
    /// Lee la pizarra real y los sprites existentes. No crea órdenes, no toca el reloj,
    /// no abre otra estación y no consume ingredientes.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class KitchenVisualOverlayAddon : MonoBehaviour
    {
        private RectTransform board;
        private Image backdrop;
        private RectTransform banner;
        private Image bannerFrame;
        private Text titleText;
        private Text firstOrder;
        private Text secondOrder;
        private float refreshElapsed;
        private List<OrderBoardService.ActiveOrderInfo> orders;

        // Caché de presentación (hallazgos 1 y 6): Text.text solo se reasigna
        // cuando el contenido realmente cambió, evitando reconstrucciones de
        // layout y concatenaciones de string en cada refresco.
        private bool lastBannerShown;
        private bool lastSecondShown = true; // Build() crea secondOrder activo dentro del banner.
        private int lastTitleCount = int.MinValue;
        private int lastFirstTable = int.MinValue;
        private int lastFirstSeconds = int.MinValue;
        private int lastFirstUrgency = -1;
        private Color lastFirstTint = new Color(-1f, -1f, -1f, -1f);
        private int lastSecondTable = int.MinValue;
        private int lastSecondSeconds = int.MinValue;
        private string lastSecondState;
        private Vector2 lastBannerSize = new Vector2(-1f, -1f);
        private Vector2 lastBannerPos = new Vector2(-1f, -1f);
        private float lastInnerWidth = -1f;

        public static void Install(GameObject liveView, RectTransform existingArtboard)
        {
            if (liveView == null || existingArtboard == null) return;
            var addon = liveView.GetComponent<KitchenVisualOverlayAddon>();
            if (addon == null) addon = liveView.AddComponent<KitchenVisualOverlayAddon>();
            if (addon.banner == null) addon.Build(existingArtboard);
        }

        public static void Show(GameObject liveView, StationType station, string stationTitle = null)
        {
            if (liveView == null) return;
            var addon = liveView.GetComponent<KitchenVisualOverlayAddon>();
            if (addon == null) return; // Fallo seguro: el menú original sigue funcionando.
            if (station == StationType.None) station = StationThemeLookup.InferFromTitle(stationTitle);
            addon.Apply(station);
            if (addon.orders == null) addon.RefreshOrders();
        }

        private void Build(RectTransform existingArtboard)
        {
            board = existingArtboard;
            // El fondo va dentro de la ventana de la estación, nunca detrás de las tarjetas Chef/Ayudante.
            var panel = board.Find("DishPanel");
            var sceneGO = new GameObject("Addon_StationBackdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            sceneGO.transform.SetParent(board, false);
            var sr = (RectTransform)sceneGO.transform;
            sr.anchorMin = sr.anchorMax = new Vector2(0f, 1f);
            sr.pivot = new Vector2(.5f, .5f);
            sr.anchoredPosition = new Vector2(675f, -266f);
            sr.sizeDelta = new Vector2(400f, 256f);
            if (panel != null) sr.SetSiblingIndex(panel.GetSiblingIndex() + 1);
            backdrop = sceneGO.GetComponent<Image>();
            backdrop.raycastTarget = false;
            backdrop.enabled = false;

            // Tarjeta liviana de comandas, dibujada después de artboard/mobileRoot.
            var bannerGO = new GameObject("Addon_LiveOrders", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
            bannerGO.transform.SetParent(transform, false);
            banner = (RectTransform)bannerGO.transform;
            banner.anchorMin = banner.anchorMax = new Vector2(0f, 1f);
            banner.pivot = new Vector2(0f, 1f);
            bannerFrame = bannerGO.GetComponent<Image>();
            bannerFrame.sprite = Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice");
            if (bannerFrame.sprite == null)
                bannerFrame.sprite = Resources.Load<Sprite>("VillaDelChef/UIEnhancement/Panels/frame_wood_9slice");
            bannerFrame.type = bannerFrame.sprite != null && bannerFrame.sprite.border != Vector4.zero
                ? Image.Type.Sliced : Image.Type.Simple;
            bannerFrame.color = new Color(1f, 1f, 1f, .95f);
            bannerFrame.raycastTarget = false;
            var group = bannerGO.GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            titleText = MakeText("Pedidos", 14, 4, 300, 24, 16, Color.white);
            firstOrder = MakeText("PrimeraComanda", 14, 30, 300, 21, 16, Color.white);
            secondOrder = MakeText("SegundaComanda", 14, 54, 300, 21, 16, Color.white);
            banner.gameObject.SetActive(false);
        }

        private Text MakeText(string name, float x, float y, float w, float h, int fontSize, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(banner, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            var t = go.GetComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = fontSize;
            t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleLeft;
            t.color = color;
            t.raycastTarget = false;
            return t;
        }

        private void Apply(StationType type)
        {
            var preset = StationThemeLookup.Find(type);
            Sprite source = preset != null && preset.background != null
                ? preset.background : StationThemeLookup.Background(type);
            backdrop.sprite = source;
            backdrop.enabled = source != null;
            float opacity = preset != null ? preset.backgroundOpacity : .42f;
            backdrop.color = new Color(1f, 1f, 1f, opacity);
        }

        private void OnEnable()
        {
            OrderBoardService.OnOrdersChanged -= RefreshOrders;
            OrderBoardService.OnOrdersChanged += RefreshOrders;
            RefreshOrders();
        }

        private void OnDisable()
        {
            OrderBoardService.OnOrdersChanged -= RefreshOrders;
            orders = null;
        }

        private void Update()
        {
            if (banner == null || orders == null || orders.Count == 0) return;
            // Solo la cuenta atrás y la orientación requieren lectura periódica.
            refreshElapsed += Time.unscaledDeltaTime;
            if (refreshElapsed < .15f) return;
            refreshElapsed = 0f;
            if (OrderBoardService.Instance == null || !OrderBoardService.TryRefreshPatience(orders))
                RefreshOrders();
            else
                RenderOrders(orders);
        }

        private void RefreshOrders()
        {
            if (banner == null) return;
            var service = OrderBoardService.Instance;
            orders = service != null ? service.GetActiveOrders() : null;
            RenderOrders(orders);
        }

        private void RenderOrders(List<OrderBoardService.ActiveOrderInfo> list)
        {
            // B1: Las comandas activas ahora se muestran con cinta roja PEDIDO directo en las tarjetas del estante;
            // el cartel superior COMANDAS EN VIVO no debe tapar el título de la estación.
            SetBannerVisible(false);
            return;
        }

        private void SetBannerVisible(bool visible)
        {
            if (lastBannerShown == visible) return;
            lastBannerShown = visible;
            banner.gameObject.SetActive(visible);
        }
    }
}
