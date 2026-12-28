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
        public const int PerCity=5, MissionCount=50;
        public int RouteRevision;
        public int StarsCount {get{int n=0;foreach(int s in Stars)if(s>0)n++;return n;}}
        public int Completed(int city)
        {
            if(city<0 || city>=Forecast.Cities.Length)return 0;
            int done=0;
            for(int i=city*PerCity;i<(city+1)*PerCity;i++)if(Stars[i]>0)done++;
            return done;
        }
        // Progress requires five distinct wins. Replaying a mission only
        // changes its personal best and never skips a missing city.
        public int Frontier
        {
            get
            {
                int i=0;
                while(i<Forecast.Cities.Length-1 && Completed(i)==PerCity)i++;
                return i;
            }
        }
        public bool CanPlay(int job)=>Started && job>=0 && job<MissionCount && job/PerCity<=Frontier;
        static readonly int[] Unlocks={0,1,2,5,3,7,4,0};
        public int UnlockCity(int id)=>id>=0&&id<Unlocks.Length?Unlocks[id]:int.MaxValue;
        public bool Available(int id)=>Started&&Frontier>=UnlockCity(id);
        static District[] CreateMap()
        {
            var a=new District[Forecast.Cities.Length];for(int i=0;i<a.Length;i++)a[i]=District.New(i);return a;
        }
        public void RecoverMap()
        {
            if(Map==null||Map.Length!=Forecast.Cities.Length)Map=CreateMap();
            for(int i=0;i<Map.Length;i++){Map[i]??=District.New(i);Map[i].Normalize();}
        }
        public void Settle(int job,bool won,int stars,float losses)
        {
            Unlocked=StarsCount;
            var d=Map[job/PerCity];
            if(won){d.visits++;d.building+=.05f+.02f*stars;}
            d.damage+=Mathf.Clamp01(losses/110)-(won?.04f:0);
            d.Normalize();
        }
    }

    public sealed partial class RainTrial
    {
        public District Region=>Book.Map[Sim.Level];
        public string Site(int i)=>Front.Places[Sim.Level][i];

        // Environmental changes are visual feedback only. They never assign
        // extra tasks, start a timer, pay passive income or gate the next city.
        void TendRegion(float dt)
        {
            if(dt<=0 || !Guided || !Sim.Operational)return;
            var d=Region;
            float risk=Sky.Flood+Sky.Vortex+.3f*Sky.Thunder;
            float wet=Sky.Rain+Sky.WildRain*.45f;
            float heat=Forecast.Has(Sim.ActiveMask,Forecast.Heat)?1:0;
            float snow=Sky.Snow+.45f*Sky.WildSnow;
            float clear=Sim.Applied?Sky.Sun:0;
            d.damage+=dt*(risk*.052f-(risk<.05f?.0025f:0));
            d.frost+=dt*(snow*.13f-clear*.05f-wet*.04f);
            d.burn+=dt*((Sim.Level==4||Sim.Level==9?heat*.076f:0)+Sky.Thunder*.014f-wet*.055f);
            d.growth+=dt*(.093f*wet-.04f*heat-.028f*risk);
            d.water+=dt*(wet*3.1f+snow*.55f-heat*1.9f);
            d.energy+=dt*((Sim.Applied?Sky.Wind*1.7f:0)+clear*.45f-risk*2.35f);
            d.nature+=dt*(wet*.84f-heat*.9f-risk*.84f);
            d.Normalize();
        }
    }
}
