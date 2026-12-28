using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Tempest
{
    // One vertex-coloured mesh per rigid assembly. A moving part has its own pivot.
    public sealed partial class Forge : IDisposable
    {
        public readonly Transform Root;
        readonly List<Forge> children=new List<Forge>();
        List<Vector3> v=new List<Vector3>(), n=new List<Vector3>();
        List<Color32> c=new List<Color32>();
        List<int> indices=new List<int>();
        Mesh mesh;
        readonly Material mat;
        readonly bool owner;
        static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;

        readonly TouchSpace space;
        List<TouchShape> solids;
        int touch;
        bool insideBox;
        void Record(TouchShape part)
        {
            if(space==null||touch==SurfaceId.None)return;
            part.Id=touch;
            (solids??=new List<TouchShape>()).Add(part);
        }
        public Forge(Transform root,bool solid=true)
        {
            Root=root; owner=true;
            var map=solid?root.GetComponentInParent<Station>(true)?.Surfaces:null;
            space=map!=null&&map.Enabled?map:null;
            touch=SurfaceId.Solid;
            mat=new Material(Resources.Load<Shader>("WorkshopSteel")){name="Industrial finishes"};
        }
        Forge(Transform t,Forge parent,int id)
        {
            Root=t;mat=parent.mat;space=parent.space;
            touch=id==SurfaceId.Inherit?parent.touch:id;
        }
        public Forge Part(string name,Vector3 position,int id=SurfaceId.Inherit)
        {
            var part=new Forge(Art.Node(Root,name,position),this,id);children.Add(part);return part;
        }
        void Add(Vector3 p,Vector3 normal,int col,bool emit)
        {
            v.Add(p); n.Add(normal);
            c.Add(new Color32((byte)(col>>16),(byte)(col>>8),(byte)col,(byte)(emit?0:255)));
        }
        void Face(int i)
        {
            indices.Add(i);indices.Add(i+1);indices.Add(i+2);
            indices.Add(i);indices.Add(i+2);indices.Add(i+3);
        }
        public void Quad(Vector3 a,Vector3 b,Vector3 d,Vector3 e,int color,bool glow=false)
        {
            if(!insideBox&&space!=null&&touch!=SurfaceId.Globe)
            {
                Record(TouchShape.Tri(a,b,d));Record(TouchShape.Tri(a,d,e));
            }
            var norm=Vector3.Cross(b-a,d-a).normalized;
            Face(v.Count);Add(a,norm,color,glow);Add(b,norm,color,glow);Add(d,norm,color,glow);Add(e,norm,color,glow);
        }
        void Triangle(Vector3 a, Vector3 b, Vector3 d, Vector3 outward,int color,bool glow)
        {
            if(Vector3.Dot(Vector3.Cross(b-a,d-a),outward)<0) (b,d)=(d,b);
            for(int j=0;j<3;j++)indices.Add(v.Count+j);
            Add(a,outward,color,glow); Add(b,outward,color,glow);Add(d,outward,color,glow);
        }
        public void Box(Vector3 center,Vector3 size,int color,bool glow=false,Quaternion rotation=default)
        {
            if(rotation==default || rotation.x==0 && rotation.y==0 && rotation.z==0 && rotation.w==0) rotation=Quaternion.identity;
            if(space!=null)Record(TouchShape.Box(center,size*.5f,rotation));
            insideBox=true;
            Vector3 x=rotation*X,y=rotation*Y,z=rotation*Z;
            float w=Mathf.Abs(size.x)*.5f,h=Mathf.Abs(size.y)*.5f,d=Mathf.Abs(size.z)*.5f;
            float least=Mathf.Min(w,Mathf.Min(h,d));
            float r=glow || least<.028f?0:Mathf.Min(.016f,least*.16f);
            void Plate(Vector3 p,Vector3 u,Vector3 t)
            {
                p+=center;
                Quad(p-u-t,p+u-t,p+u+t,p-u+t,color,glow);
            }
            Vector3 a=x*(w-r),b=y*(h-r),e=z*(d-r);
            for(int s=-1;s<2;s+=2)
            {
                Plate(x*(w*s),b,e*s); Plate(y*(h*s),e,a*s); Plate(z*(d*s),a,b*s);
                if(r<=0)continue;
                for(int t=-1;t<2;t+=2)
                {
                    void Edge(Vector3 u,Vector3 m,Vector3 da,Vector3 db,Vector3 extent)
                    {
                        Vector3 one=center+u+m+da*r,two=center+u+m+db*r;
                        var len=extent*(s*t);
                        Quad(one-len,two-len,two+len,one+len,color,glow);
                    }
                    Edge(a*s,b*t,x*s,y*t,e);
                    Edge(b*s,e*t,y*s,z*t,a);
                    Edge(e*s,a*t,z*s,x*t,b);
                    for(int l=-1;l<2;l+=2)
                    {
                        var p=center+a*s+b*t+e*l;
                        Triangle(p+x*(r*s),p+y*(r*t),p+z*(r*l),(x*s+y*t+z*l).normalized,color,glow);
                    }
                }
            }
            insideBox=false;
        }
        static void Basis(Vector3 axis,out Vector3 a,out Vector3 b)
        {
            a=Vector3.Cross(axis,Mathf.Abs(axis.y)>.96f?X:Y).normalized;
            b=Vector3.Cross(axis,a);
        }
        static Vector3 Spin(Vector3 x,Vector3 y,float angle)=>x*Mathf.Cos(angle)+y*Mathf.Sin(angle);
        public void Rod(Vector3 start,Vector3 end,float radius,int color,bool glow=false,int sides=20)
        {
            var axis=(end-start).normalized; if(axis.sqrMagnitude<.1f)return;
            if(space!=null)Record(TouchShape.Cylinder(start,end,radius));
            Basis(axis,out var x,out var y);
            int i=v.Count;
            Add(start,-axis,color,glow);Add(end,axis,color,glow);
            for(int j=0;j<=sides;j++)
            {
                Vector3 m=Spin(x,y,j*2f*Mathf.PI/sides),da=m*radius;
                int k=v.Count;
                Add(start+da,-axis,color,glow); Add(end+da,axis,color,glow);
                Add(start+da,m,color,glow); Add(end+da,m,color,glow);
                if(j==0)continue;
                indices.Add(i);indices.Add(k);indices.Add(k-4);
                indices.Add(i+1);indices.Add(k-3);indices.Add(k+1);
                indices.Add(k-2);indices.Add(k+2);indices.Add(k+3);
                indices.Add(k-2);indices.Add(k+3);indices.Add(k-1);
            }
        }
        void Grid(int a,int b)
        {
            indices.Add(a);indices.Add(b);indices.Add(b+1);
            indices.Add(a);indices.Add(b+1);indices.Add(a+1);
        }
        public void Ring(Vector3 center,Vector3 axis,float radius,float tube,int color,bool glow=false,int sides=40)
        {
            if(space!=null)Record(TouchShape.Ring(center,axis,radius,tube));
            axis.Normalize();Basis(axis,out var x,out var y);
            int steps=tube<.016f?6:9;
            for(int j=0;j<=sides;j++)
            {
                Vector3 away=Spin(x,y,j*2*Mathf.PI/sides);
                for(int l=0;l<=steps;l++)
                {
                    var normal=Spin(away,axis,l*2*Mathf.PI/steps);
                    if(j>0 && l>0)Grid(v.Count-steps-2,v.Count-1);
                    Add(center+away*radius+normal*tube,normal,color,glow);
                }
            }
        }
        public void Ball(Vector3 center,Vector3 size,int color,bool glow=false)
        {
            if(space!=null)Record(TouchShape.Ball(center,size*.5f));
            const int count=14,lat=8;
            for(int j=0;j<=count;j++)
            {
                var side=Spin(X,Y,j*2*Mathf.PI/count);
                for(int l=0;l<=lat;l++)
                {
                    var norm=Spin(side,Z,(l/(float)lat-.5f)*Mathf.PI);
                    if(j>0 && l>0)Grid(v.Count-lat-2,v.Count-1);
                    Add(center+Vector3.Scale(size,norm)*.5f,norm,color,glow);
                }
            }
        }
        public Text Label(string text,Vector3 center,float height,int color,Quaternion rotation=default)
        {
            var canvas=new GameObject("Engraving",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();
            canvas.renderMode=RenderMode.WorldSpace;
            var t=(RectTransform)canvas.transform;
            t.SetParent(Root,false); t.localPosition=center;
            t.localScale=Vector3.one*height/72;
            if(rotation.w!=0 || rotation.x!=0 || rotation.y!=0 || rotation.z!=0)t.localRotation=rotation;
            t.sizeDelta=new Vector2(96*Mathf.Max(text.Length+1,4),220);
            var label=canvas.gameObject.AddComponent<Text>();
            label.raycastTarget=false; label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize=72; label.fontStyle=FontStyle.Bold;
            label.horizontalOverflow=HorizontalWrapMode.Overflow; label.verticalOverflow=VerticalWrapMode.Overflow;
            label.alignment=TextAnchor.MiddleCenter;label.text=text;
            label.color=new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,255);
            return label;
        }
        internal void Pane(Vector3 position,Vector3 size)
        {
            if(space!=null)Record(TouchShape.Box(position,size*.5f,Quaternion.identity));
        }
        internal void Globe(float radius)
        {
            if(space!=null)Record(TouchShape.Ball(Vector3.zero,Vector3.one*radius));
        }
        // The isolated verification player can inspect actual glove vertices
        // before they are released from CPU memory. Compiled away in builds.
        partial void InspectVertices(List<Vector3> points);
        public void Finish()
        {
            if(v.Count>0)
            {
                mesh=new Mesh{name=Root.name+" / shell",indexFormat=v.Count>65500?IndexFormat.UInt32:IndexFormat.UInt16};
                WorkshopArt.Bake(v,n,c);
                InspectVertices(v);
                mesh.SetVertices(v);mesh.SetNormals(n);mesh.SetColors(c);mesh.SetTriangles(indices,0);mesh.UploadMeshData(true);
                var t=Art.Node(Root,"Finish",Vector3.zero);
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=mat;
                r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
                r.lightProbeUsage=LightProbeUsage.Off; r.reflectionProbeUsage=ReflectionProbeUsage.Off;
            }
            if(solids!=null){space.Add(Root,solids);solids=null;}
            v=null; n=null;c=null;indices=null;
            foreach(var child in children)child.Finish();
        }
        public void Dispose()
        {
            foreach(var child in children)child.Dispose();
            if(mesh)UnityEngine.Object.Destroy(mesh);
            if(owner && mat)UnityEngine.Object.Destroy(mat);
        }
    }
}
