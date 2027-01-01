using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Gráfico vectorial uGUI por lotes para renderizar segmentos de calles OSM
    /// (city_map.json) en tiempo real dentro de la app Mapa del smartphone.
    /// </summary>
    public class VicunaRoadVectorGraphic : MaskableGraphic
    {
        public struct RoadSegmentLine
        {
            public Vector2 aNorm;
            public Vector2 bNorm;
            public float widthPx;
            public Color32 lineColor;
        }

        private readonly List<RoadSegmentLine> _segments = new List<RoadSegmentLine>(512);
        private readonly List<RoadSegmentLine> _routeSegments = new List<RoadSegmentLine>(64);
        private float _zoom = 1f;
        private Vector2 _panNorm = new Vector2(0.5f, 0.5f);
        private bool _drawBorders = true;

        public bool DrawBorders
        {
            get => _drawBorders;
            set
            {
                if (_drawBorders == value) return;
                _drawBorders = value;
                SetVerticesDirty();
            }
        }

        public void SetSegments(List<RoadSegmentLine> segments)
        {
            _segments.Clear();
            if (segments != null)
            {
                _segments.AddRange(segments);
            }
            SetVerticesDirty();
        }

        public void SetRouteSegments(List<RoadSegmentLine> routeSegments)
        {
            _routeSegments.Clear();
            if (routeSegments != null)
            {
                _routeSegments.AddRange(routeSegments);
            }
            SetVerticesDirty();
        }

        public void SetViewportTransform(Vector2 panNorm, float zoom)
        {
            _panNorm = panNorm;
            _zoom = Mathf.Max(0.5f, zoom);
            SetVerticesDirty();
        }

        public Vector2 MapNormToLocalPoint(Vector2 norm)
        {
            Rect r = GetPixelAdjustedRect();
            RectInt centro = URBAN.CiudadSecciones.LimitesCentro;
            Vector2 rel = PhoneUIController.MapNormToAnchor(norm, _panNorm, _zoom,
                r.width, r.height, centro.width, centro.height);
            return new Vector2(r.x + rel.x * r.width, r.y + rel.y * r.height);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_segments.Count == 0 && _routeSegments.Count == 0) return;

            Rect rect = GetPixelAdjustedRect();
            int vertBase = 0;

            AddSegmentList(vh, rect, _segments, ref vertBase, true);
            AddSegmentList(vh, rect, _routeSegments, ref vertBase, true);
        }

        private void AddSegmentList(VertexHelper vh, Rect rect, List<RoadSegmentLine> list, ref int vertBase, bool withBorder)
        {
            for (int i = 0; i < list.Count; i++)
            {
                RoadSegmentLine seg = list[i];
                Vector2 p0 = MapNormToLocalPoint(seg.aNorm);
                Vector2 p1 = MapNormToLocalPoint(seg.bNorm);

                // Descartar segmentos totalmente fuera del area visible
                if ((p0.x < rect.xMin && p1.x < rect.xMin) || (p0.x > rect.xMax && p1.x > rect.xMax) ||
                    (p0.y < rect.yMin && p1.y < rect.yMin) || (p0.y > rect.yMax && p1.y > rect.yMax))
                {
                    continue;
                }

                Vector2 dir = p1 - p0;
                float len = dir.magnitude;
                if (len < 0.01f) continue;

                Vector2 dirN = dir / len;

                if (_drawBorders && withBorder)
                {
                    float borderExtra = Mathf.Clamp(seg.widthPx * 0.45f, 1.2f, 2.4f);
                    Vector2 perpB = new Vector2(-dirN.y, dirN.x) * ((seg.widthPx + borderExtra) * 0.5f);
                    Color32 border = Darken(seg.lineColor, 0.45f);
                    border.a = (byte)Mathf.Clamp(seg.lineColor.a + 10, 0, 255);
                    AddQuad(vh, p0, p1, perpB, border, ref vertBase);
                }

                Vector2 perp = new Vector2(-dirN.y, dirN.x) * (seg.widthPx * 0.5f);
                Color32 c = seg.lineColor;
                AddQuad(vh, p0, p1, perp, c, ref vertBase);
            }
        }

        private static void AddQuad(VertexHelper vh, Vector2 p0, Vector2 p1, Vector2 perp, Color32 c, ref int vertBase)
        {
            vh.AddVert(p0 - perp, c, Vector2.zero);
            vh.AddVert(p0 + perp, c, Vector2.zero);
            vh.AddVert(p1 + perp, c, Vector2.zero);
            vh.AddVert(p1 - perp, c, Vector2.zero);

            vh.AddTriangle(vertBase, vertBase + 1, vertBase + 2);
            vh.AddTriangle(vertBase, vertBase + 2, vertBase + 3);
            vertBase += 4;
        }

        private static Color32 Darken(Color32 c, float factor)
        {
            return new Color32(
                (byte)Mathf.Clamp(Mathf.RoundToInt(c.r * factor), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(c.g * factor), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(c.b * factor), 0, 255),
                c.a);
        }
    }
}
