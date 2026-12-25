using UnityEngine;

namespace Tempest
{
    public sealed partial class CityView
    {
        const int Iron=0x203841,Blacktop=0x273440,Nickel=0x9caab0,Oak=0x995f3e;
        Transform redStop,greenGo;
        float pulseTime,previousPulse;

        void Promenade()
        {
            DistrictCharacter();
            // Restrict close detail to the two principal walking routes.
            for(int s=-1;s<=1;s+=2)
            {
                for(int j=0;j<2;j++)
                {
                    float z=j==0?5.813f:7.651f;
                    Vector3 p=V(s*.958f,Ground,z);
                    Box(Iron,p+Y*.154f,.119f,.304f,.125f);
                    Box(Brass,p+Y*.276f,.136f,.031f,.136f);
                    Box(Iron,p+Y*.317f,.147f,.047f,.141f);
                    Box(city==2?IceLED:Glimmer,p+Y*.381f,.073f,.09f,.076f);
                    Box(Iron,p+Y*.429f,.11f,.026f,.111f);
                    Spill(p,.54f,.91f);
                    Cast(p,.11f,.11f,.435f);
                }
                for(int j=0;j<8;j++)
                {
                    Vector3 a=V(.968f*s,.413f,5.804f+j*.225f);
                    Rod(Iron,a,a+V(0,.097f,.214f),.011f);
                    Rod(Iron,a+Y*.097f,a+Z*.214f,.011f);
                }
                Box(Oak,V(s*.961f,.557f,Canal),.056f,.036f,1.96f);
                Box(Iron,V(s*.975f,.378f,Canal),.066f,.045f,1.966f);
                Box(Brass,V(.586f*s,.365f,Canal),.011f,.006f,2.025f);
                // Mooring rings, ladders and black rubber fenders along the stone quay.
                for(int j=0;j<17;j++)
                {
                    Vector3 p=V(s*(1.217f+.414f*j),Ground,7.708f);
                    Box(j%3==0?0xb5ab9d:PaleStone,p-Y*.043f,.408f,.091f,.123f);
                    if(j%3!=0)continue;
                    Box(Iron,p+Y*.018f,.154f,.036f,.152f);
                    Spire(Iron,p+Y*.032f,.037f,.043f,.071f);
                    Spire(Brass,p+Y*.098f,.061f,.067f,.028f);
                    Disc(Blacktop,p+V(0,-.093f,-.079f),-Z,.085f);
                    Disc(0x756451,p+V(0,-.093f,-.083f),-Z,.047f);
                }
                for(int j=-1;j<=1;j+=2)
                {
                    float x=s*2.761f+j*.114f;
                    Rod(Nickel,V(x,.196f,7.58f),V(x,.491f,7.58f),.024f);
                    Rod(Nickel,V(x,.491f,7.58f),V(x,.491f,7.82f),.024f);
                    Rod(Nickel,V(x,.491f,7.82f),V(x,.36f,7.82f),.024f);
                }
                for(int j=0;j<3;j++)
                    Box(Nickel,V(s*2.761f,.305f+j*.065f,7.58f),.238f,.017f,.02f);
                // Road studs and wayfinding arrows.
                for(int j=0;j<23;j++)
                {
                    float z=1.928f+j*.488f;
                    if(z>4.22f && z<5.91f)continue;
                    Patch(j%4==0?Glimmer:0xd9cdad,V(s*.569f,.369f,z),.015f,.236f);
                }
                Vector3 marker=V(.288f*s,.367f,s>0?8.638f:9.537f);
                Patch(0xb7bdba,marker,.052f,.322f);
                Triangle(0xb7bdba,marker+V(-.131f*s,0,.136f*s),marker+Z*(.36f*s),marker+V(.131f*s,0,.136f*s));
                for(int j=0;j<7;j++)
                    Patch(0xd0cec0,V((j-3)*.17f,.368f,10.36f+s*.114f),.091f,.205f);
                Box(0xc3b494,V(1.184f*s,.364f,11.353f),.424f,.008f,6.795f);

                for(int j=0;j<2;j++)
                {
                    Vector3 bed=V(1.139f*s,.365f,8.394f+2.89f*j);
                    Spire(Iron,bed,.182f,.2f,.055f,10);
                    Spire(Soil,bed+Y*.055f,.179f,.178f,.014f,10);
                    for(int k=0;k<8;k++)
                    {
                        Vector3 herb=bed+Y*.062f+Ring(k*.7854f)*.139f;
                        Spire(0x368559,herb,.059f,.041f,.079f,5);
                        Spire(k%3==0?Yellow:0xdb5a61,herb+Y*.078f,.025f,.018f,.046f,5);
                    }
                }
                // Sign with a white walking figure and crosswalk.
                Vector3 crossing=V(s*1.013f,Ground,s<0?10.671f:10.043f);
                Spire(Steel,crossing,.016f,.012f,.619f);
                Cast(crossing,.098f,.065f,.71f,.89f);
                Vector3 sign=crossing+Y*.596f;
                Box(Nickel,sign,.216f,.212f,.032f);
                Box(Cobalt,sign-Z*.017f,.197f,.194f,.014f);
                sign-=Z*.027f;
                Triangle(Snow,sign+V(-.088f,-.07f,0),sign+Y*.086f,sign+V(.088f,-.07f,0));
                sign-=Z*.008f;
                Disc(Iron,sign+Y*.024f,-Z,.013f,7);
                Rod(Iron,sign+Y*.012f,sign-Y*.029f,.015f);
                Rod(Iron,sign-Y*.024f,sign+V(.025f,-.053f,0),.011f);
                Rod(Iron,sign-Y*.024f,sign+V(-.025f,-.053f,0),.011f);

                // Tram interlock signals face approaching traffic, clear of the track.
                Vector3 signal=V(s*1.034f,.385f,s<0?5.605f:4.39f);
                Spire(Iron,signal,.037f,.017f,.474f);
                Box(Blacktop,signal+Y*.536f,.133f,.253f,.087f);
                for(int k=-1;k<=1;k+=2)
                    Disc(Slate,signal+V(0,.535f+.054f*k,-.045f),-Z,.038f);
                for(int j=0;j<=4;j++)
                {
                    Vector3 bolt=V(1.7f*s+j*1.86f*s,.96f,4.58f);
                    Rod(Steel,bolt-Y*.13f,bolt+Z*.236f+Y*.033f,.017f);
                    Box(Brass,bolt-Y*.476f,.056f,.094f,.055f);
                    Box(Iron,bolt-Y*.529f,.081f,.127f,.082f);
                    Cast(bolt,.046f,.046f,.69f,.5f);
                }
            }
            Box(InkBlue,V(0,1.043f,Rail),27.8f,.007f,.007f);
            for(int j=-5;j<=5;j++)
                Box(Steel,V(j*1.86f,1.017f,Rail),.008f,.058f,.008f);
            for(int j=0;j<6;j++)
            {
                Vector3 p=V((j-2.5f)*.276f,.364f,11.983f);
                Spire(Iron,p,.031f,.028f,.154f);
                Spire(Brass,p+Y*.11f,.033f,.033f,.028f);
                Spire(IceLED,p+Y*.151f,.029f,.024f,.024f);
            }
            Spill(V(0,.4f,12.67f),1.67f,.57f);
            Finish("Quay ironwork and pedestrian crossings");
            for(int colour=0;colour<=1;colour++)
            {
                for(int s=-1;s<=1;s+=2)
                {
                    Vector3 light=V(s*1.034f,.92f+(colour==0?.054f:-.054f),s<0?5.554f:4.339f);
                    Disc(colour==0?Berry:IceLED,light,-Z,.034f,10);
                }
                if(colour==0)redStop=Finish("Tram crossing closed");
                else greenGo=Finish("Tram crossing open");
            }
        }

        void Arcade(Vector3 p,float w,float d,int side,int floors,float storey,int trim)
        {
            // Timber fascia, projecting masonry, casement depth and shop lanterns.
            Vector3 face=p-Z*(d*.5f);
            int stone=city==4 || city==1?Timber:city==3?Snow:Chalk;
            float h=floors*storey;
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 corner=face+X*(s*(w*.5f-.039f));
                Box(stone,corner+Y*(.5f*h),.076f,h,.045f);
                for(int k=0;k<floors;k++)
                {
                    Vector3 point=corner+Y*(k*storey+.062f);
                    Box(stone,point,.115f,.065f,.055f);
                    Box(0x867869,point-Y*.039f,.113f,.01f,.052f);
                }
                Vector3 step=face+V(.187f*s,.057f,-.073f);
                Box(Oak,step,.082f,.11f,.095f);
                Spire(0x368559,step+Y*.046f,.062f,.016f,.164f,6);
            }
            Box(stone,face+V(0,.024f,-.047f),.29f,.048f,.104f);
            Vector3 sideDoor=p-X*(side*(w*.5f+.09f));
            Box(stone,sideDoor+Y*.018f,.201f,.036f,.279f);
            Box(Iron,sideDoor+V(0,.324f,-.184f),.189f,.021f,.02f);
            Box(WindowGold,sideDoor+V(-.079f*side,.266f,-.184f),.046f,.084f,.053f);
            if(city!=1 && city!=4 && floors>1)
            {
                Vector3 balcony=face+V(0,storey-.012f,-.093f);
                Box(Iron,balcony,.475f,.034f,.202f);
                Box(trim,balcony+V(0,.134f,-.086f),.466f,.018f,.017f);
                for(int k=-3;k<=3;k++)
                    Box(Iron,balcony+V(.075f*k,.072f,-.086f),.012f,.133f,.012f);
            }
            if(city==1 || city==4)
            {
                for(int k=-1;k<=1;k++)
                {
                    float x=w*.399f*k;
                    Box(0x5d4034,face+V(x,h*.5f,0),.036f,h,.078f);
                }
            }
            if(Mathf.Abs(p.x)>2.7f || p.z>12) return;
            Vector3 sign=face+V(-side*(w*.5f+.104f),.557f,.12f);
            Box(Iron,sign+Y*.133f,.304f,.021f,.038f);
            Box(Iron,sign,.225f,.182f,.067f);
            int back=city==2?IceLED:WindowGold;
            Disc(trim,sign-Z*.036f,-Z,.082f,12);
            // A cup with a fine handle, clearly readable from the bridge.
            Box(back,sign-Z*.04f,.072f,.053f,.009f);
            Box(back,sign+V(0,-.043f,-.041f),.104f,.011f,.012f);
            Disc(back,sign+V(.042f,.006f,-.04f),-Z,.023f,8);
            Disc(trim,sign+V(.042f,.006f,-.044f),-Z,.012f,8);
            for(int k=-1;k<=1;k+=2)
                Box(back,sign+V(.014f*k,.047f,-.04f),.008f,.024f,.009f);
        }

        void StreetPulse(float dt)
        {
            bool closed=Mathf.Abs(train.localPosition.x)<1.93f;
            Show(redStop,closed && power>0 && !front.Blackout);
            Show(greenGo,!closed && power>0 && !front.Blackout);
            if(front.Burst>0 && previousPulse<=0)pulseTime=0;
            if(front.Burst>0 || previousPulse>0)
            {
                pulseTime+=dt;
                paint.SetVector("_Pulse",new Vector4(front.Center.x,front.Center.y,pulseTime*3.77f,front.Burst));
            }
            previousPulse=front.Burst;
        }
    }
}
