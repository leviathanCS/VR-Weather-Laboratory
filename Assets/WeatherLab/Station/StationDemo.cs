using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static WeatherLab.Station.Geometry;

namespace WeatherLab.Station
{
    // Station.unity runs the same environment on desktop and OpenXR.
    public sealed class StationDemo : MonoBehaviour
    {
        readonly StationWeather weather = new();
        InstrumentPanel panel;
        DesktopVisitor visitor;
        Camera view;
        Material material;
        Material lakeMaterial,cityMaterial;
        Camera mirror;
        RenderTexture reflection;
        float nextReflection;
        int detail=3;
        public int Profile=>detail;
        internal StationMetrics Metrics { get; private set; }
        public bool City { get; private set; }=true;
        public bool Pumping;
        public bool Testing { get; private set; }
        internal bool SyntheticXR { get; private set; }
        public StationWeather Model=>weather;
        StationRoom architecture;
        GameObject city,lake;
        Plzen square;
        Material lettering;
        public void SetCity(bool value)
        {
            City=value;
            city.SetActive(City);
            lake.SetActive(!City);
            nextReflection=0;
        }
        public void Signal(bool opened)=>sound?.Signal(opened);
        public void ResetEvents(){Pumping=false;sound.Reset();}
        UniversalRenderPipelineAsset pipeline;
        float oldScale;
        Texture2D noise;
        GameObject bolt;
        bool capturing;
        float elapsed, simulationTime, nextDisplay;
        internal WeatherMast Mast {get; private set;}
        Material glass;
        RoomSun daylight,cityLight;
        StationSound sound;

        void Awake()
        {
            SyntheticXR=Array.IndexOf(Environment.GetCommandLineArgs(),"-qaXrInputs")>=0;
            Testing=SyntheticXR || Array.IndexOf(Environment.GetCommandLineArgs(),"-qaRun03")>=0;
            Metrics=new StationMetrics();
            capturing=Array.IndexOf(Environment.GetCommandLineArgs(),"-stationCapture")>=0;
            if(capturing) Application.runInBackground=true;
            material=new Material(Resources.Load<Shader>("Observatory"));
            material.SetTexture("_ARM",Resources.Load<Texture2D>("Metal_ARM"));
            material.SetTexture("_NormalGL",Resources.Load<Texture2D>("Metal_nor_gl"));
            material.SetTexture("_Parquet",Resources.Load<Texture2D>("herringbone_parquet_Diffuse"));
            material.SetTexture("_ParquetARM",Resources.Load<Texture2D>("herringbone_parquet_arm"));
            material.SetTexture("_ParquetNormal",Resources.Load<Texture2D>("herringbone_parquet_nor_gl"));
            material.SetTexture("_Veneer",Resources.Load<Texture2D>("oak_veneer_01_Diffuse"));
            lettering=new Material(Resources.Load<Shader>("WorldLabel"));
            var random=new System.Random(77);
            noise=new Texture2D(256,256,TextureFormat.RGBA32,false,true);
            var pixels=new Color32[256*256];
            for(int i=0;i<pixels.Length;i++)
            {
                byte n=(byte)random.Next(256);
                pixels[i]=new Color32(n,n,n,255);
            }
            noise.SetPixels32(pixels);
            noise.Apply(false,true);
            material.SetTexture("_Noise",noise);
            var shell=Group(transform,"Laboratoř",Vector3.zero).transform;
            shell.localScale=V(1.68f,1,1.56f);
            architecture=new StationRoom(shell,material,lettering);
            architecture.Build();
            var desk=Group(transform,"Příprava vzorků",V(0,0,-1.32f)).transform;
            desk.localScale=V(1.2f,1,1);
            var room=new StationRoom(desk,material,lettering);
            room.BuildDesk();
            lakeMaterial=new Material(material);
            lake=Group(transform,"Jezero",Vector3.zero);
            LakeView.Build(lake.transform,material,lakeMaterial,207);
            city=Group(transform,"Plzeň",Vector3.zero);
            cityMaterial=new Material(material){enableInstancing=true};
            cityMaterial.EnableKeyword("WL_CITY");
            void CityMap(string slot,string name)=>cityMaterial.SetTexture(slot,Resources.Load<Texture2D>(name));
            CityMap("_Setts","cobblestone_square_Diffuse");
            CityMap("_SettNormals","cobblestone_square_nor_gl");
            CityMap("_Masonry","sandstone_blocks_05_Diffuse");
            CityMap("_MasonryNormals","sandstone_blocks_05_nor_gl");
            CityMap("_Stucco","white_plaster_02_Diffuse");
            CityMap("_Clay","clay_roof_tiles_02_Diffuse");
            CityMap("_Slate","grey_roof_tiles_02_Diffuse");
            square=new Plzen(city.transform,cityMaterial);
            SetCity(true);
            panel=new InstrumentPanel(desk,room,material,weather);
            bolt=CreateBolt();
            view=Group(transform,"Pohled",Vector3.zero).AddComponent<Camera>();
            view.tag="MainCamera";
            view.nearClipPlane=.035f;
            view.farClipPlane=1700;
            view.clearFlags=CameraClearFlags.SolidColor;
            view.gameObject.AddComponent<AudioListener>();
            // A fixed wide field covers every view through the north windows.
            mirror=Group(transform,"Odraz krajiny",Vector3.zero).AddComponent<Camera>();
            mirror.enabled=false;
            mirror.cullingMask=1<<LakeView.ReflectionLayer;
            mirror.fieldOfView=90;
            mirror.aspect=2;
            mirror.farClipPlane=view.farClipPlane;
            mirror.clearFlags=CameraClearFlags.SolidColor;
            pipeline=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if(pipeline) oldScale=pipeline.renderScale;

            visitor=gameObject.AddComponent<DesktopVisitor>();
            visitor.Initialize(view,material,panel,weather,capturing,room.SupplyDrawer);
            Mast=Group(transform,"Střešní čidla",V(-5.09f,0,7.6f)).AddComponent<WeatherMast>();
            Mast.Install(weather,visitor,material);
            glass=new Material(Resources.Load<Shader>("WindowFilm"));
            glass.SetTexture("_Noise",noise);
            var pane=new Geometry();
            pane.Face(V(-7.86f,0,5.49f),V(-7.86f,4.22f,5.49f),V(7.86f,4.22f,5.49f),V(7.86f,0,5.49f),0xffffff);
            pane.Finish(transform,glass,"Panoramatické sklo");
            sound=new StationSound(transform,view.transform);
            weather.Lightning+=sound.Thunder;
            Physics.SyncTransforms();
            if(!Application.isMobilePlatform && !visitor.VR)
            {
                daylight=new RoomSun(transform,material,lake.transform,city.transform);
                cityLight=new RoomSun(city.transform,cityMaterial,null,city.transform,square.Casters);
            }
            ApplyWeather();
            if(capturing) StartCoroutine(CaptureTour());
        }

        GameObject CreateBolt()
        {
            var g=new Geometry();
            var rng=new System.Random(5);
            Vector3 p=V(-25,2,91);
            for(int k=0;k<32;k++)
            {
                Vector3 q=p+V((float)rng.NextDouble()*4-1.6f,1.56f,.2f);
                g.Rod(p,q,.165f,0xf2faff,Emissive,5);
                if(k%6==4)
                {
                    Vector3 branch=q+V(-4,-2,0);
                    g.Rod(q,branch,.07f,0xdafbff,Emissive,4);
                    g.Rod(branch,branch+V(-.7f,-3,0),.049f,0xdafbff,Emissive,4);
                }
                p=q;
            }
            var result=g.Finish(transform,material,"Blesk").gameObject;
            result.layer=LakeView.ReflectionLayer;
            return result;
        }

        public void ConfigureGraphics(int level)
        {
            detail=Mathf.Clamp(level,0,5);
            if(pipeline && !Application.isEditor) pipeline.renderScale=StationMetrics.Scales[detail];
            if(reflection) { reflection.Release(); Destroy(reflection); }
            int width=StationMetrics.Mirrors[detail];
            Shader.SetGlobalFloat("_Fidelity",detail);
            if(width==0){reflection=null;lakeMaterial.SetTexture("_LakeMirror",Texture2D.blackTexture);return;}
            reflection=new RenderTexture(width,width/2,24,RenderTextureFormat.ARGB32);
            lakeMaterial.SetTexture("_LakeMirror",reflection);
            nextReflection=0;
        }

        void LateUpdate()
        {
            if(City || !reflection || capturing || Time.frameCount<2 || elapsed<nextReflection) return;
            nextReflection=elapsed+StationMetrics.Periods[detail];
            ReflectLake();
        }

        void ReflectLake()
        {
            var eye=view.transform.position;
            eye.y=2*LakeView.Water-eye.y;
            mirror.transform.position=eye;
            RenderPipeline.SubmitRenderRequest(mirror,new UniversalRenderPipeline.SingleCameraRequest { destination=reflection });
        }

        void Update()
        {
            if(capturing) return;
            float dt=Mathf.Min(Time.deltaTime,.08f);
            elapsed+=dt;
            Metrics.Tick(transform);
            if(!visitor.InMenu)
            {
                weather.Step(dt);
                if(!weather.Frozen) simulationTime+=dt*weather.Speed;
                if(!weather.Frozen && Pumping) Pumping=weather.Pump(dt*weather.Speed);
                architecture.Animate(view.transform.position,weather);
            }
            ApplyWeather();
            sound.Mix(weather,visitor.Clicked);
            if(elapsed>=nextDisplay)
            {
                nextDisplay=elapsed+.1f;
                panel.Refresh();
            }
        }

        void ApplyWeather()
        {
            if(City)square.Update(weather,simulationTime,detail);
            float angle=(weather.Hour-6)*Mathf.PI/12;
            var sun=V(-.39f*Mathf.Cos(angle),.8f*weather.SolarHeight+.105f,.9f).normalized;
            Shader.SetGlobalVector("_Climate",new Vector4(weather.Daylight,weather.Sunset,weather.Extinction,weather.Rain));
            Shader.SetGlobalVector("_Solar",new Vector4(sun.x,sun.y,sun.z,weather.Flash));
            daylight?.Update(sun,detail,capturing);
            if(City)cityLight?.Update(sun,detail,capturing);
            Shader.SetGlobalVector("_Breeze",new Vector4(weather.Wind,weather.Wetness,weather.Hour,simulationTime));
            Shader.SetGlobalVector("_WeatherExtra",new Vector4(weather.Clouds,weather.Snow,weather.Snowpack,Mathf.Sin(weather.Bearing*Mathf.Deg2Rad)));
            Shader.SetGlobalVector("_Station",new Vector4(visitor.TabletOpen?1:0,weather.Storm?1:0,weather.Water,weather.UseTank?1:0));
            bolt.SetActive(weather.Flash>.42f);
        }

        IEnumerator CaptureTour()
        {
            yield return null;
            ConfigureGraphics(4);
            Canvas.ForceUpdateCanvases();
            yield return Capture("Namesti",V(0,1.67f,5.28f),-4,-10,66);
            yield return Capture("Doprava",V(0,1.67f,5.28f),52,2,63);
            yield return Capture("OdOkna",V(1.3f,1.68f,4.94f),6,191,70);
            weather.SetRain(.48f);
            yield return Capture("DestNaNamesti",V(0,1.67f,5.28f),29,-9,45);
            weather.Reset();
            yield return Capture("Interier",V(4.5f,1.62f,-5.7f),5,-29,66);
            yield return Capture("Plzen",V(-3.3f,1.66f,-3.64f),4,28,64);
            yield return Capture("Katedrala",V(0,1.67f,5.28f),-1,-9,36);
            yield return Capture("Nadhled",V(75,182,-9),50,-31,47);
            yield return Capture("Vzorky",V(-3.48f,1.54f,-1.69f),13,38,57);
            SetCity(false);
            yield return Capture("Stanice",V(0,1.75f,-3.96f),4,0,62);
            yield return Capture("Laborator",V(-3.48f,1.76f,-3.85f),5,24,64);
            yield return Capture("Pult",V(0,2.1f,-2.32f),21,0,64);
            yield return Capture("Jezero",V(0,1.72f,2.85f),1,4,43);
            weather.TargetHour=17.6f;
            yield return Capture("Vecer",V(-3.65f,1.78f,-2.97f),5,31,64);
            weather.TargetHour=14;
            weather.TargetFog=.49f;
            weather.SetRain(.82f);
            yield return Capture("Dest",V(0,1.72f,2.85f),1,4,43);
            weather.TargetFog=0;
            weather.ToggleStorm();
            yield return Capture("Bourka",V(0,1.72f,2.4f),1,0,57,true);
            weather.Clear();
            weather.TargetHour=22;
            yield return Capture("Noc",V(3.69f,1.69f,-3.21f),4,-30,62);
            yield return Capture("Hvezdy",V(0,1.72f,2.85f),1,4,43);
            Debug.Log("Station capture complete");
            Application.Quit();
        }

        IEnumerator Capture(string name,Vector3 position,float pitch,float yaw,float fov,bool lightning=false)
        {
            for(int k=0;k<300;k++)
            {
                weather.Step(.02f);
                elapsed+=.02f;simulationTime+=.02f;
                if(lightning && weather.Flash>.99f) break;
            }
            view.transform.SetPositionAndRotation(position,Q(pitch,yaw,0));
            view.fieldOfView=fov;
            ApplyWeather();
            panel.Refresh();
            visitor.RefreshPhoto();
            yield return null;
            if(reflection)ReflectLake();
            var previous=RenderTexture.active;
            var target=RenderTexture.GetTemporary(3200,1800,24,RenderTextureFormat.ARGB32);
            var output=RenderTexture.GetTemporary(1600,900,0,RenderTextureFormat.ARGB32);
            var request=new UniversalRenderPipeline.SingleCameraRequest { destination=target };
            RenderPipeline.SubmitRenderRequest(view,request);
            Graphics.Blit(target,output);
            RenderTexture.active=output;
            var tex=new Texture2D(output.width,output.height,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,output.width,output.height),0,0,false);
            tex.Apply();
            RenderTexture.active=previous;
            RenderTexture.ReleaseTemporary(target);
            RenderTexture.ReleaseTemporary(output);
            var path=Path.Combine(Application.dataPath,"..","..","Preview");
            Directory.CreateDirectory(path);
            File.WriteAllBytes(Path.Combine(path,name+".png"),tex.EncodeToPNG());
            Destroy(tex);
            Debug.Log($"Captured {name}, visibility {weather.Visibility:0}, time {weather.Hour:0.00}, flash {weather.Flash}");
        }

        void OnDestroy()
        {
            daylight?.Dispose();
            cityLight?.Dispose();
            Destroy(cityMaterial);
            if(pipeline && !Application.isEditor) pipeline.renderScale=oldScale;
            Metrics?.Dispose();
            sound?.Dispose();
            if(reflection) reflection.Release();
            Destroy(reflection);
            Destroy(lakeMaterial);
            Destroy(lettering);
            Destroy(material);
            Destroy(glass);
            Destroy(noise);
        }
    }
}
