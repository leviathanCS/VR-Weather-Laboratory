using UnityEngine;
using static Tempest.RainTrial;

namespace Tempest
{
    // One stationary tracking origin per blink. The headset's own rotation and
    // vertical movement remain untouched between arrivals.
    public sealed partial class Station
    {
        LineRenderer arc;
        Transform landing;
        bool plotting,validFloor,blink,closeUp,ignoreStick;
        Vector3 landingFeet;
        float landingYaw;
        int approach=-1;
        bool approachGlobe,atGlobe,wideRadar,radarOverview;
        const int Segments=24;
        readonly Vector3[] curve=new Vector3[Segments+1];

        void MakeArc()
        {
            arc=Art.Node(transform,"Teleport parabola",Vector3.zero).gameObject.AddComponent<LineRenderer>();
            arc.sharedMaterial=Art.Glow("81EBF9");
            arc.startWidth=.008f;arc.endWidth=.023f;
            arc.useWorldSpace=true;arc.positionCount=Segments+1;arc.enabled=false;
            arc.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            arc.receiveShadows=false;
            var target=guideParts.Part("Landing",Vector3.zero);landing=target.Root;
            target.Ring(Vector3.zero,Vector3.up,.224f,.009f,0x68FFE0,true);
            target.Ring(Vector3.zero,Vector3.up,.174f,.003f,0x68FFE0,true);
            for(int s=-1;s<2;s+=2)target.Rod(Vector3.forward*.14f,new Vector3(.075f*s,0,.053f),.012f,0xE2FFFA,true,8);
            landing.gameObject.SetActive(false);
        }
        void CancelArc()
        {
            if(arc)arc.enabled=false;
            if(landing)landing.gameObject.SetActive(false);
            plotting=false;validFloor=false;
        }
        static bool Passable(Vector3 from,Vector3 end)
        {
            if((end-from).sqrMagnitude<.054f || !ClearAisle(end.x,end.z))return false;
            if(Mathf.Abs(Mathf.Abs(end.x)-4)<.36f)return false;
            if(end.z< -4.18f)return false;
            int slices=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(from,end)/AisleStep));
            for(int j=1;j<slices;j++)
            {
                Vector3 p=Vector3.Lerp(from,end,j/(float)slices);
                if(!ClearAisle(p.x,p.z))return false;
            }
            return true;
        }
        bool PointFloor(Hand h,Vector2 stick,Ray ray,bool cancel)
        {
            if(ignoreStick)
            {
                if(stick.magnitude<.25f)ignoreStick=false;
                return false;
            }
            if(shopHand!=null||cancel||Calibrating||paused||spot==3||training==3||hands[0].Held>=0||hands[1].Held>=0)
            {
                if(plotting){CancelArc();ignoreStick=true;}
                return false;
            }
            if(!plotting)
            {
                if(stick.y<.64f)return false;
                plotting=true;h.Pulse(.12f);
            }
            if(stick.y<-.32f){CancelArc();ignoreStick=true;return true;}
            if(stick.magnitude<.28f)
            {
                if(validFloor)
                {
                    Vector3 feetTarget=landingFeet;
                    Travel(feetTarget.x< -4?0:feetTarget.x>4?1:2);
                    blink=true;landingFeet=feetTarget;landingYaw=Eye.transform.eulerAngles.y;
                    h.Pulse(.31f);
                }
                else h.Pulse(.08f);
                CancelArc();return true;
            }
            Vector3 from=ray.origin;
            Vector3 velocity=ray.direction*7.7f;
            velocity.y=Mathf.Min(velocity.y,3.8f);
            float duration=(velocity.y+Mathf.Sqrt(velocity.y*velocity.y+19.6f*Mathf.Max(.015f,from.y-.028f)))/9.8f;
            for(int i=0;i<=Segments;i++)
            {
                float time=duration*i/Segments;
                curve[i]=from+velocity*time-Vector3.up*(4.9f*time*time);
            }
            Vector3 p=curve[Segments];
            Vector3 start=Eye.transform.position;start.y=0;p.y=0;
            validFloor=Passable(start,p)&&ray.direction.y<.51f;
            arc.enabled=true;
            arc.sharedMaterial=Art.Glow(validFloor?"74FFE0":"FF7644");
            arc.SetPositions(curve);landing.gameObject.SetActive(validFloor);
            if(validFloor)
            {
                landing.SetPositionAndRotation(p+Vector3.up*.034f,Quaternion.Euler(0,Eye.transform.eulerAngles.y,0));
                landingFeet=p+Vector3.up*1.6f;
            }
            if(h.Line){h.Line.localScale=Vector3.zero;h.Tip.localScale=Vector3.zero;}
            return true;
        }
        void QuickApproach(Hand aimHand=null,Ray aim=default)
        {
            if(Calibrating||training==3){Travel(Recommended());return;}
            int next=trial.Next;
            if(StepWithPart())return;
            if(shopHand!=null||hands[0].Held>=0||hands[1].Held>=0)return;
            // A short approach is navigation only. In touch mode it can
            // position the player without ever pressing the aimed control.
            bool directed=DirectOnly&&aimHand!=null;
            if(InStore)
            {
                int target=hands[1].ShopHover>=0?hands[1].ShopHover:hands[0].ShopHover;
                if(target<0&&directed)target=RayShop(aim,out _);
                if(trial.AtRest(SalesSample))target=DisplayId;
                else if(target<0)target=shop>=0?DisplayId:trial.Needed>=0?trial.Needed:1;
                Travel(6);
                if(!closeUp||trial.AtRest(SalesSample))approachShop=target;
                return;
            }
            if(next==Market){VisitShop();return;}
            if(xr&&next==StopBar&&spot!=3)
            {
                Travel(Zone[StopBar]);approach=StopBar;
                return;
            }
            if(aimHand!=null&&AimingAtGlobe(aim))
            {
                Travel(2);approachGlobe=true;return;
            }
            if(spot==5&&(next==RadarTarget||trial.Free&&next<0&&!waitingForMap))
            {
                Travel(5);
                if(!instruments.CloseRadar||Mathf.Abs(feet.x)>.23f||Mathf.Abs(feet.z+4.04f)>.17f)approach=RadarTarget;
                else wideRadar=true;
                return;
            }
            if(spot==3){Travel(2);return;}
            if(next>=0&&Zone[next]!=spot) { Travel(Zone[next]);return; }
            if(next<0&&trial.Guided&&trial.Task.Visit){Travel(3);return;}
            if(xr&&next>=0&&Zone[next]==spot&&
               (trial.AtRest(next)||closeUp&&GuideSteps&&
                Mathf.Abs(trial.Point(next).x-Eye.transform.position.x)>.32f))
            {
                Travel(spot);approach=next;return;
            }
            if(closeUp){Travel(spot);return;}
            int id=hands[0].Hot>=0?hands[0].Hot:hands[1].Hot>=0?hands[1].Hot:next;
            if(directed&&hands[0].Hot<0&&hands[1].Hot<0)
            {
                int target=Pick(aimHand,aim,out _,out _,true);
                if(target>=0)id=target;
            }
            if(id<0||Zone[id]!=spot){Travel(Recommended());return;}
            Travel(spot);approach=id;
        }
        int approachShop=-1;
        float heightApplied;
        // A low pickup already puts the eyes close to the floor. Keep the
        // saved offset, but never apply it twice or put the player underground.
        float FittedOffset(float baseline)=>Mathf.Max(.47f-baseline,career.HeightAdjustment);
        void Location(int target)
        {
            instruments.TabletClearance(false);
            closeUp=false;
            atGlobe=target==2&&approachGlobe&&!blink;
            radarOverview=xr&&target==5&&wideRadar;
            if(xr&&target==5&&!blink&&!wideRadar)approach=RadarTarget;
            if(blink)
            {
                feet=landingFeet;closeUp=feet.z> -2.64f||feet.z< -3.96f;
            }
            else if(atGlobe)
            {
                float radius=career.FixedReach||career.Reach<=0?.69f:Mathf.Clamp(career.Reach+.21f,.64f,.74f);
                feet.x=GlobeOrigin.x-.42f*radius;
                feet.z=GlobeOrigin.z-.9075f*radius;
                closeUp=true;
            }
            else if(target==6&&approachShop>=0)
            {
                feet.x=approachShop<DisplayId?ShopSite(approachShop).x:ShopPoint(0).x;
                feet.z=-4.06f;
                closeUp=true;
            }
            else if(approach>=0 && Zone[approach]==target)
            {
                Vector3 p=trial.Point(approach);
                if(Portable(approach)&&!LongReach(approach)||approach==Hose)
                    p=Vector3.Lerp(p,Origin(target)+Rotate(target,Target(approach)),.5f);
                feet.x=p.x;
                // Centred between both contacts, within the same aisle bounds as walking.
                feet.z=approach==RadarTarget?-4.04f:Back(target)?-4.34f:-2.20f;
                closeUp=true;
            }
            FitReach(target,approach);
            heightApplied=xr?FittedOffset(feet.y):0;
            feet.y+=heightApplied;
            instruments.SetRadarReach(xr&&target==5&&!blink&&approach==RadarTarget,heightApplied+reachOffset);
            approach=approachShop=-1;approachGlobe=wideRadar=false;
        }
        float ArrivalYaw=>blink?landingYaw:atGlobe?25f:spot==3&&town==2?-32:Back(spot)?180:0;
    }
}
