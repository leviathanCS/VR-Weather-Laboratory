using UnityEngine;

namespace Tempest
{
    public sealed partial class CityView
    {
        void Valley()
        {
            Activity(Plot(-.351f,3.291f),Plot(.429f,11.148f),Plot(1.355f,7.916f),Plot(-.658f,7.388f),
                Plot(-2.528f,6.828f),Plot(2.396f,10.431f),Plot(-.728f,1.868f,.02f),Plot(.466f,11.578f,.02f));
            Lane(serviceStart-Y*.014f,serviceEnd-Y*.014f,.777f,0xc79962);
            Lane(Plot(-13.918f,8.059f,.008f),Plot(11.04f,8.693f,.008f),.552f,0xac8052);
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 edge=X*(s*.185f);
                Lane(serviceStart+edge-Y*.012f,serviceEnd+edge-Y*.012f,.106f,0xa36e3e);
                for(int i=0;i<5;i++)
                {
                    float z=3.383f+i*4.417f;
                    Vector3 p=Plot(s*(7.381f+.419f*i),z);
                    int c=(i+s)%3==0?Turf:i%2==0?Meadow:Soil;
                    Patch(c,p+Y*.006f,7.181f,3.932f);
                    for(int j=0;j<20;j++)
                    {
                        Vector3 row=p+X*(j*.344f-3.26f);
                        Box(i%2==0?Straw:j%2==1?Turf:Meadow,row+Y*.047f,.243f,.091f,3.771f);
                        if(j%5==1)Box(Soil,row+V(.142f,.048f,0),.035f,.09f,3.652f);
                    }
                }
                Grove(11.92f*s,10.06f,1.157f,6.613f,9,.776f,1.837f);
                for(int j=0;j<6;j++)
                {
                    float x=s*(2.416f+j*2.963f);
                    Mound(0x739547,j%2==0?Turf:Meadow,Plot(x,19.715f+Range(-1,2)),3.328f,4.986f,Range(.9f,2.4f),.269f);
                }
            }
            Pool(AlpineBay,Plot(2.066f,3.32f),1.649f,1.205f,0xb7a06c);
            for(int k=0;k<8;k++)
            {
                Vector3 p=Plot(-1.177f-k*.324f,3.336f);
                Box(k%2==0?Turf:Meadow,p+Y*.022f,.269f,.045f,2.301f);
                Patch(Soil,p+Y*.047f,.201f,2.226f);
            }
            Fence(Plot(-3.571f,2.029f),Plot(-.949f,2.029f));
            Fence(Plot(-3.571f,2.029f),Plot(-3.571f,5.118f));
            Fence(Plot(1.149f,4.972f),Plot(4.434f,4.972f));
            Fence(Plot(-2.421f,15.383f),Plot(4.589f,15.383f));
            for(int j=0;j<7;j++)Tree(1.235f+.058f*j,5.548f+1.473f*j,Range(.743f,1.232f));
            FarmBarn(Plot(.07f,13.313f),2.735f,0xad3f2a);
            FarmBarn(Plot(5.847f,10.527f),2.281f,0xa14a33);
            FarmBarn(Plot(-4.366f,13.134f),1.842f,0x985139);
            for(int i=0;i<3;i++)
            {
                Vector3 p=Plot(2.278f+.847f*i,6.614f-.208f*i);
                float h=1.768f+.288f*i;
                Spire(i%2==0?0xc0caca:0x9caab0,p,.391f,.391f,h,14);
                Spire(Steel,p+Y*h,.419f,.066f,.377f,14);
                Spire(Hazard,p+Y*(h+.352f),.09f,.074f,.082f);
                for(int j=1;j<10;j++) Spire(Steel,p+Y*(j*h*.1f),.397f,.397f,.018f,14,false);
                Cast(p,.782f,.783f,h);
                Rod(Iron,p+V(.167f,0,-.377f),p+V(.167f,h,-.377f),.026f);
            }
            for(int j=0;j<9;j++)
            {
                Vector3 p=Plot(-2.136f+j%3*.527f,9.428f+j/3*.61f,.201f);
                Box(0xc58b3f,p,.389f,.36f,.455f);
                for(int s=-1;s<=1;s+=2)
                    Box(0xe4c181,p+X*(s*.133f),.055f,.382f,.469f);
            }
            Vector3 mill=Plot(-3.992f,9.482f);
            Spire(Cream,mill,.769f,.399f,2.435f,12);
            Spire(Rust,mill+Y*2.426f,.557f,0,.487f,12);
            for(int j=0;j<3;j++)
            {
                float y=.432f+j*.717f;
                Box(Timber,mill+V(0,y,-.718f+.116f*j),.239f,.352f,.077f);
                Box(RoomLight,mill+V(0,y,-.766f+.116f*j),.154f,.286f,.026f);
            }
            Cast(mill,1.431f,1.456f,2.662f);
            Rod(Iron,mill+Y*2.231f,mill+V(0,2.231f,-.986f),.077f);
            Finish("Market gardens, cattle sheds and the flour mill");
            for(int i=0;i<4;i++)
            {
                Vector3 d=V(Mathf.Sin(i*Mathf.PI*.5f),Mathf.Cos(i*Mathf.PI*.5f),0);
                Vector3 n=Vector3.Cross(Z,d);
                Rod(Timber,Vector3.zero,d*1.418f,.064f);
                Block(Cream,d*.841f+n*.167f,d*.524f,n*.149f,Z*.024f);
                Rod(Oak,d*.291f+n*.307f,d*1.381f+n*.307f,.026f);
                for(int k=0;k<5;k++)Rod(Oak,d*(.319f+.258f*k),d*(.319f+.258f*k)+n*.317f,.028f);
            }
            Disc(Signal,-Z*.046f,-Z,.146f,10);
            Disc(Brass,-Z*.052f,-Z,.076f,10);
            motionA=Finish("Turning mill sails");
            motionA.localPosition=mill+V(0,2.231f,-.963f);
            for(int k=0;k<7;k++)
                Patch(River,V(-1.339f-k*.324f,0,3.336f),.061f,2.34f);
            furrows=Finish("Gravity irrigation");
            for(int k=0;k<8;k++)
                for(int j=0;j<12;j++)
                    Crop(-1.177f-k*.324f+Range(-.031f,.031f),2.338f+j*.182f,k<5);
            for(int k=0;k<5;k++)for(int j=0;j<8;j++)
                Crop(2.82f+k*.256f,8.91f+j*.21f,true);
            growing=Finish("Ripening wheat and spring vegetables");
            growing.localPosition=Y*(FieldY+.003f);
            Tractor();
        }

        void FarmBarn(Vector3 p,float w,int color)
        {
            float height=w*.56f;
            Box(color,p+Y*(height*.5f),w,height,w*.634f);
            Vector3 face=p-Z*(w*.319f);
            Cast(p,w,w*.614f,height+.334f);
            Spill(face,.83f,.647f);
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 ridge=p+Y*(height+.398f);
                Vector3 low=V(s*(w*.541f),-.442f,0);
                Block(Pine,ridge+low*.5f,low*.5f,Vector3.Cross(Z*s,low).normalized*.048f,Z*s*(w*.354f));
                Vector3 door=face+V(.214f*s,.431f,-.042f);
                Box(Timber,door,.419f,.862f,.044f);
                for(int j=-1;j<=1;j+=2)
                    Rod(Chalk,door+V(-.193f*j,-.39f,-.028f),door+V(.193f*j,.39f,-.028f),.041f);
                Box(Chalk,face+V(w*.474f*s,height*.5f,0),.069f,height,.048f);
                Rod(Snow,face+Y*(height+.419f),face+V(w*.511f*s,height-.01f,0),.071f);
            }
            Triangle(color,face+Y*height-X*(w*.5f),face+Y*(height+.42f),face+Y*height+X*(w*.5f));
            Box(WindowGold,face+Y*(height+.084f)-Z*.026f,.275f,.171f,.046f);
            for(int k=-5;k<=5;k++)
            {
                float x=k*w*.084f;
                if(Mathf.Abs(x)>.467f)
                    Box(0x7f3531,face+V(x,height*.49f,-.008f),.017f,height*.976f,.024f);
                else if(height>1.12f)
                    Box(0x7f3531,face+V(x,(height+.908f)*.5f,-.008f),.017f,height-.918f,.024f);
            }
            Box(Chalk,face+Y*(height-.032f),w,.054f,.071f);
            for(int i=-1;i<=1;i+=2)
            {
                Box(Timber,p+V(i*w*.504f,.046f,0),.041f,.097f,w*.639f);
                Box(Timber,face+V(i*.444f,.464f,-.041f),.036f,.869f,.061f);
                for(int k=-1;k<=1;k++)
                {
                    Vector3 window=p+V(i*w*.504f,height*.546f,k*w*.219f);
                    Box(Chalk,window,.055f,.305f,.266f);
                    Box(k==0?WindowGold:BlueGlass,window+X*(i*.036f),.038f,.241f,.202f);
                    Box(Chalk,window+X*(i*.066f),.013f,.219f,.021f);
                }
            }
            Box(Chalk,face+Y*.893f-Z*.039f,1.053f,.066f,.091f);
        }

        void Fence(Vector3 a,Vector3 b)
        {
            int n=Mathf.CeilToInt(Vector3.Distance(a,b)/.488f);
            for(int i=0;i<=n;i++)Box(Oak,Vector3.Lerp(a,b,i/(float)n)+Y*.149f,.051f,.298f,.051f);
            for(int i=1;i<=2;i++)Rod(Timber,a+Y*(.109f*i),b+Y*(.109f*i),.029f);
        }

        void Tractor()
        {
            int body=city==5?0x497e31:city==6?Hazard:Signal;
            Box(Iron,Y*.106f,.303f,.087f,.566f);
            Box(body,Y*.216f+Z*.046f,.307f,.144f,.527f);
            Box(BlueGlass,Y*.374f-Z*.099f,.286f,.222f,.263f);
            Box(Snow,Y*.505f-Z*.099f,.347f,.056f,.337f);
            Box(Blacktop,Y*.259f+Z*.314f,.225f,.099f,.014f);
            Box(Ember,Y*.552f-Z*.146f,.059f,.061f,.063f);
            for(int s=-1;s<=1;s+=2)
            {
                Box(Glimmer,V(s*.131f,.247f,.315f),.044f,.058f,.016f);
                Box(Iron,V(s*.139f,.386f,.023f),.022f,.216f,.032f);
                if(city==8)Box(Iron,V(.192f*s,.076f,0),.103f,.14f,.606f);
                for(int axle=-1;axle<=1;axle+=2)
                {
                    float r=axle<0?.153f:.106f;
                    Vector3 p=V(.191f*s,r,.186f*axle);
                    Disc(Blacktop,p+X*(s*.047f),X*s,r,14);
                    Disc(Nickel,p+X*(s*.052f),X*s,r*.44f,10);
                    Disc(body,p+X*(s*.057f),X*s,r*.27f,8);
                    for(int j=0;j<12;j++)
                    {
                        Vector3 v=V(0,Mathf.Sin(j*.523599f),Mathf.Cos(j*.523599f));
                        Block(Blacktop,p+v*(r*.871f),X*.051f,v*.021f,Vector3.Cross(X,v)*(r*.232f));
                    }
                }
            }
            if(city==5)
            {
                Rod(Iron,-Z*.19f+Y*.123f,-Z*.583f+Y*.123f,.051f);
                Box(Slate,-Z*.553f+Y*.134f,.617f,.062f,.154f);
                for(int j=-2;j<=2;j++)Rod(Oak,V(j*.136f,.131f,-.55f),V(j*.136f,.015f,-.658f),.027f);
            }
            train=Finish(city==8?"Research crawler":city==6?"Solar convoy":"Harrow and tractor");
        }

        void Aridia()
        {
            Activity(Plot(-1.224f,4.283f),Plot(.583f,11.821f),Plot(2.391f,4.635f),Plot(-1.226f,5.19f),
                Plot(-2.373f,6.681f),Plot(3.018f,9.347f),Plot(-8.495f,5.424f,.019f),Plot(8.913f,4.934f,.019f));
            Lane(serviceStart-Y*.013f,serviceEnd-Y*.013f,.811f,0xce9451);
            for(int s=-1;s<=1;s+=2)
            {
                for(int j=0;j<7;j++)
                {
                    float z=2.78f+j*2.882f;
                    Mound(j%2==0?0xd89853:0xe4ae62,Sand,Plot(s*Range(8.9f,13.596f),z),
                         Range(2.24f,4.733f),Range(1.651f,2.391f),Range(.461f,2.269f),.146f,.159f);
                }
                for(int j=0;j<5;j++)
                {
                    Vector3 m=Plot(s*(2.933f+j*1.671f),17.873f+Range(-.483f,1.746f));
                    float h=Range(2.245f,4.726f);
                    Mound(0xb76641,Cliff,m,1.76f,1.829f,h,.597f,.152f,11);
                    Mound(0xe09b5f,0xe5ac75,m+Y*h,.988f,1.031f,h*.12f,.947f,.152f,11);
                }
            }
            for(int i=0;i<3;i++)
                Mound(0xd79c54,0xe6b36f,Plot(-2.761f-i*1.29f,3.223f),1.391f,1.09f,.297f+i*.21f,.164f);
            Mound(0xbc8546,Scrub,Plot(2.531f,7.226f),2.681f,1.972f,.016f,.94f);
            Pool(Reef,Plot(2.426f,7.139f,.01f),1.821f,1.471f,0xe4c181);
            Pool(Bay,Plot(2.046f,3.12f),.731f,.517f,Cliff);
            for(int j=0;j<11;j++)
            {
                float a=j*.557f;
                Tree(2.459f+2.06f*Mathf.Sin(a),7.128f+1.662f*Mathf.Cos(a),Range(1.05f,1.844f),.016f);
            }
            for(int j=0;j<32;j++)
            {
                float x=(j%2==0?1:-1)*Range(4.217f,8.29f),z=Range(2.624f,14.894f);
                if(x<0 && z>6 && z<13)continue;
                Cactus(Plot(x,z),Range(.377f,.971f));
            }
            Vector3 mast=Plot(-.617f,13.153f);
            Spire(Cream,mast,.469f,.184f,3.854f,12);
            Spire(Steel,mast+Y*3.746f,.197f,.469f,.325f,12);
            Spire(Magma,mast+Y*4.062f,.429f,.387f,.814f,12);
            Spire(Iron,mast+Y*4.846f,.477f,.368f,.172f,12);
            Cast(mast,.818f,.839f,4.91f);
            for(int j=0;j<6;j++)
            {
                float x=2.443f+j%3*1.72f,z=11.382f+j/3*2.246f;
                Vector3 p=Plot(x,z);
                int wall=j%2==1?0xc8824e:0xe8c08f;
                Box(wall,p+Y*.573f,1.33f,1.146f,1.382f);
                Box(Cliff,p+Y*1.113f,1.382f,.089f,1.414f);
                Facade(p-Z*.694f,-Z,1.33f,2,.498f,Timber,true);
                Dome(p+Y*1.147f,.482f,0x238a88);
                Cast(p,1.33f,1.38f,1.533f);
            }
            for(int k=0;k<4;k++)for(int j=0;j<4;j++)
            {
                Vector3 p=Plot(-3.011f-k*1.237f,8.145f+j*1.43f);
                Spire(Steel,p,.079f,.057f,.57f,7);
                SolarPanel(p+Y*.612f,1.128f,1.159f);
                Cast(p,.923f,.717f,.667f,.726f);
            }
            Finish("Oasis, dunes and solar concentrator");
            SolarPanel(Vector3.zero,1.333f,1.149f);
            motionA=Finish("Tracking heliostat");
            motionA.localPosition=Plot(-1.403f,8.864f,.715f);
            Spire(Steel,Plot(-1.403f,8.864f),.071f,.043f,.711f,6);
            Finish("Heliostat footing");
            for(int k=0;k<87;k++)
            {
                float a=k*2.39996f,r=Range(1.05f,1.29f);
                Vector3 p=V(2.531f+1.929f*r*Mathf.Sin(a),0,7.226f+1.439f*r*Mathf.Cos(a));
                Spire(Leaf,p,.066f,.012f,Range(.092f,.246f),5);
                if(k%2==0)Spire(k%3==0?Berry:Yellow,p+Y*.189f,.039f,.028f,.037f,6);
            }
            growing=Finish("Desert wildflowers");
            growing.localPosition=Y*(Ground+.016f);
            Tractor();
        }

        void SolarPanel(Vector3 p,float w,float depth)
        {
            Vector3 axis=V(0,.433f,.901f),normal=Vector3.Cross(axis,X);
            Block(0x284278,p,X*(w*.5f),normal*.031f,axis*(depth*.5f));
            for(int j=-3;j<=3;j++)
                Rod(Nickel,p+X*(w*j/6f)+normal*.034f-axis*(depth*.5f),p+X*(w*j/6f)+normal*.034f+axis*(depth*.5f),.014f);
            for(int j=-2;j<=2;j++)
                Rod(Nickel,p+axis*(depth*j/4f)+normal*.034f-X*(w*.5f),p+axis*(depth*j/4f)+normal*.034f+X*(w*.5f),.013f);
        }

        void Cactus(Vector3 p,float h)
        {
            Spire(0x3c7f5a,p,h*.101f,h*.087f,h,7);
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 q=p+Y*(s<0?.393f:.515f)*h;
                Rod(0x477d58,q,q+X*(s*.188f*h),h*.102f);
                Spire(0x61985d,q+X*(s*.188f*h),h*.063f,h*.051f,h*.29f,6);
            }
            Spire(0xde6274,p+Y*h,h*.063f,h*.044f,.047f,6);
        }
    }
}
