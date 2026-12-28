using UnityEngine;
using UnityEngine.UI;
using static Tempest.RainTrial;

namespace Tempest
{
    public sealed partial class Station
    {
        const int Home=4, CurrentPage=10, Region=12, Index=15, ConfirmSwitch=19;
        int selectedJob, pendingJob=-1, pendingPlay=-1;
        void OpenPlayground(int city)
        {
            if(city<0||city>=Forecast.Cities.Length||!Playable(city*Career.PerCity)||training!=0||trial.Practising||PreparingDrill)return;
            if(trial.Playground&&level==city){OpenPage(-1);return;}
            if(InProgress&&page!=ConfirmSwitch)
            {
                pendingPlay=city;pendingJob=-1;
                OpenPage(ConfirmSwitch);
                return;
            }
            bool newCity=level!=city;
            pendingPlay=pendingJob=-1;
            Begin(true,city,playground:true);
            if(newCity)OpenShutters();
            if(xr){transition=.15f;shutter.enabled=true;shutter.color=Color.black;}
        }
        bool InProgress=>trial.Guided;
        int StoryCity=>career.Frontier;
        int CompletedIn(int city)=>career.Completed(city);
        bool Playing(int job)=>InProgress && job==trial.Job;
        bool Playable(int job)=>career.CanPlay(job);
        int RewardFor(int job)=>career.Stars[job]==0?Forecast.Orders[job].Reward:Forecast.Orders[job].ReplayReward;
        string ResultLine()
        {
            if(!trial.Won)return (trial.Job==0&&trial.Damage>=75?"Pole zaplavené":"Čas vypršel")+"   •   "+TabletKey+"   /   Mise";
            return trial.Stars+" / 3 hvězd    +"+trial.Earned+" kr.    •    "+CompletionNote();
        }
        string CompletionNote()
        {
            if(CompletedIn(level)<Career.PerCity)return CompletedIn(level)+" / 5";
            return level<9?"Otevřeno   "+Forecast.Cities[level+1]:"50 / 50";
        }
        void PreviewCity(int index)
        {
            if(index<0||index>=Forecast.Cities.Length)return;
            OpenPage(Region);
            if(!paused||page!=Region)return;
            chapter=index;
            int first=index*Career.PerCity;
            selectedJob=first;
            if(InProgress&&level==index)selectedJob=trial.Job;
            else for(int i=first;i<first+Career.PerCity;i++)
                if(career.Stars[i]==0){selectedJob=i;break;}
        }
        void SelectJob(int job)
        {
            if(job<0||job>=Career.MissionCount)return;
            selectedJob=job;
            chapter=job/Career.PerCity;
            if(page!=Region)OpenPage(Playing(job)?CurrentPage:Region);
            else refresh=0;
        }
        void StartSelected()
        {
            if(!Playable(selectedJob))return;
            if(Playing(selectedJob)){OpenPage(-1);return;}
            if(InProgress)
            {
                pendingPlay=-1;pendingJob=selectedJob;
                OpenPage(ConfirmSwitch);
                return;
            }
            Launch(selectedJob);
        }
        // Visiting the real counter must never start a mission or discard one.
        void VisitShop()
        {
            if(Calibrating||training==3){Notify("Dokonči úvod");return;}
            OpenPage(-1);
            EnterIdle();
            Travel(6);
        }
        int NextBay()
        {
            if(Calibrating)return -1;
            if(training==3)return 0;
            int id=trial.Next;
            if(id>=0)return Zone[id];
            return -1;
        }
        string NextInstruction()
        {
            if(training==1)return "Podívej se na žluté světlo OK";
            if(training==2)return "Stiskni žluté tlačítko OK";
            if(training==3)return "Přejdi do vodárny";
            if(!GuideSteps&&InProgress)return trial.Objective;
            return Hint(trial.Next,true);
        }
        void ResumeTask()
        {
            if(trial.Next==Market){VisitShop();return;}
            int bay=NextBay();
            OpenPage(-1);
            if(bay>=0&&bay!=spot)Travel(bay);
        }

        RectTransform activeOverview;
        Text activeTag,activeGoal,activeTip;
        Image activeProgress;
        void MakeOverview()
        {
            buildingLayer=CurrentPage;
            activeOverview=Block(menu,0,0,960,460);
            activeTag=Write(activeOverview,0,183,940,63,34,"",Aqua);
            activeGoal=Write(activeOverview,0,92,928,105,46,"");
            Fill(activeOverview,0,16,885,13,"294459");
            activeProgress=Fill(activeOverview,-442,16,885,13,Mint);
            activeProgress.rectTransform.pivot=new Vector2(0,.5f);
            activeTip=Write(activeOverview,0,-58,926,102,34,"",Gold);
            KeyAt(menu,62,-231,-172,448,100,"Pokračovat",34);
            KeyAt(menu,63,231,-172,448,100,"Nápověda",31);
            KeyAt(menu,87,231,-172,448,100,"Přesun po stanici",30);
            KeyAt(menu,126,-239,-292,454,76,"Mise v tomto městě",28);
            KeyAt(menu,122,239,-292,454,76,"Mapa misí",28);
            buildingLayer=ConfirmSwitch;
            KeyAt(menu,123,-234,-72,447,108,"Zůstat v misi",32);
            KeyAt(menu,124,234,-72,447,108,"Spustit novou",32);
        }
        void ShowOverview()
        {
            activeOverview.gameObject.SetActive(page==CurrentPage);
            if(page!=CurrentPage)return;
            var t=trial;
            Header(t.Task.Name);
            activeTag.text=Forecast.Cities[level]+"    /    "+t.Site(t.GoalSite)+(t.Timed?"    •    "+Clock(Mathf.Ceil(t.Remaining)):"");
            activeGoal.text=t.Objective;
            activeProgress.rectTransform.sizeDelta=new Vector2(Mathf.Max(1,885*t.Progress),13);
            activeTip.text=t.NeedsTrim?t.TrimMessage:level>0&&t.Assisted&&Hints?t.Task.Hint:
                GuideSteps?NextInstruction():t.Task.Message;
            ChangeLabel(63,t.HintLevel>0&&Hints?"Vypnout nápovědu":"Zapnout nápovědu");
        }
    }
}
