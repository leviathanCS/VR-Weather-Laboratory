using UnityEngine;

namespace Tempest
{
    public sealed partial class CityView
    {
        void Landmarks()
        {
            Plaza();
            jets=Finish("Square fountain water");
            if (city==3) Solis();
            else if (city==4) Borov();
            else if (city == 2) Skyline();
            else
            {
                ClockTower(V(2.18f,Ground,11.44f));
                if (city == 0) Beacon();
                else Alpine();
            }
        }

        // A small fountain on the centre line gives the second lookout a focal point.
        void Plaza()
        {
            Vector3 p = V(0,Ground+.01f,14.82f);
            int rim = city == 1 ? Slate : city == 2 ? InkBlue : Chalk;
            int tile = city == 2 ? 0x37a7d6 : 0x2cc8be;
            Spire(rim,p,.925f,.82f,.066f,16);
            Spire(Teal,p+Y*.066f,.758f,.786f,.116f,16);
            Spire(rim,p+Y*.182f,.821f,.819f,.043f,16);
            
            Spire(rim,p+Y*.236f,.226f,.101f,.489f,12);
            Spire(Brass,p+Y*.725f,.165f,.34f,.145f,12);
            fountain=Finish("Square fountain");
            Spire(tile,p+Y*.225f,.71f,.71f,.009f,16);
            Spire(tile,p+Y*.87f,.316f,.31f,.012f,12);
            for (int i=0;i<8;i++)
            {
                Vector3 dir = Ring((i+.5f)*Mathf.PI/4f);
                Vector3 last = p+Y*.882f+dir*.30f;
                for (int k=1;k<=5;k++)
                {
                    float t = .2f*k;
                    Vector3 next = p+Y*(.882f+.283f*t-.93f*t*t)+dir*(.3f+.332f*t);
                    Rod(i%2==0 ? 0x92e4e6 : tile,last,next,.028f);
                    last=next;
                }
            }
            Spire(tile,p+Y*.882f,.066f,.029f,.398f,7);
        }

        void ClockTower(Vector3 p)
        {
            int stone = city == 1 ? 0xead8b2 : 0xffc270;
            int roof = city == 1 ? 0x2d5370 : 0x188c88;
            Box(stone,p+Y*1.25f,.76f,2.50f,.76f);
            for (int i=0;i<4;i++)
            {
                Vector3 n = Ring(i*Mathf.PI/2), h = Vector3.Cross(n,Y);
                Box(Chalk,p+(n+h)*.37f+Y*1.27f,.07f,2.54f,.07f);
                for (int j=0;j<3;j++)
                {
                    Vector3 middle = p+n*.385f+Y*(.37f+j*.52f);
                    Rect(Window,middle,Y*.155f,h*.083f);
                    Rect(Chalk,middle+n*.008f,Y*.155f,h*.009f);
                    Rect(Chalk,middle+n*.008f,Y*.012f,h*.093f);
                }
                Vector3 face = p+Y*2.081f+n*.395f;
                Disc(InkBlue,face,n,.314f,20);
                Disc(Chalk,face+n*.011f,n,.272f,20);
                for (int j=0;j<12;j++)
                {
                    float a = j*Mathf.PI/6;
                    Vector3 d = h*Mathf.Cos(a)+Y*Mathf.Sin(a);
                    Rect(InkBlue,face+d*.233f+n*.021f,d*.02f,Vector3.Cross(n,d)*.012f);
                }
                Rod(InkBlue,face+n*.042f,face+n*.042f+Y*.133f-h*.095f,.03f);
                Rod(InkBlue,face+n*.042f,face+n*.042f+Y*.071f+h*.19f,.021f);
                Disc(Brass,face+n*.071f,n,.033f);
            }
            Box(Chalk,p+Y*1.695f,.897f,.074f,.897f);
            Box(Chalk,p+Y*2.491f,.897f,.12f,.897f);
            Spire(roof,p+Y*2.55f,.69f,.248f,.402f);
            Spire(Chalk,p+Y*2.951f,.24f,.235f,.383f);
            Spire(roof,p+Y*3.334f,.302f,0,city==1 ? .88f : .525f);
            Box(Brass,p+Y*3.97f,.042f,.52f,.042f);
            Spire(Brass,p+Y*4.22f,.059f,0,.117f);
        }

        Transform beaconLight;
        void Beacon()
        {
            Vector3 p = V(-2.16f,Ground,8.64f);
            Spire(Slate,p,.69f,.56f,.23f,12);
            for (int i=0;i<5;i++)
                Spire(i%2==0 ? Chalk : Signal,p+Y*(.23f+i*.41f),.477f-i*.04f,.437f-i*.04f,.41f,12,false);
            Spire(InkBlue,p+Y*2.28f,.33f,.443f,.099f,12);
            Spire(BlueGlass,p+Y*2.38f,.25f,.25f,.352f,16);
            for(int i=1;i<=5;i++)
                Spire(i==5?Slate:0xb8a68b,p+Y*(.212f+i*.41f),.49f-.04f*i,.49f-.04f*i,.021f,16,false);
            for(int j=0;j<16;j++)
            {
                Vector3 r=Ring(j*Mathf.PI/8);
                Rod(InkBlue,p+Y*2.48f+r*.393f,p+Y*2.48f+Ring((j+1)*Mathf.PI/8)*.393f,.013f);
                Rod(Slate,p+Y*2.33f+r*.403f,p+Y*2.13f+r*.296f,.026f);
            }
            for (int i=0;i<8;i++)
            {
                Vector3 r = Ring(i*Mathf.PI/4);
                Box(InkBlue,p+Y*2.55f+r*.256f,.029f,.368f,.029f);
                Box(InkBlue,p+Y*2.47f+r*.39f,.021f,.19f,.021f);
                Rod(InkBlue,p+Y*2.565f+r*.39f,p+Y*2.565f+Ring((i+1)*Mathf.PI/4)*.39f,.024f);
            }
            Spire(Signal,p+Y*2.727f,.366f,0,.29f,12);
            Box(Brass,p+Y*3.08f,.036f,.27f,.036f);
            for (int j=0;j<3;j++)
            {
                Vector3 c = p-Z*(.465f-j*.08f)+Y*(.459f+j*.82f);
                Box(InkBlue,c,.13f,.176f,.055f);
                Box(RoomLight,c-Z*.026f,.084f,.132f,.028f);
                Box(Chalk,c+V(0,-.092f,-.027f),.168f,.023f,.066f);
                Box(InkBlue,c-Z*.042f,.011f,.151f,.009f);
                Box(InkBlue,c-Z*.042f,.091f,.012f,.008f);
            }

            // Triangular bunting above the pedestrian plaza, clear of the two lookouts.
            for (int s=-1;s<=1;s+=2)
            {
                Vector3 pole = V(s*2.3f,Ground,13.07f);
                Box(Timber,pole+Y*1.15f,.054f,2.3f,.054f);
            }
            for (int k=0;k<15;k++)
            {
                float a = k/15f, b=(k+1)/15f;
                Vector3 l = V(-2.3f+a*4.6f,2.59f-.34f*Mathf.Sin(a*Mathf.PI),13.07f);
                Vector3 r = V(-2.3f+b*4.6f,2.59f-.34f*Mathf.Sin(b*Mathf.PI),13.07f);
                Rod(Timber,l,r,.013f);
                Triangle(Fiesta[k%5],l+X*.041f,r-X*.041f,(l+r)*.5f-Y*.215f);
            }
            Finish("Harbour lights");
            for(int j=-1;j<=1;j+=2)
            {
                Box(Brass,Z*(.253f*j),.147f,.22f,.054f);
                Box(Glimmer,Z*(.278f*j),.108f,.179f,.022f);
            }
            beaconLight=Finish("Rotating harbour lantern");
            beaconLight.localPosition=p+Y*2.55f;
        }

        void Alpine()
        {
            Vector3 p = V(-2.38f,Ground,9.24f);
            Spire(Timber,p,.69f,.405f,1.92f,8);
            Spire(Signal,p+Y*1.92f,.625f,0,.574f,8);
            Spire(Snow,p+Y*2.09f,.475f,0,.46f,8);
            rotorCenter = p+V(0,1.698f,-.79f);
            Box(Timber,p+V(0,1.698f,-.575f),.17f,.17f,.45f);
            for (int s=-1;s<=1;s+=2)
            {
                Vector3 top = V(8.42f*s,5.24f+.58f*8.42f*s/7.85f,13.5f);
                Box(Steel,top*.5f+V(top.x*.5f,0,top.z*.5f),.124f,top.y,.124f);
                Box(Signal,top,.378f,.245f,.414f);
                Box(Snow,top+Y*.13f,.47f,.071f,.502f);
                Rod(InkBlue,top,V(0,5.24f,13.5f),.024f);
            }
            Finish("Alpine windmill and cable");
            for (int i=0;i<4;i++)
            {
                Vector3 axis = X*Mathf.Cos(i*Mathf.PI/2)+Y*Mathf.Sin(i*Mathf.PI/2);
                Vector3 edge = Vector3.Cross(Z,axis);
                Rod(Timber,Vector3.zero,axis*1.20f,.062f);
                Block(Chalk,axis*.715f+edge*.143f,axis*.47f,edge*.126f,Z*.017f);
                for (int j=0;j<5;j++)
                    Rod(Timber,axis*(.251f+j*.232f),axis*(.251f+j*.232f)+edge*.286f,.046f);
            }
            Box(Signal,Vector3.zero,.207f,.207f,.158f);
            rotor = Finish("Windmill sails");
            Box(Steel,-Y*.16f,.046f,.314f,.047f);
            Box(Signal,-Y*.469f,.614f,.402f,.465f);
            Box(Window,-Y*.407f,.63f,.19f,.482f);
            Box(Snow,-Y*.261f,.663f,.065f,.498f);
            Box(Signal,-Y*.417f,.027f,.204f,.5f);
            Box(Chalk,-Y*.586f,.62f,.028f,.476f);
            gondola = Finish("Mountain gondola");
        }

        void Skyline()
        {
            Vector3 p = V(-2.34f,Ground,8.98f);
            Spire(Slate,p,.62f,.23f,.69f,12);
            Spire(Chalk,p+Y*.69f,.23f,.143f,2.01f,12);
            Spire(Coral,p+Y*2.7f,.163f,.702f,.287f,16);
            Spire(InkBlue,p+Y*2.987f,.702f,.654f,.372f,16);
            Spire(Chalk,p+Y*3.36f,.758f,.25f,.231f,16);
            for (int i=0;i<16;i++)
            {
                Vector3 r=Ring(i*Mathf.PI/8);
                Rod(0x5bcfdf,p+Y*3+r*.703f,p+Y*3.352f+r*.655f,.036f);
            }
            Spire(Signal,p+Y*3.59f,.143f,.019f,1.24f);
            Box(Chalk,p+Y*4.153f,.196f,.127f,.196f);
            Box(Brass,p+Y*4.858f,.064f,.067f,.064f);
            p = V(4.391f,Ground,10.362f);
            for (int s=-1;s<=1;s+=2)
            {
                Vector3 pier = p+X*(s*.471f);
                Box(0x307695,pier+Y*2.34f,.49f,4.68f,1.02f);
                for (int i=0;i<18;i++) Box(Chalk,pier+Y*(.26f*i),.531f,.054f,1.069f);
                Box(Brass,pier+V(s*.215f,2.34f,-.512f),.088f,4.7f,.06f);
            }
            Box(InkBlue,p+Y*4.73f,1.81f,.257f,1.34f);
            Box(Brass,p+Y*4.889f,1.813f,.084f,1.35f);
            Box(0x4ab6bc,p+Y*5.012f,1.52f,.198f,1.013f);
            Spire(Chalk,p+Y*5.11f,.316f,0,.445f,10);
            Finish("Observatory and sky garden");

            Box(Chalk,Vector3.zero,1.75f,.63f,.65f);
            for (int s=-1;s<=1;s+=2)
            {
                Box(0x62c2cc,X*(s*.954f),.277f,.522f,.547f);
                Box(0x22a2b3,X*(s*1.158f),.175f,.317f,.353f);
            }
            Box(Signal,-X*1.102f,.249f,.915f,.094f);
            Box(InkBlue,-Y*.414f,.57f,.203f,.376f);
            Box(Brass,-Y*.486f,.59f,.061f,.398f);
            Box(Teal,Vector3.zero,1.81f,.168f,.665f);
            airship = Finish("Airship");
        }
    }
}
