using UnityEngine;

namespace Tempest
{
    // One static light atlas and a small rasterization of the north bank replace
    // shadow maps, point lights and reflection cameras on mobile headsets.
    public sealed partial class CityView
    {
        const int MapWidth=512, MapHeight=384, BankHeight=144;
        const int Road=0x465464, Asphalt=0x364659, PaleStone=0xd6c6ae, Concrete=0xabbac1;
        const int Bay=0x167382, AlpineBay=0x308a90, DeepBay=0x156378, Reef=0x10a69f, River=0x216078;
        const int IceLED=0x72efff, WindowGold=0xffb862;
        Texture2D lighting,riverbank,masonry;
        Color32[] lightPixels,bankPixels;
        float[] depth;
        readonly Color32[] tones=new Color32[1024];

        static byte FinishType(int hex)
        {
            switch(hex)
            {
                case Glimmer: case Berry: case IceLED: return 0;
                case RescueBlue: case RescueRed: case Ember: case Flame: return 12;
                case Lava:case Magma:return 24;
                case RoomLight: case WindowGold: return 107;
                case Bay: case AlpineBay: case DeepBay: case Reef: case River: case 0x596f56:return 244;
                case 0xb6503a:case 0xd5734f:case 0xa65043:case 0xc26343:case 0x387a7c:case 0x915245:case Pine:return 235;
                case Timber:case 0xa35a3d:case 0xc98d5c:case 0xc8875a:case 0xa96046:case 0x995f3e:return 227;
                case PaleStone:case Concrete:case 0xbfb8ab:case 0xaca38e:case 0xdbd1be:case 0xc2b7a3:case 0xb5ab9d:case 0xcac1b2:case 0x997e6c:return 219;
                case Window:case SkyGlass:case BlueGlass:case 0x307695:return 204;
                case 0x368559:case 0x62a747:case 0x8ec751:case 0x215b59:case 0x35786b:case 0x8bc4a7:return 190;
                case Road:case Asphalt:case 0x344c65:case 0x84959d:return 180;
                case 0xf1c47c:case 0x8cbbaf:case 0xf5e0bb:case 0xedce94:case 0xffebc9:
                case 0xffba57:case 0xe5ddd2:case 0xd99251:case 0x68849a:return 213;
                case 0xe68c75:case 0xdd9c76:case 0xb78464:case 0xbd7254:return 169;
                default:return (byte)(System.Array.IndexOf(Glass,hex)>=0 ? 204 : 255);
            }
        }

        void PrepareMaps()
        {
            lightPixels=new Color32[MapWidth*MapHeight];
            bankPixels=new Color32[MapWidth*BankHeight];
            depth=new float[bankPixels.Length];
        }

        static Texture2D Atlas(string name,int w,int h,Color32[] data,bool repeat=false,bool linear=true)
        {
            var map=new Texture2D(w,h,TextureFormat.RGBA32,true,linear) {
                name=name, filterMode=FilterMode.Bilinear,wrapMode=repeat?TextureWrapMode.Repeat:TextureWrapMode.Clamp
            };
            map.SetPixels32(data);
            map.Apply(true,true);
            return map;
        }

        void UploadMaps()
        {
            lighting=Atlas("District shadow and lamp field",MapWidth,MapHeight,lightPixels);
            riverbank=Atlas("Refracted waterfront",MapWidth,BankHeight,bankPixels,false,false);
            lightPixels=null;
            bankPixels=null;
            depth=null;
            paint.SetTexture("_LightField",lighting);
            paint.SetTexture("_Reflection",riverbank);

            // The four channels tile individually. Mipmaps resolve fine mortar,
            // shingle lips and asphalt grains before they shimmer at a distance.
            var pixels=new Color32[256*256];
            var noise=new System.Random(46127);
            for(int y=0;y<256;y++)
            for(int x=0;x<256;x++)
            {
                int grain=noise.Next(-18,19),streak=(x*173%23)-11;
                int a=(x+16*((y>>4)&1))&31,b=y&15;
                int course=((x+16*((y>>4)&1))&255)/32;
                int brick=(a<2 || b<2 ? 125:b==2?229:187+((course*17+y/16*11)*73%32))+grain;
                int u=(x+16*((y>>5)&1))&31,v=y&31;
                int stone=(u==0 || v==0 ? 112:u==1 || v==1 ? 224:189+(((x+16*((y>>5)&1))/32+y/32*5)*13%22))+grain;
                int slate=(b==0||a<2 ? 86:b==1 ? 223:160+b*4+streak/2)+grain;
                // A second grain scale stays visible on roads in the middle
                // distance, where the subpixel aggregate has already mipmapped out.
                int grit=((x>>2)*17+(y>>2)*31+((x>>3)*(y>>3)*13))%23-11;
                int pores=140+grain*3+grit+streak/2+(noise.Next(51)==0?-38:0);
                pixels[x+256*y]=new Color32((byte)brick,(byte)stone,(byte)pores,(byte)slate);
            }
            masonry=Atlas("Brick, paving, aggregate and roof tiles",256,256,pixels,true);
            masonry.anisoLevel=Application.isMobilePlatform?1:2;
            paint.SetTexture("_Masonry",masonry);
        }

        // Orthographic ground projections at three solar angles, interpolated in
        // the shader. Every receiver in a street uses the same coordinate system.
        void Cast(Vector3 p,float w,float d,float height,float strength=1)
        {
            for(int channel=0;channel<3;channel++)
            {
                float dx=height*(channel==0?.17f:channel==1?1.59f:-1.25f);
                float dz=height*(channel==0?.55f:1.04f);
                int left=Mathf.Max(0,Mathf.FloorToInt((p.x-.5f*w+Mathf.Min(0,dx))*16+255));
                int right=Mathf.Min(MapWidth-1,Mathf.CeilToInt((p.x+.5f*w+Mathf.Max(0,dx))*16+257));
                int bottom=Mathf.Max(0,Mathf.FloorToInt((p.z-.5f*d)*16-1));
                int top=Mathf.Min(MapHeight-1,Mathf.CeilToInt((p.z+.5f*d+dz)*16+1));
                for(int y=bottom;y<=top;y++)
                {
                    float z=(y+.5f)/16-p.z;
                    float t0=Mathf.Clamp01((z-.5f*d)/dz),t1=Mathf.Clamp01((z+.5f*d)/dz);
                    float l=dx*(dx>0?t0:t1)-.5f*w,r=dx*(dx>0?t1:t0)+.5f*w;
                    float edgeZ=Mathf.Max(-z-.5f*d,z-.5f*d-dz);
                    for(int x=left;x<=right;x++)
                    {
                        float at=(x-255.5f)/16-p.x;
                        float dist=Mathf.Max(edgeZ,Mathf.Max(l-at,at-r));
                        byte weight=(byte)(strength*Mathf.Clamp01(.57f-9*dist)*255);
                        ref Color32 sample=ref lightPixels[y*MapWidth+x];
                        if(channel==0 && sample.r<weight)sample.r=weight;
                        else if(channel==1 && sample.g<weight)sample.g=weight;
                        else if(channel==2 && sample.b<weight)sample.b=weight;
                    }
                }
            }
        }

        void Spill(Vector3 p,float radius,float power)
        {
            int extent=Mathf.CeilToInt(radius*16);
            int cx=Mathf.RoundToInt(p.x*16+255.5f),cz=Mathf.RoundToInt(p.z*16-.5f);
            for(int v=-extent;v<=extent;v++)
            for(int u=-extent;u<=extent;u++)
            {
                int i=cx+u,j=cz+v;
                if(i<0||i>=MapWidth||j<0||j>=MapHeight)continue;
                float fall=Mathf.Max(0,1-(u*u+v*v)/(radius*radius*256));
                ref Color32 pixel=ref lightPixels[j*MapWidth+i];
                pixel.a=(byte)Mathf.Min(255,pixel.a+255*power*fall*fall);
            }
        }

        // The north quay is static. Bake its actual facades and skyline once,
        // then sample along the reflected stereo ray with wind-driven distortion.
        void CaptureBank()
        {
            if(depth==null)return;
            for(int i=0;i<indices.Count;i+=3)
            {
                int ia=indices[i],ib=indices[i+1],ic=indices[i+2];
                Vector3 a=points[ia],b=points[ib],c=points[ic];
                if(a.z<7.7f || a.z>16 || a.y<.3f || Mathf.Abs(a.x)>10.4f)continue;
                Vector3 ab=b-a,ac=c-a;
                float det=ab.x*ac.y-ab.y*ac.x;
                if(det>-.00032f)continue;
                int x0=Mathf.Max(0,Mathf.CeilToInt(Mathf.Min(a.x,Mathf.Min(b.x,c.x))*24+255.5f));
                int x1=Mathf.Min(MapWidth-1,Mathf.FloorToInt(Mathf.Max(a.x,Mathf.Max(b.x,c.x))*24+255.5f));
                int y0=Mathf.Max(0,Mathf.CeilToInt(Mathf.Min(a.y,Mathf.Min(b.y,c.y))*24-.5f));
                int y1=Mathf.Min(BankHeight-1,Mathf.FloorToInt(Mathf.Max(a.y,Mathf.Max(b.y,c.y))*24-.5f));
                if(x0>x1 || y0>y1)continue;
                Vector2 uv=uvs[ia];
                var tone=tones[(int)(uv.x*32)+32*(int)(uv.y*32)];
                tone.a=255;
                for(int y=y0;y<=y1;y++)
                for(int x=x0;x<=x1;x++)
                {
                    float h=(x-255.5f)/24-a.x,v=(y+.5f)/24-a.y;
                    float u=(h*ac.y-v*ac.x)/det,w=(ab.x*v-ab.y*h)/det;
                    if(u<0 || w<0 || u+w>1)continue;
                    float z=a.z+u*ab.z+w*ac.z;
                    int j=y*MapWidth+x;
                    if(depth[j]>0 && depth[j]<=z)continue;
                    depth[j]=z;
                    bankPixels[j]=tone;
                }
            }
        }
    }
}
