using UnityEngine;
using static Tempest.RainTrial;

namespace Tempest
{
    public sealed partial class RainTrial
    {
        public const int PracticeSite=4; // Porto Luma, harbour
        public bool RadarLesson {get; private set;}
        public bool SteeringNow {get; private set;}
        public bool AimConfirmed=>!SteeringNow && TargetSet && Sky.Target==GoalSite;
        int previousSite;

        public void StartRadarPractice()
        {
            if(!Free || !Book.Started || Sim.Level!=0 || Down || RepairLesson)return;
            RadarLesson=true;
            SteeringNow=TargetSet=false;
            Sky.Aim((PracticeSite-1)*.2f);
            Sky.Center=Front.Sites[Sky.Target];
        }
        public void FinishRadarPractice()
        {
            if(!RadarLesson)return;
            RadarLesson=false;
            Book.RadarTrained=true;
            Save?.Invoke();
        }

        // Movement previews the beam on the relief. The sector only counts
        // after release. Losing tracking or opening a menu rolls back the turn.
        public void BeginSteering()
        {
            if(SteeringNow||!Allowed(Wheel))return;
            SteeringNow=true;
            previousSite=Sky.Target;
        }
        void CancelSteering()
        {
            if(!SteeringNow)return;
            Sky.Aim(previousSite*.2f);
            SteeringNow=false;
        }
        void ReleaseWheel()
        {
            if(!SteeringNow)return;
            if(Down||Over){CancelSteering();return;}
            SteeringNow=false;
            Sky.Aim(Sky.Target*.2f);
            if(Sky.Target==previousSite)return;
            TargetSet=true;
            if(!AimConfirmed)
            {
                Sound?.Invoke("ratchet");
                if(Assisted)Alert?.Invoke(WheelInstruction);
                return;
            }
            Sound?.Invoke("aim");
            if(RadarLesson)FinishRadarPractice();
            else if(Guided)Alert?.Invoke("Zaměřeno   /   "+Site(GoalSite));
        }

        public string TurnDirection=>Sky.Target<GoalSite?"doprava":"doleva";
        public string WheelInstruction=>Sky.Target==GoalSite?"Pusť volant":
            "Otoč "+TurnDirection+"   •   "+(GoalSite+1)+"  "+Site(GoalSite);
    }

    public sealed partial class Station
    {
        bool waitingForMap;
        // Re-use the real station, input paths and six-sector dial. No
        // practice job, timer, launch, payment or unlock is involved.
        void StartRadarLesson()
        {
            if(!career.Started||training!=0||InProgress||trial.RepairLesson)return;
            if(paused)OpenPage(-1);
            if(!trial.Free||level!=0||trial.Down)Begin(true,0);
            waitingForMap=false;
            trial.StartRadarPractice();
            boardDue=refresh=0;
            if(spot!=5)Travel(5);
        }
        void SkipRadarLesson()
        {
            if(!trial.RadarLesson)return;
            DropAll();
            trial.FinishRadarPractice();
            OpenPage(Home);
        }
        void RadarPrompt(int held)
        {
            var t=trial;
            phase.text="RADAR    /    ZAMĚŘ "+(t.GoalSite+1)+"   "+t.Site(t.GoalSite).ToUpperInvariant();
            if(spot!=5)
            {
                action.text=(xr?(career.LeftHand?"X":"A"):"Mezerník")+"   /   Přejdi k radaru";
                return;
            }
            if(held==Wheel)
            {
                int i=t.Sky.Target;
                bool hit=i==t.GoalSite;
                action.color=Hue(hit?Mint:Gold);
                action.text=(i+1)+"  "+t.Site(i)+"    /    "+(hit?"Pusť volant":"Otoč "+t.TurnDirection);
                return;
            }
            action.text=xr?"Drž úchop a otoč volant "+t.TurnDirection:
                "Táhni volant myší "+t.TurnDirection;
        }
    }
}
