using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

namespace Tempest
{
    public sealed partial class Station
    {
        const float WorldRadius=.27f, PinDepth=.295f;
        const int NextGold=0xFFBD32, ClearedMint=0x55EDB4, OpenBlue=0x68D8FC;
        static readonly Vector3 GlobeOrigin=new Vector3(1.43f,1.34f,-1.60f);
        static readonly Quaternion ForwardFace=Quaternion.Euler(12,30,0);
        static readonly int[] Coast={0x63D7B3,0xC4EBF5,0x8CBFB0,0xFFDE87,0x77BA78,0xB4D976,0xF5C273,0xC68A68,0x97EDFA,0xF49267};
        static readonly int[] Inlands={0x218776,0x78ABBE,0x729B87,0x43A270,0x356348,0x6B9946,0xC88B4C,0x795E54,0xADDBEA,0x9F473B};
        static readonly int[] Relief={0x579D72,0xF3FEFF,0xB8B585,0x8FBF76,0x7EA164,0xB5C668,0xF6DB8F,0xA97E70,0xE2F8FC,0xE16234};
        readonly Vector3[] globePins=new Vector3[10];
        readonly int[] pointing={-23,-23},pointedPin={-1,-1};
        Transform globeBase,planet,globeMark,globeCursor;
        readonly Transform[] clearedPins=new Transform[10],openPins=new Transform[10];
        readonly int[] globeDone=new int[10];
        readonly Transform[] screenSlats=new Transform[12];
        Text globeText,globeStatus;
        int globeLabel=-1,globeRegion=-1,grabbedPin=-1,globeLastFrame;
        int globeProgress=-1,globeFocus=-1,hoveredPin=-1;
        float hoverUntil;
        float planetYaw,planetTilt,zoomLevel=1,zoomTarget=1,rotationStart,tiltStart;
        float shutterAge=4,gearDistance;
        bool handGrab,draggingWorld;
        Vector3 pressPoint;
        Hand turning;
        RainTrial globeTrial;

        static Vector3 FromDegrees(float longitude,float latitude)
        {
            float phi=longitude*Mathf.Deg2Rad,theta=latitude*Mathf.Deg2Rad;
            float radius=Mathf.Cos(theta);
            return new Vector3(Mathf.Sin(phi)*radius,Mathf.Sin(theta),-Mathf.Cos(phi)*radius);
        }

        static void GlobeFace(Forge f,Vector3 a,Vector3 b,Vector3 c,Vector3 d,int color,bool lit=false)
        {
            if(Vector3.Dot(Vector3.Cross(b-a,c-a),a)>0)f.Quad(a,b,c,d,color,lit);
            else f.Quad(a,d,c,b,color,lit);
        }

        // Each archipelago shares its city index with the route on the tablet.
        void Ocean(Forge globe)
        {
            const int cols=48,rows=24;
            const float size=.264f;
            globe.Globe(size+.007f);
            for(int j=0;j<rows;j++)
            {
                float south=-87f+174f*j/rows,north=-87f+174f*(j+1)/rows;
                float equator=1-Mathf.Abs(south+north)/180;
                for(int i=0;i<cols;i++)
                {
                    float west=360f*i/cols,east=360f*(i+1)/cols;
                    float t=.55f*equator+.06f*Mathf.Sin(i*Mathf.PI/12+j*.6f);
                    int blue=0x0B304F+(Mathf.RoundToInt(t*26)<<8)+Mathf.RoundToInt(t*31);
                    GlobeFace(globe,FromDegrees(west,south)*size,FromDegrees(west,north)*size,
                        FromDegrees(east,north)*size,FromDegrees(east,south)*size,blue,true);
                }
            }
            var up=Vector3.up;
            for(int s=-1;s<2;s+=2)
                globe.Rod(up*(s*.262f),up*(s*.264f),.015f,0xC4EAF4,true,16);
            // Wider, quieter graticules remain legible on a moving headset.
            for(int k=-1;k<=1;k++)
            {
                float a=k*Mathf.PI/4;
                globe.Ring(up*(.2644f*Mathf.Sin(a)),up,.2644f*Mathf.Cos(a),.002f,
                    k==0?0x307086:0x245774,true,48);
            }
            for(int k=0;k<4;k++)
                globe.Ring(Vector3.zero,Quaternion.AngleAxis(45*k,up)*Vector3.right,.2644f,.002f,0x245774,true,48);
        }

        void Island(Forge f,int index)
        {
            Vector2 location=Coords[index];
            var d=FromDegrees(location.x,location.y);
            globePins[index]=d;
            var east=FromDegrees(location.x+90,0);
            var north=Vector3.Cross(east,d).normalized;
            const int segments=26;
            var rim=new Vector3[segments];
            for(int k=0;k<segments;k++)
            {
                float theta=k*Mathf.PI*2/segments;
                float w=.266f+.045f*Mathf.Sin(index*2.7f+theta*3)+.037f*Mathf.Cos(index*7.7f-theta*5)
                        +.021f*Mathf.Sin(index*1.72f+theta*9);
                rim[k]=w*(Mathf.Cos(theta)*east+Mathf.Sin(theta)*north*(.78f+.088f*Mathf.Cos(index)));
            }
            Vector3 V(int i,float scale,float radius)=>(d+rim[i%segments]*scale).normalized*radius;
            for(int i=0;i<segments;i++)
            {
                GlobeFace(f,V(i,1.22f,.266f),V(i+1,1.22f,.266f),V(i+1,1,.268f),V(i,1,.268f),0x298398,true);
                GlobeFace(f,V(i,1,.268f),V(i+1,1,.268f),V(i+1,.89f,.271f),V(i,.89f,.271f),Coast[index],true);
                GlobeFace(f,V(i,.89f,.271f),V(i+1,.89f,.271f),V(i+1,.57f,.275f),V(i,.57f,.275f),
                    i%5==1?Relief[index]:Inlands[index],true);
                GlobeFace(f,V(i,.57f,.275f),V(i+1,.57f,.275f),V(i+1,.13f,.277f),V(i,.13f,.277f),
                    i%3==0?Inlands[index]:Relief[index],true);
            }
            // The lock is part of the static island mesh. An unlocked city's
            // raised badge covers it without adding ten more renderers.
            var rotation=Quaternion.LookRotation(-d,Vector3.up);
            var pin=d*.282f;
            f.Rod(d*.267f,pin,.030f,0x0B2132,true,20);
            f.Ring(pin,d,.027f,.002f,0x7697A8,true,20);
            f.Ring(pin+d*.001f+north*.005f,d,.009f,.0022f,0xBED1DD,true,16);
            f.Box(pin+d*.003f-north*.006f,new Vector3(.026f,.018f,.004f),0xBED1DD,true,rotation);

            var clear=f.Part("Completed",d*PinDepth);
            clearedPins[index]=clear.Root;
            clear.Root.localRotation=rotation;
            Badge(clear,ClearedMint,false,true);
            var open=f.Part("Available",d*PinDepth);
            openPins[index]=open.Root;
            open.Root.localRotation=rotation;
            Badge(open,OpenBlue,false,false);
        }

        static void Badge(Forge f,int color,bool priority,bool completed)
        {
            const int ink=0x072236;
            var n=Vector3.back;
            float r=priority?.041f:.032f;
            f.Rod(-n*.014f,n*.001f,r+.004f,ink,true,24);
            f.Rod(-n*.001f,n*.004f,r,color,true,24);
            if(completed)
            {
                Vector3 p=new Vector3(-.005f,-.013f,-.006f);
                f.Rod(new Vector3(-.017f,-.001f,-.006f),p,.005f,ink,true,8);
                f.Rod(p,new Vector3(.017f,.012f,-.006f),.005f,ink,true,8);
                f.Ball(p,Vector3.one*.010f,ink,true);
                return;
            }
            // Forward triangle. The same symbol identifies replayable missions.
            f.Rod(n*.003f,n*.007f,r*.62f,ink,true,3);
            if(priority)f.Ring(Vector3.zero,n,.052f,.0038f,color,true,28);
        }

        void MakeGlobe()
        {
            var g=guideParts.Part("Meridian survey globe",GlobeOrigin);
            globeBase=g.Root;
            var globe=g.Part("Archipelagos",Vector3.zero,SurfaceId.Globe);planet=globe.Root;
            Ocean(globe);
            for(int i=0;i<Coords.Length;i++)Island(globe,i);
            var mark=globe.Part("Next mission",Vector3.zero,SurfaceId.None);
            globeMark=mark.Root;
            Badge(mark,NextGold,true,false);
            var cursor=globe.Part("Map cursor",Vector3.zero,SurfaceId.None);
            globeCursor=cursor.Root;
            cursor.Ring(Vector3.zero,Vector3.back,.045f,.0036f,0xFAFFFF,true,24);
            globeCursor.gameObject.SetActive(false);

            Vector3 Y=Vector3.up,Z=Vector3.forward;
            // The globe now stands on its own pedestal. Keep the entire
            // near hemisphere free, including the space below the equator.
            var foot=-Y*GlobeOrigin.y;
            var bearing=-Y*.392f;
            g.Rod(foot,foot+Y*.068f,.239f,0x1A2F3D,false,24);
            g.Rod(foot+Y*.068f,foot+Y*.099f,.178f,0x536571,false,24);
            g.Ring(foot+Y*.076f,Y,.18f,.005f,0x70F6DD,true,28);
            g.Rod(foot+Y*.099f,bearing-Y*.052f,.082f,0x203841,false,16);
            g.Rod(foot+Y*.135f,foot+Y*.169f,.087f,0xBC8248,false,16);
            g.Rod(bearing-Y*.076f,bearing-Y*.053f,.093f,0xBC8248,false,20);
            g.Rod(bearing-Y*.057f,bearing-Y*.005f,.124f,0x203841,false,24);
            g.Rod(bearing-Y*.015f,bearing,.132f,0x84959A,false,24);
            g.Ring(bearing+Y*.004f,Y,.099f,.006f,0x70F6DD,true,28);
            var toward=Quaternion.AngleAxis(30,Y)*-Z;
            // Mount the city name at the upper bearing, inside the same
            // comfortable glance as the island, not down beside the knees.
            var index=Y*.449f-toward*.088f;
            g.Rod(ForwardFace*Y*.376f,index,.018f,0x425969,false,12);
            var label=g.Part("Globe index",index);
            label.Root.localRotation=Quaternion.Euler(-8,30,0);
            label.Box(Vector3.zero,new Vector3(.480f,.139f,.036f),0x405D69);
            for(int s=-1;s<=1;s+=2)
                label.Box(new Vector3(.224f*s,0,-.031f),new Vector3(.006f,.078f,.003f),0x70F6DD,true);
            label.Box(-Z*.022f,new Vector3(.464f,.123f,.015f),0x061924,true);
            globeText=label.Label("",-Z*.036f+Y*.026f,.052f,0xF1FAFF);
            globeStatus=label.Label("",-Z*.036f-Y*.028f,.044f,NextGold);
            // Brass cradle around the back of the globe. The entire front is touchable.
            Vector3 prev=-Y*.386f;
            for(int i=1;i<=28;i++)
            {
                float a=i*Mathf.PI/28;
                Vector3 next=ForwardFace*(Mathf.Sin(a)*Z-Mathf.Cos(a)*Y)*.376f;
                g.Rod(prev,next,.009f,0xCB944E,false,7);
                prev=next;
            }
            g.Rod(prev-Y*.014f,prev+Y*.01f,.019f,0x597587,false,12);
            g.Rod(prev+Y*.009f,prev+Y*.031f,.013f,0xFFE0A4,true,10);
            globeBase.gameObject.SetActive(false);
            MakeScreens();
        }

        void MakeScreens()
        {
            for(int s=-1;s<=1;s+=2)
            {
                var rail=guideParts.Part(s>0?"Overhead shutter":"Sill shutter",new Vector3(0,2,1.095f));
                rail.Box(new Vector3(0,s*1.351f,0),new Vector3(6.78f,.094f,.137f),0x1B3441);
                rail.Box(new Vector3(0,s*1.356f,-.076f),new Vector3(6.79f,.033f,.025f),0x849498);
                for(int i=0;i<6;i++)
                {
                    var f=rail.Part("Roller slat",Vector3.zero);
                    screenSlats[i+(s>0?6:0)]=f.Root;
                    Vector3 c=new Vector3(0,.112f*s,-.022f);
                    f.Box(c+Vector3.forward*.022f,new Vector3(6.84f,.225f,.042f),0x142738);
                    f.Box(c,new Vector3(6.81f,.218f,.024f),i%2==0?0x405766:0x344D5F);
                    f.Box(c+new Vector3(0,s*.094f,-.016f),new Vector3(6.76f,.018f,.012f),0x778993);
                    for(int j=-2;j<=2;j++)
                    {
                        Vector3 seam=c+new Vector3(j*1.59f,-s*.007f,-.019f);
                        f.Box(seam,new Vector3(.042f,.189f,.021f),0x213847);
                        f.Rod(seam-Vector3.forward*.008f,seam-Vector3.forward*.022f,.013f,0xADBDC2,false,6);
                    }
                    if(i==0)
                    {
                        f.Box(new Vector3(0,s*.056f,-.04f),new Vector3(6.78f,.116f,.023f),0x10212F);
                        for(int j=-15;j<=15;j++)
                        {
                            var p=new Vector3(.213f*j,s*.063f,-.055f);
                            f.Box(p,new Vector3(.076f,.097f,.007f),0xE9A236,false,Quaternion.AngleAxis(25*s,Vector3.forward));
                        }
                        f.Box(new Vector3(0,s*.127f,-.038f),new Vector3(6.68f,.015f,.009f),0x74E8DC,true);
                    }
                    f.Root.gameObject.SetActive(false);
                }
            }
        }

        void OpenShutters()
        {
            shutterAge=0;
            MoveScreens(0);
            sounds.Mechanism("shutters",new Vector3(0,2.25f,1.13f));
        }

        void MoveScreens(float dt)
        {
            if(shutterAge>=2.02f)return;
            shutterAge+=dt;
            float slide=Mathf.SmoothStep(0,1,(shutterAge-.12f)/1.87f)*1.383f;
            // Each rigid louvre bends around its hinge when it reaches the roller.
            for(int k=0;k<screenSlats.Length;k++)
            {
                var blade=screenSlats[k];
                float s=k<6?-1:1;
                float y=slide+.224f*(k%6);
                bool shown=y<1.344f;
                if(shown!=blade.gameObject.activeSelf)blade.gameObject.SetActive(shown);
                if(!shown)continue;
                blade.localPosition=Vector3.up*(s*y);
                float bend=Mathf.Acos(Mathf.Clamp01((1.344f-y)/.224f))*Mathf.Rad2Deg;
                blade.localRotation=Quaternion.AngleAxis(s*bend,Vector3.right);
            }
        }

        int pendingIsland=-1;
        void ClearIsland()
        {
            if(pendingIsland<0)return;
            pendingIsland=globeLabel=-1;
            hoverUntil=0;
        }
        bool AimingAtGlobe(Ray aim)
        {
            if(!xr||spot!=2||!globeBase.gameObject.activeSelf||turning!=null)return false;
            Vector3 offset=GlobeOrigin-aim.origin;
            float along=Vector3.Dot(aim.direction,offset);
            return along>0&&along<3.4f&&(offset-aim.direction*along).sqrMagnitude<.106f;
        }
        int GlobeHand(Hand h)=>h==hands[0]?0:1;
        bool GlobeTarget(Hand h)=>spot==2&&training==0&&!paused&&h.Active&&
            (turning==h||Time.frameCount-pointing[GlobeHand(h)]<=1);

        int PinHit(Hand h,Ray ray,bool near,Vector3 finger,out float depth)
        {
            int best=-1,slot=GlobeHand(h);
            int previous=Time.frameCount-pointing[slot]<=1?pointedPin[slot]:-1;
            // Select the whole island, with a small release margin at its coast.
            float radius=(near?.094f:xr?.083f:.073f)*Mathf.Max(.93f,zoomLevel);
            float error=radius*radius;
            depth=0;
            for(int i=0;i<globePins.Length;i++)
            {
                Vector3 n=planet.TransformDirection(globePins[i]);
                Vector3 p=planet.position+n*(PinDepth*zoomLevel);
                float t=Vector3.Dot(ray.direction,p-ray.origin);
                // Raised badges are still visible a little beyond the sea's horizon.
                // Reject the far hemisphere without dropping pins at the silhouette.
                if(!near&&(t<0||Vector3.Dot(n,(ray.origin-p).normalized)<-.24f))continue;
                float delta=near?Mathf.Min((h.Palm-p).sqrMagnitude,(finger-p).sqrMagnitude)
                    :(ray.GetPoint(t)-p).sqrMagnitude;
                if(i==previous)delta*=.74f;
                if(delta>=error)continue;
                best=i;depth=t;error=delta;
            }
            return best;
        }

        static Vector3 GlobeDragPoint(Hand h,Ray ray,bool near,Vector3 centre)
        {
            if(near)return h.Palm;
            // Keep a fixed tangent plane throughout the drag, even beyond the silhouette.
            var plane=new Plane(ForwardFace*Vector3.back,centre);
            return plane.Raycast(ray,out float d)?ray.GetPoint(Mathf.Min(4.85f,d)):centre;
        }

        bool HandleGlobe(Hand h,Ray ray,bool down,bool pressed)
        {
            if(!globeBase || !globeBase.gameObject.activeSelf || transition>0)return false;
            Vector3 center=planet.position;
            float radius=WorldRadius*zoomLevel;
            var finger=xr&&h.Glove!=null?h.Glove.Point:h.Palm;
            bool near=turning==h?handGrab:xr && ((h.Palm-center).sqrMagnitude<(radius+.087f)*(radius+.087f)
                || (finger-center).sqrMagnitude<(radius+.044f)*(radius+.044f));
            if(xr&&turning!=h)
            {
                near=h.Reaches(SurfaceId.Globe,.022f);
                if(DirectOnly&&!near)return false;
            }
            float projection=Vector3.Dot(ray.direction,center-ray.origin);
            float miss=(center-ray.GetPoint(projection)).sqrMagnitude;
            float reach=(radius+.054f)*(radius+.054f);
            if(turning!=h && !near && (projection<0 || projection>4.75f || miss>reach))return false;
            int pin=PinHit(h,ray,near,finger,out float range);
            if(turning!=h && !near && pin<0 && miss>radius*radius)return false;
            int slot=GlobeHand(h);
            float depth=pin>=0?range-.014f:projection-Mathf.Sqrt(Mathf.Max(0,radius*radius-miss));
            if(turning!=h)
            {
                // In particular, never steal the charging lead from a nearer hand.
                int other=Pick(h,ray,out bool touched,out float dist);
                if(other>=0 && (touched||(!near&&dist<depth-.02f)))return false;
            }
            h.Hot=h.Sector=-1;
            pointing[slot]=Time.frameCount;
            pointedPin[slot]=pin;
            if(h.Line)
            {
                depth=Mathf.Clamp(depth,.024f,4.75f);
                var rotation=Quaternion.LookRotation(ray.direction);
                h.Line.SetPositionAndRotation(ray.GetPoint(depth*.5f),rotation);
                h.Tip.SetPositionAndRotation(ray.GetPoint(depth-.012f),rotation);
                h.Line.localScale=near?Vector3.zero:new Vector3(.0017f,.0017f,depth);
                h.Tip.localScale=near?Vector3.zero:Vector3.one;
            }
            if(turning!=null && turning!=h)return true;
            if(xr)
            {
                Vector2 stick=h.Device?.TryGetChildControl<Vector2Control>("thumbstick")?.ReadValue()??Vector2.zero;
                bool walkingStick=career.Smooth&&((h==hands[0])!=career.LeftHand);
                if(!walkingStick&&Mathf.Abs(stick.y)>.19f)
                {
                    zoomTarget+=stick.y*Time.unscaledDeltaTime*.62f;
                    if(turning==h)draggingWorld=true;
                }
            }
            else if(Mouse.current!=null)
            {
                float scroll=Mouse.current.scroll.ReadValue().y;
                if(Mathf.Abs(scroll)>.005f)zoomTarget+=Mathf.Sign(scroll)*.071f;
            }
            // Leave room for the raised mission badge inside the brass cradle.
            zoomTarget=Mathf.Clamp(zoomTarget,.84f,1.16f);
            if(pressed||turning==null&&near&&h.AcceptContact)
            {
                h.GripWindow=0;
                turning=h;handGrab=near;grabbedPin=pin;
                rotationStart=planetYaw;tiltStart=planetTilt;gearDistance=0;
                draggingWorld=false;
                pressPoint=GlobeDragPoint(h,ray,near,center);
                h.Pulse(.19f);
            }
            if(turning!=h)return true;
            globeLastFrame=Time.frameCount;
            Vector3 point=GlobeDragPoint(h,ray,handGrab,center);
            Vector3 delta=Quaternion.Inverse(ForwardFace)*(point-pressPoint);
            float displacement=delta.x*delta.x+delta.y*delta.y;
            float threshold=handGrab?.024f:xr?.037f:.021f;
            if(!draggingWorld && displacement>threshold*threshold)
            {
                draggingWorld=true;ClearIsland();
                sounds.Play("grab");
            }
            if(draggingWorld)
            {
                float gain=Mathf.Rad2Deg*(handGrab?1.55f:1.21f)/radius;
                if(displacement>0)delta*=Mathf.Max(0,1-threshold/Mathf.Sqrt(displacement));
                planetYaw=rotationStart-delta.x*gain;
                planetTilt=Mathf.Clamp(tiltStart+delta.y*gain,-84f,84f);
                float travelled=(planetYaw-rotationStart)+(planetTilt-tiltStart);
                if(Mathf.Abs(travelled-gearDistance)>27)
                {
                    h.Pulse(.09f);sounds.Play("ratchet");gearDistance=travelled;
                }
            }
            if(!down)
            {
                turning=null;
                int selected=grabbedPin>=0?grabbedPin:pin;
                if(!draggingWorld && selected>=0)
                {
                    h.Pulse(.42f);sounds.Play("press");
                    pendingIsland=selected;globeLabel=-1;refresh=0;
                    ShowGlobePlace(selected);
                }
                else if(draggingWorld)sounds.Play("latch");
                else if(!career.HideHints)Notify("Vyber ostrov. Tahem otáčej.");
            }
            return true;
        }

        void SetGlobeCourse(int completed)
        {
            ClearIsland();globeTrial=trial;globeRegion=level;
            globeProgress=completed;
            globeFocus=trial.Guided?level:Mathf.Clamp(StoryCity,0,globePins.Length-1);
            turning=null;pointing[0]=pointing[1]=-23;
            globeLabel=hoveredPin=-1;
            planetYaw=Coords[globeFocus].x;
            planetTilt=-Coords[globeFocus].y;
            zoomTarget=zoomLevel=1;
            var n=globePins[globeFocus];
            globeMark.localPosition=n*PinDepth;
            globeMark.localRotation=Quaternion.LookRotation(-n,Vector3.up);
            for(int i=0;i<globePins.Length;i++)
            {
                int cleared=CompletedIn(i);
                globeDone[i]=cleared;
                clearedPins[i].gameObject.SetActive(cleared==Career.PerCity);
                openPins[i].gameObject.SetActive(i!=globeFocus && cleared<Career.PerCity && Playable(i*Career.PerCity));
            }
            globeMark.gameObject.SetActive(globeDone[globeFocus]<Career.PerCity);
        }

        void ShowGlobePlace(int i)
        {
            if(globeLabel==i)return;
            globeLabel=i;
            globeText.text=Forecast.Cities[i];
            bool complete=globeDone[i]==Career.PerCity;
            bool available=Playable(i*Career.PerCity);
            int color=complete?ClearedMint:!available?0xBED1DD:i==globeFocus?NextGold:OpenBlue;
            string status=!available?"Zamčeno":complete?"Splněno 5/5":"Mise  "+globeDone[i]+" / 5";
            globeStatus.color=new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,255);
            globeStatus.text=pendingIsland==i?TabletKey+"   /   "+(available?"Mise":"Náhled"):status;
        }

        void GlobeTick(float dt)
        {
            MoveScreens(dt);
            bool ready=training==0 && career.Started;
            if(globeBase.gameObject.activeSelf!=ready)globeBase.gameObject.SetActive(ready);
            bool available=ready && !paused && spot==2 && transition<=0;
            if(!available || turning!=null&&(!turning.Active || globeLastFrame!=Time.frameCount))turning=null;
            if(!ready)return;
            int progress=career.Unlocked;
            if(globeTrial!=trial || globeRegion!=level || globeProgress!=progress)
                SetGlobeCourse(progress);
            zoomLevel=Mathf.MoveTowards(zoomLevel,zoomTarget,dt*.81f);
            planet.localScale=Vector3.one*zoomLevel;
            planet.localRotation=ForwardFace*Quaternion.AngleAxis(planetTilt,Vector3.right)*Quaternion.AngleAxis(planetYaw,Vector3.up);

            // Keep the label steady through small tracking gaps. While turning, ignore
            // other islands passing under the pointer and the second controller.
            bool dragging=turning!=null&&draggingWorld;
            int pin=-1;
            if(available&&!dragging)
            {
                for(int i=0;i<2;i++)
                    if(pointing[i]==Time.frameCount && pointedPin[i]>=0 && (turning==null||turning==hands[i]))
                    {
                        pin=pointedPin[i];
                        if(pin==hoveredPin)break;
                    }
                if(turning!=null&&grabbedPin>=0)pin=grabbedPin;
            }
            if(pin>=0)hoverUntil=Time.unscaledTime+.32f;
            else if(available&&!dragging&&Time.unscaledTime<hoverUntil)pin=hoveredPin;
            if(spot!=2)ClearIsland();
            if(pin<0&&available&&!dragging)pin=pendingIsland;
            if(pin!=hoveredPin || globeLabel<0)
            {
                hoveredPin=pin;
                globeCursor.gameObject.SetActive(pin>=0);
                if(pin>=0)
                {
                    globeCursor.localPosition=globePins[pin]*PinDepth;
                    globeCursor.localRotation=Quaternion.LookRotation(-globePins[pin],Vector3.up);
                    globeCursor.localScale=Vector3.one*(pin==globeFocus&&globeMark.gameObject.activeSelf?1.48f:1f);
                }
                ShowGlobePlace(pin>=0?pin:globeFocus);
            }
        }
    }
}
