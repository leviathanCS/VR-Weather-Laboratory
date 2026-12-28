using UnityEngine;
using static Tempest.RainTrial;
using UnityEngine.UI;

namespace Tempest
{
    // Each glove has a wrist, a palm, an opposing thumb and three links per finger.
    public sealed partial class Gloves : System.IDisposable
    {
        const int Cloth=0x304757, Rubber=0x111D26, Pad=0x486677, Edge=0xA6BCBF;
        static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
        readonly Forge hand;
        readonly Transform[] knuckle=new Transform[5], tip=new Transform[5],distal=new Transform[5];
        int shape=-2;
        readonly int side;
        readonly Text clock,objective;
        int previous=-1,previousMode=-1;
        float poseGrip=-1,poseIndex=-1;
        bool watchLit;
        readonly Transform watchMount,cuff;
        public bool Reading=>watchLit && watchMount && watchMount.gameObject.activeSelf;
        public void Wear(bool active)
        {
            if(watchMount.gameObject.activeSelf==active)return;
            watchMount.gameObject.SetActive(active);
            if(!active)watchLit=false;
        }
        string lastTask;

        public Gloves(Transform parent,bool left)
        {
            side=left?1:-1;
            int stripe=left?0x61DCDD:0xFFAA37;
            hand=new Forge(parent,false);
            hand.Ball(-Z*.005f,new Vector3(.097f,.053f,.118f),Cloth);
            hand.Ball(-Y*.011f+Z*.009f,new Vector3(.086f,.038f,.086f),Rubber);
            hand.Ball(Y*.012f-Z*.002f,new Vector3(.085f,.035f,.09f),Rubber);
            hand.Ball(Y*.02f-Z*.006f,new Vector3(.076f,.023f,.069f),Pad);
            for(int i=0;i<3;i++)
                hand.Box(Y*.031f-Z*(.002f+.005f*i),new Vector3(.041f-.006f*i,.002f,.0026f),i==0?stripe:Cloth);
            hand.Rod(-Z*.123f,-Z*.04f,.039f,Cloth,false,16);
            hand.Rod(-Z*.115f,-Z*.05f,.042f,Rubber,false,16);
            hand.Rod(-Z*.108f,-Z*.104f,.043f,stripe,false,16);
            hand.Rod(-Z*.059f,-Z*.055f,.043f,Pad,false,16);
            // Reinforced metacarpals and contrasting seams stay legible from
            // above, with the colour of the corresponding controller.
            for(int i=0;i<4;i++)
            {
                float x=(.031f-.0205f*i)*side;
                float z=i==3?.026f:.035f;
                hand.Ball(new Vector3(x,.019f,z*.62f),new Vector3(.018f,.016f,.033f),i==0?stripe:Pad);
                hand.Rod(new Vector3(x,.025f,z*.32f),new Vector3(x,.022f,z),.0014f,Edge,false,5);
            }
            for(int i=-1;i<=1;i+=2)
            {
                var a=new Vector3(i*.034f,.015f,-.044f);
                hand.Rod(a,a+new Vector3(.012f*i,0,.056f),.0024f,Pad,false,6);
                hand.Rod(a,a+new Vector3(-.013f*i,.014f,.022f),.0021f,stripe,false,6);
            }
            // Short work-jacket cuff with a soft end. Its bend is cosmetic.
            var jacket=hand.Part("Flexible cuff",-Z*.099f);
            cuff=jacket.Root;
            jacket.Ball(-Z*.026f,new Vector3(.086f,.083f,.093f),Rubber);
            jacket.Rod(-Z*.024f,-Z*.059f,.045f,Cloth,false,14);
            jacket.Rod(-Z*.033f,-Z*.039f,.046f,stripe,false,14);
            jacket.Rod(-Z*.052f,-Z*.067f,.049f,Rubber,false,14);
            jacket.Rod(-Z*.065f,-Z*.165f,.056f,0x214B59,false,16);
            jacket.Rod(-Z*.072f,-Z*.085f,.057f,0x628083,false,16);
            jacket.Rod(-Z*.09f,-Z*.095f,.057f,stripe,false,16);
            jacket.Ball(-Z*.153f,new Vector3(.115f,.115f,.107f),0x214B59);
            for(int i=0;i<8;i++)
            {
                var edge=Quaternion.AngleAxis(i*45,Z)*Y*.055f;
                jacket.Rod(edge-Z*.097f,edge-Z*.153f,.002f,0x426676,false,5);
            }
            {
                var watch=hand.Part("Wrist display",Y*.043f-Z*.082f);
                watchMount=watch.Root;
                watch.Root.localRotation=Quaternion.Euler(75,0,0);
                watch.Box(Vector3.zero,new Vector3(.082f,.064f,.015f),Rubber);
                watch.Box(-Z*.007f,new Vector3(.078f,.058f,.005f),Pad);
                watch.Box(-Z*.010f,new Vector3(.072f,.051f,.002f),0x071923,true);
                watch.Box(-Z*.0115f-Y*.004f,new Vector3(.065f,.0009f,.0003f),0x1D7B84,true);
                watch.Rod(X*.041f,X*.045f,.006f,stripe,false,12);
                clock=watch.Label("00:00",Y*.010f-Z*.012f,.020f,0xACFFEC);
                objective=watch.Label("ÚKOL",-Y*.014f-Z*.012f,.0104f,0xFFD579);
            }
            Wear(left);
            for(int i=0;i<4;i++)
            {
                float x=(.031f-.0205f*i)*side;
                float z=i==3?.028f:i==1?.043f:.039f;
                float length=i==3?.059f:i==1?.084f:i==2?.077f:.073f;
                Link(i,new Vector3(x,0,z),length,i==3?.0091f:.0101f,i==0?stripe:Pad);
            }
            hand.Ball(X*(.029f*side)-Y*.011f-Z*.016f,new Vector3(.042f,.041f,.069f),Cloth);
            Link(4,X*(.037f*side)-Y*.011f-Z*.02f,.069f,.013f,stripe);
            hand.Finish();
            Pose(0,0,null,null);
        }

        void Link(int i,Vector3 start,float length,float r,int accent)
        {
            var a=hand.Part("Knuckle",start);
            float joint=.545f*length,end=length-joint-r*.52f;
            knuckle[i]=a.Root;
            a.Ball(Vector3.zero,new Vector3(r*2,r*2.35f,r*2.7f),Cloth);
            a.Rod(Vector3.zero,Z*joint,r,Cloth,false,10);
            a.Ball(Y*(r*.69f)+Z*(joint*.26f),new Vector3(r*1.76f,r*.98f,joint*.95f),accent);
            a.Rod(Z*(joint*.68f),Z*(joint*.80f),r*1.035f,Rubber,false,10);
            var b=a.Part("Finger",Z*joint);
            tip[i]=b.Root;
            b.Ball(Vector3.zero,Vector3.one*(2*r),Cloth);
            float middle=i==4?end:end*.57f;
            b.Rod(Vector3.zero,Z*middle,r*.96f,Cloth,false,8);
            b.Ball(Z*middle,new Vector3(1.91f*r,1.91f*r,2.1f*r),Rubber);
            if(i==4)return;
            var c=b.Part("Fingertip",Z*middle);distal[i]=c.Root;
            c.Rod(Vector3.zero,Z*(end-middle),r*.93f,Rubber,false,8);
            c.Ball(Z*(end-middle),new Vector3(1.84f*r,1.87f*r,2.06f*r),Rubber);
            c.Ball(Y*(r*.67f)+Z*((end-middle)*.51f),new Vector3(r*1.47f,r*.72f,end*.62f),Pad);
        }

        public void Pose(float grip,float trigger,RainTrial t,string task,int held=-1)
        {
            grip=Mathf.Clamp01(grip);
            trigger=Mathf.Clamp01(trigger);
            // A relaxed hand points with the index. The longer middle finger
            // rests slightly bent so it cannot block a deliberate fingertip tap.
            if(held<0)grip=Mathf.Lerp(.36f,1,grip);
            // Close the index finger too when carrying a handle with the side grip.
            // Keep the free finger exact when touching the tablet.
            if(held>=0)
            {
                (grip,trigger)=held switch
                {
                    Release=>(.39f,.32f),StopBar or Pump or Heat=>(.52f,.46f),
                    Gate or Moisture=>(.79f,.69f),Door or Mist or Cut=>(.72f,.66f),
                    Ignition or Collar=>(.56f,.41f),Cartridge or Spare=>(.82f,.75f),
                    Cell or Cool or Unit=>(.43f,.34f),Hose or Lead or Wire or Jumper=>(.65f,.54f),
                    _=>(.61f,.52f)
                };
            }
            if(shape!=held||Mathf.Abs(grip-poseGrip)>.006f || Mathf.Abs(trigger-poseIndex)>.006f)
            {
                poseGrip=grip;poseIndex=trigger;shape=held;
                Bend(grip,trigger);
            }
            Readout(t,task);
        }
        void Bend(float grip,float trigger)
        {
            for(int i=0;i<4;i++)
            {
                float curl=i==0?trigger:grip;
                float bend=Mathf.Lerp(8+i*3.4f,62+i*3.6f,curl);
                if(shape==Release)bend*=.62f;
                knuckle[i].localRotation=Quaternion.Euler(bend,(1.5f-i)*3.2f*side*(1-curl),0);
                tip[i].localRotation=Quaternion.Euler(Mathf.Lerp(11+i*2,83,curl),0,0);
                distal[i].localRotation=Quaternion.Euler(Mathf.Lerp(3,53,curl),0,0);
            }
            float oppose=shape==Ignition||shape==Cartridge||shape==Spare?1f:shape>=0?.48f:0;
            knuckle[4].localRotation=Quaternion.Euler(19+18*grip-9*oppose,(38-55*grip-16*oppose)*side,-side*29);
            tip[4].localRotation=Quaternion.Euler(8-18*grip,-side*(14+38*grip+14*oppose),0);
        }
        void Readout(RainTrial t,string task)
        {
            if(!clock || t==null || !watchMount.gameObject.activeSelf)return;
            // Only a mission with a deadline uses a clock. Otherwise the large
            // line shows progress (or water in the idle station) at a glance.
            int mode=t.RepairLesson?5:t.RadarLesson?4:t.Over?3:t.Free?2:t.Timed?1:0;
            int value=mode==5?(t.Down?t.RepairStep:5):mode==4?t.GoalSite+1:mode==3?t.Stars:mode==2?Mathf.CeilToInt(t.Sim.Water):
                mode==1?Mathf.Max(0,Mathf.CeilToInt(t.Remaining)):
                Mathf.FloorToInt(t.First?t.Harvest:t.Progress*100);
            if(previous!=value || previousMode!=mode)
            {
                clock.text=mode==5?value+" / 5":mode==4?"Cíl "+value:mode==3?value+" / 3":mode==2?value+" l":
                    mode==1?(value/60).ToString("00")+":"+(value%60).ToString("00"):value+" %";
                clock.color=mode==1&&value<=30?new Color32(255,132,88,255):new Color32(172,255,236,255);
                previous=value;previousMode=mode;
            }
            task=task??"";
            if(task==lastTask)return;
            lastTask=task;
            objective.text=task.Length>16?task.Substring(0,15)+"…":task;
            objective.fontSize=Mathf.Clamp(690/Mathf.Max(1,objective.text.Length),43,73);
        }

        public Vector3 Point=>distal[0].TransformPoint(Vector3.forward*(EndLength(0)+.0106f));
        public void LightWatch(Transform eye)
        {
            // Estimate only the nearby sleeve direction. Keep it well below
            // the face and retract it for close work in front of the visor.
            Vector3 offset=cuff.position-eye.position;
            Vector3 lateral=Vector3.Cross(Y,offset).normalized;
            Vector3 elbow=eye.position-lateral*(.277f*side)-Y*.449f;
            Vector3 aim=hand.Root.InverseTransformDirection((elbow-cuff.position).normalized);
            Vector3 direction=Vector3.RotateTowards(-Z,aim,1.02f,0);
            cuff.localRotation=Quaternion.FromToRotation(-Z,direction);
            cuff.localScale=new Vector3(1,1,Mathf.Lerp(.16f,1,Mathf.InverseLerp(.21f,.54f,offset.magnitude)));
            if(!clock||!watchMount.gameObject.activeSelf)return;
            Vector3 line=clock.transform.position-eye.position;
            Vector3 dir=line.normalized;
            bool glance=line.sqrMagnitude<(watchLit?1f:.92f)
                && Vector3.Dot(dir,eye.forward)>(watchLit?.80f:.86f)
                && Vector3.Dot(dir,clock.transform.forward)>(watchLit?.20f:.32f);
            watchLit=glance;
            if(clock.enabled!=glance)clock.enabled=objective.enabled=glance;
        }
        public void Dispose()=>hand.Dispose();
    }
}
