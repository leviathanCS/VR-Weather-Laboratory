using UnityEngine;
using static Tempest.RainTrial;

namespace Tempest
{
    public sealed partial class Station
    {
        const int DisplayId=8,ReturnId=9,PayId=10;
        const float DockSeconds=.3f,GrabSeconds=.17f;
        int shop=-1;
        Hand shopHand;
        RainTrial shopTrial;
        float retract,shopFlight;
        Vector3 launchPosition,mouseStart,shopOffset;
        Quaternion launchRotation,handStart,inspectionRotation;
        readonly float[] pressUntil=new float[3];
        int previousStock=-2,previousCash=-1,previousOwned=-1,previousProgress=-2,previousState=-1;
        readonly int[] priceState={-1,-1,-1,-1,-1,-1,-1,-1};
        bool OnCounter=>shop>=0 && shopHand==null && shopFlight>=1&&!trial.AtRest(SalesSample);
        bool InStore=>spot==6 && trial.Book.Order<0 && retract<=.001f && !trial.Practising &&
            training==0 && !PreparingDrill && !trial.Blackout;
        sealed partial class Hand
        {
            public int ShopHover=-1;
        }

        static string ShopRequirement(Career book,int id)=>!book.Started?"Spusť generátor":
            "Odemkni "+Forecast.Cities[book.UnlockCity(id)];

        void ResetShop()
        {
            if(shopHand!=null)
            {
                shopHand.WaitRelease=true;
                shopHand.Near=false;
                shopHand=null;
            }
            if(hands!=null)foreach(var h in hands)h.ShopHover=-1;
            if(shopTrial!=null)shopTrial.Placed[SalesSample]=default;
            workBench?.Take(SalesSample);
            shop=-1;shopFlight=0;refresh=0;
        }

        void DrawShop(float dt)
        {
            var book=trial.Book;
            bool pending=book.Order>=0;
            if(shopTrial!=trial)
            {
                ResetShop();
                shopTrial=trial;
                retract=pending?1:0;previousStock=-2;
                for(int i=0;i<samples.Length;i++)Restock(i);
            }
            if(shop>=0&&(spot!=6||trial.Blackout||pending))ResetShop();
            retract=Mathf.MoveTowards(retract,pending?1:0,dt*1.98f);
            var position=Vector3.down*(2.37f*Mathf.SmoothStep(0,1,retract));
            if(shopCarriage.localPosition!=position)shopCarriage.localPosition=position;
            if(shopCarriage.gameObject.activeSelf!=(retract<1))shopCarriage.gameObject.SetActive(retract<1);
            if(retract>=1)return;
            if(shop>=0)MoveSample(dt);
            RefreshReceipt(book);

            for(int i=0;i<samples.Length;i++)
            {
                if(i!=shop)
                {
                    var item=samples[i];
                    var p=ShelfSpace(i);
                    if(item.localPosition!=p || item.localRotation!=Quaternion.identity)
                    {
                        float rate=dt*5;
                        item.localPosition=Vector3.MoveTowards(item.localPosition,p,rate*2.85f);
                        item.localRotation=Quaternion.RotateTowards(item.localRotation,Quaternion.identity,rate*165);
                        item.localScale=Vector3.MoveTowards(item.localScale,Vector3.one*ShelfScale,rate*.55f);
                        if(item.localPosition==p && item.localRotation==Quaternion.identity)Restock(i);
                    }
                }
                bool target=i==trial.Needed;
                bool hover=ShopHovered(i);
                shelfLights[i].color=Hue(i==shop?Mint:target?Gold:hover?White:"4C6C7E");
            }
            for(int i=1;i<=2;i++)
            {
                float press=StrokeFor(DisplayId+i);
                float depth=Time.unscaledTime<pressUntil[i]?.023f:press>0?.023f*press:ShopHovered(DisplayId+i)?-.009f:0;
                var target=CounterSpace(i)+Vector3.forward*depth;
                var cap=shopCaps[i];
                cap.localPosition=Vector3.MoveTowards(cap.localPosition,target,dt*.57f);
            }
        }

        void Restock(int i)
        {
            samples[i].localPosition=ShelfSpace(i);
            samples[i].localRotation=Quaternion.identity;
            samples[i].localScale=Vector3.one*ShelfScale;
        }

        bool ShopHovered(int id)=>hands[0].ShopHover==id || hands[1].ShopHover==id;
        void RefreshReceipt(Career book)
        {
            int progress=book.Started?book.Unlocked:-1;
            int state=shopHand!=null?1:OnCounter?2:0;
            if(previousStock==shop&&previousCash==book.Credits&&previousOwned==book.Installed&&
                previousProgress==progress&&previousState==state)return;
            previousStock=shop;previousCash=book.Credits;previousOwned=book.Installed;
            previousProgress=progress;previousState=state;
            for(int i=0;i<samples.Length;i++)
            {
                int status=book.Has(i)?3:!book.Available(i)?2:book.Credits<Career.Price[i]?1:0;
                if(priceState[i]==status)continue;
                priceState[i]=status;
                priceCards[i].text=status==3?"Zapojeno":status==2?"Zamčeno":Career.Price[i]+" kr.";
                priceCards[i].color=Hue(status==2?"9BB7C8":status==1?Gold:Mint);
            }
            shopBalance.text=book.Credits+" kr.";
            registerLight.gameObject.SetActive(shop>=0);
            productTitle.text=shop<0?"Pokladna":Career.Modules[shop];
            productEffect.text=shop<0?"Vezmi díl z police":Career.Uses[shop];
            returnLegend.color=Hue(OnCounter?Ink:"6B8292");
            bool ready=OnCounter&&book.Available(shop)&&!book.Has(shop)&&book.Credits>=Career.Price[shop];
            paymentLight.gameObject.SetActive(ready);
            buyLegend.color=Hue(OnCounter?Ink:"455869");
            if(shop<0)
            {
                stockNumber.text="";
                buyLegend.text="Koupit";
                return;
            }
            int cost=Career.Price[shop];
            bool owned=book.Has(shop),locked=!book.Available(shop),shortfall=book.Credits<cost;
            stockNumber.text=owned?"Už používáš":locked?ShopRequirement(book,shop):"Cena   "+cost+" kr.";
            stockNumber.color=Hue(!owned&&(locked||shortfall)?Gold:Mint);
            buyLegend.text=owned?"Zapojeno":locked?"Zamčeno":shortfall?"Chybí "+(cost-book.Credits)+" kr.":"Koupit";
        }

        void FlyFromHere()
        {
            shopFlight=0;
            launchPosition=samples[shop].position;
            launchRotation=samples[shop].rotation;
        }
        void MoveSample(float dt)
        {
            var model=samples[shop];
            bool holding=shopHand!=null;
            var eye=Eye.transform;
            if(!holding&&trial.AtRest(SalesSample))
            {
                var rest=trial.Placed[SalesSample];
                model.SetLocalPositionAndRotation(rest.Position,rest.Rotation);
                model.localScale=Vector3.one*.70f;return;
            }
            Vector3 p;
            Quaternion q;
            float size;
            if(holding && xr)
            {
                size=.70f;
                q=shopHand.RawRotation*Quaternion.Inverse(handStart)*inspectionRotation;
                // Rotate around the grip so the base never pivots through the fingers.
                p=shopHand.Palm-q*shopOffset;
                if(shopHand.Near)
                {
                    var local=shopCarriage.InverseTransformPoint(p);
                    float forward=ShelfSpace(shop).z;
                    // Keep the preview in front of the rack and on our side
                    // of the delivery counter while turning it in the hand.
                    float gap=Mathf.Clamp01((Quaternion.Angle(q,shopCarriage.rotation)-5)/52f);
                    local.z=Mathf.Min(local.z,Mathf.Lerp(forward,-.778f,gap));
                    if(DirectOnly)
                    {
                        // Allow a resting model to be lifted from the ledge
                        // without snapping it towards the player on pickup.
                        local.y=Mathf.Max(local.y,.077f);
                    }
                    else
                    {
                        if(local.y<1.14f&&local.z>-.92f)local.z=-.92f;
                        local.y=Mathf.Max(local.y,.10f);
                    }
                    p=shopCarriage.TransformPoint(local);
                }
            }
            else if(holding)
            {
                // A fixed inspection distance keeps the part close without
                // obscuring the receipt. Mouse motion rolls it about two axes.
                p=eye.TransformPoint(new Vector3(-.085f,0,.625f));
                q=eye.rotation*inspectionRotation;
                size=.92f;
            }
            else
            {
                p=ShopPoint(0);
                q=shopCarriage.rotation*Quaternion.Euler(-5,12,0);
                size=.91f;
            }
            shopFlight=Mathf.Min(1,shopFlight+dt/(holding?GrabSeconds:DockSeconds));
            float blend=Mathf.SmoothStep(0,1,shopFlight);
            var place=Vector3.Lerp(launchPosition,p,blend);
            if(!holding)place+=Vector3.up*(.1f*4*blend*(1-blend));
            var newTurn=Quaternion.Slerp(launchRotation,q,blend);
            if(holding&&shopHand.Near&&DirectOnly&&shopFlight>=1)
            {
                var wanted=place-model.position;
                var advance=shopHand.Skin.Carry(Surfaces,SurfaceId.Stock+shop,model.position,wanted,model.rotation);
                bool obstructed=(wanted-advance).sqrMagnitude>.000484f;
                if(obstructed&&!shopHand.CarryBlocked)shopHand.Pulse(.26f,.044f);
                shopHand.CarryBlocked=obstructed;
                place=model.position+advance;
            }
            if(holding&&xr&&dt>0)
                shopHand.TrackPart(model.localPosition,shopCarriage.InverseTransformPoint(place),
                    model.localRotation,Quaternion.Inverse(shopCarriage.rotation)*newTurn);
            model.SetPositionAndRotation(place,newTurn);
            model.localScale=Vector3.MoveTowards(model.localScale,Vector3.one*size,dt*2);
        }

        Vector3 MousePlane(Ray ray)
        {
            var d=Eye.transform.InverseTransformDirection(ray.direction);
            return d/Mathf.Max(.08f,d.z);
        }

        void TakeSample(Hand h,int item,Ray ray,bool near)
        {
            bool change=shopHand!=null&&h!=shopHand;
            bool floor=shop==item&&trial.AtRest(SalesSample);
            if(change)
            {
                shopHand.Near=false;shopHand.WaitRelease=true;shopHand.GripWindow=0;
                shopHand.Pulse(.17f,.028f);
            }
            trial.Placed[SalesSample]=default;
            workBench?.Take(SalesSample);
            shop=item;shopHand=h;h.Near=near;h.CarryBlocked=false;h.GripWindow=0;h.Speed=h.Spin=Vector3.zero;
            FlyFromHere();
            if(xr)
            {
                handStart=h.RawRotation;
                inspectionRotation=change||floor?samples[shop].rotation:shopCarriage.rotation;
                shopOffset=change||floor?Quaternion.Inverse(inspectionRotation)*(h.Palm-samples[shop].position):
                    ServiceBay.ModuleGrip*.7f+Quaternion.Euler(-22,0,0)*new Vector3(0,.027f*.7f+.0325f,-.0275f);
                if(change||floor)shopFlight=1;
            }
            else
            {
                mouseStart=MousePlane(ray);
                inspectionRotation=Quaternion.Euler(-12,23,0);
            }
            h.Hot=h.Button=h.Sector=h.ShopHover=-1;
            HideShopRay(h);
            h.Pulse(.35f,.047f);sounds.Play("grab");
            refresh=messageUntil=0;
        }
        void HoldSample(Hand h,Ray ray,bool down)
        {
            HideShopRay(h);
            if(down)
            {
                if(!xr)
                {
                    var delta=MousePlane(ray)-mouseStart;
                    inspectionRotation=Quaternion.Euler(-12+delta.y*206,23-delta.x*206,0);
                }
                if(!xr)MoveSample(0);
                return;
            }
            // Letting go cannot pay, even directly over the green cap.
            var part=samples[shop];
            bool local=h.Near&&DirectOnly;
            h.Near=false;
            FlyFromHere();shopHand=null;
            var at=part.localPosition;
            var stand=CounterSpace(0);
            bool offered=Mathf.Abs(at.x-stand.x)<.271f&&Mathf.Abs(at.z-stand.z)<.275f&&
                at.y>1.16f&&at.y<1.71f;
            if(local&&!offered)
            {
                PhysicsBench.Drop(trial,SalesSample,at,part.localRotation,h.Speed,h.Spin);
                h.Pulse(.15f,.03f);refresh=0;return;
            }
            h.Pulse(.47f,.055f);sounds.Play("latch");refresh=0;
        }

        void CounterButton(Hand h,int id)
        {
            int index=id-DisplayId;
            pressUntil[index]=Time.unscaledTime+.12f;
            if(!OnCounter)
            {
                h.Pulse(.12f,.03f);Notify(shop<0?"Nejdřív vezmi díl z police":"Počkej na položení dílu");
                return;
            }
            int selected=shop;
            if(id==ReturnId)
            {
                ResetShop();sounds.Play("drop");h.Pulse(.3f);
                return;
            }
            var book=trial.Book;
            if(book.Available(selected)&&!book.Has(selected)&&book.Credits>=Career.Price[selected])
            {
                if(trial.Over)EnterIdle();
                if(!trial.Buy(selected))return;
                ResetShop();
                h.PurchasePulse();sounds.Play("latch");Notify("Zakoupeno   •   "+Career.Modules[selected]);
            }
            else
            {
                sounds.Play("error");h.Pulse(.15f,.03f);
                Notify(book.Has(selected)?"Modul už je zapojený":!book.Available(selected)?ShopRequirement(book,selected):
                    "Chybí "+(Career.Price[selected]-book.Credits)+" kr.");
            }
        }

        static void HideShopRay(Hand h)
        {
            if(!h.Line)return;
            h.Line.localScale=h.Tip.localScale=Vector3.zero;
        }
        // Leave separate target volumes for the part, its price card and the
        // controls. In particular a payment must not share a hit box with pickup.
        int ShelfHit(Vector3 local,bool near)
        {
            for(int i=0;i<samples.Length;i++)
            {
                if(i==shop)continue;
                Vector3 v=local-ShelfSpace(i);
                if(Mathf.Abs(v.x)<.225f && v.y> (near?-.154f:-.241f) && v.y<.166f)return i;
            }
            return -1;
        }
        int RegisterHit(Vector3 local,bool near)
        {
            if(OnCounter && Mathf.Abs(local.x-RegisterX)<.261f && Mathf.Abs(local.y-CounterSpace(0).y)<.155f &&
                (!near||Mathf.Abs(local.z-CounterSpace(0).z)<.19f))return DisplayId;
            if(near&&Mathf.Abs(local.z+.65f)>.112f)return -1;
            if(Mathf.Abs(local.y-CounterSpace(2).y)>.111f)return -1;
            if(Mathf.Abs(local.x-CounterSpace(1).x)<.143f)return ReturnId;
            return Mathf.Abs(local.x-CounterSpace(2).x)<.245f?PayId:-1;
        }
        int NearShop(Vector3 palm)
        {
            var point=shopCarriage.InverseTransformPoint(palm);
            int k=RegisterHit(point,true);
            if(k>=0)return k;
            return Mathf.Abs(point.z+.514f)<.184f?ShelfHit(point,true):-1;
        }
        int RayShop(Ray ray,out float depth)
        {
            depth=0;
            Vector3 p=shopCarriage.InverseTransformPoint(ray.origin);
            Vector3 d=shopCarriage.InverseTransformDirection(ray.direction);
            if(d.z<.032f)return -1;
            float t=(-.653f-p.z)/d.z;
            if(t>0&&t<4.75f)
            {
                var hit=p+d*t;
                int control=RegisterHit(hit,false);
                if(control>=DisplayId){depth=t;return control;}
                int label=ShelfHit(hit,false);
                if(label>=0&&hit.y-ShelfSpace(label).y<-.12f){depth=t;return label;}
            }
            t=(-.512f-p.z)/d.z;
            if(t<=0||t>4.75f)return -1;
            depth=t;
            var face=p+d*t;
            if(RegisterHit(face,false)==DisplayId)return DisplayId;
            return ShelfHit(face,false);
        }

        bool HandleShop(Hand h,Ray ray,bool down,bool pressed)
        {
            if(!InStore || transition>0)return false;
            if(shopHand!=null)
            {
                if(shop>=0&&shopHand.Near&&h.AcceptContact&&h.Reaches(SurfaceId.Stock+shop,.007f))
                {
                    TakeSample(h,shop,ray,true);return true;
                }
                // The holding controller is processed before generic UI hit tests.
                h.ShopHover=-1;
                HideShopRay(h);
                return true;
            }
            float depth=0;
            int id=xr?NearShop(h.Palm):-1;
            if(id<0&&xr&&h.Glove!=null)
            {
                int fingertip=NearShop(h.Glove.Point);
                if(fingertip>=ReturnId)id=fingertip;
            }
            if(xr)
            {
                int nearPart=-1;
                float closest=.007f;
                for(int i=0;i<samples.Length;i++)
                {
                    float d=h.Skin.Gap(SurfaceId.Stock+i);
                    if(d<closest&&h.Reaches(SurfaceId.Stock+i,.007f)){nearPart=i;closest=d;}
                }
                if(nearPart>=0)id=nearPart==shop?DisplayId:nearPart;
                else if(id<ReturnId)id=-1;
            }
            bool near=id>=0;
            if(!near&&!DirectOnly)id=RayShop(ray,out depth);
            if(h.ShopHover!=id)
            {
                if(near && id>=0 && !pressed)h.Pulse(.09f,.022f);
                h.ShopHover=id;
                refresh=0;
            }
            if(id<0)return false;
            h.Hot=h.Sector=-1;
            if(near)HideShopRay(h);
            else if(h.Line)
            {
                var q=Quaternion.LookRotation(ray.direction);
                h.Line.SetPositionAndRotation(ray.GetPoint(depth*.5f),q);
                h.Tip.SetPositionAndRotation(ray.GetPoint(depth-.01f),q);
                h.Line.localScale=new Vector3(.0017f,.0017f,depth);
                h.Tip.localScale=Vector3.one;
            }
            // The side grip carries stock. Only the index trigger or a
            // deliberate physical stroke can operate the register caps.
            bool arrived=near&&id<ReturnId&&h.AcceptContact;
            if(!pressed&&!arrived||xr&&id>=ReturnId&&(DirectOnly||!h.Confirm))return true;
            if(id>=ReturnId)CounterButton(h,id);
            else TakeSample(h,id==DisplayId?shop:id,ray,near);
            return true;
        }

        string ShopPrompt()
        {
            if(shopHand!=null)return DirectOnly?
                (Mathf.Abs(samples[shop].localPosition.x-RegisterX)<.3f?"Polož díl na stojánek":ApproachKey+"   /   K pokladně"):
                xr?"Otoč zápěstím   /   Pusť díl":"Tažením otáčej   /   Pak pusť";
            if(shop>=0)
            {
                if(trial.AtRest(SalesSample))return ApproachKey+"   /   Zvedni díl";
                if(!OnCounter)return "Díl míří na pokladnu";
                var book=trial.Book;
                if(book.Has(shop))return "Zapojeno   /   Vyber jiný díl";
                if(!book.Available(shop))return ShopRequirement(book,shop);
                int missing=Career.Price[shop]-book.Credits;
                return missing>0?"Chybí "+missing+" kr.   /   Vyber jiný díl":"Koupit nebo vrátit na polici";
            }
            if(trial.Needed>=0)return "Vezmi z police   /   "+Career.Modules[trial.Needed];
            return xr?"Uchop díl z police":"Vezmi díl levým tlačítkem";
        }
    }
}

