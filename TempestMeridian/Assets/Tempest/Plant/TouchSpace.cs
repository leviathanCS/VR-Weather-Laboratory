using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tempest
{
    // One static tree per rigid mesh, including its local moving subassemblies.
    // No GameObject per rivet, no recooking of triangle meshes on Quest.
    sealed partial class TouchSpace
    {
        sealed class Axis : IComparer<TouchShape>
        {
            readonly int i;
            public Axis(int axis)=>i=axis;
            public int Compare(TouchShape a,TouchShape b)=>(a.Min[i]+a.Max[i]).CompareTo(b.Min[i]+b.Max[i]);
        }
        static readonly Axis[] order={new Axis(0),new Axis(1),new Axis(2)};
        struct Node
        {
            public Vector3 Min,Max;
            public int First,Count,Next;
        }
        sealed class Batch
        {
            public Transform Root;
            public TouchShape[] Shapes;
            Node[] tree;
            int used;
            public bool Town,Visible;
            public Matrix4x4 Matrix;
            Vector3 min,max,scale;
            public int Stamp;
            readonly GameObject owner;
            bool cached;
            Matrix4x4 inverse;
            // Keep the last world transform of nearby rigid station geometry.
            // Never duplicate the many thousands of city triangles.
            readonly TouchShape[] placed;
            readonly int[] generation;
            int revision;
            public Batch(Transform root,List<TouchShape> source,bool town)
            {
                Root=root;owner=root.gameObject;Shapes=source.ToArray();Town=town;
                tree=new Node[Math.Max(1,Shapes.Length/2+2)];
                Split(0,Shapes.Length);
                if(!town&&Shapes.Length>=8)
                {
                    placed=new TouchShape[Shapes.Length];generation=new int[Shapes.Length];
                }
                if(tree.Length>used+3)Array.Resize(ref tree,used);
            }
            void Split(int first,int count)
            {
                int index=used++;
                var n=new Node{Min=Shapes[first].Min,Max=Shapes[first].Max,First=first,Count=count};
                for(int i=1;i<count;i++)
                {
                    n.Min=Vector3.Min(n.Min,Shapes[first+i].Min);
                    n.Max=Vector3.Max(n.Max,Shapes[first+i].Max);
                }
                if(count>9)
                {
                    Vector3 size=n.Max-n.Min;
                    int axis=size.x>size.z?0:2;if(size.y>size[axis])axis=1;
                    Array.Sort(Shapes,first,count,order[axis]);
                    Split(first,count/2);Split(first+count/2,count-count/2);
                    n.Count=0;
                }
                n.Next=used;tree[index]=n;
            }
            static void TransformBox(in Matrix4x4 m,Vector3 c,Vector3 r,out Vector3 lo,out Vector3 hi)
            {
                Vector3 p=m.MultiplyPoint3x4(c);
                var b=new Vector3(
                    Mathf.Abs(m.m00)*r.x+Mathf.Abs(m.m01)*r.y+Mathf.Abs(m.m02)*r.z,
                    Mathf.Abs(m.m10)*r.x+Mathf.Abs(m.m11)*r.y+Mathf.Abs(m.m12)*r.z,
                    Mathf.Abs(m.m20)*r.x+Mathf.Abs(m.m21)*r.y+Mathf.Abs(m.m22)*r.z);
                lo=p-b;hi=p+b;
            }
            static bool Separate(Vector3 a,Vector3 b,Vector3 lo,Vector3 hi)=>
                a.x>hi.x||a.y>hi.y||a.z>hi.z||b.x<lo.x||b.y<lo.y||b.z<lo.z;
            public void Collect(int stamp,Vector3 lo,Vector3 hi,List<TouchShape> output)
            {
                if(Stamp!=stamp)
                {
                    Stamp=stamp;
                    Visible=Root&&owner.activeInHierarchy;
                    if(!Visible)return;
                    // Every generated mesh has a single geometry batch. Static
                    // scenery keeps its world bounds between hand queries.
                    if(!cached||Root.hasChanged)
                    {
                        Matrix=Root.localToWorldMatrix;
                        var size=tree[0];
                        TransformBox(Matrix,(size.Min+size.Max)*.5f,(size.Max-size.Min)*.5f,out min,out max);
                        scale=new Vector3(((Vector3)Matrix.GetColumn(0)).magnitude,((Vector3)Matrix.GetColumn(1)).magnitude,
                            ((Vector3)Matrix.GetColumn(2)).magnitude);
                        inverse=Matrix.inverse;
                        cached=true;Root.hasChanged=false;revision++;
                    }
                }
                if(!Visible||Separate(min,max,lo,hi))return;
                if(scale.x<1e-6f||scale.y<1e-6f||scale.z<1e-6f)return;
                TransformBox(inverse,(lo+hi)*.5f,(hi-lo)*.5f,out var l,out var u);
                for(int index=0;index<used;)
                {
                    var n=tree[index];
                    if(Separate(n.Min,n.Max,l,u)){index=n.Next;continue;}
                    for(int i=n.First;i<n.First+n.Count;i++)
                    {
                        ref var p=ref Shapes[i];
                        if(!p.Intersects(l,u))continue;
                        // The inverse of a tilted panel expands the query box.
                        // Eliminate its corners before the per-finger passes.
                        if(placed==null)
                        {
                            var current=p.Place(Matrix,scale);
                            if(current.Intersects(lo,hi))output.Add(current);
                            continue;
                        }
                        if(generation[i]!=revision)
                        {
                            placed[i]=p.Place(Matrix,scale);generation[i]=revision;
                        }
                        if(placed[i].Intersects(lo,hi))output.Add(placed[i]);
                    }
                    index++;
                }
            }
        }
        readonly List<Batch> bodies=new List<Batch>(256);
        readonly List<Line> lines=new List<Line>(5);
        struct Line {public Transform Root;public Vector3[] Trail;public float Radius;public Renderer Skin;}
        readonly List<TouchShape> fixedWorld=new List<TouchShape>();
        internal readonly List<TouchShape> People=new List<TouchShape>(64);
        int stamp=1;
        public bool Enabled;
        public int Count {get;private set;}
        public void Add(Transform root,List<TouchShape> source,bool city=false)
        {
            if(!Enabled||!root||source==null||source.Count==0)return;
            bodies.Add(new Batch(root,source,city));Count+=source.Count;
        }
        public void AddTube(Transform root,Vector3[] trail,float r,Renderer skin=null)
        {
            if(Enabled)lines.Add(new Line{Root=root,Trail=trail,Radius=r,Skin=skin});
        }
        public void AddStatic(TouchShape shape,int id=SurfaceId.Solid)
        {
            if(!Enabled)return;
            shape.Id=id;fixedWorld.Add(shape);
        }
        public void ClearTown()
        {
            People.Clear();
            for(int i=bodies.Count-1;i>=0;i--)
                if(bodies[i].Town){Count-=bodies[i].Shapes.Length;bodies.RemoveAt(i);}
        }
        public void Refresh()=>stamp++;
        public void Collect(Vector3 lo,Vector3 hi,List<TouchShape> output)
        {
            output.Clear();
            for(int i=0;i<bodies.Count;i++)bodies[i].Collect(stamp,lo,hi,output);
            for(int i=0;i<fixedWorld.Count;i++)if(fixedWorld[i].Intersects(lo,hi))output.Add(fixedWorld[i]);
            for(int i=0;i<People.Count;i++)if(People[i].Intersects(lo,hi))output.Add(People[i]);
            foreach(var line in lines)
            {
                if(!line.Root||!line.Root.gameObject.activeInHierarchy||line.Trail.Length<2||line.Skin&&!line.Skin.enabled)continue;
                var m=line.Root.localToWorldMatrix;
                var a=m.MultiplyPoint3x4(line.Trail[0]);
                var extent=Vector3.one*line.Radius;
                Vector3 l=lo-extent,u=hi+extent;
                for(int j=1;j<line.Trail.Length;j++)
                {
                    var b=m.MultiplyPoint3x4(line.Trail[j]);
                    if(!(a.x<l.x&&b.x<l.x||a.x>u.x&&b.x>u.x||
                        a.y<l.y&&b.y<l.y||a.y>u.y&&b.y>u.y||
                        a.z<l.z&&b.z<l.z||a.z>u.z&&b.z>u.z))
                    {
                        var shape=TouchShape.Cylinder(a,b,line.Radius);
                        if(shape.Intersects(lo,hi)){shape.Id=SurfaceId.Cable;shape.Soft=true;output.Add(shape);}
                    }
                    a=b;
                }
            }
        }
    }

    public sealed partial class Station
    {
        internal readonly TouchSpace Surfaces=new TouchSpace();
        bool DirectOnly=>xr&&!career.RayControl;
    }
}
