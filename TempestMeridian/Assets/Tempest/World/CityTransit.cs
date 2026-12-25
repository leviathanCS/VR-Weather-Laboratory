using UnityEngine;

namespace Tempest
{
    public sealed partial class CityView
    {
        Transform taxi,compact;
        float raceTime;

        void TramCab(Vector3 center,int car)
        {
            // Angled safety glass meets the painted cheeks of the driver's cab.
            Vector3 end=center+X*(car*.453f);
            Vector3 bumper=end+X*(car*.074f)+Y*.129f;
            Box(Iron,bumper,.076f,.043f,.249f);
            Box(Snow,bumper+Y*.032f,.037f,.031f,.243f);
            Box(InkBlue,end+V(car*.027f,.186f,0),.064f,.061f,.245f);
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 a=end+V(car*.079f,.208f,s*.096f);
                Vector3 b=end+V(car*.023f,.382f,s*.113f);
                Rod(Blacktop,a,b,.023f);
                Rod(Blacktop,a,end+V(0,.177f,s*.151f),.038f);
                Rod(Iron,a+X*(.009f*car),a+V(-.016f*car,.076f,.023f*s),.007f);
                Disc(IceLED,bumper+V(car*.008f,.057f,.079f*s),X*car,.017f,8);
                Rod(Iron,b,b+Z*(s*.064f),.012f);
                Box(Iron,b+V(0,-.021f,s*.063f),.021f,.046f,.023f);
                Vector3 destination=end+V(-car*.103f,.319f,s*.161f);
                Box(Iron,destination,.168f,.056f,.014f);
                Box(WindowGold,destination+Z*(s*.009f),.136f,.009f,.006f);
            }
            Vector3 axis=V(-car*.028f,.086f,0);
            Vector3 glass=end+V(car*.051f,.294f,0);
            Rect(BlueGlass,glass,axis,Z*(car*.099f));
            Rect(Iron,glass+axis*.716f+X*(car*.004f),axis*.254f,Z*(car*.101f));
            Rect(Glimmer,glass+axis*.716f+X*(car*.009f),axis*.089f,Z*(car*.067f));
            Box(Slate,center+Y*.462f,.239f,.047f,.201f);
            for(int i=-3;i<=3;i++)
                Box(Blacktop,center+V(.029f*i,.488f,0),.009f,.011f,.175f);
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 axle=center+V(.239f*s,.049f,0);
                Box(Blacktop,axle,.179f,.073f,.22f);
                for(int j=-1;j<=1;j+=2)
                {
                    Vector3 hub=axle+V(j*.068f,0,-.14f);
                    Disc(Blacktop,hub,-Z,.049f,10);
                    Disc(Nickel,hub-Z*.003f,-Z,.023f,8);
                    Disc(Iron,hub-Z*.005f,-Z,.011f,6);
                }
            }
        }

        void CompactCar(bool cab)
        {
            int paintwork=cab?0xf9aa1a:city==2?Snow:0x9b3733;
            Patch(Blacktop,Y*.003f,.304f,.526f);
            Box(Blacktop,Y*.047f,.238f,.044f,.462f);
            Box(paintwork,Y*.10f,.266f,.081f,.511f);
            Box(paintwork,V(0,.145f,.015f),.254f,.034f,.446f);
            Box(BlueGlass,V(0,.182f,-.027f),.232f,.073f,.205f);
            Box(paintwork,V(0,.222f,-.028f),.229f,.029f,.208f);
            for(int j=-1;j<=1;j+=2)
            {
                Vector3 top=V(0,.212f,-.026f+j*.106f);
                Vector3 low=top+V(0,-.063f,j*.068f);
                Rect(Window,(top+low)*.5f,X*(j*.117f),(top-low)*.5f);
                Box(Iron,V(0,.074f,j*.258f),.223f,.031f,.017f);
                Box(Nickel,V(0,.092f,j*.263f),.064f,.023f,.014f);
                for(int s=-1;s<=1;s+=2)
                {
                    Vector3 wheel=V(s*.136f,.052f,j*.166f);
                    Disc(Blacktop,wheel,s*X,.051f,12);
                    Disc(Nickel,wheel+X*(.004f*s),s*X,.031f,8);
                    Disc(Iron,wheel+X*(.006f*s),s*X,.014f,6);
                    Rod(paintwork,top+X*(.11f*s),low+X*(.119f*s),.013f);
                    Box(j>0?Glimmer:Berry,V(.091f*s,.123f,.257f*j),.057f,.023f,.014f);
                }
                Box(Iron,V(j*.115f,.183f,0),.009f,.063f,.014f);
                Box(Iron,V(j*.136f,.166f,.084f),.049f,.016f,.025f);
                if(cab)
                {
                    for(int i=-3;i<=3;i++)
                        Box(i%2==0?Snow:Blacktop,V(j*.135f,.114f,i*.03f),.006f,.022f,.027f);
                }
            }
            if(cab)
            {
                Box(Blacktop,V(0,.241f,0),.129f,.015f,.054f);
                Box(WindowGold,V(0,.257f,0),.111f,.028f,.043f);
                taxi=Finish("Waterfront cab");
            }
            else compact=Finish("Electric hatchback");
        }

        void BusTrim(float nose)
        {
            Box(Iron,V(0,.338f,-nose-.008f),.178f,.046f,.018f);
            Box(WindowGold,V(0,.339f,-nose-.018f),.126f,.019f,.009f);
            Box(Nickel,V(0,.091f,-nose-.005f),.267f,.024f,.012f);
            Box(Blacktop,V(0,.091f,nose+.005f),.267f,.023f,.013f);
            for(int j=-2;j<=2;j++)
            {
                Box(Nickel,V(.042f*j,.423f,0),.021f,.012f,.254f);
                Box(Blacktop,V(0,.14f+.012f*j,-nose-.004f),.114f,.006f,.009f);
            }
            for(int s=-1;s<=1;s+=2)
            {
                Box(InkBlue,V(s*.166f,.331f,nose-.048f),.044f,.016f,.014f);
                Box(Blacktop,V(s*.19f,.308f,nose-.043f),.021f,.054f,.021f);
                Rod(Iron,V(.053f*s,.23f,nose+.004f),V(.106f*s,.299f,nose+.004f),.006f);
                Box(Iron,V(.139f*s,.276f,-nose),.014f,.122f,.012f);
                Box(Berry,V(.139f*s,.144f,-nose-.009f),.019f,.101f,.017f);
                Box(Nickel,V(.108f*s,.127f,nose+.011f),.059f,.006f,.014f);
            }
        }

        void RacingCat(int color,int side)
        {
            for(int j=-1;j<=1;j+=2)
            {
                Vector3 hull=Z*(.181f*j);
                Box(Iron,hull+Y*.014f,.821f,.077f,.073f);
                Box(Snow,hull+Y*.059f,.954f,.065f,.092f);
                Box(color,hull+Y*.065f,.968f,.024f,.098f);
                Rod(Snow,hull+V(-.456f,.055f,0),hull+V(-.558f,.091f,0),.061f);
                Rod(Snow,hull+V(.456f,.055f,0),hull+V(.558f,.091f,0),.061f);
                Box(Iron,V(j*.251f,.105f,0),.036f,.026f,.409f);
                Rod(Iron,hull+Y*.106f,Y*.723f,.006f);
            }
            Box(Steel,Y*.109f,.522f,.017f,.338f);
            Box(Blacktop,Y*.577f,.017f,.948f,.018f);
            Box(Iron,V(-side*.177f,.193f,0),.39f,.016f,.018f);
            for(int k=-1;k<=1;k+=2)
            {
                float height=k==1?.99f:.779f;
                Vector3 top=Y*height,basePoint=Y*.201f;
                float width=k==1?.377f:.392f;
                for(int stripe=0;stripe<6;stripe++)
                {
                    float a=stripe/6f,b=(stripe+1)/6f;
                    Vector3 low=Vector3.Lerp(basePoint,top,a),high=Vector3.Lerp(basePoint,top,b);
                    Vector3 outer=V(k*width*side,.087f,0);
                    Vector3 u=low+outer*(1-a),v=high+outer*(1-b);
                    int c=stripe==1 || stripe==4?Snow:k==1?color:Azure;
                    if(stripe<5)
                    {
                        Quad(c,low,u,v,high);
                        Quad(c,low,high,v,u);
                    }
                    else
                    {
                        Triangle(c,low,u,high);
                        Triangle(c,low,high,u);
                    }
                }
            }
            Box(Glimmer,Y*1.059f,.033f,.025f,.034f);
        }
    }
}
