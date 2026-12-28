using System;
using System.Collections;
using UnityEngine;
using static Tempest.RainTrial;

namespace Tempest
{
    // Only added to the isolated Mac verification player. Frame intervals include
    // presentation, the separate work sample measures CPU time in Station.Draw.
    public sealed partial class Station
    {
        IEnumerator ProfileStation()
        {
            training=0;
            career=new Career{Started=true, RadarTrained=true, RepairTrained=true, Installed=255};
            for(int i=0;i<career.Stars.Length;i++)career.Stars[i]=1;
            var watch=new System.Diagnostics.Stopwatch();
            const int count=128;
            var frames=new float[count];
            var cpu=new float[count];
            // These are single-camera Mac runs, even with mobile presets.
            // Physical headset rendering, thermals and haptics need hardware.
            string[] cases={"tower","rain","street","radar","tablet","storm-q2","storm-q3","storm-mac"};
            foreach(string stage in cases)
            {
                bool storm=stage.StartsWith("storm-",StringComparison.Ordinal);
                career.Quality=stage=="storm-q2"?0:stage=="storm-q3"?1:2;
                Begin(true,0,0,true);
                Arrive(stage=="street"?3:stage=="radar"?5:2);
                if(stage=="rain"||stage=="street"||storm)
                {
                    trial.SelectSite(0);
                    trial.Uncovered=trial.Armed=true;
                    trial.Change(Heat,.7f);trial.Change(Moisture,.8f);trial.Change(Mist,.8f);
                    if(storm)
                    {
                        trial.Fit(Jumper,true);
                        trial.Change(Blower,.9f);
                        trial.Change(Charge,.9f);
                    }
                    trial.Change(Release,1);trial.Drop(Release);
                    for(int i=0;i<220;i++)trial.Tick(1/72f,false,false);
                    Require(trial.Sim.Applied&&Forecast.Has(trial.Sim.ActiveMask,Forecast.Rain),"rain workload "+stage);
                    if(storm)Require(trial.Sky.Quality==career.Quality&&Forecast.Has(trial.Sim.ActiveMask,Forecast.Tornado),
                        "tornado workload with selected quality "+stage);
                }
                if(stage=="tablet")OpenPage(Home);
                for(int i=0;i<38;i++)yield return null;
                long bytes=0;
                for(int i=0;i<count;i++)
                {
                    yield return null;
                    frames[i]=Time.unscaledDeltaTime*1000;
                }
                for(int i=0;i<count;i++)
                {
                    long start=GC.GetAllocatedBytesForCurrentThread();
                    watch.Restart();
                    Draw(1/72f);
                    watch.Stop();
                    bytes+=GC.GetAllocatedBytesForCurrentThread()-start;
                    cpu[i]=(float)watch.Elapsed.TotalMilliseconds;
                }
                if(storm)Require(trial.Sim.Applied&&Forecast.Has(trial.Sim.ActiveMask,Forecast.Tornado),"storm still active "+stage);
                Array.Sort(frames);Array.Sort(cpu);
                Debug.Log($"PROFILE {stage} {Screen.width}x{Screen.height} frame p50/p95 ms {frames[64]:F3}/{frames[121]:F3} draw CPU p50/p95 ms {cpu[64]:F3}/{cpu[121]:F3} draw GC bytes {bytes/count}");
            }
            Begin(true,0,0,true);
            Arrive(2);
            OpenPage(Home);
            xr=true;
            Hands();
            paused=false;
            MeasureHands();
            xr=false;
        }
    }
}
