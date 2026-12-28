using UnityEngine;
using static Tempest.RainTrial;

namespace Tempest
{
    public sealed partial class Station
    {
        sealed partial class Hand
        {
            public float GripWindow,SampleTime,GripAlignment;
            public Vector3 PartStart,Speed,Spin;
            public Quaternion PartStartRotation,Regrip;
            public bool AcceptContact=>GripWindow>0&&GripInput>.48f&&!WaitRelease&&Held<0;
            public void ArmGrip(float value,float dt,bool allowed)
            {
                SampleTime=Mathf.Clamp(dt,1f/144,.07f);
                if(!allowed||value<.29f||WaitRelease||Held>=0)GripWindow=0;
                else if(!Down&&value>.56f)GripWindow=.155f;
                else GripWindow=Mathf.Max(0,GripWindow-dt);
            }
            public void TrackPart(Vector3 from,Vector3 to,Quaternion a,Quaternion b)
            {
                float dt=Mathf.Max(.006f,SampleTime);
                float blend=1-Mathf.Exp(-23*dt);
                Speed=Vector3.Lerp(Speed,Vector3.ClampMagnitude((to-from)/dt,1.3f),blend);
                var turn=b*Quaternion.Inverse(a);
                if(turn.w<0)turn=new Quaternion(-turn.x,-turn.y,-turn.z,-turn.w);
                turn.ToAngleAxis(out float angle,out Vector3 axis);
                Vector3 rate=angle>.06f?axis*(angle*Mathf.Deg2Rad/dt):Vector3.zero;
                Spin=Vector3.Lerp(Spin,Vector3.ClampMagnitude(rate,6),blend);
            }
        }

        static Quaternion BayRotation(int zone)=>Back(zone)?Quaternion.Euler(0,180,0):Quaternion.identity;
        void BeginLift(Hand h,int id)
        {
            h.PartStart=trial.Local(id);h.Speed=h.Spin=Vector3.zero;
            h.PartStartRotation=trial.PartRotation(id);
            h.Regrip=default;h.GripAlignment=0;
            if(trial.AtRest(id)&&Detachable(id)&&id!=Unit)
            {
                var frame=BayRotation(Zone[id]);
                var q=frame*h.PartStartRotation*Quaternion.Inverse(frame);
                Vector3 rod=q*Vector3.up;
                // A fallen cartridge often lies sideways. Approach its
                // exposed side instead of trying to wrap through the floor.
                if(Mathf.Abs(rod.y)<.78f)
                {
                    Vector3 over=Vector3.ProjectOnPlane(Vector3.up,rod).normalized;
                    Vector3 along=Vector3.Cross(rod,over);
                    if(Vector3.Dot(along,Face(Zone[id]))<0)along=-along;
                    var grip=Quaternion.LookRotation(along,over)*Quaternion.Euler(-22,0,0);
                    h.Regrip=Quaternion.Inverse(q)*grip;
                }
            }
            if(id==Hose)return;
            workBench?.Take(id);
            trial.Loose=h.PartStart;trial.HeldTilt=h.PartStartRotation;
            trial.Moving=id;
        }
        void TiltPart(Hand h,int id,Vector3 loc,bool fitting)
        {
            if(!Detachable(id))return;
            Quaternion frame=BayRotation(Zone[id]);
            Quaternion turn=Quaternion.Inverse(frame)*(h.RawRotation*Quaternion.Inverse(h.Wrist))*frame;
            var target=h.Near?turn*h.PartStartRotation:Quaternion.identity;
            // Keep the part clear of the cabinet as it leaves the shelf. A
            // socket guides it square only when offered to that particular slot.
            float square=Mathf.InverseLerp(.37f,.17f,-loc.z);
            if(!fitting&&((Vector2)(loc-Target(id))).sqrMagnitude>.046f&&trial.AtRest(id))square=0;
            if(fitting)square=1;
            h.GripAlignment=square;
            var q=Quaternion.Slerp(target,Quaternion.identity,square);
            if(h.Near)h.TrackPart(trial.Loose,loc,trial.HeldTilt,q);
            trial.HeldTilt=q;
        }
        void ReleasePart(Hand h,int id,bool fit)
        {
            Vector3 p=trial.Loose;
            var tilt=trial.HeldTilt;
            trial.Fit(id,fit);
            if(fit)h.Pulse(id==Cartridge||id==Spare?.47f:.57f,id==Cartridge?.05f:.071f);
            else if(Detachable(id))
            {
                // A tap on an untouched holder simply leaves the part in it.
                if(!trial.AtRest(id)&&(p-Base(id)).sqrMagnitude<.0025f)return;
                PhysicsBench.Drop(trial,id,p,tilt,h.Speed,h.Spin);
                if(Hints)Notify(xr?ApproachKey+"   /   K odloženému dílu":"Znovu uchop díl");
            }
            else if(id==Jumper)h.Pulse(.21f,.028f);
            else Notify("Pusť konektor v modrém kruhu");
        }

        bool PassPart(Hand next,Hand prior,int id)
        {
            if(!prior.Near||!next.Reaches(id,.007f)||!prior.Active||!next.AcceptContact)return false;
            if(!Portable(id)&&id!=Hose||Portable(id)&&trial.Moving!=id)return false;
            // Keep the transform and the latch state. The receiving hand now
            // owns the existing drag and measures from the actual handoff point.
            prior.Held=prior.Hot=-1;
            prior.Near=false;prior.GripWindow=0;prior.WaitRelease=true;
            prior.Pulse(.17f,.028f);
            return true;
        }
        string ApproachKey=>career.LeftHand?"X":"A";
    }
}
