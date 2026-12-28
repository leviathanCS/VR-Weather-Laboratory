using System;
using UnityEngine;

namespace Tempest
{
    // One immutable-in-use settlement per attempt. It contains no scene
    // references and can be reopened after buying hardware or restarting.
    [Serializable]
    public sealed class MissionReceipt
    {
        public const int Base=300,StarValue=100,SavingLimit=140,LossRate=4;
        public const float EnergyWeight=1.6f,DamageRate=.52f;
        public const int SilverDamage=24,SilverApproval=60,SilverCost=180;
        public const int GoldDamage=5,GoldApproval=85,GoldCost=90;
        public int Revision,Job,Stars,Approval,TimeBonus,Saving,DiscoveryPoints,Score,Record;
        public int Opening,Reward,DiscoveryPay,Spending,Closing,Discoveries,Purchases,Completed;
        public bool Won,Repeat,Timed,NewCity;
        public float Water,Energy,Damage,Disturbance;
        public int Net=>Reward+DiscoveryPay-Spending;
        public float Consumption=>Water+EnergyWeight*Energy;
        public int BasePoints=>Won?Base:0;
        public int StarPoints=>Stars*StarValue;
        public int Penalty=>Won?Mathf.RoundToInt(Damage)*LossRate:0;
        public int PreviousBest=>Mathf.Max(Record,Score);
        public bool Valid=>Revision==1&&Job>=0&&Job<Career.MissionCount&&Stars>=0&&Stars<=3&&
            Won==(Stars>0)&&Opening>=0&&Closing>=0&&Reward>=0&&Spending>=0&&DiscoveryPay>=0&&
            Opening+Net==Closing&&Approval>=0&&Approval<=100&&Damage>=0&&Water>=0&&Energy>=0;
        public static int Rate(bool won,float damage,int approval,float cost)
        {
            if(!won)return 0;
            if(damage<GoldDamage&&approval>=GoldApproval&&cost<=GoldCost)return 3;
            if(damage<SilverDamage&&approval>=SilverApproval&&cost<=SilverCost)return 2;
            return 1;
        }
        public static int Satisfaction(float disturbance,float damage)=>
            Mathf.RoundToInt(Mathf.Clamp(100-disturbance-damage*DamageRate,0,100));

        internal void Calculate()
        {
            Approval=Satisfaction(Disturbance,Damage);
            Stars=Rate(Won,Damage,Approval,Consumption);
            Saving=Mathf.RoundToInt(Mathf.Max(0,SavingLimit-Consumption));
            Score=Won?Mathf.Max(1,BasePoints+StarPoints+Approval+Saving+TimeBonus+DiscoveryPoints-Penalty):0;
            var order=Forecast.Orders[Job];
            Reward=!Won?0:Repeat?order.ReplayReward:order.Reward;
        }
    }

    public sealed partial class Career
    {
        public MissionReceipt LastReceipt;
        public bool HasReceipt=>LastReceipt!=null&&LastReceipt.Valid;
    }
    public sealed partial class RainTrial
    {
        readonly int openingBalance;
        int discovered,discoveryCredits,purchased,spent;
        void RecordDiscovery(int gain)
        {
            discovered|=Sim.Profile.discoveries&~Book.Found;
            Book.Found=Sim.Profile.discoveries;
            Book.Credits+=gain;
            discoveryCredits+=gain;
        }

        void SettleMission(bool won)
        {
            var r=new MissionReceipt{
                Revision=1,Job=Job,Won=won,Repeat=Book.Stars[Job]>0,
                Damage=Damage,Disturbance=Harm,Water=Sim.UsedWater,Energy=Sim.UsedEnergy,
                Timed=Timed,TimeBonus=won&&Timed?Mathf.RoundToInt(Remaining):0,
                Opening=openingBalance,Spending=spent,Purchases=purchased,
                DiscoveryPoints=Sim.Score,DiscoveryPay=discoveryCredits,Discoveries=discovered,
                Record=Book.Records[Job]
            };
            r.Calculate();
            Stars=r.Stars;Approval=r.Approval;
            TimeBonus=r.TimeBonus;Bonus=r.Saving+TimeBonus;
            Earned=r.Reward;FinalScore=r.Score;
            Book.Credits+=Earned;
            r.Closing=Book.Credits;
            int frontier=Book.Frontier;
            Book.Records[Job]=r.PreviousBest;
            Book.Stars[Job]=Math.Max(Book.Stars[Job],Stars);
            Book.Settle(Job,won,Stars,Damage);
            r.Completed=Book.Completed(Job/Career.PerCity);
            r.NewCity=Book.Frontier>frontier;
            Book.LastReceipt=r;
        }
    }
}
