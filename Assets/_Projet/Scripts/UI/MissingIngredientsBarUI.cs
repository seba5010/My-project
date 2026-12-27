using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Economy;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Franja al pie de la pantalla con lo que falta para los pedidos en sala y su compra en un toque.
    /// No es un modal: solo sus botones reciben toques y desaparece sola cuando ya no falta nada.
    /// </summary>
    public sealed class MissingIngredientsBarUI : MonoBehaviour
    {
        public static MissingIngredientsBarUI Instance { get; private set; }

        private const int MaxIcons = 6;
        private const int BulkPortions = 3;
        // El cocinero puede ir en camino con los insumos: no parpadear por un hueco de un instante.
        private const float StableSeconds = 1f;
        private const float Width = 660f, Height = 92f;

        private GameObject panel;
        private Text title, buyText, bulkText;
        private readonly List<Image> icons = new List<Image>();
        private readonly List<Text> amounts = new List<Text>();
        private OrderShopping.Plan plan;
        private string signature = string.Empty, dismissed;
        private float since, nextCheck;

        public static MissingIngredientsBarUI EnsureInstalled(HUDController hud)
        {
            if (Instance != null) return Instance;
            Canvas canvas = hud != null ? hud.GetComponentInParent<Canvas>() : null;
            if (canvas == null) return null;
            var go = new GameObject("MissingIngredientsBar", typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(canvas.transform, false);
            rect.SetAsFirstSibling(); // los menús abiertos quedan siempre encima
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 156f); // sobre el botón COBRAR
            rect.sizeDelta = new Vector2(Width, Height);
            return go.AddComponent<MissingIngredientsBarUI>();
        }

        private void Awake()
        {
            Instance = this;
            Build();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + 0.25f;
            Show(OrderShopping.Current, Time.unscaledTime);
        }

        private static readonly Vector3[] Corners = new Vector3[4];

        /// <summary>Lo que ocupa la franja en píxeles, o vacío si no está a la vista. La guía de la cocina se sube para no taparla.</summary>
        public static Rect VisibleArea()
        {
            if (Instance == null || Instance.panel == null || !Instance.panel.activeInHierarchy) return default;
            ((RectTransform)Instance.panel.transform).GetWorldCorners(Corners);
            // El HUD se dibuja con la cámara: sus esquinas vienen en unidades del mundo, no en píxeles.
            Canvas canvas = Instance.GetComponentInParent<Canvas>();
            Camera view = canvas == null || canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.rootCanvas.worldCamera;
            Vector2 low = RectTransformUtility.WorldToScreenPoint(view, Corners[0]), high = RectTransformUtility.WorldToScreenPoint(view, Corners[2]);
            // Redondeado para que un movimiento de cámara no la haga parecer distinta en cada cuadro.
            return Rect.MinMaxRect(Mathf.Round(low.x), Mathf.Round(low.y), Mathf.Round(high.x), Mathf.Round(high.y));
        }

        /// <summary>Aplica una lista; pública para poder probar la franja sin una partida.</summary>
        public void Show(OrderShopping.Plan next, float now)
        {
            string key = next != null ? next.Signature : string.Empty;
            if (key != signature)
            {
                signature = key;
                since = now;
                if (key.Length == 0) dismissed = null;
                if (panel.activeSelf && key.Length > 0) since = now - StableSeconds; // ya visible: actualizar sin parpadeo
            }
            plan = next;
            bool visible = key.Length > 0 && key != dismissed && now - since >= StableSeconds;
            if (visible) Refresh();
            if (panel.activeSelf != visible) panel.SetActive(visible);
        }

        private void Refresh()
        {
            string dish = null;
            foreach (RecipeSO recipe in plan.blocked)
            {
                dish = recipe.recipeName;
                break;
            }
            bool canBuy = plan.items.Count > 0;
            title.text = !canBuy ? $"Falta un utensilio para preparar {plan.unavailable[0].ingredientName} ({dish})"
                : plan.blocked.Count > 1 ? $"Faltan ingredientes para {plan.blocked.Count} platos" : "Falta para " + dish;
            title.rectTransform.sizeDelta = new Vector2(canBuy ? 330f : 560f, 28f);
            buyText.transform.parent.gameObject.SetActive(canBuy);
            bulkText.transform.parent.gameObject.SetActive(canBuy);
            for (int i = 0; i < MaxIcons; i++)
            {
                bool used = i < plan.items.Count;
                Sprite sprite = used ? plan.items[i].ingredient.icon : null;
                icons[i].sprite = sprite;
                icons[i].enabled = sprite != null;
                amounts[i].text = !used ? string.Empty
                    : i == MaxIcons - 1 && plan.items.Count > MaxIcons ? "+" + (plan.items.Count - MaxIcons + 1)
                    : "x" + plan.items[i].amount;
            }
            buyText.text = "COMPRAR\n" + Price(1);
            bulkText.text = "PARA " + BulkPortions + "\n" + Price(BulkPortions);
        }

        private string Price(int portions)
        {
            long cost = OrderShopping.Cost(plan, portions);
            return cost < 0 ? "-" : ChileanCurrency.Format((int)System.Math.Min(cost, int.MaxValue));
        }

        private void Buy(int portions)
        {
            if (plan == null || plan.items.Count == 0) return;
            bool bought = OrderShopping.TryBuy(plan, portions, out string message);
            if (bought)
            {
                if (Managers.AudioManager.Instance != null) Managers.AudioManager.Instance.PlayCoin();
                message = PurchaseMessage(plan, Phone.PhoneShopService.Instance);
                panel.SetActive(false);
                signature = string.Empty;
            }
            HUDController.NotifyPlayer(message, 3.5f);
        }

        /// <summary>Dice la verdad de cómo llegó la compra: lo congelado pasa antes por el microondas.</summary>
        public static string PurchaseMessage(OrderShopping.Plan plan, Phone.PhoneShopService shop)
        {
            string frozen = string.Empty;
            if (shop != null)
            {
                var delivered = plan.items.ConvertAll(i => shop.GetFrozenDeliveryVariant(i.ingredient) ?? i.ingredient);
                frozen = Phone.PhoneShopService.FrozenNotice(delivered.ConvertAll(i => i.ingredientName), delivered.ConvertAll(i => i.ingredientID));
            }
            return "¡Listo! Los ingredientes ya están en la despensa." + (frozen.Length > 0 ? frozen : " A cocinar.");
        }

        private void Dismiss()
        {
            dismissed = signature;
            panel.SetActive(false);
        }

        private void Build()
        {
            panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)panel.transform;
            rect.SetParent(transform, false);
            Stretch(rect);
            var back = panel.GetComponent<Image>();
            back.sprite = Resources.Load<Sprite>("UI/Panels/ui_parchment_9slice");
            back.type = Image.Type.Sliced;
            back.color = back.sprite != null ? Color.white : UIDesignTheme.ColorParchment;
            back.raycastTarget = false;

            title = Label(rect, "Title", 17, TextAnchor.MiddleLeft, UIDesignTheme.ColorTextDark);
            Place(title.rectTransform, 22f, 54f, 330f, 28f);
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 14;
            title.resizeTextMaxSize = 17;

            for (int i = 0; i < MaxIcons; i++)
            {
                var icon = new GameObject("Icon" + i, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                icon.transform.SetParent(rect, false);
                Place(icon.rectTransform, 22f + i * 56f, 14f, 36f, 36f);
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                icon.enabled = false;
                icons.Add(icon);
                Text amount = Label(rect, "Amount" + i, 14, TextAnchor.LowerLeft, UIDesignTheme.ColorTextDark);
                Place(amount.rectTransform, 56f + i * 56f, 10f, 26f, 24f);
                amount.horizontalOverflow = HorizontalWrapMode.Overflow;
                amounts.Add(amount);
            }

            buyText = Action(rect, "Btn_Comprar", 366f, 126f, "UI/Buttons/ui_button_primary_9slice", () => Buy(1));
            bulkText = Action(rect, "Btn_ComprarVarios", 498f, 100f, "UI/Buttons/ui_button_primary_9slice", () => Buy(BulkPortions));
            Text close = Action(rect, "Btn_Cerrar", 604f, 44f, null, Dismiss);
            close.text = "X";
            close.color = UIDesignTheme.ColorTextLight;
            close.transform.parent.GetComponent<Image>().color = UIDesignTheme.ColorDanger;
            panel.SetActive(false);
        }

        private static Text Action(RectTransform parent, string name, float x, float width, string sprite, UnityEngine.Events.UnityAction action)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            Place(rect, x, 18f, width, 56f);
            var image = go.GetComponent<Image>();
            image.sprite = sprite != null ? Resources.Load<Sprite>(sprite) : null;
            image.type = Image.Type.Sliced;
            if (image.sprite == null) image.color = UIDesignTheme.ColorAccentWarm;
            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            Text label = Label(rect, "Label", 16, TextAnchor.MiddleCenter, UIDesignTheme.TextOn(image.sprite));
            Stretch(label.rectTransform);
            UIFontHelper.SetupButton(button, 1.05f, 0.93f);
            return label;
        }

        private static Text Label(Transform parent, string name, int size, TextAnchor anchor, Color color)
        {
            var text = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            text.transform.SetParent(parent, false);
            UIFontHelper.ApplyCozyStyle(text, size, color, false);
            text.alignment = anchor;
            text.raycastTarget = false;
            return text;
        }

        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
