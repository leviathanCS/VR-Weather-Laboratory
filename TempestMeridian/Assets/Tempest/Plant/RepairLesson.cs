using UnityEngine;
using static Tempest.RainTrial;

namespace Tempest
{
    public sealed partial class RainTrial
    {
        public bool RepairLesson {get; private set;}
        public bool Practising=>RepairLesson||RadarLesson;
        public bool ShowRepair=>RepairLesson || (Blackout&&!Over);

        // A drill uses the real fault, interlocks, sockets and ignition. It
        // runs only on an idle station and cannot consume a mission attempt.
        public void StartRepairPractice(int part)
        {
            if(!Free||!Book.Started||Practising||Down)return;
            switch(part)
            {
                case Cartridge:Sim.Breakdown(Forecast.Defect.Fuse);break;
                case Cell:Sim.Energy=0;Sim.Charging=false;break;
                case Cool:Sim.Breakdown(Forecast.Defect.Hot);break;
                case Spare:Sim.Breakdown(Forecast.Defect.Module,Forecast.Turbine);break;
                default:return;
            }
            Trouble();
            RepairLesson=Blackout;
            Sky.Blackout=Blackout;
        }

        public void EndRepairPractice()
        {
            if(!RepairLesson||Down)return;
            RepairLesson=false;
        }

        public int RepairStep=>Repair switch {Lamp=>1,Door=>2,Cut=>3,Ignition=>5,_=>4};
        public string FaultName=>Sim.Fault switch
        {
            Forecast.Defect.Fuse=>"PŘEPÁLENÁ POJISTKA",
            Forecast.Defect.Hot=>"PŘEHŘÁTÍ",
            Forecast.Defect.Module=>"VADNÝ MODUL",
            _=>Sim.Energy<2?"VYBITÁ BATERIE":"DÍL VYMĚNĚN"
        };

        public string RepairInstruction=>Repair switch
        {
            Lamp=>"Vpravo zapni svítilnu",
            Door=>"Zvedni madlo rozvaděče",
            Cut=>"Stáhni červený vypínač",
            Cartridge=>"Vlož žlutou pojistku",
            Cell=>"Vlož zelenou baterii",
            Cool=>"Zasuň modré chladivo",
            Spare=>"Zasuň fialový modul",
            Lead=>"Zapoj napájecí kabel",
            Ignition=>"Otoč klíčkem doprava",
            _=>"Generátor běží"
        };
    }

    public sealed partial class Station
    {
        const int RepairPage=21;
        static readonly int[] Drills={Cartridge,Cell,Cool,Spare};
        float repairSuccess,readyTime;
        bool PreparingDrill=>pendingStartup && career.Started && training==0;
        bool radarAfterRepair;
        Hand lampHand;

        Transform TorchGrip()
        {
            if(!trial.Torch||lampHand==null)return null;
            return lampHand.Active?lampHand.Grip:null;
        }

        void StartRepairLesson(int part,bool followWithRadar)
        {
            if(training!=0 || !career.Started || InProgress || trial.Practising)return;
            if(paused)OpenPage(-1);
            DropAll();
            if(!trial.Free || trial.Down)Begin(true,level);
            waitingForMap=false;
            radarAfterRepair=followWithRadar;
            repairSuccess=0;
            trial.StartRepairPractice(part);
            boardDue=refresh=messageUntil=0;
            if(spot!=4||closeUp)Travel(4);
        }

        void UpdateRepairLesson(float dt)
        {
            if(PreparingDrill)
            {
                // Let the first successful start register before the practice trip.
                readyTime+=dt;
                if(readyTime>=1.55f)
                {
                    pendingStartup=false;
                    SaveProgress();StartRepairLesson(Cartridge,true);
                }
                return;
            }
            if(!trial.RepairLesson || trial.Down)return;
            if(repairSuccess==0)
            {
                sounds.Play("success");
                boardDue=refresh=messageUntil=0;
            }
            repairSuccess+=dt;
            if(repairSuccess>=1.2f)FinishRepairLesson(false);
        }

        void FinishRepairLesson(bool skip)
        {
            if(!trial.RepairLesson || !skip&&trial.Down)return;
            DropAll();
            if(skip)
            {
                career.RepairTrained=true;
                Begin(true,level);
            }
            else trial.EndRepairPractice();
            boardDue=refresh=messageUntil=0;
            if(radarAfterRepair)StartRadarLesson();
            else if(skip)OpenPage(Home);
            else waitingForMap=true;
        }

        void RepairPrompt(int held)
        {
            if(PreparingDrill)
            {
                phase.text="GENERÁTOR BĚŽÍ";
                action.text="Čeká tě cvičný výpadek";
                action.color=Hue(Mint);
                return;
            }
            int id=trial.Repair;
            if(id<0)
            {
                phase.text="OPRAVENO";
                action.text="Generátor běží";
                action.color=Hue(Mint);
                return;
            }
            phase.text=(trial.RepairLesson?"NÁCVIK  "+trial.RepairStep+"/5":"VÝPADEK")+"    /    "+trial.FaultName;
            phase.color=Hue(trial.RepairLesson?Aqua:Gold);
            if(spot!=4)
            {
                action.text=(xr?(career.LeftHand?"X":"A"):"Mezerník")+"   /   Přejdi k rozvaděči";
                return;
            }
            if(held==id && Portable(id))
            {
                bool placed=trial.Loose==Target(id);
                action.color=Hue(placed?Mint:Gold);
                action.text=placed?"Pusť součástku":"Přesuň díl do modrého kruhu";
            }
            else if(held==id && trial.ReadyToRelease(id))
            {
                action.color=Hue(Mint);
                action.text=xr?"Pusť úchop":"Pusť tlačítko myši";
            }
            else action.text=trial.RepairInstruction;
        }
    }
}
