using UnityEngine;
using UnityEngine.UI;
using static Tempest.RainTrial;

namespace Tempest
{
    public sealed partial class Station
    {
        const string TrainingDone="meridian.induction.6";
        // Look, aim and travel are followed by real work on the water apparatus.
        int training;
        bool Calibrating=>training==1 || training==2;
        Transform beacon,lightRing,buttonCap;
        RectTransform crosshair,mouseSketch;
        Image leftButton,rightButton;
        Text skip;
        readonly Vector3 signalPoint=new Vector3(1.16f,1.79f,-1.44f);
        void BuildTrainer()
        {
            BuildControllerLessons();
            skip=KeyAt(normal,12,-645,437,247,60,"Přeskočit úvod",23);
            var b=guideParts.Part("Remote signal",signalPoint);
            beacon=b.Root;
            b.Root.localRotation=Quaternion.LookRotation((signalPoint-Stand(2)).normalized);
            Vector3 U=Vector3.up,F=Vector3.forward,R=Vector3.right;
            b.Rod(F*.14f,F*.14f-U*1.325f,.055f,0x293F50);
            for(int j=0;j<3;j++)b.Rod(F*.14f-U*(.45f+j*.26f),F*.14f-U*(.49f+j*.26f),.063f,0x819CA7);
            b.Rod(F*.14f-U*1.18f,F*.14f-U*1.325f,.17f,0x323B44);
            b.Box(F*.12f,new Vector3(.43f,.51f,.14f),0x293C51);
            for(int i=-1;i<2;i+=2)
            {
                b.Box(F*.041f+U*(.226f*i),new Vector3(.417f,.03f,.027f),0xF9B934);
                for(int j=-1;j<2;j+=2)
                {
                    var bolt=U*(.184f*i)+R*(.179f*j);
                    b.Rod(bolt+F*.034f,bolt+F*.06f,.018f,0xB0BEC5,false,6);
                }
            }
            b.Rod(F*.084f,F*.008f,.196f,0x101E2B);
            b.Ring(Vector3.zero,F,.164f,.018f,0xD6E4EF);
            var m=b.Part("Push lens",Vector3.zero,SurfaceId.Lesson);buttonCap=m.Root;
            m.Rod(F*.018f,-F*.036f,.142f,0xEF7822);
            m.Rod(-F*.035f,-F*.04f,.128f,0xFFBD34,true);
            m.Ring(-F*.042f,F,.1f,.005f,0xFFE595,true);
            m.Label("OK",-F*.049f,.103f,0x1C2839);
            var ripple=b.Part("Pilot light",-F*.048f,SurfaceId.None);lightRing=ripple.Root;
            ripple.Ring(Vector3.zero,F,.264f,.007f,0xFFDD63,true);
            for(int i=0;i<4;i++)
            {
                Quaternion q=Quaternion.Euler(0,0,i*90);
                for(int j=-1;j<=1;j+=2)
                    ripple.Rod(q*(U*.222f),q*(U*.265f+R*j*.040f),.009f,0xFFF0A4,true,8);
            }
            crosshair=Block(normal,0,0,70,70);
            for(int i=-1;i<=1;i+=2)
            {
                Fill(crosshair,21*i,0,20,7,Ink);
                Fill(crosshair,0,21*i,7,20,Ink);
                Fill(crosshair,21*i,0,17,3,White);
                Fill(crosshair,0,21*i,3,17,White);
            }
            Fill(crosshair,0,0,5,5,Gold);
            mouseSketch=Block(normal,-250,-360,74,67);
            Fill(mouseSketch,0,0,43,61,Ink);
            Fill(mouseSketch,0,0,38,56,White);
            Fill(mouseSketch,0,0,34,52,Steel);
            leftButton=Fill(mouseSketch,-8.5f,14,15,22,Gold);
            rightButton=Fill(mouseSketch,8.5f,14,15,22,Gold);
        }
        void Intro()
        {
            if(trial!=null && trial.Guided)return;
            training=xr?4:1;
            Begin(true,0);
            refresh=0;
        }
        void FinishIntro(bool skipped)
        {
            int from=training;training=0;refresh=0;
            if(!verification){PlayerPrefs.SetInt(TrainingDone,1);PlayerPrefs.Save();}
            if(skipped)
            {
                if(from<=3)Travel(0);
            }
            else
            {
                sounds.Play("success");
                // Do not cover the next instruction with an unrelated success banner.
                messageUntil=0;
            }
        }
        void Coach(float now)
        {
            if(!paused && aligned && transition<=0)
            {
                if(training==1 && Vector3.Angle(Eye.transform.forward,signalPoint-Eye.transform.position)<(xr?11:6.5f))
                {
                    training=2;messageUntil=0;sounds.Play("press");refresh=0;
                }
                if(training==3 && spot==0){ training=4;sounds.Play("success");refresh=0; }
                if(training==4 && trial.Strokes==3 && !Held(Pump))FinishIntro(false);
            }
            beacon.gameObject.SetActive(training>0 && training<=3);
            skip.enabled=!xr&&(training!=0||trial.Practising);
            if(skip.enabled)skip.text=trial.RepairLesson?"Přeskočit opravu":trial.RadarLesson?"Přeskočit radar":"Přeskočit úvod";
            crosshair.gameObject.SetActive(training==1 && !xr);
            mouseSketch.gameObject.SetActive(!xr && (Calibrating || training==4));
            if(training==0)return;
            lightRing.gameObject.SetActive(Calibrating);
            lightRing.localScale=Vector3.one*(1.015f+.09f*Mathf.Sin(3.9f*now));
            buttonCap.localPosition=Vector3.forward*.032f*(training==3?1:StrokeFor(1000));
            if(xr)return;
            leftButton.color=training==2 || training==4?new Color32(255,185,69,255):new Color32(120,147,162,255);
            rightButton.color=training==1?new Color32(255,185,69,255):new Color32(120,147,162,255);
            float slide=Mathf.Sin(now*4);
            mouseSketch.anchoredPosition=new Vector2(-38+(training==1 || trial.Next==Gate?slide*10:0),-343+(training==4 && trial.Next==Pump?slide*11:0));
        }
        bool TouchBeacon(Hand h,Ray ray,bool press)
        {
            if(!Calibrating || paused)return false;
            if(!press)return true;
            Vector3 v=signalPoint-ray.origin;
            bool onTarget=Vector3.Dot(ray.direction,v)>0 && Vector3.Cross(v,ray.direction).magnitude<.267f;
            if(training==2 && (onTarget || xr && Vector3.Distance(h.Palm,signalPoint)<.23f))
            {
                h.Pulse(.6f);sounds.Play("plug");training=3;
                refresh=0;messageUntil=0;
                FitGuide();
            }
            else if(training==1)Notify(xr?"Podívej se na světlo":"Podrž pravé tlačítko a pohni myší");
            else Notify("Zamiř na žluté OK");
            return true;
        }
        int TrainingIndex(int step,int held)
        {
            if(held==Hose||held==Collar||held==Gate||held==Pump)step=held;
            return training<=3?training:step==Hose?4:step==Collar?5:step==Gate?6:7;
        }
        void TrainingText(int step,int held)
        {
            int index=TrainingIndex(step,held);
            if(held==Hose||held==Collar||held==Gate||held==Pump)step=held;
            if(xr)index-=3;
            phase.text=xr?"VODÁRNA    /    "+index+" ze 4":"ÚVOD   /   "+index+" ze 7";
            if(held<0&&Time.unscaledTime<messageUntil){action.text=message;return;}
            if(training==4&&spot!=0&&held<0)
            {
                action.text=(xr?(career.LeftHand?"X":"A"):"1")+"   /   Zpět do vodárny";
                return;
            }
            if(held>=0&&trial.ReadyToRelease(held))
            {
                action.color=Hue(Mint);action.text=held==Pump?"Pusť rukojeť   "+trial.Strokes+" / 3":"Pusť úchop";
                return;
            }
            if(training==1)
            {
                Vector3 v=Eye.transform.InverseTransformPoint(signalPoint);
                action.color=Hue(White);
                string direction=Mathf.Abs(v.x)>Mathf.Abs(v.y)?v.x>=0?"doprava":"doleva":v.y>0?"nahoru":"dolů";
                action.text=xr?"Podívej se "+direction+" na žluté OK":"Drž pravé a táhni "+direction+" k žlutému OK";
            }
            else if(training==2)
            {
                action.color=Hue(Mint);action.text=DirectOnly?"Zatlač prstem na OK":xr?"Zmáčkni OK prstem nebo spouští":"Klikni levým tlačítkem na OK";
            }
            else if(training==3)
            {
                string shortcut=career.LeftHand?"X":"A";
                action.text=xr?career.Smooth?"Jdi vlevo do vodárny nebo stiskni "+shortcut:
                    shortcut+"   /   Přesuň se do vodárny":"Stiskni 1 pro přesun do vodárny";
            }
            else if(step==Hose)action.text=held==Hose?TransferHint(Hose):
                xr?"Uchop hadici bočním tlačítkem":"Levým přetáhni hadici do kruhu";
            else if(xr&&step==Collar)action.text="Otoč objímkou doprava";
            else if(xr&&step==Gate)action.text="Otoč ventilem doprava";
            else if(xr&&step==Pump)action.text="Stlač pumpu   "+trial.Strokes+" / 3";
            else action.text=DispatchText(step);
        }
    }
}
