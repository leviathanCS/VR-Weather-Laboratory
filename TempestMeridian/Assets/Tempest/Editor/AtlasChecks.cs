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
            Check(F.Orders.Length==40 && Areas.Length==40,"40 jobs mapped to aim points");
            Campaign(false,1f/30);
            Campaign(true,1f/72);
            Guidance();
            Constraints();
            RepairsDuringDelivery();
            UpgradeEffects();
            Recoveries();
            Failures();
            WeatherHistory();
            Debug.Log("AtlasChecks passed · 40 jobs at 30 and 72 Hz, 8 upgrades, reloads, weather history, interlocks, outages, repair and retries.");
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
                  c.Order==book.Order && c.Stowed==book.Stowed && c.Mounted==book.Mounted &&
                  c.Quality==book.Quality && c.HideHints==book.HideHints && c.Muted==book.Muted,"career round trip");
            for(int i=0;i<40;i++)
                Check(c.Records[i]==book.Records[i] && c.Stars[i]==book.Stars[i],"lost result "+i);
            return c;
        }

        static RainTrial Resume(RainTrial t)=>new RainTrial(false,t.Job/4,Reload(t.Book),t.Job);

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

        static void Aim(RainTrial t,int site,float frame)
        {
            Act(t,Wheel,site*.2f);
            Check(t.TargetSet && t.Sky.Target==site,"aim "+site);
            Wait(t,5.3f,frame);
            Vector2 pos=Front.Sites[site];
            Check(t.Sky.Weight(pos.x,pos.y)>.9f,"arrival at sector "+site);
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

        static void Complete(RainTrial t,float frame)
        {
            int job=t.Job,effect=t.Task.Effect;
            Check(!t.Down && t.Needed<0 && t.Next==Wheel,"ready to aim "+job);
            Check(t.Sim.Water==t.Sim.Capacity && t.Sim.Energy==t.Sim.ChargeMax,"fresh supplies "+job);
            Check(t.Sim.Capacity==(t.Upgrade(7)?160:100) && t.Sim.ChargeMax==(t.Upgrade(0)?160:100),"capacity "+job);
            Aim(t,t.GoalSite,frame);
            if(effect==F.Bow)
            {
                Recipe(t,F.Rain);
                Wait(t,4.1f,frame);
                Check(t.Sim.RainMemory>0 && !t.Won,"rain before rainbow "+job);
                Recipe(t,F.Clear);
            }
            else Recipe(t,effect);
            if(t.Task.Visit)
            {
                Wait(t,t.Task.Seconds+2,frame);
                Check(!t.Over && t.Progress==0,"visit required "+job);
                t.InTown=true;
            }
            if(job==0)
            {
                Wait(t,7.3f,frame);
                Check(t.Harvest>=98 && t.Damage<1 && !t.Over,"correct irrigation pending shutdown");
                Guided(t,StopBar);
            }
            else
            {
                for(int i=0;i<Mathf.CeilToInt(24/frame) && !t.Over;i++) t.Tick(frame,false,false);
            }
            Check(t.Won && !t.Failed && t.FinalScore>0 && t.Stars>=1 && t.Stars<=3 && t.Earned>0,
                $"job {job} incomplete: effect {effect}, actual {t.Sim.ActiveMask}, status {t.Progress}, next {t.Next}, fault {t.Sim.Fault}");
            Check(F.Has(t.Book.Found,effect) && t.Book.Unlocked==job+1 && t.Book.Stars[job]==t.Stars &&
                t.Book.Records[job]==t.FinalScore,"result persistence "+job);
            int credits=t.Book.Credits;
            Wait(t,1,frame);
            t.Shutdown();
            Check(t.Book.Credits==credits && t.Next==-1,"terminal result paid once "+job);
        }

        static void Campaign(bool full,float frame)
        {
            var book=new Career{Quality=1,HideHints=full,Muted=true};
            Check(!book.Buy(0) && !book.Buy(-1) && !book.Buy(8),"shop rejects unavailable purchases");
            int[] shopping={0,1,2,4,6,7,3,5};
            int cursor=0;
            for(int job=0;job<40;job++)
            {
                var t=new RainTrial(false,job/4,book,job);
                if(job==0)Commission(t);
                else
                {
                    if(full && cursor<shopping.Length && book.Credits>=Career.Price[shopping[cursor]])
                        t=UpgradeAndReload(t,shopping[cursor++]);
                    while(t.Needed>=0)
                    {
                        Check(t.Next==Pad,"required module shows shop "+job);
                        t=UpgradeAndReload(t,t.Needed);
                    }
                }
                Complete(t,frame);
                book=Reload(t.Book);
            }
            Check(book.Unlocked==40 && book.Credits>0,"career finish");
            Check(book.Installed==(full?255:(1<<3)|(1<<5)),"optional and required upgrades");
            for(int effect=0;effect<11;effect++) Check(F.Has(book.Found,effect),"missing effect "+effect);
        }

        static void Guidance()
        {
            // Let the hint system select controls, including transitions, the two-part
            // rainbow recipe, the first manual stop and the required town visits.
            for(int job=0;job<40;job++)
            {
                var t=new RainTrial(false,job/4,new Career{Installed=(1<<3)|(1<<5)},job);
                int effect=t.Task.Effect;
                for(int n=0;n<100 && !t.Over;n++)
                {
                    int id=t.Next;
                    bool snow=effect==F.Snow || effect==F.Blizzard;
                    bool sun=effect==F.Clear || effect==F.Heat || effect==F.Bow && t.Sim.RainMemory>0;
                    if(id<0)
                    {
                        if(t.Task.Visit)t.InTown=true;
                    }
                    else if(id!=Release || t.CanPull)
                    {
                        float value=id switch
                        {
                            Wheel=>t.GoalSite*.2f,
                            Heat=>snow?.16f:effect==F.Heat?1:.64f,
                            Moisture=>sun || effect==F.Overcast?.25f:.75f,
                            Mist=>sun?.15f:.75f,
                            Blower=>effect==F.Tornado?.90f:effect==F.Storm?.60f:.80f,
                            Charge=>effect==F.Tornado?.90f:.65f,
                            _=>1
                        };
                        Act(t,id,value);
                    }
                    Wait(t,.45f);
                }
                Check(t.Won,$"guidance for job {job} stalled at {t.Next}, progress {t.Progress}");
            }
        }

        static void RepairsDuringDelivery()
        {
            // A pending rack can be wired during a power failure. Refitting the
            // station must not mark the damaged part as installed before repair.
            for(int module=0;module<4;module++)
            {
                var t=new RainTrial(true,0,new Career{Credits=Career.Price[7]});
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

        static void Constraints()
        {
            // Merely generating the requested phenomenon cannot bypass secondary objectives.
            foreach(int job in new[]{11,12,15,18})
            {
                var t=new RainTrial(false,job/4,new Career{Installed=255},job);
                t.InTown=true;
                Aim(t,t.GoalSite,.05f);
                if(job==11)
                {
                    Recipe(t,F.Flood);
                    Wait(t,10);
                    Check(t.Sim.Basin>.95f,"high water established");
                    Recipe(t,F.Clear);
                    Wait(t,4.5f);
                    Check(t.Sim.Basin>.16f && t.Progress==0,"wait for flood to subside");
                }
                else
                {
                    if(job==12)
                    {
                        Recipe(t,F.Rain);
                        Wait(t,1);
                        Act(t,Blower,.8f);
                        Act(t,Release);
                    }
                    else Recipe(t,job==15?F.Tornado:F.Blizzard);
                    Wait(t,t.Task.Seconds+1.6f);
                    Check(F.Has(t.Sim.ActiveMask,t.Task.Effect) && t.Progress==0 && !t.Over,
                        "secondary objective "+job);
                    Recipe(t,t.Task.Effect);
                }
                Wait(t,12);
                Check(t.Won,"secondary objective retry "+job);
            }
        }

        static void UpgradeEffects()
        {
            var t=new RainTrial(false,1,new Career{Installed=255},4);
            Check(F.Degrees(t.Sim.Dial[F.Temp])<=0,"thermostat presets winter");
            Check(t.Sim.Sensors && t.Sim.Connected(F.Rotor) && t.Sim.Connected(F.Ion),"upgraded controls");
            Recipe(t,F.Snow);
            Wait(t,5);
            Check(t.Sim.Water>159 && t.Sim.UsedWater>8,"pump feeds the reservoir while snowing");
            Check(t.Sim.Energy<160 && t.Sim.HeatLoad<1,"cooling with a load");
            Act(t,StopBar);
            Act(t,Ignition);
            Wait(t,.5f);
            Check(t.Sim.Energy==160 && !t.Sim.Charging,"dynamo");
            var simple=new RainTrial(false,1,new Career(),4);
            Check(!simple.Allowed(Charge) && !simple.Allowed(Jumper),"lightning hardware locked");
            Check(t.Sky.Radius<simple.Sky.Radius,"radar narrows the front");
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
            var t=new RainTrial(true);
            Check(!t.Guided && t.Next==-1 && t.Upgrade(3) && t.Upgrade(5),"sandbox");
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
            Check(t.Sim.Energy<=0 && !t.Over,"battery depletion in sandbox");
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

        static void Failures()
        {
            var t=new RainTrial();
            Commission(t);
            Aim(t,0,.05f);
            Recipe(t,F.Rain,true);
            Wait(t,12);
            Check(t.Failed && !t.Won && t.Damage>=75 && t.Book.Unlocked==0 && t.Earned==0,"crop loss");
            var retry=Resume(t);
            Check(!retry.Over && retry.Harvest==0 && retry.Damage==0 && !retry.Down,"retry preserves commissioning");
            var timed=new RainTrial(false,0,new Career(),1);
            Wait(timed,321);
            Check(timed.Failed && !timed.Won && timed.FinalScore==0 && timed.Book.Unlocked==0,"missed deadline");
            var wrong=new RainTrial(false,0,new Career(),1);
            Recipe(wrong,F.Clear);
            Wait(wrong,9);
            Check(!wrong.Over && wrong.Progress==0,"wrong area never counts");
            Aim(wrong,wrong.GoalSite,.05f);
            Wait(wrong,7);
            Check(wrong.Won,"steering an active front recovers");
        }

        static void WeatherHistory()
        {
            var t=new RainTrial(true);
            Recipe(t,F.Rain);
            Wait(t,4);
            Check(t.Sim.RainMemory>0,"rain logged");
            Act(t,StopBar);
            Wait(t,36);
            Recipe(t,F.Clear);
            Wait(t,2);
            Check(t.Sim.Sunbow==0 && !F.Has(t.Sim.ActiveMask,F.Bow),"rainbow window expired");
            int old=t.Book.Credits;
            Recipe(t,F.Clear);
            Wait(t,3);
            Check(t.Book.Credits==old,"repeat discovery has no second reward");
            Recipe(t,F.Snow);
            Wait(t,6);
            Check(t.Sky.SnowCoverAt(0,12.85f)>.1f && t.Sky.SnowCoverAt(-1.9f,3.05f)<.05f,"regional snow");
        }
    }
}
