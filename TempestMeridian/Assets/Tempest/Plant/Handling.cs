using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.XR;
using static Tempest.RainTrial;

namespace Tempest
{
    public sealed partial class Station
    {
        sealed class Hand
        {
            public bool Active,Down,Near,Turned,TrackedTrigger,TrackedGrip;
            public int Held=-1,Hot=-1,Button=-1;
            public Vector3 Palm,Start;
            public bool Arc,AutoPump,Contact;
            public float GrabTime,Travelled,Seated;
            public int Sector=-1;
            public Quaternion Wrist;
            public float PreviousAngle,Turn;
            public float StartValue,LastTick;
            public XRController Device;
            public Transform Line,Tip,Grip;
            public Gloves Glove;
            public void Pulse(float strength=.24f)
            {
                if(Device is XRControllerWithRumble controller)controller.SendImpulse(strength,.045f);
            }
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
            hands=new[]{new Hand(),new Hand()};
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
        void DropAll()
        {
            CancelArc();
            if(trial!=null)trial.Moving=-1;
            if(hands==null)return;
            foreach(var h in hands)
            {
                if(h.Held==Hose && !trial.Connected)trial.Nozzle=Rest;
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
            if(k!=null)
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
                    if(k.digit7Key.wasPressedThisFrame)Travel(6);
                    if(k.spaceKey.wasPressedThisFrame)Travel(Recommended());
                    if(k.rKey.wasPressedThisFrame)Travel(spot);
                    if(transition>0)return;
                    var move=new Vector2(k.dKey.ReadValue()-k.aKey.ReadValue(),k.wKey.ReadValue()-k.sKey.ReadValue());
                    Walk(move,dt);
                }
            }
            var mouse=Mouse.current;
            if(mouse==null)return;
            if(!paused && mouse.rightButton.isPressed && hands[1].Held<0)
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
                if(h==padHand){padHand=null;holdPad=false;FitGuide();}
                if(plotting&&left!=career.LeftHand)CancelArc();
                if(h.Held==Hose)trial.Nozzle=Rest;
                if(h.Held==trial.Moving)trial.Moving=-1;
                h.Held=h.Hot=h.Button=h.Sector=-1; h.Contact=h.Down=false;return;
            }
            h.Palm=rig.TransformPoint(d.devicePosition.ReadValue());
            h.Grip.SetPositionAndRotation(h.Palm,rig.rotation*d.deviceRotation.ReadValue());
            var aimRot=d.TryGetChildControl<QuaternionControl>("pointerRotation");
            var aimPos=d.TryGetChildControl<Vector3Control>("pointerPosition");
            var vector=rig.rotation*(aimRot!=null?aimRot.ReadValue():d.deviceRotation.ReadValue())*Vector3.forward;
            var origin=aimPos==null?h.Palm:rig.TransformPoint(aimPos.ReadValue());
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
            bool movement=left!=career.LeftHand;
            if(!GlobeTarget(h) && movement && career.Smooth && stick.sqrMagnitude>.08f && !Held(Hose))Walk(stick,dt);
            if(!movement && !paused&&!GlobeTarget(h))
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
            h.Glove?.Pose(grip,trigger,trial,WatchText);
            h.Glove?.LightWatch(Eye.transform);
            if(TouchScreen(h,grip,trigger))return;
            h.TrackedTrigger|=trigger>.55f; h.TrackedGrip|=grip>.5f;
            var aim=new Ray(origin,vector);
            if(movement&&!GlobeTarget(h)&&!career.Smooth&&PointFloor(h,stick,aim,trigger>.5f||grip>.5f))return;
            Act(h,aim,Mathf.Max(grip,trigger)>(h.Down?.29f:.56f));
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
                if(close)metric-=1;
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
        static bool Seat(Hand h,bool touching)
        {
            if(!touching){h.Seated=-1;return false;}
            if(h.Seated<0)h.Seated=Time.unscaledTime;
            return Time.unscaledTime-h.Seated>=.24f;
        }
        void Act(Hand h,Ray ray,bool down)
        {
            bool pressed=down && !h.Down;
            h.Down=down;
            h.Button=h.Held<0?FindButton(ray,out _):-1;
            if(!paused&&spot==2&&training==0&&h.Button<0&&h.Held<0&&HandleGlobe(h,ray,down,pressed))return;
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
                if(near&&h.Button<0&&!paused)visible=false;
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
                trial.Change(Wheel,h.Sector*.2f);trial.Drop(Wheel);
                h.Pulse(.38f);Notify("Zaměřeno   /   "+trial.Site(h.Sector));return;
            }
            if(TouchBeacon(h,ray,pressed))return;
            if(pressed && id>=0 && !Held(id))
            {
                if(!trial.Allowed(id))
                {
                    Notify(trial.Down?"Zkontroluj napájení":!trial.Connected?"Nejprve připoj hadici":trial.Lock<.8f?"Zajisti objímku":"Nejprve otevři ventil");
                    sounds.Play("error");return;
                }
                if(id==Release && !trial.CanPull)return;
                if(Button(id))
                {
                    if(id==Pad){OpenPage(Home);if(xr){padHand=h;holdPad=near;FollowPad(h);}}
                    else trial.Press(id);
                    refresh=0;messageUntil=0;h.Pulse(.42f);return;
                }
                if(Portable(id))
                {
                    if(trial.Moving>=0)return;
                    trial.Loose=trial.Local(id);trial.Moving=id;
                }
                h.Near=near;h.Held=id;h.Start=Contact(h,ray,id); h.StartValue=trial.Setting(id);
                h.Wrist=h.Grip?h.Grip.rotation:Quaternion.identity;
                h.LastTick=h.StartValue;h.GrabTime=Time.unscaledTime;h.Travelled=0;h.Seated=-1;h.AutoPump=false;
                h.Arc=false;h.Turn=0;
                var offset=Rotate(spot,h.Start-trial.Point(id));
                h.PreviousAngle=Mathf.Atan2(offset.x,offset.y)*Mathf.Rad2Deg;
                h.Pulse();sounds.Play("grab");messageUntil=0;refresh=0;
            }
            id=h.Held;
            if(id<0)return;
            Vector3 current=Contact(h,ray,id);
            Vector3 delta=Rotate(Zone[id],current-h.Start);
            int before=trial.Next;
            bool assist=!career.Precise;
            h.Travelled=Mathf.Max(h.Travelled,delta.magnitude);
            float duration=Time.unscaledTime-h.GrabTime;
            bool tap=assist&&!down&&duration<.48f&&h.Travelled<.047f;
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
                if(assist&&Seat(h,fit))down=false;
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
                if(assist&&Seat(h,dock))down=false;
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
                if(Rotary(id))
                {
                    float roll=0;
                    if(h.Near && h.Grip)
                    {
                        Quaternion diff=h.Grip.rotation*Quaternion.Inverse(h.Wrist);
                        Vector3 axis=Face(Zone[id]);
                        roll=-Mathf.DeltaAngle(0,2*Mathf.Atan2(Vector3.Dot(new Vector3(diff.x,diff.y,diff.z),axis),diff.w)*Mathf.Rad2Deg)/115;
                    }
                    Vector2 offset=Rotate(spot,current-trial.Point(id));
                    float radius=((Vector2)(h.Start-trial.Point(id))).magnitude;
                    // Accept a circular turn on the rim as well as an accessible straight drag.
                    if(!h.Near && radius>.105f && offset.magnitude>.075f)
                    {
                        float angle=Mathf.Atan2(offset.x,offset.y)*Mathf.Rad2Deg;
                        h.Turn+=Mathf.DeltaAngle(h.PreviousAngle,angle);
                        h.PreviousAngle=angle;
                        if(Mathf.Abs(h.Turn)>13 && Mathf.Abs(offset.magnitude-radius)<.033f &&
                            Mathf.Abs(delta.y)>.022f)h.Arc=true;
                    }
                    float turns=id==Wheel?260:id==Ignition||id==Collar?80:120;
                    float width=id==Wheel?.74f:id==Ignition||id==Collar?.29f:.46f;
                    amount=h.StartValue+(h.Arc?h.Turn/turns:delta.x/width)+roll;
                    if(id==Gate)
                    {
                        float smooth=Mathf.Clamp01(amount);
                        amount=smooth-.016f*Mathf.Sin(12*Mathf.PI*smooth);
                    }
                }
                else amount=h.StartValue+delta.y/Range(id);
                if(tap&&(id==Gate||id==Collar||id==Ignition))amount=id==Gate&&h.StartValue>=.8f?0:1;
                if(id==Pump&&assist)
                {
                    if(h.Travelled<.054f&&duration>.21f)h.AutoPump=true;
                    if(h.AutoPump)amount=.5f-.5f*Mathf.Cos((duration-.21f)*8.55f);
                    else if(tap)amount=1;
                }
                if(assist&&id>=Heat&&id<=Mist)
                {
                    float notch=Mathf.Round(amount*10)*.1f;
                    if(Mathf.Abs(notch-amount)<.011f)amount=notch;
                }
                float last=trial.Setting(id);
                trial.Change(id,amount);
                float v=trial.Setting(id);
                if(id==Pump && last<.72f && v>=.72f){sounds.Play("pump");h.Pulse(.57f);}
                if(Mathf.Abs(v-h.LastTick)>(id==Blower?.08f:.145f))
                {
                    h.LastTick=v;h.Pulse(id==Gate?.23f:id==Blower?.32f:.12f);
                    if(id!=Pump)sounds.Play(id==Gate || id==Moisture?"valve":id==Mist?"chain":"ratchet");
                }
                if(!down)
                {
                    trial.Drop(id);
                    if(id==Release && trial.Lever>.65f)sounds.Play("lever");
                    else if(id!=Pump)sounds.Play("latch");
                }
            }
            if(before!=trial.Next) { h.Pulse(.38f);refresh=0; }
            if(!down) { h.Held=-1; h.Near=false;refresh=0; }
        }
    }
}
