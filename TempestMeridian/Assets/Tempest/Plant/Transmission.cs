using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;
namespace Tempest
{
    public sealed partial class Station
    {
        Camera relay;
        Text regionTag,request,objective,timer,payment;
        RawImage viewfinder,archivePic;
        Image progressStrip;
        readonly RenderTexture[] regions=new RenderTexture[10];
        float cameraDue,boardDue;
        int capturedRegion=-1,capturedSite=-1;
        static readonly int[] CameraRegion={0,0,1,2,3,6,9};
        readonly Texture2D[] logPhotos=new Texture2D[7];
        Texture LogPhoto(int index)
        {
            if(!logPhotos[index])logPhotos[index]=Resources.Load<Texture2D>("Logbook/Chapter"+index);
            if(logPhotos[index])return logPhotos[index];
            var photo=regions[CameraRegion[index]];
            return photo?photo:regions[level];
        }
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
            if(relay.enabled)relay.enabled=false;
            if(regions[level]==null)
            {
                var rt=new RenderTexture(384,216,16,RenderTextureFormat.ARGB32){name="Network feed "+level};
                rt.Create();regions[level]=rt;
            }
            int need=trial.Sandbox&&!experiment?NeedFor(level):-1;
            int focus=!trial.Sandbox?trial.GoalSite:LocalRunning?trial.LocalTarget:trial.Sim.Applied||need<0?trial.Sky.Target:Civic.Target(need);
            if(capturedRegion!=level||capturedSite!=focus||now>=cameraDue&&spot==2&&!paused)
            {
                cameraDue=now+(xr?3.5f:1.55f);
                capturedRegion=level;capturedSite=focus;
                viewfinder.texture=relay.targetTexture=regions[level];
                Vector2 site=Front.Sites[focus];
                Vector3 point=new Vector3(site.x,.62f,site.y);
                relay.transform.SetPositionAndRotation(new Vector3(site.x+.85f,3.55f,Mathf.Max(1.55f,site.y-4.8f)),Quaternion.identity);
                relay.transform.LookAt(point);relay.enabled=true;
            }
            if(now<boardDue)return;
            boardDue=now+.16f;
            var t=trial;
            regionTag.text=Forecast.Cities[level].ToUpperInvariant()+"    /    "+(t.Crisis?"SOS":t.Sandbox?"VOLNÁ HRA":"MISE "+(t.Job+1).ToString("00"));
            timer.text=Clock(t.Sandbox?t.Sky.Hour*60:t.Remaining);
            request.text=t.Over?(t.Won?"Splněno":t.Crisis?"Konec směny":t.Damage>=75?"Pole zaplavené":"Čas vypršel"):t.Sandbox?Forecast.Dominant(t.Sim.ActiveMask):
                t.Crisis?t.Brief:t.Task.Name;
            objective.text=t.Sandbox?"Voda   "+(int)t.Sim.Water+" l\n"+(int)t.Sim.Energy+" kWh":
                t.Over?t.FinalScore+" bodů":t.Site(t.GoalSite)+"\n"+(t.Crisis?RainTrial.Targets[t.Incident]:
                t.First?(t.Harvest>=92?"Stáhni STOP":"Závlaha"):(Forecast.Events[t.Task.Effect]+"   "+t.Task.Seconds+" s"+(t.Task.Visit?" v ulicích":"")));
            float progress=t.Sandbox?t.Sim.Water/t.Sim.Capacity:t.Progress;
            progressStrip.rectTransform.sizeDelta=new Vector2(Mathf.Max(1,528*progress),29);
            payment.text=t.Sandbox?"Příjem  +"+career.Payday+" kr.":Mathf.RoundToInt(progress*100)+" %      "+(t.Over?"+"+t.Earned:t.Crisis?"+"+(35+4*t.Wave):"až 306")+" kr.";
            if(t.Sandbox)ShowLocalReport();
        }
        void SwitchRegion(int index)
        {
            training=0;Begin(true,index);Arrive(2);OpenShutters();
            sounds.Play("travel");
        }
        void CloseMonitor()
        {
            if(relay){relay.enabled=false;relay.targetTexture=null;}
            foreach(var r in regions)if(r){r.Release();Destroy(r);}
            if(mapTexture)Destroy(mapTexture);
        }
    }
}
