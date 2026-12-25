using UnityEngine;

namespace Tempest
{
    public sealed partial class CityView
    {
        const int RescueBlue=0x2995ff,RescueRed=0xff2424,Ember=0xff6a18,Flame=0xffdb55;
        Transform bus,engine,plow,lifeboat,blueFlash,redFlash,fire,smoke,debris,flotsam;
        Vector3 fireSeat;
        float danger,burning,soot,traffic,waterTraffic;
        bool watch;
        public float FireIntensity=>burning;
        public void Ignite()
        {
            watch=true;
            danger=1;
            burning=1;
        }

        void BuildFleet()
        {
            for(int kind=0;kind<3;kind++)
            {
                bool coach=kind==0;
                float length=coach?.804f:.604f,frontZ=length*.5f;
                int color=coach?(city==3?Azure:Teal):kind==1?Signal:0xf68b25;
                Patch(0x495663,Y*.002f,.307f,length);
                Box(InkBlue,Y*.077f,.282f,.075f,length);
                Box(color,Y*.157f,.312f,.154f,length);
                Box(Snow,Y*.178f,.318f,.031f,length+.003f);
                Vector3 roof=V(0,.348f,coach?0:.16f);
                Box(BlueGlass,roof-Y*.066f,.302f,.142f,coach?length:.28f);
                Box(coach?Snow:color,roof,.322f,.043f,coach?length:.285f);
                for(int s=-1;s<=1;s+=2)
                {
                    Box(Glimmer,V(s*.108f,.149f,frontZ),.055f,.036f,.012f);
                    Box(Berry,V(s*.111f,.144f,-frontZ),.051f,.03f,.012f);
                    Box(InkBlue,V(s*.151f,.281f,frontZ-.013f),.012f,.106f,.023f);
                    for(int j=-1;j<=1;j+=2)
                    {
                        Vector3 hub=V(.158f*s,.061f,length*.30f*j);
                        Disc(InkBlue,hub,X*s,.066f);
                        Disc(Steel,hub+X*(.004f*s),X*s,.035f,8);
                    }
                    if(coach)
                    {
                        for(int j=-2;j<=2;j++)
                            Box(Snow,V(s*.152f,.285f,.137f*j),.013f,.115f,.018f);
                        Box(Brass,V(s*.158f,.202f,.206f),.009f,.236f,.122f);
                        Box(InkBlue,V(s*.164f,.202f,.206f),.006f,.236f,.009f);
                    }
                    else if(kind==1)
                    {
                        Box(Steel,V(s*.15f,.214f,-.139f),.018f,.15f,.256f);
                        Box(Chalk,V(s*.073f,.325f,-.123f),.021f,.029f,.419f);
                    }
                }
                Box(InkBlue,V(0,.123f,frontZ+.009f),.113f,.048f,.011f);
                if(coach)
                {
                    Box(InkBlue,V(0,.336f,frontZ+.004f),.222f,.05f,.012f);
                    Box(RoomLight,V(0,.337f,frontZ+.012f),.131f,.016f,.007f);
                    Box(Steel,Y*.394f,.246f,.051f,.317f);
                    BusTrim(frontZ);
                    bus=Finish("Electric shuttle");
                }
                else if(kind==1)
                {
                    for(int i=0;i<6;i++) Box(Chalk,V(0,.326f,-.31f+.069f*i),.145f,.014f,.014f);
                    Box(InkBlue,V(0,.378f,.144f),.224f,.024f,.077f);
                    engine=Finish("Fire brigade");
                    Box(RescueRed,V(-.066f,.413f,.144f),.107f,.049f,.073f);
                    redFlash=Finish("Emergency red");
                    redFlash.SetParent(engine,false);
                    Box(RescueBlue,V(.066f,.413f,.144f),.107f,.049f,.073f);
                    blueFlash=Finish("Emergency blue");
                    blueFlash.SetParent(engine,false);
                }
                else
                {
                    Spire(Ember,Y*.369f+Z*.16f,.034f,.028f,.05f,7);
                    Box(InkBlue,V(0,.096f,.322f),.154f,.038f,.154f);
                    for(int j=-4;j<=4;j++)
                    {
                        Vector3 p=V(j*.05f,.084f,.391f-.012f*j);
                        Box(Brass,p,.052f,.157f,.038f);
                        Box(j%2==0?Snow:Signal,p+V(0,.049f,.019f),.052f,.05f,.018f);
                    }
                    plow=Finish("Snowplough");
                }
            }

            Box(InkBlue,Y*.026f,.32f,.11f,.676f);
            for(int s=-1;s<=1;s+=2)
            {
                Box(Signal,V(.166f*s,.085f,0),.074f,.102f,.662f);
                Rod(Signal,V(.166f*s,.085f,.309f),V(0,.126f,.439f),.071f);
                Box(Chalk,V(.169f*s,.09f,-.049f),.082f,.114f,.081f);
                Patch(0x91e5e2,V(.207f*s,.012f,-.416f),.038f,.56f);
            }
            Box(InkBlue,V(0,.088f,-.335f),.106f,.188f,.14f);
            Person(V(0,.08f,-.076f),Brass);
            Box(RescueBlue,V(0,.383f,-.217f),.054f,.062f,.056f);
            Box(Steel,V(0,.265f,-.217f),.022f,.179f,.022f);
            lifeboat=Finish("Flood rescue");
            Show(plow,false);
            Show(engine,false);
            Show(lifeboat,false);
            Route(bus,2.4f,Ground+.011f);
            if(city!=0 && city!=2)return;
            CompactCar(true);
            if(city==2)return;
            CompactCar(false);
            Route(taxi,13.07f,Ground+.011f);
            Route(compact,6.19f,Ground+.011f);
        }

        // Two straight lanes joined by half circles near the dock and the square.
        const float Turn=.293f,Run=9.38f,HalfLap=Run+Mathf.PI*Turn;

        void Route(Transform vehicle,float distance,float y)
        {
            float t=Mathf.Repeat(distance,2*HalfLap);
            int side=t<HalfLap?1:-1;
            if(side<0)t-=HalfLap;
            float a=Mathf.Max(0,t-Run)/Turn;
            float z=2.245f+(side<0?Run:0)+side*(Mathf.Min(t,Run)+Turn*Mathf.Sin(a));
            vehicle.localPosition=V(side*Turn*Mathf.Cos(a),y,z);
            vehicle.localRotation=Quaternion.AngleAxis((side<0?180:0)-a*Mathf.Rad2Deg,Y);
        }

        void DriveFleet(float dt)
        {
            float water=WeatherView.WaterHeight(front.Flood);
            bool flooded=water>Ground+.033f;
            bool rescue=burning>.035f || front.Blackout || front.Thunder>.26f || front.Vortex>.15f;
            bool snowy=front.Snow>.14f || front.SnowCoverAt(.3f,3.8f)>.21f ||
                front.SnowCoverAt(0,12.85f)>.21f || front.SnowCoverAt(-3.5f,17.4f)>.33f;
            bool open=power>0 && morale>=40 && front.Hour>5 && front.Hour<23 && !front.Blackout;
            bool cars=morale>=40 && trade>=40 && !rescue && !snowy;
            Show(taxi,!flooded && cars);
            Show(compact,!flooded && cars && front.Quality>0);
            Show(bus,!flooded && open);
            Show(engine,!flooded && rescue);
            Show(plow,!flooded && snowy);
            Show(lifeboat,flooded);
            if(flooded)
            {
                waterTraffic+=dt*1.153f;
                Route(lifeboat,waterTraffic+1.336f,water+.011f*Mathf.Sin(time*4));
                return;
            }
            float speed=snowy?.65f:rescue?1.194f:.856f;
            // Keep the crossing clear until the back of the tram passes.
            bool Crosses(float offset)
            {
                float t=Mathf.Repeat(traffic+offset,2*HalfLap);
                float gap=t<HalfLap?Rail-2.245f-t:2.245f+Run-Rail-(t-HalfLap);
                return gap>.735f && gap<.88f;
            }
            if(Mathf.Abs(train.localPosition.x)>1.93f ||
                !(open && Crosses(2.4f) || cars && (Crosses(13.07f) || front.Quality>0 && Crosses(6.19f)) || rescue && Crosses(9.27f) || snowy && Crosses(16.13f)))
                traffic+=speed*dt;
            if(open) Route(bus,traffic+2.4f,Ground+.011f);
            if(cars)
            {
                Route(taxi,traffic+13.07f,Ground+.011f);
                if(front.Quality>0)Route(compact,traffic+6.19f,Ground+.011f);
            }
            if(snowy) Route(plow,traffic+16.13f,Ground+.011f);
            if(rescue)
            {
                Route(engine,traffic+9.27f,Ground+.011f);
                Show(redFlash,Mathf.Sin(time*8)>0);
                Show(blueFlash,Mathf.Sin(time*8)<=0);
            }
        }

        void BuildIncidents()
        {
            for(int i=0;i<9;i++)
            {
                Vector3 p=Ring(i*2.39f)*Range(.012f,.205f);
                Spire(i%2==0?Flame:Ember,p,.117f,0,Range(.26f,.70f),6);
            }
            fire=Finish("Roof fire");
            fire.localPosition=fireSeat;
            for(int i=0;i<8;i++)
            {
                Vector3 p=V(.05f*i,.126f*i,Mathf.Sin(i*2.39f)*.104f);
                Spire(i%2==0?0x51515a:0x716871,p,.143f+i*.014f,.186f+i*.017f,.233f,6);
            }
            smoke=Finish("Smoke");
            for(int band=0;band<2;band++)
            {
                for(int i=0;i<16;i++)
                {
                    float h=Range(.022f,1.97f)+band*.85f;
                    Vector3 p=Y*h+Ring(i*2.39f+h)*(.419f+h*.42f+Range(.018f,.312f));
                    if(i%3==0) Rod(Timber,p,p+V(.119f,.154f,.091f),.043f);
                    else Box(i%2==0?Leaf:Coral,p,.092f,.047f,.139f);
                }
                if(band==0)debris=Finish("Windborne leaves and tiles");
                else flotsam=Finish("Airborne branches");
            }
            Show(fire,false);
            Show(smoke,false);
            Show(debris,false);
            Show(flotsam,false);
        }

        void Respond(float dt)
        {
            float x=fireSeat.x,z=fireSeat.z;
            float rain=front.RainAt(x,z)+front.SnowAt(x,z);
            bool highRisk=front.Degrees>=30 && front.Sun>.64f && front.Weight(x,z)>.34f &&
                front.WetAt(x,z)<.18f && heat>.18f && front.Flood<.08f;
            if(watch && (rain>.091f || front.Flood>.14f))watch=false;
            danger=Mathf.Clamp01(danger+dt*((watch?0:highRisk?.39f:-.086f)-rain));
            burning=Mathf.Clamp01(burning+dt*((danger>=.95f?.82f:-.091f)-rain*1.39f-front.Flood));
            soot=Mathf.MoveTowards(soot,Mathf.Max(burning,Mathf.InverseLerp(.6f,1,danger)*.36f),dt*.34f);
            Show(fire,burning>.008f);
            Show(smoke,soot>.014f);
            if(burning>0)
            {
                fire.localRotation=Quaternion.AngleAxis(time*88,Y);
                fire.localScale=V(1,.95f+.22f*Mathf.Sin(time*11),1)*Mathf.Sqrt(burning);
            }
            if(soot>0)
            {
                smoke.localPosition=fire.localPosition+Y*(.37f+.051f*Mathf.Sin(time*3));
                smoke.localScale=V(1,1.48f+Mathf.Sin(time*5)*.11f,1)*Mathf.Sqrt(soot);
                smoke.localRotation=Quaternion.Euler(0,front.Heading-90,-36*front.WindAt(x,z));
            }
            bool active=front.Vortex>.044f;
            Show(debris,active);
            Show(flotsam,active && front.Quality>0);
            if(!active)return;
            Vector3 center=V(front.Center.x,Mathf.Max(Ground,WeatherView.WaterHeight(front.Flood)),front.Center.y);
            debris.localPosition=center+Y*(.11f+.089f*Mathf.Sin(time*4));
            flotsam.localPosition=center+Y*(.14f+.134f*Mathf.Sin(time*2.5f));
            debris.localScale=flotsam.localScale=Vector3.one*Mathf.Sqrt(front.Vortex);
            debris.localRotation=Quaternion.AngleAxis(time*243,Y);
            flotsam.localRotation=Quaternion.AngleAxis(time*167,Y);
        }
    }
}
