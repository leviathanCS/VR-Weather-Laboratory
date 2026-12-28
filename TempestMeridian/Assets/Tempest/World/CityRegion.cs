using UnityEngine;

namespace Tempest
{
    // Geometry is authored in the same coordinates as the weather table.
    // Only Porto has the canal, tram and festival grid. Every other district
    // has its own travel path, skyline, waterline and pedestrian gathering places.
    public sealed partial class CityView
    {
        const int Scrub=0xb3a953, Sand=0xe6bc77, Cliff=0x87513d, Rust=0x954328,
            Basalt=0x413c45, Obsidian=0x251f29, Ice=0xa7deed, FrostBlue=0x7cadc4,
            Hazard=0xf09a2e, Lava=0xff4a08, Magma=0xffad29;
        int occupancy=30;
        Vector3 gathering,walkway,stop,roadRepair,shackSite,newSite;
        Vector3 serviceStart,serviceEnd;
        Transform motionA,motionB,motionC,plume,eruption,snowSlide;
        float slideAge,driftPhase;

        static Vector3 Plot(float x,float z,float rise=0)=>V(x,Ground+rise,z);

        // Eyes remain level at each stop. The third lookout faces 32° west.
        Vector3 ScenicPoint(int index)
        {
            if(index==0)return city==9?V(0,1.58f,3.434f):V(0,1.58f,4);
            if(index==1)
                return city switch {
                    1=>V(-.279f,2.489f,10.185f),2=>V(0,2.161f,8.418f),
                    3=>V(.085f,1.68f,8.318f),5=>V(-2.425f,1.725f,10.149f),
                    6=>V(-2.46f,1.748f,7.077f),7=>V(.184f,2.316f,8.524f),
                    9=>V(-3.246f,3.762f,6.148f),_=>V(0,1.68f,9.85f)};
            return city switch {
                1=>V(3.256f,2.057f,5.532f),5=>V(1.251f,1.819f,5.49f),
                6=>V(4.679f,1.721f,5.114f),7=>V(3.28f,1.82f,5.47f),
                8=>V(1.976f,1.89f,5.025f),9=>V(4.825f,2.48f,5.579f),
                _=>V(3.3f,1.72f,5.86f)};
        }

        void Region()
        {
            RegionalHorizon();
            switch(city)
            {
                case 1: AlpineResort();break;
                case 2: Nova();break;
                case 3: Archipelago();break;
                case 4: ForestLake();break;
                case 5: Valley();break;
                case 6: Aridia();break;
                case 7: Ironworks();break;
                case 8: PolarStation();break;
                case 9: Volcano();break;
            }
            LocalDetails();
            if(points.Count>0)Finish("Landscape furniture");
            if(city!=3)BuildFleet();
            BuildIncidents();
            if(city!=2) occupancy=18;
            if(city>=7)occupancy=9;
            BuildPeople();
        }

        void Activity(Vector3 walk,Vector3 square,Vector3 waiting,Vector3 repair,
                      Vector3 oldBuilding,Vector3 construction,Vector3 from,Vector3 to)
        {
            walkway=walk;
            gathering=square;
            stop=waiting;
            roadRepair=repair;
            shackSite=oldBuilding;
            newSite=construction;
            fireSeat=oldBuilding+V(-.12f,.915f,0);
            serviceStart=from;
            serviceEnd=to;
        }

        void PlaceResident(ref Resident person,int i)
        {
            int group=i%3,seat=i/3;
            Vector3 at=group==0?walkway:group==1?gathering:stop;
            person.start=at+V((seat%3-1)*.233f,.014f,(seat/3-1)*.284f);
            person.drift=X*Range(.05f,.122f)+Z*Range(.025f,.098f);
            person.door=at+V(Mathf.Sign(at.x)*.84f,.015f,.33f);
            person.party=group==1 && city<6;
        }

        void RegionalMotion(float dt,float wind,float flood)
        {
            floodLevel=WeatherView.WaterHeight(flood);
            DriveWind(dt,wind);
            float water=Mathf.Max(.392f,floodLevel);
            driftPhase+=dt*(.53f+wind*.55f);
            switch(city)
            {
                case 1: ResortMotion(dt);break;
                case 2:
                    train.localPosition=V(10.73f*Mathf.Sin(electricTime*.28f-.21f),3.037f,12.85f);
                    if(airship)airship.localPosition=V(10*Mathf.Sin(time*.102f),6.54f+.18f*Mathf.Sin(time),18.11f);
                    break;
                case 3:
                    water=Mathf.Max(.22f,floodLevel);
                    train.localPosition=V(4.62f+2.831f*Mathf.Sin(raceTime-.74f),water,6.81f);
                    sail.localPosition=V(-4.33f+2.525f*Mathf.Cos(raceTime*.92f),water,6.34f);
                    train.localRotation=Quaternion.Euler(2*Mathf.Sin(time*1.6f),0,(2+wind*5)*Mathf.Sin(time*2.7f));
                    sail.localRotation=Quaternion.Euler(2*Mathf.Cos(time*1.74f),0,(2+wind*6)*Mathf.Sin(time*1.86f));
                    break;
                case 4:
                    train.localPosition=V(10.43f*Mathf.Sin(electricTime*.161f),3.51f,16);
                    motionA.localPosition=V(-2.576f+.911f*Mathf.Sin(driftPhase*.54f),water,6.92f);
                    motionA.localRotation=Quaternion.Euler(1.7f*Mathf.Sin(time*2),0,1.36f*Mathf.Cos(time*1.76f));
                    break;
                case 5:
                    Shuttle(train,travel*.113f,serviceStart,serviceEnd);
                    motionA.localRotation=Quaternion.AngleAxis(-gust*49+35,Z);
                    break;
                case 6:
                    Shuttle(train,travel*.097f,serviceStart,serviceEnd);
                    motionA.localRotation=Quaternion.Euler(0,0,front==null?0:
                        Mathf.Clamp((front.Hour-12)*6,-44,44));
                    break;
                case 7:
                    train.localPosition=V(9.02f*Mathf.Sin(travel*.188f+.21f),.399f,6.704f);
                    motionA.localRotation=Quaternion.AngleAxis(time*69,Z);
                    break;
                case 8:
                    Shuttle(train,travel*.157f,serviceStart,serviceEnd);
                    motionA.localRotation=Quaternion.AngleAxis(electricTime*34,Y);
                    motionB.localPosition=V(-4+4.9f*Mathf.Sin(time*.181f),5.24f+.22f*Mathf.Sin(time),11.93f);
                    motionC.localRotation=Quaternion.AngleAxis(time*570,Y);
                    break;
                case 9:
                    train.localPosition=V(3.47f*Mathf.Cos(time*.36f),2.79f+.51f*Mathf.Sin(time*.43f),
                        8.44f+1.11f*Mathf.Sin(time*.36f));
                    train.localRotation=Quaternion.Euler(0,Mathf.Sin(time*.36f)*47,Mathf.Cos(time*.33f)*8);
                    eruption.localRotation=Quaternion.AngleAxis(time*36,Y);
                    eruption.localScale=V(1,.83f+.21f*Mathf.Sin(time*3.1f),1);
                    break;
            }
            if(plume)
            {
                float clean=front==null?0:front.RainAt(plume.localPosition.x,plume.localPosition.z);
                plume.localScale=V(1,.88f+.12f*Mathf.Sin(time*1.09f)-.41f*clean,1);
                plume.localRotation=Quaternion.Euler(0,front==null?0:front.Heading-90,-11-wind*35);
            }
        }

        static void Shuttle(Transform obj,float phase,Vector3 a,Vector3 b)
        {
            obj.localPosition=Vector3.Lerp(a,b,.5f+.5f*Mathf.Sin(phase));
            obj.localRotation=Quaternion.LookRotation((b-a)*(Mathf.Cos(phase)<0?-1:1),Y);
        }

        void Services(float dt)
        {
            if(!bus)return;
            bool submerged=WeatherView.WaterHeight(front.Flood)>Ground+.064f;
            bool help=burning>.064f || front.Thunder>.47f || front.Blackout;
            bool clearing=(front.Snow>.15f || front.SnowCoverAt(stop.x,stop.z)>.17f) && (city==1 || city==2 || city==8);
            bool day=morale>=40 && power>0 && front.Hour>5 && front.Hour<23;
            bool transport=city==2 || city==7 || city==4 || city==1;
            Show(lifeboat,submerged);
            Show(engine,!submerged && help);
            Show(plow,!submerged && !help && clearing);
            Show(bus,!submerged && !help && !clearing && day && transport);
            Show(compact,false);
            Show(taxi,city==2 && trade>=40 && !submerged && day);
            if(city==5 || city==6 || city==8) Show(train,trade>=40 && !submerged && !help && !clearing);
            traffic+=dt*(help?.248f:.161f);
            if(submerged)
            {
                Vector3 p=serviceStart,q=serviceEnd;
                p.y=q.y=WeatherView.WaterHeight(front.Flood);
                Shuttle(lifeboat,traffic,p,q);
            }
            else
            {
                if(help)
                {
                    Show(redFlash,Mathf.Sin(time*8)>0);
                    Show(blueFlash,Mathf.Sin(time*8)<=0);
                }
                Shuttle(help?engine:clearing?plow:bus,traffic,serviceStart,serviceEnd);
                if(city==2)Shuttle(taxi,traffic+.35f,serviceEnd+X*.57f,serviceStart+X*.57f);
            }
        }

        void RegionalHorizon()
        {
            int ground=city switch
            {
                1=>0xe3eff6,2=>Concrete,3=>Reef,4=>0x799253,5=>Turf,6=>Sand,
                7=>0x736e69,8=>0xc3e6ee,_=>0x52434a
            };
            if(city==3)Patch(Reef,V(0,.22f,32.01f),107,61);
            else
            {
                Box(ground,V(0,.28f,15.81f),36,.16f,28.38f);
                Patch(city==8?DeepBay:ground,V(0,.19f,34),137,65);
            }
            for(int i=0;i<30;i++)
            {
                float a=i*.20944f;
                Vector3 p=Ring(a)*Range(23,34)+Z*10;
                float h=city switch
                {
                    1=>Range(7,14),2=>Range(1.6f,3.8f),3=>Range(.6f,3.1f),4=>Range(4,8),
                    5=>Range(1.5f,4.2f),6=>Range(2,5),7=>Range(3,6),8=>Range(5,9),_=>Range(5,10)
                };
                int stone=city switch
                {
                    1=>0x61778e,2=>0x537487,3=>0x458481,4=>0x365f5c,5=>0x6a9852,
                    6=>0xbf7043,7=>0x655b61,8=>0x8dbfd1,_=>0x4c3a45
                };
                if(city==6 || city==7)
                {
                    float r=Range(3,7);
                    Spire(stone,p,r,r*.726f,h,7);
                    Spire(city==6?0xd89a62:0x756875,p+Y*h,r*.747f,r*.58f,h*.192f,7);
                }
                else Ridge(p,Range(4,8),p+V(Range(-2,2),h,Range(-2,2)),stone,i);
                if(i%10==9)Finish("Horizon "+i/10);
            }
        }

        // Irregular elliptical terraces, rock outcrops and lake rims share a
        // watertight perimeter. A constant radius would make distant hills repetitive.
        void Mound(int side,int cap,Vector3 p,float w,float d,float height,float shoulder=.38f,float warp=.11f,int count=17)
        {
            if(height>.31f&&p.y<1.1f)Footprint(p,w*.79f,d*.79f,Solid,true);
            Vector3 Edge(int i)
            {
                float a=i%count*Mathf.PI*2/count;
                float jitter=1+warp*(.72f*Mathf.Sin(5*a+p.x)+.46f*Mathf.Cos(3*a+p.z));
                return V(w*Mathf.Sin(a)*jitter,0,d*Mathf.Cos(a)*jitter);
            }
            Vector3 peak=p+Y*height;
            for(int i=0;i<count;i++)
            {
                Vector3 a=Edge(i),b=Edge(i+1);
                Quad(side,p+a,p+b,peak+b*shoulder,peak+a*shoulder);
                Triangle(cap,peak+a*shoulder,peak+b*shoulder,peak);
            }
        }

        void Pool(int water,Vector3 center,float w,float d,int shore)
        {
            Footprint(center,w*.94f,d*.94f,Water,true);
            Mound(shore,shore,center,w,d,.019f,.952f);
            Mound(water,water,center+Y*.018f,w*.93f,d*.93f,.009f,.982f);
        }

        void Lane(Vector3 from,Vector3 to,float width,int surface,bool stripe=false)
        {
            Vector3 right=Vector3.Cross(Y,to-from).normalized;
            Vector3 side=right*width*.5f;
            Quad(surface,from-side,to-side,to+side,from+side);
            if(!stripe)return;
            for(int i=-1;i<=1;i+=2)
            {
                Vector3 offset=side*i*.924f+Y*.002f;
                Lane(from+offset,to+offset,.018f,0xc0bca8);
            }
            int n=Mathf.Max(1,Mathf.FloorToInt(Vector3.Distance(from,to)*1.78f));
            for(int k=0;k<n;k++)
                Lane(Vector3.Lerp(from,to,(k+.17f)/n)+Y*.002f,Vector3.Lerp(from,to,(k+.67f)/n)+Y*.002f,.021f,Chalk);
        }

        void Grove(float x,float z,float w,float d,int count,float min,float max)
        {
            for(int i=0;i<count;i++)
                Tree(x+Range(-w,w),z+Range(-d,d),Range(min,max));
        }

        void Pole(Vector3 basePoint,int accent=Brass)
        {
            Spire(Iron,basePoint,.035f,.023f,.631f);
            Spire(accent,basePoint+Y*.553f,.042f,.044f,.054f);
            Box(Iron,basePoint+Y*.623f,.211f,.051f,.074f);
            Box(WindowGold,basePoint+Y*.594f,.195f,.031f,.063f);
            Spill(basePoint,.841f,1);
            Cast(basePoint,.061f,.067f,.65f,.7f);
        }
    }
}
