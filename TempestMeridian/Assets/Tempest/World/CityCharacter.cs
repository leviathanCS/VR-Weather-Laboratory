using UnityEngine;

namespace Tempest
{
    public sealed partial class CityView
    {
        void DistrictCharacter()
        {
            Cast(V(0,Ground,14.82f),1.25f,1.25f,1.2f,.81f);
            Cast(V(-2.24f,Ground,8.94f),city==4?1.31f:.96f,1.01f,city==4?1.67f:2.41f);
            Cast(V(2.28f,Ground,11.53f),city==3?1.75f:1,city==3?1.56f:1,city==2?4.8f:3.26f);
            Spill(V(-2.19f,Ground,8.21f),1.03f,.64f);
            Spill(V(2.24f,Ground,10.81f),1,.58f);
            if(city==0) Capstan();
            else if(city==1) SkiHire();
            else if(city==2) Terminal();
            else if(city==3) Strand();
            else LoggingYard();
        }

        void Capstan()
        {
            // Small dockside crane with a two-part hoist and suspended cargo net.
            Vector3 foot=V(-3.023f,Ground,7.99f);
            Spire(Iron,foot,.159f,.117f,.154f,10);
            Spire(Brass,foot+Y*.151f,.077f,.061f,.823f);
            Vector3 hinge=foot+Y*.691f,top=foot+Y*.98f,end=foot+V(.541f,1.13f,-.243f);
            Rod(Brass,hinge,end,.067f);
            Rod(Iron,top,end,.015f);
            Rod(Iron,top,hinge-V(.159f,-.066f,0),.026f);
            Rod(Brass,hinge,hinge-V(.159f,-.066f,0),.058f);
            Box(Steel,hinge-X*.159f+Y*.062f,.136f,.199f,.182f);
            Disc(Iron,end-Z*.023f,-Z,.055f,10);
            Disc(Brass,end-Z*.029f,-Z,.032f,10);
            Vector3 chain=end-Y*.628f;
            Rod(Steel,end,chain,.008f);
            Rod(Steel,end+X*.041f,chain,.008f);
            Box(Iron,chain,.056f,.071f,.043f);
            for(int j=-1;j<=1;j+=2)Rod(Timber,chain,chain+V(j*.132f,-.131f,0),.01f);
            Crate(chain-Y*.214f);
            Crate(foot-X*.33f+Y*.094f);
            Cast(foot,.145f,.14f,1,.75f);
            // Beacon access and handrail.
            Vector3 p=V(-2.019f,Ground,8.148f);
            Box(Iron,p+Y*.333f,.157f,.294f,.144f);
            Box(Teal,p+Y*.332f-Z*.08f,.118f,.259f,.032f);
            Box(Brass,p+V(.042f,.335f,-.099f),.018f,.021f,.017f);
            for(int j=0;j<4;j++)
                Box(0x736e72,p+V(0,.026f+j*.05f,-.271f+j*.063f),.282f,.053f,.101f);
        }

        void Crate(Vector3 p)
        {
            Box(Oak,p,.289f,.182f,.181f);
            for(int i=-1;i<=1;i+=2)
            {
                Box(0xc68a54,p+V(i*.107f,0,0),.021f,.203f,.198f);
                Box(Timber,p+V(0,i*.076f,-.097f),.286f,.018f,.017f);
            }
            Rod(0xd5a45e,p+V(-.099f,-.069f,-.093f),p+V(.099f,.069f,-.093f),.019f);
        }

        void SkiHire()
        {
            Vector3 p=V(2.915f,Ground,8.071f);
            for(int s=-1;s<=1;s+=2)
                Box(Pine,p+V(.324f*s,.196f,0),.041f,.392f,.081f);
            Box(Timber,p+Y*.341f,.753f,.069f,.073f);
            Box(Oak,p+Y*.048f,.739f,.075f,.164f);
            for(int k=0;k<8;k++)
            {
                int c=k<2?Signal:k<4?Teal:k<6?Brass:Snow;
                Vector3 start=p+V((k-3.5f)*.079f,.066f,-.083f);
                Vector3 tip=start+V(.021f,.472f+k%3*.033f,.021f);
                Rod(c,start,tip,.036f);
                Rod(c,tip,tip+V(0,.058f,-.024f),.034f);
                Box(Iron,start+Y*.191f-Z*.019f,.04f,.068f,.047f);
                Box(Snow,start+Y*.411f-Z*.018f,.039f,.021f,.018f);
            }
            Vector3 pole=V(-1.468f,Ground,9.493f);
            Spire(Oak,pole,.034f,.028f,.841f);
            for(int i=0;i<3;i++)
            {
                int ink=i==0?Azure:i==1?Signal:Blacktop;
                Vector3 center=pole+Y*(.731f-i*.116f)-Z*.045f;
                Box(ink,center,.365f,.092f,.032f);
                Vector3 arrow=center+X*(i==1?-.118f:.118f)-Z*.02f;
                Rod(Snow,arrow-X*.044f,arrow+X*.044f,.011f);
                float s=i==1?-1:1;
                for(int j=-1;j<=1;j+=2) Rod(Snow,arrow+X*.044f*s,arrow+Y*(.03f*j),.011f);
                for(int j=0;j<i+1;j++)Box(Snow,center+V(j*.037f-.05f,0,-.021f),.02f,.045f,.008f);
            }
            Cast(p,.691f,.182f,.559f,.88f);
        }

        void Terminal()
        {
            // Aviation beacons and two induction points below the observation tower.
            Vector3 p=V(-2.34f,Ground,8.98f);
            for(int j=0;j<8;j++)
            {
                Vector3 d=Ring(j*.7854f);
                Rod(Steel,p+d*.57f+Y*.197f,p+d*.164f+Y*2.351f,.051f);
                Rod(IceLED,p+d*.583f+Y*.198f,p+d*.179f+Y*2.35f,.012f);
            }
            for(int j=0;j<2;j++)
            {
                Vector3 pod=V(-1.619f-j*.383f,Ground,8.041f);
                Box(Iron,pod+Y*.224f,.197f,.451f,.156f);
                Box(Nickel,pod+Y*.226f,.133f,.456f,.167f);
                Box(Blacktop,pod+Y*.335f-Z*.09f,.116f,.102f,.035f);
                for(int k=0;k<4;k++)
                    Box(k==3?Slate:IceLED,pod+V((k-1.5f)*.023f,.336f,-.111f),.014f,.047f,.016f);
                Rod(Iron,pod+V(.089f,.294f,0),pod+V(.154f,.056f,0),.014f);
                Rod(Iron,pod+V(.154f,.056f,0),pod+V(.148f,.359f,0),.014f);
                Box(Brass,pod+V(.122f,.358f,0),.077f,.038f,.037f);
                Spill(pod,.416f,.71f);
            }
        }

        void Strand()
        {
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 p=V(4.85f*s,Ground,7.768f);
                Vector3 end=p+V(.94f*s,-.152f,.356f);
                Vector3 rear=p+Z*2.037f;
                Vector3 far=rear+X*.446f*s-Y*.151f;
                if(s>0)Quad(0xe4c181,p,rear,far,end);
                else Quad(0xe4c181,p,end,far,rear);
                // Striped beach umbrellas and recliners by the regatta.
                Vector3 foot=V(3.355f*s,.361f,8.192f);
                Box(0xe2c189,foot,.496f,.011f,.777f);
                Spire(Oak,foot,.017f,.012f,.51f);
                for(int j=0;j<12;j++)
                {
                    Vector3 a=foot+Y*.423f+Ring(j*.523599f)*.284f;
                    Vector3 b=foot+Y*.423f+Ring((j+1)*.523599f)*.284f;
                    int c=j%2==0?Snow:s==1?Signal:Azure;
                    Triangle(c,a,b,foot+Y*.546f);
                    Triangle(c,b,a,foot+Y*.546f);
                    Quad(c,a-Y*.038f,b-Y*.038f,b,a);
                }
                for(int j=-1;j<=1;j+=2)
                {
                    Vector3 seat=foot+V(.119f*j,.092f,-.141f);
                    Box(Snow,seat,.155f,.032f,.275f);
                    Box(Azure,seat+Y*.021f,.103f,.019f,.262f);
                    for(int k=-1;k<=1;k+=2)
                        Rod(Oak,seat+V(.066f*k,-.079f,-.124f),seat+V(.066f*k,.158f,.166f),.016f);
                }
                Cast(foot,.44f,.421f,.476f,.85f);
            }
            Vector3 bell=V(-2.2f,Ground,8.394f);
            for(int i=0;i<3;i++)
            {
                Vector3 m=bell+Y*(.25f+.567f*i);
                Box(Iron,m,.014f,.354f,.021f);
                for(int k=-1;k<=1;k+=2)
                    Box(Azure,m+X*(.116f*k),.029f,.369f,.043f);
                Box(0xdae2dc,m-Y*.163f,.289f,.041f,.136f);
            }
            Spill(bell,.762f,.84f);
        }

        void LoggingYard()
        {
            // Open-frame log arch and cut ends on the drying shed at the west field.
            Vector3 depot=V(-3.968f,Ground,2.127f);
            for(int k=0;k<3;k++)
                for(int j=0;j<6-k;j++)
                {
                    Vector3 log=depot+V(-.453f+.163f*j+k*.081f,.093f+k*.14f,-.196f);
                    Rod(Timber,log,log+Z*.333f,.143f);
                    Disc(0xe0ae74,log-Z*.004f,-Z,.071f,10);
                    Disc(0xc78952,log-Z*.008f,-Z,.032f,8);
                }
            Vector3 p=V(-2.24f,Ground,8.66f);
            Box(Iron,p+V(0,.386f,-.687f),.087f,.087f,.624f);
            for(int i=-1;i<=1;i+=2)
            {
                Vector3 post=p+V(.513f*i,0,-.844f);
                Box(Oak,post+Y*.465f,.077f,.932f,.076f);
                Box(Brass,post+Y*.831f,.085f,.039f,.085f);
            }
            Box(Timber,p+V(0,.946f,-.846f),1.232f,.119f,.094f);
            Box(Oak,p+V(0,1.016f,-.846f),1.266f,.032f,.138f);
            for(int k=0;k<4;k++)
                Box(k%2==0?Brass:Iron,p+V(-.332f+k*.22f,.944f,-.901f),.141f,.063f,.027f);
            // Lights on the viaduct make the valley readable in evening mist.
            for(int k=-4;k<=4;k++)
                Box(WindowGold,V(k*2.25f+1.125f,3.407f,15.637f),.158f,.041f,.076f);
        }


    }
}
