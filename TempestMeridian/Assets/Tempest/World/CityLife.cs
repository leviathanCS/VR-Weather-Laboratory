using UnityEngine;
using UnityEngine.Rendering;

namespace Tempest
{
    public sealed partial class CityView
    {
        Front front;
        int season;
        float electricTime,heat,peopleClock;
        Transform holidays,fountain,springFlowers,harvest;
        Mesh crowd;
        Vector3[] restPeople,walkingPeople;
        int[] peopleSource;

        struct Resident
        {
            public Vector3 start,drift,door;
            public float size,escape,parasol,yaw;
            public int ground,legs,body,arms,umbrella,end;
            public bool party,returning;
        }
        readonly Resident[] residents=new Resident[30];

        static void Show(Transform item,bool visible)
        {
            if(item && item.gameObject.activeSelf!=visible) item.gameObject.SetActive(visible);
        }

        void BuildLife()
        {
            // Market square and the boulevard. Small seasonal details change in batches.
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 p=V(s*1.694f,Ground,13.065f);
                Box(Timber,p+Y*.133f,.564f,.266f,.577f);
                Box(Chalk,p+Y*.269f,.611f,.04f,.62f);
                for(int j=-1;j<=1;j+=2)
                    Box(Timber,p+V(j*.236f,.395f,0),.033f,.79f,.033f);
                for(int k=-3;k<=3;k++)
                    Box(k%2==0?Snow:s==1?Signal:Teal,p+V(k*.095f,.748f,0),.095f,.086f,.687f);
                for(int j=0;j<7;j++)
                    Spire(j%2==0?Signal:Sprout,p+V((j-3)*.075f,.29f,-.175f),.044f,.031f,.061f,5);
                Box(Timber,V(s*1.47f,.979f,12.475f),.03f,1.235f,.03f);
            }
            Vector3 last=V(-1.47f,1.584f,12.475f);
            for(int i=1;i<=16;i++)
            {
                Vector3 next=V(-1.47f+2.94f*i/16,1.584f-.171f*Mathf.Sin(i*Mathf.PI/16),12.475f);
                Rod(InkBlue,last,next,.009f);
                Box(i%3==0?Berry:Glimmer,next-Y*.037f,.047f,.075f,.047f);
                last=next;
            }
            arcade=Finish("Market stalls and arcade lights");
            for(int j=0;j<2;j++)
            {
                for(int s=-1;s<=1;s+=2)
                    for(int i=0;i<8;i++)
                    {
                        Vector3 p=V((1.11f+i*.192f)*s,Ground,4.23f);
                        if(j==0)
                        {
                            Box(Timber,p+Y*.05f,.179f,.101f,.154f);
                            Spire(Leaf,p+Y*.101f,.073f,.032f,.104f,5);
                            Spire(i%2==0?0xff7c92:Yellow,p+Y*.183f,.053f,.043f,.068f,6);
                        }
                        else
                        {
                            Spire(i%3==0?Brass:0xe37b24,p,.079f,.069f,.122f,8);
                            Spire(Leaf,p+Y*.122f,.016f,.011f,.039f,4);
                        }
                    }
                if(j==0) springFlowers=Finish("Spring flower boxes");
                else harvest=Finish("Autumn pumpkins");
            }
            Show(harvest,false);
            Show(holidays,city==1);
            Show(fountain,city!=1);
            BuildFleet();
            BuildIncidents();
            BuildPeople();
        }

        public void Life(float dt,Front weather)
        {
            if(weather==null || !train) return;
            front=weather;
            season=Mathf.RoundToInt(front.Season)%4;
            bool winter=season==3 || (city==1 && season!=1);
            Show(fountain,!winter);
            Show(jets,(city!=0 || !winter) && reserve>=.4f && power>0 && !front.Blackout && frozen<.49f);
            Show(holidays,winter);
            Show(springFlowers,season==0 && !winter && habitat>=40 && reserve>=.4f);
            Show(harvest,season==2 && !winter && habitat>=40 && reserve>=.4f);
            StreetPulse(dt);
            Show(beaconLight,!front.Blackout && power>0);
            if(waterwheel)
            {
                waterwheel.localRotation=Quaternion.AngleAxis(-flow*47,Z);
                mountainTrain.localPosition=V(10.43f*Mathf.Sin(electricTime*.161f),3.51f,16);
            }
            Respond(dt);
            if(city==0)DriveFleet(dt);
            else Services(dt);
            peopleClock-=dt;
            if(peopleClock<=0)
            {
                float interval=1f/(12+7*front.Quality);
                MovePeople(Mathf.Max(dt,interval));
                peopleClock=Mathf.Max(0,peopleClock+interval);
            }
        }

        void BuildPeople()
        {
            // Interleave locations so lower quality settings still cover the
            // whole district. Morale then selects how many of those slots fill.
            for(int i=0;i<occupancy;i++)
            {
                int s=(i%2==0?-1:1),slot=i%10,tier=i/10;
                ref Resident person=ref residents[i];
                person.size=Range(.82f,1.08f);
                int coat=Fiesta[(i*3+tier)%5];
                int skin=i%3==0?0xb8724d:0xe6a376;
                if(slot<2)
                {
                    person.start=V(s*.783f,.37f,2.19f+.81f*tier);
                    person.drift=Z*.273f;
                    person.door=V(s*1.84f,.37f,4.39f);
                }
                else if(slot<4)
                {
                    person.start=V(s*.779f,.37f,6.016f+tier*.656f);
                    person.drift=Z*.289f;
                    person.door=V(s*.762f,.37f,8.15f);
                }
                else if(slot<6)
                {
                    person.start=V(s*(1.246f+tier*.658f),.37f,5.539f);
                    person.drift=X*.274f;
                    person.door=V(s*3.646f,.37f,5.549f);
                }
                else
                {
                    person.party=true;
                    person.start=V(s*(.226f+tier*.291f),.371f,12.758f+(slot>=8?.583f:0)+Range(-.1f,.1f));
                    person.drift=Z*.109f;
                    person.door=V(s*1.58f,.37f,13.637f);
                }
                if(city!=0) PlaceResident(ref person,i);
                person.ground=points.Count;
                for(int k=0;k<8;k++)
                    Triangle(slot>=6?Blacktop:0x867869,Vector3.zero,
                        Ring(k*.785398f)*.085f,Ring((k+1)*.785398f)*.085f);
                person.legs=points.Count;
                for(int k=-1;k<=1;k+=2)
                {
                    Vector3 foot=V(k*.019f,.007f,0);
                    Spire(i%3==0?Iron:InkBlue,foot,.014f,.018f,.113f,5,false);
                    Box(0x27242b,foot-Z*.008f,.032f,.018f,.051f);
                }
                person.body=points.Count;
                // Separate hem, waist and shoulders. The stepped hairline leaves
                // the face visible under both summer caps and winter beanies.
                Spire(coat,Y*.104f,.044f,.037f,.045f,7,false);
                Spire(coat,Y*.149f,.037f,.047f,.052f,7);
                Spire(skin,Y*.194f,.018f,.016f,.034f,6,false);
                Spire(skin,Y*.218f,.017f,.029f,.017f,7,false);
                Spire(skin,Y*.235f,.029f,.027f,.037f,7,false);
                int hair=i%3==0?0x44332b:i%3==1?0x9b6236:0x322622;
                int hat=(city==1 || i%5==1)?Fiesta[(i+3)%5]:hair;
                Spire(hair,Y*.254f+Z*.012f,.026f,.027f,.019f,7,false);
                Spire(hat,Y*.258f,.032f,.021f,.02f,8);
                if(city==1 || i%5==1)Spire(Chalk,Y*.277f,.011f,.006f,.012f,5);
                else if(i%3==0)Box(hair,Y*.249f+Z*.028f,.037f,.064f,.021f);
                Rect(0x322622,V(-.011f,.245f,-.028f),Y*.003f,X*.003f);
                Rect(0x322622,V(.011f,.245f,-.028f),Y*.003f,X*.003f);
                if(i%2==1)
                {
                    Box(Timber,V(0,.17f,.044f),.055f,.066f,.024f);
                    Box(Oak,V(0,.18f,.057f),.05f,.015f,.009f);
                }
                else
                {
                    int scarf=coat==Chalk?Signal:Chalk;
                    Spire(scarf,Y*.192f,.047f,.038f,.017f,7);
                    Box(scarf,V(.017f,.173f,-.037f),.016f,.057f,.011f);
                }
                person.arms=points.Count;
                for(int k=-1;k<=1;k+=2)
                {
                    Vector3 wrist=V(.053f*k,k>0?.149f:.123f,k>0?-.039f:-.008f);
                    Vector3 elbow=V(.054f*k,.162f,.002f);
                    Rod(coat,V(.033f*k,.19f,0),elbow,.025f);
                    Rod(coat,elbow,wrist,.023f);
                    Spire(skin,wrist-Y*.01f,.009f,.011f,.022f,5);
                }
                person.umbrella=points.Count;
                Rod(Steel,V(.054f,.137f,-.038f),V(.019f,.357f,-.01f),.008f);
                for(int j=0;j<10;j++)
                {
                    int c=j%5==0?Snow:coat;
                    Vector3 a=Ring(j*.6283185f),b=Ring((j+1)*.6283185f);
                    Vector3 edge=V(.016f,.298f,-.01f),ridge=edge+Y*.046f;
                    Vector3 u=edge+a*.15f,v=edge+b*.15f;
                    Vector3 l=ridge+a*.102f,r=ridge+b*.102f;
                    Quad(c,u,v,r,l);
                    Triangle(c,l,r,ridge+Y*.018f);
                    Triangle(c,v,u,ridge+Y*.011f);
                }
                person.end=points.Count;
            }
            restPeople=points.ToArray();
            walkingPeople=new Vector3[points.Count];
            var corners=new MotionCorners(restPeople.Length);
            for(int i=0;i<occupancy;i++)
            {
                ref var actor=ref residents[i];
                corners.Group(restPeople,actor.ground,actor.legs);
                corners.Group(restPeople,actor.legs,actor.body);
                corners.Group(restPeople,actor.body,actor.arms);
                corners.Group(restPeople,actor.arms,actor.umbrella);
                corners.Group(restPeople,actor.umbrella,actor.end);
            }
            peopleSource=corners.Source;
            crowdNode=Finish("Residents and umbrellas",true,true);
            crowd=crowdNode.GetComponent<MeshFilter>().sharedMesh;
            crowd.bounds=new Bounds(V(0,1.3f,9),V(22,4,19));
            MovePeople(0);
        }

        void MovePeople(float step)
        {
            int active=front==null?residents.Length:Mathf.Min(residents.Length,10+front.Quality*10);
            active=Mathf.Min(active,occupancy);
            bool festivalDay=city==0 && front!=null && morale>=40 && front.Hour>5 && front.Hour<22;
            int outside=Mathf.RoundToInt(active*publicLife);
            if(step>0 && outside==0 && VisibleResidents==0)return;
            FestivalVisitors=0;
            VisibleResidents=0;
            touchWorld?.People.Clear();
            for(int i=0;i<occupancy;i++)
            {
                ref Resident person=ref residents[i];
                Vector3 home=person.start;
                bool guest=festivalDay&&person.party&&i<active;
                bool offstage=i>=outside&&!guest;
                bool dance=person.party && morale>=55 && person.escape<.08f;
                float breeze=0;
                float phase=time*(dance?1.77f:.75f)+i*2.39f;
                Vector3 origin=home+person.drift*Mathf.Sin(phase);
                if(step==0)person.escape=offstage?1:0;
                if(offstage)person.returning=true;
                else if(person.escape<=0)person.returning=false;
                bool entering=false;
                if(front!=null && i<active)
                {
                    float wind=front.WindAt(home.x,home.z),rain=front.RainAt(home.x,home.z);
                    float risk=front.Weight(home.x,home.z)*Mathf.Max(front.Thunder,front.Vortex);
                    breeze=wind*Mathf.Sin(front.Heading*Mathf.Deg2Rad);
                    // The audience folds its umbrellas when the showers pass.
                    // A little hysteresis avoids changing direction at the rain edge.
                    float threshold=person.returning?.061f:.115f;
                    bool shelter=offstage || wind>.64f || risk>.34f || front.Flood>.103f ||
                        (person.party && rain>threshold) ||
                        (front.Hour<5 || front.Hour>22.4f) || ((front.Blackout || power==0) && person.party);
                    if(shelter){person.returning=true;dance=false;}
                    entering=!shelter;
                    float speed=front.Flood>.103f?1.95f:shelter?.735f+.08f*(i%4):.356f+.063f*(i%5);
                    person.escape=Mathf.MoveTowards(person.escape,shelter?1:0,step*speed);
                    person.parasol=Mathf.MoveTowards(person.parasol,rain>.088f && wind<.67f?1:0,step*4);
                }
                float size=i<active?person.size*(1-Mathf.InverseLerp(.82f,1,person.escape)):0;
                if(size<=0)
                {
                    for(int j=person.ground;j<person.end;j++) walkingPeople[j]=home;
                    continue;
                }
                VisibleResidents++;
                if(guest&&person.escape<.12f)FestivalVisitors++;
                origin=Vector3.Lerp(origin,person.door,person.escape);
                if(touchWorld!=null)
                {
                    var body=TouchShape.Cylinder(origin,origin+Y*(.322f*size),.093f*size);
                    body.Id=SurfaceId.City;body.Soft=true;touchWorld.People.Add(body);
                    if(person.parasol>.08f)
                    {
                        var fabric=TouchShape.Ball(origin+Y*(size*(.19f+.156f*person.parasol))+X*(breeze*.084f*size),
                            V(.194f,.052f,.194f)*(person.parasol*size));
                        fabric.Id=SurfaceId.City;fabric.Soft=true;touchWorld.People.Add(fabric);
                    }
                }
                Vector3 move=Vector3.Lerp(person.drift*Mathf.Cos(phase),entering?home-person.door:person.door-home,
                                          Mathf.Clamp01(person.escape*7));
                float heading=dance && person.escape<.08f ? Mathf.Sin(phase)*.36f:
                            Mathf.Atan2(-move.x,-move.z);
                person.yaw=step==0 ? heading*Mathf.Rad2Deg :
                    Mathf.MoveTowardsAngle(person.yaw,heading*Mathf.Rad2Deg,step*318);
                float forward=Mathf.Cos(person.yaw*Mathf.Deg2Rad),right=Mathf.Sin(person.yaw*Mathf.Deg2Rad);
                float stride=Mathf.Sin(time*(person.escape>.05f?14:7)+i*3.08f);
                float cheer=dance?Mathf.SmoothStep(0,1,.43f+.59f*Mathf.Sin(i*1.8f+time*2.83f)):0;
                float armSin=Mathf.Sin(cheer*2.09f),armCos=Mathf.Cos(cheer*2.09f);
                float hop=Mathf.Abs(stride)*(dance && person.escape<.08f?.026f:.005f);
                for(int j=person.ground;j<person.end;j++)
                {
                    int source=peopleSource[j];
                    if(source!=j){walkingPeople[j]=walkingPeople[source];continue;}
                    Vector3 v=restPeople[j];
                    if(j<person.legs)
                    {
                        walkingPeople[j]=origin+v*size;
                        continue;
                    }
                    if(j<person.body)
                    {
                        float left=v.x<0?-1:1;
                        v.z+=left*(.113f-v.y)*stride*.43f;
                        v.y+=Mathf.Max(0,left*stride)*.008f;
                    }
                    else if(j>=person.umbrella)
                    {
                        v=Y*.19f+(v-Y*.19f)*person.parasol;
                        v.x+=(v.y-.19f)*breeze*.47f;
                    }
                    else if(j>=person.arms)
                    {
                        float swing=(.19f-v.y)*stride*.36f*(v.x<0?1:person.parasol-1);
                        v.z+=swing;
                        if(cheer>0&&(i%4==0||v.x*(i%2==0?1:-1)>0))
                        {
                            float side=Mathf.Sign(v.x);
                            float vx=Mathf.Abs(v.x)-.033f,vy=v.y-.19f;
                            v.x=side*(.033f+vx*armCos-vy*armSin);
                            v.y=.19f+vx*armSin+vy*armCos;
                        }
                    }
                    walkingPeople[j]=new Vector3(origin.x+(v.x*forward+v.z*right)*size,origin.y+(v.y+hop)*size,
                        origin.z+(v.z*forward-v.x*right)*size);
                }
            }
            Show(crowdNode,VisibleResidents>0);
            if(VisibleResidents>0)crowd.SetVertices(walkingPeople,0,walkingPeople.Length,MeshUpdateFlags.DontRecalculateBounds);
        }
    }
}
