using UnityEngine;

namespace Tempest
{
    public sealed partial class RainTrial
    {
        public int Moving=-1;
        public Vector3 Loose;
        public static bool Portable(int id)=>id==Cartridge||id==Lead||id==Cell||id==Cool||id==Spare||id==Unit||id==Wire||id==Jumper;
        public static bool Rotary(int id)=>id==Gate||id==Moisture||id==Collar||id==Ignition;
        public static bool Button(int id)=>id==Lamp||id==Safety||id==Pad;
        public static bool Latch(int id)=>id==Door||id==Cut||id==Cover||id==Crate;
        readonly float[] pulls=new float[Pad+1];
        public float GripTravel(int id)=>pulls[id];
        public void CancelGrip(int id)
        {
            if(Latch(id))pulls[id]=0;
            if(id==Ignition)Key=0;
            if(id==StopBar){Trip=0;stopLatched=false;}
            if(id==Collar)Lock=Lock>=.8f?1:0;
            if(id==Hose&&!Connected)Nozzle=Rest;
            if(id==Moving)Moving=-1;
        }
        public static Vector3 Target(int id)=>id switch {
            Cartridge=>new Vector3(-.29f,1.52f,-.2f), Lead=>new Vector3(.21f,1.52f,-.2f),
            Cell=>new Vector3(-.29f,1.04f,-.2f), Cool=>new Vector3(.21f,1.04f,-.2f),
            Spare=>new Vector3(-.045f,1.28f,-.2f), Jumper=>new Vector3(.842f,1.607f,-.253f),
            Unit=>new Vector3(.43f,1.4f,-.22f), Wire=>new Vector3(1.02f,1.4f,-.22f),
            _=>Port};
        public static Vector3 Base(int id)=>id switch
        {
            Collar=>Port-Vector3.forward*.14f,Door=>new Vector3(-.04f,1.052f,-.38f),
            Cartridge=>new Vector3(-.92f,1.56f,-.2f),Lead=>new Vector3(-.92f,1.19f,-.2f),
            Cell=>new Vector3(-1.28f,1.56f,-.2f),Cool=>new Vector3(-1.28f,1.19f,-.2f),
            Spare=>new Vector3(-1.10f,.85f,-.2f), Cut=>new Vector3(.87f,1.7f,-.22f),
            Ignition=>new Vector3(.87f,1.19f,-.22f),Lamp=>new Vector3(1.32f,1.21f,-.2f),
            RadarTarget=>new Vector3(0,1.02f,-.046f),
            Cover=>new Vector3(-.68f,.84f,-.24f),Safety=>new Vector3(-.68f,.84f,-.2f),
            StopBar=>new Vector3(-1.12f,1.35f,-.22f),Jumper=>new Vector3(.539f,1.607f,-.253f),
            Crate=>new Vector3(-.73f,1.43f,-.37f), Unit=>new Vector3(-.73f,1.27f,-.22f),
            Wire=>new Vector3(.48f,.88f,-.22f),Pad=>new Vector3(1.245f,1.092f,-.232f),_=>Vector3.zero
        };
        Vector3 Part(int id)
        {
            if(id==Moving)return Loose;
            if(AtRest(id))return Placed[id].Position;
            if(Latch(id))return Base(id)+Vector3.up*(pulls[id]*Range(id));
            if(id==StopBar)return Base(id)-Vector3.up*Trip*.36f;
            if(id==Cartridge&&Sim.Fused||id==Lead&&Sim.Wired||id==Jumper&&Coil||id==Unit&&Book.Mounted)return Target(id);
            return Base(id);
        }
        bool Enabled(int id)=>id switch
        {
            Collar=>Connected&&Lock<1,
            Door=>!PanelOpen&&(!Blackout||Torch),
            Lamp=>Blackout&&!Torch,
            Cut=>PanelOpen&&!Isolated&&(!Blackout||Torch),
            Cartridge=>Repair==Cartridge, Lead=>Repair==Lead,
            Spare=>Repair==Spare,
            Ignition=>Repair==Ignition||!Down,
            Cell=>Repair==Cell || PanelOpen && !Down && Sim.Energy<Sim.ChargeMax,
            Cool=>Repair==Cool || PanelOpen && !Down && Sim.HeatLoad>0,
            RadarTarget=>!Down&&!Over, Cover=>!Uncovered&&!Down, Safety=>Uncovered&&!Armed&&!Down,
            StopBar=>!Down, Jumper=>Upgrade(3)&&!Down,
            Crate=>Book.Order>=0&&!Book.Stowed&&Delivery>=1,Unit=>Book.Stowed&&!Book.Mounted,
            Wire=>Book.Order>=0&&Book.Mounted,Pad=>true,_=>false
        };
        public void Press(int id)
        {
            if(!Enabled(id))return;
            switch(id)
            {
                case Door:PanelOpen=true;break;
                case Cut:Isolated=true;Sim.Started=Sim.Charging=false;Sim.Stop();break;
                case Lamp:Torch=true;break;
                case Cover:Uncovered=true;break;
                case Safety:Armed=true;break;
                case Crate:Book.Stowed=true;Save?.Invoke();Sound?.Invoke("crate");return;
            }
            Sound?.Invoke("latch");
        }
        public void IsolateCoils()
        {
            if(!Coil)return;
            Coil=false;
            // Do not complete a STOP objective by removing a live cable.
            if(Sim.Applied&&Sim.Live[4]>0)
            {
                Sim.Stop();Sky.Disperse();Sky.LaunchClock=9;Sky.Burst=0;
                AwaitingStop=false;
            }
            Value[4]=0;
            Sim.Dial[Forecast.Field]=Sim.Live[Forecast.Field]=0;
            Sound?.Invoke("latch");
        }
        public void Fit(int id,bool success)
        {
            Moving=-1;
            if(id==Jumper)
            {
                if(!success){IsolateCoils();return;}
                if(Coil)return;
            }
            if(!success || !Enabled(id)){Sound?.Invoke("drop");return;}
            Placed[id]=default;
            switch(id)
            {
                case Cartridge:Sim.Service(Forecast.Fuse);Sound?.Invoke("fuse");break;
                case Lead:Sim.Service(Forecast.PowerCable);break;
                case Cell:Sim.Service(Forecast.Battery);break;
                case Cool:Sim.Service(Forecast.Coolant);break;
                case Spare:Sim.Unpack(Sim.FaultModule);Sim.Install(Sim.FaultModule);Sim.Connect(Sim.FaultModule);break;
                case Jumper:Coil=true;break;
                case Unit:Book.Mounted=true;Save?.Invoke();break;
                case Wire:RegisterModule();break;
            }
            Sound?.Invoke("cable");
        }
    }
}
