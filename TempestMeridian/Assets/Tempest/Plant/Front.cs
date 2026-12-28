using UnityEngine;

namespace Tempest
{
    // Coordinates are shared with the relief table, weather renderer and city simulation.
    public sealed class Front
    {
        public static readonly string[][] Places={
            new[]{"Pole","Turbíny","Hory","Festival","Přístav","Jezero"},
            new[]{"Nástup","Chaty","Hřeben","Svah","Lanovka","Kluziště"},
            new[]{"Park","Věže","Centrum","Metro","Bulvár","Fontány"},
            new[]{"Pláž","Hotely","Útesy","Molo","Regata","Laguna"},
            new[]{"Pila","Les","Hřeben","Nádraží","Přístav","Jezero"},
            new[]{"Pole","Mlýn","Pastviny","Stodola","Sila","Rybník"},
            new[]{"Duny","Soláry","Útesy","Věž","Oáza","Studna"},
            new[]{"Sklady","Chlazení","Hutě","Komíny","Vlečka","Nádrže"},
            new[]{"Tábor","Radar","Ledovec","Trhlina","Základna","Kry"},
            new[]{"Popel","Láva","Kaldera","Sopka","Stanice","Pramen"}};
        public static readonly Vector2[] Sites={
            new Vector2(-1.9f,3.05f),new Vector2(-4,9),new Vector2(-3.5f,17.4f),
            new Vector2(0,12.85f),new Vector2(2.2f,6.7f),new Vector2(2.05f,3)};
        public float Hour=10, Season=.29f, Heading, Radius=5.8f, Rain,Snow,Wind,Sun=.8f,Thunder,Flood,Vortex;
        public float PrevRain,PrevSnow,PrevWind,PrevRadius=5.8f;
        public Vector2 Center=Sites[0],PrevCenter=Sites[0];
        public int Phenomena;
        public int Quality=2, Target;
        public bool Blackout;
        public float LaunchClock=9;
        public float Burst,WildRain,WildSnow,WildWind,WildThunder;
        public Vector2 NativeCenter;
        public float WildWeight(float x,float z)=>Spread(NativeCenter,5.1f,x,z);
        public float Steering;
        public int Degrees=17;
        readonly float[] wet=new float[6],cover=new float[6];
        readonly float[] localRain=new float[6],localSnow=new float[6],localWind=new float[6];
        float age;
        static float Spread(Vector2 p,float r,float x,float z)
        {
            float a=p.x-x,b=p.y-z;
            float d=(a*a+b*b)/(r*r);
            return d>4?0:Mathf.Exp(-1.5f*d);
        }
        public float Weight(float x,float z)=>Spread(Center,Radius,x,z);
        float Reach(float x,float z,float[] deposits,float r)
        {
            float max=0;
            for(int i=0;i<6;i++)if(deposits[i]>max)
                max=Mathf.Max(max,deposits[i]*Spread(Sites[i],r,x,z));
            return max;
        }
        public float RainAt(float x,float z)=>Mathf.Max(WildRain*WildWeight(x,z),Mathf.Max(Rain*Weight(x,z),Reach(x,z,localRain,4.35f)));
        public float SnowAt(float x,float z)=>Mathf.Max(WildSnow*WildWeight(x,z),Mathf.Max(Snow*Weight(x,z),Reach(x,z,localSnow,4.6f)));
        public float WindAt(float x,float z)=>Mathf.Max(WildWind*WildWeight(x,z),Mathf.Max(Wind*(.12f+.88f*Weight(x,z)),Reach(x,z,localWind,5.1f)));
        public float WetAt(float x,float z)=>Reach(x,z,wet,6);
        public float SnowCoverAt(float x,float z)=>Reach(x,z,cover,6);
        public int Temperature(int i)
        {
            Vector2 s=Sites[i];
            float local=Weight(s.x,s.y);
            float ambient=13+10*Mathf.Sin(Season*1.5708f)-6*Mathf.Cos(Hour*.262f)-(i==2?10:0);
            return Mathf.RoundToInt(Mathf.Lerp(ambient,Degrees,local)-12*localSnow[i]-WildSnow*WildWeight(s.x,s.y)*17);
        }
        public void Aim(float v)
        {
            Steering=Mathf.Clamp01(v);int i=Mathf.RoundToInt(Steering*5);
            if(i==Target)return;
            if(Rain+Snow+Wind>.2f && Vector2.Distance(Center,Sites[Target])<2.8f)
            {
                PrevCenter=Center; PrevRadius=Radius; PrevRain=Rain; PrevWind=Wind; PrevSnow=Snow;
                localRain[Target]=Rain; localWind[Target]=Wind; localSnow[Target]=Snow;
            }
            Target=i;
        }
        public void TakeSample(Forecast sim,float dt,bool advanced,bool crisis)
        {
            age+=dt;
            Hour=Mathf.Repeat(Hour+dt*.065f,24);
            Season=Mathf.Repeat(Season+dt/640,4);
            var a=sim.Scene;
            
            if(!crisis || a[4]>=Thunder)
            {
                Rain=a[0]; Snow=a[2]; Wind=a[1]; Sun=a[3]; Thunder=a[4]; Flood=a[5]; Vortex=a[6];
            }
            else
            {
                float decay=dt*.003f;
                Thunder=Mathf.Max(.12f,Thunder-decay);Vortex=Mathf.Max(0,Vortex-decay);
                Flood=Mathf.Clamp01(Flood+Rain*dt*.04f);Wind=Mathf.Max(.25f,Wind-decay);
            }
            Degrees=Forecast.Degrees(sim.Applied?sim.Live[0]:sim.Dial[0]);
            Heading=Steering*260-130;
            Radius=(advanced?4.65f:5.8f)+Wind*1.4f;
            float radians=Heading*Mathf.Deg2Rad;
            Vector2 drift=new Vector2(Mathf.Sin(radians),Mathf.Cos(radians))*(Mathf.Sin(age*.6f)*.38f+1.25f)*Wind;
            Center=Vector2.MoveTowards(Center,Sites[Target]+drift,dt*(3.25f+Wind*5));
            for(int i=0;i<6;i++)
            {
                Vector2 p=Sites[i];
                float decay=i==Target?.55f:.010f;
                localRain[i]=Mathf.Max(0,localRain[i]-dt*decay);
                localSnow[i]=Mathf.Max(0,localSnow[i]-dt*decay);
                localWind[i]=Mathf.Max(0,localWind[i]-dt*decay);
                float r=RainAt(p.x,p.y),s=SnowAt(p.x,p.y);
                wet[i]=Mathf.Clamp01(wet[i]+dt*(.24f*r-.023f*Sun));
                cover[i]=Mathf.Clamp01(cover[i]+dt*(.16f*s-.07f*r-(Temperature(i)>0?.025f:0)));
            }
            PrevSnow=Mathf.Max(0,PrevSnow-dt*.01f);PrevRain=Mathf.Max(0,PrevRain-dt*.01f);PrevWind=Mathf.Max(0,PrevWind-dt*.01f);
        }
        public void Disperse()
        {
            for(int i=0;i<6;i++)localRain[i]=localSnow[i]=localWind[i]=0;
            PrevRain=PrevSnow=PrevWind=0;
        }
    }
}
