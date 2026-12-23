using System;
using UnityEngine;

namespace Tempest
{
    // Statistics follow the order used by the city dashboard.
    public static class Civic
    {
        public const int Bonus=80;
        public static int Need(District d)
        {
            if(d==null)return -1;
            int id=0;
            float lowest=d.mood;
            if(d.water<lowest){lowest=d.water;id=1;}
            if(d.energy<lowest){lowest=d.energy;id=2;}
            if(d.economy<lowest){lowest=d.economy;id=3;}
            if(d.nature<lowest){lowest=d.nature;id=4;}
            return lowest>=70?-1:id;
        }
        public static bool Healthy(District d)=>d!=null&&d.Health>=70&&
            d.mood>=40&&d.water>=40&&d.energy>=40&&d.economy>=40&&d.nature>=40;
        public static string Request(int need)=>need switch {
            0=>"Přejeme si klidný slunný den.",
            1=>"Doplňte nám zásoby vody.",
            2=>"Potřebujeme vítr pro turbíny.",
            3=>"Na trhu nám chybí stín.",
            4=>"Zeleň potřebuje vláhu.",
            _=>"Všem se tu daří."};
        public static string Advice(int need)=>need switch {
            0=>"17 °C, mraky 10 %, vítr 20 %",
            1=>"17 °C, vlhkost 70 %, mraky 60 %, vítr 20 %",
            2=>"Vítr 80 %, mraky 20 %",
            3=>"Vlhkost 30 %, mraky 80 %, vítr 20 %",
            4=>"17 °C, vlhkost i mraky 65 %, vítr 20 %",
            _=>"Udržuj ukazatele alespoň na 70 %"};
        public static string Goal(int need)=>need switch {
            0=>"Slunce a klid • 6 s",1=>"Mírný déšť • 6 s",2=>"Suchý vítr • 7 s",
            3=>"Stín bez deště • 6 s",4=>"Mrholení • 8 s",_=>"Bez žádosti"};
        public static int Target(int need)=>need switch {0=>3,1=>5,2=>1,3=>4,4=>0,_=>-1};
        public static int Duration(int need)=>need==4?8:need==2?7:6;
        public static int TechThreshold(int i)=>i switch {0=>1,1=>3,2=>6,3=>10,_=>0};
        public static string TechName(int i)=>i switch {
            0=>"Sběr dešťovky",1=>"Účinnější turbíny",2=>"Ochranné hráze",3=>"Robotické opravy",_=>""};
        public static string TechBenefit(int i)=>i switch {
            0=>"+25 % vody z deště",1=>"+25 % energie z větru",
            2=>"Poloviční škody z povodní",3=>"Čtyřikrát rychlejší opravy",_=>""};

        // Use the same limits for the guide, the released weather and tests.
        // No setting alone can earn a reward before a front reaches the site.
        internal static int Control(int need,int[] d)
        {
            int degrees=Forecast.Degrees(d[0]),h=d[1],c=d[2],w=d[3];
            switch(need)
            {
                case 0:
                    if(degrees<10||degrees>=30)return RainTrial.Heat;
                    if(c>25)return RainTrial.Mist;
                    break;
                case 1:
                case 4:
                    if(degrees<=0)return RainTrial.Heat;
                    if(need==1?h<70||h>75:h<60||h>65)return RainTrial.Moisture;
                    if(need==1?c<60||c+h>=140:c<60||c>70)return RainTrial.Mist;
                    break;
                case 2:
                    if(w<70)return RainTrial.Blower;
                    return c>25?RainTrial.Mist:-1;
                case 3:
                    if(h>=60)return RainTrial.Moisture;
                    if(c<65)return RainTrial.Mist;
                    break;
            }
            return w>30?RainTrial.Blower:-1;
        }
        internal static int Effect(int need)=>need switch {
            0=>Forecast.Clear,1=>Forecast.Rain,2=>Forecast.Gale,3=>Forecast.Overcast,4=>Phenomena.Drizzle,_=>-1};
    }

    public sealed partial class Career
    {
        // Bit i remembers that city i reached prosperity. A later storm cannot
        // revoke a technology. A second aid payment is blocked across restarts.
        public int Prosperity;
        public int[] AidPaid=new int[10];
        public int Prosperous
        {
            get
            {
                int count=0;
                for(int bits=Prosperity&1023;bits!=0;bits&=bits-1)count++;
                return count;
            }
        }
        public int TechCount
        {
            get
            {
                int n=Prosperous,i=0;
                while(i<4 && n>=Civic.TechThreshold(i))i++;
                return i;
            }
        }
        public bool Paid(int region,int need)=>region>=0&&region<10&&need>=0&&need<5&&
            AidPaid!=null&&region<AidPaid.Length&&(AidPaid[region]&(1<<need))!=0;

        internal bool Recognize(int region)
        {
            int flag=1<<region;
            if((Prosperity&flag)!=0||!Civic.Healthy(Map[region]))return false;
            Prosperity|=flag;
            return true;
        }

        void RecoverCivic()
        {
            Prosperity&=1023;
            Array.Resize(ref AidPaid,10);
            for(int i=0;i<10;i++)
            {
                AidPaid[i]&=31;
                // Older saves recorded successful visits as stars. A neighbour
                // improved by downwind weather alone has not earned a technology.
                if(Map[i].visits==0)continue;
                for(int j=4*i;j<4*i+4;j++)
                    if(Stars[j]>0||AidPaid[i]!=0){Recognize(i);break;}
            }
        }
    }

    public sealed partial class RainTrial
    {
        public int LocalNeed {get;private set;}=-1;
        public int LocalTarget=>Civic.Target(LocalNeed);
        public float LocalProgress {get;private set;}
        public bool LocalDone=>LocalProgress>=1;
        public int LocalAward {get;private set;}
        public bool LocalActive=>Sandbox&&LocalNeed>=0&&!LocalDone;
        float localHold,prosperityTime;

        public void AcceptRequest(int chosen=-1)
        {
            if(!Sandbox||Over)return;
            LocalNeed=chosen>=0&&chosen<5&&DispatchRecord.Read(Region,chosen)<70?chosen:Civic.Need(Region);
            LocalProgress=localHold=0;
            LocalAward=0;
        }

        public void CancelLocal()
        {
            if(!LocalActive)return;
            LocalNeed=-1;LocalProgress=localHold=0;
        }

        int LocalPlan
        {
            get
            {
                if(!LocalActive)return -1;
                if(Sky.Target!=LocalTarget||!TargetSet)return Wheel;
                if(Sim.Applied&&Civic.Control(LocalNeed,Sim.Live)<0)return -1;
                int id=Civic.Control(LocalNeed,Sim.Dial);
                if(id>=0)return id;
                return !Uncovered&&!Armed?Cover:!Armed?Safety:Release;
            }
        }

        bool Serving()
        {
            if(!Sim.Applied||Down||Sim.Transition>0||Sky.Target!=LocalTarget||!TargetSet||
               !Forecast.Has(Sim.ActiveMask,Civic.Effect(LocalNeed))||Civic.Control(LocalNeed,Sim.Live)>=0)
                return false;
            Vector2 site=Front.Sites[LocalTarget];
            return Sky.Weight(site.x,site.y)>.67f;
        }

        void CompleteRequest()
        {
            LocalProgress=1;
            District d=Region;
            switch(LocalNeed)
            {
                case 0:d.mood+=24;break;
                case 1:d.water+=24;d.growth+=.14f;break;
                case 2:d.energy+=24;break;
                case 3:d.economy+=24;d.building+=.16f;break;
                case 4:d.nature+=24;d.growth+=.18f;d.burn-=.2f;break;
            }
            d.damage-=.08f;
            d.Normalize();
            if(!Book.Paid(Sim.Level,LocalNeed))
            {
                Book.AidPaid[Sim.Level]|=1<<LocalNeed;
                d.visits++;
                LocalAward=Civic.Bonus;
                Book.Credits+=LocalAward;
            }
        }

        void TendCivic(float dt,int tech)
        {
            bool complete=false;
            if(LocalActive)
            {
                localHold=Serving()?localHold+dt:0;
                int duration=Civic.Duration(LocalNeed);
                LocalProgress=Mathf.Clamp01(localHold/duration);
                if(localHold+.0001f>=duration)
                {
                    CompleteRequest();
                    complete=true;
                }
            }

            // Recognise the actual district in play, never an idle simulation
            // or the neighbouring district receiving some of the same weather.
            bool live=!Down&&Sim.Applied&&Sim.Transition<=0&&Sim.ActiveMask!=0;
            prosperityTime=live?prosperityTime+dt:0;
            bool earned=(complete||prosperityTime>=5)&&Book.Recognize(Sim.Level);
            if(!complete&&!earned)return;
            string message=complete?(LocalAward>0?"Žádost splněna   +"+LocalAward+" kr.":"Žádost splněna   /   Kraj se zotavuje"):"";
            if(earned)
            {
                if(complete)message+="   •   ";
                message+=Book.TechCount>tech?"Nová technologie   /   "+Civic.TechName(tech):"Prosperující region   "+Book.Prosperous+" / 10";
            }
            Sound?.Invoke("success");
            Alert?.Invoke(message);
            Save?.Invoke();
        }
    }
}
