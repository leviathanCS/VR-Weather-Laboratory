using UnityEngine;

namespace Tempest
{
    public sealed partial class RainTrial
    {
        public int StageIndex {get;private set;}
        public int StageCount=>Task.Stages.Length;
        WeatherStage Step=>Task.Stages[StageIndex];
        public (int low,int high) DialBand(int id)=>Step.DialBand(id);
        public bool Assisted=>RadarLesson || Guided && Assistance>0;
        public bool LiveTrim=>Guided&&Step.LiveDial>=0&&ActiveWeather;
        public bool NeedsTrim=>LiveTrim&&Step.Control(Sim.Live)==Heat+Step.LiveDial&&AimConfirmed;
        public string TrimMessage=>NeedsTrim?Step.Signal:"";
        // When an incoming front changes a reading, the hardware stays where
        // it was left. Its instrument and the watch show the measured output.
        public int Sensor(int index)=>LiveTrim&&index==Step.LiveDial?Sim.Live[index]:Sim.Dial[index];
        // An active, explicitly named instrument can regulate the output.
        // Other dials still stage a new release, just like all earlier jobs.
        void Trim(int index)
        {
            if(!LiveTrim||Step.LiveDial!=index)return;
            Sim.Live[index]=Sim.Dial[index];
        }
        public bool Timed=>!Free&&Task.Limit>0;
        public bool AwaitingStop {get;private set;}

        public string Objective
        {
            get
            {
                if(Over)return Won?"Mise splněna":"Mise skončila";
                if(Free)return Brief;
                if(AwaitingStop)return "Stáhni STOP";
                if(NeedsTrim)return Step.Name;
                if(First)return "Závlaha   "+Mathf.FloorToInt(Harvest)+" / "+HarvestTarget+" %";
                string stage=StageCount>1?(StageIndex+1)+"/"+StageCount+"   ":"";
                return stage+Step.Name+"   "+Mathf.CeilToInt(Step.Seconds-HoldTime)+" s";
            }
        }
        public string Advice
        {
            get
            {
                int next=Next;
                if(next==RadarTarget)return RadarInstruction;
                if(NeedsTrim)return "Za chodu   /   "+Step.Setting(next);
                if(next==StopBar)return AwaitingStop?"Hotovo   /   Stáhni STOP":"Zastav déšť pákou STOP";
                if(next>=Heat && next<=Blower || next==Charge)return Step.Setting(next);
                if(next==Jumper)return "Zapoj kabel cívek";
                if(next==Release)return "Stáhni páku výpusti";
                if(next==Market)return "Pořiď modul   /   "+Career.Modules[Needed];
                return Objective;
            }
        }

        // Begin with one actual adjustment to make, even for the easier
        // requests which a warm station's normal settings would satisfy.
        void PrepareWeather()
        {
            if(Free||!Book.Started)return;
            switch(Job)
            {
                case 1:case 12:case 42:Value[2]=.75f;break;
                case 6:Value[3]=.8f;break;
                case 22:Value[0]=.48f;Value[1]=.9f;Value[2]=.4f;break;
                case 32:Value[0]=.94f;Value[1]=.2f;Value[3]=.8f;break;
                case 40:Value[0]=.18f;Value[1]=Value[2]=.8f;Value[3]=.8f;break;
            }
        }
        bool Aimed
        {
            get
            {
                if(!AimConfirmed)return false;
                Vector2 goal=Front.Sites[GoalSite];
                return Sky.Weight(goal.x,goal.y)>.67f;
            }
        }
        bool ActiveWeather=>!Down&&Sim.Applied&&Sim.Transition<=0;
        bool Matched=>ActiveWeather&&Aimed&&Step.Meets(Sim.Live,Sim.ActiveMask);

        int WeatherControl()
        {
            if(AwaitingStop)return StopBar;
            if(Needed>=0)return Market;
            if(!AimConfirmed)return RadarTarget;
            if(NeedsTrim)return Heat+Step.LiveDial;
            if(First && Sim.Applied && (Sim.Live[1]+Sim.Live[2]>176||Sim.RainTime>10))return StopBar;
            if(Step.ProtectDam && Forecast.Has(Sim.ActiveMask,Forecast.Flood))return StopBar;
            if(Sim.Applied && (Sim.Transition>0&&!Sim.Dirty || Step.Meets(Sim.Live,Sim.ActiveMask)))return -1;
            int id=Step.Control(Sim.Dial);
            if(id==Charge&&!Coil)return Jumper;
            if(id>=0)return id;
            return !Uncovered&&!Armed?Cover:!Armed?Safety:Release;
        }

        void AdvanceStage()
        {
            AwaitingStop=false;
            if(StageIndex+1==StageCount)
            {
                Progress=1;
                Result(true);
                return;
            }
            StageIndex++;HoldTime=0;
            Progress=(float)StageIndex/StageCount;
            if(Upgrade(6))
            {
                Value[0]=Step.Thermostat;
                SetDials();
            }
            if(Step.LiveDial>=0&&ActiveWeather&&Step.FrontValue>=0)
            {
                Sim.Live[Step.LiveDial]=Step.FrontValue;
            }
            Alert?.Invoke(NeedsTrim?Step.Signal:Objective);
            Sound?.Invoke("success");
        }
        void EvaluateRoute(float dt)
        {
            // Missing the rainbow window should only send the player back to
            // the rain phase, not erase an earlier storm in a three-part job.
            if(Step.Rainbow && Sim.RainMemory<=0 && Sim.Sunbow<=0 && Sim.Transition<=0)
            {
                StageIndex--;HoldTime=0;
                Alert?.Invoke("Pro duhu znovu nech pršet");
            }
            bool match=Matched;
            float vortex=Aimed && Step.Effect==Forecast.Tornado?0:Sky.Vortex;
            Damage+=dt*(vortex*1.6f+Sky.Flood*1.2f);
            Harm+=dt*(Sim.Scene[4]*.9f+vortex*1.2f);
            if(First)
            {
                if(match)
                {
                    Rained+=dt;
                    Harvest=Mathf.Min(100,Rained*20);
                }
                if(Sim.RainTime>14)Damage+=dt*9;
                if(Sim.Basin>.92f)Damage+=dt*10;
                if(Damage>=75){Result(false);return;}
                Progress=Mathf.Clamp01(Harvest/HarvestTarget);
                match=match&&Harvest>=HarvestTarget;
            }
            else
            {
                HoldTime=match?Mathf.Min(Step.Seconds,HoldTime+dt):0;
                Progress=(StageIndex+HoldTime/Step.Seconds)/StageCount;
                match=match&&HoldTime>=Step.Seconds;
            }
            if(!match){AwaitingStop=false;return;}
            if(!Step.Stop){AdvanceStage();return;}
            if(!AwaitingStop)
            {
                AwaitingStop=true;
                Sound?.Invoke("aim");
                Alert?.Invoke("Stáhni páku STOP");
            }
        }
    }
}
