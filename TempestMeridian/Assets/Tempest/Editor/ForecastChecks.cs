using System;
using UnityEngine;
using static Tempest.Forecast;

namespace Tempest.Editor
{
    /// <summary>Exercises the public simulation API with a fresh in-memory profile.
    /// No scenes, preferences, controller input or headset are required.</summary>
    public static class ForecastChecks
    {
        public static void Run()
        {
            Commissioning();
            DialsAndRecipes();
            DiscoveryAndShop();
            RainAndRainbow();
            RainbowDeadline();
            Resources();
            FrameRates();
            WearAndRepair();
            ReplacementPriority();
            Campaign();
            Timeouts();
            Debug.Log("ForecastChecks passed · 12 story orders in sequence, 11 effects, commissioning, modules, weather history, resources, repairs, upgrades and deadlines.");
        }

        static void Check(bool condition,string detail)
        {
            if (!condition) throw new InvalidOperationException("Forecast check failed: "+detail);
        }

        static void Near(float value,float expected,string detail)
        {
            Check(Math.Abs(value-expected)<.004f,$"{detail} (expected {expected}, got {value})");
        }

        static Forecast Practice() => new Forecast(new Workshop(),0,true);

        static void SetDials(Forecast f,int temperature,int humidity,int cloud,int wind,int field)
        {
            f.Set(Temp,temperature);
            f.Set(Humidity,humidity);
            f.Set(Cloud,cloud);
            f.Set(Wind,wind);
            f.Set(Field,field);
        }

        static void Apply(Forecast f,int temperature,int humidity,int cloud,int wind,int field)
        {
            SetDials(f,temperature,humidity,cloud,wind,field);
            Check(f.Activate() && f.Applied && f.Armed && !f.Dirty, $"activate in mission {f.Mission}");
            Check(f.Transition>0 && f.ActiveMask==0 && f.Held==0,"formation precedes effects");
        }

        static void Fit(Forecast f,int id)
        {
            Check(f.Available(id) && !f.Connected(id) && !f.PlacedAt(id),"module available "+id);
            Check(!f.Connect(id) && !f.Install(id),"cannot skip unpacking "+id);
            Check(f.Unpack(id) && f.Pending==id && !f.Connect(id),"unpacked, disconnected "+id);
            Check(f.Install(id) && f.Pending<0 && f.PlacedAt(id) && !f.Connected(id),"seated "+id);
            Check(f.Connect(id) && f.Connected(id) && !f.Unpack(id) && !f.Connect(id),"online once "+id);
        }

        static void Commissioning()
        {
            var profile=new Workshop();
            var f=new Forecast(profile,0,false);
            Check(f.Tutorial && !f.Drawer && !f.Operational && !f.Available(Frost),"fresh workshop");
            f.Tick(900,true);
            Near(f.Remaining,300,"untimed commissioning");
            int initial=f.Dial[Humidity];
            f.Set(Humidity,100);
            Check(f.Dial[Humidity]==initial && !f.Activate() && !f.Service(Fuse),"locked console and drawer");
            f.OpenDrawer();
            Check(!f.Service(PowerCable) && !f.Service(WaterCell) && !f.Generator(),"out-of-order service");
            Check(f.Service(Fuse) && !f.Service(Fuse) && !f.Generator(),"single fuse without wire");
            Check(f.Service(PowerCable) && !f.Service(PowerCable) && !f.Service(WaterCell),"wired before starting");
            Check(f.Generator() && f.Running && f.Operational && profile.commissioned,"first start");
            Check(profile.credits==80 && f.Score==80 && f.Water==0,"commissioning payment and empty tank");
            SetDials(f,64,75,75,10,0);
            float charge=f.Energy;
            Check(!f.Activate() && !f.Applied && f.Changes==0 && f.Energy==charge,"water check before spending energy");
            Check(f.Service(WaterCell) && f.Water==100 && f.Refills==1,"first refill");
            Check(f.Generator() && f.Charging && f.Score==80,"second start toggles charging");
            f.Tick(1,false);
            Near(f.Energy,charge+9,"generator rate");
            Check(f.Generator() && !f.Charging && f.Generator(),"stop and resume recharge");
            f.Tick(3,false);
            Check(f.Energy==f.ChargeMax && !f.Charging && !f.Generator(),"battery cap");
            var restart=new Forecast(profile,0,false);
            Check(restart.Running && restart.Started && restart.Score==0 && profile.credits==80,"commissioning persists without repeated payment");
        }

        static void DialsAndRecipes()
        {
            var f=Practice();
            Check(f.State==Status.Free && f.Operational && !f.Profile.commissioned,"sandbox start");
            SetDials(f,-22,47,105,90,90);
            Check(f.Dial[Temp]==32 && f.Dial[Humidity]==45 && f.Dial[Cloud]==100 &&
                  f.Dial[Wind]==55 && f.Dial[Field]==0,"uninstalled limits and steps");
            Check(!f.Unpack(-1) && !f.Unpack(4) && f.Unpack(Frost) && !f.Unpack(Ion) &&
                  !f.Install(Ion) && f.Install(Frost) && f.Connect(Frost),"one open package");
            Fit(f,Turbine);
            Fit(f,Ion);
            Check(!Has(f.Evaluate(new[]{64,80,80,90,95}),Tornado),"rotor required");
            Fit(f,Rotor);
            Check(f.Profile.installed==0,"practice hardware is local");
            int[] isolated={0,0,1<<Overcast,1<<Gale,0};
            for(int i=0;i<5;i++)
            {
                int[] dials={44,30,30,0,0};
                dials[i]=100;
                Check(f.Evaluate(dials)==isolated[i],"single dial "+i);
            }
            Check(Degrees(0)==-15 && Degrees(30)==0 && Degrees(100)==35,"temperature scale");
            int Recipe(int t,int h,int c,int w=0,int field=0) => f.Evaluate(new[]{t,h,c,w,field});
            Check(Recipe(50,40,25)==1<<Clear && Recipe(48,40,25)==0 && Recipe(50,40,26)==0,"sun threshold");
            Check(Recipe(90,35,25)==((1<<Heat)|(1<<Clear)) && !Has(Recipe(90,36,25),Heat),"dry heat threshold");
            Check(Recipe(54,59,65)==1<<Overcast && Recipe(54,59,64)==0,"overcast threshold");
            Check(Recipe(32,60,60)==1<<Rain && Recipe(32,60,59)==0 && Recipe(32,59,60)==0,"rain needs both inputs");
            Check(Recipe(30,60,60,64)==1<<Snow && Recipe(30,60,60,65)==((1<<Snow)|(1<<Blizzard)),"snow and blizzard");
            Check(Recipe(44,30,30,69)==0 && Recipe(44,30,30,70)==1<<Gale,"wind threshold");
            Check(!Has(Recipe(54,60,60,45,49),Storm) && !Has(Recipe(54,60,60,44,50),Storm)
                  && Has(Recipe(54,60,60,45,50),Storm),"storm needs wind and charge");
            int vortex=Recipe(54,60,60,85,80);
            Check(Has(vortex,Rain) && Has(vortex,Gale) && Has(vortex,Storm) && Has(vortex,Tornado)
                  && !Has(Recipe(54,60,60,84,80),Tornado) && !Has(Recipe(54,60,60,85,79),Tornado)
                  && Dominant(vortex)==Events[Tornado],"nested tornado recipe");
            Apply(f,64,80,80,10,0);
            f.Tick(.4f,false);
            Check(f.ActiveMask==0 && f.Score==0,"no early discovery");
            SetDials(f,20,80,80,95,90);
            f.Tick(2,true);
            Check(f.Dirty && f.Live[Temp]==64 && f.ActiveMask==1<<Rain,"editing does not change live weather");
            f.Stop();
            Check(!f.Applied && !f.Armed && f.ActiveMask==0,"manual stop");
            f.Tick(5,true);
            Check(f.Stage==0 && f.Remaining==f.TimeLimit && f.Scene[0]==0,"untimed sandbox settles");
        }

        static void DiscoveryAndShop()
        {
            var f=Practice();
            Check(!f.Buy(0) && !f.Buy(-1) && !f.Buy(4),"shop validation");
            string notification="";
            f.Message=text=>notification=text;
            Apply(f,96,10,10,10,0);
            f.Tick(3,false);
            Check(f.Profile.Found(Heat) && f.Profile.Found(Clear) && f.Profile.Count==2 &&
                f.DiscoveriesThisRound==2 && f.Score==120 && f.Profile.credits==120,"two first discoveries");
            Check(f.LastGain==120 && notification.Contains("+120"),"combined atlas notification");
            f.Tick(2,false);
            Apply(f,96,10,10,10,0);
            f.Tick(2,false);
            Check(f.Profile.credits==120 && f.Score==120,"no duplicate discovery rewards");
            var next=new Forecast(f.Profile,1,true);
            Apply(next,96,10,10,10,0);
            next.Tick(4,false);
            Check(next.Score==0 && next.DiscoveriesThisRound==0 && f.Profile.credits==120,"atlas shared across sessions");
            Check(next.Dryness>.15f,"sustained heat dries vegetation");
            next.Profile.credits=1000;
            int left=1000;
            for(int i=0;i<4;i++)
            {
                left-=Prices[i];
                Check(next.Buy(i) && next.Profile.Own(i) && !next.Buy(i) && next.Profile.credits==left,"one purchase "+i);
            }
            Check(left==0 && next.Capacity==160 && next.ChargeMax==160 && next.Sensors,"capacity upgrades");
            Check(next.Service(WaterCell) && next.Service(Battery) && next.Water==160 && next.Energy==160,"upgraded refill caps");
            var carried=new Forecast(next.Profile,2,true);
            Check(carried.Limit(Temp,38)==38 && carried.Limit(Wind,47)==47,"sensor precision persists");
            Apply(carried,64,65,65,10,0);
            Near(carried.Transition,.65f,"faster generator");
        }

        static void RainAndRainbow()
        {
            var f=Practice();
            Apply(f,64,65,65,10,0);
            f.Tick(2.6f,false);
            Check(f.RainTime>1 && f.RainTime<2 && f.RainMemory==0,"brief shower");
            Apply(f,64,35,10,10,0);
            f.Tick(2,false);
            Check(!Has(f.ActiveMask,Bow),"no rainbow after brief shower");
            Apply(f,64,65,65,10,0);
            f.Tick(5,false);
            Check(f.RainMemory>34 && f.Wetness>.4f && f.Basin==0,"rain retained without flooding");
            Apply(f,64,35,10,10,0);
            f.Tick(2,false);
            Check(Has(f.ActiveMask,Bow) && f.Sunbow>16 && f.RainMemory==0,"rainbow spends rain memory");
            f.Tick(19,false);
            Check(!Has(f.ActiveMask,Bow) && f.Sunbow==0 && Has(f.ActiveMask,Clear),"rainbow fades");
            Apply(f,64,65,65,10,0);
            f.Tick(4,false);
            f.Stop();
            f.Tick(35.3f,false);
            Check(f.RainMemory==0,"rain memory expires");
            Apply(f,64,35,10,10,0);
            f.Tick(2,false);
            Check(!Has(f.ActiveMask,Bow),"sun too late");
            Apply(f,64,90,90,10,0);
            f.Tick(4,false);
            Check(f.Basin>0 && f.Basin<.5f && !Has(f.ActiveMask,Flood),"river initially contained");
            f.Tick(7,false);
            Check(Has(f.ActiveMask,Flood) && f.Basin==1 && f.Scene[5]>.9f && f.Dryness==0,"sustained rain floods");
            f.Stop();
            f.Tick(10,false);
            Check(f.Basin==0 && f.Scene[5]==0,"river drains");
        }

        static void RainbowDeadline()
        {
            foreach(bool quick in new[]{false,true})
            {
                foreach(float delay in new[]{34.95f,35.05f})
                {
                    var f=Practice();
                    if(quick) f.Profile.upgrades=1<<3;
                    Apply(f,64,65,65,10,0);
                    f.Tick(4,false);
                    f.Stop();
                    f.Tick(delay,false);
                    Apply(f,64,35,10,10,0);
                    f.Tick(.35f,false);
                    Check(f.Sunbow==0 && f.ActiveMask==0,"no premature rainbow during formation");
                    f.Tick(1.05f,false);
                    bool accepted=delay<35;
                    Check(Has(f.ActiveMask,Bow)==accepted && (f.Sunbow>17)==accepted,
                        "solar activation deadline at "+delay+" seconds");
                }
            }
            var stopped=Practice();
            Apply(stopped,64,65,65,10,0);
            stopped.Tick(4,false);
            Apply(stopped,64,35,10,10,0);
            stopped.Stop();
            Apply(stopped,64,35,10,10,0);
            stopped.Tick(2,false);
            Check(!Has(stopped.ActiveMask,Bow),"stopping cancels queued rainbow");
        }

        static void Resources()
        {
            var f=Practice();
            f.Water=1.2f;
            Apply(f,64,100,100,10,0);
            f.Tick(2,false);
            Check(f.Water==0 && !f.Applied && f.ActiveMask==0 && !f.Activate(),"water exhaustion stops rain");
            Near(f.UsedWater,1.2f,"water capped to actual use");
            Apply(f,64,30,10,10,0);
            f.Tick(2,false);
            Check(Has(f.ActiveMask,Clear),"dry recipe with empty tank");
            f.Stop();
            f.Energy=1.9f;
            Check(!f.Activate() && f.Service(WaterCell) && f.Refills==1,"low charge lock");
            f.Energy=2.1f;
            Apply(f,64,80,80,10,0);
            f.Tick(2,false);
            Check(f.Energy==0 && !f.Operational && !f.Applied,"empty battery");
            Check(f.Generator() && f.Charging,"generator starts at zero charge");
            f.Tick(.5f,false);
            Near(f.Energy,4.5f,"charge after outage");
            Check(f.Service(Battery) && f.Swaps==1 && !f.Charging && !f.Service(Battery),"battery replacement");
            float water=f.Water;
            float energy=f.Energy;
            Apply(f,64,80,80,10,0);
            f.Tick(0,false);
            f.Tick(-1,true);
            Near(f.Water,water,"paused water");
            Near(f.Energy,energy-1.5f,"activation fee only");
            f.Tick(1,false);
            Near(f.Water,water-1.92f,"litres per second");
            Near(f.Energy,energy-1.5f-.81f,"power under load");
        }

        static void WearAndRepair()
        {
            var f=Practice();
            for(int i=0;i<4;i++) Fit(f,i);
            Apply(f,64,100,100,100,100);
            f.Tick(36,false);
            Check(f.Fault==Defect.Hot && !f.Operational && !f.Applied && !f.Generator(),"load trips thermal protection");
            f.Breakdown(Defect.Fuse);
            Check(f.Fault==Defect.Hot && f.Fused && f.Service(Coolant) && f.Operational,"coolant clears heat lock");
            Check(f.Service(Battery) && f.Service(WaterCell),"replenish before endurance run");
            Apply(f,64,100,100,100,100);
            f.Tick(12,false);
            Check(f.Cooling>0 && f.HeatLoad==0,"coolant protection");
            f.Tick(13,false);
            Check(f.Service(Coolant) && f.Service(WaterCell) && f.Generator(),"mid-run service");
            f.Tick(23,false);
            Check(f.Fault==Defect.Module && f.FaultModule==Rotor && !f.Connected(Rotor)
                && !f.Applied && f.NeededModule==Rotor,"load-induced rotor failure");
            Fit(f,Rotor);
            Check(f.Operational && f.FaultModule<0 && f.Stress==0,"reconnected rotor");
            f.Breakdown(Defect.Fuse);
            Check(!f.Started && !f.Fused && !f.Charging && !f.Activate() && !f.Generator(),"fuse opens circuit");
            Check(f.Service(Fuse) && !f.Operational && f.Generator() && f.Operational,"fuse and generator restart");
        }

        static void FrameRates()
        {
            foreach(int rate in new[]{30,72,90,120})
            {
                var f=Practice();
                Apply(f,64,80,80,10,0);
                for(int frame=0;frame<6*rate;frame++) f.Tick(1f/rate,false);
                Check(Math.Abs(f.Water-88.48f)<.01f && Math.Abs(f.Energy-93.64f)<.01f,"six-second budget at "+rate+" Hz");
                Near(f.Scene[0],.80f,"rain intensity at "+rate+" Hz");
                Check(f.Basin>.52f && f.Basin<.54f && f.ActiveMask==1<<Rain &&
                      f.DiscoveriesThisRound==1 && f.RainMemory>34,"rain history at "+rate+" Hz");
            }
        }

        static void ReplacementPriority()
        {
            var f=Practice();
            Fit(f,Turbine);
            Apply(f,64,30,40,90,0);
            f.Tick(2,false);
            Check(f.Generator() && f.Charging && f.Unpack(Frost),"charging with another package open");
            f.Breakdown(Defect.Module,Turbine);
            Check(f.NeededModule==Turbine && f.Pending<0 && f.Charging && f.Dial[Wind]<=55,
                "fault frees workbench and keeps charge");
            Check(!f.Unpack(Rotor) && !f.Install(Frost),"reserve workbench for replacement");
            Fit(f,Turbine);
            Fit(f,Frost);
            Check(f.Operational && f.Profile.installed==0,"returned package reusable in practice");
            // Hardware carried from a later chapter must remain repairable when
            // its original unlock mission lies ahead of the current replay.
            var profile=new Workshop {commissioned=true, installed=(1<<Ion)|(1<<Rotor)};
            var replay=new Forecast(profile,0,false);
            Check(replay.Connected(Rotor) && replay.Mission<UnlockAt[Rotor],"replay hardware");
            replay.Breakdown(Defect.Module,Rotor);
            Check(!replay.Connected(Rotor) && replay.NeededModule==Rotor && replay.Available(Rotor),"replacement unlocked");
            Fit(replay,Rotor);
            Check(replay.Operational && (profile.installed & (1<<Rotor))!=0,"replay repair persists");
        }

        static void Campaign()
        {
            var profile=new Workshop();
            for(int level=0;level<3;level++)
            {
                var f=new Forecast(profile,level,false);
                int initialCredits=profile.credits, wins=0;
                f.Cue+=cue=>{ if(cue=="win") wins++; };
                if(level==0)
                {
                    f.OpenDrawer();
                    Check(f.Service(Fuse) && f.Service(PowerCable) && f.Generator() && f.Service(WaterCell),"start story");
                    Check(!f.Unpack(Frost),"late hardware initially locked");
                    Apply(f,64,65,65,10,0);
                    f.Tick(2.5f,false);
                    Check(f.Held>0 && f.Stage==0,"partial objective");
                    f.Stop();
                    Near(f.Held,0,"manual interruption resets progress");
                    Order(f,0,Rain,false,64,65,65,10,0);
                    Check(f.Dryness<.25f && f.Wetness>.5f,"irrigated fields");
                    Order(f,1,Clear,false,64,35,10,10,0);
                    Order(f,2,Overcast,true,64,35,80,10,0);
                    Apply(f,64,65,65,10,0);
                    f.Tick(4,false);
                    Check(f.Stage==3 && f.Held==0 && f.RainMemory>0,"prime rainbow");
                    Order(f,3,Bow,false,64,30,15,10,0);
                }
                else if(level==1)
                {
                    Check(f.NeededModule==Frost && !f.Available(Turbine),"snow chapter unlock");
                    Fit(f,Frost);
                    Order(f,4,Snow,false,20,75,75,10,0);
                    Check(f.SurfaceSnow>.55f && f.NeededModule==Turbine,"snow accumulates");
                    Fit(f,Turbine);
                    Order(f,5,Gale,false,52,40,40,75,0);
                    Check(f.Fault==Defect.Fuse && f.Service(Fuse) && f.Generator(),"scripted fuse repair");
                    Order(f,6,Blizzard,false,20,75,75,80,0);
                    float snowy=f.SurfaceSnow;
                    Order(f,7,Rain,true,64,65,65,10,0);
                    Check(snowy-f.SurfaceSnow>.5f,"thaw in rain");
                }
                else
                {
                    Check(f.Connected(Frost) && f.Connected(Turbine) && f.NeededModule==Ion,"hardware carried to city");
                    Fit(f,Ion);
                    Order(f,8,Storm,false,64,65,65,50,60);
                    Check(f.Fault==Defect.Module && f.NeededModule==Ion && !f.Connected(Ion)
                        && (profile.installed & (1<<Ion))==0,"scripted ionizer repair");
                    Fit(f,Ion);
                    Order(f,9,Flood,false,64,90,90,10,0);
                    Check(f.NeededModule==Rotor,"rotor unlock");
                    Fit(f,Rotor);
                    Order(f,10,Tornado,false,64,80,80,90,85);
                    Check(f.Basin>.9f,"river still high");
                    Order(f,11,Clear,true,64,30,10,10,0);
                }
                Check(f.State==Status.Won && wins==1 && f.Stage==4 && profile.chapters==level+1,"chapter victory "+level);
                Check(f.Bonus>0 && f.Score==4*160*(level+1)+f.Bonus+f.DiscoveriesThisRound*60+(level==0?80:0),
                    "chapter score accounting "+level);
                Check(profile.credits-initialCredits==f.Score && profile.highScore>=f.Score,"profile ledger");
                Frozen(f);
            }
            Check(profile.installed==15 && profile.chapters==3,"story complete");
        }

        // Recipes are independent inputs. Use only playable dial increments and
        // advance in small frames so setup and travel cannot silently satisfy a goal.
        static void Order(Forecast f,int id,int effect,bool visit,int t,int h,int c,int w,int field)
        {
            string tag="order "+(id+1);
            Check(f.Running && f.Mission==id && f.Current.Effect==effect && f.Current.Visit==visit,tag+" target");
            int stage=f.Stage;
            int score=f.Score;
            Apply(f,t,h,c,w,field);
            Check(!f.Goal(true),tag+" needs formation time");
            f.Tick(1.6f,false);
            if(id==9 || id==11)
            {
                Check(!f.Goal(true) && f.Held==0,tag+" waits for the water level");
                for(int frame=0;frame<140 && !f.Goal(true);frame++) f.Tick(.1f,false);
            }
            Check(f.Goal(true) && Has(f.ActiveMask,effect),tag+" weather ready");
            if(visit)
            {
                f.Tick(1,false);
                Check(f.Held==0 && !f.Goal(false),tag+" requires city visit");
                f.Tick(.55f,true);
                Check(f.Held>0,tag+" visit starts");
                f.Tick(.15f,false);
                Check(f.Held==0,tag+" leaving interrupts visit");
            }
            int frames=(f.Current.Seconds+1)*20;
            for(int frame=0;frame<frames && f.Stage==stage;frame++) f.Tick(.05f,visit);
            Check(f.Stage==stage+1 && !f.Armed && f.Held==0 && f.Score>score,tag+" paid once");
        }

        static void Timeouts()
        {
            // Separate boundary fixture. The campaign above runs on its original clock.
            foreach(bool justInTime in new[]{false,true})
            {
                var profile=new Workshop {commissioned=true,installed=15};
                var last=new Forecast(profile,2,false) {Stage=3};
                Apply(last,64,30,10,10,0);
                last.Tick(2,false);
                Check(last.Goal(true) && last.Held==0,"final visit ready");
                last.Remaining=last.Current.Seconds-(justInTime ? 0f : .25f);
                last.Tick(8,true);
                Check(last.Remaining<.001f && last.State==(justInTime ? Status.Won : Status.Expired),
                    "final visit and mission deadline");
                Frozen(last);
            }
            int[] limits={300,270,245};
            for(int level=0;level<3;level++)
            {
                var f=new Forecast(new Workshop {commissioned=true},level,false);
                Check(f.Remaining==limits[level],"initial deadline "+level);
                f.Tick(0,true);
                f.Tick(-.1f,false);
                Check(f.Remaining==limits[level],"zero elapsed time");
                int errors=0;
                f.Cue+=cue=>{ if(cue=="error") errors++; };
                f.Tick(limits[level]+5,true);
                Check(f.State==Status.Expired && f.Remaining==0 && f.Score==0 && errors==1,"deadline "+level);
                Frozen(f);
            }
        }

        static void Frozen(Forecast f)
        {
            int score=f.Score, credits=f.Profile.credits, temp=f.Dial[Temp];
            float seconds=f.Remaining, energy=f.Energy, water=f.Water;
            f.Set(Temp,0);
            Check(!f.Activate() && !f.Generator() && !f.Service(WaterCell) && !f.Buy(0),"ended session rejects changes");
            f.Tick(900,true);
            Check(f.Finished && f.Remaining==seconds && f.Score==score && f.Profile.credits==credits &&
                f.Energy==energy && f.Water==water && f.Dial[Temp]==temp,"ended session stays frozen");
        }
    }
}
