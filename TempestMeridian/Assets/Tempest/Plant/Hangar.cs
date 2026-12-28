using UnityEngine;
using System.Collections.Generic;

namespace Tempest
{
    /// <summary>Three continuous process bays on one level, with a clear east-west service aisle.</summary>
    public sealed class Hangar : MonoBehaviour
    {
        const int Ink=0x101C29, Joint=0x192A38, Gun=0x2A3F50, Blue=0x38556A, Slate=0x597387,
            Grey=0x8497A2, Panel=0xA7B8C0, Shell=0xC6D3D7, Steel=0xE2EAEC, White=0xEFFCFF,
            Cyan=0x30D5F9, Aqua=0xAEF5FF, Copper=0xB5582C, Orange=0xFF8936, Amber=0xFFB338,
            Mint=0x7DF2BF, DarkWater=0x116487, DarkHeat=0x7B3D25;
        static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
        static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);
        static Vector3 Polar(float angle) => V(Mathf.Cos(angle),Mathf.Sin(angle),0);
        const float Tau=2*Mathf.PI;
        Forge root;
        WorkshopArt materials;
        readonly Transform[] upgrades=new Transform[5];
        int rank=1;
        float burst, overload;
        bool venting;
        public void Evolution(int rank,float burst)
        {
            this.rank=Mathf.Clamp(rank,1,5);
            this.burst=Mathf.Clamp01(burst);
        }
        Transform ring, flywheel;
        readonly Transform[] fans=new Transform[2], gauges=new Transform[3];
        readonly Light[] workLights=new Light[3];
        readonly Color[] lampTint=new Color[3];
        readonly Transform[] leaves=new Transform[4], warning=new Transform[3], cogs=new Transform[6];
        readonly float[] gatePosition=new float[2], closeDelay=new float[2];
        readonly bool[] gateOpen=new bool[2];
        Transform locator;
        Vector3 viewer;
        int selectedZone=-1;
        Soundscape sounds;
        Mesh pipeMesh;
        Material glass;
        bool mains=true, emergency, received;
        float supply, pressure, distance, blackout, nextAlarm, rotorAngle, steamAge;
        static readonly int systemsID=Shader.PropertyToID("_TempestSystems"), flowID=Shader.PropertyToID("_Flow");
        float elapsed, rotation, rpm;

        public void Build()
        {
            if(root!=null) return;
            sounds=transform.parent ? transform.parent.GetComponentInChildren<Soundscape>() : null;
            materials=new WorkshopArt();
            root=new Forge(transform);
            for(int side=-1;side<=1;side++)
            {
                float half=side==0 ? 4 : 3;
                int tint=side==0 ? Mint : side<0 ? Cyan : Orange;
                var bay=root.Part(side==0 ? "03 • Observation gallery" : side<0 ? "01 • Reservoirs" : "02 • Heat exchangers",X*(side*7));
                Deck(bay,half,tint);
                Ceiling(bay,half,tint);
                Utilities(bay,side,tint);
                if(side==0)
                {
                    Panorama(bay);
                    Reactor(bay.Part("Induction core",V(0,1.98f,-6)));
                }
                else
                {
                    SidePanels(bay,side,tint);
                    ServiceLock(bay,side,tint);
                    if(side<0) Reservoirs(bay);
                    else Extractors(bay);
                    var gate=root.Part("Transfer gate "+(side<0?"01":"02"),X*(side*4));
                    Portal(gate,side,tint);
                    SlidingDoor(gate,side<0?0:1,tint);
                }
                Gearbox(bay,side);
                Beacon(bay,side);
                var lamp=Art.Node(transform,"Indirect work light",V(side*7,3.05f,-2.16f)).gameObject.AddComponent<Light>();
                lamp.type=LightType.Point;
                lamp.shadows=LightShadows.None;
                lamp.color=Art.ColorOf(side<0?"8DDFFF":side>0?"FFD9AB":"D9F6FF");
                lamp.range=4.4f;
                workLights[side+1]=lamp;
                lampTint[side+1]=lamp.color;
            }
            Levels(root);
            Routes(root);
            Facade(root);
            FeedLine(root);
            root.Finish();
            Tick(0,0,0);
        }

        public void Systems(Vector3 head,bool power,bool fault,float flow,int zone=-1)
        {
            viewer=transform.InverseTransformPoint(head);
            selectedZone=zone;
            if(received && mains!=power) sounds?.Play(power ? "restart" : "shutdown");
            if(fault && !emergency) nextAlarm=0;
            mains=power;
            emergency=fault;
            supply=Mathf.Clamp01(flow);
            received=true;
        }

        public void Tick(float dt,float power,float rain)
        {
            if(root==null) return;
            elapsed+=dt;
            for(int i=1;i<upgrades.Length;i++)
                if(upgrades[i].gameObject.activeSelf!=(i<rank))upgrades[i].gameObject.SetActive(i<rank);
            overload=Mathf.MoveTowards(overload,mains?burst:0,dt*1.25f);
            if(!venting && burst>.81f && mains) { steamAge=0;venting=true; }
            if(burst<.14f)venting=false;
            rpm=Mathf.MoveTowards(rpm,mains?Mathf.Clamp01(power):0,dt*.75f);
            blackout=Mathf.MoveTowards(blackout,mains?0:1,dt*(mains?1.38f:2.72f));
            rotation=Mathf.Repeat(rotation+dt*(6f*(1-blackout)+rpm*32f+overload*35f),360f);
            pressure=Mathf.MoveTowards(pressure,mains?supply:0,dt*.82f);
            sounds?.Pressure(pressure,overload);
            distance=Mathf.Repeat(distance+dt*(pressure*2.7f+overload*4.1f),120f);
            bool alarm=emergency || !mains;
            if(dt>0 && emergency && (nextAlarm-=dt)<=0f) { nextAlarm=4.8f; sounds?.Play("alarm"); }
            if(alarm) rotorAngle=Mathf.Repeat(rotorAngle+dt*151f,360f);
            float sweep=alarm?Mathf.Pow(.5f+.5f*Mathf.Cos(rotorAngle*2*Mathf.Deg2Rad),3):0;
            Shader.SetGlobalVector(systemsID,new Vector4(blackout,sweep,overload,(rank-1)*.25f));
            if(pressure>.025f || emergency || venting)
            {
                if(dt>0 && steamAge<=0) sounds?.Mechanism("steam",transform.TransformPoint(V(viewer.x<0?-8.97f:8.97f,2.1f,-.65f)));
                steamAge+=dt;
                if(steamAge>(emergency?3.7f:8.9f)) steamAge=0;
            }
            else steamAge=0;
            glass.SetVector(flowID,new Vector4(distance,pressure,steamAge,emergency||venting?1:0));
            UpdateGates(dt);
            // Front and rear desks share the aisle, so position alone cannot distinguish them.
            int spot=selectedZone;
            float mapX=spot==0 || spot==4 ? -.63f : spot==1 || spot==6 ? .63f :
                spot>=0 ? 0f : Mathf.Clamp(viewer.x/7f,-1,1)*.63f;
            float mapY=spot==3 ? 2.249f : spot>=4 ? 1.515f : spot>=0 ? 1.895f :
                1.933f+Mathf.Clamp((viewer.z+3.1f)*.19f,-.316f,.39f);
            locator.localPosition=V(.23f,mapY,mapX-.044f);
            ring.localRotation=Quaternion.AngleAxis(rotation,Z);
            flywheel.localRotation=Quaternion.AngleAxis(-3f*rotation,Z);
            for(int i=0;i<2;i++)
                fans[i].localRotation=Quaternion.AngleAxis((i==0?4f:-3f)*rotation,Z);
            for(int i=0;i<3;i++)
            {
                // Three independent float indicators in the vertical feed pipes.
                gauges[i].localPosition=V((i-1)*1.61f,1.43f+i*.21f+.16f*Mathf.Sin(elapsed*.84f+i*2.7f)+rain*.29f,.314f);
                workLights[i].intensity=(1f-.93f*blackout-.13f*overload*(1-blackout))*(1.65f+.64f*rpm+(i==0?.33f*rain:0))+sweep*1.25f;
                workLights[i].color=Color.Lerp(lampTint[i],new Color(1f,.087f,.024f),sweep);
                if(warning[i].gameObject.activeSelf!=alarm) warning[i].gameObject.SetActive(alarm);
                if(alarm) warning[i].localRotation=Quaternion.AngleAxis(rotorAngle,Y);
                var axis=V(i==0?-2.104f:i==2?2.104f:-2.53f,i==1?.317f:1.26f,i==1?.855f:.169f);
                float jitter=.0017f*rpm*Mathf.Sin(65f*elapsed+2*i);
                cogs[i*2].localPosition=axis+Y*jitter;
                cogs[i*2].localRotation=Quaternion.AngleAxis(rotation*4,Z);
                cogs[i*2+1].localRotation=Quaternion.AngleAxis(15-rotation*6,Z);
            }
        }

        void OnDestroy()
        {
            Shader.SetGlobalVector(systemsID,Vector4.zero);
            root?.Dispose();
            materials?.Dispose();
            if(pipeMesh) Destroy(pipeMesh);
            if(glass) Destroy(glass);
        }

        void SlidingDoor(Forge gate,int index,int tint)
        {
            for(int i=0;i<2;i++)
            {
                int s=i==0?-1:1;
                var panel=gate.Part("Sliding pressure door",V(0,0,-3+s*.749f));
                leaves[index*2+i]=panel.Root;
                // Two rigid leaves run inside the hollow bulkhead. Horizontal inspection slots
                // retain a sight line to the destination even while the doors are closed.
                panel.Box(V(0,.66f,0),V(.106f,1.30f,1.492f),Gun);
                panel.Box(V(0,2.38f,0),V(.106f,.94f,1.492f),Gun);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    panel.Box(V(0,1.61f,sign*.648f),V(.11f,.622f,.195f),Gun);
                    var n=X*sign;
                    panel.Box(V(.057f*sign,.695f,0),V(.029f,1.015f,1.29f),Grey);
                    panel.Box(V(.057f*sign,2.386f,0),V(.029f,.707f,1.29f),Slate);
                    panel.Box(V(.073f*sign,.503f,0),V(.012f,.177f,1.28f),tint);
                    panel.Box(V(.059f*sign,1.62f,-s*.686f),V(.019f,2.285f,.047f),tint,true);
                    // Pressed recesses, inspection-window seals and retaining hardware.
                    panel.Box(V(.077f*sign,2.389f,0),V(.014f,.436f,1.09f),Gun);
                    panel.Box(V(.084f*sign,2.386f,0),V(.008f,.405f,1.053f),Blue);
                    for(int edge=-1;edge<=1;edge+=2)
                    {
                        panel.Box(V(.066f*sign,1.611f,edge*.564f),V(.026f,.644f,.048f),Ink);
                        panel.Box(V(.081f*sign,1.611f,edge*.576f),V(.012f,.634f,.021f),Panel);
                        panel.Box(V(.076f*sign,1.611f+edge*.307f,0),V(.019f,.021f,1.143f),Grey);
                        for(int k=0;k<2;k++)
                        {
                            var rivet=V(.075f*sign,k==0?.686f:1.168f,edge*.591f);
                            panel.Rod(rivet,rivet+n*.009f,.023f,Joint,false,6);
                        }
                        for(int k=0;k<4;k++)
                            panel.Box(V(.088f*sign,2.386f,edge*(.186f+k*.079f)),V(.011f,.246f,.031f),Joint,false,Quaternion.AngleAxis(23*s,X));
                    }
                    for(int k=0;k<4;k++)
                        panel.Box(V(.091f*sign,2.388f+(k-1.5f)*.057f,0),V(.009f,.024f,.192f),k==0?tint:Grey,k==0);
                    for(int k=0;k<2;k++)
                    {
                        Vector3 d=V(sign*.081f,.937f,s*(k-.5f)*.281f);
                        Chevron(panel,d,s*Z,-s*sign*Y,.29f,White);
                    }
                    for(int k=-3;k<=3;k++)
                        Mark(panel,V(.077f*sign,.252f,.154f*k),V(.077f*sign,.364f,.154f*k+.098f),n,.065f,Joint);
                }
                panel.Box(V(0,1.417f,-s*.736f),V(.122f,2.818f,.031f),Ink);
                panel.Box(V(0,1.90f,0),V(.127f,.058f,1.31f),Ink);
                panel.Box(V(0,1.321f,0),V(.127f,.058f,1.31f),Ink);
            }
        }

        void UpdateGates(float dt)
        {
            for(int i=0;i<2;i++)
            {
                float x=i==0?-4:4, dx=Mathf.Abs(viewer.x-x), dz=Mathf.Abs(viewer.z+3);
                // Battery-backed safety release. A teleport or a tracked head inside the doorway
                // takes precedence over animation timing, including during a power failure.
                if(!mains || (dx<2.33f && dz<2.19f)) closeDelay[i]=.81f;
                else closeDelay[i]=Mathf.Max(0,closeDelay[i]-dt);
                bool open=closeDelay[i]>0;
                if(open!=gateOpen[i])
                {
                    gateOpen[i]=open;
                    if(received && dt>0) sounds?.Mechanism("door",transform.TransformPoint(V(x,1.45f,-3)));
                }
                gatePosition[i]=dx<.66f && dz<1.78f ? 1 :
                    Mathf.MoveTowards(gatePosition[i],open?1:0,dt*(open?2.45f:1.55f));
                float slide=.749f+1.49f*Mathf.SmoothStep(0,1,gatePosition[i]);
                leaves[i*2].localPosition=V(0,0,-3-slide);
                leaves[i*2+1].localPosition=V(0,0,-3+slide);
            }
        }

        void Blueprint(Forge f,Vector3 p)
        {
            var turn=Quaternion.LookRotation(-X,Y);
            f.Box(p,V(.016f,1.229f,1.977f),0x081D33,true);
            for(int k=-9;k<=9;k++)
                Mark(f,p+X*.010f+Z*(.101f*k)-Y*.581f,p+X*.010f+Z*(.101f*k)+Y*.581f,X,.0024f,0x17425A,true);
            for(int k=-5;k<=5;k++)
                Mark(f,p+X*.010f+Y*(.105f*k)-Z*.962f,p+X*.010f+Y*(.105f*k)+Z*.962f,X,.0024f,0x17425A,true);
            string[] names={"1  TECHNIKA","3  VĚŽ","2  KLIMA","5  ROZVADĚČ","6  RADAR","7  OBCHOD","4  MĚSTO"};
            for(int i=0;i<7;i++)
            {
                int col=i==6?0:i%3-1;
                int tint=i==6?White:col<0?Cyan:col>0?Orange:Mint;
                Vector3 c=p+Z*(col*.63f)+Y*(i==6?.393f:i<3?.014f:-.367f)+X*.012f;
                for(int s=-1;s<=1;s+=2)
                {
                    Mark(f,c+Z*.291f*s+Y*.151f,c+Z*.291f*s-Y*.151f,X,.011f,tint,true);
                    Mark(f,c+Y*.151f*s-Z*.291f,c+Y*.151f*s+Z*.291f,X,.011f,tint,true);
                }
                f.Label(names[i],c+X*.009f+Y*.042f,i==0||i==3?.076f:.09f,tint,turn);
                if(i==0)f.Label("VODA",c+X*.009f-Y*.063f+Z*.137f,.048f,Aqua,turn);
            }
            f.Label("PLÁN",p-Z*.64f+Y*.395f+X*.021f,.118f,White,turn);
            f.Rod(p+Z*.545f+Y*.395f+X*.020f,p+Z*.545f+Y*.395f+X*.025f,.036f,Amber,true,12);
            f.Label("TY",p+Z*.68f+Y*.395f+X*.021f,.093f,Amber,turn);
            f.Label("VÝTAH",p+Z*.019f+Y*.357f+X*.021f,.048f,White,turn);
            var marker=f.Part("Your location",Vector3.zero);
            marker.Rod(X*.02f,X*.026f,.036f,Amber,true,12);
            locator=marker.Root;
        }

        // Spring steel supports, flexible cable runs, and fluorescent tube housings.
        // Everything stays in the corresponding chamber's existing static mesh.
        static void Utilities(Forge f,int side,int tint)
        {
            for(int s=-1;s<=1;s+=2)
            {
                float extent=side==0?1.70f:1.90f;
                for(int j=0;j<2;j++)
                {
                    Vector3 roof=V(s*extent,3.396f,-1.315f-j*2.79f);
                    for(int k=-1;k<=1;k+=2)
                    {
                        Vector3 tube=roof+X*(k*.118f);
                        f.Rod(tube-Z*1.026f,tube+Z*1.026f,.034f,k<0?White:Aqua,true,8);
                        f.Rod(tube-Z*1.063f,tube-Z*.99f,.046f,Joint,false,8);
                        f.Rod(tube+Z*.99f,tube+Z*1.063f,.046f,Joint,false,8);
                        f.Box(roof+X*(k*.232f),V(.047f,.074f,2.1f),Steel);
                    }
                    for(int k=-2;k<=2;k++)
                        f.Box(roof-Y*.042f+Z*(.456f*k),V(.505f,.022f,.023f),Gun);
                }
                // A suspended cable tray runs over the service aisle, attached to the truss.
                float x=(side==0?3.19f:2.52f)*s;
                for(int wire=0;wire<3;wire++)
                {
                    Vector3 start=V(x-wire*.061f*s,3.49f,-5.75f);
                    for(int k=1;k<=12;k++)
                    {
                        float t=k/12f;
                        float fall=Mathf.Abs(Mathf.Sin(t*Mathf.PI*2));
                        var end=V(x-wire*.061f*s,3.49f-(.236f+wire*.053f)*fall,-5.75f+6.46f*t);
                        f.Rod(start,end,.024f,wire==1?tint:wire==2?Copper:Ink,false,7);
                        if(k%3==0)
                            f.Rod(end,end+(start-end).normalized*.08f,.032f,Joint,false,7);
                        start=end;
                    }
                }
                for(int k=0;k<3;k++)
                {
                    Vector3 a=V(x-.06f*s,3.454f,-5.75f+3.23f*k);
                    f.Box(a,V(.252f,.063f,.071f),Slate);
                    f.Rod(a,a+Y*.42f,.022f,Grey,false,8);
                }

                // Recessed plinth sockets feed paired braided supply lines. The left
                // opening in the tower is kept free for the passenger lift.
                if(side==0&&s<0)continue;
                for(int k=0;k<2;k++)
                {
                    var a=V((1.355f+.14f*k)*s,.032f,-1.68f);
                    var b=V((1.773f+.077f*k)*s,.041f,-.41f);
                    var tip=a;
                    for(int i=1;i<=10;i++)
                    {
                        float u=i*.1f;
                        Vector3 p=Vector3.Lerp(a,b,u)+Mathf.Sin(Mathf.PI*u)*V(.325f*s,.015f,.046f);
                        f.Rod(tip,p,.032f,k==0?Ink:Copper,false,8);
                        if(i==2 || i==7)f.Rod(tip,tip+(p-tip)*.44f,.039f,Slate,false,8);
                        tip=p;
                    }
                    f.Rod(a-Y*.029f,a+Y*.048f,.083f,Joint,false,8);
                    f.Rod(a+Y*.041f,a+Y*.073f,.067f,Steel,false,8);
                    f.Rod(b-Y*.038f,b+Y*.033f,.08f,Gun,false,8);
                }
                // Handrails protect a service recess without reducing the walkable aisle.
                if(side!=0)
                {
                    var a=V(s*2.245f,.09f,-1.912f);
                    var b=a+Z*.932f;
                    f.Box(a+Z*.468f-Y*.037f,V(.197f,.081f,1.138f),Joint);
                    foreach(var p in new[]{a,b})
                    {
                        f.Rod(p,p+Y*.39f,.033f,Amber,false,10);
                        f.Rod(p,p+Y*.083f,.06f,Steel,false,8);
                        f.Rod(p+Y*.115f,p+Y*.181f,.034f,Ink,false,10);
                    }
                    f.Rod(a+Y*.382f-Z*.031f,b+Y*.382f+Z*.031f,.036f,Amber,false,10);
                    f.Rod(a+Y*.213f,b+Y*.213f,.021f,Slate,false,8);
                }
            }
        }

        static void AwardPanel(Forge f,Vector3 p)
        {
            var turn=Quaternion.LookRotation(X,Y);
            f.Box(p,V(.047f,1.173f,1.991f),Ink);
            f.Box(p-X*.024f+Y*.418f,V(.021f,.23f,1.912f),Gun);
            f.Label("STUPEŇ STANICE",p-X*.046f+Y*.425f,.142f,White,turn);
            f.Box(p-X*.023f-Y*.362f,V(.028f,.037f,1.822f),Grey);
            for(int i=0;i<5;i++)
            {
                var socket=p+Z*((2-i)*.358f)-Y*.034f-X*.025f;
                f.Rod(socket,socket-X*.019f,.164f,Slate,false,12);
                f.Rod(socket-X*.021f,socket-X*.024f,.145f,Joint,false,12);
                f.Box(socket-Y*.244f,V(.031f,.028f,.248f),Blue);
            }
            f.Label("02    /    KLIMA",p-X*.041f-Y*.465f,.121f,Orange,turn);
        }

        void Levels(Forge f)
        {
            // Each tier adds a single rigid batch for all bays, including its enamel badge.
            for(int tier=0;tier<5;tier++)
            {
                var stage=f.Part("Refit "+(tier+1),Vector3.zero);
                upgrades[tier]=stage.Root;
                int finish=tier==0?0xCA8648:tier==1?Steel:tier==2?0xEBB645:tier==3?0x71DAEF:0xFFE599;
                var p=V(3.724f,1.924f,-.044f+(2-tier)*.358f);
                stage.Rod(p,p-X*.041f,.136f,finish,false,12);
                stage.Rod(p-X*.041f,p-X*.049f,.112f,Joint,false,12);
                stage.Box(p-Y*.244f-X*.008f,V(.028f,.028f,.238f),finish,true);
                for(int k=0;k<5;k++)
                {
                    float a=Tau*k/5;
                    var m=Y*Mathf.Cos(a)+Z*Mathf.Sin(a);
                    var normal=Z*Mathf.Cos(a)-Y*Mathf.Sin(a);
                    var c=p-X*.051f;
                    stage.Quad(c,c+m*.042f-normal*.031f,c+m*.098f,c+m*.042f+normal*.031f,finish,true);
                    stage.Quad(c,c+m*.042f+normal*.031f,c+m*.098f,c+m*.042f-normal*.031f,finish,true);
                }
                if(tier==0)continue;
                for(int room=-1;room<=1;room++)
                {
                    Vector3 center=X*(room*7);
                    int tint=room<0?Cyan:room>0?Orange:Mint;
                    for(int s=-1;s<=1;s+=2)
                    {
                        if(tier==1)
                        {
                            // Protective rail, recessed navigation LEDs and floor-edge catches.
                            var a=center+V(1.616f*s,.083f,-2.015f);
                            stage.Box(a,V(.391f,.151f,.103f),Gun);
                            stage.Box(a-Z*.054f,V(.281f,.064f,.015f),Panel);
                            stage.Box(a-Z*.065f,V(.224f,.031f,.011f),tint,true);
                            for(int k=0;k<4;k++)
                            {
                                var b=center+V(s*(1.341f+.496f*k),.007f,-3.912f);
                                stage.Box(b,V(.333f,.013f,.087f),Ink);
                                stage.Box(b+Y*.008f,V(.261f,.004f,.036f),tint,true);
                            }
                        }
                        if(tier==2)
                        {
                            if(room==0&&s<0)continue;
                            Vector3 a=center+V(s*1.805f,.11f,-1.087f);
                            stage.Rod(a-Y*.104f,a+Y*.042f,.157f,Ink,false,12);
                            stage.Rod(a-Y*.016f,a+Y*.068f,.145f,Panel,false,12);
                            stage.Rod(a,a+Y*.852f,.123f,Blue,false,14);
                            stage.Rod(a+Y*.662f,a+Y*1.16f,.098f,Steel,false,14);
                            stage.Rod(a+Y*.775f,a+Y*1.12f,.1f,tint,true,14);
                            for(int j=0;j<6;j++)
                            {
                                var v=a+Y*(.702f+.087f*j);
                                stage.Rod(v,v+Y*.042f,.142f,j==0 || j==5?Steel:Gun,false,12);
                            }
                            stage.Rod(a+Y*1.145f,a+Y*1.223f,.092f,Joint,false,12);
                            for(int j=0;j<3;j++)
                                stage.Box(a+Y*(.251f+j*.14f)-Z*.124f,V(.134f,.055f,.014f),tint,true);
                        }
                        if(tier==3)
                        {
                            for(int j=0;j<2;j++)
                            {
                                float x=room==0?3.41f:2.48f;
                                var a=center+V(x*s,2.947f,-1.457f-j*3.138f);
                                var b=a+V(-.708f*s,.416f,0);
                                stage.Box(a+Y*.506f,V(.111f,1.039f,.134f),Gun);
                                stage.Box(b+Y*.301f-X*(.811f*s),V(.076f,.625f,.102f),Slate);
                                Beam(stage,a,b,.194f,.159f,Z,Panel);
                                Beam(stage,a-Z*.083f,b-Z*.083f,.087f,.022f,Z,Joint);
                                Beam(stage,a-Z*.102f,b-Z*.102f,.041f,.014f,Z,tint,true);
                                Fastener(stage,a,-Z);
                                Fastener(stage,b,-Z);
                                stage.Box(b-X*s*.456f,V(.931f,.157f,.144f),Joint);
                                for(int k=0;k<5;k++)
                                    stage.Box(b-X*s*(.106f+.178f*k)-Y*.06f,V(.132f,.069f,.156f),Aqua,true);
                            }
                        }
                        if(tier==4)
                        {
                            // Final retrofit: ceramic fins and stacked luminous induction hoops.
                            Vector3 a=center+V(s*(room==0?2.952f:2.018f),2.72f,-.624f);
                            for(int j=0;j<3;j++)
                            {
                                var c=a+X*(s*.148f*j);
                                stage.Rod(c-X*.045f,c+X*.045f,.235f,Steel,false,16);
                                stage.Rod(c-X*.027f,c+X*.027f,.243f,tint,true,16);
                                stage.Box(c+Y*.716f,V(.086f,1.057f,.116f),Shell);
                            }
                            Vector3 finBase=center+V(s*(room==0?3.29f:2.30f),.254f,-.572f);
                            stage.Rod(finBase-Y*.249f,finBase+Y*2.351f,.083f,Gun,false,10);
                            stage.Rod(finBase-Y*.249f,finBase+Y*.018f,.151f,Ink,false,10);
                            stage.Rod(finBase-Y*.061f,finBase+Y*.091f,.123f,Steel,false,10);
                            for(int k=0;k<7;k++)
                            {
                                Vector3 pos=finBase+Y*(.884f+k*.197f)-Z*.034f;
                                stage.Box(pos,V(.182f,.118f,.289f),Shell,false,Quaternion.AngleAxis(-23,X));
                                stage.Box(pos-Z*.132f-Y*.059f,V(.127f,.031f,.033f),Aqua,true);
                            }
                        }
                    }
                }
            }
        }

        void Beacon(Forge bay,int side)
        {
            Vector3 p=V(side==0?2.605f:1.52f*side,2.53f,-.65f);
            bay.Rod(p+Y*.165f,p+Y*.278f,.05f,Steel,false,8);
            bay.Rod(p+Y*.094f,p+Y*.162f,.143f,Joint,false,16);
            bay.Rod(p-Y*.079f,p+Y*.095f,.095f,0x852727,false,16);
            bay.Rod(p-Y*.112f,p-Y*.078f,.125f,Gun,false,16);
            for(int i=0;i<4;i++)
            {
                Vector3 bar=p+V(.117f*Mathf.Cos(i*Tau/4),0,.117f*Mathf.Sin(i*Tau/4));
                bay.Rod(bar-Y*.085f,bar+Y*.104f,.008f,Steel,false,6);
            }
            var rotor=bay.Part("Emergency beacon",p);
            warning[side+1]=rotor.Root;
            rotor.Rod(-Y*.074f,Y*.093f,.099f,0xFF2718,true,16);
            for(int s=-1;s<=1;s+=2)
                rotor.Box(V(0,.01f,s*.099f),V(.085f,.146f,.017f),0xFFB36B,true);
        }

        void Gearbox(Forge f,int side)
        {
            var axis=V(side==0?-2.53f:side*2.104f,side==0?.317f:1.26f,side==0?.855f:.169f);
            var centre=axis+X*.152f;
            f.Box(centre+Z*.232f,V(1.02f,.59f,.27f),Gun);
            f.Box(centre+Z*.091f,V(.993f,.534f,.077f),Ink);
            for(int i=0;i<2;i++)
            {
                float radius=i==0?.213f:.142f;
                Vector3 a=axis+X*(i*.356f);
                var wheel=f.Part("Reduction wheel",a);
                cogs[(side+1)*2+i]=wheel.Root;
                int teeth=i==0?18:12;
                wheel.Rod(-Z*.031f,Z*.034f,radius-.016f,i==0?Grey:Amber,false,teeth);
                for(int k=0;k<teeth;k++)
                {
                    var r=Polar(k*Tau/teeth);
                    wheel.Box(r*(radius-.005f),V(.037f,.041f,.058f),i==0?Panel:Amber,false,Quaternion.LookRotation(Z,r));
                    if(k%3==0)
                        wheel.Rod(r*radius*.61f-Z*.039f,r*radius*.61f-Z*.031f,radius*.156f,Ink,false,8);
                }
                wheel.Rod(-Z*.057f,Z*.036f,.065f,Joint,false,10);
                wheel.Rod(-Z*.078f,-Z*.057f,.038f,Steel,false,6);
                wheel.Box(V(0,.066f,-.037f),V(.019f,.04f,.014f),White,true);
            }
        }

        // Two concentric, single-sided meshes share a transparent pass with steam billboards.
        // Water advection follows arc length, including both quarter-circle elbows.
        void FeedLine(Forge f)
        {
            const float top=2.87f, height=2.52f, x=8.97f, z=-.65f, bend=.35f;
            var v=new List<Vector3>(); var uv=new List<Vector4>(); var tris=new List<int>();
            var path=new List<Vector3>(); var tangent=new List<Vector3>();
            void Sample(Vector3 p,float angle)
            {
                path.Add(p); tangent.Add(V(Mathf.Cos(angle),-Mathf.Sin(angle),0));
            }
            Sample(V(-x,.384f,z),0);
            for(int i=0;i<=6;i++)
            {
                float t=i*Tau/24;
                Sample(V(-x+bend-bend*Mathf.Cos(t),height+bend*Mathf.Sin(t),z),t);
            }
            for(int i=6;i<=12;i++)
            {
                float t=i*Tau/24;
                Sample(V(x-bend-bend*Mathf.Cos(t),height+bend*Mathf.Sin(t),z),t);
            }
            Sample(V(x,.384f,z),Mathf.PI);
            const int segments=16;
            void Quad(int a,int b,int c,int d)
            {
                tris.Add(a);tris.Add(b);tris.Add(c);
                tris.Add(a);tris.Add(c);tris.Add(d);
            }
            for(int shell=0;shell<2;shell++)
            {
                float length=0;
                for(int i=0;i<path.Count;i++)
                {
                    if(i>0) length+=Vector3.Distance(path[i],path[i-1]);
                    for(int j=0;j<=segments;j++)
                    {
                        float a=Tau*j/segments;
                        var n=tangent[i]*Mathf.Cos(a)+Z*Mathf.Sin(a);
                        int k=v.Count;
                        v.Add(path[i]+n*(shell==0?.081f:.102f));
                        uv.Add(new Vector4(length,a,shell,n.y));
                        if(i>0 && j>0) Quad(k-segments-2,k-1,k,k-segments-1);
                    }
                }
            }
            for(int k=-6;k<=6;k++)
            {
                var p=V(k*1.397f,top,z);
                f.Rod(p-.057f*X,p+.057f*X,.138f,Joint,false,12);
                f.Rod(p-.025f*X,p+.025f*X,.149f,Steel,false,12);
                if(k%2==0) f.Rod(p+Y*.092f,p+Y*.97f,.024f,Slate,false,8);
            }
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 basePoint=V(s*x,0,z);
                f.Rod(basePoint,basePoint+.479f*Y,.139f,Gun,false,14);
                for(int i=0;i<3;i++)
                {
                    var p=basePoint+Y*(.423f+.968f*i);
                    f.Rod(p-Y*.056f,p+Y*.056f,.147f,Slate,false,12);
                    f.Rod(p-Y*.02f,p+Y*.02f,.157f,i==1?Amber:Steel,false,12);
                }
                var exhaust=basePoint+Y*2.055f;
                f.Rod(exhaust,exhaust+s*.254f*X,.067f,Steel,false,10);
                f.Rod(exhaust+s*.218f*X,exhaust+s*.302f*X,.082f,Gun,false,10);
                // The tower has its own pressure relief vents on either side of the lever.
                Vector3 relief=V(1.657f*s,.38f,-1.288f);
                f.Rod(relief-Y*.364f,relief,.071f,Slate,false,12);
                f.Rod(relief-Y*.154f,relief-Y*.064f,.079f,Amber,false,12);
                f.Rod(relief-Y*.041f,relief+Y*.114f,.085f,Joint,false,14);
                for(int band=0;band<3;band++)
                {
                    var a=relief+Y*(band*.049f);
                    f.Rod(a,a+Y*.019f,.098f,Steel,false,12);
                }
                for(int k=0;k<32;k++)
                {
                    int a=v.Count;
                    bool release=k>=18;
                    for(int j=0;j<4;j++)
                    {
                        v.Add(release?relief+Y*.126f:exhaust+s*.308f*X);
                        uv.Add(new Vector4(j==0 || j==3?-1:1,j<2?-1:1,release?3:2,release?(k-17.5f)*s/14:(k+.5f)*s/18));
                    }
                    Quad(a,a+1,a+2,a+3);
                    Quad(a,a+3,a+2,a+1);
                }
            }
            pipeMesh=new Mesh{name="Continuous pressure line"};
            pipeMesh.SetVertices(v); pipeMesh.SetUVs(0,uv); pipeMesh.SetTriangles(tris,0);
            pipeMesh.bounds=new Bounds(V(0,1.76f,z),V(20.3f,3.8f,2.4f));
            pipeMesh.UploadMeshData(true);
            glass=new Material(Resources.Load<Shader>("PlantGlass"));
            var node=Art.Node(transform,"Armoured glass and vent steam",Vector3.zero);
            node.gameObject.AddComponent<MeshFilter>().sharedMesh=pipeMesh;
            var renderer=node.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=glass;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=false;
        }

        static void Beam(Forge f,Vector3 a,Vector3 b,float width,float depth,Vector3 normal,int color,bool lit=false)
        {
            f.Box((a+b)*.5f,V(width,(b-a).magnitude,depth),color,lit,Quaternion.LookRotation(normal,b-a));
        }

        // Surface graphics are flat strips in the plane of the panel, including the floor arrows.
        static void Mark(Forge f,Vector3 a,Vector3 b,Vector3 normal,float width,int color,bool lit=false)
        {
            Vector3 w=Vector3.Cross(normal,b-a).normalized*(width*.5f);
            f.Quad(a-w,b-w,b+w,a+w,color,lit);
        }

        static void Fastener(Forge f,Vector3 p,Vector3 normal,float r=.026f)
        {
            // A recessed black washer with a six-sided bright zinc head.
            f.Rod(p-normal*.006f,p+normal*.006f,r*1.35f,Ink,false,8);
            f.Rod(p+normal*.005f,p+normal*.019f,r,Steel,false,6);
        }

        static void Facade(Forge f)
        {
            // Narrow weatherproof service skin. The quay and water begin at z=1.51.
            f.Box(V(0,4.104f,1.357f),V(20.24f,.236f,.252f),Joint);
            f.Box(V(0,4.191f,1.476f),V(20.23f,.077f,.044f),Grey);
            f.Box(V(0,.249f,1.418f),V(20.04f,.637f,.123f),Gun);
            f.Box(V(0,.559f,1.47f),V(20.07f,.045f,.055f),Slate);
            f.Box(V(0,3.682f,1.414f),V(7.83f,.592f,.064f),Joint);
            f.Box(V(0,3.432f,1.46f),V(7.72f,.046f,.026f),Mint,true);
            Digits(f,3,V(0,3.73f,1.46f),-X,Y,.35f,Mint);
            for(int s=-1;s<=1;s+=2)
            {
                int tint=s<0?Cyan:Orange;
                f.Box(V(s*3.812f,2,1.454f),V(.444f,4,.083f),Slate);
                f.Box(V(s*3.695f,2,1.489f),V(.051f,2.911f,.015f),Ink);
                for(int i=0;i<5;i++)
                {
                    float x=s*(4.617f+i*1.178f);
                    f.Box(V(x,2.266f,1.458f),V(1.148f,3.341f,.026f),i%2==0?Grey:Panel);
                    f.Box(V(x,2.787f,1.476f),V(.971f,1.701f,.021f),Joint);
                    for(int j=0;j<8;j++)
                        f.Box(V(x,2.08f+j*.194f,1.487f),V(.886f,.091f,.021f),Slate);
                    f.Box(V(x,1.731f,1.481f),V(1.124f,.093f,.028f),tint);
                    f.Box(V(x,.879f,1.481f),V(.979f,.311f,.028f),Gun);
                }
                for(int j=0;j<3;j++)
                {
                    Vector3 a=V(s*(6+j*1.31f),4.09f,.218f);
                    f.Box(a+Y*.31f,V(1.02f,.628f,1.41f),Gun);
                    f.Rod(a+Y*.50f,a+Y*(1.09f+.2f*j),.353f,Grey,false,12);
                    f.Rod(a+Y*.746f,a+Y*.855f,.367f,tint,false,12);
                    f.Rod(a+Y*(1.07f+.2f*j),a+Y*(1.17f+.2f*j),.425f,Joint,false,12);
                }
                for(int k=0;k<8;k++)
                    Mark(f,V(s*(.67f+.354f*k),3.607f,1.459f),V(s*(.84f+.354f*k),3.829f,1.459f),Z,.10f,Blue);
            }
        }

        static void Chevron(Forge f,Vector3 p,Vector3 direction,Vector3 across,float size,int color)
        {
            Vector3 tip=p+size*.341f*direction, depth=size*.238f*direction;
            Vector3 a=p-size*(.25f*direction+.5f*across), b=a+size*across;
            f.Quad(a,tip,tip-depth,a-depth,color,true);
            f.Quad(tip,b,b-depth,tip-depth,color,true);
        }

        // Stencilled numerals stay crisp at distance and share the corridor geometry batch.
        static void Digits(Forge f,int number,Vector3 p,Vector3 right,Vector3 up,float height,int color)
        {
            var n=Vector3.Cross(up,right);
            for(int i=0;i<2;i++)
            {
                int d=i==0 ? 0 : number;
                Vector3 center=p+right*((i-.5f)*height*.818f);
                Vector3 At(float x,float y) => center+(x*right+y*up)*height;
                void Bar(float x,float y,float a,float b)
                {
                    Vector3 u=At(x,y),v=At(a,b);
                    Vector3 cap=(v-u).normalized*(.032f*height);
                    Mark(f,u-cap,v+cap,n,.145f*height,color,true);
                }
                if(d==1)
                {
                    Bar(-.19f,.269f,.067f,.426f);
                    Bar(.081f,.45f,.081f,-.422f);
                    Bar(-.19f,-.426f,.276f,-.426f);
                    continue;
                }
                Bar(-.191f,.426f,.19f,.426f);
                Bar(.19f,.426f,.275f,.331f);
                Bar(.275f,.331f,.275f,.056f);
                Bar(-.186f,-.426f,.19f,-.426f);
                if(d==0)
                {
                    Bar(-.19f,.426f,-.275f,.331f);
                    Bar(-.275f,.331f,-.275f,-.335f);
                    Bar(-.275f,-.335f,-.19f,-.426f);
                    Bar(.275f,.06f,.275f,-.335f);
                    Bar(.275f,-.335f,.19f,-.426f);
                }
                else if(d==2)
                {
                    Bar(-.24f,.426f,-.16f,.426f);
                    Bar(.275f,.07f,-.195f,-.055f);
                    Bar(-.195f,-.055f,-.275f,-.135f);
                    Bar(-.275f,-.135f,-.275f,-.468f);
                    Bar(-.285f,-.426f,.27f,-.426f);
                }
                else
                {
                    Bar(.275f,.056f,.2f,0);
                    Bar(.2f,0,-.116f,0);
                    Bar(.2f,0,.275f,-.075f);
                    Bar(.275f,-.075f,.275f,-.335f);
                    Bar(.275f,-.335f,.19f,-.426f);
                }
            }
        }

        static void Deck(Forge f,float half,int tint)
        {
            // Solid floor below tight seams. No gap into the sky when leaning against a partition.
            f.Box(V(0,-.111f,-2.35f),V(half*2,.19f,7.3f),Ink);
            for(int x=-(int)half;x<half;x++)
                for(int k=0;k<7;k++)
                {
                    float z=-5.49f+k*1.04f;
                    int c=(x+k)%3==0 ? 0x4A6170 : 0x506776;
                    if(k==0 || k==6 || x==-half || x==half-1) c=0x364B5C;
                    f.Box(V(x+.5f,-.013f,z),V(.989f,.026f,1.028f),c);
                    for(int s=-1;s<=1;s+=2)
                    {
                        Vector3 a=V(x+.5f+.416f*s,.001f,z-.435f*s);
                        Mark(f,a-X*.032f,a+X*.032f,Y,.018f,Gun);
                    }
                }
            for(int s=-1;s<=1;s+=2)
            {
                float z=s==1 ? .99f : -5.68f;
                f.Box(V(0,.001f,z),V(half*2-.08f,.006f,.297f),Joint);
                for(int i=0;i<half*9;i++)
                    Mark(f,V(.219f*i-half+.15f,.006f,z-.098f),V(.219f*i-half+.15f,.006f,z+.098f),Y,.106f,Ink);
                Mark(f,V(-half,.008f,z-s*.153f),V(half,.008f,z-s*.153f),Y,.018f,Grey);
                Mark(f,V(s*1.95f,.007f,-2.12f),V(s*1.95f,.007f,.40f),Y,.049f,tint);
            }
            f.Box(V(0,.001f,-1.035f),V(3.66f,.011f,2.035f),Gun);
            // Contact shading at the edge of the inset plinth. The narrow dark lip sits deepest.
            for(int sign=-1;sign<=1;sign+=2)
                for(int j=0;j<3;j++)
                {
                    float x=sign*(1.841f+j*.027f);
                    Mark(f,V(x,.003f,-2.047f),V(x,.003f,-.027f),Y,.027f,j==0?0x192B38:j==1?0x2F4252:0x3B5263);
                }
            Mark(f,V(-1.79f,.008f,-2.008f),V(1.79f,.008f,-2.008f),Y,.032f,Steel);
            for(int i=-8;i<=8;i++)
                Mark(f,V(i*.182f,.009f,-2.06f),V(i*.182f+.072f,.009f,-2.154f),Y,.067f,Amber);
        }

        static void Routes(Forge f)
        {
            for(int s=-1;s<=1;s+=2)
            {
                int c=s<0?Cyan:Orange;
                var run=X*s;
                for(int line=0;line<2;line++)
                {
                    float z=line==0 ? -3.76f : -2.52f;
                    Vector3 a=V(s*1.12f,.012f,z), b=V(s*7.62f,.012f,z);
                    Mark(f,a,b,Y,.117f,Joint);
                    Mark(f,a+Y*.002f,b+Y*.002f,Y,.068f,c,true);
                }
                Mark(f,V(s*7.62f,.014f,-3.76f),V(s*7.62f,.014f,-2.53f),Y,.068f,c,true);
                for(int k=0;k<3;k++)
                    Chevron(f,V(s*(2.45f+k*.44f),.014f,-3.14f),run,-Z*s,.38f,c);
                Digits(f,s<0?1:2,V(s*5.25f,.015f,-3.14f),-s*Z,s*X,.52f,c);
                Mark(f,V(s*.685f,.014f,-5.34f),V(s*.685f,.014f,-2.24f),Y,.067f,Mint,true);
            }
            Digits(f,3,V(0,.014f,-4.75f),X,Z,.59f,Mint);
            for(int k=0;k<3;k++)
                Chevron(f,V(0,.016f,-3.66f+k*.48f),Z,X,.45f,Mint);
            // Mark the gap between the globe and the wall with the tower colour.
            for(int s=-1;s<=1;s+=2)
            {
                float x=2.55f+s*.43f;
                Mark(f,V(x,.012f,-2.31f),V(x,.012f,-.08f),Y,.058f,Joint);
                Mark(f,V(x,.014f,-2.31f),V(x,.014f,-.08f),Y,.026f,Mint,true);
                Chevron(f,V(2.55f,.015f,-1.92f+s*.153f),Z,X,.28f,Mint);
            }
        }

        static void Ceiling(Forge f,float half,int tint)
        {
            f.Box(V(0,4.102f,-2.35f),V(half*2,.204f,7.3f),Gun);
            for(int i=0;i<7;i++)
                f.Box(V(0,3.975f,.763f-1.04f*i),V(half*2-.09f,.055f,.99f),i%2==0?Blue:Slate);
            for(int s=-1;s<=1;s+=2)
            {
                float luminaireX=s*(half==3f ? 1.90f : 1.70f);
                for(int i=0;i<2;i++)
                {
                    Vector3 anchor=V((half-.47f-i*.24f)*s,3.705f,1.28f);
                    f.Rod(anchor,anchor-7.26f*Z,.085f,i==0?Grey:Blue,false,10);
                    for(int k=0;k<3;k++)
                    {
                        var p=anchor-Z*(.59f+k*2.64f);
                        f.Rod(p,p-Z*.126f,.107f,i==0?Amber:tint,false,10);
                    }
                }
                for(int j=0;j<2;j++)
                {
                    float z=-1.315f-j*2.79f;
                    f.Box(V(luminaireX,3.72f,z),V(.58f,.307f,2.27f),Joint);
                    f.Box(V(luminaireX,3.56f,z),V(.63f,.124f,2.36f),Grey);
                    f.Box(V(luminaireX,3.489f,z),V(.56f,.038f,2.23f),Ink);
                    for(int k=0;k<2;k++)
                        f.Box(V(luminaireX+(k-.5f)*.225f,3.457f,z),V(.171f,.045f,2.08f),k==0?White:Aqua,true);
                    for(int k=-1;k<=1;k++)
                        f.Box(V(luminaireX,3.424f,z+k*.71f),V(.536f,.028f,.033f),Gun);
                }
            }
            for(int j=0;j<3;j++)
            {
                float z=j==0?1.157f:.498f-j*2.78f;
                f.Box(V(0,3.90f,z),V(half*2,.108f,.204f),Joint);
                f.Box(V(0,3.511f,z),V(half*2,.097f,.216f),Ink);
                f.Box(V(0,3.454f,z),V(half*2,.041f,.249f),Slate);
                for(int i=0;i<half*3;i++)
                {
                    float x=-half+2f*i/3f;
                    Beam(f,V(x,i%2==0?3.53f:3.88f,z),V(x+.667f,i%2==0?3.88f:3.53f,z),.082f,.146f,Z,Gun);
                }
            }
        }

        static void Panorama(Forge f)
        {
            f.Box(V(0,.262f,1.316f),V(8,.682f,.18f),Joint);
            f.Box(V(0,.573f,1.22f),V(8,.141f,.407f),Slate);
            f.Box(V(0,.6385f,1.204f),V(8,.023f,.459f),Shell);
            f.Box(V(0,.52f,.998f),V(7.46f,.036f,.039f),Mint,true);
            f.Box(V(0,3.718f,1.298f),V(8,.624f,.224f),Gun);
            f.Box(V(0,3.46f,1.193f),V(7.95f,.12f,.33f),Panel);
            f.Box(V(0,3.376f,1.216f),V(7.90f,.058f,.306f),Ink);
            // Stepped extrusions, black gaskets and a sloped condensation drain.
            f.Box(V(0,.645f,1.311f),V(7.28f,.016f,.103f),Joint);
            f.Box(V(0,.648f,1.211f),V(7.28f,.017f,.039f),Grey);
            f.Box(V(0,.643f,1.041f),V(7.46f,.026f,.044f),Steel);
            f.Box(V(0,3.374f,1.064f),V(7.52f,.018f,.062f),Grey);
            f.Box(V(0,.595f,.983f),V(7.38f,.085f,.081f),Blue,false,Quaternion.AngleAxis(-23,X));
            for(int i=-3;i<=3;i++)
            {
                f.Box(V(i*1.012f,.28f,1.18f),V(.974f,.394f,.102f),Blue);
                f.Box(V(i*1.012f,.279f,1.126f),V(.828f,.267f,.014f),Gun);
                for(int j=-1;j<=1;j+=2)
                {
                    Fastener(f,V(i*1.012f+j*.367f,.289f,1.118f),-Z,.019f);
                    f.Box(V(i*1.012f+j*.265f,.278f,1.111f),V(.024f,.198f,.019f),Slate);
                }
                for(int k=-1;k<=1;k++)
                    f.Box(V(i*1.012f+k*.15f,.278f,1.115f),V(.101f,.169f,.048f),Joint);
            }
            for(int s=-1;s<=1;s+=2)
            {
                f.Box(V(s*3.804f,2,1.224f),V(.436f,4,.446f),Joint);
                f.Box(V(s*3.788f,2,.992f),V(.323f,3.985f,.237f),Shell);
                f.Box(V(s*3.682f,2,.854f),V(.069f,3.887f,.067f),Gun);
                f.Box(V(s*3.682f,2,.813f),V(.036f,2.03f,.032f),Mint,true);
                f.Box(V(s*3.862f,1.285f,.857f),V(.102f,.421f,.063f),Amber);
                // Raked inner jamb forms the quarter-light reveal without adding a centre mullion.
                Vector3 bottom=V(3.552f*s,1.123f,1.156f),top=V(3.458f*s,2.674f,1.156f);
                Beam(f,bottom,top,.143f,.324f,Z,Joint);
                Beam(f,bottom-.118f*Z,top-.118f*Z,.121f,.144f,Z,Grey);
                Beam(f,bottom-.198f*Z,top-.198f*Z,.077f,.025f,Z,Blue);
                Vector3 seal=V(-s*.083f,0,.088f);
                Beam(f,bottom+seal,top+seal,.046f,.076f,Z,Ink);
                for(int j=0;j<4;j++)
                    Fastener(f,Vector3.Lerp(bottom,top,.18f+.21f*j)-Z*.212f,-Z,.021f);
                for(int k=0;k<2;k++)
                {
                    Vector3 a=V(s*3.72f,k==0?1.19f:2.55f,1.195f);
                    Vector3 b=V(s*(k==0?3.08f:2.904f),k==0?.561f:3.458f,1.195f);
                    Beam(f,a,b,.40f,.346f,Z,Ink);
                    Beam(f,a-Z*.214f,b-Z*.214f,.27f,.119f,Z,Grey);
                    Beam(f,a-Z*.284f,b-Z*.284f,.105f,.034f,Z,Joint);
                    Beam(f,Vector3.Lerp(a,b,.2f)-Z*.306f,Vector3.Lerp(a,b,.8f)-Z*.306f,.043f,.026f,Z,Amber,true);
                    for(int j=0;j<2;j++)
                    {
                        Vector3 lug=Vector3.Lerp(a,b,j==0?.104f:.894f)-Z*.312f;
                        Beam(f,lug-(b-a)*.043f,lug+(b-a)*.043f,.245f,.043f,Z,Gun);
                        Fastener(f,lug-Z*.023f,-Z,.028f);
                    }
                }
                f.Box(V(s*2.246f,3.625f,1.134f),V(1.794f,.182f,.178f),Joint);
                f.Box(V(s*2.246f,3.608f,1.035f),V(1.585f,.063f,.047f),Aqua,true);
            }
            f.Box(V(0,3.683f,.926f),V(2.42f,.611f,.142f),Ink);
            f.Box(V(0,3.385f,.844f),V(2.37f,.039f,.028f),Mint,true);
            Digits(f,3,V(-.795f,3.674f,.842f),X,Y,.364f,Mint);
            f.Label("VĚŽ",V(.293f,3.694f,.826f),.306f,White);
        }

        void Portal(Forge f,int side,int tint)
        {
            // Door opening is exactly 3.0 by 2.85 metres. The rails sit beyond the clear aperture.
            f.Box(V(0,2,-5.25f),V(.186f,4,1.5f),Gun);
            f.Box(V(0,2,-.10f),V(.186f,4,2.80f),Gun);
            f.Box(V(0,3.43f,-3),V(.186f,1.14f,3.04f),Gun);
            f.Box(V(0,2.992f,-3),V(.430f,.266f,3.50f),Joint);
            f.Box(V(0,2.862f,-3),V(.441f,.022f,2.86f),Aqua,true);
            for(int j=-1;j<=1;j+=2)
            {
                float z=-3+j*1.656f;
                f.Box(V(0,1.441f,z),V(.429f,2.899f,.30f),Ink);
                f.Box(V(0,1.474f,z-j*.122f),V(.438f,2.712f,.046f),tint,true);
                f.Box(V(0,1.489f,z+j*.036f),V(.476f,2.687f,.135f),Grey);
                f.Box(V(0,.249f,z+j*.079f),V(.563f,.484f,.392f),Joint);
                f.Box(V(0,.368f,z+j*.063f),V(.573f,.097f,.349f),Amber);
            }
            for(int face=-1;face<=1;face+=2)
            {
                int sign=side*face;
                bool entry=face<0;
                var normal=sign*X;
                var right=sign*Z;
                int accent=entry?tint:Mint;
                int number=entry?(side<0?1:2):3;
                var board=V(0,3.221f,-3)+normal*.221f;
                f.Box(board,V(.099f,.668f,3.617f),Joint);
                f.Box(board+Y*.29f,V(.113f,.048f,3.55f),accent,true);
                Digits(f,number,board+normal*.055f-right*1.17f,right,Y,.422f,accent);
                f.Label(entry?(side<0?"TECHNIKA":"KLIMA  /  OBCHOD"):"VĚŽ",board+normal*.062f+right*.376f-Y*.014f,entry?(side<0?.294f:.203f):.347f,White,
                    Quaternion.LookRotation(-normal,Y));
                var plate=V(0,1.439f,-.044f)+normal*.123f;
                f.Box(plate,V(.068f,2.851f,2.237f),Panel);
                f.Box(plate+normal*.04f-Y*.876f,V(.048f,1.066f,2.235f),Slate);
                f.Box(plate+normal*.059f-Y*.329f,V(.062f,.142f,2.237f),accent);
                f.Box(plate+normal*.055f+Y*.519f,V(.056f,1.294f,2.233f),Gun);
                if(entry && side<0) Blueprint(f,plate+Y*.519f+normal*.095f);
                else if(entry) AwardPanel(f,plate+Y*.519f+normal*.095f);
                else Digits(f,number,plate+Y*.54f+normal*.095f,right,Y,.834f,accent);
                for(int s=-1;s<=1;s+=2)
                {
                    var upright=plate+normal*.085f+s*Z*1.029f;
                    f.Box(upright+Y*.516f,V(.038f,1.269f,.055f),Joint);
                    Fastener(f,upright+Y*1.061f+normal*.021f,normal,.019f);
                    Fastener(f,upright-Y*.035f+normal*.021f,normal,.019f);
                    f.Box(plate-Y*1.196f+normal*.063f+Z*s*.706f,V(.042f,.096f,.399f),Joint);
                    for(int j=0;j<4;j++)
                        f.Box(plate-Y*1.196f+normal*.089f+Z*(s*.706f+.073f*j-.109f),V(.019f,.054f,.034f),Grey);
                }
                for(int k=-1;k<=1;k++)
                {
                    Vector3 arrow=plate+normal*.098f-Y*.839f+k*Z*.39f;
                    Chevron(f,arrow,-Z,sign*Y,.348f,White);
                }
                for(int i=0;i<2;i++)
                {
                    float z=-5.204f-i*.419f;
                    var hinge=V(0,.17f,z)+normal*.166f;
                    f.Rod(hinge,hinge+Y*3.23f,.077f,i==0?tint:Grey,false,10);
                    f.Box(hinge+Y*.028f,V(.202f,.146f,.211f),Slate);
                    for(int k=0;k<4;k++)
                    {
                        var clip=hinge+Y*(.22f+.86f*k);
                        f.Rod(clip,clip+Y*.095f,.095f,Ink,false,10);
                        f.Rod(clip+Y*.026f,clip+Y*.065f,.099f,Grey,false,10);
                    }
                }
                f.Box(V(0,.106f,-.075f)+normal*.187f,V(.206f,.206f,2.55f),Joint);
                for(int k=-1;k<=1;k++)
                    f.Box(V(0,3.234f,-.142f+.679f*k)+normal*.153f,V(.074f,.448f,.592f),Slate);
            }
        }

        static void SidePanels(Forge f,int side,int tint)
        {
            // Full-height removable cassettes on the outside wall. Keep the 5.7 m wide walkway clear.
            float x=3*side;
            f.Box(V(x+side*.084f,2,-2.35f),V(.18f,4.0f,7.3f),Joint);
            for(int k=0;k<6;k++)
            {
                float z=.671f-1.206f*k;
                f.Box(V(x-side*.057f,1.576f,z),V(.142f,2.943f,1.153f),k%3==0?Grey:Panel);
                f.Box(V(x-side*.137f,.551f,z),V(.058f,.844f,1.151f),Blue);
                f.Box(V(x-side*.141f,1.025f,z),V(.064f,.12f,1.153f),tint);
                f.Box(V(x-side*.151f,2.509f,z),V(.093f,.659f,.86f),Joint);
                for(int i=0;i<5;i++)
                    f.Box(V(x-side*.203f,2.295f+i*.108f,z),V(.058f,.052f,.787f),Slate);
                f.Box(V(x-side*.153f,1.69f,z+.323f),V(.08f,.361f,.092f),Gun);
                f.Box(V(x-side*.19f,1.69f,z+.323f),V(.08f,.213f,.045f),Steel);
                for(int j=0;j<2;j++)
                {
                    var hinge=V(x-side*.137f,1.341f+.738f*j,z-.51f);
                    f.Box(hinge,V(.051f,.172f,.097f),Gun);
                    f.Rod(hinge-Y*.062f-Z*.032f,hinge+Y*.062f-Z*.032f,.033f,Grey,false,8);
                }
                f.Box(V(x-side*.138f,1.69f,z-.21f),V(.032f,.164f,.364f),Joint);
                for(int j=0;j<5;j++)
                    Mark(f,V(x-side*.161f,1.64f,z-.375f+j*.059f),V(x-side*.161f,1.739f,z-.307f+j*.059f),-side*X,.033f,k%2==0?Amber:Steel);
                for(int i=0;i<3;i++)
                    f.Box(V(x-side*.134f,1.873f,z-.364f+i*.10f),V(.023f,.057f,.062f),i==0?tint:Gun,i==0);
                if(k%2==0) f.Box(V(x-side*.184f,.48f,z),V(.018f,.052f,.884f),tint,true);
            }
            f.Box(V(x-side*.12f,.108f,-2.35f),V(.256f,.207f,7.27f),Ink);
            for(int i=0;i<2;i++)
            {
                var a=V(x-side*.144f,3.18f+.205f*i,-5.93f);
                f.Rod(a,a+Z*7.178f,.082f,i==0?tint:Grey,false,10);
                for(int j=0;j<4;j++)
                {
                    var p=a+Z*(.46f+j*1.94f);
                    f.Rod(p,p+Z*.141f,.104f,Gun,false,10);
                }
            }
        }

        static void ServiceLock(Forge f,int side,int tint)
        {
            f.Box(V(0,2,-6.068f),V(6,4.04f,.142f),Gun);
            f.Box(V(0,1.794f,-5.948f),V(3.355f,3.593f,.154f),Ink);
            for(int s=-1;s<=1;s+=2)
            {
                float x=s*2.319f;
                f.Box(V(x,1.815f,-5.919f),V(1.184f,3.60f,.174f),Blue);
                f.Box(V(x,1.981f,-5.816f),V(.917f,2.883f,.066f),Joint);
                for(int j=0;j<12;j++)
                    f.Box(V(x,.729f+j*.225f,-5.779f),V(.810f,.134f,.053f),Slate);
                f.Box(V(s*1.525f,1.771f,-5.816f),V(.238f,3.544f,.192f),Grey);
                f.Box(V(s*1.522f,1.925f,-5.711f),V(.043f,2.558f,.014f),tint,true);
                f.Box(V(s*.686f,1.464f,-5.866f),V(1.344f,2.879f,.094f),Panel);
                f.Box(V(s*.692f,.516f,-5.792f),V(1.293f,.854f,.077f),Blue);
                f.Box(V(s*.685f,.981f,-5.796f),V(1.347f,.163f,.073f),tint);
                f.Box(V(s*.693f,2.268f,-5.781f),V(1.201f,.672f,.079f),Joint);
                f.Box(V(s*.693f,2.264f,-5.739f),V(1.043f,.501f,.029f),side<0?DarkWater:DarkHeat);
                for(int k=-1;k<=1;k++)
                    f.Box(V(s*.693f+k*.238f,2.271f,-5.713f),V(.061f,.643f,.025f),Gun);
                f.Box(V(s*.119f,1.392f,-5.754f),V(.122f,.493f,.065f),Gun);
            }
            f.Box(V(0,3.20f,-5.846f),V(2.731f,.437f,.157f),Gun);
            f.Box(V(0,3.034f,-5.739f),V(1.64f,.038f,.077f),White,true);
            f.Label(side<0?"ROZVADĚČ":"OBCHOD",V(0,3.247f,-5.757f),.218f,White,Quaternion.AngleAxis(180,Y));
            for(int s=-1;s<=1;s+=2)
                for(int k=0;k<3;k++)
                    Mark(f,V(s*(.819f+.178f*k),3.14f,-5.76f),V(s*(.895f+.178f*k),3.344f,-5.76f),Z,.087f,Amber);
        }

        static void HeadWall(Forge f,int side,int tint)
        {
            f.Box(V(0,2,1.37f),V(6.068f,4,.166f),Blue);
            f.Box(V(0,1.702f,1.245f),V(5.477f,2.917f,.173f),Joint);
            for(int s=-1;s<=1;s+=2)
            {
                f.Box(V(s*2.741f,1.951f,1.114f),V(.338f,3.91f,.404f),Panel);
                f.Box(V(s*2.742f,1.881f,.895f),V(.213f,3.526f,.051f),Gun);
                f.Box(V(s*2.741f,1.889f,.856f),V(.064f,2.302f,.046f),tint,true);
                Beam(f,V(s*2.71f,2.781f,.84f),V(s*2.08f,3.37f,.84f),.211f,.211f,Z,Grey);
                Beam(f,V(s*2.71f,2.781f,.712f),V(s*2.08f,3.37f,.712f),.083f,.043f,Z,Amber);
            }
            f.Box(V(0,.199f,.924f),V(5.72f,.41f,.59f),Gun);
            f.Box(V(0,.342f,.61f),V(5.22f,.054f,.072f),tint,true);
            f.Box(V(0,3.499f,.916f),V(5.53f,.817f,.674f),Shell);
            f.Box(V(0,3.46f,.298f),V(3.116f,.699f,.637f),Joint);
            f.Box(V(0,3.167f,-.028f),V(3.052f,.036f,.026f),tint,true);
            Digits(f,side<0?1:2,V(-1.033f,3.494f,-.031f),X,Y,.441f,tint);
            f.Label(side<0?"TECHNIKA":"KLIMA",V(.366f,3.491f,-.041f),side<0?.315f:.407f,White);
            for(int s=-1;s<=1;s+=2)
                for(int j=0;j<3;j++)
                    Beam(f,V(s*(1.827f+j*.257f),3.309f,.56f),V(s*(1.97f+j*.257f),3.64f,.56f),.117f,.081f,Z,Blue);
        }

        void Reservoirs(Forge f)
        {
            HeadWall(f,-1,Cyan);
            for(int i=0;i<3;i++)
            {
                float x=(i-1)*1.61f;
                var p=V(x,.388f,.851f);
                f.Rod(p,p+Y*2.76f,.481f,DarkWater,false,20);
                f.Rod(p+Y*.257f,p+Y*2.548f,.492f,0x2198BA,false,20);
                for(int s=-1;s<=1;s+=2)
                {
                    var pipe=V(x+s*.531f,.373f,.733f);
                    f.Rod(pipe,pipe+Y*2.77f,.074f,Steel,false,10);
                    f.Box(V(x+s*.31f,1.78f,.431f),V(.031f,2.20f,.053f),Aqua,true);
                }
                for(int j=0;j<4;j++)
                {
                    var ringPoint=p+Y*(j==0?.01f:j==1?.242f:j==2?2.36f:2.55f);
                    f.Rod(ringPoint,ringPoint+Y*.172f,.548f,j==0||j==3?Gun:Steel,false,20);
                    if(j==1||j==2)
                        f.Rod(ringPoint+Y*.047f,ringPoint+Y*.095f,.557f,Cyan,true,20);
                }
                f.Box(V(x,1.76f,.363f),V(.349f,1.907f,.052f),Ink);
                for(int s=-1;s<=1;s+=2)
                {
                    f.Box(V(x+s*.18f,1.76f,.344f),V(.023f,1.934f,.064f),Grey);
                    for(int j=0;j<3;j++)
                        Fastener(f,V(x+s*.181f,.879f+j*.882f,.309f),-Z,.014f);
                }
                f.Box(V(x,1.76f,.332f),V(.073f,1.802f,.016f),Cyan,true);
                for(int j=0;j<13;j++)
                    f.Box(V(x+.114f,.922f+j*.139f,.328f),V(j%3==0?.079f:.047f,.018f,.025f),Aqua,true);
                var gauge=f.Part("Feed pressure indicator "+(i+1),Vector3.zero);
                gauge.Box(Vector3.zero,V(.27f,.10f,.055f),White,true);
                gauge.Box(-Z*.031f,V(.203f,.039f,.013f),Cyan,true);
                gauges[i]=gauge.Root;
            }
        }

        void Extractors(Forge f)
        {
            HeadWall(f,1,Orange);
            for(int i=0;i<2;i++)
            {
                Vector3 p=V(i==0?-1.211f:1.211f,1.79f,1.158f);
                f.Rod(p,p-Z*.117f,1.139f,Grey,false,24);
                f.Rod(p-Z*.117f,p-Z*.221f,1.05f,DarkHeat,false,24);
                f.Rod(p-Z*.222f,p-Z*.235f,.977f,Ink,false,24);
                f.Ring(p-Z*.241f,Z,.996f,.029f,Orange,true,28);
                for(int k=0;k<12;k++)
                {
                    var bolt=p+Polar(k*Tau/12f)*1.085f-Z*.11f;
                    f.Rod(bolt,bolt-Z*.063f,.038f,Joint,false,6);
                }
                var fan=f.Part("Air turbine "+(i+1),p-Z*.322f);
                fans[i]=fan.Root;
                for(int k=0;k<7;k++)
                {
                    var q=Quaternion.AngleAxis(k*360f/7,Z);
                    Vector3 a=q*V(-.067f,.093f,0),b=q*V(.057f,.104f,0),c=q*V(.42f,.804f,.042f),d=q*V(.067f,.917f,-.012f);
                    fan.Quad(a,d,c,b,k%2==0?Slate:Grey);
                    fan.Quad(Vector3.Lerp(a,d,.813f)-Z*.006f,d-Z*.006f,c-Z*.006f,Vector3.Lerp(b,c,.813f)-Z*.006f,Orange);
                }
                for(int j=0;j<6;j++)
                    Beam(f,p-Z*.420f,p+Polar(j*Tau/6)*1.039f-Z*.420f,.034f,.062f,Z,Gun);
                f.Ring(p-Z*.451f,Z,.637f,.012f,Steel,false,24);
                f.Rod(p-Z*.28f,p-Z*.492f,.248f,Gun,false,16);
                f.Rod(p-Z*.492f,p-Z*.506f,.171f,Orange,false,16);
                f.Rod(p-Z*.506f,p-Z*.519f,.08f,Ink,false,8);
            }
            for(int j=0;j<2;j++)
            {
                Vector3 a=V(-2.526f,j==0?.523f:3.021f,.711f);
                f.Rod(a,a+X*5.052f,.072f,Copper,false,10);
                for(int i=-2;i<=2;i++)
                    f.Rod(a+X*(2.45f+i),a+X*(2.59f+i),.095f,Grey,false,10);
            }
        }

        static void Arc(Forge f,float radius,float thickness,float start,float length,float z,int color,bool lit,int steps)
        {
            Vector3 p=Polar(start);
            for(int i=1;i<=steps;i++)
            {
                Vector3 q=Polar(start+length*i/steps);
                f.Quad(p*(radius-thickness)+z*Z,p*radius+z*Z,q*radius+z*Z,q*(radius-thickness)+z*Z,color,lit);
                p=q;
            }
        }

        void Reactor(Forge f)
        {
            // The core is recessed within the 30 cm service wall behind the walking boundary.
            f.Box(V(0,.02f,-.076f),V(8.04f,4.0f,.169f),Blue);
            f.Box(V(0,.02f,.031f),V(4.022f,3.98f,.078f),Joint);
            for(int s=-1;s<=1;s+=2)
            {
                f.Box(V(s*2.88f,0,.082f),V(1.82f,3.77f,.141f),Panel);
                f.Box(V(s*2.95f,0,.147f),V(1.364f,3.35f,.131f),Gun);
                f.Box(V(s*2.935f,.17f,.203f),V(1.115f,2.822f,.056f),Ink);
                for(int k=0;k<4;k++)
                {
                    float x=s*(2.54f+.255f*k);
                    f.Rod(V(x,-1.47f,.182f),V(x,1.58f,.182f),.092f,k==0?Amber:k==2?Cyan:Grey,k==2,12);
                    for(int i=0;i<3;i++)
                    {
                        Vector3 collar=V(x,-1.29f+i*1.345f,.179f);
                        f.Rod(collar,collar+.097f*Y,.108f,Slate,false,10);
                    }
                }
                for(int k=-1;k<=1;k+=2)
                {
                    f.Box(V(s*2.945f,k*1.557f,.24f),V(1.36f,.225f,.09f),Slate);
                    Beam(f,V(s*1.054f,k*1.884f,.158f),V(s*2.017f,k*.963f,.158f),.271f,.147f,Z,Grey);
                    Beam(f,V(s*1.054f,k*1.884f,.244f),V(s*2.017f,k*.963f,.244f),.063f,.021f,Z,Amber,true);
                }
            }
            f.Rod(Z*.034f,Z*.091f,1.78f,Ink,false,40);
            f.Rod(Z*.091f,Z*.152f,1.669f,Slate,false,32);
            f.Rod(Z*.152f,Z*.166f,1.419f,Ink,false,44);
            f.Ring(Z*.179f,Z,1.436f,.042f,Steel,false,36);
            Arc(f,1.745f,.027f,0,Tau,.101f,Aqua,true,48);
            for(int i=0;i<16;i++)
            {
                Vector3 radial=Polar(i*Tau/16);
                var bolt=radial*1.551f+Z*.145f;
                f.Rod(bolt,bolt+Z*.084f,.067f,Joint,false,8);
                f.Rod(bolt+Z*.084f,bolt+Z*.098f,.038f,Steel,false,6);
                Arc(f,1.586f,.061f,(i+.27f)*Tau/16,.46f*Tau/16,.156f,Joint,false,3);
            }
            var disk=f.Part("Rotating magnetic collar",Z*.186f);
            ring=disk.Root;
            for(int k=0;k<12;k++)
            {
                float a=Tau*k/12;
                Arc(disk,1.342f,.217f,a,.465f,0,k%3==0?Steel:Blue,false,4);
                Arc(disk,1.308f,.039f,a+.037f,.387f,.009f,k%3==0?Mint:Cyan,true,4);
                Arc(disk,1.102f,.032f,a,.419f,0,White,true,4);
            }
            var blades=f.Part("Reactor flux vanes",Z*.206f);
            flywheel=blades.Root;
            for(int k=0;k<24;k++)
            {
                float a=Tau*k/24;
                blades.Quad(Polar(a)*.56f,Polar(a+.238f)*1.025f,Polar(a+.41f)*1.025f,Polar(a+.166f)*.56f,
                    k%3==0 ? Cyan : Slate,k%3==0);
            }
            f.Rod(Z*.168f,Z*.241f,.609f,Gun,false,24);
            Arc(f,.581f,.071f,0,Tau,.25f,Mint,true,24);
            f.Rod(Z*.24f,Z*.261f,.472f,Ink,false,16);
            f.Rod(Z*.26f,Z*.271f,.368f,0x459FBC,true,6);
            f.Rod(Z*.27f,Z*.284f,.282f,Aqua,true,6);
            f.Rod(Z*.28f,Z*.289f,.182f,White,true,6);
        }
    }
}
