using UnityEngine;
using static Tempest.RainTrial;

namespace Tempest
{
    public sealed partial class Station
    {
        sealed partial class Hand
        {
            public int FingerKey=-1;
            public float Push;
            public void ClearFinger(){FingerKey=-1;Push=0;}
        }

        // Bias the rendered fingertip before the solid-hand solver. Stroke,
        // grip travel and contact intent always come from the tracked hand.
        Vector3 FingerAssist(Hand h,float grab,float index)
        {
            h.RadarSite=-1;
            if(paused||plotting||transition>0||h.WaitRelease||h.Held>=0||grab>.43f||shopHand!=null)
                return Vector3.zero;
            if(spot==5&&!Calibrating&&!trial.Over&&trial.Allowed(RadarTarget))
            {
                h.RadarSite=instruments.FingerSite(h.RawIndex,out float height);
                h.RadarAdvance=height<h.RadarHeight-.0006f;
                h.RadarHeight=height;
                if(h.RadarSite>=0)
                    return instruments.RadarAssist(h.RawIndex,h.RadarSite,out h.RadarClearance);
            }
            if(spot!=2||index>.27f||!trial.Allowed(Safety)||!instruments.SafetyClear)return Vector3.zero;
            Vector3 delta=h.RawIndex-(trial.Point(Safety)-Face(spot)*.008f);
            float depth=delta.z;
            delta.z=0;
            float radius=delta.magnitude;
            if(radius<.048f||radius>.115f||depth>.065f)return Vector3.zero;
            float weight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.093f,-.017f,depth))*
                Mathf.SmoothStep(0,1,Mathf.InverseLerp(.115f,.096f,radius));
            return -delta*(Mathf.Min(.034f,radius-.048f)*weight/radius);
        }

        float StrokeFor(int key)
        {
            if(!xr||paused)return 0;
            float depth=0;
            foreach(var hand in hands)
                if(hand.FingerKey==key)depth=Mathf.Max(depth,hand.Push);
            return depth;
        }

        // A button must be approached from its front and pressed through its
        // travel. Sliding sideways, releasing an item or restoring tracking
        // inside a cap can never confirm a purchase.
        bool PressWithFinger(Hand h,float trigger,float grip)
        {
            if(!xr||paused||plotting||transition>0||h.Held>=0||h.Down||shopHand!=null||
                trigger>.27f||grip>.43f||h.Glove==null)
            {h.ClearFinger();return false;}
            Vector3 finger=h.RawIndex+h.Assist;
            int id=-1;
            Vector3 point=Vector3.zero;
            Vector3 axis=Face(spot);
            float travel=.015f;
            if(spot==2&&trial.Allowed(Safety)&&instruments.SafetyClear)
            {
                travel=.012f;
                point=trial.Point(Safety)-axis*.008f;
                Vector3 v=finger-point;
                if(v.x*v.x+v.y*v.y<.078f*.078f)id=Safety;
            }
            else if(spot==6&&InStore&&OnCounter)
            {
                // Screen has to settle before the button can be armed.
                for(int button=1;button<=2;button++)
                {
                    point=ShopPoint(button)-axis*.067f;
                    Vector3 v=finger-point;
                    if(Mathf.Abs(v.x)<(button==1?.126f:.218f)&&Mathf.Abs(v.y)<.087f)
                    {
                        id=DisplayId+button;
                        travel=.023f;
                        break;
                    }
                }
            }
            else if(Calibrating&&training==2)
            {
                axis=buttonCap.forward;
                point=signalPoint-axis*.045f;travel=.032f;
                if(Vector3.ProjectOnPlane(finger-point,axis).sqrMagnitude<.019f)id=1000;
            }
            float d=Vector3.Dot(finger-point,axis);
            if(id<0||d<-.21f||d>.096f){h.ClearFinger();return false;}
            if(id!=h.FingerKey)
            {
                h.ClearFinger();
                if(d>(id==Safety?-.016f:-.026f))return false;
                h.FingerKey=id;
            }
            if(d<-.003f){h.Push=0;return false;}
            int key=id==Safety?Safety:id==1000?SurfaceId.Lesson:id==PayId?SurfaceId.Pay:SurfaceId.Return;
            if(!h.Pushes(key,.010f))
            {
                if(d>travel*.5f)h.ClearFinger();
                return false;
            }
            h.Push=Mathf.Clamp01(d/travel);
            h.Hot=id==Safety?Safety:-1;
            h.Button=h.Sector=-1;
            h.ShopHover=id==ReturnId||id==PayId?id:-1;
            HideShopRay(h);
            if(h.Push<.90f)return true;
            h.ClearFinger();
            if(id==Safety)
            {
                trial.Press(Safety);h.Pulse(.42f,.054f);refresh=messageUntil=0;
            }
            else if(id==1000)TouchBeacon(h,new Ray(point-axis*.09f,axis),true);
            else CounterButton(h,id);
            return true;
        }
    }
}
