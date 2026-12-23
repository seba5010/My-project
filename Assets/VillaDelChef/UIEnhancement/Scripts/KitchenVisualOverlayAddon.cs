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
            // El fondo va detrás de la estación/plato, no encima del botón Comenzar.
            var panel = board.Find("DishPanel");
            var sceneGO = new GameObject("Addon_StationBackdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            sceneGO.transform.SetParent(board, false);
            var sr = (RectTransform)sceneGO.transform;
            sr.anchorMin = sr.anchorMax = new Vector2(0f, 1f);
            sr.pivot = new Vector2(.5f, .5f);
            sr.anchoredPosition = new Vector2(675f, -365f);
            sr.sizeDelta = new Vector2(422f, 492f);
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
            if (list == null || list.Count == 0)
            {
                SetBannerVisible(false);
                return;
            }
            SetBannerVisible(true);
            bool portrait = Screen.height > Screen.width;
            // La cinta en móvil es compacta y nunca bloquea raycasts del recetario.
            float width = portrait ? Mathf.Min(312f, Mathf.Max(190f, Screen.safeArea.width - 24f)) : 314f;
            Vector2 bannerSize = new Vector2(width, portrait ? 67f : 83f);
            if (bannerSize != lastBannerSize)
            {
                lastBannerSize = bannerSize;
                banner.sizeDelta = bannerSize;
            }
            Vector2 bannerPos = portrait ? new Vector2(12f, -83f) : new Vector2(12f, -12f);
            if (bannerPos != lastBannerPos)
            {
                lastBannerPos = bannerPos;
                banner.anchoredPosition = bannerPos;
            }

            int count = list.Count;
            if (count != lastTitleCount)
            {
                lastTitleCount = count;
                titleText.text = "COMANDAS EN VIVO  ·  " + count;
            }

            var order = list[0];
            float remaining = order.patienceRemaining;
            float ratio = order.PatienceRatio;
            int remainingSeconds = Mathf.FloorToInt(Mathf.Max(0f, remaining));
            int urgencyTier = ratio <= .10f ? 2 : ratio <= .30f ? 1 : 0;
            Color tint = urgencyTier == 2 ? new Color(.98f, .49f, .40f)
                : urgencyTier == 1 ? new Color(1f, .77f, .37f)
                : new Color(.91f, .98f, .78f);
            int tableNumber = order.TableNumber;

            // Solo se reconstruye la comanda principal si cambió mesa, segundo
            // restante o nivel de urgencia (el contador baja una vez por segundo).
            if (tableNumber != lastFirstTable || remainingSeconds != lastFirstSeconds || urgencyTier != lastFirstUrgency)
            {
                lastFirstTable = tableNumber;
                lastFirstSeconds = remainingSeconds;
                lastFirstUrgency = urgencyTier;
                string urgency = urgencyTier == 2 ? "¡CRITICO!" : urgencyTier == 1 ? "URGENTE" : "";
                firstOrder.text = "Mesa " + tableNumber + "  ·  " + CustomerPatienceCountdownUI.FormatSeconds(remainingSeconds) + "  " + urgency;
            }
            if (tint != lastFirstTint)
            {
                lastFirstTint = tint;
                firstOrder.color = tint;
            }

            bool showSecond = count > 1 && !portrait;
            if (showSecond)
            {
                var other = list[1];
                int otherSeconds = Mathf.FloorToInt(Mathf.Max(0f, other.patienceRemaining));
                int otherTable = other.TableNumber;
                string otherState = other.StateText;
                if (otherTable != lastSecondTable || otherSeconds != lastSecondSeconds || otherState != lastSecondState)
                {
                    lastSecondTable = otherTable;
                    lastSecondSeconds = otherSeconds;
                    lastSecondState = otherState;
                    secondOrder.text = "Mesa " + otherTable + "  ·  " + CustomerPatienceCountdownUI.FormatSeconds(otherSeconds) + "  " + otherState;
                    secondOrder.color = new Color(.98f, .94f, .82f);
                }
                if (!lastSecondShown)
                {
                    lastSecondShown = true;
                    secondOrder.gameObject.SetActive(true);
                }
            }
            else if (lastSecondShown)
            {
                lastSecondShown = false;
                secondOrder.gameObject.SetActive(false);
            }

            float innerWidth = width - 24f;
            if (!Mathf.Approximately(innerWidth, lastInnerWidth))
            {
                lastInnerWidth = innerWidth;
                titleText.rectTransform.sizeDelta = new Vector2(innerWidth, 24f);
                firstOrder.rectTransform.sizeDelta = new Vector2(innerWidth, 21f);
                secondOrder.rectTransform.sizeDelta = new Vector2(innerWidth, 21f);
            }
        }

        private void SetBannerVisible(bool visible)
        {
            if (lastBannerShown == visible) return;
            lastBannerShown = visible;
            banner.gameObject.SetActive(visible);
        }
    }
}
