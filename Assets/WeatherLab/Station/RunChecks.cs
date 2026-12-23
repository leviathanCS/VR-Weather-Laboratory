#if UNITY_STANDALONE_WIN
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace WeatherLab.Station
{
    // Opt-in black-box run of the Windows player. Inputs go through the normal ray/keyboard paths.
    internal sealed class RunChecks : MonoBehaviour
    {
        StationDemo demo;
        DesktopVisitor visitor;
        Camera eye;
        RenderTexture qaFrame;
        UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest request;
        // A minimized Windows player may have no drawable back buffer.
        // In this opt-in mode render exactly once into the QA target each frame.
        void LateUpdate()
        {
            if(!qaFrame)return;
            Canvas.ForceUpdateCanvases();
            UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(eye,request);
        }
        void OnDestroy()
        {
            if(qaFrame) { qaFrame.Release(); Destroy(qaFrame); }
        }
        internal static Keyboard TestKeyboard;
        internal static Mouse TestMouse;
        Keyboard keyboard=>TestKeyboard;
        Mouse mouse=>TestMouse;
        int failures;
        string folder;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if(System.Environment.GetCommandLineArgs().Contains("-probeXR"))
            {
                var demo=FindFirstObjectByType<DesktopVisitor>();
                Debug.Log($"WL03 OpenXR VR active={demo.VR} menu={demo.InMenu}");
                Application.Quit();
                return;
            }
            if(!System.Environment.GetCommandLineArgs().Contains("-qaRun03") && !System.Environment.GetCommandLineArgs().Contains("-qaXrInputs"))return;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            Application.runInBackground=true;
            new GameObject("Run 03 QA").AddComponent<RunChecks>();
        }
        void Check(string id,bool pass)
        {
            if(!pass)failures++;
            Debug.Log("WL03 "+(pass?"PASS ":"FAIL ")+id);
        }
        IEnumerator KeyTap(Key value,float wait=.1f)
        {
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(value));yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return new WaitForSecondsRealtime(wait);
        }
        IEnumerator Tap(float x,float y)
        {
            Vector2 point=eye.WorldToScreenPoint(visitor.UiPoint(x,y));
            InputSystem.QueueStateEvent(mouse,new MouseState{position=point,buttons=1});yield return null;
            InputSystem.QueueStateEvent(mouse,new MouseState{position=point});yield return new WaitForSecondsRealtime(.29f);
        }
        IEnumerator UseAt(Vector3 position)
        {
            var target=Quaternion.LookRotation(position-eye.transform.position).eulerAngles;
            var current=eye.transform.eulerAngles;
            var turn=new Vector2(Mathf.DeltaAngle(current.y,target.y),Mathf.DeltaAngle(target.x,current.x))/.094f;
            InputSystem.QueueStateEvent(mouse,new MouseState{delta=turn});
            yield return null;
            yield return KeyTap(Key.E,.55f);
        }
        IEnumerator Capture(string name)
        {
            yield return new WaitForEndOfFrame();
            var old=RenderTexture.active;
            if(qaFrame)RenderTexture.active=qaFrame;
            var tex=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0,false);
            RenderTexture.active=old;
            File.WriteAllBytes(Path.Combine(folder,name+".png"),tex.EncodeToPNG());
            Destroy(tex);
        }
        // Isolate the same InputAction bindings as a real controller, without mimicking a headset.
        void State(InputDevice device,Vector3 aim,bool click=false,bool back=false,Vector2 stick=default)
        {
            Vector3 local=new(.16f,1.31f,.18f);
            Quaternion turn=Quaternion.LookRotation(aim-visitor.Position-local);
            using(StateEvent.From(device,out var evt))
            {
                device["isTracked"].WriteValueIntoEvent(1f,evt);
                device["pointerPosition"].WriteValueIntoEvent(local,evt);
                device["pointerRotation"].WriteValueIntoEvent(turn,evt);
                device["triggerPressed"].WriteValueIntoEvent(click?1f:0f,evt);
                device["secondaryButton"].WriteValueIntoEvent(back?1f:0f,evt);
                device["primary2DAxis"].WriteValueIntoEvent(stick,evt);
                InputSystem.QueueEvent(evt);
            }
        }
        IEnumerator Point(InputDevice device,float x,float y,bool back=false)
        {
            var aim=visitor.UiPoint(x,y);
            State(device,aim,!back,back);
            yield return null;
            State(device,aim);
            yield return new WaitForSecondsRealtime(.32f);
        }
        IEnumerator XrInputs()
        {
            InputSystem.RegisterLayout(@"{
                ""name"":""StationTestController"", ""extend"":""XRController"",
                ""controls"":[
                    {""name"":""pointerPosition"",""layout"":""Vector3""},
                    {""name"":""pointerRotation"",""layout"":""Quaternion""},
                    {""name"":""triggerPressed"",""layout"":""Button""},
                    {""name"":""gripPressed"",""layout"":""Button""},
                    {""name"":""secondaryButton"",""layout"":""Button""},
                    {""name"":""primary2DAxis"",""layout"":""Vector2""}
                ]}");
            var right=InputSystem.AddDevice("StationTestController");
            InputSystem.SetDeviceUsage(right,CommonUsages.RightHand);
            var left=InputSystem.AddDevice("StationTestController");
            InputSystem.SetDeviceUsage(left,CommonUsages.LeftHand);
            yield return new WaitForSecondsRealtime(.45f);
            Check("XR menu",visitor.InMenu && visitor.VR);
            yield return Capture("11-MenuVR");
            yield return Point(right,710,574);
            Check("XR enter",!visitor.InMenu);
            var before=visitor.Position;
            State(left,visitor.UiPoint(500,500),stick:Vector2.up);
            yield return new WaitForSecondsRealtime(.58f);
            State(left,visitor.UiPoint(500,500));
            yield return null;
            Check("XR left stick",visitor.Position.z>before.z+.32f);
            var eyeAtStart=eye.transform.position;
            var rotation=eye.transform.rotation;
            yield return Point(right,462,427);
            Check("XR activate",visitor.TabletOpen);
            yield return Point(left,475,630);
            Check("XR left trigger",demo.Model.TargetRain>.7f);
            yield return Point(right,225,47);
            yield return Point(right,246,272);
            Check("XR right slider",Mathf.Abs(demo.Model.TargetRain-.32f)<.03f);
            yield return Capture("12-TabletVR");
            yield return Point(right,650,410,true);
            Check("XR close",!visitor.TabletOpen && !visitor.InMenu);
            Check("XR comfort",Vector3.Distance(eyeAtStart,eye.transform.position)<.02f && Quaternion.Angle(rotation,eye.transform.rotation)<.01f);
            State(right,visitor.UiPoint(500,500),stick:Vector2.right);
            yield return new WaitForSecondsRealtime(.25f);
            State(right,visitor.UiPoint(500,500));
            Check("XR snap 30",Mathf.Abs(Quaternion.Angle(rotation,eye.transform.rotation)-30)<.1f);
            yield return Point(left,650,410,true);
            Check("XR pause",visitor.InMenu);
        }
        void VerifyWeather()
        {
            var model=new StationWeather();
            model.SetRain(1);
            model.Step(.1f);
            Check("gradual change",model.Rain>0 && model.Rain<.1f && model.Wetness>0);
            model.Instant=true;
            model.TargetTemperature=-12;
            model.Step(6);
            Check("accumulation",model.Snowpack>.36f && model.Liquid==0);
            float cover=model.Snowpack,water=model.Water;
            model.Frozen=true;
            model.Step(45);
            Check("pause",model.Snowpack==cover && model.Water==water && model.Flow==0);
            model.Frozen=false;
            model.Clear();
            model.TargetTemperature=24;
            model.Step(1);
            Check("melt",model.Wetness>0 && model.Snowpack<cover);
            model.Reset();
            model.SetRain(.5f);model.Step(30);
            Check("water rate",Mathf.Abs(180*(1-model.Water)-15)<.01f);
            model.UseTank=false;
            model.Step(360);
            Check("unlimited",Mathf.Abs(180*(1-model.Water)-15)<.01f);
            Check("pump stop",!model.Pump(10) && model.Water==1);
        }
        IEnumerator Start()
        {
            folder=Path.GetFullPath(Path.Combine(Application.dataPath,"..","..","Preview"));
            Directory.CreateDirectory(folder);
            yield return new WaitForSecondsRealtime(.65f);
            demo=FindFirstObjectByType<StationDemo>();
            visitor=FindFirstObjectByType<DesktopVisitor>();
            eye=Camera.main;
            if(System.Environment.GetCommandLineArgs().Contains("-qaRender"))
            {
                eye.enabled=false;
                qaFrame=new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);
                request=new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest {destination=qaFrame};
                Debug.Log($"WL03 offscreen {qaFrame.width}x{qaFrame.height}");
            }
            if(demo.SyntheticXR)
            {
                yield return XrInputs();
                Debug.Log("WL03 XR DONE failures="+failures);
                Application.Quit(failures);
                yield break;
            }
            TestKeyboard=InputSystem.AddDevice<Keyboard>();
            TestMouse=InputSystem.AddDevice<Mouse>();
            var s=demo.Model;
            s.UseTank=true;
            Debug.Log($"WL03 hardware {SystemInfo.graphicsDeviceName} {SystemInfo.processorType} {Screen.width}x{Screen.height}");
            VerifyWeather();
            Check("menu",visitor.InMenu);
            Check("shaders",Resources.Load<Shader>("Observatory").isSupported && Resources.Load<Shader>("WindowFilm").isSupported);
            yield return Capture("01-Menu");
            yield return Tap(960,575);
            yield return Tap(510,227);
            Check("quality",demo.Profile==0);
            yield return Tap(662,360);
            yield return Capture("02-Settings");
            yield return Tap(756,284);
            yield return Tap(990,121);
            yield return Tap(740,570);
            Check("enter",!visitor.InMenu);
            Check("limit45",Application.targetFrameRate==45);
            int Active(string name)=>demo.GetComponentsInChildren<MeshRenderer>().Count(r=>r.name==name);
            Check("square geometry",Active("Centrum • Plzeň 2024")==1);
            Check("rush hour",Active("Chodec")==42 && Active("Auto")==5 && Active("Tramvaj")==6);
            Check("world labels",demo.GetComponentsInChildren<TextMesh>().All(t=>
                t.GetComponent<MeshRenderer>().sharedMaterial.shader.name=="WeatherLab/WorldLabel"));
            yield return Capture("03-Station");
            if(qaFrame)
            {
                var previous=demo.Profile;
                demo.ConfigureGraphics(4);
                yield return KeyTap(Key.H,.18f);
                yield return KeyTap(Key.Digit3,.8f);
                yield return Capture("03b-Evening");
                yield return KeyTap(Key.Digit4,1.25f);
                yield return Capture("03c-AfterDark");
                yield return KeyTap(Key.R,1.35f);
                yield return KeyTap(Key.H,.18f);
                yield return Capture("03d-Daylight");
                demo.ConfigureGraphics(previous);
            }
            var init=visitor.Position;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W));
            yield return new WaitForSecondsRealtime(.35f);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;
            Check("walking",visitor.Position.z>init.z+.25f);
            var position=eye.transform.position;
            yield return KeyTap(Key.F,.22f);
            Check("animated",visitor.TabletOpen && Vector3.Distance(position,eye.transform.position)>.025f && eye.transform.position.z<-1.58f);
            yield return new WaitForSecondsRealtime(.55f);
            yield return Capture("04-Tablet");
            yield return Tap(459,634);
            Check("rain preset",s.TargetRain>.7f);
            yield return Tap(225,50);yield return Tap(436,273);yield return Tap(1133,273);yield return Tap(832,453);
            Check("rain wind bearing",s.TargetRain>.65f && s.TargetRain<.75f && s.TargetWind>.8f && s.TargetBearing>90 && s.TargetBearing<115);
            Check("umbrellas",Active("Deštník")>0 && Active("Deštník")==Active("Chodec"));
            yield return Capture("05-Rain");
            yield return Tap(446,52);yield return Tap(881,272);yield return Tap(882,654);
            Check("fog time",s.TargetFog>.3f && s.TargetHour==17.6f);
            yield return Capture("05b-Light");
            yield return Tap(217,53);yield return Tap(156,453);
            Check("cooling",s.TargetTemperature<-9);
            yield return Tap(731,50);yield return Tap(1060,425);
            Check("instant",s.Instant);
            yield return Tap(720,52);
            Check("water consumption",s.Water<1 && s.Snow>.63f);
            yield return Capture("06-Water");
            for(int i=0;i<3800;i++)s.Step(.1f);
            Check("stop when empty",s.Empty && s.Rain==0 && !s.Storm && s.TargetRain==0);
            yield return Tap(732,54);yield return Tap(743,245);
            Check("refill",s.Water>0 && demo.Pumping);
            yield return Tap(715,56);yield return Tap(472,424);
            Check("lake",!demo.City);
            yield return Tap(891,44);yield return Tap(460,635);
            Check("blizzard",s.Snow>.9f && s.Wind>.9f);
            yield return Tap(1178,46);yield return new WaitForSecondsRealtime(.5f);
            Check("return",!visitor.TabletOpen && Vector3.Distance(position,eye.transform.position)<.02f);
            yield return KeyTap(Key.V,.8f);
            yield return Capture("07-Snow");
            yield return KeyTap(Key.V,.8f);
            yield return KeyTap(Key.F,.78f);
            yield return Tap(724,50);yield return Tap(171,432);
            yield return Tap(250,52);yield return Tap(1127,647);
            yield return Tap(1161,45);yield return new WaitForSecondsRealtime(.54f);
            yield return KeyTap(Key.V,.76f);
            // Unity starts its analysis buffer on the first read.
            float[] audio=new float[1024];
            AudioListener.GetOutputData(audio,0);
            for(int i=0;i<360 && s.Flash<.8f;i++)yield return null;
            Check("strike",s.StrikeCount>0);

            Check("wind physics",demo.Mast.Spin>12);
            yield return Capture("08-Storm");
            float peak=0;
            var rumble=demo.transform.Find("Hrom").GetComponent<AudioSource>();
            bool audibleThunder=false;
            for(int i=0;i<32;i++)
            {
                yield return null;
                AudioListener.GetOutputData(audio,0);
                for(int j=0;j<audio.Length;j++)peak=Mathf.Max(peak,Mathf.Abs(audio[j]));
                audibleThunder|=rumble.isPlaying && rumble.timeSamples>0 && rumble.spatialBlend==1;
            }
            Debug.Log($"WL03 audio peak={peak:F4}, sample rate={AudioSettings.outputSampleRate}");
            Check("audio",peak>.001f);
            Check("thunder playback",audibleThunder);
            yield return KeyTap(Key.C,.5f);
            yield return KeyTap(Key.Digit4,.5f);
            Check("night traffic",Active("Chodec")==5 && Active("Auto")==1 && Active("Deštník")==0);
            yield return Capture("08b-Night");
            yield return KeyTap(Key.Digit2,.3f);
            yield return Capture("09-Plzen");
            yield return KeyTap(Key.V,.8f);
            yield return KeyTap(Key.R,.2f);
            Check("reset",!s.Storm && s.Water==1 && s.StrikeCount==0 && !demo.Pumping);
            s.SetRain(1);
            s.Step(15);
            s.Clear();s.Step(.1f);
            Check("used before bottle",s.Water<.99f);
            yield return UseAt(new Vector3(1.9f,1.02f,-.502f));
            Check("pick up",visitor.HasSample);
            yield return UseAt(new Vector3(2.58f,1.22f,-.37f));
            Check("physical refill",s.Water==1 && !visitor.HasSample);
            yield return UseAt(new Vector3(2.328f,.59f,-.54f));
            Check("drawer",visitor.DrawerOpen);
            yield return KeyTap(Key.R,.55f);
            yield return KeyTap(Key.F,.8f);
            yield return Tap(886,51);
            yield return Capture("10-Measurement");
            yield return Tap(1170,45);
            yield return KeyTap(Key.Escape,.3f);
            yield return Tap(959,574);
            yield return Tap(642,561);
            yield return Capture("10-Diagnostics");
            yield return Tap(971,121);
            yield return Tap(988,363);
            yield return Tap(991,121);
            yield return Tap(740,570);
            yield return KeyTap(Key.B,2.7f);
            Check("performance scene",!visitor.InMenu && !visitor.TabletOpen && s.Storm);
            for(int k=0;k<6;k++)
            {
                demo.ConfigureGraphics(k);
                yield return new WaitForSecondsRealtime(1.25f);
                float t=Time.realtimeSinceStartup;
                int frames=Time.frameCount;
                var samples=new System.Collections.Generic.List<float>(320);
                while(Time.realtimeSinceStartup-t<3f)
                {
                    yield return null;
                    samples.Add(Time.unscaledDeltaTime*1000);
                }
                float dt=Time.realtimeSinceStartup-t;
                samples.Sort();
                var m=demo.Metrics;
                Debug.Log($"WL03 PERF {StationMetrics.Profiles[k]} {(Time.frameCount-frames)/dt:F1} fps {1000*dt/(Time.frameCount-frames):F2} ms p95 {samples[Mathf.FloorToInt(samples.Count*.95f)]:F2} CPU {m.Cpu:F2} GPU {m.Gpu:F2} draws {m.Draws} memory {m.Memory} active {m.Objects} cap {Application.targetFrameRate}");
            }
            Debug.Log("WL03 DONE failures="+failures);
            Application.Quit(failures);
        }
    }
}
#endif
