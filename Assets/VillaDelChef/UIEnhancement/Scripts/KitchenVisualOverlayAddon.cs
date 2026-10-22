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
            addon.RefreshOrders();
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

        private void Update()
        {
            if (banner == null) return;
            // Periodicidad SOLO de lectura visual. No mide paciencia ni tiempo de cocción.
            refreshElapsed += Time.unscaledDeltaTime;
            if (refreshElapsed < .15f) return;
            refreshElapsed = 0f;
            RefreshOrders();
        }

        private void RefreshOrders()
        {
            if (banner == null) return;
            var service = OrderBoardService.Instance;
            if (service == null)
            {
                banner.gameObject.SetActive(false);
                return;
            }
            List<OrderBoardService.ActiveOrderInfo> list = service.GetActiveOrders();
            if (list == null || list.Count == 0)
            {
                banner.gameObject.SetActive(false);
                return;
            }
            banner.gameObject.SetActive(true);
            bool portrait = Screen.height > Screen.width;
            // La cinta en móvil es compacta y nunca bloquea raycasts del recetario.
            float width = portrait ? Mathf.Min(312f, Mathf.Max(190f, Screen.safeArea.width - 24f)) : 314f;
            banner.sizeDelta = new Vector2(width, portrait ? 67f : 83f);
            banner.anchoredPosition = portrait ? new Vector2(12f, -83f) : new Vector2(12f, -12f);
            titleText.text = "COMANDAS EN VIVO  ·  " + list.Count;
            float remaining = list[0].patienceRemaining;
            float ratio = list[0].PatienceRatio;
            Color tint = ratio <= .10f ? new Color(.98f, .49f, .40f) : ratio <= .30f
                ? new Color(1f, .77f, .37f) : new Color(.91f, .98f, .78f);
            string urgency = ratio <= .10f ? "¡CRITICO!" : ratio <= .30f ? "URGENTE" : "";
            var order = list[0];
            firstOrder.text = "Mesa " + order.TableNumber + "  ·  " + CustomerPatienceCountdownUI.FormatSeconds(Mathf.Max(0f, remaining)) + "  " + urgency;
            firstOrder.color = tint;
            if (list.Count > 1 && !portrait)
            {
                var other = list[1];
                secondOrder.text = "Mesa " + other.TableNumber + "  ·  " + CustomerPatienceCountdownUI.FormatSeconds(Mathf.Max(0f, other.patienceRemaining)) + "  " + other.StateText;
                secondOrder.color = new Color(.98f, .94f, .82f);
                secondOrder.gameObject.SetActive(true);
            }
            else secondOrder.gameObject.SetActive(false);
            float innerWidth = width - 24f;
            titleText.rectTransform.sizeDelta = new Vector2(innerWidth, 24f);
            firstOrder.rectTransform.sizeDelta = new Vector2(innerWidth, 21f);
            secondOrder.rectTransform.sizeDelta = new Vector2(innerWidth, 21f);
        }
    }
}
