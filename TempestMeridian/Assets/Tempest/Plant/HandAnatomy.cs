using UnityEngine;

namespace Tempest
{
    // Palm and phalanges are sampled from the same joints as the render mesh.
    // Overlapping padded spheres cover the links even between the joints.
    struct PadPoint
    {
        public Vector3 Offset;
        public float Radius;
        public int Finger;
        public PadPoint(Vector3 p,float r,int finger=-1){Offset=p;Radius=r;Finger=finger;}
    }
    struct FingerPose
    {
        public Quaternion First,Middle,End;
        public static FingerPose Between(in FingerPose a,in FingerPose b,float t)=>new FingerPose {
            First=Quaternion.Lerp(a.First,b.First,t),Middle=Quaternion.Lerp(a.Middle,b.Middle,t),
            End=Quaternion.Lerp(a.End,b.End,t)};
    }

    public sealed partial class Gloves
    {
        internal FingerPose Finger(int i)=>new FingerPose{
            First=knuckle[i].localRotation,Middle=tip[i].localRotation,
            End=i==4?Quaternion.identity:distal[i].localRotation};
        internal void PlaceFinger(int i,in FingerPose pose)
        {
            knuckle[i].localRotation=pose.First;tip[i].localRotation=pose.Middle;
            if(i!=4)distal[i].localRotation=pose.End;
            shape=-2;
        }
        // Close each successive bone up to the tangent of the grip. The four
        // hand lengths differ, and the thumb approaches the opposite side.
        internal void Enclose(float radius,float offset)
        {
            Vector3 axis=new Vector3(0,-radius-.0325f,offset);
            for(int i=0;i<5;i++)
            {
                bool thumb=i==4;
                float sign=thumb?-1:1;
                Vector3 p=knuckle[i].localPosition-axis;
                Quaternion prev=Quaternion.identity;
                float previous=0;
                for(int j=0;j<(thumb?2:3);j++)
                {
                    float reach=j==0?tip[i].localPosition.z:j==1&&!thumb?distal[i].localPosition.z:EndLength(i);
                    float pad=thumb?.0165f:(i==3?.0114f:.0126f);
                    float gap=Mathf.Max(radius+pad,Mathf.Sqrt(p.y*p.y+p.z*p.z));
                    float angle=Mathf.Atan2(sign*p.z,p.y)+Mathf.Acos(Mathf.Clamp01((radius+pad)/gap));
                    angle=Mathf.Clamp(angle,previous,Mathf.Min(previous+(j==0?1.56f:1.37f),2.84f));
                    float a=angle;
                    Vector3 direction=new Vector3(thumb?-side*(j==0?.31f:.66f):0,-Mathf.Sin(a),sign*Mathf.Cos(a)).normalized;
                    Quaternion q=Quaternion.LookRotation(direction,new Vector3(0,Mathf.Cos(a),sign*Mathf.Sin(a)));
                    var bone=j==0?knuckle[i]:j==1?tip[i]:distal[i];
                    bone.localRotation=Quaternion.Inverse(prev)*q;prev=q;
                    p+=direction*reach;previous=angle;
                }
            }
            shape=-2;
        }
        static float EndLength(int i)
        {
            float length=i==4?.069f:i==3?.059f:i==1?.084f:i==2?.077f:.073f;
            float radius=i==4?.013f:i==3?.0091f:.0101f;
            return (length*.455f-radius*.52f)*(i==4?1:.43f);
        }
        internal const int GripPads=28;
        internal const float LightScale=.43f;
        internal static Vector3 LightMount(bool right)=>new Vector3(right?.062f:-.062f,0,-.071f);
        internal bool HasLight;
        internal int PalmPads(PadPoint[] p)
        {
            int k=0;
            // Palm, heel and base of the thumb.
            p[k++]=new PadPoint(-Z*.005f,.0342f);
            for(int i=-1;i<=1;i++)
            {
                p[k++]=new PadPoint(X*(i*.024f)+Z*.017f,.0277f);
                p[k++]=new PadPoint(X*(i*.023f)-Z*.021f,.026f);
            }
            p[k++]=new PadPoint(X*(.029f*side)-Y*.011f-Z*.016f,.022f);
            // The raised seams extend above the ellipsoid on the back of
            // the hand. They must resist the surface on a backhand sweep too.
            for(int i=0;i<4;i++)
                p[k++]=new PadPoint(X*((.031f-.0205f*i)*side)+Y*.018f+Z*(i==3?.021f:.029f),.0123f);
            for(int s=-1;s<=1;s+=2)
            {
                p[k++]=new PadPoint(X*(s*.032f)+Y*.0175f-Z*.011f,.0136f);
                p[k++]=new PadPoint(X*(s*.032f)+Y*.018f+Z*.01f,.017f);
                p[k++]=new PadPoint(X*(s*.026f)-Y*.002f-Z*.005f,.0246f);
                p[k++]=new PadPoint(X*(s*.016f)+Y*.017f-Z*.012f,.0205f);
                p[k++]=new PadPoint(X*(s*.016f)+Y*.017f+Z*.007f,.0198f);
            }
            // The broad contact patch at the base of the four fingers, and
            // both ends of the longer cushion at the base of the thumb.
            for(int i=-1;i<=1;i++)
                p[k++]=new PadPoint(X*(i*.017f)-Y*.011f+Z*(i==0?.030f:.028f),i==0?.022f:.020f);
            p[k++]=new PadPoint(Y*.007f+Z*.035f,.0209f);
            for(int s=-1;s<=1;s+=2)
                p[k++]=new PadPoint(X*(.029f*side)-Y*.011f+Z*(-.016f+s*.015f),.0203f);
            p[k++]=new PadPoint(-Z*.055f,.044f);
            p[k++]=new PadPoint(-Z*.077f,.0445f);
            p[k++]=new PadPoint(-Z*.103f,.0445f);
            if(HasLight)
            {
                var socket=LightMount(side<0);
                for(int j=0;j<5;j++)p[k++]=new PadPoint(socket+Z*(-.048f+j*.018f),.018f,-2);
                for(int j=0;j<3;j++)p[k++]=new PadPoint(socket+Z*(.022f+j*.014f),.0245f,-2);
            }
            if(watchMount.gameObject.activeSelf)
            {
                for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j+=2)
                    p[k++]=new PadPoint(watchMount.localPosition+watchMount.localRotation*
                        new Vector3(.029f*i,.016f*j,-.001f),.0242f);
            }
            return k;
        }
        internal int DigitPads(PadPoint[] p,int k,int i,in FingerPose pose)
        {
            bool thumb=i==4;
            float r=thumb?.013f:i==3?.0091f:.0101f;
            Vector3 a=knuckle[i].localPosition;
            Quaternion q=pose.First;
            Vector3 b=a+q*tip[i].localPosition;
            p[k++]=new PadPoint(a,r*1.36f,i);
            for(int j=1;j<=4;j++)p[k++]=new PadPoint(Vector3.Lerp(a,b,j*.25f),r*1.24f,i);
            q*=pose.Middle;
            Vector3 c=b+q*(thumb?Z*EndLength(i):distal[i].localPosition);
            p[k++]=new PadPoint((b+c)*.5f,r*1.16f,i);
            p[k++]=new PadPoint(c,r*1.1f,i);
            if(!thumb)
            {
                q*=pose.End;
                Vector3 d=c+q*(Z*EndLength(i));
                p[k++]=new PadPoint((c+d)*.5f,r*1.13f,i);
                p[k++]=new PadPoint(d,r*1.06f,i);
            }
            return k;
        }
        internal Transform Sleeve=>cuff;
    }
}
