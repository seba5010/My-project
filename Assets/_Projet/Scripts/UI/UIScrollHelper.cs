using UnityEngine;
using UnityEngine.UI;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Utilidad para garantizar que cualquier contenedor de elementos en UI (Market, Inventario, Misiones, Tienda)
    /// cuente con ScrollRect, Viewport con máscara y ContentSizeFitter activos, permitiendo desplazamiento
    /// fluido tanto con rueda del ratón en PC como con arrastre táctil en móviles.
    /// </summary>
    public static class UIScrollHelper
    {
        public static void EnsureScrollRectSetup(Transform container, bool isGrid = true, int columns = 4)
        {
            if (container == null) return;
            RectTransform containerRT = container as RectTransform;
            if (containerRT == null) return;

            // 1. ContentSizeFitter para que el contenedor crezca con sus hijos
            ContentSizeFitter csf = container.GetComponent<ContentSizeFitter>();
            if (csf == null) csf = container.gameObject.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            // 2. Anclaje superior y pivote superior para expansión natural hacia abajo
            containerRT.anchorMin = new Vector2(0f, 1f);
            containerRT.anchorMax = new Vector2(1f, 1f);
            containerRT.pivot = new Vector2(0.5f, 1f);

            // 3. Configuración de alineación del Grid si aplica
            if (isGrid)
            {
                var glg = container.GetComponent<GridLayoutGroup>();
                if (glg != null)
                {
                    glg.childAlignment = TextAnchor.UpperCenter;
                    if (columns > 0)
                    {
                        glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                        glg.constraintCount = columns;
                    }
                }
            }

            // 4. Resolver o inyectar ScrollRect en el padre / viewport
            ScrollRect sr = container.GetComponentInParent<ScrollRect>();
            if (sr == null)
            {
                Transform parent = container.parent;
                if (parent != null)
                {
                    sr = parent.gameObject.GetComponent<ScrollRect>();
                    if (sr == null) sr = parent.gameObject.AddComponent<ScrollRect>();
                    sr.horizontal = false;
                    sr.vertical = true;
                    sr.movementType = ScrollRect.MovementType.Clamped;
                    sr.scrollSensitivity = 35f;
                    sr.content = containerRT;

                    if (parent.GetComponent<RectMask2D>() == null && parent.GetComponent<Mask>() == null)
                    {
                        parent.gameObject.AddComponent<RectMask2D>();
                    }

                    Image pImg = parent.GetComponent<Image>();
                    if (pImg == null)
                    {
                        pImg = parent.gameObject.AddComponent<Image>();
                        pImg.color = new Color(0f, 0f, 0f, 0.001f);
                    }
                    pImg.raycastTarget = true;
                    sr.viewport = parent as RectTransform;
                }
            }
            else
            {
                sr.horizontal = false;
                sr.vertical = true;
                sr.movementType = ScrollRect.MovementType.Clamped;
                sr.scrollSensitivity = 35f;
                sr.content = containerRT;

                if (sr.viewport != null)
                {
                    Image vpImg = sr.viewport.GetComponent<Image>();
                    if (vpImg == null)
                    {
                        vpImg = sr.viewport.gameObject.AddComponent<Image>();
                        vpImg.color = new Color(0f, 0f, 0f, 0.001f);
                    }
                    vpImg.raycastTarget = true;
                    if (sr.viewport.GetComponent<RectMask2D>() == null && sr.viewport.GetComponent<Mask>() == null)
                    {
                        sr.viewport.gameObject.AddComponent<RectMask2D>();
                    }
                }
            }
        }
    }
}
