using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tempest
{
    // One point-sampled palette, shared by every district and moving part. Flat normals
    // are deliberate. Independent sectors let the headset cull streets behind the player.
    public sealed partial class CityView
    {
        readonly Dictionary<int, Vector2> inks = new Dictionary<int, Vector2>();
        readonly List<Mesh> ownedMeshes = new List<Mesh>();
        readonly List<Vector3> points = new List<Vector3>(24000);
        readonly List<Vector2> uvs = new List<Vector2>(24000);
        readonly List<int> indices = new List<int>(36000);
        Material paint;
        Texture2D swatches;

        TouchSpace touchWorld;
        readonly List<TouchShape> structure=new List<TouchShape>();
        bool buildingBlock;
        bool Rigid(int c)=>touchWorld!=null&&c!=Bay&&c!=River&&c!=AlpineBay&&c!=DeepBay&&c!=Reef&&c!=0x596f56;
        void RecordSolid(TouchShape part)
        {
            part.Id=SurfaceId.City;
            structure.Add(part);
        }

        void PreparePalette()
        {
            var map=GetComponentInParent<Station>()?.Surfaces;
            touchWorld=map!=null&&map.Enabled?map:null;
            swatches = new Texture2D(32, 32, TextureFormat.RGBA32, false, false)
            {
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                name = "Municipal colours"
            };
            PrepareMaps();
            paint = new Material(Resources.Load<Shader>("HorizonCity")) { name = "City enamel" };
            paint.SetTexture("_BaseMap",swatches);
        }

        Vector2 Ink(int hex)
        {
            if (inks.TryGetValue(hex, out Vector2 uv)) return uv;
            int x = inks.Count % 32, y = inks.Count / 32;
            var tone = new Color32((byte)(hex >> 16),(byte)(hex >> 8),(byte)hex,FinishType(hex));
            tones[inks.Count]=tone;
            swatches.SetPixel(x,y,tone);
            uv = new Vector2((x + .5f) / 32f, (y + .5f) / 32f);
            inks.Add(hex, uv);
            return uv;
        }

        // Faceted geometry has several normals and colours per corner.
        // Share animation work only within the same moving part, and keep
        // all original render vertices for lighting and material boundaries.
        sealed class MotionCorners
        {
            readonly System.Collections.Generic.Dictionary<Vector3,int> indices=new(512);
            public readonly int[] Source;
            public MotionCorners(int count)=>Source=new int[count];
            public void Group(Vector3[] rest,int first,int end)
            {
                indices.Clear();
                for(int j=first;j<end;j++)
                {
                    if(!indices.TryGetValue(rest[j],out int other))indices.Add(rest[j],other=j);
                    Source[j]=other;
                }
            }
        }

        Transform Finish(string title,bool movableVertices = false,bool shedsSnow=false)
        {
            CaptureBank();
            var mesh = new Mesh { name = title };
            if (movableVertices) mesh.MarkDynamic();
            if (points.Count > 65534) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(points);
            // The upper quarter of each point-sampled palette texel is
            // reserved for moving figures that will not collect roof snow.
            if(shedsSnow)for(int i=0;i<uvs.Count;i++)uvs[i]+=new Vector2(0,.01f);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            if (movableVertices)
            {
                var bounds = mesh.bounds;
                bounds.Expand(1.2f);
                mesh.bounds = bounds;
            }
            else mesh.UploadMeshData(true);
            ownedMeshes.Add(mesh);
            points.Clear();
            indices.Clear();
            uvs.Clear();
            var piece = new GameObject(title);
            piece.transform.SetParent(transform, false);
            if(touchWorld!=null)
            {
                if(!(movableVertices&&shedsSnow)&&title!="Square fountain water"&&title!="Nova fountain jets"&&
                    title!="Water glints"&&title!="Freshwater level"&&title!="Lake stage"&&
                    title!="Irrigation channels"&&!title.StartsWith("Bow wake ",System.StringComparison.Ordinal))
                    touchWorld.Add(piece.transform,structure,true);
                structure.Clear();
            }
            piece.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = piece.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = paint;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return piece.transform;
        }

        void OnDestroy()
        {
            foreach (var mesh in ownedMeshes) Destroy(mesh);
            if(lighting)Destroy(lighting);
            if(riverbank)Destroy(riverbank);
            if(masonry)Destroy(masonry);
            if (paint) Destroy(paint);
            if (swatches) Destroy(swatches);
        }

        static readonly Vector3 X = Vector3.right, Y = Vector3.up, Z = Vector3.forward;
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        void Triangle(int c, Vector3 a, Vector3 b, Vector3 d)
        {
            if(Rigid(c))RecordSolid(TouchShape.Tri(a,b,d));
            int i = points.Count;
            Vector2 uv = Ink(c);
            points.Add(a); points.Add(b); points.Add(d);
            uvs.Add(uv); uvs.Add(uv); uvs.Add(uv);
            indices.Add(i); indices.Add(i+1); indices.Add(i+2);
        }

        void Quad(int c, Vector3 a, Vector3 b, Vector3 d, Vector3 e)
        {
            if(!buildingBlock&&Rigid(c))
            {
                RecordSolid(TouchShape.Tri(a,b,d));RecordSolid(TouchShape.Tri(a,d,e));
            }
            int i = points.Count;
            Vector2 uv = Ink(c);
            // Give each pane a stable power circuit, encoded inside its point-
            // sampled palette texel. No extra vertex channels or per-frame CPU work.
            if(c==RoomLight || c==WindowGold || c==Window || c==BlueGlass || c==SkyGlass)
                uv.x+=(((i*73+indices.Count*41)%127)/126f-.5f)*.024f;
            points.Add(a); points.Add(b); points.Add(d); points.Add(e);
            uvs.Add(uv); uvs.Add(uv); uvs.Add(uv); uvs.Add(uv);
            indices.Add(i); indices.Add(i+1); indices.Add(i+2);
            indices.Add(i); indices.Add(i+2); indices.Add(i+3);
        }

        // h and v are half extents. Their cross product is the outside normal.
        void Rect(int c, Vector3 p, Vector3 h, Vector3 v) =>
            Quad(c, p-h-v, p+h-v, p+h+v, p-h+v);

        void Block(int c, Vector3 p, Vector3 h, Vector3 v, Vector3 f)
        {
            GroundObject(p,h,v,f);
            if(Rigid(c)&&v.sqrMagnitude>1e-12f&&f.sqrMagnitude>1e-12f)
            {
                var extent=new Vector3(h.magnitude,v.magnitude,f.magnitude);
                RecordSolid(TouchShape.Box(p,extent,Quaternion.LookRotation(f,v)));
            }
            buildingBlock=true;
            Rect(c, p+f, h, v); Rect(c, p-f, v, h);
            Rect(c, p+h, v, f); Rect(c, p-h, f, v);
            Rect(c, p+v, f, h); Rect(c, p-v, h, f);
            buildingBlock=false;
        }

        void Box(int c, Vector3 p, float w, float h, float d) =>
            Block(c, p, X*(w*.5f), Y*(h*.5f), Z*(d*.5f));

        void Rod(int c, Vector3 from, Vector3 to, float width)
        {
            Vector3 axis = (to-from).normalized;
            Vector3 h = Vector3.Cross(Mathf.Abs(axis.y) > .99f ? Z : Y, axis).normalized;
            Block(c, (from+to)*.5f, h*(width*.5f), Vector3.Cross(axis,h)*(width*.5f), (to-from)*.5f);
        }

        static Vector3 Ring(float a) => V(Mathf.Sin(a), 0, Mathf.Cos(a));

        void Spire(int c, Vector3 p, float r0, float r1, float height, int n = 8, bool lid = true)
        {
            float level=Ground+StreetHeight(p.z);
            if(!temporaryScenery && p.z>1.6f && p.z<22.4f && p.y<level+1.33f && p.y+height>level+.28f &&
               (height>.19f||r0>.177f))
            {
                float radius=Mathf.Max(r0,r1)+BodyRadius;
                Footprint(p,radius,radius,Solid,true);
            }
            Vector3 t = p + Y*height, a = Z;
            for (int i = 1; i <= n; ++i)
            {
                Vector3 b = Ring(i * (Mathf.PI*2/n));
                if (r1 == 0) Triangle(c, p+a*r0, p+b*r0, t);
                else
                {
                    Quad(c, p+a*r0, p+b*r0, t+b*r1, t+a*r1);
                    if (lid) Triangle(c, t+a*r1, t+b*r1, t);
                }
                a = b;
            }
        }

        void Disc(int c, Vector3 center, Vector3 normal, float r, int sides = 12)
        {
            Vector3 across = Vector3.Cross(normal, Y), prev = center + Y*r;
            for (int j = 1; j <= sides; ++j)
            {
                float a = j * Mathf.PI*2/sides;
                Vector3 next = center + (Y*Mathf.Cos(a) + across*Mathf.Sin(a))*r;
                Triangle(c, center, prev, next);
                prev = next;
            }
        }

        void Patch(int c, Vector3 p, float w, float d) => Rect(c, p, Z*(d*.5f), X*(w*.5f));
    }
}
