using UnityEngine;
using System.Collections.Generic;

namespace Tempest
{
    // One small scratch map, one embossed floor tile. Both are linear data textures and
    // have mip chains so that fine scratches resolve gently on a moving headset.
    internal sealed class WorkshopArt : System.IDisposable
    {
        readonly Texture2D coating,deck;
        static readonly int CoatID=Shader.PropertyToID("_PlantCoating"), DeckID=Shader.PropertyToID("_PlantTread");
        public WorkshopArt()
        {
            coating=MaterialMap(false); deck=MaterialMap(true);
            Shader.SetGlobalTexture(CoatID,coating);
            Shader.SetGlobalTexture(DeckID,deck);
        }
        public void Dispose()
        {
            if(coating)Object.Destroy(coating);
            if(deck)Object.Destroy(deck);
        }

        // Fast, local crevice approximation for the rigid assemblies. Probe the hemisphere
        // in front of each vertex, keeping the result in its unused opacity channel. Zero
        // is reserved for self-lit paint. The hash table is reused across all assemblies.
        static readonly uint[] cells=new uint[65536];
        static uint stamp;
        static uint Key(int x,int y,int z)=>stamp | ((uint)(x&255)<<16) | ((uint)(y&255)<<8) | (uint)(z&255);
        static int Slot(uint k)=>(int)(unchecked(k*2654435761u)>>16);
        static int Filled(int x,int y,int z)
        {
            uint k=Key(x,y,z);
            return cells[Slot(k)]==k?1:0;
        }
        public static void Bake(List<Vector3> v,List<Vector3> n,List<Color32> c)
        {
            if(v.Count<100)return;
            stamp=unchecked(stamp+0x1000000u);
            if(stamp==0){System.Array.Clear(cells,0,cells.Length);stamp=0x1000000u;}
            const float m=19f;
            for(int i=0;i<v.Count;i++)
            {
                var p=v[i];
                uint k=Key((int)(p.x*m+512),(int)(p.y*m+512),(int)(p.z*m+512));
                cells[Slot(k)]=k;
            }
            for(int i=0;i<v.Count;i++)
            {
                var col=c[i];if(col.a==0)continue;
                var p=v[i];var d=n[i];
                int x=(int)(p.x*m+512+d.x*1.52f),y=(int)(p.y*m+512+d.y*1.52f),z=(int)(p.z*m+512+d.z*1.52f);
                int hits=Filled(x,y,z)*3;
                if(d.x*d.x<.42f)hits+=Filled(x-1,y,z)+Filled(x+1,y,z);
                if(d.y*d.y<.42f)hits+=Filled(x,y-1,z)+Filled(x,y+1,z);
                if(d.z*d.z<.42f)hits+=Filled(x,y,z-1)+Filled(x,y,z+1);
                if(hits==0)continue;
                col.a=(byte)(255-13*hits);
                c[i]=col;
            }
        }

        static Texture2D MaterialMap(bool floor)
        {
            const int size=256,N=size*size;
            var surface=new Texture2D(size,size,TextureFormat.RGBA32,true,true)
            {
                name=floor?"Stamped anti-slip tread":"Patinated powder coat",
                wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=2
            };
            var px=new Color32[N];
            var height=new float[N];
            var grit=new float[N];
            var patina=new float[N];
            var random=new System.Random(floor?4147:7401);
            float Noise()=>(float)random.NextDouble()-.5f;
            int Index(int x,int y)=>(y&255)*256+(x&255);
            byte Pack(float x)=>(byte)Mathf.Clamp((int)(x*255+.5f),0,255);
            // Periodic multi-scale stains have soft edges under the individual chipped spots.
            for(int step=64;step>=4;step/=2)
            {
                int count=size/step;
                float gain=.20f+step*.004f;
                for(int i=0;i<count*count;i++)grit[i]=Noise();
                for(int y=0;y<size;y++)
                {
                    int left=y/step*count,right=((y/step+1)&(count-1))*count;
                    float t=(y%step)/(float)step;
                    t=t*t*(3-2*t);
                    for(int x=0;x<size;x++)
                    {
                        int a=x/step,b=(a+1)&(count-1);
                        float s=(x%step)/(float)step;
                        s=s*s*(3-2*s);
                        patina[Index(x,y)]+=gain*((grit[a+left]*(1-s)+grit[b+left]*s)*(1-t)+(grit[a+right]*(1-s)+grit[b+right]*s)*t);
                    }
                }
            }
            for(int y=0;y<size;y++)
            {
                float brush=Noise()*.067f;
                for(int x=0;x<size;x++)
                {
                    int i=Index(x,y);
                    float speck=Noise();
                    float pit=Mathf.Clamp01((patina[i]+speck*.231f-.256f)*10);
                    float ridge=0;
                    if(floor)
                    {
                        int cell=(x/32+y/32)&1;
                        float dx=x%32-15.5f,dy=y%32-15.5f;
                        float u=cell==0?dx+dy:dx-dy,w=cell==0?dx-dy:dx+dy;
                        ridge=Mathf.Clamp01(1.48f-.22f*Mathf.Abs(w)-.056f*Mathf.Abs(u));
                    }
                    height[i]=brush*.22f+speck*.067f-pit*.17f+ridge*.79f+patina[i]*.16f;
                    grit[i]=.53f+brush+speck*.126f+patina[i]*.57f-pit*.28f+ridge*.09f;
                    patina[i]=floor?ridge:.32f+patina[i]*.57f+pit*.43f;
                }
            }
            if(!floor)
            {
                // Short clusters of parallel tool marks and longer scratches through the paint.
                for(int k=0;k<69;k++)
                {
                    float angle=Noise()*3.14159f;
                    float dx=Mathf.Cos(angle),dy=Mathf.Sin(angle);
                    float sx=random.Next(size),sy=random.Next(size);
                    int strokes=random.Next(1,5);
                    for(int j=0;j<strokes;j++)
                    {
                        int len=random.Next(4,44),o=random.Next(-9,9);
                        float x=sx+dx*o-dy*j*2,y=sy+dy*o+dx*j*2;
                        for(int a=0;a<len;a++,x+=dx,y+=dy)
                        {
                            int i=Index((int)x,(int)y);
                            float amount=Mathf.Clamp01((1-Mathf.Abs(2f*a/len-1))*(1+Noise()));
                            height[i]-=amount*.26f;grit[i]+=.45f*amount;patina[i]+=.58f*amount;
                        }
                    }
                }
            }
            for(int y=0;y<size;y++)
                for(int x=0;x<size;x++)
                {
                    int i=Index(x,y);
                    float nx=height[Index(x-1,y)]-height[Index(x+1,y)];
                    float ny=height[Index(x,y-1)]-height[Index(x,y+1)];
                    px[i]=new Color32(Pack(.5f+nx),Pack(.5f+ny),Pack(grit[i]),Pack(patina[i]));
                }
            surface.SetPixels32(px);surface.Apply(true,true);return surface;
        }
    }
}
