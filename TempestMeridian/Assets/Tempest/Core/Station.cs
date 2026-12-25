using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.UI;
using static Tempest.RainTrial;

namespace Tempest
{
    public sealed partial class Station : MonoBehaviour
    {
        public Camera Eye;
        public Light Sun;
        RainTrial trial;
        Career career;
        const string SaveKey="tempest.meridian.6";
        Observatory instruments;
        FieldKit fieldKit;
        ServiceBay service;
        void SaveProgress()
        {
            if(verification)return;
            PlayerPrefs.SetString(SaveKey,career.Save());PlayerPrefs.Save();
        }
        void ApplyQuality()
        {
            int auto=xr?(SystemInfo.deviceModel.ToLowerInvariant().Contains("quest 3")?1:0):2;
            int preset=career.Quality<0?auto:career.Quality;
            trial.Sky.Quality=preset;
            Sun.shadows=preset==0?LightShadows.None:preset==1?LightShadows.Hard:LightShadows.Soft;
            QualitySettings.shadowDistance=preset==0?0:preset==1?18:48;
            if(xr&&UnityEngine.XR.XRSettings.enabled)
                UnityEngine.XR.XRSettings.eyeTextureResolutionScale=preset==0?.86f:preset==1?1f:1.13f;
        }
        WeatherView weather;
        CityView city;
        Soundscape sounds;
        Transform rig;
        Hydraulics water;
        ClimateLab climate;
        Hangar hall;
        Outlet outlet;
        bool xr, aligned, paused, verification, pendingStartup;
        int spot, town, level;
        float pitch,yaw,transition,footsteps;
        int destination=-1;
        Image shutter;
        Vector3 feet;
        static Vector3 Stand(int s,int point=0)=>s==3?(point==2?new Vector3(3.3f,1.72f,5.86f):new Vector3(0,point==0?1.58f:1.68f,point==0?4:9.85f)):
            new Vector3(Centre[s],1.6f,s>=4?-3.17f:s==2?-3.18f:s==0?-3.41f:-3.48f);

        void Start()
        {
            verification=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-tempestCheck")>=0;
            rig=Eye.transform.parent;
            T Make<T>(string name,Vector3 position) where T:Component =>
                Art.Node(transform,name,position).gameObject.AddComponent<T>();
            sounds=Make<Soundscape>("Plant soundstage",Vector3.zero);sounds.Build();
            weather=Make<WeatherView>("Atmosphere",Vector3.zero);weather.Build(Sun,Eye);
            weather.Lightning+=()=>sounds.Strike(weather.StrikePosition);
            hall=Make<Hangar>("Hangar",Vector3.zero);hall.Build();
            water=Make<Hydraulics>("01 Waterworks",Origin(0));water.Build();
            climate=Make<ClimateLab>("02 Climate laboratory",Origin(1));climate.Build();
            outlet=Make<Outlet>("03 Discharge",Origin(2));outlet.Build();
            #if UNITY_ANDROID && !UNITY_EDITOR
            xr=true;
            #else
            xr=UnityEngine.XR.XRSettings.isDeviceActive;
            #endif
            if(xr)
            {
                Eye.transform.localRotation=Quaternion.identity;
                var pose=Eye.gameObject.AddComponent<TrackedPoseDriver>();
                pose.positionInput=Bind("<XRHMD>/centerEyePosition");
                pose.rotationInput=Bind("<XRHMD>/centerEyeRotation");
                pose.trackingStateInput=Bind("<XRHMD>/trackingState");
                pose.updateType=TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
            }
            else
            {
                Application.targetFrameRate=72;
                Eye.fieldOfView=Mathf.Clamp(2*Mathf.Atan(1.05f/Eye.aspect)*Mathf.Rad2Deg,68,99);
            }
            var canvas=new GameObject("Travel fade",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();
            canvas.renderMode=RenderMode.WorldSpace;
            canvas.transform.SetParent(Eye.transform,false);
            canvas.transform.localPosition=Vector3.forward*.042f;
            ((RectTransform)canvas.transform).sizeDelta=Vector2.one;
            canvas.sortingOrder=30;
            shutter=canvas.gameObject.AddComponent<Image>();shutter.color=Color.black;shutter.enabled=false;
            career=Career.Load(verification?"":PlayerPrefs.GetString(SaveKey,PlayerPrefs.GetString("tempest.horizon.5",PlayerPrefs.GetString("tempest.atlas.4",""))));
            fieldKit=new FieldKit(transform);instruments=new Observatory(transform);service=new ServiceBay(transform);
            sounds.Mute(career.Muted);
            Hands(); CreateGuide();
            if(verification || PlayerPrefs.GetInt(TrainingDone,0)==0&&career.Unlocked==0)Intro();
            else
            {
                if(career.ChoiceDue){Begin(true,career.Unlocked==24?5:9);Arrive(2);}
                else Story(career.NextStory);
                OpenPage(career.ChoiceDue?Decision:Home);
            }
        }
        static InputActionProperty Bind(string path)=>new InputActionProperty(new InputAction(type:InputActionType.Value,binding:path));
        void Story(int job)
        {
            training=0;Begin(false,job/4,job);
        }
        void Begin(bool free,int district,int job=-1,bool crisis=false)
        {
            if(trial!=null){FinishDispatch();SaveProgress();}
            DropAll();
            if(city==null || district!=level || trial!=null)
            {
                if(city){ city.gameObject.SetActive(false);Destroy(city.gameObject); }
                level=district;
                city=Art.Node(transform,Forecast.Cities[level],Vector3.zero).gameObject.AddComponent<CityView>();
                city.Build(level);
            }
            trial=new RainTrial(free,level,career,job<0?level*4:job);
            ResetDispatch();city.Restore(trial.Region);
            capturedRegion=-1;boardDue=0;holdPad=false;
            if(!free&&(job==17||job==36))city.Ignite();
            approach=-1;blink=false;closeUp=false;
            if(training>0){trial.Nozzle=Rest;trial.Connected=false;trial.Valve=trial.Lock=trial.Sim.Water=0;trial.Strokes=0;}
            ApplyQuality();
            trial.Save=SaveProgress;
            pendingStartup=!free&&!career.Started&&job<=0;
            padHand=null;page=0;reported=false;
            trial.Sound=sounds.Play;trial.Alert=Notify;
            if(crisis)trial.StartShift(System.Environment.TickCount);
            paused=false;town=0;messageUntil=0;
            transition=0;destination=-1;shutter.enabled=false;
            Arrive(Calibrating?2:crisis?5:free?1:trial.Next>=0?Zone[trial.Next]:0);
            Draw(0);
        }
        void Recenter()
        {
            var eye=Eye.transform;
            if(xr)
            {
                var hmd=InputSystem.GetDevice<XRHMD>();
                if(hmd==null || !hmd.isTracked.isPressed) { aligned=false;return; }
                eye.localPosition=hmd.centerEyePosition.ReadValue();
                eye.localRotation=hmd.centerEyeRotation.ReadValue();
                rig.rotation=Quaternion.Euler(0,ArrivalYaw-eye.localEulerAngles.y,0);
                rig.position=feet-rig.rotation*eye.localPosition;
            }
            else
            {
                pitch=spot==3?5:spot==2?7:spot==0?10:7;
                yaw=ArrivalYaw;eye.position=feet;
                eye.rotation=Quaternion.Euler(pitch,yaw,0);
            }
            aligned=true; FitGuide();
        }
        void Travel(int target)
        {
            if(transition>0)return;
            if(Calibrating) { if(target==2)Recenter(); return; }
            if(training==3 && target!=0)target=0;
            DropAll();padHand=null;paused=false;
            town=target==3 && spot==3?(town+1)%3:0;
            blink=false;approach=-1;
            destination=target;transition=.30f;
            sounds.Play("travel");
        }
        void Arrive(int to)
        {
            spot=to;feet=spot==3 && city ? city.Viewpoint(town) : Stand(spot,town);
            Location(to);Recenter();blink=false;messageUntil=0;refresh=0;
        }
        void Transit(float dt)
        {
            transition=Mathf.Max(0,transition-dt);
            if(transition<=.15f && destination>=0) { Arrive(destination); destination=-1; }
            shutter.enabled=transition>0;
            shutter.color=new Color(0,0,0,Mathf.Clamp01(1.25f-Mathf.Abs(transition-.15f)*8.35f));
        }
        static bool ClearAisle(float x,float z)
        {
            if(z< -4.37f && Mathf.Abs(x-Mathf.Round(x/7)*7)<1.76f)return false;
            if(z< -5.36f || z> -2.18f || Mathf.Abs(x)>9.45f)return false;
            if(Mathf.Abs(Mathf.Abs(x)-4)<.36f && (z< -4.18f || z> -1.84f))return false;
            return true;
        }
        void Walk(Vector2 direction,float dt)
        {
            if(Calibrating || spot==3 || paused || direction.sqrMagnitude<.015f)return;
            Vector3 step=Quaternion.Euler(0,Eye.transform.eulerAngles.y,0)*Vector3.ClampMagnitude(new Vector3(direction.x,0,direction.y),1)*dt*(xr?1.72f:3.2f);
            Vector3 last=feet;
            if(ClearAisle(feet.x+step.x,feet.z))feet.x+=step.x;
            if(ClearAisle(feet.x,feet.z+step.z))feet.z+=step.z;
            if(xr){rig.position+=feet-last;closeUp=feet.z> -2.64f||feet.z< -3.96f;}
            else Eye.transform.position=feet;
            UpdateBay();
            footsteps+=(feet-last).magnitude;
            if(footsteps>.85f){footsteps=0;sounds.Play("step");}
        }
        void UpdateBay()
        {
            if(spot==3 || Calibrating || destination>=0 || transition>0 || paused || hands[0].Held>=0 || hands[1].Held>=0)return;
            int room=feet.x< -4?0:feet.x>4?1:2;
            spot=Eye.transform.forward.z<-.16f?room==0?4:room==1?6:5:room;
        }
        void Update()
        {
            float dt=Mathf.Min(.15f,Time.unscaledDeltaTime);
            if(xr&&aligned&&InputSystem.GetDevice<XRHMD>()?.isTracked.isPressed==false)
            { Pause(true);aligned=false; }
            if(xr && !aligned)Recenter();
            SyncOrientation();
            if(transition>0)Transit(dt);
            else if(aligned){UpdateBay(); Poll(dt);}
            if(!paused && aligned)
            {
                bool wasWon=trial.Won;
                int next=trial.Next;
                trial.InTown=spot==3;
                trial.Tick(dt,Held(Pump),Held(Release));
                FollowDispatch();
                if(pendingStartup&&career.Started){pendingStartup=false;if(training==0)OpenPage(Home);}
                if(trial.Over&&!reported){reported=true;OpenPage(5);}
                if(next!=trial.Next || wasWon!=trial.Won)refresh=0;
            }
            Draw(dt);
        }
        void Draw(float dt)
        {
            var sim=trial.Sim;var a=sim.Scene;var v=trial.Value;var front=trial.Sky;
            if(paused)dt=0;
            hall.Evolution(career.Rank,front.Burst);
            hall.Systems(Eye.transform.position,!trial.Blackout,trial.Blackout,trial.Connected?Mathf.Max(trial.Stroke,sim.Water*.01f):0,spot);
            instruments.Draw(trial,dt,Eye.transform,hands[0].Active?hands[0].Grip:null,padHand!=null);
            service.Draw(trial,dt);
            int sector=hands[0].Sector>=0?hands[0].Sector:hands[1].Sector;
            instruments.Point(!paused&&spot==5?sector:-1,trial);
            fieldKit.Draw(trial,Hints?(hands[0].Held>=0?hands[0].Held:hands[1].Held):-1,dt,
                hands[0].Button==91||hands[1].Button==91,destination==3||spot==3);
            city.Restore(trial.Region);city.Life(dt,front);
            weather.Regional(front);
            hall.Tick(dt,trial.Connected?1:0,Mathf.Max(front.WildRain,a[0]));
            water.Tick(dt,trial.Nozzle,trial.Connected,trial.Valve,trial.Stroke,sim.Water/sim.Capacity);
            climate.Tick(dt,v[0],v[1],v[2],v[3]);
            outlet.Draw(trial);
            city.Climate(dt,front.Rain,sim.SurfaceSnow,sim.Dryness,sim.Wetness);
            city.Tick(dt,front.Wind,front.Flood);
            weather.Climate(Mathf.Max(sim.Clouds,Mathf.Max(front.WildRain*.85f,front.WildSnow*.8f)),Mathf.Clamp01(Mathf.Min((18-sim.Sunbow)*2,sim.Sunbow*.5f)),sim.SurfaceSnow,sim.Wetness);
            weather.Tick(dt,front.Rain,front.Wind,front.Snow,front.Sun,front.Thunder,front.Flood,front.Vortex);
            AtmosphereTick(dt);
            sounds.Factory(trial.Connected&&sim.Operational,sim.Applied);
            sounds.LocateVortex(weather.TornadoPosition);
            sounds.Tick(dt,city.TramPosition,Mathf.Max(front.Rain,front.WildRain),Mathf.Max(front.Wind,front.WildWind),Mathf.Max(front.Snow,front.WildSnow),front.Sun,front.Thunder,front.Flood,front.Vortex);
            GlobeTick(dt);Monitor();Guide();
        }
        void Pause(bool value)
        {
            OpenPage(value?0:-1);
        }
        void OnApplicationPause(bool value)
        {
            if(trial==null)return;
            if(value)SaveProgress();
            if(value && xr){destination=-1;transition=0;shutter.enabled=false;Pause(true);}
            if(!value && xr)aligned=false;
        }
        void OnDestroy()
        {
            if(!Application.isPlaying)return;
            if(career!=null)SaveProgress();ClearPhotos();CloseMonitor();CloseAtmosphere();
            guideParts?.Dispose();fieldKit?.Dispose();service?.Dispose();instruments?.Dispose();
            if(hands!=null)foreach(var h in hands)h.Glove?.Dispose();
            Panel.Dispose();Art.Release();
        }
    }
}
