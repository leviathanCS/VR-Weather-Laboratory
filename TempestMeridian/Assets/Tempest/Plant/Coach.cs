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
            if(id<0 || t.AwaitingStop)return Hint(id);
            // The operator always knows the destination and current goal.
            // Highlighting the exact controls is optional outside Porto Luma.
            return trial.Site(t.GoalSite)+"   /   "+t.Objective;
        }
        static string Short(int id)=>id switch {
            Collar=>"Objímka   /   Otoč doprava",Door=>"Zvedni madlo rozvaděče",Cartridge=>"Pojistka",Lead=>"Přívodní kabel",
            Ignition=>"Klíček   /   Otoč doprava",Cut=>"Stáhni vypínač dolů",Cell=>"Baterie",Cool=>"Chladivo",Lamp=>"Zapni svítilnu",Spare=>"Náhradní modul",
            Wheel=>"Otoč volantem",Cover=>"Zvedni žlutý kryt",Safety=>"Stiskni pojistku výpusti",StopBar=>"STOP   /   Stáhni dolů",
            Jumper=>"Kabel cívek",Crate=>"Zvedni víko bedny",Unit=>"Modul",Wire=>"Napájení modulu",Pad=>"Vzít tablet",_=>""};
        static string Place(int id)=>id switch {
            0=>"Přejdi do vodárny",1=>"Přejdi do laboratoře",2=>"Přejdi do věže",3=>"Přejdi do města",
            4=>"Přejdi k rozvaděči",5=>"Přejdi k radaru",_=>"Přejdi do obchodu"};
        string Hint(int id,bool onTablet=false)
        {
            var t=trial;
            if(t.Over)return TabletKey+(t.Won?"   /   Vyber další misi":"   /   Zkus misi znovu");
            if(!onTablet&&id>=0&&spot!=Zone[id])return Place(Zone[id]);
            if(t.ShowRepair && id==t.Repair)return t.RepairInstruction;
            if(id==Market && t.Needed>=0)return "V obchodě kup "+Career.Modules[t.Needed];
            if(id>=0&&Portable(id))return Short(id)+"   /   Přetáhni do kruhu";
            if(id==Crate&&t.Delivery<1)return "Přijíždí výtah";
            if(id==Ignition)return xr?"Otoč klíčkem doprava":"Táhni klíčkem doprava";
            if(id==Wheel || id==StopBar || id>=Heat && id<=Blower || id==Charge)return t.Advice;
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
            return TabletKey+"   /   Vyber misi na mapě";
        }
        void UpdateWatch()
        {
            if(Time.unscaledTime<refresh)return;
            var t=trial;
            if(t.Over)WatchText=t.Won?"Splněno":"Konec mise";
            else if(t.ShowRepair)WatchText=t.Repair<0?"Opraveno":t.Repair==Ignition?"Start":t.Repair==Cut?"Odpojit":t.Repair==Door?"Otevřít":t.Repair==Lamp?"Svítilna":Short(t.Repair);
            else if(t.RadarLesson)WatchText=t.Site(t.GoalSite);
            else if(t.Free)WatchText=career.Started?"Voda":"Vodárna";
            else if(t.AwaitingStop)WatchText="STOP";
            else if(t.Timed)WatchText=Mathf.FloorToInt(t.First?t.Harvest:t.Progress*100)+" %";
            else WatchText=t.Site(t.GoalSite);
        }
    }
}
