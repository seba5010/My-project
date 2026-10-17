using UnityEngine;
using UnityEngine.UI;

namespace VillaDelChef.UI
{
    public enum KitchenGlyph { Rounded, Disc, Ring, Arrow, Star, Spatula, Check, Whisk, Jug, Gear, RollingPin, Drop, Snowflake, Cup }

    // UI-only vector skin. No generated textures or existing food/character assets are overwritten.
    public class KitchenReferenceGraphic : MaskableGraphic
    {
        public KitchenGlyph glyph;
        public Color lowerColor = Color.white;
        public float radius = 16f;
        public float thickness = 6f;
        public float ringFill = 1f;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); Rect rect = GetPixelAdjustedRect();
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
                    if (i > 0) { int n = i * 2; vh.AddTriangle(n-2, n, n-1); vh.AddTriangle(n, n+1, n-1); }
                }
                return;
            }
            var points = new System.Collections.Generic.List<Vector2>();
            if (glyph == KitchenGlyph.Disc)
                for (int i = 0; i < 64; i++) { float a = i * Mathf.PI / 32; points.Add(new Vector2(cx + Mathf.Cos(a) * rect.width/2, cy + Mathf.Sin(a) * rect.height/2)); }
            else if (glyph == KitchenGlyph.Star)
                for (int i = 0; i < 10; i++) { float a = Mathf.PI/2 + i*Mathf.PI/5; float rad = i%2 == 0 ? 0.5f : 0.23f; points.Add(new Vector2(cx+Mathf.Cos(a)*rect.width*rad, cy+Mathf.Sin(a)*rect.height*rad)); }
            else if (glyph == KitchenGlyph.Arrow)
                AddNormalized(points, rect, new Vector2[] { new Vector2(0,0.33f), new Vector2(0.63f,0.33f), new Vector2(0.63f,0), new Vector2(1,0.5f), new Vector2(0.63f,1), new Vector2(0.63f,0.67f), new Vector2(0,0.67f) });
            else if (glyph == KitchenGlyph.Check)
                AddNormalized(points, rect, new Vector2[] { new Vector2(0,0.45f), new Vector2(0.15f,0.6f), new Vector2(0.38f,0.32f), new Vector2(0.86f,0.96f), new Vector2(1,0.83f), new Vector2(0.4f,0) });
            else if(glyph==KitchenGlyph.Gear||glyph==KitchenGlyph.Snowflake)
                for(int i=0;i<24;i++){float a=i*Mathf.PI/12;float rad=i%2==0?0.5f:(glyph==KitchenGlyph.Snowflake?0.12f:0.35f);points.Add(new Vector2(cx+Mathf.Cos(a)*rect.width*rad,cy+Mathf.Sin(a)*rect.height*rad));}
            else if(glyph==KitchenGlyph.Drop)
                AddNormalized(points,rect,new Vector2[]{new Vector2(0.5f,1),new Vector2(0.92f,0.42f),new Vector2(0.87f,0.12f),new Vector2(0.5f,0),new Vector2(0.13f,0.12f),new Vector2(0.08f,0.42f)});
            else if(glyph==KitchenGlyph.Jug||glyph==KitchenGlyph.Cup)
                AddNormalized(points,rect,new Vector2[]{new Vector2(0.13f,0),new Vector2(0.72f,0),new Vector2(0.82f,0.75f),new Vector2(1,0.95f),new Vector2(0.1f,0.95f)});
            else if(glyph==KitchenGlyph.Whisk)
                AddNormalized(points,rect,new Vector2[]{new Vector2(0.42f,0),new Vector2(0.58f,0),new Vector2(0.58f,0.35f),new Vector2(0.87f,0.66f),new Vector2(0.74f,0.95f),new Vector2(0.5f,1),new Vector2(0.26f,0.95f),new Vector2(0.13f,0.66f),new Vector2(0.42f,0.35f)});
            else if(glyph==KitchenGlyph.RollingPin)
                AddNormalized(points,rect,new Vector2[]{new Vector2(0,0.38f),new Vector2(0.2f,0.38f),new Vector2(0.2f,0.15f),new Vector2(0.8f,0.15f),new Vector2(0.8f,0.38f),new Vector2(1,0.38f),new Vector2(1,0.62f),new Vector2(0.8f,0.62f),new Vector2(0.8f,0.85f),new Vector2(0.2f,0.85f),new Vector2(0.2f,0.62f),new Vector2(0,0.62f)});
            else if (glyph == KitchenGlyph.Spatula)
                AddNormalized(points, rect, new Vector2[] { new Vector2(0.39f,0), new Vector2(0.61f,0), new Vector2(0.61f,0.55f), new Vector2(0.86f,0.62f), new Vector2(0.86f,1), new Vector2(0.14f,1), new Vector2(0.14f,0.62f), new Vector2(0.39f,0.55f) });
            else
            {
                float corner = Mathf.Min(radius, Mathf.Min(rect.width, rect.height)/2);
                Vector2[] centers = {new Vector2(rect.xMax-corner,rect.yMax-corner),new Vector2(rect.xMin+corner,rect.yMax-corner),new Vector2(rect.xMin+corner,rect.yMin+corner),new Vector2(rect.xMax-corner,rect.yMin+corner)};
                for(int k=0;k<4;k++) for(int i=0;i<=8;i++) { float a=(k*90+i*90f/8)*Mathf.Deg2Rad; points.Add(centers[k]+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*corner); }
            }
            // Concave glyphs are triangulated with ear clipping (a center fan would overfill arrow/spatula).
            for(int i=0;i<points.Count;i++) Vertex(vh,points[i],rect);
            var indices = new System.Collections.Generic.List<int>(); for(int i=0;i<points.Count;i++) indices.Add(i);
            float area=0; for(int i=0;i<points.Count;i++){var a=points[i];var b=points[(i+1)%points.Count];area+=a.x*b.y-b.x*a.y;}
            if(area<0)indices.Reverse();
            int guard=points.Count*points.Count;
            while(indices.Count>2 && guard-->0)
            {
                bool clipped=false;
                for(int i=0;i<indices.Count;i++)
                {
                    int a=indices[(i+indices.Count-1)%indices.Count],b=indices[i],c=indices[(i+1)%indices.Count];
                    if(Cross(points[b]-points[a],points[c]-points[b])<=0.0001f)continue;
                    bool contains=false;
                    foreach(int j in indices) if(j!=a&&j!=b&&j!=c&&Inside(points[j],points[a],points[b],points[c])){contains=true;break;}
                    if(contains)continue;
                    vh.AddTriangle(a,b,c);indices.RemoveAt(i);clipped=true;break;
                }
                if(!clipped)break;
            }
        }
        private static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
        private static bool Inside(Vector2 p,Vector2 a,Vector2 b,Vector2 c)=>Cross(b-a,p-a)>=0 && Cross(c-b,p-b)>=0 && Cross(a-c,p-c)>=0;
        private static void AddNormalized(System.Collections.Generic.List<Vector2> points,Rect r,Vector2[] vertices)
        {foreach(var p in vertices)points.Add(new Vector2(r.xMin+p.x*r.width,r.yMin+p.y*r.height));}
        private void Vertex(VertexHelper vh,Vector2 p,Rect r)
        {
            var v=UIVertex.simpleVert; v.position=p; v.color=Color.Lerp(lowerColor,color,Mathf.InverseLerp(r.yMin,r.yMax,p.y)); vh.AddVert(v);
        }
    }
}
