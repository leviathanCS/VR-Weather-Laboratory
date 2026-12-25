using System;
using UnityEngine;

namespace Tempest
{
    // One persistent profile links two otherwise independent control rooms.
    [Serializable]
    public sealed class Workshop
    {
        public int credits, discoveries, upgrades, chapters, installed, highScore;
        public bool commissioned;
        public bool Found(int i) => (discoveries & (1<<i))!=0;
        public bool Own(int i) => (upgrades & (1<<i))!=0;
        public int Count { get { int n=0; for(int i=0;i<Forecast.Events.Length;i++) if(Found(i)) n++; return n; } }
    }

    [Serializable]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class Forecast
    {
        public const int Temp=0,Humidity=1,Cloud=2,Wind=3,Field=4;
        public const int Frost=0,Turbine=1,Ion=2,Rotor=3;
        public const int Clear=0,Overcast=1,Rain=2,Gale=3,Snow=4,Blizzard=5,Storm=6,Flood=7,Tornado=8,Bow=9,Heat=10;
        public const int Fuse=0,PowerCable=1,WaterCell=2,Battery=3,Coolant=4;
        public static readonly string[] Cities={"Porto Luma","Bílý štít","Nova City","Solis","Borov","Green Valley","Aridia","Iron District","Polaris","Vulkan"};
        public static readonly string[] Difficulty={"Lehká","Střední","Těžká","Expert","Mistr","Expert","Mistr","Mistr","Legenda","Legenda"};
        public static readonly string[] Tech={"Mráz","Turbína","Ionizátor","Rotor"};
        public static readonly int[] UnlockAt={4,5,8,10};
        public static readonly string[] Gear={"Větší nádrž","Silnější baterie","Přesné senzory","Rychlý generátor"};
        public static readonly int[] Prices={180,220,260,340};
        public static readonly string[] Benefits={"+ 60 litrů vody","+ 60 kWh energie","Předpověď před spuštěním a přesnější kroky","Dvakrát rychlejší náběh počasí"};
        public static readonly string[] Events=Phenomena.Append(new[]{"Slunečno","Zataženo","Déšť","Vichřice","Sněžení","Vánice","Bouřka","Povodeň","Tornádo","Duha","Vedro"},Phenomena.Events);
        public static readonly string[] Recipes=Phenomena.Append(new[]{
            "Aspoň 10 °C a oblačnost do 25 %.",
            "Oblačnost alespoň 65 %, vlhkost pod 60 %.",
            "Nad nulou, vlhkost i oblačnost od 60 %.",
            "Vítr od 70 % s připojenou turbínou.",
            "Nejvýše 0 °C, vlhkost i oblačnost od 60 %.",
            "Při sněžení přidej vítr alespoň na 65 %.",
            "Déšť, vítr od 45 % a pole od 50 %.",
            "Udržuj vydatný déšť. Sleduj hladinu řeky.",
            "Při bouřce přidej vítr na 85 % a pole na 80 %.",
            "Alespoň 2 s deště, pak do 35 s spusť slunečno.",
            "Aspoň 30 °C, vlhkost do 35 %, oblačnost do 25 %."
        },Phenomena.Recipes);
        public static readonly string[] Clues=Phenomena.Append(new[]{
            "Nech prosvitnout slunce.","Hodně mraků bez srážek.","Vlhký vzduch potřebuje mraky.",
            "Roztoč turbíny naplno.","Voda pod bodem mrazu.","Spoj sníh s větrem.",
            "Nabij vzduch při dešti.","Vydatný déšť potřebuje čas.","Spoj rotaci a bouřku.",
            "Po dešti vysvitne slunce.","Najdi suché letní maximum."
        },Phenomena.Clues);
        public sealed class Order
        {
            public readonly string Name,Goal;
            public readonly int Effect,Seconds;
            public readonly bool Visit;
            public Order(string name,string goal,int effect,int duration,bool visit=false)
            { Name=name;Goal=goal;Effect=effect;Seconds=duration;Visit=visit; }
        }
        public static readonly Order[] Orders={
            new Order("Zachraň úrodu","Nad 0 °C nastav vlhkost i mraky na 70–85 %. Vítr do 50 %.",Rain,5),
            new Order("Přístavní festival","Vykouzli slunečno. Aspoň 10 °C, oblačnost do 25 %.",Clear,5),
            new Order("Stín pro tržiště","Zastiň stánky bez deště. Pozoruj zataženo přímo ve městě.",Overcast,4,true),
            new Order("Barvy nad přístavem","Nech alespoň 2 s pršet a do 35 s znovu spusť slunečno.",Bow,3),
            new Order("Bílé Vánoce","Zasněž náměstí. Sniž teplotu pod nulu a přidej vlhkost a mraky.",Snow,6),
            new Order("Energetická krize","Roztoč větrné elektrárny. Potřebují vítr alespoň 70 %.",Gale,5),
            new Order("Horská vánice","Nech sněžit při silném větru. Udržuj vánici.",Blizzard,6),
            new Order("Jarní obleva","Spusť déšť nad bodem mrazu. Pozoruj jej v ulicích.",Rain,5,true),
            new Order("Elektrická fronta","Nabij vzduch při dešti. Potřebuješ i vítr alespoň 45 %.",Storm,5),
            new Order("Zátěžová zkouška","Vytrvalým silným deštěm rozvodni řeku. Sleduj hladinu.",Flood,4),
            new Order("Oko tornáda","Vyvolej bouřku a zvyš vítr i pole téměř na maximum.",Tornado,5),
            new Order("Klid po bouři","Nech řeku opadnout. Ve městě pozoruj slunce a vítr do 25 %.",Clear,5,true),
            new Order("Závod katamaránů","Zvedni na pobřeží vítr bez srážek.",Gale,7),
            new Order("Pláž v ohrožení","Zastiň rozpálenou pláž a zkontroluj ji z ulice.",Overcast,6,true),
            new Order("Mořská duha","Spoj krátkou přeháňku nad přístavem se sluncem.",Bow,5),
            new Order("Přílivová zkouška","Vyvolej nad jezerem bouřku bez tornáda.",Storm,7),
            new Order("Sušárna dřeva","Zařiď suché vedro na pile. Dej pozor na požár.",Heat,5),
            new Order("Hasičská hlídka","Zavlaž údolí a sleduj déšť v ulicích.",Rain,6,true),
            new Order("Závody na hřebeni","Připrav na hřebeni sníh bez vánice.",Snow,8),
            new Order("Barevný signál","Ukaž divákům duhu nad náměstím. Sleduj ji z města.",Bow,5,true),
            new Order("Žíznivé obilí","Déšť nad polem má zachránit osivo.",Rain,6),
            new Order("Sklizeň","Dopřej kombajnům slunce. Zkontroluj sklizeň z města.",Clear,6,true),
            new Order("Kroupy na obzoru","Zažeň kroupy silným větrem bez deště.",Gale,6),
            new Order("Poslední sad","Zastiň sad. Půda už víc vody nepojme.",Overcast,7),
            new Order("Vyschlá studna","Dostaň vláhu k oáze. Přivolej déšť.",Rain,6),
            new Order("Solární pole","Vrať solárním panelům slunce.",Clear,7),
            new Order("Písečná zeď","Zastav písek deštěm. Ověř zásah na místě.",Rain,6,true),
            new Order("Studený stín","Zchlaď město oblačností bez srážek.",Overcast,8),
            new Order("Za závojem","Vyžeň smog z údolí silným větrem.",Gale,7),
            new Order("Nouzový okruh","Nabij nouzové články bouřkou.",Storm,6),
            new Order("Chladicí věže","Přiveď ke chladičům vydatný déšť.",Rain,8),
            new Order("Čistý vzduch","Ověř z ulic, že po dešti vyšla duha.",Bow,4,true),
            new Order("Praskliny v ledu","Zasněž trhliny u základny.",Snow,7),
            new Order("Polární noc","Pomoz turbínám obnovit proud silným větrem.",Gale,7),
            new Order("Bílá tma","Prověř odolnost vysílače ve vánici.",Blizzard,6),
            new Order("Poslední let","Vyjasni oblohu pro záchranáře. Ověř přílet z města.",Clear,6,true),
            new Order("Žhavé pobřeží","Zalij hořící pobřeží deštěm.",Rain,7),
            new Order("Popel ve vzduchu","Rozfoukej mrak popela silným větrem.",Gale,6),
            new Order("Uzemnění","Svedením blesků do jímky odlehči síti.",Storm,6),
            new Order("Poslední bouře","Po dešti vytvoř duhu. Z města potvrď spojení.",Bow,5,true)
        };
        public enum Defect { None, Fuse, Hot, Module }
        public enum Status { Tutorial, Story, Free, Won, Expired }
        public Status State;
        public Defect Fault;
        public Workshop Profile=new Workshop();
        public bool Drawer, Fused, Wired, Started, Charging, Applied, IsFree;
        public int Level,Stage,Score,Bonus,LastGain,FaultModule=-1,Pending=-1,Placed,Online,Changes;
        public int Refills,Swaps;
        public float Water,Energy=72,HeatLoad,Stress,Remaining,Held,Transition,Clouds,Sunbow,SurfaceSnow,Dryness,Wetness,Basin;
        public float RainMemory,RainTime,Cooling;
        [SerializeField] bool pendingRainbow;
        public int[] Dial={64,25,15,10,0}, Live={64,25,15,10,0};
        // Rendering order: rain, wind, snow, sunshine, lightning, water, vortex.
        public float[] Scene={0,.06f,0,.8f,0,0,0};
        public int ActiveMask,DiscoveriesThisRound;
        public float UsedWater,UsedEnergy,ActiveTime;
        public bool Armed;
        [NonSerialized] public Action<string> Cue;
        [NonSerialized] public Action<string> Message;
        public bool Running=>State==Status.Story;
        public bool Finished=>State==Status.Expired || State==Status.Won;
        public bool Tutorial=>State==Status.Tutorial;
        public bool Powered=>Started && Fused && Wired && Energy>0 && Fault!=Defect.Hot;
        public bool Operational=>Powered && Fault==Defect.None;
        public bool Sensors=>Profile.Own(2);
        public int Capacity=>Profile.Own(0)?160:100;
        public int ChargeMax=>Profile.Own(1)?160:100;
        public int Mission=>Level*4+Mathf.Min(3,Stage);
        public Order Current=>Orders[Mission];
        public int TimeLimit=>Level==0?300:Level==1?270:245;
        public bool Dirty { get { for(int i=0;i<5;i++) if(Dial[i]!=Live[i]) return true; return false; } }
        public static int Degrees(int v)=>v/2-15;
        static bool ValidModule(int i)=>i>=0 && i<Tech.Length;
        public bool Available(int i)=>ValidModule(i) && !Tutorial && (IsFree || Mission>=UnlockAt[i] ||
            (Profile.installed & (1<<i))!=0 || (Fault==Defect.Module && i==FaultModule));
        public bool PlacedAt(int i)=>ValidModule(i) && (Placed & (1<<i))!=0;
        public bool Connected(int i)=>ValidModule(i) && (Online & (1<<i))!=0;
        public int NeededModule
        {
            get {
                if(Fault==Defect.Module) return FaultModule;
                if(!Running) return -1;
                for(int i=0;i<4;i++) if(Mission>=UnlockAt[i] && !Connected(i)) return i;
                return -1;
            }
        }
        public Forecast() {}
        public Forecast(Workshop profile,int level,bool free)
        {
            Profile=profile; Level=Mathf.Clamp(level,0,free?Cities.Length-1:2);
            IsFree=free;
            Started=Fused=Wired=Drawer=free || profile.commissioned;
            State=free ? Status.Free : Started ? Status.Story : Status.Tutorial;
            Remaining=TimeLimit;
            Dryness=Level==0?.94f:.07f;
            Clouds=.15f;
            Water=free?Capacity:Level==0?0:Capacity*.8f;
            Energy=free?ChargeMax:ChargeMax*.82f;
            Placed=Online=free ? 0 : profile.installed;
            if(Level==0 && !free) { Live[0]=Dial[0]=94; Live[1]=Dial[1]=10; }
        }
        bool Say(string message,bool ok=false)
        {
            if(!ok) Cue?.Invoke("error");
            Message?.Invoke(message);
            return ok;
        }
        public void OpenDrawer()
        {
            if(Drawer) return;
            Drawer=true; Cue?.Invoke("press");
        }
        public bool Service(int part)
        {
            if(!Drawer || Finished) return false;
            if(part==Fuse)
            {
                if(Fused) return Say("Pojistka je v pořádku.");
                Fused=true;
                if(Fault==Defect.Fuse) { Fault=Defect.None; Stress=0; }
            }
            else if(part==PowerCable)
            {
                if(!Fused) return Say("Nejdřív vlož pojistku.");
                if(Wired) return false;
                Wired=true;
            }
            else if(part==WaterCell)
            {
                if(Tutorial) return Say("Nejdřív spusť generátor.");
                Water=Capacity; Refills++;
            }
            else if(part==Battery)
            {
                if(Energy>=ChargeMax) return Say("Baterie je plná.");
                Energy=ChargeMax; Charging=false; Swaps++;
            }
            else if(part==Coolant)
            {
                if(Fault==Defect.Hot) Fault=Defect.None;
                HeatLoad=0; Cooling=15;
            }
            else return false;
            Cue?.Invoke(part==WaterCell?"refill":"plug");
            return true;
        }
        public bool Generator()
        {
            if(Finished) return false;
            if(!Fused || !Wired) return Say("Chybí pojistka nebo kabel.");
            if(Fault==Defect.Hot) return Say("Nejdřív zchlaď zařízení.");
            if(Energy<=0 || Started)
            {
                if(Energy>=ChargeMax && !Charging) return Say("Baterie je plná.");
                Charging=!Charging; Cue?.Invoke("generator");
                return true;
            }
            Started=true; Cue?.Invoke("generator");
            if(Tutorial)
            {
                Profile.commissioned=true; State=Status.Story;
                Reward(80); Remaining=TimeLimit;
            }
            return true;
        }
        public bool Unpack(int i)
        {
            if(!Available(i) || Connected(i) || PlacedAt(i) || Finished) return false;
            if(Fault==Defect.Module && i!=FaultModule) return Say("Nejdřív vyměň poškozený modul.");
            if(Pending>=0 && Pending!=i && Fault!=Defect.Module) return Say("Nejdřív zasuň rozbalený modul.");
            Pending=i; Cue?.Invoke("press"); return true;
        }
        public bool Install(int i)
        {
            if(Pending!=i || i<0 || i>=4 || Finished || !Available(i)) return false;
            Placed|=1<<i; Pending=-1; Cue?.Invoke("plug"); return true;
        }
        public bool Connect(int i)
        {
            if(!PlacedAt(i) || Connected(i) || Finished || !Available(i)) return false;
            Online|=1<<i;
            if(!IsFree) Profile.installed|=1<<i;
            if(Fault==Defect.Module && FaultModule==i) { FaultModule=-1; Fault=Defect.None; Stress=0; }
            Cue?.Invoke("plug"); return true;
        }
        public bool Buy(int i)
        {
            if(i<0 || i>=4 || Profile.Own(i) || Profile.credits<Prices[i] || Finished) return false;
            Profile.credits-=Prices[i]; Profile.upgrades|=1<<i;
            Cue?.Invoke("success");
            return true;
        }
        public int Limit(int i,int amount)
        {
            int min=i==Temp && !Connected(Frost)?32:0;
            int max=i==Wind && !Connected(Turbine)?55:i==Field && !Connected(Ion)?0:100;
            int step=i==Temp?(Sensors?2:4):(Sensors?1:5);
            return Mathf.Clamp(Mathf.RoundToInt(amount/(float)step)*step,min,max);
        }
        public void Set(int i,int amount)
        {
            if(!Powered || Finished || i<0 || i>=5) return;
            Dial[i]=Limit(i,amount);
        }
        public static bool Has(int mask,int effect)=>(mask & (1<<effect))!=0;
        public static string Dominant(int mask)
        {
            if(mask==0) return "Polojasno";
            for(int i=Events.Length-1;i>=11;--i) if(Has(mask,i)) return Events[i];
            for(int i=0;i<11;i++)
            {
                int id=Priority[i];
                if(Has(mask,id)) return Events[id];
            }
            return "Polojasno";
        }
        static readonly int[] Priority={Tornado,Bow,Storm,Blizzard,Flood,Snow,Rain,Heat,Gale,Clear,Overcast};
        public int Evaluate(int[] input)
        {
            int c=Degrees(input[Temp]), humidity=input[Humidity],cloud=input[Cloud],wind=input[Wind],field=input[Field];
            int mask=0;
            if(c>=10 && cloud<=25) mask|=1<<Clear;
            if(c>=30 && humidity<=35 && cloud<=25) mask|=1<<Heat;
            if(cloud>=65 && humidity<60) mask|=1<<Overcast;
            if(wind>=70 && Connected(Turbine)) mask|=1<<Gale;
            if(humidity>=60 && cloud>=60)
            {
                if(c<=0 && Connected(Frost))
                {
                    mask|=1<<Snow;
                    if(wind>=65) mask|=1<<Blizzard;
                }
                else
                {
                    mask|=1<<Rain;
                    if(wind>=45 && field>=50 && Connected(Ion))
                    {
                        mask|=1<<Storm;
                        if(wind>=85 && field>=80 && Connected(Rotor)) mask|=1<<Tornado;
                    }
                }
            }
            return mask;
        }
        public bool Activate()
        {
            if(!Operational || Finished) return Say("Nejdřív zprovozni stanici.");
            int mask=Evaluate(Dial);
            if((Has(mask,Rain)||Has(mask,Snow)) && Water<1) return Say("Doplň vodu do nádrže.");
            if(Energy<2) return Say("Vyměň baterii nebo ji dobij.");
            Array.Copy(Dial,Live,5);
            Applied=true; Armed=true; Changes++;
            ActiveMask=0; Held=0; Transition=Profile.Own(3)?.65f:1.3f;
            Energy-=1.5f; UsedEnergy+=1.5f;
            if(!Has(mask,Rain)) RainTime=0;
            // The player must press start within 35 seconds. Formation time should
            // neither shorten that window nor count towards the visible rainbow.
            pendingRainbow=Has(mask,Clear) && (pendingRainbow || RainMemory>0);
            if(pendingRainbow) RainMemory=0;
            if(!Has(mask,Clear)) Sunbow=0;
            Cue?.Invoke("activate"); return true;
        }
        public void Stop()
        {
            Applied=Armed=pendingRainbow=false; Transition=Held=RainTime=Sunbow=0;
            ActiveMask=0;
        }
        public void Breakdown(Defect type,int module=0)
        {
            if(Fault!=Defect.None || !Started || type==Defect.None) return;
            if(type==Defect.Module && !Connected(module)) return;
            Fault=type;
            if(type==Defect.Fuse) { Fused=false; Started=Charging=false; }
            if(type==Defect.Hot) { HeatLoad=100; Charging=false; }
            if(type==Defect.Module)
            {
                // Return any loose kit to stock so the replacement can be unpacked
                // immediately, even during charging or a replay of an early chapter.
                FaultModule=module; Pending=-1;
                Online&=~(1<<module); Placed&=~(1<<module);
                if(!IsFree) Profile.installed&=~(1<<module);
                for(int i=0;i<5;i++) Dial[i]=Limit(i,Dial[i]);
            }
            Stop(); Stress=0; Cue?.Invoke("fault");
        }
        void Reward(int n)
        {
            Profile.credits+=n; Score+=n; LastGain=n;
        }
        void Discover()
        {
            int first=ActiveMask & ~Profile.discoveries;
            if(first==0) return;
            int count=0;
            for(int i=0;i<Events.Length;i++)
                if(Has(first,i))
                {
                    Profile.discoveries|=1<<i; count++;
                }
            DiscoveriesThisRound+=count;
            Reward(count*60);
            string entry=count==1 ? "Nový zápis v atlasu • "+Dominant(first) : "Nové zápisy v atlasu ×"+count;
            Cue?.Invoke("discovery"); Message?.Invoke(entry+"  +"+LastGain+" b.");
        }
        public bool Goal(bool inTown)
        {
            if(!Running || !Armed || Transition>0 || !Operational || NeededModule>=0 || !Has(ActiveMask,Current.Effect)) return false;
            if(Current.Visit && !inTown) return false;
            if(Mission==11 && (Basin>.16f || Live[Wind]>25)) return false;
            return true;
        }
        void Complete()
        {
            int saved=Mathf.RoundToInt(Mathf.Max(0,100-UsedWater*1.1f-UsedEnergy*1.25f));
            Bonus+=saved;
            Reward((Level+1)*160+saved);
            Stage++; Held=0; Armed=false; UsedWater=UsedEnergy=0;
            if(Stage==4)
            {
                State=Status.Won; int speed=Mathf.CeilToInt(Remaining)*2; Bonus+=speed;
                Reward(speed); Profile.chapters=Mathf.Max(Profile.chapters,Level+1);
                Profile.highScore=Mathf.Max(Profile.highScore,Score); Cue?.Invoke("win");
                return;
            }
            Cue?.Invoke("success");
            Message?.Invoke("Úkol splněn   +"+LastGain+" b.    /    "+Current.Name);
            // Once per chapter: guided servicing, followed by wear from actual load.
            if(Level==1 && Stage==2) Breakdown(Defect.Fuse);
            if(Level==2 && Stage==1) Breakdown(Defect.Module,Ion);
        }

        public void Tick(float dt,bool inTown)
        {
            if(dt<=0 || Finished || Tutorial) return;
            // Small steps keep thresholds identical for different frame rates.
            while(dt>0 && !Finished)
            {
                float step=Mathf.Min(dt,.1f);
                Step(step,inTown); dt-=step;
            }
        }
        void Step(float dt,bool inTown)
        {
            if(Running) { dt=Mathf.Min(dt,Remaining); Remaining=Mathf.Max(0,Remaining-dt); }
            if(Charging && Fused && Wired)
            {
                Energy=Mathf.Min(ChargeMax,Energy+dt*9);
                if(Energy>=ChargeMax) Charging=false;
            }
            Cooling=Mathf.Max(0,Cooling-dt);
            RainMemory=Mathf.Max(0,RainMemory-dt);
            Sunbow=Mathf.Max(0,Sunbow-dt);
            if(Applied && Operational)
            {
                int mask=Evaluate(Live);
                bool wet=Has(mask,Rain)||Has(mask,Snow);
                float load=.35f+Live[Wind]*.006f+Live[Field]*.008f+(wet?.4f:0);
                float power=Mathf.Min(Energy,load*dt);
                Energy-=power; UsedEnergy+=power;
                float water=wet?Mathf.Min(Water,(Live[Humidity]+Live[Cloud])*.012f*dt):0;
                Water-=water; UsedWater+=water;
                if(Energy<=0 || (wet && Water<=0))
                {
                    Stop(); Cue?.Invoke("fault");
                }
                else
                {
                    Transition=Mathf.Max(0,Transition-dt);
                    if(Transition<=0)
                    {
                        ActiveMask=mask;
                        if(Has(mask,Rain))
                        {
                            RainTime+=dt;
                            if(RainTime>=2) RainMemory=35;
                        }
                        if(pendingRainbow) { Sunbow=18; pendingRainbow=false; }
                        if(Sunbow>0) ActiveMask|=1<<Bow;
                    }
                    Stress+=dt*Mathf.Max(0,load-.75f);
                    if(Cooling<=0) HeatLoad=Mathf.Clamp(HeatLoad+dt*(load*2.35f-2.18f),0,100);
                    if(HeatLoad>=100) Breakdown(Defect.Hot);
                    else if(Stress>=65)
                    {
                        int tech=Has(mask,Tornado)?Rotor:Has(mask,Storm)?Ion:Live[Wind]>=70?Turbine:Frost;
                        if(Connected(tech) && (Changes%2==0)) Breakdown(Defect.Module,tech);
                        else Breakdown(Defect.Fuse);
                    }
                }
            }
            else if(Fault!=Defect.Hot) HeatLoad=Mathf.Max(0,HeatLoad-4*dt);
            bool active=Applied && Operational;
            float clouds=active?Live[Cloud]*.01f:.15f;
            float intensity=active?(Live[Humidity]+Live[Cloud])*.005f:0;
            float rain=active && Has(ActiveMask,Rain)?intensity:0;
            float snow=active && Has(ActiveMask,Snow)?intensity:0;
            float sun=active?1-clouds:.8f;
            float speed=Profile.Own(3)?2f:1f;
            Clouds=Mathf.MoveTowards(Clouds,clouds,dt*.63f*speed);
            Basin=Mathf.Clamp01(Basin+dt*(rain>=.7f?rain*.14f:-.12f));
            if(active && Basin>=.99f && rain>=.7f) ActiveMask|=1<<Flood;
            Wetness=Mathf.Clamp01(Wetness+dt*(rain*.25f-.028f*sun));
            SurfaceSnow=Mathf.Clamp01(SurfaceSnow+dt*(snow*.16f-(active && Degrees(Live[Temp])<=0?0:.05f+rain*.08f)));
            Dryness=Mathf.Clamp01(Dryness+dt*(Has(ActiveMask,Heat)?.055f:-rain*.21f-snow*.1f));
            void Ease(int channel,float target) => Scene[channel]=Mathf.MoveTowards(Scene[channel],target,dt*.92f*speed);
            Ease(0,rain); Ease(1,active?Live[Wind]*.01f:.06f); Ease(2,snow); Ease(3,sun);
            Ease(4,Has(ActiveMask,Storm)?Live[Field]*.01f:0);
            Ease(5,Mathf.InverseLerp(.50f,1f,Basin));
            Ease(6,Has(ActiveMask,Tornado)?Live[Field]*.01f:0);
            if(active && Transition<=0) { ActiveTime+=dt; Discover(); }
            if(!Running) return;
            Held=Goal(inTown)?Held+dt:0;
            if(Held+.0001f>=Current.Seconds) Complete();
            if(Remaining<=0 && Running) { State=Status.Expired; Cue?.Invoke("error"); }
        }
    }
}
