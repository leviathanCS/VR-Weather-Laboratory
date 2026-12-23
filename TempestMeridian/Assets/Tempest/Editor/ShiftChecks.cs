using UnityEditor.Build;
using UnityEngine;
using static Tempest.RainTrial;

namespace Tempest.Editor
{
    // Tests use transient careers and the same controls as the headset. Nothing
    // touches the player's save. Fixed seeds make incidents reproducible.
    public static class ShiftChecks
    {
        public static void Run()
        {
            BurstAndWeather();
            SandboxOptions();
            Check(CampaignBonus(0)-CampaignBonus(3)==120,"independent campaign bonus");
            Check(Respond(Shift(31),0)-Respond(Shift(31),3)==90,"shift assistance bonus");

            int seen=0;
            for(int seed=0;seed<64 && seen!=31;seed++)
            {
                var t=Shift(seed);
                int type=t.Incident;
                if((seen&(1<<type))!=0)continue;
                seen|=1<<type;
                Wait(t,10);
                var site=Front.Sites[t.IncidentSite];
                if(type==0)Check(t.Sky.WildThunder>.7f && t.Sky.RainAt(site.x,site.y)>.75f,"natural storm");
                if(type==1)Check(t.Sky.SnowAt(site.x,site.y)>.75f,"natural frost");
                if(type==2)Check(t.Sim.Dryness>.94f,"drought");
                if(type==3)Check(t.Sky.WindAt(site.x,site.y)<.2f,"calm");
                if(type==4)Check(t.Sky.Flood>.8f,"natural flood");
                Act(t,StopBar);
                Wait(t,.2f);
                Check(t.Saved==0 && t.Progress==0,"shutdown is not a rescue");
                Respond(t,0);
            }
            Check(seen==31,"all five incidents reachable");
            LongShift();
            Debug.Log("ShiftChecks passed · 5 incidents, seeded waves, fuse, restart, bonuses, sandbox options and weather timing.");
        }

        static void Check(bool ok,string detail)
        {
            if(!ok)throw new BuildFailedException("ShiftChecks failed · "+detail);
        }

        static void Wait(RainTrial t,float seconds)
        {
            int steps=Mathf.CeilToInt(seconds*10);
            for(int i=0;i<steps;i++)t.Tick(Mathf.Min(.1f,seconds-.1f*i),false,false);
        }

        static void Act(RainTrial t,int id,float amount=1)
        {
            Check(t.Allowed(id),"disabled control "+id+" in wave "+t.Wave);
            if(Button(id))t.Press(id);
            else if(Portable(id))t.Fit(id,true);
            else {t.Change(id,amount);t.Drop(id);}
        }

        static void Mix(RainTrial t,bool rain,bool gale=false,bool electric=false)
        {
            Act(t,Heat,.88f);
            Act(t,Moisture,rain?.75f:.25f);
            Act(t,Mist,rain?.75f:.15f);
            Act(t,Blower,gale?.8f:.1f);
            if(electric)
            {
                if(!t.Coil)Act(t,Jumper);
                Act(t,Charge,.84f);
            }
            if(!t.Uncovered)Act(t,Cover);
            if(!t.Armed)Act(t,Safety);
            Act(t,Release);
            Check(t.Sim.Applied && t.Sim.Transition>0,"release starts a transition");
        }

        static RainTrial Shift(int seed,Career book=null)
        {
            var t=new RainTrial(true,0,book);
            t.StartShift(seed);
            Check(t.Crisis && !t.Sandbox && t.Wave==1 && t.Lives==3 && !t.Over && t.ShiftScore==0,
                "fresh rescue shift");
            return t;
        }

        static int Respond(RainTrial t,int hints)
        {
            int before=t.ShiftScore, saved=t.Saved;
            t.HintLevel=hints;
            Act(t,Wheel,t.IncidentSite*.2f);
            Wait(t,5.4f);
            Mix(t,t.Incident==2,t.Incident==3);
            Wait(t,5.6f);
            Check(t.Saved==saved && t.Progress>0,"formation time excluded from response");
            Wait(t,1.4f);
            Check(t.Saved==saved+1 && t.ShiftScore>before && t.Respite>0 && !t.Sim.Applied,
                "response to "+t.Incident+" in wave "+t.Wave);
            return t.ShiftScore-before;
        }

        static void LongShift()
        {
            var book=new Career{Infinite=true,Protected=true};
            var t=Shift(2701,book);
            Check(t.Incident==Shift(2701).Incident,"repeatable incident seed");
            for(int wave=1;wave<=4;wave++)
            {
                Check(t.Wave==wave && t.Respite==0,"wave progression "+wave);
                if(wave==4)
                {
                    Check(t.Blackout && t.Sim.Fault==Forecast.Defect.Fuse && t.TimeLeft>120,
                        "fourth wave fuse and repair allowance");
                    foreach(int part in new[]{Lamp,Door,Cut,Cartridge,Ignition})
                    {
                        Check(t.Next==part,"repair guidance "+part);
                        Act(t,part);
                    }
                    Check(!t.Down && t.Sim.Fused && !t.Blackout,"restart after fuse replacement");
                }
                int previous=t.Incident;
                Respond(t,0);
                if(wave==1)Check(t.Sim.Energy<t.Sim.ChargeMax-1,"infinite supplies disabled during rescue");
                Wait(t,t.Respite+.3f);
                Check(t.Incident!=previous,"successive hazards must differ");
            }
            Check(book.ShiftBest==4 && book.ShiftRecord==t.ShiftScore,"best shift recorded");
            int record=book.ShiftRecord;
            for(int misses=1;misses<=3;misses++)
            {
                Wait(t,t.TimeLeft+.25f);
                Check(t.Lives==3-misses && t.Saved==4,"missed incident "+misses);
                if(misses<3)Wait(t,t.Respite+.3f);
            }
            Check(t.Failed && t.Over && t.FinalScore==record,"third missed incident ends shift");
            int credits=book.Credits;
            Wait(t,2);
            Check(t.Lives==0 && book.Credits==credits,"terminal state is stable");
            var restart=Shift(82,book);
            Check(restart.Saved==0 && restart.Book.ShiftRecord==record && restart.Book.ShiftBest==4,
                "restart retains career records");
        }

        static int CampaignBonus(int level)
        {
            var t=new RainTrial(false,0,new Career(),1){HintLevel=level};
            Act(t,Wheel,t.GoalSite*.2f);
            Wait(t,5.3f);
            Mix(t,false);
            Wait(t,12);
            Check(t.Won && t.Bonus>=t.SelfBonus,"campaign result");
            return t.FinalScore;
        }

        static void SandboxOptions()
        {
            var t=new RainTrial(true,0,new Career{Infinite=true,Protected=true});
            Mix(t,true,true,true);
            Wait(t,95);
            Check(t.Sandbox && !t.Over && !t.Blackout && t.Sim.Fault==Forecast.Defect.None &&
                t.Sim.Applied && t.Sim.UsedWater>100 && t.Sim.UsedEnergy>100 &&
                t.Sim.Water>t.Sim.Capacity-1 && t.Sim.Energy>t.Sim.ChargeMax-1,
                "protected uninterrupted operation with infinite supplies");
            t.Book.Protected=false;
            Wait(t,17);
            Check(t.Blackout && t.Sim.Fault==Forecast.Defect.Fuse,"faults resume after disabling protection");
        }

        static void BurstAndWeather()
        {
            var t=new RainTrial(true);
            Check(t.Sky.Burst==0,"idle impellers");
            Mix(t,true);
            Wait(t,.7f);
            Check(Mathf.Abs(t.Sky.Burst-.5f)<.01f && t.Sky.Rain==0,"spool-up before rain");
            Wait(t,.7f);
            Check(t.Sky.Burst>.99f,"burst peak");
            Wait(t,1.3f);
            Check(Mathf.Abs(t.Sky.Burst-.5f)<.01f && t.Sky.Rain>.5f,"rain on the falling edge");
            Wait(t,1.5f);
            Check(t.Sky.Burst==0 && t.Sim.Applied,"jet stops before weather");
            Act(t,StopBar);
            t.Book.Wild=true;
            Wait(t,27);
            Vector2 sector=Front.Sites[2];
            Check(t.Sky.WildRain>.7f && t.Sky.RainAt(sector.x,sector.y)>.7f && t.Sky.WetAt(sector.x,sector.y)>.3f,
                "ambient regional weather and ground accumulation");
            Act(t,StopBar);
            Wait(t,.3f);
            Check(t.Sky.WildRain>.7f,"emergency stop leaves natural weather alone");
            t.Book.Wild=false;
            Wait(t,.2f);
            Check(t.Sky.WildRain==0 && t.Sky.WildSnow==0 && t.Sky.WildWind==0,"ambient weather switch");
        }
    }
}
