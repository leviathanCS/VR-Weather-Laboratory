using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.OpenXR.Features.Interactions;
using static Tempest.RainTrial;

namespace Tempest
{
    sealed partial class TouchSpace
    {
        public string DebugBodies(HandCollision skin)
        {
            var list=new System.Collections.Generic.List<TouchShape>();
            string trace="";
            var p=skin.Position;
            foreach(var body in bodies)
            {
                list.Clear();
                body.Collect(stamp,p-Vector3.one*.2f,p+Vector3.one*.2f,list);
                float best=.001f;
                int probe=-1;
                Vector3 location=Vector3.zero;
                for(int j=0;j<skin.ProbeCount;j++)
                {
                    Vector3 centre=skin.Centre(j);
                    foreach(var shape in list)
                    {
                        if(!shape.Near(centre,skin.Radius(j)+best))continue;
                        float depth=shape.Distance(centre,out _)-skin.Radius(j);
                        if(depth<best){best=depth;probe=j;location=shape.C;}
                    }
                }
                if(probe>=0)trace+=$" {body.Root.name} [{probe}] {best:F4} @ {location:F2}";
            }
            return trace;
        }
    }
    // Only the isolated player compiles this file. Feed real controller layouts
    // through ReadController, simulate the machines and resolve the final pose.
    public sealed partial class Station
    {
        IEnumerator CheckSolids()
        {
            enabled=false;
            if(hands!=null)foreach(var old in hands)old.Show(false);
            training=0;paused=false;xr=true;
            career=new Career{Started=true,RadarTrained=true,RepairTrained=true};
            Hands();
            Begin(false,0,0);
            hud.gameObject.SetActive(false);
            OnApplicationFocus(true);
            InputSystem.RegisterLayout<UnityEngine.XR.OpenXR.Input.HapticControl>("Haptic");
            InputSystem.RegisterLayout<UnityEngine.XR.OpenXR.Input.PoseControl>("Pose");
            InputSystem.RegisterLayout<OculusTouchControllerProfile.OculusTouchController>();
            InputSystem.RegisterLayout<MetaQuestTouchPlusControllerProfile.QuestTouchPlusController>();
            var l=InputSystem.AddDevice<OculusTouchControllerProfile.OculusTouchController>();
            var r=InputSystem.AddDevice<MetaQuestTouchPlusControllerProfile.QuestTouchPlusController>();
            InputSystem.SetDeviceUsage(l,CommonUsages.LeftHand);
            InputSystem.SetDeviceUsage(r,CommonUsages.RightHand);
            var h=hands[1];
            float frame=1f/72;
            float peak=0;
            int samplesChecked=0;
            bool quickPreview=Array.IndexOf(Environment.GetCommandLineArgs(),"-quickProbe")>=0;
            void At(int zone,Vector3 centre,float reach=.60f)
            {
                DropAll();
                foreach(var hand in hands)
                {
                    hand.Show(false);hand.Skin.Reset();hand.ClearFinger();
                    hand.WaitRelease=hand.Down=hand.Contact=false;hand.CancelFeedback();
                }
                spot=zone;aligned=true;transition=0;destination=-1;paused=false;
                Vector3 face=Face(zone);
                var eye=centre-face*reach+Vector3.up*.235f;
                Eye.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(centre-eye));
                Eye.fieldOfView=73;
                FitGuide();Draw(.05f);Surfaces.Refresh();
            }
            void Input(int index,Vector3 p,Quaternion q,float grip=0,float trigger=0,Vector3? aim=null,bool secondary=false)
            {
                XRController d=index==1?(XRController)r:l;
                using(StateEvent.From(d,out var evt))
                {
                    d["isTracked"].WriteValueIntoEvent(1f,evt);
                    d["trackingState"].WriteValueIntoEvent(3,evt);
                    d["devicePosition"].WriteValueIntoEvent(rig.InverseTransformPoint(p),evt);
                    d["deviceRotation"].WriteValueIntoEvent(Quaternion.Inverse(rig.rotation)*q,evt);
                    d["pointerPosition"].WriteValueIntoEvent(rig.InverseTransformPoint(p),evt);
                    var pointer=aim.HasValue?Quaternion.LookRotation(aim.Value-p):q;
                    d["pointerRotation"].WriteValueIntoEvent(Quaternion.Inverse(rig.rotation)*pointer,evt);
                    d["secondaryButton"].WriteValueIntoEvent(secondary?1f:0f,evt);
                    d["trigger"].WriteValueIntoEvent(trigger,evt);
                    d["grip"].WriteValueIntoEvent(grip,evt);
                    InputState.Change(d,evt);
                }
                Surfaces.Refresh();
                ReadController(hands[index],d,index==0,frame);
                if(!paused)trial.Tick(frame,Held(Pump),Held(Release));
                Draw(frame);FinishHands(frame);
                var skin=hands[index].Skin;
                if(skin.Overlap>Mathf.Max(.0008f,peak))Debug.Log($"SQUEEZE frame {samplesChecked} part {hands[index].Held} offset {(skin.Position-p):F3} worst {skin.Overlap:F4} against {Surfaces.DebugBodies(skin)}");
                if(!quickPreview||samplesChecked%13==0||skin.Overlap>.0002f)
                    CheckVertices(hands[index],"motion "+samplesChecked+" part "+hands[index].Held);
                peak=Mathf.Max(peak,skin.Overlap);samplesChecked++;
            }
            void Pose(Vector3 p,float grip=0,float trigger=0)=>Input(1,p,Quaternion.LookRotation(Face(spot)),grip,trigger);
            void Trace(string label)
            {
                var s=h.Skin;
                CheckVertices(h,label);
                Debug.Log($"PROBE {label} raw {h.Palm:F3} pose {h.Grip.position:F3} hot {h.Hot} held {h.Held} near {s.Closest} gap {s.Minimum:F4} mask {s.Fingers} limit {s.Limited} over {s.Overlap:F4} tip {h.Glove.Point:F3}");
            }
            try
            {
                Require(DirectOnly&&Surfaces.Count>500,"contact map on and pointer off by default");
                trial.Armed=trial.Uncovered=true;trial.SelectSite(0);
                trial.Change(Heat,.65f);trial.Change(Moisture,.75f);trial.Change(Mist,.75f);
                var bar=trial.Point(Release);var front=Vector3.forward;var up=Vector3.up;var side=Vector3.right;
                At(2,bar);
                var distant=bar-front*.51f;
                Input(1,distant,Quaternion.identity,0,1,bar);
                Input(1,distant-.41f*up,Quaternion.identity,0,1,bar-.41f*up);
                Pose(distant);
                Require(!trial.Sim.Applied&&trial.Lever==0&&h.Held<0&&h.Line.localScale==Vector3.zero,
                    "no distant trigger or visible beam on a new VR profile");
                Input(1,distant,Quaternion.identity,1,0,bar);
                Require(h.Held<0,"grip in the air cannot acquire physical hardware");
                Pose(distant);
                Vector3 start=bar+side*.096f+up*.038f-front*.093f;
                // Squeezing early must catch only the last few centimetres.
                var helped=start;
                for(int i=38;i>=0;i--)
                {
                    helped=start-front*(i*.004f);
                    Pose(helped);
                    if(h.Skin.Gap(Release)<.021f)break;
                }
                float offeredGap=h.Skin.Gap(Release);
                Require(offeredGap>.011f&&offeredGap<=.022f&&h.Held<0,"hover in the magnetic zone does not take the lever");
                Pose(helped,1);
                Require(h.Held==Release&&trial.Lever==0&&!trial.Sim.Applied,"magnetic grip closes a measured "+offeredGap+" metre gap without a stroke");
                Pose(helped);Pose(distant);
                Require(h.Held<0&&!trial.Sim.Applied,"releasing a magnetised handle without moving is safe");
                At(2,bar);
                for(int i=0;i<20;i++)Pose(start-front*(.22f*(19-i)/19f));
                Trace("free contact");
                Require(h.Skin.Gap(Release)<.012f&&h.Skin.Overlap<.001f,"free fingertips stop at the main rubber grip");
                var original=Eye.transform.position;
                var originFeet=feet;
                QuickApproach(h,new Ray(h.Palm,front));
                Require(!trial.Sim.Applied&&trial.Lever==0,"approach key never operates the machine");
                transition=0;destination=approach=-1;feet=originFeet;
                Pose(start);
                Pose(start,1);Pose(start,1);
                Trace("grasped bar");
                Require(h.Held==Release&&trial.Lever==0,"only a nearby grip can take the throw bar");
                Require(h.Skin.Gap(Release)<.007f&&h.Skin.Overlap<.001f,"hand rests on the red grip");
                yield return Shot("76-grasp");
                for(int i=1;i<=27;i++)
                {
                    Pose(start-up*(i*.016f),1);
                    if(i==15){Trace("mid stroke");yield return Shot("76-lever-mid");}
                }
                Trace("lowered");
                Require(trial.Lever>.81f&&trial.ReadyToRelease(Release)&&trial.Sim.Applied&&trial.Sim.Changes==1&&h.Held==Release,"physical catch starts weather while the grip is still held");
                Require(h.Skin.Gap(Release)<.009f&&h.Skin.Overlap<.001f,"wrapped glove touches the moving lever at the detent");
                Pose(start-up*.432f);
                Require(trial.Sim.Applied&&trial.Sim.Changes==1&&Eye.transform.position==original,"letting go does not repeat discharge or move the headset");
                var savedRain=trial.Sim.RainTime;
                trial.Sim.RainTime=11;
                Require(trial.Next==StopBar,"stop is the urgent target after sustained rain");
                QuickApproach();
                Require(approach==StopBar&&destination==2&&trial.Sim.Applied,"approach key targets STOP and cannot pull it");
                Transit(.152f);Transit(.152f);
                Require(Mathf.Abs(feet.x-trial.Point(StopBar).x)<.02f&&trial.Sim.Applied,"one seated step aligns with STOP");
                aligned=true;trial.Sim.RainTime=savedRain;
                trial.Shutdown();
                for(int i=0;i<22;i++)trial.Tick(.05f,false,false);

                var cap=trial.Point(Safety)-front*.008f;
                trial.Armed=false;trial.Uncovered=true;
                At(2,cap);
                for(int i=0;i<8;i++)Draw(.08f);
                Input(1,cap-front*.47f,Quaternion.identity,0,1,cap);
                Pose(cap-front*.46f);
                Require(!trial.Armed,"a remote click cannot arm the live release");
                Vector3 offset=h.RawIndex-h.Palm;
                var press=cap-offset;
                Pose(press-front*.10f);Pose(press-front*.003f);Pose(press+front*.007f);
                Trace("safety contact");
                Require(!trial.Armed&&StrokeFor(Safety)>.27f,"a shallow index stroke moves the safety without arming it");
                Pose(press+front*.018f);
                Require(trial.Armed,"pressing the safety through its travel arms the main lever");
                yield return Shot("76-safety");
                trial.Armed=false;At(2,cap);
                for(int i=0;i<8;i++)Draw(.08f);
                Pose(press+side*.154f+front*.016f);Pose(press+side*.092f+front*.016f);
                Require(!trial.Armed,"a sideways brush inside the assistance zone cannot press the switch");
                Pose(press+side*.092f-front*.127f);
                for(int i=7;i>=0;i--)Pose(press+side*.092f-front*(i*.012f));
                Require(!trial.Armed&&h.Assist.magnitude>.025f,"a 92 mm offset centres the fingertip without auto-pressing");
                Pose(press+side*.092f+front*.013f);
                Require(trial.Armed,"the aligned fingertip can finish a deliberate press on the outer edge");
                trial.Armed=true;
                var glass=new Vector3(.9f,1.52f,1.175f);
                At(2,glass,.58f);
                Pose(glass-front*.36f);
                h.CancelFeedback();leftImpulses=rightImpulses=0;
                Pose(glass+front*.34f);
                Trace("through window");
                float extreme=-100;
                for(int i=0;i<h.Skin.ProbeCount;i++)extreme=Mathf.Max(extreme,h.Skin.Centre(i).z+h.Skin.Radius(i));
                Require(extreme<=1.164f&&extreme>1.148f,"a single 70 cm tracking step cannot pass through the window");
                Require(rightImpulses==1&&leftImpulses==0,"contact pulse is local to the colliding hand");
                int beats=h.Skin.Hits;
                for(int i=0;i<16;i++)Pose(glass+front*.24f);
                Require(beats==h.Skin.Hits,"no repeated buzzing against a stationary surface");
                yield return Shot("76-window");
                Pose(glass-front*.32f);Pose(glass-front*.32f);Pose(glass-front*.32f);
                Require(Vector3.Distance(h.Grip.position,h.Palm)<.001f,"glove follows tracking again when withdrawn");
                // Come from the user's side, with the index leading. Do not
                // inject the palm at a handle's centre to force an acquisition.
                Vector3 Reach(int key, Vector3 contact, int index=1)
                {
                    var hand=hands[index];
                    int area=Zone[key];
                    At(area,contact);
                    var normal=Face(area);
                    Quaternion wrist=Quaternion.LookRotation(normal);
                    Input(index,contact-normal*.49f,wrist);
                    var start=contact-(hand.RawIndex-hand.Palm)-normal*.285f;
                    Vector3 grip=start;
                    for(int i=0;i<32;i++)
                    {
                        grip=start+normal*.011f*i;
                        Input(index,grip,wrist);
                        if(hand.Skin.Gap(key)<.003f)break;
                    }
                    var gap=hand.Skin.Gap(key);
                    int hit=hand.Skin.Closest;
                    var point=hand.Skin.Tip;
                    if(gap>.01f)Debug.Log($"BLOCK {key} {Surfaces.DebugBodies(hand.Skin)}");
                    Input(index,grip,wrist,1);
                    Input(index,grip,wrist,1);
                    CheckVertices(hand,"grasp "+key);
                    Debug.Log($"DIRECT {key} contact {gap:F3} hit {hit} err {Vector3.Distance(point,contact):F3} picked {hand.Held} hot {hand.Hot} held gap {hand.Skin.Gap(key):F3} digits {hand.Skin.Fingers} blocked {hand.Skin.Overlap:F4} offset {Vector3.Distance(hand.Skin.Position,grip):F3}");
                    Require(gap<.012f,"finger touches part "+key);
                    if(!Button(key))Require(hand.Near&&hand.Held==key,"close grip acquires part "+key);
                    return grip;
                }
                void Slide(int key,Vector3 start,Vector3 amount,int index=1,float turn=0)
                {
                    var wrist=Quaternion.LookRotation(Face(Zone[key]));
                    var own=hands[index];
                    int n=Mathf.Max(12,Mathf.CeilToInt(amount.magnitude/.019f));
                    float worst=0,separation=0,drift=0;
                    bool carry=Portable(key)||key==Hose;
                    if(carry)n+=34;
                    for(int i=1;i<=n;i++)
                    {
                        float a=i/(float)n;
                        float depth=carry?Mathf.Clamp01(Mathf.Min(a,1-a)*4)*.31f:0;
                        Vector3 current=start+(carry?Mathf.Clamp01(a*2-.5f):a)*amount-Face(Zone[key])*depth;
                        Input(index,current,wrist*Quaternion.Euler(0,0,a*turn),1);
                        if(i==n/2||i==n)CheckVertices(own,"travel "+key+" / "+i);
                        worst=Mathf.Max(worst,own.Skin.Overlap);
                        separation=Mathf.Max(separation,own.Skin.Gap(key));
                        drift=Mathf.Max(drift,Vector3.Distance(own.Grip.position,own.Palm));
                    }
                    Require(separation<.009f&&drift<.26f,"moving grip stays in contact with part "+key);
                    Debug.Log($"STAGE tracking {key} offset {drift:F4} gap {separation:F4}");
                    Debug.Log($"SWEEP {key} end {trial.Setting(key):F2} held {own.Held} dist {separation:F3} overlap {worst:F4} tip error {Vector3.Distance(own.Palm,own.Grip.position):F3}");
                    if(key==StopBar)Require(own.Held==StopBar&&trial.StoppedAtCatch&&!trial.Sim.Applied,"STOP cuts the feed before letting go");
                    Input(index,start+amount,wrist*Quaternion.Euler(0,0,turn));
                }
                // An early squeeze belongs only to a short physical approach.
                // Holding a fist in space must not arm a future grip.
                {
                    var p=trial.Point(Heat);
                    At(1,p);
                    Pose(p-front*.43f);
                    var tip=p-(h.RawIndex-h.Palm);
                    Pose(tip-front*.105f,1);
                    for(int i=1;i<=7;i++)Pose(tip-front*(.105f-i*.013f),1);
                    Require(h.Held==Heat&&h.Near,"grip just before contact takes the handle");
                    Pose(tip-front*.016f);
                    At(1,p);
                    for(int i=0;i<20;i++)Pose(tip-front*.23f,1);
                    Pose(tip-front*.018f,1);
                    Require(h.Held<0,"a fist held away for too long does not collect tools");
                    Pose(tip-front*.22f);
                }
                {
                    trial=new RainTrial(true,0,career);
                    trial.StartRepairPractice(Cartridge);trial.Torch=trial.PanelOpen=trial.Isolated=true;
                    var wrist=Quaternion.LookRotation(Face(4));
                    var initialHand=Reach(Cartridge,trial.Point(Cartridge));
                    var withdraw=-Face(4)*.39f;
                    for(int i=1;i<=25;i++)Pose(initialHand+withdraw*(i/25f),1);
                    var atExchange=trial.Loose;
                    Vector3 grip=trial.Point(Cartridge)+up*.080f;
                    Input(0,grip-Face(4)*.39f,wrist);
                    grip-=hands[0].RawIndex-hands[0].Palm;
                    for(int i=0;i<=29;i++)
                    {
                        var palm=grip-Face(4)*(.26f-.009f*i);
                        Input(0,palm,wrist);
                        if(hands[0].Skin.Gap(Cartridge)<.006f)break;
                    }
                    var take=hands[0].Palm;
                    Debug.Log($"TRANSFER near {hands[0].Skin.Gap(Cartridge):F4} delta {Vector3.Distance(hands[0].Grip.position,take):F4} atExchange {atExchange:F3}");
                    Input(0,take,wrist,1);
                    Require(hands[0].Held==Cartridge&&h.Held<0&&h.WaitRelease&&trial.Moving==Cartridge&&
                        (trial.Loose-atExchange).sqrMagnitude<.0001f,"direct transfer keeps the fuse in place and leaves one owner");
                    if(hands[0].Held==Cartridge)
                    {
                        var backupEye=Eye.transform.position;var backupView=Eye.transform.rotation;
                        var pos=trial.Point(Cartridge);
                        Eye.transform.SetPositionAndRotation(pos-Face(4)*.52f+side*.13f+up*.105f,Quaternion.LookRotation(Face(4)*.52f-side*.13f-up*.105f));
                        FitGuide();Draw(frame);
                        yield return Shot("77-predani");
                        Eye.transform.SetPositionAndRotation(backupEye,backupView);FitGuide();
                    }
                    Pose(initialHand+withdraw);
                    if(hands[0].Held==Cartridge)
                    {
                        Input(0,take,wrist*Quaternion.AngleAxis(27,front),1);
                        Require(Quaternion.Angle(trial.PartRotation(Cartridge),Quaternion.identity)>20,"wrist turns a loose fuse");
                        Input(0,take,wrist,1);
                        for(int i=0;i<8;i++)Input(0,take,wrist,1);
                        Input(0,take,wrist);
                    }
                    for(int i=0;i<124;i++)Draw(frame);
                    Debug.Log($"DROP bench {trial.Local(Cartridge):F4} rot {trial.PartRotation(Cartridge).eulerAngles:F2}");
                    Require(trial.AtRest(Cartridge)&&trial.Local(Cartridge).y>.74f&&trial.Local(Cartridge).y<.83f&&
                        !trial.Sim.Fused,"fuse lands on the work surface without snapping into a socket");
                    var rest=trial.Local(Cartridge);
                    At(4,trial.Point(Cartridge),.79f);
                    yield return Shot("77-odlozeni");
                    var lift=Reach(Cartridge,trial.Point(Cartridge));
                    Require(Vector3.Distance(rest,trial.Loose)<.02f,"picking an object up again preserves its resting position");
                    var away=lift+up*.25f-Face(4)*.36f;
                    for(int i=1;i<=26;i++)Pose(Vector3.Lerp(lift,away,i/26f),1);
                    for(int i=0;i<7;i++)Pose(away,1);
                    Pose(away);
                    var mid=trial.Local(Cartridge);
                    paused=true;Draw(.14f);paused=false;
                    Require(trial.Local(Cartridge)==mid,"loose part simulation pauses with the tablet");
                    for(int i=0;i<165;i++)Draw(frame);
                    var floor=trial.Local(Cartridge);
                    Debug.Log($"DROP floor {floor:F4} rot {trial.PartRotation(Cartridge).eulerAngles:F2}");
                    Require(trial.AtRest(Cartridge)&&floor.y>.045f&&floor.y<.13f,"released fuse lands on the floor, ready to recover");
                    var lifted=Reach(Cartridge,trial.Point(Cartridge));
                    Require(h.Held==Cartridge&&Vector3.Distance(trial.Loose,floor)<.02f,"recover a part from the floor");
                    Require(h.Skin.Gap(Cartridge)<.009f,"fingers keep contact after a barrel rolls sideways");
                    career.Smooth=false;
                    var positioned=trial.Point(Cartridge);
                    QuickApproach();
                    Require(carryingAcross==h&&transition>0,"seated transfer works even in teleport mode");
                    Transit(.151f);Transit(.151f);Draw(frame);
                    Require(h.Held==Cartridge&&trial.Moving==Cartridge&&trial.Loose!=Target(Cartridge)&&!trial.Sim.Fused&&
                        Vector3.Distance(positioned,trial.Point(Cartridge))>.34f,"seated step retains physical grip and requires insertion");
                    var handAtSocket=h.Palm;
                    var finish=Rotate(4,Target(Cartridge)-trial.Local(Cartridge));
                    for(int i=1;i<=26;i++)Pose(handAtSocket+finish*i/26,1);
                    Pose(handAtSocket+finish);
                    Require(trial.Sim.Fused&&!trial.AtRest(Cartridge),"recovered fuse physically inserted after seated step");
                    career.Smooth=true;
                    DropAll();
                    trial=new RainTrial(false,0,career);
                }
                foreach(int key in new[]{Heat,Mist,Blower})
                {
                    trial.Change(key,0);
                    var knob=trial.Point(key);
                    var grip=Reach(key,knob);
                    Require(trial.Setting(key)<.01f,"touch alone cannot move control "+key);
                    if(key==Heat)yield return Shot("76-heat");
                    if(key==Mist)yield return Shot("77-mraky");
                    Slide(key,grip,up*Range(key)*.93f);
                    Require(Mathf.Abs(trial.Setting(key)-(key==Blower?.90f:.93f))<.012f,"manual climate stroke "+key);
                }
                trial.Change(Moisture,0);
                var hub=trial.Point(Moisture);
                // Hold at the rim and turn 90 degrees by a real circular path.
                var wheel=Reach(Moisture,hub+up*.195f,0);
                var centre=hub+front*Vector3.Dot(wheel-hub,front);
                for(int i=1;i<=23;i++)
                {
                    var wrist=Quaternion.AngleAxis(-i*4,front);
                    Input(0,centre+wrist*(wheel-centre),wrist,1);
                }
                Debug.Log($"SWEEP humidity {trial.Setting(Moisture)} held {hands[0].Held} mask {hands[0].Skin.Fingers} gap {hands[0].Skin.Gap(Moisture)}");
                Require(Mathf.Abs(trial.Setting(Moisture)-92f/HumiditySweep)<.016f,"left hand directly turns wheel rim");
                yield return Shot("76-wheel");
                Input(0,hands[0].Palm,hands[0].RawRotation);

                trial.Connected=false;trial.Nozzle=Rest;trial.Valve=trial.Lock=0;
                var nozzle=Reach(Hose,trial.Point(Hose)-up*.149f,0);
                // First push across the bracket, then withdraw and clear it.
                var push=Rotate(0,Port-Rest);
                for(int i=1;i<=26;i++)Input(0,nozzle+push*(i/26f),Quaternion.identity,1);
                Require(trial.Nozzle!=Port&&hands[0].CarryBlocked,"cannot pass the coupling sideways through the flange");
                for(int i=25;i>=0;i--)Input(0,nozzle+push*(i/26f),Quaternion.identity,1);
                Slide(Hose,nozzle,Port-Rest,0);
                Require(trial.Connected,"physical nozzle docks at the port");
                var collar=Reach(Collar,trial.Point(Collar)+side*.129f);
                Slide(Collar,collar,Vector3.zero,1,-93);
                Require(trial.Lock>.90f,"physical sleeve twist");
                var gate=Reach(Gate,trial.Point(Gate));
                Slide(Gate,gate,Vector3.zero,1,-119);
                Require(trial.Valve>.95f,"physical gate rotation");
                trial.Strokes=0;trial.Sim.Water=0;
                int before=trial.Strokes;
                var pump=Reach(Pump,trial.Point(Pump)+side*.132f);
                Slide(Pump,pump,up*Range(Pump)*.95f);
                Require(trial.Strokes==before+1,"physical pump stroke");

                trial.Armed=trial.Uncovered=false;
                for(int i=0;i<9;i++)Draw(.08f);
                var top=trial.Point(Cover)+up*.072f;
                At(2,top);
                Pose(top-front*.30f);
                var palmTop=top-(h.RawIndex-h.Palm);
                Pose(palmTop-front*.023f);Pose(palmTop-front*.023f,1);
                Require(h.Held<0&&!trial.Uncovered,"guard plate cannot be grabbed instead of the pull handle");
                Pose(palmTop-front*.26f);
                var guardGrip=Reach(Cover,trial.Point(Cover)-up*.063f-front*.082f);
                Slide(Cover,guardGrip,up*.215f);
                Require(trial.Uncovered&&!trial.Armed,"guard opens by the bottom handle without pressing the button");
                var stop=Reach(StopBar,trial.Point(StopBar));
                Slide(StopBar,stop,up*Range(StopBar));
                Require(!trial.Sim.Applied,"emergency stop returns to idle");
                // Do complete repairs with the same controller poses as a player.
                foreach(int item in new[]{Cartridge,Cell,Cool,Spare})
                {
                    trial=new RainTrial(true,0,career);
                    trial.StartRepairPractice(item);
                    for(int i=0;i<6;i++)Draw(.09f);
                    var torch=Reach(Lamp,trial.Point(Lamp));
                    Pose(torch);
                    Require(trial.Torch,"touch to turn on service light "+item);
                    var latch=Reach(Door,trial.Point(Door),0);
                    Slide(Door,latch,up*Range(Door)*.96f,0);
                    Require(trial.PanelOpen,"lift cabinet by its handle "+item);
                    var cut=Reach(Cut,trial.Point(Cut));
                    Slide(Cut,cut,up*Range(Cut));
                    Require(trial.Isolated,"pull disconnect "+item);
                    var origin=trial.Point(item);
                    var part=Reach(item,origin);
                    if(item==Cartridge)yield return Shot("76-fuse");
                    Slide(item,part,Rotate(4,Target(item)-Base(item)));
                    Require(trial.Repair==Ignition,"place repair item "+item+" in socket");
                    var starter=Reach(Ignition,trial.Point(Ignition));
                    Slide(Ignition,starter,Vector3.zero,1,-90);
                    Require(!trial.Down&&trial.Sim.Powered,"turn start key after repair "+item);
                }

                foreach(int item in new[]{Cell,Cool,Spare})
                {
                    trial=new RainTrial(true,0,career);
                    trial.StartRepairPractice(item);trial.Torch=trial.PanelOpen=trial.Isolated=true;
                    var loose=new Vector3(-1.095f,1.007f,-.5f);
                    PhysicsBench.Drop(trial,item,loose,Quaternion.AngleAxis(20,up),Vector3.zero,Vector3.zero);
                    for(int i=0;i<99;i++)Draw(frame);
                    Require(trial.AtRest(item)&&trial.Local(item).y>.74f&&trial.Repair==item,"part settles on service bench "+item);
                    var grasp=Reach(item,trial.Point(item),0);
                    var at=hands[0];
                    Require(at.Skin.Gap(item)<.009f,"left hand can recover resting service part "+item);
                    var wrist=Quaternion.LookRotation(Face(4));
                    for(int i=1;i<=26;i++)Input(0,grasp+(up*.25f-Face(4)*.12f)*i/26,wrist,1);
                    Require(trial.Local(item).y>1&&at.Held==item,"lift from the workbench "+item);
                    career.Smooth=false;
                    QuickApproach();Transit(.152f);Transit(.152f);Draw(frame);
                    var nearSocket=at.Palm;
                    var travel=Rotate(4,Target(item)-trial.Local(item));
                    Require(at.Held==item&&trial.Repair==item&&travel.magnitude>.17f,"approach preserves the final reach "+item);
                    for(int i=1;i<=26;i++)Input(0,nearSocket+travel*i/26,wrist,1);
                    Input(0,nearSocket+travel,wrist);
                    Require(trial.Repair==Ignition&&!trial.AtRest(item),"seat the recovered service item "+item);
                    career.Smooth=true;
                }
                trial=new RainTrial(true,0,new Career());
                trial.PanelOpen=trial.Isolated=trial.Sim.Fused=true;
                for(int i=0;i<6;i++)Draw(.09f);
                var cable=Reach(Lead,trial.Point(Lead));
                Slide(Lead,cable,Rotate(4,Target(Lead)-Base(Lead)));
                Require(trial.Sim.Wired,"route the cable between shelf and socket by grip");
                trial=new RainTrial(true,0,career);

                var room=Stand(2);
                At(2,room+front*.60f-up*.235f);
                hud.gameObject.SetActive(true);
                // Send actual Touch Y and Touch Plus B input edges. The other
                // hand can still point, but gripping the air never opens a menu.
                for(int index=0;index<=1;index++)
                {
                    var origin=room+side*(index==0?-.13f:.13f)-up*.17f+front*.09f;
                    Input(index,origin,Quaternion.identity);
                    yield return null;
                    Input(index,origin,Quaternion.identity,secondary:true);
                    Require(paused&&page==Home&&casing.gameObject.activeSelf,
                        (index==0?"Y on Touch":"B on Touch Plus")+" calls the mission tablet");
                    yield return null;
                    Input(index,origin,Quaternion.identity,secondary:true);
                    Require(paused,"holding the secondary button never toggles twice "+index);
                    yield return null;
                    Input(index,origin,Quaternion.identity);
                    yield return null;
                    Input(index,origin,Quaternion.identity,secondary:true);
                    Require(!paused&&!casing.gameObject.activeSelf&&hands[index].Line.localScale==Vector3.zero,
                        "the next face button press stows tablet and beam "+index);
                    yield return null;
                    Input(index,origin,Quaternion.identity);
                    if(paused)OpenPage(-1);
                }
                OpenPage(0);Guide();PadFrame();
                Vector3 KeyCentre(int key)=>hud.TransformPoint(keys.Find(k=>k.id==key&&Visible(k)).area.center);
                void Tap(int key)
                {
                    Vector3 aim=KeyCentre(key);
                    var look=hud.rotation;
                    Vector3 axis=hud.forward;
                    Input(1,aim-axis*.29f,look);
                    Vector3 press=aim-(h.RawIndex-h.Palm);
                    Input(1,press-axis*.082f,look);
                    Input(1,press-axis*.026f,look);
                    Input(1,press+axis*.009f,look);
                    Debug.Log($"TAP {key} page {page} pointer {career.RayControl} gap {h.Skin.IndexGap(SurfaceId.Screen):F3} body {h.Skin.Closest} offset {(h.Skin.Tip-h.RawIndex):F3}");
                    Input(1,press-axis*.115f,look);
                }
                StartControllerLessons(true);Guide();PadFrame();
                var lessonKey=KeyCentre(201);
                Input(1,lessonKey-hud.forward*.35f,hud.rotation,0,1,hud.position);
                Input(1,lessonKey-hud.forward*.35f,hud.rotation);
                Require(lessonStep==0,"trigger away from the tablet key cannot skip the lesson");
                Input(0,hud.position-hud.forward*.24f-hud.right*.15f-Vector3.up*.14f,hud.rotation);
                refresh=0;Guide();
                yield return Shot("76-lesson");
                Tap(201);
                Require(lessonStep==1,"first step teaches a physical touch");
                {
                    var previous=trial;
                    var oldDials=trial.Value[1];var oldLever=trial.Lever;
                    var tick=trial.Elapsed;
                    var dir=hud.forward;
                    var away=hud.position-dir*.36f+hud.right*.15f;
                    Input(1,away,hud.rotation);
                    Input(1,away,hud.rotation,1);
                    Input(1,away-hud.up*.14f,hud.rotation,1);
                    Require(lessonStep==1&&lessonProgress==0&&lessonHand<0,"empty air cannot finish the lever drill");
                    Input(1,away,hud.rotation);
                    foreach(int part in new[]{1,2})
                    {
                        refresh=0;Guide();PadFrame();
                        h.Skin.Reset();
                        var trainingPoint=PracticeTool.position;
                        if(part==2)trainingPoint+=hud.up*PracticeRadius*practice.lossyScale.x;
                        Input(1,trainingPoint-dir*.326f,hud.rotation);
                        var anchor=trainingPoint-(h.RawIndex-h.Palm);
                        for(int i=0;i<29;i++)
                        {
                            Input(1,anchor-dir*(.21f-.008f*i),hud.rotation);
                            if(h.Skin.Gap(PracticeId)<.005f)break;
                        }
                        var startAt=h.Palm;
                        for(int i=1;i<=12;i++)Input(1,startAt,hud.rotation,i/12f);
                        Require(h.Skin.Gap(PracticeId)<.009f,"slow squeeze settles the fingers on the practice tool "+part);
                        Debug.Log($"STAGE trainer {part} step {lessonStep} grab {lessonHand} touch {h.Skin.Gap(PracticeId):F4} delta {(h.Grip.position-h.Palm):F3}");
                        Require(lessonHand==1&&lessonStep==part&&lessonProgress<.05f,"only grip takes the training control "+part);
                        for(int i=1;i<=21;i++)
                        {
                            var at=part==1?startAt-hud.up*(.006f*i):startAt;
                            var turn=part==1?0:-i*2.7f;
                            Input(1,at,hud.rotation*Quaternion.AngleAxis(turn,front),1);
                            if(i==9)
                            {
                                refresh=0;Guide();PadFrame();
                                Debug.Log($"STAGE held {part} gap {h.Skin.Gap(PracticeId):F4} at {h.Skin.Closest} {h.Skin.Minimum:F3} tool {PracticeTool.position:F3} skin {h.Skin.Position:F3} left {hands[0].Skin.Position:F3} hit {Surfaces.DebugBodies(h.Skin)}");
                                Require(h.Skin.Gap(PracticeId)<.009f,"fingers remain against the moving practice tool "+part);
                                Require(lessonProgress>.28f&&lessonProgress<.85f,"practice follows actual movement "+part);
                                yield return Shot(part==1?"77-paka":"77-ventil");
                            }
                        }
                        Input(1,away,hud.rotation);
                        Require(lessonStep==part+1&&lessonHand<0,"finish real practice control "+part);
                    }
                    Require(trial==previous&&oldLever==trial.Lever&&oldDials==trial.Value[1]&&tick==trial.Elapsed&&!practice.gameObject.activeSelf,
                        "the practice rack retracts and preserves machine and mission time");
                }
                LessonButton(200);Guide();PadFrame();
                Tap(88);
                Require(page==7,"open comfort settings with physical touch");
                if(page!=7)OpenPage(7);
                Guide();PadFrame();
                var startRig=rig.position;
                var baselineY=feet.y;
                for(int step=1;step<=8;step++)
                {
                    Options(84);Draw(frame);
                    Require(career.HeightOffset==-Mathf.Min(step,6)&&
                        Mathf.Abs(feet.y-(baselineY-.08f*Mathf.Min(step,6)))<.001f&&
                        Mathf.Abs((rig.position-startRig).y+.08f*Mathf.Min(step,6))<.001f,
                        "standing offset at step "+step);
                }
                Require(Career.Load(career.Save()).HeightOffset==-6&&FittedOffset(.47f)==0,
                    "lowest standing offset persists but does not push a low pickup through the floor");
                yield return Shot("79-height");
                Options(85);Draw(frame);
                Require(career.HeightOffset==0&&(rig.position-startRig).sqrMagnitude<.000001f,"one press restores the original tracking height");
                var aimKey=KeyCentre(212);
                Input(1,aimKey-hud.forward*.258f-hud.up*.045f+hud.right*.047f,hud.rotation);
                yield return Shot("76-settings");
                Input(1,aimKey-hud.forward*.32f,hud.rotation,1,0,aimKey);
                Require(h.Button==212&&!career.RayControl&&h.Line.localScale.z>.25f,"default tablet pointer is live but gripping cannot click it");
                Input(1,aimKey-hud.forward*.32f,hud.rotation,0,0,aimKey);
                Input(1,aimKey-hud.forward*.32f,hud.rotation,0,1,aimKey);
                Input(1,aimKey-hud.forward*.32f,hud.rotation,0,0,aimKey);
                Require(career.RayControl&&Career.Load(career.Save()).RayControl,"tablet beam enables and stores world rays");
                if(career.RayControl)
                {
                    aimKey=KeyCentre(212);
                    var p=aimKey-hud.forward*.34f;
                    Input(1,p,hud.rotation,0,0,aimKey);
                    Require(h.Line.localScale.z>.16f&&h.Button==212,"enabled pointer reaches the settings switch");
                    Input(1,p,hud.rotation,0,1,aimKey);
                    Input(1,p,hud.rotation,0,1,aimKey);
                    Input(1,p,hud.rotation,0,0,aimKey);
                    Require(!career.RayControl&&h.Line.localScale.z>.16f&&!Career.Load(career.Save()).RayControl,
                        "tablet beam stays active when world rays turn off with no double tap");
                }
                OpenPage(-1);
                Require(h.Line.localScale==Vector3.zero&&h.Tip.localScale==Vector3.zero&&!casing.gameObject.activeSelf,
                    "closing the tablet hides pointer, dot and physical rails immediately");
                {
                    var beforeTicket=career;
                    var idle=trial;
                    career=new Career{Started=true,Credits=510,RadarTrained=true,RepairTrained=true};
                    trial=new RainTrial(false,0,career,0){Armed=true,Uncovered=true};
                    trial.SelectSite(0);trial.Change(Heat,.65f);trial.Change(Moisture,.75f);trial.Change(Mist,.75f);
                    for(int i=0;i<130;i++)trial.Tick(.05f,false,false);
                    trial.Change(Release,1);trial.Drop(Release);
                    for(int i=0;i<148;i++)trial.Tick(.05f,false,false);
                    Require(trial.AwaitingStop&&trial.Buy(0),"ticket includes a real store purchase");
                    trial.Sim.UsedWater=80;trial.Sim.UsedEnergy=10;
                    trial.Change(StopBar,1);trial.Drop(StopBar);
                    Require(trial.Won&&career.HasReceipt&&trial.Stars==2,"two stars when ninety units are exceeded");
                    OpenReceipt(true);Guide();PadFrame();
                    var keyAtRest=KeyCentre(215);
                    Require(ReceiptBusy&&FindButton(new Ray(Eye.transform.position,(keyAtRest-Eye.transform.position).normalized),out _)<0,"receipt cannot click itself while rising");
                    slideStart-=1;Guide();PadFrame();
                    Input(1,hud.position-hud.forward*.245f+hud.right*.23f-up*.17f,hud.rotation);
                    Require(!ReceiptBusy&&ReadingReceipt&&ticketTip.text.Contains("spotřeba")&&ticketTip.text.Contains("90"),
                        "the next star hints at the missing condition");
                    yield return Shot("78-vr-uctenka");
                    Tap(215);refresh=0;Guide();
                    Require(receiptMode==1&&receiptDetail.gameObject.activeSelf&&!receiptSummary.gameObject.activeSelf,
                        "one tap opens the combined breakdown");
                    Require(ticketValues[1,3].text==Signed(-Career.Price[0])&&ticketValues[1,2].text==Signed(Forecast.DiscoveryReward),
                        "breakdown shows the actual discovery and hardware prices");
                    Input(1,hud.position-hud.forward*.245f+hud.right*.23f-up*.17f,hud.rotation);
                    yield return Shot("78-vr-rozpis");
                    Tap(218);refresh=0;Guide();
                    Require(page==Region&&chapter==0,"receipt leads to the correct city");
                    var paid=career.Credits;
                    Tap(213);
                    Require(trial.Playground&&trial.Allowed(Release)&&!paused&&career.Credits==paid,"direct touch starts free play without paying the receipt twice");
                    // This fixture steps the controller loop by hand, including
                    // the brief startup fade that Update normally consumes.
                    for(int i=0;i<14;i++)Transit(frame);
                    Require(!shutter.enabled&&transition<=0,"VR free play clears the startup fade");
                    career=beforeTicket;trial=idle;
                    At(2,room+front*.60f-up*.235f);
                }
                // Inspect a real part, release it on the counter and bottom
                // out the payment cap. No remote taps in this whole sequence.
                career.Credits=410;
                var model=ShopSite(0);
                At(6,model,.74f);
                for(int i=0;i<8;i++)Draw(.08f);
                model=ShopSite(0);
                var axis6=Face(6);
                var shopping=Quaternion.LookRotation(axis6);
                var pick=model-axis6*.50f;
                Input(1,pick,shopping,0,1,model);
                Input(1,pick,shopping);
                Require(shopHand==null&&shop<0,"remote shopping blocked by default");
                for(int i=0;i<43;i++)
                {
                    pick+=axis6*.010f;
                    Input(1,pick,shopping);
                    if(h.Skin.Gap(SurfaceId.Stock)<.003f)break;
                }
                Trace("shop pickup");
                for(int i=1;i<=12;i++)Input(1,pick,shopping,i/12f);
                Require(shop==0&&shopHand==h,"grip the actual display model");
                for(int i=0;i<22;i++)Input(1,pick-axis6*i*.007f,shopping*Quaternion.Euler(0,0,i*1.6f),1);
                Trace("held model");
                yield return Shot("76-sample");
                for(int i=0;i<12;i++)Input(1,pick-axis6*.15f,shopping,1);
                {
                    Vector3 grip=samples[0].position+up*.026f+side*.084f;
                    Input(0,grip-axis6*.36f,shopping);
                    grip-=hands[0].RawIndex-hands[0].Palm;
                    for(int i=0;i<32;i++)
                    {
                        Input(0,grip-axis6*(.31f-.01f*i),shopping);
                        if(hands[0].Skin.Gap(SurfaceId.Stock)<.005f)break;
                    }
                    var take=hands[0].Palm;
                    var held=samples[0].position;
                    Input(0,take,shopping,1);
                    Require(shopHand==hands[0]&&h.WaitRelease&&Vector3.Distance(samples[0].position,held)<.02f,"transfer the sample without paying");
                    Input(1,pick-axis6*.25f,shopping);
                    Input(0,take,shopping);
                    Input(0,take-side*.32f-axis6*.26f,shopping);
                    for(int i=0;i<159;i++)Draw(frame);
                    Require(!OnCounter&&trial.AtRest(SalesSample)&&career.Order<0,"letting go away from the register leaves a real part");
                    var pos=samples[0].position;
                    Debug.Log($"STAGE shop drop at {samples[0].localPosition:F3}");
                    OpenPage(0);Draw(.12f);OpenPage(-1);Draw(frame);
                    Require(shop==0&&trial.AtRest(SalesSample)&&Vector3.Distance(samples[0].position,pos)<.004f&&career.Order<0,
                        "opening the tablet preserves a resting sample, independently of checkout");
                    QuickApproach();Transit(.151f);Transit(.151f);Draw(frame);
                    Require(shop==0&&trial.AtRest(SalesSample)&&Vector3.Distance(pos,samples[0].position)<.03f,"approach an item on the shop shelf without resetting it");
                    // This isolated player injects controllers without an HMD.
                    Require(Mathf.Abs(feet.x-pos.x)<.03f&&Mathf.Abs(feet.y-pos.y)<.48f,"seated view centres on the loose sample");
                    Eye.transform.SetPositionAndRotation(feet,shopping);aligned=true;FitGuide();
                    pick=samples[0].position;
                    Input(1,pick-axis6*.43f,shopping);
                    pick-=h.RawIndex-h.Palm;
                    for(int i=0;i<36;i++)
                    {
                        Input(1,pick-axis6*(.35f-.01f*i),shopping);
                        if(h.Skin.Gap(SurfaceId.Stock)<.005f)break;
                    }
                    pick=h.Palm;
                    Debug.Log($"STAGE shop repick p {pick:F3} hit {h.Skin.Closest} gap {h.Skin.Gap(SurfaceId.Stock):F4} delta {(h.Skin.Position-pick):F3} d {h.Down} w {h.WaitRelease} item {samples[0].position:F3} hover {h.ShopHover} active {InStore}");
                    Input(1,pick,shopping,1);
                    Require(shopHand==h&&!trial.AtRest(SalesSample)&&Vector3.Distance(samples[0].position,pos)<.012f,
                        "pick up the shop model without a position jump");
                    for(int i=1;i<=27;i++)Input(1,pick+(up*.29f-axis6*.22f)*i/27,shopping,1);
                }
                var fromShelf=samples[0].position;
                QuickApproach();
                Transit(.151f);Transit(.151f);Draw(frame);
                Require(shopHand==h&&!OnCounter&&Vector3.Distance(samples[0].position,fromShelf)>1.3f,
                    "carry the shop model to the till with the approach key");
                var offerAt=h.Palm;
                for(int i=1;i<=18;i++)Input(1,offerAt+axis6*i*.012f,shopping,1);
                Input(1,offerAt+axis6*.216f,shopping);
                for(int i=0;i<26;i++)Input(1,offerAt-axis6*.07f,shopping);
                Debug.Log($"STAGE shop held {shopHand!=null} body {trial.AtRest(SalesSample)} pos {samples[0].localPosition:F3}"); 
                Require(OnCounter&&shop==0&&career.Order<0,"placing a model is distinct from paying for it");
                var pay=ShopPoint(2)-axis6*.067f;
                var eye6=pay-axis6*.63f+up*.22f;
                Eye.transform.SetPositionAndRotation(eye6,Quaternion.LookRotation(pay-eye6));
                ReadController(h,null,false,frame);
                Input(1,pay-axis6*.40f,shopping,0,1,pay);
                Input(1,pay-axis6*.40f,shopping);
                var checkout=pay-(h.RawIndex-h.Palm);
                Input(1,checkout-axis6*.080f,shopping);
                Input(1,checkout-axis6*.048f,shopping);
                for(int i=-2;i<=3;i++)Input(1,checkout+axis6*(.003f*i),shopping);
                Trace("register");
                Require(OnCounter&&StrokeFor(PayId)>.28f&&career.Order<0,"cash register depresses and cannot confirm early");
                yield return Shot("76-counter");
                for(int i=4;i<=9;i++)Input(1,checkout+axis6*(.003f*i),shopping);
                Require(career.Order==0&&career.Credits==410-Career.Price[0],"pay exactly once with the fingertip");
                Input(1,checkout-axis6*.28f,shopping);
                for(int i=0;i<44;i++)Draw(.08f);
                if(career.Order>=0)
                {
                    trial.Delivery=1;
                    var box=Reach(Crate,trial.Point(Crate)-axis6*.05f);
                    Slide(Crate,box,up*Range(Crate));
                    Require(career.Stowed,"lift the crate lid by its handle");
                    for(int i=0;i<12;i++)Draw(.06f);
                    var unit=Reach(Unit,trial.Point(Unit));
                    var withdraw=-axis6*.49f;
                    for(int i=1;i<=32;i++)Input(1,unit+withdraw*i/32,shopping,1);
                    for(int i=0;i<9;i++)Input(1,unit+withdraw,shopping,1);
                    Input(1,unit+withdraw,shopping);
                    for(int i=0;i<162;i++)Draw(frame);
                    Debug.Log($"STAGE shelf module {trial.Local(Unit):F3} tilt {trial.PartRotation(Unit).eulerAngles:F2}");
                    Require(trial.AtRest(Unit)&&trial.Local(Unit).y>.82f&&!career.Mounted&&career.Order==0,
                        "paid module can be put on the ledge without installing or consuming it");
                    var pickup=Reach(Unit,trial.Point(Unit));
                    for(int i=1;i<=19;i++)Input(1,pickup+up*i*.014f,shopping,1);
                    QuickApproach();Transit(.151f);Transit(.151f);Draw(frame);
                    var hold=h.Palm;
                    var amount=Rotate(6,Target(Unit)-trial.Local(Unit));
                    Require(amount.magnitude>.2f&&!career.Mounted&&h.Held==Unit,"reach the mounting bay with the physical module");
                    for(int i=1;i<=29;i++)Input(1,hold+amount*i/29,shopping,1);
                    Input(1,hold+amount,shopping);
                    Require(career.Mounted,"directly mount the purchased module");
                    var wire=Reach(Wire,trial.Point(Wire));
                    Slide(Wire,wire,Rotate(6,Target(Wire)-Base(Wire)));
                    Require(career.Has(0)&&career.Order<0,"wire the module by hand");
                }
                career=new Career{Started=true,RadarTrained=true,RepairTrained=true};
                trial=new RainTrial(true,0,career);
                

                career.Installed|=1<<3;
                trial=new RainTrial(true,0,career);
                Draw(.04f);
                var jumper=Reach(Jumper,trial.Point(Jumper),0);
                Slide(Jumper,jumper,Rotate(2,Target(Jumper)-Base(Jumper)),0);
                Require(trial.Coil,"directly connect the lightning unit");
                var charge=Reach(Charge,trial.Point(Charge));
                Slide(Charge,charge,up*Range(Charge)*.94f);
                Require(trial.Setting(Charge)>.91f,"hand controls the full electrical charge lever");

                {
                    At(2,trial.Point(Jumper)-side*.11f-up*.10f,.83f);
                    Draw(.02f);
                    yield return Shot("78-coils-live");
                    var connection=Reach(Jumper,trial.Point(Jumper));
                    Input(1,connection,Quaternion.identity);
                    Require(trial.Coil&&trial.Setting(Charge)>.91f,"squeezing the live plug without pulling leaves charge intact");
                    connection=Reach(Jumper,trial.Point(Jumper));
                    Slide(Jumper,connection,Rotate(2,Base(Jumper)-Target(Jumper)));
                    Require(!trial.Coil&&!trial.Allowed(Charge)&&trial.Setting(Charge)==0&&trial.Sim.Dial[4]==0&&trial.Local(Jumper)==Base(Jumper),
                        "disconnect the high voltage lead and park it without leftover charge");
                    At(2,trial.Point(Jumper)+side*.17f-up*.05f,.79f);
                    Draw(.02f);
                    yield return Shot("78-coils");
                    connection=Reach(Jumper,trial.Point(Jumper));
                    Slide(Jumper,connection,Rotate(2,Target(Jumper)-Base(Jumper)));
                    Require(trial.Coil&&trial.Allowed(Charge),"reinsert a disconnected coil lead with the other controller");
                    connection=Reach(Jumper,trial.Point(Jumper),0);
                    for(int i=1;i<=5;i++)Input(0,connection-front*(i*.01f),Quaternion.identity,1);
                    Require(trial.Coil&&hands[0].Held==Jumper,"shallow pull stays in the socket");
                    for(int i=6;i<=13;i++)Input(0,connection-front*(i*.01f),Quaternion.identity,1);
                    Require(!trial.Coil&&hands[0].Held==Jumper&&!trial.Allowed(Charge),
                        "withdraw straight toward the body to disconnect while still in the glove");
                    Input(0,connection-front*.13f,Quaternion.identity);
                    Require(trial.Local(Jumper)==Base(Jumper)&&!trial.Coil,"the tether returns a released plug to its left holder");
                }

                {
                    var previousTrial=trial;
                    foreach(int bay in new[]{0,1,4,6})
                    {
                        trial=new RainTrial(false,0,career,0);
                        trial.SelectSite(0);
                        messageUntil=0;At(bay,Origin(bay)+1.4f*up,1.98f);
                        Eye.transform.SetPositionAndRotation(Stand(bay),Quaternion.Euler(6,Back(bay)?180:0,0));
                        refresh=0;FitGuide();Draw(frame);
                        if(bay==4){Notify("Zvedni madlo rozvaděče");Guide();}
                        Require(spot==bay&&(hintCase.gameObject.activeSelf||bay==6&&InStore)&&action.enabled,
                            "fixed instruction at the workstation "+bay);
                        var fixedCase=hintCase.position;
                        var fixedHeading=hud.rotation;
                        var eyePose=Eye.transform.rotation;
                        Eye.transform.rotation=Quaternion.Euler(4,119,0)*eyePose;
                        Guide();
                        Require(hintCase.position==fixedCase&&fixedHeading==hud.rotation,"wrist and look leave the instruction fixed "+bay);
                        Eye.transform.rotation=eyePose;
                        yield return Shot("79-help-"+bay);
                    }
                    trial=previousTrial;messageUntil=0;
                }
                At(2,GlobeOrigin,1.1f);
                Eye.transform.SetPositionAndRotation(Stand(2),Quaternion.Euler(7,0,0));
                refresh=0;Guide();Draw(frame);
                var stripPosition=hud.position;var stripAngle=hud.rotation;
                var ringPosition=halos[0].position;
                Eye.transform.SetPositionAndRotation(Stand(2)+Vector3.right*.3f,Quaternion.Euler(5,118,0));
                refresh=0;Guide();
                Require(hud.position==stripPosition&&hud.rotation==stripAngle&&
                    halos[0].position==ringPosition&&!hintCase.gameObject.activeSelf&&!normal.gameObject.activeSelf,
                    "turning 118 degrees and stepping sideways never chases the operator with hints");
                Eye.transform.SetPositionAndRotation(Stand(2),Quaternion.Euler(7,0,0));
                waitingForMap=true;boardDue=refresh=0;Draw(frame);
                yield return Shot("79-vr-tower");
                waitingForMap=false;
                QuickApproach(h,new Ray(Stand(2),GlobeOrigin-Stand(2)));
                Require(destination==2&&approachGlobe,"pointing at the globe allows a short approach without a click");
                transition=0;destination=-1;feet=Stand(2);Location(2);
                Require(atGlobe&&ClearAisle(feet.x,feet.z)&&Vector3.Distance(feet,GlobeOrigin)-WorldRadius<.535f,
                    "the lowered globe is reachable from a clear landing");
                Eye.transform.SetPositionAndRotation(feet,Quaternion.LookRotation(GlobeOrigin+up*.105f-feet));
                refresh=0;Draw(frame);
                yield return Shot("79-globe");
                ToggleTablet();Draw(.05f);
                Require(paused&&Vector3.Distance(hud.position,GlobeOrigin)>WorldRadius+.025f,
                    "calling the tablet at the globe leaves both physical surfaces clear");
                yield return Shot("79-globe-tablet");
                ToggleTablet();Draw(.05f);
                // Call the tablet, then reposition it by either rail.
                for(int sideOnPad=0;sideOnPad<2;sideOnPad++)
                {
                    At(2,GlobeOrigin,1.04f);
                    Require(!casing.gameObject.activeInHierarchy,"no dock while tablet is shut "+sideOnPad);
                    ToggleTablet();refresh=0;Draw(.05f);PadFrame();
                    var rail=hud.TransformPoint(new Vector3(sideOnPad==0?-707:707,-107,16));
                    var pos=rail-hud.forward*.036f;
                    Input(sideOnPad,rail-hud.forward*.125f,hud.rotation);
                    Input(sideOnPad,rail-hud.forward*.042f,hud.rotation);
                    Input(sideOnPad,pos,hud.rotation,1);
                    Require(paused&&holdPad&&padHand==hands[sideOnPad],"grip called tablet "+sideOnPad);
                    if(!paused)continue;
                    var eye=Eye.transform.position;
                    Vector3 home=eye+front*.41f-up*.145f+side*(sideOnPad==0?-.2f:.2f);
                    for(int i=1;i<=16;i++)Input(sideOnPad,Vector3.Lerp(pos,home,i/16f),Quaternion.identity,1);
                    var gripHand=hands[sideOnPad];
                    Debug.Log($"PAD {sideOnPad} gap {gripHand.Skin.Gap(SurfaceId.Screen):F3} body {gripHand.Skin.Closest} offset {(gripHand.Grip.position-gripHand.Palm):F3}");
                    Require(gripHand.Skin.Gap(SurfaceId.Screen)<.008f,"finger grip on the tablet casing "+sideOnPad);
                    Vector3 cityKey=KeyCentre(130);
                    int freeHand=1-sideOnPad;
                    var device=hands[freeHand];
                    var axis=hud.forward;
                    var orientation=hud.rotation;
                    Input(freeHand,cityKey-axis*.27f,orientation);
                    var point=cityKey-(device.RawIndex-device.Palm);
                    Input(freeHand,point-axis*.053f,orientation);
                    Input(freeHand,point+axis*.008f,orientation);
                    Require(page==Region&&padHand==gripHand,"touch a destination on the held tablet "+sideOnPad);
                    CheckVertices(gripHand,"tablet "+sideOnPad);
                    Input(freeHand,point-axis*.12f-up*.195f+side*(sideOnPad==0?.23f:-.23f),orientation);
                    if(sideOnPad==0)yield return Shot("76-tablet");
                    Input(sideOnPad,home,Quaternion.identity);
                    Require(paused&&page==Region&&padHand==null&&!holdPad,"letting go pins the current tablet "+sideOnPad);
                    Vector3 pinAt=hud.position;
                    Input(sideOnPad,home-front*.16f-up*.23f,Quaternion.identity);
                    Require(hud.position==pinAt,"pinned tablet stays in the room "+sideOnPad);
                    var handle=hud.TransformPoint(new Vector3(sideOnPad==0?-707:707,-107,16));
                    var angle=hud.rotation;
                    Input(sideOnPad,handle-hud.forward*.125f,angle);
                    Input(sideOnPad,handle-hud.forward*.042f,angle);
                    Input(sideOnPad,handle-hud.forward*.036f,angle,1);
                    Require(holdPad&&padHand==gripHand&&page==Region,"re-grip pinned tablet on its rail "+sideOnPad);
                    Require(Vector3.Distance(pinAt,hud.position)<.001f&&Quaternion.Angle(hud.rotation,angle)<.1f,
                        "no jump or twist on re-gripping a pinned display "+sideOnPad);
                    Input(sideOnPad,handle-hud.forward*.036f+Vector3.up*.067f,angle,1);
                    Input(sideOnPad,handle-hud.forward*.036f+Vector3.up*.067f,angle);
                    Require(paused&&!holdPad&&hud.position.y>pinAt.y+.012f,"move and re-pin tablet without closing it "+sideOnPad);
                    RecallTablet();Draw(.02f);
                    Require(paused&&page==Region&&padHand==null&&Vector3.Distance(hud.position,Eye.transform.position)<.6f,
                        "recall stays on the same page within fingertip reach "+sideOnPad);
                    OpenPage(-1);
                    Require(!paused,"close pinned tablet "+sideOnPad);
                }

                level=0;
                At(2,GlobeOrigin,.88f);
                GlobeTick(.05f);
                var pin=planet.TransformPoint(globePins[0]*PinDepth);
                var intoWorld=(planet.position-pin).normalized;
                var globeWrist=Quaternion.LookRotation(intoWorld);
                var gl=pin-intoWorld*.34f;
                Input(1,gl,globeWrist,0,1,pin);
                Input(1,gl,globeWrist);
                Require(!paused&&turning==null,"no remote opening of a globe pin");
                var pinGrip=pin-(h.RawIndex-h.Palm);
                for(int i=14;i>=-5;i--)
                {
                    gl=pinGrip-intoWorld*(i*.009f);
                    Input(1,gl,globeWrist);
                    if(h.Skin.Gap(SurfaceId.Globe)<.003f)break;
                }
                Trace("globe");
                float initialYaw=planetYaw;
                Input(1,gl,globeWrist,1);
                var arc=ForwardFace*side*.088f;
                for(int i=1;i<=9;i++)Input(1,gl+arc*i/9f,globeWrist,1);
                Input(1,gl+arc,globeWrist);
                Require(!paused&&turning==null&&pendingIsland<0&&Mathf.Abs(planetYaw-initialYaw)>18f,
                    "nine centimetres turns the globe by at least 18 degrees with no tap");
                Input(1,gl-intoWorld*.22f,globeWrist);
                planetYaw=initialYaw;GlobeTick(.04f);
                for(int i=11;i>=0;i--)Input(1,gl-intoWorld*(i*.012f),globeWrist);
                Input(1,gl,globeWrist,1);
                Input(1,gl,globeWrist);
                Require(!paused&&pendingIsland==0,"direct grip preselects the touched island");
                ToggleTablet();
                Require(paused&&page==Region&&chapter==0,"button opens the touched island");
                OpenPage(-1);

                // Enter the rear bay in touch mode with the same automatic
                // fitting as normal play. The chosen site never changes cities.
                At(5,instruments.SitePoint(0),.7f);
                feet=Stand(5);approach=-1;Location(5);
                Require(instruments.CloseRadar&&closeUp,"VR entry presents the reachable radar without another key");
                Eye.fieldOfView=82;
                Eye.transform.SetPositionAndRotation(feet,Quaternion.Euler(20,180,0));refresh=0;Draw(frame);
                for(int site=0;site<6;site++)
                {
                    var screen=Eye.WorldToViewportPoint(instruments.LabelPoint(site));
                    Require(screen.x>.04f&&screen.x<.96f&&screen.y>.035f&&screen.y<.965f&&screen.z>.10f,
                        "the full VR viewport includes the radar label "+site);
                }
                yield return Shot("79-radar");
                Vector3 labelBeforeTablet=instruments.LabelPoint(2);
                ToggleTablet();refresh=0;Draw(.05f);
                Require(paused&&instruments.CloseRadar&&Vector3.Dot(instruments.SitePoint(0)-hud.position,hud.forward)>.12f,
                    "radar leaves room for the opened tablet");
                yield return Shot("79-radar-tablet");
                ToggleTablet();
                Require(!paused&&instruments.LabelPoint(2)==labelBeforeTablet,"radar returns to the same reach after the tablet");

                refresh=0;Draw(.05f);
                int originalCity=level;trial.SelectSite(5);
                for(int sector=0;sector<6;sector++)
                {
                    Vector3 label=instruments.LabelPoint(sector);
                    Vector3 n=instruments.SurfaceNormal;
                    var toward=Quaternion.LookRotation(-n);
                    Input(1,label+n*.39f,toward);
                    var handAt=label-(h.RawIndex-h.Palm);
                    Input(1,handAt+n*.124f,toward);
                    Input(1,handAt+n*.049f,toward);
                    Require(trial.Sky.Target!=sector,"hover five centimetres from a label does not switch sites "+sector);
                    Input(1,handAt+n*.049f,toward,0,1,label);
                    Require(trial.Sky.Target==sector&&level==originalCity&&h.Line.localScale==Vector3.zero,
                        "near trigger selects a site without enabling distant beams or changing the city "+sector);
                    var other=instruments.LabelPoint((sector+1)%6);
                    Input(1,handAt+n*.049f+(other-label),toward,0,1,other);
                    Require(trial.Sky.Target==sector,"no held trigger repeat on adjacent sectors "+sector);
                }
                for(int sector=0;sector<6;sector++)
                {
                    Vector3 label=instruments.LabelPoint(sector),n=instruments.SurfaceNormal;
                    var toward=Quaternion.LookRotation(-n);
                    Input(1,label+n*.39f,toward);
                    var handAt=label-(h.RawIndex-h.Palm);
                    Input(1,handAt+n*.124f,toward);
                    for(int step=5;step>=1;step--)Input(1,handAt+n*(.015f*step),toward);
                    Require(trial.Sky.Target==sector,"contact assist at 15 mm from label "+sector);
                    var sweep=instruments.LabelPoint((sector+1)%6)-label;
                    for(int i=1;i<=9;i++)Input(1,handAt+n*.015f+sweep*i/9f,toward);
                    Require(trial.Sky.Target==sector,"sliding across the relief does not rearm the finger "+sector);
                }
                // Direct-only selection on both tilted relief positions.
                for(int layout=0;layout<=1;layout++)
                {
                    instruments.SetRadarReach(layout==1);
                    for(int i=0;i<6;i++)
                    {
                        Vector3 target=instruments.LabelPoint(i);
                        At(5,target,.69f);
                        Vector3 normal=instruments.SurfaceNormal;
                        var wrist=Quaternion.LookRotation(-normal);
                        int beforeTarget=trial.Sky.Target;
                        Input(1,target+normal*.38f,wrist,0,1,target);
                        Input(1,target+normal*.38f,wrist);
                        Require(beforeTarget==trial.Sky.Target&&h.Line.localScale==Vector3.zero,
                            "no remote radar hit "+layout+" / "+i);
                        var origin=target-(h.RawIndex-h.Palm);
                        for(int n=18;n>=-2;n--)Input(1,origin+normal*(.012f*n),wrist);
                        Require(trial.Sky.Target==i&&h.Sector==i,"direct radar name "+layout+" / "+i);
                        CheckVertices(h,"name "+layout+" / "+i);
                    }
                }
                instruments.SetRadarReach(false);
                

                // The city is rebuilt per mission. Touch an actual piece of
                // pavement rather than a synthetic plane in a test room.
                Vector3 street=city.Viewpoint(0);
                At(3,street);
                Eye.transform.SetPositionAndRotation(street,Quaternion.identity);
                var down=Quaternion.LookRotation(Vector3.down,front);
                var pavement=new Vector3(street.x,city.StreetHeight(street.z),street.z);
                Input(1,pavement+up*.48f,down);
                Input(1,pavement-up*.2f,down);
                Trace("pavement");
                Require(h.Skin.Gap(SurfaceId.City)<.007f&&h.Grip.position.y>pavement.y+.08f,
                    "street surface stops the glove outside the station");

                // Replay controller sweeps across machine edges, not just
                // centred on the correct interactive part.
                foreach(int id in new[]{Gate,Pump,Moisture,Release,Door,StopBar})
                {
                    Vector3 middle=trial.Point(id);
                    int zone=Zone[id];
                    var face=Face(zone);
                    At(zone,middle,.68f);
                    float worst=0,divergence=0;
                    for(int i=0;i<148;i++)
                    {
                        float phase=i*.084f;
                        Vector3 free=middle+Rotate(zone,new Vector3(.255f*Mathf.Sin(phase*.83f),
                            .142f*Mathf.Sin(phase*1.52f),-.244f-.235f*Mathf.Cos(phase)));
                        Quaternion q=Quaternion.LookRotation(face)*Quaternion.Euler(22*Mathf.Sin(phase*1.8f),
                            31*Mathf.Cos(phase),61*Mathf.Sin(phase*.81f));
                        Input(1,free,q,.21f+.18f*Mathf.Sin(phase*1.18f),.51f+.45f*Mathf.Cos(phase*1.51f));
                        worst=Mathf.Max(worst,h.Skin.Overlap);
                        divergence=Mathf.Max(divergence,Vector3.Distance(free,h.Grip.position));
                    }
                    Debug.Log($"STRESS {id} divergence {divergence:F3} max overlap {worst:F5}");
                    Require(worst<.001f&&divergence>.015f,"glove slides past the solid exterior of "+id);
                }
                // A portable part can be carried across the bay by a seated
                // player. An immovable actuator still locks artificial walking.
                trial=new RainTrial(true,0,career);
                trial.StartRepairPractice(Cool);trial.Torch=trial.PanelOpen=trial.Isolated=true;
                var coolant=Reach(Cool,trial.Point(Cool));
                Input(1,coolant-Face(4)*.11f,Quaternion.LookRotation(Face(4)),1);
                var rigBefore=rig.position;
                feet=Eye.transform.position;
                feet.z=-4.26f;
                Eye.transform.position=feet;Eye.transform.rotation=Quaternion.LookRotation(Face(4));
                Walk(Vector2.right,.1f);
                Require(Mathf.Abs(rig.position.x-rigBefore.x)>.04f&&h.Held==Cool&&spot==4,
                    "player may sidestep with a loose part");
                ReadController(h,null,false,frame);
                Require(trial.Moving<0&&h.Held<0,"loss of tracking cancels the carry without fitting anything");
                trial=new RainTrial(true,0,career);
                Reach(Heat,trial.Point(Heat));
                rigBefore=rig.position;
                Walk(Vector2.right,.1f);
                Require(rigBefore==rig.position,"walking stays locked on fixed machine grips");
                ReadController(h,null,false,frame);
                
                Debug.Log($"MESH SUMMARY {meshSamples} visible vertices, max intrusion {meshWorst:F5} m");
                Require(meshSamples>100000&&meshWorst<.001f,"real render vertices clear the sampled surfaces");
                CheckAnatomy();
                Debug.Log($"ENVELOPE {covered} samples, exposed {exposed:F5} m");
                Require(covered>27500&&exposed<.00054f,"contact skin encloses the fingers and palm at rest, half-flexion and full grip");
                MeasureHands();
                Require(peak<.001f,"all measured surfaces clear the glove to within 1 mm");
                Debug.Log($"TOUCH SUMMARY checked {samplesChecked} frames, max overlap {peak:F5} m");
            }
            finally
            {
                InputSystem.RemoveDevice(l);InputSystem.RemoveDevice(r);
                h.Show(false);hands[0].Show(false);xr=false;
            }
        }
    }
}

namespace Tempest
{
    public sealed partial class Station
    {
        // Make one tiny contact patch just beyond each fingertip. A full
        // width plate alone cannot prove which of the five fingers stopped it.
        void CheckAnatomy()
        {
            Vector3 centre=Eye.transform.position+Vector3.forward*.36f-Vector3.up*.14f;
            float dt=1f/72;
            for(int side=0;side<2;side++)
            {
                var h=hands[side];
                h.Show(true);
                var probe=new HandCollision();
                var skin=h.Glove;
                skin.HasLight=false;
                float Place(TouchSpace room,Vector3 position,float grip=0,float trigger=0,HandCollision other=null)
                {
                    h.Grip.SetPositionAndRotation(position,Quaternion.identity);
                    skin.Pose(grip,trigger,null,null);
                    return probe.Resolve(room,skin,h.Grip,Eye.transform,position,-1,dt,other,false);
                }
                for(int n=0;n<3;n++)
                {
                    probe.Reset();Place(new TouchSpace{Enabled=true},centre,n*.5f,n*.5f);
                    CheckCoverage(h,probe,n);
                }
                for(int digit=0;digit<5;digit++)
                {
                    probe.Reset();
                    var room=new TouchSpace{Enabled=true};
                    Place(room,centre);
                    int tip=probe.LinkStart(digit+1)-1;
                    Vector3 direction=(probe.Centre(tip)-probe.Centre(tip-1)).normalized;
                    var post=probe.Centre(tip)+direction*(.046f+probe.Radius(tip));
                    room.AddStatic(TouchShape.Ball(post,Vector3.one*.006f),60+digit);
                    float pulse=Place(room,centre+direction*.125f);
                    Debug.Log($"DIGIT {side} {digit} {probe.Fingers} {probe.DigitGap(digit):F5} {pulse:F2} {probe.Overlap:F4}");
                    Require((probe.Fingers&(1<<digit))!=0&&probe.DigitGap(digit)<.002f&&
                        probe.Overlap<.0005f&&pulse>0,"individual finger sweep "+side+" / "+digit);
                    Require(Vector3.Dot(probe.Centre(tip)-post,direction)<0,"finger remains on near face "+side+" / "+digit);
                }
                var blank=new TouchSpace{Enabled=true};
                probe.Reset();Place(blank,centre,0,.39f);
                var bendingTip=probe.Centre(probe.LinkStart(1)-1);
                probe.Reset();Place(blank,centre);
                var initial=skin.Finger(2);
                blank.AddStatic(TouchShape.Ball(bendingTip,Vector3.one*.005f),70);
                Place(blank,centre,.8f,.39f);
                float bend=Quaternion.Angle(initial.First,skin.Finger(2).First);
                Debug.Log($"BEND {side} limited {probe.Limited} other moved {bend:F1} clipped {probe.Overlap:F4}");
                Require((probe.Limited&1)!=0&&(probe.Limited&4)==0&&bend>18&&probe.Overlap<.0005f,
                    "an obstructed index finger does not freeze its neighbours "+side);
                var pressure=new TouchSpace{Enabled=true};
                pressure.AddStatic(TouchShape.Box(centre+Vector3.forward*.216f,new Vector3(.35f,.34f,.002f),Quaternion.identity));
                probe.Reset();Place(pressure,centre);
                float gentle=0;
                for(int i=1;i<=86;i++)gentle=Mathf.Max(gentle,Place(pressure,centre+Vector3.forward*(i*.0013f)));
                var held=probe.Position;
                float repeat=0;
                for(int i=0;i<30;i++)repeat+=Place(pressure,centre+Vector3.forward*.25f+Vector3.right*(.002f*i));
                Require(repeat==0&&Mathf.Abs(probe.Position.x-held.x-.058f)<.002f,"hand slides on glass without repeated impulses "+side);
                for(int i=0;i<7;i++)Place(pressure,centre);
                float bang=Place(pressure,centre+Vector3.forward*.78f);
                Debug.Log($"IMPACT {side} soft {gentle:F3} hard {bang:F3} slide {repeat:F3}");
                Require(gentle>0&&bang>gentle*1.6f&&probe.Overlap<.0005f,"faster impact stronger than light brush "+side);
                probe.Reset();var returning=new TouchSpace{Enabled=true};
                Place(returning,centre);
                returning.AddStatic(TouchShape.Box(centre+Vector3.forward*.111f,new Vector3(.35f,.34f,.002f),Quaternion.identity));
                h.Grip.SetPositionAndRotation(centre,Quaternion.identity);
                float delayed=probe.Resolve(returning,skin,h.Grip,Eye.transform,centre,-1,0,null,false);
                Require(delayed>0&&Place(returning,centre)==0,"late moving contact taps the still hand once "+side);
                var other=hands[1-side];
                other.Skin.Reset();
                other.Grip.SetPositionAndRotation(centre+Vector3.right*.21f,Quaternion.identity);
                other.Glove.Pose(.4f,0,null,null);
                var both=new TouchSpace{Enabled=true};
                other.Skin.Resolve(both,other.Glove,other.Grip,Eye.transform,other.Grip.position,-1,dt,null,false);
                probe.Reset();Place(both,centre);
                Place(both,centre+Vector3.right*.38f,0,0,other.Skin);
                Require(probe.Closest==SurfaceId.OtherHand&&probe.Position.x<other.Skin.Position.x&&probe.Overlap<.001f,
                    "opposite gloves cannot sweep through each other "+side);
            }
        }

        void MeasureHands()
        {
            var clock=new System.Diagnostics.Stopwatch();
            int frames=160;
            void Bench(int area,Vector3 contact,string name)
            {
                spot=area;
                var forward=Face(area);
                var wrist=Quaternion.LookRotation(forward);
                Eye.transform.SetPositionAndRotation(contact-forward*.55f+Vector3.up*.21f,wrist);
                DropAll();Draw(.05f);
                foreach(var hand in hands)hand.Skin.Reset();
                for(int step=-8;step<frames;step++)
                {
                    if(step==0)clock.Restart();
                    for(int pass=0;pass<2;pass++)
                    {
                        Surfaces.Refresh();
                        for(int i=0;i<2;i++)
                        {
                            var hand=hands[i];
                            var position=contact+Vector3.right*((i==0?-1:1)*.091f+Mathf.Sin(step*.06f)*.075f)
                                -forward*(.10f+Mathf.Cos(step*.05f)*.04f);
                            hand.Grip.SetPositionAndRotation(position,wrist);
                            hand.Glove.Pose(.04f,0,null,null);
                            hand.Skin.Resolve(Surfaces,hand.Glove,hand.Grip,Eye.transform,position,-1,
                                pass==0?1f/72:0,hands[1-i].Skin,pass==1);
                        }
                    }
                }
                clock.Stop();
                Debug.Log($"COST {name} {clock.Elapsed.TotalMilliseconds/frames:F3} ms per simulated frame / both hands / two passes. {Surfaces.Count} shapes");
            }
            Bench(2,trial.Point(Release),"lever");
            Bench(5,instruments.SitePoint(3),"relief");
            Bench(4,trial.Point(Cartridge),"cabinet");
        }
    }
}

namespace Tempest
{
    public sealed partial class Forge
    {
        internal static readonly System.Collections.Generic.Dictionary<Transform,Vector3[]> GloveVertices=new();
        partial void InspectVertices(System.Collections.Generic.List<Vector3> points)
        {
            for(Transform t=Root;t;t=t.parent)
            {
                if(t.name!="Glove anchor")continue;
                GloveVertices[Root]=new System.Collections.Generic.List<Vector3>(
                    new System.Collections.Generic.HashSet<Vector3>(points)).ToArray();
                return;
            }
        }
    }

    public sealed partial class Station
    {
        int meshSamples,covered;
        float meshWorst,exposed;
        readonly System.Collections.Generic.List<TouchShape> checkGeometry=new();
        void CheckCoverage(Hand hand,HandCollision skin,int pose)
        {
            foreach(var pair in Forge.GloveVertices)
            {
                var joint=pair.Key;
                if(!joint||!joint.gameObject.activeInHierarchy||!joint.IsChildOf(hand.Grip)||joint==hand.Glove.Sleeve)continue;
                float miss=0;Vector3 location=Vector3.zero;
                var m=joint.localToWorldMatrix;
                foreach(var v in pair.Value)
                {
                    var p=m.MultiplyPoint3x4(v);
                    covered++;
                    float best=1;
                    for(int i=0;i<skin.ProbeCount;i++)best=Mathf.Min(best,(p-skin.Centre(i)).magnitude-skin.Radius(i));
                    if(best>miss){miss=best;location=v;}
                    if(pose==0&&hand==hands[0]&&best>.00048f)
                        Debug.Log($"MISS {joint.name} {v:F4} outside {best:F5}");
                }
                exposed=Mathf.Max(exposed,miss);
                if(miss>.0004f)Debug.Log($"COVERAGE {pose} {joint.name} {location:F4} miss {miss:F5}");
            }
        }
        void CheckVertices(Hand hand,string label)
        {
            var root=hand.Grip;
            var radius=Vector3.one*.36f;
            Surfaces.Collect(root.position-radius,root.position+radius,checkGeometry);
            float worst=0;
            int obstacle=0;
            Transform worstLink=null;
            Vector3 local=Vector3.zero;
            foreach(var pair in Forge.GloveVertices)
            {
                var joint=pair.Key;
                if(!joint||!joint.gameObject.activeInHierarchy||!joint.IsChildOf(root))continue;
                var m=joint.localToWorldMatrix;
                foreach(var v in pair.Value)
                {
                    meshSamples++;
                    Vector3 point=m.MultiplyPoint3x4(v);
                    for(int i=0;i<checkGeometry.Count;i++)
                    {
                        var shape=checkGeometry[i];
                        if(!shape.Near(point,0))continue;
                        float penetration=-shape.Distance(point,out _);
                        if(penetration<=worst)continue;
                        worst=penetration;worstLink=joint;local=v;obstacle=shape.Id;
                    }
                }
            }
            if(worst>.0001f)
            {
                Vector3 v=worstLink.TransformPoint(local);
                float best=1;
                for(int i=0;i<hand.Skin.ProbeCount;i++)
                    best=Mathf.Min(best,Vector3.Distance(v,hand.Skin.Centre(i))-hand.Skin.Radius(i));
                Debug.Log($"VERTEX {label} {worstLink.name} {local:F3} vs {obstacle} {worst:F5} position {v:F4} coverage {best:F4} root {root.position:F4} {Surfaces.DebugBodies(hand.Skin)}");
            }
            meshWorst=Mathf.Max(meshWorst,worst);
        }
    }
}
