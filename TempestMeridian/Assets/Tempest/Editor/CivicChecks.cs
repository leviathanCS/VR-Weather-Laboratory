using UnityEditor.Build;
using UnityEngine;
using static Tempest.RainTrial;

namespace Tempest.Editor
{
    public static class CivicChecks
    {
        static void Check(bool state,string text)
        {
            if(!state)throw new BuildFailedException("CivicChecks · "+text);
        }

        static void Wait(RainTrial t,float seconds)
        {
            for(int i=0;i<Mathf.RoundToInt(seconds*20);i++)t.Tick(.05f,false,false);
        }

        static void Aim(RainTrial t,int site)
        {
            t.Change(Wheel,site*.2f);
            t.Drop(Wheel);
        }

        static void Pull(RainTrial t)
        {
            t.Change(Release,1);t.Drop(Release);
            Check(t.Sim.Applied,"release");
        }

        static void SetNeed(District d,int id)
        {
            d.mood=d.energy=d.water=d.nature=d.economy=76;
            switch(id)
            {
                case 0:d.mood=24;break;
                case 1:d.water=24;break;
                case 2:d.energy=24;break;
                case 3:d.economy=24;break;
                case 4:d.nature=24;break;
            }
        }

        static void Serve(int need)
        {
            var book=new Career{Found=(1<<30)-1};
            var t=new RainTrial(true,need,book);
            SetNeed(t.Region,need);
            Check(Civic.Need(t.Region)==need && !Civic.Healthy(t.Region),"weak statistic "+need);
            Check(Civic.Request(need).Length<34,"headline "+need);
            Aim(t,(Civic.Target(need)+1)%6);
            Check(t.Next==-1&&t.LocalNeed==-1&&!t.LocalActive,"no automatic acceptance");
            t.AcceptRequest();
            Check(t.LocalNeed==need&&t.LocalActive&&t.Next==Wheel,"aim first");
            Aim(t,t.LocalTarget);
            t.Change(Heat,.12f);
            t.Change(Blower,need==2?.2f:.9f);
            t.Change(Mist,need==0||need==2?.90f:.1f);
            t.Change(Moisture,need==3?.90f:.1f);
            t.Uncovered=t.Armed=false;
            for(int pass=0;pass<8&&!t.Sim.Applied;pass++)
            {
                int next=t.Next;
                Check(next>=0&&t.Allowed(next),"guidance "+need+" / "+next);
                switch(next)
                {
                    case Heat:t.Change(next,.64f);break;
                    case Blower:t.Change(next,need==2?.8f:.2f);break;
                    case Moisture:t.Change(next,need==3?.3f:need==4?.65f:.7f);break;
                    case Mist:t.Change(next,need==0?.1f:need==2?.2f:need==3?.8f:need==4?.65f:.6f);break;
                    case Cover:case Safety:t.Press(next);break;
                    case Release:Pull(t);break;
                    default:Check(false,"unexpected control "+next);break;
                }
            }
            Check(t.Sim.Applied&&t.Next==-1,"wait for active release");
            Wait(t,3);
            Check(t.LocalProgress>0 && !t.LocalDone && book.Credits==0,"partial "+need);
            Aim(t,(t.LocalTarget+1)%6);
            Wait(t,.1f);
            Check(t.LocalProgress==0&&t.Next==Wheel,"hold must be continuous");
            Aim(t,t.LocalTarget);
            Wait(t,Civic.Duration(need)+1);
            Check(t.LocalDone&&!t.LocalActive&&t.Next==-1&&t.LocalNeed==need,"finished "+need);
            Check(t.LocalAward==Civic.Bonus&&book.Credits==Civic.Bonus&&book.Paid(need,need),"payment");
            Check(Civic.Healthy(t.Region)&&book.Prosperous==1&&book.TechCount==1,"stat relief");
            Wait(t,1);
            Check(book.Credits==Civic.Bonus,"single payout");

            // Same request in a later round can restore a damaged district
            // again, but the career must not pay a second credit bonus.
            SetNeed(t.Region,need);
            t.AcceptRequest();
            Check(t.LocalActive&&t.LocalProgress==0,"explicit follow-up");
            Wait(t,Civic.Duration(need)+1);
            Check(t.LocalDone&&t.LocalAward==0&&book.Credits==Civic.Bonus,"repeat "+need);
        }

        static RainTrial ReleaseRain(int mask)
        {
            var t=new RainTrial(true,0,new Career{Prosperity=mask,Found=(1<<30)-1});
            SetNeed(t.Region,-1);
            t.Region.water=t.Region.energy=10;
            t.Change(Mist,.8f);t.Change(Moisture,.8f);t.Change(Blower,.6f);
            Pull(t);
            return t;
        }

        static void Advice()
        {
            for(int need=0;need<5;need++)
            for(int region=0;region<10;region++)
            for(int hour=0;hour<24;hour+=6)
            {
                var b=new Career{Found=(1<<30)-1,Installed=hour==0?0:255};
                var t=new RainTrial(true,region,b,region*4);
                SetNeed(t.Region,need);
                t.Sky.Hour=hour;
                t.AcceptRequest();
                Aim(t,t.LocalTarget);
                t.Change(Heat,.64f);
                t.Change(Moisture,need==1?.7f:need==4?.65f:.3f);
                t.Change(Mist,need==0?.1f:need==1?.6f:need==2?.2f:need==3?.8f:.65f);
                t.Change(Blower,need==2?.8f:.2f);
                Pull(t);
                Wait(t,12);
                Check(t.LocalDone&&t.LocalAward==Civic.Bonus&&t.Sim.Basin==0,
                    $"advice {need} in city {region} at {hour}");
            }
        }

        static void Technologies()
        {
            var book=new Career();
            for(int i=0;i<10;i++)
            {
                SetNeed(book.Map[i],-1);
                var t=new RainTrial(false,i,book,i*4+1);
                t.AcceptRequest();
                Check(t.LocalNeed<0&&!t.LocalActive,"story unaffected");
                Wait(t,6);
                Check(book.Prosperous==i,"idle cannot earn technology");
                book.Settle(i*4,true,2,0);
                int unlocked=i<2?1:i<5?2:i<9?3:4;
                Check(book.Prosperous==i+1&&book.TechCount==unlocked,"story milestone "+i);
                SetNeed(t.Region,0);
                Check(book.TechCount==unlocked,"permanent milestone");
            }
            Check(book.Credits==0,"no tech credits");
            var idle=new RainTrial(true);
            SetNeed(idle.Region,-1);
            idle.AcceptRequest();
            Check(idle.LocalNeed==-1&&Civic.Need(idle.Region)==-1,"thriving district");
            idle.StartShift(23);
            SetNeed(idle.Region,1);
            idle.AcceptRequest();
            Check(idle.LocalNeed==-1,"shift unaffected");

            var baseTrial=ReleaseRain(0);
            var upgraded=ReleaseRain(1023);
            Wait(baseTrial,10);Wait(upgraded,10);
            Check(upgraded.Region.water>baseTrial.Region.water+3&&upgraded.Region.energy>baseTrial.Region.energy+1,
                "passive capture and turbines");
            Check(upgraded.Region.damage<baseTrial.Region.damage*.56f,"flood protection");
            Check(baseTrial.Sim.Water==upgraded.Sim.Water&&baseTrial.Sim.Energy==upgraded.Sim.Energy,
                "station supplies unaffected");
            baseTrial.Shutdown();upgraded.Shutdown();
            Wait(baseTrial,2);Wait(upgraded,2);
            baseTrial.Region.damage=upgraded.Region.damage=.5f;
            baseTrial.Region.energy=upgraded.Region.energy=40;
            Wait(baseTrial,5);Wait(upgraded,5);
            Check(upgraded.Region.damage<baseTrial.Region.damage-.03f,"repair speed");
        }

        public static void Run()
        {
            for(int i=0;i<5;i++)Serve(i);
            Advice();
            Technologies();
            var old=new Career{AidPaid=null};
            SetNeed(old.Map[1],-1);
            old.Map[1].visits=1;old.Stars[4]=1;
            var migrated=Career.Load(old.Save());
            Check(migrated.Prosperous==1&&migrated.TechCount==1&&!migrated.Paid(1,0),"legacy profile");
            migrated.AidPaid[1]=1<<4;
            SetNeed(migrated.Map[1],4);
            var saved=Career.Load(migrated.Save());
            Check(saved.Paid(1,4)&&!saved.Paid(2,4)&&saved.Prosperous==1,"regional payment and permanent unlock");
            Debug.Log("CivicChecks passed · 5 requests, aim, continuous hold, one-off credits, 4 technologies, save migration.");
        }
    }
}
