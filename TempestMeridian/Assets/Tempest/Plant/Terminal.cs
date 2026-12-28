using UnityEngine;
using UnityEngine.UI;
using static Tempest.RainTrial;

namespace Tempest
{
    public sealed partial class Station
    {
        static readonly Vector2[] Coords={new(-117,4),new(-46,49),new(2,-3),new(-46,-44),new(-128,50),
            new(-125,-44),new(45,-42),new(113,6),new(60,54),new(129,-44)};
        float changeTime;
        Transform casing,routeLed;
        bool holdPad;
        int padSide;
        Quaternion padBasis,padWrist,padFacing;
        Vector3 padOrigin,grabOffset;
        float padScale,padHelpUntil;
        Text padHelp;
        CanvasGroup screenFade;
        void MakeLauncher()
        {
            screenFade=menu.gameObject.AddComponent<CanvasGroup>();
            padHelp=Write(menu,0,-370,836,38,27,"",ChartMint);
            padHelp.enabled=false;
        }
        void BuildShell()
        {
            var f=guideParts.Part("Meridian M7",Vector3.zero,SurfaceId.Screen);casing=f.Root;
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
                // Stand-off rails leave enough room for the four fingers to
                // curl behind the grip without crossing the screen housing.
                for(int end=-1;end<=1;end+=2)
                {
                    float y=-107+end*172;
                    f.Rod(V(585*s,y,16),V(707*s,y,16),19,0x405766,false,10);
                    f.Rod(V(707*s,y-15,16),V(707*s,y+15,16),36,s<0?0x30978D:0xDF7839,false,12);
                }
                f.Rod(V(707*s,-279,16),V(707*s,65,16),33,0x152330,false,14);
                for(int n=-3;n<=3;n++)
                    f.Rod(V(707*s,n*32-112,16),V(707*s,n*32-102,16),35,0x364B5C,false,14);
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
            var led=f.Part("Mission light",V(-390,372,-8));routeLed=led.Root;
            led.Box(Vector3.zero,V(56,11,7),0xFFBC4F,true);
        }
        // Fit only when called or explicitly recalled. Keep the angular size
        // constant and the tablet still when the operator looks away.
        readonly System.Collections.Generic.List<TouchShape> deskShapes=new System.Collections.Generic.List<TouchShape>(96);
        float TabletDepth(Quaternion facing,float desired)
        {
            if(!Surfaces.Enabled)return desired;
            Surfaces.Refresh();
            Vector3 eye=Eye.transform.position;
            Vector3 ahead=facing*Vector3.forward,right=facing*Vector3.right;
            Vector3 centre=eye+ahead*(desired*.75f)-Vector3.up*.078f;
            var bounds=Vector3.one*.49f;
            Surfaces.Collect(centre-bounds,centre+bounds,deskShapes);
            if(deskShapes.Count==0)return desired;
            // Sweep a conservative screen from the operator outward. A
            // physical part behind the outer edge must not obscure the keys.
            for(float d=.34f;d<desired+.019f;d+=.019f)
            {
                Vector3 p=eye+ahead*d-Vector3.up*.078f;
                float r=d*.085f+.013f;
                foreach(var part in deskShapes)
                {
                    if(part.Id==SurfaceId.Screen||part.Id==SurfaceId.PracticeDial||part.Id==SurfaceId.PracticeBar)continue;
                    if(!part.Near(p,d*.87f))continue;
                    for(int i=-5;i<=5;i++)
                    for(int j=-3;j<=3;j++)
                    {
                        Vector3 probe=p+right*(d*i*.125f)+Vector3.up*(d*j*.112f);
                        if(part.Near(probe,r)&&part.Distance(probe,out _)<r)
                            return Mathf.Clamp(d-.022f,.34f,desired);
                    }
                }
            }
            return desired;
        }
        void PadFrame()
        {
            instruments.TabletClearance(xr&&paused);
            if(casing.gameObject.activeSelf!=paused)casing.gameObject.SetActive(paused);
            ReceiptSlide();PlaceTrainer();
            float now=Time.unscaledTime;
            if(paused)
            {
                SyncTablet();
                bool help=xr&&!ControllerLessonActive&&!ReceiptBusy&&(holdPad||now<padHelpUntil);
                if(padHelp.enabled!=help)padHelp.enabled=help;
                if(help)padHelp.text=holdPad?"Pusť madlo pro připnutí":
                    "Spoušť   Výběr     •     "+(career.LeftHand?"X":"A")+"   Srovnat     •     B / Y   Zavřít";
                screenFade.alpha=.82f+.18f*Mathf.SmoothStep(0,1,(now-changeTime)*10);
            }
            routeLed.gameObject.SetActive(career.Started && !trial.Guided);
        }
        // Save the actual rail, rather than assigning a rail based on which
        // hand touched it. A regrip must not teleport the reading surface.
        void TakeTablet(Hand h)
        {
            float x=casing.InverseTransformPoint(h.Palm).x;
            padSide=Mathf.Abs(x)>333?(x<0?-1:1):(h==hands[0]?-1:1);
            padHand=h;holdPad=true;
            h.Down=true;h.Button=-1;h.Contact=h.ScreenReady=false;
            padWrist=h.RawRotation;
            padBasis=hud.rotation;
            padScale=hud.lossyScale.x;
            padOrigin=Eye.transform.position;
            // Keep the exact viewing angle on re-grip, including a deliberate
            // roll. Only a new displacement should tilt the screen towards us.
            Vector3 sight=hud.position-padOrigin;
            padFacing=sight.sqrMagnitude<=.04f?Quaternion.identity:
                Quaternion.Inverse(Quaternion.LookRotation(sight,Vector3.up))*padBasis;
            grabOffset=Quaternion.Inverse(padBasis)*(h.Palm-hud.position);
            h.Pulse(.29f,.036f);
            FollowPad(h,true);
        }
        void FollowPad(Hand h,bool pickup=false)
        {
            // Centre around the grasp, not the headset. Keep the display level,
            // while allowing a little wrist tilt. Do not copy head jitter to text.
            Vector3 eye=Eye.transform.position;
            Vector3 palm=h.Palm;
            Quaternion relative=Quaternion.Inverse(padBasis)*h.RawRotation*Quaternion.Inverse(padWrist)*padBasis;
            Vector3 turn=relative.eulerAngles;
            float Tilt(float angle,float cap)=>Mathf.Clamp(Mathf.DeltaAngle(0,angle)*.42f,-cap,cap);
            var tilt=Quaternion.Euler(Tilt(turn.x,16),Tilt(turn.y,18),Tilt(turn.z,12));
            var q=padBasis*tilt;
            var centre=palm-q*grabOffset;
            Vector3 toRead=centre-padOrigin;
            if(toRead.sqrMagnitude>.04f)
            {
                var level=Quaternion.LookRotation(toRead,Vector3.up)*padFacing;
                q=Quaternion.RotateTowards(q,level,Mathf.Min(17,Quaternion.Angle(q,level)*.42f));
            }
            centre=palm-q*grabOffset;
            Vector3 delta=centre-eye;
            if(delta.sqrMagnitude<.0004f)delta=hud.forward*.35f;
            centre=eye+delta.normalized*Mathf.Clamp(delta.magnitude,.335f,.755f);
            float motion=(centre-hud.position).sqrMagnitude;
            float responsiveness=Mathf.Lerp(27,95,Mathf.InverseLerp(.000004f,.0009f,motion));
            float blend=pickup||motion>.02f?1:1-Mathf.Exp(-responsiveness*Mathf.Clamp(Time.unscaledDeltaTime,.006f,.045f));
            hud.SetPositionAndRotation(Vector3.Lerp(hud.position,centre,blend),Quaternion.Slerp(hud.rotation,q,blend));
            hud.localScale=Vector3.one*padScale;
            SyncTablet();
        }
        void SyncTablet()
        {
            casing.SetPositionAndRotation(hud.position,hud.rotation);
            casing.localScale=hud.lossyScale;
        }
        void PinTablet()
        {
            if(padHand!=null)
            {
                padHand.Button=-1;
                padHand.Contact=padHand.ScreenReady=false;
                padHand.Pulse(.18f,.035f);
            }
            padHand=null;holdPad=false;
            padHelpUntil=Time.unscaledTime+3.4f;
            foreach(var h in hands){h.ScreenReady=false;h.Contact=false;h.Button=-1;}
            refresh=0;
        }
        void RecallTablet()
        {
            if(!xr||!paused||ReceiptBusy||ControllerLessonActive)return;
            if(padHand!=null)padHand.WaitRelease=true;
            PinTablet();
            FitGuide();SyncTablet();
        }
        bool AimTablet(Hand h,Ray ray)
        {
            h.Button=-1;
            if(ReceiptBusy||h.WaitRelease||h.Contact||h==padHand||
               Vector3.Dot(ray.direction,hud.forward)<.08f||
               !new Plane(-hud.forward,hud.position).Raycast(ray,out float distance)||distance<.018f||distance>2.2f)
            {
                h.Line.localScale=h.Tip.localScale=Vector3.zero;
                return false;
            }
            Vector3 p=hud.InverseTransformPoint(ray.GetPoint(distance));
            // Show a short aiming guide near the rim, never a long ray
            // behind the tablet or in the player's peripheral vision.
            bool glass=Mathf.Abs(p.x)<=755&&Mathf.Abs(p.y)<=412;
            if(glass)h.Button=FindButton(ray,out _);
            float length=glass?Mathf.Max(.006f,distance-.009f):Mathf.Min(.115f,distance*.57f);
            var q=Quaternion.LookRotation(ray.direction);
            h.Line.SetPositionAndRotation(ray.GetPoint(length*.5f),q);
            h.Line.localScale=new Vector3(.0017f,.0017f,length);
            h.Tip.SetPositionAndRotation(ray.GetPoint(length),q);
            h.Tip.localScale=glass?Vector3.one*(h.Button>=0?.86f:.54f):Vector3.zero;
            return h.Button>=0;
        }
        // One press per approach, with a larger release plane to tolerate hand jitter.
        bool TouchScreen(Hand h,float grip,float trigger)
        {
            if(!paused){h.Contact=h.ScreenReady=false;return false;}
            if(ReceiptBusy)
            {
                h.Contact=h.ScreenReady=false;h.Button=-1;
                h.Down=grip>.29f||trigger>.29f;
                h.Line.localScale=h.Tip.localScale=Vector3.zero;
                return true;
            }
            if(h==padHand)
            {
                h.Line.localScale=h.Tip.localScale=Vector3.zero;
                h.Button=-1;
                h.Down=grip>.24f||trigger>.24f;
                if(grip<.24f)PinTablet();
                else FollowPad(h);
                return true;
            }
            var p=hud.InverseTransformPoint(h.Palm);
            if(grip>.55f&&!h.Down&&padHand==null&&h.Reaches(SurfaceId.Screen,.018f)&&Mathf.Abs(p.z)<410&&Mathf.Abs(p.y)<419&&Mathf.Abs(p.x)>478&&Mathf.Abs(p.x)<872)
            {
                TakeTablet(h);return true;
            }
            // The screen is rigid. Measure the attempted stroke against the
            // tracked tip but require the visible index to meet the same glass.
            var index=h.RawIndex;
            p=hud.InverseTransformPoint(index);
            float dz=p.z*hud.lossyScale.z;
            bool inside=Mathf.Abs(p.x)<=622&&Mathf.Abs(p.y)<=420;
            if(!inside||dz<-.024f)
            {
                h.Contact=false;
                h.ScreenReady=inside&&dz>=-.42f&&dz<-.024f;
                return false;
            }
            if(h.Contact){h.Line.localScale=h.Tip.localScale=Vector3.zero;return true;}
            if(h.Down||grip>.48f||trigger>.34f||!h.ScreenReady)return false;
            var tap=new Ray(index-hud.forward*.13f,hud.forward);
            int key=FindButton(tap,out _);
            bool rim=key==17||key==5;
            if(dz<-.019f&&!rim)return false;
            bool stroke=dz>=(rim?-.008f:.003f);
            h.Button=key;
            h.Line.localScale=h.Tip.localScale=Vector3.zero;
            if(!stroke||dz>.092f||!h.Pushes(SurfaceId.Screen,.008f))return true;
            h.ScreenReady=false;h.Contact=true;
            if(key>=0){h.Pulse(.23f,.034f);sounds.Play("press");Choose(key);}
            return true;
        }
    }
}
