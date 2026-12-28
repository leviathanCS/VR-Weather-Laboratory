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
            public bool Active,Down,Near,Turned,TrackedTrigger,TrackedGrip;
            public int Held=-1,Hot=-1,Button=-1;
            public Vector3 Palm,Start;
            public bool OnRim,Contact,Displaced,WaitRelease;
            public TurnAxis Axis;
            public float Roll,LastInput;
            public float GripRadius;
            public int Sector=-1;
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
                h.Show(false);
            }
        }
        void DropAll(bool keepCounter=false)
        {
            if(!keepCounter)ResetShop();
            CancelArc();
            if(trial!=null)trial.Moving=-1;
            if(hands==null)return;
            foreach(var h in hands)
            {
                if(h.Held>=0){trial?.CancelGrip(h.Held);h.WaitRelease=true;}
                h.Near=false;
                h.Held=h.Hot=h.Button=h.Sector=-1;
            }
        }
        void Poll(float dt)
        {
            if(xr)
            {
                ReadController(hands[0],XRController.leftHand,true,dt);
                if(destination<0)ReadController(hands[1],XRController.rightHand,false,dt);
                return;
            }
            var k=Keyboard.current;
            if(k!=null&&!ControllerLessonActive)
            {
                if(k.mKey.wasPressedThisFrame)OpenPage(paused?-1:6);
                if(k.fKey.wasPressedThisFrame&&!paused)NextClue();
                if(k.tKey.wasPressedThisFrame)OpenPage(paused?-1:Home);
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
                if(h==shopHand)ResetShop();
                h.ShopHover=-1;
                if(h==padHand){padHand=null;holdPad=false;FitGuide();}
                if(plotting&&left!=career.LeftHand)CancelArc();
                if(h.Held>=0){trial.CancelGrip(h.Held);h.WaitRelease=true;}
                h.Near=false;
                h.Held=h.Hot=h.Button=h.Sector=-1; h.Contact=h.Down=false;return;
            }
            h.Palm=rig.TransformPoint(d.devicePosition.ReadValue());
            h.Grip.SetPositionAndRotation(h.Palm,rig.rotation*d.deviceRotation.ReadValue());
            var aimRot=d.TryGetChildControl<QuaternionControl>("pointerRotation");
            var aimPos=d.TryGetChildControl<Vector3Control>("pointerPosition");
            var vector=rig.rotation*(aimRot!=null?aimRot.ReadValue():d.deviceRotation.ReadValue())*Vector3.forward;
            var origin=aimPos==null?h.Palm:rig.TransformPoint(aimPos.ReadValue());
            if(ControllerLessonActive){ReadLessonController(h,d,left,new Ray(origin,vector));return;}
            if(d.TryGetChildControl<ButtonControl>("menuButton")?.wasPressedThisFrame==true){OpenPage(paused&&page==0?-1:0);return;}
            if(d.TryGetChildControl<ButtonControl>("secondaryButton")?.wasPressedThisFrame==true){OpenPage(paused?-1:Home);return;}
            if(d.TryGetChildControl<ButtonControl>("primaryButton")?.wasPressedThisFrame==true)
            {
                if(left!=career.LeftHand)OpenPage(paused&&page==6?-1:6);
                else if(!paused)QuickApproach();
                else if(page==6)OpenPage(-1);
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
                    FitGuide();
                    h.Turned=true;
                }
            }
            float trigger=d.TryGetChildControl<AxisControl>("trigger")?.ReadValue()??0;
            float grip=d.TryGetChildControl<AxisControl>("grip")?.ReadValue()??0;
            h.Glove?.Pose(grip,trigger,trial,WatchText,h.Near?h.Held:-1);
            h.Glove?.LightWatch(Eye.transform);
            if(h.WaitRelease)
            {
                if(Mathf.Max(grip,trigger)>.29f)
                {
                    h.Line.localScale=h.Tip.localScale=Vector3.zero;return;
                }
                h.WaitRelease=h.Down=false;
            }
            if(TouchScreen(h,grip,trigger))return;
            h.TrackedTrigger|=trigger>.55f; h.TrackedGrip|=grip>.5f;
            var aim=new Ray(origin,vector);
            if(movement&&!GlobeTarget(h)&&!career.Smooth&&PointFloor(h,stick,aim,trigger>.5f||grip>.5f))return;
            Act(h,aim,Mathf.Max(grip,trigger)>(h.Down?.29f:.56f));
            // Keep the glove on the face of solid controls. The tracked palm and
            // pointer stay untouched, even when the real hand pushes past the panel.
            int contact=h.Held>=0?(h.Near?h.Held:-1):h.Hot;
            if(!paused && contact>=0 && !Portable(contact) && contact!=Hose && contact!=Pad)
            {
                var face=Face(Zone[contact]);
                Vector3 gap=h.Palm-trial.Point(contact);
                float depth=Vector3.Dot(gap,face);
                float penetration=depth+.034f;
                if(penetration>0 && (h.Near||depth<.121f&&gap.sqrMagnitude<.106f))
                    h.Grip.position=h.Palm-face*Mathf.Min(.16f,penetration);
            }
        }

        // The nozzle's contact face is 16 cm forward of the bracket.
        static float Depth(int id)=>id switch {Hose=>.164f,Socket=>.06f, Gate=>.036f,Moisture=>.036f,_=>.05f};
        static readonly float[] Width={.19f,.29f,.22f,.235f,.265f,.20f,.22f,.34f,.18f};
        static readonly float[] Height={.25f,.29f,.149f,.145f,.265f,.18f,.18f,.16f,.127f};
        int Pick(Hand h,Ray ray,out bool near,out float distance)
        {
            near=false;distance=3;int id=-1;
            if(Calibrating || spot==3 || paused)return -1;
            float best=1;
            for(int i=trial.Over?Pad:0;i<=Pad;i++)
            {
                if(Zone[i]!=spot || i==Socket || i==Hose&&trial.Connected || i==Charge&&!trial.Allowed(i)
                    || i>=Collar&&!trial.Allowed(i) || i==Pad&&training>0)continue;
                Vector3 p=trial.Point(i);
                float diffZ=(h.Palm.z-p.z)*Face(spot).z;
                bool close=xr && diffZ>=-Depth(i)-.139f && diffZ<=.12f;
                if(!close && i==Hose)p.z-=Depth(i);
                float z=ray.direction.z;
                float d=z*Face(spot).z>.01f?(p.z-ray.origin.z)/z:-1;
                Vector3 diff=close?h.Palm-p:ray.GetPoint(d)-p;
                if(!close && (d<=0 || d>4.75f))continue;
                float r=i switch {Wheel=>.325f,Door=>.43f,Crate=>.41f,StopBar=>.17f,Unit=>.21f,Pad=>.19f,Collar=>.21f,_=>.147f};
                float metric=Mathf.Max(Mathf.Abs(diff.x)/(i<Socket?Width[i]:r),Mathf.Abs(diff.y)/(i<Socket?Height[i]:i==Crate?.26f:r));
                float tolerance=career.Precise?1:close?1.12f:1.07f;
                metric/=tolerance;
                if(metric>=1)continue;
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
            float sweep=id==Wheel?260:id==Ignition||id==Collar?90:120;
            float width=id==Wheel?.74f:id==Ignition||id==Collar?.29f:.46f;
            float drag=delta.x/width*sweep;
            if(h.Grip)
            {
                Quaternion now=h.Grip.rotation;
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
                if(orbit && (Mathf.Abs(h.Turn)*1.6f>wrist||!h.Near))h.Axis=TurnAxis.Rim;
                else if(wrist>4 && wrist>Mathf.Abs(drag)*(h.Near?.74f:1.55f))h.Axis=TurnAxis.Wrist;
                else if(Mathf.Abs(drag)>4)h.Axis=TurnAxis.Slide;
                else return h.StartValue;
                h.Displaced=true;
            }
            float degrees=h.Axis==TurnAxis.Rim?h.Turn:h.Axis==TurnAxis.Wrist?h.Roll:drag;
            return h.StartValue+degrees/sweep;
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
        void Act(Hand h,Ray ray,bool down)
        {
            bool pressed=down && !h.Down;
            h.Down=down;
            if(shopHand==h)
            {
                if(!InStore || paused)ResetShop();else HoldSample(h,ray,down);
                return;
            }
            h.Button=h.Held<0?FindButton(ray,out _):-1;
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
            h.Sector=-1;
            if(!paused&&h.Held<0&&h.Button<0&&!Calibrating&&!trial.Over)
            {
                if(spot==5&&!trial.Down)
                {
                    h.Sector=instruments.HitSector(ray,h.Palm,xr,out float range);
                    if(h.Sector>=0 && (!near||id<0)){id=-1;distance=range;}
                    else h.Sector=-1;
                }
                if(spot==2&&id<0&&fieldKit.LiftHit(ray,h.Palm,xr,out float liftDist))
                {h.Button=91;distance=liftDist;}
            }
            h.Hot=id;
            if(h.Line)
            {
                var q=Quaternion.LookRotation(ray.direction);
                h.Line.SetPositionAndRotation(ray.GetPoint(distance*.5f),q);
                bool visible=paused||Calibrating||h.Button>=0||h.Sector>=0||down||id>=0;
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
            if(pressed && h.Sector>=0&&!Held(Wheel))
            {
                h.Pulse(.12f);Notify(trial.Site(h.Sector)+"   /   Otoč volantem");return;
            }
            if(TouchBeacon(h,ray,pressed))return;
            if(pressed && id>=0 && !Held(id))
            {
                if(!trial.Allowed(id))
                {
                    Notify(trial.Free&&career.Started&&id==Release?TabletKey+"   /   Vyber misi":trial.Down?"Zkontroluj napájení":!trial.Connected?"Nejprve připoj hadici":trial.Lock<.8f?"Zajisti objímku":"Nejprve otevři ventil");
                    sounds.Play("error");return;
                }
                if(id==Release && !trial.CanPull)return;
                if(Button(id))
                {
                    if(id==Pad){OpenPage(Home);if(xr&&paused){padHand=h;holdPad=near;FollowPad(h);}}
                    else
                    {
                        trial.Press(id);
                        if(id==Lamp)lampHand=h;
                    }
                    refresh=0;messageUntil=0;h.Pulse(.42f);return;
                }
                if(Portable(id))
                {
                    if(trial.Moving>=0)return;
                    trial.Loose=trial.Local(id);trial.Moving=id;
                }
                if(id==Wheel)trial.BeginSteering();
                h.Near=near;h.Held=id;h.Start=Contact(h,ray,id); h.StartValue=trial.Setting(id);
                h.Wrist=h.Grip?h.Grip.rotation:Quaternion.identity;
                h.LastInput=h.LastTick=h.StartValue;h.Displaced=false;
                h.Axis=TurnAxis.Undecided;h.Turn=h.Roll=0;
                var offset=Rotate(spot,h.Start-trial.Point(id));
                h.GripRadius=((Vector2)offset).magnitude;h.OnRim=h.GripRadius>.075f;
                h.PreviousAngle=Mathf.Atan2(offset.x,offset.y)*Mathf.Rad2Deg;
                h.Pulse();sounds.Play("grab");messageUntil=0;refresh=0;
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
                Vector3 loc=Base(id)+delta;
                loc.x=Mathf.Clamp(loc.x,-1.7f,1.7f);loc.y=Mathf.Clamp(loc.y,.55f,2.1f);
                loc.z=h.Near?Mathf.Clamp(loc.z,-1f,-.15f):dest.z;
                Vector3 aim=Rotate(spot,current-Origin(spot));
                float radius=assist?(trial.Loose==dest?.255f:.202f):.117f;
                bool fit=((Vector2)(loc-dest)).magnitude<radius && Mathf.Abs(loc.z-dest.z)<(assist?.36f:.17f) ||
                    !h.Near && ((Vector2)(aim-dest)).magnitude<(assist?.184f:.099f);
                if(fit && trial.Loose!=dest)h.Pulse(.4f);
                trial.Loose=fit?dest:loc;
                if(!down){trial.Fit(id,fit);if(!fit)Notify("Pusť součástku v modrém kruhu");}
            }
            else if(id==Hose)
            {
                Vector3 p=Rest+delta;
                // Keep the visible handle under the cursor. The contact patch is larger than the pipe.
                if(!h.Near)
                {
                    p.z=Rest.z;
                    var aim=current-trial.Point(Socket);
                    if(aim.x*aim.x+aim.y*aim.y<.03f) p=Port;
                }
                p.x=Mathf.Clamp(p.x,-1.47f,.15f);p.y=Mathf.Clamp(p.y,.62f,1.9f);
                p.z=h.Near?Mathf.Clamp(p.z,-1f,-.1f):Rest.z;
                float radius=assist?(trial.Nozzle==Port?.295f:.24f):.13f;
                bool dock=(new Vector2(p.x-Port.x,p.y-Port.y)).sqrMagnitude<radius*radius && Mathf.Abs(p.z-Port.z)<(assist?.38f:.17f);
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
                }
                // A trigger click, tracking noise or a stationary hold must never
                // select a sector, turn a key or move an actuator.
                if(!h.Displaced)
                {
                    if(!down)
                    {
                        if(id==Wheel)trial.CancelGrip(id);
                        h.Held=-1;h.Near=false;refresh=0;h.Pulse(.08f);
                    }
                    return;
                }
                float last=trial.Setting(id);
                bool atDetent=trial.ReadyToRelease(id);
                trial.Change(id,Stabilize(h,id,amount));
                float v=trial.Setting(id);
                bool ready=trial.ReadyToRelease(id);
                // One impulse per event. Subtle ticks must not mask a committed stroke.
                if(!atDetent&&ready)
                {
                    h.LastTick=v;h.Pulse(id==Pump?.57f:.45f,.052f);
                    if(id==Pump)sounds.Play("pump");
                }
                else if(id==Wheel)
                {
                    if(Mathf.RoundToInt(v*5)!=Mathf.RoundToInt(last*5))
                    {h.Pulse(trial.Assisted&&trial.Sky.Target==trial.GoalSite?.52f:.24f,.036f);sounds.Play("ratchet");refresh=0;}
                }
                else if(id!=Pump && Mathf.Abs(v-h.LastTick)>(id==Blower?.08f:.145f))
                {
                    h.LastTick=v;h.Pulse(id==Gate?.23f:id==Blower?.27f:.12f,.023f);
                    sounds.Play(id==Gate || id==Moisture?"valve":id==Mist?"chain":"ratchet");
                }
                if(!down)
                {
                    bool practice=trial.RadarLesson;
                    trial.Drop(id);
                    if(id==Wheel&&trial.AimConfirmed)
                    {
                        h.Pulse(.52f,.065f);
                        if(practice&&!trial.RadarLesson)
                        {
                            waitingForMap=true;
                            boardDue=refresh=messageUntil=0;
                        }
                    }
                    if(id==Heat||id==Mist||id==Moisture||id==Blower||id==Charge||id==Gate&&ready)
                        sounds.Play("latch");
                }
            }
            if(before!=trial.Next) { if(Portable(id))h.Pulse(.38f);refresh=0; }
            if(!down) { h.Held=-1; h.Near=false;refresh=0; }
        }
    }
}
