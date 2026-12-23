using UnityEngine;

namespace Tempest
{
    // Natural fronts and player-made weather have separate sources. Stopping the
    // machine never clears a natural hazard or counts as a successful response.
    public sealed partial class RainTrial
    {
        public bool Crisis;
        public bool Sandbox=>Free&&!Crisis;
        public int HintLevel,SelfBonus;
        public int IncidentSite, Incident, Wave, Saved, Lives, ShiftScore;
        public float TimeLeft,ShiftTime,Respite;
        float burstAge=8, incidentAge, counter, ambientAge;
        int previous=-1, ambientSector, ambientType;
        System.Random random;
        public static readonly string[] Calls={
            "Farmám usychá úroda. Dnes musí náměstí zůstat suché.",
            "Festival začíná. Potřebujeme prosluněné náměstí.",
            "Trhovci hledají stín. Stánky ale nesmí zmoknout.",
            "Nad přístavem má po přeháňce zazářit duha.",
            "Na svahu chystají Vánoce. Chybí bílá pokrývka.",
            "Turbíny stojí. Obnov dodávky do města.",
            "Horská služba cvičí v extrémním větru a sněhu.",
            "Lanovka čeká na jarní déšť. Ověř ho z ulice.",
            "U bulváru potřebujeme zachytit blesky.",
            "Správce fontán žádá zkoušku povodňových zábran.",
            "U věží testují odolnost proti tornádu.",
            "Vrať městu klid, slunce a nízkou hladinu. Ověř v ulicích.",
            "Závod v přístavu čeká na silný vítr bez deště.",
            "Pláž u laguny potřebuje stín bez deště. Ověř z ulice.",
            "Fotografové čekají na duhu nad přístavem.",
            "V laguně potřebujeme blesky bez tornáda.",
            "Na pile musí dřevo rychle uschnout. Pozor na oheň.",
            "U pily hoří sklad. Přivolej déšť a dohlédni na zásah v ulicích.",
            "Na závody připrav sníh na horách. Vyhni se vánici.",
            "Diváci čekají na duhu. Sleduj ji z města.",
            "Z posledního osiva musí vzejít úroda. Potřebujeme déšť.",
            "Sklízíme dnes. Můžeš zajistit slunce a přijet na kontrolu?",
            "Blíží se kroupy. Odveď je silným suchým větrem.",
            "Jablka se pálí na větvích. Zakryj sad mraky bez deště.",
            "Studna je prázdná. Přiveď déšť k oáze.",
            "Pro čerpadla potřebujeme slunce nad panely.",
            "Písek zasypává cestu. Zastav ho deštěm a přijeď.",
            "Ve stínu je o deset stupňů méně. Pošli mraky bez deště.",
            "Děti zůstaly ve škole. Silným větrem odnes smog z údolí.",
            "Zachytíme blesky z bouřky. Nemocnice potřebuje proud.",
            "Chladiče ztrácejí vodu. Přiveď déšť.",
            "Zkontroluj z ulice duhu. Čidlo v mlze nefunguje.",
            "Led praská. Zasněž přístup k základně.",
            "Bez turbín zhasne maják. Potřebujeme silný vítr.",
            "Prověř vysílač v podmínkách vánice.",
            "Posádka čeká na jasnou oblohu. Ověř přistání z města.",
            "Láva zapálila trávu na pobřeží. Pošli déšť.",
            "Popel ucpává filtry. Odveď ho silným větrem.",
            "Přesměruj blesky z bouřky do jímky u kráteru.",
            "Propojení potvrdí duha po dešti. Sleduj ji z města."};
        public static readonly string[] Threats={"Bouřka","Mráz","Sucho","Bezvětří","Povodeň"};
        public static readonly string[] Responses={"Rozpusť mraky a utiš vítr.","Přiveď teplé slunce.","Zavlaž půdu mírným deštěm.","Roztoč turbíny bez srážek.","Vysuš břehy sluncem bez mraků."};
        public static readonly string[] Targets={"Slunce, vítr do 30 %","Slunce, nejméně 20 °C","Déšť, vlhkost a mraky 65–85 %","Vítr od 70 %, bez srážek","Slunce, aspoň 25 °C a vlhkost do 35 %"};
        public int Assistance=>Job==0&&!Free?3:HintLevel;
        public string Brief=>Crisis?Respite>0?"Přestávka   /   Doplň zásoby":Threats[Incident]+"   /   "+Site(IncidentSite):
            Free?"Volná hra":Calls[Job];
        public void StartShift(int seed)
        {
            if(!Free)return;
            Crisis=true;random=new System.Random(seed);Wave=Saved=ShiftScore=0;Lives=3;
            ShiftTime=Respite=0;NextIncident();
        }
        void NextIncident()
        {
            int n=random.Next(5); if(n==previous)n=(n+1+random.Next(4))%5;
            Incident=previous=n;IncidentSite=n==3?1:n==2?0:n==4?5:random.Next(6);
            Wave++;TimeLeft=Mathf.Max(48,116-6*(Wave-1));
            if(Wave%4==0 && !Down) { Sim.Breakdown(Forecast.Defect.Fuse); TimeLeft+=38; }
            counter=incidentAge=Progress=0;
            TargetSet=false;HintLevel=0;
            Alert?.Invoke(Brief);
        }
        bool CounterWeather
        {
            get
            {
                if(Down||!Sim.Applied||Sim.Transition>0||Sky.Target!=IncidentSite||!TargetSet)return false;
                Vector2 v=Front.Sites[IncidentSite];
                if(Sky.Weight(v.x,v.y)<.64f)return false;
                bool sun=Forecast.Has(Sim.ActiveMask,Forecast.Clear);
                bool rain=Forecast.Has(Sim.ActiveMask,Forecast.Rain);
                int heat=Forecast.Degrees(Sim.Live[0]);
                return Incident switch {
                    0=>sun&&Sim.Live[3]<=30,
                    1=>sun&&heat>=20,
                    2=>rain&&Sim.Live[1]>=65&&Sim.Live[1]<=85&&Sim.Live[2]>=65&&Sim.Live[2]<=85&&Sim.Live[4]<50,
                    3=>Forecast.Has(Sim.ActiveMask,Forecast.Gale)&&!rain&&!Forecast.Has(Sim.ActiveMask,Forecast.Snow),
                    _=>sun&&heat>=25&&Sim.Live[1]<=35};
            }
        }
        int ResponseHint
        {
            get
            {
                if(Respite>0||CounterWeather)return -1;
                if(!TargetSet||Sky.Target!=IncidentSite)return Wheel;
                int h=Forecast.Degrees(Sim.Dial[0]),wet=Sim.Dial[1],cloud=Sim.Dial[2],wind=Sim.Dial[3];
                if(Incident==2)
                {
                    if(h<=0)return Heat;
                    if(wet<65||wet>85)return Moisture;
                    if(cloud<65||cloud>85)return Mist;
                    if(Sim.Dial[4]>=50)return Charge;
                }
                else if(Incident==3)
                { if(wind<70)return Blower;if(cloud>=60&&wet>=60)return Mist; }
                else
                {
                    if(h<(Incident==1?20:Incident==4?25:10))return Heat;
                    if(cloud>25)return Mist;
                    if(Incident==4&&wet>35)return Moisture;
                    if(Incident==0&&wind>30)return Blower;
                }
                return !Uncovered&&!Armed?Cover:!Armed?Safety:Release;
            }
        }
        void Natural(int sector,float scale,float rain,float snow,float wind,float thunder)
        {
            Sky.NativeCenter=Front.Sites[sector]+new Vector2(1.7f*(1-scale),3.7f*(1-scale));
            Sky.WildRain=scale*rain; Sky.WildSnow=scale*snow; Sky.WildWind=scale*wind; Sky.WildThunder=scale*thunder;
            Sky.Thunder=Mathf.Max(Sky.Thunder,Sky.WildThunder);
            Sky.Sun*=1-.47f*scale*(rain+snow);
        }
        void LocalWeather(float dt)
        {
            ambientAge+=dt;
            // Each incident exists independently of the generator. Delivering
            // the requested weather weakens the front over the target.
            if(!Free)
            {
                float strength=(.72f+.19f*Mathf.Sin(ambientAge*.28f))*(1-Progress);
                if(Job==8||Job==38||Job==39)
                {
                    Natural(GoalSite,strength,.73f,0,.92f,.85f);return;
                }
                if(Job==6||Job==34){Natural(GoalSite,strength,0,.85f,.88f,0);return;}
                if(Job==15||Job==22||Job==26||Job==28||Job==37)
                {
                    Natural(GoalSite,strength,Job==15?.85f:0,0,.82f,Job==15?.54f:0);
                    if(strength>.18f)
                    {
                        int eventId=Job==15?Phenomena.Hurricane:Job==22?Phenomena.Hail:Job==26?Phenomena.Sandstorm:Job==28?Phenomena.Fog:Phenomena.Ash;
                        Sky.Phenomena|=1<<eventId;
                    }
                    return;
                }
            }
            float age=ambientAge%86;
            int index=(int)(ambientAge/86);
            ambientSector=(Job+2+index*5)%6;
            if(ambientSector==GoalSite)ambientSector=(ambientSector+1)%6;
            ambientType=(Job+index)%3;
            float a=Mathf.Clamp01(Mathf.Min((age-10)/11,(66-age)/14));
            Natural(ambientSector,a,ambientType==0?.79f:0,ambientType==1?.84f:0,ambientType==2?.91f:.3f,0);
        }
        void RunShift(float dt)
        {
            if(!Crisis)
            {
                if(Book.Wild)LocalWeather(dt);
                else Natural(0,0,0,0,0,0);
                return;
            }
            ShiftTime+=dt;
            if(Respite>0)
            {
                Respite=Mathf.Max(0,Respite-dt);
                if(Respite<=0)NextIncident();
                return;
            }
            incidentAge+=dt;TimeLeft=Mathf.Max(0,TimeLeft-dt);
            counter=CounterWeather?counter+dt:0; Progress=Mathf.Clamp01(counter/5);
            float a=Mathf.Clamp01(.26f+incidentAge/11)*(1-Progress);
            Natural(IncidentSite,a,Incident==0?.88f:Incident==4?.98f:0,Incident==1?.94f:0,
                Incident==0?.91f:Incident==1?.55f:0,Incident==0?.88f:0);
            if(Incident==4)Sky.Flood=Mathf.Max(Sky.Flood,a*.90f);
            if(Incident==2)Sim.Dryness=Mathf.Clamp01(Sim.Dryness+dt*a*.42f);
            if(Incident==3)Sky.Wind*=1-.86f*a;
            if(Progress<1&&TimeLeft>0)return;
            Sim.Stop();Sky.Disperse();Natural(0,0,0,0,0,0);
            if(Progress>=1)
            {
                Saved++;int credit=35+Wave*4;Book.Credits+=credit;Earned+=credit;
                ShiftScore+=250+Mathf.RoundToInt(TimeLeft)*3+Wave*40+(3-HintLevel)*30;
                Sound?.Invoke("success");Alert?.Invoke("Zásah dokončen   /   +"+credit+" kreditů");
            }
            else
            {
                Lives--;Sound?.Invoke("error");Alert?.Invoke("Čas vypršel   /   Zbývá pokusů "+Lives);
            }
            Book.ShiftRecord=Mathf.Max(Book.ShiftRecord,ShiftScore);Book.ShiftBest=Mathf.Max(Book.ShiftBest,Saved);
            FinalScore=ShiftScore;Save?.Invoke();
            if(Lives==0){Failed=true;return;}
            Progress=0;Respite=7;
        }
    }
}
