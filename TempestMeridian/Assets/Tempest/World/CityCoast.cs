using UnityEngine;

namespace Tempest
{
    public sealed partial class CityView
    {
        void Harbour()
        {
            Activity(Plot(-.77f,3.8f),Plot(0,12.85f),Plot(.77f,6),Plot(.53f,9.12f),
                Plot(2.26f,8.96f),Plot(-2.26f,11.62f),Plot(0,2),Plot(0,11));
            for(int s=-1;s<=1;s+=2)
            {
                QuayCrane(Plot(s*5.87f,8.321f),s);
                QuayCrane(Plot(s*10.79f,8.43f),s);
                Vector3 p=V(11.13f*s,.225f,6.81f);
                Box(Iron,p+Y*.118f,3.34f,.285f,.967f);
                Box(Rust,p+Y*.09f,3.38f,.085f,.98f);
                Box(PaleStone,p+Y*.293f,3.41f,.07f,.997f);
                Box(Snow,p+V(1.09f*s,.743f,0),.624f,.86f,.82f);
                Box(BlueGlass,p+V(1.09f*s,1.083f,0),.687f,.206f,.921f);
                Box(Snow,p+V(1.09f*s,1.19f,0),.738f,.049f,.968f);
                Box(Signal,p+V(1.412f*s,1.328f,0),.221f,.341f,.314f);
                for(int j=0;j<3;j++)
                    for(int k=0;k<2;k++)
                        Container(p+V((.311f-.754f*j)*s,.509f+k*.373f,0),
                            k==0?j==0?Signal:Teal:j==1?Brass:Azure,.698f,.348f,.879f);
            }
            Finish("Container docks and portal cranes");
        }

        void QuayCrane(Vector3 p,int side)
        {
            Cast(p,.838f,.98f,2.38f);
            for(int i=-1;i<=1;i+=2)
            {
                for(int j=-1;j<=1;j+=2)
                    Rod(Hazard,p+V(.425f*i,0,j*.411f),p+V(i*.325f,1.73f,j*.28f),.078f);
                Rod(Rust,p+V(.399f*i,.417f,-.41f),p+V(-.319f*i,1.639f,-.29f),.032f);
            }
            Box(Iron,p+Y*1.72f,.878f,.149f,.802f);
            Box(Hazard,p+Y*1.82f,.921f,.114f,.861f);
            Box(BlueGlass,p+V(0,2.014f,-.278f),.401f,.34f,.315f);
            Box(Snow,p+V(0,2.201f,-.278f),.425f,.05f,.341f);
            Vector3 high=p+Y*3.32f;
            for(int j=-1;j<=1;j+=2)Rod(Hazard,p+V(.341f*j,1.822f,.078f),high,.083f);
            Vector3 tail=p+V(.709f*side,2.248f,.425f),tip=p+V(-1.83f*side,2.485f,-1.269f);
            Rod(Hazard,tail,tip,.11f);
            Rod(Hazard,tail+Y*.176f,tip+Y*.176f,.056f);
            for(int i=0;i<11;i++)
                Rod(Rust,Vector3.Lerp(tail,tip,i/11f),Vector3.Lerp(tail,tip,(i+1)/11f)+Y*.176f,.031f);
            Box(Slate,tail,.459f,.379f,.395f);
            Rod(Iron,tail,high,.024f);
            Rod(Iron,tip,high,.023f);
            Rod(Iron,tip,tip-Y*.976f,.014f);
            Spire(Hazard,tip-Y*1.055f,.084f,.053f,.104f,5);
            Box(Berry,high,.075f,.079f,.071f);
        }

        void Container(Vector3 p,int c,float w,float h,float d)
        {
            Box(c,p,w,h,d);
            for(int k=-3;k<=3;k++)
                Box(c,p+V(k*w*.127f,0,-d*.502f),w*.039f,h*.923f,.023f);
            Box(Snow,p+V(-w*.26f,h*.217f,-d*.527f),w*.197f,h*.184f,.017f);
            Box(Iron,p+Y*(h*.477f),w+.025f,.023f,d+.01f);
        }

        void Island(float x,float z,float w,float d)
        {
            Vector3 p=V(x,.204f,z);
            Footprint(p,w*.77f,d*.77f,Deck,true);
            Mound(0xebc683,0xebd5ab,p,w,d,.149f,.856f,.128f,24);
            Mound(0xebd5ab,0xf6e0b0,p+Y*.147f,w*.786f,d*.791f,.009f,.862f,.128f,24);
        }

        void Archipelago()
        {
            Activity(Plot(-1.96f,3.5f),Plot(.14f,12.793f),Plot(1.812f,9.524f),Plot(.24f,7.23f,.025f),
                Plot(-1.71f,11.489f),Plot(3.746f,9.956f),Plot(0,3),Plot(0,13));
            Island(-1.63f,3.59f,3.261f,1.802f);
            Island(-3.992f,10.031f,3.581f,2.261f);
            Island(2.982f,11.553f,3.294f,3.197f);
            Island(-1.316f,13.728f,2.743f,2.844f);
            Island(7.55f,3.55f,2.482f,1.93f);
            Island(-9.221f,6.912f,2.341f,3.319f);
            Island(10.11f,14.23f,4.619f,6.124f);
            // A timber causeway spans open water. The piers follow the island chain.
            Boardwalk(Plot(0,3.8f),Plot(0,13.816f),.94f);
            Boardwalk(Plot(-2.851f,10.011f,.006f),Plot(3.051f,10.011f,.006f),.731f);
            Boardwalk(Plot(0,4,.012f),Plot(3.3f,5.86f,.012f),.524f);
            for(int s=-1;s<=1;s+=2)
            {
                for(int j=0;j<9;j++)
                {
                    float x=s*(4.51f+j*1.129f),z=18+Range(-1,2.7f);
                    float h=Range(1.23f,3.74f);
                    Mound(j%3==0?0x61846e:0x507769,0x68a35d,V(x,.178f,z),Range(1.5f,2.77f),1.78f,h,.49f);
                }
            }
            for(int j=0;j<3;j++)
            {
                float x=-4.089f-j*1.136f;
                Hotel(Plot(x,9.53f+.397f*j),2.248f+j*.521f);
                Hotel(Plot(8.95f+j*1.352f,13.094f+j),3.411f-j*.73f);
            }
            for(int j=0;j<4;j++)Villa(Plot(-1.97f+j*1.312f,14.188f),1.02f,.915f,j%2+1,j<2?-1:1,false);
            for(int i=0;i<5;i++)
            {
                BeachSet(Plot(-1.12f-.624f*i,4.054f),i);
                BeachSet(Plot(1.814f+.658f*i,9.281f),i+1);
            }
            for(int i=0;i<7;i++)
            {
                Tree(-1.297f-i*.419f,2.821f+.237f*Mathf.Sin(i),Range(.961f,1.79f));
                Tree(4.979f+.233f*Mathf.Cos(i),10.175f+i*.481f,Range(1.14f,1.837f));
            }
            Grove(7.6f,3.84f,1.28f,.61f,8,.95f,1.8f);
            Grove(-9.241f,6.38f,1.1f,1.217f,8,.752f,2.127f);
            Grove(-2.55f,13.67f,.437f,1.21f,6,.844f,1.668f);
            Cast(Plot(-2.2f,8.85f),.91f,.86f,3.255f);
            Cast(Plot(2.51f,11.58f),1.88f,1.75f,2.694f);
            Spill(Plot(2.51f,10.71f),1.24f,.75f);
            Spill(Plot(-2.2f,8.38f),.94f,.78f);
            Solis();
            RacingCat(Signal,-1);
            train=Finish("Solis regatta • coral");
            RacingCat(Teal,1);
            sail=Finish("Solis regatta • turquoise");
        }

        void Hotel(Vector3 p,float h)
        {
            Cast(p,1.07f,1.17f,h);
            Box(Cream,p+Y*h*.5f,1.062f,h,1.141f);
            int floors=Mathf.CeilToInt(h/.43f);
            for(int j=0;j<floors;j++)
            {
                float y=h*j/floors;
                Vector3 deck=p+V(0,y,-.618f);
                Box(Snow,deck,1.112f,.054f,.377f);
                Box(j%3==1?RoomLight:BlueGlass,deck+Y*.197f,.881f,.307f,.054f);
                Box(Cobalt,deck+V(0,.162f,-.167f),1.081f,.029f,.036f);
                for(int k=-2;k<=2;k++)
                    Box(Snow,deck+V(k*.238f,.083f,-.166f),.019f,.161f,.021f);
            }
            Box(Cobalt,p+Y*h,1.115f,.079f,1.245f);
            Box(Snow,p+Y*(h+.065f),1.191f,.058f,1.299f);
        }

        void Boardwalk(Vector3 a,Vector3 b,float width)
        {
            Vector3 right=Vector3.Cross(Y,b-a).normalized;
            ShoreLine(a,b,width*.35f,Deck);
            int n=Mathf.CeilToInt(Vector3.Distance(a,b)/.16f);
            for(int i=0;i<n;i++)
            {
                Vector3 p=Vector3.Lerp(a,b,i/(float)n),q=Vector3.Lerp(a,b,(i+.975f)/n);
                Lane(p+Y*.014f,q+Y*.014f,width,i%3==0?0xc58b5e:0xa8724e);
                if(i%6!=0)continue;
                for(int s=-1;s<=1;s+=2)
                {
                    Vector3 pile=p+right*(s*.45f*width);
                    Spire(Timber,pile-Y*.163f,.036f,.029f,.377f,6);
                    Spire(WindowGold,pile+Y*.214f,.033f,.033f,.029f,6);
                    Spill(pile,.43f,.39f);
                    if(i+6<n)Rod(Oak,pile+Y*.178f,pile+Y*.178f+(b-a)*6/n,.024f);
                }
            }
            for(int s=-1;s<=1;s+=2)Rod(Timber,a+right*s*width*.334f-Y*.021f,b+right*s*width*.334f-Y*.021f,.064f);
        }

        void BeachSet(Vector3 p,int i)
        {
            Spire(Timber,p,.014f,.012f,.486f);
            for(int j=0;j<12;j++)
            {
                Vector3 a=p+Y*.372f+Ring(j*.523599f)*.289f;
                Vector3 b=p+Y*.372f+Ring((j+1)*.523599f)*.289f;
                int c=j%2==0?Snow:i%2==0?Coral:Azure;
                Triangle(c,a,b,p+Y*.51f);
                Triangle(c,b,a,p+Y*.51f);
                Quad(c,a-Y*.035f,b-Y*.035f,b,a);
            }
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 seat=p+V(.133f*s,.093f,-.145f);
                Box(Snow,seat,.159f,.029f,.28f);
                Box(Azure,seat+Y*.021f,.107f,.017f,.259f);
                Rod(Snow,seat-Z*.139f-Y*.067f,seat+Z*.168f+Y*.132f,.021f);
            }
            Cast(p,.421f,.446f,.462f,.88f);
        }

        void ForestLake()
        {
            Activity(Plot(-.32f,3.34f),Plot(-.226f,12.73f),Plot(1.919f,6.491f),Plot(4.41f,7.93f),
                Plot(-1.952f,3.218f),Plot(2.185f,9.413f),Plot(4.222f,2.07f,.022f),Plot(4.222f,15.48f,.022f));
            // An inlet to the right reaches the mill via the log boom on the west.
            Pool(River,Plot(1.457f,4.314f),2.18f,2.391f,0x92745c);
            Pool(River,Plot(-1.744f,6.454f,.001f),3.474f,1.765f,0x766a56);
            Lane(serviceStart-Y*.014f,serviceEnd-Y*.014f,.827f,0x9e8367);
            Lane(Plot(-.068f,8.87f,.007f),Plot(-.14f,15.69f,.007f),.679f,0x997e6c);
            Lane(Plot(0,12.775f,.008f),Plot(4.318f,12.775f,.008f),.667f,0x997e6c);
            for(int j=0;j<9;j++)
            {
                float z=2.482f+1.548f*j;
                if(j%2==1)Pole(Plot(4.82f,z));
                if(j>2 && j<7)House(Plot(6.09f,z),1.12f,1.15f,2,1,j==4);
            }
            Boardwalk(Plot(.073f,3.769f,.042f),Plot(.073f,8.664f,.042f),.646f);
            Boardwalk(Plot(1.917f,5.439f,.044f),Plot(1.917f,7.328f,.044f),.806f);
            for(int k=0;k<3;k++)Boardwalk(Plot(1.9f+k*.462f,6.949f,.037f),Plot(1.9f+k*.462f,7.818f,.037f),.367f);
            for(int i=0;i<32;i++)
            {
                float z=Range(2.91f,5.76f),x=3.333f+.11f*Mathf.Sin(i);
                Spire(0x35786b,V(x,.377f,z),.023f,.009f,Range(.13f,.417f),4);
            }
            Grove(-4.623f,9.69f,1.655f,1.237f,18,.91f,2.071f);
            Grove(-3.596f,3.381f,.696f,1.221f,9,.78f,1.51f);
            Grove(2.623f,8.337f,.771f,.397f,6,.87f,1.359f);
            for(int s=-1;s<=1;s+=2)
            {
                Grove(9.23f*s,8.581f,2.64f,5.433f,12,1.05f,2.47f);
                for(int i=0;i<5;i++)
                {
                    float x=s*(2.18f+2.335f*i),z=18.156f+Range(-.691f,1.223f),h=Range(1.055f,2.038f);
                    Mound(0x597465,0x517a4f,Plot(x,z),2.62f,2.284f,h,.627f);
                    for(int j=0;j<9;j++)
                        Spire(j%3==1?0x215b59:0x35786b,Plot(x+Range(-1,1),z+Range(-1,1),h-.042f),
                              Range(.204f,.385f),0,Range(.734f,2.211f),7);
                }
            }
            for(int k=0;k<4;k++)House(Plot(-1.78f-1.583f*k,13.127f),1.15f,1.229f,2,-1,k==0);
            for(int k=0;k<3;k++)House(Plot(1.624f+1.186f*k,14.539f),.963f,.968f,2,1,false);
            for(int j=0;j<4;j++)
                for(int k=0;k<5-j;k++)
                {
                    Vector3 end=Plot(-3.214f+.167f*k+j*.084f,2.382f,.084f+j*.147f);
                    Rod(Timber,end,end+Z*.47f,.14f);
                    Disc(0xe4b374,end-Z*.013f,-Z,.078f,8);
                    Disc(0xa36747,end-Z*.018f,-Z,.038f,8);
                }
            LoggingYard();
            Finish("Woodland roads, timber stand and foothills");
            Borov();
            train=mountainTrain;
            for(int i=-2;i<=2;i++)
            {
                Vector3 log=V(0,.043f,i*.124f);
                Rod(Timber,log-X*.536f,log+X*.536f,.118f);
                Disc(0xe5ae75,log+X*.54f,X,.062f,7);
            }
            for(int s=-1;s<=1;s+=2)Box(Iron,X*(s*.34f)+Y*.107f,.044f,.039f,.615f);
            motionA=Finish("Log boom");
        }
    }
}
