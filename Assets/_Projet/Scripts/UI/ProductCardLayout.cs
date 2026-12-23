using UnityEngine;
using UnityEngine.UI;

namespace VillaDelChef.UI
{
    internal static class ProductCardLayout
    {
        // GridLayoutGroup sobrescribe el tamaño de las tarjetas al reconstruir el layout.
        private const float CardWidth = 280f;
        internal static readonly Vector2 InventorySize = new Vector2(CardWidth, 184f);
        internal static readonly Vector2 MarketSize = new Vector2(CardWidth, 200f);
        internal static readonly Vector2 BuildSize = new Vector2(CardWidth, 130f);
        internal static readonly Color Ink = new Color(0.20f, 0.12f, 0.08f);

        internal static void ConfigureGrid(Transform container, Vector2 cellSize)
        {
            if (!(container is RectTransform content)) return;
            UIScrollHelper.EnsureScrollRectSetup(content, isGrid: true, columns: 0);
            var grid = content.GetComponent<GridLayoutGroup>();
            if (grid == null) grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = cellSize;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.constraint = GridLayoutGroup.Constraint.Flexible;
            grid.childAlignment = TextAnchor.UpperCenter;
            content.sizeDelta = new Vector2(0f, content.sizeDelta.y);
            content.anchoredPosition = new Vector2(0f, content.anchoredPosition.y);

            var scroll = content.GetComponentInParent<ScrollRect>(true);
            if (scroll == null) return;
            if (scroll.viewport == null) scroll.viewport = content.parent as RectTransform;
            if (scroll.viewport != null && !scroll.viewport.TryGetComponent<RectMask2D>(out _))
                scroll.viewport.gameObject.AddComponent<RectMask2D>();
        }

        internal static void ConfigureName(Text label, float centerY)
        {
            // Banda clara independiente del fondo de estado y de los botones de la tarjeta.
            var band = new GameObject("NameBand", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            band.transform.SetParent(label.transform.parent, false);
            band.transform.SetSiblingIndex(label.transform.GetSiblingIndex());
            band.color = new Color(1f, 0.93f, 0.79f);
            band.raycastTarget = false;
            band.rectTransform.sizeDelta = new Vector2(CardWidth - 8f, 48f);
            band.rectTransform.anchoredPosition = new Vector2(0f, centerY);

            label.rectTransform.sizeDelta = new Vector2(CardWidth - 20f, 48f);
            label.rectTransform.anchoredPosition = band.rectTransform.anchoredPosition;
            label.color = Ink;
            UIFontHelper.ApplyShadow(label, new Color(1f, 0.96f, 0.88f, 0.65f), new Vector2(1f, -1f));
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            // R6: rango de Best Fit siempre válido (min <= max) y sin bajar del piso legible de 14 pt (R28).
            label.resizeTextMinSize = 14;
            label.resizeTextMaxSize = Mathf.Max(14, label.fontSize);
            label.resizeTextForBestFit = true;
            label.raycastTarget = false;
        }
    }
}
