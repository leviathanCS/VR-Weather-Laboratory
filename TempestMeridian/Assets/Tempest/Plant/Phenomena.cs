using System;
using UnityEngine;

namespace Tempest
{
    // IDs are appended to preserve the discovery bits in earlier careers.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Phenomena
    {
        public const int Fog=11, Drizzle=12, Hoarfrost=13, Dew=14, Ice=15,
            Showers=16, Hail=17, Hurricane=18, Sandstorm=19, BlackIce=20,
            DryStorm=21, Supercell=22, Aurora=23, DoubleBow=24, Meteors=25,
            BallLightning=26, Halo=27, Sprites=28, Ash=29;
        public const int BaseMask=(1<<Fog)-1;
        public static readonly string[] Events={
            "Mlha","Mrholení","Jinovatka","Rosa","Zamrznutí","Přeháňky","Krupobití",
            "Hurikán","Písečná bouře","Náledí","Suchá bouřka","Supercela","Polární záře",
            "Dvojitá duha","Meteorický roj","Kulový blesk","Sluneční halo","Rudí skřítci","Sopečný popel"
        };
        public static readonly string[] Recipes={
            "1 až 12 °C, vlhkost od 85 %, mraky 30–55 %, vítr do 20 %.",
            "Nad nulou, vlhkost 60–65 %, mraky 60–70 %, vítr do 30 %.",
            "Nejvýš −3 °C, vlhkost od 80 %, mraky do 35 %, vítr do 20 %.",
            "Od 5 do 9 hodin, 5–17 °C, vlhkost od 75 %, mraky do 25 %, vítr do 15 %.",
            "Nejvýš −9 °C, vlhkost do 55 %, mraky do 45 %.",
            "Nad nulou, vlhkost a mraky od 65 %, vítr 35–55 %, pole pod 40 %.",
            "1 až 9 °C, vlhkost a mraky od 80 %, vítr od 50 %.",
            "Solis, od 25 °C, vlhkost i mraky od 85 %, vítr od 90 %, pole pod 50 %.",
            "Aridia, od 25 °C, vlhkost do 25 %, mraky do 35 %, vítr od 70 %.",
            "Nech 2 s pršet. Do 35 s nastav −5 až 0 °C, vlhkost od 70 % a mraky 40–55 %.",
            "Od 15 °C, vlhkost do 35 %, mraky od 65 %, vítr od 45 %, pole od 70 %.",
            "Od 12 °C, vlhkost i mraky od 80 %, vítr 65–80 %, pole od 80 %.",
            "Polaris, 21–5 hodin, nejvýš −5 °C, mraky do 25 %, pole od 55 %.",
            "Solis, 8–17 hodin. Po 2 s deště do 35 s spusť slunce s mraky do 10 %.",
            "Borov, 21–5 hodin, mraky do 10 %, vítr do 15 %.",
            "Iron District, nad nulou, vlhkost i mraky od 65 %, vítr 45–60 %, pole od 90 %.",
            "Bílý štít, 8–16 hodin, nejvýš 0 °C, vlhkost 35–60 %, mraky 25–45 %.",
            "Nova City, 21–5 hodin. Nad nulou, vlhkost i mraky od 70 %, vítr od 45 %, pole od 95 %.",
            "Vulkan, od 30 °C, vlhkost do 30 %, mraky od 45 %, vítr 35–65 %."
        };
        public static readonly string[] Clues={
            "Chladný a téměř nehybný vzduch plný vlhkosti.",
            "Zkus déšť těsně nad hranicí vzniku srážek.",
            "Přiveď vlhký mráz za klidné, téměř jasné noci nebo dne.",
            "Ve vlhkém a klidném ránu se na listech třpytí kapky.",
            "Pořádně ochlaď vodní plochy bez sněžení.",
            "Déšť ve středně silném větru bez elektrického pole.",
            "Vydatné srážky a silný vítr pár stupňů nad nulou.",
            "Nad teplými ostrovy Solis roztoč vydatný déšť bez blesků.",
            "V poušti Aridia spoj suché horko s vichřicí.",
            "Mokré silnice po dešti rychle zchlaď pod nulu. Mraků nech asi polovinu.",
            "Nabij horké mraky, ale nepřidávej vodu.",
            "Nabij silnou bouřku. Vítr drž těsně pod hranicí tornáda.",
            "V mrazivé noci na základně Polaris nabij jasnou oblohu.",
            "Za denního světla na Solisu po dešti úplně rozpusť mraky.",
            "Za jasné a tiché noci se nad lesy Borova podívej vzhůru.",
            "V Iron District zkus bouřku s velkým nábojem a středním větrem.",
            "V mrazivém dni na Bílém štítu zatáhni část oblohy řídkými mraky.",
            "Noční bouřku v Nova City nabij téměř na maximum.",
            "Vulkan potřebuje suché vedro, střední vítr a dost mraků."
        };

        public static string[] Append(string[] original,string[] more)
        {
            var values=new string[original.Length+more.Length];
            Array.Copy(original,values,original.Length);
            Array.Copy(more,0,values,original.Length,more.Length);
            return values;
        }

        // Predictions and actual releases must use identical thresholds. The only
        // time-sensitive history is the existing 35-second rain memory.
        public static int Evaluate(int[] d,int mask,int region,float hour,bool recentRain)
        {
            int t=Forecast.Degrees(d[0]),h=d[1],c=d[2],w=d[3],e=d[4];
            bool night=hour>=21||hour<5;
            bool moist=t>0 && h>=65 && c>=65;
            int bits=mask&BaseMask;
            if(t>=1&&t<=12&&h>=85&&c>=30&&c<=55&&w<=20)bits|=1<<Fog;
            if(t>0&&h>=60&&h<=65&&c>=60&&c<=70&&w<=30)bits|=1<<Drizzle;
            if(t<=-3&&h>=80&&c<=35&&w<=20)bits|=1<<Hoarfrost;
            if(hour>=5&&hour<9&&t>=5&&t<=17&&h>=75&&c<=25&&w<=15)bits|=1<<Dew;
            if(t<=-9&&h<=55&&c<=45)bits|=1<<Ice;
            if(moist&&w>=35&&w<=55&&e<40)bits|=1<<Showers;
            if(t>=1&&t<=9&&h>=80&&c>=80&&w>=50)bits|=1<<Hail;
            if(region==3&&t>=25&&h>=85&&c>=85&&w>=90&&e<50)bits|=1<<Hurricane;
            if(region==6&&t>=25&&h<=25&&c<=35&&w>=70)bits|=1<<Sandstorm;
            if(recentRain&&t>=-5&&t<=0&&h>=70&&c>=40&&c<=55)bits|=1<<BlackIce;
            if(t>=15&&h<=35&&c>=65&&w>=45&&e>=70)bits|=1<<DryStorm;
            if(t>=12&&h>=80&&c>=80&&w>=65&&w<=80&&e>=80)bits|=1<<Supercell;
            if(region==8&&night&&t<=-5&&c<=25&&e>=55)bits|=1<<Aurora;
            if(region==3&&hour>=8&&hour<17&&c<=10&&Forecast.Has(bits,Forecast.Bow))bits|=1<<DoubleBow;
            if(region==4&&night&&w<=15&&c<=10)bits|=1<<Meteors;
            if(region==7&&moist&&w>=45&&w<=60&&e>=90)bits|=1<<BallLightning;
            if(region==1&&hour>=8&&hour<16&&t<=0&&h>=35&&h<=60&&c>=25&&c<=45)bits|=1<<Halo;
            if(region==2&&night&&t>0&&h>=70&&c>=70&&w>=45&&e>=95)bits|=1<<Sprites;
            if(region==9&&t>=30&&h<=30&&c>=45&&w>=35&&w<=65)bits|=1<<Ash;
            return bits;
        }
    }

    public sealed partial class RainTrial
    {
        int reportedCount,lastRelease;
        bool wetAtRelease,hadRain;
        public int PreviewMask
        {
            get
            {
                int mask=Sim.Evaluate(Sim.Dial);
                if((Sim.RainMemory>0||Sim.Sunbow>0)&&Forecast.Has(mask,Forecast.Clear))mask|=1<<Forecast.Bow;
                return Phenomena.Evaluate(Sim.Dial,mask,Sim.Level,Sky.Hour,Sim.RainMemory>0);
            }
        }

        public void UpdatePhenomena(float dt)
        {
            Sky.Phenomena=0;
            // Snapshot the wet-road condition when the lever moves. A release
            // in the last frame still qualifies after the machinery spins up.
            if(lastRelease!=Sim.Changes)
            {
                lastRelease=Sim.Changes;
                wetAtRelease=hadRain||Sim.RainMemory>0;
            }
            hadRain=Sim.RainMemory>0;
            if(!Sim.Applied || Sim.Transition>0 || Down || Over)
            {
                Sim.ActiveMask&=Phenomena.BaseMask;
                reportedCount=Sim.DiscoveriesThisRound;
                return;
            }
            int mask=Phenomena.Evaluate(Sim.Live,Sim.ActiveMask,Sim.Level,Sky.Hour,wetAtRelease);
            Sky.Phenomena=Sim.ActiveMask=mask;
            if(Forecast.Has(mask,Phenomena.DryStorm))Sky.Thunder=Mathf.Max(.72f,Sim.Live[4]*.01f);
            if(Forecast.Has(mask,Phenomena.Drizzle))Sky.Rain*=.46f;
            if(Forecast.Has(mask,Phenomena.Showers))Sky.Rain*=.56f+.44f*Mathf.Cos(Sim.ActiveTime*2.15f);

            // The core simulator has already paid for its original discoveries
            // this tick. Record only newly set high bits, including simultaneous ones.
            int fresh=mask & ~Phenomena.BaseMask & ~Sim.Profile.discoveries;
            if(fresh!=0)
            {
                int count=0;
                for(int bits=fresh;bits!=0;bits&=bits-1)count++;
                int gain=count*60;
                Sim.Profile.discoveries|=fresh;
                Sim.Profile.credits+=gain;
                Sim.Score+=gain;
                Sim.LastGain=gain;
                Book.Found=Sim.Profile.discoveries;
                Book.Credits+=gain;
                if(reportedCount==Sim.DiscoveriesThisRound)Sim.Cue?.Invoke("discovery");
                Sim.DiscoveriesThisRound+=count;
                string name=count==1?Forecast.Dominant(fresh):"Nové zápisy ×"+count;
                Sim.Message?.Invoke(name+"   /   +"+gain+" b.");
                Save?.Invoke();
            }
            reportedCount=Sim.DiscoveriesThisRound;
        }
    }
}
