using UnityEngine;

namespace Tempest
{
    public sealed partial class CityView
    {
        void LocalDetails()
        {
            switch(city)
            {
                case 1: CourseMarkers();break;
                case 2: TransitPlaza();break;
                case 3: SailingSchool();break;
                case 4: FishingLanding();break;
                case 5: Pasture();break;
                case 6: Caravan();break;
                case 7: CastingLine();break;
                case 8: IceField();break;
                case 9: LavaStation();break;
            }
        }

        void CourseMarkers()
        {
            // Netted catch fences and padded supports mark the end of the piste.
            for(int s=-1;s<=1;s+=2)
            {
                for(int j=0;j<20;j++)
                {
                    Vector3 a=Slope(s*(3.401f+.284f*Mathf.Sin(j*.311f)),11.639f+j*.613f,.008f);
                    Vector3 b=Slope(s*(3.401f+.284f*Mathf.Sin((j+1)*.311f)),11.639f+(j+1)*.613f,.008f);
                    Rod(Iron,a,a+Y*.347f,.019f);
                    Rod(j%3==0?Snow:Coral,a+Y*.026f,a+Y*.286f,.035f);
                    Rod(Signal,a+Y*.274f,b+Y*.274f,.021f);
                    Rod(Coral,a+Y*.063f,b+Y*.063f,.014f);
                    if(j%2==0)Rod(Coral,a+Y*.274f,b+Y*.067f,.011f);
                    else Rod(Coral,a+Y*.067f,b+Y*.274f,.011f);
                }
                Vector3 p=Plot(s*1.467f,11.43f,.125f);
                Box(s<0?Azure:Signal,p+Y*.521f,.189f,1.046f,.224f);
                Box(Snow,p+Y*.888f,.196f,.173f,.229f);
                Box(Iron,p+Y*1.227f,.104f,.507f,.106f);
                Cast(p,.203f,.241f,1.317f);
                for(int j=0;j<6;j++)
                {
                    Vector3 lodge=Plot(s*(2.713f+j*1.162f),11.023f-.665f*(j%2));
                    Spire(0x215b59,lodge,.321f,0,1.16f,7);
                    Spire(Ice,lodge+Y*.493f,.278f,0,.81f,7);
                }
            }
            Vector3 gate=Plot(0,11.433f,1.414f);
            Box(Iron,gate,3.126f,.241f,.194f);
            for(int i=0;i<20;i++)
            for(int j=0;j<2;j++)
            {
                int c=(i+j)%2==0?Snow:InkBlue;
                Box(c,gate+V((i-9.5f)*.139f,(j-.5f)*.096f,-.103f),.138f,.095f,.023f);
            }
            // Hydraulic snow cannon and two small sleds near the chalet.
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 p=Plot(s*2.88f,10.719f);
                Box(Iron,p+Y*.093f,.376f,.17f,.426f);
                Spire(Hazard,p+Y*.178f,.092f,.074f,.334f);
                Box(Brass,p+Y*.553f,.441f,.395f,.469f);
                Disc(Iron,p+V(0,.553f,-.238f),-Z,.212f,13);
                Disc(Nickel,p+V(0,.553f,-.251f),-Z,.144f,12);
                Disc(Slate,p+V(0,.553f,-.257f),-Z,.112f,10);
            }
        }

        void TransitPlaza()
        {
            // A recessed transit hall under the elevated line and a public plaza.
            Vector3 center=Plot(-.314f,15.711f);
            Box(Iron,center+Y*.47f,3.468f,.938f,1.421f);
            Box(BlueGlass,center+Y*.698f,3.487f,.422f,1.44f);
            Box(Nickel,center+Y*.963f,3.749f,.119f,1.618f);
            Box(IceLED,center+V(0,.921f,-.816f),3.676f,.035f,.023f);
            for(int k=-3;k<=3;k++)
                Box(k%2==0?IceLED:Steel,center+V(k*.497f,.489f,-.736f),.039f,.891f,.033f);
            // Live departure markers above the turnstiles.
            for(int i=0;i<3;i++)
            {
                Vector3 p=Plot(-.152f+.386f*i,13.473f);
                Box(Steel,p+Y*.113f,.147f,.226f,.412f);
                Box(Glimmer,p+V(0,.241f,-.137f),.081f,.041f,.131f);
            }
            for(int k=0;k<2;k++)
            {
                Vector3 p=Plot(-1.589f+k*2.745f,12.715f);
                Box(Iron,p+Y*.532f,.099f,1.064f,.122f);
                Box(BlueGlass,p+Y*1.049f,.584f,.781f,.137f);
                for(int j=0;j<5;j++)
                    Box(j==0 || j==4?IceLED:WindowGold,p+V(-.047f,1.269f-.115f*j,-.076f),.356f,.036f,.027f);
                Cast(p,.403f,.149f,1.381f);
                Spill(p,.677f,.91f);
            }
            for(int i=-1;i<=1;i+=2)
            {
                Vector3 p=Plot(i<0?-1.625f:1.04f,9.653f);
                Box(Iron,p+Y*.083f,.482f,.166f,2.371f);
                Box(Turf,p+Y*.175f,.436f,.026f,2.206f);
                for(int j=0;j<4;j++)Tree(p.x,p.z-.911f+.61f*j,.677f+.237f*(j%2),.189f);
            }
            for(int k=-2;k<=2;k++)
            {
                Vector3 seat=Plot(k*.646f,11.203f);
                Patch(k%2==0?Nickel:Steel,seat+Y*.017f,.585f,.69f);
                Box(IceLED,seat+V(0,.023f,.333f),.553f,.009f,.023f);
            }
            // The urban lake sector is a circular reflecting basin.
            Spire(Iron,Plot(1.038f,3),.618f,.607f,.168f,20);
            Finish("Reflecting basin and benches");
            Spire(DeepBay,Plot(1.038f,3,.169f),.585f,.585f,.016f,20);
            for(int i=0;i<8;i++)
            {
                Vector3 a=Plot(1.038f,3,.183f)+Ring(i*.785398f)*.521f;
                Rod(0x83dbe8,a,Plot(1.038f,3,.39f),.017f);
            }
            jets=Finish("Nova fountain jets");
        }

        void SailingSchool()
        {
            // Flagged moorings frame the race without crossing the racing line.
            for(int s=-1;s<=1;s+=2)
                for(int j=0;j<4;j++)
                {
                    Vector3 p=V(s*(1.638f+1.949f*j),.206f,s>0?7.469f:5.64f);
                    Spire(Signal,p,.107f,.081f,.198f);
                    Spire(Snow,p+Y*.11f,.097f,.088f,.061f);
                    Rod(Timber,p+Y*.198f,p+Y*.473f,.014f);
                    Vector3 a=p+Y*.467f,b=a+X*.167f-Y*.063f,c=a-Y*.126f;
                    Triangle(Brass,a,b,c);
                    Triangle(Brass,c,b,a);
                }
            for(int j=0;j<4;j++)
            {
                Vector3 p=Plot(-1.142f-.203f*j,9.524f);
                Vector3 axis=V(-.239f,1,0).normalized;
                Block(j%2==0?Azure:Coral,p+axis*.377f,Vector3.Cross(axis,Z)*.084f,axis*.354f,Z*.027f);
                Box(Chalk,p+axis*.357f,.156f,.068f,.061f);
            }
            for(int i=-2;i<=2;i++)
            {
                Vector3 p=Plot(i*.529f,13.367f);
                Box(Cobalt,p+Y*.178f,.124f,.357f,.116f);
                Box(Chalk,p+Y*.351f,.144f,.062f,.146f);
                Spire(WindowGold,p+Y*.418f,.054f,.035f,.08f);
                Spill(p,.496f,.72f);
            }
            Grove(1.988f,13.923f,.594f,.226f,4,.822f,1.746f);
        }

        void FishingLanding()
        {
            for(int j=0;j<11;j++)
            {
                Vector3 p=Plot(-3.763f+j*.14f,7.618f,.127f);
                Rod(Timber,p,p+X*.083f+Z*.244f,.079f);
            }
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 a=Plot(-1.211f+.437f*s,10.838f);
                Spire(Timber,a,.046f,.04f,.771f,7);
                Rod(Oak,a+Y*.709f,a+V(-s*.315f,.436f,0),.043f);
            }
            Box(Timber,Plot(-1.202f,10.831f,.666f),1.015f,.289f,.063f);
            for(int k=0;k<3;k++)
            {
                Vector3 marker=Plot(-1.438f+.216f*k,10.786f,.615f);
                Spire(0x8bc4a7,marker,.091f,0,.142f,4);
            }
            for(int k=0;k<12;k++)
                Tree(-1.057f-.438f*k,11.36f+Range(-.128f,.222f),Range(.826f,1.621f));
            Fence(Plot(.498f,11.84f),Plot(.498f,15.145f));
            Fence(Plot(-.636f,12.187f),Plot(-.636f,15.375f));
            for(int i=0;i<4;i++)Pole(Plot(-.529f,10.63f+i*1.45f));
            for(int i=0;i<64;i++)
            {
                float x=Range(-3.581f,-.877f),z=Range(8.325f,10.559f);
                if(z<9.43f && x<-1.563f)continue;
                Spire(i%2==0?Leaf:0x35786b,Plot(x,z),.053f,.009f,Range(.065f,.226f),5);
            }
        }

        void Pasture()
        {
            for(int j=0;j<2;j++)
            {
                Vector3 p=Plot(-2.436f,12.087f+j*1.758f);
                for(int k=0;k<4;k++)
                {
                    Vector3 sheep=p+V((k%2)*.586f,0,(k/2)*.613f);
                    Spire(Cream,sheep+Y*.062f,.092f,.116f,.128f,7);
                    Spire(Snow,sheep+Y*.19f,.113f,.061f,.063f,7);
                    Spire(Blacktop,sheep+V(.041f,.151f,-.098f),.043f,.057f,.072f,6);
                    for(int s=-1;s<=1;s+=2)Box(Obsidian,sheep+V(.042f*s,.049f,0),.033f,.093f,.044f);
                }
            }
            Fence(Plot(-3.197f,11.643f),Plot(-1.147f,11.643f));
            Fence(Plot(-3.197f,11.643f),Plot(-3.197f,15.311f));
            Fence(Plot(-1.147f,11.643f),Plot(-1.147f,15.302f));
            Grove(-2.511f,16.393f,.983f,.542f,4,.812f,1.798f);
            for(int j=0;j<55;j++)
            {
                Vector3 p=Plot(Range(-3.026f,-1.239f),Range(11.754f,15.243f));
                Spire(FlowerColour(j),p,.031f,0,.106f,4);
            }
        }

        static int FlowerColour(int index)=>index%5==0?Yellow:index%7==0?Chalk:Leaf;

        void Caravan()
        {
            Vector3 p=Plot(-.662f,12.691f);
            for(int j=-1;j<=1;j+=2)
            {
                Vector3 leg=p+X*(j*.487f);
                Rod(Steel,leg,p+Y*2.273f,.046f);
                Box(Hazard,leg+Y*.139f,.158f,.276f,.171f);
            }
            for(int j=0;j<5;j++)Cactus(Plot(-1.771f+.343f*j,9.978f),Range(.251f,.669f));
            for(int i=0;i<4;i++)
            {
                Vector3 camel=Plot(-6.631f+i*.77f,6.451f+.26f*Mathf.Sin(i));
                for(int k=-1;k<=1;k+=2)
                    for(int j=-1;j<=1;j+=2)
                    {
                        Vector3 hip=camel+V(k*.144f,.275f,j*.063f);
                        Rod(0xb6773f,hip,hip+V(j*.052f,-.259f,0),.037f);
                    }
                Box(0xc9894d,camel+Y*.303f,.412f,.152f,.179f);
                Spire(0xc9894d,camel+Y*.367f,.119f,.059f,.132f,7);
                Rod(0xb97844,camel+V(.156f,.333f,0),camel+V(.284f,.574f,0),.079f);
                Box(0xc9894d,camel+V(.326f,.577f,0),.152f,.084f,.09f);
                Box(Coral,camel+V(-.056f,.353f,0),.104f,.171f,.196f);
            }
        }

        void CastingLine()
        {
            for(int s=-1;s<=1;s+=2)
            {
                for(int i=0;i<3;i++)
                {
                    Vector3 p=Plot(1.082f*s,10.922f+i*.491f);
                    Box(Hazard,p+Y*.175f,.041f,.353f,.038f);
                    if(i==2)Pole(p+X*(.277f*s),Hazard);
                }
                Rod(Hazard,Plot(s*1.082f,10.922f,.341f),Plot(s*1.082f,11.907f,.341f),.022f);
                for(int i=0;i<4;i++)
                {
                    Vector3 p=Plot(2.917f*s,11.763f+i*.142f);
                    Spire(Steel,p,.14f,.133f,.64f,8);
                    Spire(Hazard,p+Y*.416f,.148f,.139f,.071f,8);
                }
            }
            for(int i=-4;i<=4;i++)
            {
                Vector3 p=Plot(i*.597f,12.187f,.571f);
                Box(Iron,p,.034f,1.066f,.079f);
                Box(Rust,p+Y*.486f,.183f,.168f,.124f);
            }
            Box(Steel,Plot(0,12.145f,1.152f),5.644f,.069f,.116f);
        }

        void IceField()
        {
            // Snow bridge and hazard rope along the deep ice fracture.
            for(int i=-4;i<=4;i++)
            {
                Vector3 p=Plot(i*.583f,11.389f,.057f);
                Box(i%2==0?Signal:Steel,p+Y*.188f,.041f,.371f,.041f);
                if(i<4)Rod(Hazard,p+Y*.327f,p+V(.583f,.327f,0),.019f);
            }
            for(int i=-1;i<=1;i+=2)
            {
                Vector3 foot=Plot(i*2.137f,14.384f,.152f);
                Rod(FrostBlue,foot,Plot(i*1.233f,14.384f,2.351f),.861f);
                Rod(Ice,Plot(i*1.233f,14.384f,2.351f),Plot(0,14.384f,2.679f),.738f);
                Rod(Snow,Plot(i*1.434f,14.384f,2.739f),Plot(0,14.384f,3.051f),.31f);
            }
            for(int i=-7;i<=7;i++)
                Spire(0x9bc7df,Plot(.167f*i,14.272f,2.194f-Mathf.Abs(i)*.041f-Range(.157f,.562f)),
                    .014f,.081f,.689f,6);
        }

        void LavaStation()
        {
            // Monitoring instruments at the lower rim.
            for(int i=-3;i<=3;i++)
            {
                Vector3 p=Plot(.584f*i,9.749f);
                Box(Iron,p+Y*.147f,.061f,.294f,.063f);
                Box(Hazard,p+Y*.313f,.078f,.044f,.078f);
                if(i<3)Rod(Hazard,p+Y*.221f,p+V(.584f,.221f,0),.021f);
            }
            for(int i=0;i<12;i++)
            {
                Vector3 p=Plot(-4.383f+.171f*i,8.729f+i*.128f,.038f);
                Mound(Obsidian,Basalt,p,.261f,.314f,Range(.205f,.716f),.427f,.314f,7);
            }
        }
    }
}
