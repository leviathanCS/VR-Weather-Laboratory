using UnityEngine;
using System.Runtime.CompilerServices;
using System.Collections.Generic;

namespace Tempest
{
    // Geometry is captured before render batches discard their CPU vertices.
    // The local descriptions travel with their original moving assemblies.
    static class SurfaceId
    {
        public const int Solid=-1,Inherit=-2,None=-3;
        public const int Stock=100,Return=109,Pay=110,Globe=120,Screen=121,Lesson=122,PracticeBar=123,PracticeDial=124,
            Radar=130,Glass=140,OtherHand=141,City=142,Cable=143;
    }

    struct TouchShape
    {
        enum Kind:byte { Block,Round,Tube,Hoop,Face }
        Kind kind;
        byte narrowAxis;
        // A block uses three unit axes and half extents. A round shape stores
        // its axis in W. A triangle uses C,U,V as vertices.
        public Vector3 C,U,V,W,H,Min,Max;
        public int Id;
        public bool Soft;
        public bool IsFace=>kind==Kind.Face;
        static Vector3 Abs(Vector3 p)=>new Vector3(Mathf.Abs(p.x),Mathf.Abs(p.y),Mathf.Abs(p.z));
        void Bound(Vector3 r){Min=C-r;Max=C+r;}
        // Project the circle onto each axis. A broad wheel or a radar disc
        // is only a few millimetres thick in its normal direction.
        static Vector3 RadialExtent(Vector3 n,float radius)
        {
            float x=n.x*n.x,y=n.y*n.y,z=n.z*n.z;
            return radius*new Vector3(Mathf.Sqrt(y+z),Mathf.Sqrt(x+z),Mathf.Sqrt(x+y));
        }
        public static TouchShape Box(Vector3 p,Vector3 half,Quaternion q)
        {
            var a=new TouchShape{kind=Kind.Block,C=p,H=Abs(half),U=q*Vector3.right,V=q*Vector3.up,W=q*Vector3.forward};
            a.Bound(Abs(a.U)*a.H.x+Abs(a.V)*a.H.y+Abs(a.W)*a.H.z);
            return a;
        }
        public static TouchShape Cylinder(Vector3 a,Vector3 b,float r)
        {
            Vector3 axis=b-a;
            float length=axis.magnitude;
            axis=length>.00001f?axis/length:Vector3.up;
            var t=new TouchShape{kind=Kind.Tube,C=(a+b)*.5f,W=axis,H=new Vector3(r,r,length*.5f)};
            t.Bound(Abs(b-a)*.5f+RadialExtent(axis,r));
            return t;
        }
        public static TouchShape Ring(Vector3 p,Vector3 normal,float r,float tube)
        {
            var a=new TouchShape{kind=Kind.Hoop,C=p,W=normal.normalized,H=new Vector3(r,tube,0)};
            a.Bound(RadialExtent(a.W,r)+Vector3.one*tube);return a;
        }
        public static TouchShape Ball(Vector3 p,Vector3 radii)
        {
            var a=new TouchShape{kind=Kind.Round,C=p,H=Abs(radii),U=Vector3.right,V=Vector3.up,W=Vector3.forward};
            a.Bound(a.H);
            return a;
        }
        public static TouchShape Tri(Vector3 a,Vector3 b,Vector3 c)
        {
            return new TouchShape{kind=Kind.Face,C=a,U=b,V=c,W=Vector3.Cross(b-a,c-a).normalized,
                Min=Vector3.Min(a,Vector3.Min(b,c)),Max=Vector3.Max(a,Vector3.Max(b,c))};
        }
        public bool Intersects(Vector3 lo,Vector3 hi)=>
            lo.x<=Max.x&&hi.x>=Min.x&&lo.y<=Max.y&&hi.y>=Min.y&&lo.z<=Max.z&&hi.z>=Min.z;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Near(Vector3 p,float r)=>p.x+r>=Min.x&&p.x-r<=Max.x&&
            p.y+r>=Min.y&&p.y-r<=Max.y&&p.z+r>=Min.z&&p.z-r<=Max.z;
        // Tilted screens and table tops occupy a very large axis-aligned box.
        // Project onto their thin axis before computing a full surface normal.
        // Only use the plane bound where the transformed axes are orthogonal.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool BeyondPlane(Vector3 p,float radius)
        {
            if(narrowAxis==0)return false;
            Vector3 axis=narrowAxis==1?V:W;
            float half=narrowAxis==2?H.z:H.y;
            float d=(p.x-C.x)*axis.x+(p.y-C.y)*axis.y+(p.z-C.z)*axis.z;
            return Mathf.Abs(d)>half+radius+.0001f;
        }
        // Assemble only the small working set around each glove in world metres.
        public TouchShape Place(in Matrix4x4 m,Vector3 scale)
        {
            TouchShape a=this;
            a.C=m.MultiplyPoint3x4(C);
            if(kind==Kind.Face)
            {
                a=Tri(a.C,m.MultiplyPoint3x4(U),m.MultiplyPoint3x4(V));
                a.Soft=Soft;a.Id=Id;return a;
            }
            if(kind==Kind.Block||kind==Kind.Round)
            {
                a.U=m.MultiplyVector(U);a.V=m.MultiplyVector(V);a.W=m.MultiplyVector(W);
                a.Bound(Abs(a.U)*H.x+Abs(a.V)*H.y+Abs(a.W)*H.z);
                a.H=Vector3.Scale(H,new Vector3(a.U.magnitude,a.V.magnitude,a.W.magnitude));
                a.U.Normalize();a.V.Normalize();a.W.Normalize();
                if(kind==Kind.Block&&a.H.x>.08f&&Mathf.Abs(Vector3.Dot(a.U,a.V))<1e-5f&&
                   Mathf.Abs(Vector3.Dot(a.U,a.W))<1e-5f&&Mathf.Abs(Vector3.Dot(a.V,a.W))<1e-5f)
                    a.narrowAxis=(byte)(a.H.y<=a.H.z?1:2);
            }
            else
            {
                a.W=m.MultiplyVector(W);
                float z=a.W.magnitude;
                if(z>.000001f)a.W/=z;
                float transverse=Mathf.Max(Mathf.Abs(W.x)>.999f?0:scale.x,
                    Mathf.Max(Mathf.Abs(W.y)>.999f?0:scale.y,Mathf.Abs(W.z)>.999f?0:scale.z));
                a.H.x*=transverse;
                if(z>.000001f&&a.H.x>.06f)a.narrowAxis=(byte)(kind==Kind.Hoop?3:2);
                if(kind==Kind.Hoop)
                {
                    a.H.y*=Mathf.Max(transverse,z);a.Bound(RadialExtent(a.W,a.H.x)+Vector3.one*a.H.y);
                }
                else
                {
                    a.H.z*=z;a.Bound(Abs(a.W)*a.H.z+RadialExtent(a.W,a.H.x));
                }
            }
            return a;
        }
        static Vector3 Segment(Vector3 p,Vector3 a,Vector3 b)
        {
            Vector3 v=b-a;
            return a+v*Mathf.Clamp01(Vector3.Dot(p-a,v)/Mathf.Max(1e-12f,v.sqrMagnitude));
        }
        Vector3 OnTriangle(Vector3 p)
        {
            Vector3 v0=U-C,v1=V-C,v2=p-C;
            float a=Vector3.Dot(v0,v0),b=Vector3.Dot(v0,v1),c=Vector3.Dot(v1,v1);
            float d=Vector3.Dot(v2,v0),e=Vector3.Dot(v2,v1),det=a*c-b*b;
            float u=c*d-b*e,v=a*e-b*d;
            if(det>1e-15f&&u>=0&&v>=0&&u+v<=det)return p-W*Vector3.Dot(v2,W);
            Vector3 x=Segment(p,C,U),y=Segment(p,C,V),z=Segment(p,U,V);
            var q=(p-x).sqrMagnitude<(p-y).sqrMagnitude?x:y;
            return (p-q).sqrMagnitude<(p-z).sqrMagnitude?q:z;
        }
        static Vector3 Direction(Vector3 a,float length,Vector3 backup)=>length<.000001f?backup:a/length;
        public float Distance(Vector3 p,out Vector3 n)
        {
            Vector3 d=p-C;
            if(kind==Kind.Face)
            {
                Vector3 v=p-OnTriangle(p);float len=v.magnitude;
                n=Direction(v,len,W);return len;
            }
            if(kind==Kind.Round&&H.x==H.y&&H.y==H.z)
            {
                float distance=d.magnitude;
                n=Direction(d,distance,V);
                return distance-H.x;
            }
            float z=Vector3.Dot(d,W);
            if(kind==Kind.Tube||kind==Kind.Hoop)
            {
                Vector3 radial=d-z*W;float len=radial.magnitude;
                Vector3 side=len>1e-6f?radial/len:Vector3.Cross(W,Mathf.Abs(W.y)<.8f?Vector3.up:Vector3.forward).normalized;
                float a=len-H.x,b=Mathf.Abs(z)-H.z;
                if(kind==Kind.Hoop)
                {
                    Vector3 delta=side*a+W*z;
                    float dist=delta.magnitude;n=Direction(delta,dist,side);
                    return dist-H.y;
                }
                Vector3 cap=W*Mathf.Sign(z);
                if(a>0&&b>0)
                {
                    float m=Mathf.Sqrt(a*a+b*b);n=(side*a+cap*b)/m;return m;
                }
                n=a>b?side:cap;return Mathf.Max(a,b);
            }
            float x=Vector3.Dot(d,U),y=Vector3.Dot(d,V);
            if(kind==Kind.Round)
            {
                Vector3 q=new Vector3(x/Mathf.Max(.00001f,H.x),y/Mathf.Max(.00001f,H.y),z/Mathf.Max(.00001f,H.z));
                float a=q.magnitude;
                if(a<.00001f){n=V;return -H.y;}
                // Distance to the tangent plane is a conservative lower bound.
                var g=U*(q.x/Mathf.Max(.00001f,H.x))+V*(q.y/Mathf.Max(.00001f,H.y))+W*(q.z/Mathf.Max(.00001f,H.z));
                float len=g.magnitude;n=Direction(g,len,V);
                return (a-1)*a/Mathf.Max(len,.00001f);
            }
            Vector3 gap=new Vector3(Mathf.Abs(x)-H.x,Mathf.Abs(y)-H.y,Mathf.Abs(z)-H.z);
            if(gap.x<=0&&gap.y<=0&&gap.z<=0)
            {
                if(gap.z>=gap.x&&gap.z>=gap.y){n=W*Mathf.Sign(z);return gap.z;}
                if(gap.x>gap.y){n=U*Mathf.Sign(x);return gap.x;}
                n=V*Mathf.Sign(y);return gap.y;
            }
            Vector3 diff=U*(Mathf.Sign(x)*Mathf.Max(0,gap.x))+V*(Mathf.Sign(y)*Mathf.Max(0,gap.y))+
                W*(Mathf.Sign(z)*Mathf.Max(0,gap.z));
            float l=diff.magnitude;n=Direction(diff,l,W);return l;
        }
    }
}
