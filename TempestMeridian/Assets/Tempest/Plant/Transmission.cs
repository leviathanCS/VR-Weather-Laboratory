using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;
namespace Tempest
{
    public sealed partial class Station
    {
        Camera relay;
        Text regionTag,request,objective,timer,payment;
        RawImage viewfinder;
        Image progressStrip;
        RenderTexture districtImage;
        float cameraDue,boardDue;
        int capturedRegion=-1,capturedSite=-1,feedFrame=-1,feedStep=-1;
        float refreshAfter;
        void BuildMonitor()
        {
            var f=guideParts.Part("Regional dispatch",new Vector3(-1.045f,1.93f,-1.175f));
            f.Root.localRotation=Quaternion.Euler(-6,-25,0);
            f.Root.localScale=Vector3.one*.91f;
            f.Box(new Vector3(0,0,.057f),new Vector3(1.16f,.666f,.096f),0x212F3D);
            f.Box(new Vector3(0,0,.014f),new Vector3(1.125f,.631f,.024f),0x586E7C);
            f.Box(Vector3.zero,new Vector3(1.106f,.612f,.009f),0x06161F,true);
            for(int i=-1;i<2;i+=2)
            {
                f.Rod(new Vector3(i*.42f,.26f,.094f),new Vector3(i*.42f,.83f,.094f),.021f,0x405764);
                f.Box(new Vector3(i*.48f,.312f,.008f),new Vector3(.114f,.009f,.018f),0x6CE1DA,true);
            }
            var b=new GameObject("Mission board",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();
            b.renderMode=RenderMode.WorldSpace;
            var t=(RectTransform)b.transform;t.SetParent(f.Root,false);t.localScale=Vector3.one*.001f;
            t.sizeDelta=new Vector2(1100,610);t.localPosition=Vector3.back*.006f;
            regionTag=Write(t,-104,239,818,77,51,"",Aqua,true);
            timer=Write(t,384,239,249,85,69,"",Gold);
            Fill(t,0,188,1029,4,"375660");
            request=Write(t,0,113,1024,113,73,"",White,true);
            viewfinder=Block(t,-289,-112,442,254).gameObject.AddComponent<RawImage>();
            viewfinder.raycastTarget=false;
            objective=Write(t,236,-48,535,140,51,"",White,true);
            Fill(t,231,-145,528,29,"284356");
            progressStrip=Fill(t,-33,-145,528,29,Mint);
            progressStrip.rectTransform.pivot=new Vector2(0,.5f);
            payment=Write(t,232,-227,538,78,43,"",Gold,true);
            relay=Art.Node(transform,"District feed",Vector3.zero).gameObject.AddComponent<Camera>();
            relay.enabled=false;
            relay.cullingMask=1<<DistrictLayer;
            relay.stereoTargetEye=StereoTargetEyeMask.None;
            relay.nearClipPlane=.08f;relay.farClipPlane=114;relay.fieldOfView=51;
            relay.allowHDR=false;relay.allowMSAA=false;relay.depth=-8;
            relay.clearFlags=CameraClearFlags.Skybox;
            var extra=relay.GetUniversalAdditionalCameraData();
            extra.allowXRRendering=false;extra.renderShadows=false;extra.renderPostProcessing=false;
            extra.requiresDepthTexture=extra.requiresColorTexture=false;
        }
        void Monitor()
        {
            float now=Time.unscaledTime;
            PrepareDistrictFeed();
            // Launching a mission calls Draw twice before the next render.
            // Keep the new camera scheduled until it has had a frame to draw.
            if(relay.enabled&&feedFrame!=Time.frameCount)relay.enabled=false;
            // The one live screen only needs one target across all ten cities.
            if(!districtImage)districtImage=new RenderTexture(384,216,16,RenderTextureFormat.ARGB32){name="District monitor"};
            if(!districtImage.IsCreated())
            {
                districtImage.Create();
                capturedRegion=-1;
            }
            int focus=trial.Free?trial.Sky.Target:trial.GoalSite;
            // Sample at milestones so a short shower is visible on the
            // monitor. The headset never renders a second view continuously.
            int step=trial.Free?0:Mathf.FloorToInt(4*Mathf.Clamp01(trial.Progress));
            bool changed=step!=feedStep&&now>=refreshAfter;
            if(capturedRegion!=level||capturedSite!=focus||spot==2&&!paused&&(now>=cameraDue||changed))
            {
                cameraDue=now+(xr?3.5f:1.55f);
                refreshAfter=now+(xr?1f:.72f);
                feedFrame=Time.frameCount;feedStep=step;
                capturedRegion=level;capturedSite=focus;
                viewfinder.texture=relay.targetTexture=districtImage;
                Vector2 site=Front.Sites[focus];
                Vector3 point=new Vector3(site.x,.62f,site.y);
                relay.transform.SetPositionAndRotation(new Vector3(site.x+.85f,3.55f,Mathf.Max(1.55f,site.y-4.8f)),Quaternion.identity);
                relay.transform.LookAt(point);relay.enabled=true;
            }
            if(now<boardDue)return;
            boardDue=now+.16f;
            var t=trial;
            int done=CompletedIn(level);
            regionTag.text=Forecast.Cities[level].ToUpperInvariant()+"    /    "+done+" z 5";
            timer.text=t.Guided && t.Timed?Clock(Mathf.Ceil(t.Remaining)):"";
            request.text=t.Over?(t.Won?"Mise splněna":t.Job==0&&t.Damage>=75?"Pole zaplavené":"Čas vypršel"):
                t.Playground?"Volná hra":t.Free?(career.Started?"Stanice připravena":"Spuštění stanice"):t.Task.Name;
            objective.text=t.Over?(t.Won?t.FinalScore+" bodů   •   "+t.Stars+" / 3 hvězd":"Zkus to znovu"):
                t.Playground?t.Site(t.Sky.Target)+"   /   Bez časového limitu":t.Free?(career.Started?TabletKey+"   /   Vybrat misi":NextInstruction()):
                t.Site(t.GoalSite)+"\n"+t.Objective;
            // At the discharge console the installed monitor is the one
            // instruction surface. Do not duplicate its text above the view.
            if(xr&&!paused&&spot==2&&action.enabled&&!t.Over)
                objective.text=action.text;
            float progress=t.Playground?0:t.Free?done*.2f:t.Won?1:t.Progress;
            progressStrip.rectTransform.sizeDelta=new Vector2(Mathf.Max(1,528*progress),29);
            payment.text=t.Over?(t.Won?"+"+t.Earned+" kr.    "+CompletionNote():TabletKey+"   /   Mapa misí"):
                t.Free?career.Credits+" kr.":t.First?"Odměna   "+RewardFor(t.Job)+" kr.":
                Mathf.FloorToInt(progress*100)+" %      "+RewardFor(t.Job)+" kr.";
        }
        void CloseMonitor()
        {
            if(relay){relay.enabled=false;relay.targetTexture=null;}
            if(districtImage){districtImage.Release();Destroy(districtImage);}
        }
    }
}
