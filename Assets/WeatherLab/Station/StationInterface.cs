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
        const int Ink=0xf5f2e8, Panel=0xfffefa, Tile=0xdde8e3, Edge=0xc6d4ce,
            Ice=0x106560, Light=0x143d3b, Soft=0x49635e, Gold=0xf6b443;
        static readonly string[] Sections={"Počasí","Obloha","Stanice","Měření"};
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

        int head,limit,section,frame=-1;
        float sample,nextRead,reveal;
        bool diagnostics,settings,started,fullscreen;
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
        public bool Back(){if(diagnostics){diagnostics=false;Rebuild();return true;}if(!settings)return false;settings=false;Rebuild();return true;}
        public void Rebuild(int tab=-1)
        {
            if(tab>=0)section=tab;
            if(page){page.gameObject.SetActive(false);UnityEngine.Object.Destroy(page.gameObject);}
            refresh.Clear();targets.Clear();hover=drag=null;
            plot=wind=null;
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
                diagnostics=settings=false;started=true;Tablet();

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
        Image Box(float x,float y,float w,float h,int tint,float radius=0)
        {
            var img=Node("Vrstva",x,y,w,h).gameObject.AddComponent<SurfaceShape>();
            img.Radius=radius;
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
            var img=Box(x,y,w,h,tint,16);
            Label(x+4,y-1,w-8,h,title,size,active?Ink:Light,true,TextAnchor.MiddleCenter);
            targets.Add(new Hit{rect=new Rect(x,y,w,h),press=press,fill=img,normal=tint});
        }
        void Slider(int i,string title,Func<float> value,Action<float> apply,Func<string> display)
        {
            int x=44+i%2*607, y=166+i/2*181;
            Box(x,y,585,160,Panel,21);
            Label(x+30,y+14,295,58,title,29,Light,true);
            Live(x+315,y+14,240,58,display,31,Ice,TextAnchor.MiddleRight);
            int start=x+42;
            const int span=501;
            Box(start,y+101,span,11,Edge,5);
            var active=Box(start,y+101,span,11,Ice,5);
            for(int j=0;j<=10;j++)Box(start+j*span/10,y+126,2,6,0xb7c7c1);
            var knob=Box(0,0,44,44,Gold,22);
            var center=Box(0,0,16,16,Light,8);
            refresh.Add(()=>{
                float pos=Mathf.Clamp01(value())*span;
                active.rectTransform.sizeDelta=new Vector2(pos,11);
                knob.rectTransform.anchoredPosition=new Vector2(start+pos-22,-y-85);
                center.rectTransform.anchoredPosition=new Vector2(start+pos-8,-y-99);
            });
            targets.Add(new Hit{rect=new Rect(start-24,y+64,span+48,88),drag=a=>{apply(a);nextRead=0;},fill=knob,normal=Gold});
        }
        void Mark(int x,int y)
        {
            Box(x,y,56,56,Ice,18);
            Box(x+23,y+9,21,21,Gold,12);
            Box(x+10,y+27,36,5,Ink,3);
            Box(x+16,y+37,23,4,Ink,2);
        }
        void MainMenu()
        {
            if(!settings)
            {
                Box(47,481,1186,187,Ink,32);
                Mark(87,519);
                Label(166,501,422,81,"Weather Lab",55,Light,true);
                Label(89,583,515,50,demo.City?"Plzeň   /   náměstí Republiky":"Šumava   /   u jezera",24,Soft);
                Button(610,530,258,84,started?"Pokračovat":"Vstoupit",visitor.Resume,true,30);
                Button(884,530,182,84,"Nastavení",()=>{settings=true;Rebuild();},false,24);
                Button(1082,530,120,84,"Konec",()=>Application.Quit(demo.Testing?99:0));
                Box(49,48,153,51,Ink,24);
                Label(49,48,153,51,"v"+Application.version,22,Ice,true,TextAnchor.MiddleCenter);
                return;
            }
            Box(151,54,978,612,Ink,29);
            Label(207,89,585,64,diagnostics?"Výkon stanice":"Nastavení",44,Light,true);
            Button(893,86,180,66,"Zpět",()=>Back(),true,24);
            Box(204,179,870,2,Edge);
            if(diagnostics)
            {
                var m=demo.Metrics;
                string Metric(double value)=>value>0?$"{value:0.00} ms":"—";
                string[] titles={"FPS","Čas snímku","CPU","GPU",m.MemoryLabel,"Vykreslení","Objekty","Profil"};
                Func<string>[] info={()=>m.Fps.ToString("0.0"),()=>Metric(m.Ms),()=>Metric(m.Cpu),()=>Metric(m.Gpu),()=>$"{m.Memory} MB",()=>m.Draws<0?"—":m.Draws.ToString(),()=>m.Objects.ToString(),()=>StationMetrics.Profiles[demo.Profile]};
                for(int i=0;i<8;i++){
                    int x=207+i%4*217,y=218+i/4*119;
                    Label(x,y,207,40,titles[i],23,Soft);
                    Live(x,y+47,207,48,info[i],28);
                }
                Label(207,478,860,48,"3D data © SITMP   •   © OpenStreetMap contributors   /   ODbL",22,Soft);
                Label(207,532,860,48,"Materiály   /   Poly Haven     •     Podrobnosti v souboru Licence.md",21,Soft);
                return;
            }
            Label(207,205,202,94,"Grafika",27,Light,true);
            Profiles(415,205,656);
            if(!visitor.VR)
            {
                Label(207,334,207,60,"Limit FPS",27,Light,true);
                for(int i=0;i<4;i++){int n=i;Button(415+i*166,335,158,56,Caps[i].ToString(),()=>{limit=n;Save();Rebuild();},i==limit);}
                Button(207,425,414,71,fullscreen?"Celá obrazovka":"Režim okna",ToggleFullscreen);
            }
            else Label(207,340,850,63,"Rozlišení a frekvenci určuje headset.",24,Soft);
            Button(646,425,426,71,s.UseTank?"Omezená zásoba vody":"Voda bez omezení",TankMode);
            Button(207,527,865,72,"Výkon a zdroje dat",()=>{diagnostics=true;Rebuild();});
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
        string Place()=>demo.City?"Plzeň":"Jezero  /  Šumava";
        void Tablet()
        {
            Box(0,0,1280,720,Ink);
            Mark(44,23);
            for(int i=0;i<4;i++)
            {
                int n=i;
                Button(143+219*i,19,207,65,Sections[i],()=>Rebuild(n),i==section,25);
            }
            Button(1060,19,176,65,visitor.TabletOpen?"Zavřít   ×":"Otevřít",visitor.ToggleTablet,false,23);
            Box(44,104,1192,2,Edge);
            Live(49,109,631,48,()=>Place()+"     /     "+Clock(s.Hour),23,Soft);
            Live(691,109,540,48,()=>s.Frozen?"Pozastaveno":s.Empty?"Chybí voda   /   otevři Stanici":
                s.Storm?"Bouřka":s.Snow>.05f?"Sněžení":s.Liquid>.05f?"Prší":s.Fog>.3f?"Mlha":s.Clouds>.5f?"Oblačno":"Bez srážek",23,Ice,TextAnchor.MiddleRight);
            switch(section)
            {
                case 0:
                    Slider(0,"Srážky",()=>s.TargetRain,s.SetRain,()=>$"{32*s.TargetRain:0.0} mm/h");
                    Slider(1,"Vítr",()=>s.TargetWind,v=>s.TargetWind=v,()=>$"{25*s.TargetWind:0.0} m/s");
                    Slider(2,"Teplota",()=>(s.TargetTemperature+20)/60,v=>s.TargetTemperature=v*60-20,()=>$"{s.TargetTemperature:0.0} °C");
                    Slider(3,"Směr větru",()=>s.TargetBearing/360,v=>s.TargetBearing=v*360,()=>$"{s.TargetBearing:0}°");
                    Label(48,533,800,50,"Rychlá volba",23,Soft,true);
                    Button(44,592,285,83,"Jasno",()=>{s.Clear();s.TargetTemperature=21;},false,27);
                    Button(345,592,285,83,"Déšť",()=>{s.Clear();s.TargetTemperature=10;s.SetRain(.74f);s.TargetWind=.4f;},false,27);
                    Button(646,592,285,83,"Sníh",()=>{s.Clear();s.TargetTemperature=-7;s.SetRain(.82f);s.TargetWind=.28f;},false,27);
                    Button(947,592,289,83,"Bouřka",()=>{if(!s.Storm){s.TargetTemperature=16;s.ToggleStorm();}},false,27);
                    break;
                case 1:
                    Slider(0,"Denní doba",()=>s.TargetHour/24,v=>s.TargetHour=v*24,()=>Clock(s.TargetHour));
                    Slider(1,"Mlha",()=>s.TargetFog,v=>s.TargetFog=v,()=>$"{s.TargetFog:P0}");
                    Slider(2,"Oblačnost",()=>s.TargetClouds,v=>s.TargetClouds=v,()=>$"{s.TargetClouds:P0}");
                    Slider(3,"Rychlost času",()=>(s.Speed-.25f)/1.75f,v=>s.Speed=.25f+1.75f*v,()=>$"{s.Speed:0.00}×");
                    Live(48,532,900,50,()=>$"Dohlednost    {s.Visibility:0} m",24,Soft);
                    string[] names={"Ráno","Poledne","Večer","Noc"};
                    float[] hours={7.1f,12,17.6f,22};
                    for(int i=0;i<4;i++){int j=i;Button(44+302*i,592,285,83,names[i],()=>s.TargetHour=hours[j],false,27);}
                    break;
                case 2:
                    Box(44,166,1192,194,Panel,21);
                    Label(78,180,480,56,"Zásoba vody",30,Light,true);
                    Live(78,238,551,52,()=>$"{s.Water*180:0} l   /   180 l      {s.Flow*180:0.00} l/s",27);
                    Box(78,308,510,14,Edge,7);
                    var water=Box(78,308,510,14,Ice,7);
                    refresh.Add(()=>water.rectTransform.sizeDelta=new Vector2(510*s.Water,14));
                    Button(656,204,258,72,"Doplnit vodu",()=>demo.Pumping=s.Water<1,true,25);
                    Button(934,204,265,72,"Zastavit",()=>demo.Pumping=false,false,25);
                    Live(660,286,539,46,()=>demo.Pumping?"Čerpám ze zdroje…":s.UseTank?"Lze doplnit i lahví z pravé zásuvky.":"Spotřeba vypnuta",21,Soft);
                    Button(44,386,286,73,"Plzeň",()=>{demo.SetCity(true);Rebuild();},demo.City,25);
                    Button(346,386,286,73,"Jezero",()=>{demo.SetCity(false);Rebuild();},!demo.City,25);
                    Button(650,386,286,73,s.Frozen?"Spustit":"Pozastavit",()=>{s.Frozen=!s.Frozen;Rebuild();});
                    Button(951,386,285,73,s.Instant?"Změny ihned":"Plynulé změny",()=>{s.Instant=!s.Instant;Rebuild();});
                    Button(44,492,587,76,"Obnovit stanici",visitor.ResetRoom);
                    Button(651,492,585,76,"Hlavní menu",visitor.Pause);
                    Label(50,589,1168,88,visitor.VR?"Namiř na posuvník a drž spoušť. Úchopem zvedneš láhev.":"F   Tablet          V   Výhled          E   Vzít předmět          Esc   Menu",23,Soft);
                    break;
                case 3:
                    Box(44,166,754,313,Panel,21);
                    Label(77,182,365,61,"Dohlednost",29,Light,true);
                    Live(470,182,289,61,()=>$"{s.Visibility:0} m",30,Ice,TextAnchor.MiddleRight);
                    plot=Node("Dohlednost",83,255,670,147).gameObject.AddComponent<SignalPlot>();
                    plot.Samples=history;plot.Head=head;
                    Label(80,411,662,47,"Před minutou",20,Soft);
                    Label(80,411,673,47,"Teď",20,Soft,false,TextAnchor.MiddleRight);
                    Box(821,166,415,313,Panel,21);
                    wind=Node("Proudění",927,184,204,204).gameObject.AddComponent<SignalPlot>();
                    wind.Compass=true;wind.Model=s;
                    Live(825,398,405,61,()=>$"Vítr    {s.Wind*25:0.0} m/s    {s.Bearing:0}°",24,Ice,TextAnchor.MiddleCenter);
                    Live(50,490,1180,59,()=>$"Vzduch    {s.Temperature:0.0} °C        Déšť    {s.Liquid*32:0.0} mm/h        Sníh na zemi    {s.Snowpack:P0}        Výboje    {s.StrikeCount}",24);
                    Button(44,591,280,82,"Vichřice",()=>{s.TargetWind=1;s.TargetClouds=.85f;});
                    Button(344,591,280,82,"Vánice",()=>{s.Clear();s.TargetWind=.94f;s.SetRain(.96f);s.TargetTemperature=-12;s.TargetFog=.49f;});
                    Live(655,578,565,107,()=>s.Snow>.02f?"Při oteplení sníh taje a povrch zůstává mokrý.":"Kapky vody v mlze rozptylují světlo a zkracují dohlednost.",22,Soft);
                    break;
            }
        }
        public void PlaceMenu(Camera cam)
        {
            if(visitor.VR)
            {
                var facing=Q(0,cam.transform.eulerAngles.y,0);
                Vector3 eye=cam.transform.position;
                if(eye.y<.5f)eye.y=1.6f;
                menu.SetPositionAndRotation(eye+facing*V(0,.01f,1.28f),facing);
                menu.localScale=Vector3.one*(1.9f/1280);
                return;
            }
            float width=2*Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*.5f)*Mathf.Min(cam.aspect,16f/9);
            menu.SetPositionAndRotation(cam.transform.position+cam.transform.forward,cam.transform.rotation);
            menu.localScale=Vector3.one*(width/1280);
        }
        public void Tick(bool photo=false)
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
            reveal=photo?1:Mathf.Min(1,reveal+Time.unscaledDeltaTime*4.5f);
            float blend=Mathf.SmoothStep(0,1,reveal);
            fade.alpha=blend;
            page.anchoredPosition=new Vector2(0,-12*(1-blend));
            if(photo || Time.time>=nextRead)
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
                if(next!=null)next.fill.color=C(next.normal==Ice?0x237e74:next.normal==Gold?0xffcd6e:0xf9cd7d);
            }
            if(edge && next!=null)
            {
                if(next.drag!=null)drag=next;
                else next.press();
            }
            if(drag!=null && held)drag.drag(Mathf.Clamp01((p.x-drag.rect.x-24)/(drag.rect.width-48)));
            return edge && next!=null;
        }
    }
}
