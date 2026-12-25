using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tempest
{
    // One draw per layer. All vertex data is built once, except for the small
    // mutable surface shared by the funnel, rain rings, wind ribbons and lightning.
    internal sealed class WeatherLayer
    {
        public readonly Mesh mesh;
        public readonly Material material;
        public readonly MeshRenderer renderer;

        public WeatherLayer(Transform parent, string title, string resource)
        {
            mesh = new Mesh { name = title };
            material = new Material(Resources.Load<Shader>(resource)) { name = title };
            var obj = new GameObject(title);
            obj.transform.SetParent(parent, false);
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        public void Release()
        {
            Object.Destroy(mesh);
            Object.Destroy(material);
        }
    }

    internal sealed class WeatherGeometry
    {
        readonly List<Vector3> vertices = new List<Vector3>(4096);
        readonly List<Color32> colours = new List<Color32>(4096);
        readonly List<Vector4> data = new List<Vector4>(4096);
        readonly List<int> indices = new List<int>(6144);
        Vector4 drift;

        void Point(Vector3 p, Color32 colour, Vector4 uv)
        {
            vertices.Add(p);
            colours.Add(colour);
            data.Add(uv);
        }

        void Indices()
        {
            int i = vertices.Count;
            indices.Add(i); indices.Add(i + 1); indices.Add(i + 2);
            indices.Add(i); indices.Add(i + 2); indices.Add(i + 3);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 colour)
        {
            Indices();
            Point(a, colour, drift); Point(b, colour, drift);
            Point(c, colour, drift); Point(d, colour, drift);
        }

        public void Patch(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 colour, int kind, float seed)
        {
            Indices();
            Point(a,colour,new Vector4(-1,-1,kind,seed));
            Point(b,colour,new Vector4(-1, 1,kind,seed));
            Point(c,colour,new Vector4( 1, 1,kind,seed));
            Point(d,colour,new Vector4( 1,-1,kind,seed));
        }

        public void VortexQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 colour, int side, int row)
        {
            Indices();
            float u=(side-1)/14f, v=(row-1)/16f;
            Point(a,colour,new Vector4(u,v,1,0));
            Point(b,colour,new Vector4(u+1f/14,v,1,0));
            Point(c,colour,new Vector4(u+1f/14,v+1f/16,1,0));
            Point(d,colour,new Vector4(u,v+1f/16,1,0));
        }

        public void Commit(Mesh mesh, Bounds bounds, bool readOnly = true)
        {
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colours);
            mesh.SetUVs(0, data);
            mesh.SetTriangles(indices, 0, false);
            mesh.bounds = bounds;
            if (readOnly) mesh.UploadMeshData(true);
            vertices.Clear(); colours.Clear(); data.Clear(); indices.Clear();
            drift = Vector4.zero;
        }

        public void Sky(Mesh mesh)
        {
            Vector3 x = Vector3.right * 55, y = Vector3.up * 55, z = Vector3.forward * 55;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Vector3 side = x * sign;
                Quad(side-y-z, side+y-z, side+y+z, side-y+z, Color.white);
                side = y * sign;
                Quad(side-x-z, side+x-z, side+x+z, side-x+z, Color.white);
                side = z * sign;
                Quad(side-x-y, side+x-y, side+x+y, side-x+y, Color.white);
            }
            Commit(mesh, new Bounds(Vector3.zero, Vector3.one * 110));
        }

        // One immutable, irregular grid. The water material moves its crests on
        // the GPU and shades individual triangles. Lower edges seal the tank.
        public void FloodSurface(Mesh mesh)
        {
            const int columns = 64, rows = 96;
            var random = new System.Random(348);
            var near = new Vector3[columns + 1];
            var far = new Vector3[columns + 1];
            Vector3 Bed(Vector3 p) => p - Vector3.up;
            for (int j = 0; j <= rows; ++j)
            {
                for (int i = 0; i <= columns; ++i)
                {
                    float x = -18 + i * (36f / columns);
                    float z = 1.53f + j * (26f / rows);
                    if (i > 0 && i < columns) x += ((float)random.NextDouble() - .5f) * .27f;
                    if (j > 0 && j < rows) z += ((float)random.NextDouble() - .5f) * .13f;
                    far[i] = new Vector3(x, 0, z);
                    if (i > 0 && j > 0)
                        Quad(near[i - 1], far[i - 1], far[i], near[i], Color.white);
                    if (i > 0 && (j == 0 || j == rows))
                        Quad(far[i - 1], far[i], Bed(far[i]), Bed(far[i - 1]), Color.white);
                    if (j > 0 && (i == 0 || i == columns))
                        Quad(near[i], far[i], Bed(far[i]), Bed(near[i]), Color.white);
                }
                var previous = near; near = far; far = previous;
            }
            Commit(mesh, new Bounds(new Vector3(0, .7f, 14.53f), new Vector3(36, 1.6f, 26)));
        }

        public void Precipitation(Mesh mesh, int quality)
        {
            var random = new System.Random(101);
            int drops = 1990 + quality * 1090;
            int flakes = 1290 + quality * 720;
            int beads = 185 + quality * 78;
            for (int i = 0; i < drops + flakes + beads; ++i)
            {
                Vector3 seed = new Vector3((float)random.NextDouble(), (float)random.NextDouble(),
                    (float)random.NextDouble());
                var variation = new Color32((byte)(i < drops ? 0 : i < drops + flakes ? 255 : 127), (byte)random.Next(242),
                    (byte)random.Next(256), (byte)random.Next(256));
                Indices();
                Point(seed, variation, new Vector2(-1, -1));
                Point(seed, variation, new Vector2(-1, 1));
                Point(seed, variation, new Vector2(1, 1));
                Point(seed, variation, new Vector2(1, -1));
            }
            Commit(mesh, new Bounds(new Vector3(0, 4, 11), new Vector3(30, 10, 24)), false);
        }

        public void Clouds(Mesh mesh,int quality)
        {
            // Fixed positions make both eyes see the same sheets. The shader
            // advects these anchors and grows each bank from local humidity.
            void Bank(float x,float y,float z,float kind,float seed)
            {
                var anchor=new Vector3(x,y,z);
                Indices();
                Point(anchor,Color.white,new Vector4(-1,-1,kind,seed));
                Point(anchor,Color.white,new Vector4(-1, 1,kind,seed));
                Point(anchor,Color.white,new Vector4( 1, 1,kind,seed));
                Point(anchor,Color.white,new Vector4( 1,-1,kind,seed));
            }
            int columns=quality==0?4:6;
            for(int row=3;row>=0;row--)
            for(int i=0;i<columns;i++)
            {
                float seed=Mathf.Repeat(i*.618034f+row*.3463f,1);
                Bank(28f*((i+.5f)/columns-.5f),4.55f+seed*1.6f,3+5*row,0,seed);
            }
            for(int i=1;i>=0;i--)
            {
                Bank(0,0,0,1+i,.47f+i*.36f);
                if(quality>0)Bank(0,0,0,3+i,.74f-i*.46f);
                Bank(0,0,0,5+i,.66f-i*.31f);
            }
            for(int i=0;i<5+quality*2;++i)Bank(0,0,0,7,Mathf.Repeat(i*.618034f,1));
            Commit(mesh,new Bounds(new Vector3(0,5,11),new Vector3(50,20,36)),false);
        }
    }
}
