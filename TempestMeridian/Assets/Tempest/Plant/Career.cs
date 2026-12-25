using System;
using UnityEngine;

namespace Tempest
{
    [Serializable]
    public sealed partial class Career
    {
        public int Credits, Found, Unlocked, Installed, Order=-1, Quality=-1;
        public bool Started, Muted, HideHints, Stowed, Mounted;
        public bool Precise,Smooth,Infinite,Protected,Wild,LeftHand,SmallTurns;
        public int ShiftRecord,ShiftBest, HeightOffset;
        public int Rank=>Mathf.Clamp(1+Unlocked/4,1,5);
        public int[] Records=new int[40],Stars=new int[40];
        public static readonly string[] Modules={"Dynamo","Autočerpadlo","Chlazení","Generátor blesků","Přesný radar","Vírový rotor","Termostat","Velká nádrž"};
        public static readonly string[] Uses={"+60 kWh a rychlé dobíjení","Průběžně doplní nádrž","Chladí při vysoké zátěži","Odemkne cívky a bouřky","Užší fronta a předpověď","Umožní tornáda","Nastaví teplotu pro úkol","+60 litrů vody"};
        public static readonly int[] Price={180,220,210,270,240,340,185,160};
        public bool Has(int id)=>(Installed & (1<<id))!=0;
        public bool Buy(int id)
        {
            if(Order>=0 || id<0 || id>=Price.Length || Has(id) || Credits<Price[id])return false;
            Order=id;Credits-=Price[id];Mounted=Stowed=false;return true;
        }
        public string Save()=>JsonUtility.ToJson(this);
        public static Career Load(string s)
        {
            Career c=null;
            try { if(!string.IsNullOrEmpty(s))c=JsonUtility.FromJson<Career>(s); }
            catch(ArgumentException){}
            if(c==null || c.Records==null || c.Stars==null)return new Career();
            Array.Resize(ref c.Records,40); Array.Resize(ref c.Stars,40);
            c.RecoverMap();
            c.Order=Mathf.Clamp(c.Order,-1,7); c.Unlocked=Mathf.Clamp(c.Unlocked,0,40);
            c.HeightOffset=Mathf.Clamp(c.HeightOffset,-2,2);
            c.Quality=Mathf.Clamp(c.Quality,-1,2);
            return c;
        }
    }

    public sealed partial class RainTrial
    {
        public readonly Career Book;
        public readonly Front Sky=new Front();
        public readonly int Job;
        public static readonly int[] Areas={0,3,3,4,3,1,2,0,4,5,1,3,4,5,4,5,0,0,2,3, 0,3,1,2, 5,1,0,3, 4,1,5,3, 5,1,2,4, 4,2,5,3};
        public Forecast.Order Task=>Forecast.Orders[Job];
        public int GoalSite=>Crisis?IncidentSite:Areas[Job];
        public bool First=>Guided && Job==0;
        public int Needed=>Free?-1:Task.Effect==Forecast.Tornado&&!Upgrade(5)?5:
            (Task.Effect==Forecast.Storm||Task.Effect==Forecast.Tornado)&&!Upgrade(3)?3:-1;
        public bool Upgrade(int id)=>Book.Has(id) || Free && (id==3 || id==5);
        public bool Failed, Blackout, Torch, PanelOpen, Isolated, Armed, Uncovered, Coil, InTown, TargetSet;
        public float Lock,Key,Trip,GateLift,Progress,Harm,Damage,Runoff,Harvest,CityCut,FaultAge,Delivery,HoldTime;
        public int Stars,Bonus,Earned,Approval=100,TimeBonus;
        public float Remaining=>Crisis?TimeLeft:Mathf.Max(0,320-Mathf.Min(6,Job/4)*30-Elapsed);
        public bool Over=>Won||Failed;
        public bool Down=>!Sim.Operational || Isolated || Blackout;
        public Action Save;
        public void Refit()
        {
            Sim.Profile.upgrades=(Upgrade(7)?1:0)|(Upgrade(0)?2:0)|(Upgrade(4)?4:0)|(Upgrade(0)?8:0);
            Sim.Placed=Sim.Online=3|(Upgrade(3)?4:0)|(Upgrade(5)?8:0);
            if(Sim.Fault==Forecast.Defect.Module){Sim.Online&=~(1<<Sim.FaultModule);Sim.Placed=Sim.Online;}
            if(Upgrade(6) && Guided)
                Value[0]=Task.Effect==Forecast.Snow||Task.Effect==Forecast.Blizzard?.16f:Task.Effect==Forecast.Heat?1:.64f;
            SetDials();
        }
        public bool Buy(int id)
        {
            if(!Book.Buy(id))return false;
            Sound?.Invoke("press");Delivery=0;Save?.Invoke();return true;
        }
        public void RegisterModule()
        {
            if(Book.Order<0||!Book.Mounted)return;
            Book.Installed|=1<<Book.Order;
            if(Book.Order==7)Sim.Water+=60;
            if(Book.Order==0)Sim.Energy+=60;
            Book.Order=-1; Book.Stowed=Book.Mounted=false;
            Refit();Save?.Invoke();Sound?.Invoke("success");Alert?.Invoke("Modul zapojen");
        }
        void Result(bool ok)
        {
            Won=ok; Failed=!ok;
            int efficiency=Mathf.RoundToInt(Mathf.Max(0,140-Sim.UsedWater-1.6f*Sim.UsedEnergy));
            TimeBonus=ok?Mathf.RoundToInt(Remaining):0;
            SelfBonus=ok&&Job>0?Mathf.Max(0,120-HintLevel*40):0;
            Bonus=efficiency+TimeBonus+SelfBonus;
            Stars=!ok?0:Damage<4 && Approval>=85 && (Job!=0||Harvest>=90)?3:Damage<24 && Approval>=60?2:1;
            FinalScore=ok?Mathf.Max(1,300+100*Stars+Approval+Bonus+Sim.Score-Mathf.RoundToInt(Damage)*4):0;
            Earned=ok?140+Stars*40+efficiency/3:0;
            Book.Credits+=Earned;
            Book.Records[Job]=Math.Max(Book.Records[Job],FinalScore);
            Book.Stars[Job]=Math.Max(Book.Stars[Job],Stars);
            if(ok)Book.Unlocked=Math.Max(Book.Unlocked,Job+1);
            Book.Settle(Job,ok,Stars,Damage);
            Save?.Invoke();Sound?.Invoke(ok?"win":"error");
        }
        public void Shutdown()
        {
            Sim.Stop();Sky.Disperse();Sound?.Invoke("lever");
            if(First && Harvest>=75)Result(Damage<75);
            else if(First && Harvest>0)Alert?.Invoke("Pole ještě potřebuje vláhu");
        }
        public int Repair
        {
            get {
                if(!Down)return -1;
                if(Blackout&&!Torch)return Lamp;
                if(!PanelOpen)return Door;
                if(!Isolated&&(Blackout||Sim.Fault!=Forecast.Defect.None))return Cut;
                if(!Sim.Fused)return Cartridge;
                if(!Sim.Wired)return Lead;
                if(Sim.Fault==Forecast.Defect.Hot)return Cool;
                if(Sim.Fault==Forecast.Defect.Module)return Spare;
                if(Sim.Energy<2)return Cell;
                return Ignition;
            }
        }
        void Trouble()
        {
            if(Sim.Fault==Forecast.Defect.None && (Sim.Energy>0 || !Sim.Started) || Blackout)return;
            Blackout=true;PanelOpen=false;Torch=false;Isolated=false;Sim.Started=false; Sim.Charging=false;
            Sim.Stop();Armed=false;Uncovered=false;FaultAge=0;Key=0;CityCut=21;
            Alert?.Invoke("Výpadek   /   Servis generátoru");
        }
        public void Startup()
        {
            if(Sim.Energy<2 || !Sim.Fused || !Sim.Wired || Sim.Fault!=Forecast.Defect.None)return;
            bool outage=Blackout;
            Isolated=Blackout=false;Torch=false;PanelOpen=false;Key=0;
            if(!Sim.Started)Sim.Generator();
            else if(Sim.Energy<Sim.ChargeMax)Sim.Generator();
            if(!Book.Started&&!Free){Book.Started=true;Save?.Invoke();}
            if(outage){Sim.Basin=Mathf.Max(Sim.Basin,Sky.Flood*.88f);}
            SetDials();
        }
        bool squareAtRisk=>Sky.RainAt(0,12.85f)>.4f && Sim.RainTime>1.5f;
        int Plan
        {
            get
            {
                if(Over)return -1;
                if(!Connected)return Hose;
                if(Lock<.8f)return Collar;
                if(Valve<.8f)return Gate;
                if(Strokes<3)return Pump;
                if(Repair>=0)return Repair;
                if(Book.Order>=0)return !Book.Stowed?Crate:!Book.Mounted?Unit:Wire;
                if(Sim.Water<3 && !Sim.Applied && !Upgrade(1))return Pump;
                if(Sim.Energy<2&&!Sim.Charging)return Ignition;
                if(Crisis)return ResponseHint;
                if(Sandbox)return LocalPlan;
                if(!Guided)return -1;
                if(Needed>=0)return Pad;
                if(First && Sim.Applied && (Harvest>=92||Sim.Live[1]+Sim.Live[2]>176||Sim.RainTime>10||squareAtRisk))return StopBar;
                if(Sky.Target!=GoalSite||!TargetSet)return Wheel;
                int effect=Task.Effect;
                if((!First||Sim.Dial[1]>=70&&Sim.Dial[1]<=86&&Sim.Dial[2]>=70&&Sim.Dial[2]<=86&&Sim.Dial[3]<=50) && Sim.Applied && !Sim.Dirty && (Forecast.Has(Sim.ActiveMask,effect)||Sim.Transition>0) && Conditions)return -1;
                if(effect==Forecast.Bow && Sim.Sunbow>0)return -1;
                int temp=Forecast.Degrees(Sim.Dial[0]),h=Sim.Dial[1],c=Sim.Dial[2],w=Sim.Dial[3];
                if(effect==Forecast.Clear || effect==Forecast.Heat || effect==Forecast.Bow && Sim.RainMemory>0)
                {
                    if(temp<(effect==Forecast.Heat?30:10))return Heat;
                    if(c>25)return Mist;
                    if(effect==Forecast.Heat && h>35)return Moisture;
                    if(Job==11&&w>25)return Blower;
                }
                else if(effect==Forecast.Overcast)
                { if(h>=60)return Moisture; if(c<65)return Mist; }
                else if(effect==Forecast.Gale)
                { if(w<70)return Blower;if((Job==12||Job==22)&&c>=60)return Mist; }
                else
                {
                    bool snow=effect==Forecast.Snow||effect==Forecast.Blizzard;
                    bool charge=effect==Forecast.Storm||effect==Forecast.Tornado;
                    if(snow?temp>0:temp<1)return Heat;
                    int min=First||effect==Forecast.Flood?70:60;
                    if(h<min || First&&h>86)return Moisture;
                    if(c<min || First&&c>86)return Mist;
                    if(First && w>50 || Job==18 && w>=65 || Job==15 && w>=85)return Blower;
                    if(w<(effect==Forecast.Blizzard?65:effect==Forecast.Tornado?85:charge?45:0))return Blower;
                    if(charge&&!Coil)return Jumper;
                    if(charge&&Sim.Dial[4]<(effect==Forecast.Tornado?80:50))return Charge;
                    if(Sim.Applied&&!Sim.Dirty && (effect==Forecast.Flood || effect==Forecast.Bow))return -1;
                }
                return !Uncovered&&!Armed?Cover:!Armed?Safety:Release;
            }
        }
        bool Conditions=>Job switch {
            11=>Sim.Live[3]<=25&&Sim.Basin<.16f,12 or 22=>!Forecast.Has(Sim.ActiveMask,Forecast.Rain),
            15=>!Forecast.Has(Sim.ActiveMask,Forecast.Tornado),18=>!Forecast.Has(Sim.ActiveMask,Forecast.Blizzard),_=>true};
        void Run(float dt)
        {
            if(Over)
            {
                if(Job==0 && !Sim.Applied)
                {
                    Sim.Tick(dt,InTown);
                    Sky.TakeSample(Sim,dt,Upgrade(4),false);
                }
                return;
            }
            if(Sandbox&&Book.Infinite){Sim.Energy=Sim.ChargeMax;Sim.Water=Sim.Capacity;}
            if(Sandbox&&Book.Protected){Sim.HeatLoad=0;Sim.Stress=0;FaultAge=0;}
            if(Book.Order>=0)Delivery=Mathf.Min(1,Delivery+dt*.54f);
            if(Upgrade(1)&&Connected&&Valve>=.8f&&!Down)Sim.Water=Mathf.Min(Sim.Capacity,Sim.Water+dt*4);
            if(Upgrade(2))Sim.HeatLoad=Mathf.Max(0,Sim.HeatLoad-2.2f*dt);
            if(Upgrade(0)&&Sim.Charging)Sim.Energy=Mathf.Min(Sim.ChargeMax,Sim.Energy+dt*9);
            if(Sim.Applied&&Sim.Scene[4]>.75f)
            {
                FaultAge+=dt;
                if(FaultAge>6)CityCut=8;
                if(FaultAge>(Upgrade(0)?26:14)&&!Blackout)Sim.Breakdown(Forecast.Defect.Fuse);
            }
            else if(!Blackout)FaultAge=Mathf.Max(0,FaultAge-dt*.3f);
            // The agricultural sluice absorbs the early flow. Saturation follows
            // sustained rain, or an immediate downpour over the flood plain.
            if(First && Sim.Applied && Sim.Live[1]+Sim.Live[2]<=176 && Sim.RainTime<10)
                Sim.Basin=Mathf.Min(.34f,Sim.Basin);
            Sim.Tick(dt,InTown);
            if(Book.Found!=Sim.Profile.discoveries)
            {
                Book.Found=Sim.Profile.discoveries;Book.Credits+=Sim.LastGain; Save?.Invoke();
            }
            Trouble();
            CityCut=Mathf.Max(0,CityCut-dt);
            Sky.Blackout=CityCut>0||Blackout;
            Sky.TakeSample(Sim,dt,Upgrade(4),Blackout);
            UpdatePhenomena(dt);
            TendRegion(dt);
            if(Free){RunShift(dt);return;}
            if(Job>=4 && Sim.Operational)LocalWeather(dt);
            if(Sim.Operational||Blackout)Elapsed+=dt;
            if(Remaining<=0){Result(false);return;}
            float field=Sky.RainAt(-1.9f,3.05f),square=Sky.RainAt(0,12.85f);
            if(First)
            {
                Harm+=square*dt*14;
                if(field>.88f)Damage+=dt*16;
                if(field>=.64f && field<=.88f)
                {
                    Rained+=dt;
                    Harvest=Mathf.Min(100,Harvest+dt*20);
                }
                if(Sim.Basin>.92f)Damage+=dt*10;
                if(Sim.RainTime>14)Damage+=dt*9;
                if(Sim.RainTime>2 && square>.3f)Damage+=dt*square*2.7f;
                Progress=Harvest*.01f;
                if(Damage>75){Result(false);return;}
            }
            else
            {
                Damage+=dt*(Sky.Vortex*1.6f+Sky.Flood*1.2f);
                Harm+=dt*(Sky.Thunder*.9f+Sky.Vortex*1.2f);
                Vector2 goal=Front.Sites[GoalSite];
                bool match=!Down&&Sim.Applied&&Sim.Transition<=0&&Forecast.Has(Sim.ActiveMask,Task.Effect)
                    && Conditions && Sky.Target==GoalSite && Sky.Weight(goal.x,goal.y)>.67f && (!Task.Visit||InTown);
                HoldTime=match?HoldTime+dt:0; Progress=Mathf.Clamp01(HoldTime/Task.Seconds);
                if(Progress>=1){Result(true);return;}
            }
            Approval=Mathf.RoundToInt(Mathf.Clamp(100-Harm-Damage*.52f,0,100));
        }
    }
}
