using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WeatherLab.Station
{
    // A group of fixed parts shares one mesh. Coordinates are in metres.
    internal sealed class Geometry
    {
        readonly List<Vector3> vertices = new();
        readonly List<Vector3> normals = new();
        readonly List<Color32> colours = new();
        readonly List<Vector2> surfaces = new();
        readonly List<int> indices = new();
        public const int Paint = 0, Oak = 1, Emissive = 2, Town = 3, Window = 4,
                         Tile = 5, Metal = 6, Leaf = 7, Roof = 8, Ground = 9, Fabric = 10;
        public static Color32 C(int rgb) => new((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        public static Vector3 V(float x, float y, float z) => new(x,y,z);
        public static Quaternion Q(float x, float y, float z) => Quaternion.Euler(x,y,z);
        public static GameObject Group(Transform parent, string name, Vector3 pos, Quaternion rotation = default)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = pos;
            if (rotation != default) obj.transform.localRotation = rotation;
            return obj;
        }

        public MeshRenderer Finish(Transform parent, Material material, string name)
        {
            var go = Group(parent, name, Vector3.zero);
            var mesh = new Mesh { name = name };
            if (vertices.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colours);
            mesh.SetUVs(0, surfaces);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        void Point(Vector3 point, Vector3 normal, int colour, int surface)
        {
            vertices.Add(point);
            normals.Add(normal);
            colours.Add(C(colour));
            surfaces.Add(new Vector2(surface, 0));
        }

        public void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int colour, int surface = Paint)
        {
            var normal = Vector3.Cross(b-a, c-a).normalized;
            int k = vertices.Count;
            Point(a,normal,colour,surface);
            Point(b,normal,colour,surface);
            Point(c,normal,colour,surface);
            indices.Add(k); indices.Add(k+1); indices.Add(k+2);
            if (c == d) return;
            Point(d,normal,colour,surface);
            indices.Add(k); indices.Add(k+2); indices.Add(k+3);
        }

        public void Box(float x,float y,float z,float w,float h,float depth,int colour,int surface = Paint)
            => Box(V(x,y,z),V(w,h,depth),colour,surface,Quaternion.identity);

        public void Box(Vector3 pos, Vector3 size, int colour, int surface, Quaternion rotation)
        {
            Vector3 x = rotation * Vector3.right * (size.x/2);
            Vector3 y = rotation * Vector3.up * (size.y/2);
            Vector3 z = rotation * Vector3.forward * (size.z/2);
            Face(pos-x-y-z,pos-x+y-z,pos+x+y-z,pos+x-y-z,colour,surface);
            Face(pos+x-y+z,pos+x+y+z,pos-x+y+z,pos-x-y+z,colour,surface);
            Face(pos-x+y-z,pos-x+y+z,pos+x+y+z,pos+x+y-z,colour,surface);
            Face(pos-x-y+z,pos-x-y-z,pos+x-y-z,pos+x-y+z,colour,surface);
            Face(pos-x-y+z,pos-x+y+z,pos-x+y-z,pos-x-y-z,colour,surface);
            Face(pos+x-y-z,pos+x+y-z,pos+x+y+z,pos+x-y+z,colour,surface);
        }

        public void Rod(Vector3 a,Vector3 b,float radius,int colour,int surface = Paint,int sides = 10)
            => Taper(a,b,radius,radius,colour,surface,sides);

        public void Taper(Vector3 a,Vector3 b,float r0,float r1,int colour,int surface = Paint,int sides = 12)
        {
            var axis = (b-a).normalized;
            var u = Vector3.Cross(axis, Mathf.Abs(axis.y) > .95f ? Vector3.forward : Vector3.up).normalized;
            var v = Vector3.Cross(axis,u);
            Vector3 last = u;
            for (int i=1;i<=sides;i++)
            {
                float angle = 2*Mathf.PI*i/sides;
                Vector3 next = Mathf.Cos(angle)*u+Mathf.Sin(angle)*v;
                Face(a+last*r0,a+next*r0,b+next*r1,b+last*r1,colour,surface);
                Face(a,a+next*r0,a+last*r0,a+last*r0,colour,surface);
                if (r1 > 0) Face(b,b+last*r1,b+next*r1,b+next*r1,colour,surface);
                last = next;
            }
        }

        public void Disc(float x,float y,float z,float radius,float depth,int colour,int surface=Paint,int sides=24)
            => Rod(V(x,y,z+depth/2),V(x,y,z-depth/2),radius,colour,surface,sides);
    }
}
