using UnityEngine;
using System;

namespace Tempest
{
    // Physical set-points drive the weather simulator in each game mode.
    public sealed partial class RainTrial
    {
        public const float HumiditySweep=300;
        public const int Hose=0, Gate=1, Pump=2, Heat=3, Moisture=4, Mist=5, Blower=6, Release=7, Charge=8, Socket=9;
        public const int Collar=10,Door=11,Cartridge=12,Lead=13,Ignition=14,Cut=15,Cell=16,Cool=17,Lamp=18,Spare=19,
            RadarTarget=20,Cover=21,Safety=22,StopBar=23,Jumper=24,Crate=25,Unit=26,Wire=27,Pad=28,Market=29;
        public static readonly int[] Zone={0,0,0,1,1,1,1,2,2,0,0,4,4,4,4,4,4,4,4,4,5,2,2,2,2,6,6,6,2,6};
        public static bool Back(int zone)=>zone>=4;
        public static Vector3 Face(int zone)=>Back(zone)?Vector3.back:Vector3.forward;
        public static readonly float[] Centre={-7,7,0,0,-7,0,7};
        public static readonly Vector3 Rest=new Vector3(-1.12f,1.15f,-.12f), Port=new Vector3(-.57f,1.34f,-.16f);
        public const float Z=-1.45f;
        public Vector3 Nozzle=Rest;
        public bool Connected, Free, Won;
        public readonly bool Playground;
        public bool CanMakeWeather=>Guided||Playground;
        public float Valve,Stroke,Lever,Rained,Elapsed;
        public int Strokes,FinalScore;
        public readonly Forecast Sim;
        public readonly float[] Value={.18f,.25f,.10f,.15f,0};
        public Action<string> Sound;
        public Action<string> Alert;
        bool pumpDown,tripped,stopLatched,releaseTried;
        public const float ReleaseCatch=.67f,StopCatch=.55f;
        public bool StoppedAtCatch=>stopLatched;
        public bool ReleaseBlocked=>releaseTried&&!tripped;
        public RainTrial(bool free=false,int level=0,Career book=null,int job=0,bool playground=false)
        {
            Job=Mathf.Clamp(job,0,Forecast.Orders.Length-1);Free=free;Book=book??new Career();
            openingBalance=Book.Credits;
            Playground=free&&playground&&Book.CanPlay(level*Career.PerCity);
            if(!Free)level=Job/Career.PerCity;
            Sim=new Forecast(new Workshop{discoveries=Book.Found},level,true){Water=0,Dryness=!Free&&Job==0?.96f:.2f};
            Sim.Cue=cue=>Sound?.Invoke(cue=="activate"&&Sim.Profile.Own(3)?"fastRelease":cue);
            Sim.Message=msg=>Alert?.Invoke(msg);
            Sim.Fused=Sim.Wired=Sim.Started=Book.Started;
            if(Book.Started)
            {
                Strokes=3;Connected=true;Valve=Lock=1;Nozzle=Port;
                Value[0]=.66f;
            }
            Sky.Hour=Free?15:Task.Hour;
            Sky.Season=level==1||level==8?3.1f:level==3||level==6||level==9?1.15f:level==4?2.45f:.32f;
            // Every job requires an explicit tap, including replays.
            TargetSet=false;
            Sky.Target=Free?3:Job<Career.PerCity?(GoalSite==0?1:GoalSite-1):GoalSite==0?3:0;
            Sky.Center=Front.Sites[Sky.Target];Sky.Steering=Sky.Target*.2f;
            PrepareWeather();
            Refit();if(Connected)Sim.Water=Sim.Capacity; Sim.Energy=Sim.ChargeMax;
            if(Book.Order>=0)Delivery=1;
        }
        public bool Guided=>!Free && !Over;
        public int Next=>Plan;
        public static Vector3 Origin(int zone)=>new Vector3(Centre[zone],0,Back(zone)?-5.22f:Z);
        public static Vector3 Rotate(int zone,Vector3 position)=>Back(zone)?new Vector3(-position.x,position.y,-position.z):position;
        public Vector3 Local(int id)
        {
            if(id>=Collar)return Part(id);
            switch(id)
            {
                case Hose:return Nozzle;
                case Socket:return Port;
                case Gate:return new Vector3(.05f,1.38f,-.20f);
                case Pump:return new Vector3(.71f,1.52f-.47f*Stroke,-.26f);
                case Heat:return new Vector3(-1.09f,1.02f+.62f*Value[0],-.16f);
                case Moisture:return new Vector3(-.38f,1.36f,-.18f);
                case Mist:return new Vector3(.39f,1.70f-.62f*Value[2],-.24f);
                case Blower:return new Vector3(1.1f,1.04f+.56f*Value[3],-.22f);
                case Charge:return new Vector3(.67f,1.02f+.35f*Value[4],-.14f);
                default:return new Vector3(0,1.38f-.50f*Lever,-.27f-.13f*Mathf.Sin(Lever*Mathf.PI));
            }
        }
        public Vector3 Point(int id)=>Origin(Zone[id])+Rotate(Zone[id],Local(id));
        public float Setting(int id)=>Latch(id)?GripTravel(id):id==Collar?Lock:id==Ignition?Key:id==StopBar?Trip:id==Gate?Valve:id==Pump?Stroke:id==Release?Lever:id==Charge?Value[4]:id>=Heat && id<=Blower?Value[id-Heat]:0;
        public static float Range(int id)=>id switch {Door=>.44f,Cover=>.21f,Cut=>-.086f,Crate=>.39f,StopBar=>-.36f,Pump=>-.47f,Heat=>.62f,Mist=>-.62f,Blower=>.56f,Release=>-.50f,Charge=>.35f,_=>1};
        public void SetDials()
        {
            for(int i=0;i<5;i++)Sim.Set(i,Mathf.RoundToInt(Value[i]*100));
        }
        public void Attach(bool ok)
        {
            if(ok)
            {
                Connected=true;Nozzle=Port; Sound?.Invoke("hose");
            }
            else { Nozzle=Connected?Port:Rest; Sound?.Invoke("drop"); }
        }
        public bool Allowed(int id)
        {
            if(RepairLesson)return id>=Door&&id<=Spare&&id==Repair&&Enabled(id);
            if(!CanMakeWeather && (id==Release||id==Safety||id==Cover||id==StopBar))return false;
            if(id==Hose)return !Connected;
            if(id>=Collar)return Enabled(id);
            if(id==Gate)return Connected&&Lock>=.8f;
            if(id==Pump)return Connected && Valve>=.8f;
            if(id==Charge)return Upgrade(3)&&Coil&&!Down;
            if(id>=Heat&&id<=Release)return !Down;
            return id!=Socket;
        }
        public void Change(int id,float amount)
        {
            if(!Allowed(id))return;
            float v=Mathf.Clamp01(amount);
            if(Latch(id))pulls[id]=v;
            else if(id==Collar)Lock=v;
            else if(id==Ignition)Key=v;
            else if(id==StopBar)
            {
                Trip=v;
                if(v>=StopCatch&&!stopLatched)
                {
                    stopLatched=true;
                    Shutdown();
                }
            }
            else if(id==Gate) Valve=v;
            else if(id==Pump)
            {
                Stroke=v;
                if(v<.26f)pumpDown=false;
                if(v>=.72f && !pumpDown)
                {
                    Strokes=Mathf.Min(3,Strokes+1); Sim.Water=Mathf.Min(Sim.Capacity,Sim.Water+Sim.Capacity/3f+.001f);
                    pumpDown=true;
                }
            }
            else if(id==Release)
            {
                Lever=v;
                if(v>=ReleaseCatch&&!releaseTried)
                {
                    // One mechanical crossing per grip, even if a blocked
                    // switch is subsequently armed with the opposite hand.
                    releaseTried=true;
                    FireDischarge();
                }
            }
            else if(id>=Heat && id<=Blower || id==Charge)
            {
                Value[id==Charge?4:id-Heat]=id==Blower?Mathf.Round(v*10)*.1f:v;
                SetDials();
                Trim(id==Charge?4:id-Heat);
            }
        }
        // Sound, the short release cue and the mechanical latch share a single detent.
        public bool ReadyToRelease(int id)=>id switch
        {
            Gate=>Valve>=.8f, Collar=>Lock>=.72f, Ignition=>Key>.59f,
            Release=>Lever>=ReleaseCatch, StopBar=>Trip>=StopCatch, Pump=>Stroke>=.72f,
            _=>Latch(id)&&pulls[id]>=.64f
        };
        public void Drop(int id)
        {
            if(Latch(id))
            {
                if(ReadyToRelease(id))Press(id);
                pulls[id]=0;
                return;
            }
            if(id==Gate && ReadyToRelease(id))Valve=1;
            if(id==Collar){ Lock=ReadyToRelease(id)?1:0; if(Lock>0) Sound?.Invoke("lock"); }
            if(id==Ignition){ if(ReadyToRelease(id))Startup(); Key=0; }
            if(id==StopBar){Trip=0;stopLatched=false;}
        }
        void FireDischarge()
        {
            if(stopLatched){Alert?.Invoke("Uvolni STOP");return;}
            if(!Armed){ Alert?.Invoke("Odklop kryt a odjisti výpusť");Sound?.Invoke("error");return; }
            if(Sim.Activate())
            {
                tripped=true;burstAge=0;Sky.LaunchClock=0;
                releaseRate=Sim.Transition<1?2:1;
                Sound?.Invoke("lever");
            }
        }
        float releaseRate=1;
        public const float ImpactAt=1.34f;
        internal const int ContactCount=6;
        internal static float ContactAt(int i)=>.22f+.218f*i-.005f*i*i;
        public float ReleaseTime=>Sim.Applied?Sky.LaunchClock:9;
        public float Recoil=>Impact(ReleaseTime-ImpactAt);
        static float Impact(float elapsed)=>elapsed<0||elapsed>.56f?0:Mathf.Exp(-7.3f*elapsed);
        public void Tick(float dt,bool pumping,bool pulling)
        {
            if(!pumping) { Stroke=Mathf.MoveTowards(Stroke,0,dt*3.1f); if(Stroke<.26f)pumpDown=false; }
            if(!pulling)
            {
                Lever=Mathf.MoveTowards(Lever,0,dt*1.35f);
                if(Lever==0)tripped=releaseTried=false;
            }
            burstAge+=dt;
            float clock=burstAge+Mathf.Min(burstAge*(releaseRate-1),ImpactAt*(1-1/releaseRate));
            Sky.LaunchClock=Sim.Applied?clock:9;
            Sky.Burst=Sim.Applied?Mathf.Clamp01(Mathf.Min(clock/ImpactAt,(4f-clock)/(4f-ImpactAt))):0;
            Run(dt);
            if(!Sim.Applied){Sky.Burst=0;Sky.LaunchClock=9;}
        }
        public static readonly Vector3 CoilAnchor=new Vector3(1.01f,1.706f,-.211f);
        public bool CanPull=>!releaseTried;
        public string ReleaseIssue=>stopLatched?"Uvolni STOP":!Armed?"Odjisti výpusť":Sim.ActivationIssue(Sim.Evaluate(Sim.Dial));
    }
}
