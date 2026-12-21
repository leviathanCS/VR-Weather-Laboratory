using UnityEngine;
using static WeatherLab.Station.Geometry;

namespace WeatherLab.Station
{
    // Shoreline, forest and the cabin all share the same world coordinates.
    internal static class LakeView
    {
        public const float Water = -6.5f;
        public const int ReflectionLayer = 30;
        public static void Build(Transform parent, Material material, Material lakeMaterial, int seed)
        {
            var random = new System.Random(seed);
            float Range(float low,float high) => Mathf.Lerp(low,high,(float)random.NextDouble());
            var g = new Geometry();
            g.Box(0,0,0,1600,1300,1600,0xffffff,11);
            var lake=new Geometry();
            lake.Box(0,Water,170,920,.05f,540,0x437da5,12);
            lake.Finish(parent,lakeMaterial,"Hladina");

            // Several overlapping ridgelines let atmospheric extinction show distance.
            int[] rock = { 0x254437,0x335844,0x416055,0x4d6374,0x536986 };
            for (int band=0;band<5;band++)
            {
                float z = 118 + band * 85;
                float height = 13+band*14;
                float span = 2.4f*z;
                float Height(float x) => Water+height*(.18f+.53f*Mathf.PerlinNoise(x*.018f+400,band*3.1f)
                    +.69f*Mathf.PerlinNoise(x*.007f+6,band*8+9)) + Mathf.Abs(x)*.085f;
                for (int i=0;i<200;i++)
                {
                    float x0=span*(i/100f-1);
                    float x1=span*((i+1)/100f-1);
                    float y0=Height(x0), y1=Height(x1);
                    g.Face(V(x0,Water-2,z),V(x0,y0,z),V(x1,y1,z),V(x1,Water-2,z),rock[band],Town);
                    for (int j=0;j<3;j++)
                    {
                        float u=(j+Range(.04f,.96f))/3;
                        float x=Mathf.Lerp(x0,x1,u);
                        Pine(g,x,Mathf.Lerp(y0,y1,u)-1,z-.15f,Range(1.5f,7)+band*.54f,rock[band],false);
                    }
                }
            }

            // Headlands frame the open water in the middle.
            for(int side=-1;side<=1;side+=2)
            {
                float Edge(float z) => side*(10+z*.5f+Mathf.Sin(z*.092f+side)*12);
                for(int k=0;k<52;k++)
                {
                    float z=1+2.5f*k;
                    float a=Edge(z), b=Edge(z+2.5f);
                    g.Face(V(a,Water,z),V(a+side*35,Water+7,z),V(b+side*35,Water+7,z+2.5f),V(b,Water,z+2.5f),0x6a824d,Ground);
                    for (int j=0;j<7;j++)
                    {
                        float inset=Range(.6f,31);
                        float posZ=Range(z,z+2.5f);
                        Pine(g,Edge(posZ)+side*inset,Water+inset*.2f-.22f,posZ,Range(3,10),j%3==0?0x2a5942:0x184538,true);
                    }
                }
            }
            // A low rocky island and a jetty just below the tree line.
            const float cabinX=15, cabinZ=67;
            for(int i=0;i<42;i++)
            {
                float x=cabinX+Range(-15,19), z=cabinZ+Range(-4,10);
                float r=Range(2,5);
                g.Taper(V(x,Water-1,z),V(x,Water+Range(.5f,1.4f),z),r,r*.48f,0x73865a,Ground,7);
            }
            for(int i=0;i<75;i++)
            {
                float x=cabinX+Range(-14,18), z=cabinZ+Range(1,9);
                Pine(g,x,Water+.32f,z,Range(4,12),i%4==0?0x407653:0x244931,true);
            }
            Cabin(g,cabinX,Water+1.55f,cabinZ-4);
            for(int k=0;k<50;k++)
            {
                float x=-74+3*k;
                g.Taper(V(x,Water-1,114),V(x,Water+1.6f,114),9,5,0x455b3b,Ground,6);
            }
            for (int k=0;k<128;k++)
            {
                float x=Range(-55,55);
                Pine(g,x,Water+1.15f,Range(110,117),Range(4.5f,14),k%3==0?0x24503a:0x386043,true);
            }
            g.Finish(parent,material,"Jezero • 5 pásem hor a lesů").gameObject.layer=ReflectionLayer;
        }

        static void Pine(Geometry g,float x,float y,float z,float h,int colour,bool detail)
        {
            if(detail) g.Box(x,y+h*.24f,z,h*.045f,h*.48f,h*.045f,0x433830,Town);
            int levels=detail?4:1;
            for(int k=0;k<levels;k++)
            {
                var top=V(x,y+h*(1-k*.155f),z);
                var center=V(x,y+h*((detail?.68f:0)-k*.17f),z);
                var width=V(h*(detail?.102f+k*.034f:.255f),0,0);
                g.Face(center-width,top,center+width,center+width,colour,13);
                if(detail)
                {
                    var second=V(0,0,width.x*.88f);
                    g.Face(center-second,top,center+second,center+second,colour,13);
                }
            }
        }

        static void Cabin(Geometry g,float x,float y,float z)
        {
            g.Box(x,y-.2f,z,12,.46f,7,0x785544,Town);
            g.Box(x,y+1.7f,z,9,3.4f,5.8f,0xa35834,Town);
            for(int k=0;k<13;k++)
                g.Box(x,y+k*.26f,z-2.92f,9.1f,.04f,.05f,0x6e3c2b,Town);
            g.Face(V(x-4.5f,y+3.4f,z-2.9f),V(x,y+6.6f,z-2.9f),V(x+4.5f,y+3.4f,z-2.9f),V(x+4.5f,y+3.4f,z-2.9f),0x984424,Town);
            for(int sign=-1;sign<=1;sign+=2)
            {
                g.Box(V(x+sign*2.53f,y+4.88f,z),V(6.32f,.3f,7.1f),0x59322b,Roof,Q(0,0,-sign*35));
                g.Box(x+sign*2.6f,y+1.9f,z-3,2.1f,1.75f,.15f,0xf6e3b1,Town);
                g.Box(x+sign*2.6f,y+1.9f,z-3.1f,1.83f,1.45f,.13f,0x8db5c2,Window);
                g.Box(x+sign*2.6f,y+1.9f,z-3.24f,.1f,1.6f,.1f,0x573a28,Town);
            }
            g.Box(x+2.8f,y+5.9f,z+.6f,.7f,3.1f,.8f,0x794731,Town);
            g.Box(x,y+1.3f,z-3,1.45f,2.6f,.2f,0x412c22,Town);
            g.Box(x,y+1.69f,z-3.13f,.87f,.9f,.06f,0x8db5c2,Window);
            g.Disc(x,y+4.57f,z-3,.6f,.33f,0x522d21,Town);
            g.Disc(x,y+4.57f,z-3.18f,.45f,.12f,0x9fc1c9,Window);
            g.Box(x,y+4.57f,z-3.26f,.08f,.96f,.06f,0x522d21,Town);
            g.Box(x,y+4.57f,z-3.26f,.96f,.08f,.06f,0x522d21,Town);
            g.Box(x,y+3.46f,z-3.78f,10.3f,.23f,2.25f,0x64382d,Roof);
            foreach(int side in new[]{-1,1})
            {
                g.Box(x+4.55f*side,y+1.65f,z-4.57f,.19f,3.35f,.2f,0x533527,Town);
                g.Box(x+3.25f*side,y+.85f,z-4.61f,3.9f,.13f,.17f,0xb58150,Town);
                for(int k=0;k<9;k++)
                    g.Box(x+(1.33f+k*.45f)*side,y+.39f,z-4.61f,.13f,.86f,.14f,0x7d5531,Town);
            }
            for(int k=0;k<4;k++)
                g.Box(x,y-.2f-k*.26f,z-4.7f-k*.34f,2.55f,.29f,.37f,0xad7342,Town);
            g.Box(x,y-1.08f,z-8,2.4f,.22f,12,0x976131,Town);
            for(int k=0;k<5;k++) for(int sign=-1;sign<=1;sign+=2)
                g.Box(x+sign*1.1f,y-1.23f,z-4-2.45f*k,.19f,1.55f,.19f,0x725441,Town);
        }
    }
}
