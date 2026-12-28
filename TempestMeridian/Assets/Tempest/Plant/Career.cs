using System;
using UnityEngine;

namespace Tempest
{
    [Serializable]
    public sealed partial class Career
    {
        public int Credits, Found, Unlocked, Installed, Order=-1, Quality=-1;
        public bool Started, RadarTrained, RepairTrained, Muted, HideHints, Stowed, Mounted;
        public bool Precise,LeftHand,SmallTurns,SteadyView,FixedReach,RayControl;
        public float Reach;
        public bool Smooth=true;
        public int InputRevision;
        public const int MinHeightStep=-6,MaxHeightStep=2;
        public const float HeightStep=.08f;
        public int HeightOffset;
        public float HeightAdjustment=>HeightOffset*HeightStep;
        // Zero also selects strong feedback for saves predating this setting.
        public int Vibration,MusicLevel;
        public int Rank=>Mathf.Clamp(1+Unlocked/10,1,5);
        public int[] Records=new int[MissionCount],Stars=new int[MissionCount];
        public static readonly string[] Modules={"Dynamo","Autočerpadlo","Chlazení","Generátor blesků","Přesný radar","Vírový rotor","Termostat","Velká nádrž"};
        public static readonly string[] Uses={"+60 kWh a rychlé dobíjení","Průběžně doplní nádrž","Chladí při vysoké zátěži","Odemkne cívky a bouřky","Užší fronta a předpověď","Umožní tornáda","Nastaví teplotu pro úkol","+60 litrů vody"};
        public static readonly int[] Price={180,220,210,270,240,340,185,160};
        public bool Has(int id)=>(Installed & (1<<id))!=0;
        public bool Buy(int id)
        {
            if(Order>=0 || id<0 || id>=Price.Length || !Available(id) || Has(id) || Credits<Price[id])return false;
            Order=id;Credits-=Price[id];Mounted=Stowed=false;return true;
        }
        public string Save()
        {
            RouteRevision=1;
            InputRevision=1;
            return JsonUtility.ToJson(this);
        }
        public static Career Load(string s)
        {
            Career c=null;
            try { if(!string.IsNullOrEmpty(s))c=JsonUtility.FromJson<Career>(s); }
            catch(ArgumentException){}
            if(c==null)return new Career();
            // Earlier saves defaulted to teleport only. Apply the new walk default once.
            if(c.InputRevision==0){c.Smooth=true;c.InputRevision=1;}
            // Old mission IDs describe different objectives. Keep the hardware,
            // preferences and currency, never grant unrelated route victories.
            if(c.RouteRevision!=1 || c.Stars?.Length==40)
            {
                c.Stars=new int[MissionCount];c.Records=new int[MissionCount];
                c.RouteRevision=1;
            }
            Array.Resize(ref c.Records,MissionCount); Array.Resize(ref c.Stars,MissionCount);
            for(int i=0;i<MissionCount;i++)
            {
                c.Stars[i]=Mathf.Clamp(c.Stars[i],0,3);
                c.Records[i]=Mathf.Max(0,c.Records[i]);
            }
            c.Credits=Mathf.Max(0,c.Credits);
            c.RecoverMap();
            // An invalid or completed order cannot become a different delivery
            // after loading. Retain the paid module's actual installation stage.
            if(c.Order<0 || c.Order>=Price.Length || c.Has(c.Order))
            {
                c.Order=-1;
                c.Stowed=c.Mounted=false;
            }
            else if(c.Mounted)c.Stowed=true;
            c.Unlocked=c.StarsCount;
            c.HeightOffset=Mathf.Clamp(c.HeightOffset,MinHeightStep,MaxHeightStep);
            if(c.MusicLevel<0||c.MusicLevel>2)c.MusicLevel=0;
            if(!(c.Reach>=.30f && c.Reach<=.72f))c.Reach=0;
            if(c.Vibration<0||c.Vibration>2)c.Vibration=0;
            c.Quality=Mathf.Clamp(c.Quality,-1,2);
            return c;
        }
    }

    public sealed partial class RainTrial
    {
        public const int HarvestTarget=90;
        public readonly Career Book;
        public readonly Front Sky=new Front();
        public readonly int Job;
        public static readonly int[] Areas=Array.ConvertAll(Forecast.Orders,order=>order.Site);
        public Forecast.Order Task=>Forecast.Orders[Job];
        public int GoalSite=>RadarLesson?PracticeSite:Free?Sky.Target:Task.Site;
        public bool First=>Guided && Job==0;
        public int Needed=>Free || Task.Module<0?-1:!Upgrade(3)?3:Task.Module==5&&!Upgrade(5)?5:-1;
        public bool Upgrade(int id)=>Book.Has(id);
        public bool Failed, Blackout, Torch, PanelOpen, Isolated, Armed, Uncovered, Coil, InTown, TargetSet;
        public float Lock,Key,Trip,GateLift,Progress,Harm,Damage,Runoff,Harvest,CityCut,FaultAge,Delivery,HoldTime;
        public int Stars,Bonus,Earned,Approval=100,TimeBonus;
        public float Remaining=>Timed?Mathf.Max(0,Task.Limit-Elapsed):0;
        public bool Over=>Won||Failed;
        public bool Down=>!Sim.Operational || Isolated || Blackout;
        public Action Save;
        public void Refit()
        {
            Sim.Profile.upgrades=(Upgrade(7)?1:0)|(Upgrade(0)?2:0)|(Upgrade(4)?4:0)|(Upgrade(0)?8:0);
            Sim.Placed=Sim.Online=3|(Upgrade(3)?4:0)|(Upgrade(5)?8:0);
            if(Sim.Fault==Forecast.Defect.Module){Sim.Online&=~(1<<Sim.FaultModule);Sim.Placed=Sim.Online;}
            if(Upgrade(6) && Guided)
                Value[0]=Step.Thermostat;
            SetDials();
        }
        public bool Buy(int id)
        {
            if(!Book.Buy(id))return false;
            spent+=Career.Price[id];purchased|=1<<id;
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
        void UpdateApproval()=>Approval=MissionReceipt.Satisfaction(Harm,Damage);
        void Result(bool ok)
        {
            if(Over||Free)return;
            Won=ok; Failed=!ok;
            SettleMission(ok);
            Save?.Invoke();Sound?.Invoke(ok?"win":"error");
        }
        public void Shutdown()
        {
            bool confirmed=Guided&&AwaitingStop&&Matched;
            Sim.Stop();Sky.Disperse();Sky.LaunchClock=9;Sky.Burst=0;Sound?.Invoke("lever");
            AwaitingStop=false;
            if(confirmed)AdvanceStage();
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
            if(!Book.Started&&Strokes<3){Alert?.Invoke("Nejdřív naplň nádrž");return;}
            // A running generator can still recharge a nearly flat battery.
            // A complete outage requires the service sequence and a fresh cell.
            if(!Sim.Fused || !Sim.Wired || Sim.Fault!=Forecast.Defect.None)return;
            if(Sim.Energy<2 && (!Sim.Started||Sim.Energy<=0||Blackout||Isolated))return;
            bool outage=Blackout;
            Isolated=Blackout=false;Torch=false;PanelOpen=false;Key=0;
            if(!Sim.Started)Sim.Generator();
            else if(Sim.Energy<Sim.ChargeMax)Sim.Generator();
            if(!Book.Started&&Sim.Operational){Book.Started=true;Save?.Invoke();}
            if(outage){Sim.Basin=Mathf.Max(Sim.Basin,Sky.Flood*.88f);}
            if(RepairLesson && Sim.Operational)
            {
                CityCut=0;Sky.Blackout=false;
                Book.RepairTrained=true;
                Save?.Invoke();
            }
            SetDials();
        }
        int Plan
        {
            get
            {
                if(Over)return -1;
                if(Blackout || RepairLesson)return Repair;
                if(!Connected)return Hose;
                if(Lock<.8f)return Collar;
                if(Valve<.8f)return Gate;
                if(Strokes<3)return Pump;
                if(Repair>=0)return Repair;
                if(RadarLesson)return RadarTarget;
                if(Book.Order>=0)return !Book.Stowed?Crate:!Book.Mounted?Unit:Wire;
                if(Sim.Water<3 && !Sim.Applied && !Upgrade(1))return Pump;
                if(Sim.Energy<2&&!Sim.Charging)return Ignition;
                if(Playground&&!TargetSet)return RadarTarget;
                return Guided?WeatherControl():-1;
            }
        }
        // Free play retains installed modules and first discoveries. Supplies
        // refill here only, never during startup, repairs or scored play.
        void TopUpPractice()
        {
            Sim.Energy=Sim.ChargeMax;
            if(Connected&&Valve>=.8f)Sim.Water=Sim.Capacity;
            Sim.HeatLoad=Sim.Stress=FaultAge=0;
        }
        void Run(float dt)
        {
            if(dt<=0)return;
            if(Over)
            {
                if(!Sim.Applied)
                {
                    Sim.Tick(dt,InTown);
                    Sky.TakeSample(Sim,dt,Upgrade(4),false);
                }
                return;
            }
            if(Guided && Timed)dt=Mathf.Min(dt,Remaining);
            if(Book.Order>=0)Delivery=Mathf.Min(1,Delivery+dt*.54f);
            if(Upgrade(1)&&Connected&&Valve>=.8f&&!Down)Sim.Water=Mathf.Min(Sim.Capacity,Sim.Water+dt*4);
            if(Upgrade(2))Sim.HeatLoad=Mathf.Max(0,Sim.HeatLoad-2.2f*dt);
            if(Upgrade(0)&&Sim.Charging)Sim.Energy=Mathf.Min(Sim.ChargeMax,Sim.Energy+dt*9);
            if(Playground)TopUpPractice();
            if(!Playground&&Sim.Applied&&Sim.Scene[4]>.75f)
            {
                FaultAge+=dt;
                if(FaultAge>6)CityCut=8;
                if(FaultAge>(Upgrade(0)?26:14)&&!Blackout)Sim.Breakdown(Forecast.Defect.Fuse);
            }
            else if(!Blackout)FaultAge=Mathf.Max(0,FaultAge-dt*.3f);
            // Leave enough time for a VR walk between the lab and release bay.
            // A correctly targeted moderate shower sinks into the soil first.
            bool absorb=Guided && Sim.Applied && Aimed && Sim.Live[1]+Sim.Live[2]<=170 &&
                Sim.RainTime<(First?10:Step.ProtectDam?13:18);
            float basinBefore=Sim.Basin;
            Sim.Tick(dt,InTown);
            if(Playground)TopUpPractice();
            if(absorb)Sim.Basin=Mathf.Min(Sim.Basin,Mathf.Max(.34f,basinBefore));
            if(Book.Found!=Sim.Profile.discoveries)
            {
                RecordDiscovery(Sim.LastGain);Save?.Invoke();
            }
            Trouble();
            CityCut=Mathf.Max(0,CityCut-dt);
            Sky.Blackout=CityCut>0||Blackout;
            // Missions have a particular time of day. A long radar adjustment
            // must not extinguish morning dew or turn night-time aurora into day.
            float hour=Sky.Hour;
            Sky.TakeSample(Sim,dt,Upgrade(4),Blackout);
            if(!Free)Sky.Hour=hour;
            UpdatePhenomena(dt);
            TendRegion(dt);
            if(Free)return;
            LocalWeather(dt);
            if(Book.Started)Elapsed+=dt;
            EvaluateRoute(dt);
            if(!Over && Timed && Remaining<=0){Result(false);return;}
            UpdateApproval();
        }
    }
}
