using UnityEngine;
using static Tempest.RainTrial;

namespace Tempest
{
    // One release clock drives the tactile response, the contactors, the
    // shutter reaction, the pressure jets and the desktop-only camera impulse.
    public sealed partial class Station
    {
        Hand firingHand;
        RainTrial firingTrial;
        int firingStage;
        Vector3 previewDisplacement;
        static readonly float[] Impulses={ContactAt(0),ContactAt(1),ContactAt(2),ContactAt(3),ContactAt(4),ContactAt(5),
            ImpactAt,ImpactAt+.20f,ImpactAt+.40f};
        static readonly float[] Strengths={.115f,.145f,.18f,.215f,.27f,.32f,.68f,.32f,.13f};

        void StartDischarge(Hand hand)
        {
            firingHand=hand;
            firingTrial=trial;
            firingStage=0;
            hand.Pulse(.60f,.069f);
        }
        void ReleaseFeedback(float dt)
        {
            if(firingTrial==null)return;
            if(firingTrial!=trial||!trial.Sim.Applied||trial.Down||trial.Over||
               transition>0||paused||!aligned||hapticsSuspended||spot==3)
            {
                firingTrial=null;
                return;
            }
            if(dt<=0)return;
            int stage=-1;
            // Do not play a backlog of taps after a dropped frame.
            while(firingStage<Impulses.Length&&trial.ReleaseTime>=Impulses[firingStage])stage=firingStage++;
            if(stage>=0)
            {
                float force=Strengths[stage];
                firingHand.Pulse(force,stage==ContactCount?.089f:stage>ContactCount?.052f:.033f);
                if(stage>=ContactCount-1)
                    hands[firingHand==hands[0]?1:0].Pulse(force*.68f,stage==ContactCount?.077f:.041f);
            }
            if(firingStage==Impulses.Length)firingTrial=null;
        }

        // Camera translation exists only in the non-XR preview. Apply it
        // after interaction and remove the exact offset before the next poll.
        static Vector3 DesktopImpulse(float clock,bool inVR,bool steady)
        {
            if(inVR||steady)return Vector3.zero;
            float t=clock-ImpactAt;
            if(t<0||t>=.48f)return Vector3.zero;
            float k=Mathf.Exp(-8.1f*t)*(1-Mathf.SmoothStep(0,1,(t-.28f)*5));
            return new Vector3(.009f*Mathf.Sin(62*t),.016f*Mathf.Sin(83*t+.2f),-.022f*Mathf.Cos(53*t))*k;
        }
        void RestorePreview()
        {
            if(previewDisplacement.sqrMagnitude==0)return;
            if(Eye&&!xr)Eye.transform.position-=previewDisplacement;
            previewDisplacement=Vector3.zero;
        }
        void PreviewImpact()
        {
            if(xr||paused||trial==null||!Eye||spot!=2||transition>0)return;
            previewDisplacement=DesktopImpulse(trial.ReleaseTime,xr,career.SteadyView);
            if(previewDisplacement.sqrMagnitude>0)Eye.transform.position+=previewDisplacement;
        }
    }
}
