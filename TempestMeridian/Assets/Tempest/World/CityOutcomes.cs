using UnityEngine;

namespace Tempest
{
    // District memory belongs to the campaign. These transient, local responses
    // are rebuilt on a new forecast, including a retry within the same city.
    public sealed partial class CityView
    {
        static readonly int Regulator=Shader.PropertyToID("_WindSupply");
        readonly Transform[] plots=new Transform[3];
        readonly Transform[] wakes=new Transform[2];
        readonly float[] wakePhase=new float[2];
        readonly int[] cropsAt={-1,-1,-1};
        Transform standingWater;
        Front observed;
        float soak,green,loss,generated;
        bool powerRun;
        public float FieldVigour=>green;
        public float FieldWater=>loss;
        public float Generated=>generated;
        public float WaveRoll {get;private set;}
        public int FestivalVisitors {get;private set;}
        static int Stem(int row)=>0x358D30+row;
        static int Tip(int row)=>0x88D542+row;
        static int Grain(int row)=>0xEDD44C+row;

        public void Outcomes(RainTrial trial,float dt)
        {
            var sky=trial.Sky;
            bool reset=observed!=sky;
            if(reset)
            {
                observed=sky;
                soak=loss=green=0;
                generated=0;
                powerRun=false;
                powder=0;
                skiTime=0;
            }
            if(city==0)
            {
                bool mission=!trial.Free&&trial.Job==0;
                float water=sky.WetAt(-1.9f,3.05f);
                float rain=sky.RainAt(-1.9f,3.05f);
                float vitality=mission?Mathf.Max(trial.Harvest/RainTrial.HarvestTarget,water*.26f):
                    Mathf.Max(water,growth);
                soak=Mathf.Clamp(soak+dt*(rain-.082f-.24f*sky.Sun),0,13);
                float pooling=Mathf.Max(Mathf.InverseLerp(4.2f,8.4f,soak),Mathf.InverseLerp(.16f,.67f,sky.Flood)*water);
                if(mission)pooling=Mathf.Max(pooling,Mathf.InverseLerp(5.5f,10.5f,trial.Rained));
                float stress=Mathf.Max(sky.SnowCoverAt(-1.9f,3.05f),trial.Sim.Dryness*(1-vitality));
                loss=Mathf.MoveTowards(loss,pooling,dt*(pooling>loss?.69f:.15f));
                float level=Mathf.Clamp01(vitality-.48f*stress-.81f*loss);
                green=reset?level:Mathf.MoveTowards(green,level,dt*.47f);
                Show(standingWater,loss>.02f);
                standingWater.localScale=V(.25f+loss*.75f,1,.28f+loss*.72f);
                standingWater.localPosition=V(-1.91f,FieldY+.004f+loss*.078f,3.063f);
                bool run=!trial.Free && trial.Job==2;
                float available=Mathf.Max(rpm[0],rpm[1])/38;
                float target=run?Mathf.Max(trial.Progress,available*.15f):available;
                generated=Mathf.MoveTowards(generated,sky.Blackout?0:target,dt*.32f);
                if(run||powerRun||reset)
                {
                    float grid=run?Mathf.Lerp(.022f,1,generated):power;
                    paint.SetVector(CivicData,new Vector4(reserve,grid,Recovery(habitat),Recovery(trade)));
                    paint.SetFloat(Regulator,run?1:0);
                }
                powerRun=run;
            }
            if(city==1)
            {
                float cover=sky.SnowCoverAt(0,12.85f);
                float target=trial.Free?Mathf.Max(cover,.33f):trial.Job==5?
                    Mathf.Max(trial.Progress,.74f*cover):Mathf.Max(cover,.8f);
                powder=reset?target:Mathf.MoveTowards(powder,target,dt*.23f);
            }
        }

        bool Ripen()
        {
            bool paintChanges=false;
            for(int i=0;i<plots.Length;i++)
            {
                float f=Mathf.SmoothStep(0,1,Mathf.InverseLerp(i*.22f,.53f+i*.22f,green));
                plots[i].localScale=V(1,.246f+1.01f*f,1);
                int step=Mathf.RoundToInt(f*34);
                if(step==cropsAt[i])continue;
                cropsAt[i]=step;paintChanges=true;
                ChangeLeaf(Stem(i),0x298633,0x96602F,1,1-f);
                ChangeLeaf(Tip(i),0x9FE64D,0xC98C42,1,1-f);
                ChangeLeaf(Grain(i),0xF9D853,0xAD7442,1,1-f);
            }
            return paintChanges;
        }

        void BuildOutcomes()
        {
            if(city==0)
            {
                // Overlapping curved pools connect the saturated furrows.
                for(int k=0;k<4;k++)
                {
                    Vector3 middle=k==0?V(-.22f,0,-.116f):k==1?V(.395f,.001f,.033f):
                        k==2?V(-.524f,.002f,.317f):V(.276f,.003f,-.311f);
                    Vector3 Edge(int index)
                    {
                        float a=index*Mathf.PI/18;
                        float r=1+.101f*Mathf.Sin(3*a+k)+.064f*Mathf.Cos(7*a+k*2);
                        return middle+V(Mathf.Sin(a)*r*(k==0?.727f:.482f),0,Mathf.Cos(a)*r*(k==0?.611f:.437f));
                    }
                    for(int i=0;i<36;i++)Triangle(Bay,middle,Edge(i),Edge(i+1));
                    for(int i=1;i<34;i+=6)
                    {
                        var edge=Edge(i);
                        Lane(edge+Y*.005f,Edge(i+1)+Y*.005f,.014f,0x6799A0);
                    }
                }
                standingWater=Finish("Water standing in saturated rows");
                Show(standingWater,false);
                // Bulrushes, wildflowers and weathered posts flank the near
                // edge of the field and the lake without adding individual actors.
                for(int i=0;i<39;i++)
                {
                    float t=i/38f;
                    var p=V(-2.992f+t*2.15f,Ground+.01f,2.081f+.044f*Mathf.Sin(i*2.44f));
                    float h=.044f+Mathf.Abs(Mathf.Cos(i*2.19f))*.075f;
                    Spire(Leaf,p,.019f,.004f,h,4,false);
                    if(i%3==0)Spire(i%2==0?Chalk:Brass,p+Y*h,.023f,.015f,.026f,5);
                    float z=2.168f+t*1.584f;
                    var reed=V(3.022f+Mathf.Sin(i*1.719f)*.109f,.314f,z);
                    var tip=reed+X*Mathf.Sin(i)*.041f+Y*(.166f+h);
                    Rod(0x708735,reed,tip,.01f);
                    if(i%4==0)Spire(0x915937,tip,.014f,.012f,.069f,5);
                }
                for(int i=0;i<8;i++)
                {
                    var p=V(-3.021f+i*.311f,Ground,1.975f);
                    Box(Timber,p+Y*.077f,.03f,.167f,.03f);
                    if(i>0)Box(Oak,p-X*.155f+Y*.111f,.321f,.038f,.019f);
                }
                Finish("Reed bed and field boundary");
            }
            if(city!=0 && city!=3)return;
            for(int i=0;i<2;i++)
            {
                for(int s=-1;s<=1;s+=2)
                for(int j=0;j<7;j++)
                {
                    var p=V(-.113f*j,0,s*(.041f*j+.093f));
                    Lane(p,p+V(-.086f,0,s*.035f),.021f-.002f*j,j%2==0?0xB8E5E5:0x78C7CF);
                    if(j%2==1)Patch(Snow,p+V(.023f,0,s*.067f),.07f,.013f);
                }
                wakes[i]=Finish("Bow wake "+i);
                Show(wakes[i],false);
            }
        }

        void RideWater(Transform hull,int id,float speed,float dt)
        {
            var p=hull.localPosition;
            float wind=front==null?0:front.WindAt(p.x,p.z);
            float rain=front==null?0:front.RainAt(p.x,p.z);
            float swell=Mathf.Clamp01(.88f*wind+rain*.28f)*(1-frozen);
            float waterline=p.y;
            wakePhase[id]=Mathf.Repeat(wakePhase[id]+dt*(1.71f+.33f*id+swell*1.69f),Mathf.PI*2);
            float t=wakePhase[id]+p.x*.41f;
            float roll=(1.61f+swell*(id==0?8.21f:10.47f))*Mathf.Cos(t);
            float pitch=(1.29f+swell*6.92f)*Mathf.Sin(t*2+.69f);
            p.y+=(.007f+.041f*swell)*Mathf.Sin(t);
            hull.localPosition=p;
            hull.localRotation=Quaternion.Euler(roll,Mathf.Sin(t)*wind*5,pitch);
            if(id==0)WaveRoll=Mathf.Abs(roll);
            var wake=wakes[id];
            if(!wake)return;
            float strength=Mathf.Clamp01(Mathf.Abs(speed)*1.25f)*(1-frozen);
            Show(wake,strength>.09f);
            float sign=Mathf.Sign(speed);
            wake.localPosition=V(p.x-.24f*sign,waterline+.008f,p.z);
            wake.localRotation=Quaternion.AngleAxis(sign<0?180:0,Y);
            wake.localScale=V(.12f+strength,1,(city==3?1.32f:.89f)*strength*(.94f+.123f*Mathf.Sin(t*2)));
        }
    }
}
