using System.IO;
using System.Collections.Generic;
using UnityEngine;
using static WeatherLab.Station.Geometry;

namespace WeatherLab.Station
{
    internal sealed partial class Plzen
    {
        public readonly List<MeshRenderer> Casters=new();
        const int Stone=16, SlateTile=18, StainedGlass=20;
        const int Ashlar=0xc4b49f, Cream=0xe0cdb0, Rim=0x8e8173, Recess=0x433f42;

        void BuildDistrict()
        {
            var g=new Geometry();
            // The local X axis follows the southern wall measured in the city mesh.
            var aisle=Group(root,"Jižní loď",V(-43.8f,0,120.66f),Q(0,3.98f,0)).transform;
            float[] piers={0,8.35f,16.56f,25.64f,33.2f,41.28f};
            for(int j=0;j<piers.Length;j++)
            {
                float x=piers[j];
                Buttress(g,x);
                if(j==0)continue;
                float center=(x+piers[j-1])*.5f;
                Lancet(g,center,j==3?9.5f:5.45f);
            }
            foreach(float y in new[]{.65f,4.7f,25.45f,26.06f})
            {
                g.Box(20.64f,y,-.15f,41.4f,.35f,1.12f,Cream,Stone);
                g.Box(20.64f,y-.26f,-.12f,41.4f,.14f,1.03f,Rim,Stone);
            }
            g.Box(20.64f,2.4f,-.02f,41.42f,4.8f,.9f,0xad9a84,Stone);
            Portal(g,21.1f);
            for(int j=0;j<4;j++)
            {
                float x=7.8f+8.22f*j;
                g.Box(x,28.5f,2.65f,1.64f,2.23f,1.74f,0x645e60,SlateTile);
                g.Box(x,28.74f,1.76f,1.04f,1.24f,.15f,0x252731,Town);
                g.Taper(V(x,29.52f,2.52f),V(x,30.77f,2.52f),1.46f,.035f,0x505664,SlateTile,4);
            }
            var detail=g.Finish(aisle,mat,"Opěráky, kružby a jižní portál");
            Casters.Add(detail);

            g=new Geometry();
            // Tower belfry and balustrade above the clock.
            for(int j=0;j<22;j++)
                g.Box(V(-43.1f+j*.495f,56.31f,136.72f-j*.043f),V(.11f,1.3f,.14f),0x474549,Town,Q(0,5,0));
            g.Box(V(-37.92f,56.97f,136.25f),V(10.73f,.16f,.19f),Rim,Stone,Q(0,5,0));
            var apex=V(-37.7f,101.45f,142.33f);
            g.Rod(apex-Vector3.up*1.6f,apex+Vector3.up*2.35f,.109f,0xce9b44,Town,6);
            g.Rod(apex+V(-.86f,1.55f,0),apex+V(.86f,1.55f,0),.102f,0xf5c158,Town,6);
            g.Taper(apex-Vector3.up*.39f,apex,.17f,.52f,0xf1ba4f,Town,8);
            g.Taper(apex,apex+Vector3.up*.4f,.52f,.09f,0xffcf61,Town,8);
            for(int i=0;i<4;i++)
            {
                float x=-42.45f+i*3.08f,z=137.48f-.084f*(x+43);
                if(i==1 || i==2)continue;
                g.Box(x,39.86f,z,.48f,32.4f,1.04f,0xb6a38c,Stone);
            }
            for(int i=0;i<2;i++)
            {
                float x=-40.18f+i*4.43f;
                g.Disc(x,45.05f,136.74f-i*.39f,1.12f,.29f,Recess,Town,14);
            }
            SideChapel(g);
            StreetLife(g);
            Casters.Add(g.Finish(root,mat,"Věž a městský mobiliář"));
        }

        static void Buttress(Geometry g,float x)
        {
            for(int j=0;j<4;j++)
            {
                float depth=3.12f-j*.54f, y=j*6.32f;
                float width=1.69f-.16f*j;
                g.Box(x,y+3.16f,.5f-depth*.5f,width,6.32f,depth,Ashlar,Stone);
                g.Box(x,y+.38f,.43f-depth*.5f,width+.26f,.75f,depth+.26f,Rim,Stone);
                g.Box(x,y+5.98f,.39f-depth*.5f,width+.24f,.25f,depth+.26f,Cream,Stone);
                g.Box(V(x,y+6.32f,.74f-depth),V(width+.19f,.19f,1.02f),Cream,Stone,Q(-28,0,0));
            }
            g.Taper(V(x,25.3f,-.54f),V(x,27.53f,-.45f),1.12f,.06f,0x777070,SlateTile,4);
            g.Box(x,12.78f,-1.69f,.29f,11.8f,.32f,Cream,Stone);
        }

        static void Arch(Geometry g,float x,float y,float z,float radius,float rise,float thick,int color)
        {
            for(int side=-1;side<=1;side+=2)
            {
                Vector3 Point(float t)=>V(x+side*radius*(1-t*t),y+rise*t,z);
                for(int i=0;i<6;i++)g.Rod(Point(i/6f),Point((i+1)/6f),thick,color,Town,5);
            }
        }

        static void Lancet(Geometry g,float x,float sill)
        {
            const float top=19.75f;
            float h=top-sill;
            for(int layer=0;layer<3;layer++)
            {
                float w=2.49f-.27f*layer,z=-.35f-layer*.095f;
                int tint=layer==0?Cream:layer==1?Recess:0x253447;
                int surface=layer==2?StainedGlass:Town;
                g.Box(x,top-h*.5f,z,w*2,h,.11f,tint,surface);
                float rise=4.34f-layer*.46f;
                for(int j=0;j<7;j++)
                {
                    float a=j/7f,b=(j+1)/7f;
                    Vector3 End(float t,int side)=>V(x+side*w*(1-t*t),top+t*rise,z-.055f);
                    g.Face(End(a,-1),End(b,-1),End(b,1),End(a,1),tint,surface);
                }
            }
            Arch(g,x,top,-.68f,2.33f,4.15f,.145f,Cream);
            g.Box(x,sill-.24f,-.46f,5.25f,.48f,.94f,Cream,Stone);
            for(int side=-1;side<=1;side+=2)
            {
                g.Box(x+side*2.36f,top-h*.5f,-.54f,.31f,h,.41f,Cream,Stone);
                g.Box(x+side*.66f,top-h*.5f,-.676f,.134f,h,.162f,0xc0ad95,Town);
                g.Box(x+side*2.28f,top-.24f,-.68f,.6f,.37f,.54f,Cream,Stone);
            }
            for(int j=-1;j<=1;j++)Arch(g,x+1.32f*j,top-.62f,-.689f,.65f,1.42f,.091f,Ashlar);
            if(!Application.isMobilePlatform)
            {
                for(float y=sill+1.14f;y<top;y+=1.38f)g.Box(x,y,-.652f,4,.063f,.09f,0x999590,Town);
                for(int j=0;j<12;j++)
                {
                    Vector3 Rosette(int k)=>V(x+Mathf.Cos(k*Mathf.PI/6)*.842f,21.65f+Mathf.Sin(k*Mathf.PI/6)*.842f,-.69f);
                    g.Rod(Rosette(j),Rosette(j+1),.093f,Cream,Town,5);
                }
            }
        }

        static void Portal(Geometry g,float x)
        {
            g.Box(x,3.36f,-4.53f,6.43f,6.72f,5.12f,Ashlar,Stone);
            for(int i=0;i<4;i++)
                g.Box(x,.1f+i*.155f,-7.64f+i*.28f,7.23f-.26f*i,.21f,1.7f,Cream,Stone);
            g.Box(x,2.84f,-7.16f,3.94f,4.67f,.14f,0x432e28,Town);
            for(int k=0;k<8;k++)g.Box(x-1.74f+k*.5f,2.84f,-7.24f,.042f,4.66f,.044f,0x1c1515,Town);
            g.Box(x,2.84f,-7.25f,.13f,4.72f,.22f,0x211c1a,Town);
            for(int side=-1;side<=1;side+=2)
            {
                for(int j=0;j<3;j++)
                    g.Rod(V(x+side*(2.08f+j*.3f),.55f,-7.27f),V(x+side*(2.08f+j*.3f),4.56f,-7.27f),.144f,j==0?Rim:Cream,Stone,8);
                g.Box(V(x+side*1.68f,7.24f,-4.6f),V(4.29f,.42f,5.91f),0x485261,SlateTile,Q(0,0,-side*24));
            }
            for(int i=0;i<3;i++)Arch(g,x,4.54f,-7.26f,2.05f+i*.32f,1.65f+i*.56f,.17f,i==0?Recess:Cream);
            g.Rod(V(x,7.98f,-7.48f),V(x,9.23f,-7.48f),.068f,0xb28e47,Town,5);
        }
        // Both models share one mesh per asset. The depth pass uses those same meshes.
        MeshRenderer treeTemplate,lampTemplate;

        void PlaceProp(ref MeshRenderer source,string asset,Vector3 position,float yaw,float scale)
        {
            MeshRenderer instance;
            if(!source)
            {
                var g=new Geometry();
                using var stream=new MemoryStream(Resources.Load<TextAsset>(asset).bytes);
                using var input=new BinaryReader(stream);
                Vector3 Point()=>V(input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
                while(stream.Position<stream.Length)
                {
                    int packed=input.ReadInt32();
                    var a=Point();var b=Point();var c=Point();
                    g.Face(a,b,c,c,packed&0xffffff,packed>>24);
                }
                source=instance=g.Finish(root,mat,asset);
                source.GetComponent<MeshFilter>().sharedMesh.UploadMeshData(true);
            }
            else instance=Object.Instantiate(source,root);
            instance.transform.SetLocalPositionAndRotation(position,Q(0,yaw,0));
            instance.transform.localScale=Vector3.one*scale;
            Casters.Add(instance);
        }

        static void SideChapel(Geometry g)
        {
            for(int j=0;j<2;j++)
            {
                float x=.12f+j*2.83f,z=116.23f-j*.12f;
                g.Box(x,6.52f,z,1.63f,4.52f,.21f,Recess,Town);
                g.Box(x,6.52f,z-.12f,1.29f,4.23f,.16f,0x293d54,StainedGlass);
                g.Box(x,6.48f,z-.24f,.105f,4.4f,.12f,Cream,Stone);
                Arch(g,x,8.64f,z-.21f,.82f,1.19f,.17f,Cream);
                g.Box(x,4.18f,z-.04f,2.1f,.32f,.71f,Cream,Stone);
            }
            for(int j=0;j<3;j++)
            {
                float x=5.1f+j*3.23f,z=122.9f+j*.52f;
                g.Box(x,15.92f,z,1.61f,7.88f,.28f,0x222e43,StainedGlass);
                g.Box(x,15.92f,z-.22f,.13f,7.88f,.128f,Cream,Stone);
                Arch(g,x,19.74f,z-.12f,.85f,1.41f,.14f,Cream);
                g.Box(x,11.99f,z,2.06f,.34f,.78f,Cream,Stone);
                g.Box(x+1.55f,11.15f,z+.75f,.73f,22.3f,2.27f,Ashlar,Stone);
            }
        }

        void StreetLife(Geometry g)
        {
            // Keep the tram corridor and the open centre clear.
            for(int i=0;i<6;i++)
            {
                float z=39+24*i;
                float east=38+i*2.35f;
                foreach(float x in new[]{-67f,east})
                {
                    if(i==2 || i==5)continue;
                    g.Box(x,.48f,z,2.7f,.96f,2.6f,0x64544b,Town);
                    g.Box(x,.94f,z,2.81f,.15f,2.71f,0x958477,Town);
                    if(Application.isMobilePlatform)Tree(g,V(x,1,z),1.04f+i*.052f);
                    else PlaceProp(ref treeTemplate,"StreetTree",V(x,1,z),z*23,1.31f+i*.044f);
                    Bench(g,x-1.6f,z+4);
                    Bench(g,x-1.6f,z+7);
                }
            }
            for(int i=0;i<11;i++)
            {
                float z=61+8*i;
                float x=-72.8f-.076f*(z-61);
                if(i==3 || i==7)continue;
                int cloth=i<3?0xffebcc:i<7?0x8e3932:0xe9e3da;
                Umbrella(g,x,z,cloth);
                if(!Application.isMobilePlatform)Umbrella(g,x+4.7f,z,cloth);
            }
            for(int i=0;i<7;i++)
            {
                float x=-42+6.6f*i;
                float z=28+.086f*i;
                g.Box(x,.84f,z,4.76f,1.66f,2.82f,0x664435,Town);
                g.Box(x,1.39f,z-1.38f,4.84f,.14f,.68f,0xb39373,Town);
                foreach(int sx in new[]{-1,1})
                foreach(int sz in new[]{-1,1})
                    g.Box(x+2.25f*sx,2.07f,z+1.29f*sz,.136f,1.23f,.136f,0x553832,Town);
                foreach(int side in new[]{-1,1})
                    g.Box(V(x,2.88f,z+side*.88f),V(5.41f,.14f,2.09f),i%3==0?0xc5c0af:0xfff0d7,Town,Q(24*side,0,0));
                g.Box(x,2.36f,z-1.83f,5.39f,.35f,.09f,i%2==0?0x783c30:0x295a51,Town);
            }
            if(!Application.isMobilePlatform)
            {
                for(int i=0;i<36;i++)
                {
                    float x=-235+i*12+Mathf.Sin(i*2.7f)*7;
                    float z=294+31*Mathf.Sin(i*.2f);
                    Tree(g,V(x,0,z),2.02f+1.81f*Mathf.PerlinNoise(i*.59f,5));
                }
            }
            // Wires and cross arms along the straight foreground section.
            for(int i=0;i<=4;i++)
            {
                float x=-61+23*i, z=17.06f+1.37f*i/4;
                g.Rod(V(x,0,z+4.31f),V(x,6.31f,z+4.31f),.081f,0x41444a,Town,6);
                g.Rod(V(x,5.52f,z+4.31f),V(x,5.52f,z-2.23f),.047f,0x545353,Town,5);
                g.Rod(V(x,6.23f,z+4.31f),V(x,5.51f,z-1.53f),.022f,0x3e3939,Town,5);
                if(i==4)continue;
                foreach(float dz in new[]{-1.55f,1.55f})
                    g.Rod(V(x,5.25f,z+dz),V(x+23,5.25f,z+dz+.3425f),.024f,0x433e37,Town,4);
            }
        }

        static void Tree(Geometry g,Vector3 p,float scale)
        {
            g.Rod(p,p+Vector3.up*(3.28f*scale),.134f*scale,0x584535,Town,6);
            for(int i=0;i<7;i++)
            {
                float a=i*2.4f+p.x;
                var center=p+V(Mathf.Sin(a)*.94f,3.8f+.97f*Mathf.Cos(i*4.4f),Mathf.Cos(a)*.9f)*scale;
                var down=center-Vector3.up*scale*1.6f;
                var up=center+Vector3.up*scale*1.48f;
                int color=i%3==0?0x749348:i%2==0?0x41663a:0x587e38;
                g.Taper(down,center,.32f*scale,1.28f*scale,color,13,6);
                g.Taper(center,up,1.28f*scale,.16f*scale,color,13,6);
            }
        }

        static void Bench(Geometry g,float x,float z)
        {
            foreach(float side in new[]{-1f,1f})
                g.Box(x,.25f,z+side*.99f,.59f,.49f,.142f,0x3c3935,Town);
            for(int j=0;j<4;j++)g.Box(x-.25f+j*.16f,.53f,z,.144f,.089f,2.45f,0x995930,Town);
        }
        static void Umbrella(Geometry g,float x,float z,int color)
        {
            g.Rod(V(x,0,z),V(x,3.3f,z),.059f,0x553321,Town,6);
            g.Rod(V(x,.78f,z),V(x,.89f,z),.91f,0xe3c7a6,Town,9);
            g.Taper(V(x,2.67f,z),V(x,3.42f,z),2.48f,.12f,color,Town,8);
            for(int j=0;j<4;j++)
            {
                float dx=Mathf.Sin(j*1.571f),dz=Mathf.Cos(j*1.571f);
                g.Box(x+1.21f*dx,.29f,z+1.21f*dz,.56f,.58f,.52f,0x683728,Town);
                g.Box(x+1.45f*dx,.76f,z+1.45f*dz,.53f-.46f*Mathf.Abs(dx),.47f,.54f-.46f*Mathf.Abs(dz),0xa67658,Town);
            }
        }
    }
}
