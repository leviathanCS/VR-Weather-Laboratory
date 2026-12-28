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
        int lastHover=-1,assistedGrip=-1;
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
        static readonly string[] Names={"Vodárna","Klima","Věž","Město","Rozvaděč","Radar","Obchod"};
        static readonly string[] Gesture={"Hadice  •  Přetáhni","Ventil  •  Otoč doprava","Pumpa  •  Stlač dolů","Teplota  •  Nahoru / dolů","Vlhkost  •  Otoč kolem","Mraky  •  Stáhni řetěz","Vítr  •  Nahoru / dolů","Výpusť  •  Stáhni páku","Náboj  •  Nahoru / dolů"};
        readonly Dictionary<string,Color> guidePalette=new Dictionary<string,Color>();
        Color Hue(string hex,float alpha=1)
        {
            if(!guidePalette.TryGetValue(hex,out var c))guidePalette[hex]=c=Art.ColorOf(hex);
            c.a=alpha;
            return c;
        }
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
            l.resizeTextForBestFit=true;l.resizeTextMaxSize=size;l.resizeTextMinSize=Mathf.Min(size,18);l.raycastTarget=false;
            l.alignment=left?TextAnchor.MiddleLeft:TextAnchor.MiddleCenter;
            l.color=Hue(hex);l.text=txt;
            return l;
        }
        Text KeyAt(RectTransform t,int id,float x,float y,float w,float h,string text,int size=23)
        {
            var key=new Key{id=id,area=new Rect(x-w/2,y-h/2,w,h),menu=t==menu,layer=t==menu?buildingLayer:-1};
            key.bg=Fill(t,x,y,w,h,Steel);
            key.text=Write(t,x,y,w-12,h-4,t==menu?Mathf.Max(26,size):size,text); keys.Add(key);return key.text;
        }
        void CreateGuide()
        {
            var cv=new GameObject("Wayfinder",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();
            cv.renderMode=RenderMode.WorldSpace;cv.sortingOrder=10;hud=(RectTransform)cv.transform;
            hud.sizeDelta=new Vector2(1600,1000);
            normal=Block(hud,0,0,1600,1000);
            menu=Block(hud,0,0,1600,1000);
            cueBack=Fill(normal,0,419,654,110,Ink,.96f);
            phase=Write(normal,0,447,620,36,24,"",Aqua);
            action=Write(normal,0,408,630,46,34,"");
            for(int i=0;i<7;i++)marks[i]=Fill(normal,(i-3)*85,379,79,5,Steel);
            tankBack=Fill(normal,635,437,139,65,Ink,.96f);
            tankIcon=Fill(normal,599,437,35,35,Aqua,1,0);
            litres=Write(normal,656,437,89,52,24,"");
            KeyAt(normal,4,746,437,62,65,"?",31);
            navBack=Fill(normal,0,-439,954,82,Ink,.94f);
            KeyAt(normal,0,-374,-439,193,60,"Technika",22);
            KeyAt(normal,1,-187,-439,166,60,"Klima",22);
            KeyAt(normal,2,0,-439,193,60,"Věž",22);
            KeyAt(normal,16,187,-439,166,60,"Obchod",22);
            KeyAt(normal,3,374,-439,193,60,"Město",22);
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
            halos=new Transform[4];
            for(int i=0;i<halos.Length;i++)
            {
                var f=guideParts.Part("Target",Vector3.zero,SurfaceId.None);halos[i]=f.Root;
                int col=i==0?0xFFCA55:i==1?0x6EFAFF:i==3?0x6CFF9B:0xFFFFFF;
                f.Ring(Vector3.zero,Vector3.forward,1,i==3?.047f:.024f,col,true,52);
                if(i==3)
                {
                    // The check is above the part. Keep it readable from either
                    // bank of equipment, including the rear-facing breaker board.
                    f.Rod(new Vector3(-.32f,1.37f,0),new Vector3(-.081f,1.16f,0),.062f,col,true,6);
                    f.Rod(new Vector3(-.081f,1.16f,0),new Vector3(.316f,1.64f,0),.062f,col,true,6);
                    continue;
                }
                for(int q=0;q<4;q++)
                {
                    Quaternion rot=Quaternion.Euler(0,0,q*90);
                    f.Box(rot*(Vector3.up*1.03f),new Vector3(.075f,.22f,.035f),col,true,rot);
                }
            }
            tracks=new Transform[9];
            for(int i=0;i<tracks.Length;i++)
            {
                var dot=guideParts.Part("Flow",Vector3.zero,SurfaceId.None);tracks[i]=dot.Root;
                dot.Ball(Vector3.zero,Vector3.one*.026f,0x84FAFF,true);
            }
            MakeHintCase();MakeArc();BuildTrainer();BuildShell();BuildTrainingControls();BuildMonitor();MakeGlobe();BuildShop();
            guideParts.Finish();
        }
        // One instruction strip at a physical station, in its local frame.
        // Never use head yaw or distance to chase the player's line of sight.
        int hintBay=-1;
        Transform hintCase;
        void MakeHintCase()
        {
            var f=guideParts.Part("Instruction strip",Vector3.zero);
            hintCase=f.Root;
            f.Box(new Vector3(0,0,.033f),new Vector3(1.026f,.189f,.06f),0x324D5B);
            f.Box(new Vector3(0,0,.006f),new Vector3(1.004f,.17f,.015f),0x081824);
            for(int s=-1;s<=1;s+=2)
            {
                f.Box(new Vector3(s*.389f,-.094f,.115f),new Vector3(.04f,.148f,.061f),0x314B5C);
                f.Box(new Vector3(s*.389f,0,.085f),new Vector3(.04f,.039f,.105f),0x829BA0);
                f.Box(new Vector3(s*.487f,0,-.003f),new Vector3(.005f,.106f,.004f),0x60D6D1,true);
            }
            hintCase.gameObject.SetActive(false);
        }
        void AnchorHint()
        {
            hintBay=spot;
            const float size=.00145f;
            Vector3 position=Origin(spot)+Rotate(spot,spot switch {
                0=>new Vector3(0,2.355f,-.295f),
                1=>new Vector3(0,2.365f,-.272f),
                2=>new Vector3(-1.045f,2.344f,.252f),
                4=>new Vector3(0,2.35f,-.313f),
                5=>new Vector3(0,2.748f,.117f),
                6=>new Vector3(0,2.421f,-.644f),
                _=>Vector3.zero
            });
            Quaternion q=BayRotation(spot)*Quaternion.Euler(-9,spot==2?-25:0,0);
            hintCase.SetPositionAndRotation(position,q);
            hud.SetPositionAndRotation(position-q*new Vector3(0,419*size,.006f),q);
            hud.localScale=Vector3.one*size;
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
                if(!paused){AnchorHint();return;}
                Quaternion facing=Quaternion.Euler(0,Eye.transform.eulerAngles.y,0);
                float desired=career.FixedReach||career.Reach<=0?.49f:Mathf.Clamp(career.Reach,.405f,.53f);
                float dist=TabletDepth(facing,desired);
                Vector3 offset=facing*new Vector3(0,-.078f,dist);
                var rotation=ControllerLessonActive?facing:Quaternion.LookRotation(offset,Vector3.up);
                hud.SetPositionAndRotation(Eye.transform.position+offset,rotation);
                hud.localScale=Vector3.one*(ControllerLessonActive?.00084f:.00089f)*dist;
            }
            if(ReadingReceipt)tabletSeat=hud.position;
        }
        int FindButton(Ray ray,out float d)
        {
            d=3;
            if(ReceiptBusy)return -1;
            var plane=new Plane(-hud.forward,hud.position);
            if(!plane.Raycast(ray,out float dist))return -1;
            var p=(Vector2)hud.InverseTransformPoint(ray.GetPoint(dist));
            if(paused&&!ControllerLessonActive&&Mathf.Abs(Mathf.Abs(p.x)-568)<39&&Mathf.Abs(p.y-181)<57)
            {d=dist;return p.x<0?17:5;}
            // Accept a near miss of about 4 mm in a tablet gutter. Never let a
            // neighbour's expanded bounds steal a hit on the actual key.
            int nearest=-1;
            float best=xr&&paused?81f:0;
            foreach(var k in keys)
            {
                if(!Visible(k))continue;
                if(k.area.Contains(p)){d=dist;return k.id;}
                if(best==0)continue;
                float dx=Mathf.Max(0,Mathf.Abs(p.x-k.area.center.x)-k.area.width*.5f);
                float dy=Mathf.Max(0,Mathf.Abs(p.y-k.area.center.y)-k.area.height*.5f);
                float gap=dx*dx+dy*dy;
                if(gap<best){best=gap;nearest=k.id;}
            }
            if(nearest>=0){d=dist;return nearest;}
            if(!xr && GuideSteps && cueBack.enabled && !Calibrating && !paused && Mathf.Abs(p.x)<327 && Mathf.Abs(p.y-419)<55 && trial.Next>=0 && Zone[trial.Next]!=spot){d=dist;return 10;}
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
            else if(id==16)VisitShop();
            else if(id>=14&&id<=15)Travel(id-10);
            else if(id==4 || id==5) Pause(id==4);
            else if(id==11){if(!InProgress)Intro();}
            else if(id==12 && trial.RepairLesson)FinishRepairLesson(true);
            else if(id==12 && trial.RadarLesson)SkipRadarLesson();
            else if(id==12 && training!=0){if(paused)OpenPage(-1);FinishIntro(true);}
            else if(id==10)Travel(Recommended());
            else Command(id);
        }
        int Recommended()=>Calibrating?2:trial.Next>=0?Zone[trial.Next]:trial.Guided&&trial.Task.Visit?3:spot==3?2:spot==2?3:2;
        void Notify(string msg){message=msg;messageUntil=Time.unscaledTime+2.2f;refresh=0;}
        void Mark(int which,int id,float pulse)
        {
            var t=halos[which];bool show=id>=0 && id!=RadarTarget && Zone[id]==spot && !paused &&
                (which==0?GuideSteps:which==1||which==3?Held(id)||id==Socket&&Held(Hose):Hints);
            if(t.gameObject.activeSelf!=show)t.gameObject.SetActive(show);
            if(!show)return;
            float radius=id switch {Market=>.148f,Hose=>.175f, Socket=>.161f, Gate=>.277f, Moisture=>.245f, Release=>.31f,Door=>.226f,Crate=>.35f,_=>.158f};
            Vector3 face=id==Market?(OnCounter&&shop==trial.Needed?ShopPoint(2):ShopSite(trial.Needed)):
                trial.Point(id)-Face(spot)*Depth(id);
            if((which==1||which==3)&&Portable(id))face=Origin(spot)+Rotate(spot,Target(id)-Vector3.forward*.07f);
            if(xr)
            {
                t.position=face-Face(spot)*.031f;
                t.rotation=BayRotation(spot);
                pulse=which==3?.91f:1;
            }
            else
            {
                Vector3 line=Eye.transform.position-face;
                t.position=face+line.normalized*Mathf.Min(.087f,line.magnitude*.19f);
            }
            if(which==3)t.rotation=Quaternion.LookRotation(Face(spot));
            t.localScale=Vector3.one*radius*pulse;
        }
        string Prompt(int id)
        {
            return Hint(id);
        }
        void Guide()
        {
            if(!xr && Mathf.Abs(Eye.aspect-oldAspect)>.002f)FitGuide();
            if(xr&&!paused&&hintBay!=spot){AnchorHint();refresh=0;}
            bool mounted=xr&&!paused&&spot!=3&&spot!=2&&!(spot==5&&instruments.CloseRadar)&&
                (!InStore||shop>=0||trial.Needed>=0);
            if(hintCase.gameObject.activeSelf!=mounted)hintCase.gameObject.SetActive(mounted);
            int focus=trial.Next;
            int hot=-1,held=-1;
            foreach(var h in hands)
            {
                if(h.Hot>=0&&(!xr||h.Active))hot=h.Hot;
                if(h.Held>=0)held=h.Held;
            }
            if(hot==Release&&trial.ReleaseTime<2.1f)hot=-1;
            float now=Time.unscaledTime;
            Coach(now);
            ShowDialBand(focus,held);
            PadFrame();
            tankIcon.enabled=tankBack.enabled=litres.enabled=!xr&&spot==0;
            // Keep a single actionable target. The next control lights up on release.
            bool atScale=dialBand&&dialBand.enabled&&IsDial(focus)&&
                (trial.Point(focus)-Eye.transform.position).sqrMagnitude<1.09f;
            Mark(0,held>=0||shopHand!=null||atScale?-1:focus,1+.025f*Mathf.Sin(3.2f*now));
            int dock=held==Hose?Socket:Portable(held)?held:-1;
            bool seated=dock==Socket?trial.Nozzle==Port:dock>=0&&trial.Loose==Target(held);
            Mark(1,seated?-1:dock,1);
            Mark(3,seated?dock:-1,.91f);
            Mark(2,training>0 || hot==focus && GuideSteps || held>=0 || atScale?-1:hot,1);
            for(int i=0;i<tracks.Length;i++)
            {
                var marker=tracks[i];bool show=!xr && held==Hose && spot==0 && !paused && trial.Nozzle!=Port;
                if(marker.gameObject.activeSelf!=show)marker.gameObject.SetActive(show);
                if(!show)continue;
                float k=Mathf.Repeat(i/9f+now*.36f,1);
                marker.position=Origin(0)+Vector3.Lerp(trial.Nozzle,Port,k)+new Vector3(0,.09f*Mathf.Sin(k*Mathf.PI),-.18f);
            }
            navBack.enabled=!Calibrating&&!xr;
            if(xr&&!paused)UpdateWatch();
            if(now<refresh)return;
            refresh=now+.06f;
            for(int i=0;i<4;i++)
            {
                int n=trial.Sensor(i);
                if(n!=lastRead[i]){lastRead[i]=n;readings[i].text=i==0?Forecast.Degrees(n)+" °C":n+" %";}
            }
            if(menu.gameObject.activeSelf!=paused)menu.gameObject.SetActive(paused);
            bool showGuide=!paused&&(!xr||mounted);
            if(normal.gameObject.activeSelf!=showGuide)normal.gameObject.SetActive(showGuide);
            foreach(var k in keys)
            {
                bool vis=Visible(k);
                k.bg.enabled=k.text.enabled=vis;
                if(!vis)continue;
                int group=spot==4?0:spot==5?2:Nav(spot);
                bool selected=!paused&&k.id==group||paused&&(k.id==70+spot&&page==6||k.id==36||k.id==62||k.id==117||k.id==123||k.id==109||k.id==60&&trial.Failed||k.id==201&&(!xr||lessonStep==7));
                int where=focus<0?-1:Zone[focus];
                selected|=paused&&page==Index&&(k.id==160+sheet||k.id>=150&&k.id<160&&Forecast.Has(career.Found,sheet*10+k.id-150));
                bool next=GuideSteps&&focus>=0&&spot!=where&&
                    (!paused&&k.id==(where==4?0:where==5?2:Nav(where))||paused&&page==6&&k.id==70+where);
                bool hover=hands[0].Button==k.id || hands[1].Button==k.id;
                if(paused && (RouteStyle(k,hover)||TicketStyle(k,hover)))continue;
                k.bg.color=Hue(hover?White:next?Gold:selected?Aqua:Steel);
                k.text.color=Hue(hover || next || selected?Ink:White);
            }
            if(paused)
            {
                UpdateTablet();
                if(page!=0)return;
                string Status(Hand hand)=>!hand.Active?"bez signálu":(hand.TrackedTrigger?"spoušť OK":"spoušť ?")+"   "+(hand.TrackedGrip?"úchop OK":"úchop ?");
                helpInput.text=xr?"L   "+Status(hands[0])+"      P   "+Status(hands[1]):"Mezerník   /   K dalšímu kroku";
                return;
            }
            ChangeLabel(0,spot==0?"K rozvaděči":spot==4?"K vodě":"Technika");
            ChangeLabel(2,spot==2?"K radaru":spot==5?"K výpusti":"Věž");
            ChangeLabel(3,spot==3?"Další výhled":"Město");
            ChangeLabel(89,trial.HintLevel>0&&Hints?"F   Skrýt radu":"F   Nápověda");
            bool guided=GuideSteps;
            bool needTravel=guided && focus>=0 && spot!=Zone[focus];
            if(training==0&&!xr)
            {
                string stage=trial.Assisted&&Hints&&focus>=0&&trial.StageCount>1?"    /    "+(trial.StageIndex+1)+" z "+trial.StageCount:"";
                string time=trial.Guided&&trial.Timed?"    /    "+Clock(Mathf.Ceil(trial.Remaining)):"";
                string title=trial.Over?(trial.Won?"Mise splněna":"Konec mise"):trial.Guided?trial.Task.Name:
                    trial.Playground?"Volná hra   /   "+Forecast.Cities[level]:career.Started?Forecast.Cities[level]:"Spuštění stanice";
                phase.text=title.ToUpperInvariant()+stage+time;
                phase.color=Hue(trial.Guided&&trial.Timed&&trial.Remaining<=30?Gold:Aqua);
            }
            else phase.color=Hue(Aqua);
            action.color=Hue(needTravel?Gold:White);
            bool prompt=!xr||InStore||training>0||PreparingDrill||trial.ShowRepair||trial.RadarLesson||
                waitingForMap||now<messageUntil||held>=0||focus==StopBar||trial.NeedsTrim||
                trial.Guided&&trial.AwaitingStop||guided&&focus>=0||Hints&&trial.Guided&&!trial.Over;
            // Keep the text stable when an idle hand passes another machine.
            // Live values belong on the dials and wrist display.
            if(xr)hot=-1;
            action.enabled=cueBack.enabled=prompt;
            phase.enabled=prompt&&(!xr||training>0||PreparingDrill||trial.ShowRepair||trial.RadarLesson||waitingForMap);
            int maxSize=xr?42:34;
            if(action.resizeTextMaxSize!=maxSize){action.fontSize=maxSize;action.resizeTextMaxSize=maxSize;}
            var centre=new Vector2(0,xr&&!phase.enabled?419:408);
            if(action.rectTransform.anchoredPosition!=centre)action.rectTransform.anchoredPosition=centre;
            if(litres.enabled)litres.text=Mathf.CeilToInt(trial.Sim.Water)+" l";
            bool showProgress=prompt&&(training>0||!xr&&trial.Guided&&trial.Progress>0);
            for(int i=0;i<marks.Length;i++)
            {
                marks[i].enabled=showProgress&&!(training>0&&xr);
                if(!marks[i].enabled)continue;
                if(training>0)
                {
                    int n=TrainingIndex(focus,held);
                    marks[i].color=Hue(i+1<n?Mint:i+1==n?Gold:Steel);
                }
                else marks[i].color=Hue(i<trial.Progress*7?Mint:Steel);
            }
            if(held!=assistedGrip)assistedGrip=-1;
            if(!prompt)return;
            if(PreparingDrill||trial.ShowRepair){RepairPrompt(held);return;}
            if(trial.RadarLesson && focus==RadarTarget && held<0){RadarPrompt();return;}
            if(waitingForMap && !InStore && held<0 && trial.Free && trial.Next<0)
            {
                phase.text=trial.AimConfirmed&&trial.Sky.Target==PracticeSite?"PŘÍSTAV ZAMĚŘEN":"STANICE PŘIPRAVENA";
                action.color=Hue(Mint);
                action.text=TabletKey+"   /   Otevři mapu misí";
                return;
            }
            // Keep the active gesture in view until release, even if the simulator
            // already considers the next instrument ready for input.
            if(now<messageUntil && held<0&&training==0&&focus!=StopBar){action.text=message;return;}
            if(training>0){TrainingText(focus,held);return;}
            if(InStore&&held<0)
            {
                if(!xr)
                {
                    phase.text=shop<0?"OBCHOD":Career.Modules[shop].ToUpperInvariant()+"    /    "+Career.Price[shop]+" kr.";
                    phase.color=Hue(Aqua);
                }
                action.color=Hue(shopHand==null?White:Mint);
                action.text=ShopPrompt();
                return;
            }
            if(held<0&&trial.NeedsTrim&&focus>=Heat&&focus<=Blower)
            {
                action.text=DispatchText(focus);action.color=Hue(Gold);return;
            }
            if(held==Release&&trial.ReleaseBlocked)
            {
                action.text=trial.ReleaseIssue??"Vrať páku a zkus znovu";action.color=Hue("FFA46C");return;
            }
            if(!Hints&&!GuideSteps||trial.Over){action.text=DispatchText(focus);return;}
            int hoverSite=HoverSite;
            if(lastHover!=hot){lastHover=hot;hoverTime=now+.34f;}
            string tip="";
            bool adjusting=false;
            if(held>=0&&trial.ReadyToRelease(held))tip=held==Release?"Spuštěno":held==StopBar?"Zastaveno":"Pusť úchop";
            else if(held==Door||held==Cover||held==Crate)tip="Zvedni ruku";
            else if(held==Cut||held==StopBar||held==Release||held==Pump)tip="Táhni dolů";
            else if(held==Ignition||held==Collar)tip="Otoč doprava";
            else if(held==Hose)tip=TransferHint(held);
            else if(held==Gate)tip="Ventil   /   "+Mathf.RoundToInt(trial.Valve*100)+" %";
            else if(held>=Heat && held<=Blower || held==Charge)
            {
                tip=held==Charge?trial.Sim.Dial[4]+" %":readings[held-Heat].text;
                if(trial.Assisted&&Hints&&held==focus)assistedGrip=held;
                // Keep both the live reading and the target visible in one place.
                // Don't reveal the next device until the player releases this one.
                if(trial.NeedsTrim&&held==focus)
                {
                    adjusting=true;
                    tip=trial.Sensor(held-Heat)+" %    •    "+trial.Advice;
                }
                else if(assistedGrip==held&&Hints&&trial.Assisted)
                {
                    adjusting=!InBand(held);
                    tip=adjusting?tip+"    •    "+(held==focus?trial.Advice:"K barevné rysce"):tip+"    /    Pusť úchop";
                }
            }
            else if(Portable(held))tip=TransferHint(held);
            else if(!xr&&hoverSite>=0 && (!GuideSteps||focus!=RadarTarget) && !needTravel)
                tip=trial.Site(hoverSite)+(trial.TargetSet&&trial.Sky.Target==hoverSite?"   /   Zaměřeno":"");
            else if(hot>=0 && (hot!=focus || !GuideSteps) && !needTravel && (!GuideSteps||focus<0) && now>hoverTime && trial.Allowed(hot))
                tip=hot<Gesture.Length?Gesture[hot]:Short(hot);
            if(tip.Length>0){action.text=tip;action.color=Hue(adjusting?Gold:Mint);}
            else action.text=(needTravel?(xr?(career.LeftHand?"X":"A"):"Mezerník")+"   /   ":"")+DispatchText(focus);
        }
    }
}
