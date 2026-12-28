using UnityEngine;

namespace Tempest
{
    public sealed partial class CityView
    {
        // Register ground footprints while constructing the combined city meshes.
        // No physics objects, mesh readbacks or per-frame searches on the headset.
        const int CellsPerMetre=20, StreetWidth=24*CellsPerMetre,StreetDepth=20*CellsPerMetre;
        const float BodyRadius=.128f;
        const byte Solid=1,Water=2,Deck=4;
        readonly byte[] streets=new byte[StreetWidth*StreetDepth];
        bool temporaryScenery;
        static int Column(float x)=>Mathf.FloorToInt((x+12)*CellsPerMetre);
        static int Row(float z)=>Mathf.FloorToInt((z-2)*CellsPerMetre);

        void Footprint(Vector3 p,float w,float d,byte kind=Solid,bool oval=false)
        {
            int left=Mathf.Max(0,Column(p.x-w)),right=Mathf.Min(StreetWidth-1,Column(p.x+w));
            int bottom=Mathf.Max(0,Row(p.z-d)),top=Mathf.Min(StreetDepth-1,Row(p.z+d));
            for(int j=bottom;j<=top;j++)
            {
                float y=oval?((j+.5f)/CellsPerMetre+2-p.z)/d:0;
                for(int i=left;i<=right;i++)
                {
                    if(oval)
                    {
                        float x=((i+.5f)/CellsPerMetre-12-p.x)/w;
                        if(x*x+y*y>1)continue;
                    }
                    streets[j*StreetWidth+i]|=kind;
                }
            }
        }

        void GroundObject(Vector3 p,Vector3 a,Vector3 b,Vector3 c)
        {
            if(temporaryScenery || p.z<1.6f || p.z>22.4f || p.y<Ground)return;
            float half=Mathf.Abs(a.y)+Mathf.Abs(b.y)+Mathf.Abs(c.y);
            // Walk over ground trim and under overhead lines. Keep lamp posts, doors,
            // stalls, facades, roof overhangs and railings solid at pedestrian height.
            float level=Ground+StreetHeight(p.z);
            if(p.y+half<level+.28f || p.y-half>level+1.33f)return;
            float w=Mathf.Abs(a.x)+Mathf.Abs(b.x)+Mathf.Abs(c.x);
            float d=Mathf.Abs(a.z)+Mathf.Abs(b.z)+Mathf.Abs(c.z);
            if(half<.046f && p.y>level+.51f && Mathf.Min(w,d)<.032f)return;
            // Rods and diagonal railings use their actual strip on the street,
            // not the full rectangular area swept between the two endpoints.
            if(c.x*c.x+c.z*c.z>.058f && a.sqrMagnitude+b.sqrMagnitude<.025f)
            {
                float radius=Mathf.Sqrt(a.sqrMagnitude+b.sqrMagnitude);
                int count=Mathf.CeilToInt(2*c.magnitude*CellsPerMetre);
                for(int sample=0;sample<=count;sample++)
                {
                    Vector3 q=Vector3.Lerp(p-c,p+c,sample/(float)count);
                    // The ski lift crosses a rising slope. Only the section
                    // that is really within head height obstructs the path.
                    float y=q.y-Ground-StreetHeight(q.z);
                    if(y+radius<.28f || y-radius>1.33f)continue;
                    Footprint(q,radius+BodyRadius,radius+BodyRadius,Solid,true);
                }
                return;
            }
            Footprint(p,w+BodyRadius,d+BodyRadius);
        }

        void ShoreLine(Vector3 a,Vector3 b,float halfWidth,byte surface)
        {
            int steps=Mathf.CeilToInt((b-a).magnitude*CellsPerMetre);
            if(steps<=0)return;
            for(int i=0;i<=steps;i++)
                Footprint(Vector3.Lerp(a,b,i/(float)steps),halfWidth,halfWidth,surface,true);
        }

        bool AtAnnex(float x,float z)=>built>.008f&&Mathf.Abs(x-newSite.x)<.75f&&Mathf.Abs(z-newSite.z)<.65f;

        internal bool CanWalk(float x,float z,bool leavingAnnex=false)
        {
            int i=Column(x),j=Row(z);
            if(i<0||i>=StreetWidth||j<0||j>=StreetDepth)return false;
            if(!leavingAnnex&&AtAnnex(x,z))return false;
            byte cell=streets[j*StreetWidth+i];
            if((cell&Solid)!=0)return false;
            if((cell&Deck)!=0)return true;
            if((cell&Water)!=0 || city==3)return false;
            if(city==0)
            {
                if(x>.83f&&x<3.29f&&z<4.2f)return false;
                if(z>5.62f&&z<7.82f)
                    return Mathf.Abs(x-8.5f*Mathf.Round(x/8.5f))<.79f;
            }
            if(city==1&&z>11.14f&&Mathf.Abs(x)>9.7f)return false;
            if(city==8&&z>11.52f)return false;
            if(city==9&&z>9.87f)return false;
            return true;
        }

        internal Vector3 WalkStep(Vector3 from,Vector3 step)
        {
            // A district can erect scaffolding while the player stands on its
            // future footprint. Let them leave, but keep the site closed thereafter.
            if(CanWalk(from.x+step.x,from.z,AtAnnex(from.x,from.z)))from.x+=step.x;
            if(CanWalk(from.x,from.z+step.z,AtAnnex(from.x,from.z)))from.z+=step.z;
            return from;
        }

        // Some original scenic cameras hovered over a quay or a roof edge. Use
        // the nearest landing with room for a first step, preserving the view.
        public Vector3 Viewpoint(int index)
        {
            Vector3 p=ScenicPoint(index);
            if(index==0&&CanWalk(p.x,p.z))return p;
            float best=float.PositiveInfinity;
            // Never strand a player inside a building when the original
            // vantage point has no clear spot nearby. Use the street entrance.
            Vector3 result=p;
            for(int j=-28;j<=28;j++)
                for(int i=-28;i<=28;i++)
                {
                    float cost=i*i+j*j;
                    if(cost>=best)continue;
                    float x=p.x+(float)i/CellsPerMetre,z=p.z+(float)j/CellsPerMetre;
                    if(!CanWalk(x,z)||!CanWalk(x-.092f,z)||!CanWalk(x+.092f,z)||
                        !CanWalk(x,z-.092f)||!CanWalk(x,z+.092f))continue;
                    best=cost;result=V(x,p.y,z);
                }
            return index!=0&&float.IsPositiveInfinity(best)?Viewpoint(0):result;
        }

        public float StreetHeight(float z)=>city==1?SkiRise(z):0;
    }
}
