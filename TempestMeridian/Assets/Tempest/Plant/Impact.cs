using System;
using UnityEngine;
using UnityEngine.UI;

namespace Tempest
{
    // One immutable before/after record per dispatch. Values are percentage points in tenths.
    [Serializable]
    public sealed class DispatchRecord
    {
        public int serial,city,minute,tech;
        public string title,outcome;
        public int[] change;
        public static float Read(District d,int i)=>i switch {0=>d.mood,1=>d.water,2=>d.energy,3=>d.economy,_=>d.nature};
        public static int[] Snapshot(District d)
        {
            int[] values=new int[5];
            for(int i=0;i<5;i++)values[i]=Mathf.RoundToInt(Read(d,i)*10);
            return values;
        }
        public static int[] Difference(District d,int[] before)
        {
            var result=Snapshot(d);
            for(int i=0;i<5;i++)result[i]-=before[i];
            return result;
        }
    }

    public sealed partial class Career
    {
        public int LastDispatch,ReadDispatch;
        public DispatchRecord[] History=Array.Empty<DispatchRecord>();
        public void Remember(DispatchRecord entry)
        {
            int keep=Math.Min(35,History?.Length??0);
            DispatchRecord[] rows=new DispatchRecord[keep+1];
            if(keep>0)Array.Copy(History,History.Length-keep,rows,0,keep);
            entry.serial=++LastDispatch;rows[keep]=entry;History=rows;
        }
        public DispatchRecord Recent(int city=-1)
        {
            for(int j=(History?.Length??0)-1;j>=0;j--)
                if(History[j]!=null&&(city<0||History[j].city==city))return History[j];
            return null;
        }
    }
    public sealed partial class Station
    {
        int[] baseline;
        int changeNumber,startedTech;
        bool liveDispatch,wasComplete,wasOver,settledFront;
        int latestEvent;
        string weatherName;
        float reportUntil;
        DispatchRecord resultCard;
        bool LocalRunning=>trial.LocalActive;
        bool experiment;
        int SelectedNeed=>LocalRunning&&chapter==level?trial.LocalNeed:
            DispatchRecord.Read(career.Map[chapter],metricFocus)<70?metricFocus:-1;
        int NeedFor(int region)=>region==level&&LocalRunning?trial.LocalNeed:Civic.Need(career.Map[region]);
        bool News=>career.LastDispatch>career.ReadDispatch||career.ReadLog<=Latest;
        static readonly string[] Stats={"Spokojenost","Voda","Energie","Ekonomika","Příroda"};
        static string Signed(int value)=>value==0?"0":(value>0?"+":"−")+
            (Mathf.Abs(value)*.1f).ToString("0.#",System.Globalization.CultureInfo.InvariantCulture).Replace('.',',');
        static string Tint(int value)=>value>0?Mint:value<0?"FF997A":"A2B8C5";
        static int Headline(int[] delta)
        {
            int best=0,loss=0;
            for(int i=1;i<5;i++)
            {
                if(Mathf.Abs(delta[i])>Mathf.Abs(delta[best]))best=i;
                if(delta[i]<delta[loss])loss=i;
            }
            return delta[loss]<=-20?loss:best;
        }
        static string Strongest(int[] delta)
        {
            int best=Headline(delta);
            return delta[best]==0?"Beze změny":Stats[best]+"  "+Signed(delta[best]);
        }
        void ResetDispatch()
        {
            liveDispatch=wasComplete=wasOver=settledFront=experiment=false;reportUntil=0;
            changeNumber=trial.Sim.Changes;startedTech=career.TechCount;
            baseline=DispatchRecord.Snapshot(trial.Region);
            weatherName="Počasí";resultCard=null;latestEvent=0;
        }
        void Record(int cityId,int[] start,string title,string outcome,bool photo)
        {
            var row=new DispatchRecord{city=cityId,minute=(int)(trial.Sky.Hour*60),title=title,outcome=outcome,
                tech=career.TechCount>startedTech?career.TechCount:0,change=DispatchRecord.Difference(career.Map[cityId],start)};
            career.Remember(row);
            if(photo&&cityId==level)RequestPhoto(row.serial);
            startedTech=career.TechCount;
            latestEvent=row.serial;reportUntil=Time.unscaledTime+12;
            resultCard=row;
            boardDue=refresh=0;
            if(photo&&trial.Sandbox&&!trial.Over&&string.IsNullOrEmpty(outcome))
                Notify(row.tech>0?"Odemčeno   /   "+Civic.TechName(row.tech-1):Strongest(row.change)+"    •    Deník");
            SaveProgress();
        }
        void RecordDecision(int option)
        {
            bool first=career.Rescue==0;
            int region=first?(option==1?6:7):9;
            int[] original=DispatchRecord.Snapshot(career.Map[region]);
            int old=career.Rescue+career.Ending;
            career.Decide(option);
            if(old==career.Rescue+career.Ending)return;
            Record(region,original,first?option==1?"Voda pro oázu":"Proud pro nemocnici":option==1?"Síť řídí města":"Síť řídí věž",
                first?"Rozhodnutí o záchraně":"Závěr příběhu",region==level);
        }
        void FinishDispatch(string outcome="")
        {
            if(!liveDispatch)return;
            liveDispatch=false;
            Record(level,baseline,weatherName,outcome,true);
            baseline=DispatchRecord.Snapshot(trial.Region);
        }
        void FollowDispatch()
        {
            var t=trial;
            if(!t.Sim.Applied||t.Sim.Changes!=changeNumber)settledFront=false;
            if(t.Sim.Changes!=changeNumber)
            {
                FinishDispatch();
                baseline=DispatchRecord.Snapshot(t.Region);
                changeNumber=t.Sim.Changes;liveDispatch=true;weatherName="Polojasno";
                reportUntil=0;
            }
            if(t.Sim.Applied&&t.Sim.ActiveMask!=0)weatherName=Forecast.Dominant(t.Sim.ActiveMask);
            bool complete=t.LocalDone&&!wasComplete;
            wasComplete=t.LocalDone;
            if(t.Over&&!wasOver)
            {
                wasOver=true;liveDispatch=false;
                Record(level,baseline,t.Crisis?"Konec směny":t.Task.Name,
                    t.Crisis?t.Saved+" zásahů":t.Won?"Splněno   •   "+t.Stars+"/3 hvězd":"Neúspěšný pokus",true);
            }
            else if(complete)
            {
                liveDispatch=false;
                settledFront=t.Sim.Applied;
                Record(level,baseline,Civic.Request(t.LocalNeed),t.LocalAward>0?"Přání splněno   +"+t.LocalAward+" kr.":"Přání splněno",true);
                baseline=DispatchRecord.Snapshot(t.Region);
            }
            else if(liveDispatch&&!t.Sim.Applied)FinishDispatch(t.Blackout?"Výpadek":"");
            if(career.TechCount>startedTech&&!liveDispatch)
                Record(level,baseline,Civic.TechName(career.TechCount-1),"Nová technologie",true);
        }
        void ShowLocalReport()
        {
            bool active=LocalRunning;
            int n=NeedFor(level);
            bool show=latestEvent>0&&resultCard!=null&&Time.unscaledTime<reportUntil&&!active;
            request.text=show?resultCard.title:experiment?Forecast.Dominant(trial.Sim.ActiveMask):active||n>=0?Civic.Request(n):"Město prosperuje";
            objective.text=show?Strongest(resultCard.change)+"\nVíce v deníku":
                active?trial.Site(trial.LocalTarget)+"\n"+Civic.Goal(n):experiment?"Voda   "+(int)trial.Sim.Water+" l\nEnergie   "+(int)trial.Sim.Energy+" kWh":n>=0?Civic.Goal(n)+"\nTablet   /   Město":"Vše v pořádku";
            float value=active?trial.LocalProgress:trial.Region.Health*.01f;
            progressStrip.rectTransform.sizeDelta=new Vector2(Mathf.Max(1,528*value),29);
            payment.text=active?Mathf.RoundToInt(value*100)+" %":show&&resultCard.tech>0?"Nová technologie":"Stav města   "+trial.Region.Health+" %";
        }
    }
}
