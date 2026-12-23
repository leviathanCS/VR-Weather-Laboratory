using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WeatherLab.Station
{
    // Independent light-space depth maps for the room and the static city meshes.
    internal sealed class RoomSun : IDisposable
    {
        readonly List<MeshRenderer> casters=new();
        readonly Material depthPass;
        readonly CommandBuffer commands=new() {name="Station daylight"};
        readonly Material surface;
        readonly bool outdoor;
        RenderTexture map;
        readonly Matrix4x4[] poses;
        readonly Mesh[] meshes;
        Vector3 lastSun;
        float nextCheck;

        public RoomSun(Transform root,Material surface,Transform lake,Transform city,List<MeshRenderer> district=null)
        {
            this.surface=surface;
            outdoor=district!=null;
            depthPass=new Material(Resources.Load<Shader>("RoomDepth"));
            foreach(var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if(r.sharedMaterial!=surface)continue;
                if(outdoor)
                {
                    if(!district.Contains(r))continue;
                }
                else if(r.transform.IsChildOf(lake) || r.transform.IsChildOf(city) ||
                        r.gameObject.layer==LakeView.ReflectionLayer || r.bounds.center.z>5) continue;
                casters.Add(r);
            }
            poses=new Matrix4x4[casters.Count];
            meshes=new Mesh[casters.Count];
            for(int i=0;i<meshes.Length;i++) meshes[i]=casters[i].GetComponent<MeshFilter>().sharedMesh;
        }

        public void Update(Vector3 sun,int profile,bool force)
        {
            bool enabled=profile>=3 && sun.y>.015f && SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RHalf);
            surface.SetFloat("_SunMapped",enabled?1:0);
            if(!enabled) return;
            int size=outdoor?(profile>=4?2048:1536):(profile>=4?1536:1024);
            bool dirty=!map || map.width!=size;
            if(dirty)
            {
                FreeMap();
                map=new RenderTexture(size,size,0,RenderTextureFormat.RHalf,RenderTextureReadWrite.Linear)
                {name=outdoor?"City shadow depth":"Window shadow depth",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
                surface.SetTexture("_SunDepth",map);
                if(Application.isBatchMode || System.Array.IndexOf(Environment.GetCommandLineArgs(),"-qaRender")>=0)
                    Debug.Log($"{map.name} {size} • {casters.Count} casters");
            }
            if(!dirty && !force && Time.unscaledTime<nextCheck) return;
            nextCheck=Time.unscaledTime+(profile==3?.10f:.05f);
            dirty|=force || (sun-lastSun).sqrMagnitude>.000001f || !map.IsCreated();
            for(int i=0;i<casters.Count;i++)
            {
                var r=casters[i];
                var matrix=r && r.enabled && r.gameObject.activeInHierarchy?r.localToWorldMatrix:Matrix4x4.zero;
                dirty|=poses[i]!=matrix;
                poses[i]=matrix;
            }
            if(!dirty)return;
            lastSun=sun;
            Vector3 right=Vector3.Cross(Vector3.up,sun).normalized;
            Vector3 up=Vector3.Cross(sun,right);
            var projection=Matrix4x4.identity;
            projection.SetRow(0,new Vector4(right.x,right.y,right.z,0)/24);
            projection.SetRow(1,new Vector4(up.x,up.y,up.z,0)/24);
            projection.SetRow(2,new Vector4(-sun.x,-sun.y,-sun.z,0)/28);
            if(outdoor)
            {
                Vector3 center=new(-10,6,110);
                projection.SetRow(0,new Vector4(right.x,right.y,right.z,-Vector3.Dot(center,right))/285);
                projection.SetRow(1,new Vector4(up.x,up.y,up.z,-Vector3.Dot(center,up))/270);
                projection.SetRow(2,new Vector4(-sun.x,-sun.y,-sun.z,Vector3.Dot(center,sun))/540);
            }
            surface.SetMatrix("_LightSpace",projection);
            depthPass.SetMatrix("_LightSpace",projection);
            commands.Clear();
            commands.SetRenderTarget(map);
            commands.ClearRenderTarget(false,true,Color.white);
            for(int i=0;i<casters.Count;i++)
                if(poses[i]!=Matrix4x4.zero) commands.DrawMesh(meshes[i],poses[i],depthPass,0,0);
            Graphics.ExecuteCommandBuffer(commands);
        }
        void FreeMap()
        {
            if(!map) return;
            map.Release();
            UnityEngine.Object.Destroy(map);
        }
        public void Dispose()
        {
            FreeMap();
            commands.Release();
            UnityEngine.Object.Destroy(depthPass);
        }
    }
}
