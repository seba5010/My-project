using UnityEngine;
using UnityEngine.UI;

namespace VillaDelChef.UI
{
    // Coordinates use the reference capture's 1350 × 727 landscape composition, top-left origin.
    public static class KitchenReferenceLayout
    {
        public static readonly Color Cream = new Color(1f,0.96f,0.78f);
        public static readonly Color Ink = new Color(0.16f,0.23f,0.23f);
        public static readonly Color Gold = new Color(1f,0.8f,0.21f);
        public static readonly Color Green = new Color(0.55f,0.83f,0.27f);
        public static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer)); go.transform.SetParent(parent,false);
            var r=go.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0.5f,0.5f);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;
        }
        public static KitchenReferenceGraphic Shape(Transform parent,string name,float x,float y,float w,float h,KitchenGlyph glyph,Color top,Color bottom)
        {
            var r=Rect(parent,name,x,y,w,h);var g=r.gameObject.AddComponent<KitchenReferenceGraphic>();g.glyph=glyph;g.color=top;g.lowerColor=bottom;g.raycastTarget=false;return g;
        }
        public static KitchenReferenceGraphic Shape(Transform parent,string name,float x,float y,float w,float h,KitchenGlyph glyph,Color tint)=>Shape(parent,name,x,y,w,h,glyph,tint,tint);
        public static Text Text(Transform parent,string name,float x,float y,float w,float h,string value,int size,Color color,bool shadow=true)
        {
            int baseSize = Mathf.Max(14, size);
            var r=Rect(parent,name,x,y,w,h);var t=r.gameObject.AddComponent<Text>();t.font=UIFontHelper.GetCozyFont();t.text=value;t.fontSize=UIFontHelper.ScaleFontSize(baseSize, 14);t.fontStyle=FontStyle.Bold;t.color=color;t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;
            UIFontHelper.RegisterScaledText(t, baseSize, 14);
            if(shadow){var s=r.gameObject.AddComponent<Shadow>();s.effectColor=new Color(0.08f,0.1f,0.1f,0.85f);s.effectDistance=new Vector2(2,-3);}
            return t;
        }
        public static Image Image(Transform parent,string name,float x,float y,float w,float h,Sprite sprite)
        {
            var r=Rect(parent,name,x,y,w,h);var i=r.gameObject.AddComponent<Image>();i.sprite=sprite;i.preserveAspect=true;i.raycastTarget=false;i.enabled=sprite!=null;return i;
        }
        public static Button Button(Transform parent,string name,float x,float y,float w,float h,string label,UnityEngine.Events.UnityAction click,Color top,Color bottom,Color? textColor=null)
        {
            var r=Rect(parent,name,x,y,w,h);var g=r.gameObject.AddComponent<KitchenReferenceGraphic>();g.glyph=KitchenGlyph.Rounded;g.color=top;g.lowerColor=bottom;g.raycastTarget=true;
            var b=r.gameObject.AddComponent<Button>();b.targetGraphic=g;b.onClick.AddListener(click);
            if(!string.IsNullOrEmpty(label))Text(r,"Label",w/2,h/2,w-10,h-4,label,24,textColor??Ink,textColor.HasValue);
            UIFontHelper.SetupButton(b);
            return b;
        }
        public static Button CloseButton(Transform parent,string name,float x,float y,float diameter,UnityEngine.Events.UnityAction click)
        {
            var rim=Shape(parent,name+"_Rim",x,y,diameter+6,diameter+6,KitchenGlyph.Disc,new Color(0.98f,0.78f,0.25f),new Color(0.65f,0.45f,0.12f));
            rim.raycastTarget=false;
            var body=Shape(parent,name,x,y,diameter,diameter,KitchenGlyph.Disc,new Color(0.92f,0.22f,0.18f),new Color(0.62f,0.10f,0.08f));
            body.raycastTarget=true;
            var b=body.gameObject.AddComponent<Button>();b.targetGraphic=body;b.onClick.AddListener(click);
            var label=Text(body.transform,"Cross",diameter/2,diameter/2,diameter,diameter,"✕",Mathf.RoundToInt(diameter*0.58f),Color.white,true);
            var shadow=label.GetComponent<Shadow>();
            if(shadow!=null){shadow.effectColor=new Color(0.2f,0.02f,0.02f,0.95f);shadow.effectDistance=new Vector2(1.5f,-2f);}
            UIFontHelper.SetupButton(b);
            body.transform.SetAsLastSibling();
            return b;
        }
        public static Button CircleButton(Transform parent,string name,float x,float y,float diameter,UnityEngine.Events.UnityAction click,Color border)
        {
            var rim=Shape(parent,name,x,y,diameter,diameter,KitchenGlyph.Disc,border);rim.raycastTarget=true;
            var b=rim.gameObject.AddComponent<Button>();b.targetGraphic=rim;b.onClick.AddListener(click);
            Shape(rim.transform,"RimShadow",diameter/2,diameter/2,diameter-8,diameter-8,KitchenGlyph.Disc,new Color(0.2f,0.27f,0.28f));
            Shape(rim.transform,"Plate",diameter/2,diameter/2,diameter-15,diameter-15,KitchenGlyph.Disc,new Color(1,1,0.95f),new Color(0.82f,0.86f,0.78f));
            Text(rim.transform,"PlateCross",diameter/2,diameter/2,diameter-16,diameter-16,"✕",Mathf.RoundToInt(diameter*0.48f),new Color(0.72f,0.18f,0.12f),true);
            UIFontHelper.SetupButton(b);
            return b;
        }
        public static void Clear(Transform root)
        {
            for (int i = root.childCount - 1; i >= 0; --i)
            {
                var child = root.GetChild(i).gameObject;
                child.SetActive(false);
                if (Application.isPlaying) Object.Destroy(child);
                else Object.DestroyImmediate(child);
            }
        }
        public static string Duration(float seconds)
        {int s=Mathf.Max(0,Mathf.CeilToInt(seconds));return s>=3600?$"{s/3600} h {s%3600/60} min":s>=60?$"{s/60} min {s%60} s":$"{s} s";}
    }
}
