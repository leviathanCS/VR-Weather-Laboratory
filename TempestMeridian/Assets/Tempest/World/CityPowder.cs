using UnityEngine;

namespace Tempest
{
    public sealed partial class CityView
    {
        Transform piste;
        readonly Transform[] racers=new Transform[3];
        float powder,skiTime;
        public float PisteCover=>powder;
        public int Skiers {get;private set;}

        void GroomSlope()
        {
            // Scale along the 44.8% grade from the base. The crystalline layer
            // advances up the hill, covering the old compacted tracks.
            var ascent=V(0,14*.448f,14);
            Lane(Vector3.zero,ascent,7.932f,Snow);
            for(int i=-4;i<=4;i++)
            {
                var a=X*(.816f*i)+Y*.004f;
                for(int k=1;k<=12;k++)
                {
                    var b=X*(.816f*i+.344f*Mathf.Sin(k*.933f+i))+ascent*(k/12f)+Y*.004f;
                    Lane(a,b,.024f,0xC4DFED);
                    Lane(a+X*.081f,b+X*.081f,.018f,0xD5E9F2);
                    a=b;
                }
            }
            piste=Finish("Fresh powder");
            piste.localPosition=Slope(0,11.141f,.024f);
            for(int i=0;i<3;i++)
            {
                int jacket=i==0?Signal:i==1?Teal:Hazard;
                for(int s=-1;s<=1;s+=2)
                {
                    Vector3 boot=V(.048f*s,.017f,0),knee=V(.041f*s,.105f,-.064f);
                    Box(Iron,boot-Y*.014f,.034f,.015f,.431f);
                    Rod(jacket,boot+V(0,-.013f,-.214f),boot+V(0,.015f,-.264f),.027f);
                    Box(jacket,boot,.041f,.047f,.102f);
                    Rod(Steel,boot,knee,.041f);
                    Rod(Iron,knee,V(.027f*s,.163f,.009f),.047f);
                    Vector3 elbow=V(.089f*s,.204f,-.024f),hand=V(.106f*s,.186f,-.114f);
                    Rod(jacket,V(.049f*s,.258f,-.032f),elbow,.039f);
                    Rod(jacket,elbow,hand,.034f);
                    Rod(Nickel,hand,V(.147f*s,.016f,.171f),.009f);
                    Box(Iron,hand,.031f,.036f,.029f);
                    Box(Steel,V(.147f*s,.022f,.16f),.056f,.008f,.025f);
                }
                Rod(jacket,V(0,.142f,.011f),V(0,.251f,-.052f),.112f);
                Box(jacket,V(0,.251f,-.051f),.132f,.041f,.101f);
                Box(Snow,V(0,.222f,-.03f),.118f,.017f,.118f);
                Spire(Iron,V(0,.266f,-.075f),.034f,.047f,.057f,8);
                Spire(Snow,V(0,.318f,-.075f),.05f,.023f,.033f,8);
                Box(0xFF9629,V(0,.307f,-.118f),.079f,.031f,.021f);
                racers[i]=Finish("Downhill skier "+i,shedsSnow:true);
                Show(racers[i],false);
            }
        }

        void Ski(float dt,bool slide)
        {
            Show(piste,powder>.01f);
            piste.localScale=V(1,powder,powder);
            bool unsafeSlope=slide||front==null||front.WindAt(0,14.4f)>.66f||front.Thunder>.36f||front.Hour<6||front.Hour>19;
            if(!unsafeSlope&&powder>.35f)skiTime+=dt;
            Skiers=0;
            for(int i=0;i<racers.Length;i++)
            {
                bool ready=!unsafeSlope && powder>.35f+i*.21f;
                var skier=racers[i];Show(skier,ready);
                if(!ready)continue;
                Skiers++;
                // Each skier carves at a different speed and remains on the
                // packed part of the piste, below the moving snow line.
                float length=powder*13.39f-.41f;
                float descent=Mathf.Repeat(skiTime*.172f+i*.33333f+.02f*Mathf.Sin(skiTime*.63f+i),1);
                float z=11.54f+length*(1-descent);
                float phase=z*.988f+i*1.383f;
                float arc=.51f*Mathf.Sin(phase);
                float lean=-Mathf.Sin(phase)*17;
                float turn=Mathf.Atan(.51f*.988f*Mathf.Cos(phase))*Mathf.Rad2Deg;
                skier.localPosition=Slope((i-1)*.471f+arc,z,.037f);
                skier.localRotation=Quaternion.AngleAxis(-24.13f,X)*Quaternion.AngleAxis(turn,Y)*Quaternion.AngleAxis(lean,Z);
                float fade=Mathf.SmoothStep(0,1,Mathf.Min(descent,1-descent)*22);
                skier.localScale=Vector3.one*(fade*1.12f);
            }
        }
    }
}
