using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Tooltip ligero para las tarjetas bloqueadas del recetario. Se muestra al
    /// pasar el cursor y también al tocar la tarjeta en móvil, sin bloquear el
    /// scroll horizontal del recetario ni el botón que selecciona la receta.
    /// </summary>
    public sealed class RecipeLockTooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        private GameObject bubble;
        private Text label;
        private float hideAt;

        public void Configure(string message)
        {
            EnsureBuilt();
            if (label != null) label.text = message;
            ResizeBubbleToFitText();
        }

        private void Awake()
        {
            EnsureBuilt();
        }

        private void Update()
        {
            if (bubble != null && bubble.activeSelf && hideAt > 0f && Time.unscaledTime >= hideAt)
                Hide();
        }

        private void OnDisable()
        {
            Hide();
        }

        public void OnPointerEnter(PointerEventData eventData) => Show();
        public void OnPointerExit(PointerEventData eventData) => Hide();

        public void OnPointerClick(PointerEventData eventData)
        {
            Show();
            hideAt = Time.unscaledTime + 2.5f;
        }

        private void Show()
        {
            EnsureBuilt();
            if (bubble == null) return;
            ResizeBubbleToFitText();
            hideAt = 0f;
            bubble.SetActive(true);
            bubble.transform.SetAsLastSibling();
        }

        /// <summary>
        /// Ajusta el alto de la burbuja al texto real (preferredHeight) para que
        /// VDC_TextScale no recorte el mensaje dentro del tamaño fijo de 76 px.
        /// </summary>
        private void ResizeBubbleToFitText()
        {
            if (bubble == null || label == null) return;
            RectTransform bubbleRect = bubble.GetComponent<RectTransform>();
            if (bubbleRect == null) return;
            float neededHeight = Mathf.Max(76f, label.preferredHeight + 12f);
            bubbleRect.sizeDelta = new Vector2(210f, neededHeight);
        }

        private void Hide()
        {
            hideAt = 0f;
            if (bubble != null) bubble.SetActive(false);
        }

        private void EnsureBuilt()
        {
            if (bubble != null) return;

            bubble = new GameObject("TooltipBubble", typeof(RectTransform), typeof(Image));
            bubble.transform.SetParent(transform, false);
            RectTransform rect = bubble.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(210f, 76f);
            rect.anchoredPosition = new Vector2(0f, -7f);

            Image background = bubble.GetComponent<Image>();
            Sprite panelSprite = Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice")
                ?? Resources.Load<Sprite>("UI/Panels/ui_parchment_9slice");
            if (panelSprite != null)
            {
                background.sprite = panelSprite;
                background.type = Image.Type.Sliced;
            }
            background.color = new Color(0.055f, 0.075f, 0.065f, 0.97f);
            background.raycastTarget = false;
            Outline outline = bubble.AddComponent<Outline>();
            outline.effectColor = new Color(0.92f, 0.70f, 0.31f, 0.95f);
            outline.effectDistance = new Vector2(1.2f, -1.2f);
            outline.useGraphicAlpha = false;

            GameObject textObject = new GameObject("TooltipText", typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(bubble.transform, false);
            RectTransform textRect = textObject.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(9f, 6f);
            textRect.offsetMax = new Vector2(-9f, -6f);
            label = textObject.GetComponent<Text>();
            label.font = UIFontHelper.GetCozyFont();
            label.fontSize = UIFontHelper.ScaleFontSize(14, 14);
            UIFontHelper.RegisterScaledText(label, 14, 14);
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = new Color(1f, 0.93f, 0.75f, 1f);
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.text = "Receta bloqueada";
            bubble.SetActive(false);
        }
    }
}
