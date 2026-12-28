using UnityEngine;
using UnityEngine.UI;
using static Tempest.RainTrial;

namespace Tempest
{
    // Rear service stations share the same local coordinates as the interaction model.
    public sealed class ServiceBay : System.IDisposable
    {
        const int Ink=0x0C1925, Seal=0x172D3E, Iron=0x284254, Blue=0x38596D, Slate=0x55778B,
            Alloy=0x91ABB9, Steel=0xC0D3DC, White=0xE3F3F4, Gold=0xF5A127, Amber=0xFFCA48,
            Red=0xE74C36, Hot=0xFF7642, Copper=0xAE5528, Mint=0x68F0BC, Green=0x28987C,
            Cyan=0x54E9FF, Water=0x1C96BF, Violet=0xAA98FF, Marine=0x0D526B;
        static readonly Vector3 X=Vector3.right, Y=Vector3.up, Z=Vector3.forward;
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        static readonly int[] Accessories={Cell,Cartridge,Cool,Lead,Spare};
        static readonly int[] Bands={Mint,Amber,Cyan,Hot,Violet};
        static readonly int[] Enamels={Amber,Water,Cyan,Hot,Mint,Violet,Red,0x50ACFD};

        readonly Forge power,cargo;
        readonly Transform[] stock=new Transform[5],leaves=new Transform[8],units=new Transform[8];
        readonly Cable lead,patch;
        static readonly Vector3 LeadFeed=V(-.704f,.762f,-.132f),PatchFeed=V(.737f,.866f,-.136f);
        Transform latch,needle,key,breaker,torch,platform,crate,lid,plug,siren;
        Text powerLabel,manifest;
        float door,lidAngle,lift,isolation,age;
        int lastOrder=-2,previousInstalled=-1;
        string status;
        bool initial=true;

        public ServiceBay(Transform parent)
        {
            Forge Bay(string name,int zone)
            {
                var root=Art.Node(parent,name,Origin(zone));
                root.localRotation=Quaternion.AngleAxis(180,Y);
                return new Forge(root);
            }
            power=Bay("Power distribution",4);
            cargo=Bay("Freight and upgrades",6);
            Cabinet(power,Cyan);
            Cabinet(cargo,Gold);
            BuildPower();
            BuildCargo();
            power.Finish();
            cargo.Finish();
            lead=new Cable(power.Root,"Generator lead",Hot);
            patch=new Cable(cargo.Root,"Expansion bus",Cyan);
        }

        public void Dispose()
        {
            lead.Dispose();
            patch.Dispose();
            power.Dispose();
            cargo.Dispose();
            Object.Destroy(power.Root.gameObject);
            Object.Destroy(cargo.Root.gameObject);
        }

        static void Show(Transform t,bool on)
        {
            if(t.gameObject.activeSelf!=on)t.gameObject.SetActive(on);
        }

        static void Bolt(Forge f,Vector3 p,float r=.014f)
        {
            f.Rod(p,p-Z*.008f,r*1.35f,Ink,false,8);
            f.Rod(p-Z*.008f,p-Z*.017f,r,Alloy,false,6);
        }

        static void Plate(Forge f,Vector3 p,float w,float h,int edge,int panel)
        {
            f.Box(p,V(w,h,.072f),edge);
            f.Box(p-Z*.039f,V(w-.041f,h-.041f,.018f),panel);
            for(int s=-1;s<=1;s+=2)
            for(int k=-1;k<=1;k+=2)
                Bolt(f,p+V((w*.5f-.035f)*s,(h*.5f-.035f)*k,-.05f),.009f);
        }

        static void Slats(Forge f,Vector3 p,float w,int count)
        {
            f.Box(p,V(w+.025f,count*.033f+.02f,.017f),Ink);
            for(int i=0;i<count;++i)
                f.Box(p+V(0,(i-(count-1)*.5f)*.033f,-.011f),V(w,.014f,.039f),
                    Slate,false,Quaternion.AngleAxis(26,X));
        }

        static void Caution(Forge f,Vector3 p,int n,float pitch=.058f)
        {
            f.Box(p,V(n*pitch+.034f,.064f,.022f),Ink);
            for(int i=0;i<n;++i)
                f.Box(p+V((i-.5f*(n-1))*pitch,0,-.013f),V(.42f*pitch,.057f,.009f),
                    Gold,false,Quaternion.AngleAxis(-32,Z));
        }

        static void Cabinet(Forge f,int accent)
        {
            f.Box(V(0,.165f,.175f),V(3.128f,.33f,.549f),Ink);
            f.Box(V(0,1.343f,.238f),V(3.045f,2.191f,.387f),Iron);
            f.Box(V(0,.285f,.164f),V(3.17f,.103f,.613f),Alloy);
            f.Box(V(0,2.483f,.194f),V(3.164f,.131f,.486f),Slate);
            f.Box(V(0,2.491f,-.062f),V(2.943f,.054f,.034f),Ink);
            for(int i=-1;i<=1;++i)
                f.Box(V(i*.935f,2.491f,-.083f),V(.86f,.018f,.012f),accent,true);
            for(int s=-1;s<=1;s+=2)
            {
                f.Box(V(s*1.5f,1.345f,.018f),V(.122f,2.16f,.232f),Seal);
                f.Box(V(s*1.51f,1.376f,-.103f),V(.065f,1.83f,.029f),Alloy);
                f.Box(V(s*1.51f,1.376f,-.124f),V(.021f,1.74f,.015f),accent,true);
                for(int i=0;i<4;i++)
                {
                    float y=.426f+i*.617f;
                    f.Box(V(s*1.51f,y,-.132f),V(.135f,.082f,.043f),Blue);
                    Bolt(f,V(s*1.51f,y,-.155f));
                }
                f.Rod(V(s*1.19f,2.55f,.216f),V(s*1.19f,3.126f,.216f),.066f,Alloy,false,12);
                f.Rod(V(s*1.19f,2.78f,.216f),V(s*1.19f,2.916f,.216f),.083f,Seal,false,12);
                f.Rod(V(s*1.19f,2.818f,.216f),V(s*1.19f,2.845f,.216f),.087f,accent,false,12);
            }
        }

        void BuildPower()
        {
            var f=power;
            // Keep the staging surface below the lowest spare and shutter.
            f.Box(WorkBench.Top,WorkBench.Size,Alloy);
            f.Box(WorkBench.Top-Y*.029f,WorkBench.Size-V(.02f,.015f,.02f),Ink);
            Plate(f,V(-1.095f,1.293f,.007f),.748f,1.261f,Slate,Seal);
            Plate(f,V(-1.095f,2.086f,.005f),.747f,.272f,Blue,Ink);
            f.Label("NÁHRADNÍ DÍLY",V(-1.095f,2.086f,-.05f),.065f,White);
            for(int i=0;i<5;++i)
            {
                int id=Accessories[i], colour=Bands[i];
                Vector3 p=Base(id);
                f.Box(p+.12f*Z,V(.259f,.269f,.065f),Blue);
                f.Box(p+.083f*Z,V(.227f,.241f,.021f),Ink);
                f.Box(p+V(0,-.128f,.049f),V(.232f,.022f,.14f),Slate);
                f.Box(p+V(0,-.127f,-.023f),V(.162f,.012f,.008f),colour,true);
                var part=f.Part("Service part "+id,p,id);
                stock[i]=part.Root;
                Accessory(part,id,colour);
                Vector3 socket=Target(id);
                if(id==Lead||id==Cool)
                {
                    f.Rod(socket+.139f*Z,socket+.084f*Z,.113f,Slate,false,16);
                    f.Rod(socket+.084f*Z,socket+.078f*Z,.096f,Ink,false,16);
                    f.Ring(socket+.073f*Z,Z,.092f,.009f,colour,true,24);
                    for(int j=0;j<3;++j)
                    {
                        Vector3 pin=socket+Z*.079f+Quaternion.AngleAxis(j*120,Z)*Y*.046f;
                        f.Rod(pin,pin-.018f*Z,.012f,Gold,false,8);
                    }
                }
                else
                {
                    f.Box(socket+.116f*Z,V(.214f,.256f,.068f),Ink);
                    f.Box(socket+.079f*Z,V(.191f,.222f,.012f),colour,true);
                    f.Box(socket+.065f*Z,V(.173f,.202f,.021f),Seal);
                    for(int j=-1;j<=1;j+=2)
                        f.Box(socket+V(0,.083f*j,.036f),V(.125f,.022f,.041f),Gold);
                }
            }

            // Recessed electrical distribution panel with a top-folding steel shutter.
            Plate(f,V(-.04f,1.29f,-.021f),1.147f,1.224f,Alloy,Iron);
            for(int s=-1;s<=1;s+=2)
            {
                f.Box(V(-.04f+s*.525f,1.30f,-.168f),V(.065f,1.061f,.245f),Slate);
                f.Box(V(-.04f+s*.525f,1.30f,-.297f),V(.038f,1.03f,.025f),Ink);
                for(int j=0;j<6;++j) Bolt(f,V(-.04f+s*.525f,.864f+.172f*j,-.312f),.009f);
            }
            f.Box(V(-.04f,1.85f,-.171f),V(1.115f,.124f,.319f),Blue);
            Caution(f,V(-.04f,1.845f,-.34f),16);
            f.Box(V(-.04f,.755f,-.181f),V(1.107f,.095f,.314f),Seal);
            for(int i=0;i<8;i++)
            {
                var section=f.Part("Hinged shutter",Vector3.zero);
                leaves[i]=section.Root;
                section.Box(V(0,-.062f,0),V(.995f,.119f,.023f),i==0||i==7?Blue:Slate);
                section.Box(V(0,-.103f,-.012f),V(.961f,.017f,.008f),Alloy);
                section.Rod(-.479f*X,.479f*X,.009f,Ink,false,8);
                section.Box(V(-.405f,-.056f,-.016f),V(.027f,.08f,.013f),Gold);
                // Split the warning stencil at the hinges so it folds with the shutter.
                void Stripe(float left,float right,float lo,float hi)
                {
                    section.Quad(V(left,-.01f,-.018f),V(right,-.01f,-.018f),
                        V(hi,-.116f,-.018f),V(lo,-.116f,-.018f),Amber);
                }
                if(i==2)Stripe(-.013f,.152f,-.103f,.061f);
                if(i==3)Stripe(-.114f,.049f,-.198f,-.042f);
                if(i==4)Stripe(-.036f,.152f,-.08f,.028f);
                if(i==5)Stripe(-.085f,.014f,-.121f,-.112f);
                if(i==3)section.Box(V(-.017f,-.098f,-.018f),V(.326f,.036f,.002f),Amber);
            }
            var grip=f.Part("Shutter grip",Base(Door),Door);latch=grip.Root;
            // Horizontal pull held by two brackets on the lower fold.
            // Leave space behind the bar for a gloved fingertip.
            grip.Box(V(0,0,.076f),V(.344f,.095f,.019f),Ink);
            for(int s=-1;s<2;s+=2)
            {
                grip.Rod(V(s*.139f,0,0),V(s*.139f,0,.078f),.021f,Alloy,false,12);
                grip.Rod(X*(s*.132f),X*(s*.16f),.032f,Seal,false,14);
                grip.Rod(X*(s*.116f),X*(s*.132f),.031f,Amber,false,14);
                grip.Rod(V(s*.028f,-.008f,-.031f),V(0,.011f,-.031f),.005f,Ink,true,6);
            }
            grip.Rod(-.116f*X,.116f*X,.029f,Gold,false,16);
            Plate(f,V(-.036f,2.132f,.005f),1.11f,.312f,Slate,Ink);
            powerLabel=f.Label("SERVIS",V(-.036f,2.134f,-.051f),.08f,Amber);
            Slats(f,V(-.82f,.484f,.021f),.922f,5);
            Slats(f,V(.28f,.484f,.021f),.88f,5);
            f.Rod(LeadFeed+.20f*Z,LeadFeed,.05f,Steel,false,10);
            Controls(f);
        }

        internal static Vector3 VisibleLead(RainTrial t)
        {
            // A ray drag travels on the socket plane. Bring the pins forward
            // while crossing the raised cabinet rails, then seat the plug again.
            var tip=t.Local(Lead);
            if(t.Moving==Lead)
            {
                // Leave room under the plug for the downward bend of the lead.
                float side=Mathf.Min(tip.x+.565f,.485f-tip.x);
                float sill=Mathf.Min(tip.y-1.11f,1.845f-tip.y);
                float edge=tip.x<-.565f ? -side : Mathf.Min(side,sill);
                float forward=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.235f,.115f,edge));
                tip.z=Mathf.Min(tip.z,Mathf.Lerp(-.15f,-.5f,forward));
            }
            return tip;
        }

        static void Accessory(Forge g,int id,int color)
        {
            if(id==Lead||id==Wire)
            {
                g.Rod(.094f*Z,-.053f*Z,.063f,Ink,false,12);
                g.Rod(.063f*Z,-.019f*Z,.073f,color,false,12);
                for(int i=0;i<3;i++)
                {
                    Vector3 pin=Quaternion.AngleAxis(i*120,Z)*Y*.034f;
                    g.Rod(pin+.078f*Z,pin+.124f*Z,.009f,Gold,false,8);
                    g.Rod(pin-.045f*Z,pin-.056f*Z,.01f,Steel,false,8);
                }
                g.Ring(-.052f*Z,Z,.046f,.006f,color,true,20);
                g.Rod(-.062f*Y,-.115f*Y,.026f,Seal,false,10);
            }
            else if(id==Cartridge||id==Cool)
            {
                g.Rod(-.088f*Y,.088f*Y,.047f,id==Cool?Water:Copper,false,14);
                g.Rod(-.069f*Y,.069f*Y,.048f,color,true,14);
                for(int i=-2;i<=2;++i)
                    g.Rod((i*.022f-.003f)*Y,(i*.022f+.003f)*Y,.05f,id==Cool?Marine:Gold,false,12);
                for(int s=-1;s<=1;s+=2)
                {
                    g.Rod(.068f*s*Y,.103f*s*Y,.057f,Steel,false,12);
                    g.Rod(.091f*s*Y,.109f*s*Y,.043f,Seal,false,10);
                }
                g.Box(V(-.021f,0,-.046f),V(.008f,.117f,.005f),White,true);
            }
            else
            {
                g.Box(Vector3.zero,V(.155f,.172f,.111f),Seal);
                g.Box(-.05f*Z,V(.126f,.133f,.031f),id==Spare?Blue:Green);
                for(int s=-1;s<=1;s+=2)
                {
                    g.Box(Y*(.069f*s),V(.161f,.022f,.127f),color);
                    g.Box(V(.041f*s,.096f,0),V(.027f,.028f,.055f),Gold);
                }
                if(id==Cell)
                {
                    g.Box(V(0,.013f,-.068f),V(.065f,.013f,.009f),Mint,true);
                    g.Box(V(0,.013f,-.069f),V(.013f,.065f,.009f),Mint,true);
                    g.Box(V(0,-.034f,-.068f),V(.048f,.009f,.009f),Mint,true);
                }
                else
                    for(int i=-2;i<=2;++i)
                        g.Box(V(i*.021f,0,-.072f),V(.011f,.083f,.018f),Violet);
            }
        }

        void Controls(Forge f)
        {
            Plate(f,V(1.035f,1.51f,.005f),.811f,1.683f,Slate,Blue);
            Vector3 gauge=V(.876f,2.104f,-.076f);
            f.Rod(gauge+.057f*Z,gauge-.035f*Z,.201f,Ink,false,40);
            f.Rod(gauge-.036f*Z,gauge-.04f*Z,.17f,Steel,false,36);
            f.Ring(gauge-.04f*Z,Z,.182f,.012f,Alloy,false,32);
            for(int j=0;j<=16;j++)
            {
                float a=117-j*14.625f;
                Quaternion q=Quaternion.AngleAxis(a,Z);
                f.Box(gauge+q*Y*.14f-Z*.044f,V(.011f,j%4==0?.048f:.026f,.009f),j<4?Red:Ink,false,q);
            }
            f.Label("kWh",gauge+V(0,-.077f,-.05f),.04f,Ink);
            var n=f.Part("Energy needle",gauge-.056f*Z);needle=n.Root;
            n.Box(V(0,.049f,0),V(.013f,.18f,.008f),Red);
            n.Rod(-.013f*Z,.005f*Z,.023f,Ink,false,12);

            Vector3 cut=Base(Cut);
            f.Box(cut+.13f*Z,V(.346f,.276f,.162f),Seal);
            f.Box(cut+.044f*Z,V(.292f,.239f,.023f),Ink);
            for(int s=-1;s<=1;s+=2)
            {
                f.Box(cut+V(.126f*s,0,.021f),V(.034f,.242f,.052f),Alloy);
                f.Box(cut+V(s*.084f,0,.028f),V(.027f,.186f,.021f),Red);
            }
            var rocker=f.Part("Emergency disconnect",cut,Cut);breaker=rocker.Root;
            rocker.Rod(-.132f*X,.132f*X,.037f,Red,false,12);
            rocker.Rod(-.097f*X,.097f*X,.039f,Hot,false,12);
            rocker.Box(V(0,0,-.04f),V(.074f,.013f,.009f),White,true);
            f.Label("ODPOJIT",cut+V(0,-.188f,.14f),.045f,White);

            Vector3 sw=Base(Ignition);
            f.Rod(sw+.195f*Z,sw+.036f*Z,.153f,Ink,false,32);
            f.Rod(sw+.037f*Z,sw+.018f*Z,.101f,Alloy,false,24);
            f.Ring(sw+.031f*Z,Z,.13f,.01f,Amber,false,24);
            for(int i=0;i<6;i++)
            {
                var q=Quaternion.AngleAxis(-18*i,Z);
                f.Box(sw+q*Y*.125f+Z*.018f,V(.008f,.035f,.008f),White,true,q);
            }
            var k=f.Part("Ignition key",sw,Ignition);key=k.Root;
            k.Rod(-.042f*Z,.026f*Z,.063f,Seal,false,16);
            k.Box(-.048f*Z,V(.039f,.173f,.065f),Gold);
            k.Box(V(0,.059f,-.083f),V(.022f,.032f,.009f),PaleKey,true);
            f.Label("START",sw+V(0,-.203f,.14f),.061f,Mint);
            Slats(f,V(.871f,.826f,-.058f),.344f,3);

            Vector3 light=Base(Lamp);
            f.Box(light+.11f*Z,V(.201f,.495f,.106f),Ink);
            for(int s=-1;s<=1;s+=2)
                f.Box(light+V(0,.103f*s,.049f),V(.158f,.043f,.07f),Alloy);
            var lamp=f.Part("Emergency torch",light,Lamp);torch=lamp.Root;
            lamp.Rod(-.188f*Y,.121f*Y,.041f,Gold,false,12);
            lamp.Rod(-.138f*Y,.043f*Y,.043f,Ink,false,12);
            for(int i=0;i<6;i++)
                lamp.Rod(Y*(-.116f+i*.024f),Y*(-.109f+i*.024f),.045f,Blue,false,10);
            lamp.Rod(.093f*Y,.177f*Y,.066f,Gold,false,16);
            lamp.Rod(.143f*Y,.186f*Y,.069f,Seal,false,16);
            lamp.Rod(.16f*Y,.17f*Y,.0695f,Cyan,true,16);
            lamp.Rod(.185f*Y,.191f*Y,.059f,White,true,16);
            lamp.Box(V(0,.061f,-.039f),V(.033f,.027f,.019f),Red);
            f.Rod(V(1.274f,1.86f,-.094f),V(1.274f,1.932f,-.094f),.094f,Ink);
            f.Ball(V(1.274f,2,-.094f),V(.171f,.248f,.171f),0x782B25);
            var beacon=f.Part("Rotary warning light",V(1.274f,2,-.094f));siren=beacon.Root;
            beacon.Box(-.068f*Z,V(.113f,.139f,.037f),Hot,true);
            beacon.Box(.068f*Z,V(.113f,.139f,.037f),Red,true);
        }
        const int PaleKey=0xFFEB91;

        void BuildCargo()
        {
            var f=cargo;
            // Twin guided rams carry a clamshell case to the discharge height.
            Plate(f,V(-.728f,1.326f,.177f),1.376f,2.145f,Slate,Seal);
            for(int s=-1;s<=1;s+=2)
            {
                float x=-.73f+.567f*s;
                f.Rod(V(x,.34f,.019f),V(x,2.33f,.019f),.043f,Steel,false,14);
                f.Rod(V(x,.355f,.019f),V(x,.709f,.019f),.083f,Gold,false,14);
                f.Rod(V(x,.646f,.019f),V(x,.714f,.019f),.09f,Seal,false,14);
                f.Box(V(x,2.217f,.034f),V(.178f,.203f,.21f),Blue);
                Bolt(f,V(x,2.228f,-.079f));
                for(int i=0;i<10;i++)
                    f.Box(V(x+.071f*s,.83f+.121f*i,.091f),V(.039f,.022f,.049f),Gold,true);
            }
            f.Box(V(-.73f,.352f,-.126f),V(1.326f,.097f,.472f),Blue);
            Caution(f,V(-.73f,.348f,-.373f),19);
            var liftFrame=f.Part("Freight elevator",Vector3.zero);platform=liftFrame.Root;
            liftFrame.Box(V(-.73f,.89f,-.088f),V(1.224f,.121f,.637f),Iron);
            liftFrame.Box(V(-.73f,.967f,-.088f),V(1.205f,.042f,.634f),Alloy);
            for(int s=-1;s<=1;s+=2)
            {
                float x=-.73f+.567f*s;
                liftFrame.Box(V(x,.976f,.01f),V(.176f,.345f,.197f),Slate);
                liftFrame.Box(V(x,.979f,-.095f),V(.115f,.245f,.017f),Gold);
                Bolt(liftFrame,V(x,1.061f,-.11f));
                Bolt(liftFrame,V(x,.897f,-.11f));
            }
            Caution(liftFrame,V(-.73f,.896f,-.416f),15);
            var box=liftFrame.Part("Supply crate",Vector3.zero);crate=box.Root;
            box.Box(V(-.73f,1.043f,-.092f),V(.917f,.112f,.526f),Ink);
            box.Box(V(-.73f,1.052f,-.363f),V(.924f,.069f,.029f),Gold);
            box.Box(V(-.73f,1.263f,.142f),V(.917f,.396f,.064f),Blue);
            for(int s=-1;s<=1;s+=2)
                box.Box(V(-.73f+s*.434f,1.256f,-.088f),V(.056f,.327f,.509f),Blue);
            var cover=box.Part("Crate clamshell",V(-.73f,1.488f,.152f));lid=cover.Root;
            cover.Box(V(0,.011f,-.256f),V(.938f,.069f,.544f),Gold);
            cover.Box(V(0,-.198f,-.503f),V(.922f,.387f,.043f),Slate);
            cover.Box(V(0,-.202f,-.527f),V(.814f,.302f,.014f),Blue);
            for(int s=-1;s<=1;s+=2)
            {
                cover.Box(V(s*.328f,-.166f,-.54f),V(.069f,.421f,.022f),Gold);
                cover.Box(V(s*.328f,.056f,-.256f),V(.069f,.022f,.534f),Seal);
                Bolt(cover,V(s*.328f,-.32f,-.552f));
                Bolt(cover,V(s*.328f,-.037f,-.552f));
            }
            cover.Box(V(0,-.055f,-.538f),V(.247f,.109f,.027f),Ink);
            for(int s=-1;s<=1;s+=2)
                cover.Rod(V(.101f*s,-.058f,-.546f),CrateGrip+X*(.101f*s),.016f,Alloy,false,10);
            var liftHandle=cover.Part("Lift handle",Vector3.zero,Crate);
            liftHandle.Rod(CrateGrip-.111f*X,CrateGrip+.111f*X,.032f,Amber,false,12);
            cover.Label("ZVEDNOUT",V(0,-.202f,-.538f),.066f,White);
            Plate(f,V(-.73f,2.216f,.032f),.957f,.227f,Iron,Ink);
            manifest=f.Label("",V(-.73f,2.22f,-.028f),.064f,Amber);

            Plate(f,V(.752f,1.376f,.007f),1.397f,2.028f,Alloy,Iron);
            Plate(f,V(.43f,1.40f,-.074f),.643f,.448f,Slate,Ink);
            for(int s=-1;s<=1;s+=2)
            {
                f.Box(V(.43f+.255f*s,1.4f,-.155f),V(.042f,.348f,.102f),Alloy);
                f.Box(V(.43f,1.4f+.146f*s,-.133f),V(.46f,.016f,.031f),Amber,true);
                for(int i=0;i<9;i++)
                    f.Box(V(.234f+i*.049f,1.4f+.076f*s,-.145f),V(.023f,.064f,.021f),Gold);
            }
            Vector3 socket=Target(Wire);
            f.Rod(socket+.197f*Z,socket+.057f*Z,.172f,Ink,false,20);
            f.Rod(socket+.064f*Z,socket+.042f*Z,.101f,Slate,false,20);
            f.Ring(socket+.047f*Z,Z,.118f,.015f,Cyan,true,24);
            f.Rod(socket+.043f*Z,socket+.037f*Z,.079f,Ink,false,12);
            for(int j=0;j<3;j++)
            {
                Vector3 p=socket+Z*.04f+Quaternion.AngleAxis(j*120,Z)*Y*.042f;
                f.Rod(p,p-.018f*Z,.013f,Gold,false,8);
            }
            f.Box(V(.48f,.881f,-.087f),V(.256f,.264f,.136f),Seal);
            f.Rod(PatchFeed+.12f*Z,PatchFeed,.053f,Steel,false,12);
            Slats(f,V(1.091f,.832f,-.055f),.498f,6);
            Caution(f,V(.735f,.486f,-.087f),18);
            var connector=f.Part("Expansion plug",Base(Wire),Wire);plug=connector.Root;
            Accessory(connector,Wire,Cyan);
            for(int i=0;i<Career.Modules.Length;++i)
            {
                Vector3 p=Rack(i);
                f.Box(p+Z*.061f,V(.303f,.243f,.068f),Seal);
                f.Box(p+Z*.017f,V(.271f,.194f,.031f),Ink);
                f.Box(p+V(0,-.103f,-.006f),V(.109f,.012f,.026f),Enamels[i]);
                var unit=f.Part(Career.Modules[i],p,Unit);units[i]=unit.Root;
                Module(unit,i);
            }
        }

        static Vector3 Rack(int i)=>V(.257f+i%4*.328f,2.188f-i/4*.29f,-.105f);

        // A shared plug fits the lift, the installation slot and the store.
        // Each machine stays a single rigid mesh, including its rear contacts.
        internal static readonly Vector3 CrateGrip=V(0,-.058f,-.626f);
        internal static readonly Vector3 ModuleGrip=V(0,-.068f,-.161f);
        // Keep the metal grip under the fingers until release. The spring
        // then retracts the rest of the lid clear of the delivery.
        internal static float CrateAngle(float travel)
        {
            float arm=CrateGrip.magnitude;
            return Mathf.Rad2Deg*(Mathf.Asin((CrateGrip.y+travel*Range(Crate))/arm)
                -Mathf.Asin(CrateGrip.y/arm));
        }
        internal static void Module(Forge g,int index)
        {
            int c=Enamels[index];
            for(int s=-1;s<=1;s+=2)
                g.Rod(V(.095f*s,-.104f,-.079f),ModuleGrip+X*(s*.095f),.014f,Alloy,false,10);
            g.Rod(ModuleGrip-.107f*X,ModuleGrip+.107f*X,.026f,Seal,false,14);
            g.Rod(ModuleGrip-.077f*X,ModuleGrip+.077f*X,.027f,c,false,14);
            g.Box(V(0,-.106f,0),V(.424f,.04f,.16f),Iron);
            g.Box(V(0,-.109f,-.082f),V(.382f,.016f,.007f),c);
            g.Box(V(0,-.106f,.081f),V(.257f,.031f,.007f),Ink);
            for(int i=-4;i<=4;i++)
            {
                Vector3 p=V(i*.026f,-.106f,.086f);
                Vector3 x=X*.007f,y=Y*.011f;
                g.Quad(p-x-y,p+x-y,p+x+y,p-x+y,Gold);
            }
            for(int s=-1;s<=1;s+=2)
            {
                g.Box(V(s*.203f,-.104f,0),V(.03f,.044f,.169f),Alloy);
                g.Box(V(s*.202f,-.103f,-.086f),V(.018f,.012f,.006f),c,true);
            }
            switch(index)
            {
                case 0:Dynamo(g,c);break;
                case 1:PumpAssembly(g,c);break;
                case 2:Cooler(g,c);break;
                case 3:ArcCoils(g,c);break;
                case 4:RadarScope(g,c);break;
                case 5:VortexFan(g,c);break;
                case 6:Thermostat(g,c);break;
                case 7:Reservoir(g,c);break;
            }
        }

        static void Dynamo(Forge g,int c)
        {
            // Exposed copper windings between two end bells and an output shaft.
            Vector3 p=V(0,0,-.007f);
            g.Rod(p-.218f*X,p+.218f*X,.033f,Steel,false,12);
            g.Rod(p-.113f*X,p+.113f*X,.067f,Copper,false,14);
            for(int i=-3;i<=3;i++)
            {
                var turn=p+X*(.023f*i);
                g.Rod(turn-X*.008f,turn+X*.008f,.077f,0xF3883D,false,14);
            }
            for(int s=-1;s<=1;s+=2)
            {
                g.Box(V(s*.131f,-.062f,0),V(.081f,.059f,.125f),Seal);
                g.Rod(p+X*(s*.088f),p+X*(s*.17f),.087f,c,false,16);
                g.Rod(p+X*(s*.168f),p+X*(s*.188f),.062f,Iron,false,12);
                g.Rod(p+X*(s*.102f),p+X*(s*.114f),.09f,Seal,false,16);
                g.Box(V(s*.134f,.091f,0),V(.025f,.055f,.036f),Ink);
            }
            g.Box(V(0,.11f,0),V(.298f,.027f,.045f),Slate);
            g.Box(V(0,.11f,0),V(.163f,.034f,.048f),c);
        }

        static void PumpAssembly(Forge g,int c)
        {
            // Inlet, raised outlet, pump housing and side filter.
            Vector3 p=V(-.043f,.004f,0);
            g.Rod(V(-.214f,.004f,0),V(.136f,.004f,0),.036f,Steel,false,12);
            g.Rod(V(-.192f,.004f,0),V(-.169f,.004f,0),.053f,c,false,12);
            g.Rod(V(-.112f,.013f,0),V(-.112f,.117f,0),.037f,c,false,12);
            g.Rod(V(-.112f,.096f,0),V(-.112f,.123f,0),.049f,Steel,false,12);
            g.Rod(V(-.112f,.124f,0),V(-.112f,.119f,0),.03f,Ink,false,12);
            g.Box(p-Y*.081f,V(.113f,.033f,.118f),Iron);
            g.Rod(p+Z*.069f,p-Z*.07f,.093f,c,false,18);
            g.Rod(p-Z*.069f,p-Z*.087f,.076f,Marine,false,16);
            for(int i=0;i<6;i++)
            {
                Vector3 bolt=p+Quaternion.AngleAxis(60*i,Z)*(Y*.061f);
                g.Rod(bolt-Z*.085f,bolt-Z*.094f,.008f,Steel,false,6);
            }
            g.Rod(p-Z*.084f,p-Z*.112f,.044f,Steel,false,14);
            g.Rod(p-Z*.11f,p-Z*.114f,.034f,Ink,false,14);
            g.Rod(p-Z*.113f,p-Z*.116f,.023f,Cyan,true,12);
            g.Rod(p+Z*.06f,p+Z*.082f,.05f,Alloy,false,12);
            g.Rod(X*.135f-Y*.09f,X*.135f+Y*.098f,.054f,Blue,false,12);
            g.Rod(X*.135f+Y*.077f,X*.135f+Y*.109f,.063f,c,false,12);
            for(int i=-2;i<=2;i++)
                g.Box(V(.135f,.027f*i,-.053f),V(.046f,.013f,.009f),i<=0?Cyan:Ink,i<=0);
        }

        // Two swept surfaces per blade. The blade tips are pitched forward
        // and backed by a dark metal disc, so the hub reads clearly at distance.
        static void Impeller(Forge g,Vector3 p,float radius,int count,int color)
        {
            g.Rod(p+Z*.015f,p-Z*.006f,radius,Ink,false,20);
            for(int i=0;i<count;i++)
            {
                Quaternion q=Quaternion.AngleAxis(i*360f/count,Z);
                Vector3 A(float angle,float r,float z)=>p+q*(Quaternion.AngleAxis(angle,Z)*Y*r*radius-Z*z);
                float span=360f/count;
                var a=A(0,.12f,.009f);
                var b=A(-span*.23f,.58f,.012f);
                var d=A(span*.26f,.58f,.022f);
                var e=A(span*.63f,.12f,.009f);
                g.Quad(e,d,b,a,color);
                g.Quad(d,A(span*.07f,.94f,.027f),A(-span*.52f,.83f,.012f),b,color);
            }
            g.Rod(p-Z*.007f,p-Z*.028f,radius*.285f,Alloy,false,12);
            g.Rod(p-Z*.025f,p-Z*.033f,radius*.16f,color,true,8);
        }

        static void Cooler(Forge g,int c)
        {
            g.Box(V(0,.011f,.008f),V(.388f,.21f,.128f),Blue);
            for(int i=-6;i<=6;i++)
                g.Box(V(i*.026f,.011f,.076f),V(.011f,.17f,.023f),Steel);
            for(int s=-1;s<=1;s+=2)
            {
                g.Box(V(s*.194f,.01f,.009f),V(.029f,.217f,.15f),c);
                g.Box(V(0,.011f+.097f*s,-.062f),V(.36f,.01f,.015f),c,true);
                Vector3 p=V(s*.092f,.011f,-.074f);
                g.Rod(p+Z*.023f,p+Z*.01f,.09f,Alloy,false,20);
                Impeller(g,p,.084f,7,c);
            }
        }

        static void ArcCoils(Forge g,int c)
        {
            for(int s=-1;s<=1;s+=2)
            {
                var p=X*(s*.117f);
                g.Rod(p-Y*.093f,p-Y*.041f,.071f,Slate,false,12);
                g.Rod(p-Y*.045f,p+Y*.096f,.041f,Copper,false,12);
                for(int i=0;i<4;i++)
                {
                    var q=p+Y*(.029f*i-.045f);
                    g.Rod(q,q+Y*.017f,.057f,c,false,12);
                }
                g.Rod(p+Y*.068f,p+Y*.084f,.045f,White,false,12);
                g.Rod(p+Y*.086f,p+Y*.113f,.073f,Alloy,false,14);
                g.Rod(p+Y*.11f,p+Y*.123f,.049f,Steel,false,12);
                g.Box(V(s*.116f,-.078f,-.065f),V(.064f,.012f,.012f),c,true);
            }
            Vector3 a=V(-.068f,.101f,0), b=V(.012f,.07f,0), d=V(-.012f,.036f,0), e=V(.065f,.095f,0);
            g.Rod(a,b,.006f,Cyan,true,6);g.Rod(b,d,.007f,White,true,6);g.Rod(d,e,.006f,Cyan,true,6);
        }

        static void RadarScope(Forge g,int c)
        {
            Vector3 p=V(-.036f,.012f,0);
            g.Box(V(0,-.067f,0),V(.31f,.042f,.08f),Iron);
            g.Rod(p+Z*.077f,p-Z*.067f,.109f,Green,false,20);
            g.Rod(p-Z*.063f,p-Z*.078f,.102f,Steel,false,20);
            g.Rod(p-Z*.077f,p-Z*.086f,.095f,Ink,false,20);
            g.Rod(p+Z*.071f,p+Z*.087f,.063f,Seal,false,14);
            var screen=p-Z*.09f;
            for(int i=1;i<=2;i++)g.Ring(screen,Z,.037f*i,.0024f,Green,true,16);
            g.Box(screen,V(.18f,.003f,.004f),Green,true);
            g.Box(screen,V(.003f,.18f,.004f),Green,true);
            g.Rod(screen-Z*.006f,screen+V(.066f,.058f,-.006f),.0035f,c,true,6);
            g.Rod(screen+V(-.036f,-.036f,0),screen+V(-.036f,-.036f,-.01f),.007f,c,true,8);
            for(int i=0;i<3;i++)
            {
                var basePoint=V(.095f+i*.031f,-.057f,0);
                g.Rod(basePoint,basePoint+Y*.051f,.015f,c,false,8);
                g.Rod(basePoint+Y*.05f,basePoint+Y*(.091f+i*.043f),.007f,Steel,false,8);
            }
        }

        static void VortexFan(Forge g,int c)
        {
            var p=V(0,.009f,-.008f);
            g.Rod(p+Z*.089f,p-Z*.065f,.117f,c,false,20);
            g.Rod(p+Z*.083f,p+Z*.096f,.077f,Iron,false,16);
            Impeller(g,p-Z*.07f,.106f,11,c);
            for(int s=-1;s<=1;s+=2)
            {
                g.Box(V(.122f*s,-.042f,0),V(.072f,.095f,.095f),Seal);
                for(int i=0;i<4;i++)
                    g.Box(V(s*(.139f+.018f*i),-.012f-i*.009f,0),V(.012f,.174f-i*.024f,.121f),
                        i==0?c:Alloy,false,Quaternion.AngleAxis(-s*9,Z));
                g.Box(V(s*.127f,-.03f,-.055f),V(.04f,.011f,.018f),c,true);
            }
        }

        static void Thermostat(Forge g,int c)
        {
            var p=V(-.051f,.009f,0);
            g.Box(V(.016f,-.023f,0),V(.289f,.145f,.108f),Iron);
            g.Rod(p+Z*.071f,p-Z*.07f,.111f,c,false,20);
            g.Rod(p-Z*.069f,p-Z*.086f,.098f,Steel,false,20);
            g.Rod(p-Z*.085f,p-Z*.089f,.089f,White,false,20);
            for(int i=-5;i<=5;i++)
            {
                Quaternion q=Quaternion.AngleAxis(i*22,Z);
                g.Box(p+q*Y*.073f-Z*.094f,V(.008f,.02f,.007f),i<=-3?Red:i>=3?Water:Ink,false,q);
            }
            var needle=Quaternion.AngleAxis(-39,Z);
            g.Box(p+needle*Y*.025f-Z*.099f,V(.01f,.086f,.008f),c,false,needle);
            g.Rod(p-Z*.098f,p-Z*.11f,.016f,Ink,false,10);
            g.Box(V(.125f,.011f,0),V(.091f,.213f,.142f),Seal);
            g.Box(V(.125f,.02f,-.073f),V(.028f,.16f,.01f),White);
            g.Box(V(.125f,-.014f,-.08f),V(.013f,.094f,.009f),c,true);
            g.Rod(V(.125f,-.055f,-.074f),V(.125f,-.055f,-.088f),.024f,c,true,12);
            for(int i=-1;i<=2;i++)
                g.Box(V(.151f,i*.03f+.017f,-.074f),V(.014f,.004f,.007f),Steel);
        }

        static void Reservoir(Forge g,int c)
        {
            var p=V(0,-.011f,-.007f);
            g.Rod(p-X*.17f,p+X*.17f,.083f,c,false,18);
            for(int s=-1;s<=1;s+=2)
            {
                var end=p+X*(s*.167f);
                g.Ball(end,V(.087f,.166f,.166f),c);
                var mount=p+X*(s*.112f);
                g.Box(mount-Y*.059f,V(.052f,.05f,.138f),Iron);
                g.Rod(mount-X*.015f,mount+X*.015f,.088f,Alloy,false,18);
            }
            g.Box(V(0,-.013f,-.093f),V(.15f,.05f,.025f),Marine);
            for(int i=-2;i<=2;i++)
                g.Box(V(.027f*i,-.013f,-.108f),V(.02f,.028f,.01f),i<2?Cyan:Ink,i<2);
            g.Rod(Y*.059f,Y*.103f,.021f,Steel,false,10);
            g.Rod(Y*.102f,Y*.122f,.048f,Red,false,12);
        }

        static string GeneratorMessage(RainTrial t)
        {
            if(t.Blackout)
            {
                // The blackout lasts until restart. Show the fault only while it is present.
                if(t.Repair==Ignition)return "OTOČ KLÍČKEM";
                return t.FaultName;
            }
            if(t.Isolated)return "ODPOJENO";
            if(!t.Sim.Fused)return "POJISTKA";
            if(!t.Sim.Wired)return "PŘÍVOD";
            return t.Down?"START":t.Sim.Charging?"DOBÍJENÍ":"V PROVOZU";
        }

        public void Draw(RainTrial t,float dt)
        {
            age+=dt;
            float step=initial?1:dt*3.1f;
            // Track the grip 1:1 while held. After the detent the spring
            // retracts the last folds, leaving both hands free for repairs.
            float pulled=t.GripTravel(Door);
            const float folded=.10452846f; // cos(84 degrees)
            door=pulled>0 ? pulled*Range(Door)/(.744f*(1-folded)):
                Mathf.MoveTowards(door,t.PanelOpen?1:0,step);
            float a=Mathf.Acos(Mathf.Lerp(1,folded,door))*Mathf.Rad2Deg;
            float pitch=.124f*Mathf.Cos(a*Mathf.Deg2Rad);
            float depth=.124f*Mathf.Sin(a*Mathf.Deg2Rad);
            for(int i=0;i<leaves.Length;i++)
            {
                leaves[i].localPosition=V(-.04f,1.796f-i*pitch,-.301f-(i%2)*depth);
                leaves[i].localRotation=Quaternion.AngleAxis(i%2==0?a:-a,X);
            }
            // The handle sits on the outer folds, not inside the folded shutter.
            latch.localPosition=V(Base(Door).x,1.796f-6*pitch,Base(Door).z-depth);
            needle.localRotation=Quaternion.AngleAxis(117-234*Mathf.Clamp01(t.Sim.Energy/t.Sim.ChargeMax),Z);
            isolation=t.GripTravel(Cut)>0?t.GripTravel(Cut):Mathf.MoveTowards(isolation,t.Isolated?1:0,step*2.7f);
            breaker.localPosition=Base(Cut)+Y*(isolation*Range(Cut));
            key.localRotation=Quaternion.AngleAxis(-90*t.Key,Z);
            Show(torch,!t.Torch);
            Show(siren,t.Blackout);
            if(t.Blackout)siren.localRotation=Quaternion.AngleAxis(age*169,Y);
            var tip=VisibleLead(t);
            for(int i=0;i<stock.Length;++i)
            {
                int id=Accessories[i];
                stock[i].SetLocalPositionAndRotation(id==Lead?tip:t.Local(id),t.PartRotation(id));
            }
            lead.Draw(LeadFeed,tip-Y*.095f,t.PanelOpen||!t.Sim.Wired,true);
            string message=GeneratorMessage(t);
            if(message!=status)
            {
                status=message;
                powerLabel.text=status;
                powerLabel.color=(Color32)(t.Blackout&&t.Repair!=Ignition?new Color32(255,111,85,255):
                    t.Down?new Color32(255,205,77,255):new Color32(105,245,190,255));
            }

            var book=t.Book;
            bool pending=book.Order>=0;
            lift=pending?Mathf.SmoothStep(0,1,t.Delivery):Mathf.MoveTowards(lift,0,step*.42f);
            platform.localPosition=-Y*(.423f*(1-lift));
            Show(crate,pending);
            lidAngle=t.GripTravel(Crate)>0?CrateAngle(t.GripTravel(Crate)):Mathf.MoveTowards(lidAngle,pending&&book.Stowed?101:0,step*101);
            lid.localRotation=Quaternion.AngleAxis(lidAngle,X);
            plug.localPosition=t.Local(Wire);
            patch.Draw(PatchFeed,t.Local(Wire)-Y*.095f,true);
            if(book.Order!=lastOrder||previousInstalled!=book.Installed)
            {
                lastOrder=book.Order;previousInstalled=book.Installed;
                manifest.text=pending?Career.Modules[book.Order]:"";
            }
            for(int i=0;i<units.Length;i++)
            {
                bool active=pending&&book.Order==i;
                var unit=units[i];
                Show(unit,active||book.Has(i));
                unit.localRotation=active?t.PartRotation(Unit):Quaternion.identity;
                if(active)
                {
                    unit.localScale=Vector3.one;
                    unit.localPosition=t.Local(Unit)+(book.Stowed||t.Moving==Unit?Vector3.zero:platform.localPosition);
                }
                else if(book.Has(i))
                {
                    unit.localPosition=Rack(i)-.05f*Z;
                    unit.localScale=Vector3.one*.605f;
                }
            }
            initial=false;
        }

        // A flexible cable is one eight-sided tube, updated only while its plug
        // changes position. Both eyes see the same surface and thickness.
        sealed class Cable : System.IDisposable
        {
            const int N=22,S=8;
            readonly Vector3[] vertices=new Vector3[(N+1)*S];
            readonly Vector3[] trail=new Vector3[N+1];
            readonly Vector3[] normals=new Vector3[(N+1)*S];
            readonly Vector2[] ring=new Vector2[S];
            readonly Mesh mesh;
            readonly MeshRenderer renderer;
            Vector3 end=Vector3.positiveInfinity;
            public Cable(Transform parent,string title,int colour)
            {
                var node=Art.Node(parent,title,Vector3.zero);
                mesh=new Mesh{name=title};
                mesh.MarkDynamic();
                int[] tri=new int[N*S*6];
                for(int k=0;k<S;k++)
                {
                    float angle=k*2*Mathf.PI/S;
                    ring[k]=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                    for(int i=0;i<N;i++)
                    {
                        int a=i*S+k,b=i*S+(k+1)%S,j=a*6;
                        tri[j]=a;tri[j+1]=b;tri[j+2]=a+S;
                        tri[j+3]=b;tri[j+4]=b+S;tri[j+5]=a+S;
                    }
                }
                mesh.vertices=vertices;mesh.triangles=tri;
                node.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                renderer=node.gameObject.AddComponent<MeshRenderer>();
                node.GetComponentInParent<Station>()?.Surfaces.AddTube(node,trail,.015f,renderer);
                renderer.sharedMaterial=Art.Lit(colour.ToString("X6"));
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows=false;
            }

            public void Draw(Vector3 from,Vector3 to,bool visible,bool cabinet=false)
            {
                renderer.enabled=visible;
                if(!visible||to==end)return;
                end=to;
                Vector3 a=from-V(0,.29f,.119f);
                Vector3 b=to-V(0,.331f,.057f);
                if(cabinet)
                {
                    // Loop out past the 34 cm sill before turning up towards
                    // the plug. The short stowed lead hangs near its cradle.
                    float span=Mathf.Max(0,to.x-from.x);
                    float reach=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.32f,span));
                    float bow=Mathf.Lerp(.22f,.60f,reach)+.21f*Mathf.Max(0,span-.91f);
                    a=from-V(0,.223f,bow);
                    b=to-V(0,.373f,.088f);
                }
                Vector3 axis=X;
                for(int i=0;i<=N;i++)
                {
                    float v=i/(float)N;
                    Vector3 p=Vector3.Lerp(from,a,v), q=Vector3.Lerp(a,b,v), r=Vector3.Lerp(b,to,v);
                    Vector3 u=Vector3.Lerp(p,q,v), w=Vector3.Lerp(q,r,v);
                    Vector3 centre=Vector3.Lerp(u,w,v);trail[i]=centre;
                    Vector3 tangent=(w-u).normalized;
                    if(tangent.sqrMagnitude<.1f)tangent=Y;
                    if(Mathf.Abs(Vector3.Dot(tangent,axis))>.985f)
                        axis=Mathf.Abs(tangent.z)<.88f?Z:X;
                    Vector3 across=Vector3.Cross(tangent,axis).normalized;
                    axis=Vector3.Cross(across,tangent);
                    for(int k=0;k<S;k++)
                    {
                        int j=i*S+k;
                        normals[j]=axis*ring[k].x+across*ring[k].y;
                        vertices[j]=centre+normals[j]*.015f;
                    }
                }
                mesh.vertices=vertices;
                mesh.normals=normals;
                mesh.RecalculateBounds();
            }
            public void Dispose()=>Object.Destroy(mesh);
        }
    }
}
