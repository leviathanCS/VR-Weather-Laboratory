using UnityEditor.Build;
using UnityEngine;
using static Tempest.Phenomena;

namespace Tempest.Editor
{
    // Use real set-points, component interlocks, transitions and in-memory careers.
    public static class PhenomenaChecks
    {
        static void Check(bool ok,string detail)
        {
            if(!ok)throw new BuildFailedException("PhenomenaChecks · "+detail);
        }

        static void Wait(RainTrial t,float seconds)
        {
            for(int i=0;i<Mathf.RoundToInt(seconds*20);i++)t.Tick(.05f,false,false);
        }

        // A commissioned machine with the real coils and rotor. Leave the
        // radar unconfirmed so a weather test can never settle a mission.
        static RainTrial TestTank(int map=0,Career book=null)
        {
            book??=new Career();
            book.Started=true;
            book.Installed|=(1<<3)|(1<<5);
            return new RainTrial(false,map,book,(map+1)*Career.PerCity-1)
                {Armed=true,Uncovered=true,TargetSet=false};
        }

        static void Mix(RainTrial t,int temperature,int humidity,int clouds,int wind,int charge)
        {
            t.Change(RainTrial.Heat,temperature*.01f);
            t.Change(RainTrial.Moisture,humidity*.01f);
            t.Change(RainTrial.Mist,clouds*.01f);
            t.Change(RainTrial.Blower,wind*.01f);
            if(charge>0)
            {
                if(!t.Coil)t.Fit(RainTrial.Jumper,true);
                t.Change(RainTrial.Charge,charge*.01f);
            }
        }

        static void Pull(RainTrial trial)
        {
            trial.Change(RainTrial.Release,1);
            trial.Drop(RainTrial.Release);
            Check(trial.Sim.Applied && trial.Sim.Transition>0,"lever starts the weather cycle");
        }

        static void Discover(Career book,int id,int map,int hour,int temperature,int humidity,int clouds,int wind,int charge=0)
        {
            var t=TestTank(map,book);
            t.Sky.Hour=hour;
            if(id==BlackIce || id==DoubleBow)
            {
                Mix(t,68,75,75,10,0);
                Pull(t);
                Wait(t,4);
                Check(t.Sim.RainMemory>0,"liquid precipitation history");
            }
            Mix(t,temperature,humidity,clouds,wind,charge);
            Check(Forecast.Has(t.PreviewMask,id),"preview missing "+Forecast.Events[id]);
            Pull(t);
            Wait(t,.6f);
            Check(!Forecast.Has(t.Sky.Phenomena,id),"early discovery "+id);
            Wait(t,2);
            Check(Forecast.Has(t.Sim.ActiveMask,id) && Forecast.Has(t.Sky.Phenomena,id) &&
                Forecast.Has(t.Book.Found,id),"missing active effect "+Forecast.Events[id]);
            int credits=book.Credits, score=t.Sim.Score;
            Wait(t,.5f);
            Check(credits==book.Credits && score==t.Sim.Score,"repeated reward "+id);
            Check(credits==t.Sim.Profile.Count*60,"one payment per discovery "+id);
            if(id==DryStorm)Check(t.Sky.Rain<.01f&&t.Sky.Thunder>.6f,"dry lightning");
            if(id==Drizzle)Check(t.Sky.Rain>.05f&&t.Sky.Rain<.4f,"drizzle density");
            t.Shutdown();
            Wait(t,.2f);
            Check(t.Sky.Phenomena==0,"effects clear after shutdown");
        }

        public static void Run()
        {
            Check(Forecast.Events.Length==30 && Forecast.Recipes.Length==30 && Forecast.Clues.Length==30,"atlas alignment");
            var career=new Career();
            Discover(career,Fog,0,10,44,90,40,10);
            Discover(career,Drizzle,0,11,64,65,65,20);
            Discover(career,Hoarfrost,1,16,16,90,20,10);
            Discover(career,Dew,5,6,56,80,20,10);
            Discover(career,Ice,8,11,8,35,25,20);
            Discover(career,Showers,0,15,64,75,75,40);
            Discover(career,Hail,1,14,40,90,90,60);
            Discover(career,Hurricane,3,13,88,95,95,90);
            Discover(career,Sandstorm,6,16,96,10,10,80);
            Discover(career,BlackIce,0,10,24,80,50,10);
            Discover(career,DryStorm,6,18,72,25,80,50,75);
            Discover(career,Supercell,0,15,72,90,90,70,85);
            Discover(career,Aurora,8,23,12,25,15,20,60);
            Discover(career,DoubleBow,3,11,72,25,5,10);
            Discover(career,Meteors,4,22,64,20,5,10);
            Discover(career,BallLightning,7,17,72,75,75,50,95);
            Discover(career,Halo,1,13,20,45,30,20);
            Discover(career,Sprites,2,23,72,75,75,50,100);
            Discover(career,Ash,9,10,96,15,60,40);
            Check((career.Found&~BaseMask)==((1<<30)-1-BaseMask),"all nineteen new discoveries");
            int before=career.Credits;
            Discover(career,Aurora,8,23,12,25,15,20,60);
            Check(before==career.Credits,"no second reward after restart");

            // Finish the catalogue through actual controls, including simultaneous
            // discoveries when a charged vortex develops into a flood.
            var snow=TestTank(1,career);
            Mix(snow,12,75,75,80,0);
            Pull(snow);
            Wait(snow,2);
            Check(Forecast.Has(snow.Sim.ActiveMask,Forecast.Blizzard),"blizzard with snow");
            var vortex=TestTank(0,career);
            Mix(vortex,64,95,95,90,90);
            Pull(vortex);
            Wait(vortex,10);
            Check(Forecast.Has(vortex.Sim.ActiveMask,Forecast.Tornado) &&
                Forecast.Has(vortex.Sim.ActiveMask,Forecast.Flood),"flood and vortex");
            Check(career.Found==(1<<30)-1 && career.Credits==30*60,"complete catalogue without extra payments");

            var probe=TestTank(8);
            Mix(probe,12,25,15,20,60);
            probe.Sky.Hour=12;
            Check(!Forecast.Has(probe.PreviewMask,Aurora),"daylight gate");
            probe.Sky.Hour=23;
            Check(!Forecast.Has(Evaluate(probe.Sim.Dial,0,5,23,false),Aurora),"regional gate");
            Check(!Forecast.Has(Evaluate(new[]{24,80,50,10,0},0,0,10,false),BlackIce),"dry roads");
            var late=TestTank();
            Mix(late,68,75,75,10,0);
            Pull(late);
            Wait(late,4);
            late.Shutdown();
            Wait(late,34.8f);
            Mix(late,24,80,50,10,0);
            Check(Forecast.Has(late.PreviewMask,BlackIce),"wet at release");
            Pull(late);
            Wait(late,2);
            Check(late.Sim.RainMemory==0 && Forecast.Has(late.Sky.Phenomena,BlackIce),"late ice survives formation time");
            late.Shutdown();
            Wait(late,1);
            Check(!Forecast.Has(late.PreviewMask,BlackIce),"expired wet road history");
            Debug.Log("PhenomenaChecks passed · 30 catalogue entries, 19 releases, weather history, region and time gates, single payments.");
        }
    }
}
