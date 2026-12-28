using System.Collections.Generic;
using UnityEditor.Build;
using UnityEngine;

namespace Tempest.Editor
{
    public static class MeridianChecks
    {
        static void Check(bool ok,string detail)
        {
            if(!ok)throw new BuildFailedException("MeridianChecks failed: "+detail);
        }

        public static void Run()
        {
            Check(Forecast.Cities.Length*Career.PerCity==Career.MissionCount,"city size");
            var c=new Career();
            Check(!c.CanPlay(0)&&!c.CanPlay(-1)&&!c.CanPlay(50),"setup gate and bounds");
            c=Career.Load("{\"Credits\":930,\"Started\":true,\"Installed\":1,\"Stars\":[3,2,3],\"Records\":[5],\"Unlocked\":40,\"Quality\":1,\"Order\":2,\"Mounted\":true}");
            Check(c.Started&&c.Has(0)&&c.Mounted&&c.Stowed&&c.Order==2&&c.Credits==930&&c.Quality==1,"migrate commissioned station and paid hardware");
            Check(c.Frontier==0&&c.StarsCount==0&&c.Records[0]==0&&!c.CanPlay(5),"obsolete task ids do not grant progression");
            c=new Career{Started=true,Credits=900};
            int timed=0;
            var names=new HashSet<string>();
            foreach(var m in Forecast.Orders)
            {
                Check(names.Add(m.Name)&&m.Reward>0&&m.ReplayReward>0&&m.ReplayReward<m.Reward,"unique tasks and fair replay "+m.Name);
                Check(!string.IsNullOrEmpty(m.Goal)&&!string.IsNullOrEmpty(m.Message)&&!string.IsNullOrEmpty(m.Hint),"complete task "+m.Name);
                if(m.Limit>0)timed++;
            }
            Check(timed==17,"timed mission distribution");
            for(int city=0;city<10;city++)
            {
                int start=city*5;
                Check(c.Frontier==city&&c.Completed(city)==0,"frontier "+city);
                for(int i=0;i<8;i++)
                    Check(c.Available(i)==(city>=c.UnlockCity(i)),"module availability "+i);
                foreach(int offset in new[]{4,1,1,3,0,2})
                {
                    int job=start+offset;
                    Check(c.CanPlay(job)&&c.CanPlay(0)&&!c.CanPlay(start+5),"unordered selection and replay "+job);
                    var t=new RainTrial(false,city,c,job);
                    Check(t.GoalSite>=0&&t.GoalSite<Front.Places[city].Length,"radar site "+job);
                    Check(!t.TargetSet && !t.AimConfirmed && t.Sky.Target!=t.GoalSite,"start outside the target sector");
                    if(city==0)Check(!t.Timed,"untimed practice");
                    if(t.Task.Module>=0)Check(c.Available(t.Task.Module),"module purchasable before use "+job);
                    if(t.Timed)
                    {
                        t.Elapsed=t.Task.Limit-.01f;
                        t.Tick(.04f,false,false);
                        Check(t.Failed&&t.Earned==0&&c.Completed(city)<5,"missed deadline never unlocks a city");
                    }
                    c.Stars[job]=1;
                    c.Records[job]=100+job;
                    c.Settle(job,true,1,0);
                    c=Career.Load(c.Save());
                    Check(c.Stars[job]==1&&c.Records[job]==100+job&&c.Unlocked==c.StarsCount,"round trip "+job);
                }
                Check(c.Completed(city)==5&&c.Frontier==Mathf.Min(city+1,9),"no star threshold");
            }
            Check(c.StarsCount==50&&c.CanPlay(49)&&c.CanPlay(0),"all cities replayable");
            var art=Resources.Load<Texture2D>("RouteChart");
            Check(art&&art.width==1024&&art.height==1024,"tablet atlas");
            Debug.Log("MeridianChecks passed · 10 cities, 50 unique jobs, 17 clocks, save migration, locks and replay.");
        }
    }
}
