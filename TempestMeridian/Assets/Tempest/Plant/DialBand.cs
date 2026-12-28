using UnityEngine;
using UnityEngine.Rendering;
using static Tempest.RainTrial;

namespace Tempest
{
    // One short light guide at the active gauge. It follows the real scale and
    // stays on the held control until release, even if the task has advanced.
    public sealed partial class Station
    {
        LineRenderer dialBand;
        Material amberBand,greenBand;
        int markedDial=-1,fromMark=-1,toMark=-1;

        static bool IsDial(int id)=>id>=Heat&&id<=Blower||id==Charge;
        bool InBand(int id)
        {
            var (low,high)=trial.DialBand(id);
            int value=trial.Sim.Dial[id==Charge?4:id-Heat];
            return value>=low && value<=high;
        }

        static Vector3 Gauge(int id,float value)
        {
            return Origin(Zone[id])+(id switch
            {
                Moisture=>new Vector3(-.38f,1.36f,-.193f)+
                    Quaternion.AngleAxis((.5f-value)*HumiditySweep,Vector3.forward)*Vector3.up*.244f,
                Heat=>new Vector3(-1.288f,1.02f+.62f*value,-.089f),
                Mist=>new Vector3(.551f,1.7f-.62f*value,-.226f),
                Blower=>new Vector3(1.302f,1.04f+.56f*value,-.177f),
                _=>new Vector3(.538f,1.02f+.35f*value,-.129f)
            });
        }

        void ShowDialBand(int focus,int held)
        {
            int id=held<0?focus:held==assistedGrip?held:-1;
            if(paused||!Hints||!trial.Guided||!trial.Assisted||!IsDial(id)||spot!=Zone[id])
            {
                if(dialBand)dialBand.enabled=false;
                return;
            }
            if(!dialBand)
            {
                dialBand=Art.Node(transform,"Current dial range",Vector3.zero).gameObject.AddComponent<LineRenderer>();
                amberBand=Art.Glow("FFC338");greenBand=Art.Glow("68FF90");
                dialBand.useWorldSpace=false;
                dialBand.numCapVertices=4;
                dialBand.numCornerVertices=1;
                dialBand.shadowCastingMode=ShadowCastingMode.Off;
                dialBand.receiveShadows=false;
                dialBand.lightProbeUsage=LightProbeUsage.Off;
                dialBand.reflectionProbeUsage=ReflectionProbeUsage.Off;
            }
            dialBand.enabled=true;
            bool met=InBand(id);
            var material=met?greenBand:amberBand;
            if(dialBand.sharedMaterial!=material)dialBand.sharedMaterial=material;
            var (low,high)=trial.DialBand(id);
            if(id==markedDial&&low==fromMark&&high==toMark)return;
            markedDial=id;fromMark=low;toMark=high;
            float a=low*.01f,b=high*.01f;
            // Keep a single-value target visible at either end of the gauge.
            if(high-low<3){a=Mathf.Max(0,a-.018f);b=Mathf.Min(1,b+.018f);}
            int n=id==Moisture?Mathf.Max(4,(high-low)/2):1;
            dialBand.positionCount=n+1;
            dialBand.widthMultiplier=id==Moisture?.018f:.021f;
            for(int i=0;i<=n;i++)dialBand.SetPosition(i,Gauge(id,Mathf.Lerp(a,b,i/(float)n)));
        }
    }
}
