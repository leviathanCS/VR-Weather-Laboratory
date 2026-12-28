using UnityEngine;

namespace Tempest
{
    // One static mesh per district. All six models share the radar's material,
    // use its actual pick coordinates and have no colliders or update callbacks.
    static class RadarModels
    {
        public static Transform[] Build(Forge relief,Vector3[] pins)
        {
            var rows=new Transform[Front.Places.Length];
            for(int city=0;city<rows.Length;city++)
            {
                var group=relief.Part("Landmarks "+city,Vector3.zero);
                rows[city]=group.Root;
                for(int i=0;i<pins.Length;i++)
                    Draw(group,pins[i]+Vector3.up*.016f,Front.Places[city][i]);
                group.Root.gameObject.SetActive(false);
            }
            return rows;
        }

        // Coordinates in millimetres on a 280 mm pad. Keep the highest details
        // below the floating weather layer and leave the nameplate unobstructed.
        static void Draw(Forge f,Vector3 origin,string place)
        {
            const int Deep=0x143348,Slate=0x35617A,Fog=0x77B4C7,Ice=0xBCE9EC,
                White=0xEDF9FF,Water=0x1B759F,Surf=0x4FAECA,Pine=0x237461,
                Leaf=0x72BB84,Seed=0xBEDC76,Sand=0xD6AF68,Honey=0xF5D38C,
                Clay=0xB9654E,Red=0xF77B52,Rock=0x525875;
            Vector3 V(float x,float y,float z)=>origin+new Vector3(x,y,z)*.001f;
            void Bar(float x,float y,float z,float w,float h,float d,int colour,float turn=0,float tilt=0)
                =>f.Box(V(x,y,z),new Vector3(w,h,d)*.001f,colour,true,Quaternion.Euler(tilt,turn,0));
            void Beam(Vector3 a,Vector3 b,float r,int colour)
                =>f.Rod(a,b,r*.001f,colour,true,6);
            void Disc(float x,float z,float y,float r,float h,int colour,int n=16)
                =>f.Rod(V(x,y,z),V(x,y+h,z),r*.001f,colour,true,n);
            void Pool(int surface=Water)
            {
                Disc(0,0,-2,134,6,surface,24);
                for(int i=0;i<3;i++)
                    Bar(48-i*54,5,-72+i*74,66,2,8,surface==Ice?White:Surf,-8);
            }
            void Peak(float x,float z,float r,float h,int face,int shade,int cap)
            {
                Vector3 apex=V(x+7,h,z+16);
                Vector3 Edge(float angle)=>V(x+Mathf.Cos(angle)*r,0,z+Mathf.Sin(angle)*r*.9f);
                for(int j=0;j<6;j++)
                {
                    Vector3 a=Edge(j*Mathf.PI/3),b=Edge((j+1)*Mathf.PI/3);
                    Vector3 c=Vector3.Lerp(a,apex,.65f),d=Vector3.Lerp(b,apex,.65f);
                    f.Quad(a,c,d,b,j%2==0?face:shade,true);
                    f.Quad(c,Vector3.Lerp(c,apex,.994f),Vector3.Lerp(d,apex,.994f),d,cap,true);
                }
            }
            void Tree(float x,float z,float height)
            {
                Bar(x,18,z,11,36,11,Clay);
                Peak(x,z,38,height,Pine,Leaf,Seed);
            }
            void House(float x,float z,float w,float h,int roof)
            {
                Bar(x,h*.5f,z,w,h,w*.85f,Fog);
                Bar(x,h+6,z,w+7,13,w*.91f,roof);
                Bar(x-w*.22f,h*.43f,z-w*.43f,13,22,4,Deep);
                Bar(x+w*.16f,h*.58f,z-w*.43f,15,12,4,Honey);
            }
            void Tower(float x,float z,float h)
            {
                Bar(x,h*.5f,z,56,h,51,Slate);
                Bar(x,h+3,z,60,7,54,Ice);
                for(int i=20;i<h-5;i+=24)Bar(x,i,z-26,41,9,4,Surf);
            }
            void Blade(float x,float z,int height,int blades,float phase,int tint)
            {
                var hub=V(x,height,z+8);
                Beam(V(x,0,z-39),hub,6,Fog);
                for(int j=0;j<blades;j++)
                {
                    var v=Quaternion.AngleAxis(47,Vector3.right)*Quaternion.AngleAxis(j*360f/blades+phase,Vector3.forward)*Vector3.up;
                    Beam(hub,hub+v*.063f,6,tint);
                }
                Beam(hub,hub+new Vector3(0,12,-16)*.001f,11,Red);
            }
            void Boat(float x,float z)
            {
                Bar(x,14,z,91,16,27,Red,-18);
                Beam(V(x,15,z),V(x,96,z+62),4,White);
                Vector3 a=V(x-6,32,z),b=V(x-6,94,z+62),c=V(x-50,32,z+9);
                f.Quad(a,c,Vector3.Lerp(c,b,.95f),b,White,true);
                f.Quad(a,b,Vector3.Lerp(c,b,.95f),c,White,true);
            }
            void Stack(float x,float z,int h)
            {
                Disc(x,z,0,20,h,Clay,10);
                Disc(x,z,h-36,21,17,Ice,10);
                Disc(x,z,h-4,23,6,Red,10);
                Disc(x,z,h+2,14,1,Deep,10);
            }

            // The dark plinth masks roads passing underneath a miniature.
            Disc(0,0,-7,144,7,Deep,24);
            switch(place)
            {
                case "Pole": case "Pastviny":
                    for(int i=-2;i<=2;i++)
                    {
                        float depth=187-i*i*18;
                        Bar(i*40,6,0,36,12,depth,i%2==0?Pine:Leaf);
                        Bar(i*40,14,0,22,6,depth-5,i%2==0?Leaf:Seed);
                    }
                    if(place=="Pole")House(38,33,73,53,Red);
                    else {Tree(44,55,94);Tree(-34,42,72);}
                    break;
                case "Turbíny":
                    Blade(-65,-21,81,3,14,White);Blade(51,39,103,3,-17,White);break;
                case "Hory": case "Hřeben": case "Útesy": case "Ledovec":
                    if(place=="Útesy")Pool();
                    Peak(-26,22,93,142,Slate,Fog,White);
                    Peak(61,-13,70,95,place=="Ledovec"?Surf:Rock,Fog,Ice);
                    Peak(-72,-50,52,61,Fog,Slate,Ice);break;
                case "Festival":
                    Disc(0,0,0,100,35,Ice,12);
                    for(int j=0;j<12;j++)
                    {
                        Vector3 Rim(int k,float radius,float y)=>V(Mathf.Cos(k*Mathf.PI/6)*radius,y,Mathf.Sin(k*Mathf.PI/6)*radius);
                        f.Quad(Rim(j,115,35),Rim(j,4,106),Rim(j+1,4,106),Rim(j+1,115,35),j%2==0?Red:White,true);
                    }
                    Bar(0,18,-99,36,36,8,Slate);
                    Beam(V(0,105,0),V(0,147,0),4,Ice);
                    Bar(28,136,0,55,23,6,Honey);break;
                case "Přístav":
                    Pool();
                    Bar(0,16,0,214,21,85,Red);Bar(0,31,0,202,10,78,Ice);
                    Bar(57,60,0,54,52,65,White);Bar(57,67,-33,45,11,4,Water);
                    Bar(60,102,0,22,34,26,Clay);
                    for(int i=0;i<3;i++)Bar(-77+37*i,51,0,31,30,58,i==1?Honey:Surf);
                    break;
                case "Jezero": case "Laguna": case "Oáza": case "Regata":
                    Pool();
                    if(place=="Regata"){Boat(-37,39);Boat(63,-36);}
                    else if(place=="Oáza"){Peak(52,41,61,28,Sand,Honey,Sand);Tree(54,48,114);}
                    else {Boat(10,4);Bar(-38,6,-65,104,4,11,Ice,-6);}
                    break;
                case "Nástup": case "Nádraží": case "Metro":
                    for(int j=-1;j<=1;j+=2)Bar(0,6,j*28,240,9,10,Fog);
                    Bar(0,39,0,182,55,74,place=="Metro"?Surf:Red);
                    Bar(0,72,0,186,12,78,White);
                    for(int j=-2;j<=2;j++)Bar(j*35,50,-39,26,21,5,Deep);
                    break;
                case "Chaty": case "Stanice": case "Tábor": case "Základna": case "Stodola":
                    House(-36,-9,109,66,place=="Stodola"?Red:Ice);
                    if(place=="Tábor"||place=="Základna"||place=="Stanice")Stack(66,41,91);else Tree(65,35,105);
                    break;
                case "Svah":
                    Bar(0,56,0,136,16,224,Ice,0,-27);
                    for(int j=-1;j<=1;j+=2)
                    {
                        float z=37*j;
                        Beam(V(j*44,59+j*20,z),V(j*44,115+j*20,z),5,Red);
                        Bar(j*44-17,105+j*20,z,35,19,6,Red);
                    }
                    break;
                case "Lanovka":
                    Beam(V(-109,83,-43),V(110,139,49),6,Ice);
                    Bar(0,87,0,10,47,10,Ice);Bar(0,50,0,96,63,74,Red,-18);
                    Bar(0,63,0,98,22,77,Deep,-18);Bar(0,85,0,110,10,88,White,-18);break;
                case "Kluziště":
                    Pool(Ice);Bar(0,5,0,236,4,12,Red);
                    f.Ring(V(0,7,0),Vector3.up,.039f,.004f,Water,true,16);break;
                case "Les": case "Park":
                    Tree(-62,35,124);Tree(55,39,102);Tree(3,-39,77);break;
                case "Věže": case "Centrum": case "Hotely": case "Věž":
                    Tower(-44,28,133);Tower(28,24,91);
                    if(place!="Věž")Tower(0,-51,62);
                    break;
                case "Bulvár": case "Vlečka":
                    Bar(0,6,0,87,10,247,Slate,-15);
                    for(int i=-2;i<=2;i++)Bar(-11*i,13,39*i,8,4,24,Ice,-15);
                    if(place=="Bulvár"){Tree(-76,-16,75);Tree(80,21,90);}
                    else House(76,19,57,38,Red);
                    break;
                case "Fontány": case "Pramen":
                    Pool();
                    for(int j=-1;j<=1;j+=2)
                    {
                        Beam(V(0,9,0),V(j*43,90,17),7,Ice);
                        Beam(V(j*43,90,17),V(j*78,31,21),5,Surf);
                    }
                    Beam(V(0,0,0),V(0,137,19),9,White);break;
                case "Pláž": case "Duny":
                    if(place=="Pláž")Pool();
                    Peak(0,39,96,59,Sand,Honey,Honey);
                    Peak(-52,-22,69,32,Honey,Sand,Honey);
                    if(place=="Pláž")Tree(61,14,125);
                    break;
                case "Molo":
                    Pool();Bar(0,16,-24,67,13,190,Sand);Bar(0,16,68,162,13,40,Honey);break;
                case "Pila": case "Sklady": case "Hutě": case "Chlazení":
                    House(-30,-4,120,56,place=="Chlazení"?Ice:Slate);
                    if(place=="Pila")Tree(67,14,121);else Stack(65,31,112);
                    break;
                case "Mlýn":
                    Disc(0,20,0,49,94,Honey,10);Blade(0,0,98,4,36,White);break;
                case "Sila": case "Nádrže":
                    for(int i=-1;i<=1;i++)
                    {
                        float x=i*72;int top=place=="Sila"?109:62;
                        Disc(x,0,0,32,top,Slate,10);Disc(x,0,top,34,10,Ice,10);
                    }
                    break;
                case "Rybník":
                    Pool();for(int i=-1;i<=1;i++)Disc(i*68,14+i*38,4,30,4,Leaf,9);break;
                case "Soláry":
                    for(int i=-1;i<=1;i++)Bar(0,30,i*62,176,12,50,Surf,0,-23);break;
                case "Studna":
                    Disc(0,0,0,78,48,Fog);Disc(0,0,48,57,3,Water);Bar(0,109,0,172,13,55,Red);
                    for(int i=-1;i<=1;i+=2)Bar(i*65,75,0,12,58,12,Sand);break;
                case "Komíny":
                    Stack(-61,9,111);Stack(0,22,136);Stack(61,-11,94);break;
                case "Radar":
                    Disc(0,0,0,33,60,Slate);
                    Beam(V(0,63,0),V(0,86,-23),73,Ice);
                    Beam(V(0,86,-23),V(0,126,-63),8,Red);break;
                case "Kry": case "Trhlina":
                    Pool();
                    for(int i=-1;i<=1;i++)Bar(i*71,17,i*23,56,22,113,Ice,i*18);break;
                case "Popel": case "Láva": case "Kaldera": case "Sopka":
                    Peak(0,0,117,place=="Sopka"?122:62,Rock,Slate,place=="Popel"?Fog:Red);
                    if(place!="Popel")Beam(V(5,place=="Sopka"?119:60,10),V(26,12,-90),11,Red);
                    if(place=="Kaldera")Disc(0,0,46,57,11,Red,10);
                    break;
                default:Tower(0,0,85);break;
            }
        }
    }
}
