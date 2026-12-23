using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using static Tempest.RainTrial;

namespace Tempest
{
    public sealed partial class Station
    {
        const string Aqua="69E9F9", Gold="FFBF57", Mint="7CF5C2", White="F1F8FF", Ink="0C1B28", Steel="25394A";
        RectTransform hud,menu,normal;
        Text action,phase,litres,helpInput;
        Image navBack,tankIcon,tankBack;
        int lastHover=-1;
        float hoverTime;
        readonly Text[] readings=new Text[4];
        readonly int[] lastRead={-1,-1,-1,-1};
        readonly Image[] marks=new Image[7];
        Transform[] halos,tracks;
        Forge guideParts;
        float refresh,messageUntil;
        string message;
        float oldAspect;
        sealed class Key
        {
            public int id;
            public Rect area;
            public Image bg;
            public Text text;
            public bool menu;
            public int layer;
        }
        readonly List<Key> keys=new List<Key>();
        static readonly string[] Names={"Vodárna","Klima","Věž","Město","Rozvaděč","Radar","Dílna"};
        static readonly string[] Gesture={"Hadice  •  Přetáhni","Ventil  •  Táhni doprava","Pumpa  •  Stlač dolů","Teplota  •  Nahoru / dolů","Vlhkost  •  Táhni doprava","Mraky  •  Stáhni řetěz","Vítr  •  Nahoru / dolů","Výpusť  •  Stáhni páku","Náboj  •  Nahoru / dolů"};
        static Color Hue(string hex,float alpha=1){var c=Art.ColorOf(hex);c.a=alpha;return c;}
        RectTransform Block(Transform parent,float x,float y,float width,float height)
        {
            var t=new GameObject("Instrument",typeof(RectTransform)).GetComponent<RectTransform>();
            t.SetParent(parent,false);t.sizeDelta=new Vector2(width,height);t.anchoredPosition=new Vector2(x,y);
            return t;
        }
        Image Fill(Transform t,float x,float y,float w,float h,string hex,float alpha=1,int glyph=-1)
        {
            var img=Block(t,x,y,w,h).gameObject.AddComponent<Image>();img.raycastTarget=false;img.color=Hue(hex,alpha);
            if(glyph>=0)img.sprite=Panel.Glyph(glyph);
            else if(Mathf.Min(w,h)>10){img.sprite=Panel.Glyph(7);img.type=Image.Type.Sliced;img.pixelsPerUnitMultiplier=2.2f;}
            return img;
        }
        Text Write(Transform t,float x,float y,float w,float h,int size,string txt,string hex=White,bool left=false)
        {
            var l=Block(t,x,y,w,h).gameObject.AddComponent<Text>();
            l.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");l.fontSize=size;l.fontStyle=FontStyle.Bold;
            l.resizeTextForBestFit=true;l.resizeTextMaxSize=size;l.resizeTextMinSize=15;l.raycastTarget=false;
            l.alignment=left?TextAnchor.MiddleLeft:TextAnchor.MiddleCenter;
            l.color=Hue(hex);l.text=txt;
            return l;
        }
        Text KeyAt(RectTransform t,int id,float x,float y,float w,float h,string text,int size=23)
        {
            var key=new Key{id=id,area=new Rect(x-w/2,y-h/2,w,h),menu=t==menu,layer=t==menu?buildingLayer:-1};
            key.bg=Fill(t,x,y,w,h,Steel);
            key.text=Write(t,x,y,w-8,h-1,size,text); keys.Add(key);return key.text;
        }
        void CreateGuide()
        {
            var cv=new GameObject("Wayfinder",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();
            cv.renderMode=RenderMode.WorldSpace;cv.sortingOrder=10;hud=(RectTransform)cv.transform;
            hud.sizeDelta=new Vector2(1600,1000);
            normal=Block(hud,0,0,1600,1000);
            menu=Block(hud,0,0,1600,1000);
            cueBack=Fill(normal,0,419,654,110,Ink,.96f);
            phase=Write(normal,0,446,614,36,19,"",Aqua);
            action=Write(normal,0,409,632,46,30,"");
            for(int i=0;i<7;i++)marks[i]=Fill(normal,(i-3)*85,379,79,5,Steel);
            tankBack=Fill(normal,635,437,139,65,Ink,.96f);
            tankIcon=Fill(normal,599,437,35,35,Aqua,1,0);
            litres=Write(normal,656,437,89,52,24,"");
            KeyAt(normal,4,746,437,62,65,"?",31);
            navBack=Fill(normal,0,-439,954,82,Ink,.94f);
            KeyAt(normal,0,-374,-439,193,60,"Technika",22);
            KeyAt(normal,1,-187,-439,166,60,"Klima",22);
            KeyAt(normal,2,0,-439,193,60,"Věž",22);
            KeyAt(normal,16,187,-439,166,60,"Dílna",22);
            KeyAt(normal,3,374,-439,193,60,"Výtah",22);
            KeyAt(normal,17,465,437,151,64,xr?"Tablet":"T   Tablet",22);
            KeyAt(normal,89,-675,437,201,60,"Nápověda",22);
            KeyAt(normal,87,-675,-439,176,60,"M   Mapa",21);
            MakeTablet();
            menu.gameObject.SetActive(false);
            MakeMarkers();
        }
        void MakeMarkers()
        {
            guideParts=new Forge(transform);
            string[] labels={"TEPLOTA","VLHKOST","OBLAČNOST","VÍTR"};
            float[] xx={-1.09f,-.38f,.39f,1.1f};
            int[] colors={0xFFAA63,0x6CEBF7,0xE2EFFF,0xFFC55E};
            for(int i=0;i<4;i++)
            {
                var sign=guideParts.Part(labels[i],Origin(1)+new Vector3(xx[i],2.116f,-.216f));
                sign.Box(new Vector3(0,0,.026f),new Vector3(.546f,.211f,.06f),0x1C3344);
                sign.Box(new Vector3(0,0,-.013f),new Vector3(.519f,.188f,.022f),0x091A26);
                sign.Label(labels[i],new Vector3(0,.044f,-.028f),.044f,colors[i]);
                readings[i]=sign.Label("00 %",new Vector3(0,-.034f,-.029f),.076f,0xF5FCFF);
            }
            halos=new Transform[3];
            for(int i=0;i<3;i++)
            {
                var f=guideParts.Part("Target",Vector3.zero);halos[i]=f.Root;
                int col=i==0?0xFFCA55:i==1?0x6EFAFF:0xFFFFFF;
                f.Ring(Vector3.zero,Vector3.forward,1,.024f,col,true,52);
                for(int q=0;q<4;q++)
                {
                    Quaternion rot=Quaternion.Euler(0,0,q*90);
                    f.Box(rot*(Vector3.up*1.03f),new Vector3(.075f,.22f,.035f),col,true,rot);
                }
            }
            tracks=new Transform[9];
            for(int i=0;i<tracks.Length;i++)
            {
                var dot=guideParts.Part("Flow",Vector3.zero);tracks[i]=dot.Root;
                dot.Ball(Vector3.zero,Vector3.one*.026f,0x84FAFF,true);
            }
            MakeArc();BuildTrainer();BuildShell();BuildMonitor();MakeGlobe();
            guideParts.Finish();
        }
        void FitGuide()
        {
            if(!hud)return;
            oldAspect=Eye.aspect;
            if(!xr)
            {
                hud.SetParent(Eye.transform,false);
                hud.localRotation=Quaternion.identity;float offset=paused?.245f:.096f;hud.localPosition=Vector3.forward*offset;
                float scale=offset*2*Mathf.Tan(Eye.fieldOfView*Mathf.Deg2Rad*.5f)/1000f;
                hud.localScale=Vector3.one*scale*Mathf.Min(1,Eye.aspect/1.6f);
            }
            else
            {
                hud.SetParent(transform,false);
                Quaternion q=Quaternion.Euler(0,Eye.transform.eulerAngles.y,0);
                float dist=paused?.56f:closeUp?.47f:1.04f;
                hud.SetPositionAndRotation(Eye.transform.position+q*new Vector3(0,paused?-.073f:0,dist),q);
                hud.localScale=Vector3.one*(paused?.00078f:.00113f)*dist;
            }
        }
        int FindButton(Ray ray,out float d)
        {
            d=3;
            var plane=new Plane(-hud.forward,hud.position);
            if(!plane.Raycast(ray,out float dist))return -1;
            var p=(Vector2)hud.InverseTransformPoint(ray.GetPoint(dist));
            if(paused&&Mathf.Abs(Mathf.Abs(p.x)-568)<39&&Mathf.Abs(p.y-181)<57)
            {d=dist;return p.x<0?18:5;}
            foreach(var k in keys)
                if(Visible(k) && k.area.Contains(p)) {d=dist;return k.id;}
            if(GuideSteps && cueBack.enabled && !Calibrating && !paused && Mathf.Abs(p.x)<327 && Mathf.Abs(p.y-419)<55 && trial.Next>=0 && Zone[trial.Next]!=spot){d=dist;return 10;}
            return -1;
        }
        void Choose(int id)
        {
            if(id==0||id==2)
            {
                int back=id==0?4:5;
                int focus=GuideSteps&&trial.Next>=0?Zone[trial.Next]:-1;
                int zone=spot==id?back:spot==back?id:focus==back?back:id;
                Travel(zone);
            }
            else if(id<4) Travel(id);
            else if(id>=14&&id<=16)Travel(id-10);
            else if(id==4 || id==5) Pause(id==4);
            else if(id==11)Intro();
            else if(id==12 && training!=0)FinishIntro(true);
            else if(id==10)Travel(Recommended());
            else if(id==91)Travel(3);
            else Command(id);
        }
        int Recommended()=>Calibrating?2:trial.Next>=0?Zone[trial.Next]:trial.Guided&&trial.Task.Visit?3:spot==3?2:spot==2?3:2;
        void Notify(string msg){message=msg;messageUntil=Time.unscaledTime+2.2f;refresh=0;}
        void Mark(int which,int id,float pulse)
        {
            var t=halos[which];bool show=Hints && (which==2||GuideSteps||which==1&&(Held(id)||id==Socket&&Held(Hose))) && id>=0 && Zone[id]==spot && !paused;
            if(t.gameObject.activeSelf!=show)t.gameObject.SetActive(show);
            if(!show)return;
            float radius=id switch {Hose=>.175f, Socket=>.161f, Gate=>.277f, Moisture=>.245f, Release=>.31f,Door=>.41f,Wheel=>.354f,Crate=>.35f,_=>.158f};
            Vector3 face=trial.Point(id)-Face(spot)*Depth(id);
            if(which==1&&Portable(id))face=Origin(spot)+Rotate(spot,Target(id)-Vector3.forward*.07f);
            Vector3 line=Eye.transform.position-face;
            t.position=face+line.normalized*.087f;
            t.localScale=Vector3.one*radius*pulse;
        }
        string Prompt(int id)
        {
            return Hint(id);
        }
        void Guide()
        {
            if(!xr && Mathf.Abs(Eye.aspect-oldAspect)>.002f)FitGuide();
            int focus=trial.Next;
            int hot=-1,held=-1;
            foreach(var h in hands)
            {
                if(h.Hot>=0)hot=h.Hot;
                if(h.Held>=0)held=h.Held;
            }
            float now=Time.unscaledTime;
            Coach(now);
            PadFrame();
            tankIcon.enabled=tankBack.enabled=litres.enabled=!xr&&spot==0;
            Mark(0,(focus==Hose||Portable(focus))&&held==focus?-1:focus,1+.046f*Mathf.Sin(4.5f*now));
            Mark(1,focus==Hose?Socket:Portable(focus)?focus:Portable(held)?held:-1,trial.Nozzle==Port?.9f:1);
            Mark(2,Calibrating || hot==focus || held>=0?-1:hot,1);
            for(int i=0;i<tracks.Length;i++)
            {
                var marker=tracks[i];bool show=Hints && focus==Hose && spot==0 && !paused && trial.Nozzle!=Port;
                if(marker.gameObject.activeSelf!=show)marker.gameObject.SetActive(show);
                if(!show)continue;
                float k=Mathf.Repeat(i/9f+now*.36f,1);
                marker.position=Origin(0)+Vector3.Lerp(trial.Nozzle,Port,k)+new Vector3(0,.09f*Mathf.Sin(k*Mathf.PI),-.18f);
            }
            navBack.enabled=!Calibrating&&!xr;
            if(!paused)UpdateWatch(focus);
            if(now<refresh)return;
            refresh=now+.06f;
            for(int i=0;i<4;i++)
            {
                int n=trial.Sim.Dial[i];
                if(n!=lastRead[i]){lastRead[i]=n;readings[i].text=i==0?Forecast.Degrees(n)+" °C":n+" %";}
            }
            if(menu.gameObject.activeSelf!=paused){menu.gameObject.SetActive(paused);normal.gameObject.SetActive(!paused);}
            foreach(var k in keys)
            {
                bool vis=Visible(k);
                k.bg.enabled=k.text.enabled=vis;
                if(!vis)continue;
                int group=spot==4?0:spot==5?2:Nav(spot);
                bool selected=!paused&&k.id==group||paused&&(k.id==70+spot&&page==6||k.id==36||k.id==62||k.id==117||k.id==123||k.id==109||k.id==60&&trial.Failed);
                int where=focus<0?-1:Zone[focus];
                selected|=paused&&page==Index&&(k.id==160+sheet||k.id>=150&&k.id<160&&Forecast.Has(career.Found,sheet*10+k.id-150));
                bool next=GuideSteps&&focus>=0&&spot!=where&&
                    (!paused&&k.id==(where==4?0:where==5?2:Nav(where))||paused&&page==6&&k.id==70+where);
                bool hover=hands[0].Button==k.id || hands[1].Button==k.id;
                if(MissionStyle(k,hover))continue;
                if(paused&&TabStyle(k,hover))continue;
                k.bg.color=Hue(hover?White:next?Gold:selected?Aqua:Steel);
                k.text.color=Hue(hover || next || selected?Ink:White);
            }
            if(paused)
            {
                UpdateTablet();
                string Status(Hand hand)=>!hand.Active?"bez signálu":(hand.TrackedTrigger?"spoušť OK":"spoušť ?")+"   "+(hand.TrackedGrip?"úchop OK":"úchop ?");
                helpInput.text=xr?"L   "+Status(hands[0])+"      P   "+Status(hands[1]):"Mezerník tě přenese k dalšímu kroku.";
                return;
            }
            ChangeLabel(0,spot==0?"K rozvaděči":spot==4?"K vodě":"Technika");
            ChangeLabel(2,spot==2?"K radaru":spot==5?"K výpusti":"Věž");
            ChangeLabel(3,spot==3?"Další výhled":"Město");
            ChangeLabel(89,"F   Rada "+trial.HintLevel+"/3");
            bool needTravel=GuideSteps && focus>=0 && spot!=Zone[focus];
            phase.text=LocalRunning?"PŘÁNÍ MĚSTA    /    "+Civic.Goal(trial.LocalNeed):trial.Crisis?"SMĚNA   "+trial.Wave+"    /    "+Clock(trial.Respite>0?trial.Respite:trial.TimeLeft)+"    /    ŽIVOTY   "+trial.Lives:trial.Guided?trial.Task.Name.ToUpperInvariant()+"     /     "+Clock(trial.Remaining):
                (trial.Over?"VÝSLEDEK":"VOLNÁ HRA")+"    /    "+Forecast.Cities[level].ToUpperInvariant();
            action.text=now<messageUntil?message:DispatchText(focus);action.color=Hue(needTravel?Gold:White);
            bool prompt=training>0||LocalRunning&&Hints||now<messageUntil||held>=0||(!xr&&(trial.Guided||trial.Crisis))||
                Hints&&(hot>=0||trial.Assistance>=3||trial.Down||trial.Needed>=0||career.Order>=0||hands[0].Sector>=0||hands[1].Sector>=0||trial.Crisis&&trial.Respite<=0&&trial.TimeLeft>112);
            action.enabled=cueBack.enabled=prompt;
            phase.enabled=prompt&&(!xr||training>0);
            litres.text=Mathf.CeilToInt(trial.Sim.Water)+" l";
            for(int i=0;i<marks.Length;i++)
            {
                marks[i].enabled=training==0?LocalRunning||!xr&&(trial.Guided||trial.Crisis)&&trial.Progress>0:i<6;
                marks[i].rectTransform.anchoredPosition=new Vector2(training==0?(i-3)*85:(i-2.5f)*99,379);
                marks[i].rectTransform.sizeDelta=new Vector2(training==0?79:92,5);
                marks[i].color=Hue(i<(LocalRunning?trial.LocalProgress:trial.Progress)*7?Mint:Steel);
            }
            // One presentation surface. An active gesture temporarily replaces the
            // instruction. Passing the pointer over unrelated objects has no effect.
            if(now<messageUntil)return;
            if(training>0){TrainingText(focus);return;}
            if(!Hints||trial.Over)return;
            int hoverSite=hands[0].Sector>=0?hands[0].Sector:hands[1].Sector;
            if(lastHover!=hot){lastHover=hot;hoverTime=now+.34f;}
            string tip="";
            if(held==Hose)tip=trial.Nozzle==Port?"Pusť koncovku":"Přesuň hadici k hrdlu";
            else if(held==Gate)tip="Ventil   /   "+Mathf.RoundToInt(trial.Valve*100)+" %";
            else if(held>=Heat && held<=Blower)tip=readings[held-Heat].text;
            else if(Portable(held))tip=trial.Loose==Target(held)?"Pusť součástku":"Přetáhni do modrého kruhu";
            else if(held==Wheel)tip=trial.Site(trial.Sky.Target);
            else if(hoverSite>=0 && (!GuideSteps||focus!=Wheel))tip="Zaměřit   /   "+trial.Site(hoverSite);
            else if(hands[0].Button==91||hands[1].Button==91)tip="Výtahem do města";
            else if(hot>=0 && hot!=focus && !needTravel && now>hoverTime && trial.Allowed(hot))
                tip=hot<Gesture.Length?Gesture[hot]:Short(hot);
            if(tip.Length>0){action.text=tip;action.color=Hue(Mint);}
            else if(needTravel)action.text=(xr?(career.LeftHand?"X":"A"):"Mezerník")+"   /   "+action.text;
        }
    }
}
