using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VillaDelChef.Economy;
using VillaDelChef.Save;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Dibuja una boleta ya rellenada: a mano (efectivo) o digital (tarjeta del Banco Patito).
    /// Se usa igual en el aviso de pantalla y en el teléfono.
    /// </summary>
    public sealed class ReceiptPaperUI : MonoBehaviour, IPointerClickHandler
    {
        public const float Width = 420f;
        public const float Height = 528f;
        public const int MaxLines = 3;
        private const float PopupScale = 0.62f;
        // En el celular el borde izquierdo es del botón de milagros: la boleta se corre a su lado.
        private const float LeftMargin = 14f, MobileLeftMargin = 196f;
        private const float PopupSeconds = 4f;
        private const float SlideSeconds = 0.25f;

        private static readonly Color Green = new Color(0.17f, 0.41f, 0.30f);
        private static readonly Color Ink = new Color(0.11f, 0.19f, 0.51f);
        private static readonly Color Red = new Color(0.75f, 0.17f, 0.15f);
        private static readonly Color Grey = new Color(0.35f, 0.41f, 0.48f);
        private static readonly Color Dark = new Color(0.13f, 0.16f, 0.21f);

        private static Font handFont;
        private static ReceiptPaperUI popup;
        private float age;
        private float writeSeconds;
        private float nextTick;
        private readonly List<(Text text, string value)> written = new List<(Text, string)>();
        private const string StampName = "Sello";
        private RectTransform stamp;

        /// <summary>Crea el papel con sus datos. El ancla queda en el centro del padre.</summary>
        public static RectTransform Build(Transform parent, ReceiptSaveEntry receipt, bool draft = false)
        {
            var go = new GameObject("Boleta", typeof(RectTransform), typeof(Image));
            var paper = (RectTransform)go.transform;
            paper.SetParent(parent, false);
            paper.sizeDelta = new Vector2(Width, Height);
            var image = go.GetComponent<Image>();
            image.sprite = Resources.Load<Sprite>(receipt.card ? "UI/Receipts/boleta_digital" : "UI/Receipts/boleta_manual");
            if (image.sprite == null) image.color = new Color(1f, 0.98f, 0.92f);
            if (receipt.card) FillDigital(paper, receipt, draft);
            else FillHandwritten(paper, receipt, draft);
            if (!draft && !receipt.card) AddStamp(paper); // en la digital taparía el código de barras
            return paper;
        }

        /// <summary>Muestra la boleta un momento a la izquierda; se cierra sola o al tocarla.</summary>
        public static void ShowPopup(Transform canvas, ReceiptSaveEntry receipt)
        {
            bool alreadyVisible = popup != null;
            ReceiptPaperUI shown = Open(canvas, receipt, false);
            if (alreadyVisible) shown.age = SlideSeconds; // reemplaza al papel que se estaba escribiendo, sin volver a entrar
            shown.stamp = shown.transform.Find(StampName) as RectTransform; // en el aviso cae de golpe
            shown.Place();
        }

        /// <summary>La boleta entra y se escribe letra por letra; el total queda en blanco hasta el pago.</summary>
        public static void ShowWriting(Transform canvas, ReceiptSaveEntry draft, float seconds)
        {
            ReceiptPaperUI shown = Open(canvas, draft, true);
            shown.writeSeconds = Mathf.Max(0.1f, seconds);
            foreach (Text text in shown.GetComponentsInChildren<Text>(true))
                if (text.name == "Escrito") shown.written.Add((text, text.text));
            shown.Write();
        }

        private static ReceiptPaperUI Open(Transform canvas, ReceiptSaveEntry receipt, bool draft)
        {
            if (popup != null) Destroy(popup.gameObject);
            RectTransform paper = Build(canvas, receipt, draft);
            paper.SetAsFirstSibling(); // los menús abiertos quedan siempre encima
            paper.anchorMin = paper.anchorMax = paper.pivot = new Vector2(0f, 0.5f);
            paper.localScale = Vector3.one * PopupScale;
            popup = paper.gameObject.AddComponent<ReceiptPaperUI>();
            popup.Place();
            return popup;
        }

        /// <summary>Sello PAGADO: solo existe en la boleta ya cobrada.</summary>
        private static void AddStamp(RectTransform paper)
        {
            Sprite sprite = Resources.Load<Sprite>("UI/Receipts/sello_pagado");
            if (sprite == null) return;
            var image = new GameObject(StampName, typeof(RectTransform)).AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            RectTransform rect = image.rectTransform;
            rect.SetParent(paper, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(180f, 92f);
            rect.anchoredPosition = new Vector2(134f, -446f);
        }

        /// <summary>Descubre el texto sin moverlo: lo que falta ya ocupa su lugar, transparente.</summary>
        private void Write()
        {
            int total = 0;
            foreach (var item in written) total += item.value.Length;
            int shown = Mathf.CeilToInt(total * Mathf.Clamp01((age - SlideSeconds) / Mathf.Max(0.1f, writeSeconds - SlideSeconds - 0.2f)));
            foreach (var (text, value) in written)
            {
                int visible = Mathf.Clamp(shown, 0, value.Length);
                shown -= visible;
                text.text = visible == value.Length ? value : $"{value.Substring(0, visible)}<color=#00000000>{value.Substring(visible)}</color>";
            }
            if (age < nextTick || shown > 0) return;
            nextTick = age + 0.28f;
            if (Managers.AudioManager.Instance != null) Managers.AudioManager.Instance.PlayTouchPop(0.14f, Random.Range(1.5f, 1.9f));
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (writeSeconds <= 0f) age = Mathf.Max(age, PopupSeconds - SlideSeconds);
        }

        private void Update()
        {
            // Escribir va con el reloj del juego, igual que el cliente; el aviso ya pagado no se detiene en pausa.
            age += writeSeconds > 0f ? Time.deltaTime : Time.unscaledDeltaTime;
            if (writeSeconds > 0f)
            {
                Write();
                if (age > writeSeconds + 1f) Destroy(gameObject); // el pago la reemplaza antes; esto es solo si se canceló
                else Place();
                return;
            }
            if (stamp != null)
                stamp.localScale = Vector3.one * Mathf.Lerp(2.4f, 1f, Mathf.Clamp01((age - SlideSeconds) / 0.16f));
            if (age >= PopupSeconds) Destroy(gameObject);
            else Place();
        }

        private void Place()
        {
            float visible = Mathf.Clamp01((writeSeconds > 0f ? age : Mathf.Min(age, PopupSeconds - age)) / SlideSeconds);
            ((RectTransform)transform).anchoredPosition =
                new Vector2(Mathf.Lerp(-Width * PopupScale - 20f, MobileTouchControlsUI.IsMobilePlatform() ? MobileLeftMargin : LeftMargin,
                    Mathf.SmoothStep(0f, 1f, visible)), 0f);
        }

        /// <summary>Rectángulo en píxeles de pantalla de la boleta visible, para no tapar textos flotantes.</summary>
        public static bool TryGetActiveScreenRect(out Rect screenRect)
        {
            if (popup == null || !popup.gameObject.activeInHierarchy)
            {
                screenRect = default;
                return false;
            }
            var rt = popup.transform as RectTransform;
            if (rt == null)
            {
                screenRect = default;
                return false;
            }
            Canvas canvas = popup.GetComponentInParent<Canvas>();
            Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            Vector3[] corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 max = new Vector2(float.MinValue, float.MinValue);
            for (int i = 0; i < 4; i++)
            {
                Vector2 pt = cam != null ? RectTransformUtility.WorldToScreenPoint(cam, corners[i]) : (Vector2)corners[i];
                min = Vector2.Min(min, pt);
                max = Vector2.Max(max, pt);
            }
            screenRect = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            return screenRect.width > 0f && screenRect.height > 0f;
        }

        /// <summary>Renglones que caben en el papel; si hay más platos distintos, el último los resume.</summary>
        public static List<(string dish, int amount)> VisibleLines(ReceiptSaveEntry r)
        {
            var visible = new List<(string, int)>();
            int hiddenDishes = 0, hiddenAmount = 0;
            for (int i = 0; i < r.lines.Count; i++)
            {
                ReceiptLineSaveEntry line = r.lines[i];
                if (i < MaxLines - 1 || r.lines.Count == MaxLines)
                {
                    visible.Add((line.quantity > 1 ? $"{line.quantity} x {line.dish}" : line.dish, line.amount));
                    continue;
                }
                hiddenDishes += line.quantity;
                hiddenAmount = RestaurantPayments.SafeAdd(hiddenAmount, line.amount);
            }
            if (hiddenDishes > 0) visible.Add(($"y {hiddenDishes} platos más", hiddenAmount));
            return visible;
        }

        private static void FillHandwritten(RectTransform paper, ReceiptSaveEntry r, bool draft)
        {
            Print(paper, "VILLA DEL CHEF", 44, 78, 204, 34, 24, Green, TextAnchor.MiddleLeft, true);
            Print(paper, "Boleta de venta", 44, 108, 204, 24, 17, Green);
            Print(paper, $"N° {r.number:0000}", 252, 88, 110, 44, 24, Red, TextAnchor.MiddleCenter, true);
            Print(paper, "Cliente", 46, 150, 70, 34, 17, Green);
            Write(paper, r.customer, 122, 142, 238, 44, 36, TextAnchor.MiddleLeft);
            List<(string dish, int amount)> lines = VisibleLines(r);
            for (int i = 0; i < lines.Count; i++)
            {
                Write(paper, lines[i].dish, 48, 185 + i * 34, 220, 36, 30, TextAnchor.MiddleLeft);
                Write(paper, ChileanCurrency.Format(lines[i].amount), 272, 185 + i * 34, 88, 36, 30, TextAnchor.MiddleRight);
            }
            Print(paper, "Propina", 46, 290, 90, 32, 17, Green);
            if (!draft) Write(paper, ChileanCurrency.Format(r.tip), 240, 287, 120, 36, 30, TextAnchor.MiddleRight);
            Print(paper, $"Día {r.day}", 46, 362, 96, 34, 18, Green);
            Print(paper, "TOTAL", 160, 361, 76, 38, 20, Green, TextAnchor.MiddleLeft, true);
            if (!draft) Write(paper, ChileanCurrency.Format(r.total), 230, 352, 120, 56, 42, TextAnchor.MiddleRight);
        }

        private static void FillDigital(RectTransform paper, ReceiptSaveEntry r, bool draft)
        {
            string tipoTarjeta = RestaurantPayments.TipoDeTarjeta(r);
            Print(paper, RestaurantPayments.BankName.ToUpperInvariant(), 126, 52, 246, 40, 28, new Color(1f, 0.89f, 0.55f), TextAnchor.MiddleLeft, true);
            Print(paper, draft ? $"Boleta digital · {tipoTarjeta}" : $"Boleta digital · {tipoTarjeta} · PAGADA", 126, 88, 246, 28, 17, new Color(0.90f, 0.94f, 0.98f));
            Print(paper, $"N° {r.number:0000}", 44, 140, 160, 30, 18, Dark);
            Print(paper, $"Día {r.day}", 216, 140, 160, 30, 18, Dark, TextAnchor.MiddleRight);
            Row(paper, 180, "Cliente", r.customer, Grey);
            List<(string dish, int amount)> lines = VisibleLines(r);
            for (int i = 0; i < lines.Count; i++)
                Row(paper, 209 + i * 28, lines[i].dish, ChileanCurrency.Format(lines[i].amount), Dark);
            Row(paper, 293, "Propina", draft ? "" : ChileanCurrency.Format(r.tip), Grey);
            // El total es lo que paga el cliente; la comisión se descuenta del depósito, no de la boleta.
            Row(paper, 321, "Depósito (-2% comisión)", draft ? "" : ChileanCurrency.Format(r.total - r.fee), Grey);
            Print(paper, "TOTAL", 56, 368, 110, 42, 22, new Color(0.16f, 0.43f, 0.26f), TextAnchor.MiddleLeft, true);
            Print(paper, draft ? "" : ChileanCurrency.Format(r.total), 160, 368, 204, 42, 30, new Color(0.09f, 0.35f, 0.20f), TextAnchor.MiddleRight, true);
        }

        /// <summary>El nombre del cliente es largo a la derecha; el del plato, a la izquierda.</summary>
        private static void Row(RectTransform paper, float y, string label, string value, Color labelColor)
        {
            bool wideValue = label == "Cliente";
            Print(paper, label, 44, y, wideValue ? 80 : 236, 28, 17, labelColor).name = "Escrito";
            Print(paper, value, wideValue ? 126 : 282, y, wideValue ? 250 : 94, 28, 18, Dark, TextAnchor.MiddleRight).name = "Escrito";
        }

        private static Text Print(RectTransform paper, string value, float x, float y, float w, float h, int size,
            Color color, TextAnchor align = TextAnchor.MiddleLeft, bool cozy = false) =>
            AddText(paper, value, x, y, w, h, size, color, align, cozy ? UIFontHelper.GetCozyFont() : UIFontHelper.GetModernFont());

        private static void Write(RectTransform paper, string value, float x, float y, float w, float h, int size, TextAnchor align)
        {
            if (handFont == null) handFont = Resources.Load<Font>("Fonts/Caveat-Bold");
            AddText(paper, value, x, y, w, h, size, Ink, align, handFont != null ? handFont : UIFontHelper.GetCozyFont()).name = "Escrito";
        }

        private static Text AddText(RectTransform paper, string value, float x, float y, float w, float h, int size,
            Color color, TextAnchor align, Font font)
        {
            var text = new GameObject("Dato", typeof(RectTransform)).AddComponent<Text>();
            RectTransform rect = text.rectTransform;
            rect.SetParent(paper, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
            text.font = font;
            text.text = value ?? string.Empty;
            text.color = color;
            text.alignment = align;
            text.raycastTarget = false;
            // Nombres y platos largos se achican para caber en el renglón, nunca se cortan.
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 12;
            text.resizeTextMaxSize = size;
            text.fontSize = size;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            // Con Overflow el ajuste automático no achica: el nombre saltaba al renglón de abajo.
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }
    }
}
