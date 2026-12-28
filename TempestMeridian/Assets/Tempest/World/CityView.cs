using UnityEngine;

namespace Tempest
{
    /// <summary>Ten distinct regions with moving traffic and weather-sensitive residents.</summary>
    public sealed partial class CityView : MonoBehaviour
    {
        const float Ground = .36f, Rail = 5.02f, Canal = 6.72f;
        const int Chalk = 0xfff0ce, Snow = 0xf2f9fb, InkBlue = 0x243b51, Steel = 0x496377,
            Timber = 0x805047, Brass = 0xffb536, Signal = 0xf45242, Teal = 0x128689,
            Window = 0x275877, Yellow = 0xffd768, Coral = 0xec704e, Slate = 0x415c70;
        const int RoomLight=0xffce81, SkyGlass=0x70a5b5, BlueGlass=0x37637d;
        static readonly int[] PortWalls = { 0xf1c47c, 0xe68c75, 0x8cbbaf, 0xf5e0bb, 0xdd9c76, 0xedce94 };
        static readonly int[] Roofs = { 0xb6503a, 0xd5734f, 0xa65043, 0xc26343, 0x387a7c };
        static readonly int[] TimberWalls = { 0xffebc9, 0xc8875a, 0xa96046, 0xffba57, 0xe5ddd2 };
        static readonly int[] Glass = { 0x2b7690, 0x3271a4, 0x4583a6, 0x34a7aa, 0x475c8a, 0x5baab8 };
        static readonly int[] Fiesta = { Signal, Teal, Brass, Chalk, 0x3694c8 };
        System.Random random;
        int city;
        float time, travel, gust;
        Transform train, launch, sail, flecks, rotor, gondola, airship, cyclists, walkers;
        Vector3 rotorCenter;
        public Vector3 TramPosition => train ? train.position : transform.position;

        float Range(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());
        int Pick(int[] colors) => colors[random.Next(colors.Length)];

        public void Build(int level)
        {
            city = Mathf.Clamp(level, 0, 9);
            random = new System.Random(430201 + city * 137);
            Shader.SetGlobalFloat("_MeridianDistrict",city);
            PreparePalette();
            if(city==0)Porto();
            else Region();
            if(saplings.Count>0) BuildOrchard();
            BuildAftermath();
            BuildOutcomes();
            UploadMaps();
            swatches.Apply(false, false);
            Climate(0,0,0,0,0);
            Tick(0, 0, 0);
        }

        void Porto()
        {
            Landscape();
            Waterfront();
            for (int sign = -1; sign <= 1; sign += 2)
            {
                for (int row = 0; row < 6; ++row)
                {
                    Street(sign, row);
                    if (row == 0 || row == 2 || row == 5)
                        Finish((sign < 0 ? "West " : "East ") + (row == 0 ? "quay" : row == 2 ? "square" : "district"));
                }
            }
            Promenade();
            Landmarks();
            Vehicles();
            Cultivate();
            Harbour();
            BuildLife();
        }

        public void Tick(float dt, float wind, float flood)
        {
            if (!train) return;
            time += dt;
            if(city==3)
            {
                raceSpeed=(.17f+.63f*(front==null?wind:front.WindAt(2.2f,Canal)))*(1-.98f*frozen)*(1-.52f*flood);
                raceTime+=dt*raceSpeed;
            }
            gust += dt * (.22f + 2.8f * wind);
            travel += dt * (1f - Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.08f,.48f,flood)));
            if (front==null || !front.Blackout) electricTime+=dt * power * (1f - Mathf.InverseLerp(.08f,.48f,flood));
            if(city!=0) { RegionalMotion(dt,wind,flood);return; }
            float tramPhase = electricTime*.075f - .105f;
            train.localPosition = V(Mathf.Sin(tramPhase) * 12.35f, Ground+.012f, Rail);
            floodLevel = WeatherView.WaterHeight(flood);
            UpdateWater();
            DriveWind(dt,wind);
            // Both craft remain between bridge piers, even on a flooded street.
            RideWater(launch,0,.5904f*Mathf.Cos(time*.24f-.8f),dt);
            RideWater(sail,1,-.3863f*Mathf.Sin(time*.174f),dt);
            if (rotor)
            {
                rotor.localPosition = rotorCenter;
                rotor.localRotation = Quaternion.AngleAxis(-gust * 42f, Vector3.forward);
            }
            if (gondola)
            {
                float t = Mathf.Sin(electricTime*.165f-.45f);
                gondola.localPosition = V(7.85f*t,5.24f+.58f*t,13.5f);
                gondola.localRotation = Quaternion.Euler(Mathf.Sin(time*2.1f)*(2+wind*7),0,0);
            }
            if (airship) airship.localPosition = V(14*Mathf.Sin(time*.058f-.32f), 5.85f+.14f*Mathf.Sin(time), 15.99f);
            cyclists.localPosition = V(-6.45f+Mathf.Sin(travel*.21f+.83f)*4.75f,Ground,4.33f);
            walkers.localPosition = V(4.05f+Mathf.Sin(travel*.143f-.75f)*2.9f,Ground+.005f+.009f*Mathf.Abs(Mathf.Sin(travel*7)),5.339f);
            cyclists.localRotation=Quaternion.Euler(0,Mathf.Cos(travel*.21f+.83f)>0?0:180,Mathf.Sin(travel*7.4f)*1.3f);
            if(beaconLight) beaconLight.localRotation=Quaternion.AngleAxis(electricTime*69,Y);
            bool passable = morale>=40 && floodLevel < Ground+.035f && (front==null ||
                (front.RainAt(walkers.localPosition.x,5.34f)<.12f && front.WindAt(-3,4)<.58f && front.Hour>5 && front.Hour<22));
            if (walkers.gameObject.activeSelf != passable)
            {
                walkers.gameObject.SetActive(passable);
                cyclists.gameObject.SetActive(passable);
            }
        }

        void Landscape()
        {
            // Leeward ridges and irregular snow lines, with a low gap at the ocean.
            for (int s = 0; s < 4; ++s)
            {
                for (int k = 0; k < 10; ++k)
                {
                    float a = (s*10+k-5) * Mathf.PI/20f;
                    Vector3 dir = Ring(a);
                    Vector3 p = Z*8f + dir*Range(26,35);
                    float h = Range(4.8f,9f) * (city == 1 ? 1.53f : city==4 ? 1.33f : city==3 ? .49f : .91f);
                    if (dir.z < -.3f) h *= .53f;
                    float r = Range(5f,9f);
                    Vector3 peak = p + V(Range(-2f,2f),h,Range(-1f,1f));
                    int rock = city == 1 ? (k%2==0 ? 0x567d90 : 0x7495a8) : (k%2==0 ? 0x588f94 : 0x699ea1);
                    Ridge(p,r,peak,rock,k+17*s);
                    Vector3 hill = Z*10 + dir * Range(20.3f,24f);
                    if (dir.z > -.4f || city == 1)
                        Spire(city==1 || city==4 ? 0x498078 : k%2==0 ? 0x81b36a : 0x65a878,
                            hill, Range(4,6), .6f, Range(1.7f,4.6f)*(city==3?.36f:1), 7);
                }
                Finish("Distant range " + s);
            }
        }

        void Waterfront()
        {
            int sea = city == 1 ? AlpineBay : city == 2 ? DeepBay : city==3 ? Reef : city==4 ? River : Bay;
            // The bay starts beyond the factory floor. The lake and channel rise independently.
            Patch(sea,V(0,.212f,34.01f),130,65);
            int paving = city == 1 ? 0xbfb8ab : city == 2 ? Concrete : city==4 ? 0xaca38e : PaleStone;
            int edge = city == 1 ? 0x736e72 : 0x997e6c;
            int road = city == 2 ? Asphalt : Road;
            // Width and pier geometry leave the central axis unobstructed.
            void Quay(float left,float right,float front,float back,float underside)
            {
                var middle=V((left+right)*.5f,0,(front+back)*.5f);
                Box(edge,middle+Y*((.34f+underside)*.5f),right-left,.34f-underside,back-front);
                Box(paving,middle+Y*.35f,right-left,.02f,back-front);
            }
            Quay(-14,.88f,1.62f,5.72f,.19f);
            Quay(3.23f,14,1.62f,5.72f,.19f);
            Quay(.88f,3.23f,1.62f,1.86f,.19f);
            Quay(.88f,3.23f,4.14f,5.72f,.323f);
            if (city==3)
            {
                Quay(-14,-7.77f,7.72f,22.5f,.19f);
                Quay(-4.84f,4.84f,7.72f,22.5f,.19f);
                Quay(7.77f,14,7.72f,22.5f,.19f);
                for(int s=-1;s<=1;s+=2)
                    for(int i=0;i<2;i++)
                    {
                        float x=6.305f*s,z=10.3f+5.68f*i;
                        Quay(x-1.465f,x+1.465f,z-.42f,z+.42f,.277f);
                        for (int j=-1;j<=1;j+=2)
                        {
                            Box(Chalk,V(x,.54f,z+.39f*j),2.93f,.04f,.05f);
                            for(int k=-5;k<=5;k++)
                                Box(Cobalt,V(x+.28f*k,.44f,z+.39f*j),.051f,.17f,.051f);
                        }
                    }
            }
            else Quay(-14,14,7.72f,22.5f,.19f);
            for (int k=-1; k<=1; ++k)
            {
                float x = 8.5f*k;
                Box(edge,V(x,.30f,Canal),2.02f,.075f,2.04f);
                Box(paving,V(x,.348f,Canal),2.06f,.024f,2.04f);
                int trim = city == 2 ? Signal : city == 1 ? Timber : Teal;
                for (int s=-1; s<=1; s+=2)
                {
                    float bx = x+s*.96f;
                    Box(trim,V(bx,.517f,Canal),.038f,.032f,2.13f);
                    Box(trim,V(bx,.444f,Canal),.018f,.018f,2.1f);
                    for (int b=-4; b<=4; ++b)
                        Box(trim, V(bx,.422f,Canal+.26f*b),.035f,.19f,.035f);
                }
                Patch(road,V(x,.363f,12.05f),1.22f,20.8f);
                for (int i=0; i<41; ++i)
                    if (i<5 || i>7) Patch(Chalk,V(x,.366f,1.94f+i*.50f),.021f,.23f);
            }
            Patch(road,V(0,.365f,Rail),27.99f,.94f);
            for (int side=-1; side<=1; side+=2)
            {
                float trackZ = Rail+.10f*side;
                Box(0x263e50,V(0,.368f,trackZ),27.99f,.006f,.03f);
                Box(0xc0caca,V(0,.372f,trackZ),27.99f,.006f,.014f);
                Box(Chalk,V(0,.374f,3.67f+side*2.03f),27.98f,.026f,.046f);
                for (int q=0; q<6; q++)
                    Patch(Chalk,V(side*.70f,.369f,Rail-.36f+q*.143f),.16f,.068f);
                for (int q=0; q<5; q++)
                    Patch(Chalk,V(-.44f+q*.22f,.369f,Rail+.565f*side),.103f,.14f);
                for (int i=0; i<7; ++i)
                {
                    float x = side*(1.70f+1.86f*i);
                    Lamp(x, 5.48f);
                    Box(InkBlue,V(x,.68f,4.57f),.027f,.66f,.027f);
                    Box(InkBlue,V(x,1f,4.807f),.022f,.023f,.50f);
                }
                for (int i=0; i<7; ++i)
                {
                    float z = 2.14f+2.89f*i;
                    if (i==0 || i==1) continue;
                    Lamp(side*.83f,z);
                    Tree(side*1.13f,z+.47f,i%2==0 ? .73f : .94f);
                }
                for (int i=0; i<7; ++i)
                {
                    float x = side*(.76f + i*.285f);
                    Box(Teal,V(x,.484f,1.674f),.038f,.252f,.038f);
                    Box(Brass,V(x,.619f,1.674f),.055f,.034f,.055f);
                }
                Box(Teal,V(side*1.61f,.577f,1.674f),1.71f,.032f,.037f);
                Box(Teal,V(side*1.61f,.47f,1.674f),1.71f,.02f,.025f);
                Tree(side*3.13f,2.09f,.76f);
                Tree(side*2.99f,3.95f,.89f);
            }
            Box(InkBlue,V(0,.988f,Rail),27.8f,.009f,.009f);
            Pavement();
            Finish("Boulevard and bridges");
            Lake(sea);
            for (int i=0; i<80; ++i)
            {
                float x = Range(-13.5f,13.5f);
                float z = Range(5.77f,7.68f);
                Patch(i%5==0 ? Snow : 0x76d7d4,V(x,0,z),Range(.06f,.49f),Range(.008f,.026f));
            }
            flecks = Finish("Water glints");
        }

        void Lamp(float x, float z)
        {
            Vector3 p = V(x,Ground,z);
            Spill(p,.834f,1);
            Cast(p,.052f,.052f,.56f,.62f);
            Spire(Iron,p,.022f,.012f,.435f);
            Spire(Iron,p,.051f,.029f,.137f);
            Spire(Brass,p+Y*.142f,.034f,.033f,.015f);
            Spire(Steel,p+Y*.371f,.018f,.036f,.041f);

            Box(Brass,p+Y*.43f,.064f,.028f,.064f);
            Spire(city==2?IceLED:Glimmer,p+Y*.438f,.038f,.054f,.102f);
            Box(InkBlue,p+Y*.545f,.115f,.028f,.115f);
            Spire(InkBlue,p+Y*.559f,.072f,0,.057f,4);
            for(int i=-1;i<=1;i+=2)
                Box(Slate,p+V(.041f*i,.488f,-.04f),.008f,.094f,.008f);
        }

        void Tree(float x, float z, float size,float rise = 0)
        {
            Vector3 p = V(x,Ground+rise,z);
            Cast(p,.32f*size,.36f*size,.82f*size,.66f);
            Patch(0x7a715c,p+Y*.0026f,.235f*size,.235f*size);
            Footprint(p,BodyRadius+.095f*size,BodyRadius+.095f*size,Solid,true);
            saplings.Add((p,size,size*Range(.18f,.31f)));
        }
    }
}
