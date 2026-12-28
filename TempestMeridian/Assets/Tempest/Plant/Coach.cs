using UnityEngine;
using static Tempest.RainTrial;

namespace Tempest
{
    public sealed partial class Station
    {
        // Repairs are physical tasks, even for an operator who wants to solve the
        // weather recipe without guidance.
        bool GuideSteps=>training>0 || !career.Started || trial.Down || career.Order>=0 ||
            trial.Needed>=0 || trial.Next==Pump || trial.Next==Ignition ||
            (Hints && trial.Assisted);
        void NextClue()
        {
            if(!trial.Guided || training>0 || level==0)return;
            bool enable=trial.HintLevel==0 || !Hints;
            if(enable && !Hints){career.HideHints=false;SaveProgress();}
            trial.HintLevel=enable?1:0;
            Notify(enable?DispatchText(trial.Next):"Nápověda vypnuta");
            sounds.Play("press");
        }
        string TabletKey=>xr?"B / Y":"T";
        string DispatchText(int id)
        {
            var t=trial;
            if(t.Over || GuideSteps && id>=0 || !t.Guided)return Hint(id);
            if(t.NeedsTrim&&id>=Heat&&id<=Blower)
                return spot==1?t.Advice:"Klima   /   "+t.Objective;
            if(id<0 || t.AwaitingStop)return Hint(id);
            // The operator always knows the destination and current goal.
            // Highlighting the exact controls is optional outside Porto Luma.
            return trial.Site(t.GoalSite)+"   /   "+t.Objective;
        }
        static string Short(int id)=>id switch {
            Collar=>"Objímka   /   Otoč doprava",Door=>"Zvedni madlo rozvaděče",Cartridge=>"Pojistka",Lead=>"Přívodní kabel",
            Ignition=>"Klíček   /   Otoč doprava",Cut=>"Stáhni vypínač dolů",Cell=>"Baterie",Cool=>"Chladivo",Lamp=>"Zapni svítilnu",Spare=>"Náhradní modul",
            RadarTarget=>"Vyber místo na radaru",Cover=>"Zvedni žlutý kryt",Safety=>"Stiskni pojistku výpusti",StopBar=>"STOP   /   Stáhni dolů",
            Jumper=>"Kabel cívek",Crate=>"Zvedni víko bedny",Unit=>"Modul",Wire=>"Napájení modulu",_=>""};
        static string Place(int id)=>id switch {
            0=>"Přejdi do vodárny",1=>"Přejdi do laboratoře",2=>"Přejdi do věže",3=>"Přejdi do města",
            4=>"Přejdi k rozvaděči",5=>"Přejdi k radaru",_=>"Přejdi do obchodu"};
        string Hint(int id,bool onTablet=false)
        {
            var t=trial;
            if(t.Over)return TabletKey+(t.Won?"   /   Vyber další misi":"   /   Zkus misi znovu");
            if(!onTablet&&id>=0&&spot!=Zone[id])return Place(Zone[id]);
            if(t.AtRest(id)&&id!=t.Moving)return xr?ApproachKey+"   /   Zvedni díl":"Zvedni odložený díl";
            if(t.ShowRepair && id==t.Repair)return t.RepairInstruction;
            if(id==Market && t.Needed>=0)return "V obchodě kup "+Career.Modules[t.Needed];
            if(id>=0&&Portable(id))return Short(id)+"   /   Přetáhni do kruhu";
            if(id==Crate&&t.Delivery<1)return "Přijíždí zásilka";
            if(id==Safety&&xr)return DirectOnly?"Zatlač prstem na pojistku":"Zmáčkni pojistku prstem nebo spouští";
            if(id==Ignition)return xr?"Otoč klíčkem doprava":"Táhni klíčkem doprava";
            if(t.Playground&&id==RadarTarget)return "Vyber místo na radaru";
            if(id==RadarTarget || id==StopBar || id>=Heat && id<=Blower || id==Charge)return t.Advice;
            if(id>=Collar)return Short(id);
            if(id==Hose)return "Přetáhni hadici do modrého kruhu";
            if(id==Gate)return xr?"Otoč ventilem doprava":"Táhni červeným ventilem doprava";
            if(id==Pump)return t.Strokes<3?"Stlač pumpu   "+t.Strokes+" / 3":"Doplň vodu pumpou";
            if(id==Release)return "Stáhni prostřední páku";
            if(t.Guided)
            {
                if(t.First)return "Závlaha   "+Mathf.FloorToInt(t.Harvest)+" %    /    Cíl "+HarvestTarget+" %";
                if(t.Task.Visit&&spot!=3)return "Pozoruj počasí z města";
                return t.Objective;
            }
            if(InStore && !onTablet)return ShopPrompt();
            if(t.Playground)return t.Sim.Applied?"Počasí zastavíš pákou STOP":
                spot==5?"Dotkni se místa na radaru":spot==2?!t.Uncovered?"Odklop kryt výpusti":!t.Armed?"Stiskni pojistku":"Stáhni páku":
                "Nastav počasí v laboratoři";
            return TabletKey+"   /   Vyber misi na mapě";
        }
        void UpdateWatch()
        {
            if(Time.unscaledTime<refresh)return;
            var t=trial;
            int held=hands[0].Held>=0?hands[0].Held:hands[1].Held;
            if(held==Hose||Portable(held))
            {
                bool engaged=held==Hose?t.Nozzle==Port:t.Loose==Target(held);
                WatchText=held==Jumper&&t.Coil?"Odpoj tahem":engaged?"Pusť úchop":held==Hose?"Hadice":Short(held);
            }
            else if(held>=Heat&&held<=Blower||held==Charge)
            {
                int value=t.Sensor(held==Charge?4:held-Heat);
                WatchText=held==Heat?Forecast.Degrees(value)+" °C":
                    (held==Mist?"Mraky":held==Blower?"Vítr":held==Charge?"Náboj":"Vlhkost")+" "+value+" %";
            }
            else if(held==Release&&t.ReleaseBlocked)WatchText="Blokováno";
            else if(held==Release||held==StopBar)WatchText=t.ReadyToRelease(held)?(held==Release?"Spuštěno":"Zastaveno"):"Táhni dolů";
            else if(held==Gate)WatchText=Mathf.RoundToInt(t.Valve*100)+" %";
            else if(t.Over)WatchText=t.Won?"Splněno":"Konec mise";
            else if(spot==3)WatchText=career.LeftHand?"X  Zpět do věže":"A  Zpět do věže";
            else if(spot==2&&pendingIsland>=0)WatchText="B / Y  Mise";
            else if(t.Next>=0&&Zone[t.Next]!=spot&&(GuideSteps||t.Guided))
                WatchText=(career.LeftHand?"X  ":"A  ")+Names[Zone[t.Next]];
            else if(t.ShowRepair)WatchText=t.Repair<0?"Opraveno":t.Repair==Ignition?"Start":t.Repair==Cut?"Odpojit":t.Repair==Door?"Otevřít":t.Repair==Lamp?"Svítilna":Short(t.Repair);
            else if(t.RadarLesson||t.Guided&&t.Next==RadarTarget)WatchText=t.Site(t.GoalSite);
            else if(GuideSteps&&t.Next>=0)
                WatchText=t.Next switch {
                    Hose=>"Připoj hadici",Collar=>"Otoč objímku",Gate=>"Otevři ventil",Pump=>"Stlač pumpu",
                    Heat=>"Teplota",Moisture=>"Vlhkost",Mist=>"Oblačnost",Blower=>"Vítr",Charge=>"Náboj",
                    Cover=>"Zvedni kryt",Safety=>"Stiskni pojistku",Release=>"Stáhni páku",StopBar=>"Stáhni STOP",
                    Door=>"Zvedni madlo",Ignition=>"Otoč klíčkem",Cut=>"Vypni proud",Market=>"Obchod",
                    Crate=>"Otevři bednu",Unit=>"Zasuň modul",Wire=>"Zapoj modul",_=>Short(t.Next)};
            else if(t.Playground)WatchText=t.Site(t.Sky.Target);
            else if(t.Free)WatchText=career.Started?"B / Y  Mise":"Vodárna";
            else if(t.AwaitingStop)WatchText="STOP";
            else if(t.NeedsTrim)WatchText=t.Advice.Replace("Za chodu   /   ","");
            else if(t.First&&t.Sim.Applied)WatchText="Cíl 90 %";
            else if(t.Timed)WatchText=Mathf.FloorToInt(t.First?t.Harvest:t.Progress*100)+" %";
            else WatchText=t.Site(t.GoalSite);
        }
    }
}
