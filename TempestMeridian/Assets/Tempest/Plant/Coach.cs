using UnityEngine;
using static Tempest.RainTrial;

namespace Tempest
{
    public sealed partial class Station
    {
        bool GuideSteps=>Hints && (training>0 || trial.Assistance>=3 || trial.Down || career.Order>=0 ||
            trial.Sandbox || trial.Needed>=0 || trial.Next==Pump ||trial.Next==Ignition);
        void NextClue()
        {
            if(trial.Sandbox||trial.Over||training>0||trial.First||trial.Respite>0)return;
            if(!Hints){career.HideHints=false;SaveProgress();}
            if(trial.HintLevel<3)trial.HintLevel++;
            Notify(DispatchText(trial.Next));
            
            sounds.Play("press");
        }
        string Clue()
        {
            if(trial.Crisis)return trial.HintLevel==1?RainTrial.Responses[trial.Incident]:RainTrial.Targets[trial.Incident];
            int i=trial.Task.Effect;
            return trial.HintLevel==1?Forecast.Clues[i]:Forecast.Recipes[i];
        }
        string DispatchText(int id)
        {
            var t=trial;
            if(t.Over)return t.Crisis?"Konec směny   /   "+t.ShiftScore+" bodů":Hint(id);
            if(t.Crisis&&t.Respite>0)return "Zkontroluj zásoby   /   Další výzva za "+Mathf.CeilToInt(t.Respite)+" s";
            if(LocalRunning&&id<0)return "Udrž počasí   "+Mathf.RoundToInt(t.LocalProgress*100)+" %";
            if(GuideSteps&&id>=0)return Hint(id);
            if(t.Crisis&&t.Progress>0)return "Stabilizace   "+Mathf.RoundToInt(t.Progress*100)+" %";
            if(t.Crisis)return t.HintLevel>0&&Hints&&t.HintLevel<3?trial.Site(t.IncidentSite)+"   /   "+Clue():t.Brief;
            if(t.Sandbox||t.First||id<0)return Hint(id);
            string site=trial.Site(t.GoalSite);
            if(t.HintLevel>0&&Hints)return site+"    /    "+Clue();
            return site+"    /    "+t.Brief;
        }
        static string Short(int id)=>id switch {
            Collar=>"Objímka   /   Otoč doprava",Door=>"Otevřít rozvaděč",Cartridge=>"Pojistka",Lead=>"Přívodní kabel",
            Ignition=>"Klíček   /   Otoč doprava",Cut=>"Vypínač přívodu",Cell=>"Baterie",Cool=>"Chladivo",Lamp=>"Svítilna",Spare=>"Náhradní modul",
            Wheel=>"Volant   /   Táhni do stran",Cover=>"Odklopit kryt",Safety=>"Odjistit výpusť",StopBar=>"STOP   /   Stáhni dolů",
            Jumper=>"Kabel cívek",Crate=>"Otevřít bednu",Unit=>"Zasunout modul",Wire=>"Napájení modulu",Pad=>"Vzít tablet",_=>""};
        static string Place(int id)=>id switch {
            0=>"Přejdi do vodárny",1=>"Přejdi do klimatické laboratoře",2=>"Přejdi do věže",3=>"Přejdi do města",
            4=>"Přejdi k rozvaděči proudu",5=>"Přejdi k radaru",_=>"Přejdi k výtahu"};
        string Hint(int id,bool onTablet=false)
        {
            var t=trial;int job=t.Job;
            if(t.Over)return t.Won?"Splněno   /   Další mise na tabletu":"Zkus to znovu na tabletu";
            if(!onTablet&&id>=0&&spot!=Zone[id])return Place(Zone[id]);
            if(id>=0&&Portable(id))return Short(id)+"   /   Přetáhni do kruhu";
            if(id==Wheel&&LocalRunning)return "Na radaru vyber „"+t.Site(t.LocalTarget)+"“";
            if(LocalRunning&&(id>=Heat&&id<=Blower||id==Charge))return Civic.Advice(t.LocalNeed);
            if(id==Wheel)return "Na mapě vyber   "+(t.GoalSite+1)+"   /   "+trial.Site(t.GoalSite);
            if(id==Crate&&t.Delivery<1)return "Přijíždí výtah";
            if(id==Pad)return "Továrna   /   Objednej "+Career.Modules[t.Needed];
            if(!career.Precise&&(id==Ignition||id==Gate||id==Collar))
                return id==Ignition?"Stiskni klíček nebo jím otoč":id==Gate?"Otevři ventil stiskem nebo otočením":"Zajisti objímku stiskem nebo otočením";
            if(id==Ignition)return xr?"Otoč klíčkem doprava":"Táhni klíčkem doprava";
            if(id==StopBar)return t.Harvest>=92?"Úroda "+Mathf.RoundToInt(t.Harvest)+" %   /   Stáhni STOP":"Příliš mnoho deště   /   Stáhni STOP";
            if(id>=Collar)return Short(id);
            if(id==Hose)return "Přetáhni hadici do modrého kruhu";
            if(id==Gate)return xr?"Otoč ventilem doprava":"Táhni červeným ventilem doprava";
            if(id==Pump&&!career.Precise)return t.Strokes<3?"Podrž pumpu nebo ji stlač   "+t.Strokes+" / 3":"Podrž pumpu a doplň vodu";
            if(id==Pump)return t.Strokes<3?"Stlač pumpu dolů   "+t.Strokes+" / 3":"Doplň vodu pumpou";
            if(id==Release)return "Stáhni střední páku dolů";
            if(t.Crisis&&id>=Heat&&id<=Blower)return Gesture[id].Split('•')[0]+"  /  "+RainTrial.Targets[t.Incident];
            if(t.Crisis&&id==Charge)return "Stáhni náboj pod 50 %";
            if(job>=20&&id>=Heat&&id<=Blower)return Gesture[id].Split('•')[0]+"  /  "+Forecast.Recipes[t.Task.Effect];
            if(id==Heat)return job==4||job==6||job==18?"Ochlaď vzduch pod 0 °C":job==16?"Zvedni teplotu na 30 °C":"Zvedni teplotu nad "+(job==0||job==7||job==8||job==9||job==10||job==15||job==17?"0":"10")+" °C";
            if(id==Moisture)return job==16?"Sniž vlhkost pod 35 %":job==2||job==13?"Sniž vlhkost pod 60 %":"Otoč kolem vlhkosti na 70–85 %";
            if(id==Mist)return t.Task.Effect==Forecast.Clear||t.Task.Effect==Forecast.Heat||t.Task.Effect==Forecast.Bow&&t.Sim.RainMemory>0||job==12||job==22?"Vytáhni řetěz pod 25 %":"Nastav řetězem 70–85 % mraků";
            if(id==Blower)return job==10?"Zvedni vítr na stupeň 9":job==0||job==11||job==18?"Sniž vítr na stupeň 2":job==8||job==15?"Vítr na stupeň 6":"Vítr na stupeň 7";
            if(id==Charge)return "Zvedni náboj na "+(job==10?"85":"60")+" %";
            if(t.First)
            {
                if(t.Sim.Scene[0]>.25f && t.Sim.Scene[0]<.64f)return "Slabý déšť   /   Přidej vlhkost";
                if(t.Sim.Scene[0]>.88f)return "Pole zaplavuješ   /   Stáhni STOP";
                return "Zavlažování   "+Mathf.RoundToInt(t.Harvest)+" %    /    Pak STOP";
            }
            if(t.Guided)
            {
                if(t.Task.Visit&&spot!=3)return "Pozoruj počasí z města";
                if(t.Task.Effect==Forecast.Bow&&t.Sim.Sunbow<=0)return "Po dešti vytvoř slunce";
                return trial.Site(t.GoalSite)+"    /    "+Mathf.FloorToInt(t.HoldTime)+" z "+t.Task.Seconds+" s";
            }
            if(spot==3)return Forecast.Cities[level]+"    /    "+Forecast.Dominant(t.Sim.ActiveMask);
            if(spot==4)return "Energie   "+Mathf.CeilToInt(t.Sim.Energy)+" kWh    /    Klíček dobíjí";
            if(spot==5)return "Směr    /    "+trial.Site(t.Sky.Target);
            if(spot==6)return "Objednej vybavení na tabletu";
            return spot==1?"Namíchej počasí a přejdi do věže":spot==0?"Voda   /   Stlač pumpu":"Páka spustí změnu   /   STOP ji ukončí";
        }
        void UpdateWatch(int focus)
        {
            if(Time.unscaledTime<refresh)return;
            WatchText=LocalRunning?Mathf.RoundToInt(trial.LocalProgress*100)+" %":trial.Sandbox?"":Mathf.RoundToInt(trial.Progress*100)+" %";
        }
    }
}
