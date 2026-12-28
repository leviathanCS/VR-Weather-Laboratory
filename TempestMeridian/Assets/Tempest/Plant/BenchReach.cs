using UnityEngine;
using static Tempest.RainTrial;

namespace Tempest
{
    public sealed partial class Station
    {
        Hand carryingAcross;
        int carriedAcross=-1;
        bool exchangeShop;
        bool CanStepWith(int id)=>Portable(id)||id==Hose;
        bool LongReach(int id)=>Portable(id)&&
            (Mathf.Abs(Base(id).x-Target(id).x)>(career.Reach>0&&career.Reach<.46f?.49f:.67f)||trial.AtRest(id));
        bool StepWithPart()
        {
            if(!xr||transition>0)return false;
            var hand=shopHand;
            bool sale=hand!=null;
            if(!sale)foreach(var h in hands)
            {
                if(h.Held<0)continue;
                if(hand!=null||!CanStepWith(h.Held)||!h.Near)return false;
                hand=h;
            }
            if(hand==null)return false;
            int id=sale?SalesSample:hand.Held;
            if(!sale)
            {
                var point=trial.Local(id);
                bool down=point.y<.59f;
                if(!down&&point.z>(id==Unit?-.54f:id==Hose?-.34f:id==Jumper?-.33f:-.415f))
                {
                    Notify("Přitáhni díl k sobě");return true;
                }
            }
            carryingAcross=hand;carriedAcross=id;exchangeShop=sale;
            destination=-1;transition=.30f;
            CancelArc();
            return true;
        }
        // A short, player-requested step across the same cabinet. Preserve
        // tracking space and grip. Do not insert or enable a purchased part.
        void LandBesideSocket()
        {
            var h=carryingAcross;
            carryingAcross=null;
            int id=carriedAcross;
            if(!h.Active||!h.Down||paused||!aligned)return;
            if(exchangeShop?shopHand!=h||shop<0:h.Held!=id)return;
            Vector3 current=exchangeShop?samples[shop].localPosition:trial.Local(id);
            Vector3 next=exchangeShop?CounterSpace(0):Target(id);
            // Maintain clearance for the hand and pins. The last part of the
            // gesture (and the release) always belongs to the player.
            next.z=exchangeShop?-.814f:id==Unit?-.57f:id==Hose?-.39f:id==Jumper?-.365f:-.465f;
            if(exchangeShop)next.y+=.045f;
            Vector3 move=Rotate(spot,next-current);
            Vector3 pos=Eye.transform.position+move;
            // Keep the eye on the correct side of the panel, including
            // seated grabs from the lowest shelf or the workshop floor.
            if(spot==6)pos.z=Mathf.Clamp(pos.z,-4.18f,-3.69f);
            else pos.z=Back(spot)?Mathf.Clamp(pos.z,-4.36f,-3.58f):Mathf.Clamp(pos.z,-2.92f,-2.19f);
            pos.x=Mathf.Clamp(pos.x,Origin(spot).x-1.6f,Origin(spot).x+1.6f);
            pos.y=Mathf.Clamp(pos.y,1.22f,1.87f);
            move=pos-Eye.transform.position;
            feet=pos;rig.position+=move;
            foreach(var k in hands){k.Palm+=move;k.Skin.Reset();k.ClearFinger();k.GripWindow=0;}
            h.Speed=h.Spin=Vector3.zero;
            if(exchangeShop)
            {
                var item=samples[shop];
                item.localPosition=next;
                inspectionRotation=item.rotation;
                handStart=h.RawRotation;
                shopOffset=Quaternion.Inverse(item.rotation)*(h.Palm-item.position);
                FlyFromHere();
            }
            else
            {
                if(id==Hose)trial.Nozzle=next;else trial.Loose=next;
                h.PartStart=next;h.Start=h.Palm;h.Wrist=h.RawRotation;
                h.PartStartRotation=trial.PartRotation(id);
                h.CarryBlocked=false;
            }
            closeUp=true;
            FitGuide();refresh=0;
            h.Pulse(.17f,.031f);
            Notify(exchangeShop?"Polož díl na stojánek":"Zasuň do kruhu");
        }
        bool FocusLowPart(Vector3 p,int zone)
        {
            if(!xr||blink)return false;
            if(p.y<1.1f)
            {
                feet.y=Mathf.Clamp(p.y+.355f,.47f,1.46f);
                reachOffset=feet.y-1.6f;
            }
            float distance=Mathf.Clamp(career.Reach>0?career.Reach:.48f,.38f,.56f);
            feet.z=Back(zone)?Mathf.Clamp(p.z+distance,-4.35f,-2.98f):Mathf.Clamp(p.z-distance,-3.46f,-2.19f);
            feet.x=p.x;
            return true;
        }
    }
}
