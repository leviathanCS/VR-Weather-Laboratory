using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

namespace Tempest
{
    public sealed partial class Station
    {
        ShiftDetails shiftDetails;
        void AtmosphereTick(float dt)
        {
            if(shiftDetails==null)
            {
                shiftDetails=new ShiftDetails(transform,sounds);
                weather.Lightning+=shiftDetails.Lightning;
            }
            shiftDetails.Advance(dt,level,spot,trial.Sky,trial.Blackout,city.FireIntensity,trial.Sim.Applied);
        }

        void CloseAtmosphere()
        {
            if(shiftDetails==null)return;
            if(weather)weather.Lightning-=shiftDetails.Lightning;
            shiftDetails.Dispose();
            shiftDetails=null;
        }
    }

    // Everything moves in station space. Lightning flexes the suspended window hardware,
    // never the tracked camera, the player's hands or the walking surface.
    internal sealed class ShiftDetails : System.IDisposable
    {
        static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
        static Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
        static readonly Vector3 desk=P(2.435f,1.04f,-5.546f);
        static readonly Vector3 mug=desk+P(-.373f,0,.027f);
        static readonly Quaternion face=Quaternion.Euler(0,180,0);
        static readonly int StationWeather=Shader.PropertyToID("_StationWeather");
        static readonly int Interior=Shader.PropertyToID("_TempestInterior"), Dew=Shader.PropertyToID("_Dew");
        const int Ink=0x10212A, Slate=0x30464D, Marine=0x176370, Green=0x468D85, Rim=0xADB7B2,
            Copper=0xC27741, Gold=0xE2B35E, Warm=0xFFF3CB, Paper=0xEDE1BD, White=0xFBFAEA,
            Ash=0x80969D, Rust=0x9C422C, Blue=0x265E89, Orange=0xED6C39;
        const float Tau=Mathf.PI*2;
        readonly Soundscape audio;
        readonly Forge frame;
        readonly Transform[] hour=new Transform[2],minute=new Transform[2],pages=new Transform[2];
        readonly System.Random random=new System.Random(2087);
        readonly Material glass,rime;
        readonly Mesh moisture,ice;
        readonly MeshRenderer edgeIce;
        public float Frost {get;private set;}
        public float Condensation=>wet;
        float storm;
        Transform blades,sash;
        float age,angle,speed=1,wet,quakeAge=3,ballastAge=8,nextFailure=27,deadTime=1.6f;
        bool failure;

        public ShiftDetails(Transform parent,Soundscape clips)
        {
            audio=clips;
            frame=new Forge(Art.Node(parent,"Night shift",Vector3.zero));
            Shelf(frame);
            Coffee(frame);
            DeskFan(frame);
            Notes(frame);
            Watch(frame,0,P(2.44f,2.218f,-5.642f),.298f);
            Watch(frame,1,P(8.288f,2.574f,-5.623f),.208f);
            Window(frame);
            frame.Finish();
            glass=new Material(Resources.Load<Shader>("Dew")){name="Condensation and coffee vapour"};
            moisture=Droplets(frame.Root,glass);
            rime=new Material(Resources.Load<Shader>("Frost")){name="Feather ice",mainTexture=Resources.Load<Texture2D>("Rime")};
            ice=FrostBorder(sash,rime,out edgeIce);
        }

        static void Shelf(Forge f)
        {
            // A shallow return shelf sits above the skirting, beyond the walking limit.
            var p=desk;
            f.Box(p-Y*.057f,P(1.184f,.068f,.344f),Slate);
            f.Box(p-Y*.022f,P(1.173f,.042f,.335f),0x926144);
            f.Box(p-Z*.152f+Y*.736f,P(1.177f,1.633f,.048f),Slate);
            f.Box(p-Z*.119f+Y*.753f,P(1.096f,1.54f,.029f),0x273940);
            f.Box(p-Z*.092f+Y*.475f,P(1.026f,.596f,.031f),0x845337);
            f.Box(p-Z*.066f+Y*.474f,P(.981f,.557f,.024f),0xAD8052);
            for(int i=-1;i<=1;i+=2)
            {
                Vector3 a=p+X*(.552f*i)-Z*.124f;
                f.Box(a+Y*.653f,P(.046f,1.837f,.068f),Marine);
                f.Box(a-Y*.207f,P(.055f,.358f,.075f),Slate);
                f.Rod(a-Y*.324f,a+Z*.238f-Y*.079f,.019f,Green,false,8);
                f.Rod(a+Y*1.52f,a+Y*1.52f+Z*.247f,.018f,Slate,false,8);
                for(int k=0;k<4;k++)
                {
                    Vector3 pin=a+Y*(.421f*k+.117f)+Z*.036f;
                    f.Rod(pin,pin+Z*.015f,.015f,Rim,false,6);
                }
            }
            // Twin fluorescent tubes, end caps and ballast. One tube is unreliable.
            Vector3 light=p+Y*1.573f+Z*.042f;
            f.Box(light,P(1.16f,.076f,.25f),Ink);
            f.Box(light-Y*.037f,P(1.093f,.032f,.219f),Rim);
            for(int s=-1;s<=1;s+=2)
            {
                var socket=light+X*(s*.506f)-Y*.051f;
                f.Box(socket,P(.062f,.092f,.218f),Slate);
                var tube=light+Z*(s*.048f)-Y*.074f;
                f.Rod(tube-X*.48f,tube+X*.48f,.019f,s>0?Warm:0xD6FFF1,true,10);
                f.Box(light+Z*(s*.107f)-Y*.069f,P(1.06f,.051f,.008f),Marine);
                f.Box(p+P(.497f*s,-.057f,.175f),P(.116f,.016f,.007f),Gold);
            }
            f.Box(p+P(0,-.055f,.175f),P(.368f,.055f,.013f),Ink);
            f.Label("MERIDIAN",p+P(0,-.054f,.185f),.039f,Warm,face);
        }

        static void Coffee(Forge f)
        {
            var c=mug;
            f.Rod(c,c+Y*.004f,.084f,Ink,false,20);
            f.Rod(c+Y*.004f,c+Y*.013f,.081f,0x964B2B,false,20);
            f.Ring(c+Y*.014f,Y,.073f,.004f,Copper,false,24);
            f.Rod(c+Y*.013f,c+Y*.021f,.043f,Slate,false,18);
            f.Rod(c+Y*.02f,c+Y*.136f,.056f,Paper,false,22);
            f.Rod(c+Y*.029f,c+Y*.045f,.0568f,Marine,false,22);
            f.Ring(c+Y*.136f,Y,.054f,.0043f,Marine,false,24);
            f.Rod(c+Y*.136f,c+Y*.1369f,.0505f,0x452713,false,24);
            f.Ring(c+Y*.137f,Y,.0462f,.0015f,0xAD774D,false,20);
            f.Ring(c-X*.058f+Y*.082f,Z,.037f,.008f,Paper,false,22);
            f.Label("M",c+Y*.089f+Z*.058f,.047f,Rust,face);
            // Old mug stain and teaspoon laid to the right of the coaster.
            f.Ring(c+X*.126f+Y*.001f,Y,.049f,.002f,0x593824,false,20);
            Vector3 spoon=c+X*.112f+Y*.006f;
            f.Rod(spoon+Z*.083f,spoon-Z*.061f+X*.054f,.004f,Rim,false,8);
            f.Ball(spoon-Z*.061f+X*.053f,P(.029f,.008f,.04f),Rim);
        }

        void DeskFan(Forge f)
        {
            Vector3 foot=desk+P(.392f,0,.036f);
            f.Rod(foot,foot+Y*.022f,.108f,Ink,false,16);
            f.Rod(foot+Y*.021f,foot+Y*.042f,.103f,Green,false,16);
            f.Rod(foot+Y*.032f,foot+Y*.221f,.032f,Slate,false,12);
            f.Rod(foot+Y*.062f,foot+Y*.18f,.035f,Marine,false,12);
            f.Box(foot+Y*.04f+Z*.07f,P(.052f,.015f,.026f),Gold);
            var fan=f.Part("Enamel fan",foot+Y*.236f);
            fan.Root.localRotation=Quaternion.Euler(12,-36,0);
            fan.Rod(-Z*.128f,Z*.004f,.061f,Marine,false,16);
            fan.Rod(-Z*.128f,-Z*.107f,.065f,Slate,false,16);
            fan.Ring(Vector3.zero,Z,.165f,.0095f,Green,false,28);
            fan.Ring(Z*.046f,Z,.146f,.0046f,Rim,false,26);
            fan.Ring(Z*.064f,Z,.096f,.0038f,Rim,false,24);
            fan.Ring(-Z*.05f,Z,.137f,.005f,Slate,false,22);
            for(int i=0;i<14;i++)
            {
                var dir=P(Mathf.Sin(i*Tau/14),Mathf.Cos(i*Tau/14),0);
                fan.Rod(dir*.164f,dir*.137f+Z*.052f,.0034f,Rim,false,6);
                fan.Rod(dir*.137f+Z*.052f,dir*.026f+Z*.071f,.0034f,Rim,false,6);
                if(i%2==0)fan.Rod(dir*.166f,dir*.035f-Z*.069f,.004f,Slate,false,6);
            }
            fan.Rod(Z*.059f,Z*.077f,.033f,Marine,false,14);
            fan.Rod(Z*.077f,Z*.081f,.024f,Gold,false,14);
            var rotor=fan.Part("Three swept blades",Z*.009f);
            blades=rotor.Root;
            for(int i=0;i<3;i++)
            {
                var q=Quaternion.AngleAxis(i*120,Z);
                var prev=P(-.016f,.008f,.001f);
                var back=P(.011f,.008f,-.004f);
                for(int j=1;j<=7;j++)
                {
                    float t=j/7f;
                    float w=.012f+.03f*Mathf.Sin(2.91f*t);
                    var center=P(-.042f*t*t,.008f+.130f*t,0);
                    var edge=center-X*w+Z*(.009f*t);
                    var tail=center+X*w-Z*(.009f*t);
                    rotor.Quad(q*prev,q*back,q*tail,q*edge,0xE49F3E);
                    rotor.Quad(q*prev,q*edge,q*tail,q*back,0xAC682C);
                    prev=edge;back=tail;
                }
            }
            rotor.Rod(-Z*.01f,Z*.024f,.034f,Slate,false,14);
            f.Rod(foot+X*.061f,foot+X*.112f+Y*.019f-Z*.073f,.005f,Ink,false,8);
            f.Rod(foot+X*.112f+Y*.019f-Z*.073f,foot+X*.117f+Y*.102f-Z*.143f,.005f,Ink,false,8);
        }

        void Notes(Forge f)
        {
            Vector3 board=desk+P(0,.521f,-.052f);
            // A hand-drawn front chart, old photograph and a pencilled reminder.
            Vector3 chart=board+P(.058f,0,.006f);
            f.Box(chart,P(.336f,.354f,.004f),Paper);
            for(int i=0;i<7;i++)
                f.Box(chart+Y*(-.119f+.032f*i)+Z*.003f,P(.292f,.002f,.001f),0x828E84);
            Vector3 p=chart+P(.14f,-.08f,.006f);
            for(int i=1;i<=15;i++)
            {
                Vector3 b=chart+P(.14f-.0187f*i,.059f*Mathf.Sin(i*.59f-1.42f)-.025f+.002f*i,.006f);
                f.Rod(p,b,.003f,Blue,false,5);p=b;
            }
            f.Label("ŘÍJEN   2087",chart+Y*.122f+Z*.006f,.03f,Ink,face);
            f.Label("TLAK",chart-Y*.145f+Z*.006f,.022f,Rust,face);
            Vector3 card=board+P(-.304f,.033f,.014f);
            f.Box(card,P(.273f,.318f,.009f),Warm);
            f.Box(card+P(0,.02f,.007f),P(.248f,.244f,.004f),0x7197A3);
            f.Rod(card+P(-.059f,.081f,.009f),card+P(-.059f,.081f,.011f),.041f,0xF5C578,false,16);
            f.Box(card+P(0,-.065f,.011f),P(.248f,.071f,.002f),Marine);
            f.Box(card+P(.038f,.017f,.014f),P(.044f,.122f,.003f),White);
            f.Box(card+P(.038f,.016f,.017f),P(.044f,.025f,.003f),Rust);
            f.Box(card+P(.038f,.073f,.017f),P(.056f,.016f,.003f),Rust);
            f.Box(card+P(.038f,.093f,.017f),P(.042f,.021f,.003f),Gold,true);
            f.Box(card+P(.038f,.108f,.018f),P(.05f,.01f,.003f),Ink);
            for(int k=0;k<4;k++)f.Box(card+P(.069f-k*.044f,-.069f+.011f*(k%2),.014f),P(.034f,.003f,.002f),Ash);
            f.Label("PORTO LUMA",card+P(0,-.129f,.015f),.024f,Slate,face);
            var note=board+P(.355f,.074f,.016f);
            f.Box(note,P(.181f,.203f,.005f),0xF6CE65,false,Quaternion.AngleAxis(7,Z));
            f.Label("Vyměnit\nzářivku",note+Z*.007f,.035f,Ink,face);
            foreach(var pin in new[]{card+Y*.137f,chart+Y*.156f,note+Y*.081f})
                f.Rod(pin+Z*.001f,pin+Z*.022f,.011f,Rust,false,8);
            // Hinges along the clip let the free edges lift independently in the airflow.
            Vector3 clamp=desk+P(.018f,.012f,-.082f);
            f.Box(clamp+Z*.098f-Y*.006f,P(.346f,.011f,.219f),Ink);
            for(int i=0;i<2;i++)
            {
                var sheet=f.Part("Log sheet",clamp+P(.009f*i,.002f*i,.001f*i));
                pages[i]=sheet.Root;
                sheet.Box(Z*.098f,P(.314f,.0016f,.197f),i==0?0xD8CFB2:Paper);
                for(int row=0;row<8;row++)
                    sheet.Box(Z*(row*.019f+.033f)+Y*.001f,P(row%3==2?.206f:.276f,.00065f,.002f),row==0?Rust:Ash);
                sheet.Box(X*.091f+Z*.1f+Y*.001f,P(.002f,.0007f,.168f),Rust);
            }
            f.Box(clamp+Y*.008f,P(.118f,.015f,.023f),Rim);
            f.Box(clamp+Y*.019f,P(.054f,.013f,.016f),Ink);
            // Spare brass key, with a ceramic number tag.
            Vector3 ring=desk+P(.203f,.008f,.074f);
            f.Ring(ring,Y,.021f,.0036f,Gold,false,14);
            f.Box(ring-Z*.052f,P(.01f,.006f,.075f),Gold);
            f.Box(ring-Z*.084f+X*.006f,P(.017f,.007f,.016f),Gold);
            f.Rod(ring-Y*.004f+Z*.034f,ring+Y*.003f+Z*.034f,.019f,Green,false,12);
        }

        void Watch(Forge f,int index,Vector3 c,float radius)
        {
            f.Rod(c-Z*.187f,c+Z*.018f,radius,Ink,false,40);
            f.Rod(c+Z*.017f,c+Z*.035f,.949f*radius,Marine,false,40);
            f.Rod(c+Z*.035f,c+Z*.042f,.911f*radius,Warm,false,40);
            f.Ring(c+Z*.043f,Z,radius*.92f,radius*.022f,Gold,false,36);
            for(int i=0;i<60;i++)
            {
                var q=Quaternion.AngleAxis(i*6,Z);
                float r=i%5==0?.742f:.807f;
                f.Box(c+q*Y*(radius*(r+.865f)*.5f)+Z*.045f,
                    P(radius*(i%5==0?.036f:.011f),radius*(.865f-r),.003f),i==0?Rust:Ink,false,q);
            }
            if(index==0)
            {
                string[] numbers={"12","3","6","9"};
                for(int i=0;i<4;i++)f.Label(numbers[i],c+Quaternion.AngleAxis(i*90,Z)*Y*radius*.617f+Z*.05f,radius*.177f,Ink,face);
            }
            var h=f.Part("Hour",c+Z*.053f);
            var m=f.Part("Minute",c+Z*.062f);
            hour[index]=h.Root;minute[index]=m.Root;
            h.Box(Y*radius*.179f,P(.073f*radius,.564f*radius,.008f),Ink);
            m.Box(Y*radius*.281f,P(.041f*radius,.876f*radius,.006f),Rust);
            f.Rod(c+Z*.068f,c+Z*.081f,radius*.064f,Gold,false,12);
        }

        void Window(Forge f)
        {
            var pane=f.Part("Spring-mounted gasket",Vector3.zero);
            sash=pane.Root;
            pane.Pane(P(0,2,1.175f),P(6.65f,2.60f,.025f));
            for(int s=-1;s<=1;s+=2)
            {
                // Both edges move as one frame. The central skyline remains unobstructed.
                float y=s==1?3.322f:.688f;
                pane.Box(P(0,y,1.176f),P(6.76f,.071f,.055f),Slate);
                pane.Box(P(0,y-s*.031f,1.15f),P(6.67f,.013f,.018f),Rim);
                pane.Box(P(0,y-s*.044f,1.175f),P(6.63f,.021f,.029f),Ink);
                pane.Box(P(s*3.353f,2,1.173f),P(.077f,2.673f,.053f),Slate);
                pane.Box(P(s*3.312f,2,1.155f),P(.012f,2.636f,.017f),Rim);
                for(int k=-5;k<=5;k++)
                {
                    var r=P(k*.604f,y,1.141f);
                    pane.Rod(r,r-Z*.009f,.015f,Rim,false,6);
                    if(k%2==0)pane.Box(r-X*.078f,P(.067f,.018f,.007f),Ink);
                }
            }
        }

        // A four-sided rim leaves the viewing area unshaded even during a blizzard.
        static Mesh FrostBorder(Transform parent,Material frost,out MeshRenderer edge)
        {
            var v=new List<Vector3>(16);
            var triangles=new List<int>(24);
            void Strip(float x,float y,float end,float top)
            {
                int n=v.Count;
                v.Add(P(x,y,1.171f));v.Add(P(x,top,1.171f));v.Add(P(end,top,1.171f));v.Add(P(end,y,1.171f));
                triangles.Add(n);triangles.Add(n+1);triangles.Add(n+2);
                triangles.Add(n);triangles.Add(n+2);triangles.Add(n+3);
            }
            Strip(-3.31f,.731f,3.31f,1.345f);
            Strip(-3.31f,2.667f,3.31f,3.281f);
            Strip(-3.31f,1.345f,-2.696f,2.667f);
            Strip(2.696f,1.345f,3.31f,2.667f);
            var mesh=new Mesh{name="Observation glass edge"};
            mesh.SetVertices(v);mesh.SetTriangles(triangles,0);mesh.UploadMeshData(true);
            var go=Art.Node(parent,"Hoarfrost",Vector3.zero).gameObject;
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            edge=go.AddComponent<MeshRenderer>();
            edge.sharedMaterial=frost;
            edge.shadowCastingMode=ShadowCastingMode.Off;
            edge.receiveShadows=false;edge.enabled=false;
            return mesh;
        }

        Mesh Droplets(Transform parent,Material material)
        {
            var vertices=new List<Vector3>(1200);
            var uv=new List<Vector4>(1200);
            var indices=new List<int>(1800);
            void Quad(Vector3 center,int kind)
            {
                int first=vertices.Count;
                float seed=(float)random.NextDouble();
                for(int j=0;j<4;j++)
                {
                    vertices.Add(center);
                    uv.Add(new Vector4(j==0 || j==3?-1:1,j<2?-1:1,kind,seed));
                }
                indices.Add(first);indices.Add(first+1);indices.Add(first+2);
                indices.Add(first);indices.Add(first+2);indices.Add(first+3);
            }
            for(int i=0;i<364;i++)
            {
                float x=(float)random.NextDouble()*6.41f-3.205f;
                float y=(float)random.NextDouble()*2.38f+.81f;
                Quad(P(x,y,1.173f),i<257?0:1);
            }
            for(int i=0;i<13;i++)Quad(mug+Y*.141f,2);
            var mesh=new Mesh{name="Rain beads and steam ribbons"};
            mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);
            mesh.bounds=new Bounds(P(0,2,-2.16f),P(7.23f,3.04f,7.44f));
            mesh.UploadMeshData(true);
            var node=Art.Node(parent,"Glass and vapour",Vector3.zero);
            node.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=node.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            return mesh;
        }

        public void Lightning()
        {
            if(quakeAge<.42f)return;
            quakeAge=0;
            audio.Rattle(.79f);
            if(!failure && random.NextDouble()<.55f)nextFailure=.21f;
        }

        public void Advance(float dt,int level,int room,Front sky,bool outage,float fire,bool active)
        {
            age+=dt;quakeAge+=dt;
            float dripping=Mathf.Max(sky.RainAt(0,1.34f),Mathf.Max(sky.Rain,sky.WildRain)*.59f);
            wet=Mathf.MoveTowards(wet,Mathf.Clamp01(dripping),dt*(wet<dripping?.57f:.099f));
            float snow=Mathf.Max(sky.Snow,sky.WildSnow);
            float chill=active?Mathf.InverseLerp(1,-12,sky.Degrees):0;
            float freeze=Mathf.Max(chill*Mathf.Clamp01(1-sky.Sun*.38f),snow*.93f);
            Frost=Mathf.MoveTowards(Frost,freeze,dt*(Frost<freeze?.208f:.097f+sky.Sun*.09f));
            edgeIce.enabled=room!=3&&Frost>.002f;
            float cloud=Mathf.Clamp01(.64f*wet+.51f*snow+.69f*Mathf.Max(sky.Thunder,sky.WildThunder));
            storm=Mathf.MoveTowards(storm,cloud,dt*.41f);
            float quake=1-Mathf.SmoothStep(0,1,quakeAge/.77f);
            float impact=sky.LaunchClock-RainTrial.ImpactAt;
            float shock=impact<0||impact>.68f?0:Mathf.Exp(-6.5f*impact);
            float slide=quake*(Mathf.Sin(quakeAge*44f)+.28f*Mathf.Sin(quakeAge*88f))*.0054f+
                shock*Mathf.Sin(impact*63)*.012f;
            sash.localPosition=P(slide,shock*Mathf.Sin(impact*48)*.006f,
                quake*Mathf.Sin(quakeAge*56f)*.0076f+shock*Mathf.Cos(impact*61)*.016f);
            speed=Mathf.MoveTowards(speed,outage?0:1,dt*(outage?.71f:1.55f));
            angle=Mathf.Repeat(angle+dt*speed*721f,360);
            blades.localRotation=Quaternion.AngleAxis(angle,Z);
            for(int i=0;i<2;i++)
            {
                float flutter=1+.64f*Mathf.Sin(age*11.37f+i*.91f)+.29f*Mathf.Sin(age*18.77f);
                pages[i].localRotation=Quaternion.AngleAxis(-.68f-i*.52f-speed*flutter*(i==0?2.54f:6.37f),X);
                hour[i].localRotation=Quaternion.AngleAxis(sky.Hour*30f,Z);
                minute[i].localRotation=Quaternion.AngleAxis(Mathf.Repeat(sky.Hour,1f)*360f,Z);
            }

            // Slow, local dimming and recovery of a faulty ballast. This does not
            // modulate the whole room, shift exposure, or produce rapid flashes.
            if(!outage&&!failure && (nextFailure-=dt)<=0)
            {
                failure=true;ballastAge=0;
                deadTime=1.14f+1.07f*(float)random.NextDouble();
                nextFailure=32+49*(float)random.NextDouble();
                audio.Ballast();
            }
            ballastAge+=dt;
            float fault=0;
            if(failure)
            {
                fault=Mathf.SmoothStep(0,1,ballastAge/.21f)*(1-Mathf.SmoothStep(0,1,(ballastAge-deadTime)/.74f));
                if(ballastAge>deadTime+.75f)failure=false;
            }
            var phase=(sky.Hour-12)*Mathf.PI/12f;
            float east=Mathf.Sin(phase),sunHeight=Mathf.Cos(phase)+.255f*Mathf.Sin(sky.Season*Mathf.PI*.5f);
            float lowSun=(1-Mathf.SmoothStep(0,1,Mathf.Abs(sunHeight-.086f)/.54f))*(1-wet*.65f);
            float light=speed*(1-.82f*fault);
            Shader.SetGlobalVector(Interior,new Vector4(Mathf.Max(-east,0)*lowSun,Mathf.Max(east,0)*lowSun,light,east));
            float wave=active && sky.LaunchClock<2.1f ? sky.LaunchClock : -1;
            Shader.SetGlobalVector(StationWeather,new Vector4(storm,Frost,Mathf.Max(quake,shock*.69f),wave));
            glass.SetVector(Dew,new Vector4(age,wet*(1-.83f*Frost),speed,slide));
            audio.Environment(dt,level,room,sky.Hour,wet,fire,speed,!outage);
        }

        public void Dispose()
        {
            frame.Dispose();
            Shader.SetGlobalVector(Interior,new Vector4(0,0,1,0));
            Shader.SetGlobalVector(StationWeather,new Vector4(0,0,0,-1));
            if(rime)Object.Destroy(rime);
            if(ice)Object.Destroy(ice);
            if(moisture)Object.Destroy(moisture);
            if(glass)Object.Destroy(glass);
        }
    }
}
