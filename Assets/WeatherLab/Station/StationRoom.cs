using UnityEngine;
using static WeatherLab.Station.Geometry;

namespace WeatherLab.Station
{
    internal sealed class StationRoom
    {
        public const int White=0xe1dfd4, Dark=0x162733, Trim=0x465d70, Wood=0xb47c50,
            Teal=0x1e716e, Orange=0xffac54, Mint=0x94ded1, Silver=0xb3c6c7, Blue=0x172b37;
        readonly Geometry g = new();
        readonly Transform root;
        readonly Material mat;
        readonly System.Random random = new(167);
        readonly Font font;
        readonly Material lettering;
        public BoxCollider SupplyDrawer { get; private set; }
        float Range(float a,float b) => Mathf.Lerp(a,b,(float)random.NextDouble());

        public StationRoom(Transform parent, Material material,Material textMaterial)
        {
            root = parent;
            mat = material;
            lettering=textMaterial;
            font = Resources.Load<Font>("Barlow-SemiBold");
        }

        public TextMesh Label(Transform parent, string text, Vector3 pos, float height, int color, Quaternion rotation=default,
                              TextAnchor anchor=TextAnchor.MiddleCenter)
        {
            var go=Group(parent,"Nápis • "+text,pos,rotation);
            var label=go.AddComponent<TextMesh>();
            label.font=font;
            label.fontSize=64;
            label.characterSize=height*10/64;
            label.anchor=anchor;
            label.alignment=TextAlignment.Center;
            label.color=C(color);
            label.text=text;
            lettering.mainTexture=font.material.mainTexture;
            go.GetComponent<MeshRenderer>().sharedMaterial=lettering;
            return label;
        }

        public void Build()
        {
            Solid("Podlaha",V(0,-.12f,-.815f),V(9.6f,.24f,8.67f));
            Solid("Strop",V(0,4.35f,-.5f),V(9.6f,.2f,9.3f));
            Solid("Okno",V(0,2.1f,3.54f),V(9.6f,4.2f,.13f));
            Solid("Zadní stěna",V(0,2.1f,-5.05f),V(9.6f,4.2f,.16f));
            g.Box(0,-.12f,-.815f,9.6f,.24f,8.67f,0x778389,Tile);
            g.Box(0,4.29f,-.5f,9.6f,.16f,8.35f,White);
            // Full-height glazing with flush floor and ceiling channels.
            g.Box(0,.016f,3.49f,9.6f,.032f,.05f,Trim,Metal);
            g.Box(0,4.19f,3.49f,9.6f,.046f,.07f,Trim,Metal);
            for(int i=0;i<8;i++)
            {
                float z=-4+i;
                g.Box(0,4.18f,z,9.4f,.08f,.055f,Silver);
                g.Box(0,4.13f,z,9.4f,.04f,.035f,Dark,Metal);
            }
            for(int side=-1;side<=1;side+=2)
            {
                Solid("Boční stěna",V(side*4.78f,2,-.5f),V(.2f,4.55f,8.4f));
                g.Box(side*4.78f,2,-.45f,.2f,4.5f,8.25f,Trim);
                for(int i=0;i<8;i++)
                {
                    float z=-4+i;
                    g.Box(side*4.65f,2.18f,z,.09f,4.06f,.985f,White);
                    g.Box(side*4.56f,.2f,z,.16f,.31f,1,Silver);
                    g.Box(side*4.55f,3.7f,z,.18f,.15f,1,Wood,Oak);
                }
                g.Box(side*2.9f,4.09f,-.4f,.28f,.13f,7.88f,Trim);
                g.Box(side*2.9f,4.015f,-.4f,.17f,.04f,7.69f,0xbcf6ff,Emissive);
                g.Box(side*4.51f,1.12f,-.45f,.24f,.08f,8,Wood,Oak);
                Solid("Servisní skříňky",V(side*4.15f,.52f,-.72f),V(.94f,1.04f,5.9f));
                g.Box(side*4.14f,.5f,-.72f,.87f,.95f,5.79f,Trim);
                g.Box(side*4.13f,1,-.72f,.97f,.11f,5.89f,Wood,Oak);
                for(int i=0;i<7;i++)
                {
                    float z=-3.18f+i*.82f;
                    for(int j=0;j<3;j++)
                    {
                        float y=.235f+j*.278f;
                        g.Box(side*3.69f,y,z,.062f,.264f,.80f,Wood,Oak);
                        g.Box(side*3.651f,y-.02f,z,.018f,.205f,.765f,White);
                        g.Box(side*3.65f,y+.10f,z,.018f,.044f,.762f,Dark,Metal);
                        g.Box(side*3.625f,y+.104f,z,.058f,.014f,.38f,0xba8e55,Metal);
                    }
                }
                Plant(side*4.1f,1.055f,1.69f,.56f);
                Plant(side*4.12f,1.055f,-2.81f,.46f);
                Plant(side*4.12f,0,2.54f,1.17f);
                Solid("Zeleň",V(side*4.12f,.4f,2.54f),V(.7f,.8f,.7f));
                WallInstruments(side);
            }
            Solid("Květináč",V(-2.77f,.35f,-3.41f),V(.68f,.7f,.68f));
            BuildAirlock();
            for(int i=0;i<2;i++)
            {
                float z=i==0?-1.5f:2.5f;
                g.Box(0,4.145f,z,1.83f,.08f,.52f,Trim);
                for(int k=0;k<28;k++) g.Box(-.86f+.064f*k,4.096f,z,.034f,.028f,.46f,Silver,Metal);
            }

            g.Box(0,3.55f,-4.63f,9.65f,1.4f,.32f,Trim);
            for(int i=-4;i<=4;i++) if(Mathf.Abs(i)>1)g.Box(i,2.1f,-4.42f,.986f,4.2f,.09f,White);
            for(int side=-1;side<=1;side+=2)
            {
                g.Box(side*1.22f,1.42f,-4.29f,.22f,2.85f,.28f,Trim);
            }
            g.Box(0,2.91f,-4.26f,2.67f,.23f,.27f,Dark);
            Label(root,"VÝZKUMNÁ STANICE     /     07",V(0,2.92f,-4.11f),.11f,White,Q(0,180,0));
            for(int i=0;i<13;i++) g.Box(-3.78f+i*.174f,2.04f,-4.28f,.108f,4.06f,.18f,Wood,Oak);
            Plant(-2.77f,0,-3.41f,1.05f);
            Board();
            FinishInterior();
            g.Finish(root,mat,"Architektura a vybavení");
        }

        void FinishInterior()
        {
            // Recessed overhead diffusers and inspection fasteners.
            foreach(int side in new[]{-1,1})
            {
                for(int k=0;k<8;k++)
                {
                    float z=-3.85f+.98f*k;
                    g.Box(side*2.9f,3.987f,z,.204f,.027f,.935f,0xfff6d7,Emissive);
                    g.Box(side*2.9f,3.985f,z-.479f,.268f,.038f,.039f,Dark,Metal);
                }
                for(int i=0;i<3;i++)
                {
                    float z=-3.52f+i*1.43f;
                    for(int j=0;j<12;j++)
                    {
                        float y=1.27f+j*.202f;
                        for(int k=0;k<12;k++)
                            g.Box(side*3.743f,y,z-.402f+k*.04f,.018f,.062f,.009f,Trim,Metal);
                        g.Box(side*3.738f,y,z+.158f,.018f,.032f,.083f,Silver,Metal);
                        g.Box(side*3.738f,y,z+.258f,.018f,.012f,.02f,0x9fe5bc,Emissive);
                    }
                }
            }
        }

        readonly Transform[] doors=new Transform[2];
        TextMesh status;
        float opening;
        void BuildAirlock()
        {
            g.Box(0,1.46f,-5.09f,9.62f,3.04f,.16f,Dark,Metal);
            g.Box(0,-.06f,-4.72f,9.62f,.12f,1,Trim,Tile);
            for(int i=0;i<2;i++)
            {
                int side=i*2-1;
                doors[i]=Group(root,"Posuvné křídlo",V(.55f*side,1.41f,-4.38f)).transform;
                var d=new Geometry();
                d.Box(0,0,0,1.098f,2.81f,.1f,Trim,Metal);
                d.Box(0,0,.06f,.92f,2.48f,.05f,Dark,Metal);
                d.Box(-side*.47f,0,.092f,.017f,2.5f,.014f,Mint,Emissive);
                d.Box(0,.52f,.095f,.82f,.41f,.023f,0x416682,Metal);
                for(int j=0;j<8;j++)d.Box(0,-.93f+j*.056f,.092f,.76f,.021f,.02f,Trim);
                d.Finish(doors[i],mat,"Pohon");
                doors[i].gameObject.AddComponent<BoxCollider>().size=V(1.095f,2.81f,.17f);
                g.Box(side*2.9f,1.5f,-4.62f,3.56f,3,.16f,Trim);
                for(int j=0;j<5;j++)g.Box(0,1.38f+j*.22f,-4.995f,1.95f,.016f,.025f,0x3385d7,Emissive);
            }
            Label(root,"07",V(0,1.09f,-4.969f),.34f,Mint,Q(0,180,0));
        }
        public void Animate(Vector3 position,StationWeather weather)
        {
            bool near=root.InverseTransformPoint(position).z< -3.58f && Mathf.Abs(position.x)<1.76f;
            opening=Mathf.MoveTowards(opening,near?1:0,Time.deltaTime*1.28f);
            for(int i=0;i<2;i++)
                doors[i].localPosition=V((i*2-1)*(.55f+Mathf.SmoothStep(0,1.13f,opening)),1.41f,-4.38f);
            if(Time.frameCount%15==0)
            {
                lettering.mainTexture=font.material.mainTexture;
                status.text=$"METEO    /    07\n{weather.Temperature:0.0} °C      {weather.Wind*25:0.0} m/s\n{weather.Visibility:0} m";
                status.color=C(weather.Storm?Orange:Mint);
            }
        }
        void Board()
        {
            g.Box(2.84f,1.93f,-4.27f,2.46f,1.52f,.095f,Trim,Metal);
            g.Box(2.84f,1.93f,-4.208f,2.36f,1.42f,.052f,Dark);
            status=Label(root,"METEO    /    07",V(2.84f,1.95f,-4.17f),.21f,Mint,Q(0,180,0));
            for(int side=-1;side<=1;side+=2)
            {
                for(int k=0;k<3;k++)
                {
                    float z=-3.52f+k*1.43f;
                    g.Box(side*4.18f,2.42f,z,.71f,2.62f,1.3f,Dark,Metal);
                    for(int i=0;i<12;i++)
                    {
                        float y=1.27f+i*.202f;
                        g.Box(side*3.812f,y,z,.09f,.181f,1.22f,Trim,Metal);
                        g.Box(side*3.76f,y,z,.025f,.105f,.94f,Dark,Metal);
                        g.Box(side*3.74f,y,z+.375f,.018f,.024f,.09f,(i+k)%7==0?Orange:Mint,Emissive);
                    }
                    g.Rod(V(side*3.88f,3.7f,z),V(side*3.49f,4.03f,z),.065f,Trim,Metal);
                    g.Rod(V(side*3.49f,4.03f,z),V(side*3.01f,4.08f,z),.068f,Trim,Metal);
                    for(int j=0;j<3;j++)g.Rod(V(side*3.75f,1.1f,z-.55f+j*.041f),V(side*3.75f,3.6f,z-.55f+j*.041f),.014f,j==0?Teal:Dark);
                }
            }
        }

        void WallInstruments(int side)
        {
            var unit=Group(root,"Senzorová jednotka",V(4.53f*side,2.37f,1.63f),Q(0,side*90,0)).transform;
            var rack=new Geometry();
            rack.Box(0,0,0,1.51f,1.12f,.16f,Trim,Metal);
            rack.Box(0,0,-.083f,1.47f,1.07f,.05f,White);
            rack.Box(0,.375f,-.12f,1.37f,.19f,.032f,Teal);
            Label(unit,side>0?"STANICE   /   07":"METEO   /   07",V(0,.378f,-.14f),.085f,White);
            rack.Box(-.26f,-.088f,-.129f,.798f,.59f,.034f,Dark);
            for(int i=0;i<15;i++)
            {
                float x=-.6f+i*.049f;
                rack.Box(x,-.084f,-.149f,.0018f,.469f,.003f,Trim);
                float Sample(int k) => -.12f+.07f*Mathf.Sin(k*.66f)+side*.044f*Mathf.Cos(k*1.65f);
                if(i!=0) rack.Rod(V(x-.049f,Sample(i-1),-.16f),V(x,Sample(i),-.16f),.008f,Mint,Emissive,5);
            }
            for(int j=0;j<7;j++) rack.Box(-.26f,-.294f+.072f*j,-.148f,.69f,.0016f,.004f,Trim);
            Label(unit,"A    /    24 h",V(-.465f,.121f,-.163f),.057f,White);
            for(int j=0;j<3;j++)
            {
                float y=.105f-.197f*j;
                rack.Box(.405f,y,-.132f,.438f,.176f,.077f,Silver,Metal);
                rack.Box(.4f,y,-.179f,.217f,.044f,.018f,Dark);
                rack.Disc(.556f,y,-.181f,.017f,.018f,j==2?Orange:Mint,Emissive);
            }
            for(int j=0;j<16;j++) rack.Box(-.61f+.08f*j,-.458f,-.115f,.047f,.036f,.024f,Trim);
            rack.Finish(unit,mat,"Měřicí přístroje");
            for(int j=0;j<2;j++)
            {
                float z=.54f+j*.52f;
                g.Box(side*4.18f,1.211f,z,.59f,.306f,.43f,Trim,Metal);
                g.Box(side*3.875f,1.211f,z,.034f,.283f,.399f,White);
                for(int k=0;k<3;k++)
                    g.Box(side*3.851f,1.156f+.048f*k,z,.021f,.02f,.27f,k==0?Teal:Dark);
                g.Box(side*4.18f,1.38f,z,.58f,.028f,.428f,Dark);
            }
        }

        public void BuildDesk()
        {
            ServicePods();
            g.Finish(root,mat,"Moduly na vzorky");
        }

        void BuildSupplyDrawer()
        {
            var drawer=Group(root,"Zásuvka s vodou",V(1.94f,.592f,.805f)).transform;
            var tray=new Geometry();
            tray.Box(0,0,0,.84f,.194f,.055f,White);
            tray.Box(0,.046f,-.036f,.276f,.023f,.035f,Teal,Metal);
            tray.Box(0,-.085f,.32f,.804f,.018f,.61f,Dark);
            foreach(int side in new[]{-1,1})
                tray.Box(.39f*side,-.027f,.32f,.017f,.13f,.61f,Silver,Metal);
            tray.Box(0,-.027f,-.03f,.42f,.085f,.006f,Dark,Metal);
            tray.Finish(drawer,mat,"Výdej vzorku");
            Label(drawer,"VODA   /   E",V(0,-.027f,-.038f),.054f,Mint);
            SupplyDrawer=drawer.gameObject.AddComponent<BoxCollider>();
            SupplyDrawer.size=V(.84f,.194f,.075f);
            SupplyDrawer.isTrigger=true;
        }

        void ServicePods()
        {
            foreach(int side in new[]{-1,1})
            {
                float x=side*1.94f;
                Solid("Výdejní skříň",V(x,.4f,1.46f),V(.92f,.8f,1.34f));
                Solid("Deska na vzorky",V(x,.84f,1.46f),V(1.09f,.12f,1.57f));
                g.Box(x,.42f,1.46f,.92f,.76f,1.34f,Dark,Metal);
                g.Box(x,.84f,1.46f,1.09f,.12f,1.57f,0xb8895f,Oak);
                g.Box(x,.858f,.671f,1.088f,.011f,.013f,0xd7b18b,Oak);
                g.Box(x,.788f,1.46f,1.097f,.026f,1.58f,Dark,Metal);
                g.Box(x,.804f,.666f,.99f,.013f,.02f,Mint,Emissive);
                g.Box(x,.095f,.775f,.79f,.028f,.02f,0x378de4,Emissive);
                for(int j=0;j<3;j++)
                {
                    if(side==1 && j==2){BuildSupplyDrawer();continue;}
                    float y=.18f+j*.206f;
                    g.Box(x,y,.794f,.84f,.194f,.055f,Wood,Oak);
                    g.Box(x,y,.765f,.81f,.17f,.008f,White);
                    g.Box(x,y+.045f,.756f,.32f,.048f,.014f,Trim,Metal);
                    foreach(float end in new[]{-.123f,.123f})
                        g.Box(x+end,y+.045f,.742f,.015f,.02f,.03f,0xa98654,Metal);
                    g.Box(x,y+.046f,.726f,.276f,.019f,.019f,0xcba774,Metal);
                    g.Box(x,.234f+j*.206f,.717f,.269f,.007f,.007f,Silver,Metal);
                    g.Box(x-.31f,.217f+j*.206f,.761f,.153f,.061f,.009f,Dark,Metal);
                    Label(root,(side<0?"A":"B")+"  0"+(3-j),V(x-.31f,.216f+j*.206f,.754f),.038f,White);
                    foreach(int edge in new[]{-1,1}) g.Disc(x+edge*.391f,.18f+j*.206f,.765f,.01f,.009f,Dark,Metal,8);
                }
                for(int k=0;k<8;k++) g.Box(x-.32f+k*.092f,.135f,.757f,.057f,.018f,.009f,Dark);
            }
            Plant(-1.9f,.9f,1.78f,.36f);
            Plant(2.21f,.9f,1.92f,.365f);
            InspectionLamp();
        }

        void InspectionLamp()
        {
            var foot=V(-2.31f,.93f,1.92f);
            var joint=V(-2.42f,1.54f,1.88f);
            var top=V(-2.12f,1.97f,1.73f);
            g.Rod(foot-Vector3.up*.03f,foot+Vector3.up*.02f,.126f,Trim,Metal,24);
            foreach(float dx in new[]{-.019f,.019f})
            {
                var shift=V(dx,0,0);
                g.Rod(foot+shift,joint+shift,.012f,Dark,Metal);
                g.Rod(joint+shift,top+shift,.012f,Dark,Metal);
            }
            foreach(var p in new[]{joint,top})
            {
                g.Disc(p.x,p.y,p.z,.045f,.084f,Dark,Metal);
                g.Disc(p.x,p.y,p.z-.044f,.021f,.01f,0xc69d66,Metal);
            }
            var lip=V(-2.12f,1.795f,1.67f);
            g.Taper(top,lip,.059f,.162f,0x306268,Metal,32);
            g.Rod(lip,lip-V(0,.014f,.004f),.164f,0xe2ba77,Metal,32);
            g.Rod(lip-V(0,.015f,.005f),lip-V(0,.022f,.007f),.151f,0xffefbf,Emissive,32);
        }

        void Plant(float x,float y,float z,float scale)
        {
            Vector3 p=V(x,y,z);
            Vector3 P(float dx,float dy,float dz) => p+V(dx,dy,dz)*scale;
            g.Taper(p,P(0,.56f,0),.245f*scale,.35f*scale,White,Paint,24);
            g.Rod(P(0,.51f,0),P(0,.56f,0),.36f*scale,Teal,Paint,24);
            g.Rod(P(0,.549f,0),P(0,.57f,0),.32f*scale,0x473a2c,Paint,18);
            int[] greens={0x1e674e,0x389363,0x65a55b,0x226c46,0x78b65e};
            for(int j=0;j<29;j++)
            {
                float angle=j*2.4f;
                var dir=V(Mathf.Sin(angle),0,Mathf.Cos(angle));
                float reach=Range(.24f,.87f);
                var a=P(0,.52f,0);
                var b=P(0,Range(.96f,1.48f),0)+dir*.28f*scale;
                var tip=P(0,Range(1.25f,2.35f)-reach*.61f,0)+dir*reach*scale;
                var mid=(b+tip)*.5f+Vector3.up*.176f*scale;
                var width=Vector3.Cross(Vector3.up,dir)*Range(.064f,.14f)*scale;
                g.Rod(a,b,.012f*scale,0x3e734f,Leaf,5);
                var ridge=mid+Vector3.up*.04f*scale;
                g.Face(b,mid-width,tip,ridge,greens[j%5],Leaf);
                g.Face(b,ridge,tip,mid+width,greens[(j+1)%5],Leaf);
            }
        }

        void Solid(string name,Vector3 position,Vector3 size)
        {
            var box=Group(root,name,position).AddComponent<BoxCollider>();
            box.size=size;
        }
    }
}
