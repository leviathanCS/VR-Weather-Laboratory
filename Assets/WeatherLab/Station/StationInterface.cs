using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static WeatherLab.Station.Geometry;

namespace WeatherLab.Station
{
    // One world-space display for mouse rays, near touch and tracked pointers.
    internal sealed class StationInterface
    {
        const int Ink=0x07121f, Panel=0x0d2033, Tile=0x132c44, Edge=0x244562,
            Ice=0x4beced, Blue=0x368aff, Light=0xf3faff, Soft=0x9dbbd1, Gold=0xffbf67;
        static readonly string[] Sections={"Přehled","Srážky a vítr","Světlo a mlha","Atmosféra","Vodní zdroje","Zásobníky","Prostředí","Extrémy","Simulace","Diagnostika"};
        static readonly int[] Caps={30,45,60,90};
        readonly DesktopVisitor visitor;
        readonly InstrumentPanel panel;
        readonly StationWeather s;
        readonly StationDemo demo;
        readonly Font medium=Resources.Load<Font>("Barlow-Medium");
        readonly Font bold=Resources.Load<Font>("Barlow-SemiBold");
        readonly RectTransform surface,menu;
        RectTransform root,page;
        CanvasGroup fade;
        readonly List<Action> refresh=new();
        readonly List<Hit> targets=new();
        readonly float[] history=new float[120];
        SignalPlot plot,wind;
        Image sweep;
        int head,limit,section,frame=-1;
        float sample,nextRead,reveal;
        bool settings,started,fullscreen;
        readonly Material overlay;
        public void Dispose(){if(overlay)UnityEngine.Object.Destroy(overlay);}
        Hit hover,drag;
        sealed class Hit
        {
            public Rect rect;
            public Action press;
            public Action<float> drag;
            public Image fill;
            public int normal;
        }
        public StationInterface(DesktopVisitor pc,InstrumentPanel instruments,StationWeather weather,StationDemo owner)
        {
            visitor=pc;panel=instruments;s=weather;demo=owner;
            if(visitor.VR)overlay=new Material(Resources.Load<Shader>("MenuVR"));
            int old=PlayerPrefs.GetInt("lake.quality",1);
            int profile=Application.platform==RuntimePlatform.Android?(SystemInfo.deviceModel.Contains("Quest 3")?1:0):old+2;
            demo.ConfigureGraphics(Mathf.Clamp(PlayerPrefs.GetInt("wl3.profile."+Application.platform,profile),0,Application.isMobilePlatform?1:5));
            limit=Mathf.Clamp(PlayerPrefs.GetInt("lake.cap",2),0,3);
            fullscreen=PlayerPrefs.GetInt("lake.full",1)==1;
            s.UseTank=PlayerPrefs.GetInt("lake.tank",1)==1;
            QualitySettings.vSyncCount=0;
            ApplyWindow();
            surface=CanvasAt(panel.Face,InstrumentPanel.Width,"Displej");
            surface.localPosition=V(0,0,-.004f);
            menu=CanvasAt(demo.transform,2.1f,"Vstupní obrazovka");
            for(int i=0;i<history.Length;i++)history[i]=s.Visibility/3600;
            Rebuild();
        }
        static RectTransform CanvasAt(Transform parent,float width,string name)
        {
            var canvas=new GameObject(name,typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();
            canvas.renderMode=RenderMode.WorldSpace;
            var rt=(RectTransform)canvas.transform;
            rt.SetParent(parent,false);
            rt.sizeDelta=new Vector2(1280,720);
            rt.localScale=Vector3.one*(width/1280);
            return rt;
        }
        void ApplyWindow()
        {
            if(Application.isEditor || Application.isBatchMode || visitor.VR || demo.Testing || Application.isMobilePlatform) return;
            if(fullscreen) Screen.SetResolution(Display.main.systemWidth,Display.main.systemHeight,FullScreenMode.FullScreenWindow);
            else Screen.SetResolution(Mathf.Min(1440,Display.main.systemWidth-80),Mathf.Min(810,Display.main.systemHeight-100),FullScreenMode.Windowed);
        }
        void Save()
        {
            if(demo.Testing)return;
            PlayerPrefs.SetInt("wl3.profile."+Application.platform,demo.Profile);
            PlayerPrefs.SetInt("lake.cap",limit);
            PlayerPrefs.SetInt("lake.full",fullscreen?1:0);
            PlayerPrefs.SetInt("lake.tank",s.UseTank?1:0);
            PlayerPrefs.Save();
        }
        public void ToggleFullscreen(){fullscreen=!fullscreen;ApplyWindow();Save();Rebuild();}
        public bool Back(){if(!settings)return false;settings=false;Rebuild();return true;}
        public void Rebuild(int tab=-1)
        {
            if(tab>=0)section=tab;
            if(page){page.gameObject.SetActive(false);UnityEngine.Object.Destroy(page.gameObject);}
            refresh.Clear();targets.Clear();hover=drag=null;
            plot=wind=null;sweep=null;
            menu.gameObject.SetActive(visitor.InMenu);
            surface.gameObject.SetActive(!visitor.InMenu);
            root=visitor.InMenu?menu:surface;
            page=Node("Rozhraní",0,0,1280,720,root);
            fade=page.gameObject.AddComponent<CanvasGroup>();
            frame=Time.frameCount;
            reveal=0;fade.alpha=0;
            if(visitor.InMenu) MainMenu();
            else
            {
                settings=false;started=true;Tablet();
                if(visitor.TabletOpen && tab==0)sweep=Box(0,0,1280,2,Ice);
            }
            foreach(var update in refresh)update();
        }
        RectTransform Node(string name,float x,float y,float w,float h,Transform parent=null)
        {
            var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent?parent:page,false);
            rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);
            rect.anchoredPosition=new Vector2(x,-y);
            rect.sizeDelta=new Vector2(w,h);
            return rect;
        }
        Image Box(float x,float y,float w,float h,int tint)
        {
            var img=Node("Vrstva",x,y,w,h).gameObject.AddComponent<Image>();
            if(visitor.InMenu && overlay)img.material=overlay;
            img.color=C(tint);img.raycastTarget=false;
            return img;
        }
        Text Label(float x,float y,float width,float height,string value,int size=22,int tint=Light,bool strong=false,TextAnchor anchor=TextAnchor.MiddleLeft)
        {
            var t=Node(value,x,y,width,height).gameObject.AddComponent<Text>();
            if(visitor.InMenu && overlay)t.material=overlay;
            t.raycastTarget=false;
            t.font=strong?bold:medium;t.fontSize=size;
            t.alignment=anchor;t.color=C(tint);t.text=value;
            t.supportRichText=false;
            t.verticalOverflow=VerticalWrapMode.Overflow;
            return t;
        }
        void Live(float x,float y,float w,float h,Func<string> value,int size=24,int color=Ice,TextAnchor anchor=TextAnchor.MiddleLeft)
        {
            var t=Label(x,y,w,h,"Údaj",size,color,true,anchor);
            refresh.Add(()=>t.text=value());
        }
        void Button(float x,float y,float w,float h,string title,Action press,bool active=false,int size=22)
        {
            int tint=active?Ice:Tile;
            var img=Box(x,y,w,h,tint);
            Label(x+4,y-1,w-8,h,title,size,active?Ink:Light,true,TextAnchor.MiddleCenter);
            targets.Add(new Hit{rect=new Rect(x,y,w,h),press=press,fill=img,normal=tint});
        }
        void Slider(int i,string title,Func<float> value,Action<float> apply,Func<string> display)
        {
            int y=201+103*i;
            Label(328,y,450,40,title,26,Light,true);
            Live(780,y,419,40,display,25,Ice,TextAnchor.MiddleRight);
            Box(330,y+61,862,7,Edge);
            var active=Box(330,y+61,862,7,Blue);
            var knob=Box(320,y+50,21,29,Ice);
            refresh.Add(()=>{
                float v=Mathf.Clamp01(value());
                active.rectTransform.sizeDelta=new Vector2(v*862,7);
                knob.rectTransform.anchoredPosition=new Vector2(320+v*862,-y-50);
            });
            targets.Add(new Hit{rect=new Rect(316,y+36,890,58),drag=a=>{apply(a);nextRead=0;},fill=knob,normal=Ice});
        }
        void MainMenu()
        {
            Box(20,36,526,648,Ink);Box(20,36,526,5,Ice);
            Brand(62,74);
            Label(62,136,456,77,settings?"Nastavení":"Weather Lab",63,Light,true);
            if(!settings)
            {
                Label(65,223,450,42,demo.City?"PLZEŇ    /    STŘEŠNÍ OBSERVATOŘ":"ŠUMAVA    /    JEZERNÍ OBSERVATOŘ",22,Ice,true);
                Box(65,286,427,1,Edge);
                Label(65,302,430,92,"Ovládej počasí ze stanice. Sleduj oblohu, dohlednost a zásoby vody.",25,Soft);
                Button(65,422,427,68,started?"Pokračovat":"Vstoupit do stanice",visitor.Resume,true,26);
                Button(65,502,427,57,"Nastavení",()=>{settings=true;Rebuild();});
                Button(65,571,427,57,"Ukončit hru",()=>Application.Quit(demo.Testing?99:0));
                Label(65,637,447,32,visitor.VR?"OVLADAČ    /    MIŘ A STISKNI SPOUŠŤ":"ENTER    /    VSTUP       F11    /    CELÁ OBRAZOVKA",17,Soft);
                return;
            }
            Profiles(65,233,427);
            if(!visitor.VR)
            {
                Label(65,351,430,32,"LIMIT FPS",18,Soft,true);
                for(int i=0;i<4;i++){int n=i;Button(65+i*109,389,100,47,Caps[i].ToString(),()=>{limit=n;Save();Rebuild();},i==limit);}
                Button(65,447,427,50,fullscreen?"Celá obrazovka":"Režim okna",ToggleFullscreen);
            }
            else Label(65,359,422,119,"Obnovovací frekvenci a rozlišení displeje řídí headset.",23,Soft);
            Button(65,509,427,50,s.UseTank?"Spotřeba vody zapnutá":"Voda bez omezení",TankMode);
            Button(65,580,427,55,"Zpět",()=>Back(),true);
        }
        void Brand(int x,int y)
        {
            for(int i=0;i<5;i++) Box(x+i*9,y+Mathf.Abs(2-i)*6,5,36-Mathf.Abs(2-i)*12,i>2?Blue:Ice);
            Label(x+57,y-4,212,44,"AURORA    /    07",22,Light,true);
        }
        void Profiles(int x,int y,int w)
        {
            int count=Application.isMobilePlatform?2:6;
            int width=count==2?(w-8)/2:(w-16)/3;
            for(int i=0;i<count;i++)
            {
                int n=i;
                Button(x+i%3*(width+8),y+i/3*54,width,46,StationMetrics.Profiles[i],
                    ()=>{demo.ConfigureGraphics(n);Save();Rebuild();},i==demo.Profile,19);
            }
        }
        void TankMode(){s.UseTank=!s.UseTank;Save();Rebuild();}
        string Clock(float hr){int t=Mathf.RoundToInt(hr*60)%1440;return $"{t/60:00}:{t%60:00}";}
        string Reservoir()=>s.UseTank?$"{s.Water*100:0.0} %":"Bez limitu";
        string Place()=>demo.City?"Plzeň  /  Republika":"Jezero  /  Šumava";
        void Tablet()
        {
            Box(0,0,1280,720,Ink);Box(0,0,1280,4,Blue);Box(0,4,269,716,0x0a192a);
            Brand(24,30);
            Live(307,21,334,50,Place,23,Soft);
            Live(648,21,175,50,()=>Clock(s.Hour)+"   SEČ",23,Light);
            Live(835,21,238,50,()=>"H₂O    "+Reservoir(),22,Ice);
            Button(1070,18,181,54,visitor.TabletOpen?"Zavřít   ×":"Aktivovat",visitor.ToggleTablet,false,22);
            Box(269,89,1011,1,Edge);
            for(int i=0;i<10;i++)
            {
                int n=i; int y=99+55*i;
                int tint=section==i?0x133b58:0x0a192a;
                var img=Box(10,y,249,51,tint);
                if(section==i) Box(10,y,4,51,Ice);
                Label(27,y,36,50,$"{i+1:00}",17,section==i?Ice:0x63849f,true);
                Label(66,y,189,50,Sections[i],22,section==i?Ice:Light,section==i);
                targets.Add(new Hit{rect=new Rect(10,y,249,51),press=()=>Rebuild(n),fill=img,normal=tint});
            }
            var lamp=Box(27,677,12,12,Ice);
            refresh.Add(()=>lamp.color=C(s.Empty||s.Storm?Gold:Ice));
            Live(51,658,217,46,()=>s.Empty?"CHYBÍ VODA":s.Frozen?"POZASTAVENO":s.Storm?"BOUŘKA":"V PROVOZU",18,Soft);
            Label(307,102,686,70,section==3?"Teplota a atmosféra":Sections[section],43,Light,true);
            Live(955,108,287,56,()=>s.Snow>.05f?"SNĚŽENÍ":s.Rain>.05f?"DÉŠŤ":s.Fog>.3f?"MLHA":s.Clouds>.5f?"OBLAČNO":"BEZE SRÁŽEK",19,Ice,TextAnchor.MiddleRight);
            if(section==0){Dashboard();return;}
            Box(306,181,935,431,Panel);
            Details();
        }
        void Card(int x,int y,int width,string name,Func<string> number,int tint=Light)
        {
            Box(x,y,width,122,Panel);
            Box(x,y,4,122,tint==Light?Blue:tint);
            Label(x+21,y+12,width-37,34,name,18,Soft,true);
            Live(x+21,y+43,width-29,63,number,38,tint);
        }
        void Dashboard()
        {
            Card(306,180,298,"TEPLOTA",()=>$"{s.Temperature:0.0} °C");
            Card(623,180,298,"SRÁŽKY",()=>$"{s.Rain*32:0.0} mm/h",Ice);
            Card(940,180,300,"VÍTR",()=>$"{s.Wind*25:0.0} m/s");
            Box(306,322,614,263,Panel);
            Label(330,334,260,40,"DOHLEDNOST",19,Soft,true);
            Live(626,333,262,40,()=>$"{s.Visibility:0} m",27,Ice,TextAnchor.MiddleRight);
            plot=Node("Dohlednost",337,391,549,142).gameObject.AddComponent<SignalPlot>();
            plot.Samples=history;plot.Head=head;
            Label(334,539,544,35,"−60 s",18,Soft);
            Label(334,539,544,35,"−30 s",18,Soft,false,TextAnchor.MiddleCenter);
            Label(334,539,544,35,"Teď",18,Soft,false,TextAnchor.MiddleRight);
            Box(940,322,300,263,Panel);
            wind=Node("Proudění",997,339,186,186).gameObject.AddComponent<SignalPlot>();
            wind.Compass=true;wind.Model=s;
            Live(945,525,288,46,()=>$"Proudění   {s.Bearing:0}°",22,Ice,TextAnchor.MiddleCenter);
            Quick();
        }
        void Quick()
        {
            Button(306,620,217,67,"Jasno",()=>{s.Clear();s.TargetTemperature=21;});
            Button(545,620,217,67,"Déšť",()=>{s.Clear();s.TargetTemperature=10;s.SetRain(.74f);s.TargetWind=.4f;});
            Button(784,620,217,67,"Sníh",()=>{s.Clear();s.TargetTemperature=-7;s.SetRain(.82f);s.TargetWind=.28f;});
            Button(1023,620,217,67,"Bouřka",()=>{if(!s.Storm){s.TargetTemperature=16;s.ToggleStorm();}},true);
        }
        void Details()
        {
            void Note(string text)=>Label(330,476,863,108,text,24,Soft);
            string Metric(double value)=>value>0?$"{value:0.00} ms":"Nedostupné";
            switch(section)
            {
                case 1:
                    Slider(0,"Intenzita srážek",()=>s.TargetRain,s.SetRain,()=>$"{32*s.TargetRain:0.0} mm/h");
                    Slider(1,"Rychlost větru",()=>s.TargetWind,v=>s.TargetWind=v,()=>$"{25*s.TargetWind:0.0} m/s");
                    Slider(2,"Směr proudění",()=>s.TargetBearing/360,v=>s.TargetBearing=v*360,()=>$"{s.TargetBearing:0}°");
                    Live(330,521,877,57,()=>s.Empty?"Nádrž je prázdná. Doplň vodu ze zdroje.":$"Déšť    {s.Liquid*32:0.0} mm/h          Sníh    {s.Snow*32:0.0} mm/h          Vzduch    {s.Temperature:0.0} °C",23,Soft);
                    break;
                case 2:
                    Slider(0,"Místní čas",()=>s.TargetHour/24,v=>s.TargetHour=v*24,()=>Clock(s.TargetHour));
                    Slider(1,"Hustota mlhy",()=>s.TargetFog,v=>s.TargetFog=v,()=>$"{s.TargetFog:P0}");
                    Slider(2,"Pokrytí oblohy",()=>s.TargetClouds,v=>s.TargetClouds=v,()=>$"{s.TargetClouds:P0}");
                    Live(330,524,870,48,()=>$"Aktuálně    {Clock(s.Hour)}          Dohlednost    {s.Visibility:0} m          Oblačnost    {s.Clouds:P0}",24,Soft);
                    string[] names={"Ráno","Poledne","Večer","Noc"};
                    float[] hours={7.1f,12,17.6f,22};
                    for(int i=0;i<4;i++){int j=i;Button(307+237*i,627,220,58,names[i],()=>s.TargetHour=hours[j]);}
                    return;
                case 3:
                    Slider(0,"Teplota vzduchu",()=>(s.TargetTemperature+20)/60,v=>s.TargetTemperature=v*60-20,()=>$"{s.TargetTemperature:0.0} °C");
                    Slider(1,"Oblačnost",()=>s.TargetClouds,v=>s.TargetClouds=v,()=>$"{s.TargetClouds:P0}");
                    Live(330,410,873,55,()=>$"Povrch     Vlhkost {s.Wetness:P0}          Sněhová pokrývka {s.Snowpack:P0}");
                    Note("Pod −1 °C srážky padají jako sníh. Při oteplení se sníh mění ve vodu. Déšť zvyšuje minimální oblačnost.");
                    break;
                case 4:
                    Label(332,209,815,55,"Čerpací stanice  /  01",33,Ice,true);
                    Label(332,274,840,120,"Zapni přívod ze zdroje nebo zvedni vzorek vody na pravé skříňce a přilož jej k nádrži. Náhradní vzorek je v zásuvce.",25);
                    Live(332,396,850,64,()=>demo.Pumping?$"Čerpání     {s.Water:P0}     /     12 % za sekundu":$"Stav vody    {s.Water:P0}");
                    Button(332,487,403,78,"Zapnout přívod",()=>demo.Pumping=s.Water<1,true);
                    Button(751,487,439,78,"Uzavřít přívod",()=>demo.Pumping=false);
                    break;
                case 5:
                    Label(332,214,830,51,"Zásobník srážek  /  180 l",33,Light,true);
                    Live(332,282,835,64,()=>$"{s.Water*180:0.0} l      /      Odběr {s.Flow*180:0.00} l/s",32);
                    Box(332,366,866,24,Edge);
                    var water=Box(332,366,865,24,Ice);
                    refresh.Add(()=>water.rectTransform.sizeDelta=new Vector2(865*s.Water,24));
                    Live(332,405,850,68,()=>s.Empty?"Nádrž prázdná":s.Flow>0?$"Výdrž při stálém odběru    {s.Water/s.Flow:0} s":"Bez odběru",24,Soft);
                    Button(332,501,410,66,s.UseTank?"Vypnout spotřebu":"Zapnout spotřebu",TankMode);
                    Button(758,501,437,66,"K vodnímu zdroji",()=>Rebuild(4),true);
                    break;
                case 6:
                    Label(332,212,838,61,"Pozorovací oblast",34,Light,true);
                    Button(332,305,416,93,"Plzeň  /  náměstí",()=>{demo.SetCity(true);Rebuild();},demo.City);
                    Button(764,305,432,93,"Jezero  /  lesy",()=>{demo.SetCity(false);Rebuild();},!demo.City);
                    Note("Stanice zachová nastavené počasí i vodu. Porovnej dohlednost v ulicích s výhledem přes jezero na vzdálené hřebeny.");
                    break;
                case 7:
                    Button(332,223,421,74,"Bouřková fronta",()=>{if(!s.Storm)s.ToggleStorm();});
                    Button(770,223,425,74,"Vichřice",()=>{s.TargetWind=1;s.TargetClouds=.85f;});
                    Button(332,318,421,74,"Vánice",()=>{s.TargetWind=.94f;s.SetRain(.96f);s.TargetTemperature=-12;s.TargetFog=.49f;});
                    Button(770,318,425,74,"Uklidnit počasí",s.Clear,true);
                    Live(332,412,870,57,()=>s.Empty?"Pro srážky doplň nádrž.":$"Výboje    {s.StrikeCount}        Vítr    {s.Wind*25:0.0} m/s        Mlha    {s.Fog:P0}");
                    Note("Blesky vyžadují bouřkovou frontu, silné srážky a vítr. Sleduj venkovní větrník a poslechni si zpožděný hrom.");
                    break;
                case 8:
                    Slider(0,"Rychlost času",()=>(s.Speed-.25f)/1.75f,v=>s.Speed=.25f+1.75f*v,()=>$"{s.Speed:0.00}×");
                    Button(332,323,421,64,s.Frozen?"Spustit simulaci":"Pozastavit",()=>{s.Frozen=!s.Frozen;Rebuild();});
                    Button(768,323,430,64,s.Instant?"Přechod okamžitý":"Přechod plynulý",()=>{s.Instant=!s.Instant;Rebuild();});
                    Button(332,405,421,64,"Obnovit stanici",visitor.ResetRoom);
                    Button(768,405,430,64,"Hlavní menu",visitor.Pause);
                    Note(visitor.VR?"Laser a spoušť ovládají tablet. Levá páčka slouží k pohybu, pravá k otočení. Úchopem zvedni vzorek.":"F otevře nebo zavře tablet. WASD slouží k chůzi, E k manipulaci se vzorky a V k výhledu.");
                    break;
                case 9:
                    var m=demo.Metrics;
                    string[] captions={"FPS","Čas snímku","CPU","GPU",m.MemoryLabel,"Draw calls","Aktivní objekty","Profil"};
                    Func<string>[] values={()=>m.Fps.ToString("0.0"),()=>Metric(m.Ms),()=>Metric(m.Cpu),()=>Metric(m.Gpu),()=>$"{m.Memory} MB",()=>m.Draws<0?"Nedostupné":m.Draws.ToString(),()=>m.Objects.ToString(),()=>StationMetrics.Profiles[demo.Profile]};
                    for(int k=0;k<8;k++){
                        int x=332+k%4*224,y=213+k/4*96;
                        Label(x,y,209,33,captions[k],20,Soft);
                        Live(x,y+32,221,43,values[k],25);
                    }
                    Label(332,415,870,34,"VYKRESLOVÁNÍ",18,Soft,true);
                    Profiles(332,462,864);
                    break;
            }
            Button(307,632,287,55,"Zpět na přehled",()=>Rebuild(0));
            Live(626,631,605,55,()=>s.Frozen?"Simulace pozastavena":s.Empty?"Doplň vodu ze zdroje":s.Instant?"Okamžité změny":"Plynulé změny",21,Soft,TextAnchor.MiddleRight);
        }
        public void PlaceMenu(Camera cam)
        {
            if(visitor.VR)
            {
                var facing=Q(0,cam.transform.eulerAngles.y,0);
                Vector3 eye=cam.transform.position;
                if(eye.y<.5f)eye.y=1.6f;
                menu.SetPositionAndRotation(eye+facing*V(.53f,-.08f,1.18f),facing);
                menu.localScale=Vector3.one*(1.9f/1280);
                return;
            }
            float width=2*Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*.5f)*Mathf.Min(cam.aspect,16f/9);
            menu.SetPositionAndRotation(cam.transform.position+cam.transform.forward,cam.transform.rotation);
            menu.localScale=Vector3.one*(width/1280);
        }
        public void Tick()
        {
            int target=visitor.VR?-1:visitor.InMenu?30:Caps[limit];
            if(Application.targetFrameRate!=target)Application.targetFrameRate=target;
            if(!visitor.InMenu && Time.time>=sample && !s.Frozen)
            {
                sample=Time.time+.5f;
                history[head]=s.Visibility/3600;
                head=(head+1)%history.Length;
                if(plot){plot.Head=head;plot.SetVerticesDirty();}
            }
            reveal=Mathf.Min(1,reveal+Time.unscaledDeltaTime*4.5f);
            float blend=Mathf.SmoothStep(0,1,reveal);
            fade.alpha=blend*(visitor.InMenu || visitor.TabletOpen?1f:.79f);
            page.anchoredPosition=new Vector2(0,-12*(1-blend));
            if(sweep)
            {
                sweep.rectTransform.anchoredPosition=new Vector2(0,-716*blend);
                sweep.color=new Color(.2f,.94f,1f,.57f*(1-blend));
                if(reveal>=1){sweep.gameObject.SetActive(false);sweep=null;}
            }
            if(Time.time>=nextRead)
            {
                nextRead=Time.time+.12f;
                if(wind)wind.SetVerticesDirty();
                foreach(var update in refresh)update();
            }
        }
        public Vector3 Point(float x,float y)=>root.TransformPoint(V(x-640,360-y,0));
        public bool Raycast(Ray ray,out float distance,out Vector2 pixel)
        {
            pixel=default;
            var plane=new Plane(-root.forward,root.position);
            if(!plane.Raycast(ray,out distance) || distance>5 || Vector3.Dot(ray.direction,root.forward)<.15f)return false;
            var p=root.InverseTransformPoint(ray.GetPoint(distance));
            pixel=new Vector2(p.x+640,360-p.y);
            return Mathf.Abs(p.x)<=640 && Mathf.Abs(p.y)<=360;
        }
        public bool Input(Vector2 p,bool edge,bool held)
        {
            if(frame==Time.frameCount)return false;
            if(!held)drag=null;
            Hit next=null;
            foreach(var item in targets)if(item.rect.Contains(p)){next=item;break;}
            if(next!=hover)
            {
                if(hover!=null)hover.fill.color=C(hover.normal);
                hover=next;
                if(next!=null)next.fill.color=C(next.normal==Ice?0x9ffff5:0x22547b);
            }
            if(edge && next!=null)
            {
                if(next.drag!=null)drag=next;
                else next.press();
            }
            if(drag!=null && held)drag.drag(Mathf.Clamp01((p.x-330)/862));
            return edge && next!=null;
        }
    }
}
