using UnityEngine;

namespace Tempest
{
    public sealed partial class CityView
    {
        static readonly float[] Addresses = { 2.26f,3.98f,5.64f,7.16f,9.92f,11.56f,13.17f };
        static readonly float[] Blocks = { 3.09f,8.96f,11.62f,14.53f,17.42f,20.71f };

        void Pavement()
        {
            for(int s=-1;s<=1;s+=2)
            {
                for(int j=0;j<37;j++)
                {
                    float z=1.86f+.49f*j;
                    if(z>4.31f && z<5.64f) continue;
                    if(city==2 && (Mathf.Abs(z-10.29f)<.54f || Mathf.Abs(z-13.07f)<.54f ||
                        Mathf.Abs(z-15.98f)<.54f || Mathf.Abs(z-19.07f)<.54f)) continue;
                    Box(j%3==0?0xc2b7a3:0xdbd1be,V(.638f*s,.375f,z),.082f,.035f,.478f);
                    Patch(j%4==0?0xb5ab9d:0xcac1b2,V(.81f*s,.365f,z),.263f,.469f);
                    if(j%6==0)
                    {
                        Patch(InkBlue,V(.54f*s,.368f,z),.095f,.169f);
                        for(int k=-2;k<=2;k++)
                            Patch(Steel,V(.54f*s,.37f,z+k*.031f),.089f,.012f);
                    }
                }
                for(int j=0;j<3;j++)
                {
                    var bench=V(1.09f*s,Ground,9.73f+j*3.13f);
                    Patch(0x9c9081,bench+V(.058f,.003f,.035f),.275f,.732f);
                    for(int i=-1;i<=1;i+=2)
                    {
                        Box(InkBlue,bench+V(0,.067f,i*.249f),.183f,.135f,.029f);
                        Box(InkBlue,bench+V(s*.085f,.203f,i*.249f),.025f,.167f,.025f);
                    }
                    for(int i=-1;i<=1;i++)
                        Box(0x995f3e,bench+V(.065f*i,.137f,0),.059f,.025f,.634f);
                    Box(Timber,bench+V(.069f*s,.245f,0),.024f,.085f,.634f);
                }
            }
        }

        // A projected base and contact strip ground the buildings without real-time
        // shadows. Both sit below the road surface and never reach into the canal.
        void Foundation(Vector3 p,float w,float d,float height)
        {
            Cast(p,w+.049f,d+.049f,height+.04f);
            if(p.z<14) Spill(p-Z*(.5f*d),.87f,.49f);
            Patch(city==2?0x536877:0x867869,p+Y*.0007f,w+.048f,d+.048f);
        }

        void Street(int side, int row)
        {
            // Stagger the valley into hillside terraces. The metropolitan district
            // instead uses straight cross streets between the glass towers.
            float rise = city == 1 || city==4 ? Mathf.Max(0,row-2)*(city==4?.52f:.35f) : 0f;
            if (rise > 0)
            {
                Vector3 center = V(side*7.68f,Ground,Blocks[row]);
                Box(0x697f82,center+Y*(rise*.5f-.03f),12.54f,rise-.06f,2.52f);
                Box(0x7aa58b,center+Y*(rise-.03f),12.59f,.06f,2.56f);
                Box(0xdce9ee,center+V(0,rise-.016f,-1.27f),12.61f,.061f,.09f);
            }
            if (city == 2 && row>1)
            {
                float crossing = (Blocks[row]+Blocks[row-1])*.5f;
                Patch(0x344c65,V(side*7.285f,Ground+.004f,crossing),13.38f,.756f);
                for (int j=0;j<20;j++)
                    Patch(Chalk,V(side*(1.15f+.647f*j),Ground+.007f,crossing),.275f,.019f);
            }
            for (int col=0; col<Addresses.Length; col++)
            {
                float x = side*Addresses[col], z = Blocks[row];
                if(city==0 && col==0 && (row==1 || row==2))continue;
                if(city==0 && row==1 && (col==2 || col==4 || col==5))continue;
                if (col == 0 && row == 0) continue;  // Lake and cropland.
                if (col == 1 && row == 1) continue;  // Wind farm.
                if (col == 0 && ((row == 1 && side == -1) || (row == 2 && side == 1))) continue;
                if (city==3 && row>0 && (col==2 || col==3)) continue;
                if ((city==4 && row>=2 && (col+row)%3==0) ||
                    col > 1 && row > 0 && (col+row+side*2)%7 == 0)
                {
                    for (int j=0; j<5; j++) Tree(x+Range(-.55f,.55f),z+Range(-.62f,.62f), Range(.74f,1.58f),rise);
                    continue;
                }
                var p = V(x,Ground+rise,z+Range(-.1f,.1f));
                float w = Range(1.13f,1.39f), d = Range(1.06f,1.37f);
                bool detailed = row < 3 && col < 4;
                int floors = row == 0 ? 2 : row <= 2 ? random.Next(2,5) : random.Next(3,7);
                if (col == 0 && row == 1) floors = 2;
                if (col==1 && row==0 && side==-1) fireSeat=p+V(.27f,city==2?.98f:city==3?.82f:city==4?1.16f:1.04f,-.21f);
                if (city==3) Villa(p,w,d,Mathf.Min(4,floors),side,detailed);
                else if (city == 2)
                {
                    float h = floors*.48f;
                    if (row>=2) h *= Range(1.04f,1.9f);
                    Tower(p,w,d,h,side,detailed);
                }
                else
                {
                    House(p,w,d,city==4?Mathf.Min(3,floors):floors,side,detailed);
                }
                if (row > 0 && (row+col)%2==0) Tree(x+.41f,z-(city==2 ? .885f : 1.02f),Range(.5f,1.03f),rise);
            }
        }

        void Terrace(int side)
        {
            for (int k=0;k<2;k++)
            {
                Vector3 p = V(side*(1.85f+.85f*k),Ground,10.36f);
                int color = k==0 ? (side<0 ? Teal : Signal) : Brass;
                Box(Timber,p+Y*.23f,.025f,.46f,.025f);
                Spire(Chalk,p+Y*.16f,.14f,.14f,.025f);
                for (int j=0;j<8;j++)
                {
                    Vector3 a = p+Y*.438f+Ring(j*Mathf.PI/4)*.33f;
                    Vector3 b = p+Y*.438f+Ring((j+1)*Mathf.PI/4)*.33f;
                    int c = j%2==0 ? color : Chalk;
                    Triangle(c,a,b,p+Y*.585f);
                    Triangle(c,b,a,p+Y*.585f);
                    Quad(c,a-Y*.036f,b-Y*.036f,b,a);
                }
                for (int j=-1;j<=1;j+=2)
                {
                    Vector3 chair = p+Z*(.218f*j);
                    Box(color,chair+Y*.074f,.125f,.14f,.128f);
                    Box(color,chair+Y*.178f+Z*(.059f*j),.125f,.107f,.021f);
                }
            }
        }

        void House(Vector3 p,float w,float d,int floors,int side,bool detail)
        {
            bool chalet = city == 1 || city==4;
            float storey = chalet ? .375f : .413f, h = floors*storey;
            int wall = city==4 ? (random.Next(2)==0?0xa35a3d:0xc98d5c) : Pick(chalet ? TimberWalls : PortWalls);
            int roof = city==4 ? 0x284f53 : chalet ? 0x915245 : Pick(Roofs);
            int accent = chalet ? Timber : (random.Next(2)==0 ? Teal : Signal);
            Vector3 eave = p+Y*h;
            Foundation(p,w,d,h);
            Box(wall,p+Y*(h*.5f),w,h,d);
            Box(chalet ? Timber : 0xbc8a62,p+Y*.043f,w+.027f,.086f,d+.027f);
            Box(chalet ? Timber : Chalk,eave-Y*.029f,w+.068f,.061f,d+.072f);
            Box(chalet ? 0x634535 : 0xb79170,eave-Y*.074f,w+.012f,.038f,d+.013f);
            if (chalet || detail)
                for (int i=1;i<floors;i++)
                    Box(chalet ? Timber : Chalk,p+Y*(i*storey),w+.036f,.026f,d+.036f);

            float lift = city==4 ? .62f : chalet ? .45f : Range(.21f,.4f);
            float slope = d*.5f+.09f;
            Vector3 apex = eave+Y*(lift+.03f);
            for (int j=-1;j<=1;j+=2)
            {
                Vector3 center = eave+X*(w*.5f*j);
                Triangle(wall,center-Z*(j*d*.5f),center+Y*(lift+.03f),center+Z*(j*d*.5f));
                Vector3 tangent = Z*(slope*j)-Y*lift;
                // The normal of the warm roof slopes always faces up.
                Vector3 half = X*(w*.5f+.077f)*j;
                Vector3 n=Vector3.Cross(tangent,half).normalized;
                Block(roof,apex+tangent*.5f,half,n*.032f,tangent*.5f);

                if(j<0 && (detail || p.z<15))
                {

                    if(detail)
                    {

                        Box(Slate,apex+tangent-Y*.016f,w+.166f,.041f,.047f);
                        Box(Slate,p+V(side*(w*.5f-.024f),h*.5f,-d*.5f-.04f),.029f,h,.035f);
                    }
                }
            }
            if(detail && floors>1)
            {
                Vector3 attic=apex+V(.201f,-lift*.38f,-slope*.52f);
                Box(chalet ? Timber : Chalk,attic,.256f,.227f,.217f);
                Box(BlueGlass,attic-Z*.111f,.174f,.135f,.015f);
                Box(Chalk,attic-Z*.121f,.013f,.142f,.011f);
                Box(Slate,attic+Y*.121f,.304f,.033f,.267f);
            }
            Box(chalet ? 0x613633 : 0xad3f2a,apex,w+.172f,.075f,.072f);
            if (random.Next(3)!=0)
            {
                Vector3 chimney = eave+V(-.32f, lift+.012f,.19f);
                Box(chalet ? Timber : 0xbe5740, chimney-Y*.10f,.13f,.417f,.148f);
                Box(Chalk,chimney+Y*.12f,.173f,.065f,.18f);
            }
            if(detail) Arcade(p,w,d,side,floors,storey,accent);
            Facade(p-Z*(d*.5f),-Z,w,floors,storey,accent,detail);
            Facade(p-X*(side*w*.5f),-X*side,d,floors,storey,accent,false);
            if (detail) Facade(p+Z*(d*.5f),Z,w,floors,storey,accent,false);
            if (detail && chalet)
            {
                Vector3 deck = p+V(0,storey,-d*.5f-.121f);
                Box(Timber,deck,w+.07f,.049f,.285f);
                Box(Timber,deck+V(0,.14f,-.13f),w+.07f,.031f,.033f);
                for (int k=0;k<=10;k++)
                    Box(Timber,deck+V((k*.1f-.5f)*w,.076f,-.13f),.024f,.14f,.023f);
            }
        }

        void Facade(Vector3 origin, Vector3 normal, float width, int floors, float storey, int accent, bool detail)
        {
            Vector3 across = Vector3.Cross(normal,Y);
            for (int i=0;i<floors;i++)
            {
                for (int k=-1;k<=1;k++)
                {
                    Vector3 mid = origin+Y*((i+.49f)*storey)+across*(k*width*.307f);
                    bool door = i==0 && k==0;
                    if (door) mid -= Y*.032f;
                    Vector3 u = across*(door ? .115f : .082f);
                    Vector3 v = Y*(door ? .159f : .102f);
                    int glass = door ? accent : random.Next(4)==0 ? ((i+k)%2==0?RoomLight:WindowGold) : (k+i)%2==0?Window:BlueGlass;
                    bool framed=detail || origin.z<14 || Mathf.Abs(origin.x)<3;
                    if(framed)
                    {
                        Rect(0x695a52,mid+normal*.002f-Y*.016f,v+Y*.032f,u+across*.029f);
                        Rect(Chalk,mid+normal*.005f,v+Y*.022f,u+across*.023f);
                    }
                    Rect(glass,mid+normal*.011f,v,u);
                    if(framed && !detail && !door)
                    {
                        Rect(glass==RoomLight || glass==WindowGold ? glass:SkyGlass,mid+normal*.014f+v*.49f,v*.35f,u*.9f);
                        Rect(Chalk,mid+normal*.016f,v,across*.008f);
                    }
                    if (detail)
                    {
                        if (door)
                        {
                            Rect(Window,mid+normal*.016f+Y*.044f,Y*.069f,u*.7f);
                            Rect(Brass,mid+normal*.018f+u*.69f-Y*.022f,Y*.009f,across*.01f);
                        }
                        else
                        {
                            Rect(glass==RoomLight || glass==WindowGold ? glass:SkyGlass,mid+normal*.015f+v*.49f,v*.33f,u*.83f);
                            Rect(Chalk,mid+normal*.017f,v,across*.007f);
                            Rect(Chalk,mid+normal*.017f,v*.067f,u);
                            Box(0xd9caa4,mid+v+Y*.024f+normal*.024f,.219f,.021f,.049f);
                            Rect(Iron,mid+normal*.016f+Y*.09f,Y*.012f,u);
                            Box(Chalk,mid-v-Y*.017f+normal*.025f,.237f,.026f,.069f);
                            if(i==1 && k==0 && city!=1 && city!=4)
                            {
                                Vector3 pot=mid-v+normal*.06f;
                                Box(Timber,pot,.235f,.052f,.082f);
                                Box(Leaf,pot+Y*.039f,.222f,.043f,.081f);
                                for(int j=-2;j<=2;j++)
                                    Box(j%2==0?Signal:Chalk,pot+V(j*.043f,.067f,-.017f),.034f,.037f,.043f);
                            }
                            if (i>0 && city!=1 && city!=4)
                            {
                                Rect(accent,mid+normal*.009f+u*1.65f,v,across*.031f);
                                Rect(accent,mid+normal*.009f-u*1.65f,v,across*.031f);
                            }
                        }
                    }
                }
            }
            if (!detail || city == 1) return;
            Vector3 arm = Y*(-.08f)+normal*.186f;
            for (int i=0; i<9; ++i)
            {
                int c = i%2==0 ? accent : Chalk;
                Vector3 a = origin + Y*(storey-.03f)+across*((i-4.5f)*width/10);
                Vector3 b = a + across*(width/10);
                Quad(c,a,b,b+arm,a+arm);
                Quad(c,a+arm,b+arm,b+arm-Y*.049f,a+arm-Y*.049f);
            }
        }

        void Tower(Vector3 p,float w,float d,float h,int side,bool detail)
        {
            int glass = Pick(Glass);
            int frame = random.Next(3)==0 ? InkBlue : 0xe7ede9;
            int sign = Pick(Fiesta);
            Foundation(p,w,d,h);
            Box(glass,p+Y*(h*.5f),w,h,d);
            int bands = Mathf.Clamp(Mathf.RoundToInt(h/.26f),3,18);
            for (int i=0; i<bands; ++i)
            {
                float level = h*i/bands;
                Box(i==1 ? sign : frame,p+Y*(level+.044f),w+.052f,i==1 ? .097f : .055f,d+.052f);
                if (detail || p.z<15)
                {
                    for (int j=-2;j<=2;j++)
                    {
                        int zone=Mathf.Abs(Mathf.FloorToInt(p.x*71)+i*13+j*3);
                        if(zone%4!=0 && zone%7!=0) continue;
                        int window=zone%4==0 ? RoomLight : SkyGlass;
                        Rect(window,p+V(.16f*w*j,level+.15f,-d*.5f-.008f),Y*.052f,X*(w*.056f));
                        if(detail)
                            Rect(window,p+V(-side*(w*.5f+.009f),level+.15f,.16f*d*j),Z*(side*d*.056f),Y*.053f);
                    }
                }
            }
            if (detail)
            {
                for (int k=-3;k<=3;k++)
                {
                    Box(frame,p+V(w*k*.16f,h*.49f,-d*.5f-.018f),.027f,h*.98f,.026f);
                    Box(frame,p+V(-side*(w*.5f+.018f),h*.49f,d*k*.16f),.026f,h*.98f,.027f);
                }
                Vector3 entrance=p-Z*(d*.5f);
                Box(InkBlue,entrance+V(0,.176f,-.044f),.482f,.328f,.072f);
                Box(SkyGlass,entrance+V(0,.164f,-.086f),.405f,.285f,.028f);
                Box(frame,entrance+V(0,.164f,-.108f),.017f,.298f,.022f);
                Box(frame,entrance+V(0,.345f,-.141f),.606f,.038f,.285f);
                Box(RoomLight,entrance+V(0,.319f,-.211f),.482f,.016f,.038f);
            }
            Vector3 roof = p+Y*h;
            Box(frame,roof,w+.1f,.103f,d+.1f);
            Box(InkBlue,roof+Y*.107f,w*.69f,.154f,d*.68f);
            if (h>2.2f)
            {
                Box(glass,roof+Y*.301f,w*.57f,.37f,d*.56f);
                Box(frame,roof+Y*.505f,w*.61f,.07f,d*.59f);
                Box(InkBlue,roof+Y*.78f,.026f,.52f,.026f);
                Box(Berry,roof+Y*1.04f,.052f,.047f,.052f);
                for(int s=-1;s<=1;s+=2)
                    Box(Steel,roof+V(s*.221f,.57f,0),.166f,.104f,.361f);
            }
            else Box(sign,roof+Y*.185f,w*.77f,.045f,d*.74f);
            Box(sign,p+V(-side*(w*.5f+.026f),h*.5f,d*.36f),.056f,h,.083f);
        }
    }
}
