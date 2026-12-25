using UnityEngine;
using UnityEngine.UI;
using static Tempest.RainTrial;

namespace Tempest
{
    public sealed partial class Station
    {
        const int CityInfo=11, ConfirmSwitch=16;
        Text briefTag,briefTitle,briefGoal,briefStep;
        const int CityChoice=19;
        int pendingJob,returnPage;
        RectTransform cityPreview;
        RawImage cityPicture;
        Text cityScore,cityNote,storyHint;
        Image scoreBar;
        readonly Texture2D[] postcards=new Texture2D[Forecast.Cities.Length];
        RawImage taskView;
        bool startLocal;
        bool OfferLocal=>!experiment&&trial.Sandbox&&!LocalRunning&&NeedFor(level)>=0&&!trial.Sim.Applied&&trial.Next<0;
        bool SecondButton=>trial.Over||trial.Sandbox||InProgress&&!trial.First&&trial.Respite<=0;
        // A mission keeps its own number even when the rescue decision changes the route.
        static string Number(int n)=>(n+1).ToString("00");
        bool Playing(int n)=>!trial.Free&&!trial.Over&&trial.Job==n;
        bool NextInStory(int n)=>career.Ending==0&&!career.ChoiceDue&&career.NextStory==n;
        bool Playable(int n)=>Playing(n)||NextInStory(n)||career.Stars[n]>0;
        bool ShowRoute=>career.ChoiceDue||career.Ending==0&&chapter!=StoryCity;
        bool InProgress=>!trial.Over&&!trial.Sandbox;
        int StoryCity=>career.NextStory/4;
        int CompletedIn(int city)
        {
            int done=0;
            for(int i=city*4;i<city*4+4;i++)if(career.Stars[i]>0)done++;
            return done;
        }
        void BuildBrief()
        {
            Fill(launcher,0,90,956,264,"122D3C");
            Fill(launcher,-473,90,7,246,Gold);
            taskView=Block(launcher,-271,90,365,211).gameObject.AddComponent<RawImage>();
            taskView.raycastTarget=false;
            briefTag=Write(launcher,197,173,513,44,26,"",Gold,true);
            briefTitle=Write(launcher,197,101,513,99,44,"",White,true);
            briefGoal=Write(launcher,197,18,513,69,32,"",Aqua,true);
            briefStep=Write(launcher,0,-88,940,73,34,"",White);
            KeyAt(menu,122,174,292,236,78,"Vybrat město",27);
            KeyAt(menu,36,0,-177,952,96,"Pokračovat",36);
            KeyAt(menu,63,321,-177,315,96,"Rada",29);
            KeyAt(menu,25,321,-177,315,96,"Výsledek",29);
            KeyAt(menu,141,321,-177,315,96,"Volná hra",28);
        }
        void SizeAction()
        {
            bool split=SecondButton;
            foreach(var k in keys)if(k.id==36)
            {
                float w=split?620:952;
                k.area=new Rect(-476,-225,w,96);
                k.bg.rectTransform.sizeDelta=new Vector2(w,96);
                k.text.rectTransform.sizeDelta=new Vector2(w-20,92);
                k.text.rectTransform.anchoredPosition=k.bg.rectTransform.anchoredPosition=k.area.center;
                break;
            }
        }
        static readonly string[] Destinations={"Do vodárny","Do laboratoře","K výpusti","Do města","K rozvaděči","K radaru","Do dílny"};
        int NextBay()
        {
            if(Calibrating)return -1;
            if(training==3)return 0;
            int id=trial.Next;
            if(id>=0)return Zone[id];
            if(trial.Guided&&trial.Task.Visit&&Forecast.Has(trial.Sim.ActiveMask,trial.Task.Effect))return 3;
            return -1;
        }
        string NextInstruction()
        {
            if(training==1)return "Podívej se na žluté světlo OK";
            if(training==2)return "Stiskni žluté tlačítko OK";
            if(training==3)return "Přejdi do vodárny";
            var t=trial;int id=t.Next;
            if(LocalRunning&&id<0)return "Udrž počasí   "+Mathf.RoundToInt(t.LocalProgress*100)+" %";
            if(LocalRunning&&id==Wheel)return "Na radaru vyber „"+t.Site(t.LocalTarget)+"“";
            if(id==Wheel)return "Na radaru vyber „"+t.Site(t.GoalSite)+"“";
            if(id==Pad)return "Objednej modul "+Career.Modules[t.Needed];
            if(id>=0)
            {
                if(!GuideSteps&&(id>=Heat&&id<=Blower||id==Charge))return "Namíchej počasí pro dané místo";
                return Hint(id,true);
            }
            if(t.Crisis)return t.Respite>0?"Připrav se na další zásah":"Udrž počasí po dobu 5 s";
            if(t.Sandbox)return spot==3?"Pozoruj změny v ulicích":"Zkus novou kombinaci počasí";
            if(t.Task.Visit&&spot!=3&&NextBay()==3)return "Sleduj počasí přímo z ulic";
            if(t.First)return Hint(id);
            if(t.Task.Effect==Forecast.Bow&&t.Sim.Sunbow<=0)return "Po dešti vytvoř slunce";
            if(t.Task.Effect==Forecast.Flood&&t.HoldTime==0)return "Počkej na vzestup hladiny";
            return "Udrž počasí   "+Mathf.FloorToInt(t.HoldTime)+" / "+t.Task.Seconds+" s";
        }
        void ShowBrief()
        {
            taskView.texture=regions[level];
            var t=trial;bool waiting=t.Sandbox||t.Over;
            int n=waiting?career.NextStory:t.Job;
            string city=Forecast.Cities[level];
            string tag="MISE "+Number(n)+"    /    "+city.ToUpperInvariant();
            string title=t.Task.Name;
            string goal=t.Site(t.GoalSite)+"   •   "+Forecast.Events[t.Task.Effect]+
                (t.First?", pak STOP":"   •   "+t.Task.Seconds+" s"+(t.Task.Visit?" v ulicích":""));
            string step,button;
            if(t.Over)
            {
                tag=city.ToUpperInvariant()+"    /    "+t.FinalScore+" BODŮ";
                title=t.Crisis?"Směna skončila":t.Won?"Mise splněna":"Pokus skončil";
                goal=t.Crisis?t.Saved+" zásahů":t.Task.Name;
                step=t.Crisis?"Začni novou směnu":!t.Won?"Zopakuj misi":career.ChoiceDue?"Rozhodni o osudu sítě":
                    career.Ending!=0&&t.Job==39?"Přečti si závěr příběhu":Forecast.Cities[StoryCity]+"   /   "+Forecast.Orders[n].Name;
                button=t.Crisis?"Nová směna":!t.Won?"Zkusit znovu":career.ChoiceDue?"Rozhodnout":career.Ending!=0&&t.Job==39?"Epilog":"Další mise";
            }
            else
            {
                if(training>0)
                {
                    tag="VÝCVIK    /    "+city.ToUpperInvariant();
                    title=Calibrating?"Ovládání stanice":"Naplň nádrž";
                    goal=Calibrating?"Věž":"Vodárna";
                }
                else if(t.Sandbox)
                {
                    tag="VOLNÁ HRA    /    "+SeasonNames[Mathf.RoundToInt(t.Sky.Season)%4]+"    /    "+Clock(t.Sky.Hour*60);
                    title=city;goal=Forecast.Dominant(t.Sim.ActiveMask);
                }
                else if(t.Crisis)
                {
                    tag="SMĚNA "+t.Wave+"    /    "+city.ToUpperInvariant();
                    title=t.Respite>0?"Přestávka":RainTrial.Threats[t.Incident];
                    goal=t.Respite>0?"Doplň zásoby":t.Site(t.GoalSite)+"   •   "+Clock(t.TimeLeft);
                }
                step=NextInstruction();
                int bay=NextBay();
                button=t.Next==Pad?"Do továrny":bay>=0&&bay!=spot?Destinations[bay]:"Pokračovat";
            }
            if(t.Sandbox)
            {
                int need=NeedFor(level);
                tag=city.ToUpperInvariant()+"    /    "+(LocalRunning?"PŘÁNÍ MĚSTA":"VOLNÁ HRA");
                if(LocalRunning||OfferLocal)
                {
                    title=Civic.Request(need);
                    goal=t.Site(Civic.Target(need))+"   •   "+Civic.Goal(need);
                    if(OfferLocal)
                    {
                        button="Pomoci městu";
                        step=Stats[need]+"   "+Mathf.RoundToInt(DispatchRecord.Read(t.Region,need))+" %"+
                            (career.Paid(level,need)?"":"    •    +"+Civic.Bonus+" kr.");
                    }
                }
                else if(settledFront)
                {
                    title="Přání splněno";goal=Strongest(resultCard?.change??new int[5]);
                    if(t.Next<0){step="Stáhni červenou páku STOP";button=spot==2?"Zpět ke hře":"K výpusti";}
                }
                else if(!t.Sim.Applied&&need<0)goal="Město prosperuje";
            }
            briefTag.text=tag;briefTitle.text=title;briefGoal.text=goal;briefStep.text=step;
            ChangeLabel(36,button);
            ChangeLabel(63,t.HintLevel==3?"Ukázat postup":"Rada   "+t.HintLevel+" / 3");
            ChangeLabel(141,LocalRunning?"Zrušit přání":OfferLocal?"Jen experimentovat":"Příběhové mise");
        }
        void HelpCity(int selected=-1)
        {
            if(!trial.Sandbox||level!=chapter)SwitchRegion(chapter);
            if(!LocalRunning){trial.AcceptRequest(selected);wasComplete=false;}
            experiment=false;capturedRegion=-1;
            startLocal=false;boardDue=refresh=0;
            ResumeTask();
        }
        void ResumeTask()
        {
            if(trial.Over)
            {
                if(trial.Won)ContinueStory();else Command(60);
                return;
            }
            if(trial.Next==Pad){shop=trial.Needed;OpenPage(3);return;}
            int bay=NextBay();
            if(settledFront&&bay<0)bay=2;
            OpenPage(-1);
            if(bay>=0&&bay!=spot)Travel(bay);
        }
        void SelectJob(int n)
        {
            if(Playing(n)){ResumeTask();return;}
            if(career.ChoiceDue&&n>=24&&career.Stars[n]==0){OpenPage(Decision);return;}
            if(!Playable(n)){sounds.Play("error");return;}
            StartMode(n);
        }
        // Opening a menu from the globe resets chapter to the current district.
        // Set the chosen district afterwards, without touching the ongoing simulation.
        void PreviewCity(int index)
        {
            OpenPage(CityChoice);
            chapter=index;
        }
        void BuildCityChoice()
        {
            buildingLayer=CityChoice;
            KeyAt(menu,122,-52,292,152,78,"Mapa",29);
            KeyAt(menu,34,98,292,112,78,"<",38);
            KeyAt(menu,35,229,292,112,78,">",38);
            cityPreview=Block(menu,0,0,960,470);
            Fill(cityPreview,0,91,952,260,"132E3C");
            cityPicture=Block(cityPreview,-274,91,380,236).gameObject.AddComponent<RawImage>();
            cityPicture.raycastTarget=false;
            cityScore=Write(cityPreview,193,166,478,54,37,"",White,true);
            Fill(cityPreview,191,120,474,13,"36566C");
            scoreBar=Fill(cityPreview,-46,120,474,13,Mint);
            scoreBar.rectTransform.pivot=new Vector2(0,.5f);
            cityNote=Write(cityPreview,193,46,478,111,33,"",Aqua,true);
            KeyAt(menu,126,-243,-110,466,114,"Příběhové mise",39);
            KeyAt(menu,120,243,-110,466,114,"Spravovat město",39);
            storyHint=Write(cityPreview,-243,-198,459,52,27,"",Gold);
            Write(cityPreview,243,-198,459,52,27,"Volná hra bez časomíry",Mint);
        }
        void ShowCityChoice()
        {
            cityPreview.gameObject.SetActive(page==CityChoice);
            if(page!=CityChoice)return;
            Header(Forecast.Cities[chapter],340);
            if(!postcards[chapter])postcards[chapter]=Resources.Load<Texture2D>("Cities/Town"+chapter);
            cityPicture.texture=postcards[chapter];
            int value=career.Map[chapter].Health;
            cityScore.text="Stav města   "+value+" %";
            scoreBar.rectTransform.sizeDelta=new Vector2(4.74f*value,13);
            scoreBar.color=Hue(value>=70?Mint:value>=40?Gold:"FF997A");
            cityNote.text=Civic.Request(NeedFor(chapter));
            int done=CompletedIn(chapter);
            storyHint.text=ChoiceIsland(chapter)?"Čeká tě rozhodnutí":
                done==0&&!Playable(chapter*4)?"Zatím zamčeno":
                "Splněno   "+done+" / 4";
        }
        void ManageCity()
        {
            // A district reload recenters the rig. Restore a physically held tablet
            // in the new tracking space so the screen stays in the player's hand.
            var hand=padHand;
            bool held=holdPad;
            if(!trial.Sandbox||level!=chapter)SwitchRegion(chapter);
            OpenPage(CityInfo);
            if(hand!=null&&hand.Active)
            {
                padHand=hand;holdPad=held;
                if(hand.Device!=null)hand.Palm=rig.TransformPoint(hand.Device.devicePosition.ReadValue());
                FollowPad(hand);
            }
        }
        void StartMode(int n,bool request=false)
        {
            // Managing the active sandbox leaves the levers, weather and any wish intact.
            bool same=trial.Sandbox&&chapter==level&&n<0;
            if(!same&&(InProgress||LocalRunning))
            {
                returnPage=page;
                startLocal=request;
                pendingJob=n;
                OpenPage(ConfirmSwitch);
                return;
            }
            if(request)HelpCity(metricFocus);
            else if(n<0)ManageCity();
            else Enter(n);
        }
        void BuildMissionList()
        {
            BuildCityChoice();
            buildingLayer=Region;
            KeyAt(menu,34,98,292,112,78,"<",38);
            KeyAt(menu,35,229,292,112,78,">",38);
            for(int i=0;i<4;i++)KeyAt(menu,40+i,(i%2-.5f)*486,i<2?158:18,471,125,"",30);
            KeyAt(menu,122,-360,-115,234,86,"Mapa regionů",26);
            KeyAt(menu,121,-120,-115,223,86,"O městě",27);
            KeyAt(menu,65,120,-115,223,86,"Úspěchy",27);
            KeyAt(menu,120,360,-115,234,86,"Spravovat město",26);
            KeyAt(menu,125,0,-203,735,65,"",26);
            buildingLayer=CityInfo;
            BuildMetrics();
            buildingLayer=ConfirmSwitch;
            KeyAt(menu,123,-235,-103,443,101,"Zůstat v misi",29);
            KeyAt(menu,124,235,-103,443,101,"Ukončit a přejít",28);
        }
        void ShowMissions()
        {
            Header(Forecast.Cities[chapter]+"    •    "+CompletedIn(chapter)+" / 4",500);
            for(int i=0;i<4;i++)
            {
                int n=chapter*4+i;
                string status=Playing(n)?"Pokračovat":NextInStory(n)?"Spustit misi":
                    career.Stars[n]>0?"Zopakovat    •    "+career.Stars[n]+"/3": "Zamčeno";
                ChangeLabel(40+i,Number(n)+"   "+Forecast.Orders[n].Name+"\n<size=24>"+status+"</size>");
            }
            if(ShowRoute)
                ChangeLabel(125,career.ChoiceDue?"Otevřít rozhodnutí":"K misi "+Number(career.NextStory)+"    /    "+Forecast.Cities[StoryCity]+"   >");
            else footer.text=career.Ending>0?"Příběh dokončen":"Splněním mise odemkneš další.";
        }
        bool MissionStyle(Key k,bool hover)
        {
            if(!paused)return false;
            if(page==CityChoice&&(k.id==126||k.id==120)||page==Region&&k.id==120)
            {
                k.bg.color=Hue(hover?White:k.id==126?Gold:Mint);
                k.text.color=Hue(Ink);return true;
            }
            if(page==Region&&k.id==125)
            {
                k.bg.color=Hue(hover?White:Gold);
                k.text.color=Hue(Ink);return true;
            }
            if(page==4&&k.id>=130&&k.id<=139)
            {
                int city=k.id-130;
                bool route=city==StoryCity&&career.Ending==0&&!career.ChoiceDue;
                bool marked=route||ChoiceIsland(city);
                k.text.text=Forecast.Cities[city]+"\n<size=21>"+career.Map[city].Health+" %</size>";
                k.bg.color=Hue(hover?White:marked?Gold:level==city?Mint:"22465B");
                k.text.color=Hue(hover||marked||level==city?Ink:White);
                return true;
            }
            if(page!=Region||k.id<40||k.id>43)return false;
            int n=chapter*4+k.id-40;
            bool available=Playable(n),next=NextInStory(n);
            k.bg.color=Hue(!available?hover?"233B4A":"172A37":hover?White:next?Gold:Playing(n)?Aqua:"153F3D");
            k.text.color=Hue(!available?"A3B5C4":hover||next||Playing(n)?Ink:Mint);
            return true;
        }
    }
}
