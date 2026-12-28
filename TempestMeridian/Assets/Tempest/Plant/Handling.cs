using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.XR;
using static Tempest.RainTrial;

namespace Tempest
{
    public sealed partial class Station
    {
        enum TurnAxis { Undecided, Rim, Wrist, Slide }
        sealed partial class Hand
        {
            public bool Active,Down,Near,Turned,TrackedTrigger,TrackedGrip,Confirm;
            public int Held=-1,Hot=-1,Button=-1;
            public Vector3 Palm,Start;
            public bool OnRim,Contact,Displaced,WaitRelease,RadarReady;
            public TurnAxis Axis;
            public float Roll,LastInput;
            public float GripRadius;
            public int Sector=-1;
            public float RadarStamp;
            public Quaternion Wrist;
            public float PreviousAngle,Turn;
            public float StartValue,LastTick;
            public XRController Device;
            public Transform Line,Tip,Grip;
            public Gloves Glove;
            public void Show(bool value)
            {
                Active=value;
                if(!Line)return;
                Line.localScale=Tip.localScale=Vector3.zero;
                Line.gameObject.SetActive(value);Tip.gameObject.SetActive(value);Grip.gameObject.SetActive(value);
            }
        }
        Hand[] hands;
        bool Held(int id)=>hands[0].Held==id || hands[1].Held==id;
        void Hands()
        {
            hands=new[]{new Hand(this),new Hand(this)};
            if(!xr)return;
            for(int i=0;i<2;i++)
            {
                var h=hands[i];var mat=Art.Glow(i==0?"67EDFF":"FFCA54");
                h.Line=Art.Box(transform,"Pointer",Vector3.zero,Vector3.one,mat).transform;
                h.Tip=Art.Case(transform,"Contact",Vector3.zero,new Vector3(.016f,.016f,.007f),.008f,mat).transform;
                h.Grip=Art.Node(transform,"Glove anchor",Vector3.zero);
                h.Glove=new Gloves(h.Grip,i==0);
                h.Glove.Wear((i==0)!=career.LeftHand);
                h.Show(false);
            }
        }
        void DropAll(bool keepCounter=false)
        {
            carryingAcross=null;
            if(!keepCounter)ResetShop();
            CancelArc();
            if(trial!=null)trial.Moving=-1;
            if(hands==null)return;
            foreach(var h in hands)
            {
                if(h.Held>=0){trial?.CancelGrip(h.Held);h.WaitRelease=true;}
                if(xr)
                {
                    if(h.Down||h.Confirm||h.GripInput>.29f)h.WaitRelease=true;
                    if(h.Line)h.Line.localScale=h.Tip.localScale=Vector3.zero;
                }
                h.GripWindow=0;h.RadarReady=h.Near=h.ScreenReady=false;h.ClearFinger();h.Skin.Reset();
                h.Assist=Vector3.zero;h.RadarSite=-1;h.RadarHeight=0;h.ConfirmEdge=false;
                h.Held=h.Hot=h.Button=h.Sector=-1;
            }
        }
        void Poll(float dt)
        {
            if(xr)
            {
                Surfaces.Refresh();
                // Resolve an incoming grip first when both hands change in
                // the same frame. A handoff must never count as a drop.
                bool receiverFirst=hands[0].Near&&(Portable(hands[0].Held)||hands[0].Held==Hose)||shopHand==hands[0]||padHand==hands[1];
                if(receiverFirst)ReadController(hands[1],XRController.rightHand,false,dt);
                if(transition<=0)ReadController(hands[0],XRController.leftHand,true,dt);
                if(!receiverFirst&&transition<=0)ReadController(hands[1],XRController.rightHand,false,dt);
                return;
            }
            var k=Keyboard.current;
            if(k!=null&&!ControllerLessonActive)
            {
                if(k.mKey.wasPressedThisFrame)OpenPage(paused?-1:6);
                if(k.fKey.wasPressedThisFrame&&!paused)NextClue();
                if(k.tKey.wasPressedThisFrame)ToggleTablet();
                if(k.escapeKey.wasPressedThisFrame || k.hKey.wasPressedThisFrame)Pause(!paused);
                if(!paused)
                {
                    if(k.digit1Key.wasPressedThisFrame)Travel(0);
                    if(k.digit2Key.wasPressedThisFrame)Travel(1);
                    if(k.digit3Key.wasPressedThisFrame)Travel(2);
                    if(k.digit4Key.wasPressedThisFrame)Travel(3);
                    if(k.digit5Key.wasPressedThisFrame)Travel(4);
                    if(k.digit6Key.wasPressedThisFrame)Travel(5);
                    if(k.digit7Key.wasPressedThisFrame)VisitShop();
                    if(k.spaceKey.wasPressedThisFrame)Travel(Recommended());
                    if(k.rKey.wasPressedThisFrame)Travel(spot);
                    if(transition>0)return;
                    var move=new Vector2(k.dKey.ReadValue()-k.aKey.ReadValue(),k.wKey.ReadValue()-k.sKey.ReadValue());
                    Walk(move,dt);
                }
            }
            var mouse=Mouse.current;
            if(mouse==null)return;
            if(!paused && mouse.rightButton.isPressed && shopHand==null && hands[1].Held<0)
            {
                Vector2 delta=mouse.delta.ReadValue();
                LookAround(delta);
            }
            var h=hands[1];h.Active=true;
            Act(h,Eye.ScreenPointToRay(mouse.position.ReadValue()),mouse.leftButton.isPressed);
        }
        void LookAround(Vector2 delta)
        {
            pitch=Mathf.Clamp(pitch-delta.y*.14f,-80,80);yaw+=delta.x*.14f;
            if(Calibrating)
            {
                pitch=Mathf.Clamp(pitch,-15,21);yaw=Mathf.Clamp(yaw,-12,56);
            }
            Eye.transform.rotation=Quaternion.Euler(pitch,yaw,0);
        }
        void ReadController(Hand h,XRController d,bool left,float dt)
        {
            h.Device=d;
            bool live=d!=null && d.isTracked.isPressed && aligned;
            if(live!=h.Active)h.Show(live);
            if(!live)
            {
                if(h.Down)h.WaitRelease=true;
                if(h==shopHand)ResetShop();
                h.ShopHover=-1;
                if(h==padHand)PinTablet();
                if(plotting&&left!=career.LeftHand)CancelArc();
                if(h.Held>=0){trial.CancelGrip(h.Held);h.WaitRelease=true;}
                h.GripWindow=0;h.RadarReady=h.Near=h.ScreenReady=false;h.ClearFinger();h.Skin.Reset();
                h.Assist=Vector3.zero;h.RadarSite=-1;h.RadarHeight=0;h.ConfirmEdge=false;
                h.Held=h.Hot=h.Button=h.Sector=-1; h.Contact=h.Down=false;return;
            }
            h.Palm=rig.TransformPoint(d.devicePosition.ReadValue());
            h.RawRotation=rig.rotation*d.deviceRotation.ReadValue();
            h.Grip.SetPositionAndRotation(h.Palm,h.RawRotation);
            h.Probed=false;
            var aimRot=d.TryGetChildControl<QuaternionControl>("pointerRotation");
            var aimPos=d.TryGetChildControl<Vector3Control>("pointerPosition");
            var vector=rig.rotation*(aimRot!=null?aimRot.ReadValue():d.deviceRotation.ReadValue())*Vector3.forward;
            var origin=aimPos==null?h.Palm:rig.TransformPoint(aimPos.ReadValue());
            if(ControllerLessonActive){ReadLessonController(h,d,left,new Ray(origin,vector),dt);return;}
            if(d.TryGetChildControl<ButtonControl>("menuButton")?.wasPressedThisFrame==true){OpenPage(paused&&page==0?-1:0);return;}
            if(d.TryGetChildControl<ButtonControl>("secondaryButton")?.wasPressedThisFrame==true){ToggleTablet();return;}
            if(d.TryGetChildControl<ButtonControl>("primaryButton")?.wasPressedThisFrame==true)
            {
                if(left!=career.LeftHand)OpenPage(paused&&page==6?-1:6);
                else if(!paused)QuickApproach(h,new Ray(origin,vector));
                else if(page==6)OpenPage(-1);
                else RecallTablet();
                return;
            }
            var stick=d.TryGetChildControl<Vector2Control>("thumbstick")?.ReadValue()??Vector2.zero;
            stick=FilterLessonStick(left,stick);
            bool movement=left!=career.LeftHand;
            if(movement && career.Smooth && stick.sqrMagnitude>.04f && turning==null)
            {
                float speed=Mathf.InverseLerp(.2f,1f,stick.magnitude);
                Walk(stick.normalized*speed,dt);
            }
            if(!movement && shopHand==null && !paused&&!GlobeTarget(h)&&hands[0].Held<0&&hands[1].Held<0)
            {
                if(Mathf.Abs(stick.x)<.38f)h.Turned=false;
                if(!h.Turned && Mathf.Abs(stick.x)>.78f)
                {
                    rig.RotateAround(Eye.transform.position,Vector3.up,Mathf.Sign(stick.x)*(career.SmallTurns?15:30));
                    h.Turned=true;
                }
            }
            float trigger=d.TryGetChildControl<AxisControl>("trigger")?.ReadValue()??0;
            float grip=d.TryGetChildControl<AxisControl>("grip")?.ReadValue()??0;
            h.Glove?.Wear(left!=career.LeftHand);
            h.ArmGrip(grip,dt,!paused&&shopHand!=h&&!Calibrating&&transition<=0);
            ReadSkin(h,grip,trigger,dt);
            // At the radar a relaxed grip may stay closed while pointing.
            // Only an index tap or the trigger confirms a destination.
            h.ConfirmEdge=!h.Confirm&&trigger>.55f;
            h.Confirm=trigger>(h.Confirm?.29f:.55f);
            bool confirmOnly=!paused && (spot==5 || (spot==6 && h.ShopHover>=ReturnId && shopHand==null)
                || (spot==2&&h.Hot==Safety&&h.Held<0));
            float actuation=paused?trigger:DirectOnly?grip:confirmOnly?trigger:Mathf.Max(grip,trigger);
            if(h.WaitRelease)
            {
                if(Mathf.Max(grip,trigger)>.29f)
                {
                    h.Line.localScale=h.Tip.localScale=Vector3.zero;return;
                }
                h.WaitRelease=h.Down=false;
            }
            if(LetGoIfSeparated(h))return;
            if(TouchScreen(h,grip,trigger)){h.ClearFinger();return;}
            if(PressWithFinger(h,trigger,grip))return;
            h.TrackedTrigger|=trigger>.55f; h.TrackedGrip|=grip>.5f;
            var aim=new Ray(origin,vector);
            if(movement&&!GlobeTarget(h)&&!career.Smooth&&PointFloor(h,stick,aim,trigger>.5f||grip>.5f))return;
            Act(h,aim,actuation>(h.Down?.29f:.56f));
            if(!paused&&h.Near&&h.Held>=0)WrapHandle(h);
        }

        // The nozzle's contact face is 16 cm forward of the bracket.
        static float Depth(int id)=>id switch {Hose=>.164f,Socket=>.06f, Gate=>.036f,Moisture=>.036f,_=>.05f};
        static readonly float[] Width={.19f,.29f,.22f,.235f,.265f,.20f,.22f,.34f,.18f};
        static readonly float[] Height={.25f,.29f,.149f,.145f,.265f,.18f,.18f,.16f,.127f};
        int Pick(Hand h,Ray ray,out bool near,out float distance,bool approachOnly=false)
        {
            near=false;distance=3;int id=-1;
            if(Calibrating || spot==3 || paused || trial.Over)return -1;
            float best=1;
            // Small items may touch the finger pads first. Use a stable point
            // inside the pinch, independent of the animated finger curl on grip.
            var pads=xr&&h.Grip?h.Palm+h.Grip.forward*.087f:h.Palm;
            for(int i=0;i<=Wire;i++)
            {
                if(Zone[i]!=spot || i==RadarTarget || i==Socket || i==Hose&&trial.Connected || i==Charge&&!trial.Allowed(i)
                    || i>=Collar&&!trial.Allowed(i))continue;
                Vector3 p=trial.Point(i);
                float diffZ=(h.Palm.z-p.z)*Face(spot).z;
                bool close=xr && diffZ>=-Depth(i)-.139f && diffZ<=.12f;
                bool pinch=xr&&!career.Precise&&Portable(i)&&diffZ<-.039f&&
                    Mathf.Abs(pads.z-p.z)<.174f&&(pads-p).sqrMagnitude<(h.Palm-p).sqrMagnitude;
                if(pinch)close=true;
                if(xr)
                {
                    bool surface=h.CanGrip(i);
                    close=surface||(!DirectOnly&&close&&h.GripInput>.29f);
                    if(DirectOnly&&!approachOnly&&(!surface||i==Safety))continue;
                }
                if(!close && i==Hose)p.z-=Depth(i);
                float z=ray.direction.z;
                float d=z*Face(spot).z>.01f?(p.z-ray.origin.z)/z:-1;
                Vector3 diff=close?(pinch?pads:h.Palm)-p:ray.GetPoint(d)-p;
                if(!close && (d<=0 || d>4.75f))continue;
                float r=i switch {Door=>.235f,Crate=>.41f,StopBar=>.17f,Unit=>.21f,Collar=>.21f,_=>.147f};
                float metric=Mathf.Max(Mathf.Abs(diff.x)/(i<Socket?Width[i]:r),Mathf.Abs(diff.y)/(i<Socket?Height[i]:i==Crate?.26f:i==Door?.137f:r));
                float tolerance=career.Precise?1:close?1.12f:1.07f;
                metric/=tolerance;
                if(metric>=1)
                {
                    if(!close||metric>1.7f)continue;
                    metric=.99f;
                }
                if(close)metric+=Mathf.Min(.027f,h.Skin.Gap(i))*12;
                // Keep the active highlight through tiny boundary crossings. Prefer
                // the nearer part when controls overlap in the same sight line.
                if(close)metric+=Mathf.Abs(diffZ)*.65f-1.22f;
                if(i==h.Hot)metric-=.068f;
                if(metric<best){best=metric;id=i;near=close;distance=Mathf.Max(.035f,d-.067f);}
            }
            return id;
        }
        Vector3 Contact(Hand h,Ray ray,int id)
        {
            if(h.Near)return h.Palm;
            if(ray.direction.z*Face(Zone[id]).z<.02f)return h.Start;
            float depth=Portable(id)?Origin(Zone[id]).z+Rotate(Zone[id],Base(id)).z:id==Hose?Origin(0).z+Rest.z-Depth(id):id==Release?Origin(2).z-.27f:trial.Point(id).z;
            return ray.GetPoint(Mathf.Clamp((depth-ray.origin.z)/ray.direction.z,0,6));
        }
        // Choose one physical axis per grab. A rim follows the hand around the hub.
        // Wrist roll is unwrapped incrementally, including across the 180 degree seam.
        static float RotationInput(Hand h,int id,Vector3 current,Vector3 hub,Vector3 delta)
        {
            float sweep=id==Moisture?HumiditySweep:id==Ignition||id==Collar?90:120;
            float width=id==Ignition||id==Collar?.29f:.46f;
            // Use the physical angle at the rim. Centre-grips and seated ray
            // drags retain a comfortable short reach with the longer humidity dial.
            float drag=delta.x/width*sweep;
            float intent=delta.x/width*(id==Moisture?120:sweep);
            if(h.Grip)
            {
                // Render rotation can be arrested at a surface while the
                // controller keeps turning. Always integrate the tracked wrist.
                Quaternion now=h.RawRotation;
                Quaternion change=now*Quaternion.Inverse(h.Wrist);
                h.Wrist=now;
                float proj=Vector3.Dot(new Vector3(change.x,change.y,change.z),Face(Zone[id]));
                h.Roll-=Mathf.DeltaAngle(0,2*Mathf.Atan2(proj,change.w)*Mathf.Rad2Deg);
            }
            Vector2 offset=Rotate(Zone[id],current-hub);
            float radius=offset.magnitude;
            bool rim=h.GripRadius>.075f && radius>.046f;
            if(rim)
            {
                float angle=Mathf.Atan2(offset.x,offset.y)*Mathf.Rad2Deg;
                if(h.OnRim)h.Turn+=Mathf.DeltaAngle(h.PreviousAngle,angle);
                h.PreviousAngle=angle;
            }
            h.OnRim=rim;
            if(h.Axis==TurnAxis.Undecided)
            {
                // Bias an actual rim contact over tangential drift. With a distant
                // pointer use the projected motion rather than incidental wrist roll.
                float wrist=Mathf.Abs(h.Roll);
                bool orbit=rim && Mathf.Abs(radius-h.GripRadius)<.046f && Mathf.Abs(h.Turn)>4;
                if(h.Near&&(id==Gate||id==Moisture)&&h.GripRadius>.108f)
                {
                    if(!rim||Mathf.Abs(h.Turn)<2.5f)return h.StartValue;
                    h.Axis=TurnAxis.Rim;
                }
                else if(h.Near&&wrist>3.5f)h.Axis=TurnAxis.Wrist;
                else if(h.Near)return h.StartValue;
                else if(orbit && (Mathf.Abs(h.Turn)*1.6f>wrist||!h.Near))h.Axis=TurnAxis.Rim;
                else if(wrist>4 && wrist>Mathf.Abs(intent)*(h.Near?.74f:1.55f))h.Axis=TurnAxis.Wrist;
                else if(Mathf.Abs(intent)>4)h.Axis=TurnAxis.Slide;
                else return h.StartValue;
                h.Displaced=true;
            }
            float degrees=h.Axis==TurnAxis.Rim?h.Turn:h.Axis==TurnAxis.Wrist?h.Roll*(id==Moisture&&!h.Near?2.25f:1):drag;
            float result=h.StartValue+degrees/sweep;
            if(result<0||result>1)
            {
                // Consume overshoot at the stops so reversing responds at once.
                float clipped=Mathf.Clamp01(result);
                h.StartValue+=clipped-result;
                return clipped;
            }
            return result;
        }

        // Suppress small jitter without lag on a deliberate stroke.
        static float Stabilize(Hand h,int id,float amount)
        {
            if(!h.Near || !h.Displaced)return amount;
            float epsilon=Rotary(id)?.004f:.0018f/Mathf.Abs(Range(id));
            if(Mathf.Abs(h.LastInput-amount)<epsilon && amount>0 && amount<1)return h.LastInput;
            h.LastInput=amount;
            return amount;
        }
        // The last hand actually moving across the radar takes priority over a
        // stationary pointer. A held press keeps its feedback on that controller.
        int HoverSite
        {
            get
            {
                var a=hands[0];var b=hands[1];
                if(a.Sector<0)return b.Sector;
                if(b.Sector<0)return a.Sector;
                if(a.Down!=b.Down)return a.Down?a.Sector:b.Sector;
                return b.RadarStamp>=a.RadarStamp?b.Sector:a.Sector;
            }
        }

        // Direct contact is a crossing on the tilted relief, not a dwell timer.
        // Pull the fingertip away before touching a second site. A ray press
        // never repeats if it drifts between names while the trigger is down.
        bool RadarHit(Hand h,Ray ray,bool down,bool pressed,out float distance)
        {
            bool contact=false;
            int last=h.Sector;
            int sector=-1;
            distance=.02f;
            if(xr && h.Glove!=null)
            {
                int finger=h.RadarSite;
                if(h.RadarHeight>(instruments.CloseRadar?.208f:.15f)&&!down&&!h.Confirm)h.RadarReady=true;
                if(finger>=0)
                {
                    sector=finger;
                    bool nearTrigger=h.ConfirmEdge&&h.GripInput<.43f&&h.RadarClearance<=.055f&&
                        h.RadarClearance>=-.035f&&(h.Skin.Tip-h.RawIndex).sqrMagnitude<.0064f;
                    bool physical=h.Pushes(SurfaceId.Radar+finger,.019f)||h.Pushes(SurfaceId.Radar,.012f);
                    if(nearTrigger||physical&&!down&&!h.Confirm&&h.RadarReady&&h.RadarAdvance)
                    {
                        h.RadarReady=false;
                        contact=true;
                    }
                }
            }
            if(sector<0&&!DirectOnly)sector=instruments.HitSector(ray,h.Palm,xr,out distance);
            if(DirectOnly)pressed=false;
            h.Sector=sector;
            if(last!=sector)refresh=0;
            if(sector<0)return false;
            if(pressed||contact||last!=sector)h.RadarStamp=Time.unscaledTime;
            if(pressed||contact)
            {
                h.RadarReady=false;
                bool practice=trial.RadarLesson;
                if(trial.SelectSite(sector))
                {
                    h.Pulse(trial.AimConfirmed?.53f:.29f,.062f);
                    if(practice&&!trial.RadarLesson)
                    {
                        waitingForMap=true;
                        messageUntil=0;
                    }
                    boardDue=refresh=0;
                }
                else h.Pulse(.15f,.026f);
            }
            else if(last!=sector && !down)h.Pulse(.084f,.018f);
            return true;
        }

        void Act(Hand h,Ray ray,bool down)
        {
            bool pressed=down && !h.Down;
            h.Down=down;
            if(xr&&paused)
            {
                h.Hot=h.Sector=h.ShopHover=-1;
                // The menu owns the trigger until it closes. No ray here
                // can hit a machine, even through an empty part of the glass.
                if(AimTablet(h,ray)&&pressed){h.Pulse(.26f,.038f);sounds.Play("press");Choose(h.Button);}
                return;
            }
            if(PracticeMouse(ray,down,pressed))return;
            if(shopHand==h)
            {
                if(!InStore || paused)ResetShop();else HoldSample(h,ray,down);
                return;
            }
            h.Button=h.Held<0&&!DirectOnly?FindButton(ray,out _):-1;
            if(h.Button>=0||paused||spot!=6)h.ShopHover=-1;
            if(!paused&&spot==2&&training==0&&h.Button<0&&h.Held<0&&HandleGlobe(h,ray,down,pressed))return;
            if(!paused&&spot==6&&!Calibrating&&h.Button<0&&h.Held<0&&HandleShop(h,ray,down,pressed))return;
            int id=Pick(h,ray,out bool near,out float distance);
            if(h.Button>=0 && (!near || paused))
            {
                id=-1;
                FindButton(ray,out distance);
            }
            else h.Button=-1;
            if(!paused && h.Held<0 && h.Button<0 && spot==5 && !Calibrating && !trial.Over &&
                !plotting && transition<=0 && trial.Allowed(RadarTarget))
            {
                if(RadarHit(h,ray,down,pressed,out float range))
                {
                    id=-1;distance=range;near=xr&&range<=.021f;
                }
                else if(down)h.RadarReady=false;
            }
            else {h.Sector=-1;h.RadarReady=false;}
            h.Hot=id;
            if(h.Line)
            {
                var q=Quaternion.LookRotation(ray.direction);
                h.Line.SetPositionAndRotation(ray.GetPoint(distance*.5f),q);
                bool visible=!DirectOnly&&(paused||Calibrating||h.Button>=0||h.Sector>=0||down||id>=0);
                if((h.Held>=0?h.Near:near)&&h.Button<0&&!paused)visible=false;
                h.Line.localScale=visible?new Vector3(.0017f,.0017f,distance):Vector3.zero;
                h.Tip.localScale=visible?Vector3.one:Vector3.zero;
                h.Tip.SetPositionAndRotation(ray.GetPoint(Mathf.Max(.008f,distance-.012f)),q);
            }
            if(pressed && h.Button>=0)
            {
                h.Pulse();sounds.Play("press");Choose(h.Button);return;
            }
            if(paused)return;
            if(h.Sector>=0)return;
            if(TouchBeacon(h,ray,pressed&&!DirectOnly))return;
            bool arrived=xr&&near&&id>=0&&h.AcceptContact&&h.CanGrip(id)&&
                id!=Safety&&trial.Allowed(id);
            if((pressed||arrived) && id>=0 && FreeForGrip(h,id,near))
            {
                if(DirectOnly&&(!near||h.GripInput<.48f||id==Safety))return;
                h.GripWindow=0;
                if(!trial.Allowed(id))
                {
                    Notify(!trial.CanMakeWeather&&career.Started&&id==Release?TabletKey+"   /   Vyber misi":trial.Down?"Zkontroluj napájení":!trial.Connected?"Nejprve připoj hadici":trial.Lock<.8f?"Zajisti objímku":"Nejprve otevři ventil");
                    sounds.Play("error");return;
                }
                if(id==Release && !trial.CanPull)return;
                if(Button(id))
                {
                    if(xr&&id==Safety&&!h.Confirm)return;
                    trial.Press(id);
                    if(id==Lamp)lampHand=h;
                    refresh=0;messageUntil=0;h.Pulse(.42f);return;
                }
                if(Portable(id)&&trial.Moving>=0&&trial.Moving!=id)return;
                if(Portable(id)||id==Hose)BeginLift(h,id);
                if(IsDial(id)&&id==trial.Next&&trial.Assisted&&Hints)assistedGrip=id;
                if(near)SampleReach(h.Palm,false);
                h.CarryBlocked=false;
                h.Near=near;h.Held=id;h.Start=Contact(h,ray,id); h.StartValue=trial.Setting(id);
                h.Wrist=h.Grip?h.RawRotation:Quaternion.identity;
                h.LastInput=h.LastTick=h.StartValue;h.Displaced=false;
                h.Axis=TurnAxis.Undecided;h.Turn=h.Roll=0;
                var offset=Rotate(spot,h.Start-trial.Point(id));
                h.GripRadius=((Vector2)offset).magnitude;h.OnRim=h.GripRadius>.075f;
                h.PreviousAngle=Mathf.Atan2(offset.x,offset.y)*Mathf.Rad2Deg;
                h.Pulse(Portable(id)?.18f:Rotary(id)?.21f:id==Release?.32f:.24f);
                sounds.Play("grab");messageUntil=0;refresh=0;
            }
            id=h.Held;
            if(id<0)return;
            Vector3 current=Contact(h,ray,id);
            Vector3 delta=Rotate(Zone[id],current-h.Start);
            int before=trial.Next;
            bool assist=!career.Precise;
            if(Portable(id))
            {
                Vector3 dest=Target(id);
                Vector3 loc=h.PartStart+delta;
                bool canDrop=Detachable(id);
                loc.x=Mathf.Clamp(loc.x,-2.02f,2.02f);loc.y=Mathf.Clamp(loc.y,canDrop?.048f:.55f,2.1f);
                loc.z=h.Near?Mathf.Clamp(loc.z,canDrop?-2.02f:-1f,-.15f):dest.z;
                if(id==Jumper)
                {
                    loc.z=Mathf.Min(loc.z,dest.z);
                    loc=CoilAnchor+Vector3.ClampMagnitude(loc-CoilAnchor,.77f);
                }
                if(DirectOnly&&h.Near)loc=MoveCarried(h,id,loc);
                Vector3 aim=Rotate(spot,current-Origin(spot));
                float radius=assist?(trial.Loose==dest?.255f:.202f):.117f;
                // Leave the part in the hand until the plug actually meets
                // the socket. A small release margin prevents jitter there.
                float tolerance=assist?.36f:.17f;
                if(h.Near)
                {
                    bool seated=trial.Loose==dest;
                    radius=(assist?.081f:.044f)+(seated?.019f:0);
                    tolerance=(assist?.088f:.051f)+(seated?.024f:0);
                }
                bool fit=((Vector2)(loc-dest)).magnitude<radius && Mathf.Abs(loc.z-dest.z)<tolerance ||
                    !h.Near && ((Vector2)(aim-dest)).magnitude<(assist?.184f:.099f);
                if(id==Jumper)
                {
                    float depth=dest.z-loc.z;
                    float sideways=((Vector2)(loc-dest)).magnitude;
                    // The plug sits inside a sprung clip. A touch or an
                    // accidental squeeze cannot disconnect it. A deliberate
                    // withdrawal releases it, with a much smaller return zone.
                    if(trial.Coil)
                    {
                        fit=depth<.073f&&sideways<.114f;
                        if(!fit){trial.IsolateCoils();h.Pulse(.35f,.036f);refresh=0;}
                    }
                    else fit=sideways<(assist?.079f:.047f)&&depth<(h.Near?(assist?.051f:.035f):.08f);
                }
                if(fit && trial.Loose!=dest){h.Pulse(.33f,.033f);sounds.Play("ratchet");refresh=0;}
                if(canDrop&&!fit&&!h.Near&&(loc-h.PartStart).sqrMagnitude>.0025f)
                    loc.z=loc.y<.59f?-1.17f:id==Unit?-.659f:-.47f;
                if(fit)loc=dest;
                TiltPart(h,id,loc,fit);
                trial.Loose=loc;
                if(!down)ReleasePart(h,id,fit);
            }
            else if(id==Hose)
            {
                Vector3 p=h.PartStart+delta;
                // Keep the visible handle under the cursor. The contact patch is larger than the pipe.
                if(!h.Near)
                {
                    p.z=Rest.z;
                    var aim=current-trial.Point(Socket);
                    if(aim.x*aim.x+aim.y*aim.y<.03f) p=Port;
                }
                p.x=Mathf.Clamp(p.x,-1.47f,.15f);p.y=Mathf.Clamp(p.y,.62f,1.9f);
                p.z=h.Near?Mathf.Clamp(p.z,-1f,-.1f):Rest.z;
                if(DirectOnly&&h.Near)p=MoveCarried(h,id,p);
                float radius=assist?(trial.Nozzle==Port?.295f:.24f):.13f;
                float tolerance=assist?.38f:.17f;
                if(h.Near)
                {
                    radius=(assist?.102f:.061f)+(trial.Nozzle==Port?.022f:0);
                    tolerance=(assist?.117f:.066f)+(trial.Nozzle==Port?.026f:0);
                }
                bool dock=(new Vector2(p.x-Port.x,p.y-Port.y)).sqrMagnitude<radius*radius && Mathf.Abs(p.z-Port.z)<tolerance;
                if(dock && trial.Nozzle!=Port)h.Pulse(.4f);
                trial.Nozzle=dock?Port:p;
                if(!down)
                {
                    trial.Attach(dock);if(dock)h.Pulse(.65f);else Notify("Pusť koncovku v modrém kruhu");
                }
            }
            else
            {
                float amount;
                if(Rotary(id))amount=RotationInput(h,id,current,trial.Point(id),delta);
                else
                {
                    if(Mathf.Abs(delta.y)>.009f)h.Displaced=true;
                    amount=h.StartValue+delta.y/Range(id);
                    if(h.Near && h.Displaced && (amount<0||amount>1))
                    {
                        h.StartValue+=Mathf.Clamp01(amount)-amount;
                        amount=Mathf.Clamp01(amount);
                    }
                }
                // A trigger click, tracking noise or a stationary hold must never
                // turn a key or move a mechanical actuator.
                if(!h.Displaced)
                {
                    if(!down)
                    {
                        h.Held=-1;h.Near=false;refresh=0;h.Pulse(.08f);
                    }
                    return;
                }
                float last=trial.Setting(id);
                bool coached=IsDial(id)&&assistedGrip==id&&trial.Guided&&trial.Assisted&&Hints;
                bool onTarget=coached&&InBand(id);
                bool atDetent=trial.ReadyToRelease(id);
                int beforeRelease=trial.Sim.Changes;
                bool stopping=trial.StoppedAtCatch;
                trial.Change(id,Stabilize(h,id,amount));
                float v=trial.Setting(id);
                bool ready=trial.ReadyToRelease(id);
                // One impulse per event. Subtle ticks must not mask a committed stroke.
                if(coached&&!onTarget&&InBand(id))
                {
                    h.LastTick=v;h.Pulse(.35f,.047f);sounds.Play("aim");refresh=0;
                }
                else if(id==Release&&beforeRelease!=trial.Sim.Changes)
                {
                    StartDischarge(h);refresh=0;
                }
                else if(id==StopBar&&!stopping&&trial.StoppedAtCatch)
                {
                    h.Pulse(.63f,.072f);refresh=0;
                }
                else if(!atDetent&&ready&&id==Release&&trial.ReleaseBlocked)
                {
                    h.LastTick=v;h.Pulse(.17f,.033f);refresh=0;
                }
                else if(!atDetent&&ready&&id!=Release&&id!=StopBar)
                {
                    h.LastTick=v;h.Pulse(id==Pump?.57f:.45f,.052f);
                    if(id==Pump)sounds.Play("pump");
                }
                else if(id==Release&&v>last && v-h.LastTick>.12f && !ready)
                {
                    h.LastTick=v;h.Pulse(.085f+v*.31f,.026f);
                }
                else if(id==Moisture && (v==0||v==1) && v!=last)
                {
                    h.LastTick=v;h.Pulse(.5f,.054f);sounds.Play("latch");
                }
                else if(id!=Pump && Mathf.Abs(v-h.LastTick)>(id==Moisture?.095f:id==Blower?.08f:.145f))
                {
                    h.LastTick=v;h.Pulse(id==Gate?.23f:id==Blower?.27f:id==Moisture?.17f:.12f,.023f);
                    sounds.Play(id==Gate || id==Moisture?"valve":id==Mist?"chain":"ratchet");
                }
                if(!down)
                {
                    trial.Drop(id);
                    if(id==Heat||id==Mist||id==Moisture||id==Blower||id==Charge||id==Gate&&ready)
                        sounds.Play("latch");
                }
            }
            if(before!=trial.Next)refresh=0;
            if(!down) { h.Held=-1; h.Near=false;refresh=0; }
        }
    }
}
