using UnityEngine;
using UnityEngine.UI;

namespace Tempest
{
    // One world-space screen. Every island, row or action uses the same full
    // rectangle for an index-finger touch, a controller ray and the Mac cursor.
    public sealed partial class Station
    {
        const string ChartSea="0B2232", ChartSurface="152F42", ChartMuted="BAD3DF",
            ChartGold="FFCA67", ChartBlue="69E9F9", ChartMint="77F1C0";
        Texture2D routeAtlas;
        RectTransform routeScreen, routeOverview, routeTown;
        Text mapTotal, mapCredits, mapCaption, townTitle, townDone, townPlace;
        Text missionMessage, missionGoal, missionPrize, missionLimit, launchCaption, lockedMessage;
        RawImage townImage, launchSymbol;
        (int page,int city,int job,int active,int done,int wallet,int installed,float opened) routeFrame;

        sealed class RouteIsland
        {
            public RawImage land, next, badge, icon;
            public Text count;
            public Image line;
        }
        sealed class MapRow
        {
            public RawImage weather, clock;
            public Text title;
            public Image stripe;
            public readonly RawImage[] stars=new RawImage[3];
        }
        readonly RouteIsland[] routeIslands=new RouteIsland[10];
        readonly MapRow[] routeRows=new MapRow[Career.PerCity];

        // Coordinates in Verification/RouteChart.svg, measured from the top left.
        static Rect MapUv(float x,float y,float w,float h)=>new Rect(x/1024,(1024-y-h)/1024,w/1024,h/1024);
        static Rect IslandUv(int i)=>MapUv(256*(i%4),184*(i/4),256,184);
        enum ChartIcon {Sun,Cloud,Rain,Bolt,Snow,Wind,Bow,Ice,Vortex,Fog,Stars,Lock,Tick,
            Left,Right,Time,Money,Star,Mark,Site,Radar,Play,Disk,Cross,Wrench}
        static Rect IconUv(ChartIcon glyph)
        {
            int n=(int)glyph;
            return MapUv(64*(n%16),552+64*(n/16),64,64);
        }
        RawImage RouteArt(RectTransform parent,float x,float y,float w,float h,Rect uv,string ink="FFFFFF")
        {
            var a=Block(parent,x,y,w,h).gameObject.AddComponent<RawImage>();
            a.texture=routeAtlas;a.uvRect=uv;a.raycastTarget=false;a.color=Hue(ink);
            return a;
        }
        RawImage MapIcon(RectTransform parent,float x,float y,float size,ChartIcon icon,string ink)
            =>RouteArt(parent,x,y,size,size,IconUv(icon),ink);
        void WeatherIcon(RawImage art,string name)
        {
            ChartIcon icon=name switch {
                "rain"=>ChartIcon.Rain,"sun"=>ChartIcon.Sun,"wind"=>ChartIcon.Wind,
                "snow"=>ChartIcon.Snow,"ice"=>ChartIcon.Ice,"bolt"=>ChartIcon.Bolt,
                "bow"=>ChartIcon.Bow,"vortex"=>ChartIcon.Vortex,"fog"=>ChartIcon.Fog,
                "stars"=>ChartIcon.Stars,_=>ChartIcon.Cloud};
            art.uvRect=IconUv(icon);
            art.color=Hue(icon switch {
                ChartIcon.Sun or ChartIcon.Bolt or ChartIcon.Bow or ChartIcon.Stars=>ChartGold,
                ChartIcon.Wind=>ChartMint,ChartIcon.Cloud or ChartIcon.Fog=>ChartMuted,_=>ChartBlue});
        }
        // Containers are centred on the same origin as 'menu'. Moving both
        // graphics into the page group leaves Key.area in tablet coordinates.
        Text RouteButton(RectTransform parent,int id,float x,float y,float w,float h,string label,int size)
        {
            Text t=KeyAt(menu,id,x,y,w,h,label,size);
            keys[keys.Count-1].bg.rectTransform.SetParent(parent,false);
            t.rectTransform.SetParent(parent,false);
            return t;
        }
        static void PlaceRouteText(Text t,float x,float y,float w,float h,bool left=false)
        {
            t.rectTransform.sizeDelta=new Vector2(w,h);
            t.rectTransform.anchoredPosition=new Vector2(x,y);
            t.alignment=left?TextAnchor.MiddleLeft:TextAnchor.MiddleCenter;
        }

        void BuildRoutes()
        {
            routeAtlas=Resources.Load<Texture2D>("RouteChart");
            routeScreen=Block(menu,0,0,1032,696);
            Fill(routeScreen,0,0,1030,694,ChartSea);
            var grid=RouteArt(routeScreen,0,5,1020,464,MapUv(0,698,1024,322));
            grid.color=Hue("78B8CA",.053f);
            Fill(routeScreen,0,291,1028,108,ChartSurface);
            Fill(routeScreen,0,238,1004,2,"36596A");
            Fill(routeScreen,0,-284,1028,119,ChartSurface);
            Fill(routeScreen,0,-225,1004,2,"36596A");
            routeOverview=Block(routeScreen,0,0,1028,690);
            routeTown=Block(routeScreen,0,0,1028,690);
            int previous=buildingLayer;
            BuildOverview();
            BuildTown();
            buildingLayer=previous;
            routeScreen.gameObject.SetActive(false);
        }

        static float RouteX(int i)=>((i<5?i:9-i)-2)*190;
        static float RouteY(int i)=>i<5?119:-105;

        void BuildOverview()
        {
            buildingLayer=Home;
            var p=routeOverview;
            MapIcon(p,-451,292,64,ChartIcon.Mark,ChartBlue);
            Write(p,-235,314,334,33,24,GameTitle.Name.ToUpperInvariant(),ChartBlue,true);
            Write(p,-235,274,334,56,45,"Mapa misí",White,true);
            MapIcon(p,-37,292,39,ChartIcon.Money,ChartGold);
            mapCredits=Write(p,57,292,136,49,31,"",ChartGold,true);
            MapIcon(p,173,292,40,ChartIcon.Tick,ChartMint);
            mapTotal=Write(p,266,292,130,50,33,"",White,true);
            for(int i=0;i<10;i++)
            {
                var node=routeIslands[i]=new RouteIsland();
                if(i==9)continue;
                float x=(RouteX(i)+RouteX(i+1))*.5f;
                float y=(RouteY(i)+RouteY(i+1))*.5f+36;
                // The long turn on the right joins the two rows in reading order.
                node.next=i==4?RouteArt(p,x+49,y,116,237,default):
                    RouteArt(p,x,y,200,56,default);
            }
            for(int i=0;i<10;i++)
            {
                float x=RouteX(i),y=RouteY(i);
                var node=routeIslands[i];
                var city=RouteButton(p,130+i,x,y,181,212,Forecast.Cities[i],29);
                PlaceRouteText(city,x,y-40,177,42);
                node.land=RouteArt(p,x,y+36,166,119,IslandUv(i));
                node.badge=MapIcon(p,x+60,y,52,ChartIcon.Disk,ChartSurface);
                node.icon=MapIcon(p,x+60,y,29,ChartIcon.Lock,White);
                node.count=Write(p,x,y-76,164,37,27,"",ChartMuted);
                node.line=Fill(p,x,y-101,148,5,ChartBlue);
            }
            RouteButton(p,65,-365,-283,234,86,"Nastavení",31);
            RouteButton(p,125,-41,-283,369,86,"Aktuální mise",30);
            RouteButton(p,214,320,-283,302,86,"Účtenka",31);
            mapCaption=Write(p,125,-283,690,91,29,"",ChartMuted);
        }

        void BuildTown()
        {
            // The five choices stay under the same finger while the objective
            // changes. Previewing a job never starts its clock or spends money.
            buildingLayer=Region;
            var p=routeTown;
            RouteButton(p,122,-408,292,164,82,"   Mapa",32);
            MapIcon(p,-461,292,35,ChartIcon.Left,ChartBlue);
            townImage=RouteArt(p,-250,291,113,81,IslandUv(0));
            townTitle=Write(p,5,291,372,77,46,"",White,true);
            townDone=Write(p,259,291,137,65,37,"",ChartMint);
            for(int k=0;k<routeRows.Length;k++)
            {
                float y=182-89*k;
                var row=routeRows[k]=new MapRow();
                row.title=RouteButton(p,40+k,-252,y,482,79,"",33);
                row.stripe=Fill(p,-488,y,9,57,ChartMint);
                row.weather=MapIcon(p,-449,y,44,ChartIcon.Sun,ChartBlue);
                row.clock=MapIcon(p,-53,y,38,ChartIcon.Time,ChartGold);
                for(int s=0;s<3;s++)row.stars[s]=MapIcon(p,-108+s*34,y,33,ChartIcon.Star,ChartGold);
            }
            Fill(p,253,5,476,433,"102B3C");
            MapIcon(p,66,169,41,ChartIcon.Site,ChartBlue);
            townPlace=Write(p,282,169,367,62,39,"",ChartBlue,true);
            missionMessage=Write(p,255,86,424,105,30,"",ChartMuted,true);
            Fill(p,251,21,422,2,"315061");
            missionGoal=Write(p,254,-57,426,132,34,"",White,true);
            MapIcon(p,68,-166,39,ChartIcon.Money,ChartGold);
            missionPrize=Write(p,165,-166,139,61,34,"",ChartGold,true);
            MapIcon(p,266,-166,36,ChartIcon.Time,ChartMuted);
            missionLimit=Write(p,399,-166,186,61,31,"",White,true);
            RouteButton(p,213,-252,-283,481,91,"Volná hra",35);
            launchCaption=RouteButton(p,36,253,-283,475,91,"",36);
            launchSymbol=MapIcon(p,81,-283,36,ChartIcon.Play,Ink);
            lockedMessage=Write(p,0,-283,927,89,32,"",ChartMuted);
        }

        void ShowRoutes()
        {
            bool visible=RoutePage;
            if(routeScreen.gameObject.activeSelf!=visible)routeScreen.gameObject.SetActive(visible);
            if(!visible)return;
            // While the simulation is paused only hover state changes each frame.
            var snapshot=(page,chapter,selectedJob,InProgress?trial.Job:-1,career.StarsCount,
                career.Credits,career.Installed,changeTime);
            if(routeFrame==snapshot)return;
            routeFrame=snapshot;
            routeOverview.gameObject.SetActive(page==Home);
            routeTown.gameObject.SetActive(page!=Home);
            if(page==Home){DrawOverview();return;}
            townImage.uvRect=IslandUv(chapter);
            townTitle.text=Forecast.Cities[chapter];
            townDone.text=CompletedIn(chapter)+" / 5";
            DrawTown(chapter);
        }

        void DrawOverview()
        {
            mapCredits.text=career.Credits+" kr.";
            mapTotal.text=career.StarsCount+" / 50";
            int next=StoryCity;
            for(int i=0;i<10;i++)
            {
                var node=routeIslands[i];
                int complete=CompletedIn(i);
                bool locked=!Playable(i*Career.PerCity);
                node.count.text=locked?"":complete+" / 5";
                node.count.color=Hue(locked?ChartMuted:complete==5?ChartMint:ChartBlue);
                node.line.enabled=!locked&&complete<5;
                node.land.color=Hue("FFFFFF",locked?.76f:1);
                node.badge.color=Hue(locked?"233C4F":complete==5?ChartMint:ChartBlue);
                node.icon.uvRect=IconUv(locked?ChartIcon.Lock:complete==5?ChartIcon.Tick:ChartIcon.Play);
                node.icon.color=Hue(locked?White:Ink);
                if(i==9)continue;
                bool connected=Playable((i+1)*Career.PerCity);
                node.next.color=Hue(connected?ChartMint:ChartMuted,connected?1:.64f);
                Rect arc=i==4?MapUv(connected?870:746,376,104,164):MapUv(520,connected?438:382,200,56);
                if(i!=4&&i%2!=0){arc.y+=arc.height;arc.height=-arc.height;}
                node.next.uvRect=arc;
            }
            mapCaption.enabled=!InProgress;
            PlaceRouteText(mapCaption,career.HasReceipt?-42:125,-283,career.HasReceipt?356:690,91);
            if(InProgress)ChangeLabel(125,"Aktuální mise");
            else if(career.HasReceipt)mapCaption.text=career.StarsCount==50?"Vše splněno":CompletedIn(next)+" z 5   /   "+Forecast.Cities[next];
            else mapCaption.text=career.StarsCount==50?"Všech 50 misí je splněno.":next>=9?
                "Poslední město je otevřené.":"5 misí odemkne další město.";
        }

        void DrawTown(int city)
        {
            ChangeLabel(213,trial.Playground&&level==city?"Zpět do volné hry":"Volná hra");
            for(int k=0;k<routeRows.Length;k++)
            {
                var row=routeRows[k];
                int job=city*Career.PerCity+k;
                var task=Forecast.Orders[job];
                row.title.text=task.Name;
                row.stripe.enabled=selectedJob==job;
                int width=career.Stars[job]>0?282:task.Limit>0?324:377;
                PlaceRouteText(row.title,-409+width*.5f,182-k*89,width,68,true);
                WeatherIcon(row.weather,task.Icon);
                int rating=career.Stars[job];
                for(int s=0;s<3;s++)row.stars[s].enabled=s<rating;
                row.clock.enabled=task.Limit>0&&rating==0;

            }
            DrawSelection(city);
        }

        static string UnlockMessage(int city)=>city>0?"Odemkneš splněním pěti misí v lokalitě "+Forecast.Cities[city-1]+".":"Dokonči úvod stanice.";
        void DrawSelection(int city)
        {
            var task=Forecast.Orders[selectedJob];
            int stars=career.Stars[selectedJob];
            bool open=Playable(selectedJob);
            townPlace.text=Front.Places[city][task.Site];
            missionMessage.text="„"+task.Message+"“";
            missionPrize.text=RewardFor(selectedJob)+" kr.";
            missionLimit.text=task.Limit>0?Clock(task.Limit):"Bez limitu";
            lockedMessage.enabled=!open;
            lockedMessage.text=open?"":UnlockMessage(city);
            launchSymbol.enabled=open;
            launchCaption.text=Playing(selectedJob)?"Pokračovat":stars>0?"Zopakovat":"Spustit misi";
            int module=task.Module;
            if(module==5&&!career.Has(3))module=3;
            bool need=open&&module>=0&&!career.Has(module);
            missionGoal.text=need?"Zapoj modul "+Career.Modules[module]+".":Playing(selectedJob)?trial.Objective:task.Goal;
            missionGoal.color=Hue(need?ChartGold:White);
        }

        bool RouteStyle(Key k,bool hover)
        {
            if(!paused||!RoutePage)return false;
            if(page==Home&&k.id>=130&&k.id<140)
            {
                int city=k.id-130;
                bool current=city==StoryCity&&CompletedIn(city)<5;
                k.bg.color=Hue(hover?"286175":"19526A",hover?.94f:current?.64f:0);
                k.text.color=Hue(hover||Playable(city*Career.PerCity)?White:ChartMuted);
                return true;
            }
            if(page==Region&&k.id==36)
            {
                k.bg.color=Hue(hover?White:ChartBlue);k.text.color=Hue(Ink);
                return true;
            }
            bool active=page==Home&&k.id==125||page==Region&&k.id>=40&&k.id<45&&selectedJob==chapter*Career.PerCity+k.id-40;
            k.bg.color=Hue(hover?"2C657C":active?"165A65":page==Region&&k.id>=40&&k.id<45?ChartSurface:"244458");
            k.text.color=Hue(hover?White:active?ChartMint:White);
            return true;
        }
    }
}
