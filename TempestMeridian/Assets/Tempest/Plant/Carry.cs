using UnityEngine;
using static Tempest.RainTrial;

namespace Tempest
{
    sealed partial class HandCollision
    {
        // Sweep the grip and a few small volumes inside the carried part
        // together. The detailed geometry remains active for the other hand.
        public Vector3 Carry(TouchSpace world,int id,Vector3 centre,Vector3 motion,Quaternion rotation)
        {
            if(!Ready||previousGrip!=id||motion.sqrMagnitude<.0000001f)return motion;
            Vector3 p=centre-Position;
            for(int j=0;j<count;j++)scratch[j]=new PadPoint(from[j],pads[j].Radius);
            int k=count;
            bool stock=id>=SurfaceId.Stock&&id<SurfaceId.Return;
            Vector3 up=rotation*Vector3.up,forward=stock?rotation*Vector3.forward:FaceOf(id);
            if(id==Cartridge||id==Cool)
            {
                for(int j=-1;j<2;j++)scratch[k++]=new PadPoint(p+up*(j*.054f),.048f);
            }
            else if(id==Cell||id==Spare)
            {
                for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)
                    scratch[k++]=new PadPoint(p+rotation*new Vector3(.039f*x,.05f*y,0),.038f);
            }
            else if(id==Unit||stock)
            {
                float size=stock?.70f:1;
                for(int j=-1;j<2;j++)for(int s=-1;s<2;s+=2)
                    scratch[k++]=new PadPoint(p+rotation*new Vector3(.134f*j,.043f*s,0)*size,.061f*size);
            }
            else if(id==Hose)
            {
                scratch[k++]=new PadPoint(p-forward*.061f,.081f);
                scratch[k++]=new PadPoint(p+forward*.046f,.055f);
            }
            else
            {
                scratch[k++]=new PadPoint(p,.052f);
                // The coil contact slides inside the matching bore. Sweep the
                // shoulder up to the face, never trap the pin behind that face.
                scratch[k++]=id==Jumper?new PadPoint(p+forward*.029f,.024f):
                    new PadPoint(p+forward*.084f,.028f);
            }
            Vector3 lo=Position,hi=Position;
            for(int j=0;j<k;j++)
            {
                var a=Position+scratch[j].Offset;var margin=Vector3.one*scratch[j].Radius;
                lo=Vector3.Min(lo,a-margin);hi=Vector3.Max(hi,a+margin);
            }
            Collect(world,null,Vector3.Min(lo,lo+motion),Vector3.Max(hi,hi+motion));
            // Flexible leads are updated a little later in Draw. Their old
            // end cannot be used to hold the plug back in this sweep.
            if(id==Lead||id==Wire||id==Hose||id==Jumper)
                for(int j=solidCount-1;j>=0;j--)
                    if(hulls[j].Id==SurfaceId.Cable)hulls[j]=hulls[--solidCount];

            int n=Mathf.Clamp(Mathf.CeilToInt(motion.magnitude/Step),1,64);
            Vector3 step=motion/n,advance=Vector3.zero;
            for(int i=0;i<n;i++)
            {
                for(int j=0;j<3;j++)
                {
                    float depth=Deepest(Position+advance+step,scratch,0,k,out var push,id);
                    if(depth<.0005f)break;
                    float into=Vector3.Dot(push,step);
                    if(into>=-.00001f)break;
                    step+=push*Mathf.Min(depth,-into);
                }
                advance+=step;
            }
            return advance;
        }
        static Vector3 FaceOf(int id)=>Rotate(Zone[id],Vector3.forward);
    }

    public sealed partial class Station
    {
        string TransferHint(int id)
        {
            bool hose=id==Hose;
            var p=trial.Local(id);
            var dest=Target(id);
            if(id==Jumper)
            {
                if(trial.Coil)return xr?"Odpoj tahem k sobě":"Přetáhni do levého držáku";
                return p==dest?"Pusť konektor":"Zasuň do pravé zdířky";
            }
            if(p==dest)return hose?"Pusť koncovku":"Pusť součástku";
            if(DirectOnly)
            {
                if(((Vector2)(p-dest)).sqrMagnitude<.0085f)return "Zasuň do kruhu";
                if(p.y<.59f||p.z<=(id==Unit?-.54f:id==Hose?-.34f:id==Jumper?-.33f:-.415f))
                    return ApproachKey+"   /   K zásuvce";
                if(p.z>(hose?Rest.z:Base(id).z)-.15f)
                    return hose?"Přitáhni hadici k sobě":"Přitáhni díl k sobě";
            }
            return hose?"Přesuň hadici k hrdlu":xr?"Přilož k modrému kruhu":"Přetáhni do modrého kruhu";
        }

        Vector3 MoveCarried(Hand h,int id,Vector3 target)
        {
            Vector3 current=trial.Local(id);
            var proposed=Rotate(spot,target-current);
            var allowed=h.Skin.Carry(Surfaces,id,trial.Point(id),proposed,BayRotation(spot)*trial.PartRotation(id));
            bool blocked=(proposed-allowed).sqrMagnitude>.000484f;
            if(blocked&&!h.CarryBlocked)
            {
                h.Pulse(.26f,.044f);
                refresh=0;
            }
            h.CarryBlocked=blocked;
            return current+Rotate(spot,allowed);
        }
    }
}
