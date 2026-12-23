using UnityEngine;
using UnityEngine.UI;

namespace Tempest
{
    public sealed partial class Station
    {
        bool storyMode;
        int eventPage;
        RectTransform storyCard,dispatchCard,scoreCard,dispatchChanges;
        Text entryTag,entryName,entryInfo,storyTitle,storyAuthor,storyBody,scoreMain,scoreFine;
        readonly Text[] differences=new Text[5],scoreDelta=new Text[5];
        int Entries=>career.History?.Length??0;
        void OpenBook(bool story)
        {
            storyMode=story||training>0;
            if(storyMode){log=Latest;career.ReadLog=Latest+1;}
            else {eventPage=Mathf.Max(0,Entries-1);career.ReadDispatch=career.LastDispatch;}
            SaveProgress();refresh=0;
        }
        void DeltaRow(Transform parent,Text[] values,int y)
        {
            for(int i=0;i<5;i++)
            {
                int x=(i-2)*194;
                Fill(parent,x,y,181,98,"163140");
                Write(parent,x,y+21,177,40,23,Stats[i],"CAE0E8");
                values[i]=Write(parent,x,y-19,175,49,32,"");
            }
        }
        void FillDelta(Text[] display,DispatchRecord row)
        {
            for(int i=0;i<5;i++)
            {
                int value=row?.change==null?0:row.change[i];
                display[i].text=Signed(value);display[i].color=Hue(Tint(value));
            }
        }
        void BuildJournal()
        {
            buildingLayer=Journal;
            KeyAt(menu,171,-61,291,190,78,"Zásahy",28);
            KeyAt(menu,172,140,291,190,78,"Příběh",28);
            KeyAt(menu,115,-345,-177,266,91,"<   Starší",27);
            KeyAt(menu,116,345,-177,266,91,"Novější   >",27);
            KeyAt(menu,117,0,-177,386,91,"K úkolu",29);
            archivePic=Block(menu,-270,106,409,230).gameObject.AddComponent<RawImage>();
            archivePic.raycastTarget=false;
            storyCard=Block(menu,0,0,968,460);
            storyTitle=Write(storyCard,221,176,508,75,38,"",White,true);
            storyAuthor=Write(storyCard,221,122,508,34,25,"",Gold,true);
            storyBody=Write(storyCard,221,11,508,177,28,"","D4E6F1",true);
            dispatchCard=Block(menu,0,0,968,460);
            entryTag=Write(dispatchCard,224,182,505,52,25,"",Gold,true);
            entryName=Write(dispatchCard,224,107,505,89,37,"",White,true);
            entryInfo=Write(dispatchCard,224,26,505,65,27,"",Mint,true);
            dispatchChanges=Block(dispatchCard,0,0,960,470);
            DeltaRow(dispatchChanges,differences,-66);
            scoreCard=Block(menu,0,0,968,460);
            scoreMain=Write(scoreCard,0,192,953,67,39,"",White);
            scoreFine=Write(scoreCard,0,125,956,56,26,"","C2D8E6");
            DeltaRow(scoreCard,scoreDelta,37);
        }
        void ShowJournal()
        {
            bool reading=page==Journal;
            archivePic.enabled=reading;
            storyCard.gameObject.SetActive(reading&&storyMode);
            dispatchCard.gameObject.SetActive(reading&&!storyMode);
            dispatchChanges.gameObject.SetActive(Entries>0);
            scoreCard.gameObject.SetActive(page==5);
            if(!reading)return;
            bool intro=training>0;
            pageHead.enabled=!intro;
            if(!intro)Header("Deník",301);
            entryInfo.color=Hue(Mint);
            if(storyMode)
            {
                var fields=Career.Logs[log].Split('\n');
                storyTitle.text=Number(log)+"   "+Career.Titles[log];
                storyAuthor.text=fields[0];
                storyBody.text=fields[1];
                archivePic.texture=LogPhoto(log);
            }
            else if(Entries==0)
            {
                entryTag.text=Forecast.Cities[level];
                entryName.text="Tvůj první zásah";
                entryInfo.text="Po zásahu tu najdeš fotku i změny ve městě.";
                archivePic.texture=regions[level];

            }
            else
            {
                var row=career.History[eventPage];
                entryTag.text=Forecast.Cities[row.city]+"    •    "+Clock(row.minute)+"    /    #"+row.serial;
                entryName.text=row.title;
                entryInfo.text=row.tech>0?"Odemčeno   •   "+Civic.TechName(row.tech-1):
                    string.IsNullOrEmpty(row.outcome)?Strongest(row.change):row.outcome;
                if(row.tech==0&&string.IsNullOrEmpty(row.outcome))entryInfo.color=Hue(Tint(row.change[Headline(row.change)]));
                archivePic.texture=EventPhoto(row.serial,row.city);
                FillDelta(differences,row);
            }
            ChangeLabel(117,intro?"Spustit výcvik":career.ChoiceDue?"Rozhodnout":career.Ending>0&&storyMode?"Epilog":storyMode||Entries==0?"K úkolu":"Stav města");
        }
        void ShowResult()
        {
            var t=trial;
            Header(t.Crisis?"Směna skončila":t.Won?"Splněno     •     "+t.Stars+" / 3 hvězd":"Pokus skončil");
            scoreMain.text=(t.Crisis?t.ShiftScore:t.FinalScore)+" bodů      +"+t.Earned+" kr.";
            scoreFine.text=resultCard?.tech>0?"Odemčeno   •   "+Civic.TechName(resultCard.tech-1):
                t.Crisis?t.Saved+" zásahů    •    Rekord "+career.ShiftRecord+" b.":t.Failed?t.Remaining<=0?"Vypršel čas":"Zaplavilo se pole. Příště stáhni STOP dřív.":
                "Spotřeba   "+(int)t.Sim.UsedWater+" l    •    "+(int)t.Sim.UsedEnergy+" kWh    •    Škody   "+(int)t.Damage+" %";
            FillDelta(scoreDelta,resultCard);
            ChangeLabel(62,career.ChoiceDue?"Rozhodnout":career.Ending!=0&&t.Job==39?"Epilog":"Další mise");
        }
    }
}
