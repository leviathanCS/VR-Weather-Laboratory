using UnityEngine;
using static WeatherLab.Station.Geometry;

namespace WeatherLab.Station
{
    // Rooftop datum: square 21 m below the observer. Fixed landmark, seeded outskirts.
    internal static class Plzen
    {
        const int Lime=0xe0c7a2, Slate=0x304c60, Sand=0xb69b77, Glass=0x233d54;
        public static System.Action<float> Build(Transform parent,Material mat,int seed)
        {
            var rng=new System.Random(seed);
            float Range(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
            var g=new Geometry();
            g.Box(0,0,0,1600,1300,1600,0xffffff,11);
            g.Box(0,-21.6f,55,520,1,440,0x687a72,Ground);
            g.Box(0,-21.17f,59,126,.36f,105,0xc0ad96,Ground);
            for(int i=-5;i<=5;i++)
            {
                g.Box(i*10,-20.97f,57,.44f,.025f,102,0x8c867f,Ground);
                g.Box(0,-20.96f,57+i*10,110,.025f,.4f,0x928e87,Ground);
            }
            int[] hills={0x427364,0x48677a,0x4c5c7e,0x616d8b};
            for(int k=0;k<4;k++)
            {
                float z=230+k*104;
                float Y(float x)=>12+k*10+Mathf.PerlinNoise(x*.005f+seed,k*2+21)*43;
                for(int i=-110;i<110;i++)
                {
                    float x=i*7;
                    g.Face(V(x,-24,z),V(x,Y(x),z),V(x+7,Y(x+7),z),V(x+7,-24,z),hills[k],Town);
                }
            }
            for(int i=0;i<320;i++)
            {
                float x=Range(-205,205),z=Range(25,232);
                if(z<133 && Mathf.Abs(x)<82)continue;
                float h=Range(12,33),w=Range(9,21);
                g.Box(x,h*.5f-21,z,w,h,13,0xc0ada1,Town);
                g.Box(x,h-20,z,w+.2f,2,13.4f,0x815b54,Roof);
            }
            g.Finish(parent,mat,"Město a horizont");
            var square=Group(parent,"Náměstí Republiky",V(0,-21,0)).transform;
            int[] colors={0xd8ad77,0xebd4b8,0xb67e69,0xb9cabb,0xf2cd9b,0x99b5bd};
            for(int i=-5;i<=5;i++)
            {
                House(square,mat,V(i*11.85f,0,115),0,Range(13,21),colors[rng.Next(colors.Length)],i);
                for(int side=-1;side<=1;side+=2)
                    House(square,mat,V(side*62,0,57+i*11.85f),side*90,Range(14,22),colors[rng.Next(colors.Length)],i+side);
            }
            var clock=Cathedral(square,mat);
            var border=new Geometry();
            for(int side=-1;side<=1;side+=2)
            for(int j=0;j<12;j++)
            {
                float x=side*Range(36,49),z=18+j*7.5f,h=Range(5,9);
                border.Rod(V(x,0,z),V(x,h,z),.29f,0x534038,Town,6);
                for(int k=0;k<4;k++)
                {
                    var p=V(x+Range(-1,1),h+Range(-1,1),z+Range(-1,1));
                    border.Taper(p-Vector3.up*2,p+Vector3.up*2,2.1f,1.35f,k%2==0?0x48744d:0x699452,13,7);
                }
                border.Rod(V(side*32,0,z),V(side*32,5,z),.083f,Slate,Town,5);
                border.Box(side*32,5,z,.43f,.65f,.43f,0xf6d9a1,Window);
            }
            border.Finish(square,mat,"Alej");
            return clock;
        }
        static void House(Transform root,Material mat,Vector3 pos,int yaw,float h,int color,int seed)
        {
            var block=Group(root,"Měšťanský dům",pos,Q(0,yaw,0)).transform;
            var g=new Geometry();
            g.Box(0,h/2,0,11.8f,h,13,color,Town);
            g.Box(0,h,-.1f,12,.55f,13.9f,Lime,Town);
            g.Box(0,4.25f,-6.57f,11.8f,.3f,.43f,Lime,Town);
            for(int side=-1;side<=1;side+=2)
                g.Box(V(0,h+2.01f,side*3.4f),V(11.9f,.42f,8.2f),seed%3==0?Slate:0xa44f36,Roof,Q(side*28,0,0));
            if(seed%2==0)
            {
                for(int j=0;j<4;j++)g.Box(0,h+.5f+j*.97f,-6.54f,9-j*1.95f,1,.45f,color,Town);
                g.Disc(0,h+1.66f,-6.84f,.71f,.15f,Slate,Window,10);
            }
            g.Box(3.2f,h+4.2f,-1,1.3f,3,1.2f,Sand,Town);
            var detail=new Geometry();
            for(int a=-2;a<=2;a++)
            for(int j=0;j<4;j++)
            {
                float x=a*2.26f,y=j==0?2:5.8f+(h-7)*.43f*(j-1);
                detail.Box(x,y,-6.53f,1.56f,2.85f,.28f,Lime,Town);
                detail.Box(x,y,-6.7f,1.2f,2.53f,.12f,Glass,Window);
                detail.Box(x,y,-6.82f,.085f,2.53f,.12f,Lime,Town);
                detail.Box(x,y+.38f,-6.81f,1.27f,.095f,.13f,Lime,Town);
            }
            g.Finish(block,mat,"Fasáda");
            var windows=detail.Finish(block,mat,"Okna");
            var lod=windows.gameObject.AddComponent<LODGroup>();
            lod.SetLODs(new[]{new LOD(.045f,new Renderer[]{windows})});
            lod.RecalculateBounds();
        }
        static System.Action<float> Cathedral(Transform root,Material mat)
        {
            var church=Group(root,"Sv. Bartoloměj",V(0,0,75),Q(-0,-17,0)).transform;
            var g=new Geometry();
            g.Box(-2,11,0,41,22,17,0xc5ac89,Town);
            g.Box(-2,22,0,42,.61f,18.3f,Sand,Town);
            for(int side=-1;side<=1;side+=2)
            {
                g.Box(V(-2,28.46f,side*4.52f),V(43,.6f,16.3f),Slate,Roof,Q(side*54,0,0));
                float x=-2+side*20.55f;
                g.Face(V(x,22,-9),V(x,35,0),V(x,22,9),V(x,22,9),Sand,Town);
                for(int j=0;j<7;j++)
                {
                    float u=-21+j*6.45f;
                    g.Box(u,9,side*8.94f,1.02f,18,1.85f,Sand,Town);
                    g.Taper(V(u,18,side*9),V(u,22,side*9),.91f,.02f,Slate,Roof,4);
                    if(j==6)continue;
                    float a=u+3.1f;
                    g.Box(a,11,side*8.55f,2.81f,10,.21f,Glass,Window);
                    g.Face(V(a-1.42f,16,side*8.7f),V(a,19,side*8.7f),V(a+1.42f,16,side*8.7f),V(a+1.42f,16,side*8.7f),Glass,Window);
                    for(int m=-1;m<=1;m++)g.Box(a+m*.74f,11.76f,side*8.78f,.11f,11.5f,.2f,Lime,Town);
                    g.Box(a,5.9f,side*8.68f,3.43f,.42f,.51f,Lime,Town);
                }
            }
            g.Taper(V(-10,34,0),V(-10,43,0),1.2f,.02f,Slate,Roof,8);
            const float X=15,Z=-4;
            g.Box(X,22,Z,9.5f,44,9.5f,0xd3ba95,Town);
            foreach(float y in new[]{5,15,23,29,39,43,44})g.Box(X,y,Z,10.2f,.46f,10.2f,Sand,Town);
            for(int side=-1;side<=1;side+=2)for(int f=-1;f<=1;f+=2)
            {
                float a=X+4.5f*side,b=Z+4.5f*f;
                g.Box(a,22,b,.98f,44,.98f,Lime,Town);
                g.Taper(V(a,44,b),V(a,50,b),1.18f,.04f,Slate,Roof,5);
            }
            for(int j=-1;j<=1;j++){
                g.Box(X+j*2.2f,34,Z-4.81f,1.17f,6,.22f,Glass,Window);
                g.Box(X-4.8f,34,Z+j*2.2f,.22f,6,1.16f,Glass,Window);
            }
            g.Disc(X,25.9f,Z-4.97f,2.59f,.4f,0xe9bb63,Town);
            g.Disc(X,25.9f,Z-5.22f,2.28f,.18f,0x243147,Town);
            for(int i=0;i<12;i++)
            {
                float a=i*Mathf.PI/6;
                g.Disc(X+1.88f*Mathf.Sin(a),25.9f+1.88f*Mathf.Cos(a),Z-5.35f,.14f,.11f,0xffdb83,Emissive,6);
            }
            Transform Hand(string name,float length,float radius,float z)
            {
                var h=new Geometry();
                h.Rod(V(0,-.17f,0),V(0,length,0),radius,0xffdb83,Emissive,6);
                var part=h.Finish(church,mat,name).transform;
                part.localPosition=V(X,25.9f,z);
                return part;
            }
            var shortHand=Hand("Hodinová ručka",1.17f,.128f,Z-5.4f);
            var longHand=Hand("Minutová ručka",1.67f,.092f,Z-5.54f);
            g.Taper(V(X,44,Z),V(X,49,Z),6.36f,3.91f,Slate,Roof,8);
            g.Taper(V(X,49,Z),V(X,70,Z),4.09f,.08f,0x2b444e,Roof,8);
            g.Rod(V(X,69,Z),V(X,72,Z),.115f,0xffca63,Town);
            g.Box(X,71,Z,1.4f,.22f,.2f,0xffca63,Town);
            g.Finish(church,mat,"Gotická loď a věž");
            return hour=>{
                shortHand.localRotation=Q(0,0,-hour*30);
                longHand.localRotation=Q(0,0,-hour*360);
            };
        }
    }
}
