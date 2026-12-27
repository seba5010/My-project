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
            Vector2 rel = (norm - _panNorm) * _zoom + new Vector2(0.5f, 0.5f);
            return new Vector2(r.x + rel.x * r.width, r.y + rel.y * r.height);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_segments.Count == 0 && _routeSegments.Count == 0) return;

            Rect rect = GetPixelAdjustedRect();
            int vertBase = 0;

            AddSegmentList(vh, rect, _segments, ref vertBase);
            AddSegmentList(vh, rect, _routeSegments, ref vertBase);
        }

        private void AddSegmentList(VertexHelper vh, Rect rect, List<RoadSegmentLine> list, ref int vertBase)
        {
            for (int i = 0; i < list.Count; i++)
            {
                RoadSegmentLine seg = list[i];
                Vector2 p0 = MapNormToLocalPoint(seg.aNorm);
                Vector2 p1 = MapNormToLocalPoint(seg.bNorm);

                // Descartar segmentos totalmente fuera del área visible
                if ((p0.x < rect.xMin && p1.x < rect.xMin) || (p0.x > rect.xMax && p1.x > rect.xMax) ||
                    (p0.y < rect.yMin && p1.y < rect.yMin) || (p0.y > rect.yMax && p1.y > rect.yMax))
                {
                    continue;
                }

                Vector2 dir = p1 - p0;
                float len = dir.magnitude;
                if (len < 0.01f) continue;

                Vector2 perp = new Vector2(-dir.y / len, dir.x / len) * (seg.widthPx * 0.5f);
                Color32 c = seg.lineColor;

                vh.AddVert(p0 - perp, c, Vector2.zero);
                vh.AddVert(p0 + perp, c, Vector2.zero);
                vh.AddVert(p1 + perp, c, Vector2.zero);
                vh.AddVert(p1 - perp, c, Vector2.zero);

                vh.AddTriangle(vertBase, vertBase + 1, vertBase + 2);
                vh.AddTriangle(vertBase, vertBase + 2, vertBase + 3);
                vertBase += 4;
            }
        }
    }
}
