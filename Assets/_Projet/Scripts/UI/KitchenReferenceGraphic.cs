using UnityEngine;
using UnityEngine.UI;

namespace VillaDelChef.UI
{
    public enum KitchenGlyph { Rounded, Disc, Ring, Arrow, Star, Spatula, Check }

    // UI-only vector skin. No generated textures or existing food/character assets are overwritten.
    [RequireComponent(typeof(CanvasRenderer))]
    public class KitchenReferenceGraphic : MaskableGraphic
    {
        public KitchenGlyph glyph;
        public Color lowerColor = Color.white;
        public float radius = 16f;
        public float thickness = 6f;
        public float ringFill = 1f;

        public override Texture mainTexture => s_WhiteTexture;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = GetPixelAdjustedRect();
            if (rect.width <= 0.001f || rect.height <= 0.001f) return;
            float cx = rect.center.x, cy = rect.center.y;

            if (glyph == KitchenGlyph.Ring)
            {
                const int segments = 64;
                float outer = Mathf.Min(rect.width, rect.height) * 0.5f;
                float inner = Mathf.Max(0, outer - thickness);
                for (int i = 0; i <= segments; i++)
                {
                    float a = Mathf.PI * 0.5f - i / (float)segments * Mathf.PI * 2 * Mathf.Clamp01(ringFill);
                    Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    Vertex(vh, new Vector2(cx, cy) + d * outer, rect);
                    Vertex(vh, new Vector2(cx, cy) + d * inner, rect);
                    if (i > 0)
                    {
                        int n = i * 2;
                        vh.AddTriangle(n - 2, n, n - 1);
                        vh.AddTriangle(n, n + 1, n - 1);
                    }
                }
                return;
            }

            if (glyph == KitchenGlyph.Arrow)
            {
                float x0 = rect.xMin, x1 = rect.xMin + 0.63f * rect.width, x2 = rect.xMax;
                float yBot = rect.yMin + 0.33f * rect.height, yTop = rect.yMin + 0.67f * rect.height;
                float yMid = rect.center.y;

                int v0 = vh.currentVertCount;
                Vertex(vh, new Vector2(x0, yBot), rect);
                Vertex(vh, new Vector2(x1, yBot), rect);
                Vertex(vh, new Vector2(x1, yTop), rect);
                Vertex(vh, new Vector2(x0, yTop), rect);
                vh.AddTriangle(v0, v0 + 1, v0 + 2);
                vh.AddTriangle(v0, v0 + 2, v0 + 3);

                int v4 = vh.currentVertCount;
                Vertex(vh, new Vector2(x1, rect.yMin), rect);
                Vertex(vh, new Vector2(x2, yMid), rect);
                Vertex(vh, new Vector2(x1, rect.yMax), rect);
                vh.AddTriangle(v4, v4 + 1, v4 + 2);
                return;
            }

            if (glyph == KitchenGlyph.Check)
            {
                float x0 = rect.xMin, x1 = rect.xMin + 0.38f * rect.width, x2 = rect.xMax;
                float y0 = rect.yMin + 0.45f * rect.height, y1 = rect.yMin, y2 = rect.yMax;
                float th = Mathf.Min(rect.width, rect.height) * 0.18f;

                int v = vh.currentVertCount;
                Vertex(vh, new Vector2(x0, y0), rect);
                Vertex(vh, new Vector2(x1, y1), rect);
                Vertex(vh, new Vector2(x1, y1 + th), rect);
                Vertex(vh, new Vector2(x0, y0 + th), rect);
                vh.AddTriangle(v, v + 1, v + 2);
                vh.AddTriangle(v, v + 2, v + 3);

                int v2 = vh.currentVertCount;
                Vertex(vh, new Vector2(x1, y1), rect);
                Vertex(vh, new Vector2(x2, y2), rect);
                Vertex(vh, new Vector2(x2 - th * 0.7f, y2), rect);
                Vertex(vh, new Vector2(x1 - th * 0.7f, y1 + th), rect);
                vh.AddTriangle(v2, v2 + 1, v2 + 2);
                vh.AddTriangle(v2, v2 + 2, v2 + 3);
                return;
            }

            if (glyph == KitchenGlyph.Spatula)
            {
                float x0 = rect.xMin + 0.39f * rect.width, x1 = rect.xMin + 0.61f * rect.width;
                float y0 = rect.yMin, y1 = rect.yMin + 0.55f * rect.height;
                float bx0 = rect.xMin + 0.14f * rect.width, bx1 = rect.xMin + 0.86f * rect.width;
                float y2 = rect.yMax;

                int v = vh.currentVertCount;
                Vertex(vh, new Vector2(x0, y0), rect);
                Vertex(vh, new Vector2(x1, y0), rect);
                Vertex(vh, new Vector2(x1, y1), rect);
                Vertex(vh, new Vector2(x0, y1), rect);
                vh.AddTriangle(v, v + 1, v + 2);
                vh.AddTriangle(v, v + 2, v + 3);

                int v2 = vh.currentVertCount;
                Vertex(vh, new Vector2(bx0, y1), rect);
                Vertex(vh, new Vector2(bx1, y1), rect);
                Vertex(vh, new Vector2(bx1, y2), rect);
                Vertex(vh, new Vector2(bx0, y2), rect);
                vh.AddTriangle(v2, v2 + 1, v2 + 2);
                vh.AddTriangle(v2, v2 + 2, v2 + 3);
                return;
            }

            var points = new System.Collections.Generic.List<Vector2>();
            if (glyph == KitchenGlyph.Disc)
            {
                for (int i = 0; i < 48; i++)
                {
                    float a = i * Mathf.PI * 2f / 48f;
                    points.Add(new Vector2(cx + Mathf.Cos(a) * rect.width * 0.5f, cy + Mathf.Sin(a) * rect.height * 0.5f));
                }
            }
            else if (glyph == KitchenGlyph.Star)
            {
                for (int i = 0; i < 10; i++)
                {
                    float a = Mathf.PI * 0.5f + i * Mathf.PI / 5f;
                    float rad = (i % 2 == 0) ? 0.5f : 0.23f;
                    points.Add(new Vector2(cx + Mathf.Cos(a) * rect.width * rad, cy + Mathf.Sin(a) * rect.height * rad));
                }
            }
            else // Rounded Rectangle
            {
                float corner = Mathf.Min(radius, Mathf.Min(rect.width, rect.height) * 0.5f);
                Vector2[] centers = {
                    new Vector2(rect.xMax - corner, rect.yMax - corner),
                    new Vector2(rect.xMin + corner, rect.yMax - corner),
                    new Vector2(rect.xMin + corner, rect.yMin + corner),
                    new Vector2(rect.xMax - corner, rect.yMin + corner)
                };
                for (int k = 0; k < 4; k++)
                {
                    for (int i = 0; i <= 6; i++)
                    {
                        float a = (k * 90f + i * 90f / 6f) * Mathf.Deg2Rad;
                        points.Add(centers[k] + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * corner);
                    }
                }
            }

            if (points.Count < 3) return;

            // Center fan for Disc, Star, and Rounded Rectangle
            Vertex(vh, new Vector2(cx, cy), rect); // vertex 0
            for (int i = 0; i < points.Count; i++)
            {
                Vertex(vh, points[i], rect); // vertices 1 .. N
            }
            for (int i = 0; i < points.Count; i++)
            {
                int next = (i + 1) % points.Count;
                vh.AddTriangle(0, 1 + i, 1 + next);
            }
        }

        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
        private static bool Inside(Vector2 p, Vector2 a, Vector2 b, Vector2 c) => Cross(b - a, p - a) >= -0.0001f && Cross(c - b, p - b) >= -0.0001f && Cross(a - c, p - c) >= -0.0001f;
        private static void AddNormalized(System.Collections.Generic.List<Vector2> points, Rect r, Vector2[] vertices)
        {
            foreach (var p in vertices) points.Add(new Vector2(r.xMin + p.x * r.width, r.yMin + p.y * r.height));
        }
        private void Vertex(VertexHelper vh, Vector2 p, Rect r)
        {
            var v = UIVertex.simpleVert;
            v.position = p;
            v.uv0 = new Vector2(0.5f, 0.5f);
            float t = (r.height > 0.001f) ? Mathf.InverseLerp(r.yMin, r.yMax, p.y) : 0.5f;
            v.color = Color.Lerp(lowerColor, color, t);
            vh.AddVert(v);
        }
    }
}
