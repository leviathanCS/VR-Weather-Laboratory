using UnityEngine;
using static Tempest.RainTrial;

namespace Tempest
{
    public sealed partial class Station
    {
        sealed partial class Hand
        {
            public readonly HandCollision Skin=new HandCollision();
            public Quaternion RawRotation;
            public Vector3 RawIndex,Assist;
            public float RadarClearance,RadarHeight;
            public int RadarSite=-1;
            public bool RadarAdvance,ConfirmEdge;
            // Small air gaps are accepted on a deliberate squeeze only.
            // A mere hover cannot grab anything through another solid.
            public bool CanGrip(int id)
            {
                if(Reaches(id))return true;
                return AcceptContact&&Reaches(id,.022f)&&
                    (Skin.Position-Palm).sqrMagnitude<.0016f&&
                    (Skin.Closest==id||Skin.Minimum>.005f);
            }
            public float GripInput,IndexInput;
            public bool Probed,ScreenReady,CarryBlocked;
            public bool Reaches(int id,float gap=.006f)=>Skin.Ready&&Skin.Gap(id)<=gap&&
                (Skin.Position-Palm).sqrMagnitude<.033f;
            public bool Pushes(int id,float gap=.008f)=>Reaches(id,gap)&&Skin.IndexGap(id)<=gap&&
                (Skin.Tip-RawIndex).sqrMagnitude<.009f;
        }

        void ResolveSkin(Hand hand,float dt,int grip,bool final)
        {
            hand.Glove.HasLight=trial.Torch&&hand==lampHand;
            var opposite=hand==hands[0]?hands[1]:hands[0];
            float pulse=hand.Skin.Resolve(Surfaces,hand.Glove,hand.Grip,Eye.transform,hand.Palm,grip,dt,
                opposite.Active?opposite.Skin:null,final);
            if(pulse>0)hand.Pulse(pulse,.017f+pulse*.092f);
        }
        void ReadSkin(Hand h,float grab,float index,float dt)
        {
            h.Probed=false;
            h.GripInput=grab;h.IndexInput=index;
            // Resolve the open hand before the grip closes. Otherwise a finger
            // that just touched a bar could curl away before acquisition.
            bool closing=(h.AcceptContact||grab>.55f&&!h.Down)&&h.Held<0&&h!=padHand&&h!=shopHand;
            bool pointing=spot==5&&!paused&&h.Held<0&&grab<.43f;
            h.Glove.Pose(closing?0:grab,closing||pointing?0:index,trial,WatchText,h.Near?h.Held:-1);
            h.RawIndex=h.Glove.Point;
            h.Assist=FingerAssist(h,grab,index);
            h.Grip.position+=h.Assist;
            if(h.Held>=0||h==padHand||h==shopHand||TeachingGrip&&lessonHand>=0&&hands[lessonHand]==h)return;
            ResolveSkin(h,dt,-1,false);
            h.Probed=true;
        }
        void FinishHands(float dt)
        {
            // Mechanisms, cable meshes and shutters have reached this frame's
            // final poses. Resolve against those poses immediately before draw.
            Surfaces.Refresh();
            foreach(var h in hands)
            {
                if(!h.Active||h.Glove==null)continue;
                h.Grip.SetPositionAndRotation(h.Palm,h.RawRotation);
                int local=h.Near&&h.Held>=0&&!paused?h.Held:-1;
                if(shopHand==h||padHand==h)local=-1;
                bool pointing=spot==5&&!paused&&local<0&&h.GripInput<.43f;
                h.Glove.Pose(h.GripInput,pointing?0:h.IndexInput,trial,WatchText,local);
                if(local<0&&!paused)h.Grip.position+=h.Assist;
                if(local>=0&&!WrapHandle(h))local=-1;
                if(WrapPractice(h))local=PracticeId;
                else if(shopHand==h&&shop>=0)
                {
                    var item=samples[shop];
                    local=SurfaceId.Stock+shop;
                    Grasp(h,item.TransformPoint(ServiceBay.ModuleGrip),item.rotation*Quaternion.Euler(-22,0,0),.027f*item.lossyScale.x);
                }
                else if(padHand==h&&holdPad&&paused)
                {
                    float sign=padSide;
                    local=SurfaceId.Screen;
                    Grasp(h,hud.TransformPoint(new Vector3(sign*707,-107,16)),
                        Quaternion.LookRotation(hud.forward,sign*hud.right)*Quaternion.Euler(-22,0,0),.0135f);
                }
                ResolveSkin(h,h.Probed?0:dt,local,true);
            }
            if(trial.Torch)instruments.AimLamp(TorchGrip()!=null,Eye.transform,TorchGrip(),lampHand==hands[1]);
        }
        // A held actuator is cancelled, never committed, if the hand leaves
        // its mechanical travel. Tracking loss and walking away behave alike.
        bool LetGoIfSeparated(Hand h)
        {
            int id=h.Held;
            if(!xr||!h.Near||id<0)return false;
            Vector3 p=trial.Point(id);
            if(Portable(id)||id==Hose)
            {
                // Compare the tracked grasp to its original offset, not the
                // centre of a tall part held at its lower end.
                Vector3 expected=h.Start+Rotate(Zone[id],trial.Local(id)-h.PartStart);
                if((h.Palm-expected).sqrMagnitude<.27f*.27f)return false;
            }
            if(id==Lead)p=Origin(4)+Rotate(4,ServiceBay.VisibleLead(trial));
            float room=id switch{
                Gate or Moisture=>.433f,Release=>.425f,Door=>.395f,
                Hose or Crate or Unit or Lead or Cover=>.54f,_=>.344f};
            if((h.Palm-p).sqrMagnitude<room*room)return false;
            trial.CancelGrip(id);h.Held=h.Hot=-1;
            h.WaitRelease=true;h.Near=false;h.Pulse(.105f,.026f);refresh=0;
            return true;
        }
    }
}
