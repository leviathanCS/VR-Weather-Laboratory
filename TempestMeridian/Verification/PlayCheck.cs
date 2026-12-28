using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.OpenXR.Features.Interactions;
using static Tempest.RainTrial;

namespace Tempest
{
    // Compiled into the verification player only. Exercise the same contact,
    // latch, pumping and travel paths as the desktop and controller inputs.
    public sealed partial class Station
    {
        int checkErrors;
        bool checkEnded;
        int leftImpulses,rightImpulses;
        float lastImpulse;
        partial void SimulatedFeedback(XRControllerWithRumble controller,Vector2 impulse)
        {
            if(impulse.x==0)return;
            if(controller==XRController.leftHand)leftImpulses++;
            else if(controller==XRController.rightHand)rightImpulses++;
            lastImpulse=impulse.x;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-tempestCheck")<0)return;
            Application.runInBackground=true;
            // Keep injected devices enabled when another window takes focus.
            // Focus loss in the game itself is still tested separately.
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            var instance=FindAnyObjectByType<Station>();
            if(!instance)
            {
                Debug.LogError("TEMPEST PLAY CHECK: no station in active scene.");
                Application.Quit(1);
                return;
            }
            Application.logMessageReceived+=(msg,trace,type)=>
            {
                if(type==LogType.Error || type==LogType.Exception || type==LogType.Assert)instance.checkErrors++;
            };
            instance.StartCoroutine(instance.CheckTimeout());
            instance.StartCoroutine(instance.CheckPlayer());
        }

        IEnumerator CheckTimeout()
        {
            yield return new WaitForSecondsRealtime(135);
            if(checkEnded)yield break;
            Debug.LogError("TEMPEST PLAY CHECK timed out after 135 seconds.");
            Application.Quit(1);
        }

        void Require(bool ok,string detail)
        {
            if(ok) Debug.Log("PASS: "+detail);
            else Debug.LogError("CHECK FAILED: "+detail);
        }

        IEnumerator Shot(string name)
        {
            refresh=0;
            if(paused)yield return new WaitForSecondsRealtime(.20f);
            yield return null;
            yield return new WaitForEndOfFrame();
            var img=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            try
            {
                img.ReadPixels(new Rect(0,0,img.width,img.height),0,0);
                img.Apply();
                string builds=Application.isEditor ? Path.GetFullPath("Builds") :
                    Path.GetFullPath(Path.Combine(Application.dataPath,
                        Application.platform==RuntimePlatform.OSXPlayer?"../..":".."));
                var dir=Path.Combine(builds,"Captures");
                Directory.CreateDirectory(dir);
                File.WriteAllBytes(Path.Combine(dir,name+".png"),img.EncodeToPNG());
                Debug.Log("CAPTURED "+name+" "+img.width+"x"+img.height);
            }
            finally { Destroy(img); }
        }

        Ray CheckRay(Vector3 world)
        {
            Vector3 pixel=Eye.WorldToScreenPoint(world);
            if(pixel.z<=0 || pixel.x<0 || pixel.x>=Screen.width || pixel.y<0 || pixel.y>=Screen.height)
                Debug.LogError("Outside player viewport: "+world+" projects to "+pixel);
            return Eye.ScreenPointToRay(pixel);
        }

        void RayDrag(int id, Vector3 movement)
        {
            var h=hands[1];
            h.Active=true;
            Vector3 start=trial.Point(id);
            if(id==Hose)start-=Vector3.forward*.164f;
            Act(h,CheckRay(start),false);
            Act(h,CheckRay(start),true);
            Require(h.Held==id && !h.Near,"ray grabbed control "+id+" in bay "+spot);
            // Keep the entire gesture in one frame so the real mouse cannot
            // interleave an accidental release between two synthetic samples.
            for(int j=1;j<=6;j++) Act(h,CheckRay(start+movement*(j/6f)),true);
            Act(h,CheckRay(start+movement),false);
            Require(h.Held<0 && !h.Down,"released control "+id);
        }

        void CheckSectors()
        {
            int target=trial.Sky.Target;
            bool configured=trial.TargetSet;
            for(int i=0;i<6;i++)
            {
                Ray ray=CheckRay(instruments.SitePoint(i));
                var h=hands[1]; Act(h,ray,false);Act(h,ray,true);Act(h,ray,false);
                Require(trial.Sky.Target==target&&trial.TargetSet==configured,"preview a sector without moving the helm "+i);
            }
        }
        void CheckRadarScoring()
        {
            // Run real rain long enough to finish the first objective if it were aimed.
            // Isolate resources, discoveries and clocks from the live player.
            for(int i=0;i<2;i++)
            {
                var sim=new RainTrial(false,0,new Career{Started=true,RadarTrained=true},0){Armed=true,Uncovered=true};
                if(i==1){sim.Change(Wheel,.4f);sim.Drop(Wheel);}
                sim.Change(Heat,.65f);sim.Change(Moisture,.77f);sim.Change(Mist,.75f);
                sim.Change(Release,1);sim.Drop(Release);
                for(int frame=0;frame<160;frame++)sim.Tick(.05f,false,false);
                Require(sim.Sim.Applied&&Forecast.Has(sim.Sim.ActiveMask,Forecast.Rain)&&!sim.AimConfirmed&&
                    sim.Next==Wheel&&sim.Harvest==0&&sim.Progress==0&&!sim.AwaitingStop&&!sim.Over,
                    i==0?"untargeted rain cannot water the field":"rain sent to the wrong sector cannot water the field");
            }
        }
        void ClickPart(int id)
        {
            var ray=CheckRay(trial.Point(id));var h=hands[1];
            Act(h,ray,false);Require(h.Hot==id,"hit part "+id+" in "+spot);
            Act(h,ray,true);Act(h,ray,false);
        }
        void LiftLatch(int id)
        {
            ClickPart(id);Require(trial.Allowed(id),"tap cannot unlatch "+id);
            RayDrag(id,Vector3.up*RainTrial.Range(id));
            Require(!trial.Allowed(id),"manual stroke releases latch "+id);
        }
        void ShopPress(int button)
        {
            var h=hands[1];var aim=CheckRay(ShopPoint(button));
            Act(h,aim,false);Act(h,aim,true);Act(h,aim,false);
        }
        void CheckVibration()
        {
            var strong=HapticImpulse(0,.24f,.045f);
            var medium=HapticImpulse(1,.24f,.045f);
            Require(career.Vibration==0&&strong.x>.50f&&strong.y>.065f&&strong.x>medium.x&&
                medium.x>=.24f&&medium.y>=.045f,"strong haptics by default, distinct medium strength");
            Require(HapticImpulse(0,.65f,.067f).x==1&&HapticImpulse(2,1,.1f)==Vector2.zero,
                "heavy detent reaches full strength and muted haptics suppress even strong impacts");
            foreach(int setting in new[]{1,2,0})
            {
                CheckKey(209);
                Require(career.Vibration==setting&&Career.Load(career.Save()).Vibration==setting,
                    "comfort menu stores vibration setting "+setting);
            }
        }

        IEnumerator CheckStore()
        {
            var h=hands[1];
            int funds=career.Credits;
            Require(spot==6&&shop<0&&shopHand==null&&samples.Length==8,"shop opens with all eight parts and no paid selection");
            for(int i=0;i<samples.Length;i++)
            {
                Vector3 p=ShopSite(i);
                bool separate=true;
                for(int j=0;j<i;j++)separate&=Vector3.Distance(p,ShopSite(j))>.18f;
                var render=samples[i].GetComponentInChildren<MeshRenderer>();
                Require(separate&&samples[i].gameObject.activeInHierarchy&&render&&render.enabled&&
                    Vector3.Distance(samples[i].position,p)<.08f,"distinct physical shelf model "+i);
                CheckRay(p);
            }
            Require(!paymentLight.gameObject.activeSelf,"empty counter has no pay light");
            yield return Shot("14-kiosk");
            ShopPress(2);
            Require(career.Order<0&&career.Credits==funds,"empty counter cannot charge the player");

            void PickSample(int id)
            {
                var ray=CheckRay(ShopSite(id));
                Act(h,ray,false);Act(h,ray,true);
                Require(shop==id&&shopHand==h&&h.Held<0,"mouse takes shelf sample "+id);
            }

            // While the model is held, suppress external mouse polling between
            // synthetic rays. The normal camera, animation and guide still draw.
            Vector3 home=ShopSite(0);
            PickSample(0);
            aligned=false;
            try
            {
                yield return new WaitForSecondsRealtime(.42f);
                Quaternion initial=samples[0].rotation;
                Require(Vector3.Distance(samples[0].position,home)>.18f,"display sample moves off its shelf for inspection");
                for(int j=1;j<=6;j++)
                    Act(h,CheckRay(home+Rotate(6,new Vector3(.155f,.068f,0))*(j/6f)),true);
                yield return new WaitForSecondsRealtime(.18f);
                Require(shopHand==h&&Quaternion.Angle(samples[0].rotation,initial)>2f,"mouse drag rotates the held sample");
                yield return Shot("14-inspect");
                var overPay=CheckRay(ShopPoint(2));
                Act(h,overPay,true);Act(h,overPay,false);
            }
            finally {aligned=true;}
            yield return new WaitForSecondsRealtime(.5f);
            Require(shopHand==null&&shop==0&&career.Order<0&&career.Credits==funds&&
                Vector3.Distance(samples[0].position,ShopPoint(0))<.2f,"release over the payment button only docks the preview");
            Require(paymentLight.gameObject.activeInHierarchy,"pay light comes on only for available and affordable stock");
            yield return Shot("14-checkout");
            var standRay=CheckRay(ShopPoint(0));
            Act(h,standRay,false);Act(h,standRay,true);
            Require(shopHand==h&&shop==0&&career.Credits==funds,"picked up the part from the counter for a second look");
            Act(h,standRay,false);
            yield return new WaitForSecondsRealtime(.44f);
            PickSample(5);Act(h,CheckRay(ShopSite(5)),false);
            yield return new WaitForSecondsRealtime(.5f);
            Require(shop==5&&Vector3.Distance(samples[0].position,home)<.08f,"choosing another item returns the previous sample");
            ShopPress(2);
            Require(career.Order<0&&career.Credits==funds&&buyLegend.text=="Zamčeno","viewing a locked item cannot unlock or charge it");
            ShopPress(1);
            yield return new WaitForSecondsRealtime(.5f);
            Require(shop<0&&shopHand==null&&Vector3.Distance(samples[5].position,ShopSite(5))<.08f,
                "return control clears the selection and restores the shelf");

            // Verify pickup on the rest of the physical shelf, including both
            // outside edges, without granting money or unlocking anything.
            foreach(int id in new[]{2,3,4,6,7})
            {
                PickSample(id);Act(h,CheckRay(ShopSite(id)),false);
                yield return new WaitForSecondsRealtime(.46f);
                Require(shop==id&&shopHand==null&&career.Order<0&&career.Credits==funds,
                    "shelf part can be inspected without buying "+id);
            }
            PickSample(1);OpenPage(0);
            Require(paused&&shopHand==null&&shop<0&&career.Credits==funds,"pause cancels a held sample without a purchase");
            OpenPage(-1);Act(h,CheckRay(home),false);
            yield return new WaitForSecondsRealtime(.5f);
            PickSample(7);
            Travel(6);Act(h,CheckRay(ShopSite(7)),false);
            yield return new WaitForSecondsRealtime(.5f);
            Require(spot==6&&shop<0&&shopHand==null&&career.Credits==funds,"recentring returns the sample without buying");
            PickSample(0);Act(h,CheckRay(home),false);
            yield return new WaitForSecondsRealtime(.5f);
            var confirm=CheckRay(ShopPoint(2));
            Act(h,confirm,false);Act(h,confirm,true);Act(h,confirm,true);Act(h,confirm,false);
            Require(career.Order==0&&career.Credits==funds-Career.Price[0]&&!career.Has(0)&&
                Career.Load(career.Save()).Order==0,"separate payment creates exactly one saved delivery");
            float deadline=Time.realtimeSinceStartup+5;
            while(trial.Delivery<1&&Time.realtimeSinceStartup<deadline)yield return null;
            Require(trial.Next==Crate&&trial.Delivery==1,"paid order exposes the physical delivery instead of the display");
            LiftLatch(Crate);
            yield return new WaitForSecondsRealtime(.54f);
            yield return Shot("14-built");
            PlaceItem(Unit);
            Require(trial.Next==Wire&&!career.Has(0),"unpacked dynamo still needs the cable");
            PlaceItem(Wire);
            Require(career.Has(0)&&career.Order<0&&career.Credits==funds-Career.Price[0]&&trial.Sim.ChargeMax==160,
                "installation grants the purchased upgrade at no further cost");
            yield return new WaitForSecondsRealtime(.95f);
            Require(shop<0&&samples[1].gameObject.activeInHierarchy,"shelves reopen after physical installation");
            PickSample(0);Act(h,CheckRay(home),false);
            yield return new WaitForSecondsRealtime(.46f);
            ShopPress(2);
            Require(career.Order<0&&!paymentLight.gameObject.activeSelf&&buyLegend.text=="Zapojeno"&&
                career.Credits==funds-Career.Price[0],"installed equipment remains viewable but cannot be purchased twice");
        }
        void PlaceItem(int id)
        {
            Require(trial.Allowed(id),"item available "+id);
            RayDrag(id,Rotate(Zone[id],Target(id)-Base(id)));
        }
        void SetLever(int id,float target)
        {
            float amount=target-trial.Setting(id);
            bool rotary=Rotary(id);
            float width=id==Wheel?.74f:id==Ignition||id==Collar?.29f:.46f;
            RayDrag(id,Rotate(spot,rotary?Vector3.right*(width*amount):Vector3.up*(RainTrial.Range(id)*amount)));
            if(id==Ignition||id==StopBar)return;
            Require(Mathf.Abs(trial.Setting(id)-target)<.012f,"control "+id+" at "+target);
        }

        void CheckKey(int id)
        {
            var key=keys.Find(k=>k.id==id && Visible(k));
            if(key==null)throw new InvalidOperationException("No visible guide key "+id);
            if(paused)
            {
                foreach(var k in keys)
                {
                    if(!Visible(k))continue;
                    if(k.area.xMin< -516||k.area.xMax>516||k.area.yMin< -348||k.area.yMax>348)
                        throw new InvalidOperationException("Button outside the tablet "+k.id+" on page "+page);
                    if(k!=key && k.area.Overlaps(key.area))
                        throw new InvalidOperationException("Overlapping tablet targets "+k.id+" and "+id+" on page "+page);
                }
            }
            var center=key.area.center;
            Ray ray=CheckRay(hud.TransformPoint(new Vector3(center.x,center.y,0)));
            Require(FindButton(ray,out _)==id,"guide button "+id+" hit");
            Act(hands[1],ray,false);
            Act(hands[1],ray,true);
            Act(hands[1],ray,false);
        }

        IEnumerator Journey(int next)
        {
            if(next==0&&training==3)CheckKey(0);
            else {CheckKey(87);CheckKey(70+next);}
            yield return new WaitForSecondsRealtime(.45f);
            for(int i=0;i<12 && transition>0;i++)yield return null;
            Require(spot==next && destination<0 && !shutter.enabled && aligned,"arrived in bay "+next);
        }

        IEnumerator Rebound()
        {
            yield return new WaitForSecondsRealtime(.46f);
            for(int i=0;i<15 && trial.Stroke>.001f;i++)yield return null;
            Require(trial.Stroke<.001f,"pump returned to top");
        }

        IEnumerator RepairExercise(int part,bool first)
        {
            yield return new WaitForSecondsRealtime(.62f);
            for(int i=0;i<20&&transition>0;i++)yield return null;
            Require(!paused&&spot==4&&trial.Free&&trial.RepairLesson&&trial.Blackout&&trial.Next==Lamp,
                "practice outage starts at the cabinet with the lamp, part "+part);
            Require(!trial.Allowed(part)&&!trial.Allowed(Ignition),"no live replacement or premature restart");
            if(first)
            {
                Require(!career.RepairTrained&&!career.RadarTrained,"first outage precedes radar training");
                yield return Shot("53-repair-outage");
            }
            ClickPart(Lamp);
            Require(trial.Torch&&trial.Next==Door,"lamp reveals the cabinet");
            LiftLatch(Door);
            Require(trial.Next==Cut&&!trial.Allowed(part),"open door still requires isolation");
            if(first)yield return new WaitForSecondsRealtime(.48f);
            LiftLatch(Cut);
            Require(trial.Isolated&&trial.Next==part&&!trial.Allowed(Ignition),"isolate before replacing part "+part);
            if(first)
            {
                yield return new WaitForSecondsRealtime(.42f);
                yield return Shot("54-repair-isolated");
                ClickPart(part);
                Require(trial.Moving<0&&trial.Next==part&&!trial.Sim.Fused,"dropping a fuse away from the socket cannot repair the panel");
            }
            PlaceItem(part);
            Require(trial.Down&&trial.Next==Ignition,"installed part requires a deliberate restart "+part);
            ClickPart(Ignition);
            Require(trial.Down&&trial.Next==Ignition,"click alone cannot restart the generator");
            SetLever(Ignition,1);
            yield return new WaitForSecondsRealtime(.30f);
            Require(trial.Sim.Powered&&!trial.Down&&!trial.Blackout,"key restores power "+part);
            if(first)yield return Shot("55-repair-complete");
            yield return new WaitForSecondsRealtime(1.95f);
            for(int i=0;i<30&&(trial.RepairLesson||transition>0);i++)yield return null;
            Require(career.RepairTrained&&Career.Load(career.Save()).RepairTrained,"completed practice is saved "+part);
            Require(!trial.RepairLesson&&trial.Free&&CompletedIn(0)==0,"practice cannot advance missions");
            if(!first)Require(!paused&&spot==4&&!trial.RadarLesson,"replayed repair leaves player at the cabinet");
        }

        IEnumerator CheckPlayer()
        {
            // The first player frames can still carry the outgoing Unity splash fade.
            yield return new WaitForSecondsRealtime(2.5f);
            Require(verification && !xr && aligned && trial.Free && spot==2 && training==1&&!paused,"first visit opens interactive training");
            Require(Application.productName==GameTitle.Name&&Application.version==GameTitle.Version,
                "player identity "+Application.productName+" "+Application.version);
            yield return Shot("01-look");
            Act(hands[1],CheckRay(signalPoint),true);
            Act(hands[1],CheckRay(signalPoint),false);
            Require(training==1,"must actually aim first");
            LookAround(new Vector2(242,109));yield return null;yield return null;
            Require(training==2 && messageUntil==0,"mouse look turns toward the beacon and clears previous prompt");
            yield return Shot("40-beacon");
            Act(hands[1],CheckRay(signalPoint),true);
            Act(hands[1],CheckRay(signalPoint),false);
            Require(training==3,"button press verified");
            yield return Journey(0);
            Require(spot==0 && training==4,"learn to travel to the water supply");
            Require(!trial.Connected && trial.Sim.Water==0 && trial.Next==Hose,"empty tank and hose first");
            yield return Shot("41-water");
            var gateRay=CheckRay(trial.Point(Gate));
            Act(hands[1],gateRay,true);
            Require(!Held(Gate) && trial.Valve==0,"gate locked before connecting feed");
            Act(hands[1],gateRay,false);
            RayDrag(Hose,new Vector3(.127f,-.21f,0));
            Require(!trial.Connected && trial.Nozzle==Rest,"missed socket returns hose");
            RayDrag(Hose,new Vector3(Port.x-Rest.x,Port.y-Rest.y,0));
            Require(trial.Connected && trial.Nozzle==Port && trial.Next==Collar,"coupling seated");
            SetLever(Collar,1);
            Require(trial.Next==Gate,"coupling locked");
            SetLever(Gate,1);
            Require(trial.Next==Pump,"valve open");
            for(int i=1;i<=3;i++)
            {
                SetLever(Pump,1);
                Require(trial.Strokes==i && Mathf.Abs(trial.Sim.Water-i*(100f/3))<.01f,"water measured after stroke "+i);
                yield return Rebound();
            }
            Require(trial.Next==Door && trial.Sim.Water==100,"full reservoir");
            Require(training==0,"training completion requires three successful strokes");
            yield return new WaitForSecondsRealtime(.16f);
            yield return Shot("42-tank");
            CheckKey(4);
            float stopped=trial.Elapsed;
            yield return Shot("42-manual");
            var liveTrial=trial;
            CheckKey(32);yield return null;Require(career.Muted,"sound control during training");
            CheckKey(32);
            CheckKey(202);yield return Shot("133-trigger");
            CheckKey(201);yield return Shot("134-grip");
            CheckKey(201);yield return Shot("135-turn");
            CheckKey(201);yield return Shot("136-walk");
            CheckKey(200);Require(paused&&page==0&&trial==liveTrial&&trial.Elapsed==stopped,"controller lesson preserves the open game");
            CheckKey(88);yield return Shot("73-comfort");
            CheckVibration();
            CheckKey(81);CheckKey(82);CheckKey(83);CheckKey(84);CheckKey(80);
            Require(!career.Smooth && career.LeftHand && career.SmallTurns && career.HeightOffset==-1 && career.Precise,"VR comfort toggles");
            CheckKey(81);CheckKey(82);CheckKey(83);CheckKey(85);CheckKey(80);
            Require(career.Smooth&&!career.LeftHand&&!career.SmallTurns&&!career.Precise&&career.HeightOffset==0,"defaults to smooth movement");
            CheckKey(169);
            Require(paused && menu.gameObject.activeSelf && trial.Elapsed==stopped,"help pauses the trial");
            CheckKey(18);
            Require(!paused,"resume from help");
            yield return Journey(4);
            yield return Shot("51-generator");
            LiftLatch(Door);
            yield return new WaitForSecondsRealtime(.52f);
            yield return Shot("52-service");
            PlaceItem(Cartridge); PlaceItem(Lead);
            yield return Shot("52-connected");
            SetLever(Ignition,1);
            Require(!trial.Down && trial.Sim.Powered,"generator started by key");
            yield return new WaitForSecondsRealtime(.32f);
            Require(PreparingDrill&&trial.Sim.Powered&&action.text.Contains("cvičný"),"a practice warning separates the successful start from the outage");
            float drillDeadline=Time.realtimeSinceStartup+4;
            while(PreparingDrill&&Time.realtimeSinceStartup<drillDeadline)yield return null;
            yield return RepairExercise(Cartridge,true);
            Require(!paused&&spot==5&&career.Started&&!career.RadarTrained&&trial.Free&&trial.RadarLesson&&trial.Next==Wheel,
                "commissioning leads to practice at the real radar");
            Require(trial.GoalSite==4&&trial.Sky.Target==3&&!trial.AimConfirmed,"practice starts one detent before the port");
            yield return Shot("01-radar-practice");
            var relief=transform.Find("Observatory/Tower relief/Catchments");
            var requested=relief.Find("Requested area");
            var windCourse=relief.Find("Isobar/Course");
            Require(requested.gameObject.activeInHierarchy&&!windCourse.gameObject.activeInHierarchy&&
                Vector3.Distance(requested.position,instruments.SitePoint(trial.GoalSite))<.021f,
                "radar lesson has one arrow, anchored over the requested sector");
            Require(action.enabled&&action.text.Contains(trial.TurnDirection)&&phase.enabled&&
                phase.text.Contains(trial.Site(trial.GoalSite).ToUpperInvariant()),"radar guide shows the turn direction and destination");
            CheckSectors();
            OpenPage(Home);
            Require(!paused&&trial.RadarLesson,"tablet cannot bypass unfinished practice");
            ClickPart(Wheel);
            Require(trial.RadarLesson&&!career.RadarTrained&&!trial.AimConfirmed,"a radar tap cannot complete practice");
            SetLever(Wheel,.4f);
            Require(trial.Sky.Target==2&&trial.RadarLesson&&!career.RadarTrained&&!trial.AimConfirmed&&trial.Next==Wheel&&
                messageUntil>Time.unscaledTime&&message==trial.WheelInstruction,
                "wrong sector keeps the lesson active");
            SetLever(Wheel,trial.GoalSite*.2f);
            yield return null;
            Require(!paused&&spot==5&&trial.Free&&!trial.RadarLesson&&career.RadarTrained&&Career.Load(career.Save()).RadarTrained,
                "releasing over the port remembers radar training without opening the tablet");
            Require(CompletedIn(0)==0&&trial.AimConfirmed,"practice confirms aim without mission credit");
            yield return Shot("01-radar-confirmed");
            Require(action.enabled&&action.text.Contains(TabletKey),"success prompts the tablet shortcut");
            CheckKey(4);CheckKey(203);
            Require(!paused&&trial.RadarLesson&&spot==5&&!trial.AimConfirmed&&career.RadarTrained,
                "replay practice from help without resetting career training");
            SetLever(Wheel,trial.GoalSite*.2f);
            yield return null;
            Require(!trial.RadarLesson&&trial.AimConfirmed&&CompletedIn(0)==0&&!paused,"practice replay gives no mission credit");
            CheckKey(17);
            Require(paused&&page==Home&&career.Started&&trial.Free&&routeAtlas,"tablet shortcut opens the RouteChart after radar practice");
            CheckKey(18);
            int credits=career.Credits;
            int[] parts={Cartridge,Cell,Cool,Spare};
            for(int i=0;i<parts.Length;i++)
            {
                CheckKey(4);CheckKey(204);
                Require(paused&&page==RepairPage,"repair menu opens from help");
                if(i==0)yield return Shot("56-repair-menu");
                CheckKey(205+i);
                yield return RepairExercise(parts[i],false);
            }
            CheckKey(4);CheckKey(204);CheckKey(205);
            yield return new WaitForSecondsRealtime(.55f);
            Require(trial.RepairLesson&&trial.Blackout,"restart fuse drill before skipping");
            CheckKey(12);
            yield return null;
            Require(paused&&page==Home&&trial.Free&&!trial.Down&&!trial.RepairLesson&&career.RepairTrained&&
                career.RadarTrained&&career.Credits==credits&&CompletedIn(0)==0,"skip restores idle power and map without changing progress");
            liveTrial=trial;stopped=trial.Elapsed;
            yield return Shot("02-route");
            for(int i=0;i<10;i++)
            {
                CheckKey(130+i);
                Require(page==Region&&chapter==i,"browse city "+i);
                for(int m=0;m<5;m++)
                {
                    CheckKey(40+m);
                    Require(page==Brief&&selectedJob==i*5+m,"pick mission "+selectedJob);
                    Require(keys.Exists(k=>k.id==36&&Visible(k))==(i==0),"launch availability "+selectedJob);
                    if(i==1&&m==1)yield return Shot("03-locked");
                    CheckKey(126);
                }
                CheckKey(122);
            }
            CheckKey(130);yield return Shot("04-porto");
            CheckKey(40);yield return Shot("05-brief");
            Require(trial==liveTrial&&trial.Free&&trial.Elapsed==stopped,"no preview launches the generator");
            CheckKey(36);
            Require(trial.Guided&&!paused&&trial.Job==0&&trial.GoalSite==0&&trial.Sky.Target==1&&!trial.TargetSet&&
                trial.Assisted&&!trial.Timed&&spot==5&&trial.Next==Wheel,"first mission starts at radar with guidance but no automatic aim");
            yield return Shot("06-first-radar");
            CheckRadarScoring();
            liveTrial=trial;
            CheckKey(17);CheckKey(130);CheckKey(44);CheckKey(36);
            Require(page==ConfirmSwitch&&trial==liveTrial,"explicit confirmation before switching");
            CheckKey(123);
            Require(!paused&&trial==liveTrial,"stay on task");
            CheckKey(17);CheckKey(125);yield return Shot("06-current");CheckKey(62);
            Require(!paused&&trial==liveTrial&&trial.Next==Wheel&&!trial.TargetSet,"quick resume preserves the radar task");
            ClickPart(Wheel);
            RayDrag(Wheel,Rotate(5,Vector3.right*.025f));
            Require(!trial.TargetSet&&!trial.AimConfirmed&&trial.Next==Wheel&&trial.Sky.Target==1,"tap and partial turn cannot confirm the field");
            SetLever(Wheel,trial.GoalSite*.2f);
            Require(trial.TargetSet&&trial.AimConfirmed&&trial.Sky.Target==trial.GoalSite&&trial.Next!=Wheel,
                "release over the field advances to the climate controls");
            Require(messageUntil>Time.unscaledTime&&message.Contains(trial.Site(trial.GoalSite)),"confirmation names the selected field");
            yield return Journey(1);
            SetLever(Heat,.65f);
            SetLever(Moisture,.77f);
            Require(trial.Next==Mist,"humidity set");
            SetLever(Mist,.75f);
            SetLever(Blower,.3f);
            Require(trial.Next==Cover && !trial.Sim.Applied,"climate staged until discharge");
            yield return Shot("43-climate");
            yield return Journey(2);
            yield return Shot("44-release");
            LiftLatch(Cover);
            yield return new WaitForSecondsRealtime(.35f);
            var safety=transform.Find("Observatory/Discharge interlocks/Safety");
            var armed=safety?safety.Find("Armed"):null;
            var cap=safety?safety.GetComponentInChildren<MeshRenderer>():null;
            Require(safety&&safety.gameObject.activeInHierarchy&&cap&&cap.enabled&&armed&&!armed.gameObject.activeSelf&&
                Vector3.Distance(safety.localPosition,Base(Safety))<.001f,"safety button visible and unlit after lifting the cover");
            yield return Shot("44-safety-ready");
            ClickPart(Safety);Require(trial.Armed,"safety interlock released");
            yield return new WaitForSecondsRealtime(.20f);
            Require(safety&&safety.gameObject.activeInHierarchy&&armed&&armed.gameObject.activeInHierarchy&&
                Vector3.Distance(safety.localPosition,Base(Safety)+Vector3.forward*.015f)<.001f&&
                cap&&cap.enabled&&cap.gameObject.activeInHierarchy,"pressed safety stays visible with check light and 15 mm travel");
            yield return Shot("44-safety-armed");
            // Exercise a live outage as well as the no-stakes drill. This must
            // reset the interlock, but keep the job, steering and weather mix.
            trial.Sim.Breakdown(Forecast.Defect.Fuse);
            yield return new WaitForSecondsRealtime(.36f);
            Require(trial.Blackout&&!trial.RepairLesson&&!trial.Armed&&!trial.Uncovered&&trial.Next==Lamp&&
                safety.gameObject.activeInHierarchy&&!armed.gameObject.activeSelf&&
                Vector3.Distance(safety.localPosition,Base(Safety))<.001f,"real fault returns the button without removing it");
            Require(phase.text.Contains("VÝPADEK")&&action.text.Contains("rozvaděči"),"live outage points to the service bay");
            yield return Journey(4);
            ClickPart(Lamp);LiftLatch(Door);LiftLatch(Cut);PlaceItem(Cartridge);SetLever(Ignition,1);
            Require(trial.Guided&&trial.Job==0&&trial.AimConfirmed&&trial.Next==Cover,"live repair resumes the same aim and recipe");
            yield return Journey(2);
            LiftLatch(Cover);ClickPart(Safety);Require(trial.Armed,"safety works again after repair");
            SetLever(Release,1);
            Require(trial.Sim.Applied && trial.Sim.Transition>0,"lever starts formation");
            yield return new WaitForSecondsRealtime(1.13f);
            yield return Shot("71-burst");
            yield return new WaitForSecondsRealtime(1.47f);
            for(int i=0;i<24 && trial.Sim.Scene[0]<.67f;i++)yield return null;
            Require(trial.Sim.Scene[0]>.67f && Forecast.Has(trial.Sim.ActiveMask,Forecast.Rain),"rain reaches city");
            Require(trial.CanPull && trial.Lever==0,"discharge returns to idle");
            yield return Shot("45-rain");
            float until=Time.realtimeSinceStartup+9;
            while(!trial.AwaitingStop&&Time.realtimeSinceStartup<until)yield return null;
            SetLever(StopBar,1);yield return null;
            Require(trial.Won&&trial.Stars==3&&!paused&&spot==2&&CompletedIn(0)==1,"no result teleport or forced tablet");
            yield return Shot("07-earned");
            CheckKey(17);CheckKey(130);yield return Shot("08-stars");
            // First city completion itself is tested by RouteSimulationChecks.
            // Set up four additional rated rows to exercise the newly unlocked UI.
            for(int job=1;job<5;job++){career.Stars[job]=1+(job%3);career.Settle(job,true,career.Stars[job],0);}
            career=Career.Load(career.Save());
            CheckKey(122);yield return Shot("09-unlocked");
            CheckKey(131);yield return Shot("10-mountain");
            CheckKey(41);yield return Shot("11-deadline");CheckKey(36);
            Require(!paused&&trial.Job==6&&trial.Timed&&trial.Next==Wheel&&!trial.Assisted&&spot==5,"second city uses manual radar and a deadline");
            yield return Shot("12-radar");
            CheckSectors();CheckKey(17);CheckKey(125);
            float left=trial.Remaining;
            yield return Shot("13-current");
            Require(trial.Remaining==left,"tablet freezes the deadline");
            CheckKey(63);yield return Shot("13-tip");
            Require(paused&&trial.Assisted&&activeTip.text==trial.Task.Hint,"opt in to help");
            CheckKey(62);
            CheckKey(17);CheckKey(130);CheckKey(44);CheckKey(36);CheckKey(124);
            Require(!paused&&trial.Job==4&&level==0&&!trial.TargetSet&&spot==5&&trial.Next==Wheel,"switch and replay requires a fresh aim");
            var routeBeforeShop=career;
            career=Career.Load(career.Save());
            Begin(true,0);
            yield return Journey(6);
            Require(!career.Available(5)&&career.Available(1),"gradual workshop unlock");
            yield return CheckStore();
            career=routeBeforeShop;Begin(true,0);
            yield return Journey(2);
            CheckKey(17);CheckKey(65);CheckKey(22);yield return Shot("15-atlas");CheckKey(18);
            float wind=trial.Sky.Wind,heading=trial.Sky.Heading;
            trial.Sky.Wind=0;Draw(0);
            Require(!windCourse.gameObject.activeInHierarchy&&!requested.gameObject.activeInHierarchy,
                "no wind marker in still air outside a mission");
            trial.Sky.Wind=.68f;trial.Sky.Heading=163;Draw(0);
            Require(windCourse.gameObject.activeInHierarchy&&
                Mathf.Abs(Mathf.DeltaAngle(windCourse.localEulerAngles.y,163))<.01f,
                "wind vane follows the live heading outside guided aiming");
            trial.Sky.Wind=wind;trial.Sky.Heading=heading;
            Walk(Vector2.up,1f);
            Require(feet.z<=-2.18f,"walking straight into the console stops before the equipment");
            Walk(Vector2.right,2.55f/3.2f);
            yield return Shot("16-window-aisle");
            Walk(Vector2.up,2);
            Walk(Vector2.left,2.55f/3.2f);
            Require(Mathf.Abs(feet.x)<.05f&&feet.z>.65f&&feet.z<=.73f&&spot==2,
                "desktop player follows the aisle to the panoramic glass");
            yield return Shot("16-window");
            Walk(Vector2.right,2.55f/3.2f);
            Walk(Vector2.down,(feet.z-Stand(2).z)/3.2f);
            Walk(Vector2.left,2.55f/3.2f);
            Require(Vector3.Distance(feet,Stand(2))<.05f,"walk back from the window to the console");
            Require(Passable(new Vector3(2.55f,0,-3.18f),new Vector3(2.55f,0,.4f))
                && Passable(new Vector3(2.55f,0,.4f),new Vector3(0,0,.4f))
                && !Passable(Stand(2),new Vector3(0,0,.4f))&&!ClearAisle(-2.51f,-1.45f)&&!ClearAisle(0,.84f),
                "blink path at the window respects the glass, console and lift");
            try { CheckControllers(); }
            catch(Exception e) { Debug.LogException(e); }
            checkEnded=true;
            Debug.Log("TEMPEST PLAY CHECK COMPLETE. Errors: "+checkErrors);
            Application.Quit(checkErrors==0?0:1);
        }

        void ClickControl(int id)
        {
            var h=hands[1];var aim=CheckRay(trial.Point(id));Act(h,aim,false);Act(h,aim,true);Act(h,aim,false);
        }

        void CheckControllers()
        {
            // Generated device events cover binding and world alignment, not native
            // tracking accuracy, optical quality, physical feel or vibration.
            var commissioned=career;
            Require(commissioned.Started&&commissioned.Completed(0)==Career.PerCity,"XR route fixture includes the second city");
            career=new Career();
            trial=new RainTrial(true,0,career);
            paused=false;training=spot=level=0;
            destination=-1;transition=0;
            xr=true;
            Hands();
            InputSystem.RegisterLayout<UnityEngine.XR.OpenXR.Input.HapticControl>("Haptic");
            InputSystem.RegisterLayout<UnityEngine.XR.OpenXR.Input.PoseControl>("Pose");
            InputSystem.RegisterLayout<OculusTouchControllerProfile.OculusTouchController>();
            InputSystem.RegisterLayout<MetaQuestTouchPlusControllerProfile.QuestTouchPlusController>();
            var l=InputSystem.AddDevice<OculusTouchControllerProfile.OculusTouchController>();
            var r=InputSystem.AddDevice<MetaQuestTouchPlusControllerProfile.QuestTouchPlusController>();
            try
            {
                InputSystem.SetDeviceUsage(l,CommonUsages.LeftHand);
                InputSystem.SetDeviceUsage(r,CommonUsages.RightHand);
                Require(XRController.leftHand==l && XRController.rightHand==r,"Touch and Touch Plus hand assignment");
                rig.SetPositionAndRotation(new Vector3(1,.4f,-1),Quaternion.Euler(0,35,0));
                Eye.transform.SetPositionAndRotation(Stand(0),Quaternion.identity);
                FitGuide();
                void Send(int index,XRController d,Vector3 aim,float trigger,float grip,Vector3? palm=null,float twist=0,Vector2 stick=default,bool primary=false,bool secondary=false)
                {
                    Vector3 origin=Stand(spot==6?6:0)+new Vector3(index==0?-.18f:.18f,-.2f,.15f);
                    using(StateEvent.From(d,out var evt))
                    {
                        d["isTracked"].WriteValueIntoEvent(1f,evt);
                        d["trackingState"].WriteValueIntoEvent(3,evt);
                        d["devicePosition"].WriteValueIntoEvent(rig.InverseTransformPoint(palm??origin),evt);
                        d["deviceRotation"].WriteValueIntoEvent(Quaternion.Inverse(rig.rotation)*Quaternion.Euler(0,0,twist),evt);
                        d["pointerPosition"].WriteValueIntoEvent(rig.InverseTransformPoint(origin),evt);
                        d["pointerRotation"].WriteValueIntoEvent(Quaternion.Inverse(rig.rotation)*Quaternion.LookRotation(aim-origin),evt);
                        d["trigger"].WriteValueIntoEvent(trigger,evt);
                        d["grip"].WriteValueIntoEvent(grip,evt);
                        d["thumbstick"].WriteValueIntoEvent(stick,evt);
                        d["primaryButton"].WriteValueIntoEvent(primary?1f:0f,evt);
                        d["secondaryButton"].WriteValueIntoEvent(secondary?1f:0f,evt);
                        InputState.Change(d,evt);
                    }
                    ReadController(hands[index],d,index==0,1f/72);
                }
                StartControllerLessons(true);var pt=hud.position;
                Send(0,l,pt,1,0);Send(0,l,pt,0,0);Require(lessonStep==1,"XR trigger lesson");
                Send(1,r,pt,0,1,pt);Send(1,r,pt,0,1,pt-Vector3.up*.16f);Require(lessonStep==2,"XR pull lesson");
                Send(1,r,pt,0,0);Send(1,r,pt,0,1,pt);Send(1,r,pt,0,1,pt,-55);Send(1,r,pt,0,0);
                Require(lessonStep==3,"XR wrist twist lesson");
                Vector3 beforePractice=rig.position;
                Send(0,l,pt,0,0,stick:Vector2.up);
                Require(lessonStep==4&&rig.position==beforePractice,"XR walk practice does not move the rig");
                Send(1,r,pt,0,0,stick:Vector2.right);
                Require(lessonStep==5&&!hands[1].Turned,"XR practice turn stays isolated");
                Send(0,l,pt,0,0,primary:true);
                Require(lessonStep==6&&ControllerLessonActive,"XR map shortcut training");
                Send(1,r,pt,0,0,primary:true);
                Require(lessonStep==7&&transition==0,"XR approach shortcut training");
                Send(0,l,pt,0,0);Send(1,r,pt,0,0);
                Send(1,r,pt,0,0,secondary:true);
                Require(lessonStep==8&&!ControllerLessonActive,"finish the eight steps with B");
                Send(1,r,pt,0,0);
                Require(!paused&&!ControllerLessonActive,"leave practice without changing current trial");
                Vector3 hose=trial.Point(Hose),socket=trial.Point(Socket),gate=trial.Point(Gate);
                Send(0,l,hose,0,1,hose);
                Require(hands[0].Near && hands[0].Held==Hose,"left direct grip with transformed rig");
                Send(0,l,socket,0,0,socket);
                Require(trial.Connected && trial.Nozzle==Port,"left hand docks hose");
                var sleeve=trial.Point(Collar);
                Send(1,r,sleeve,0,1,sleeve);
                Send(1,r,sleeve,0,1,sleeve,-115);
                Send(1,r,sleeve,0,0,sleeve,-115);
                Require(trial.Lock>.8f,"Touch Plus locks sleeve");
                Send(1,r,gate,0,1,gate);
                Send(1,r,gate,0,0,gate);
                Require(trial.Valve==0,"XR stationary grip cannot open a valve");
                Send(1,r,gate,0,1,gate);
                Send(1,r,gate,0,1,gate,-115);
                Send(1,r,gate,0,0,gate,-115);
                Require(trial.Valve>.99f && hands[1].TrackedGrip,"Touch Plus wrist turns gate");
                // Small orientation drift cannot change the active axis after capture.
                trial.Valve=0;
                Send(1,r,gate,0,1,gate);
                Send(1,r,gate,0,1,gate+Vector3.right*.003f,-2.4f);
                Require(trial.Valve==0,"valve ignores stationary tracking noise");
                Send(1,r,gate,0,1,gate,-30);
                Send(1,r,gate,0,1,gate-Vector3.right*.18f,-32);
                Require(Mathf.Abs(trial.Valve-32f/120)<.003f,"wrist stays in control while palm drifts against the turn");
                Send(1,r,gate,0,0,gate-Vector3.right*.18f,-32);
                trial.Valve=0;
                Vector3 rim=gate+Vector3.up*.184f;
                Vector3 rim60=gate+Quaternion.Euler(0,0,-60)*Vector3.up*.184f;
                Send(1,r,gate,0,1,rim);
                Send(1,r,gate,0,1,rim60);
                Send(1,r,gate,0,1,rim60,86);
                Require(Mathf.Abs(trial.Valve-.5f)<.005f,"rim grip ignores opposing wrist movement");
                Send(1,r,gate,0,0,rim60,86);
                Send(1,r,gate,0,1,gate,-161);
                Send(1,r,gate,0,1,gate,139);
                Send(1,r,gate,0,0,gate,139);
                Require(trial.Valve>.99f,"regrip and rotate across the wrist angle seam");
                Vector3 pump=trial.Point(Pump);
                Send(0,l,pump,1,0);
                Send(1,r,pump,1,0);
                Require(hands[0].Held==Pump && hands[1].Held<0,"exclusive pump ownership");
                Send(0,l,pump-Vector3.up*.458f,1,0);
                Send(0,l,pump-Vector3.up*.458f,0,0);
                Send(1,r,pump,0,0);
                Require(trial.Strokes==1 && hands[0].TrackedTrigger && hands[1].TrackedTrigger,"XR ray stroke with both triggers tracked");
                Require(hands[0].Glove!=null && hands[1].Glove!=null,"gloves and wrist instruments");
                var vr=trial;
                career=commissioned;
                trial=new RainTrial(true,0,career);
                OpenPage(Home);
                Vector3 messageAim=hud.TransformPoint(keys.Find(k=>k.id==131&&Visible(k)).area.center);
                Send(1,r,messageAim,0,0);Send(1,r,messageAim,1,0);Send(1,r,messageAim,0,0);
                Require(page==Region&&chapter==1&&trial.Free,"XR pointer previews the second city");
                OpenPage(Home);
                var contact=messageAim-hands[1].Glove.Point+hands[1].Palm;
                Send(1,r,messageAim,0,0,contact);
                Require(page==Region&&chapter==1,"tracked fingertip opens the same mission list");
                OpenPage(-1);
                spot=2;
                Eye.transform.SetPositionAndRotation(Stand(2),Quaternion.identity);FitGuide();GlobeTick(0);
                // Check the two rows of lettering from both eyes across the supported heights.
                for(int side=0;side<2;side++)
                {
                    bool clear=true;
                    Vector3 coil=trial.Point(Jumper)+Vector3.right*(Target(Jumper).x-Base(Jumper).x);
                    for(int offset=-2;offset<=2;offset++)
                    {
                        Vector3 viewer=Stand(2)+new Vector3(side==0?-.035f:.035f,offset*.08f,0);
                        foreach(var text in new[]{globeText,globeStatus})
                        for(int letter=-4;letter<=4;letter++)
                        {
                            var p=text.transform.position+text.transform.right*(letter*.05f)+Vector3.up*.023f;
                            float u=(coil.z-viewer.z)/(p.z-viewer.z);
                            clear&=u>=1||(Vector3.Lerp(viewer,p,u)-coil).sqrMagnitude>.101f*.101f;
                        }
                    }
                    Require(clear,"globe label clears the connected coil at all heights, eye "+side);
                    XRController input=side==0?(XRController)l:r;
                    Vector3 cradle=trial.Point(Pad);
                    Send(side,input,cradle,0,0,cradle);
                    Send(side,input,cradle,0,1,cradle);
                    Require(paused&&padHand==hands[side]&&page==Home&&holdPad,"tracked tablet pickup "+side);
                    Vector3 raised=Stand(2)+new Vector3(side==0?-.18f:.18f,-.21f,.45f);
                    Send(side,input,cradle,0,1,raised);
                    Require((hud.position-raised).magnitude<.3f,"tablet follows hand "+side);
                    Vector3 click=hud.TransformPoint(keys.Find(k=>k.id==130&&Visible(k)).area.center);
                    XRController pointer=side==0?(XRController)r:l;
                    Send(1-side,pointer,click,0,0);Send(1-side,pointer,click,1,0);Send(1-side,pointer,click,0,0);
                    Require(paused&&page==Region&&chapter==0&&padHand==hands[side],"other hand opens the Porto mission list "+side);
                    void PointAt(int id)
                    {
                        Vector3 target=hud.TransformPoint(keys.Find(k=>k.id==id&&Visible(k)).area.center);
                        Send(1-side,pointer,target,0,0);Send(1-side,pointer,target,1,0);Send(1-side,pointer,target,0,0);
                    }
                    PointAt(44);
                    Require(page==Brief&&selectedJob==4&&padHand==hands[side]&&holdPad,
                        "held tablet previews mission five without starting it "+side);
                    PointAt(126);PointAt(122);PointAt(139);PointAt(40);
                    Require(page==Brief&&selectedJob==45&&trial.Free&&!keys.Exists(k=>k.id==36&&Visible(k)),
                        "locked city allows previews only "+side);
                    PointAt(126);PointAt(122);PointAt(131);PointAt(41);
                    Require(page==Brief&&selectedJob==6&&trial.Free&&keys.Exists(k=>k.id==36&&Visible(k)),
                        "selecting a timed mission leaves the clock stopped "+side);
                    Send(side,input,cradle,0,0,cradle);
                    Require(!paused&&padHand==null,"return to charging stand "+side);
                }
                Require(!trial.Allowed(Release),"idle station cannot launch weather");
                void AimWithTouch()
                {
                    spot=5;
                    Eye.transform.SetPositionAndRotation(Stand(5),Quaternion.Euler(0,180,0));FitGuide();
                    var helm=trial.Point(Wheel);
                    Send(1,r,helm,0,1,helm);Send(1,r,helm,0,0,helm);
                    Require(!trial.TargetSet,"stationary grip cannot confirm the helm");
                    int original=trial.Sky.Target;
                    var moved=helm+Rotate(5,Vector3.right*((trial.GoalSite*.2f-trial.Setting(Wheel))*.74f));
                    Send(1,r,helm,0,1,helm);
                    Send(1,r,helm,0,1,moved);
                    Require(Held(Wheel)&&trial.Sky.Target==trial.GoalSite&&!trial.AimConfirmed&&trial.WheelInstruction=="Pusť volant",
                        "on-target grip shows the release instruction and still awaits release");
                    ReadController(hands[1],null,false,1f/72);
                    Send(1,r,helm,0,1,moved);
                    Require(!Held(Wheel)&&!trial.SteeringNow&&trial.Sky.Target==original&&!trial.TargetSet,
                        "tracking loss cancels the turn and ignores the still-held grip");
                    Send(1,r,helm,0,0,helm);
                    Send(1,r,helm,0,1,helm);
                    Send(1,r,helm,0,1,moved);
                    Send(1,r,helm,0,0,moved);
                    Require(trial.TargetSet&&trial.AimConfirmed&&trial.Sky.Target==trial.GoalSite,"rear helm works with tracked palm");
                }
                var savedMissionCount=career.StarsCount;
                trial=new RainTrial(true,0,career);
                trial.StartRadarPractice();
                Require(trial.RadarLesson&&trial.Next==Wheel,"returning VR operator can practise with a real mission save");
                AimWithTouch();
                Require(!trial.RadarLesson&&waitingForMap&&career.StarsCount==savedMissionCount,
                    "Touch Plus completes radar training without altering the route");
                waitingForMap=false;
                trial=new RainTrial(false,0,career,0){Armed=true,Uncovered=true};
                Require(!trial.TargetSet&&trial.Next==Wheel&&trial.Assisted&&!trial.Timed,
                    "Porto manual aim with assistance and no deadline");
                AimWithTouch();
                spot=2;Eye.transform.SetPositionAndRotation(Stand(2),Quaternion.identity);FitGuide();
                var bar=trial.Point(Release);
                Send(0,l,bar,0,1,bar);Send(0,l,bar,0,0,bar);
                Require(!trial.Sim.Applied&&trial.Lever==0,"grip and release alone never move a lever");
                Send(0,l,bar,0,1,bar);
                var halfway=bar-Vector3.up*.235f;
                Send(0,l,halfway,0,1,halfway);
                Require(Mathf.Abs(trial.Lever-.47f)<.015f&&!trial.Sim.Applied,"physical lever follows the controller halfway");
                float gripDepth=Vector3.Dot(hands[0].Grip.position-trial.Point(Release),Face(2));
                Require(gripDepth<-.016f,"glove remains in front of curved handle at mid-stroke");
                Send(0,l,halfway,0,1,halfway-Vector3.up*.001f);
                Require(Mathf.Abs(trial.Lever-.47f)<.0001f,"small hand tremor cannot change lever position");
                Send(0,l,halfway,0,0,halfway);
                Require(!trial.Sim.Applied,"short release stroke cannot start weather");
                for(int t=0;t<20;t++)trial.Tick(.05f,false,false);
                var lowered=bar-Vector3.up*.46f;
                Send(0,l,bar,0,1,bar);Send(0,l,lowered,0,1,lowered);
                Send(0,l,lowered,0,0,lowered);
                Require(trial.Sim.Applied,"physical lever stroke activates weather");
                var runningTrial=trial;
                trial=new RainTrial(false,0,career,0){Armed=true,Uncovered=true};
                trial.Change(Wheel,trial.GoalSite*.2f);trial.Drop(Wheel);
                int releaseSounds=0;
                trial.Sound=cue=>{if(cue=="lever")releaseSounds++;};
                var shortPull=bar-Vector3.up*.33f;
                Send(0,l,bar,0,1,bar);Send(0,l,shortPull,0,1,shortPull);
                Send(0,l,shortPull,0,0,shortPull);
                Require(releaseSounds==0&&!trial.Sim.Applied,"no false release sound just below detent");
                for(int t=0;t<20;t++)trial.Tick(.05f,false,false);
                Send(0,l,bar,0,1,bar);Send(0,l,lowered,0,1,lowered);
                Require(trial.ReadyToRelease(Release)&&!trial.Sim.Applied,"ready cue precedes actual release");
                ReadController(hands[0],null,true,1f/72);
                Send(0,l,bar,0,1,bar);
                Require(!Held(Release)&&!trial.Sim.Applied,"lost tracking cancels stroke and waits for grip release");
                Send(0,l,bar,0,0,bar);
                for(int t=0;t<20;t++)trial.Tick(.05f,false,false);
                Send(0,l,bar,0,1,bar);Send(0,l,lowered,0,1,lowered);Send(0,l,lowered,0,0,lowered);
                Require(releaseSounds==1&&trial.Sim.Applied,"one valid stroke produces exactly one release sound");
                trial=runningTrial;GlobeTick(0);
                var frontPin=planet.TransformPoint(globePins[level]*.303f);
                Send(0,l,frontPin,0,0,frontPin);Send(0,l,frontPin,0,1,frontPin);Send(0,l,frontPin,0,0,frontPin);
                Require(page==Region&&chapter==level&&paused,"near-hand globe opens mission list");
                Vector3 currentAim=hud.TransformPoint(keys.Find(k=>k.id==40&&Visible(k)).area.center);
                Send(1,r,currentAim,0,0);Send(1,r,currentAim,1,0);Send(1,r,currentAim,0,0);
                Require(page==CurrentPage&&trial==runningTrial&&trial.Sim.Applied,"globe preserves the active weather");
                OpenPage(-1);
                trial=new RainTrial(false,1,career,5);level=1;spot=5;
                Require(!trial.TargetSet&&!trial.Assisted&&trial.Next==Wheel,"second city requires manual radar targeting");
                AimWithTouch();
                for(int site=0;site<6;site++)
                {
                    Vector3 target=instruments.SitePoint(site);
                    Require(instruments.HitSector(new Ray(Vector3.zero,Vector3.down),target,true,out _)==site,"direct palm sector "+site);
                }
                // Repeat the cabinet gestures on an isolated fuse fault with tracked hands.
                spot=4;level=0;
                trial=new RainTrial(true,0,new Career{Started=true});
                trial.StartRepairPractice(Cartridge);
                Eye.transform.SetPositionAndRotation(Stand(4),Quaternion.Euler(0,180,0));FitGuide();
                void ServiceGrip(int id,Vector3 motion)
                {
                    Vector3 origin=trial.Point(id),end=origin+Rotate(4,motion);
                    Send(1,r,origin,0,1,origin);
                    Send(1,r,origin,0,1,end);
                    Send(1,r,origin,0,0,end);
                }
                Require(trial.RepairLesson&&trial.Blackout&&trial.Next==Lamp,"XR service starts in darkness");
                ServiceGrip(Lamp,Vector3.zero);
                Require(TorchGrip()==hands[1].Grip,"torch follows the controller that picked it up");
                ServiceGrip(Door,Vector3.up*RainTrial.Range(Door));
                ServiceGrip(Cut,Vector3.zero);
                Require(trial.Torch&&trial.Next==Cut&&!trial.Isolated,"XR breaker needs a downward stroke");
                ServiceGrip(Cut,Vector3.up*RainTrial.Range(Cut));
                Require(trial.Isolated&&trial.Next==Cartridge,"XR breaker isolated");
                ServiceGrip(Cartridge,Target(Cartridge)-Base(Cartridge));
                Require(trial.Next==Ignition&&trial.Sim.Fused,"XR replacement enters the fuse socket");
                ServiceGrip(Ignition,Vector3.right*.29f);
                Require(!trial.Down&&trial.Sim.Powered,"XR key restores power");
                spot=6;level=0;career=new Career{Started=true,Credits=410};
                trial=new RainTrial(true,0,career);
                Eye.transform.SetPositionAndRotation(Stand(6),Quaternion.Euler(0,180,0));FitGuide();
                void SettleDisplay()
                {
                    for(int i=0;i<8;i++)DrawShop(.1f);
                }
                void TouchPay()
                {
                    var buy=ShopPoint(2);
                    Send(1,r,buy,0,0,buy);Send(1,r,buy,1,0,buy);
                    Send(1,r,buy,1,0,buy);Send(1,r,buy,0,0,buy);
                }
                SettleDisplay();
                var sampleStart=ShopSite(3);
                Send(0,l,sampleStart,0,0,sampleStart);Send(0,l,sampleStart,0,1,sampleStart);
                Require(shopHand==hands[0]&&shop==3,"left Touch grip takes a locked sample for inspection");
                var inHand=Stand(6)+new Vector3(.21f,-.19f,-.54f);
                Send(0,l,inHand,0,1,inHand);
                SettleDisplay();
                var neutral=samples[3].rotation;
                Send(0,l,inHand,0,1,inHand,54);
                SettleDisplay();
                Require(Vector3.Distance(samples[3].position,inHand)<.35f&&Quaternion.Angle(neutral,samples[3].rotation)>20f,
                    "held 3D sample follows controller translation and wrist roll");
                TouchPay();
                Require(shopHand==hands[0]&&career.Order<0&&career.Credits==410,"other hand cannot buy a held sample");
                Send(0,l,inHand,0,0,inHand,54);
                SettleDisplay();TouchPay();
                Require(shop==3&&career.Order<0&&career.Credits==410&&buyLegend.text=="Zamčeno","XR checkout rejects a locked module");
                var dynamo=ShopSite(0);
                Send(1,r,dynamo,0,0,dynamo);Send(1,r,dynamo,0,1,dynamo);
                Require(shopHand==hands[1]&&shop==0,"right Touch Plus grip selects another model");
                ReadController(hands[1],null,false,1f/72);
                Send(1,r,dynamo,0,1,dynamo);SettleDisplay();
                Require(shopHand==null&&shop<0&&career.Order<0&&Vector3.Distance(samples[0].position,dynamo)<.08f,
                    "tracking loss returns the held model and ignores a still-held grip");
                Send(1,r,dynamo,0,0,dynamo);
                career.Credits=Career.Price[0]-1;
                Send(1,r,dynamo,1,0);
                Require(shopHand==hands[1]&&shop==0,"seated player can take an out-of-reach part using the trigger ray");
                Send(1,r,inHand,1,0,inHand);Send(1,r,inHand,0,0,inHand);
                SettleDisplay();TouchPay();
                Require(shop==0&&career.Order<0&&career.Credits==Career.Price[0]-1,"insufficient funds cannot place an XR order");
                career.Credits=410;
                SettleDisplay();
                OnApplicationFocus(true);
                Require(r.enabled&&l.enabled,"simulated Touch controllers enabled for payment");
                leftImpulses=rightImpulses=0;
                TouchPay();
                Require(rightImpulses==1&&leftImpulses==0&&lastImpulse==1,
                    "payment starts with a full impulse in the purchasing hand");
                Require(hands[1].PurchaseTailPending&&!hands[0].PurchaseTailPending,"only the hand pressing buy receives the second payment impulse");
                hands[1].AdvanceFeedback(Time.unscaledTime+.12f);
                Require(rightImpulses==1,"payment motor pauses between the two pulses");
                hands[1].AdvanceFeedback(Time.unscaledTime+.165f);
                Require(rightImpulses==2&&leftImpulses==0&&lastImpulse>.8f&&lastImpulse<1&&
                    !hands[1].PurchaseTailPending,"receipt sends the distinct second payment impulse");
                hands[0].PurchasePulse();
                OnApplicationFocus(false);
                hands[0].AdvanceFeedback(Time.unscaledTime+.165f);
                Require(leftImpulses==1&&!hands[0].PurchaseTailPending,
                    "loss of focus cancels the queued payment tap on Touch");
                OnApplicationFocus(true);
                career.Vibration=2;
                hands[1].PurchasePulse();
                Require(!hands[1].PurchaseTailPending&&rightImpulses==2,"muting vibration disables both payment impulses");
                career.Vibration=0;
                Require(career.Order==0&&career.Credits==410-Career.Price[0],"holding checkout trigger charges once for the docked sample");
                career=commissioned;
                spot=3;feet=city.Viewpoint(0);Eye.transform.SetPositionAndRotation(feet,Quaternion.identity);
                Vector3 cityStart=feet;var rigStart=rig.position;
                for(int n=0;n<36;n++)Send(0,l,cityStart+Vector3.forward,0,0,stick:Vector2.up);
                Require(feet.z>cityStart.z+.3f&&spot==3&&(feet-cityStart-(rig.position-rigStart)).magnitude<.001f,"left stick walks in town and preserves tracking space");
                Send(0,l,cityStart+Vector3.forward,0,0);
                QuickApproach();Require(destination==2,"return to the tower without opening the tablet");
                destination=-1;transition=0;
                spot=2;feet=Stand(2);Eye.transform.SetPositionAndRotation(feet,Quaternion.identity);
                var rigAtDesk=rig.position;
                void StickWalk(Vector2 direction,int frames)
                {
                    for(int n=0;n<frames;n++)Send(0,l,feet+Vector3.forward,0,0,stick:direction);
                }
                StickWalk(Vector2.right,107);StickWalk(Vector2.up,185);StickWalk(Vector2.left,107);
                Require(Mathf.Abs(feet.x)<.05f&&feet.z>.65f&&feet.z<=.73f&&spot==2&&
                    (feet-Stand(2)-(rig.position-rigAtDesk)).magnitude<.01f,
                    "VR stick follows the aisle to the window and stops at the glass");
                StickWalk(Vector2.right,107);StickWalk(Vector2.down,163);StickWalk(Vector2.left,107);
                Require(Vector3.Distance(feet,Stand(2))<.05f,"VR stick can exit the window aisle");
                for(int n=0;n<285;n++)Send(0,l,feet+Vector3.forward,0,0,stick:Vector2.right);
                Require(spot==1&&feet.x>6.1f,"continuous VR walk from the tower through the workshop door");
                Send(0,l,feet+Vector3.forward,0,0);
                spot=0;trial=vr;
                Eye.transform.SetPositionAndRotation(Stand(0),Quaternion.identity);
                FitGuide();ignoreStick=false;feet=Stand(0);
                var floorAim=new Ray(Stand(0)-Vector3.up*.29f,new Vector3(1,-.65f,0));
                Require(PointFloor(hands[0],Vector2.up,floorAim,false)&&plotting&&validFloor,"teleport arc hits unobstructed floor");
                Require(PointFloor(hands[0],Vector2.zero,floorAim,false)&&blink&&transition>0,"release submits teleport");
                transition=0;destination=-1;blink=false;
                Require(!Passable(Stand(0),new Vector3(-7,1.6f,-1.7f)),"cannot teleport into machinery");
                Require(!Passable(Stand(0),new Vector3(-4,1.6f,-3.3f)),"cannot land inside sliding door");
                Require(PointFloor(hands[0],Vector2.up,floorAim,false),"second teleport arc");
                PointFloor(hands[0],Vector2.down,floorAim,false);
                Require(!plotting&&transition==0,"back cancels teleport");
                approach=Pump;Location(0);
                Require((trial.Point(Pump)-feet).magnitude<.8f&&closeUp,"direct reach station placement");
                for(int id=0;id<=Pad;id++)
                {
                    if(id==Socket)continue;
                    int zone=Zone[id];
                    feet=Stand(zone);approach=id;Location(zone);
                    Require(ClearAisle(feet.x,feet.z) && Mathf.Abs(feet.z-trial.Point(id).z)<.83f,
                        "safe approach depth for part "+id);
                }
                career=new Career();
                Intro();
                Require(training==4&&spot==0&&!paused&&trial.Next==Hose&&!career.Started,
                    "VR practice leads directly to water commissioning");
            }
            finally
            {
                InputSystem.RemoveDevice(l);
                InputSystem.RemoveDevice(r);
                xr=false;
            }
        }
    }
}
