using UnityEditor.Build;
using UnityEngine;
using static Tempest.RainTrial;
using F = Tempest.Forecast;

namespace Tempest.Editor
{
    /// <summary>Headless, in-memory checks of the same model and control actions used by the plant.
    /// No scenes, devices or saved player data are involved.</summary>
    public static class AtlasChecks
    {
        public static void Run()
        {
            var guide=Resources.Load<Texture2D>("WeatherGuide");
            var song=Resources.Load<AudioClip>("EveningCurrent");
            Check(guide && guide.width==2048 && guide.height==2048 && F.Events.Length==30,
                "all thirty illustrations have their full texture");
            Check(song && song.channels==2 && song.length>106 && song.loadType==AudioClipLoadType.Streaming,
                "stereo music imported for streaming");
            Check(F.Orders.Length==50 && Areas.Length==50,"50 tasks mapped to radar sites");
            var idle=new RainTrial(true);
            Commission(idle);
            Check(idle.Free&&!idle.Allowed(Release),"idle weather interlock");
            var c=Reload(idle.Book);c.Credits=5000;
            Check(!c.Buy(5),"rotor initially locked");
            var t=new RainTrial(false,0,c,2);
            t=UpgradeAndReload(t,7);
            t=UpgradeAndReload(t,0);
            Check(t.Sim.Capacity==160 && t.Sim.ChargeMax==160,"capacity upgrades");
            ServicePractice();
            RepairsDuringDelivery();
            Recoveries();
            Debug.Log("AtlasChecks passed · 30 illustrated entries, streamed soundtrack, physical setup, reload, installation, power, water, four repair drills and live faults.");
        }

        static void Check(bool ok,string detail)
        {
            if(!ok) throw new BuildFailedException("AtlasChecks failed: "+detail);
        }

        static void Wait(RainTrial t,float seconds,float frame=.05f)
        {
            int steps=Mathf.CeilToInt(seconds/frame);
            for(int i=0;i<steps;i++) t.Tick(Mathf.Min(frame,seconds-i*frame),false,false);
        }

        static void Act(RainTrial t,int id,float amount=1)
        {
            Check(t.Allowed(id),$"job {t.Job}, control {id} disabled, next {t.Next}, fault {t.Sim.Fault}");
            if(id==Hose) t.Attach(true);
            else if(Button(id)) t.Press(id);
            else if(Portable(id)) t.Fit(id,true);
            else
            {
                if(id==Release) Check(t.CanPull,"release lever must return before pulling");
                t.Change(id,amount);
                t.Drop(id);
            }
        }

        static void Guided(RainTrial t,int id)
        {
            Check(t.Next==id,$"job {t.Job} expected guide {id}, got {t.Next}");
            Act(t,id);
        }

        static void Commission(RainTrial t)
        {
            Check(!t.Sim.Fused && !t.Sim.Wired && !t.Sim.Started && t.Down,"fresh generator");
            Check(!t.Connected && !t.Allowed(Pump) && !t.Allowed(Gate) && !t.Allowed(Release),"closed interlocks");
            t.Attach(false);
            Check(t.Nozzle==Rest && !t.Connected,"missed socket");
            Guided(t,Hose);
            Check(t.Nozzle==Port && !t.Allowed(Gate),"coupler is separate from the valve");
            Act(t,Collar,.33f);
            Check(t.Lock==0,"partial twist springs back");
            Guided(t,Collar);
            Guided(t,Gate);
            for(int i=1;i<=3;i++)
            {
                Guided(t,Pump);
                t.Change(Pump,1);
                t.Tick(.12f,true,false);
                Check(t.Strokes==i,"holding the handle cannot duplicate water");
                Wait(t,.42f);
                Check(t.Stroke==0,"pump fails to spring back");
            }
            Check(t.Sim.Water==t.Sim.Capacity && t.Elapsed==0,"full tank before generator");
            Guided(t,Door);
            t.Fit(Lead,true);
            t.Fit(Cartridge,false);
            Check(!t.Sim.Wired && !t.Sim.Fused,"out-of-order and missed installations");
            Guided(t,Cartridge);
            Guided(t,Lead);
            Act(t,Ignition,.33f);
            Check(t.Down,"accidental ignition");
            Guided(t,Ignition);
            Check(!t.Down && t.Book.Started && t.Sim.Operational,"generator start");
        }

        static Career Reload(Career book)
        {
            var c=Career.Load(book.Save());
            Check(c!=book && c.Credits==book.Credits && c.Installed==book.Installed &&
                  c.Unlocked==book.Unlocked && c.Found==book.Found && c.Started==book.Started &&
                  c.RepairTrained==book.RepairTrained && c.RadarTrained==book.RadarTrained &&
                  c.Order==book.Order && c.Stowed==book.Stowed && c.Mounted==book.Mounted &&
                  c.InputRevision==1 && c.Smooth==book.Smooth && c.Precise==book.Precise &&
                  c.LeftHand==book.LeftHand && c.SmallTurns==book.SmallTurns && c.HeightOffset==book.HeightOffset &&
                  c.Quality==book.Quality && c.HideHints==book.HideHints && c.Muted==book.Muted,"career round trip");
            for(int i=0;i<Career.MissionCount;i++)
                Check(c.Records[i]==book.Records[i] && c.Stars[i]==book.Stars[i],"lost result "+i);
            return c;
        }

        static RainTrial Resume(RainTrial t)=>new RainTrial(false,t.Job/Career.PerCity,Reload(t.Book),t.Job);

        static RainTrial UpgradeAndReload(RainTrial t,int upgrade)
        {
            int before=t.Book.Credits;
            Check(t.Buy(upgrade) && !t.Buy(upgrade) && !t.Buy((upgrade+1)%8),"single pending delivery "+upgrade);
            Check(t.Book.Credits==before-Career.Price[upgrade] && !t.Allowed(Crate),"purchase and delivery timer");
            Wait(t,2.1f);
            Check(t.Allowed(Crate) && !t.Allowed(Unit) && !t.Allowed(Wire),"delivered package");
            t=Resume(t);
            Guided(t,Crate);
            t=Resume(t);
            t.Fit(Unit,false);
            Check(!t.Book.Mounted && !t.Allowed(Wire),"missed rack");
            Guided(t,Unit);
            t=Resume(t);
            t.Fit(Wire,false);
            Check(!t.Upgrade(upgrade),"installation requires cable");
            Guided(t,Wire);
            Check(t.Upgrade(upgrade) && t.Book.Order==-1 && !t.Buy(upgrade),"install once "+upgrade);
            Check(t.Book.Credits==before-Career.Price[upgrade],"reloaded purchase never billed twice");
            t=Resume(t);
            Check(t.Upgrade(upgrade) && !t.Allowed(Crate) && !t.Allowed(Wire),"persisted upgrade "+upgrade);
            return t;
        }

        static void Recipe(RainTrial t,int effect,bool excessive=false)
        {
            bool cold=effect==F.Snow || effect==F.Blizzard;
            bool charged=effect==F.Storm || effect==F.Tornado;
            bool wet=cold || charged || effect==F.Rain || effect==F.Flood;
            float moisture=excessive?1:effect==F.Flood?.95f:.75f;
            Act(t,Heat,cold?.16f:effect==F.Heat?1:.64f);
            Act(t,Moisture,wet?moisture:.20f);
            Act(t,Mist,wet?moisture:effect==F.Overcast?.80f:.15f);
            Act(t,Blower,effect==F.Tornado?.90f:effect==F.Storm?.60f:
                         effect==F.Gale || effect==F.Blizzard?.80f:.10f);
            if(charged)
            {
                if(!t.Coil) Act(t,Jumper);
                Act(t,Charge,effect==F.Tornado?.90f:.65f);
            }
            if(!t.Armed)
            {
                Check(!t.Allowed(Safety) && !t.Uncovered,"guard precedes safety");
                Act(t,Cover);
                Act(t,Safety);
            }
            Act(t,Release);
            Check(t.Sim.Applied && !t.Sim.Dirty && !t.CanPull && t.Sim.Transition>0,"release "+t.Job);
        }

        static void RepairsDuringDelivery()
        {
            // A pending rack can be wired during a power failure. Refitting the
            // station must not mark the damaged part as installed before repair.
            for(int module=0;module<4;module++)
            {
                var t=new RainTrial(true,0,new Career{Started=true,Installed=40,Credits=Career.Price[7]});
                Check(t.Buy(7),"order before failure");
                Wait(t,2);
                Act(t,Crate);
                Act(t,Unit);
                t.Sim.Breakdown(F.Defect.Module,module);
                Wait(t,.1f);
                Act(t,Wire);
                Check(t.Upgrade(7) && !t.Sim.Connected(module) && !t.Sim.PlacedAt(module),"preserve fault "+module);
                Recover(t,Spare);
                Check(t.Sim.Connected(module) && t.Sim.Capacity==160,"repair and upgrade both persist "+module);
            }
        }

        static void ServicePractice()
        {
            foreach(int part in new[]{Cartridge,Cell,Cool,Spare})
            {
                var operatorSave=new Career{Started=true,RadarTrained=true,Credits=387,Order=7,Stowed=true,Installed=5};
                operatorSave.Stars[0]=2;operatorSave.Records[0]=759;operatorSave.Unlocked=operatorSave.StarsCount;
                var t=new RainTrial(true,0,operatorSave);
                t.StartRepairPractice(part);
                Check(t.RepairLesson&&t.ShowRepair&&t.Next==Lamp&&!t.Allowed(Door)&&!t.Allowed(Cut)&&
                    !t.Allowed(Ignition)&&!t.Allowed(part),"ordered service lesson "+part);
                t.StartRadarPractice();t.EndRepairPractice();
                Wait(t,8);
                Check(!t.RadarLesson&&t.RepairLesson&&!t.Book.RepairTrained&&t.Elapsed==0&&t.Next==Lamp,
                    "no free completion or time pressure "+part);
                Recover(t,part);
                t.EndRepairPractice();
                var saved=Reload(t.Book);
                Check(saved.RepairTrained&&saved.RadarTrained&&!t.Practising&&!t.Sky.Blackout&&t.CityCut==0&&
                    saved.Credits==387&&saved.Order==7&&saved.Stowed&&saved.Installed==5&&saved.Stars[0]==2&&
                    saved.Records[0]==759&&t.Next==Unit,"drill preserves mission history and pending delivery "+part);
                var mission=new RainTrial(false,0,saved,0);
                mission.StartRepairPractice(part);
                Check(!mission.Practising&&!mission.Down,"drill blocked while playing");
            }
        }

        static void Recover(RainTrial t,int replacement)
        {
            Check(t.Blackout && t.Down && !t.Sim.Applied && !t.Armed && !t.Allowed(Release),"outage immobilises station");
            Guided(t,Lamp);
            Guided(t,Door);
            Guided(t,Cut);
            t.Fit(replacement,false);
            Guided(t,replacement);
            Guided(t,Ignition);
            Check(!t.Down && !t.Torch && !t.PanelOpen && !t.Isolated && t.Sim.Fault==F.Defect.None,"restart after "+replacement);
        }

        static void Recoveries()
        {
            var t=new RainTrial(false,0,new Career{Started=true,Installed=40},3);
            Check(t.Guided && !t.Timed && t.Upgrade(3) && t.Upgrade(5),"untimed repair test");
            Recipe(t,F.Tornado);
            Wait(t,8.5f);
            Check(t.Sky.Blackout && !t.Blackout,"storm cuts city first");
            Wait(t,8.5f);
            Check(t.Sim.Fault==F.Defect.Fuse,"long storm breaks fuse");
            Recover(t,Cartridge);
            t.Sim.Breakdown(F.Defect.Hot);
            Wait(t,.1f);
            Recover(t,Cool);
            Check(t.Sim.Cooling>0,"coolant has effect");
            t.Sim.Breakdown(F.Defect.Module,F.Rotor);
            Wait(t,.1f);
            Recover(t,Spare);
            Check(t.Sim.Connected(F.Rotor),"replacement rotor online");
            Recipe(t,F.Clear);
            Wait(t,280);
            Check(t.Sim.Energy<=0 && !t.Over,"battery depletion during untimed challenge");
            Recover(t,Cell);
            Check(t.Sim.Energy==t.Sim.ChargeMax,"new battery");
            Recipe(t,F.Rain);
            Wait(t,61);
            Check(!t.Sim.Applied && t.Sim.Water==0 && t.Next==Pump,"empty reservoir");
            Act(t,Pump);
            Wait(t,.5f);
            Check(t.Sim.Water>30,"physical refill");
            Act(t,Ignition);
            Check(t.Sim.Charging,"charging toggle");
            Wait(t,12);
            Check(!t.Sim.Charging && t.Sim.Energy==t.Sim.ChargeMax,"generator stops at capacity");
            Recipe(t,F.Rain);
            Wait(t,2);
            Check(t.Sky.Rain>0 && !t.Over,"operational after repairs");
        }

    }
}
