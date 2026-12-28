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
        const string SaveKey="tempest.meridian.7";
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
            #if UNITY_ANDROID && !UNITY_EDITOR
            if(!xr)return;
            // URP writes its own scale back to the XR display every camera frame.
            // Set the active player asset too. The Editor asset is never mutated.
            float scale=preset==0?.86f:preset==1?1f:1.13f;
            if(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is
                UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset pipeline)
            {
                pipeline.renderScale=scale;
                pipeline.shadowDistance=preset==0?0:preset==1?18:19;
            }
            else if(UnityEngine.XR.XRSettings.enabled)UnityEngine.XR.XRSettings.eyeTextureResolutionScale=scale;
            renderPreset=-1;
            #endif
        }
        #if UNITY_ANDROID && !UNITY_EDITOR
        int renderPreset=-1;
        float retryDisplay;
        void SyncDisplay()
        {
            // Fixed centre, no gaze data. Leave all tablet text at full detail.
            int preset=paused?2:trial.Sky.Quality;
            if(!xr||renderPreset==preset||Time.unscaledTime<retryDisplay)return;
            var loader=UnityEngine.XR.Management.XRGeneralSettings.Instance?.Manager?.activeLoader;
            var display=loader?.GetLoadedSubsystem<UnityEngine.XR.XRDisplaySubsystem>();
            if(display==null||!display.running){retryDisplay=Time.unscaledTime+.5f;return;}
            if(SystemInfo.foveatedRenderingCaps!=0)
                display.foveatedRenderingLevel=preset==0?.5f:preset==1?.33f:0;
            renderPreset=preset;
        }
        #endif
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
            #if UNITY_ANDROID && !UNITY_EDITOR
            xr=true;
            #else
            xr=UnityEngine.XR.XRSettings.isDeviceActive;
            #endif
            Surfaces.Enabled=xr||verification;
            T Make<T>(string name,Vector3 position) where T:Component =>
                Art.Node(transform,name,position).gameObject.AddComponent<T>();
            sounds=Make<Soundscape>("Plant soundstage",Vector3.zero);sounds.Build();
            weather=Make<WeatherView>("Atmosphere",Vector3.zero);weather.Build(Sun,Eye);
            weather.Lightning+=()=>sounds.Strike(weather.StrikePosition);
            hall=Make<Hangar>("Hangar",Vector3.zero);hall.Build();
            water=Make<Hydraulics>("01 Waterworks",Origin(0));water.Build();
            climate=Make<ClimateLab>("02 Climate laboratory",Origin(1));climate.Build();
            outlet=Make<Outlet>("03 Discharge",Origin(2));outlet.Build();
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
            career=Career.Load(verification?"":PlayerPrefs.GetString(SaveKey,PlayerPrefs.GetString("tempest.meridian.6",PlayerPrefs.GetString("tempest.horizon.5",PlayerPrefs.GetString("tempest.atlas.4","")))));
            fieldKit=new FieldKit(transform);instruments=new Observatory(transform);service=new ServiceBay(transform);
            sounds.SetMusic(career.MusicLevel);sounds.Mute(career.Muted);
            Hands(); CreateGuide();
            if(!career.Started)
            {
                if(verification||PlayerPrefs.GetInt(TrainingDone,0)==0)Intro();
                else Begin(true,0);
            }
            else if(!career.RepairTrained)
            {
                Begin(true,0);
                StartRepairLesson(Cartridge,!career.RadarTrained);
            }
            else if(!career.RadarTrained)
            {
                Begin(true,0);
                StartRadarLesson();
            }
            else
            {
                Begin(true,StoryCity);
                waitingForMap=true;refresh=0;
            }
            if(xr&&!verification)StartControllerLessons(false);
        }
        static InputActionProperty Bind(string path)=>new InputActionProperty(new InputAction(type:InputActionType.Value,binding:path));
        void Launch(int job)
        {
            if(!Playable(job)||training!=0||trial.Practising)return;
            bool newCity=level!=job/Career.PerCity;
            Begin(false,job/Career.PerCity,job);
            if(newCity)OpenShutters();
            // Hide the tracking-origin change behind a short fade. Nothing
            // moves the player on mission completion.
            if(xr){transition=.15f;shutter.enabled=true;shutter.color=Color.black;}
        }
        void EnterIdle()
        {
            if(!trial.Over)return;
            DropAll();
            trial=new RainTrial(true,level,career,level*Career.PerCity)
                {Sound=sounds.Play,Alert=Notify,Save=SaveProgress};
            reported=false;boardDue=refresh=0;
            ApplyQuality();
        }
        void Begin(bool free,int district,int job=-1,bool playground=false)
        {
            if(trial!=null)SaveProgress();
            DropAll();
            if(city==null || district!=level)
            {
                Surfaces.ClearTown();
                if(city){ city.gameObject.SetActive(false);Destroy(city.gameObject); }
                level=district;
                city=Art.Node(transform,Forecast.Cities[level],Vector3.zero).gameObject.AddComponent<CityView>();
                city.Build(level);
            }
            trial=new RainTrial(free,level,career,job<0?level*Career.PerCity:job,playground);
            city.Restore(trial.Region);
            capturedRegion=-1;boardDue=0;holdPad=false;
            if(!free && job==20)city.Ignite();
            approach=-1;blink=false;closeUp=approachGlobe=wideRadar=false;
            if(training>0){trial.Nozzle=Rest;trial.Connected=false;trial.Valve=trial.Lock=trial.Sim.Water=0;trial.Strokes=0;}
            ApplyQuality();
            trial.Save=SaveProgress;
            pendingStartup=!career.Started||training>0;readyTime=0;
            waitingForMap=false;
            queuedReceipt=null;animatingTicket=false;
            padHand=null;page=0;reported=false;
            trial.Sound=sounds.Play;trial.Alert=Notify;
            paused=false;town=0;messageUntil=0;
            transition=0;destination=-1;shutter.enabled=false;
            Arrive(Calibrating?2:trial.Next>=0?Zone[trial.Next]:2);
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
                pitch=spot==3?5:spot==6?4:spot==0?10:7;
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
            DropAll(target==6&&spot==6&&(OnCounter||trial.AtRest(SalesSample)));padHand=null;paused=false;
            town=target==3 && spot==3?(town+1)%3:0;
            blink=approachGlobe=wideRadar=false;approach=-1;
            destination=target;transition=.30f;
            sounds.Play("travel");
        }
        void Arrive(int to)
        {
            spot=to;feet=spot==3 && city ? city.Viewpoint(town) : Stand(spot,town);
            if(!xr&&to==6)feet.z=-2.955f;
            if(xr&&to==3)feet.y=1.58f+city.StreetHeight(feet.z);
            Location(to);Recenter();blink=false;messageUntil=0;refresh=0;
            if(xr&&to==3&&Hints)Notify((career.LeftHand?"X":"A")+"   /   Zpět do věže");
        }
        void Transit(float dt)
        {
            transition=Mathf.Max(0,transition-dt);
            if(transition<=.15f&&carryingAcross!=null)LandBesideSocket();
            if(transition<=.15f && destination>=0) { Arrive(destination); destination=-1; }
            shutter.enabled=transition>0;
            shutter.color=new Color(0,0,0,Mathf.Clamp01(1.25f-Mathf.Abs(transition-.15f)*8.35f));
        }
        const float AisleStep=.04f;
        static bool ClearAisle(float x,float z)
        {
            if(z> -2.18f)
            {
                // Bypass the control desk on either side, then cross by the glass.
                if(Mathf.Abs(x)>2.92f || z>.72f)return false;
                if(z< -.18f && Mathf.Abs(x)<2.17f)return false;
                // Reduction wheels protrude from the left end of the sill.
                return x>=-1.6f || z<=.5f;
            }
            if(z< -4.37f && Mathf.Abs(x-Mathf.Round(x/7)*7)<1.76f)return false;
            if(z< -5.36f || Mathf.Abs(x)>9.45f)return false;
            if(Mathf.Abs(Mathf.Abs(x)-4)<.36f && z< -4.18f)return false;
            return true;
        }
        void Walk(Vector2 direction,float dt)
        {
            if(Calibrating || paused || transition>0 || dt<=0 || direction.sqrMagnitude<.015f ||
                shopHand!=null&&(!xr||!shopHand.Near)||turning!=null)return;
            // At the cabinet the shelves and the last socket are nearly
            // 1.5 m apart. Allow a small sidestep while carrying a loose part.
            bool carrying=hands[0].Held>=0||hands[1].Held>=0||shopHand!=null;
            if(carrying)
            {
                if(!xr||!career.Smooth)return;
                foreach(var hand in hands)
                    if(hand.Held>=0&&(!hand.Near||!Portable(hand.Held)&&hand.Held!=Hose))return;
                direction*=.43f;
            }
            if(spot==3){WalkCity(direction,dt);return;}
            Vector3 step=Quaternion.Euler(0,Eye.transform.eulerAngles.y,0)*Vector3.ClampMagnitude(new Vector3(direction.x,0,direction.y),1)*dt*(xr?1.72f:3.2f);
            // Start the sweep at the tracked player after a physical sidestep.
            // Only apply stick movement to the tracking origin, never the offset.
            if(xr)
            {
                Vector3 head=Eye.transform.position;
                if(ClearAisle(head.x,head.z)){feet.x=head.x;feet.z=head.z;}
            }
            Vector3 last=feet;
            // A long frame at a door must follow the same path as many short ones.
            int slices=Mathf.Max(1,Mathf.CeilToInt(step.magnitude/AisleStep));
            step/=slices;
            bool FreeFloor(float x,float z)=> (!carrying||Mathf.Abs(x-Origin(spot).x)<1.92f&&
                Mathf.Abs(z-Origin(spot).z)<1.78f) && ClearAisle(x,z) &&
                (!instruments.CloseRadar || Mathf.Abs(x)>.69f || z>=-4.12f);
            for(int i=0;i<slices;i++)
            {
                if(FreeFloor(feet.x+step.x,feet.z))feet.x+=step.x;
                if(FreeFloor(feet.x,feet.z+step.z))feet.z+=step.z;
            }
            if(xr){rig.position+=feet-last;closeUp=feet.z> -2.64f||feet.z< -3.96f;}
            else Eye.transform.position=feet;
            UpdateBay();
            footsteps+=(feet-last).magnitude;
            if(footsteps>.85f){footsteps=0;sounds.Play("step");}
        }
        void UpdateBay()
        {
            if(spot==3 || Calibrating || destination>=0 || transition>0 || paused || shopHand!=null || hands[0].Held>=0 || hands[1].Held>=0)return;
            int room=feet.x< -4?0:feet.x>4?1:2;
            // Keep the current row through small head movements along the corridor.
            bool rear=Eye.transform.forward.z<(Back(spot)?.08f:-.16f);
            int newBay=rear?room==0?4:room==1?6:5:room;
            if(spot!=newBay){spot=newBay;messageUntil=0;refresh=boardDue=0;}
            if(room!=2||!rear&&feet.z>-3.52f&&Eye.transform.forward.z>.5f)
            {
                radarOverview=false;
                if(instruments.CloseRadar)instruments.SetRadarReach(false);
            }
            else if(xr&&spot==5&&!radarOverview&&!instruments.CloseRadar&&Mathf.Abs(feet.x)<1.32f&&feet.z>=-4.12f)
                instruments.SetRadarReach(true,feet.y-1.6f);
        }
        void Update()
        {
            RestorePreview();
            float dt=Mathf.Min(.15f,Time.unscaledDeltaTime);
            if(xr&&aligned&&InputSystem.GetDevice<XRHMD>()?.isTracked.isPressed==false)
            { if(!ControllerLessonActive)Pause(true);aligned=false; }
            if(xr && !aligned)Recenter();
            CheckReceipt();
            if(transition>0)Transit(dt);
            else if(aligned){UpdateBay(); Poll(dt);}
            if(!paused && aligned)
            {
                bool wasWon=trial.Won;
                int next=trial.Next;
                trial.InTown=spot==3;
                trial.Tick(dt,Held(Pump),Held(Release));
                UpdateRepairLesson(dt);
                if(trial.Over&&!reported)
                {
                    reported=true;DropAll();boardDue=refresh=0;
                    Notify(ResultLine());QueueReceipt();
                    messageUntil=Time.unscaledTime+6;
                }
                if(next!=trial.Next || wasWon!=trial.Won)refresh=0;
            }
            #if UNITY_ANDROID && !UNITY_EDITOR
            SyncDisplay();
            #endif
            Draw(dt);
        }
        void Draw(float dt)
        {
            var sim=trial.Sim;var a=sim.Scene;var v=trial.Value;var front=trial.Sky;
            if(paused)dt=0;
            bool restingStock=trial.AtRest(SalesSample);
            workBench?.Advance(trial,dt);
            // Returning an out-of-bounds sample to its display must never
            // promote it to a pending purchase on the checkout stand.
            if(restingStock&&!trial.AtRest(SalesSample)&&shopHand==null)ResetShop();
            ReleaseFeedback(dt);
            hall.Evolution(career.Rank,front.Burst);
            hall.Systems(Eye.transform.position,!trial.Blackout,trial.Blackout,trial.Connected?Mathf.Max(trial.Stroke,sim.Water*.01f):0);
            instruments.MapPrompt=waitingForMap&&trial.Free&&trial.Next<0;
            instruments.Point(!paused&&spot==5?HoverSite:-1,trial);
            instruments.SafetyStroke=StrokeFor(Safety);
            instruments.Draw(trial,dt,Eye.transform,TorchGrip(),lampHand==hands[1]);
            service.Draw(trial,dt);
            DrawShop(dt);
            fieldKit.Draw(trial,Hints?(hands[0].Held>=0?hands[0].Held:hands[1].Held):-1);
            city.Restore(trial.Region);city.Outcomes(trial,dt);city.Life(dt,front);
            weather.Regional(front);
            hall.Tick(dt,trial.Connected?1:0,Mathf.Max(front.WildRain,a[0]));
            water.Tick(dt,trial.Nozzle,trial.Connected,trial.Valve,trial.Stroke,sim.Water/sim.Capacity);
            climate.Tick(dt,v[0],v[1],v[2],v[3],spot==1?trial.Sensor(1):-1,Held(Moisture));
            outlet.Draw(trial,dt);
            city.Climate(dt,front.Rain,sim.SurfaceSnow,sim.Dryness,sim.Wetness);
            city.Tick(dt,front.Wind,front.Flood);
            weather.Climate(Mathf.Max(sim.Clouds,Mathf.Max(front.WildRain*.85f,front.WildSnow*.8f)),Mathf.Clamp01(Mathf.Min((18-sim.Sunbow)*2,sim.Sunbow*.5f)),sim.SurfaceSnow,sim.Wetness);
            weather.Tick(dt,front.Rain,front.Wind,front.Snow,front.Sun,front.Thunder,front.Flood,front.Vortex);
            AtmosphereTick(dt);
            sounds.FollowRelease(sim.Applied&&!trial.Down,paused||!aligned);
            sounds.Factory(trial.Connected&&sim.Operational,sim.Applied);
            sounds.LocateVortex(weather.TornadoPosition);
            sounds.Tick(dt,city.TramPosition,Mathf.Max(front.Rain,front.WildRain),Mathf.Max(front.Wind,front.WildWind),Mathf.Max(front.Snow,front.WildSnow),front.Sun,front.Thunder,front.Flood,front.Vortex);
            GlobeTick(dt);Guide();Monitor();
        }
        void Pause(bool value)
        {
            OpenPage(value?0:-1);
        }
        void OnApplicationPause(bool value)
        {
            if(trial==null)return;
            if(value)SaveProgress();
            if(value && xr){destination=-1;transition=0;shutter.enabled=false;if(!ControllerLessonActive)Pause(true);}
            if(!value && xr)
            {
                aligned=false;
                #if UNITY_ANDROID && !UNITY_EDITOR
                renderPreset=-1;retryDisplay=0;
                #endif
            }
        }
        void OnDestroy()
        {
            if(!Application.isPlaying)return;
            if(career!=null)SaveProgress();CloseMonitor();CloseAtmosphere();
            workBench?.Dispose();
            guideParts?.Dispose();fieldKit?.Dispose();service?.Dispose();instruments?.Dispose();
            if(hands!=null)foreach(var h in hands)h.Glove?.Dispose();
            Panel.Dispose();Art.Release();
        }
    }
}
