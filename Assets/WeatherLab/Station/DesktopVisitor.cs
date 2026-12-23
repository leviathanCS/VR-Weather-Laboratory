using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static WeatherLab.Station.Geometry;
using UnityEngine.XR;
using UnityEngine.InputSystem.XR;
using Unity.XR.CoreUtils;

namespace WeatherLab.Station
{
    internal sealed class DesktopVisitor : MonoBehaviour
    {
        Camera view;
        InstrumentPanel panel;
        StationWeather weather;
        CharacterController player;
        readonly Dictionary<Rigidbody,Vector3> props = new();
        Rigidbody held;
        Rigidbody spare;
        BoxCollider drawer;
        bool drawerOpen,stored,placed;
        float yaw,pitch=4;
        bool panorama,paused,hideHints,capturing,tablet;
        StationInterface ui;
        StationDemo demo;
        Transform origin;
        Hand left,right,active;
        float turnLock;
        Vector3 initialEye;
        Quaternion initialRotation;
        float initialFov,transition=1;
        internal bool HasSample=>held && held.name=="Vzorek vody";
        internal bool DrawerOpen=>drawerOpen;
        public bool InMenu=>paused;
        public bool TabletOpen=>tablet;
        public bool VR { get; private set; }
        public bool Clicked { get; private set; }
        public Vector3 Position=>player.transform.position;
        public Vector3 UiPoint(float x,float y)=>ui.Point(x,y);
        public void RefreshPhoto()=>ui.Tick(true);
        string tip="";
        GUIStyle style;

        void BeginMove()
        {
            if(VR)return;
            initialEye=view.transform.position;
            initialRotation=view.transform.rotation;
            initialFov=view.fieldOfView;
            transition=0;
        }
        public void Resume()
        {
            paused=false;tablet=panorama=false;
            transition=1;
            SetCursor();PositionView();ui.Rebuild();
            demo.Signal(true);
        }
        public void Pause()
        {
            Release(false);paused=true;tablet=panorama=false;
            transition=1;SetCursor();PositionView();ui.Rebuild();ui.PlaceMenu(view);
        }
        public void ToggleTablet()
        {
            if(!tablet && !VR && (Vector3.Distance(Position,panel.Face.position)>4.85f || Position.z>-.7f))
            {tip="Přistup k přední straně tabletu";return;}
            Release(false); BeginMove();
            tablet=!tablet; panorama=false;
            tip="";SetCursor();ui.Rebuild(0);
            demo.Signal(tablet);
        }
        public void Initialize(Camera camera,Material material,InstrumentPanel instruments,StationWeather state,bool capture,BoxCollider supplyDrawer)
        {
            view=camera;
            panel=instruments;
            weather=state;
            capturing=capture;
            player=Group(transform,"Návštěvník",V(0,.01f,-3.96f)).AddComponent<CharacterController>();
            player.height=1.84f;
            player.radius=.19f;
            player.center=V(0,.92f,0);
            player.stepOffset=.08f;
            player.skinWidth=.025f;
            MakeSample(material,V(-2.5f,1.035f,-.26f),0xdc692b,true);
            MakeSample(material,V(-2.16f,1.04f,-.502f),0x357c99,false);
            MakeSample(material,V(1.9f,1.04f,-.502f),0x309277,false);
            drawer=supplyDrawer;
            spare=MakeSample(material,V(2.328f,.59f,-.87f),0x36b0d7,false);
            StoreSpare();
            demo=GetComponent<StationDemo>();
            VR=demo.SyntheticXR || XRSettings.isDeviceActive || Application.platform==RuntimePlatform.Android;
            if(VR) SetupRig(material);
            paused=!capturing;
            PositionView();
            ui=new StationInterface(this,panel,weather,demo);
            ui.PlaceMenu(view);
            SetCursor();
        }

        Rigidbody MakeSample(Material mat,Vector3 position,int colour,bool mug)
        {
            var obj=Group(transform,mug?"Hrnek":"Vzorek vody",position);
            var g=new Geometry();
            if(mug)
            {
                g.Taper(V(0,-.116f,0),V(0,.085f,0),.084f,.105f,colour,Paint,24);
                g.Rod(V(0,.085f,0),V(0,.087f,0),.094f,0x552f1f,Paint,24);
                g.Rod(V(-.087f,.054f,0),V(-.164f,.042f,0),.018f,colour);
                g.Rod(V(-.164f,.042f,0),V(-.157f,-.062f,0),.018f,colour);
                g.Rod(V(-.157f,-.062f,0),V(-.077f,-.082f,0),.018f,colour);
            }
            else
            {
                g.Rod(V(0,-.116f,0),V(0,.072f,0),.069f,colour,Metal,20);
                g.Rod(V(0,-.061f,0),V(0,.026f,0),.071f,0xfffce9,Paint,20);
                g.Taper(V(0,.072f,0),V(0,.09f,0),.069f,.044f,colour);
                g.Rod(V(0,.09f,0),V(0,.13f,0),.05f,0x263645,Paint,20);
            }
            g.Finish(obj.transform,mat,obj.name);
            var box=obj.AddComponent<BoxCollider>();
            box.size=mug?V(.2f,.202f,.2f):V(.14f,.244f,.14f);
            box.center=V(0,mug?-.015f:.006f,0);
            var body=obj.AddComponent<Rigidbody>();
            body.mass=.36f;
            body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            body.interpolation=RigidbodyInterpolation.Interpolate;
            Physics.IgnoreCollision(player,box);
            props.Add(body,position);
            return body;
        }

        void StoreSpare()
        {
            stored=true;
            spare.isKinematic=true;
            spare.gameObject.SetActive(false);
        }

        void SlideDrawer()
        {
            Vector3 p=drawer.transform.localPosition;
            p.z=Mathf.MoveTowards(p.z,drawerOpen?.185f:.805f,Time.deltaTime*1.65f);
            drawer.transform.localPosition=p;
            if(!stored) return;
            spare.gameObject.SetActive(p.z<.47f);
            spare.position=drawer.transform.position+V(0,.002f,.24f);
            spare.rotation=Q(0,0,90);
        }

        void SetCursor()
        {
            if(VR || demo.Testing)return;
            Cursor.lockState=paused || tablet?CursorLockMode.None:CursorLockMode.Locked;
            Cursor.visible=paused || tablet;
        }
        void PositionView()
        {
            if(VR)return;
            Vector3 eye=Position+Vector3.up*1.74f;
            Quaternion angle=Q(pitch,yaw,0);
            float fov=62;
            if(paused || panorama)
            {
                eye=V(0,1.72f,5.27f);
                angle=Q(demo.City?-4:1,demo.City?(paused?-17:-9):0,0);
                fov=demo.City?65:47;
            }
            else if(tablet)
            {
                eye=panel.Face.position-panel.Face.forward*1.09f;
                angle=panel.Face.rotation;
                fov=2*Mathf.Atan(.52f*Mathf.Max(1f,16f/9/view.aspect))*Mathf.Rad2Deg;
            }
            transition=Mathf.Min(1,transition+Time.unscaledDeltaTime*1.74f);
            float t=transition*transition*transition*(transition*(6*transition-15)+10);
            view.transform.SetPositionAndRotation(Vector3.Lerp(initialEye,eye,t),t>=1?angle:Quaternion.Slerp(initialRotation,angle,t));
            view.fieldOfView=Mathf.Lerp(initialFov,fov,t);
        }
        void Release(bool toss)
        {
            if(!held) return;
            held.isKinematic=false;
            held.detectCollisions=true;
            held.linearVelocity=toss?view.transform.forward*6f+Vector3.up*1.6f:Vector3.zero;
            if(toss) held.angularVelocity=V(3,5,1.5f);
            held=null;
        }

        public void ResetRoom()
        {
            Release(false);
            foreach(var pair in props)
            {
                var body=pair.Key;
                if(body==spare) continue;
                body.position=pair.Value;
                body.rotation=Quaternion.identity;
                body.linearVelocity=body.angularVelocity=Vector3.zero;
            }
            drawerOpen=false;
            StoreSpare();
            weather.Reset();
            demo.ResetEvents();
            player.enabled=false;
            player.transform.position=V(0,.01f,-3.96f);
            player.enabled=true;
            pitch=4;
            yaw=0;
            tablet=panorama=false;
            transition=1;
            if(VR)player.transform.rotation=Quaternion.identity;
            ui.Rebuild(0);
            SetCursor();
        }

        void Update()
        {
            Clicked=false;
            if(capturing)return;
            ui.Tick();
            if(!paused)SlideDrawer();
            if(VR){VrStep();return;}
            var keys=Keyboard.current;
            var mouse=Mouse.current;
#if UNITY_STANDALONE_WIN
            if(demo.Testing){keys=RunChecks.TestKeyboard;mouse=RunChecks.TestMouse;}
#endif
            if(keys==null || mouse==null)return;
            if(keys.f11Key.wasPressedThisFrame)ui.ToggleFullscreen();
            if(keys.escapeKey.wasPressedThisFrame)
            {
                if(tablet)ToggleTablet();
                else if(panorama){BeginMove();panorama=false;}
                else if(paused){if(!ui.Back())Resume();}
                else Pause();
                return;
            }
            if(paused)
            {
                if(keys.enterKey.wasPressedThisFrame){Resume();return;}
                if(keys.qKey.wasPressedThisFrame)Application.Quit();
                ui.PlaceMenu(view);
            }
            else
            {
                if(keys.fKey.wasPressedThisFrame || keys.gKey.wasPressedThisFrame){ToggleTablet();return;}
                if(keys.vKey.wasPressedThisFrame)
                {
                    Release(false);BeginMove();tablet=false;panorama=!panorama;tip="";SetCursor();ui.Rebuild(0);
                }
                if(keys.rKey.wasPressedThisFrame)ResetRoom();
                if(keys.hKey.wasPressedThisFrame)hideHints=!hideHints;
            }
            if(paused || tablet || transition<1)
            {
                PositionView();
                if((tablet || paused) && transition>=.95f)
                {
                    Ray pointer=view.ScreenPointToRay(mouse.position.ReadValue());
                    ui.Raycast(pointer,out _,out Vector2 p);
                    Clicked=ui.Input(p,mouse.leftButton.wasPressedThisFrame,mouse.leftButton.isPressed);
                }
                return;
            }
            if(keys.digit1Key.wasPressedThisFrame) weather.TargetHour=7.1f;
            if(keys.digit2Key.wasPressedThisFrame) weather.TargetHour=12;
            if(keys.digit3Key.wasPressedThisFrame) weather.TargetHour=17.6f;
            if(keys.digit4Key.wasPressedThisFrame) weather.TargetHour=22;
            if(keys.bKey.wasPressedThisFrame) weather.ToggleStorm();
            if(keys.cKey.wasPressedThisFrame) weather.Clear();
            if(keys.mKey.wasPressedThisFrame) weather.TargetFog=weather.TargetFog>.6f?0:weather.TargetFog+.35f;
            if(keys.tKey.wasPressedThisFrame) weather.SetRain(weather.TargetRain>.1f?0:.78f);
            if(panorama) { PositionView(); return; }

            Vector2 delta=mouse.delta.ReadValue();
            yaw+=delta.x*.094f;
            pitch=Mathf.Clamp(pitch-delta.y*.094f,-83,85);
            var dir=V(keys.dKey.ReadValue()-keys.aKey.ReadValue(),0,keys.wKey.ReadValue()-keys.sKey.ReadValue());
            player.Move((Q(0,yaw,0)*Vector3.ClampMagnitude(dir,1)*2.6f-Vector3.up*2)*Time.deltaTime);
            PositionView();
            Interact(new Ray(view.transform.position,view.transform.forward),mouse.leftButton.wasPressedThisFrame || keys.eKey.wasPressedThisFrame,mouse.rightButton.wasPressedThisFrame);
        }
        void Interact(Ray ray,bool click,bool toss)
        {
            tip="";
            if(held)
            {
                float reach=.78f;
                if(Physics.SphereCast(ray,.145f,out var wall,reach,~0,QueryTriggerInteraction.Ignore))
                    reach=Mathf.Max(.18f,wall.distance-.035f);
                held.position=ray.GetPoint(reach);
                held.rotation=Q(0,yaw,0);
                if(held.name=="Vzorek vody" && Physics.Raycast(ray,out var tankHit,6f) && tankHit.collider==panel.Tank)
                {
                    tip="E   doplnit zásobník vody";
                    if(click)
                    {
                        var bottle=held;
                        Release(false);
                        bottle.position=props[bottle];
                        bottle.rotation=Quaternion.identity;
                        if(bottle==spare) StoreSpare();
                        weather.Refill();
                        Clicked=true;
                        panel.Refresh();
                    }
                    return;
                }
                tip="E   položit      /      pravé tlačítko   hodit";
                if(click || toss) Release(!click);
                return;
            }
            if(Physics.Raycast(ray,out var hit,7f,~0,QueryTriggerInteraction.Collide))
            {
                if(hit.collider==drawer)
                {
                    tip=drawerOpen?"E   zavřít zásuvku":"E   otevřít zásuvku s vodou";
                    if(click) { drawerOpen=!drawerOpen; Clicked=true; }
                    return;
                }
                if(hit.collider==panel.Screen)
                {
                    tip="F    /    Aktivovat tablet";
                    if(click)ToggleTablet();
                    return;
                }
                if(hit.collider==panel.Tank)tip="Vlož vzorek vody do nádrže";
                if(hit.distance<5.4f && hit.rigidbody && props.ContainsKey(hit.rigidbody))
                {
                    tip=hit.rigidbody.name+"    /    E   zvednout";
                    if(click)
                    {
                        held=hit.rigidbody;
                        if(held==spare) stored=false;
                        held.isKinematic=true;
                        held.detectCollisions=false;
                    }
                }
            }
        }

        private static void ConfigurePose(GameObject target, string device, bool controller)
        {
            var driver = target.AddComponent<TrackedPoseDriver>();
            var position = controller ? "/devicePosition" : "/centerEyePosition";
            var rotation = controller ? "/deviceRotation" : "/centerEyeRotation";
            driver.positionInput = new InputActionProperty(new InputAction("Position",
                InputActionType.PassThrough, device + position, expectedControlType: "Vector3"));
            driver.rotationInput = new InputActionProperty(new InputAction("Rotation",
                InputActionType.PassThrough, device + rotation, expectedControlType: "Quaternion"));
            driver.trackingStateInput = new InputActionProperty(new InputAction("Tracking State",
                InputActionType.PassThrough, device + "/trackingState", expectedControlType: "Integer"));
        }


        sealed class Hand
        {
            public InputAction pos,rot,trigger,grip,stick,back,tracked;
            public Transform beam;
            public bool touching;
            public XRNode node;
            public Hand(Transform parent,Material mat,bool isLeft)
            {
                string side=isLeft?"LeftHand":"RightHand";
                node=isLeft?XRNode.LeftHand:XRNode.RightHand;
                InputAction Bind(string path,InputActionType type=InputActionType.Value)
                {
                    var action=new InputAction(path,type,"<XRController>{"+side+"}/"+path);
                    action.Enable();return action;
                }
                pos=Bind("pointerPosition");rot=Bind("pointerRotation");
                trigger=Bind("triggerPressed",InputActionType.Button);
                grip=Bind("gripPressed",InputActionType.Button);
                stick=Bind("primary2DAxis");
                back=Bind("secondaryButton",InputActionType.Button);
                tracked=Bind("isTracked",InputActionType.Button);
                var g=new Geometry();
                g.Box(0,0,.5f,.003f,.003f,1,isLeft?0x5baaff:0x5cffff,Emissive);
                beam=g.Finish(parent,mat,side).transform;
            }
            public void Dispose()
            {
                foreach(var a in new[]{pos,rot,trigger,grip,stick,back,tracked})a.Dispose();
            }
        }
        void SetupRig(Material mat)
        {
            origin=Group(player.transform,"Tracking",Vector3.zero).transform;
            view.transform.SetParent(origin,false);
            if(demo.SyntheticXR)
            {
                view.transform.localPosition=V(0,1.65f,0);
            }
            else
            {
                var rig=player.gameObject.AddComponent<XROrigin>();
            rig.Origin=player.gameObject;rig.Camera=view;
            rig.CameraFloorOffsetObject=origin.gameObject;rig.CameraYOffset=1.65f;
            rig.RequestedTrackingOriginMode=XROrigin.TrackingOriginMode.Floor;
            ConfigurePose(view.gameObject,"<XRHMD>",false);
            }
            left=new Hand(transform,mat,true);right=new Hand(transform,mat,false);
            active=right;
        }
        void VrStep()
        {
            if(paused && !placed && view.transform.localPosition.sqrMagnitude>.02f)
            {
                ui.PlaceMenu(view);
                placed=true;
            }
            if(left.back.WasPressedThisFrame() || right.back.WasPressedThisFrame())
            {
                if(tablet)ToggleTablet();
                else if(paused){if(!ui.Back())Resume();}
                else Pause();
                return;
            }
            if(!paused && !tablet)
            {
                var move=left.stick.ReadValue<Vector2>();
                var turn=right.stick.ReadValue<Vector2>().x;
                if(Mathf.Abs(turn)<.3f)turnLock=0;
                if(Mathf.Abs(turn)>.7f && turnLock==0)
                {
                    player.transform.RotateAround(view.transform.position,Vector3.up,30*Mathf.Sign(turn));
                    turnLock=1;
                }
                if(move.sqrMagnitude<.025f)move=Vector2.zero;
                var dir=Q(0,view.transform.eulerAngles.y,0)*V(move.x,0,move.y);
                player.Move((dir*1.6f-Vector3.up*2)*Time.deltaTime);
            }
            if(left.trigger.WasPressedThisFrame() || left.grip.WasPressedThisFrame() || !right.tracked.IsPressed())active=left;
            if(right.trigger.WasPressedThisFrame() || right.grip.WasPressedThisFrame() || !left.tracked.IsPressed())active=right;
            PointHand(left);PointHand(right);
        }
        void PointHand(Hand hand)
        {
            bool valid=hand.tracked.IsPressed() && hand.rot.activeControl!=null;
            hand.beam.gameObject.SetActive(valid);
            if(!valid){hand.touching=false;return;}
            var ray=new Ray(origin.TransformPoint(hand.pos.ReadValue<Vector3>()),origin.rotation*hand.rot.ReadValue<Quaternion>()*Vector3.forward);
            bool onScreen=ui.Raycast(ray,out float d,out Vector2 pixel);
            float length=onScreen?d:Physics.Raycast(ray,out var hit,5)?hit.distance:3;
            hand.beam.SetPositionAndRotation(ray.origin,Quaternion.LookRotation(ray.direction));
            hand.beam.localScale=V(1,1,Mathf.Max(.01f,length-.007f));
            bool touch=onScreen && d<.11f;
            bool began=touch && !hand.touching;
            hand.touching=touch;
            if(began)active=hand;
            if(active!=hand)return;
            bool edge=hand.trigger.WasPressedThisFrame() || began;
            if(paused || tablet)
                Clicked=ui.Input(onScreen?pixel:new Vector2(-1,-1),edge,onScreen && (hand.trigger.IsPressed() || touch));
            else if(!paused && !tablet)
                Interact(ray,edge || hand.grip.WasPressedThisFrame(),false);
            if(Clicked || (edge && onScreen))
            {
                var device=InputDevices.GetDeviceAtXRNode(hand.node);
                if(device.TryGetHapticCapabilities(out var caps) && caps.supportsImpulse)
                    device.SendHapticImpulse(0,.27f,.043f);
            }
        }
        void OnDestroy(){left?.Dispose();right?.Dispose();ui?.Dispose();}
        void OnGUI()
        {
            if(VR || capturing || paused || tablet || hideHints || transition<1)return;
            style??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,font=Resources.Load<Font>("Barlow-Medium")};
            style.fontSize=Mathf.Clamp(Screen.width/83,13,22);
            float w=Screen.width,h=Screen.height;
            if(!panorama)
            {
                GUI.color=C(0x54faff);
                GUI.DrawTexture(new Rect(w/2-2,h/2-2,4,4),Texture2D.whiteTexture);
                GUI.color=Color.white;
            }
            Banner(panorama?"V   Zpět      /      1–4   Čas      /      M   Mlha      /      T   Déšť      /      B   Bouřka      /      C   Jasno":
                "WASD   Pohyb      /      F   Tablet      /      E   Vzorek      /      V   Výhled      /      H   Skrýt      /      Esc   Menu",h-51);
            if(tip.Length>0)Banner(tip,h-95);
            else if(weather.Empty)Banner("Prázdná nádrž   /   Použij vzorek nebo otevři Vodní zdroje",h-95);
        }
        void Banner(string text,float y)
        {
            var content=new GUIContent(text);
            float width=Mathf.Min(Screen.width,style.CalcSize(content).x+32);
            var rect=new Rect((Screen.width-width)*.5f,y,width,35);
            GUI.color=new Color(.025f,.069f,.12f,.9f);
            GUI.DrawTexture(rect,Texture2D.whiteTexture);
            GUI.color=Color.white;
            GUI.Label(rect,content,style);
        }
    }
}
