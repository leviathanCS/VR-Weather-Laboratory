using UnityEngine;

namespace Tempest
{
    public sealed partial class CityView
    {
        void Vehicles()
        {
            int paintwork = city == 0 ? Signal : city == 1 ? 0x126c9d : 0x128787;
            for (int car=-1;car<=1;car+=2)
            {
                Vector3 c = X*(car*.486f);
                Box(InkBlue,c+Y*.067f,.88f,.074f,.275f);
                Box(paintwork,c+Y*.151f,.919f,.147f,.292f);
                Box(Chalk,c+Y*.304f,.919f,.173f,.292f);
                Box(paintwork,c+Y*.394f,.952f,.038f,.322f);
                Box(Steel,c+Y*.428f,.778f,.036f,.215f);
                Box(Chalk,c+Y*.154f,.929f,.023f,.302f);
                for (int side=-1;side<=1;side+=2)
                {
                    for (int j=-2;j<=2;j++)
                    {
                        Vector3 seat = c+V(j*.176f,.303f,.15f*side);
                        Box(InkBlue,seat,.142f,.123f,.012f);
                        Box(0x66acbf,seat+V(0,.026f,.008f*side),.116f,.048f,.009f);
                    }
                    Vector3 door = c+V(-.352f*car,.192f,.155f*side);
                    Box(InkBlue,door,.151f,.182f,.011f);
                    Box(Brass,door+Z*(.01f*side),.122f,.146f,.011f);
                    Box(BlueGlass,door+V(0,.041f,.029f*side),.093f,.079f,.012f);
                    Box(Iron,door+V(0,.018f,.037f*side),.009f,.192f,.007f);
                    Box(Blacktop,c+V(0,.377f,.151f*side),.914f,.017f,.014f);
                }
                TramCab(c,car);
            }
            Box(InkBlue,Y*.233f,.069f,.29f,.22f);
            for (int s=-1;s<=1;s+=2)
            {
                Rod(InkBlue,Y*.416f,V(.155f*s,.514f,0),.015f);
                Rod(InkBlue,V(.155f*s,.514f,0),Y*.61f,.014f);
            }
            Box(InkBlue,Y*.61f,.047f,.012f,.254f);
            for(int j=-2;j<=2;j++)
                Box(Blacktop,V(j*.011f,.223f,0),.006f,.292f,.25f);
            train = Finish("Electric tram");
            if(city==3)
            {
                RacingCat(Signal,-1);
                launch=Finish("Solis regatta • coral");
                RacingCat(Teal,1);
                sail=Finish("Solis regatta • turquoise");
            }
            else
            {

                Hull(Signal);
                Box(Chalk,Y*.18f,.54f,.146f,.287f);
                Box(Window,Y*.248f,.455f,.103f,.291f);
                Box(Chalk,Y*.312f,.539f,.043f,.322f);
                Box(InkBlue,V(-.11f,.366f,0),.065f,.131f,.074f);
                Box(Brass,V(-.11f,.427f,0),.07f,.033f,.081f);
                launch = Finish("Canal ferry");
    
                Hull(Teal);
                Box(Timber,Y*.622f,.023f,1.117f,.023f);
                for (int s=-1;s<=1;s+=2)
                {
                    Vector3 a = V(s*.049f,.259f,0);
                    Vector3 b = V(s*.447f,.259f,0);
                    Vector3 c = V(s*.049f,s<0 ? 1.128f : .91f,0);
                    int sailColor = s<0 ? Chalk : Brass;
                    Triangle(sailColor,a,b,c);
                    Triangle(sailColor,a,c,b);
                }
                Triangle(Signal,Y*1.107f,Y*1.199f,V(.245f,1.16f,0));
                Triangle(Signal,Y*1.199f,Y*1.107f,V(.245f,1.16f,0));
                sail = Finish("Sailing boat");
            }

            Vector3 rear = X*(-.092f)+Y*.065f, front = X*.092f+Y*.065f;
            foreach (Vector3 hub in new[] {rear,front})
            {
                Disc(InkBlue,hub,-Z,.063f);
                Disc(InkBlue,hub,Z,.063f);
                Disc(0xa6c8c8,hub-Z*.004f,-Z,.042f);
                Disc(0xa6c8c8,hub+Z*.004f,Z,.042f);
            }
            Rod(Signal,rear,front,.015f);
            Rod(Signal,rear,Y*.146f,.019f);
            Rod(Signal,front,V(.066f,.191f,0),.018f);
            Box(InkBlue,V(.066f,.193f,0),.016f,.016f,.111f);
            Rod(Brass,Y*.128f,V(.027f,.204f,0),.049f);
            Box(0xe4a370,V(.041f,.249f,0),.064f,.067f,.068f);
            Box(Teal,V(.041f,.276f,0),.079f,.036f,.081f);
            cyclists = Finish("Cyclist");
            Person(Vector3.zero, Signal);
            Person(V(.156f,0,.026f), Teal);
            walkers = Finish("Promenade");
        }

        void Hull(int c)
        {
            // Flared lines and an actual pointed stem, with a deck cap on top.
            for(int k=0;k<16;k++)
            {
                Vector3 a=Ring(k*.3926991f),b=Ring((k+1)*.3926991f);
                Vector3 u=V(a.x*.524f,0,a.z*.197f),v=V(b.x*.524f,0,b.z*.197f);
                Quad(Iron,u*.711f-Y*.037f,v*.711f-Y*.037f,v*.895f+Y*.054f,u*.895f+Y*.054f);
                Quad(c,u*.895f+Y*.054f,v*.895f+Y*.054f,v+Y*.141f,u+Y*.141f);
                Quad(Chalk,u+Y*.141f,v+Y*.141f,v+Y*.163f,u+Y*.163f);
                Triangle(Oak,u+Y*.163f,v+Y*.163f,Y*.163f);
            }
        }

        void Person(Vector3 p,int coat)
        {
            for(int k=-1;k<=1;k+=2)
            {
                Rod(InkBlue,p+V(.016f*k,0,.018f*k),p+V(0,.111f,.018f*k),.029f);
                Rod(coat,p+V(0,.19f,.034f*k),p+V(-.017f*k,.126f,.053f*k),.024f);
            }
            Spire(coat,p+Y*.101f,.044f,.039f,.103f,7);
            Spire(0xe6a376,p+Y*.205f,.022f,.031f,.056f,8);
            Spire(Timber,p+Y*.247f,.034f,.021f,.027f,7);
        }
    }
}
