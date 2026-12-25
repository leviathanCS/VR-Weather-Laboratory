using UnityEngine;

namespace Tempest
{
    public sealed partial class CityView
    {
        const int Cobalt=0x18569b, Azure=0x2586ba, Cream=0xfff9e6, Pine=0x284f53;
        Transform waterwheel, mountainTrain;

        void Palm(Vector3 p,float h,int index)
        {
            Vector3 crown=p+V((index%2==0?.11f:-.13f)*h,.94f*h,0);
            Rod(Timber,p+Y*(.37f*h),crown,.066f*h);
            for (int j=0;j<9;j++)
            {
                Vector3 dir=Ring(index*2.39f+j*2.39996f);
                Vector3 width=Vector3.Cross(Y,dir)*(.097f*h);
                Vector3 knee=crown+dir*(.26f*h)+Y*((j%3)*.094f*h);
                Vector3 end=knee+dir*(.172f*h)-Y*(.192f*h);
                int c=j%3==0 ? 0x368559 : j%3==1 ? 0x62a747 : 0x8ec751;
                Blade(c,crown,width*.13f,knee,width);
                Blade(c,knee,width,end,width*.044f);
                if(Mathf.Abs(p.x)<4.5f && p.z<15)
                {
                    for(int k=1;k<=3;k++)
                    {
                        Vector3 rib=Vector3.Lerp(crown,knee,k*.27f);
                        for(int s=-1;s<=1;s+=2)
                            Blade(c,rib,dir*h*.027f,rib+width*(s*1.46f)+dir*h*.061f-Y*h*.067f,dir*h*.004f);
                    }
                }
            }
            for(int j=0;j<3;j++)
                Spire(Soil,crown+Ring(j*2.0944f)*(.054f*h)-Y*(.089f*h),.039f*h,.036f*h,.081f*h,5);
        }

        void Dome(Vector3 p,float r,int blue)
        {
            Spire(Cream,p,r*.98f,r,.11f*r,16);
            for (int j=0;j<5;j++)
            {
                float a=j*Mathf.PI/10,b=(j+1)*Mathf.PI/10;
                Spire(blue,p+Y*((.11f+Mathf.Sin(a))*r),Mathf.Cos(a)*r,
                      j==4?0:Mathf.Cos(b)*r,(Mathf.Sin(b)-Mathf.Sin(a))*r,16,false);
            }
            Spire(Brass,p+Y*(1.09f*r),.092f*r,.018f*r,.30f*r);
        }

        void Villa(Vector3 p,float w,float d,int floors,int side,bool detail)
        {
            int blue=random.Next(2)==0?Cobalt:Azure;
            float h=.392f*floors;
            Foundation(p,w,d,h);
            Box(random.Next(3)==0?Cream:Snow,p+Y*(h*.5f),w,h,d);
            Box(blue,p+Y*.05f,w+.025f,.098f,d+.025f);
            Box(Cream,p+Y*h,w+.09f,.074f,d+.09f);
            Box(blue,p+Y*(h-.066f),w+.025f,.026f,d+.025f);
            if(detail)Arcade(p,w,d,side,floors,.392f,blue);
            Facade(p-Z*(d*.5f),-Z,w,floors,.392f,blue,detail);
            Facade(p-X*(side*w*.5f),-X*side,d,floors,.392f,blue,false);
            if(random.Next(3)!=0)
            {
                Vector3 turret=p+V(-.22f,h+.035f,.09f);
                Spire(Cream,turret,.303f,.303f,.235f,12);
                Dome(turret+Y*.234f,.33f,blue);
            }
            else Box(Cream,p+V(.135f,h+.156f,.06f),.61f,.249f,.67f);
            if(!detail) return;
            Vector3 frontStep=p-Z*(d*.5f+.082f);
            for(int i=-2;i<=2;i++)
            {
                Vector3 flower=frontStep+V(.51f,.076f+.091f*(i+2),.04f);
                Spire(i%2==0?0xc33069:0xff7c92,flower,.085f,.046f,.115f,6);
            }
            Box(blue,frontStep+Y*.319f,.481f,.042f,.227f);
        }

        void Solis()
        {
            // The campanile and the domed basilica frame the central bridge.
            Vector3 p=V(-2.20f,Ground,8.85f);
            Box(Cream,p+Y*.984f,.89f,1.968f,.87f);
            for(int j=0;j<=2;j++)
            {
                float h=.25f+j*.567f;
                Box(Cobalt,p+V(0,h,-.441f),.174f,.314f,.02f);
                Disc(Cobalt,p+V(0,h+.158f,-.454f),-Z,.087f);
                Box(Azure,p+Y*(h+.457f),.935f,.045f,.915f);
            }
            Box(Cream,p+Y*1.985f,1.02f,.093f,1.012f);
            for(int j=-1;j<=1;j+=2)
                for(int k=-1;k<=1;k+=2)
                    Box(Snow,p+V(.343f*j,2.38f,.343f*k),.155f,.72f,.155f);
            Box(Cream,p+Y*2.765f,.95f,.094f,.95f);
            Rod(InkBlue,p+Y*2.723f,p+Y*2.534f,.027f);
            Spire(Brass,p+Y*2.28f,.22f,.123f,.309f);
            Spire(Timber,p+Y*2.249f,.245f,.224f,.04f);
            Dome(p+Y*2.8f,.466f,Cobalt);
            p=V(2.51f,Ground,11.58f);
            Box(Cream,p+Y*.68f,1.94f,1.36f,1.62f);
            Spire(Cream,p+Y*1.36f,.837f,.837f,.478f,16);
            Dome(p+Y*1.84f,.875f,Cobalt);
            for(int i=-1;i<=1;i++)
            {
                Vector3 door=p+V(.598f*i,.425f,-.82f);
                Box(Azure,door,.363f,.85f,.036f);
                Disc(Azure,door+Y*.42f-Z*.02f,-Z,.181f);
                if (i==0) continue;
                Vector3 tower=p+V(i*.803f,0,-.599f);
                Box(Snow,tower+Y*1.056f,.413f,2.112f,.414f);
                Dome(tower+Y*2.112f,.26f,Azure);
            }
            for(int side=-1;side<=1;side+=2)
            {
                Terrace(side);
                for(int j=0;j<34;j++)
                    Patch(0x76d7d4,V(side*Range(5.1f,7.53f),.216f,Range(7.98f,22)),Range(.08f,.50f),.024f);
            }
            Finish("Solis • campanile and basilica");
        }

        void Borov()
        {
            // Braced timber lookout on the east ridge.
            Vector3 p=V(2.31f,Ground,11.54f);
            for(int side=-1;side<=1;side+=2)
            {
                for(int k=-1;k<=1;k+=2)
                    Rod(Timber,p+V(side*.57f,0,k*.57f),p+V(side*.41f,2.88f,k*.41f),.119f);
                for(int i=0;i<3;i++)
                {
                    float r=.57f-i*.053f;
                    Vector3 a=p+Y*(i*.95f),b=a+Y*.95f;
                    Rod(Soil,a+V(side*r,0,-r),b+V(-side*(r-.05f),0,.05f-r),.057f);
                    Rod(Soil,a+V(-r,0,side*r),b+V(.05f-r,0,-side*(r-.05f)),.057f);
                }
            }
            Box(Timber,p+Y*2.88f,1.465f,.126f,1.464f);
            Box(Signal,p+Y*3.114f,1.07f,.365f,1.07f);
            Box(BlueGlass,p+Y*3.457f,1.059f,.331f,1.059f);
            for(int k=-2;k<=2;k++)
            {
                Box(Chalk,p+V(k*.252f,3.456f,-.532f),.034f,.346f,.034f);
                Box(Chalk,p+V(-.533f,3.456f,k*.252f),.034f,.346f,.034f);
            }
            Box(Chalk,p+Y*3.646f,1.325f,.084f,1.326f);
            for(int i=0;i<4;i++)
            {
                Vector3 a=Ring(.7854f+i*1.5708f),b=Ring(.7854f+(i+1)*1.5708f);
                Triangle(Pine,p+Y*3.68f+a*.964f,p+Y*3.68f+b*.964f,p+Y*4.28f);
            }
            Rod(Steel,p+Y*4.16f,p+Y*4.81f,.024f);
            Box(Berry,p+Y*4.822f,.066f,.058f,.066f);

            // Water mill. Its front wheel reaches into the canal.
            p=V(-2.24f,Ground,8.66f);
            House(p,1.34f,1.23f,3,-1,true);
            for(int k=0;k<4;k++)
                for(int j=0;j<4-k;j++)
                {
                    Vector3 end=V(-3.29f+j*.148f+k*.074f,.436f+k*.129f,7.89f);
                    Rod(Timber,end,end+Z*.56f,.141f);
                    Disc(0xe3aa64,end-Z*.002f,-Z,.064f,7);
                }
            // Mountain railway spans the valley behind the square.
            Box(Slate,V(0,3.40f,16),26,.206f,.691f);
            for(int j=-5;j<=5;j++)
            {
                float x=j*2.25f+1.125f;
                Box(0x798986,V(x,1.80f,16),.339f,3.24f,.566f);
                for(int side=-1;side<=1;side+=2)
                    Rod(Steel,V(x,2.383f,16),V(x+side*1.02f,3.41f,16),.143f);
            }
            Box(Brass,V(0,3.46f,15.64f),26,.043f,.034f);
            Finish("Borov • mill, lookout and viaduct");
            for(int k=0;k<12;k++)
            {
                Vector3 a=V(Mathf.Sin(k*.523599f),Mathf.Cos(k*.523599f),0)*.475f;
                Vector3 b=V(Mathf.Sin((k+1)*.523599f),Mathf.Cos((k+1)*.523599f),0)*.475f;
                Rod(Soil,Vector3.zero,a,.044f);
                Rod(Timber,a,b,.077f);
                Box(0xd38c46,a,.083f,.091f,.213f);
            }
            Disc(Brass,-Z*.091f,-Z,.107f);
            waterwheel=Finish("Canal waterwheel");
            waterwheel.localPosition=V(-2.23f,.704f,7.704f);
            for(int k=-1;k<=1;k++)
            {
                Vector3 carriage=V(k*1.45f,.229f,0);
                Box(Signal,carriage,1.41f,.384f,.435f);
                Box(Chalk,carriage+Y*.177f,1.431f,.081f,.462f);
                Box(InkBlue,carriage-Y*.189f,1.30f,.081f,.39f);
                for(int j=-2;j<=2;j++)
                    Box(j==1?RoomLight:Window,carriage+V(j*.251f,.043f,-.22f),.211f,.141f,.017f);
            }
            mountainTrain=Finish("Ridge express");
        }
    }
}
