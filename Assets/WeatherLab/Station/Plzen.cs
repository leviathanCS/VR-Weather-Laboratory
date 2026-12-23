using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using static WeatherLab.Station.Geometry;

namespace WeatherLab.Station
{
    // One world unit per metre. See Tools/ImportSquare.py and Docs/ThirdPartyAssets.md.
    internal sealed partial class Plzen
    {
        const float Street=-26;
        readonly List<Transform> people=new(), umbrellas=new(), cars=new(), trams=new();
        readonly List<Vector3[]> routes=new();
        readonly Vector3[] road;
        readonly float roadLength;
        readonly Material mat;
        readonly Transform root;
        readonly int[] colours={0x156c73,0xcd563c,0x354256,0xcd9340,0x48435c,0xebe0cb,0x492c29};

        public Plzen(Transform parent,Material material)
        {
            root=Group(parent,"Náměstí Republiky • SITMP 2024",V(0,Street,0)).transform;
            mat=material;
            var g=new Geometry();
            g.Box(0,0,0,1600,1300,1600,0xffffff,11);
            g.Box(0,-.55f,125,950,1,840,0x807d72,Ground);
            g.Box(-8,-.026f,108,143,.05f,187,0xb6aea1,Ground);
            for(int i=-80;i<80;i++)
            {
                float Height(int j)=>13+21*Mathf.PerlinNoise(j*.076f,21);
                g.Face(V(i*9,0,405),V(i*9,Height(i),405),V(i*9+9,Height(i+1),405),V(i*9+9,0,405),0x526e76,Town);
            }
            ReadBuildings();
            BuildDistrict();
            Landmarks(g);
            foreach(string line in Resources.Load<TextAsset>("CityRoutes").text.Trim().Split('\n'))
            {
                var path=new List<Vector3>();
                foreach(string pair in line.Split(';'))
                {
                    var p=pair.Split(',');
                    path.Add(V(float.Parse(p[0],CultureInfo.InvariantCulture),0,float.Parse(p[1],CultureInfo.InvariantCulture)));
                }
                routes.Add(path.ToArray());
                for(int i=1;i<path.Count;i++)
                {
                    var a=path[i-1];var b=path[i];var delta=b-a;
                    var turn=Quaternion.LookRotation(delta);
                    float y=routes.Count<=2?.026f:.014f;
                    g.Box((a+b)*.5f+Vector3.up*y,V(6.6f,.012f,delta.magnitude+.38f),0x777777,Ground,turn);
                    if(routes.Count>2)continue;
                    foreach(float rail in new[]{-2.27f,-.83f,.83f,2.27f})
                        g.Box((a+b)*.5f+turn*V(rail,.046f,0),V(.09f,.026f,delta.magnitude+.08f),0x393e40,Town,turn);
                }
            }
            var street=new List<Vector3>();
            // Chain the eastern approach, through street and exit by their shared endpoints.
            foreach(int i in new[]{10,11,2,7,4,3,9,12,13})
            {
                var path=routes[i];
                if(street.Count>0 && Vector3.Distance(street[^1],path[0])>.1f)
                    throw new InvalidDataException("Disconnected street");
                for(int j=street.Count==0?0:1;j<path.Length;j++)street.Add(path[j]);
            }
            road=street.ToArray();
            for(int i=1;i<road.Length;i++)roadLength+=Vector3.Distance(road[i-1],road[i]);
            for(int i=0;i<9;i++)
            foreach(int side in new[]{-1,1})
            {
                float x=side<0?-63:32+i,z=32+18*i;
                if(!Application.isMobilePlatform)
                {
                    PlaceProp(ref lampTemplate,"Lamp",V(x,0,z),0,1.54f);
                    continue;
                }
                g.Rod(V(x,0,z),V(x,5.2f,z),.084f,0x36474c,Town,6);
                g.Taper(V(x,5.1f,z),V(x,5.72f,z),.19f,.32f,0x596469,Window,6);
                g.Taper(V(x,5.72f,z),V(x,6,z),.37f,0,0x233d44,Town,6);
            }
            g.Finish(root,mat,"Dlažba, pouliční lampy a koleje • OpenStreetMap");
            for(int i=0;i<42;i++)Pedestrian(i);
            for(int i=0;i<5;i++)cars.Add(Vehicle(false,i));
            for(int i=0;i<6;i++)trams.Add(Vehicle(true,i));
        }

        readonly Transform[] hands=new Transform[2];

        void Landmarks(Geometry g)
        {
            // Small details below the municipal dataset's resolution are illustrative.
            var tower=Group(root,"Hodiny sv. Bartoloměje",V(-37.95f,50.9f,136.92f),Q(0,5,0)).transform;
            var dial=new Geometry();
            dial.Disc(0,0,0,2.58f,.52f,0x806951,Town,36);
            dial.Disc(0,0,-.28f,2.32f,.11f,0xf6d698,Town,36);
            dial.Disc(0,0,-.36f,2.08f,.1f,0x253537,Town,36);
            for(int j=0;j<12;j++)
            {
                var turn=Q(0,0,j*30);
                dial.Box(turn*V(0,1.77f,-.45f),V(.14f,.38f,.06f),0xfbd68e,Town,turn);
            }
            dial.Finish(tower,mat,"Ciferník");
            for(int i=0;i<2;i++)
            {
                float length=i==0?1.13f:1.75f;
                var hand=new Geometry();
                hand.Box(0,length*.5f,-.54f,.17f,length,.09f,0xffdb82,Town);
                hands[i]=hand.Finish(tower,mat,"Ručka").transform;
            }
            foreach(float y in new[]{46.7f,55.7f,56.35f})
                g.Box(V(-37.72f,y,142.33f),V(10.98f,.38f,11.31f),0x89755c,Town,Q(0,5,0));
            foreach(int s in new[]{-1,1})
            {
                var pos=V(-37.96f+s*2.15f,42.4f,136.92f-s*.18f);
                g.Box(pos,V(2.42f,5.25f,.31f),0x433f37,Town,Q(0,5,0));
                for(int j=0;j<7;j++)
                    g.Box(pos+V(0,j*.57f-1.6f,-.21f),V(2.4f,.12f,.12f),0x81725d,Town,Q(0,5,0));
            }
            var column=V(-44,0,182);
            for(int j=0;j<4;j++)g.Box(-44,.24f+j*.52f,182,6-j,.55f,6-j,0xae9e89,Town);
            g.Taper(column+Vector3.up*2,column+Vector3.up*12,.62f,.34f,0xc0ad8e,Town,10);
            g.Rod(column+Vector3.up*12,column+Vector3.up*12.6f,.87f,0xaa9575,Town,10);
            g.Taper(column+Vector3.up*12.6f,column+Vector3.up*14.35f,.48f,.17f,0xcfad67,Town,9);
            Fountain(g,-57,47,0);
            Fountain(g,21,41,1);
            Fountain(g,28,173,2);
        }

        static void Fountain(Geometry g,float x,float z,int kind)
        {
            const int brass=0xedb838;
            g.Box(x,.29f,z,5.3f,.58f,3.54f,0x373f42,Town);
            g.Box(x,.6f,z,4.92f,.03f,3.19f,0x588993,Town);
            float h=kind==1?3.5f:4.15f;
            g.Box(x-1.08f,h*.5f,z,.67f,h,.83f,brass,Town);
            g.Box(x-.12f,h,z,2.59f,.69f,.83f,brass,Town);
            if(kind==1)g.Box(x-.73f,h+.46f,z,1.32f,.82f,.83f,brass,Town);
            if(kind==2)g.Box(x-1.78f,h+.28f,z,1.28f,1.45f,.83f,brass,Town);
            g.Box(x+.94f,h-.38f,z,.43f,.75f,.63f,brass,Town);
            g.Rod(V(x+.94f,h-.68f,z),V(x+.94f,.57f,z),.066f,0xb0d7dc,Town,6);
        }

        void ReadBuildings()
        {
            var g=new Geometry();
            using var stream=new MemoryStream(Resources.Load<TextAsset>("CityShells").bytes);
            using var input=new BinaryReader(stream);
            Vector3 Point()=>V(input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
            while(stream.Position<stream.Length)
            {
                int packed=input.ReadInt32();
                var a=Point();var b=Point();var c=Point();
                if(Application.isMobilePlatform && (a.z>345 || Mathf.Abs(a.x)>223))continue;
                if(Application.isMobilePlatform && (a.z>225 || Mathf.Abs(a.x)>115) && Vector3.Cross(b-a,c-a).sqrMagnitude<20)continue;
                int rgb=packed&0xffffff,kind=packed>>24;
                g.Face(a,b,c,c,rgb,kind);
            }
            var renderer=g.Finish(root,mat,"Centrum • Plzeň 2024");
            Casters.Add(renderer);
            renderer.GetComponent<MeshFilter>().sharedMesh.UploadMeshData(true);
        }

        void Pedestrian(int i)
        {
            var g=new Geometry();
            int coat=colours[i%7];
            g.Rod(V(0,.015f,0),V(0,.017f,0),.33f,0x786f65,Town,8);
            g.Taper(V(0,.68f,0),V(0,1.43f,0),.24f,.2f,coat,Town,6);
            g.Rod(V(0,1.44f,0),V(0,1.74f,0),.145f,0xc89576,Town,6);
            g.Rod(V(0,1.65f,-.02f),V(0,1.78f,-.02f),.155f,0x46342a,Town,6);
            foreach(int side in new[]{-1,1})
            {
                g.Rod(V(.1f*side,.78f,0),V(.1f*side,.025f,.14f*side),.085f,0x2a3642,15,5);
                g.Rod(V(.21f*side,1.37f,0),V(.25f*side,.85f,-.16f*side),.08f,coat,Town,5);
            }
            var person=g.Finish(root,mat,"Chodec").transform;
            people.Add(person);
            g=new Geometry();
            g.Rod(V(-.25f,.9f,.16f),V(-.25f,2,.16f),.02f,0x303536,Town,5);
            g.Taper(V(-.25f,1.83f,.16f),V(-.25f,2.11f,.16f),.68f,.09f,colours[(i+2)%7],Town,9);
            umbrellas.Add(g.Finish(person,mat,"Deštník").transform);
        }
        Transform Vehicle(bool tram,int i)
        {
            var g=new Geometry();
            float w=tram?2.45f:1.75f,l=tram?8:4.15f,h=tram?3:1.45f;
            int color=tram?0xf9c631:colours[i%7];
            g.Box(0,.014f,0,w+.2f,.015f,l+.12f,0x474543,Town);
            g.Box(0,h*.32f,0,w,h*.48f,l,color,Town);
            g.Box(0,h*.74f,0,w-.09f,h*.39f,l*(tram?.98f:.64f),0x1e3445,Town);
            g.Box(0,h*.96f,0,w-.12f,h*.09f,l*(tram?1:.6f),tram?0xd4d3cc:color,Town);
            if(tram)
            {
                for(int k=-3;k<=3;k++)g.Box(0,2.16f,k,2.42f,1.13f,.095f,0x303c3c,Town);
                foreach(int side in new[]{-1,1})
                {
                    g.Box(0,2.22f,side*3.94f,2.04f,.93f,.05f,0x273337,Town);
                    g.Box(side*1.229f,1.56f,-2.36f,.044f,2.4f,1.43f,0x353c3e,Town);
                    g.Box(side*1.26f,1.56f,-2.36f,.035f,2.4f,.056f,0xf9c631,Town);
                }
                g.Box(0,1.29f,0,2.46f,.22f,8.01f,0xf6f5ee,Town);
                g.Box(0,.43f,0,2.48f,.19f,8.01f,0x318e65,Town);
                g.Box(0,3.15f,0,1.56f,.31f,4.4f,0x66757d,Town);
                if(i%3==1)
                {
                    g.Rod(V(0,3.2f,0),V(0,4.2f,-1.6f),.06f,0x27323a,Town);
                    g.Rod(V(0,4.2f,-1.6f),V(0,5.15f,.12f),.06f,0x27323a,Town);
                    g.Box(0,5.15f,.12f,1.52f,.06f,.08f,0x27323a,Town);
                }
            }
            foreach(int side in new[]{-1,1})
            {
                g.Box(side*w*.35f,h*.41f,l*.5f,.31f,.18f,.068f,0x99937e,Window);
                foreach(int end in new[]{-1,1})
                    g.Rod(V(side*(w*.5f-.25f),.31f,end*l*.32f),V(side*w*.5f,.31f,end*l*.32f),.3f,0x252928,Town,8);
            }
            return g.Finish(root,mat,tram?"Tramvaj":"Auto").transform;
        }

        static void Drive(Transform body,Vector3[] path,float distance,float lane)
        {
            for(int i=1;i<path.Length;i++)
            {
                var delta=path[i]-path[i-1];
                float length=delta.magnitude;
                if(distance>length){distance-=length;continue;}
                var rotation=Quaternion.LookRotation(delta);
                body.SetLocalPositionAndRotation(path[i-1]+rotation*V(lane,.055f,distance),rotation);
                return;
            }
        }
        public void Update(StationWeather weather,float time,int profile)
        {
            float hour=weather.Hour;
            hands[0].localRotation=Q(0,0,-30*hour);
            hands[1].localRotation=Q(0,0,-360*hour);
            bool night=hour<5 || hour>=22;
            bool rush=hour>=7 && hour<9 || hour>=15 && hour<18;
            int count=night?5:rush?42:25;
            if(profile<2)count=(count+1)/2;
            for(int i=0;i<people.Count;i++)
            {
                var person=people[i];
                person.gameObject.SetActive(i<count);
                if(i>=count)continue;
                umbrellas[i].gameObject.SetActive(weather.Liquid>.08f);
                float t=Mathf.Repeat(i*.618034f+time*(.008f+i%4*.0012f),2);
                float u=1-Mathf.Abs(1-t);
                float x=Mathf.Lerp(-59,28,u),z=51+i*19%52;
                if(i%4==0){x=21+i%8;z=Mathf.Lerp(55,164,u);}
                if(i%4==1){x=-53+i%6;z=Mathf.Lerp(55,164,u);}
                person.SetLocalPositionAndRotation(V(x,.012f,z),
                    Q(0,(i%4<2?0:90)+(t>1?180:0),0));
            }
            for(int i=0;i<cars.Count;i++)
            {
                cars[i].gameObject.SetActive(i<(night?1:rush?5:3));
                Drive(cars[i],road,Mathf.Repeat(time*6.6f+110+i*roadLength/5,roadLength),1.25f);
            }
            for(int i=0;i<trams.Count;i++)
            {
                int line=i/3;
                float distance=Mathf.Repeat(time*7+(line==0?182:235),rush?462:night?1200:615);
                trams[i].gameObject.SetActive(distance>=17 && distance<459);
                if(trams[i].gameObject.activeSelf)Drive(trams[i],routes[line],distance-8.12f*(i%3),1.55f);
            }
        }
    }
}
