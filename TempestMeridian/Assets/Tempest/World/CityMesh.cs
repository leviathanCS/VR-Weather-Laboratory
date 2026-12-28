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

        void PreparePalette()
        {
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

        Transform Finish(string title,bool movableVertices = false)
        {
            CaptureBank();
            var mesh = new Mesh { name = title };
            if (movableVertices) mesh.MarkDynamic();
            if (points.Count > 65534) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(points);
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
            int i = points.Count;
            Vector2 uv = Ink(c);
            points.Add(a); points.Add(b); points.Add(d);
            uvs.Add(uv); uvs.Add(uv); uvs.Add(uv);
            indices.Add(i); indices.Add(i+1); indices.Add(i+2);
        }

        void Quad(int c, Vector3 a, Vector3 b, Vector3 d, Vector3 e)
        {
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
            Rect(c, p+f, h, v); Rect(c, p-f, v, h);
            Rect(c, p+h, v, f); Rect(c, p-h, f, v);
            Rect(c, p+v, f, h); Rect(c, p-v, h, f);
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
