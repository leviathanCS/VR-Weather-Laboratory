using UnityEngine;
using UnityEditor.Build;
namespace Tempest.Editor
{
    static class MeridianChecks
    {
        static void Assert(bool ok,string name)
        {
            if(!ok)throw new BuildFailedException("MeridianChecks failed: "+name);
        }
        public static void Run()
        {
            Assert(Forecast.Cities.Length==10&&Forecast.Events.Length==30&&RainTrial.Calls.Length==40,"catalogue");
            var old=new Career{Records=new int[20],Stars=new int[20],Credits=685,Unlocked=10,Found=17};
            old.Records[7]=1033;old.Stars[7]=3;
            var c=Career.Load(old.Save());
            Assert(c.Records[7]==1033&&c.Stars[7]==3&&c.Stars.Length==40&&c.Unlocked==10&&c.Credits==685&&c.Found==17,"legacy save");
            for(int i=0;i<10;i++)
            {
                var game=new RainTrial(true,i,c,i*4);
                Assert(game.Region==c.Map[i]&&game.Site(0).Length>0&&game.Sim.Level==i,"region "+i);
            }
            var t=new RainTrial(true,6,c,24);
            var neighbour=c.Map[t.Downwind];
            float water=neighbour.water;
            t.Change(RainTrial.Moisture,.86f);t.Change(RainTrial.Mist,.86f);
            t.Change(RainTrial.Release,1);t.Drop(RainTrial.Release);
            for(int j=0;j<320;j++)t.Tick(.05f,false,false);
            var again=Career.Load(c.Save());
            Assert(t.Region.damage>.04f&&t.Region.growth>.6f&&neighbour.water<water,"weather consequences");
            Assert(again.Map[6].damage==t.Region.damage&&again.Map[6].growth==t.Region.growth,"return to district");
            var eco=new Career();eco.Settle(2,true,3,0);
            t=new RainTrial(true,0,eco,0);
            for(int i=0;i<910;i++)t.Tick(.1f,false,false);
            Assert(eco.LastPay>0&&eco.Credits==eco.LastPay&&eco.Map[0].building>0,"periodic income");
            int endings=0;
            for(int i=1;i<=2;i++)for(int j=1;j<=2;j++)
            {
                var story=new Career{Unlocked=24};
                Assert(story.ChoiceDue,"decision triggered");
                story.Decide(i);story=Career.Load(story.Save());
                Assert(!story.ChoiceDue&&story.NextStory==(i==1?24:28)&&story.Map[i==1?7:6].damage>.2f,"rescue order");
                for(int n=0;n<16;n++)
                {
                    int job=story.NextStory;
                    Assert(story.Stars[job]==0,"no repeated assignment");
                    Assert(Career.Section(job)==(n<8?5:6),"chapter follows chosen rescue route");
                    story.Stars[job]=1;story.Unlocked=Mathf.Max(job+1,story.Unlocked);
                }
                Assert(story.ChoiceDue&&story.Unlocked==40,"reunited branches");
                story.Decide(j);story=Career.Load(story.Save());endings|=1<<story.Ending;
                Assert(!story.ChoiceDue&&story.Ending>0,"final choice persisted");
            }
            Assert(endings==30,"four endings");
            Debug.Log("MeridianChecks passed · 10 regions, cross-region effects, income, migration, both rescue orders and 4 endings.");
        }
    }
}
