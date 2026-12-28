using UnityEngine;

namespace Tempest
{
    public sealed partial class CityView
    {
        void PolarStation()
        {
            Activity(Plot(-1.949f,3.514f),Plot(.558f,10.899f),Plot(2.545f,5.651f),Plot(-.223f,7.743f),
                Plot(-2.082f,4.629f),Plot(2.181f,9.197f),Plot(-7.176f,7.751f,.023f),Plot(7.067f,7.751f,.023f));
            // Jagged glacier face, with an open lead over frozen coastal water.
            for(int j=0;j<68;j++)
            {
                float x=Range(-14.6f,14.6f),z=Range(16.27f,23.91f);
                float h=.821f+(z-16.2f)*.799f+Range(0,2.411f);
                Vector3 p=Plot(x,z);
                int blue=j%3==0?0x6a97ae:j%2==0?0x719fbb:0x87b7c8;
                Mound(blue,Ice,p,Range(.74f,2.16f),Range(.815f,1.874f),h,.757f,.271f,7);
                Mound(Ice,Snow,p+Y*h,.836f,.84f,Range(.244f,1.076f),.677f,.231f,7);
            }
            Vector3 last=Plot(-14,13.119f,.012f);
            for(int j=1;j<=28;j++)
            {
                Vector3 next=Plot(-14+j,12.954f+.71f*Mathf.Sin(j*1.704f),.012f);
                Lane(last,next,2.708f,FrostBlue);
                Lane(last+Y*.004f,next+Y*.004f,2.134f,DeepBay);
                for(int s=-1;s<=1;s+=2)
                {
                    Vector3 p=next+Z*(s*1.473f);
                    Mound(0x74a3c2,Snow,p,Range(.465f,.922f),Range(.444f,.787f),Range(.213f,.92f),.706f,.16f,7);
                }
                last=next;
            }
            Pool(DeepBay,Plot(3.622f,3.422f),3.254f,1.447f,Ice);
            for(int j=0;j<18;j++)
            {
                Vector3 p=Plot(Range(1.166f,5.932f),Range(2.75f,4.121f),.021f);
                Mound(FrostBlue,Snow,p,Range(.104f,.447f),Range(.12f,.441f),Range(.077f,.148f),.884f,.179f,6);
            }
            for(int s=-1;s<=1;s+=2)
            {
                for(int j=0;j<8;j++)
                {
                    Mound(FrostBlue,Ice,Plot(s*Range(7.814f,12.337f),1.88f+j*1.531f),
                        Range(.836f,2.414f),Range(.887f,2.326f),Range(1.163f,4.461f),.527f,.369f,6);
                    Box(Hazard,Plot(s*1.578f,7.416f+j*.537f,.154f),.037f,.302f,.037f);
                    Box(IceLED,Plot(s*1.578f,7.416f+j*.537f,.343f),.054f,.069f,.052f);
                }
            }
            Lane(serviceStart-Y*.014f,serviceEnd-Y*.014f,.849f,0xacc5cf);
            for(int i=-1;i<=1;i+=2)
                Lane(serviceStart+V(0,-.013f,i*.18f),serviceEnd+V(0,-.013f,i*.18f),.072f,0x98b1c2);

            // Raised prefabricated laboratory wings, weather seals and insulated ducts.
            for(int j=0;j<4;j++)
            {
                Vector3 p=Plot(2.411f+j*1.519f,6.536f-.464f*j);
                Pod(p,j%2==0?0xed702c:Snow);
                if(j>0) Rod(Steel,p+Y*.579f,p+V(-1.491f,.58f,.464f),.401f);
            }
            for(int j=0;j<3;j++)
            {
                Vector3 p=Plot(-3.854f-1.715f*j,4.873f+.536f*j);
                Pod(p,Signal);
                Pole(p+V(.268f,0,-.921f),Signal);
            }
            Vector3 hub=Plot(-4.041f,9.882f);
            Spire(Steel,hub,.917f,.669f,.87f,12);
            Spire(Signal,hub+Y*.829f,.742f,.681f,.378f,12);
            Spire(Iron,hub+Y*1.184f,.577f,.41f,.319f,12);
            Spire(Chalk,hub+Y*1.496f,.279f,.239f,.844f);
            Spire(Steel,hub+Y*2.235f,.476f,.459f,.121f,12);
            Cast(hub,1.8f,1.867f,3.019f);
            for(int j=0;j<3;j++)
            {
                Vector3 mast=Plot(-2.632f+.346f*j,8.941f);
                Spire(Steel,mast,.04f,.019f,1.773f+j*.621f);
                Box(Berry,mast+Y*(1.781f+j*.621f),.07f,.065f,.069f);
            }
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 p=Plot(s*4.881f,10.383f);
                if(s==-1)continue;
                Spire(Nickel,p,1.225f,1.199f,.309f,16);
                Spire(BlueGlass,p+Y*.301f,1.14f,1.139f,.341f,16);
                Dome(p+Y*.633f,1.267f,Snow);
                for(int j=0;j<16;j++)Rod(Steel,p+Ring(j*.392699f)*1.14f+Y*.28f,p+Ring(j*.392699f)*1.166f+Y*.655f,.036f);
            }
            for(int j=0;j<7;j++)
            {
                Vector3 p=Plot(-1.493f-j*.303f,2.816f);
                Box(j%3==0?Signal:Hazard,p+Y*.117f,.268f,.234f,.281f);
                Box(Iron,p+Y*.215f,.272f,.031f,.289f);
            }
            Finish("Research modules, glacier and fractured sea ice");
            // Tracking parabolic dish; the grid follows its curved profile.
            Vector3 dish=Y*.79f;
            Vector3 Surface(float angle,float radius)
            {
                Vector3 radial=V(Mathf.Sin(angle),Mathf.Cos(angle)*.846f,Mathf.Cos(angle)*.533f);
                return dish+radial*radius+V(0,.533f,-.846f)*(.265f*radius*radius);
            }
            for(int i=0;i<20;i++)
            {
                float a=i*.3141593f,b=(i+1)*.3141593f;
                Vector3 u=Surface(a,.546f),v=Surface(b,.546f),outer=Surface(a,1.113f),next=Surface(b,1.113f);
                Triangle(Snow,dish,u,v);Triangle(Steel,dish,v,u);
                Quad(Snow,u,outer,next,v);Quad(Nickel,u,v,next,outer);
                Rod(Iron,outer,next,.031f);
                if(i%5==0)Rod(Steel,outer,dish+V(0,.627f,-.984f),.024f);
            }
            Box(Signal,dish+V(0,.623f,-.983f),.15f,.144f,.137f);
            Rod(Iron,Vector3.zero,dish,.18f);
            motionA=Finish("Aurora tracking dish");
            motionA.localPosition=hub+Y*2.361f;
            // Compact survey helicopter and independent rotor.
            Box(Hazard,Vector3.zero,.817f,.411f,.435f);
            Box(BlueGlass,V(.214f,.038f,0),.536f,.286f,.457f);
            Box(Iron,Y*.23f,.578f,.097f,.374f);
            Box(Berry,V(-1.235f,.361f,0),.058f,.047f,.057f);
            Rod(Snow,-X*.321f,V(-1.241f,.185f,0),.119f);
            Rod(Signal,V(-1.204f,.116f,0),V(-1.246f,.34f,0),.069f);
            for(int s=-1;s<=1;s+=2)
            {
                Rod(Iron,Y*-.184f,V(0,-.321f,s*.236f),.037f);
                Rod(Iron,V(-.366f,-.321f,s*.236f),V(.402f,-.321f,s*.236f),.034f);
            }
            Spire(Steel,Y*.241f,.051f,.047f,.149f);
            motionB=Finish("Glacier patrol");
            Box(Iron,Vector3.zero,2.216f,.032f,.081f);
            Box(Steel,Vector3.zero,.081f,.032f,2.216f);
            motionC=Finish("Patrol rotor");
            motionC.SetParent(motionB,false);
            motionC.localPosition=Y*.399f;
            Tractor();
        }

        void Pod(Vector3 p,int c)
        {
            for(int s=-1;s<=1;s+=2)
                for(int j=-1;j<=1;j+=2)
                {
                    Vector3 stilt=p+V(s*.519f,0,j*.411f);
                    Box(Iron,stilt+Y*.151f,.087f,.302f,.091f);
                    Box(Blacktop,stilt+Y*.038f,.173f,.078f,.173f);
                }
            Box(Steel,p+Y*.259f,1.424f,.147f,1.119f);
            Box(c,p+Y*.689f,1.303f,.749f,.947f);
            Box(Iron,p+V(0,.765f,-.486f),1.201f,.258f,.062f);
            for(int i=-2;i<=2;i++)
                Box(i==1?RoomLight:BlueGlass,p+V(i*.224f,.766f,-.522f),.194f,.184f,.023f);
            Box(Snow,p+Y*1.086f,1.391f,.108f,1.029f);
            Box(Steel,p+V(-.228f,1.213f,.207f),.366f,.161f,.379f);
            Box(IceLED,p+V(.383f,.492f,-.479f),.214f,.044f,.039f);
            Cast(p,1.426f,1.087f,1.138f);
            Spill(p-Z*.569f,.981f,.557f);
        }

        void Volcano()
        {
            Activity(Plot(-1.826f,3.49f),Plot(1.678f,10.615f),Plot(1.211f,5.974f),Plot(.346f,5.449f),
                Plot(-3.172f,4.285f),Plot(3.879f,8.732f),Plot(-8.098f,5.628f,.019f),Plot(8.234f,5.628f,.019f));
            Lane(serviceStart-Y*.012f,serviceEnd-Y*.012f,.766f,0x342f39,true);
            Vector3 crater=Plot(-.717f,17.814f);
            // Faceted caldera with a hot interior and a broken basalt rim.
            Vector3 Wall(float angle,float t)
            {
                Vector3 d=Ring(angle);
                float r=Mathf.Lerp(7.554f,1.717f,t)*(1+Mathf.Sin(7*angle)*.122f+Mathf.Cos(11*angle)*.053f);
                return crater+d*r+Y*(5.646f*t*t*.269f+3.839f*t+t*.243f*Mathf.Sin(angle*6));
            }
            for(int i=0;i<38;i++)
            {
                float a=i*6.2831853f/38,b=(i+1)*6.2831853f/38;
                for(int j=0;j<5;j++)
                {
                    Vector3 u=Wall(a,j*.2f),v=Wall(b,j*.2f),top=Wall(a,(j+1)*.2f),next=Wall(b,(j+1)*.2f);
                    int c=j==4?0x562b2b:i%3==0?Basalt:i%3==1?0x533c3e:0x352e39;
                    Triangle(c,u,v,top);Triangle(c,top,v,next);
                    if(i%7==1 || i%11==0 || i==18 || i==20 || i==16)
                    {
                        Vector3 dir=Ring(a)*.063f+Y*.064f;
                        Quad(j%2==0?Magma:Lava,u+dir,Vector3.Lerp(u,v,.30f)+dir,
                             Vector3.Lerp(top,next,.284f)+dir,top+dir);
                    }
                }
                Vector3 m=Wall(a,1),n=Wall(b,1);
                Vector3 inner=crater+Y*4.54f;
                Triangle(Lava,inner,m,n);
                Rod(Magma,m+Y*.033f,n+Y*.033f,.11f);
            }
            Cast(crater,8.293f,7.426f,4.743f,.72f);
            for(int s=-1;s<=1;s+=2)
            {
                for(int k=0;k<11;k++)
                {
                    float z=2.67f+k*1.387f;
                    Vector3 p=Plot(s*Range(7.436f,13.619f),z);
                    Mound(k%2==0?Basalt:Obsidian,0x4c3b42,p,Range(1.031f,3.34f),Range(1.15f,3.257f),Range(.932f,3.785f),.44f,.293f,8);
                }
            }
            LavaRun(Plot(-3.936f,12.518f),Plot(-5.628f,2.034f),.776f,1.163f);
            LavaRun(Plot(4.428f,13.247f),Plot(6.916f,3.138f),.469f,1.71f);
            LavaRun(Plot(-3.72f,10.244f,.002f),Plot(-1.866f,7.085f,.002f),.273f,.571f);
            for(int i=0;i<112;i++)
            {
                float x=Range(-7.654f,7.611f),z=Range(2.399f,13.849f);
                if(Mathf.Abs(x)<1.056f || Mathf.Abs(z-5.623f)<.59f || (x>0 && x<4.737f))continue;
                Mound(i%2==0?0x503d3c:Obsidian,Basalt,Plot(x,z),.14f,.22f,Range(.083f,.313f),.33f,.203f,5);
            }
            Pool(AlpineBay,Plot(2.097f,3.12f),1.246f,.856f,0x99533d);
            Pod(Plot(2.21f,6.893f),Hazard);
            Pod(Plot(3.791f,7.142f),Rust);
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 p=Plot(2.794f+s*.381f,9.645f);
                Spire(Iron,p,.172f,.101f,2.146f,8);
                Spire(Steel,p+Y*2.16f,.235f,.104f,.203f,8);
                Box(Berry,p+Y*2.423f,.097f,.106f,.093f);
                Cast(p,.201f,.291f,2.244f);
                Spill(p,.65f,.73f);
            }
            for(int j=0;j<4;j++)
            {
                Vector3 p=Plot(-1.805f+j*.403f,8.464f);
                Box(Iron,p+Y*.122f,.358f,.244f,.325f);
                for(int k=-1;k<=1;k+=2)
                    Rod(j%2==0?Hazard:Snow,p+V(-.118f,.041f,-.171f),p+V(.118f,.213f,-.171f),.04f);
            }
            Finish("Caldera, lava tubes and remote monitoring post");
            CloudPuffs(Vector3.zero,0x413b46,0x655661,2.08f);
            plume=Finish("Ash column");
            plume.localPosition=crater+Y*5.342f;
            for(int i=0;i<52;i++)
            {
                float t=Range(.04f,1.021f);
                Vector3 p=Ring(i*2.39996f)*(t*1.751f)+Y*(.434f+t*(1-t)*6.133f);
                Rod(i%3==0?Lava:Magma,p,p+Y*Range(.086f,.29f),Range(.041f,.113f));
            }
            eruption=Finish("Incandescent ejecta");
            eruption.localPosition=crater+Y*5.306f;
            Box(Hazard,Vector3.zero,.366f,.19f,.258f);
            Box(BlueGlass,-Z*.122f,.296f,.097f,.071f);
            for(int s=-1;s<=1;s+=2)
                for(int k=-1;k<=1;k+=2)
                {
                    Vector3 rotor=V(.297f*s,.102f,k*.249f);
                    Rod(Iron,Vector3.zero,rotor,.047f);
                    Spire(Iron,rotor,.142f,.144f,.033f,8);
                    Box(s<0?RescueRed:IceLED,rotor-Y*.024f,.045f,.055f,.051f);
                }
            train=Finish("Vent survey drone");
        }

        void LavaRun(Vector3 from,Vector3 to,float w,float bend)
        {
            Vector3 a=from;
            for(int i=1;i<=21;i++)
            {
                float t=i/21f;
                Vector3 b=Vector3.Lerp(from,to,t)+X*(Mathf.Sin(t*8.331f)*bend);
                float width=w*(1+.18f*Mathf.Sin(t*14.23f));
                Lane(a+Y*.015f,b+Y*.015f,width+.318f,Obsidian);
                ShoreLine(a,b,width*.5f+BodyRadius,Solid);
                Lane(a+Y*.019f,b+Y*.019f,width,Lava);
                Lane(a+Y*.023f,b+Y*.023f,width*.341f,Magma);
                Spire(Lava,b+Y*.018f,width*.496f,width*.457f,.002f,8);
                a=b;
            }
        }
    }
}
