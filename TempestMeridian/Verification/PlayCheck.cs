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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-tempestCheck")<0)return;
            Application.runInBackground=true;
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

        IEnumerator ArchivePhoto(int entry)
        {
            bool before=hud.gameObject.activeSelf;
            hud.gameObject.SetActive(false);
            yield return new WaitForEndOfFrame();
            var card=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            card.ReadPixels(new Rect(0,0,card.width,card.height),0,0);card.Apply();
            var path=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Postcards"));
            Directory.CreateDirectory(path);
            File.WriteAllBytes(Path.Combine(path,"Chapter"+entry+".jpg"),card.EncodeToJPG(90));
            Destroy(card);
            hud.gameObject.SetActive(before);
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
            for(int i=0;i<6;i++)
            {
                Ray ray=CheckRay(instruments.SitePoint(i));
                var h=hands[1]; Act(h,ray,false);Act(h,ray,true);Act(h,ray,false);
                Require(trial.Sky.Target==i && trial.TargetSet,"ray directly selects sector "+i);
            }
            trial.Change(Wheel,.6f);trial.Drop(Wheel);
        }
        void ClickPart(int id)
        {
            var ray=CheckRay(trial.Point(id));var h=hands[1];
            Act(h,ray,false);Require(h.Hot==id,"hit part "+id+" in "+spot);
            Act(h,ray,true);Act(h,ray,false);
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

        IEnumerator CheckDock()
        {
            int stage=training,read=career.ReadLog;training=0;career.ReadLog=0;refresh=0;
            yield return null;
            Require(mailLed.gameObject.activeSelf,"solid unread indicator active");
            var eye=Eye.transform;
            var start=eye.position;var pose=eye.rotation;
            var sample=new Texture2D(72,40,TextureFormat.RGB24,false);
            int unstable=0,worst=0,flickers=0;
            bool previous=mailLed.gameObject.activeSelf;
            for(int frame=0;frame<24;frame++)
            {
                yield return new WaitForSecondsRealtime(.083f);
                eye.position=start+Vector3.right*(.05f*Mathf.Sin(frame*.44f));
                eye.rotation=Quaternion.LookRotation(casing.position-eye.position);
                yield return new WaitForEndOfFrame();
                if(frame==0||frame==9)
                {
                    var screen=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                    screen.ReadPixels(new Rect(0,0,screen.width,screen.height),0,0);screen.Apply();
                    string label=frame==0?"110-dock":"111-dock";
                    File.WriteAllBytes(Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath,"../..")),"Captures",label+".png"),screen.EncodeToPNG());
                    Debug.Log("CAPTURED "+label+" "+screen.width+"x"+screen.height);
                    Destroy(screen);
                }
                var centre=Eye.WorldToScreenPoint(casing.position);
                sample.ReadPixels(new Rect(Mathf.Round(centre.x)-36,Mathf.Round(centre.y)-20,72,40),0,0);
                sample.Apply();
                var rgb=sample.GetPixels32();int edges=0;
                for(int y=1;y<40;y++)for(int x=1;x<72;x++)
                {
                    int n=y*72+x;
                    if(Mathf.Abs(rgb[n].g-rgb[n-1].g)>15||Mathf.Abs(rgb[n].g-rgb[n-72].g)>15)edges++;
                }
                worst=Mathf.Max(worst,edges);
                if(edges>10)unstable++;
                bool next=mailLed.gameObject.activeSelf;
                if(previous!=next)flickers++;
                previous=next;
            }
            eye.SetPositionAndRotation(start,pose);Destroy(sample);training=stage;career.ReadLog=read;refresh=0;
            Debug.Log("DOCK: contaminated frames "+unstable+"/24, peak edge pixels "+worst+", LED toggles "+flickers);
            Require(unstable==0&&flickers==0,"stable dock glass and indicator during lateral head movement");
        }

        IEnumerator CheckCityLife()
        {
            // Verification players bypass both PlayerPrefs and the persistent photo directory.
            var saved=career;
            FinishDispatch();
            career=new Career{LastDispatch=saved.LastDispatch,Started=true,Infinite=true,Protected=true,Quality=2};
            Begin(true,0);Arrive(3);
            var d=trial.Region;
            trial.Sky.Hour=12;
            d.water=d.energy=d.mood=d.economy=d.nature=20;
            yield return new WaitForSecondsRealtime(1.45f);
            yield return Shot("120-quiet");
            int few=city.VisibleResidents;
            float lowGrid=city.GridPower,lowWater=city.ReservoirLevel;
            Require(few==0&&lowGrid<.15f&&lowWater<.3f&&!city.InBloom&&!city.MarketOpen,"low wellbeing shuts shops and empties the streets");
            d.water=d.energy=d.mood=d.economy=d.nature=88;
            yield return new WaitForSecondsRealtime(1.45f);
            yield return Shot("121-thriving");
            Require(city.VisibleResidents>few&&city.GridPower>lowGrid+.5f&&city.ReservoirLevel>lowWater+.5f&&city.MarketOpen&&city.InBloom,
                "same scene restores crowd, grid, water, market and flowers");
            d.water=30;Arrive(2);yield return null;
            CheckKey(17);yield return Shot("122-appeal");
            Require(OfferLocal&&NeedFor(0)==1,"home proposes a request determined by the actual weakest stat");
            CheckKey(170);yield return Shot("123-needs");
            Require(metricFocus==1&&people.text.Length>0,"city tab selects water");
            CheckKey(190);yield return null;
            Require(metricFocus==0&&advice.text==Improve[0]&&SelectedNeed<0,"select happiness to find actionable advice");
            CheckKey(191);
            CheckKey(180);yield return new WaitForSecondsRealtime(.52f);
            Require(spot==5&&LocalRunning&&trial.Next==Wheel&&trial.LocalTarget==5,"one tap accepts the water request and leads to its radar");
            yield return Shot("129-goal");SetLever(Wheel,1);
            CheckKey(17);yield return Shot("124-local");
            CheckKey(36);yield return new WaitForSecondsRealtime(.49f);
            Require(spot==1,"one tap from an accepted request takes the operator to climate controls");
            SetLever(Moisture,.70f);SetLever(Mist,.60f);SetLever(Blower,.20f);
            yield return Journey(2);
            SetLever(Release,1);yield return null;
            for(int i=0;i<42;i++)trial.Tick(.1f,false,false);
            yield return Shot("125-serving");
            for(int i=0;i<55&&!trial.LocalDone;i++)trial.Tick(.1f,false,false);
            yield return null;
            Require(trial.LocalDone&&trial.LocalAward==Civic.Bonus&&career.Paid(0,1)&&d.water>=60,"resident request resolved and paid");
            Require(career.Prosperous==1&&career.TechCount==1&&Entries>0,"healthy region unlocks a technology");
            CheckKey(17);CheckKey(110);yield return Shot("126-receipt");
            int first=career.LastDispatch;
            Require(!storyMode&&career.Recent().change[1]>200,"positive impact recorded once a request finishes");
            CheckKey(170);CheckKey(182);yield return Shot("127-award");
            CheckKey(5);
            SetLever(StopBar,1);yield return null;
            trial.Armed=trial.Uncovered=true;trial.Coil=true;
            trial.Change(Heat,.7f);trial.Change(Moisture,1);trial.Change(Mist,1);
            trial.Change(Blower,1);trial.Change(Charge,1);
            trial.Change(Release,1);trial.Drop(Release);yield return null;
            for(int i=0;i<74;i++)trial.Tick(.1f,false,false);
            yield return new WaitForSecondsRealtime(.4f);
            trial.Shutdown();yield return null;
            Require(Entries>=2&&career.Recent().change[0]<0&&career.LastDispatch>first,"destructive weather posts a negative delta");
            CheckKey(17);CheckKey(110);yield return Shot("128-loss");
            Require(eventPage==Entries-1,"most recent intervention first");
            CheckKey(115);Require(eventPage==Entries-2,"chronological step to preceding entry");
            CheckKey(116);Require(eventPage==Entries-1,"return to latest entry");
            var loaded=Career.Load(career.Save());
            Require(loaded.LastDispatch==career.LastDispatch&&loaded.Recent().change[0]==career.Recent().change[0]&&loaded.TechCount==1,
                "save roundtrip preserves journal, signed diffs and tech");
            for(int i=0;i<50;i++)loaded.Remember(new DispatchRecord{city=0,change=new int[5]});
            Require(loaded.History.Length==36&&loaded.LastDispatch-loaded.History[0].serial==35,"bounded chronological journal");
            Require(Headline(loaded.Recent().change)==0,"neutral report handles zero movement");
            CheckKey(170);d.mood=30;d.water=16;CheckKey(190);CheckKey(180);
            yield return new WaitForSecondsRealtime(.42f);
            Require(LocalRunning&&trial.LocalNeed==0,"honour a selected request even when water is a lower stat");
            var chosen=trial;
            CheckKey(17);CheckKey(122);CheckKey(130);CheckKey(120);
            Require(page==CityInfo&&trial==chosen&&LocalRunning&&metricFocus==0,"same-city management preserves an active request");
            CheckKey(122);CheckKey(135);CheckKey(120);
            Require(page==ConfirmSwitch&&chapter==5&&trial==chosen,"changing cities protects the accepted request");
            CheckKey(123);Require(page==CityChoice&&level==0&&LocalRunning,"cancelling city change keeps the request");
            CheckKey(18);CheckKey(141);
            Require(!LocalRunning&&!paused&&experiment,"cancel a request without restarting free play");
            career=saved;
        }

        IEnumerator CheckPlayer()
        {
            // The first player frames can still carry the outgoing Unity splash fade.
            yield return new WaitForSecondsRealtime(2.5f);
            Require(verification && !xr && aligned && trial.Guided && spot==2 && training==1,"first visit opens interactive training");
            Require(paused&&page==Journal&&log==0&&archivePic.texture!=null,"arrival log with photograph");
            Require(Application.productName==GameTitle.Name&&Application.version==GameTitle.Version,
                "player identity "+Application.productName+" "+Application.version);
            Require(brand.gameObject.activeInHierarchy&&brandName.text==GameTitle.Name&&brandSubtitle.text==GameTitle.Subtitle,"title and subtitle on first log");
            yield return Shot("38-arrival");CheckKey(117);
            Require(!paused&&training==1,"start training from first message");
            yield return Shot("39-look");yield return CheckDock();yield return null;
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
            CheckKey(31);yield return null;Require(!Hints,"hints and highlights disabled");
            CheckKey(31);CheckKey(32);yield return null;Require(career.Muted&&Hints,"effects toggled separately");
            CheckKey(32);
            for(int q=0;q<4;q++){CheckKey(30);yield return null;Require(trial.Sky.Quality==(q<3?q:2),"quality cycle "+q);}
            CheckKey(18);yield return new WaitForSecondsRealtime(.29f);yield return Shot("80-home");Require(brand.gameObject.activeInHierarchy&&brandName.text==GameTitle.Name&&brandSubtitle.text==GameTitle.Subtitle,"tablet title and subtitle");CheckKey(21);yield return Shot("63-missions");
            Require(page==Region&&chapter==0,"missions opens active city");
            var liveTrial=trial;
            CheckKey(43);Require(trial==liveTrial&&page==Region,"locked mission keeps attempt");
            CheckKey(35);Require(page==CityChoice&&chapter==1,"browse next city without ending an attempt");CheckKey(34);
            CheckKey(120);Require(page==ConfirmSwitch&&trial==liveTrial,"leaving live attempt needs confirmation");
            CheckKey(123);Require(page==CityChoice&&chapter==0&&trial==liveTrial,"keep the current mission and return to the city choice");
            CheckKey(18);CheckKey(122);CheckKey(134);CheckKey(120);yield return Shot("132-confirm");
            Require(page==ConfirmSwitch&&chapter==4&&trial==liveTrial,"home city picker protects the live mission");
            CheckKey(123);Require(page==CityChoice&&chapter==4&&trial==liveTrial,"cancel keeps the preview city and current controls");
            CheckKey(18);CheckKey(110);yield return Shot("81-archive");CheckKey(169);yield return Shot("115-tools");CheckKey(87);yield return Shot("72-map");CheckKey(18);CheckKey(169);CheckKey(20);
            CheckKey(88);yield return Shot("73-comfort");
            CheckKey(81);CheckKey(82);CheckKey(83);CheckKey(84);CheckKey(80);
            Require(career.Smooth && career.LeftHand && career.SmallTurns && career.HeightOffset==-1 && career.Precise,"VR comfort toggles");
            CheckKey(81);CheckKey(82);CheckKey(83);CheckKey(85);CheckKey(80);
            Require(!career.Smooth&&!career.LeftHand&&!career.SmallTurns&&!career.Precise&&career.HeightOffset==0,"reset to assisted teleport");
            CheckKey(18);CheckKey(169);CheckKey(20);
            Require(paused && menu.gameObject.activeSelf && trial.Elapsed==stopped,"help pauses the trial");
            CheckKey(5);
            Require(!paused,"resume from help");
            yield return Journey(4);
            yield return Shot("51-generator");
            ClickPart(Door);
            yield return new WaitForSecondsRealtime(.52f);
            yield return Shot("52-service");
            PlaceItem(Cartridge); PlaceItem(Lead);SetLever(Ignition,1);
            Require(!trial.Down && trial.Sim.Powered,"generator started by key");
            yield return null;
            Require(paused&&page==Home&&career.ReadLog<=Latest,"new journal entry is optional and opens on the active goal");
            yield return Shot("112-task");
            Require(briefStep.text.Contains(trial.Site(trial.GoalSite))&&trial.Next==Wheel,"tablet shows radar target");
            CheckKey(36);yield return new WaitForSecondsRealtime(.52f);
            Require(!paused&&spot==5&&trial==liveTrial,"next action takes player directly to radar without restarting");
            yield return Shot("53-radar");
            CheckSectors();
            SetLever(Wheel,0);
            Require(trial.Next==Heat,"aim at farmland via steering wheel");
            yield return Journey(1);
            SetLever(Heat,.65f);
            Require(trial.Next==Moisture,"above freezing");
            SetLever(Moisture,.77f);
            Require(trial.Next==Mist,"humidity set");
            SetLever(Mist,.75f);
            SetLever(Blower,.3f);
            Require(trial.Next==Cover && !trial.Sim.Applied,"climate staged until discharge");
            yield return Shot("43-climate");
            yield return Journey(2);
            yield return Shot("44-release");
            var surface=planet.TransformPoint(globePins[level]*.3f);
            var ballRay=CheckRay(surface);
            Act(hands[1],ballRay,false); Act(hands[1],ballRay,true); Act(hands[1],ballRay,false);
            Require(paused&&page==CityChoice&&chapter==0,"select current port on the globe");
            yield return Shot("130-globe");
            CheckKey(126);Require(page==Region&&chapter==0&&trial==liveTrial,"globe to story without starting a mission");
            CheckKey(40);Require(!paused&&trial==liveTrial&&trial.Next==Cover,"resume mission from globe without losing lever settings");
            float oldYaw=planetYaw;
            Act(hands[1],ballRay,true);
            Act(hands[1],CheckRay(surface-Vector3.right*.2f),true);
            Act(hands[1],CheckRay(surface-Vector3.right*.2f),false);
            Require(!paused&&Mathf.Abs(planetYaw-oldYaw)>12,"rotate globe without changing district");
            planetYaw=oldYaw;
            ClickPart(Cover);
            yield return new WaitForSecondsRealtime(.35f);
            ClickPart(Safety);Require(trial.Armed,"safety interlock released");
            SetLever(Release,1);
            Require(trial.Sim.Applied && trial.Sim.Transition>0,"lever starts formation");
            yield return new WaitForSecondsRealtime(1.13f);
            yield return Shot("71-burst");
            yield return new WaitForSecondsRealtime(1.47f);
            for(int i=0;i<24 && trial.Sim.Scene[0]<.67f;i++)yield return null;
            Require(trial.Sim.Scene[0]>.67f && Forecast.Has(trial.Sim.ActiveMask,Forecast.Rain),"rain reaches city");
            Require(trial.CanPull && trial.Lever==0,"discharge returns to idle");
            yield return Shot("45-rain");
            yield return Journey(5);
            yield return Shot("64-irrigation");
            yield return Journey(2);
            float until=Time.realtimeSinceStartup+8;
            while(trial.Harvest<99.99f && Time.realtimeSinceStartup<until)yield return null;
            SetLever(StopBar,1);yield return null;
            Require(trial.Won && trial.FinalScore>=500 && trial.Rained>=4.99f,"rain mission scored");
            Require(trial.Sim.Dryness<.36f && trial.Sim.Wetness>.60f,"crop recovery");
            yield return Shot("46-success");
            Require(Entries>0&&career.Recent().change[0]>0&&career.Recent().change[1]>0,"harvest result includes mood and water gain");
            CheckKey(110);yield return Shot("118-events");
            var photoDelay=Time.realtimeSinceStartup+2;
            while(!PhotoReady(career.LastDispatch)&&Time.realtimeSinceStartup<photoDelay)yield return null;
            Require(!storyMode&&PhotoReady(career.LastDispatch)&&archivePic.texture is Texture2D,"event photo from the rendered scene");
            CheckKey(172);Require(storyMode&&log==1,"read chapters separately");
            CheckKey(171);CheckKey(117);Require(page==CityInfo&&chapter==0,"open city directly from a journal entry");
            yield return Shot("119-trends");
            CheckKey(18);CheckKey(25);
            CheckKey(5);yield return null;
            ClickPart(Pad);Require(paused&&page==Home,"pick up tablet even after finishing a mission");
            CheckKey(5);
            var nextPin=planet.TransformPoint(globePins[career.NextStory/4]*.3f);
            var afterWin=CheckRay(nextPin);
            Act(hands[1],afterWin,false);Act(hands[1],afterWin,true);Act(hands[1],afterWin,false);
            Require(paused&&page==CityChoice&&chapter==career.NextStory/4,"globe opens next city after mission results");
            CheckKey(5);
            yield return Journey(3);
            Require(town==0 && feet==Stand(3,0),"first city lookout");
            for(int i=0;i<95;i++)trial.Tick(.1f,false,false);
            Require(!trial.Sim.Applied && trial.Damage<5 && trial.Sky.Flood<.01f,"irrigation drains without flooding the town");
            yield return Shot("47-town");
            CheckKey(3);yield return new WaitForSecondsRealtime(.52f);
            Require(town==1 && feet==Stand(3,1),"second city lookout");
            yield return Journey(0);
            feet=new Vector3(-6.1f,1.6f,-3.6f);
            Eye.transform.SetPositionAndRotation(feet,Quaternion.Euler(0,90,0));
            yield return Shot("48-hall");
            Recenter();
            for(int i=0;i<24;i++)Walk(Vector2.right,1f/30);
            Require(spot==2 && feet.x> -4,"traversable service aisle");
            CheckKey(17);CheckKey(122);yield return Shot("82-regions");CheckKey(132);yield return Shot("131-tablet");
            Require(page==CityChoice&&chapter==2&&level==0&&cityPicture.texture==postcards[2],"tablet shows a city without starting it");
            CheckKey(126);yield return Shot("113-locked");
            CheckKey(125);Require(page==Region&&chapter==0,"locked city leads directly to available story chapter");
            CheckKey(122);CheckKey(132);CheckKey(126);
            CheckKey(121);yield return Shot("83-city");CheckKey(190);yield return Shot("116-mood");CheckKey(182);yield return Shot("117-tech");CheckKey(183);CheckKey(122);CheckKey(132);CheckKey(120);
            Require(page==CityInfo&&trial.Sandbox&&chapter==2&&level==2&&!LocalRunning,"manage a story-locked city with no automatic request");
            var metropolis=trial;
            CheckKey(122);CheckKey(132);CheckKey(120);
            Require(page==CityInfo&&trial==metropolis,"reopening management reuses weather and resources");
            CheckKey(5);yield return Journey(1);
            Require(spot==1 && trial.Free && level==2 && trial.Sim.Water==100,"free play in metropolis");
            var rim=trial.Point(Moisture)+Vector3.up*.167f;
            Act(hands[1],CheckRay(rim),false);
            Act(hands[1],CheckRay(rim),true);
            for(int step=1;step<=20;step++)
            {
                var point=trial.Point(Moisture)+Quaternion.Euler(0,0,-step*4)*Vector3.up*.167f;
                Act(hands[1],CheckRay(point),step!=20);
            }
            Require(trial.Value[1]>.8f,"clockwise rim turn raises humidity");
            SetLever(Moisture,.83f);
            SetLever(Mist,.89f);
            SetLever(Blower,.6f);
            yield return Journey(2);
            PlaceItem(Jumper); Require(trial.Coil,"induction lead connected");SetLever(Charge,.72f);
            SetLever(Release,1);
            yield return new WaitForSecondsRealtime(2.6f);
            for(int i=0;i<24 && trial.Sim.Scene[4]<.62f;i++)yield return null;
            Require(Forecast.Has(trial.Sim.ActiveMask,Forecast.Storm) && trial.Sim.Scene[4]>.62f,"free mode storm");
            yield return Shot("49-free-storm");
            for(int i=0;i<102;i++)trial.Tick(.1f,false,false);
            Require(trial.Sim.Basin>.98f && trial.Sim.Scene[5]>.8f,"free mode heavy storm still floods the town");
            SetLever(Charge,1);
            yield return Journey(1);SetLever(Blower,1);
            yield return Journey(2);SetLever(Release,1);
            for(int i=0;i<48;i++)trial.Tick(.1f,false,false);
            Require(trial.Sky.Vortex>.5f,"tornado and flood simultaneously");
            yield return Shot("54-vortex");
            yield return Journey(3);
            yield return Shot("65-disaster");
            for(int i=0;i<131;i++)trial.Tick(.1f,false,false);
            Require(trial.Blackout&&trial.Sky.Thunder>.5f,"blackout does not clear storm");
            yield return Journey(4);
            yield return Shot("55-alarm");
            ClickPart(Lamp);ClickPart(Door);
            yield return new WaitForSecondsRealtime(.48f);
            yield return Shot("66-repair");ClickPart(Cut);PlaceItem(Cartridge);SetLever(Ignition,1);
            Require(!trial.Blackout&&trial.Sim.Operational,"isolated fuse replaced and restarted");
            yield return Journey(2);ClickPart(Pad);yield return null; Require(paused&&page==Home,"physical tablet");CheckKey(169);CheckKey(23);yield return Shot("56-store");
            CheckKey(46); yield return new WaitForSecondsRealtime(2.4f);
            Require(spot==6 && career.Order==0,"purchased dynamo delivered");
            yield return Shot("57-lift");
            ClickPart(Crate);yield return new WaitForSecondsRealtime(.7f);yield return Shot("58-crate");
            PlaceItem(Unit); PlaceItem(Wire);
            Require(career.Has(0)&&trial.Sim.ChargeMax==160,"installed upgrade and connected supply");
            CheckKey(17);CheckKey(169);CheckKey(24);CheckKey(131);CheckKey(120);CheckKey(5);yield return Journey(1);
            Require(level==1 && trial.Free && spot==1,"alpine free play");
            SetLever(Heat,.12f);
            SetLever(Moisture,.94f);
            SetLever(Mist,.98f);
            SetLever(Blower,.7f);
            yield return Journey(2);
            SetLever(Release,1);
            yield return new WaitForSecondsRealtime(4.5f);
            for(int i=0;i<24 && trial.Sim.SurfaceSnow<.4f;i++)yield return null;
            Require(Forecast.Has(trial.Sim.ActiveMask,Forecast.Blizzard) && trial.Sim.SurfaceSnow>.37f,"snow accumulates in a blizzard");
            yield return Shot("50-free-snow");yield return Journey(3);yield return Shot("67-blizzard");
            CheckKey(17);CheckKey(169);CheckKey(22);yield return Shot("59-atlas");CheckKey(39);CheckKey(162);yield return Shot("85-index");CheckKey(152);
            Require(page==2&&recipe==22,"atlas jump to supercell");CheckKey(18);CheckKey(169);CheckKey(24);CheckKey(133);CheckKey(120);CheckKey(5);
            yield return Journey(3);yield return Shot("60-solis");
            CheckKey(17);CheckKey(169);CheckKey(24);CheckKey(55);yield return Shot("61-night");
            CheckKey(17);CheckKey(169);CheckKey(24);CheckKey(134);CheckKey(120);CheckKey(5);yield return Journey(3);yield return Shot("62-borov");
            CheckKey(87);CheckKey(78);yield return new WaitForSecondsRealtime(.55f);yield return Shot("74-promenade");
            CheckKey(17);CheckKey(169);CheckKey(24);CheckKey(64);yield return Shot("75-modes");
            CheckKey(95);CheckKey(96);CheckKey(97);
            Require(career.Infinite&&career.Protected&&career.Wild,"sandbox weather and resource choices");
            CheckKey(94);yield return Shot("76-response");
            Require(trial.Crisis&&trial.Lives==3&&trial.Wave==1,"crisis launch");
            var incident=trial;CheckKey(17);CheckKey(36);
            Require(!paused&&incident==trial&&trial.Crisis,"resume preserves a live crisis shift");
            CheckKey(17);CheckKey(63);Require(!paused&&trial.HintLevel==1,"first clue");
            CheckKey(89);CheckKey(89);Require(trial.HintLevel==3,"guidance available on request");
            CheckKey(17);CheckKey(21);CheckKey(65);yield return Shot("77-awards");
            CheckKey(18);CheckKey(21);yield return Shot("84-jobs");CheckKey(5);
            for(int n=0;n<10;n++)
            {
                CheckKey(17);CheckKey(122);CheckKey(130+n);yield return null;
                Require(page==CityChoice&&chapter==n&&cityPicture.texture&&cityPicture.texture==postcards[n],"city card and photo "+n);
                CheckKey(120);if(page==ConfirmSwitch)CheckKey(124);
                Require(page==CityInfo&&chapter==n&&!LocalRunning,"management opens the chosen dashboard "+n);
                CheckKey(5);
                Require(trial.Sandbox&&spot==2&&level==n&&trial.Sim.Level==n,"new tower view "+n);
                yield return Journey(3);
                yield return Shot((90+n)+"-region");
                int archive=n switch {0=>1,1=>2,2=>3,3=>4,6=>5,9=>6,_=>-1};
                if(archive>=0)yield return ArchivePhoto(archive);
                for(int point=1;point<=2;point++)
                {
                    town=point;Arrive(3);
                    Require(Vector3.Distance(Eye.transform.position,city.Viewpoint(point))<.01f,"city viewpoint "+n+" / "+point);
                    yield return null;
                }
            }
            Arrive(2);yield return null;
            Require(globeFocus==career.NextStory/4&&globeFocus!=level&&globeLabel==globeFocus,"globe points to campaign when visiting a different region");
            var different=planet.TransformPoint(globePins[globeFocus]*.30f);
            var firstPort=CheckRay(different);Act(hands[1],firstPort,false);Act(hands[1],firstPort,true);Act(hands[1],firstPort,false);
            Require(page==CityChoice&&chapter==0&&level==9,"preview a different city from the globe");
            CheckKey(120);Require(page==CityInfo&&chapter==0&&level==0&&trial.Sandbox&&!LocalRunning,"manage a different city from the globe");
            CheckKey(21);CheckKey(41);
            Require(page==Home&&paused&&trial.Job==1&&trial.Guided,"start next campaign mission from sandbox");
            yield return Shot("114-festival");CheckKey(170);CheckKey(180);Require(page==ConfirmSwitch,"request protects campaign");CheckKey(123);CheckKey(18);yield return null;
            Require(briefTitle.text==trial.Task.Name&&briefGoal.text.Contains(Forecast.Events[trial.Task.Effect]),"named objective on home");
            CheckKey(21);CheckKey(40);Require(page==ConfirmSwitch,"protect live mission when replaying an older one");
            CheckKey(123);CheckKey(5);
            Begin(true,9);
            Arrive(5);
            Eye.transform.SetPositionAndRotation(new Vector3(2.43f,1.56f,-4.05f),Quaternion.Euler(-6,180,0));
            yield return Shot("86-desk");yield return ArchivePhoto(0);
            career.Unlocked=24;career.Rescue=0;OpenPage(Home);CheckKey(169);CheckKey(24);CheckKey(137);
            Require(page==CityChoice&&chapter==7&&career.ChoiceDue,"a pending rescue still permits city management");
            CheckKey(120);Require(page==CityInfo&&level==7&&career.ChoiceDue&&trial.Sandbox,"management leaves the rescue undecided");
            CheckKey(122);CheckKey(137);CheckKey(126);
            Require(page==Decision,"story choice leads to the pending rescue decision");
            yield return Shot("87-choice");CheckKey(112);
            Require(career.Rescue==2&&trial.Job==28,"prioritise hospital and reroute story");
            CheckKey(21);Require(page==Region&&chapter==7&&NextInStory(28),"mission route follows hospital choice");
            career.Unlocked=40;OpenPage(Decision);CheckKey(111);yield return Shot("88-epilogue");
            Require(career.Ending==3&&page==Decision,"public network epilogue");
            career.Unlocked=1;career.Ending=career.Rescue=0;
            foreach(int n in new[]{8,6,7,1})
            {
                Begin(true,n);Arrive(3);
                trial.Sky.Hour=n==8?23:n==1?13:16;
                float[] settings=n==8?new[]{.12f,.25f,.15f,.2f,.6f}:n==6?new[]{.96f,.1f,.1f,.8f,0f}:n==7?new[]{.72f,.75f,.75f,.5f,.95f}:new[]{.2f,.45f,.3f,.2f,0f};
                trial.Coil=true;
                for(int q=0;q<5;q++)trial.Change(q==4?Charge:q+Heat,settings[q]);
                trial.Change(Release,1);trial.Drop(Release);
                for(int q=0;q<56;q++)trial.Tick(.1f,false,false);
                int extra=n==8?Phenomena.Aurora:n==6?Phenomena.Sandstorm:n==7?Phenomena.BallLightning:Phenomena.Halo;
                Require(Forecast.Has(trial.Sky.Phenomena,extra)&&Forecast.Has(career.Found,extra),"live event "+extra);
                Eye.transform.rotation=Quaternion.Euler(-22,0,0);
                yield return new WaitForSecondsRealtime(.6f);
                yield return Shot((100+n)+"-phenomenon");
            }
            yield return CheckCityLife();
            CheckKey(4);CheckKey(6);
            Require(trial.Guided && trial.Sim.Water==0 && !trial.Connected && spot==0,"restart returns to empty apparatus");
            CheckKey(4); CheckKey(11);
            Require(training==1 && spot==2 && !paused,"training can be replayed");
            CheckKey(12);
            yield return new WaitForSecondsRealtime(.52f);
            Require(training==0 && spot==0 && trial.Next==Hose,"skip starts first rain directly");
            var check=trial;
            trial=new RainTrial(false,0,new Career());trial.Attach(true);ClickControl(Collar);ClickControl(Gate);
            Require(trial.Lock==1&&trial.Valve==1,"short press assists sleeve and valve");
            var autoRay=CheckRay(trial.Point(Pump));
            Act(hands[1],autoRay,false);Act(hands[1],autoRay,true);
            for(int n=1;n<52;n++)
            {
                hands[1].GrabTime=Time.unscaledTime-n*.05f;
                Act(hands[1],autoRay,true);
            }
            Act(hands[1],autoRay,false);
            Require(trial.Strokes==3&&trial.Sim.Water==100,"holding pump cycles through three measured strokes");
            trial=new RainTrial();trial.Attach(true);career.Precise=true;ClickControl(Collar);
            Require(trial.Lock==0,"manual mode requires physical turn");
            career.Precise=false;trial=check;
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
                void Send(int index,XRController d,Vector3 aim,float trigger,float grip,Vector3? palm=null,float twist=0)
                {
                    Vector3 origin=Stand(0)+new Vector3(index==0?-.18f:.18f,-.2f,.15f);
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
                        InputState.Change(d,evt);
                    }
                    ReadController(hands[index],d,index==0,1f/72);
                }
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
                Send(1,r,gate,0,1,gate,-115);
                Send(1,r,gate,0,0,gate,-115);
                Require(trial.Valve>.99f && hands[1].TrackedGrip,"Touch Plus wrist turns gate");
                Vector3 pump=trial.Point(Pump);
                Send(0,l,pump,1,0);
                Send(1,r,pump,1,0);
                Require(hands[0].Held==Pump && hands[1].Held<0,"exclusive pump ownership");
                Send(0,l,pump-Vector3.up*.458f,1,0);
                Send(0,l,pump-Vector3.up*.458f,0,0);
                Send(1,r,pump,0,0);
                Require(trial.Strokes==1 && hands[0].TrackedTrigger && hands[1].TrackedTrigger,"XR ray stroke with both triggers tracked");
                Require(hands[0].Glove!=null && hands[1].Glove!=null,"gloves and wrist instruments");
                OpenPage(Home);
                Vector3 messageAim=hud.TransformPoint(keys.Find(k=>k.id==21&&Visible(k)).area.center);
                Send(1,r,messageAim,0,0);Send(1,r,messageAim,1,0);Send(1,r,messageAim,0,0);
                Require(page==Region,"XR pointer opens missions");
                OpenPage(Home);
                var contact=messageAim-hands[1].Glove.Point+hands[1].Palm;
                Send(1,r,messageAim,0,0,contact);
                Require(page==Region,"tracked fingertip opens missions");
                OpenPage(-1);
                var vr=trial;
                trial=new RainTrial(true);spot=2;
                Eye.transform.SetPositionAndRotation(Stand(2),Quaternion.identity);FitGuide();GlobeTick(0);
                for(int side=0;side<2;side++)
                {
                    XRController input=side==0?(XRController)l:r;
                    Vector3 cradle=trial.Point(Pad);
                    Send(side,input,cradle,0,0,cradle);
                    Send(side,input,cradle,0,1,cradle);
                    Require(paused&&padHand==hands[side]&&page==Home&&holdPad,"tracked tablet pickup "+side);
                    Vector3 raised=Stand(2)+new Vector3(side==0?-.18f:.18f,-.21f,.45f);
                    Send(side,input,cradle,0,1,raised);
                    Require((hud.position-raised).magnitude<.3f,"tablet follows hand "+side);
                    Vector3 click=hud.TransformPoint(keys.Find(k=>k.id==170&&Visible(k)).area.center);
                    XRController pointer=side==0?(XRController)r:l;
                    Send(1-side,pointer,click,0,0);Send(1-side,pointer,click,1,0);Send(1-side,pointer,click,0,0);
                    Require(paused&&page==CityInfo&&padHand==hands[side],"other hand opens held city status "+side);
                    void PointAt(int id)
                    {
                        Vector3 target=hud.TransformPoint(keys.Find(k=>k.id==id&&Visible(k)).area.center);
                        Send(1-side,pointer,target,0,0);Send(1-side,pointer,target,1,0);Send(1-side,pointer,target,0,0);
                    }
                    PointAt(122);PointAt(130+level);
                    Require(page==CityChoice&&chapter==level&&padHand==hands[side],"held tablet opens the city card "+side);
                    PointAt(120);
                    Require(page==CityInfo&&padHand==hands[side]&&holdPad,"manage a city while still holding the tablet "+side);
                    Send(side,input,cradle,0,0,cradle);
                    Require(!paused&&padHand==null,"return to charging stand "+side);
                }
                var frontPin=planet.TransformPoint(globePins[level]*.303f);
                Send(0,l,frontPin,0,0,frontPin);Send(0,l,frontPin,0,1,frontPin);Send(0,l,frontPin,0,0,frontPin);
                Require(page==CityChoice&&paused,"near-hand globe selection");
                Vector3 manageAim=hud.TransformPoint(keys.Find(k=>k.id==120&&Visible(k)).area.center);
                Send(1,r,manageAim,0,0);Send(1,r,manageAim,1,0);Send(1,r,manageAim,0,0);
                Require(page==CityInfo&&trial.Sandbox&&chapter==level,"XR globe to city management");
                OpenPage(-1);
                trial=new RainTrial(true);spot=5;
                Eye.transform.SetPositionAndRotation(Stand(5),Quaternion.Euler(0,180,0));FitGuide();
                var helm=trial.Point(Wheel);
                Send(1,r,helm,0,1,helm);
                Send(1,r,helm,0,1,helm+Vector3.right*.45f);
                Send(1,r,helm,0,0,helm+Vector3.right*.45f);
                Require(trial.Sky.Target==0,"rear helm works with tracked palm");
                for(int site=0;site<6;site++)
                {
                    Vector3 target=instruments.SitePoint(site);
                    Require(instruments.HitSector(new Ray(Vector3.zero,Vector3.down),target,true,out _)==site,"direct palm sector "+site);
                }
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
