using UnityEngine;
using UnityEngine.UI;

namespace Tempest
{
    public sealed partial class Station
    {
        int sheet;
        RectTransform metrics,techPage;
        int metricFocus;
        readonly Image[] gauges=new Image[5];
        readonly Text[] meterValues=new Text[5],trends=new Text[5],techTitles=new Text[4],techInfo=new Text[4];
        Text advice,appeal,people,context;
        static readonly string[] Improve={
            "Splň misi bez škod. Ve volné hře pomůže i slunce.",
            "Pusť déšť. Vyhni se vedru a záplavám.",
            "Roztoč turbíny větrem nebo přiveď slunce.",
            "Plň mise a zalévej pole. Chraň město před škodami.",
            "Zalij krajinu. Zastav déšť před povodní."};
        void BuildMetrics()
        {
            KeyAt(menu,122,174,292,236,78,"Vybrat město",27);
            for(int i=0;i<5;i++)
            {
                var button=KeyAt(menu,190+i,(i-2)*194,95,181,157,Stats[i],25);
                button.rectTransform.anchoredPosition+=Vector2.up*51;
                button.rectTransform.sizeDelta=new Vector2(173,41);
            }
            metrics=Block(menu,0,0,960,470);
            people=Write(metrics,-170,205,605,46,25,"","B9D2DF",true);
            context=Write(metrics,304,205,338,46,24,"",Aqua);
            context.alignment=TextAnchor.MiddleRight;
            for(int i=0;i<5;i++)
            {
                int x=(i-2)*194;
                meterValues[i]=Write(metrics,x,102,170,54,38,"");
                trends[i]=Write(metrics,x,49,164,37,25,"");
                Fill(metrics,x,75,148,8,"385467");
                var v=Fill(metrics,x-74,75,148,8,Mint);gauges[i]=v;
                v.rectTransform.pivot=new Vector2(0,.5f);
            }
            advice=Write(metrics,0,-22,947,53,28,"",White);
            Fill(metrics,0,-59,948,2,"315061");
            appeal=Write(metrics,0,-93,939,54,31,"",Gold);
            KeyAt(menu,180,-237,-176,469,92,"Pomoci městu",31);
            KeyAt(menu,182,242,-176,464,92,"Technologie",28);
            KeyAt(menu,109,-237,-176,469,92,"Mise města",29);
            buildingLayer=Technology;
            techPage=Block(menu,0,0,960,470);
            for(int i=0;i<4;i++)
            {
                float x=(i%2-.5f)*486,y=i<2?149:7;
                Fill(techPage,x,y,468,129,"163140");
                techTitles[i]=Write(techPage,x,y+26,444,56,30,"",White);
                techInfo[i]=Write(techPage,x,y-27,441,52,25,"","CCE1E7");
            }
            Write(techPage,0,-99,951,59,26,"Průměr 70 %   •   nic pod 40 %   •   5 s aktivního počasí",Gold);
            KeyAt(menu,183,0,-184,490,80,"Zpět k městu",27);
        }
        void ShowMetrics()
        {
            metrics.gameObject.SetActive(page==CityInfo);
            techPage.gameObject.SetActive(page==Technology);
            if(page==Technology)
            {
                Header("Prosperující města    "+career.Prosperous+" / 10");
                for(int i=0;i<4;i++)
                {
                    bool open=career.TechCount>i;
                    techTitles[i].text=Civic.TechName(i);
                    techTitles[i].color=Hue(open?Mint:White);
                    techInfo[i].text=(open?"Aktivní":career.Prosperous+" / "+Civic.TechThreshold(i))+"    •    "+Civic.TechBenefit(i);
                }
                return;
            }
            if(page!=CityInfo)return;
            var d=career.Map[chapter];
            Header(Forecast.Cities[chapter]+"    •    "+d.Health+" %",515);
            bool active=chapter==level&&liveDispatch;
            var previous=career.Recent(chapter);
            int[] drift=active?DispatchRecord.Difference(d,baseline):previous?.change;
            people.text=d.population.ToString("N0",System.Globalization.CultureInfo.InvariantCulture).Replace(","," ")+" obyvatel    •    +"+d.Income+" kr. / 90 s";
            context.text=active?"Aktuální změna":previous!=null?"Poslední zásah":"Vyber ukazatel";
            for(int i=0;i<5;i++)
            {
                float v=Mathf.Round(DispatchRecord.Read(d,i));
                gauges[i].rectTransform.sizeDelta=new Vector2(Mathf.Max(1,1.48f*v),8);
                gauges[i].color=Hue(v<40?"FF947A":v<70?Gold:Mint);
                meterValues[i].text=Mathf.RoundToInt(v)+" %";
                int delta=drift==null?0:drift[i];
                trends[i].color=Hue(Tint(delta));
                trends[i].text=delta==0?"—":Signed(delta);
            }
            int need=SelectedNeed;
            bool playing=LocalRunning&&chapter==level;
            advice.text=Improve[metricFocus];
            appeal.text=need<0?Stats[metricFocus]+"   /   V dobrém stavu":Stats[need]+"   /   "+Civic.Request(need);
            ChangeLabel(180,playing?"K přání":InProgress?"Přejít k přání":career.Paid(chapter,need)?"Pomoci městu":"Pomoci   +80 kr.");
            ChangeLabel(182,"Technologie   "+career.TechCount+" / 4");
        }
        void BuildIndex()
        {
            buildingLayer=Index;
            for(int i=0;i<10;i++)KeyAt(menu,150+i,(i%5-2)*192,i<5?53:-93,179,128,"",25);
            KeyAt(menu,160,-321,175,300,75,"01 – 10",26);
            KeyAt(menu,161,0,175,300,75,"11 – 20",26);
            KeyAt(menu,162,321,175,300,75,"21 – 30",26);
        }
        void UpdateIndex()
        {
            pageHead.text="Atlas     /     "+trial.Sim.Profile.Count+" z 30";
            for(int i=0;i<10;i++)ChangeLabel(150+i,Forecast.Events[sheet*10+i]);
            footer.text="Tyrkysové jevy už znáš. Klepnutím zobrazíš záznam.";
        }
    }
}
