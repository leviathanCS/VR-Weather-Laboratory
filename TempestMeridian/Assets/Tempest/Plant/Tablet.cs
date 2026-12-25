using UnityEngine;
using UnityEngine.UI;
using static Tempest.RainTrial;

namespace Tempest
{
    public sealed partial class Station
    {
        Image cueBack;
        Text pageHead,copy,footer,brandName,brandSubtitle,brandLocation;
        RectTransform brand;
        Hand padHand;
        int page, buildingLayer=-2, chapter, recipe, shop, log;
        bool reported,manualTwo;
        bool Hints=>!career.HideHints || training>0;
        string WatchText="";
        static int Nav(int area)=>area<4?area:area+10;
        static string Clock(float seconds)=>((int)seconds/60).ToString("00")+":"+((int)seconds%60).ToString("00");
        const int Home=10, Region=12, Journal=13, Decision=14, Index=15;
        static readonly string[] SeasonNames={"Jaro","Léto","Podzim","Zima"};
        int Latest=>Career.Section(career.NextStory,career.Started);
        bool Mail=>News||career.ChoiceDue||trial.Over;
        bool Visible(Key k)
        {
            if(k.menu!=paused)return false;
            if(paused)
            {
                if(k.layer>=0 && k.layer!=page)return false;
                if(k.id==62)return trial.Won;
                if(k.id==63)return InProgress&&!trial.First&&trial.Respite<=0;
                if(k.id==55||k.id==56)return trial.Sandbox;
                
                if(k.id==25)return trial.Over;
                if(k.id==125)return ShowRoute;
                if(k.id==141)return trial.Sandbox;
                if(k.id==115)return storyMode?log>0:eventPage>0;
                if(k.id==116)return training==0&&(storyMode?log<Latest:eventPage<Entries-1);
                if(k.id==171||k.id==172)return training==0;
                if(k.id==180)return SelectedNeed>=0;
                if(k.id==109)return SelectedNeed<0;
                if(k.id==111||k.id==112)return career.ChoiceDue;
                if(k.id==113||k.id==142)return !career.ChoiceDue;
                if(k.id==66)return !trial.Over;
                if(k.id==114)return trial.Over;
                
                if(k.id>=70&&k.id<=79)return !Calibrating;
                return true;
            }
            if(k.id==89)return !xr&&training==0&&!trial.Sandbox&&!trial.First&&!trial.Over;
            if(xr&&k.id!=12)return false;
            if(k.id==12)return training!=0;
            return !Calibrating||k.id==4;
        }
        void MakeTablet()
        {
            Fill(menu,0,0,1032,696,"091922");
            Fill(menu,0,243,953,2,"36566C");
            Fill(menu,0,-240,953,2,"36566C");
            pageHead=Write(menu,0,290,952,73,39,"",White,true);
            brand=Block(menu,0,290,952,98);
            brandName=Write(brand,-210,17,532,53,44,GameTitle.Name,White,true);
            brandSubtitle=Write(brand,-210,-24,532,34,26,GameTitle.Subtitle,Aqua,true);
            brandLocation=Write(brand,271,-24,410,34,25,"",White);
            brandLocation.alignment=TextAnchor.MiddleRight;
            copy=Write(menu,0,116,936,186,29,"",White);
            footer=Write(menu,0,-205,950,48,23,"",Gold);
            buildingLayer=Home;
            MakeLauncher();
            buildingLayer=0;
            KeyAt(menu,11,-320,-27,304,70,"Zopakovat úvod",24);
            KeyAt(menu,6,0,-27,304,70,"První mise",25);
            KeyAt(menu,30,320,-27,304,70,"Kvalita",25);
            KeyAt(menu,31,-320,-111,304,70,"Nápověda",24);
            KeyAt(menu,32,0,-111,304,70,"Zvuky",25);
            KeyAt(menu,33,320,-111,304,70,"Další strana",24);
            helpInput=Write(menu,0,32,931,31,21,"",Mint);
            buildingLayer=2;
            KeyAt(menu,37,-343,-91,254,90,"<   Zpět",28);
            KeyAt(menu,38,343,-91,254,90,"Další   >",28);
            KeyAt(menu,39,0,-91,397,90,"Přehled jevů",28);
            BuildIndex();
            buildingLayer=3;
            KeyAt(menu,44,-363,-22,215,84,"<   Modul",26);
            KeyAt(menu,45,363,-22,215,84,"Modul   >",26);
            KeyAt(menu,46,0,-22,481,84,"Objednat",28);
            KeyAt(menu,47,0,-122,481,80,"K výtahu",28);
            buildingLayer=4;
            BuildMap();
            KeyAt(menu,64,0,-190,399,72,"Krizová směna",25);
            KeyAt(menu,55,-345,-190,250,72,"+ 6 hodin",25);
            KeyAt(menu,56,345,-190,250,72,"Další období",25);
            BuildMissionList();
            buildingLayer=5;
            KeyAt(menu,60,-320,-79,299,92,"Znovu",29);
            KeyAt(menu,61,0,-79,298,92,"Vylepšení",27);
            KeyAt(menu,62,320,-79,299,92,"Další mise",27);
            KeyAt(menu,114,0,-183,410,80,"Přehled misí",26);
            BuildJournal();
            buildingLayer=Decision;
            KeyAt(menu,111,-232,-102,435,99,"",28);
            KeyAt(menu,112,232,-102,435,99,"",28);
            KeyAt(menu,113,-235,-102,444,99,"Zpět k misím",28);
            KeyAt(menu,142,235,-102,444,99,"Emin deník",28);
            MakeOptions();
            buildingLayer=-2;
        }
        void OpenPage(int id)
        {
            DropAll();
            if(!paused){chapter=level;shop=trial.Needed>=0?trial.Needed:career.Order>=0?career.Order:0;}
            bool moved=!paused||id<0;
            paused=id>=0;page=Mathf.Max(0,id);
            if(!paused){padHand=null;holdPad=false;}
            if(moved||padHand==null&& !xr)FitGuide();
            if(id==Journal)OpenBook(Entries==0&&career.ReadLog<=Latest);
            if(id==CityInfo)metricFocus=Mathf.Max(0,NeedFor(chapter));
            if(id==Home)SizeAction();
            if(id==Home&&!trial.Free&&career.Seen!=trial.Job+1){career.Seen=trial.Job+1;SaveProgress();}
            changeTime=Time.unscaledTime;
            refresh=0;
        }
        void ContinueStory()
        {
            if(career.ChoiceDue||career.Ending!=0&&career.Unlocked==40&&trial.Won&&trial.Job==39)
                OpenPage(Decision);
            else Enter(career.NextStory);
        }
        void Enter(int job)
        {
            Story(job);
            if(job>0||career.Started)OpenPage(Home);
        }
        void Command(int id)
        {
            if(Options(id))return;
            if(id==17||id==18){OpenPage(Home);return;}
            if(id==21){chapter=trial.Guided?level:StoryCity;OpenPage(Region);return;}
            if(id==169){OpenPage(ToolsPage);return;}
            if(id==170){chapter=level;OpenPage(CityInfo);return;}
            if(id==171||id==172){OpenBook(id==172);return;}
            if(id>=190&&id<=194){metricFocus=id-190;refresh=0;return;}
            if(id==180){StartMode(-1,true);return;}
            if(id==182){if(page!=CityInfo)chapter=level;OpenPage(Technology);return;}
            if(id==183){OpenPage(CityInfo);return;}
            if(id>=20&&id<26){OpenPage(id-20);return;}
            if(id==6)Story(0);
            else if(id==30){career.Quality=career.Quality==2?-1:career.Quality+1;ApplyQuality();SaveProgress();}
            else if(id==31){career.HideHints=!career.HideHints;SaveProgress();}
            else if(id==32){career.Muted=!career.Muted;sounds.Mute(career.Muted);SaveProgress();}
            else if(id==33)manualTwo=!manualTwo;
            else if(id==34||id==35)PreviewCity((chapter+(id==35?1:9))%10);
            else if(id==36){if(OfferLocal){chapter=level;HelpCity();}else ResumeTask();}
            else if(id>=40&&id<=43)SelectJob(chapter*4+id-40);
            else if(id==37||id==38)recipe=(recipe+(id==37?29:1))%30;
            else if(id==39){sheet=recipe/10;OpenPage(Index);}
            else if(id>=150&&id<160){recipe=sheet*10+id-150;OpenPage(2);}
            else if(id>=160&&id<=162)sheet=id-160;
            else if(id==44||id==45)shop=(shop+(id==44?7:1))%8;
            else if(id==46||id==47)
            {
                if(id==47||trial.Buy(shop))
                {
                    OpenPage(-1);
                    if(trial.Over)
                    {
                        if(career.ChoiceDue||trial.Free)Begin(true,level);
                        else Story(career.NextStory);
                    }
                    Travel(6);
                }
                else sounds.Play("error");
            }
            else if(id==55||id==56)
            {
                if(trial.Sandbox)
                {
                    if(id==55)trial.Sky.Hour=(trial.Sky.Hour+6)%24;
                    else trial.Sky.Season=(trial.Sky.Season+1)%4;
                    OpenPage(-1);
                }
                else sounds.Play("error");
            }
            else if(id==60){if(trial.Free)Begin(true,level,-1,trial.Crisis);else Story(trial.Job);}
            else if(id==61)OpenPage(3);
            else if(id==62&&trial.Won)ContinueStory();
            else if(id==109)OpenPage(Region);
            else if(id==121)OpenPage(CityInfo);
            else if(id==113||id==114){chapter=StoryCity;OpenPage(Region);}
            else if(id==110)OpenPage(Journal);
            else if(id==111||id==112)
            {
                RecordDecision(id-110);
                if(career.Ending==0)Enter(career.NextStory);
                else OpenPage(Decision);
            }
            else if(id==117)
            {
                if(training>0)OpenPage(-1);
                else if(career.ChoiceDue||career.Ending>0&&storyMode)OpenPage(Decision);
                else if(storyMode||Entries==0)OpenPage(Home);
                else {chapter=career.History[eventPage].city;OpenPage(CityInfo);}
            }
            else if(id==115||id==116)
            {
                int direction=id==115?-1:1;
                if(storyMode)log=Mathf.Clamp(log+direction,0,Latest);
                else eventPage=Mathf.Clamp(eventPage+direction,0,Entries-1);
            }
            else if(id==120)StartMode(-1);
            else if(id==123)
            {
                int selected=metricFocus;
                OpenPage(returnPage);
                if(startLocal)metricFocus=selected;
                startLocal=false;
            }
            else if(id==125){if(career.ChoiceDue)OpenPage(Decision);else chapter=StoryCity;}
            else if(id==124){if(startLocal)HelpCity(metricFocus);else if(pendingJob<0)ManageCity();else Enter(pendingJob);}
            else if(id==126)OpenPage(ChoiceIsland(chapter)?Decision:Region);
            else if(id==122)OpenPage(4);
            else if(id>=130&&id<140)PreviewCity(id-130);
            else if(id==142){OpenPage(Journal);OpenBook(true);}
            else if(id==141)
            {
                if(OfferLocal||LocalRunning)
                {
                    trial.CancelLocal();experiment=true;boardDue=refresh=0;
                    OpenPage(-1);
                }
                else {chapter=StoryCity;OpenPage(career.ChoiceDue?Decision:Region);}
            }
            refresh=0;
        }
        void ChangeLabel(int id,string value)
        {
            foreach(var k in keys)if(k.id==id && (k.layer<0||k.layer==page)){k.text.text=value;return;}
        }
        void UpdateTablet()
        {
            helpInput.enabled=page==0;
            var t=trial;var sim=t.Sim;var sky=t.Sky;
            string detail=Forecast.Cities[level]+"    /    "+SeasonNames[Mathf.RoundToInt(sky.Season)%4]+"    /    "+Clock(sky.Hour*60);
            bool intro=page==Journal&&training>0;
            brand.gameObject.SetActive(page==Home||intro);
            brandLocation.text="";
            pageHead.enabled=page!=Home&&!intro;
            pageHead.resizeTextMaxSize=39;
            Header("");
            bool shortCopy=page==3||page==8||page==9;
            copy.enabled=page==0||shortCopy||page==2||page==Decision||page==ConfirmSwitch;
            copy.rectTransform.anchoredPosition=new Vector2(0,page==0?141:shortCopy?138:95);
            copy.rectTransform.sizeDelta=new Vector2(938,page==0?149:shortCopy?150:221);
            copy.alignment=TextAnchor.MiddleCenter;
            footer.enabled=page==2||page==3||page==7||page==9||page==Decision||page==Index||page==6&&Calibrating||page==Region&&!ShowRoute;
            ShowLauncher();ShowMetrics();ShowJournal();ShowCityChoice();
            if(ExtraPages())return;
            switch(page)
            {
                case Home:case CityInfo:case Technology:case Journal:break;
                case ToolsPage:pageHead.text="Stanice";break;
                case 0:
                    pageHead.text="Ovládání    /    "+(manualTwo?"Servis":"Nastavení");
                    copy.text=manualTwo?
                        "Žlutý kruh označuje úchop, modrý cíl. Na radaru vyber oblast.\nOdklop kryt, odjisti výpusť a stáhni střední páku.\nLevá páka STOP zastaví počasí. Klíček dobíjí baterii.\nPři výpadku vezmi svítilnu, odpoj proud a oprav označený díl.":
                        xr?Controls():"Levým tlačítkem drž a táhni. Pravým se rozhlížej.\nW A S D    Chůze       1 až 7    Přesun       R    Vycentrovat\nKola otáčej po obvodu nebo do strany. Páky táhni svisle.\nT   Tablet     M   Mapa     F   Rada     H   Manuál     Esc   Zpět";
                    ChangeLabel(30,"Kvalita   /   "+(career.Quality<0?"Auto":career.Quality==0?"Quest 2":career.Quality==1?"Quest 3":"Mac"));
                    ChangeLabel(31,"Nápověda   /   "+(career.HideHints?"Vyp.":"Zap."));
                    ChangeLabel(32,"Zvuky   /   "+(career.Muted?"Vyp.":"Zap."));
                    ChangeLabel(33,manualTwo?"Ovládání":"Servis a počasí");
                    footer.text=detail;break;
                case 2:
                    bool found=Forecast.Has(career.Found,recipe);
                    pageHead.text=(recipe+1).ToString("00")+"    /    "+Forecast.Events[recipe]+"     •     "+(found?"Objeveno":"Neobjeveno");
                    copy.text=(found?Forecast.Recipes[recipe]:Forecast.Clues[recipe])+"\n\n"+(t.Upgrade(4)?
                        "Výhled    /    "+Forecast.Dominant(t.PreviewMask):"Přesný radar odemkne předpověď.");
                    footer.text="Objeveno   "+sim.Profile.Count+" z 30     /     Nový objev   +60 kr.";break;
                case 3:
                    pageHead.text=Career.Modules[shop]+"     /     "+career.Credits+" kr.";
                    copy.text=Career.Uses[shop]+"\n"+(career.Order>=0?"U výtahu čeká   "+Career.Modules[career.Order]:
                        "Voda   "+(int)sim.Water+" l      Energie   "+(int)sim.Energy+" kWh      Příjem   +"+career.Payday+" kr. / 90 s");
                    ChangeLabel(46,career.Has(shop)?"Nainstalováno":career.Order>=0?"Zapoj zásilku":career.Credits<Career.Price[shop]?"Chybí "+(Career.Price[shop]-career.Credits)+" kr.":"Objednat za "+Career.Price[shop]+" kr.");
                    footer.text=t.Down?"Výpadek   /   "+Short(t.Repair):"U výtahu otevři bednu, zasuň modul a zapoj kabel.";break;
                case 4:
                    Header("Vyber město");
                    break;
                case CityChoice:break;
                case Index:UpdateIndex();break;
                case Region:ShowMissions();break;
                case ConfirmSwitch:
                    pageHead.text=pendingJob<0?(startLocal?"Přání města":"Správa města")+"    /    "+Forecast.Cities[chapter]:"Mise "+Number(pendingJob)+"    /    "+Forecast.Orders[pendingJob].Name;
                    copy.text=LocalRunning?"Rozpracované přání se zruší. Stav města zůstane uložený.":training>0?"Ukončíš výcvik. Můžeš ho zopakovat v manuálu.":"Aktuální pokus skončí. Splněné mise ti zůstanou.";
                    ChangeLabel(124,startLocal?"Přejít k přání":"Ukončit a přejít");
                    ChangeLabel(123,LocalRunning?"Zůstat u přání":training>0?"Zůstat ve výcviku":trial.Crisis?"Zůstat ve směně":"Zůstat v misi");break;
                case 5:ShowResult();break;
                case Decision:
                    bool final=career.Rescue!=0;
                    pageHead.text=career.Ending>0?"Epilog    /    "+career.Ending+" ze 4":final?"Komu bude patřit síť?":"Bod zlomu";
                    copy.text=career.Ending>0?Career.Finales[career.Ending]:final?
                        "Síť opět funguje. Města mohou převzít řízení a sdílet energii. Centrální věž vyrobí víc proudu, ponechá si však veškerou moc.":
                        "Jeden článek, dvě volání. Zásobíš oázu vodou, nebo nemocnici proudem? Druhý kraj utrpí škody a přijde na řadu později.";
                    ChangeLabel(111,final?"Předat městům":"Aridia   /   studna");
                    ChangeLabel(112,final?"Řídit z věže":"Iron District   /   nemocnice");
                    footer.text=career.Ending>0?"Všechny kapitoly najdeš v deníku.":"Rozhodnutí se uloží.";break;
            }
        }
    }
}
