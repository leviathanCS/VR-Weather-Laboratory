using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using static Tempest.RainTrial;

namespace Tempest
{
    public sealed partial class Station
    {
        // Use the real forward extension during the existing practice stroke.
        // Screen-space rays and a controller resting in the lap are not samples.
        void SampleReach(Vector3 hand,bool practice)
        {
            if(!xr||career.FixedReach||(!practice&&career.Reach>0))return;
            var eye=Eye.transform;
            var delta=hand-eye.position;
            float forward=Vector3.Dot(Vector3.ProjectOnPlane(eye.forward,Vector3.up).normalized,delta);
            if(forward<.29f||forward>.79f||delta.y<-.65f||delta.y>.20f)return;
            career.Reach=Mathf.Clamp(forward+.045f,.385f,.65f);
            SaveProgress();
        }
        // Floor-relative eye heights are useful only when the runtime supplies
        // one. A device-relative pose has y near zero and takes the neutral path.
        static float DeskHeight(float trackedY)
        {
            if(trackedY<.78f||trackedY>2.25f)return 1.6f;
            return Mathf.Lerp(1.48f,1.66f,Mathf.InverseLerp(1.18f,1.79f,trackedY));
        }
        float EyeLevel()
        {
            if(!xr||career.FixedReach)return 1.6f;
            var hmd=InputSystem.GetDevice<XRHMD>();
            return hmd==null||!hmd.isTracked.isPressed?1.6f:DeskHeight(hmd.centerEyePosition.ReadValue().y);
        }
        float reachOffset;
        void FitReach(int target,int id)
        {
            reachOffset=0;
            if(!xr||target==3)return;
            if(id>=0&&trial.AtRest(id)&&FocusLowPart(trial.Point(id),target))return;
            if(target==6&&approachShop==DisplayId&&shop>=0&&trial.AtRest(SalesSample)&&FocusLowPart(samples[shop].position,target))return;
            if(career.FixedReach)return;
            float height=EyeLevel();
            if(!blink && id>=0 && Zone[id]==target && id!=RadarTarget)
            {
                var point=trial.Point(id);
                float y=point.y;
                if(id==Heat||id==Mist||id==Blower||id==Pump||id==Door||id==Release||id==Charge||id==StopBar)
                    y+=Range(id)*(.5f-trial.Setting(id));
                if(Portable(id)&&!LongReach(id)||id==Hose)y=(y+Target(id).y)*.5f;
                float reach=career.Reach>0?career.Reach:.52f;
                // Centre the gesture below the eyes, on arrival only. Never
                // shift the tracking origin while manipulating a control.
                height=Mathf.Clamp(y+.266f+(height-1.6f)*.48f,1.30f,1.76f);
                float face=Face(target).z;
                var depth=point.z-face*(reach+Depth(id));
                feet.z=Back(target)?Mathf.Clamp(depth,-4.36f,-4.04f):Mathf.Clamp(depth,-2.43f,-2.19f);
            }
            else if(!blink && target==6&&approachShop>=0)
            {
                var p=approachShop==DisplayId?ShopPoint(0):ShopSite(approachShop);
                height=Mathf.Clamp(p.y+.17f+(height-1.6f)*.45f,1.42f,1.74f);
            }
            reachOffset=height-1.6f;
            feet.y+=reachOffset;
        }

        // Position only the visual pose. All interaction deltas and wrist
        // angles still use the raw device pose sampled before this function.
        bool WrapHandle(Hand h)
        {
            int id=h.Held;
            if(id<0||!h.Near||h.Glove==null)return false;
            Vector3 p=trial.Point(id);
            Vector3 forward=Face(Zone[id]),up=Vector3.up;
            float radius;
            bool vertical=false;
            if(id==Gate||id==Moisture)
            {
                if(h.GripRadius<=.108f||h.Axis==TurnAxis.Wrist)
                {
                    p-=forward*(id==Gate?.073f:.055f);
                    up=Quaternion.AngleAxis(-h.Roll,forward)*up;
                    radius=.041f;
                }
                else
                {
                    var v=Vector3.ProjectOnPlane(h.Palm-p,forward);
                    if(v.sqrMagnitude<.003f)return false;
                    up=v.normalized;
                    p+=up*(id==Moisture?.195f:.206f);
                    radius=id==Gate?.030f:.024f;
                }
            }
            else if(id==Collar)
            {
                var v=Vector3.ProjectOnPlane(h.Palm-p,forward);
                up=v.sqrMagnitude>.002f?v.normalized:Quaternion.AngleAxis(-h.Roll,forward)*up;
                p+=up*.108f-forward*.017f;
                radius=.025f;
            }
            else if(id==Ignition)
            {
                vertical=true;
                up=Quaternion.AngleAxis(-90*trial.Key,forward)*(Vector3.Cross(up,forward)*(h==hands[0]?-1:1));
                p-=forward*.068f;radius=.023f;
            }
            else if(id==Unit)
            {
                p+=Rotate(Zone[id],ServiceBay.ModuleGrip);
                radius=.027f;
            }
            else if(Portable(id)||id==Hose)
            {
                if(id==Hose||id==Cartridge||id==Cool||id==Cell||id==Spare)
                {
                    vertical=true;
                    up=Vector3.Cross(Vector3.up,forward)*(h==hands[0]?-1:1);
                    radius=id==Hose?.062f:id==Cartridge||id==Cool?.048f:.075f;
                    if(id==Hose)p-=Vector3.up*.161f+forward*.043f;
                }
                else
                {
                    if(id==Lead)p=Origin(spot)+Rotate(spot,ServiceBay.VisibleLead(trial));
                    radius=id==Jumper?.048f:.058f;
                    p-=forward*(id==Jumper?.025f:.036f);
                }
            }
            else
            {
                radius=id switch {Release=>.035f,StopBar=>.032f,Door=>.035f,Heat=>.036f,
                    Pump=>.033f,Cut=>.039f,Charge=>.045f,Mist=>.025f,Blower=>.069f,
                    Cover=>.0215f,Crate=>.032f,_=>0};
                if(radius==0)return false;
                float width=id==Release?.15f:id==Door?.069f:id==Heat?.059f:id==Cover?.034f:id==Blower?.02f:.052f;
                float x=Mathf.Clamp(h.Palm.x-p.x,-width,width);
                if(id==Mist)
                {
                    // The hoist yoke closes over the top of the bar. Curl
                    // from below to keep the back of the hand off the chain.
                    x=Mathf.Clamp(x,-.025f,.025f);
                }
                if(id==Door)
                {
                    float cosine=1-trial.GripTravel(Door)*Range(Door)/.744f;
                    p-=forward*(.124f*Mathf.Sqrt(1-cosine*cosine));
                }
                if(id==Pump)x=(x<0?-1:x>0?1:h==hands[0]?-1:1)*.132f;
                if(id==Cover||id==Crate)
                {
                    bool cover=id==Cover;
                    float progress=trial.GripTravel(id);
                    float angle=cover?progress*112:ServiceBay.CrateAngle(progress);
                    var arc=Quaternion.AngleAxis(angle,Vector3.right);
                    Vector3 hinge=cover?Base(Cover)+Vector3.up*.112f:new Vector3(-.73f,1.488f,.152f);
                    Vector3 arm=cover?new Vector3(0,-.175f,-.082f):ServiceBay.CrateGrip;
                    p=Origin(Zone[id])+Rotate(Zone[id],hinge+arc*arm);
                    // The hand holds the front lip as its guard swings up.
                    forward=Rotate(Zone[id],arc*Vector3.forward);
                    up=Rotate(Zone[id],arc*Vector3.up);
                }
                p.x+=x;
            }
            float bend=vertical?-28:id==Gate||id==Moisture?-28:
                id==Cover||id==Crate?-19:id==Mist?-82:id==Jumper?-35:id==Release?-30:-22;
            Quaternion shape=Quaternion.LookRotation(forward,up)*Quaternion.Euler(bend,0,0);
            if(Detachable(id))
            {
                var frame=BayRotation(Zone[id]);
                var tilt=frame*trial.PartRotation(id)*Quaternion.Inverse(frame);
                Vector3 pos=trial.Point(id);
                p=pos+tilt*(p-pos);
                shape=tilt*(h.Regrip.Equals(default(Quaternion))?shape:Quaternion.Slerp(h.Regrip,shape,h.GripAlignment));
            }
            Grasp(h,p,shape,radius);
            return true;
        }

        static void Grasp(Hand h,Vector3 p,Quaternion shape,float radius)
        {
            float offset=radius>.05f?.039f:.0275f;
            Vector3 centre=p+shape*new Vector3(0,radius+.0325f,-offset);
            h.Grip.SetPositionAndRotation(centre,shape);
            h.Glove.Enclose(radius,offset);
        }

        // A second nearby hand can take over an already held rim. The new
        // grip samples the live value. Releasing the old hand cannot drop it.
        bool FreeForGrip(Hand incoming,int id,bool near)
        {
            if(!Held(id))return true;
            if(!xr||!near||incoming.Held>=0)return false;
            var other=hands[0]==incoming?hands[1]:hands[0];
            if(other.Held!=id||!other.Near)return false;
            if(Portable(id)||id==Hose)return PassPart(incoming,other,id);
            if((id!=Gate&&id!=Moisture)||(incoming.Palm-other.Palm).sqrMagnitude<.0081f)return false;
            other.Near=false;other.Held=other.Hot=-1;
            other.WaitRelease=true;
            other.Pulse(.15f,.031f);
            return true;
        }
    }
}
