using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Tempest
{
    // World-space surfaces use millimetres. Rendering and controller hit tests share coordinates.
    // Panel.Dispose releases the sprite atlas after the last surface.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    sealed class Panel
    {
        public class Key
        {
            public Rect Area;
            public Action Press;
            public Image Shape;
            public Text Caption;
            public Color Idle;
            public void Highlight(bool hot)
            {
                if(Shape) Shape.color=hot?Color.Lerp(Idle,Color.white,.28f):Idle;
            }
        }
        public readonly Transform Root;
        public readonly RectTransform Screen;
        public readonly List<Key> Buttons=new List<Key>();
        public readonly int Width, Height;
        static Font font;
        static Sprite[] symbols;
        static Texture2D atlas;

        public Panel(Transform parent,string name,int width,int height,Vector3 position,float pitch)
        {
            Width=width; Height=height;
            Root=Art.Node(parent,name,position,pitch);
            Art.Case(Root,"Rubber seal",new Vector3(0,0,.022f),new Vector3((width+28)*.001f,(height+28)*.001f,.04f),.027f,Art.Lit("15273A"));
            Art.Case(Root,"Anodized edge",new Vector3(0,0,.005f),new Vector3((width+16)*.001f,(height+16)*.001f,.009f),.023f,Art.Lit("5B7685"));
            Art.Case(Root,"Glass",Vector3.zero,new Vector3(width*.001f,height*.001f,.004f),.017f,Art.Glow("0E2131"));
            var canvas=new GameObject(name+" · display",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();
            Screen=(RectTransform)canvas.transform;
            Screen.SetParent(Root,false);
            Screen.sizeDelta=new Vector2(width,height);
            Screen.localScale=Vector3.one*.001f;
            Screen.localPosition=new Vector3(0,0,-.003f);
            canvas.renderMode=RenderMode.WorldSpace;
            canvas.scaleFactor=3;
            if(!font) font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if(!atlas) DrawAtlas();
        }
        public bool Project(Ray ray,out Vector2 point,out float distance)
        {
            point=default;
            var plane=new Plane(-Root.forward,Screen.position);
            if(!plane.Raycast(ray,out distance)) return false;
            point=Screen.InverseTransformPoint(ray.GetPoint(distance));
            return distance<=3f && Mathf.Abs(point.x)<Width*.5f+6 && Mathf.Abs(point.y)<Height*.5f+6;
        }
        RectTransform RectAt(string name,float x,float y,float w,float h)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(Screen,false); r.sizeDelta=new Vector2(w,h); r.anchoredPosition=new Vector2(x,y);
            return r;
        }
        public Text Label(string text,float x,float y,float w,float h,int size,string color="F3FAFF",bool bold=true,
            TextAnchor align=TextAnchor.MiddleCenter)
        {
            var t=RectAt(string.IsNullOrEmpty(text)?"Readout":text,x,y,w,h).gameObject.AddComponent<Text>();
            t.font=font; t.fontSize=size; t.color=Art.ColorOf(color); t.alignment=align;
            t.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            t.horizontalOverflow=HorizontalWrapMode.Wrap;
            t.verticalOverflow=VerticalWrapMode.Truncate;
            t.resizeTextForBestFit=true;
            t.resizeTextMaxSize=size; t.resizeTextMinSize=Mathf.Max(9,size-7);
            t.raycastTarget=false; t.supportRichText=true; t.text=text;
            return t;
        }
        public Image Tile(float x,float y,float w,float h,string color,int icon=-1)
        {
            var image=RectAt(icon<0?"Inlay":"Symbol",x,y,w,h).gameObject.AddComponent<Image>();
            image.raycastTarget=false; image.color=Art.ColorOf(color);
            if(icon>=0) image.sprite=symbols[icon];
            else if(Mathf.Min(w,h)>=8)
            {
                image.sprite=symbols[7]; image.type=Image.Type.Sliced; image.pixelsPerUnitMultiplier=4;
            }
            return image;
        }
        public Key Button(string text,float x,float y,float w,float h,Action action,bool primary=false,int size=20)
        {
            var shape=Tile(x,y,w,h,primary?"69E7CF":"254358");
            var button=new Key { Shape=shape, Idle=shape.color, Area=new Rect(x-w/2,y-h/2,w,h),
                Caption=Label(text,x,y,w-6,h-3,size,primary?"0A2530":"F3FAFF"), Press=action };
            Buttons.Add(button);
            return button;
        }
        public Key Hit(Vector2 p)
        {
            foreach(var key in Buttons) if(key.Area.Contains(p)) return key;
            return null;
        }
        public static Sprite Glyph(int i)
        {
            if(!atlas) DrawAtlas();
            return symbols[i];
        }
        public static void Dispose()
        {
            if(symbols!=null) foreach(var s in symbols) UnityEngine.Object.Destroy(s);
            UnityEngine.Object.Destroy(atlas);
            symbols=null; atlas=null; font=null;
        }

        // Small monochrome vector pictograms packed into a single canvas texture.
        static void DrawAtlas()
        {
            const int n=96;
            atlas=new Texture2D(n*8,n,TextureFormat.RGBA32,false){name="Weather glyphs",wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[n*n*8];
            int symbol=0;
            void Dot(int x,int y,float a)
            {
                int i=y*8*n+symbol*n+x;
                pixels[i]=new Color32(255,255,255,(byte)Mathf.Max(pixels[i].a,Mathf.Clamp01(a)*255));
            }
            void Stroke(float ax,float ay,float bx,float by,float r=4)
            {
                var a=new Vector2(ax,ay); var v=new Vector2(bx,by)-a;
                float length=Mathf.Max(.001f,v.sqrMagnitude);
                for(int y=Mathf.Max(1,(int)(Mathf.Min(ay,by)-r-1));y<=Mathf.Min(n-2,Mathf.Max(ay,by)+r+1);y++)
                    for(int x=Mathf.Max(1,(int)(Mathf.Min(ax,bx)-r-1));x<=Mathf.Min(n-2,Mathf.Max(ax,bx)+r+1);x++)
                    {
                        var d=new Vector2(x,y)-a;
                        Dot(x,y,r+.5f-(d-v*Mathf.Clamp01(Vector2.Dot(d,v)/length)).magnitude);
                    }
            }
            Stroke(25,53,70,53,13); Stroke(45,64,50,64,17);
            for(int i=0;i<3;i++) Stroke(29+i*20,30,23+i*20,15);
            symbol=1;
            Stroke(21,69,55,69); Stroke(55,69,61,75); Stroke(61,75,56,81);
            Stroke(11,48,80,48); Stroke(80,48,85,56); Stroke(85,56,79,62);
            Stroke(24,28,61,28); Stroke(61,28,66,21); Stroke(66,21,59,15);
            symbol=2;
            for(int i=0;i<6;i++)
            {
                Vector2 v=new Vector2(Mathf.Sin(i*Mathf.PI/3),Mathf.Cos(i*Mathf.PI/3));
                Stroke(48,48,48+v.x*37,48+v.y*37);
                foreach(int dir in new[]{-1,1})
                    Stroke(48+v.x*20,48+v.y*20,48+v.x*27+dir*v.y*10,48+v.y*27-dir*v.x*10,3);
            }
            symbol=3;
            Stroke(48,48,48,48,19);
            for(int i=0;i<8;i++)
            {
                float x=Mathf.Cos(i*Mathf.PI/4),y=Mathf.Sin(i*Mathf.PI/4);
                Stroke(48+29*x,48+29*y,48+39*x,48+39*y);
            }
            symbol=4;
            for(int j=0;j<20;j++)
            {
                Stroke(48+j,82,21+j,44,2); Stroke(21+j,44,54+j,52,2); Stroke(54+j,52,34,11,2);
            }
            symbol=5;
            for(int i=0;i<3;i++)
            {
                int y=62-i*19;
                Stroke(14,y,48,y+13,4); Stroke(48,y+13,82,y,4);
            }
            symbol=6;
            for(int i=0;i<5;i++) Stroke(10+8*i,72-15*i,86-8*i,81-15*i);
            symbol=7;
            for(int y=0;y<n;y++) for(int x=0;x<n;x++)
                Dot(x,y,28-new Vector2(Mathf.Max(0,Mathf.Abs(x-47.5f)-19),Mathf.Max(0,Mathf.Abs(y-47.5f)-19)).magnitude);
            atlas.SetPixels32(pixels); atlas.Apply(false,true);
            symbols=new Sprite[8];
            for(int i=0;i<8;i++) symbols[i]=Sprite.Create(atlas,new Rect(i*n,0,n,n),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,
                i==7?Vector4.one*30:Vector4.zero);
        }
    }
}
