using System.Collections.Generic;
using UnityEditor.Build;
using UnityEngine;
using static Tempest.RainTrial;

namespace Tempest
{
    // Independent solutions expressed in player-facing °C and %. Never set
    // progress, dials, paid rewards or active masks directly in these tests.
    public static class RouteSimulationChecks
    {
        readonly struct Mix
        {
            public readonly int Degrees,H,C,W,E;
            public Mix(int degrees,int h,int c,int w,int e=0)
            {Degrees=degrees;H=h;C=c;W=w;E=e;}
        }
        static readonly Mix
            rain=new Mix(15,75,75,10),sun=new Mix(19,30,10,10),
            dry=new Mix(15,30,20,10),shade=new Mix(15,35,75,10),
            drizzle=new Mix(15,60,65,10),shower=new Mix(15,75,75,40),
            flash=new Mix(17,75,75,60,70),heat=new Mix(33,25,10,10),
            snow=new Mix(-5,75,75,10),gale=new Mix(13,25,10,80),
            ice=new Mix(-11,30,15,0),breeze=new Mix(15,40,15,30);
        static Mix[] Steps(params Mix[] sequence)=>sequence;
        static readonly Mix[][] Solutions={
            Steps(rain),Steps(sun),Steps(gale),Steps(shade),Steps(rain,sun),
            Steps(snow),Steps(dry),Steps(ice),Steps(new Mix(-5,85,20,10)),Steps(new Mix(-5,50,35,10)),
            Steps(drizzle),Steps(new Mix(9,90,40,10)),Steps(sun),Steps(shower,shower),Steps(breeze),
            Steps(new Mix(15,35,10,50)),Steps(new Mix(25,35,10,10)),Steps(rain,heat),
            Steps(new Mix(27,90,90,100)),Steps(rain,sun),
            Steps(rain),Steps(heat),Steps(breeze),Steps(drizzle,shade),Steps(sun),
            Steps(new Mix(11,85,10,10)),Steps(gale),Steps(new Mix(13,35,10,0)),Steps(rain),
            Steps(new Mix(5,80,80,50),sun),
            Steps(rain,sun),Steps(shade),Steps(sun),Steps(new Mix(19,30,70,50,75)),Steps(rain,rain),
            Steps(new Mix(13,75,75,10)),Steps(gale,dry),Steps(ice),Steps(flash),Steps(new Mix(15,75,75,50,95)),
            Steps(ice),Steps(ice),Steps(new Mix(-3,30,5,0)),Steps(new Mix(-5,75,75,70),snow),
            Steps(new Mix(-7,35,10,10,65)),
            Steps(rain),Steps(new Mix(33,20,50,40),dry),Steps(new Mix(17,75,75,90,85)),
            Steps(new Mix(19,80,80,70,85)),Steps(flash,rain,sun)
        };
        static void Check(bool ok,string detail)
        {
            if(!ok)throw new BuildFailedException("RouteSimulationChecks · "+detail);
        }
        static void Wait(RainTrial t,float seconds,float frame=.05f)
        {
            for(int i=0;i<Mathf.CeilToInt(seconds/frame)&&!t.Over;i++)
                t.Tick(Mathf.Min(frame,seconds-i*frame),false,false);
        }
        static void Move(RainTrial t,int id,float amount=1)
        {
            Check(t.Allowed(id),"disabled "+id+" in "+t.Task.Name+" · next "+t.Next);
            t.Change(id,amount);t.Drop(id);
        }
        static void Set(RainTrial t,Mix m)
        {
            Move(t,Heat,(m.Degrees+15)*.02f);Move(t,Moisture,m.H*.01f);
            Move(t,Mist,m.C*.01f);Move(t,Blower,m.W*.01f);
            if(m.E>0&&!t.Coil)t.Fit(Jumper,true);
            if(t.Coil)Move(t,Charge,m.E*.01f);
        }
        static void Commission(Career career)
        {
            var t=new RainTrial(true,0,career);
            Check(!career.Started&&!t.Sim.Operational&&t.Next==Hose,"fresh station");
            t.Attach(true);Move(t,Collar);Move(t,Gate);
            for(int i=0;i<3;i++){Move(t,Pump);Wait(t,.4f);}
            Move(t,Door);t.Fit(Cartridge,true);t.Fit(Lead,true);Move(t,Ignition);
            Check(career.Started&&t.Sim.Operational&&t.Next<0&&!t.Allowed(Release),"commissioned, awaiting mission");
            int credits=career.Credits;
            t.StartRadarPractice();
            int origin=t.Sky.Target;
            t.BeginSteering();t.Drop(Wheel);
            Check(t.RadarLesson&&!t.AimConfirmed&&t.Next==Wheel,"a tap is not a turn");
            t.Change(Wheel,t.GoalSite*.2f);
            Check(t.SteeringNow&&!t.AimConfirmed&&!career.RadarTrained,"preview requires release");
            t.CancelGrip(Wheel);
            Check(!t.SteeringNow&&!t.TargetSet&&t.Sky.Target==origin,"cancel restores old sector");
            Move(t,Wheel,.4f);
            Check(t.RadarLesson&&!t.AimConfirmed&&t.Next==Wheel,"wrong sector remains retryable");
            Move(t,Wheel,t.GoalSite*.2f);
            Check(!t.RadarLesson&&t.AimConfirmed&&Career.Load(career.Save()).RadarTrained&&
                t.Next<0&&career.Credits==credits,"practice remembered without rewards");
        }
        static void Solve(Career book,int job,float frame,bool replay=false)
        {
            var t=new RainTrial(false,job/5,book,job);
            Check(t.Sim.Operational&&t.Connected&&t.Needed<0,"ready "+job);
            Check(t.StageCount==Solutions[job].Length && t.Sky.Hour==t.Task.Hour,"sequence "+job);
            Check(t.GoalSite>=0 && t.GoalSite<Front.Places[job/5].Length,"target "+job);
            Check(t.Assisted==(job<5)&&!t.TargetSet,"guidance without preset aim "+job);
            Check(t.Next==Wheel&&t.Sky.Target!=t.GoalSite,"manual targeting "+job);
            Move(t,Wheel,t.GoalSite*.2f);
            Wait(t,7,frame);
            Check(t.AimConfirmed,"aim "+job);
            int credits=book.Credits;
            for(int stage=0;stage<t.StageCount;stage++)
            {
                Check(t.StageIndex==stage&&!t.Over,"step "+job+"/"+stage);
                Set(t,Solutions[job][stage]);
                if(!t.Uncovered){Check(t.Next==Cover,"cover "+job+" · "+t.Advice);Move(t,Cover);}
                if(!t.Armed)t.Press(Safety);
                Check(t.Next==Release,"release "+job+"/"+stage+" · "+t.Advice);
                Move(t,Release);
                Wait(t,t.Task.Stages[stage].Seconds+1.6f,frame);
                if(t.Task.Stages[stage].Stop)
                {
                    Check(t.AwaitingStop&&!t.Over&&t.Next==StopBar,"physical STOP "+job+"/"+stage);
                    Move(t,StopBar);
                }
            }
            Check(t.Won&&t.Stars==3&&t.FinalScore>0,"clean solution "+job+" · "+t.Objective+" · "+t.Advice);
            int pay=replay?t.Task.ReplayReward:t.Task.Reward;
            Check(t.Earned==pay && book.Credits-credits>=pay && book.Stars[job]==3,"award "+job);
            int end=book.Credits;
            t.Tick(1,false,false);
            Check(book.Credits==end,"duplicate award "+job);
        }
        static void Campaign(float frame,bool upgrades)
        {
            var book=new Career();
            Commission(book);
            int timed=0;
            int[] slots={4,2,1,3,0};
            var names=new HashSet<string>();
            for(int city=0;city<10;city++)
            {
                for(int id=0;id<8;id++)
                {
                    if(!book.Available(id)||book.Has(id)||!upgrades&&id!=3&&id!=5)continue;
                    var workshop=new RainTrial(true,city,book);
                    if(book.Credits<Career.Price[id])continue;
                    Check(workshop.Buy(id),"purchase "+id);
                    Wait(workshop,2);Move(workshop,Crate);workshop.Fit(Unit,true);workshop.Fit(Wire,true);
                    Check(book.Has(id),"install "+id);
                }
                foreach(int slot in slots)
                {
                    int job=city*5+slot;
                    var order=Forecast.Orders[job];
                    Check(names.Add(order.Name) && !string.IsNullOrEmpty(order.Message) && !string.IsNullOrEmpty(order.Hint),"metadata "+job);
                    if(order.Limit>0){Check(city>0,"timed tutorial");timed++;}
                    Check(book.CanPlay(job)&&!book.CanPlay((city+1)*5),"five distinct wins "+job);
                    Solve(book,job,frame);
                    if(slot==4)Solve(book,job,frame,true);
                }
                Check(book.Completed(city)==5&&book.StarsCount==5*(city+1),"city complete "+city);
            }
            Check(timed==17 && names.Count==50 && book.StarsCount==50,"complete route");
        }
        static void Boundaries()
        {
            var book=new Career{Started=true};
            var idle=new RainTrial(true,0,book);
            Check(idle.Next<0&&idle.Sim.Operational&&!idle.Allowed(Release),"no repeat setup");
            var endless=new RainTrial(false,0,book,1);
            Wait(endless,360);
            Check(!endless.Timed&&!endless.Over,"untimed Porto Luma");
            var expired=new RainTrial(false,1,book,6);
            Wait(expired,expired.Task.Limit+1);
            Check(expired.Failed&&expired.Earned==0&&book.Unlocked==0,"timeout");
            var wrong=new RainTrial(false,1,book,5);
            Move(wrong,Wheel,0);Set(wrong,snow);Move(wrong,Cover);wrong.Press(Safety);Move(wrong,Release);
            Wait(wrong,14);
            Check(!wrong.Over&&wrong.Progress==0&&wrong.Next==Wheel,"wrong location");
            var two=new RainTrial(false,2,book,13);
            Move(two,Wheel,two.GoalSite*.2f);Wait(two,7);
            Set(two,shower);Move(two,Cover);two.Press(Safety);Move(two,Release);Wait(two,12);
            Check(!two.Over&&two.StageIndex==0&&two.AwaitingStop,"continuous rain cannot count twice");
            var bow=new RainTrial(false,0,book,4);
            Move(bow,Wheel,bow.GoalSite*.2f);Wait(bow,7);
            Set(bow,rain);Move(bow,Cover);bow.Press(Safety);Move(bow,Release);Wait(bow,4);
            Check(bow.StageIndex==1,"rain remembered");
            Move(bow,StopBar);Wait(bow,36);
            Check(bow.StageIndex==0&&!bow.Over,"expired rainbow returns to rain");
            Check(new RainTrial(false,6,book,33).Needed==3,"coils required");
            book.Installed|=1<<3;
            Check(new RainTrial(false,9,book,47).Needed==5,"rotor required");
        }
        public static void Run()
        {
            Check(Forecast.Orders.Length==50,"fifty missions");
            Campaign(1f/72,false);Campaign(1f/90,true);Boundaries();
            Debug.Log("RouteSimulationChecks passed · 50 missions at 72 and 90 Hz, 17 deadlines, 10 replays per pass, gates, targeting, commissioning, shopping and STOP.");
        }
    }
}
