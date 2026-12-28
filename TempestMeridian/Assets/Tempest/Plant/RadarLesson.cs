using UnityEngine;
using static Tempest.RainTrial;

namespace Tempest
{
    public sealed partial class RainTrial
    {
        public const int PracticeSite=4; // Porto Luma, harbour
        public bool RadarLesson {get; private set;}
        public bool AimConfirmed=>TargetSet && Sky.Target==GoalSite;

        public void StartRadarPractice()
        {
            if(!Free || Playground || !Book.Started || Sim.Level!=0 || Down || RepairLesson)return;
            RadarLesson=true;
            TargetSet=false;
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

        // The relief, the nameplates and the upper display share this path.
        // Hover alone never changes the weather. Validate before mutating the front.
        public bool SelectSite(int index)
        {
            if(index<0||index>=Front.Sites.Length||!Allowed(RadarTarget))return false;
            if(TargetSet&&Sky.Target==index)return false;
            Sky.Aim(index*.2f);
            TargetSet=true;
            bool matched=AimConfirmed;
            Sound?.Invoke(matched?"aim":"ratchet");
            if(matched&&RadarLesson)FinishRadarPractice();
            else if(Guided&&matched)Alert?.Invoke("Zaměřeno   /   "+Site(index));
            else if(Assisted&&!matched)Alert?.Invoke(RadarInstruction);
            return true;
        }

        public string RadarInstruction=>"Vyber na radaru   /   "+Site(GoalSite);
    }

    public sealed partial class Station
    {
        bool waitingForMap;
        // Re-use the real station, input paths and six radar sites. No
        // practice job, timer, launch, payment or unlock is involved.
        void StartRadarLesson()
        {
            if(!career.Started||training!=0||InProgress||trial.RepairLesson)return;
            if(paused)OpenPage(-1);
            if(!trial.Free||trial.Playground||level!=0||trial.Down)Begin(true,0);
            waitingForMap=false;
            trial.StartRadarPractice();
            boardDue=refresh=0;
            if(spot!=5||xr)Travel(5);
        }
        void SkipRadarLesson()
        {
            if(!trial.RadarLesson)return;
            DropAll();
            trial.FinishRadarPractice();
            OpenPage(Home);
        }
        void RadarPrompt()
        {
            var t=trial;
            phase.text="RADAR    /    ZAMĚŘ "+(t.GoalSite+1)+"   "+t.Site(t.GoalSite).ToUpperInvariant();
            if(spot!=5)
            {
                action.text=(xr?(career.LeftHand?"X":"A"):"Mezerník")+"   /   Přejdi k radaru";
                return;
            }
            action.text=!xr?"Klikni na místo nebo jeho název":
                instruments.CloseRadar?"Klepni nebo stiskni spoušť u cíle":
                (DirectOnly?"":"Spoušť vybere. ")+(career.LeftHand?"X":"A")+" přiblíží na dotyk.";
        }
    }
}
