using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tempest
{
    // Station releases cached meshes and materials on teardown.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Art
    {
        static readonly Dictionary<string,Material> Materials = new Dictionary<string,Material>();
        static readonly Dictionary<Vector4,Mesh> Shapes = new Dictionary<Vector4,Mesh>();

        public static Color ColorOf(string hex)
        {
            if (!ColorUtility.TryParseHtmlString(hex.StartsWith("#") ? hex : "#"+hex,out var c))
                throw new System.ArgumentException(hex);
            return c;
        }
        public static Material Lit(string hex) => Get(hex,false);
        public static Material Glow(string hex) => Get(hex,true);
        static Material Get(string hex, bool unlit)
        {
            string key=(unlit?"Glow ":"Matte ")+hex;
            if (Materials.TryGetValue(key,out var mat) && mat) return mat;
            mat=new Material(Resources.Load<Material>(unlit?"Signal":"Enamel")) {name=key};
            mat.SetColor("_BaseColor",ColorOf(hex));
            Materials[key]=mat;
            return mat;
        }
        public static Transform Node(Transform parent,string name,Vector3 position, float pitch=0)
        {
            var t=new GameObject(name).transform;
            t.SetParent(parent,false); t.localPosition=position;
            t.localRotation=Quaternion.Euler(pitch,0,0);
            return t;
        }
        public static GameObject Box(Transform parent,string name,Vector3 localPos,Vector3 size,Material mat)
            => Case(parent,name,localPos,size,0,mat);

        // A rounded extruded rectangle in the local XY plane. Local -Z faces the player.
        public static GameObject Case(Transform parent,string name,Vector3 pos,Vector3 size,float radius,Material mat)
        {
            var t=Node(parent,name,pos);
            var key=new Vector4(size.x,size.y,size.z,radius);
            if(!Shapes.TryGetValue(key,out var mesh) || !mesh)
                Shapes[key]=mesh=Solid(size*.5f,radius);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=t.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=mat;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            return t.gameObject;
        }

        static Mesh Solid(Vector3 h,float r)
        {
            int steps = r>0 ? 6 : 0;
            r=Mathf.Min(r,h.x,h.y);
            int n=(steps+1)*4;
            var v=new Vector3[n*6];
            var idx=new List<int>(n*12);
            for (int i=0;i<n;i++)
            {
                int quadrant=i/(steps+1);
                float angle=(quadrant+(steps>0 ? (i%(steps+1))/(float)steps : 0))*Mathf.PI*.5f;
                Vector3 p=new Vector3((quadrant==1 || quadrant==2 ? -1:1)*(h.x-r)+r*Mathf.Cos(angle),
                    (quadrant>1 ? -1:1)*(h.y-r)+r*Mathf.Sin(angle),-h.z);
                v[i]=p; p.z=h.z; v[n+i]=p;
                if(i>=2) idx.AddRange(new[]{0,i,i-1,n,n+i-1,n+i});
            }
            for(int i=0;i<n;i++)
            {
                int j=(i+1)%n, k=n*2+i*4;
                v[k]=v[i];v[k+1]=v[j];v[k+2]=v[n+j];v[k+3]=v[n+i];
                idx.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
            }
            var mesh=new Mesh {name="Panel finish",vertices=v,triangles=idx.ToArray()};
            mesh.RecalculateNormals();
            return mesh;
        }

        public static void Release()
        {
            foreach(var m in Materials.Values) Object.Destroy(m);
            foreach(var m in Shapes.Values) Object.Destroy(m);
            Materials.Clear(); Shapes.Clear();
        }
    }
}
