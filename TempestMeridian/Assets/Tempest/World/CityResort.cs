using UnityEngine;

namespace Tempest
{
    public sealed partial class CityView
    {
        static float SkiRise(float z)=>Mathf.Clamp(z-11.141f,0,14)*.448f;
        static Vector3 Slope(float x,float z,float offset=0)=>Plot(x,z,SkiRise(z)+offset);
        static Vector3 SkiCable(float t)=>Vector3.Lerp(Plot(2.274f,6.682f,2.139f),Plot(-3.531f,22.857f,6.386f),t);

        void AlpineResort()
        {
            Activity(Plot(-1.912f,3.151f),Plot(-.777f,10.943f),Plot(2.15f,6.128f),Plot(-.531f,5.113f),
                Plot(-2.436f,7.175f),Plot(4.128f,9.646f),Plot(-8.65f,5.095f,.023f),Plot(8.65f,5.095f,.023f));
            Lane(serviceStart-Y*.014f,serviceEnd-Y*.014f,.804f,0x84959d);
            Lane(Plot(-2.17f,2.16f,.007f),Plot(.244f,10.923f,.007f),.612f,0xc0ced2);
            Pool(AlpineBay,Plot(2.237f,3.163f),1.574f,1.144f,0xf6faff);
            for(int i=0;i<16;i++)
            {
                float a=i*Mathf.PI/8,b=(i+1)*Mathf.PI/8;
                Vector3 Point(float u)=>Plot(2.237f+Mathf.Sin(u)*1.604f,3.163f+Mathf.Cos(u)*1.171f,.119f);
                Box(Oak,Point(a)-Y*.051f,.031f,.152f,.032f);
                Rod(Timber,Point(a),Point(b),.025f);
            }
            // The central piste rises from the village edge, widening towards the ridge.
            Vector3 foot=Slope(0,11.141f),summit=Slope(0,25.141f);
            Lane(foot,summit,19.84f,0xb6d5e5);
            Lane(foot+Y*.006f,summit+Y*.006f,7.945f,Snow);
            Box(Ice,summit-Y*3.114f,19.84f,6.219f,.215f);
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 edge=foot+X*s*9.92f,tip=summit+X*s*9.92f;
                if(s<0)Triangle(FrostBlue,edge,edge+Z*14,tip);
                else Triangle(FrostBlue,edge,tip,edge+Z*14);
                for(int j=0;j<7;j++)
                {
                    float z=12.02f+j*1.889f;
                    Vector3 flag=Slope(s*(1.576f+Mathf.Sin(j*1.56f)*.581f),z);
                    Rod(Iron,flag,flag+Y*.586f,.014f);
                    Box(s>0?Signal:Azure,flag+V(s*.129f,.443f,0),.253f,.175f,.012f);
                    for(int k=0;k<4;k++)
                    {
                        Vector3 tree=Slope(s*Range(4.2f,9.1f),z+Range(-.723f,.812f),-.153f);
                        float h=Range(1.379f,2.769f);
                        Spire(0x215b59,tree,.492f,0,h,7);
                        Spire(0xcedfe4,tree+Y*h*.453f,.329f,0,h*.633f,7);
                    }
                }
                for(int j=0;j<5;j++)
                    Mound(0xa6c2d4,Snow,Plot(s*10.71f,9.927f+j*3.282f),3.7f,4.987f,2.551f+j*1.5f,.39f,.219f,12);
            }
            for(int j=-4;j<=4;j++)
            {
                Vector3 a=Slope(j*.816f,11.149f,.014f);
                for(int k=1;k<=10;k++)
                {
                    Vector3 b=Slope(j*.816f+.382f*Mathf.Sin(k*.848f+j),11.149f+k*1.364f,.014f);
                    Lane(a,b,.037f,0xd1e4ee);
                    a=b;
                }
            }
            // A pair of passenger cabins counterbalance each other on the incline.
            for(int j=-1;j<=1;j+=2)
                Rod(Steel,SkiCable(0)+X*j*.287f,SkiCable(1)+X*j*.287f,.021f);
            for(int j=0;j<5;j++)
            {
                Vector3 top=SkiCable(j*.25f),basePoint=Slope(top.x,top.z,-.017f);
                Rod(Steel,basePoint,top,.131f);
                Box(Iron,top,.989f,.139f,.142f);
                Box(Hazard,top+Y*.083f,.654f,.051f,.161f);
                Box(Berry,top+X*.476f,.071f,.058f,.07f);
                for(int i=0;i<6;i++)Box(Nickel,basePoint+Y*(.109f+.111f*i)-Z*.08f,.18f,.016f,.033f);
                Cast(basePoint,.133f,.149f,Mathf.Max(.12f,top.y-basePoint.y));
            }
            for(int s=-1;s<=1;s+=2)
            {
                for(int j=0;j<5;j++)
                {
                    float x=s*(4.613f+1.441f*j);
                    House(Plot(x,j%2==0?7.334f:8.973f),1.237f,1.339f,2+j%2,s,j<3);
                    Tree(x-.459f,6.212f,Range(.994f,1.677f));
                    Tree(x+.548f,9.952f,Range(1.147f,2.192f));
                }
            }
            House(Plot(-3.771f,9.672f),1.715f,1.331f,3,-1,true);
            ClockTower(Plot(-1.959f,9.855f));
            House(Plot(3.564f,7.461f),1.399f,1.547f,2,1,true);
            Grove(-4.614f,3.083f,1.815f,.738f,8,.753f,1.822f);
            Grove(6.983f,3.238f,2.989f,.738f,11,.85f,1.794f);
            SkiHire();
            for(int i=-2;i<=2;i++)
            {
                Vector3 p=Plot(-1.922f+i*.096f,3.032f);
                Spire(i%2==0?Signal:Azure,p,.023f,.018f,.286f,7);
                Box(Iron,p+Y*.289f,.069f,.032f,.071f);
            }
            for(int i=-2;i<=2;i++) Pole(Plot(3.39f*i+.878f,5.657f));
            Finish("Slalom village and chairlift");
            for(int i=0;i<2;i++)
            {
                Box(Steel,-Y*.137f,.037f,.275f,.044f);
                Box(i==0?Signal:Azure,-Y*.478f,.655f,.396f,.576f);
                Box(BlueGlass,-Y*.426f,.678f,.213f,.592f);
                Box(Snow,-Y*.311f,.693f,.044f,.621f);
                for(int j=-1;j<=1;j+=2)
                    Box(Iron,V(.126f*j,-.424f,0),.024f,.237f,.605f);
                Box(Iron,-Y*.686f,.678f,.053f,.586f);
                Box(WindowGold,V(0,-.601f,-.292f),.303f,.029f,.018f);
                if(i==0)train=Finish("Ascent gondola");else motionA=Finish("Return gondola");
            }
            for(int i=-1;i<=1;i++)
            {
                Vector3 p=V(i*.542f,.03f,0);
                Person(p,i==0?Signal:i==-1?Teal:Hazard);
                for(int j=-1;j<=1;j+=2)
                {
                    Box(Iron,p+V(.041f*j,0,0),.027f,.022f,.381f);
                    Rod(Nickel,p+V(.056f*j,.171f,-.06f),p+V(.103f*j,0,.171f),.012f);
                }
            }
            motionB=Finish("Slalom skiers");
            for(int j=0;j<36;j++)
            {
                Vector3 p=V(Range(-2.17f,2.17f),Range(-.237f,.114f),Range(-.562f,.421f));
                Mound(j%3==0?Ice:Snow,Snow,p,Range(.242f,.635f),Range(.279f,.567f),Range(.434f,1.055f),.613f,.149f,6);
            }
            snowSlide=Finish("Travelling snow slab");
            Show(snowSlide,false);
        }

        void ResortMotion(float dt)
        {
            float u=.5f+.5f*Mathf.Sin(electricTime*.24f);
            train.localPosition=SkiCable(u)-X*.287f;
            motionA.localPosition=SkiCable(1-u)+X*.287f;
            train.localRotation=Quaternion.Euler(0,-20,Mathf.Sin(gust)*3);
            motionA.localRotation=Quaternion.Euler(0,-20,Mathf.Sin(gust+.91f)*3);
            float slopeZ=24.51f-Mathf.Repeat(time*1.899f,12.969f);
            motionB.localPosition=Slope(.625f*Mathf.Sin(slopeZ*1.213f),slopeZ,.038f);
            motionB.localRotation=Quaternion.Euler(-22,-29*Mathf.Cos(slopeZ*1.213f),0);
            bool avalanche=front!=null && (front.SnowAt(-3.5f,17.4f)>.18f ||
                front.SnowCoverAt(-3.5f,17.4f)>.23f) && front.WindAt(-3.5f,17.4f)>.311f;
            if(avalanche || slideAge>0)slideAge=Mathf.Repeat(slideAge+dt,7.5f);
            if(!avalanche && slideAge>5.6f)slideAge=0;
            bool falling=slideAge>.02f && slideAge<5.4f;
            Show(snowSlide,falling);
            Show(motionB,!falling);
            if(!falling)return;
            float t=slideAge/5.4f;
            float z=24.18f-12.969f*t*t;
            snowSlide.localPosition=Slope(-1.41f+1.577f*t,z);
            snowSlide.localScale=V(.25f+1.14f*t,Mathf.Min(1,Mathf.Sin(t*Mathf.PI)*2),.981f+t);
        }

        void Nova()
        {
            Activity(Plot(-1.731f,3.019f),Plot(-.14f,13.176f),Plot(1.479f,6.381f),Plot(2.17f,8.371f),
                Plot(-2.659f,5.688f),Plot(-2.366f,11.341f),Plot(2.14f,1.813f,.022f),Plot(2.14f,21.187f,.022f));
            Lane(Plot(2.422f,1.628f,.007f),Plot(2.422f,23.114f,.007f),1.688f,Asphalt,true);
            Lane(Plot(-14,6.84f,.009f),Plot(14,6.84f,.009f),1.032f,Road,true);
            Lane(Plot(-10,14.234f,.009f),Plot(12.611f,14.234f,.009f),1.199f,Road,true);
            Lane(Plot(-13.417f,3.409f,.008f),Plot(.559f,19.211f,.008f),1.064f,Asphalt,true);
            for(int i=0;i<11;i++)
            {
                for(int j=0;j<2;j++)
                {
                    float z=6.136f+j*1.417f;
                    Patch(Snow,Plot(1.676f+i*.148f,z,.015f),.073f,.26f);
                }
                if(i%2==0)
                {
                    Pole(Plot(1.414f,1.958f+i*1.739f),IceLED);
                    Pole(Plot(3.442f,1.958f+i*1.739f),IceLED);
                }
            }
            // Stepped glass blocks and roof-mounted antennae flank the transit corridor.
            for(int s=-1;s<=1;s+=2)
            {
                for(int row=0;row<5;row++)
                {
                    float z=3.294f+4.409f*row;
                    for(int j=0;j<5;j++)
                    {
                        float x=s*(4.591f+j*2.091f);
                        if(s==-1 && Mathf.Abs((x+13.417f)*1.131f+3.409f-z)<1.879f)continue;
                        float h=Range(2.37f,5.91f)*(row==0?.63f:1)+j*.16f+row*.36f;
                        if(row==2 && j==0)continue;
                        Tower(Plot(x,z+Range(-.286f,.293f)),Range(1.335f,1.801f),Range(1.291f,1.747f),h,s,j==0 && row<3);
                    }
                }
                Finish(s==1?"Corporate terraces":"Western towers");
            }
            Mound(0x54755b,Turf,Plot(-1.742f,3.142f),1.542f,1.384f,.014f,.928f);
            for(int j=0;j<6;j++)
                Tree(-2.841f+.419f*j,2.483f+Mathf.Sin(j)*.123f,Range(.49f,1.07f));
            for(int j=0;j<4;j++)
                Tower(Plot(-3.46f+j*1.751f,17.392f+(j%2)),1.471f,1.234f,4.02f+j*.97f,j<2?-1:1,false);
            for(int j=0;j<6;j++)
            {
                Vector3 foot=Plot(-9.948f+j*4.23f,12.85f);
                Box(Steel,foot+Y*1.23f,.289f,2.46f,.497f);
                for(int s=-1;s<=1;s+=2)Rod(Nickel,foot+Y*1.793f,foot+V(s*.807f,2.423f,0),.121f);
                Cast(foot,.398f,.599f,2.563f);
            }
            Box(Iron,V(0,2.883f,12.85f),27,.223f,.847f);
            Box(IceLED,V(0,2.915f,12.418f),27,.053f,.025f);
            for(int s=-1;s<=1;s+=2)Box(Steel,V(0,3.013f,12.85f+s*.19f),27,.047f,.052f);
            Cast(Plot(-2.34f,8.98f),1.088f,1.089f,3.513f);
            Cast(Plot(4.391f,10.362f),1.636f,1.157f,5.38f);
            Terminal();
            Skyline();
            for(int i=-1;i<=1;i++)
            {
                Vector3 p=V(i*1.613f,.293f,0);
                Box(Iron,p-Y*.238f,1.46f,.113f,.469f);
                Box(Snow,p,1.568f,.421f,.566f);
                Box(BlueGlass,p+Y*.032f,1.583f,.207f,.573f);
                Box(IceLED,p-Y*.127f,1.581f,.032f,.582f);
                for(int j=-3;j<=3;j++)
                {
                    Box(Iron,p+V(.212f*j,.027f,0),.027f,.233f,.582f);
                    if(j%3==1)Box(WindowGold,p+V(.212f*j-.09f,.018f,0),.113f,.119f,.579f);
                }
                Box(Steel,p+Y*.244f,1.225f,.084f,.471f);
            }
            train=Finish("Nova orbital metro");
        }
    }
}
