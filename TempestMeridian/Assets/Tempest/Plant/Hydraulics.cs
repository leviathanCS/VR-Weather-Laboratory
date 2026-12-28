using UnityEngine;
using UnityEngine.Rendering;

namespace Tempest
{
    /// <summary>Intake, gate, hand pump and sight tank. The station owns grab state.
    /// All contact positions use the same local space as the visible parts.</summary>
    public sealed class Hydraulics : MonoBehaviour
    {
        const int Ink=0x101D2D, Night=0x192E40, Frame=0x30485A, Blue=0x205072,
            Steel=0x8097A4, Alloy=0xBCCCD0, Ice=0xE2EBE4, Copper=0xB6743E,
            Amber=0xF5A829, Gold=0xFFCA48, Red=0xEE4320, Vermilion=0xBC2E1E,
            Aqua=0x21E3EC, Glint=0xAAFFFF, Turquoise=0x079EAF, Deep=0x075876;
        static readonly Vector3 X=Vector3.right, Y=Vector3.up, Z=Vector3.forward;
        static readonly Vector3 Rack=new Vector3(-1.12f,1.15f,-.12f);
        static readonly Vector3 Port=new Vector3(-.57f,1.34f,-.16f);
        static readonly Vector3 Wheel=new Vector3(.05f,1.38f,-.20f);
        static readonly Vector3 Grip=new Vector3(.71f,1.52f,-.26f);
        static readonly Vector3 HoseBase=new Vector3(-1.14f,.575f,-.071f);
        static readonly Vector3 Tank=new Vector3(1.151f,.436f,.593f);
        static readonly Vector3 Front=new Vector3(-.454f,0,-.891f).normalized;
        static readonly Vector3 Right=Vector3.Cross(Front,Y);
        const float Column=1.558f;
        Forge f;
        Transform coupler,gate,plunger,supplyNeedle,deliveryNeedle,lockLight,waterBody,
            surface,jet,headerPulse,inletPulse,levelPointer;
        float clock,throughput,strokeBefore,thump,pressure,upstream,displayWater;
        bool primed;
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        static Quaternion Roll(float degrees)=>Quaternion.AngleAxis(degrees,Z);
        static Vector3 Bearing(float angle)=>Roll(angle)*Y;

        public void Build()
        {
            if(f!=null) return;
            f=new Forge(transform);
            Intake();
            Manifold();
            HandPump();
            Reservoir();
            f.Finish();
            HoseMesh();
            Tick(0,Rack,false,0,0,0);
        }

        public void Tick(float dt,Vector3 nozzlePosition,bool connected,float valve,float stroke,float water)
        {
            if (!coupler) return;
            valve=Mathf.Clamp01(valve);
            stroke=Mathf.Clamp01(stroke);
            water=Mathf.Clamp01(water);
            clock+=dt;
            thump=Mathf.Max(Mathf.MoveTowards(thump,0,dt*1.72f),
                Mathf.Clamp01((stroke-strokeBefore)/Mathf.Max(.014f,dt)*.62f));
            strokeBefore=stroke;
            upstream=Mathf.MoveTowards(upstream,connected?1:0,dt*3.6f);
            float target=connected?valve*(.68f+.32f*thump):0;
            pressure=Mathf.MoveTowards(pressure,target,dt*2.7f);
            throughput+=dt*(.24f+pressure*1.52f);

            coupler.localPosition=nozzlePosition;
            gate.localRotation=Roll(-120*valve);
            plunger.localPosition=Grip-Y*(.47f*stroke);
            BendHose(nozzlePosition-V(0,.204f,.043f));
            supplyNeedle.localRotation=Roll(124-191*upstream+upstream*1.7f*Mathf.Sin(7*clock));
            deliveryNeedle.localRotation=Roll(124-244*pressure+pressure*3.2f*Mathf.Sin(12*clock));
            Show(lockLight,connected);
            Show(inletPulse,connected);
            inletPulse.localPosition=V(-.405f+Mathf.Repeat(clock*.39f,.31f),1.34f,.364f);
            // Each pump stroke adds a discrete amount in the model. Let that
            // amount travel through the sight glass before the level catches up.
            if (!primed || dt<=0) displayWater=water;
            else displayWater=Mathf.MoveTowards(displayWater,water,dt*.83f);
            primed=dt>0;
            bool pouring=displayWater+.0001f<water;
            water=displayWater;
            bool moving=connected && valve>.015f && water<.999f;
            Show(headerPulse,moving);
            headerPulse.localPosition=V(.204f+Mathf.Repeat(throughput,.232f),2.42f,.499f);

            Show(waterBody,water>.0001f);
            Show(surface,water>.0001f);
            waterBody.localScale=V(1,Mathf.Max(.001f,water),1);
            surface.localPosition=Tank+Y*(Column*water);
            float wave=.35f+pressure*1.35f;
            surface.localRotation=Quaternion.Euler(wave*Mathf.Sin(3.77f*clock),0,wave*Mathf.Sin(2.94f*clock));
            levelPointer.localPosition=Tank+Y*(Column*water);
            Show(jet,moving && pouring);
            float spray=.33f+.62f*pressure+.045f*Mathf.Sin(20*clock);
            jet.localScale=V(spray,Mathf.Max(.001f,1-water),spray);
        }

        static void Show(Transform part,bool on)
        {
            if(part.gameObject.activeSelf!=on) part.gameObject.SetActive(on);
        }

        void OnDestroy()
        {
            f?.Dispose();
            if(hose) Destroy(hose);
        }

        void Foot(float x,float z,float width,float depth)
        {
            Vector3 p=V(x,0,z);
            f.Box(p+Y*.05f,V(width,.1f,depth),Ink);
            f.Box(p+Y*.108f,V(width-.032f,.037f,depth-.032f),Frame);
            f.Box(p+Y*.137f,V(width-.078f,.027f,depth-.081f),Steel);
            for(int s=-1;s<=1;s+=2)
            {
                var bolt=p+V(s*(width*.5f-.092f),.15f,.093f-depth*.5f);
                f.Rod(bolt,bolt+Y*.023f,.039f,Ink,false,12);
                f.Rod(bolt+Y*.023f,bolt+Y*.046f,.024f,Alloy,false,6);
            }
            f.Box(p+V(0,.058f,-depth*.5f),V(width*.55f,.017f,.009f),Amber);
        }

        // Front-facing fasteners are part of the static batch.
        void Studs(Vector3 center,float radius,int count,float size)
        {
            for(int i=0;i<count;i++)
            {
                Vector3 p=center+Bearing((i+.5f)*360/count)*radius;
                f.Rod(p,p-Z*(size*.52f),size*1.23f,Ink,false,10);
                f.Rod(p-Z*(size*.50f),p-Z*size,size,Alloy,false,6);
            }
        }

        void Band(Vector3 p,Vector3 axis,float r,float w,int color,int sides=24)
            =>f.Rod(p-axis*(w*.5f),p+axis*(w*.5f),r,color,false,sides);

        void Flange(Vector3 p,Vector3 axis,float r)
        {
            Band(p,axis,r,.079f,Frame);
            Band(p-axis*.033f,axis,r+.006f,.014f,Alloy);
            Band(p+axis*.033f,axis,r+.006f,.014f,Steel);
            Band(p,axis,r+.003f,.012f,Ink);
        }

        void Intake()
        {
            Vector3 riser=V(-1.129f,0,.373f);
            Foot(riser.x,.372f,.67f,.81f);
            f.Rod(riser+Y*.15f,riser+Y*.38f,.278f,Frame,false,12);
            f.Rod(riser+Y*.27f,riser+Y*1.59f,.222f,Blue,false,28);
            for(int i=0;i<4;i++) Flange(riser+Y*(.36f+i*.41f),Y,.239f);
            // Reinforced intake with perforated strainer ribs and bolted head.
            for(int i=0;i<12;i++)
            {
                float a=i*Mathf.PI/6;
                Vector3 v=V(Mathf.Sin(a),0,Mathf.Cos(a))*.219f;
                f.Rod(riser+v+Y*.44f,riser+v+Y*.69f,.017f,Steel,false,8);
            }
            f.Ball(riser+Y*1.57f,V(.452f,.28f,.452f),Alloy);
            f.Rod(riser+Y*1.64f,riser+Y*2.205f,.104f,Steel);
            Band(riser+Y*2.079f,Y,.129f,.076f,Amber);
            Flange(riser+Y*2.194f,Y,.147f);
            f.Ball(riser+Y*2.305f,V(.248f,.248f,.248f),Frame);
            f.Rod(riser+Y*2.305f,riser+Y*2.305f+Z*.85f,.112f,Frame);
            Flange(riser+Y*2.305f+Z*.291f,Z,.142f);
            f.Rod(riser+Y*2.305f+Z*.839f,riser+Y*2.646f+Z*.839f,.112f,Frame);
            f.Ball(riser+Y*2.305f+Z*.839f,V(.225f,.225f,.225f),Frame);
            f.Rod(riser+Y*2.56f+Z*.839f,riser+Y*3.52f+Z*.839f,.102f,Steel);
            Band(riser+Y*2.795f+Z*.839f,Y,.115f,.135f,Amber);
            Band(riser+Y*3.471f+Z*.839f,Y,.12f,.069f,Frame);
            supplyNeedle=Dial(V(-1.096f,1.897f,.044f),.152f,false);
            f.Rod(V(-1.096f,1.897f,.087f),V(-1.096f,1.897f,.37f),.057f,Frame);

            f.Rod(HoseBase+Z*.011f,HoseBase+Z*.452f,.095f,Frame);
            Flange(HoseBase+Z*.169f,Z,.135f);
            f.Ball(HoseBase+Z*.045f,V(.179f,.179f,.179f),Amber);
            Vector3 down=V(-.67f,-.74f,-.06f).normalized;
            f.Rod(HoseBase-down*.032f,HoseBase+down*.103f,.061f,Steel);
            Band(HoseBase+down*.069f,down,.069f,.027f,Gold,12);
            // Open forks keep the grip and its hose visible.
            f.Box(Rack+Z*.258f,V(.255f,.37f,.132f),Frame);
            f.Box(Rack+Z*.183f,V(.219f,.292f,.024f),Ink);
            for(int s=-1;s<=1;s+=2)
            {
                f.Box(Rack+V(s*.115f,.018f,.108f),V(.034f,.164f,.204f),Steel);
                f.Box(Rack+V(s*.115f,.018f,.005f),V(.044f,.153f,.024f),Amber);
            }
            f.Box(Rack+V(0,.284f,.261f),V(.207f,.122f,.049f),Ink);
            f.Label("01",Rack+V(0,.284f,.231f),.068f,Gold);
            // A pair of embossed chevrons leads to the keyed receiver.
            f.Box(V(-.863f,1.261f,.115f),V(.245f,.147f,.045f),Night);
            f.Box(V(-.812f,1.261f,.208f),V(.271f,.087f,.171f),Frame);
            for(int i=0;i<2;i++)
            {
                Vector3 end=V(-.877f+.066f*i,1.262f,.087f);
                for(int s=-1;s<=1;s+=2) f.Rod(end,end+V(-.047f,s*.049f,0),.012f,Gold,true,8);
            }

            var n=f.Part("Feed coupling",Rack,RainTrial.Hose);
            coupler=n.Root;
            n.Rod(-Z*.128f,Z*.027f,.097f,Night,false,12);
            n.Rod(Z*.022f,Z*.151f,.069f,Alloy);
            n.Rod(Z*.051f,Z*.082f,.082f,Copper,false,12);
            n.Rod(Z*.115f,Z*.141f,.077f,Ink);
            n.Rod(-Z*.084f,-Z*.006f,.104f,Amber,false,12);
            n.Ring(-Z*.094f,Z,.09f,.012f,Ice,false,20);
            n.Rod(-Z*.128f,-Z*.148f,.072f,Steel,false,12);
            n.Rod(-Z*.147f,-Z*.157f,.06f,Ink);
            n.Ring(-Z*.157f,Z,.046f,.006f,Aqua,true,20);
            Drop(n,-Z*.164f,.041f,Glint);
            n.Rod(V(0,-.064f,-.043f),V(0,-.208f,-.043f),.059f,Night,false,12);
            for(int j=0;j<4;j++)
                n.Rod(V(0,-.099f-j*.021f,-.043f),V(0,-.11f-j*.021f,-.043f),.062f,Frame,false,12);
            n.Rod(V(0,-.18f,-.043f),V(0,-.211f,-.043f),.067f,Alloy,false,12);
            n.Box(V(0,.108f,-.028f),V(.041f,.029f,.092f),Gold);

            f.Rod(Port+Z*.094f,Port+Z*.623f,.111f,Steel);
            Flange(Port+Z*.386f,Z,.147f);
            Band(Port+Z*.184f,Z,.113f,.048f,Amber);
            f.Rod(Port+Z*.016f,Port+Z*.136f,.181f,Night,false,12);
            f.Rod(Port+Z*.012f,Port+Z*.031f,.169f,Steel,false,24);
            Studs(Port+Z*.012f,.149f,8,.011f);
            f.Rod(Port+Z*.005f,Port+Z*.017f,.126f,Ink,false,28);
            f.Ring(Port+Z*.01f,Z,.117f,.009f,Amber,false,28);
            f.Ring(Port+Z*.005f,Z,.083f,.005f,Aqua,true,28);
            var light=f.Part("Sealed intake",Port);
            lockLight=light.Root;
            light.Ring(Vector3.zero,Z,.117f,.011f,Aqua,true,28);
        }

        static void Drop(Forge g,Vector3 p,float r,int color)
        {
            g.Ball(p-Y*(.23f*r),V(1.12f*r,1.16f*r,.13f*r),color,true);
            g.Quad(p-X*(r*.522f)-Y*(r*.077f),p+Y*(.92f*r)-X*(.012f*r),
                p+Y*(.92f*r)+X*(.012f*r),p+X*(r*.522f)-Y*(r*.077f),color,true);
        }

        Transform Dial(Vector3 p,float radius,bool output)
        {
            f.Rod(p+Z*.124f,p+Z*.012f,radius,Night,false,36);
            f.Rod(p+Z*.02f,p,radius*.922f,Ice,false,36);
            f.Ring(p,Z,radius*.947f,radius*.058f,Alloy,false,36);
            for(int i=0;i<=24;i++)
            {
                float a=124-i*(248f/24);
                Vector3 axis=Bearing(a);
                int paint=i>=21?Vermilion:i>6 && i<18?Deep:Ink;
                float l=i%4==0?.159f:.079f;
                f.Box(p+axis*(radius*(.818f-l*.5f))-Z*.002f,
                    V(radius*(i%4==0?.028f:.014f),radius*l,.004f),paint,false,Roll(a));
                if(i==24) break;
                f.Rod(p+axis*(radius*.859f)-Z*.003f,p+Bearing(a-10.34f)*(radius*.859f)-Z*.003f,
                    radius*.031f,i>=20?Red:i>=6?Turquoise:Amber,false,6);
            }
            f.Label("0",p+V(-.51f*radius,-.34f*radius,-.006f),radius*.18f,Ink);
            f.Label("8",p+V(.51f*radius,-.34f*radius,-.006f),radius*.18f,Ink);
            f.Label("bar",p+V(0,-.535f*radius,-.006f),radius*.169f,Frame);
            var pin=f.Part(output?"Delivery pressure":"Feed pressure",p-Z*.011f);
            pin.Box(Y*(radius*.273f),V(.012f,radius*.921f,.005f),Red);
            pin.Rod(-Z*.011f,Z*.006f,.023f,Night,false,16);
            pin.Rod(-Z*.014f,-Z*.01f,.009f,Alloy,false,12);
            return pin.Root;
        }

        void Manifold()
        {
            Foot(-.159f,.471f,1.048f,.642f);
            f.Box(V(-.57f,.753f,.47f),V(.116f,1.194f,.216f),Frame);
            f.Box(V(-.57f,.699f,.354f),V(.068f,1.014f,.02f),Alloy);
            for(int i=0;i<3;i++)
                f.Box(V(-.57f,.676f+.078f*i,.334f),V(.066f,.036f,.013f),Ink,false,Roll(24));
            f.Ball(V(-.57f,1.34f,.461f),V(.277f,.277f,.277f),Frame);
            f.Rod(V(-.561f,1.34f,.461f),V(.05f,1.34f,.461f),.093f,Deep);
            Flange(V(-.421f,1.34f,.46f),X,.128f);
            for(int i=-1;i<=1;i+=2)
                f.Rod(V(-.43f,1.34f+i*.093f,.427f),V(-.079f,1.34f+i*.093f,.427f),.012f,Alloy,false,10);
            var pull=f.Part("Primed pipe",Vector3.zero);
            inletPulse=pull.Root;
            pull.Box(Vector3.zero,V(.069f,.049f,.018f),Aqua,true);
            f.Rod(V(.05f,.148f,.461f),V(.05f,2.407f,.461f),.121f,Steel);
            Band(V(.05f,.428f,.461f),Y,.188f,.514f,Blue);
            for(int i=0;i<5;i++)
                Band(V(.05f,.278f+i*.074f,.461f),Y,.205f,.031f,Frame);
            Flange(V(.05f,.69f,.461f),Y,.211f);
            Flange(V(.05f,1.067f,.461f),Y,.164f);
            Flange(V(.05f,1.638f,.461f),Y,.164f);
            Flange(V(.05f,2.204f,.461f),Y,.146f);
            f.Ball(V(.05f,1.368f,.461f),V(.425f,.428f,.446f),Blue);
            f.Rod(V(.05f,1.38f,.451f),Wheel+Z*.08f,.116f,Frame);
            f.Rod(Wheel+Z*.135f,Wheel,.056f,Alloy);
            Flange(Wheel+Z*.22f,Z,.161f);
            Studs(Wheel+Z*.174f,.135f,8,.016f);
            Band(Wheel+Z*.109f,Z,.084f,.075f,Copper,8);

            var w=f.Part("Isolation valve",Wheel,RainTrial.Gate);
            gate=w.Root;
            w.Ring(Vector3.zero,Z,.206f,.029f,Red,false,44);
            for(int i=0;i<6;i++)
            {
                var r=Bearing(i*60);
                w.Rod(r*.047f-Z*.011f,r*.206f,.017f,Vermilion,false,10);
                w.Rod(r*.049f-Z*.022f,r*.202f-Z*.011f,.013f,Red,false,10);
                w.Ball(r*.203f,V(.066f,.066f,.061f),Red);
            }
            w.Rod(-Z*.049f,Z*.039f,.077f,Red,false,24);
            w.Rod(-Z*.052f,-Z*.045f,.055f,Vermilion);
            w.Rod(-Z*.069f,-Z*.051f,.04f,Alloy,false,6);
            w.Rod(-Z*.079f,-Z*.069f,.021f,Ink,false,12);
            w.Box(V(0,.121f,-.039f),V(.022f,.062f,.012f),Ice);
            w.Rod(Y*.204f-Z*.025f,Y*.204f-Z*.123f,.019f,Alloy,false,10);
            w.Rod(Y*.204f-Z*.055f,Y*.204f-Z*.126f,.029f,Ink,false,14);
            w.Rod(Y*.204f-Z*.124f,Y*.204f-Z*.133f,.027f,Gold,false,14);

            f.Rod(V(.05f,1.932f,.063f),V(.05f,1.932f,.458f),.067f,Frame);
            deliveryNeedle=Dial(V(.05f,1.932f,.004f),.19f,true);
            f.Box(V(.05f,.989f,.199f),V(.193f,.128f,.067f),Ink);
            f.Rod(V(.05f,.989f,.2f),V(.05f,.989f,.459f),.037f,Frame);
            f.Label("02",V(.05f,.989f,.159f),.069f,Gold);
            // Outlet sight glass and two stainless guard rails.
            f.Ball(V(.05f,2.42f,.46f),V(.249f,.249f,.249f),Steel);
            f.Rod(V(.05f,2.42f,.46f),V(1.151f,2.42f,.46f),.087f,Deep);
            for(int i=-1;i<=1;i+=2)
                f.Rod(V(.188f,2.42f+i*.091f,.418f),V(.951f,2.42f+i*.091f,.418f),.013f,Alloy,false,10);
            Flange(V(.159f,2.42f,.46f),X,.124f);
            Flange(V(1.017f,2.42f,.46f),X,.124f);
            f.Ball(V(1.151f,2.42f,.46f),V(.241f,.241f,.241f),Steel);
            f.Rod(V(1.151f,2.42f,.46f),V(1.151f,2.149f,.593f),.094f,Steel);
            var run=f.Part("Transfer stream",Vector3.zero,SurfaceId.None);
            headerPulse=run.Root;
            for(int i=0;i<3;i++)
            {
                Vector3 p=V(i*.232f,0,-.133f);
                run.Box(p,V(.078f,.084f,.015f),Turquoise,true);
                for(int s=-1;s<=1;s+=2)
                    run.Box(p+V(.037f,s*.02f,-.009f),V(.018f,.055f,.011f),Glint,true,Roll(s*41));
            }
        }

        void HandPump()
        {
            Foot(.705f,.003f,.568f,.91f);
            Vector3 p=V(.71f,0,-.26f);
            f.Rod(p+Y*.151f,p+Y*.924f,.142f,Blue,false,24);
            Band(p+Y*.207f,Y,.184f,.094f,Frame,12);
            Band(p+Y*.282f,Y,.16f,.035f,Amber);
            Flange(p+Y*.37f,Y,.158f);
            Flange(p+Y*.795f,Y,.162f);
            Band(p+Y*.884f,Y,.152f,.111f,Steel,12);
            Band(p+Y*.94f,Y,.134f,.031f,Ink);
            Band(p+Y*.955f,Y,.093f,.028f,Copper);
            for(int i=0;i<8;i++)
            {
                float a=(i+.5f)*Mathf.PI/4;
                var side=p+V(Mathf.Sin(a),0,Mathf.Cos(a))*.152f;
                f.Rod(side+Y*.332f,side+Y*.844f,.013f,Alloy,false,8);
                f.Rod(side+Y*.824f,side+Y*.857f,.022f,Frame,false,6);
            }
            // One horizontal pressure manifold links the piston base, gate body and tank.
            Vector3 branch=V(.71f,.549f,.461f);
            f.Rod(V(.05f,.549f,.461f),V(1.151f,.549f,.461f),.078f,Frame);
            f.Rod(p+Y*.549f,branch,.082f,Steel);
            f.Ball(branch,V(.229f,.229f,.229f),Amber);
            Flange(branch-X*.359f,X,.113f);
            Flange(branch-Z*.389f,Z,.111f);
            f.Box(V(.71f,.664f,.047f),V(.132f,1.022f,.144f),Frame);
            f.Box(V(.71f,1.441f,.048f),V(.098f,.614f,.091f),Steel);
            f.Box(V(.71f,1.345f,-.009f),V(.057f,.619f,.025f),Ink);
            for(int j=0;j<=10;j++)
                f.Box(V(.71f,1.05f+.047f*j,-.023f),V(j%5==0?.058f:.028f,.009f,.009f),Ice);
            f.Box(V(.71f,1.771f,.022f),V(.2f,.179f,.073f),Night);
            f.Label("03",V(.71f,1.793f,-.02f),.064f,Gold);
            for(int s=-1;s<=1;s+=2)
                f.Box(V(.71f+s*.033f,1.729f,-.019f),V(.017f,.074f,.008f),Gold,true,Roll(-s*58));

            var handle=f.Part("Pump grip",Grip,RainTrial.Pump);
            plunger=handle.Root;
            handle.Rod(-Y*.683f,-Y*.046f,.047f,Alloy);
            handle.Rod(-Y*.076f,-Y*.01f,.076f,Night,false,12);
            handle.Rod(-X*.198f,X*.198f,.029f,Amber);
            handle.Rod(-X*.068f,X*.068f,.061f,Gold,false,12);
            for(int s=-1;s<=1;s+=2)
            {
                handle.Rod(X*(s*.076f),X*(s*.187f),.031f,Night,false,14);
                handle.Rod(X*(s*.184f),X*(s*.202f),.039f,Amber,false,14);
                for(int j=0;j<4;j++)
                {
                    float d=.088f+j*.024f;
                    handle.Rod(X*(s*d),X*(s*(d+.009f)),.033f,Frame,false,14);
                }
            }
            handle.Rod(-Z*.061f,-Z*.074f,.028f,Steel,false,6);
            handle.Rod(-Z*.074f,-Z*.078f,.017f,Ink,false,8);
        }

        static Vector3 Around(float degrees)
        {
            float a=degrees*Mathf.Deg2Rad;
            return Front*Mathf.Cos(a)+Right*Mathf.Sin(a);
        }

        void Reservoir()
        {
            Vector3 basePoint=V(Tank.x,0,Tank.z);
            f.Rod(basePoint,basePoint+Y*.093f,.489f,Ink,false,12);
            Band(basePoint+Y*.119f,Y,.466f,.067f,Steel,12);
            Band(basePoint+Y*.232f,Y,.414f,.182f,Night,24);
            Band(basePoint+Y*.277f,Y,.428f,.037f,Amber);
            f.Ball(Tank-Y*.038f,V(.835f,.302f,.835f),Alloy);
            Vector3 lid=Tank+Y*Column;
            f.Ball(lid+Y*.039f,V(.835f,.329f,.835f),Alloy);
            Band(lid+Y*.159f,Y,.164f,.122f,Frame);
            Band(lid+Y*.217f,Y,.187f,.034f,Amber);
            f.Ring(lid+Y*.133f,Y,.266f,.015f,Frame,false,36);

            // The dark rear shell has a broad cutaway facing the operator. Water,
            // the floating meniscus and the gauge pointer share one fill reference.
            for(int i=0;i<24;i++)
            {
                Vector3 a=Around(60+i*10)*.41f,b=Around(70+i*10)*.41f;
                f.Quad(Tank+a,Tank+b,lid+b,lid+a,Ink);
                f.Quad(Tank+b,Tank+a,lid+a,lid+b,Blue);
            }
            for(int i=0;i<6;i++)
            {
                float angle=i*48+60;
                Vector3 side=Around(angle)*.415f;
                f.Rod(Tank+side,lid+side,.027f,Alloy,false,10);
                f.Rod(Tank+side-Y*.114f,Tank+side+Y*.079f,.039f,Frame,false,8);
                f.Rod(lid+side-Y*.071f,lid+side+Y*.096f,.039f,Frame,false,8);
            }
            for(int i=0;i<2;i++)
            {
                Vector3 end=i==0 ? Tank : lid;
                float sign=i==0?-1:1;
                Band(end+Y*(.05f*sign),Y,.446f,.088f,Frame,36);
                Band(end+Y*(.011f*sign),Y,.454f,.024f,Alloy,36);
                Band(end+Y*(.081f*sign),Y,.452f,.015f,Steel,36);
                for(int k=-3;k<=3;k++)
                {
                    Vector3 axis=Around(k*18);
                    Vector3 p=end+Y*(.052f*sign)+axis*.44f;
                    f.Rod(p,p+axis*.019f,.017f,Alloy,false,6);
                }
            }
            // A thin polished reflection delineates the glass even when empty.
            Vector3 shine=Around(-49)*.408f;
            f.Rod(Tank+shine+Y*.035f,lid+shine-Y*.034f,.009f,Steel,false,8);
            f.Rod(Tank+shine+Y*.863f,Tank+shine+Y*1.345f,.01f,Glint,true,8);
            var contents=f.Part("Water column",Tank,SurfaceId.None);
            waterBody=contents.Root;
            contents.Rod(Vector3.zero,Y*Column,.396f,Turquoise,false,40);
            for(int i=0;i<15;i++)
            {
                Vector3 a=Around(-46+i*6)*.398f,b=Around(-40+i*6)*.398f;
                int color=i==1 ? Glint : i<4 ? Aqua : i<10 ? 0x19D1DB : 0x12B0C7;
                contents.Quad(b,a,a+Y*Column,b+Y*Column,color,true);
            }
            var head=f.Part("Water crest",Tank,SurfaceId.None);
            surface=head.Root;
            head.Ring(Vector3.zero,Y,.391f,.015f,Glint,true,36);
            head.Rod(-Y*.01f,Y*.005f,.386f,Aqua,true,32);
            head.Ring(Y*.007f,Y,.281f,.006f,Glint,true,28);
            var fall=f.Part("Tank inlet",lid,SurfaceId.None);
            jet=fall.Root;
            fall.Rod(Vector3.zero,-Y*Column,.035f,Aqua,true,10);
            fall.Rod(Right*.042f,-Y*Column+Right*.05f,.006f,Glint,true,6);
            fall.Rod(-Right*.043f,-Y*Column-Right*.061f,.009f,Turquoise,true,6);

            Vector3 gauge=Tank+Around(43)*.425f;
            Quaternion angleOfGlass=Quaternion.LookRotation(-Front,Y);
            f.Box(gauge+Y*(Column*.5f),V(.098f,Column,.044f),Ink,false,angleOfGlass);
            for(int i=0;i<=20;i++)
            {
                float width=i%5==0?.082f:.041f;
                f.Box(gauge+Y*(i*.05f*Column)+Front*.026f-Right*(.042f-width*.5f),
                    V(width,i%5==0?.016f:.008f,.009f),i%5==0?Gold:Ice,false,angleOfGlass);
            }
            var pointer=f.Part("Level float",Tank);
            levelPointer=pointer.Root;
            pointer.Box(Around(43)*.425f+Front*.037f,V(.132f,.032f,.018f),Aqua,true,angleOfGlass);
            Drop(f,lid+Front*.39f+Y*.119f,.055f,Deep);
        }

        // A single corrugated hose follows a hanging cubic with moving tangents.
        // Parallel transport keeps the ribs continuous when the player twists the end.
        const int Ribs=32, Segments=Ribs*4, Sides=10;
        Mesh hose;
        readonly Vector3[] tube=new Vector3[(Segments+1)*Sides];
        readonly Vector3[] normals=new Vector3[(Segments+1)*Sides];
        readonly Vector2[] circle=new Vector2[Sides];
        Vector3 lastEnd;
        bool posed;

        readonly Vector3[] handTrail=new Vector3[Segments+1];
        void HoseMesh()
        {
            var t=Art.Node(transform,"Flexible feed line",Vector3.zero);
            t.GetComponentInParent<Station>()?.Surfaces.AddTube(t,handTrail,.047f);
            hose=new Mesh {name="Braided intake hose"};
            hose.MarkDynamic();
            int[] index=new int[Segments*Sides*6];
            for(int j=0;j<Sides;j++)
            {
                float a=2*Mathf.PI*j/Sides;
                circle[j]=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
            }
            for(int i=0,w=0;i<Segments;i++)
                for(int j=0;j<Sides;j++)
                {
                    int a=i*Sides+j,b=i*Sides+(j+1)%Sides;
                    index[w++]=a;       index[w++]=b;       index[w++]=b+Sides;
                    index[w++]=a;       index[w++]=b+Sides; index[w++]=a+Sides;
                }
            hose.SetVertices(tube);
            hose.SetTriangles(index,0,false);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=hose;
            var renderer=t.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=Art.Lit("263E4B");
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
        }

        void BendHose(Vector3 end)
        {
            if(posed && (end-lastEnd).sqrMagnitude<.0000002f) return;
            posed=true;
            lastEnd=end;
            Vector3 start=HoseBase;
            // Pull slack out of the hanging loop as the nozzle travels. Along the
            // normal path the 1.37 m hose changes length by less than two percent.
            float extension=Mathf.InverseLerp(.37f,.81f,(end-start).magnitude);
            float slack=.657f-.175f*extension;
            Vector3 a=start+V(-slack,-1.075f*slack,-.068f);
            Vector3 b=end+V(-.042f,-.812f+extension*.255f,-.045f);
            Vector3 u=Z;
            for(int i=0;i<=Segments;i++)
            {
                float t=i/(float)Segments,s=1-t;
                Vector3 p=start*(s*s*s)+a*(3*s*s*t)+b*(3*s*t*t)+end*(t*t*t);
                Vector3 velocity=3*(s*s*(a-start)+2*s*t*(b-a)+t*t*(end-b));
                if(end.y>.12f && p.y<.12f)
                {
                    float floor=Mathf.Exp((p.y-.12f)/.065f);
                    p.y=.055f+.065f*floor;
                    velocity.y*=floor;
                }
                handTrail[i]=p;
                Vector3 tangent=velocity.normalized;
                if(tangent.sqrMagnitude<.5f) tangent=Y;
                Vector3 v=Vector3.Cross(tangent,u).normalized;
                if(v.sqrMagnitude<.5f) v=Vector3.Cross(tangent,Mathf.Abs(tangent.x)>.9f ? Y : X).normalized;
                u=Vector3.Cross(v,tangent);
                float r=.043f+(i%4==0?.0048f:i%4==2?-.0048f:0);
                float slope=i%4==1?-.82f:i%4==3?.82f:0;
                for(int j=0;j<Sides;j++)
                {
                    Vector3 radial=u*circle[j].x+v*circle[j].y;
                    tube[i*Sides+j]=p+radial*r;
                    normals[i*Sides+j]=(radial-tangent*slope).normalized;
                }
            }
            hose.SetVertices(tube);
            hose.SetNormals(normals);
            hose.RecalculateBounds();
        }
    }
}
