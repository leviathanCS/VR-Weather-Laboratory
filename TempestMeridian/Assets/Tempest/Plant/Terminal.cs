using UnityEngine;
using UnityEngine.UI;
using static Tempest.RainTrial;

namespace Tempest
{
    public sealed partial class Station
    {
        static readonly Vector2[] Coords={new(-117,4),new(-46,49),new(2,-3),new(-46,-44),new(-128,50),
            new(-125,-44),new(45,-42),new(113,6),new(60,54),new(129,-44)};
        RectTransform launcher,chart;
        Image unread;
        float changeTime;
        Transform casing,mailLed;
        bool holdPad;
        Texture2D mapTexture;
        CanvasGroup screenFade;
        static Vector2 Pin(int i)=>new Vector2(Coords[i].x*2.83f,Coords[i].y*2.45f+24);
        void BuildMap()
        {
            chart=Block(menu,0,0,960,470);
            var view=Block(chart,0,39,957,367).gameObject.AddComponent<RawImage>();
            view.raycastTarget=false;
            mapTexture=new Texture2D(640,244,TextureFormat.RGBA32,false);
            var pixels=new Color32[640*244];
            for(int y=0;y<244;y++)for(int x=0;x<640;x++)
            {
                float u=x/640f,v=y/244f;
                Vector2 pos=new Vector2((u-.5f)*957,(v-.5f)*367+39);
                float shortest=1000;
                for(int i=0;i<Coords.Length;i++)
                {
                    Vector2 diff=pos-Pin(i);diff.x*=.8f;
                    shortest=Mathf.Min(shortest,diff.magnitude);
                }
                float n=Mathf.PerlinNoise(u*10,v*5)+Mathf.PerlinNoise(u*54,v*19)*.36f;
                float alt=n+.47f-shortest/82;
                Color32 col=alt>.58f?new Color32(59,127,116,255):alt>.34f?new Color32(38,99,97,255):alt>.26f?new Color32(91,161,146,255):alt>.11f?new Color32(24,78,91,255):new Color32(15,46,66,255);
                if(x%48==0||y%48==0)col=Color.Lerp(col,Color.white,.09f);
                pixels[y*640+x]=col;
            }
            mapTexture.SetPixels32(pixels);mapTexture.Apply(false,true);view.texture=mapTexture;
            for(int i=0;i<10;i++)
            {
                Vector2 p=Pin(i);
                KeyAt(menu,130+i,p.x,p.y,187,69,Forecast.Cities[i],25);

            }
        }
        void MakeLauncher()
        {
            screenFade=menu.gameObject.AddComponent<CanvasGroup>();
            launcher=Block(menu,0,0,1000,688);
            BuildBrief();
            BuildTabs();
        }
        void ShowLauncher()
        {
            launcher.gameObject.SetActive(page==Home);chart.gameObject.SetActive(page==4);
            unread.enabled=News||career.ChoiceDue;
            if(page==Home)ShowBrief();
        }
        void BuildShell()
        {
            var f=guideParts.Part("Meridian M6",Vector3.zero);casing=f.Root;
            Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
            // The UI sits at z=0. Space all four front faces in depth so the glass
            // stays clear at a distance and when viewed obliquely in either eye.
            f.Box(V(0,0,40),V(1170,792,50),0x293F50);
            f.Box(V(0,0,19),V(1124,752,18),0x546F7D);
            f.Box(V(0,0,12),V(1080,728,12),0x111E28);
            f.Box(V(0,0,6),V(1040,700,8),0x05151F,true);
            for(int s=-1;s<=1;s+=2)
            {
                f.Box(V(572*s,0,24),V(51,695,78),0x111D26);
                for(int i=0;i<8;i++)f.Box(V(574*s,(i-3.5f)*26,0),V(38,10,39),0x354858);
                for(int j=-1;j<2;j+=2)
                {
                    f.Box(V(539*s,362*j,27),V(128,91,91),0x192837);
                    f.Box(V(574*s,302*j,24),V(60,94,83),0x192837);
                    f.Box(V(533*s,387*j,-21),V(87,12,8),0xEB9843);
                    f.Rod(V(564*s,349*j,-12),V(564*s,349*j,-24),13,0x8097A1,false,8);
                    f.Box(V(564*s,349*j,-25),V(13,4,1),0x1B2F3B);
                }
                f.Box(V(568*s,181,-18),V(62,95,24),0x0C161C);
                f.Box(V(568*s,181,-32),V(44,76,15),s<0?0x30978D:0xDF7839);
                if(s<0)f.Box(V(-568,181,-41),V(17,17,3),0xBDFFF6,true);
                else f.Ring(V(568,181,-41),Vector3.forward,11,3,0xFFEACD,true,16);
                for(int i=-3;i<=3;i++)f.Box(V(s*300+i*18,375,-4),V(9,12,8),0x0A1820);
            }
            var led=f.Part("Messages",V(-390,372,-8));mailLed=led.Root;
            led.Box(Vector3.zero,V(56,11,7),0xFFBC4F,true);
            var dock=guideParts.Part("Charging cradle",Origin(2)+Base(Pad));
            dock.Root.localRotation=Quaternion.Euler(8,29,0);
            dock.Box(V(0,-.086f,.056f),V(.31f,.079f,.045f),0x132331);
            dock.Box(V(0,-.148f,.016f),V(.37f,.024f,.093f),0x374C61);
            dock.Box(V(0,-.148f,-.032f),V(.086f,.005f,.004f),0x63FFCE,true);
            dock.Label(GameTitle.Name,V(0,-.19f,.01f),.031f,0xC5F5EA);
        }
        void PadFrame()
        {
            float now=Time.unscaledTime;
            if(paused)
            {
                casing.SetPositionAndRotation(hud.position,hud.rotation);
                casing.localScale=hud.lossyScale;
                screenFade.alpha=.32f+.68f*Mathf.SmoothStep(0,1,(now-changeTime)*7);
            }
            else
            {
                casing.SetPositionAndRotation(trial.Point(Pad),Quaternion.Euler(8,29,0));
                casing.localScale=Vector3.one*.000342f;
            }
            mailLed.gameObject.SetActive(Mail);
        }
        void FollowPad(Hand h)
        {
            Vector3 eye=Eye.transform.position;
            var z=h.Palm-eye;
            if(z.sqrMagnitude<.008f)return;
            var q=Quaternion.LookRotation(z,Vector3.up);
            var pos=h.Palm+q*new Vector3(h==hands[0]?.183f:-.183f,.045f,.021f);
            var delta=pos-eye;
            pos=eye+delta.normalized*Mathf.Clamp(delta.magnitude,.31f,.76f);
            hud.SetPositionAndRotation(pos,Quaternion.LookRotation(pos-eye,Vector3.up));
            hud.localScale=Vector3.one*.000359f;
        }
        // One press per approach, with a larger release plane to tolerate hand jitter.
        bool TouchScreen(Hand h,float grip,float trigger)
        {
            if(!paused){h.Contact=false;return false;}
            if(h==padHand)
            {
                FollowPad(h);
                h.Line.localScale=h.Tip.localScale=Vector3.zero;
                h.Button=-1;
                h.Down=grip>.24f||trigger>.24f;
                if(!holdPad&&grip>.6f)holdPad=true;
                if(holdPad&&grip<.24f&&trigger<.24f){OpenPage(-1);h.Pulse(.17f);}
                return true;
            }
            var p=hud.InverseTransformPoint(h.Palm);
            if(grip>.55f&&!h.Down&&padHand==null&&Mathf.Abs(p.z)<270&&Mathf.Abs(p.y)<419&&Mathf.Abs(p.x)>480&&Mathf.Abs(p.x)<730)
            {
                padHand=h;h.Down=true;holdPad=true;h.Pulse(.3f);FollowPad(h);return true;
            }
            Vector3 index=h.Glove.Point;
            p=hud.InverseTransformPoint(index);
            float dz=p.z*hud.lossyScale.z;
            if(dz<-.032f||Mathf.Abs(p.x)>622||Mathf.Abs(p.y)>420){h.Contact=false;return false;}
            if(dz> .055f||dz<-.006f)return h.Contact;
            var tap=new Ray(index-hud.forward*.09f,hud.forward);
            h.Button=FindButton(tap,out _);
            h.Line.localScale=h.Tip.localScale=Vector3.zero;
            if(!h.Contact&&h.Button>=0){h.Pulse(.22f);sounds.Play("press");Choose(h.Button);}
            h.Contact=true;h.Down=trigger>.45f||grip>.5f;
            return true;
        }
    }
}
