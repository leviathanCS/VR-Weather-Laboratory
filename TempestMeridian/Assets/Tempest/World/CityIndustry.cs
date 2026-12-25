using UnityEngine;

namespace Tempest
{
    public sealed partial class CityView
    {
        void Ironworks()
        {
            Activity(Plot(-.628f,3.376f),Plot(-.16f,10.452f),Plot(2.661f,5.723f),Plot(1.073f,4.467f),
                Plot(-2.744f,5.641f),Plot(2.753f,10.516f),Plot(-9.79f,4.181f,.022f),Plot(9.79f,4.181f,.022f));
            Lane(serviceStart-Y*.014f,serviceEnd-Y*.014f,1.036f,Asphalt,true);
            Lane(Plot(-.18f,1.639f,.006f),Plot(-.18f,11.86f,.006f),1.602f,Road,true);
            Lane(Plot(-14,6.704f,.011f),Plot(14,6.704f,.011f),1.162f,0x514b49);
            for(int j=0;j<79;j++)
            {
                float x=-13.817f+.351f*j;
                Box(Timber,Plot(x,6.704f,.017f),.091f,.016f,.791f);
            }
            for(int s=-1;s<=1;s+=2)
            {
                Box(Nickel,Plot(0,6.704f+s*.215f,.032f),28,.014f,.047f);
                for(int j=0;j<12;j++)
                {
                    if(j%3==1)Pole(Plot(s*(1.343f+j*.877f),5.87f));
                    Container(Plot(s*(4.88f+j%4*1.383f),2.139f+.487f*(j/4),.233f),
                        j%3==0?Rust:j%3==1?Steel:Hazard,1.282f,.463f,.436f);
                }
                for(int j=0;j<7;j++)
                {
                    Vector3 p=Plot(s*(6.115f+2.996f*(j%3)),8.469f+3.474f*(j/3));
                    Factory(p,2.669f,Range(1.453f,3.817f),j%2==0?0x6a5246:0x556575);
                }
                for(int j=0;j<3;j++)
                {
                    Vector3 p=Plot((1.66f+j*3.47f)*s,17.892f+j*.61f);
                    Furnace(p,Range(3.92f,6.771f));
                }
                Finish(s<0?"Iron furnaces":"Rolling mill");
            }
            for(int i=0;i<3;i++)
            {
                Vector3 p=Plot(-3.968f-.372f*i,9.376f+2.185f*i);
                float h=3.12f+.603f*i;
                TowerShell(p,h);
            }
            for(int i=0;i<2;i++)
            {
                Vector3 p=Plot(1.622f+1.141f*i,2.934f);
                Spire(Nickel,p,.468f,.469f,.977f,16);
                Spire(Snow,p+Y*.977f,.489f,.126f,.207f,16);
                for(int j=0;j<3;j++)
                    Spire(j==2?Hazard:Steel,p+Y*(.089f+j*.381f),.48f,.48f,.054f,16,false);
                Spire(Iron,p+Y*1.18f,.093f,.086f,.091f,8);
                Cast(p,.94f,.94f,1.076f);
            }
            Pool(0x596f56,Plot(2.837f,5.431f),1.126f,.596f,0x807148);
            Factory(Plot(2.986f,8.775f),2.861f,2.019f,0xb78464);
            Factory(Plot(-1.805f,9.275f),1.678f,1.394f,Rust);
            // Steam mains above the yard and a heated billet conveyor.
            for(int j=0;j<3;j++)
            {
                Vector3 a=Plot(-3.771f,7.838f+j*.224f,2.082f-j*.103f);
                Vector3 b=Plot(3.957f,7.838f+j*.224f,2.082f-j*.103f);
                int c=j==0?Hazard:j==1?Steel:Rust;
                Rod(c,a,b,.108f);
                for(int k=0;k<8;k++)Box(Iron,Vector3.Lerp(a,b,k/7f),.058f,.151f,.151f);
                Rod(c,a,a-Y*1.894f,.108f);
            }
            for(int j=-1;j<=1;j+=2)
            {
                Vector3 p=Plot(j*1.613f,7.908f);
                Box(Iron,p+Y*.982f,.071f,1.973f,.091f);
                Rod(Steel,p+Y*1.458f,p+V(.425f*j,2.018f,0),.059f);
            }
            Box(Iron,Plot(.114f,12.878f,.57f),5.592f,1.14f,1.231f);
            for(int i=0;i<3;i++)
            {
                Vector3 p=Plot(-2.061f+i*2.013f,12.927f);
                Smokestack(p,i==1?5.268f:4.372f);
            }
            for(int i=0;i<12;i++)
            {
                Vector3 p=Plot(-2.468f+.454f*i,12.237f,.624f);
                Box(Magma,p,.378f,.131f,.185f);
                Box(Iron,p-Y*.092f,.41f,.045f,.233f);
            }
            Finish("Cooling towers, fuel tanks and furnace piping");

            for(int j=0;j<3;j++)
            {
                Vector3 stack=V((j-1)*2.013f,j==1?0:-.896f,0);
                CloudPuffs(stack,0x61595a,0x7d7772,1.14f);
            }
            plume=Finish("Industrial plume");
            plume.localPosition=Plot(-.048f,12.927f,5.267f);
            ForFan(6,.27f,Steel);
            motionA=Finish("Extractor fan");
            motionA.localPosition=Plot(2.978f,7.866f,1.585f);

            for(int k=-2;k<=2;k++)
            {
                Vector3 p=X*(k*1.475f);
                Box(Blacktop,p+Y*.13f,1.454f,.145f,.617f);
                if(k==2 || k==-2)
                {
                    Box(Hazard,p+Y*.361f,1.357f,.398f,.616f);
                    Box(Rust,p+Y*.554f,1.367f,.074f,.612f);
                    Box(Nickel,p+V(.319f*Mathf.Sign(k),.631f,0),.516f,.427f,.618f);
                    Box(Window,p+V(.319f*Mathf.Sign(k),.674f,0),.524f,.149f,.628f);
                    Box(Iron,p+V(.319f*Mathf.Sign(k),.847f,0),.571f,.071f,.691f);
                    for(int i=-1;i<=1;i+=2)
                        Box(Glimmer,p+V(.683f*Mathf.Sign(k),.387f,.233f*i),.034f,.062f,.068f);
                }
                else Container(p+Y*.479f,k==0?0x38677c:k<0?Rust:0x95402e,1.364f,.526f,.593f);
                for(int i=-1;i<=1;i+=2)
                {
                    Vector3 hub=p+V(.478f*i,.119f,-.322f);
                    Disc(Blacktop,hub,-Z,.133f,10);
                    Disc(Nickel,hub-Z*.009f,-Z,.066f,9);
                }
            }
            train=Finish("Ore train");
        }

        void TowerShell(Vector3 p,float h)
        {
            float[] radii={1.04f,.912f,.707f,.54f,.493f,.508f,.576f,.604f};
            for(int i=0;i<7;i++)
                Spire(i==0?0x6c7076:i==6?0xa55d49:0x9ca5a5,p+Y*(h*i/7),radii[i],radii[i+1],h/7,16,false);
            Spire(Iron,p+Y*(h-.034f),.568f,.568f,.033f,16);
            Spire(Snow,p+Y*h,.626f,.626f,.051f,16,false);
            for(int i=0;i<4;i++)Box(Berry,p+Ring(i*1.5708f)*.594f+Y*(h+.052f),.058f,.061f,.067f);
            Cast(p,1.731f,1.739f,h);
        }

        void Smokestack(Vector3 p,float h)
        {
            for(int i=0;i<9;i++)
                Spire(i%2==0?0x9e4234:0xd9d3bb,p+Y*(i*h/9),.361f-i*.013f,.348f-i*.013f,h/9,12,false);
            Spire(Iron,p+Y*(h-.17f),.279f,.271f,.177f,12);
            Spire(Rust,p+Y*(h*.571f),.404f,.405f,.086f,12);
            Box(Berry,p+V(.242f,h,.015f),.083f,.071f,.073f);
            Rod(Steel,p+V(.131f,.979f,-.333f),p+V(.131f,h,-.26f),.025f);
            Cast(p,.62f,.62f,h);
        }

        void Furnace(Vector3 p,float h)
        {
            Spire(Rust,p,.835f,.762f,h*.641f,12);
            Spire(0x594443,p+Y*(h*.64f),.77f,.426f,h*.237f,12);
            Box(Steel,p+Y*(h*.892f),1.131f,.399f,1.328f);
            for(int j=-1;j<=1;j+=2)
            {
                Vector3 pipe=p+X*(j*.931f);
                Rod(Iron,pipe,pipe+Y*h,.239f);
                Rod(Steel,pipe+Y*h,p+Y*h*.918f,.222f);
            }
            for(int j=0;j<5;j++)Spire(j%2==0?Iron:Hazard,p+Y*(j*h*.141f),.854f,.855f,.06f,12);
            Cast(p,1.71f,1.691f,h);
        }

        void Factory(Vector3 p,float w,float h,int c)
        {
            Box(c,p+Y*h*.5f,w,h,1.688f);
            Box(Iron,p+Y*h,w+.107f,.119f,1.811f);
            Box(Steel,p+Y*.151f,w+.084f,.301f,1.724f);
            for(int k=-2;k<=2;k++)
            {
                Vector3 point=p+V(k*w*.188f,0,-.864f);
                Box(Iron,point+Y*h*.5f,.069f,h,.065f);
                if(k==2)continue;
                int color=k%2==0?RoomLight:Window;
                Box(color,point+V(w*.094f,h*.664f,0),w*.145f,.34f,.038f);
                Box(Iron,point+V(w*.094f,h*.664f,-.025f),.022f,.363f,.029f);
            }
            Box(Blacktop,p+V(0,.387f,-.89f),w*.437f,.775f,.082f);
            for(int k=0;k<8;k++)Box(Steel,p+V(0,.085f*k+.092f,-.938f),w*.396f,.059f,.024f);
            Box(Hazard,p+V(0,.81f,-.948f),w*.449f,.073f,.062f);
            Cast(p,w,1.688f,h);
            Spill(p-Z*.96f,.936f,.62f);
        }

        void ForFan(int count,float r,int c)
        {
            Disc(Iron,Vector3.zero,-Z,r,16);
            for(int j=0;j<count;j++)
            {
                Vector3 tip=V(Mathf.Sin(j*6.283185f/count),Mathf.Cos(j*6.283185f/count),0);
                Rod(c,-Z*.026f,tip*r*.853f-Z*.028f,r*.174f);
            }
            Disc(Brass,-Z*.062f,-Z,r*.236f,9);
        }

        void CloudPuffs(Vector3 basePoint,int dark,int light,float size)
        {
            for(int k=0;k<14;k++)
            {
                float t=k/13f;
                Vector3 p=basePoint+V(Range(-.173f,.17f)+.188f*t,2.687f*t,Range(-.215f,.216f))*size;
                float r=(.233f+.49f*t)*size;
                Mound(k%2==0?dark:light,light,p,r,r,1.31f*r,.681f,.176f,7);
            }
        }
    }
}
