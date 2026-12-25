using UnityEngine;

namespace Tempest
{
    // One small seamless texture drives water pooling, highlights and snow drifts.
    // Precompute it once rather than evaluating several noise octaves per fragment.
    internal static class WeatherSurface
    {
        // A single tile packs large billows, erosion, self-shadow and a cumulus
        // density profile. Bake the octave sums once, including on mobile.
        public static Texture2D Vapour()
        {
            const int size=256;
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,true,true)
            {
                name="Condensation density and optical depth",
                filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Repeat
            };
            var random=new System.Random(234021);
            var lattice=new float[128*128];
            for(int i=0;i<lattice.Length;i++)lattice[i]=(float)random.NextDouble();
            float Layer(float u,float v,int frequency)
            {
                float x=u*frequency, y=v*frequency;
                int a=(int)x, b=(int)y;
                float t=x-a, q=y-b;
                t=t*t*(3-2*t); q=q*q*(3-2*q);
                int r=(a+1)&(frequency-1), d=((b+1)&(frequency-1))*128;
                b*=128;
                float low=lattice[b+a]+t*(lattice[b+r]-lattice[b+a]);
                return low+(lattice[d+a]+t*(lattice[d+r]-lattice[d+a])-low)*q;
            }
            var pixels=new Color32[size*size];
            for(int j=0;j<size;j++)
            for(int i=0;i<size;i++)
            {
                float x=i/(float)size,y=j/(float)size;
                float a=Layer(x,y,4),b=Layer(x,y,8),c=Layer(x,y,16);
                float d=Layer(x,y,32),e=Layer(x,y,64),f=Layer(x,y,128);
                float bulk=.42f*a+.25f*b+.16f*c+.09f*d+.055f*e+.025f*f;
                float erosion=.47f*c+.28f*d+.17f*e+.08f*f;
                float Roll(float u,float v,float width,float height)
                {
                    float dx=(x-u)/width, dy=(y-v)/height;
                    return 1-dx*dx-dy*dy;
                }
                float core=Roll(.5f,.39f,.409f,.224f);
                core=Mathf.Max(core,Roll(.476f,.59f,.178f,.32f));
                core=Mathf.Max(core,Roll(.29f,.51f,.153f,.223f));
                core=Mathf.Max(core,Roll(.651f,.535f,.128f,.269f));
                core=Mathf.Max(core,Roll(.785f,.42f,.14f,.181f));
                core=Mathf.Max(core,Roll(.168f,.398f,.101f,.167f));
                float mass=.39f+.62f*core+.98f*(bulk-.5f)+.53f*(erosion-.5f);
                pixels[i+size*j]=new Color(bulk,erosion,.28f*c+.38f*d+.24f*e+.1f*f,mass);
            }
            for(int j=size-1;j>=0;j--)
            for(int i=0;i<size;i++)
            {
                int k=i+j*size;
                Color32 p=pixels[k];
                float shadow=p.r*.45f+pixels[((i-3)&255)+((j+6)&255)*size].r*.55f;
                p.b=(byte)Mathf.Clamp(128+(p.r-shadow)*3.9f+(p.b-128)*.31f,0,255);
                pixels[k]=p;
            }
            texture.SetPixels32(pixels);
            texture.Apply(true,true);
            return texture;
        }

        // A reusable ice tile. R is the fracture network, G lens highlights,
        // B branching frost, A the thickness of individual ice plates.
        public static Texture2D Crystal()
        {
            const int size=256,n=12;
            var map=new Texture2D(size,size,TextureFormat.RGBA32,true,true)
            {
                name="Ice and condensation",
                filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Repeat
            };
            var rng=new System.Random(814);
            float Next()=>(float)rng.NextDouble();
            var seed=new Vector3[n*n];
            for(int i=0;i<seed.Length;++i)seed[i]=new Vector3(.1f+.8f*Next(),.1f+.8f*Next(),Next());
            var pixels=new Color32[size*size];
            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                float u=x*(n/(float)size),v=y*(n/(float)size);
                float first=10,second=10,cell=0;
                for(int j=(int)v-1;j<=(int)v+1;++j)
                for(int i=(int)u-1;i<=(int)u+1;++i)
                {
                    Vector3 centre=seed[(j+n)%n*n+(i+n)%n];
                    float dx=centre.x+i-u,dy=centre.y+j-v,d=dx*dx+dy*dy;
                    if(d<first){second=first;first=d;cell=centre.z;}
                    else if(d<second)second=d;
                }
                float vein=Mathf.Clamp01(1-26*(second-first));
                float glow=Mathf.Clamp01(1-68*first);
                pixels[y*size+x]=new Color(vein,glow,0,cell*.61f+.3f*Next());
            }
            void Branch(float x,float y,float a,float length,int level)
            {
                float dx=Mathf.Cos(a),dy=Mathf.Sin(a);
                for(int k=0;k<length;k++)
                {
                    x+=dx; y+=dy;
                    int i=(Mathf.RoundToInt(x)&255)+(Mathf.RoundToInt(y)&255)*size;
                    pixels[i].b=(byte)Mathf.Max(pixels[i].b,255-43*k/length);
                    if(level==0 || k<3 || k%4!=0)continue;
                    float span=.39f*(length-k);
                    Branch(x,y,a+.91f,span,level-1);
                    Branch(x,y,a-.91f,span,level-1);
                }
            }
            for(int i=0;i<19;++i)
            {
                float x=Next()*size,y=Next()*size,roll=Next();
                for(int k=0;k<6;++k)Branch(x,y,roll+k*Mathf.PI/3,13+24*Next(),2);
            }
            map.SetPixels32(pixels);
            map.Apply(true,true);
            return map;
        }

        public static Texture2D Create()
        {
            const int size = 128;
            var pattern = new Texture2D(size, size, TextureFormat.RGBA32, true, true)
            {
                name = "Drifts and puddles",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Repeat
            };
            var random = new System.Random(236917);
            var lattice = new float[64 * 64];
            for (int i = 0; i < lattice.Length; ++i) lattice[i] = (float)random.NextDouble();
            float Sample(float u, float v, int width, int height)
            {
                float x = u * width, y = v * height;
                int a = (int)x, b = (int)y;
                int right = (a + 1) % width, down = ((b + 1) % height) * 64;
                float tx = Mathf.SmoothStep(0, 1, x - a), ty = Mathf.SmoothStep(0, 1, y - b);
                return Mathf.Lerp(Mathf.Lerp(lattice[64 * b + a], lattice[64 * b + right], tx),
                                  Mathf.Lerp(lattice[down + a], lattice[down + right], tx), ty);
            }

            var pixels = new Color32[size * size];
            for (int y = 0; y < size; ++y)
            for (int x = 0; x < size; ++x)
            {
                float u = x / (float)size, v = y / (float)size;
                float fine = Sample(u, v, 32, 32);
                float low = Sample(u, v, 5, 6) * .60f + Sample(u, v, 11, 12) * .28f + fine * .12f;
                float glint = Sample(u, v, 9, 64);
                float frost = Sample(u, v, 14, 14) * .72f + fine * .28f;
                // Sparse stars share the unused alpha channel.
                float star = random.NextDouble() > .9974 ? .42f + .58f * fine : 0f;
                pixels[y * size + x] = new Color(low, glint, frost, star);
            }
            pattern.SetPixels32(pixels);
            pattern.Apply(true, true);
            return pattern;
        }
    }
}
