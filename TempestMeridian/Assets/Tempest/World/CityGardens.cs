using UnityEngine;

namespace Tempest
{
    public sealed partial class CityView
    {
        // Irregular layered lobes with a darker understorey than the sunlit tips.
        // Parameters are deterministic per tree, including the direction of growth.
        void Cluster(Vector3 p,float radius,float height,int seed,bool pine,bool small)
        {
            int n=small?5:7;
            int shade=pine?0x215b59:0x368559;
            int middle=pine?0x35786b:0x62a747;
            int light=pine?0x8bc4a7:0x8ec751;
            Vector3 offset=Ring(seed*2.39f)*radius;
            Vector3 top=p+Y*height+offset*.14f;
            Vector3 bottom=p-Y*height*.43f;
            Vector3 Tuft(int j)
            {
                float phase=(j%n)*(2*Mathf.PI/n)+seed*2.03f;
                Vector3 edge=Ring(phase)*radius;
                float irregular=.96f+.153f*Mathf.Sin(phase*4+seed);
                return p+edge*irregular+Y*(.113f*height*Mathf.Cos(phase*3-seed));
            }
            Vector3 Shoulder(Vector3 low)=>Vector3.Lerp(low,top,.51f)+(low-p)*(pine?.062f:.35f);
            Vector3 a=Tuft(0);
            for(int j=1;j<=n;j++)
            {
                Vector3 b=Tuft(j);
                Vector3 u=Shoulder(a),v=Shoulder(b);
                Triangle(shade,b,a,bottom);
                Quad((j+seed)%4==0?shade:middle,a,b,v,u);
                Triangle((j+seed)%3==0 || pine && seed%4!=3?middle:light,u,v,top);
                if(pine && !small)
                {
                    Vector3 overhang=Vector3.Lerp(a,b,.58f);
                    Vector3 tip=overhang+(overhang-p)*.33f-Y*(.069f*height);
                    Triangle(middle,u,a,tip);
                    Triangle((j&1)==0?light:middle,u,tip,v);
                    Triangle(middle,v,tip,b);
                }
                a=b;
            }
        }

        void Canopy(Vector3 p,float h,float r,int index)
        {
            bool near=Mathf.Abs(p.x)<4.4f && p.z<15;
            bool pine=city==1 || city==4;
            Spire(Timber,p,h*.049f,h*.026f,h*.471f,near?7:4,false);
            if(city==3 || city==6){ Palm(p,h,index); return; }
            if(pine)
            {
                int levels=near?5:3;
                for(int tier=0;tier<levels;tier++)
                {
                    float t=(float)tier/(levels-1);
                    Cluster(p+Y*(h*(.29f+.48f*t)),h*(.285f-.16f*t),h*(.424f-.159f*t),
                            index*7+tier,true,!near);
                }
                return;
            }
            Vector3 basePoint=p+Y*(h*.333f);
            int branches=near?5:3;
            for(int k=0;k<branches;k++)
            {
                float t=k/(float)branches;
                Vector3 shoulder=basePoint+Y*(h*(.136f+.17f*t))+
                    Ring(index*1.624f+k*2.399f)*(r*(.73f+.12f*Mathf.Cos(k)));
                if(near)Rod(Timber,basePoint,shoulder,.028f*h);
                Cluster(shoulder,r*(.66f+.164f*t),h*(.181f+.085f*t),index*11+k,false,true);
            }
            Cluster(p+Y*(h*.692f),r*.895f,h*.295f,index*13,false,!near);
        }

        void Ridge(Vector3 p,float r,Vector3 peak,int color,int seed)
        {
            // A folded ridge with projecting spurs breaks the repetitive pyramid silhouette.
            bool snowy=city==1 || city==4;
            const int count=14;
            Vector3 Vtx(int i,int band)
            {
                float angle=(i%count)*Mathf.PI*2/count;
                float bump=Mathf.Sin(seed+angle*5.0f)*.146f+Mathf.Cos(angle*3.0f)*.084f;
                float t=band==0?0:band==1?.36f+bump*.42f:band==2?.681f+bump*.63f:.811f+bump*.44f;
                Vector3 foot=p+Ring(angle)*(r*(1+bump));
                Vector3 v=Vector3.Lerp(foot,peak,t);
                v.x+=Mathf.Sin(t*Mathf.PI)*r*.195f*Mathf.Cos(seed*2.39f);
                v.z+=Mathf.Sin(t*Mathf.PI)*r*.085f*Mathf.Sin(seed*2.39f);
                return v;
            }
            for(int i=0;i<count;i++)
            {
                int cap=snowy && peak.y>6f?0xcadbe0:color;
                Vector3 a=Vtx(i,0),b=Vtx(i+1,0);
                for(int j=1;j<=3;j++)
                {
                    Vector3 c=Vtx(i,j),d=Vtx(i+1,j);
                    int shade=j==3?cap:j==1 && city==4?0x3f6960:color;
                    Triangle(shade,a,b,c);
                    Triangle(j==3 && (i%4)==0?color:shade,c,b,d);
                    a=c;b=d;
                }
                Triangle(cap,a,b,peak);
            }
        }
    }
}
