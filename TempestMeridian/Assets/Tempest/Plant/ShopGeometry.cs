using UnityEngine;
using UnityEngine.UI;

namespace Tempest
{
    public sealed partial class Station
    {
        const float ShelfScale=.79f, RegisterX=.956f;
        readonly Transform[] samples=new Transform[Career.Modules.Length];
        readonly Text[] priceCards=new Text[Career.Modules.Length];
        readonly Image[] shelfLights=new Image[Career.Modules.Length];
        readonly Transform[] shopCaps=new Transform[3];
        Text productTitle,productEffect,stockNumber,shopBalance,buyLegend,returnLegend;
        Transform shopCarriage,registerLight,paymentLight;
        static Vector3 ShelfSpace(int i)=>new Vector3(-1.207f+.475f*(i%4),1.826f-.53f*(i/4),-.492f);
        static Vector3 CounterSpace(int button)=>button switch {
            1=>new Vector3(.685f,.964f,-.591f),
            2=>new Vector3(1.11f,.964f,-.591f),
            _=>new Vector3(RegisterX,1.346f,-.516f)
        };
        Vector3 ShopSite(int id)=>shopCarriage.TransformPoint(ShelfSpace(id));
        Vector3 ShopPoint(int button)=>shopCarriage.TransformPoint(CounterSpace(button));

        // Two storeys of removable parts on a single rolling cabinet. On
        // checkout it retracts, exposing the actual delivery lift and sockets.
        void BuildShop()
        {
            const int dark=0x10232F,steel=0x8199A7,gunmetal=0x354D61,black=0x07141E,
                brass=0xF5A127,amber=0xFFBB43,light=0xFFF1CF,teal=0x67F4CA;
            var mount=guideParts.Part("Station shop",RainTrial.Origin(6));
            mount.Root.localRotation=Quaternion.Euler(0,180,0);
            var f=mount.Part("Retractable parts cabinet",Vector3.zero);
            shopCarriage=f.Root;
            var y=Vector3.up;var z=Vector3.forward;
            Vector3 P(float a,float b,float c)=>new Vector3(a,b,c);
            void Bolt(float a,float b,float c)
            {
                var point=P(a,b,c);
                f.Rod(point,point-z*.009f,.016f,steel,false,6);
                f.Rod(point-z*.009f,point-z*.012f,.008f,dark,false,6);
            }
            // One static text plane for all eight tags and the receipt display.
            var face=new GameObject("Shelf labels",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();
            face.renderMode=RenderMode.WorldSpace;
            var panel=(RectTransform)face.transform;
            panel.SetParent(shopCarriage,false);panel.localScale=Vector3.one*.001f;
            panel.localPosition=P(0,1.5f,-.666f);panel.sizeDelta=new Vector2(3050,2000);
            Text Sign(float a,float b,int w,int h,int size,string label,string colour)
            {
                var t=Write(panel,a*1000,(b-1.5f)*1000,w,h,size,label,colour);
                t.horizontalOverflow=HorizontalWrapMode.Wrap;
                return t;
            }

            // Fixed underframe below the sliding units. Keep the delivery path clear.
            mount.Box(P(0,.39f,-.414f),P(2.98f,.77f,.41f),gunmetal);
            mount.Box(WorkBench.Ledge,WorkBench.LedgeSize,steel);
            mount.Box(P(0,.717f,-.751f),P(2.915f,.025f,.012f),brass);
            for(int j=0;j<3;j++)
            {
                float a=(j-1)*.94f;
                mount.Box(P(a,.421f,-.623f),P(.866f,.48f,.039f),dark);
                for(int k=0;k<6;k++)mount.Box(P(a,.326f+.043f*k,-.65f),P(.617f,.023f,.024f),gunmetal);
            }
            f.Box(P(0,1.512f,-.238f),P(3.035f,1.504f,.182f),gunmetal);
            f.Box(P(0,1.537f,-.337f),P(2.946f,1.466f,.061f),dark);
            for(int i=0;i<3;i++)
            {
                float a=i==0?-1.484f:i==1?.476f:1.438f;
                f.Box(P(a,1.514f,-.486f),P(.065f,1.53f,.36f),gunmetal);
                f.Box(P(a,1.55f,-.674f),P(.031f,1.39f,.014f),steel);
                for(int k=0;k<3;k++)Bolt(a,.846f+.672f*k,-.685f);
            }
            f.Box(P(-.018f,2.139f,-.496f),P(2.953f,.223f,.308f),black);
            f.Box(P(-.018f,2.264f,-.53f),P(3.025f,.043f,.298f),steel);
            f.Box(P(-.495f,2.026f,-.571f),P(1.854f,.014f,.081f),light,true);
            f.Box(P(.96f,2.026f,-.571f),P(.81f,.014f,.081f),amber,true);
            // Custom hex nut mark and matching enamel divider.
            var hub=P(-1.282f,2.14f,-.656f);
            f.Rod(hub,hub-z*.018f,.082f,amber,true,6);
            f.Rod(hub-z*.019f,hub-z*.022f,.036f,black,false,16);
            Sign(-.785f,2.137f,760,140,110,"OBCHOD",Gold);
            for(int j=0;j<6;j++)f.Box(P(.02f+j*.059f,2.137f,-.656f),P(.028f,.091f,.009f),
                j<3?brass:gunmetal,false,Quaternion.AngleAxis(-32,z));
            shopBalance=Sign(RegisterX,2.14f,847,143,80,"",White);

            for(int i=0;i<samples.Length;i++)
            {
                Vector3 p=ShelfSpace(i);
                // Recesses have a dark back, two steel feet, and an illuminated lip.
                f.Box(p+z*.114f,P(.455f,.345f,.018f),black);
                f.Box(p+P(0,-.116f,.006f),P(.466f,.045f,.341f),steel);
                for(int s=-1;s<=1;s+=2)
                {
                    f.Box(p+P(.12f*s,-.101f,0),P(.068f,.022f,.164f),black);
                    f.Box(p+P(.216f*s,-.089f,-.014f),P(.019f,.044f,.222f),gunmetal);
                }
                f.Box(p+P(0,-.2f,-.128f),P(.464f,.154f,.077f),black);
                f.Box(p+P(0,-.272f,-.131f),P(.463f,.016f,.088f),gunmetal);
                var part=f.Part("Sample "+Career.Modules[i],p,SurfaceId.Stock+i);
                ServiceBay.Module(part,i);
                samples[i]=part.Root;
                samples[i].localScale=Vector3.one*ShelfScale;
                Sign(p.x,p.y-.171f,420,60,48,Career.Modules[i],White);
                priceCards[i]=Sign(p.x,p.y-.23f,424,56,45,"",Mint);
                shelfLights[i]=Fill(panel,p.x*1000,(p.y-1.617f)*1000,369,8,Gold);
            }
            f.Box(P(-.501f,.891f,-.482f),P(1.891f,.232f,.31f),gunmetal);
            f.Box(P(-.501f,.89f,-.64f),P(1.797f,.12f,.021f),black);
            for(int j=0;j<28;j++)f.Box(P(-1.306f+j*.06f,.89f,-.656f),P(.029f,.083f,.012f),
                j<4||j>=24?brass:gunmetal,false,Quaternion.AngleAxis(-30,z));

            // Receipt and a machined turntable, physically separated from payment.
            f.Box(P(RegisterX,1.793f,-.496f),P(.884f,.443f,.298f),gunmetal);
            f.Box(P(RegisterX,1.792f,-.642f),P(.85f,.418f,.025f),black,true);
            productTitle=Sign(RegisterX,1.912f,811,104,75,"",White);
            productEffect=Sign(RegisterX,1.793f,814,116,55,"",Aqua);
            stockNumber=Sign(RegisterX,1.656f,808,95,61,"",Mint);
            f.Box(P(RegisterX,1.0f,-.48f),P(.884f,.388f,.287f),gunmetal);
            f.Rod(P(RegisterX,1.185f,-.492f),P(RegisterX,1.22f,-.492f),.239f,steel,false,28);
            f.Ring(P(RegisterX,1.22f,-.492f),y,.223f,.009f,black,false,28);
            f.Rod(P(RegisterX,1.218f,-.492f),P(RegisterX,1.229f,-.492f),.186f,black,false,28);
            var active=f.Part("Sample on stand",P(RegisterX,1.219f,-.492f));
            active.Ring(Vector3.zero,y,.216f,.008f,teal,true,28);registerLight=active.Root;
            for(int i=1;i<=2;i++)
            {
                bool buy=i==2;float width=buy?.478f:.276f;
                var home=CounterSpace(i);
                f.Box(home+z*.031f,P(width+.038f,.246f,.122f),black);
                var cap=f.Part(buy?"Pay":"Return",home,buy?SurfaceId.Pay:SurfaceId.Return);
                shopCaps[i]=cap.Root;
                cap.Box(Vector3.zero,P(width,.201f,.112f),buy?0x158C72:0x45596C);
                cap.Box(-.06f*z,P(width-.017f,.179f,.011f),buy?0x899FAC:0xBBCBD4,true);
                if(buy)
                {
                    var faceLight=cap.Part("Ready for payment",-.067f*z);
                    faceLight.Box(Vector3.zero,P(width-.017f,.179f,.002f),teal,true);
                    paymentLight=faceLight.Root;
                }
                var label=cap.Label(buy?"Koupit":"Vrátit",-.070f*z,.065f,black);
                label.horizontalOverflow=HorizontalWrapMode.Wrap;
                label.resizeTextForBestFit=true;label.resizeTextMinSize=38;label.resizeTextMaxSize=72;
                label.rectTransform.sizeDelta=new Vector2(buy?487:275,142);
                if(buy)buyLegend=label;else returnLegend=label;
            }
        }
    }
}

