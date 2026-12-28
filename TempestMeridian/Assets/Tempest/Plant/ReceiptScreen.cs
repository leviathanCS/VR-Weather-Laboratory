using UnityEngine;
using UnityEngine.UI;
using System.Globalization;
using static Tempest.MissionReceipt;

namespace Tempest
{
    public sealed partial class Station
    {
        const int ReceiptPage=22;
        const float ReceiptDelay=.46f;
        const string ReceiptRed="FFAC90";
        RectTransform receiptRoot,receiptSummary,receiptDetail;
        Text ticketTag,ticketTitle,ticketTip,ticketBest,ticketWallet,ticketMetrics;
        readonly RawImage[] ticketStars=new RawImage[3];
        readonly Text[] ticketTotals=new Text[2],detailTotals=new Text[2];
        readonly Text[,] ticketRows=new Text[2,7],ticketValues=new Text[2,7];
        int receiptMode;
        MissionReceipt renderedReceipt,queuedReceipt;
        float showAfter,slideStart;
        bool animatingTicket;
        Vector3 tabletSeat;
        bool ReadingReceipt=>paused&&page==ReceiptPage;
        bool ReceiptBusy=>ReadingReceipt&&animatingTicket;
        static string Number(float n)=>n.ToString("0.#",CultureInfo.InvariantCulture).Replace('.',',');
        static string Signed(int value)=>value>0?"+"+value:value.ToString();
        static string Credit(int value)=>value+" kr.";
        static int HowMany(int mask)
        {
            int n=0;
            while(mask>0){mask&=mask-1;n++;}
            return n;
        }
        // Keep a near-threshold value on the correct side of the displayed
        // rule even when its one-decimal reading would round to the boundary.
        static string ShowLimit(float value,float limit,bool inclusive)
        {
            if(inclusive&&value>limit&&value<limit+.05f)return "> "+Number(limit);
            if(!inclusive&&value<limit&&value>limit-.05f)return "< "+Number(limit);
            return Number(value);
        }

        void BuildReceipt()
        {
            var p=receiptRoot=Block(menu,0,0,1032,696);
            Fill(p,0,0,1030,694,ChartSea);
            Fill(p,0,292,1028,108,ChartSurface);
            Fill(p,0,237,983,2,"36596A");
            buildingLayer=ReceiptPage;
            RouteButton(p,218,-408,292,164,82,"   Mise",32);
            MapIcon(p,-461,292,35,ChartIcon.Left,ChartBlue);
            ticketTag=Write(p,4,314,604,34,25,"",ChartMint);
            ticketTitle=Write(p,4,268,613,57,40,"",White);

            var face=receiptSummary=Block(p,0,0,1028,690);
            for(int i=0;i<3;i++)
                ticketStars[i]=MapIcon(face,(i-1)*122,i==1?162:148,i==1?121:100,ChartIcon.Star,ChartGold);
            Fill(face,-312,148,259,3,"244B5D");
            Fill(face,312,148,259,3,"244B5D");
            Fill(face,0,-2,2,122,"36596A");
            for(int i=0;i<2;i++)
            {
                float x=i==0?-232:232;
                Write(face,x,40,400,44,31,i==0?"BODY":"KREDITY",ChartMuted);
                ticketTotals[i]=Write(face,x,-23,442,90,75,"",i==0?White:ChartMint);
            }
            ticketBest=Write(face,-232,-92,435,49,32,"",ChartMuted);
            ticketWallet=Write(face,232,-92,435,49,32,"",ChartMuted);
            Fill(face,0,-171,946,77,ChartSurface);
            ticketTip=Write(face,0,-171,917,71,34,"",ChartGold);

            // One optional breakdown uses the same tablet and controls.
            // Zero rows collapse. No pages, scrolling or nested submenus.
            var detail=receiptDetail=Block(p,0,0,1028,690);
            for(int col=0;col<2;col++)
            {
                float x=col==0?-247:247;
                detailTotals[col]=Write(detail,x,196,451,51,36,"",col==0?ChartBlue:ChartMint,true);
                Fill(detail,x,162,454,2,"36596A");
                for(int line=0;line<7;line++)
                {
                    float y=134-line*42;
                    ticketRows[col,line]=Write(detail,x-65,y,316,40,30,"",White,true);
                    var t=ticketValues[col,line]=Write(detail,x+163,y,130,40,31,"",White);
                    t.alignment=TextAnchor.MiddleRight;
                }
            }
            Fill(detail,0,-148,950,2,"36596A");
            ticketMetrics=Write(detail,0,-188,932,65,29,"",ChartMuted);

            Fill(p,0,-286,1028,115,ChartSurface);
            RouteButton(p,215,-344,-285,269,87,"Rozpis",34);
            RouteButton(p,217,-57,-285,262,87,"Znovu",34);
            RouteButton(p,216,289,-285,389,87,"Další mise",36);
            buildingLayer=-2;
            p.gameObject.SetActive(false);
        }

        // Propose the next unfinished job in this city, wrapping around
        // inside its five slots. Never silently commit to a timed challenge.
        int SuggestedJob(MissionReceipt r)
        {
            if(!r.Won)return -1;
            int first=r.Job/Career.PerCity*Career.PerCity;
            for(int step=1;step<Career.PerCity;step++)
            {
                int job=first+(r.Job-first+step)%Career.PerCity;
                if(career.Stars[job]==0&&Playable(job))return job;
            }
            // After replaying an earlier city, don't recommend another
            // completed one. Pick the first gap in the current open city.
            for(int job=first+Career.PerCity;job<Career.MissionCount;job++)
                if(career.Stars[job]==0)return Playable(job)?job:-1;
            return -1;
        }

        void StampReceipt(MissionReceipt r)
        {
            int city=r.Job/Career.PerCity;
            string result=r.Won?"SPLNĚNO":r.Job==0&&r.Damage>=75?"POLE ZAPLAVENO":"ČAS VYPRŠEL";
            ticketTag.text=Forecast.Cities[city].ToUpperInvariant()+"   /   "+result;
            ticketTag.color=Hue(r.Won?ChartMint:ReceiptRed);
            ticketTitle.text=Forecast.Orders[r.Job].Name;
            for(int i=0;i<3;i++)ticketStars[i].color=Hue(i<r.Stars?ChartGold:"365266");
            ticketTotals[0].text=r.Score.ToString();
            ticketTotals[1].text=Signed(r.Net)+" kr.";
            ticketTotals[1].color=Hue(r.Net<0?ReceiptRed:ChartMint);
            ticketBest.text=r.Record>0&&r.Score>r.Record?"Nový rekord":r.Record>0?"Rekord   "+r.PreviousBest:r.Won?"První výhra":"Bez výhry";
            ticketBest.color=Hue(r.Record>0&&r.Score>r.Record?ChartGold:ChartMuted);
            ticketWallet.text="Zůstatek   "+Credit(r.Closing);
            ticketTip.text=NextStar(r,city);
            ticketTip.color=Hue(!r.Won?ReceiptRed:r.Stars==3||r.NewCity?ChartMint:ChartGold);
            int left=0,right=0;
            void Row(int column,string name,string value,bool negative=false)
            {
                int k=column==0?left++:right++;
                ticketRows[column,k].text=name;ticketValues[column,k].text=value;
                ticketValues[column,k].color=Hue(negative?ReceiptRed:column==0?ChartBlue:ChartMint);
            }
            detailTotals[0].text="Body     "+r.Score;
            detailTotals[1].text="Kredity     "+Signed(r.Net)+" kr.";
            if(r.Won)
            {
                Row(0,"Splnění",Signed(r.BasePoints));
                Row(0,"Hvězdy   "+r.Stars+" × "+StarValue,Signed(r.StarPoints));
                Row(0,"Spokojenost   "+r.Approval+" %",Signed(r.Approval));
                if(r.Saving>0)Row(0,"Úspora",Signed(r.Saving));
                if(r.TimeBonus>0)Row(0,"Zbývající čas",Signed(r.TimeBonus));
                if(r.DiscoveryPoints>0)Row(0,"Objevy",Signed(r.DiscoveryPoints));
                if(r.Penalty>0)Row(0,"Škody",Signed(-r.Penalty),true);
            }
            else Row(0,"Nesplněná mise","0");
            Row(1,"Před misí",r.Opening.ToString());
            Row(1,!r.Won?"Za misi":r.Repeat?"Opakování   (1/3)":"První splnění",Signed(r.Reward));
            if(r.DiscoveryPay>0)Row(1,"Objevy   "+HowMany(r.Discoveries)+" × "+Forecast.DiscoveryReward,Signed(r.DiscoveryPay));
            if(r.Spending>0)Row(1,"Nákupy",Signed(-r.Spending),true);
            Row(1,"Po misi",r.Closing.ToString());
            for(int col=0;col<2;col++)
                for(int k=0;k<7;k++)
                    ticketRows[col,k].enabled=ticketValues[col,k].enabled=k<(col==0?left:right);
            bool gold=r.Stars>=2;
            ticketMetrics.text="Spokojenost "+r.Approval+" %     •     Škody "+ShowLimit(r.Damage,gold?GoldDamage:SilverDamage,false)+
                "     •     Spotřeba "+ShowLimit(r.Consumption,gold?GoldCost:SilverCost,true);
        }

        static string NextStar(MissionReceipt r,int city)
        {
            if(!r.Won)return r.Job==0&&r.Damage>=75?"Při 90 % závlahy stáhni STOP.":"Zkus to znovu. Objevy ti zůstávají.";
            if(r.NewCity&&city+1<Forecast.Cities.Length)return "Odemčeno   •   "+Forecast.Cities[city+1];
            if(r.Stars==3)return r.Completed==5?"Město dokončeno   •   5 z 5":"Hotovo   •   "+r.Completed+" z 5 misí";
            bool gold=r.Stars==2;
            int approval=gold?GoldApproval:SilverApproval,damage=gold?GoldDamage:SilverDamage,cost=gold?GoldCost:SilverCost;
            string needed="";
            void Need(string s)=>needed+=(needed.Length==0?"":"  ·  ")+s;
            if(r.Damage>=damage)Need("škody < "+damage);
            if(r.Approval<approval)Need("spokojenost ≥ "+approval+" %");
            if(r.Consumption>cost)Need("spotřeba ≤ "+cost);
            return "Na "+(r.Stars+1)+". hvězdu   •   "+needed;
        }

        bool CurrentTicket=>trial.Over&&career.LastReceipt!=null&&trial.Job==career.LastReceipt.Job;
        void DrawReceipt()
        {
            var r=career.LastReceipt;
            bool open=ReadingReceipt&&career.HasReceipt;
            if(receiptRoot.gameObject.activeSelf!=open)receiptRoot.gameObject.SetActive(open);
            if(!open)return;
            if(renderedReceipt!=r)
            {
                renderedReceipt=r;
                StampReceipt(r);
                ChangeLabel(217,CurrentTicket&&r.Won?"Znovu":"Na mapu");
                int next=SuggestedJob(r);
                ChangeLabel(216,!CurrentTicket?"Zavřít":!r.Won?"Zkusit znovu":next<0?"Mapa měst":
                    next/Career.PerCity==r.Job/Career.PerCity?"Další mise":"Další město");
            }
            if(receiptSummary.gameObject.activeSelf!=(receiptMode==0))receiptSummary.gameObject.SetActive(receiptMode==0);
            if(receiptDetail.gameObject.activeSelf!=(receiptMode==1))receiptDetail.gameObject.SetActive(receiptMode==1);
            ChangeLabel(215,receiptMode==1?"Souhrn":"Rozpis");
        }
        bool TicketStyle(Key key,bool hover)
        {
            if(!ReadingReceipt||key.layer!=ReceiptPage)return false;
            bool primary=key.id==216;
            key.bg.color=Hue(hover?White:primary?ChartBlue:"244458");
            key.text.color=Hue(hover||primary?Ink:White);
            return true;
        }

        void TicketAction(int id)
        {
            if(!career.HasReceipt||ReceiptBusy)return;
            if(id==214&&page==Home){OpenReceipt(false);return;}
            if(!ReadingReceipt)return;
            var r=career.LastReceipt;
            int city=r.Job/Career.PerCity;
            switch(id)
            {
                case 215:receiptMode=1-receiptMode;break;
                case 216:
                    if(!CurrentTicket){OpenPage(-1);break;}
                    if(!r.Won){if(Playable(r.Job))Launch(r.Job);break;}
                    int next=SuggestedJob(r);
                    if(next>=0)SelectJob(next);
                    else OpenPage(Home);
                    break;
                case 217:
                    if(CurrentTicket&&r.Won&&Playable(r.Job))Launch(r.Job);
                    else OpenPage(Home);
                    break;
                case 218:PreviewCity(city);break;
            }
            refresh=0;
        }
        void QueueReceipt()
        {
            if(!career.HasReceipt||career.LastReceipt.Job!=trial.Job)return;
            queuedReceipt=career.LastReceipt;
            showAfter=Time.unscaledTime+ReceiptDelay;
        }
        void CheckReceipt()
        {
            if(queuedReceipt==null)return;
            if(!trial.Over||paused||career.LastReceipt!=queuedReceipt||queuedReceipt.Job!=trial.Job)
            {
                queuedReceipt=null;return;
            }
            if(aligned&&transition<=0&&Time.unscaledTime>=showAfter)OpenReceipt(true);
        }
        void OpenReceipt(bool automatic)
        {
            queuedReceipt=null;
            if(!career.HasReceipt)return;
            receiptMode=0;renderedReceipt=null;
            OpenPage(ReceiptPage);
            slideStart=Time.unscaledTime;
            tabletSeat=hud.position;
            animatingTicket=automatic;
            foreach(var h in hands)
            {
                if(h.Down)h.WaitRelease=true;
                h.Contact=h.ScreenReady=false;h.Button=-1;
            }
        }
        // Move screen, glass and keys together. In VR the world anchor never
        // follows the head, and the short lift cannot press a resting finger.
        void ReceiptSlide()
        {
            if(!ReceiptBusy)return;
            float t=Mathf.Clamp01((Time.unscaledTime-slideStart)/(xr?.32f:.38f));
            float offset=(xr?176:930)*hud.lossyScale.y;
            hud.position=tabletSeat-hud.up*((1-Mathf.SmoothStep(0,1,t))*offset);
            if(t>=1)
            {
                animatingTicket=false;hud.position=tabletSeat;
                foreach(var h in hands){h.ScreenReady=h.Contact=false;h.GripWindow=0;}
                refresh=0;
            }
        }
    }
}
