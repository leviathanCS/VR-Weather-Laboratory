using System;
using UnityEngine;
namespace Tempest
{
    [Serializable]
    public sealed class District
    {
        public float water, energy, economy, mood, nature;
        public float damage, frost, burn, growth, building;
        public int population, visits;
        public int Health=>Mathf.RoundToInt((water+energy+economy+mood+nature)/5);
        public int Income=>visits==0||Health<55?0:Mathf.FloorToInt((Health-50)*.5f);
        public static District New(int i)
        {
            return new District{population=Pop[i],water=i==6?18:i==0||i==5?30:70,energy=i==7?26:64,
                economy=62,mood=58,nature=i==7?32:69,growth=i==6?.02f:i==0||i==5?.16f:.49f,frost=i==8?.66f:0};
        }
        static readonly int[] Pop={13450,3710,352908,17602,5849,2741,7682,63310,319,4200};
        public void Normalize()
        {
            damage=Mathf.Clamp01(damage);burn=Mathf.Clamp01(burn);frost=Mathf.Clamp01(frost);
            growth=Mathf.Clamp01(growth);building=Mathf.Clamp01(building);
            water=Mathf.Clamp(water,0,100);energy=Mathf.Clamp(energy,0,100);
            mood=Mathf.Clamp(mood,0,100);nature=Mathf.Clamp(nature,0,100);economy=Mathf.Clamp(economy,0,100);
        }
        public string Condition=>damage>.55f?"Těžké škody":burn>.27f?"Spáleniště":frost>.49f?"Ledová pokrývka":
            damage>.1f?"Probíhají opravy":growth>.7f?"Krajina kvete":water<30?"Sucho":building>.3f?"Nová výstavba":"Stabilní";
    }

    public sealed partial class Career
    {
        public District[] Map=CreateMap();
        public int Rescue,Ending,Seen,LastPay,ReadLog;
        public float PayClock;
        public int StarsCount {get{int n=0;foreach(int s in Stars)if(s>0)n++;return n;}}
        public int Payday {get{int n=0;foreach(var d in Map)n+=d.Income;return n;}}
        static District[] CreateMap()
        {
            var a=new District[10];for(int i=0;i<a.Length;i++)a[i]=District.New(i);return a;
        }
        public void RecoverMap()
        {
            if(Map==null||Map.Length!=10)Map=CreateMap();
            for(int i=0;i<Map.Length;i++){Map[i]??=District.New(i);Map[i].Normalize();}
            RecoverCivic();
            Rescue=Mathf.Clamp(Rescue,0,2);Ending=Mathf.Clamp(Ending,0,4);
        }
        public void Settle(int job,bool won,int stars,float losses)
        {
            District d=Map[job/4]; d.visits++;
            float value=won?2+stars*2:-6;
            d.economy+=value; d.mood+=value*1.35f;d.nature+=value*.34f;
            d.building+=value*.031f;
            d.damage+=Mathf.Clamp01(losses/110)-(won?.04f:0);
            d.population=Math.Max(20,d.population+Mathf.RoundToInt(d.population*(value-d.damage*12)*.002f));
            d.Normalize();
            if(won)Recognize(job/4);
        }
        // The rescue affects the next assignment, the neighbouring reservoir and the ending.
        public void Decide(int choice)
        {
            if(choice<1||choice>2)return;
            if(Unlocked>=24&&Rescue==0)
            {
                Rescue=choice;
                var saved=Map[choice==1?6:7];var delayed=Map[choice==1?7:6];
                saved.water+=32; saved.mood+=26; saved.energy+=22; saved.visits++;
                delayed.water-=15; delayed.damage+=.34f;delayed.mood-=16;delayed.energy-=20;
                saved.Normalize();delayed.Normalize();
            }
            else if(Unlocked>=40&&Ending==0&&Rescue!=0)
            {
                Ending=(Rescue-1)*2+choice;
                foreach(var d in Map)
                {
                    if(choice==1){d.energy-=9;d.mood+=12;d.damage-=.12f;}
                    else {d.energy+=16;d.mood-=6;d.economy+=12;}
                    d.Normalize();
                }
            }
        }
        public int NextStory
        {
            get
            {
                // Both paths cover all regions. The priority call is played first.
                if(Rescue==2&&Unlocked>=24&&Unlocked<=32)
                {
                    for(int i=28;i<32;i++)if(Stars[i]==0)return i;
                    for(int i=24;i<28;i++)if(Stars[i]==0)return i;
                }
                return Mathf.Min(39,Unlocked);
            }
        }
        public bool ChoiceDue=>Unlocked>=24&&Rescue==0||Unlocked>=40&&Ending==0;
        public static int Section(int job,bool started=true)=>!started?0:job<4?1:job<8?2:job<12?3:job<24?4:job<32?5:6;
        public static readonly string[] Titles={"Probuzení","První kapky","Signál z hor","Černá obloha","Tajemství projektu","Bod zlomu","Poslední bouře"};
        public static readonly string[] Logs={
            "2087  /  Ema, služba 04\nSíť zhasla. Zůstala jediná věž. Pokud čteš můj záznam, obnov přívod vody a nahoď generátor.",
            "Porto Luma  /  Ina, farmářka\nZa tři dny jsme přišli o půl úrody. Pole potřebuje vodu. Dole na náměstí dnes spí evakuovaní.",
            "Bílý štít  /  horská služba\nZe zaváté stanice bliká signál. Je podepsaný tvou věží, ale přišel už včera. Obnov napájení vysílače.",
            "Nova City  /  dispečink\nObloha zčernala i při vypnutých strojích. Zachyť výboj, prověř hráze a odveď vír od metra.",
            "Projekt MERIDIAN  /  protokol 12\nVoda nevzniká ve věži. Každý déšť bere vláhu dál po větru. Ema odpojila síť, aby zastavila řetězovou reakci.",
            "Nouzová linka  /  Ema\nUž vím, kam mizí zásoby. Zbyl jediný článek. Můžeš zachránit studnu nebo napájení nemocnice. Druhý kraj počká.",
            "Vulkan  /  poslední přenos\nSignál se vrátil přes polární radar. Odveď proud do kráteru. Pak rozhodni, komu budou stanice patřit."};
        public static readonly string[] Finales={"","Prameny  /  Aridia zásobuje sousedy. Každý kraj řídí své počasí a Ema otevírá první školu techniků.",
            "Zelený kruh  /  Věž řídí síť. Oáza vzkvétá, továrny se vracejí k provozu po částech.",
            "Světla v údolí  /  Nemocnice přežila. Města si rozdělují energii a společně obnovují studnu.",
            "Ocelové nebe  /  Síť znovu patří jediné věži. Nemocnice svítí. Na stole tě čeká další žádost o vodu."};
    }

    public sealed partial class RainTrial
    {
        float autosave;
        static readonly int[] Neighbour={5,2,7,9,1,6,7,8,4,0};
        public int Downwind=>Neighbour[Sim.Level];
        public District Region=>Book.Map[Sim.Level];
        public string Site(int i)=>Front.Places[Sim.Level][i];
        void TendRegion(float dt)
        {
            if(dt<=0)return;
            if(!Sim.Operational)
            {
                prosperityTime=0;
                if(LocalActive)LocalProgress=localHold=0;
                return;
            }
            var d=Region;
            int tech=Book.TechCount;
            float risk=Sky.Flood+Sky.Vortex+.3f*Sky.Thunder;
            float wet=Sky.Rain+Sky.WildRain*.45f;
            float heat=Forecast.Has(Sim.ActiveMask,Forecast.Heat)?1:0;
            float snow=Sky.Snow+.45f*Sky.WildSnow;
            float clear=Sim.Applied?Sky.Sun:0;
            float exposure=tech>=3?risk-.5f*Sky.Flood:risk;
            float repair=tech>=4?.01f:.0025f;
            d.damage+=dt*(exposure*.052f-(risk<.05f&&d.energy>25?repair:0));
            d.frost+=dt*(snow*.13f-clear*.05f-wet*.04f);
            d.burn+=dt*((Sim.Level==4||Sim.Level==9?heat*.076f:0)+Sky.Thunder*.014f-wet*.055f);
            d.growth+=dt*(.093f*wet-.04f*heat-.028f*risk);
            d.water+=dt*(wet*3.1f*(tech>=1?1.25f:1)+snow*.55f-heat*1.9f);
            float windGain=Sim.Applied?Sky.Wind*1.7f:0;
            d.energy+=dt*(windGain*(tech>=2?1.25f:1)+clear*.45f-risk*2.35f);
            d.mood+=dt*(.22f*wet-risk*1.8f-.42f*heat);
            d.nature+=dt*(wet*.84f-heat*.9f-risk*.84f);
            d.economy+=dt*((d.growth-.4f)*.38f-risk*1.1f);
            // Fair weather helps residents outdoors. Dry shade helps the market
            // even when the player has not accepted an optional request.
            if(Sandbox&&Sim.Applied&&Sim.Transition<=0&&risk<.05f)
            {
                if(Forecast.Has(Sim.ActiveMask,Forecast.Clear)&&Civic.Control(0,Sim.Live)<0)d.mood+=.42f*dt;
                if(Forecast.Has(Sim.ActiveMask,Forecast.Overcast)&&Civic.Control(3,Sim.Live)<0)d.economy+=.48f*dt;
            }
            d.Normalize();
            if(Sim.Applied)
            {
                var other=Book.Map[Downwind];
                other.water+=dt*(.24f*Sky.Wind-.78f*wet);
                other.energy+=dt*(.28f*Sky.Wind-.62f*Sky.Vortex);
                other.mood-=dt*.71f*risk;
                other.Normalize();
            }
            TendCivic(dt,tech);
            Book.PayClock+=dt;autosave+=dt;
            if(Book.PayClock>=90)
            {
                Book.PayClock-=90;int sum=0;
                foreach(var area in Book.Map)
                {
                    if(area.visits==0)continue;
                    sum+=area.Income;
                    area.damage-=.035f;area.building+=area.Income*.002f;
                    area.population=Math.Max(20,area.population+Mathf.RoundToInt((area.Health-54)*area.population*.00012f));
                    area.Normalize();
                }
                Book.Credits+=sum;Book.LastPay=sum;
                if(sum>0)Alert?.Invoke("Příjem regionů   +"+sum+" kr.");
                autosave=10;
            }
            if(autosave>=10){autosave=0;Save?.Invoke();}
        }
    }
}
