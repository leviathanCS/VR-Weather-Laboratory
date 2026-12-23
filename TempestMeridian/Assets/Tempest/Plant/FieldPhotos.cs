using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Tempest
{
    public sealed partial class Station
    {
        // Only these two scene subtrees are visible to the district relay. Neither
        // the eye camera, its canvases, the controller models nor the tablet are used.
        const int DistrictLayer=27;
        const int PhotoCount=36, PhotoWidth=256, PhotoHeight=144;
        const int PhotoBytes=PhotoWidth*PhotoHeight*4;
        CityView feedCity;
        bool weatherInFeed;

        static void IncludeInFeed(Transform node)
        {
            node.gameObject.layer=DistrictLayer;
            for(int i=0;i<node.childCount;i++)IncludeInFeed(node.GetChild(i));
        }

        void PrepareDistrictFeed()
        {
            if(!weatherInFeed&&weather)
            {
                IncludeInFeed(weather.transform);
                weatherInFeed=true;
            }
            if(city&&feedCity!=city)
            {
                IncludeInFeed(city.transform);
                feedCity=city;
            }
        }

        sealed class FieldPhoto
        {
            public readonly int serial,district;
            public Texture2D image;
            public FieldPhoto(int id,int region){serial=id;district=region;}
        }
        readonly FieldPhoto[] photos=new FieldPhoto[PhotoCount];
        Task photoFiles=Task.CompletedTask;

        FieldPhoto ReservePhoto(int serial,int district)
        {
            int slot=serial%PhotoCount;
            var old=photos[slot];
            if(old!=null&&old.serial>=serial)return null;
            if(old?.image)Destroy(old.image);
            return photos[slot]=new FieldPhoto(serial,district);
        }

        bool PhotoReady(int serial)
        {
            if(serial<=0)return false;
            var item=photos[serial%PhotoCount];
            return item!=null&&item.serial==serial&&item.image;
        }

        Texture EventPhoto(int serial,int district)
        {
            if(serial>0)
            {
                var item=photos[serial%PhotoCount];
                if(item==null||item.serial<serial)
                {
                    item=ReservePhoto(serial,district);
                    if(!verification)ReadPhoto(item);
                }
                if(item.serial==serial&&item.district==district&&item.image)return item.image;
            }
            // Until the event itself is available, prefer an image of the right
            // district. The operator's desk is neutral for unvisited districts.
            if(district>=0&&district<regions.Length&&regions[district])return regions[district];
            for(int i=1;i<CameraRegion.Length;i++)if(CameraRegion[i]==district)return LogPhoto(i);
            return LogPhoto(0);
        }

        void RequestPhoto(int serial)
        {
            if(serial<=0||!relay||!city)return;
            var item=ReservePhoto(serial,level);
            if(item==null)return;
            PrepareDistrictFeed();
            var target=RenderTexture.GetTemporary(PhotoWidth,PhotoHeight,24,RenderTextureFormat.ARGB32,
                RenderTextureReadWrite.sRGB);
            var previous=RenderTexture.active;
            var position=relay.transform.position;
            var rotation=relay.transform.rotation;
            var destination=relay.targetTexture;
            bool pending=false;
            try
            {
                // Render just this intervention before a stop, travel or fresh trial
                // can replace the weather geometry. Keep the normal monitor cadence.
                Vector2 site=trial.Sandbox?trial.Sky.Center:Front.Sites[trial.GoalSite];
                float height=site.y<5?3.5f:4.7f;
                float offset=site.x<0?2.45f:-2.45f;
                relay.transform.position=new Vector3(site.x*.5f+offset,height,Mathf.Max(.45f,site.y-6.2f));
                relay.transform.LookAt(new Vector3(site.x,trial.Sky.Vortex>.15f?2.2f:1.55f,site.y+.85f));
                var shot=new UniversalRenderPipeline.SingleCameraRequest{destination=target};
                if(RenderPipeline.SupportsRenderRequest(relay,shot))RenderPipeline.SubmitRenderRequest(relay,shot);
                else if(regions[level]&&regions[level].IsCreated())Graphics.Blit(regions[level],target);
                else return;
                if(SystemInfo.supportsAsyncGPUReadback)
                {
                    AsyncGPUReadback.Request(target,0,TextureFormat.RGBA32,request=>
                    {
                        try
                        {
                            if(!this||photos[serial%PhotoCount]!=item)return;
                            byte[] rgba=request.hasError?ReadSurface(target):request.GetData<byte>().ToArray();
                            PublishPhoto(item,rgba,true);
                        }
                        finally { RenderTexture.ReleaseTemporary(target); }
                    });
                    pending=true;
                }
                else PublishPhoto(item,ReadSurface(target),true);
            }
            finally
            {
                relay.transform.SetPositionAndRotation(position,rotation);
                relay.targetTexture=destination;
                RenderTexture.active=previous;
                if(!pending)RenderTexture.ReleaseTemporary(target);
            }
        }

        static byte[] ReadSurface(RenderTexture target)
        {
            if(!target||!target.IsCreated())return null;
            var previous=RenderTexture.active;
            var copy=new Texture2D(PhotoWidth,PhotoHeight,TextureFormat.RGBA32,false);
            try
            {
                RenderTexture.active=target;
                if(RenderTexture.active!=target)return null;
                copy.ReadPixels(new Rect(0,0,PhotoWidth,PhotoHeight),0,0,false);
                return copy.GetRawTextureData();
            }
            finally { RenderTexture.active=previous;Destroy(copy); }
        }

        void PublishPhoto(FieldPhoto item,byte[] pixels,bool save)
        {
            if(!this||photos[item.serial%PhotoCount]!=item||pixels==null||pixels.Length!=PhotoBytes)return;
            // Transparent rain and snow must composite over the town, not the journal.
            if(save)for(int i=3;i<pixels.Length;i+=4)pixels[i]=255;
            var image=new Texture2D(PhotoWidth,PhotoHeight,TextureFormat.RGBA32,false)
                {name="Dispatch "+item.serial,wrapMode=TextureWrapMode.Clamp};
            image.LoadRawTextureData(pixels);
            image.Apply(false,!verification);
            item.image=image;
            refresh=0;
            if(!save||verification)return;
            string path=PhotoPath(item.serial);
            photoFiles=photoFiles.ContinueWith(_=>WritePixels(path,item,pixels),TaskScheduler.Default);
        }

        // A fixed-size ring of raw sRGB thumbnails uses just over 5 MiB. Check the
        // district and serial before reuse. No JPEG encoding or file IO on the XR thread.
        static string PhotoPath(int serial)=>Path.Combine(Application.persistentDataPath,
            "FieldPhotos","slot-"+(serial%PhotoCount).ToString("00")+".rgba");

        static void WritePixels(string path,FieldPhoto item,byte[] pixels)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                using var output=new BinaryWriter(File.Create(path));
                output.Write(item.serial);output.Write(item.district);output.Write(pixels);
            }
            catch(IOException) { }
            catch(System.UnauthorizedAccessException) { }
        }

        static byte[] ReadPixels(string path,FieldPhoto item)
        {
            try
            {
                if(!File.Exists(path))return null;
                using var input=new BinaryReader(File.OpenRead(path));
                if(input.BaseStream.Length!=PhotoBytes+8||input.ReadInt32()!=item.serial||
                   input.ReadInt32()!=item.district)return null;
                return input.ReadBytes(PhotoBytes);
            }
            catch(IOException) { return null; }
            catch(System.UnauthorizedAccessException) { return null; }
        }

        async void ReadPhoto(FieldPhoto item)
        {
            string path=PhotoPath(item.serial);
            var load=photoFiles.ContinueWith(_=>ReadPixels(path,item),TaskScheduler.Default);
            photoFiles=load;
            var pixels=await load;
            PublishPhoto(item,pixels,false);
        }

        void ClearPhotos()
        {
            for(int i=0;i<photos.Length;i++)
            {
                if(photos[i]?.image)Destroy(photos[i].image);
                photos[i]=null;
            }
        }
    }
}
