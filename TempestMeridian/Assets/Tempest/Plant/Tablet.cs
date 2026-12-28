using UnityEngine;
using UnityEngine.UI;
using static Tempest.RainTrial;

namespace Tempest
{
    public sealed partial class Station
    {
        Image cueBack;
        Text pageHead,copy,footer;
        Hand padHand;
        int page, buildingLayer=-2, chapter, recipe;
        bool reported,manualTwo;
        bool Hints=>!career.HideHints || training>0 || !career.Started || trial.RadarLesson || trial.ShowRepair;
        string WatchText="";
        static int Nav(int area)=>area<4?area:area+10;
        static string Clock(float seconds)=>((int)seconds/60).ToString("00")+":"+((int)seconds%60).ToString("00");

        // One visibility rule serves mouse, fingertip, controller ray and visual keys.
        bool Visible(Key k)
        {
            if(k.menu!=paused)return false;
            if(paused)
            {
                if(ControllerLessonActive)return k.layer==ControllerPage;
                if(k.layer>=0 && k.layer!=page)return false;
                if(k.id==214)return career.HasReceipt;
                if(k.id==213)return Playable(chapter*Career.PerCity);
                if(k.id==36)return Playable(selectedJob);
                if(k.id==125)return InProgress;
                if(k.id==63)return InProgress&&level>0;
                if(k.id==87&&page==CurrentPage)return level==0;
                if(k.id==11)return !PreparingDrill&&!InProgress&&training==0&&!trial.Practising;
                if(k.id==203)return !PreparingDrill&&!InProgress&&training==0&&career.Started&&!trial.RepairLesson;
                if(k.id==204)return !PreparingDrill&&!InProgress&&training==0&&career.Started&&!trial.RadarLesson;
                if(k.id==12)return xr&&(training!=0||trial.Practising);
                if(k.id==109)return PreparingDrill||InProgress||!xr&&(training!=0||trial.Practising);
                if(k.id>=70&&k.id<=79)return !Calibrating;
                if(k.id==122&&k.layer<0)return !ReadingReceipt&&!PreparingDrill&&!RoutePage&&page!=CurrentPage&&page!=ConfirmSwitch&&career.Started&&training==0&&!trial.Practising;
                if(k.id==169)return !ReadingReceipt&&!RoutePage&&page!=CurrentPage&&page!=ConfirmSwitch&&page!=0;
                return true;
            }
            if(k.id==89)return !xr&&training==0&&InProgress&&level>0;
            if(xr)return false;
            if(k.id==12)return training!=0||trial.Practising;
            if(k.id==17&&(PreparingDrill||trial.Practising))return false;
            return !Calibrating||k.id==4;
        }
        bool RoutePage=>page==Home||page==Region;
        void MakeTablet()
        {
            Fill(menu,0,0,1032,696,"091922");
            Fill(menu,0,243,953,2,"416174");
            Fill(menu,0,-240,953,2,"36566C");
            pageHead=Write(menu,0,290,952,73,39,"",White,true);
            copy=Write(menu,0,116,936,186,29,"",White);
            footer=Write(menu,0,-205,950,48,26,"",Gold);
            MakeLauncher();
            buildingLayer=0;
            KeyAt(menu,11,-320,-27,304,70,"Zopakovat úvod",24);
            KeyAt(menu,109,-320,-27,304,70,"Zpět k úkolu",26);
            KeyAt(menu,12,-320,-27,304,70,"Přeskočit výcvik",24);
            KeyAt(menu,87,0,-27,304,70,"Přesun",27);
            KeyAt(menu,30,320,-27,304,70,"Kvalita",25);
            KeyAt(menu,31,-320,-111,304,70,"Nápověda",24);
            KeyAt(menu,32,0,-111,304,70,"Zvuky",25);
            KeyAt(menu,33,320,-111,304,70,"Další strana",24);
            helpInput=Write(menu,0,36,931,34,24,"",Mint);
            KeyAt(menu,22,237,-292,452,78,"Atlas počasí",28);
            buildingLayer=2;
            KeyAt(menu,37,-343,-91,254,90,"<   Zpět",28);
            KeyAt(menu,38,343,-91,254,90,"Další   >",28);
            KeyAt(menu,39,0,-91,397,90,"Přehled jevů",28);
            BuildIndex();
            MakeOptions();
            MakeOverview();
            BuildRoutes();BuildReceipt();
            buildingLayer=-2;
            KeyAt(menu,18,405,292,118,82,"×",54);
            KeyAt(menu,122,-237,-292,452,78,"Mapa misí",28);
            KeyAt(menu,169,237,-292,452,78,"Ovládání",28);
        }

        void ToggleTablet()
        {
            if(paused){OpenPage(-1);return;}
            if(spot==2&&pendingIsland>=0&&!trial.Practising&&!PreparingDrill)
            {
                int island=pendingIsland;
                ClearIsland();
                PreviewCity(island);
                return;
            }
            OpenPage(Home);
        }
        void OpenPage(int id)
        {
            if((id==Home||id==Region) && (training>0||!career.Started||trial.Practising||PreparingDrill))
            {
                if(!paused){Notify(NextInstruction());return;}
                id=-1;
            }
            if(id==Home||id==Region)waitingForMap=false;
            if(ReceiptBusy)hud.position=tabletSeat;
            queuedReceipt=null;animatingTicket=false;
            DropAll(spot==6&&trial.AtRest(SalesSample));
            if(!paused)chapter=level;
            bool moved=!paused||id<0;
            paused=id>=0;page=Mathf.Max(0,id);
            instruments.TabletClearance(xr&&paused);
            if(casing.gameObject.activeSelf!=paused)casing.gameObject.SetActive(paused);
            if(paused)Header("");
            if(!paused){padHand=null;holdPad=false;pendingJob=pendingPlay=-1;}
            if(moved||padHand==null&&!xr)FitGuide();
            if(paused)SyncTablet();
            if(xr&&paused&&moved&&!ReadingReceipt)padHelpUntil=Time.unscaledTime+3.6f;
            changeTime=Time.unscaledTime;
            refresh=0;
        }
        void Command(int id)
        {
            if(id>=214&&id<=218){TicketAction(id);return;}
            if(id==200||id==201){LessonButton(id);return;}
            if(id==213&&page==Region){OpenPlayground(chapter);return;}
            if(id==202){StartControllerLessons(true);return;}
            if(id==203){if(trial.RadarLesson)SkipRadarLesson();else StartRadarLesson();return;}
            if(id==204){if(trial.RepairLesson)FinishRepairLesson(true);else OpenPage(RepairPage);return;}
            if(id>=205&&id<=208&&page==RepairPage){StartRepairLesson(Drills[id-205],false);return;}
            if(id==18||id==62){OpenPage(-1);return;}
            if(id==17&&!paused){ToggleTablet();return;}
            if(id==17||id==122){OpenPage(Home);return;}
            if(id==169){OpenPage(0);return;}
            if(id==109){ResumeTask();return;}
            if(Options(id))return;
            if(id==22){sheet=recipe/10;OpenPage(Index);return;}
            if(id==30){career.Quality=career.Quality==2?-1:career.Quality+1;ApplyQuality();SaveProgress();}
            else if(id==31){career.HideHints=!career.HideHints;SaveProgress();}
            else if(id==32){career.Muted=!career.Muted;sounds.Mute(career.Muted);SaveProgress();}
            else if(id==33)manualTwo=!manualTwo;
            else if(id==36)StartSelected();
            else if(id>=40&&id<=44)SelectJob(chapter*Career.PerCity+id-40);
            else if(id==37||id==38)recipe=(recipe+(id==37?29:1))%30;
            else if(id==39){sheet=recipe/10;OpenPage(Index);}
            else if(id>=150&&id<160){recipe=sheet*10+id-150;OpenPage(2);}
            else if(id>=160&&id<=162)sheet=id-160;
            else if(id==123){pendingJob=-1;OpenPage(-1);}
            else if(id==124&&page==ConfirmSwitch&&pendingPlay>=0)OpenPlayground(pendingPlay);
            else if(id==124&&page==ConfirmSwitch&&pendingJob==selectedJob)
            {
                pendingJob=-1;
                Launch(selectedJob);
            }
            else if(id==125&&InProgress){chapter=level;SelectJob(trial.Job);}
            else if(id==126)PreviewCity(level);
            else if(id>=130&&id<140)PreviewCity(id-130);
            refresh=0;
        }
        void ChangeLabel(int id,string value)
        {
            foreach(var k in keys)if(k.id==id&&(k.layer<0||k.layer==page)){k.text.text=value;return;}
        }
        void UpdateTablet()
        {
            helpInput.enabled=page==0;
            pageHead.enabled=!RoutePage&&!ReadingReceipt;
            pageHead.resizeTextMaxSize=39;
            copy.enabled=page==0||page==2||page==ConfirmSwitch;
            copy.rectTransform.anchoredPosition=new Vector2(0,page==0?141:95);
            copy.rectTransform.sizeDelta=new Vector2(938,page==0?149:221);
            copy.alignment=TextAnchor.MiddleCenter;
            footer.enabled=page==RepairPage||page==2||page==7||page==Index||page==6;
            ShowIllustrations();ShowRoutes();ShowOverview();ShowControllerLessons();DrawReceipt();
            if(ExtraPages())return;
            switch(page)
            {
                case 0:
                    Header(manualTwo?"Servis stanice":"Ovládání a nastavení");
                    copy.text=manualTwo?
                        (xr?ApproachKey+"   S dílem k zásuvce nebo k pokladně. Pusť ho až u cíle.\n":"V obchodě pusť díl a nákup potvrď na pokladně.\n")+
                        "Díl můžeš odložit na desku. Vodu doplníš pumpou.\nPři výpadku rozsviť, otevři kryt a odpoj proud.\nVlož označený díl a otoč klíčkem.":
                        xr?Controls():"Levým táhni, pravým se rozhlížej.\nW A S D   Chůze      1 až 7   Přesun      R   Vycentrovat\nNa radaru klikni na cíl. Kolem otáčej po obvodu.\nT   Mise     M   Přesun     F   Rada     H   Manuál     Esc   Zpět";
                    ChangeLabel(204,trial.RepairLesson?"Přeskočit opravu":"Trénink oprav");
                    ChangeLabel(203,trial.RadarLesson?"Přeskočit radar":"Trénink radaru");
                    ChangeLabel(30,"Kvalita   /   "+(career.Quality<0?"Auto":career.Quality==0?"Quest 2":career.Quality==1?"Quest 3":"Mac"));
                    ChangeLabel(31,"Značky   /   "+(career.HideHints?"Vyp.":"Zap."));
                    ChangeLabel(32,"Zvuk   /   "+(career.Muted?"Vyp.":"Zap."));
                    ChangeLabel(33,manualTwo?"Ovládání":"Servis");
                    break;
                case Index:UpdateIndex();break;
                case 2:
                    bool found=Forecast.Has(career.Found,recipe);
                    Header(Forecast.Events[recipe]+"    •    "+(found?"Objeveno":"Neobjeveno"));
                    copy.rectTransform.anchoredPosition=new Vector2(247,94);
                    copy.rectTransform.sizeDelta=new Vector2(435,217);
                    copy.alignment=TextAnchor.MiddleLeft;
                    copy.text=found?Forecast.Recipes[recipe]:Forecast.Clues[recipe];
                    footer.text=(recipe+1)+" / 30";break;
                case ConfirmSwitch:
                    Header(pendingPlay>=0?"Přejít do volné hry?":"Změnit misi?");
                    ChangeLabel(124,pendingPlay>=0?"Volná hra":"Spustit novou");
                    copy.text="Aktuální pokus skončí. Splněné mise ti zůstanou.\n\n"+(pendingPlay>=0?Forecast.Cities[pendingPlay]+"   /   Bez časového limitu":Forecast.Orders[pendingJob].Name);
                    break;
            }
        }
    }
}
