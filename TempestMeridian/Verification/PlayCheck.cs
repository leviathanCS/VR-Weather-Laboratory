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
            yield return new WaitForSecondsRealtime(220);
            if(checkEnded)yield break;
            Debug.LogError("TEMPEST PLAY CHECK timed out after 220 seconds.");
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
            if(id==Moisture)Draw(0);
            Act(h,CheckRay(start+movement),false);
            Require(h.Held<0 && !h.Down,"released control "+id);
        }

        void CheckSectors()
        {
            int target=trial.Sky.Target;
            bool configured=trial.TargetSet;
            for(int i=0;i<6;i++)
            {
                var h=hands[1];
                foreach(var pos in new[]{instruments.SitePoint(i),instruments.LabelPoint(i),instruments.BoardPoint(i)})
                {
                    Ray ray=CheckRay(pos);Act(h,ray,false);
                    Require(h.Sector==i&&trial.Sky.Target==target&&trial.TargetSet==configured,"preview without retargeting "+i+" at "+pos);
                }
            }
        }
        void TapSite(int index,bool label=false)
        {
            var h=hands[1];var aim=CheckRay(label?instruments.LabelPoint(index):instruments.SitePoint(index));
            Act(h,aim,false);Act(h,aim,true);Act(h,aim,false);
            Require(trial.TargetSet&&trial.Sky.Target==index,"tap selects sector "+index);
        }
        void CheckRadarScoring()
        {
            // Run real rain long enough to finish the first objective if it were aimed.
            // Isolate resources, discoveries and clocks from the live player.
            for(int i=0;i<2;i++)
            {
                var sim=new RainTrial(false,0,new Career{Started=true,RadarTrained=true},0){Armed=true,Uncovered=true};
                if(i==1){sim.SelectSite(2);}
                sim.Change(Heat,.65f);sim.Change(Moisture,.77f);sim.Change(Mist,.75f);
                sim.Change(Release,1);sim.Drop(Release);
                for(int frame=0;frame<160;frame++)sim.Tick(.05f,false,false);
                Require(sim.Sim.Applied&&Forecast.Has(sim.Sim.ActiveMask,Forecast.Rain)&&!sim.AimConfirmed&&
                    sim.Next==RadarTarget&&sim.Harvest==0&&sim.Progress==0&&!sim.AwaitingStop&&!sim.Over,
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
            float width=id==Ignition||id==Collar?.29f:.46f;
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
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-profileStation")>=0)
            {
                yield return ProfileStation();
                checkEnded=true;
                Debug.Log("TEMPEST PLAY CHECK COMPLETE. Errors: "+checkErrors);
                Application.Quit(checkErrors==0?0:1);
                yield break;
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-contactCheck")>=0)
            {
                yield return CheckSolids();
                if(Array.IndexOf(Environment.GetCommandLineArgs(),"-legacyCheck")>=0)
                {
                    for(int i=0;i<Career.PerCity;i++)career.Stars[i]=1;
                    career.Unlocked=Career.PerCity;
                    CheckControllers();
                }
                checkEnded=true;
                Debug.Log("TEMPEST PLAY CHECK COMPLETE. Errors: "+checkErrors);
                Application.Quit(checkErrors==0?0:1);
                yield break;
            }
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
            CheckKey(32);yield return null;
            Require(career.Muted&&sounds.transform.Find("Evening Current").GetComponent<AudioSource>().mute,"master sound control includes music during training");
            CheckKey(32);
            CheckKey(202);yield return Shot("133-trigger");
            CheckKey(201);yield return Shot("134-grip");
            var leverAt=practiceHandle.position;
            Act(hands[1],CheckRay(leverAt),true);
            Act(hands[1],CheckRay(leverAt-hud.up*.125f*practice.lossyScale.x),true);
            Act(hands[1],CheckRay(leverAt),false);
            Require(lessonStep==2,"mouse needs a drag on the practice handle");
            yield return Shot("135-turn");
            var wheelAt=practiceDial.position;
            var arm=hud.up*PracticeRadius*practice.lossyScale.x;
            Act(hands[1],CheckRay(wheelAt+arm),true);
            Act(hands[1],CheckRay(wheelAt+Quaternion.AngleAxis(-58,hud.forward)*arm),true);
            Act(hands[1],CheckRay(wheelAt),false);
            Require(lessonStep==3,"mouse turns the practice rim");
            yield return Shot("136-walk");
            CheckKey(200);Require(paused&&page==0&&trial==liveTrial&&trial.Elapsed==stopped,"controller lesson preserves the open game");
            CheckKey(88);yield return Shot("73-comfort");
            CheckVibration();
            var bed=sounds.transform.Find("Evening Current").GetComponent<AudioSource>();
            Require(bed.clip&&bed.loop&&bed.clip.length>105&&bed.clip.channels==2&&bed.clip.loadType==AudioClipLoadType.Streaming,"streamed stereo soundtrack");
            Require(bed.isPlaying&&!bed.mute&&bed.timeSamples>0&&bed.volume>.01f,"audible music stream advances while looking at the manual");
            foreach(int setting in new[]{1,2,0})
            {
                CheckKey(210);
                Require(career.MusicLevel==setting&&Career.Load(career.Save()).MusicLevel==setting&&
                    (setting!=2||bed.volume==0)&&!career.Muted,"music separate from effects "+setting);
            }
            CheckKey(81);CheckKey(82);CheckKey(83);CheckKey(84);CheckKey(80);
            Require(!career.Smooth && career.LeftHand && career.SmallTurns && career.HeightOffset==-1 && career.Precise,"VR comfort toggles");
            CheckKey(81);CheckKey(82);CheckKey(83);CheckKey(85);CheckKey(80);
            Require(career.Smooth&&!career.LeftHand&&!career.SmallTurns&&!career.Precise&&career.HeightOffset==0,"defaults to smooth movement");
            CheckKey(169);
            Require(paused && menu.gameObject.activeSelf && trial.Elapsed==stopped,"help pauses the trial");
            CheckKey(18);
            Require(!paused,"resume from help");
            yield return Journey(4);
            Require(bed.isPlaying&&bed.volume>.01f&&!bed.mute,"quiet music resumes after mute without restarting on travel");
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
            Require(!paused&&spot==5&&career.Started&&!career.RadarTrained&&trial.Free&&trial.RadarLesson&&trial.Next==RadarTarget,
                "commissioning leads to practice at the real radar");
            Require(trial.GoalSite==4&&trial.Sky.Target==3&&!trial.AimConfirmed,"practice starts at the festival");
            yield return Shot("01-radar-practice");
            var relief=transform.Find("Observatory/Tower relief/Catchments");
            for(int zone=0;zone<Front.Places.Length;zone++)
            {
                var demo=new RainTrial(true,zone,new Career{Started=true});
                instruments.Draw(demo,0,Eye.transform,null,false);
                for(int set=0;set<Front.Places.Length;set++)
                    Require(relief.Find("Landmarks "+set).gameObject.activeSelf==(set==zone),"only the local landmark set visible "+zone+" / "+set);
                for(int sector=0;sector<6;sector++)
                {
                    var text=relief.Find("Sector "+sector).GetComponentInChildren<UnityEngine.UI.Text>();
                    Require(text.text==(sector+1)+"  "+demo.Site(sector)&&
                        Vector3.Distance(text.transform.position,instruments.LabelPoint(sector))<.001f&&
                        instruments.FingerSite(text.transform.position,out _)==sector&&demo.SelectSite(sector)&&demo.Sky.Target==sector,
                        "registered local name and tap "+zone+" / "+demo.Site(sector));
                }
            }
            instruments.Draw(trial,0,Eye.transform,null,false);
            var requested=relief.Find("Requested area");
            var windCourse=relief.Find("Isobar/Course");
            Require(requested.gameObject.activeInHierarchy&&!windCourse.gameObject.activeInHierarchy&&
                Vector3.Distance(requested.position,instruments.SitePoint(trial.GoalSite))<.021f,
                "radar lesson has one arrow, anchored over the requested sector");
            Require(action.enabled&&action.text.Contains("Klikni")&&phase.enabled&&
                phase.text.Contains(trial.Site(trial.GoalSite).ToUpperInvariant()),"radar guide shows the click instruction and destination");
            CheckSectors();
            // The verification player also renders the VR placement from the
            // nominal eye height. Native stereo comfort is checked on device.
            var eyeAtTable=Eye.transform.position;
            var rotationAtTable=Eye.transform.rotation;
            float normalFov=Eye.fieldOfView;
            instruments.SetRadarReach(true);
            Eye.fieldOfView=82;
            Eye.transform.SetPositionAndRotation(new Vector3(0,1.60f,-4.04f),Quaternion.Euler(20,180,0));
            FitGuide();
            hud.gameObject.SetActive(false);
            yield return Shot("01-radar-touch");
            hud.gameObject.SetActive(true);
            instruments.SetRadarReach(false);
            Eye.fieldOfView=normalFov;
            Eye.transform.SetPositionAndRotation(eyeAtTable,rotationAtTable);
            FitGuide();
            OpenPage(Home);
            Require(!paused&&trial.RadarLesson,"tablet cannot bypass unfinished practice");
            TapSite(2,true);
            Require(trial.Sky.Target==2&&trial.RadarLesson&&!career.RadarTrained&&!trial.AimConfirmed&&trial.Next==RadarTarget&&
                messageUntil>Time.unscaledTime&&message==trial.RadarInstruction,
                "wrong sector keeps the lesson active");
            TapSite(trial.GoalSite);
            yield return null;
            Require(!paused&&spot==5&&trial.Free&&!trial.RadarLesson&&career.RadarTrained&&Career.Load(career.Save()).RadarTrained,
                "tapping the port remembers radar training without opening the tablet");
            Require(CompletedIn(0)==0&&trial.AimConfirmed,"practice confirms aim without mission credit");
            yield return Shot("01-radar-confirmed");
            Require(action.enabled&&action.text.Contains(TabletKey),"success prompts the tablet shortcut");
            CheckKey(4);CheckKey(203);
            Require(!paused&&trial.RadarLesson&&spot==5&&!trial.AimConfirmed&&career.RadarTrained,
                "replay practice from help without resetting career training");
            TapSite(trial.GoalSite);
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
            var layout=new TextGenerator();
            bool Fits(UnityEngine.UI.Text label,int minimum)
            {
                var bounds=label.rectTransform.rect.size;
                var settings=label.GetGenerationSettings(bounds);
                settings.resizeTextForBestFit=false;settings.fontSize=minimum;
                settings.verticalOverflow=VerticalWrapMode.Overflow;
                float height=layout.GetPreferredHeight(label.text,settings)/label.pixelsPerUnit;
                if(height>bounds.y+1)Debug.Log("SIZE "+label.text+" "+height+"/"+bounds.y);
                return height<=bounds.y+1;
            }
            for(int i=0;i<10;i++)
            {
                CheckKey(130+i);
                Require(page==Region&&chapter==i,"browse city "+i);
                Require(keys.Exists(k=>k.id==213&&Visible(k))==(i==0),"free access respects route "+i);
                for(int m=0;m<5;m++)
                {
                    CheckKey(40+m);
                    Require(page==Region&&selectedJob==i*5+m,"pick mission "+selectedJob);
                    Require(keys.Exists(k=>k.id==36&&Visible(k))==(i==0),"launch availability "+selectedJob);
                    if(i==1&&m==1)yield return Shot("03-locked");
                    refresh=0;Guide();
                    Require(page==Region&&routeRows[m].stripe.enabled,"in-place selection "+m);
                    Require(Fits(townPlace,30)&&Fits(townTitle,30)&&Fits(routeRows[m].title,25)&&
                        Fits(missionGoal,26)&&Fits(missionMessage,23)&&Fits(missionLimit,26),
                        "readable city, mission and timer on a single screen "+selectedJob);
                }
                CheckKey(122);
            }
            CheckKey(130);yield return Shot("04-porto");
            CheckKey(213);
            Require(!paused&&trial.Playground&&!trial.Timed&&spot==5&&trial.Next==RadarTarget&&trial.Allowed(Release),"launch free weather at the radar");
            TapSite(1,true);
            Require(trial.Sky.Target==1&&trial.Next<0&&CompletedIn(0)==0&&career.Credits==credits,"free play aims without a mission payment");
            var playingFree=trial;
            CheckKey(17);CheckKey(130);CheckKey(213);
            Require(!paused&&trial==playingFree,"return to existing free play without losing weather");
            yield return Shot("77-volna-hra");
            CheckKey(17);CheckKey(130);liveTrial=trial;stopped=trial.Elapsed;
            CheckKey(44);yield return Shot("05-brief");CheckKey(40);
            Require(trial==liveTrial&&trial.Free&&trial.Elapsed==stopped,"no preview launches the generator");
            CheckKey(36);
            Require(trial.Guided&&!paused&&trial.Job==0&&trial.GoalSite==0&&trial.Sky.Target==1&&!trial.TargetSet&&
                trial.Assisted&&!trial.Timed&&spot==5&&trial.Next==RadarTarget,"first mission starts at radar with guidance but no automatic aim");
            yield return Shot("06-first-radar");
            CheckRadarScoring();
            liveTrial=trial;
            CheckKey(17);CheckKey(130);CheckKey(213);
            Require(page==ConfirmSwitch&&pendingPlay==0&&trial==liveTrial,"ask before replacing a live mission with free play");
            CheckKey(123);
            Require(!paused&&trial==liveTrial&&trial.Guided&&pendingPlay<0,"cancel free play keeps the attempt");
            CheckKey(17);CheckKey(130);CheckKey(44);CheckKey(36);
            Require(page==ConfirmSwitch&&trial==liveTrial,"explicit confirmation before switching");
            CheckKey(123);
            Require(!paused&&trial==liveTrial,"stay on task");
            CheckKey(17);CheckKey(125);yield return Shot("06-current");CheckKey(62);
            Require(!paused&&trial==liveTrial&&trial.Next==RadarTarget&&!trial.TargetSet,"quick resume preserves the radar task");
            CheckSectors();
            TapSite(trial.GoalSite,true);
            Require(trial.TargetSet&&trial.AimConfirmed&&trial.Sky.Target==trial.GoalSite&&trial.Next!=RadarTarget,
                "tapping the field label advances to the climate controls");
            Require(messageUntil>Time.unscaledTime&&message.Contains(trial.Site(trial.GoalSite)),"confirmation names the selected field");
            yield return Journey(1);
            SetLever(Heat,.65f);
            SetLever(Moisture,.77f);
            Require(trial.Next==Mist,"humidity set");
            var hubDisplay=System.Array.Find(climate.GetComponentsInChildren<UnityEngine.UI.Text>(true),x=>x.name=="Humidity on spindle");
            Require(hubDisplay&&hubDisplay.enabled&&hubDisplay.text==trial.Sim.Dial[1]+"%","axle readout matches rounded sensor value");
            var savedEye=Eye.transform.position;var savedRotation=Eye.transform.rotation;
            var hub=trial.Point(Moisture);
            Eye.transform.position=hub+new Vector3(0,.24f,-.64f);Eye.transform.LookAt(hub);FitGuide();
            hud.gameObject.SetActive(false);
            yield return Shot("43-humidity");
            hud.gameObject.SetActive(true);
            Eye.transform.SetPositionAndRotation(savedEye,savedRotation);FitGuide();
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
            Require(trial.Won&&trial.Stars==3&&spot==2&&CompletedIn(0)==1,"no result teleport");
            yield return Shot("07-earned");
            yield return new WaitForSecondsRealtime(1.02f);
            var paid=career.Credits;
            var ticket=career.LastReceipt;
            Require(ReadingReceipt&&!ReceiptBusy&&career.HasReceipt&&ticket.Job==0&&ticket.Closing==paid&&
                ticket.Score==trial.FinalScore&&ticket.Reward==trial.Task.Reward&&receiptRoot.gameObject.activeInHierarchy,
                "result automatically opens an itemized receipt");
            CheckSuggestions();
            yield return Shot("78-uctenka");
            CheckKey(215);yield return Shot("78-rozpis");
            Require(receiptDetail.gameObject.activeInHierarchy&&!receiptSummary.gameObject.activeInHierarchy&&
                ticketValues[1,1].text==Signed(ticket.Reward)&&ticketValues[1,2].text==Signed(ticket.DiscoveryPay)&&
                ticketWallet.text.Contains(ticket.Closing.ToString()),"one detail view reconciles the wallet");
            CheckKey(215);CheckKey(216);yield return Shot("78-dalsi-mise");
            Require(page==Region&&paused&&selectedJob==1&&trial.Won&&career.Credits==paid,
                "suggest an unfinished job without spending credits or starting its timer");
            CheckKey(18);
            Require(!paused&&trial.Won&&career.Credits==paid,"receipt close does not repay");
            CheckKey(17);CheckKey(214);
            Require(ReadingReceipt&&career.LastReceipt==ticket&&receiptMode==0&&career.Credits==paid,"open the same ticket again from the map");
            CheckKey(218);yield return Shot("08-stars");
            // First city completion itself is tested by RouteSimulationChecks.
            // Set up four additional rated rows to exercise the newly unlocked UI.
            for(int job=1;job<5;job++){career.Stars[job]=1+(job%3);career.Settle(job,true,career.Stars[job],0);}
            career=Career.Load(career.Save());
            CheckKey(122);yield return Shot("09-unlocked");
            CheckKey(131);yield return Shot("10-mountain");
            CheckKey(41);yield return Shot("11-deadline");CheckKey(36);
            Require(!paused&&trial.Job==6&&trial.Timed&&trial.Next==RadarTarget&&!trial.Assisted&&spot==5,"second city uses manual radar and a deadline");
            yield return Shot("12-radar");
            CheckSectors();CheckKey(17);CheckKey(125);
            float left=trial.Remaining;
            yield return Shot("13-current");
            Require(trial.Remaining==left,"tablet freezes the deadline");
            CheckKey(63);yield return Shot("13-tip");
            Require(paused&&trial.Assisted&&activeTip.text==trial.Task.Hint,"opt in to help");
            CheckKey(62);
            var sameMission=trial;
            CheckKey(17);CheckKey(214);CheckKey(217);
            Require(paused&&page==Home&&sameMission==trial&&left==trial.Remaining,"older receipt cannot restart a different active mission");
            CheckKey(130);CheckKey(44);CheckKey(36);CheckKey(124);
            Require(!paused&&trial.Job==4&&level==0&&!trial.TargetSet&&spot==5&&trial.Next==RadarTarget,"switch and replay requires a fresh aim");
            // Exercise a failed deadline and a low-star replay on a disposable
            // profile so the later store test sees its original wallet.
            yield return CheckTicketOutcomes();
            var routeBeforeShop=career;
            career=Career.Load(career.Save());
            Begin(true,0);
            yield return Journey(6);
            Require(!career.Available(5)&&career.Available(1),"gradual workshop unlock");
            yield return CheckStore();
            career=routeBeforeShop;Begin(true,0);
            yield return Journey(2);
            CheckKey(17);CheckKey(65);CheckKey(22);
            for(int s=0;s<3;s++)
            {
                CheckKey(160+s);refresh=0;Guide();
                if(s==0)yield return Shot("15-atlas");
                else yield return Shot("15-atlas-"+(s+1));
                Require(thumbnails.gameObject.activeInHierarchy&&!weatherPreview.enabled,
                    "illustrations only on the current atlas page "+s);
                for(int slot=0;slot<10;slot++)
                {
                    int item=s*10+slot;
                    var icon=prints[slot];
                    Require(icon.texture!=null&&icon.uvRect==WeatherUv(item)&&
                        discovered[slot].gameObject.activeSelf==Forecast.Has(career.Found,item),
                        "illustration and discovery status "+item);
                    Ray ray=CheckRay(icon.rectTransform.position);
                    Require(FindButton(ray,out _)==150+slot,"full image is tappable "+item);
                    CheckKey(150+slot);refresh=0;Guide();
                    Require(page==2&&recipe==item&&weatherPreview.enabled&&weatherPreview.uvRect==icon.uvRect&&
                        !thumbnails.gameObject.activeSelf&&copy.text.Length>0,"correct enlarged illustration "+item);
                    if(item==2||item==23||item==29)yield return Shot("15-detail-"+item);
                    CheckKey(39);refresh=0;Guide();
                }
            }
            CheckKey(18);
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
                && !Passable(Stand(2),new Vector3(0,0,.4f))&&ClearAisle(-2.51f,-1.45f)&&!ClearAisle(0,.84f),
                "blink path at the window respects glass and console");
            Require(!transform.Find("Facility utilities/Panorama lift")&& !relief.parent.Find("Wind helm"),
                "no tower elevator or radar helm");
            Walk(Vector2.left,2.55f/3.2f);Walk(Vector2.up,2);
            Require(feet.z>.43f&&feet.x< -2.4f&&Passable(new Vector3(-2.55f,0,-3.18f),new Vector3(-2.55f,0,.4f)),
                "left passage open to walking and teleporting");
            yield return Shot("16-window-left");
            Walk(Vector2.down,(feet.z-Stand(2).z)/3.2f);Walk(Vector2.right,2.55f/3.2f);
            yield return CheckOutcomes();
            try { CheckControllers(); }
            catch(Exception e) { Debug.LogException(e); }
            if(checkErrors==0)yield return CheckHandViews();
            yield return CheckSolids();
            checkEnded=true;
            Debug.Log("TEMPEST PLAY CHECK COMPLETE. Errors: "+checkErrors);
            Application.Quit(checkErrors==0?0:1);
        }

        void CheckSuggestions()
        {
            var original=career;
            try
            {
                career=new Career{Started=true};
                var won=new MissionReceipt{Won=true,Job=4};
                for(int i=0;i<5;i++)career.Stars[i]=1;
                career.Stars[1]=0;
                Require(SuggestedJob(won)==1,"wrap around to an unfinished earlier row");
                career.Stars[1]=2;
                Require(SuggestedJob(won)==5,"after all five suggest the first unlocked mission");
                for(int i=5;i<13;i++)career.Stars[i]=1;
                Require(SuggestedJob(won)==13,"replay skips completed cities without losing progress");
                for(int i=13;i<Career.MissionCount;i++)career.Stars[i]=3;
                Require(SuggestedJob(won)<0&&SuggestedJob(new MissionReceipt{Won=true,Job=49})<0,
                    "an all-complete map does not suggest a phantom mission");
            }
            finally{career=original;}
        }
        IEnumerator CheckTicketOutcomes()
        {
            var route=career;
            career=Career.Load(career.Save());
            Begin(false,0,0);
            trial.SelectSite(0);trial.Armed=trial.Uncovered=true;
            trial.Change(Heat,.65f);trial.Change(Moisture,.75f);trial.Change(Mist,.75f);
            for(int i=0;i<130;i++)trial.Tick(.05f,false,false);
            trial.Change(Release,1);trial.Drop(Release);
            for(int i=0;i<146;i++)trial.Tick(.05f,false,false);
            Require(trial.AwaitingStop,"replay reaches the stop phase");
            trial.Harm=42;trial.Damage=26;trial.Sim.UsedWater=194;
            trial.Change(StopBar,1);trial.Drop(StopBar);
            yield return new WaitForSecondsRealtime(1.25f);
            var repeat=career.LastReceipt;
            Require(ReadingReceipt&&repeat.Repeat&&repeat.Stars==1&&repeat.Reward==trial.Task.Reward/3&&
                career.Stars[0]==3&&ticketTip.text.Contains("škody")&&ticketTip.text.Contains("spotřeba"),
                "lower replay explains its star and pays the integer third");
            yield return Shot("78-opakovani");
            CheckKey(217);
            Require(!paused&&trial.Job==0&&trial.Guided&&!trial.TargetSet,"retry starts the same job from the radar");
            CheckKey(17);CheckKey(131);CheckKey(213);CheckKey(124);
            Require(trial.Playground&&level==1&&!paused,"confirm changing to an unlocked free city");
            Begin(false,1,6);
            trial.Elapsed=trial.Task.Limit-.025f;
            int startBalance=career.Credits;
            yield return new WaitForSecondsRealtime(1.33f);
            Require(trial.Failed&&ReadingReceipt&&!ReceiptBusy&&career.HasReceipt&&career.LastReceipt.Job==6&&
                !career.LastReceipt.Won&&career.LastReceipt.Net==0&&career.Credits==startBalance&&
                ticketTotals[0].text=="0"&&ticketTag.text.Contains("ČAS VYPRŠEL"),"deadline shows a zero-score receipt automatically");
            yield return Shot("78-cas");
            CheckKey(218);
            Require(paused&&chapter==1&&page==Region,"go to the correct region after a timeout");
            CheckKey(18);
            career=route;
        }
        void ClickControl(int id)
        {
            var h=hands[1];var aim=CheckRay(trial.Point(id));Act(h,aim,false);Act(h,aim,true);Act(h,aim,false);
        }

        // Drive the real mission and weather models at a fixed timestep, with the
        // live Update loop suspended. No command in this fixture touches PlayerPrefs.
        IEnumerator CheckOutcomes()
        {
            enabled=false;
            var saved=career;
            var savedFov=Eye.fieldOfView;
            hud.gameObject.SetActive(false);
            void Scene(int job)
            {
                career=new Career{Started=true,RadarTrained=true,RepairTrained=true};
                Begin(false,job/Career.PerCity,job);
                Arrive(2);
                trial.SelectSite(trial.GoalSite);
                trial.Armed=trial.Uncovered=true;
                trial.Sound=null;
                trial.Alert=null;
            }
            void View(Vector3 from,Vector3 to,float degrees)
            {
                Eye.transform.SetPositionAndRotation(from,Quaternion.LookRotation(to-from));
                Eye.fieldOfView=degrees;
            }
            void Step(int frames)
            {
                for(int i=0;i<frames;i++)
                {
                    trial.Tick(.05f,false,false);
                    Draw(.05f);
                }
            }
            void Pull(float heat,float wet,float cloud,float wind)
            {
                trial.Change(Heat,heat);trial.Change(Moisture,wet);
                trial.Change(Mist,cloud);trial.Change(Blower,wind);
                trial.Change(Release,1);trial.Drop(Release);
                Require(trial.Sim.Applied&&trial.AimConfirmed,"live release for city response "+trial.Job);
            }
            try
            {
                var fast=new RainTrial(false,0,new Career{Started=true,Installed=1,RadarTrained=true},0){Armed=true,Uncovered=true};
                bool shortAudio=false;
                fast.Sound=cue=>shortAudio|=cue=="fastRelease";
                fast.Change(Release,1);fast.Drop(Release);
                for(int i=0;i<67;i++)fast.Tick(.01f,false,false);
                fast.Tick(.0005f,false,false);
                Require(shortAudio&&fast.Recoil>.96f&&fast.Sim.Transition==0,"upgraded dynamo advances both audio and the impact");
                fast.Shutdown();fast.Tick(.05f,false,false);
                Require(fast.Sky.LaunchClock>5&&fast.Sky.Burst==0&&fast.Recoil==0,"shutdown clears the effect immediately");
                fast=new RainTrial(false,0,new Career{Started=true,RadarTrained=true},0){Armed=true,Uncovered=true};
                fast.Sim.Energy=0;fast.Tick(.03f,false,false);
                fast.Change(Release,1);outlet.Draw(fast,.05f);
                Require(!outlet.LitCheck&&outlet.LitCross&&fast.Blackout&&fast.Repair==Lamp&&fast.Lever==0,
                    "complete discharge locks the handle and shows the service interlock");
                fast.Startup();
                Require(!fast.Sim.Charging&&fast.Blackout&&!fast.Sim.Started,"key cannot bypass a complete outage");
                fast=new RainTrial(false,0,new Career{Started=true,RadarTrained=true},0){Armed=true,Uncovered=true};
                fast.Sim.Energy=1;fast.Change(Release,1);outlet.Draw(fast,.05f);
                Require(!outlet.LitCheck&&outlet.LitCross&&fast.ReleaseIssue.Contains("baterii")&&fast.Next==Ignition,
                    "low battery shows a physical interlock and sends the player to the key");
                fast.Drop(Release);fast.Tick(.03f,false,false);
                Require(!fast.Sim.Applied&&fast.ReleaseTime>5&&fast.Recoil==0,"low battery cannot cause a false impact");
                fast.Change(Ignition,1);fast.Drop(Ignition);
                for(int i=0;i<20;i++)fast.Tick(.05f,false,false);
                Require(fast.Sim.Charging&&fast.Sim.Energy>=9&&fast.Lever==0,"key recharges a running station below the release threshold");
                fast.Change(Moisture,.75f);fast.Change(Mist,.75f);
                fast.Sim.Water=0;fast.Change(Release,1);outlet.Draw(fast,.05f);
                Require(!outlet.LitCheck&&outlet.LitCross&&fast.ReleaseIssue.Contains("vodu"),"empty tank blocks rain");
                fast.Sim.Water=44;fast.Armed=false;outlet.Draw(fast,.05f);
                Require(!outlet.LitCheck&&outlet.LitCross,"safety lock never shows a green tick");
                fast.Armed=true;outlet.Draw(fast,.05f);
                Require(!fast.Sim.Applied&&outlet.LitCross,"restoring water or arming a blocked pull cannot cause ignition");
                fast.Drop(Release);
                for(int i=0;i<20;i++)fast.Tick(.05f,false,false);
                fast.Change(Release,ReleaseCatch-.01f);
                Require(!fast.Sim.Applied,"short stroke cannot launch");
                fast.Change(Release,ReleaseCatch);outlet.Draw(fast,.05f);
                Require(outlet.LitCheck&&!outlet.LitCross&&fast.Sim.Applied&&fast.Sim.Changes==1,"immediate ignition at the physical catch");
                float after=fast.Sim.UsedEnergy;
                for(int i=0;i<20;i++)fast.Change(Release,ReleaseCatch+(i%2==0?-.03f:.03f));
                fast.Drop(Release);
                Require(fast.Sim.Changes==1&&after==fast.Sim.UsedEnergy,"held detent jitter cannot double charge");
                fast.Change(StopBar,StopCatch-.01f);
                Require(fast.Sim.Applied,"shallow STOP cannot cut the generator");
                fast.Change(StopBar,StopCatch);
                Require(!fast.Sim.Applied&&fast.Trip>0,"instant stop at the detent");
                for(int i=0;i<20;i++)fast.Tick(.05f,false,false);
                fast.Change(Release,1);
                Require(!fast.Sim.Applied,"held STOP is an interlock for the other hand");
                fast.Drop(StopBar);fast.Drop(Release);
                Require(!fast.Sim.Applied,"clearing STOP cannot auto-start the generator");
                var plate=outlet.transform.Find("Lightning module blank");
                Require(plate&&plate.gameObject.activeSelf,"covered lightning control before purchase");
                fast.Book.Installed|=1<<3;outlet.Draw(fast,.05f);
                Require(!plate.gameObject.activeSelf&&!fast.Allowed(Charge),"uncovered module still needs the cable");
                fast.Coil=true;outlet.Draw(fast,.05f);
                Require(fast.Allowed(Charge),"lightning control active with module and cable");
                Scene(0);
                boardDue=0;
                Step(14);
                Require(relay.enabled&&feedFrame==Time.frameCount&&capturedSite==trial.GoalSite&&viewfinder.texture==relay.targetTexture,
                    "same-frame updates preserve the first camera sample for the new mission");
                Require(objective.text.StartsWith("Pole\n")&&!payment.text.Contains("%"),"first mission shows only the irrigation percentage");
                Arrive(1);
                View(trial.Point(Moisture)+new Vector3(0,.201f,-.613f),trial.Point(Moisture),63);
                trial.Change(Heat,.65f);
                Draw(.05f);
                Require(trial.Next==Moisture&&dialBand.enabled&&markedDial==Moisture&&fromMark==70&&toMark==85&&
                    dialBand.sharedMaterial==amberBand,"humidity guidance follows the current objective");
                yield return Shot("75-humidity-band");
                Monitor();
                Require(!relay.enabled,"preview camera sleeps after rendering one frame");
                assistedGrip=Moisture;hands[1].Held=Moisture;
                trial.Change(Moisture,.765f);Draw(.05f);
                Require(dialBand.enabled&&markedDial==Moisture&&dialBand.sharedMaterial==greenBand,
                    "accepted range remains on the held wheel");
                yield return Shot("75-humidity-hit");
                hands[1].Held=-1;Draw(.05f);
                Require(markedDial==Mist,"only the next instrument lights after release");
                career.HideHints=true;Draw(.05f);
                Require(!dialBand.enabled,"switching hints off hides the target band");
                career.HideHints=false;
                Arrive(2);Draw(.05f);
                View(new Vector3(-1.25f,1.93f,1.285f),new Vector3(-1.99f,.42f,3.04f),56);
                Require(city.FieldVigour<.14f&&city.FieldWater==0,"dry crop before rain");
                yield return Shot("75-field-dry");
                Pull(.65f,.77f,.75f,.15f);
                Step(26);trial.Tick(.043f,false,false);Draw(.043f);
                var p0=Eye.transform.position;
                Require(trial.Recoil>.9f && Mathf.Abs(trial.ReleaseTime-ImpactAt)<.01f,"impact coincides with weather formation");
                PreviewImpact();
                Require((Eye.transform.position-p0).magnitude>.012f,"desktop impact is visible");
                RestorePreview();
                Require(Vector3.Distance(Eye.transform.position,p0)<.00001f&&DesktopImpulse(ImpactAt,true,false)==Vector3.zero&&
                    DesktopImpulse(ImpactAt,false,true)==Vector3.zero&&DesktopImpulse(ImpactAt+.49f,false,false)==Vector3.zero,
                    "no XR camera displacement, preview option and complete reset");
                Step(101);
                Require(city.FieldVigour>.91f&&city.FieldWater<.03f&&trial.AwaitingStop,"three rows green at the stop target");
                yield return Shot("75-field-green");
                View(new Vector3(.73f,1.69f,-.89f),new Vector3(-.72f,1.18f,6.91f),65);
                Require(shiftDetails.Condensation>.31f&&shiftDetails.Frost==0,"liquid rain beads reach the window");
                yield return Shot("75-rain-on-glass");
                Step(130);
                Require(city.FieldWater>.71f&&city.FieldVigour<.62f,"excess irrigation fills the furrows and bends plants");
                View(new Vector3(-1.25f,1.93f,1.285f),new Vector3(-1.99f,.42f,3.04f),56);
                yield return Shot("75-field-flood");
                trial.Shutdown();Draw(.05f);
                Require(trial.Recoil==0 && !trial.Sim.Applied && trial.ReleaseTime>5,"stop cannot replay launch");
                Scene(1);
                View(new Vector3(.29f,1.28f,11.31f),new Vector3(-.13f,.616f,13.11f),53);
                Step(73);
                Require(trial.Sky.WildRain>.26f&&city.FestivalVisitors==0,"rain clears the festival square");
                yield return Shot("75-festival-shelter");
                Pull(.67f,.25f,.10f,.12f);
                Step(241);
                Require(trial.Won&&city.FestivalVisitors>=4,"residents return to the festival in sunshine");
                yield return Shot("75-festival-sun");
                Scene(2);
                View(new Vector3(-1.41f,2.77f,2.58f),new Vector3(-1.14f,1.59f,9.43f),53);
                Step(30);float dark=city.GridPower;
                yield return Shot("75-turbines-off");
                Pull(.65f,.2f,.17f,.83f);
                Step(141);float midway=city.GridPower;
                Step(168);
                Require(trial.Won&&dark<.08f&&midway>dark+.1f&&midway<.88f&&city.GridPower>.94f,
                    "wind restores multiple circuits in sequence");
                yield return Shot("75-turbines-on");
                Scene(5);
                View(new Vector3(.26f,2.681f,8.29f),new Vector3(-.61f,2.172f,15.542f),47);
                Step(14);
                Require(city.PisteCover<.02f&&city.Skiers==0,"piste closed without powder");
                yield return Shot("75-piste-closed");
                Pull(.063f,.84f,.82f,.16f);
                Step(145);
                Require(city.PisteCover>.13f&&city.PisteCover<.89f,"snow travels up the piste");
                Step(203);
                Require(trial.Won&&city.PisteCover>.96f&&city.Skiers==3,"three skiers after safe snowfall");
                yield return Shot("75-piste-open");
                View(new Vector3(.53f,1.672f,-1.522f),new Vector3(.23f,1.921f,8.189f),66);
                Require(shiftDetails.Frost>.67f,"rim crystals accumulate in cold conditions");
                yield return Shot("75-ice-on-glass");
                trial.Sky.Wind=.94f;trial.Sky.Center=Front.Sites[3];
                Draw(.05f);
                Require(city.Skiers==0,"skiers leave the piste during high winds");
                Scene(15);
                View(new Vector3(3.43f,1.82f,4.42f),new Vector3(4.14f,.661f,6.86f),54);
                Step(158);
                Require(shiftDetails.Frost<.08f,"window thaws after returning to warm weather");
                float peak=0;
                for(int k=0;k<81;k++)
                {
                    trial.Sky.Wind=.95f;trial.Sky.Center=new Vector2(4,6.72f);
                    Draw(.05f);peak=Mathf.Max(peak,city.WaveRoll);
                }
                Require(peak>6.2f,"regatta rolls in local wind");
                yield return Shot("75-regatta");

                // One weather release. A front changes the true wind, not the
                // position of the physical slider, until the player reacts.
                Scene(26);
                Pull(.66f,.2f,.15f,.7f);
                Step(159);
                Require(trial.NeedsTrim&&trial.Next==Blower&&trial.Sim.Live[Forecast.Wind]==100&&
                    trial.Sim.Dial[Forecast.Wind]==70&&trial.HoldTime==0,"gust separates wind from the physical slider");
                int releases=trial.Sim.Changes;
                trial.Change(Moisture,.31f);
                Step(8);
                Require(trial.NeedsTrim&&trial.Sim.Live[Forecast.Wind]==100&&trial.HoldTime==0,"unrelated dials cannot cancel a gust");
                hud.gameObject.SetActive(true);
                Arrive(1);FitGuide();refresh=0;Draw(.05f);
                Require(DispatchText(Blower).Contains("40")&&trial.Advice.Contains("50")&&readings[3].text=="100 %",
                    "gust sensor shows actual wind and guidance persists at the climate controls");
                yield return Shot("78-poryv");
                trial.Change(Blower,.4f);
                Step(1);
                Require(!trial.NeedsTrim&&trial.Sensor(Forecast.Wind)==40&&trial.Sim.Live[Forecast.Wind]==40&&trial.Sim.Changes==releases,
                    "live wind trim works without another launch");
                Step(132);
                Require(trial.Won&&trial.Sim.Changes==releases,"finish the gust mission with exactly one release");
                var monitorImage=districtImage;
                Scene(0);
                Require(districtImage==monitorImage&&relay.targetTexture==monitorImage&&capturedRegion==0,
                    "one monitor texture survives switching locations and captures the new location");
                career.Installed=255;
                Draw(.05f);
                Vector3 connect=Rotate(2,Target(Jumper)-Base(Jumper));
                RayDrag(Jumper,connect);
                Require(trial.Coil&&trial.Allowed(Charge),"desktop plugs the coil into its powered socket");
                trial.Change(Charge,.71f);
                ClickControl(Jumper);
                Require(trial.Coil&&trial.Setting(Charge)>.7f,"a click never disconnects the coil");
                RayDrag(Jumper,-connect);
                Require(!trial.Coil&&!trial.Allowed(Charge)&&trial.Setting(Charge)==0&&trial.Local(Jumper)==Base(Jumper),
                    "desktop drags the cable back to its insulated holder");
                Begin(true,0,0,true);
                trial.Armed=trial.Uncovered=true;
                trial.SelectSite(0);
                trial.Fit(Jumper,true);
                trial.Change(Charge,.9f);
                Pull(.65f,.8f,.8f,.7f);Step(32);
                Require(trial.Sim.Live[Forecast.Field]>=85&&Forecast.Has(trial.Sim.ActiveMask,Forecast.Storm),
                    "charged release reaches an active storm");
                trial.Fit(Jumper,false);
                Require(!trial.Coil&&trial.Sim.Live[Forecast.Field]==0&&trial.Sim.Dial[Forecast.Field]==0&&
                    !trial.Sim.Applied&&!trial.AwaitingStop&&!trial.Won&&trial.Sky.Burst==0,
                    "live disconnect cancels a charged release without completing a STOP objective");
                Step(25);
                trial.Fit(Jumper,true);
                Pull(.65f,.75f,.75f,.2f);Step(32);
                trial.Fit(Jumper,false);
                Require(!trial.Coil&&trial.Sim.Applied&&Forecast.Has(trial.Sim.ActiveMask,Forecast.Rain),
                    "park the cable during ordinary rain without stopping the shower");
                Require(Resources.Load<Texture2D>("Rime")!=null,"crystal texture embedded");
                foreach(var asset in new[]{"Frost","Dew","PlantGlass","WorkshopSteel","HorizonCity"})
                {
                    var shader=Resources.Load<Shader>(asset);
                    Require(shader&&shader.isSupported,"Metal shader available "+asset);
                }
            }
            finally
            {
                career=saved;
                Eye.fieldOfView=savedFov;
                hud.gameObject.SetActive(true);
                Begin(true,0);
                Arrive(2);
                enabled=true;
            }
        }

        // Controller-pose render fixtures run in the mono test player. They
        // exercise the same anchors used for the tracked wrists, without a headset.
        IEnumerator CheckHandViews()
        {
            enabled=false;
            training=0;paused=false;
            career=new Career{Started=true,RadarTrained=true,RepairTrained=true};
            Begin(false,0,0);
            trial.SelectSite(0);trial.Armed=trial.Uncovered=true;
            trial.Sound=null;trial.Alert=null;
            trial.Change(Heat,.65f);trial.Change(Moisture,.75f);trial.Change(Mist,.75f);
            Arrive(2);xr=true;aligned=true;
            hud.gameObject.SetActive(false);
            var h=hands[1];
            hands[0].Show(false);h.Show(true);
            h.Line.localScale=h.Tip.localScale=Vector3.zero;
            void ShotView(Vector3 p,Vector3 centre,float degrees)
            {
                Eye.transform.SetPositionAndRotation(p,Quaternion.LookRotation(centre-p));
                Eye.fieldOfView=degrees;
            }
            void Hold(int id,Vector3 palm)
            {
                h.Palm=palm;h.Near=true;h.Held=h.Hot=id;h.Skin.Reset();
                h.GripInput=1;h.IndexInput=0;h.Probed=false;
                h.RawRotation=Quaternion.LookRotation(Face(Zone[id]));
                h.Grip.SetPositionAndRotation(palm,h.RawRotation);
                h.Glove.Pose(1,0,trial,WatchText,id);
                var before=h.Palm;
                bool wrapped=WrapHandle(h);
                h.Glove.LightWatch(Eye.transform);
                Require(wrapped&&h.Palm==before&&Vector3.Distance(h.Grip.position,trial.Point(id))<.32f,
                    "anatomical pose without altering tracked contact "+id);
                Draw(.05f);FinishHands(.05f);FinishHands(.05f);
            }
            try
            {
                var start=trial.Point(Release);
                ShotView(start+new Vector3(.162f,.248f,-.705f),start+Vector3.down*.184f,61);
                float reserve=trial.Sim.Energy;
                trial.Sim.Energy=1;
                trial.Change(Release,.718f);
                Hold(Release,trial.Point(Release)+new Vector3(.119f,.024f,-.04f));
                Require(outlet.LitCross&&!outlet.LitCheck,"blocked detent rendered on a held release");
                yield return Shot("75-release-blocked");
                trial.Drop(Release);
                for(int i=0;i<20;i++)trial.Tick(.05f,false,false);
                trial.Sim.Energy=reserve;
                trial.Change(Release,.718f);
                Hold(Release,trial.Point(Release)+new Vector3(.119f,.024f,-.04f));
                yield return Shot("75-release-grip");
                h.Held=-1;h.Show(false);
                trial.Drop(Release);
                ShotView(Stand(2),new Vector3(0,1.39f,0),68);
                for(int frame=0;frame<29;frame++)
                {
                    trial.Tick(.05f,false,false);Draw(.05f);
                    if(frame==15)yield return Shot("75-induction");
                    if(frame==26)yield return Shot("75-impact");
                }
                trial.Shutdown();
                spot=1;
                trial.Change(Moisture,.751f);
                var hub=trial.Point(Moisture);
                ShotView(hub+new Vector3(.126f,.166f,-.612f),hub,64);
                h.Show(true);h.GripRadius=.195f;h.Axis=TurnAxis.Rim;
                Hold(Moisture,hub+new Vector3(.171f,.09f,-.036f));
                yield return Shot("75-valve-grip");
                h.Held=-1;
                spot=4;
                trial=new RainTrial(true,0,career){PanelOpen=true};
                trial.Moving=Cartridge;trial.Loose=Base(Cartridge)+new Vector3(.349f,-.067f,-.216f);
                Vector3 fuse=trial.Point(Cartridge);
                ShotView(fuse+new Vector3(-.052f,.096f,.493f),fuse,53);
                Hold(Cartridge,fuse+new Vector3(-.025f,.012f,.026f));
                yield return Shot("75-fuse-grip");
                h.Held=-1;h.Show(false);
                if(Array.IndexOf(Environment.GetCommandLineArgs(),"-recordLever")>=0)yield return RecordRelease();
            }
            finally
            {
                xr=false;
                hud.gameObject.SetActive(true);
            }
        }

        // Optional mono visual regression sequence for the release. Frames
        // and the offline mix use the same event times as the player's controls.
        IEnumerator RecordRelease()
        {
            const int fps=30,frames=192;
            const float dt=1f/fps;
            string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../../LeverCheck"));
            Directory.CreateDirectory(folder);
            var img=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            var audio=new float[SoundDesign.Rate*frames/fps];
            void Layer(string clip,int frame,float gain,float attack=0)
            {
                var samples=SoundDesign.Render(clip);
                int start=frame*SoundDesign.Rate/fps;
                for(int i=0;i<samples.Length&&start+i<audio.Length;i++)
                {
                    float fade=attack<=0?1:Mathf.Clamp01(i/(attack*SoundDesign.Rate));
                    audio[start+i]+=samples[i]*gain*fade;
                }
            }
            int oldRate=Time.captureFramerate;
            try
            {
                Time.captureFramerate=fps;
                sounds.Mute(true);
                spot=2;training=0;messageUntil=0;
                trial=new RainTrial(false,0,career,0){Armed=true,Uncovered=true};
                trial.SelectSite(0);
                trial.Sky.Center=Front.Sites[0];
                trial.Change(Heat,.65f);trial.Change(Moisture,.75f);trial.Change(Mist,.75f);
                var h=hands[1];h.Show(true);h.Held=h.Hot=-1;
                h.WaitRelease=h.Down=h.Near=false;h.Skin.Reset();h.ClearFinger();
                Eye.transform.SetPositionAndRotation(new Vector3(.05f,1.61f,-2.865f),
                    Quaternion.Euler(5,-1,0));
                Eye.fieldOfView=79;
                boardDue=cameraDue=0;
                Vector3 start=trial.Point(Release);
                var fixedHead=Eye.transform.position;
                int count=0,frame=0,firedAt=-1;
                trial.Sound=cue=>{
                    if(cue=="activate"){Layer(cue,frame,.65f);count++;firedAt=frame;Layer("rain",frame+43,.33f,1.28f);}
                    if(cue=="lever")Layer(cue,frame,.39f);
                };
                Layer("motor",0,.13f);
                for(int i=0;i<28;i++){trial.Tick(dt,false,false);Draw(dt);}
                Require(relay.enabled&&capturedSite==0,"release clip starts with field preview");
                var wait=new WaitForEndOfFrame();
                for(frame=0;frame<frames;frame++)
                {
                    float reach=Mathf.SmoothStep(0,1,(frame-3)/16f);
                    float pull=Mathf.SmoothStep(0,.953f,(frame-19)/27f);
                    float letGo=Mathf.SmoothStep(0,1,(frame-50)/14f);
                    bool hold=frame>=19&&frame<50;
                    var aim=start-new Vector3(0,.50f*pull,.13f*Mathf.Sin(pull*Mathf.PI));
                    var palm=aim+new Vector3(.113f,.038f,-.093f)+new Vector3(.251f,-.64f,-.369f)*(1-reach+letGo);
                    h.Palm=palm;h.RawRotation=Quaternion.Euler(-12*(1-reach),-4,0);
                    h.Grip.SetPositionAndRotation(palm,h.RawRotation);
                    Surfaces.Refresh();
                    ReadSkin(h,hold?1:0,0,dt);
                    if(frame>=19&&frame<=50)
                    {
                        Act(h,new Ray(fixedHead,(aim-fixedHead).normalized),hold);
                        if(frame==19)Layer("grab",frame,.26f);
                    }
                    h.Line.localScale=h.Tip.localScale=Vector3.zero;
                    h.Hot=-1;
                    trial.Tick(dt,false,hold);Draw(dt);FinishHands(dt);
                    if(frame==22)Require(h.Held==Release&&h.Skin.Gap(Release)<.006f&&h.Skin.Fingers!=0,
                        "recording follows direct contact and the solved grip");
                    if(frame==49)Require(h.Skin.Overlap<.001f&&h.Skin.Gap(Release)<.006f,
                        "recording reaches the stop without penetrating the handle");
                    if(frame==41)Require(trial.ReadyToRelease(Release)&&trial.Sim.Applied&&count==1,"recording starts at the physical catch");
                    if(firedAt>=0&&frame==firedAt+40)Require(trial.Recoil>.49f,"recording reaches the impulse on time");
                    yield return wait;
                    img.ReadPixels(new Rect(0,0,img.width,img.height),0,0,false);
                    img.Apply(false,false);
                    File.WriteAllBytes(Path.Combine(folder,frame.ToString("000")+".jpg"),img.EncodeToJPG(94));
                }
                Require(count==1&&trial.Sim.Applied&&trial.Sky.Rain>.61f&&Eye.transform.position==fixedHead,
                    "one launch with locked VR viewpoint and a visible shower");
                using(var writer=new BinaryWriter(File.Create(Path.Combine(folder,"release.wav"))))
                {
                    writer.Write(0x46464952);writer.Write(36+audio.Length*2);writer.Write(0x45564157);
                    writer.Write(0x20746D66);writer.Write(16);writer.Write((short)1);writer.Write((short)1);
                    writer.Write(SoundDesign.Rate);writer.Write(SoundDesign.Rate*2);writer.Write((short)2);
                    writer.Write((short)16);writer.Write(0x61746164);writer.Write(audio.Length*2);
                    for(int i=0;i<audio.Length;i++)
                    {
                        float envelope=Mathf.Clamp01(Mathf.Min(i*.0006f,(audio.Length-i)*.00014f));
                        writer.Write((short)(Mathf.Clamp(audio[i],-.98f,.98f)*envelope*32760));
                    }
                }
            }
            finally
            {
                Time.captureFramerate=oldRate;Destroy(img);
            }
        }

        void CheckControllers()
        {
            // Generated device events cover binding and world alignment, not native
            // tracking accuracy, optical quality, physical feel or vibration.
            var commissioned=career;
            Require(commissioned.Started&&commissioned.Completed(0)==Career.PerCity,"XR route fixture includes the second city");
            career=new Career();
            Require(!career.RayControl&&!Career.Load("{\"Started\":true,\"InputRevision\":1}").RayControl,
                "physical contact by default for both new and existing saves");
            Options(212);
            Require(career.RayControl&&Career.Load(career.Save()).RayControl,"optional pointer persists");
            Options(212);
            Require(!career.RayControl&&!Career.Load(career.Save()).RayControl,"turning the pointer off persists");
            // First exercise the optional seated ray path. Direct gestures
            // and collision sweeps are verified separately.
            career.RayControl=commissioned.RayControl=true;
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
                    // Feed long drags as actual samples along the path. A single
                    // half-metre tracking jump deliberately drops a held control.
                    if(palm.HasValue&&hands[index].Near&&hands[index].Held>=0&&grip>.5f)
                    {
                        Vector3 from=hands[index].Palm;
                        int ticks=Mathf.CeilToInt((palm.Value-from).magnitude/.096f);
                        for(int j=1;j<ticks;j++)Send(index,d,aim,trigger,grip,Vector3.Lerp(from,palm.Value,j/(float)ticks),twist);
                    }
                    Vector3 origin=Stand(spot==6?6:spot==5?5:0)+new Vector3(index==0?-.18f:.18f,-.2f,spot==5?-.15f:.15f);
                    if(paused)origin=Eye.transform.position+hud.rotation*new Vector3(index==0?-.14f:.14f,-.21f,.12f);
                    using(StateEvent.From(d,out var evt))
                    {
                        d["isTracked"].WriteValueIntoEvent(1f,evt);
                        d["trackingState"].WriteValueIntoEvent(3,evt);
                        d["devicePosition"].WriteValueIntoEvent(rig.InverseTransformPoint(palm??origin),evt);
                        Quaternion look=spot==5?Quaternion.LookRotation(-instruments.SurfaceNormal):
                            spot==6||spot==4?Quaternion.LookRotation(Face(spot)):Quaternion.identity;
                        d["deviceRotation"].WriteValueIntoEvent(Quaternion.Inverse(rig.rotation)*look*Quaternion.Euler(0,0,twist),evt);
                        d["pointerPosition"].WriteValueIntoEvent(rig.InverseTransformPoint(origin),evt);
                        d["pointerRotation"].WriteValueIntoEvent(Quaternion.Inverse(rig.rotation)*Quaternion.LookRotation(aim-origin),evt);
                        d["trigger"].WriteValueIntoEvent(trigger,evt);
                        d["grip"].WriteValueIntoEvent(grip,evt);
                        d["thumbstick"].WriteValueIntoEvent(stick,evt);
                        d["primaryButton"].WriteValueIntoEvent(primary?1f:0f,evt);
                        d["secondaryButton"].WriteValueIntoEvent(secondary?1f:0f,evt);
                        InputState.Change(d,evt);
                    }
                    if((hands[index].Palm-(palm??origin)).sqrMagnitude>.64f)hands[index].Skin.Reset();
                    Surfaces.Refresh();
                    ReadController(hands[index],d,index==0,1f/72);
                }
                Require(Surfaces.Count>500,"physical map built with "+Surfaces.Count+" primitives");
                Require(DeskHeight(.03f)==1.6f&&DeskHeight(2.45f)==1.6f&&
                    Mathf.Abs(DeskHeight(1.11f)-1.48f)<.001f&&Mathf.Abs(DeskHeight(1.88f)-1.66f)<.001f,
                    "seated and standing calibration reject invalid floor heights");
                SampleReach(Eye.transform.position+Vector3.down*.81f,true);
                Require(career.Reach==0,"resting hand cannot shorten the recorded reach");
                SampleReach(Eye.transform.position+Vector3.forward*.42f,true);
                var stored=Career.Load(career.Save());
                Require(Mathf.Abs(stored.Reach-.465f)<.001f,"real extension saved with calibration allowance");
                career.FixedReach=true;SampleReach(Eye.transform.position+Vector3.forward*.64f,true);
                Require(Mathf.Abs(career.Reach-.465f)<.001f,"fixed reach ignores new samples");
                career.FixedReach=false;
                StartControllerLessons(true);var pt=hud.TransformPoint(keys.Find(k=>k.id==201&&Visible(k)).area.center);
                for(int i=1;i<=10;i++)Send(0,l,pt,i*.1f,0);
                Send(0,l,pt,0,0);Require(lessonStep==1,"XR trigger lesson");
                Vector3 HoldPractice()
                {
                    PlaceTrainer();PadFrame();
                    var hand=hands[1];hand.Skin.Reset();
                    var pos=PracticeTool.position;
                    if(lessonStep==2)pos+=hud.up*PracticeRadius*practice.lossyScale.x;
                    var dir=hud.forward;
                    Send(1,r,pos,0,0,pos-dir*.32f);
                    var contact=pos-(hand.RawIndex-hand.Palm);
                    for(int i=0;i<24;i++)
                    {
                        Send(1,r,pos,0,0,contact-dir*(.182f-.008f*i));
                        if(hand.Skin.Gap(PracticeId)<.005f)break;
                    }
                    var palm=hand.Palm;
                    Send(1,r,pos,0,1,palm);
                    Require(lessonHand==1,"XR practice grip at the actual surface "+PracticeId);
                    return palm;
                }
                var grasp=HoldPractice();
                Send(1,r,pt,0,1,grasp-Vector3.up*.16f);Require(lessonStep==2,"XR pull lesson");
                Send(1,r,pt,0,0);
                grasp=HoldPractice();Send(1,r,pt,0,1,grasp,-55);Send(1,r,pt,0,0);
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
                Send(0,l,socket,0,1,socket);Guide();
                Require(halos[3].gameObject.activeSelf&&!halos[1].gameObject.activeSelf&&!trial.Connected,
                    "green alignment cue precedes committing the hose");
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
                var leftRim=gate-Vector3.up*.184f;
                Send(0,l,gate,0,1,leftRim);
                Require(hands[1].Held<0&&hands[0].Held==Gate&&hands[1].WaitRelease&&Mathf.Abs(trial.Valve-.5f)<.005f,
                    "second hand takes over the rim at the live value");
                Send(1,r,gate,0,0,rim60,86);
                Require(hands[0].Held==Gate&&Mathf.Abs(trial.Valve-.5f)<.005f,
                    "old hand releases without cancelling a two-hand turn");
                Send(0,l,gate,0,0,leftRim);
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
                PadFrame();
                var contact=messageAim-hands[1].RawIndex+hands[1].Palm;
                Send(1,r,messageAim,0,0,contact-hud.forward*.066f);
                Send(1,r,messageAim,0,0,contact+hud.forward*.007f);
                Require(page==Region&&chapter==1,"tracked fingertip opens the same mission list");
                OpenPage(-1);
                spot=2;
                Eye.transform.SetPositionAndRotation(Stand(2),Quaternion.identity);FitGuide();GlobeTick(0);Guide();PadFrame();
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
                    Require(!paused&&!casing.gameObject.activeSelf,"no tablet or hidden touch target below globe "+side);
                    ToggleTablet();Guide();PadFrame();
                    Vector3 rail=hud.TransformPoint(new Vector3(side==0?-707:707,-107,16));
                    Send(side,input,rail,0,0,rail-hud.forward*.125f);
                    Send(side,input,rail,0,0,rail-hud.forward*.042f);
                    Send(side,input,rail,0,1,rail-hud.forward*.036f);
                    Require(paused&&padHand==hands[side]&&page==Home&&holdPad,"tracked tablet rail "+side);
                    Vector3 raised=Stand(2)+new Vector3(side==0?-.18f:.18f,-.21f,.45f);
                    Send(side,input,rail,0,1,raised);
                    Require(Vector3.Distance(hud.position,raised)<hud.lossyScale.x*765&&
                        Mathf.Sign(hud.InverseTransformPoint(raised).x)==padSide,"tablet follows its full-size rail "+side);
                    Require(Vector3.Distance(hud.TransformPoint(new Vector3(707*padSide,-107,16)),raised)<.065f,
                        "the actual handle stays close to the tracked palm "+side);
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
                    Require(page==Region&&selectedJob==4&&padHand==hands[side]&&holdPad,
                        "held tablet previews mission five without starting it "+side);
                    PointAt(122);PointAt(139);PointAt(40);
                    Require(page==Region&&selectedJob==45&&trial.Free&&!keys.Exists(k=>k.id==36&&Visible(k)),
                        "locked city allows previews only "+side);
                    PointAt(122);PointAt(131);PointAt(41);
                    Require(page==Region&&selectedJob==6&&trial.Free&&keys.Exists(k=>k.id==36&&Visible(k)),
                        "selecting a timed mission leaves the clock stopped "+side);
                    OpenPage(Index);sheet=side*2;refresh=0;Guide();
                    var tapper=hands[1-side];
                    var picture=prints[side+2].rectTransform.position;
                    PadFrame();
                    var gap=tapper.RawIndex-tapper.Palm;
                    Send(1-side,pointer,picture,0,0,picture-gap-hud.forward*.066f);
                    Send(1-side,pointer,picture,0,0,picture-gap+hud.forward*.007f);
                    Require(page==2&&recipe==sheet*10+side+2&&padHand==hands[side],"direct touch opens the selected illustration "+side);
                    Send(1-side,pointer,picture,0,0,picture-gap-hud.forward*.066f);
                    Send(side,input,rail,0,0,raised);
                    Require(paused&&padHand==null,"tablet pins after releasing rail "+side);
                    ToggleTablet();Guide();PadFrame();
                    Require(!paused&&!casing.gameObject.activeSelf,"tablet closes by button "+side);
                }
                Require(!trial.Allowed(Release),"idle station cannot launch weather");
                void AimWithTouch()
                {
                    spot=5;
                    Eye.transform.SetPositionAndRotation(Stand(5),Quaternion.Euler(0,180,0));FitGuide();
                    int goal=trial.GoalSite;
                    var target=instruments.SitePoint(goal);
                    var other=instruments.SitePoint((goal+1)%6);
                    var start=Stand(5)-Vector3.forward*.18f;
                    Send(1,r,target,0,0,start);
                    Require(!trial.TargetSet&&hands[1].Sector==goal,"pointing alone only previews the site");
                    Send(1,r,target,0,1,start);
                    Require(!trial.TargetSet,"squeezing a side grip alone cannot change the weather destination");
                    Send(1,r,target,0,0,start);
                    Send(1,r,start+Vector3.up,1,0,start);
                    ReadController(hands[1],null,false,1f/72);
                    Send(1,r,target,1,0,start);
                    Require(!trial.TargetSet,"tracking loss ignores a still-held trigger");
                    Send(1,r,target,0,0,start);
                    Send(1,r,target,1,1,start);
                    Send(1,r,other,1,0,start);
                    Send(1,r,other,0,0,start);
                    Require(trial.TargetSet&&trial.AimConfirmed&&trial.Sky.Target==goal,
                        "single trigger targets a sector and moving the held ray cannot retarget it");
                }
                var savedMissionCount=career.StarsCount;
                trial=new RainTrial(true,0,career);
                trial.StartRadarPractice();
                Require(trial.RadarLesson&&trial.Next==RadarTarget,"returning VR operator can practise with a real mission save");
                AimWithTouch();
                Require(!trial.RadarLesson&&waitingForMap&&career.StarsCount==savedMissionCount,
                    "Touch Plus completes radar training without altering the route");
                waitingForMap=false;
                trial=new RainTrial(false,0,career,0){Armed=true,Uncovered=true};
                Require(!trial.TargetSet&&trial.Next==RadarTarget&&trial.Assisted&&!trial.Timed,
                    "Porto manual aim with assistance and no deadline");
                AimWithTouch();
                spot=2;Eye.transform.SetPositionAndRotation(Stand(2),Quaternion.identity);FitGuide();
                trial.Armed=false;trial.Uncovered=true;
                instruments.Draw(trial,.35f,Eye.transform,TorchGrip(),false);
                var cap=trial.Point(Safety)-Face(2)*.008f;
                Send(1,r,cap,0,0,cap-Vector3.forward*.39f);
                var fingerDelta=hands[1].RawIndex-hands[1].Palm;
                var surface=cap-fingerDelta;
                Send(1,r,cap,0,0,surface+Vector3.right*.153f);
                Send(1,r,cap,0,0,surface+Face(2)*.016f);
                Require(!trial.Armed,"side entry alone cannot commit the release safety");
                Send(1,r,cap,0,1,surface);
                Require(!trial.Armed,"squeezing the side grip is not a safety switch");
                Send(1,r,cap,0,0,surface-Face(2)*.083f);
                Send(1,r,cap,0,0,surface-Face(2)*.049f);
                Send(1,r,cap,0,0,surface+Face(2)*.007f);
                Debug.Log($"ARM tip {hands[1].RawIndex:F3} target {cap:F3} key {hands[1].FingerKey} index {hands[1].Skin.IndexGap(Safety):F3} offset {(hands[1].Skin.Tip-hands[1].RawIndex):F3}, {Surfaces.DebugBodies(hands[1].Skin)}");
                Require(StrokeFor(Safety)>.21f&&StrokeFor(Safety)<.71f&&!trial.Armed,
                    "finger moves the cap part way without committing");
                Send(1,r,cap,0,0,surface+Face(2)*.016f);
                Require(trial.Armed,"full index press arms the valve without a controller click");
                Send(1,r,cap,0,0,surface-Face(2)*.29f);
                OnApplicationFocus(true);
                var bar=trial.Point(Release);
                Send(0,l,bar,0,1,bar);Send(0,l,bar,0,0,bar);
                Require(!trial.Sim.Applied&&trial.Lever==0,"grip and release alone never move a lever");
                Send(0,l,bar,0,1,bar);
                var halfway=bar-Vector3.up*.235f;
                Send(0,l,halfway,0,1,halfway);
                Require(Mathf.Abs(trial.Lever-.47f)<.015f&&!trial.Sim.Applied,"physical lever follows the controller halfway");
                float gripDepth=Vector3.Dot(hands[0].Grip.position-trial.Point(Release),Face(2));
                Require(gripDepth<-.016f,"glove remains in front of curved handle at mid-stroke");
                for(int sample=1;sample<=13;sample++)
                {
                    var loweredPalm=bar-Vector3.up*(sample*.025f);
                    Send(0,l,loweredPalm,0,1,loweredPalm);
                    float gap=Vector3.Dot(hands[0].Grip.position-trial.Point(Release),Face(2));
                    Require(gap<-.045f&&gap>-.082f,"glove follows the entire release arc "+sample);
                }
                Send(0,l,halfway,0,1,halfway);
                Send(0,l,halfway,0,1,halfway-Vector3.up*.001f);
                Require(Mathf.Abs(trial.Lever-.47f)<.0001f,"small hand tremor cannot change lever position");
                Send(0,l,halfway,0,0,halfway);
                Require(!trial.Sim.Applied&&firingTrial==null,"short release stroke cannot start weather");
                for(int t=0;t<20;t++)trial.Tick(.05f,false,false);
                var lowered=bar-Vector3.up*.46f;
                Send(0,l,bar,0,1,bar);
                for(int sample=1;sample<=18;sample++)
                {
                    var loweredPalm=bar-Vector3.up*(sample*.025f);
                    Send(0,l,loweredPalm,0,1,loweredPalm);
                    if(sample>=14)
                    {
                        float gap=Vector3.Dot(hands[0].Grip.position-trial.Point(Release),Face(2));
                        Require(gap<-.045f&&gap>-.082f,"glove follows the release arc past detent "+sample);
                    }
                    Require(trial.Sim.Applied==(sample>=14)&&Held(Release),"weather starts at the detent with grip held "+sample);
                }
                Send(0,l,halfway,0,1,halfway);Send(0,l,lowered,0,1,lowered);
                Send(0,l,lowered,0,0,lowered);
                Require(trial.Sim.Applied&&trial.Sim.Changes==1,"reversing and crossing again never double-fires");
                Require(firingTrial==trial&&firingStage==0,"one haptic response scheduled on a committed stroke");
                var tracked=Eye.transform.position;
                leftImpulses=rightImpulses=0;
                for(int beat=0;beat<Impulses.Length;beat++)
                {
                    hands[0].CancelFeedback();hands[1].CancelFeedback();
                    while(trial.ReleaseTime<Impulses[beat])trial.Tick(.01f,false,false);
                    ReleaseFeedback(.01f);
                    Require(firingStage==beat+1&&leftImpulses==beat+1&&rightImpulses==Mathf.Max(0,beat-ContactCount+2),
                        "synchronised pressure beat "+beat);
                    PreviewImpact();
                    Require(Eye.transform.position==tracked,"XR tracking remains unchanged on beat "+beat);
                }
                Require(firingTrial==null,"no continued vibration after recoil");
                var runningTrial=trial;
                trial=new RainTrial(false,0,career,0){Armed=true,Uncovered=true};
                trial.SelectSite(trial.GoalSite);
                int releaseSounds=0;
                trial.Sound=cue=>{if(cue=="lever")releaseSounds++;};
                var shortPull=bar-Vector3.up*.33f;
                Send(0,l,bar,0,1,bar);Send(0,l,shortPull,0,1,shortPull);
                Send(0,l,shortPull,0,0,shortPull);
                Require(releaseSounds==0&&!trial.Sim.Applied,"no false release sound just below detent");
                for(int t=0;t<20;t++)trial.Tick(.05f,false,false);
                Send(0,l,bar,0,1,bar);Send(0,l,shortPull,0,1,shortPull);
                Require(!trial.ReadyToRelease(Release)&&!trial.Sim.Applied&&Held(Release),"stroke below the detent remains idle until moved further");
                ReadController(hands[0],null,true,1f/72);
                Send(0,l,bar,0,1,bar);
                Require(!Held(Release)&&!trial.Sim.Applied,"lost tracking cancels stroke and waits for grip release");
                Send(0,l,bar,0,0,bar);
                for(int t=0;t<20;t++)trial.Tick(.05f,false,false);
                Send(0,l,bar,0,1,bar);Send(0,l,lowered,0,1,lowered);Send(0,l,lowered,0,0,lowered);
                Require(releaseSounds==1&&trial.Sim.Applied,"one valid stroke produces exactly one release sound");
                paused=true;ReleaseFeedback(.05f);paused=false;
                Require(firingTrial==null,"menu cancels pending recoil impulses");
                trial=runningTrial;GlobeTick(0);
                var frontPin=planet.TransformPoint(globePins[level]*.303f);
                Send(0,l,frontPin,0,0,frontPin);Send(0,l,frontPin,0,1,frontPin);Send(0,l,frontPin,0,0,frontPin);
                Require(!paused&&pendingIsland==level,"globe selects without opening a screen");
                ToggleTablet();
                Require(page==Region&&chapter==level&&paused,"button opens the selected island");
                Vector3 currentAim=hud.TransformPoint(keys.Find(k=>k.id==40&&Visible(k)).area.center);
                Send(1,r,currentAim,0,0);Send(1,r,currentAim,1,0);Send(1,r,currentAim,0,0);
                Require(page==Region&&selectedJob==trial.Job&&trial==runningTrial&&trial.Sim.Applied,"globe preserves the active weather");
                StartSelected();
                Require(!paused&&trial==runningTrial&&trial.Sim.Applied,"continuing from the mission row preserves the active weather");
                trial=new RainTrial(false,1,career,6);level=1;spot=5;
                Require(!trial.TargetSet&&!trial.Assisted&&trial.Next==RadarTarget,"second city requires manual radar targeting");
                QuickApproach();
                Require(destination==5&&approach==RadarTarget,"approach key requests the touch layout during a mission");
                feet=Stand(5);Location(5);destination=-1;transition=0;
                Require(instruments.CloseRadar&&closeUp,"arrival extends radar within reach");
                QuickApproach();
                Require(destination==5&&approach<0,"a second approach key returns to overview");
                feet=Stand(5);Location(5);destination=-1;transition=0;
                Require(!instruments.CloseRadar&&!closeUp,"radar returns to full size without changing aim");
                refresh=0;UpdateWatch();
                Require(trial.Timed&&WatchText==trial.Site(trial.GoalSite),"watch shows the requested place while aligning a timed mission");
                AimWithTouch();
                for(int site=0;site<6;site++)
                {
                    Vector3 target=instruments.SitePoint(site);
                    Require(instruments.HitSector(new Ray(Vector3.zero,Vector3.down),target,true,out _)==site,"direct palm sector "+site);
                }
                // Use both actual glove poses on every label and relief model.
                for(int layout=0;layout<2;layout++)
                {
                    instruments.SetRadarReach(layout==1);
                    for(int side=0;side<2;side++)
                    {
                        XRController input=side==0?l:r;
                        var h=hands[side];
                        var raised=Stand(5);
                        Send(side,input,raised,0,0,raised);
                        var offset=h.RawIndex-h.Palm;
                        for(int face=0;face<2;face++)
                        for(int i=0;i<6;i++)
                        {
                            Vector3 site=face==0?instruments.SitePoint(i):instruments.LabelPoint(i);
                            var origin=site-offset;
                            var over=origin+instruments.SurfaceNormal*.21f;
                            Send(side,input,site,0,0,over);
                            for(int n=0;n<17;n++)Send(side,input,site,0,0,over-instruments.SurfaceNormal*((n+1)*.016f));
                            if(trial.Sky.Target!=i)Debug.Log($"RAD {side} {i} {face} {layout} ready {h.RadarReady} got {h.Sector} at {h.Skin.Closest} dz {h.Skin.IndexGap(SurfaceId.Radar+i):F4} delta {(h.Skin.Tip-h.RawIndex).magnitude:F4}");
                            Require(trial.Sky.Target==i&&h.Sector==i,"touch with free index finger "+side+" / "+i+" / label "+face+" / reach "+layout);
                            var adjacent=instruments.SitePoint((i+1)%6);
                            Send(side,input,adjacent,0,0,adjacent-offset);
                            Require(trial.Sky.Target==i,"sliding across the relief does not select twice "+side+" / "+i+" / label "+face+" / reach "+layout);
                            Send(side,input,site,0,0,raised);
                        }
                    }
                }
                instruments.SetRadarReach(false);
                spot=1;
                trial=new RainTrial(true,0,career);
                Eye.transform.SetPositionAndRotation(Stand(1),Quaternion.identity);FitGuide();
                var hub=trial.Point(Moisture);
                Vector3 Rim(float degrees)=>hub+Quaternion.AngleAxis(-degrees,Vector3.forward)*Vector3.up*.195f;
                trial.Change(Moisture,0);
                Send(0,l,hub,0,0,Rim(0));Send(0,l,hub,0,1,Rim(0));
                for(int angle=15;angle<=300;angle+=15)
                {
                    Send(0,l,hub,0,1,Rim(angle));
                    Require(Mathf.Abs(trial.Setting(Moisture)-angle/300f)<.003f,"humidity follows full rim sweep at "+angle);
                }
                Send(0,l,hub,0,1,Rim(330));Send(0,l,hub,0,1,Rim(315));
                Require(Mathf.Abs(trial.Setting(Moisture)-.95f)<.005f,"immediate response after overshooting high stop");
                Send(0,l,hub,0,0,Rim(315));
                Send(1,r,hub,0,0,hub);Send(1,r,hub,0,1,hub);
                Send(1,r,hub,0,1,hub,60);Send(1,r,hub,0,0,hub,60);
                Debug.Log($"DIAL end {trial.Setting(Moisture)} roll {hands[1].Roll}");
                Require(Mathf.Abs(trial.Setting(Moisture)-.75f)<.005f,"right wrist fine tuning after a left hand grip");
                // Repeat the cabinet gestures on an isolated fuse fault with tracked hands.
                spot=4;level=0;
                trial=new RainTrial(true,0,new Career{Started=true});
                trial.StartRepairPractice(Cartridge);
                Eye.transform.SetPositionAndRotation(Stand(4),Quaternion.Euler(0,180,0));FitGuide();
                void ServiceGrip(int id,Vector3 motion)
                {
                    Vector3 origin=trial.Point(id),end=origin+Rotate(4,motion);
                    Send(1,r,origin,0,1,origin);
                    float turn=id==Ignition?-95:0;
                    Send(1,r,origin,0,1,end,turn);
                    Send(1,r,origin,0,0,end,turn);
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
                ServiceGrip(Ignition,Vector3.zero);
                Require(!trial.Down&&trial.Sim.Powered,"XR key restores power");
                spot=6;level=0;career=new Career{Started=true,Credits=410,RayControl=true};
                trial=new RainTrial(true,0,career);
                Eye.transform.SetPositionAndRotation(Stand(6),Quaternion.Euler(0,180,0));FitGuide();
                void SettleDisplay()
                {
                    // Simulated elapsed time also expires the shop's real-time latch.
                    pressUntil[1]=pressUntil[2]=0;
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
                var pay=ShopPoint(2);var axis=Face(6);
                Send(1,r,pay,0,0,pay);
                Send(1,r,pay,0,1,pay);
                Send(1,r,pay,0,0,pay);
                Require(OnCounter&&career.Credits==410&&career.Order<0,"grip alone cannot buy the displayed sample");
                var press=pay-axis*.067f-(hands[1].RawIndex-hands[1].Palm);
                Send(1,r,pay,0,0,press+Vector3.right*.31f);
                Send(1,r,pay,0,0,press+axis*.022f);
                Require(OnCounter&&career.Credits==410,"sideways brush of the payment button is harmless");
                Send(1,r,pay,0,0,press-axis*.081f);
                Send(1,r,pay,0,0,press+axis*.006f);
                Debug.Log($"PAY fingertip {hands[1].RawIndex:F3} target {(pay-axis*.067f):F3} body {hands[1].Skin.Closest} index {hands[1].Skin.IndexGap(SurfaceId.Pay):F3} key {hands[1].FingerKey}");
                Require(StrokeFor(PayId)>.15f&&OnCounter&&career.Credits==410,"cash register follows the fingertip before payment");
                leftImpulses=rightImpulses=0;
                Send(1,r,pay,0,0,press+axis*.024f);
                Send(1,r,pay,0,0,press+axis*.029f);
                Require(career.Order==0&&career.Credits==410-Career.Price[0],"pressing the green cap directly buys exactly once");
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
                StickWalk(Vector2.left,107);StickWalk(Vector2.up,167);
                Require(feet.x< -2.42f && feet.z>.43f&&feet.z<=.501f,"VR stick can reach the glass through the former left bay");
                StickWalk(Vector2.down,154);StickWalk(Vector2.right,107);
                Require(Vector3.Distance(feet,Stand(2))<.05f,"VR stick returns from the left passage past the desk");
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
                for(int id=0;id<=Wire;id++)
                {
                    if(id==Socket)continue;
                    int zone=Zone[id];
                    feet=Stand(zone);approach=id;Location(zone);
                    if(id==RadarTarget)
                    {
                        Require(instruments.CloseRadar&&ClearAisle(feet.x,feet.z)&&Mathf.Abs(feet.x)<.01f,
                            "radar approach faces the centre and presents the touch surface");
                        for(int height=Career.MinHeightStep;height<=Career.MaxHeightStep;height++)
                        {
                            career.HeightOffset=height;
                            feet=Stand(zone);approach=id;Location(zone);
                            var nearRay=feet-Vector3.up*.21f;
                            for(int i=0;i<6;i++)
                            {
                                var target=instruments.LabelPoint(i);
                                var shoulder=nearRay+Vector3.right*Mathf.Sign(target.x)*.18f;
                                Require(Vector3.Distance(shoulder,target)<.56f&&Vector3.Distance(shoulder,instruments.SitePoint(i))<.56f,
                                    "seated reach for the label and model "+i+" / height "+height);
                                foreach(var p in new[]{instruments.SitePoint(i),target,instruments.BoardPoint(i)})
                                {
                                    var ray=new Ray(nearRay,p-nearRay);
                                    Require(instruments.HitSector(ray,nearRay,true,out _)==i,"close ray "+i+" / height "+height+" at "+p);
                                }
                            }
                        }
                        career.HeightOffset=0;
                        continue;
                    }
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
