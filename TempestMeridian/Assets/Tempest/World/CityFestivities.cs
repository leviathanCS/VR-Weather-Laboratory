using UnityEngine;

namespace Tempest
{
    public sealed partial class CityView
    {
        void Festival()
        {
            for(int side=-1;side<=1;side+=2)
            {
                Terrace(side);
                Vector3 a=V(1.43f*side,1.52f,5.63f),b=V(5.27f*side,1.52f,5.63f);
                Box(Timber,a-Y*.58f,.036f,1.16f,.036f);
                Box(Timber,b-Y*.58f,.036f,1.16f,.036f);
                for(int j=0;j<13;j++)
                {
                    float t=(j+1)/13f;
                    Vector3 next=V((1.43f+t*3.84f)*side,1.52f-.31f*Mathf.Sin(t*Mathf.PI),5.63f);
                    Rod(InkBlue,a,next,.014f);
                    Vector3 mid=(a+next)*.5f-Y*.21f;
                    Box(Glimmer,a,.057f,.057f,.045f);
                    int flag=Fiesta[(j+1)%5];
                    Triangle(flag,a,next,mid);
                    Triangle(flag,next,a,mid);
                    a=next;
                }
            }
            bunting=Finish("Harbour festival");

            // A tethered striped balloon above the market square.
            float[] heights={ .51f,.82f,1.31f,1.71f,2.01f,2.16f,2.20f };
            float[] radius={ .202f,.47f,.786f,.764f,.519f,.267f,.022f };
            int[] stripes={ Signal,Chalk,Brass,Teal,Chalk,Teal,Brass,Chalk };
            for(int i=0;i<16;i++)
            {
                Vector3 a=Ring(i*Mathf.PI/8),b=Ring((i+1)*Mathf.PI/8);
                for(int j=0;j<heights.Length-1;j++)
                {
                    Vector3 low=Y*heights[j], high=Y*heights[j+1];
                    Quad(stripes[i%8],low+a*radius[j],low+b*radius[j],
                        high+b*radius[j+1],high+a*radius[j+1]);
                }
                if(i%4==0) Rod(Timber,a*.147f+Y*.105f,a*.213f+Y*.52f,.014f);
            }
            Spire(Timber,Y*.424f,.165f,.215f,.09f,12);
            Box(Glimmer,Y*.426f,.147f,.069f,.145f);
            Box(Timber,Vector3.zero,.317f,.207f,.304f);
            Box(Brass,Y*.094f,.342f,.055f,.337f);
            Box(Signal,Y*.171f,.128f,.105f,.125f);
            Box(Chalk,Y*.252f,.098f,.094f,.107f);
            festival=Finish("Festival balloon");
        }

        void Holidays()
        {
            Vector3 p=V(0,Ground+.01f,14.82f);
            Spire(Timber,p,.978f,.942f,.134f,16);
            Spire(Brass,p+Y*.135f,.958f,.936f,.055f,16);
            Spire(Timber,p+Y*.19f,.126f,.126f,.684f);
            for(int tier=0;tier<5;tier++)
            {
                float foot=.64f+.529f*tier;
                float r=.967f-.119f*tier;
                Spire(tier%2==0?0x134e44:0x1d6850,p+Y*foot,r,0,1.125f,12);
                int bulbs=22-2*tier;
                Vector3 previous=Vector3.zero;
                for(int j=0;j<=bulbs;j++)
                {
                    float phase=j*Mathf.PI*2/bulbs;
                    float drop=.139f+.064f*Mathf.Cos(phase*4+tier*1.7f);
                    Vector3 place=p+Y*(foot+drop)+Ring(phase)*(r*(1-drop/1.125f)+.037f);
                    if(j>0) Rod(Brass,previous,place,.021f);
                    previous=place;
                    if(j==bulbs) continue;
                    int bulb=j%3==0 ? Berry : Glimmer;
                    Box(bulb,place,.072f,.074f,.073f);
                    if(j%3==1)
                    {
                        Vector3 low=place-Y*.12f+Ring(phase)*.091f;
                        Rod(Brass,place,low,.012f);
                        Spire(Signal,low-Y*.059f,.053f,.067f,.09f,6);
                    }
                }
            }
            Vector3 star=p+Y*4.083f;
            for(int i=0;i<10;i++)
            {
                Vector3 Tip(int n)
                {
                    float t=n*Mathf.PI/5;
                    return star+V(Mathf.Sin(t),Mathf.Cos(t),0)*(n%2==0?.33f:.15f);
                }
                Triangle(Glimmer,star-Z*.09f,Tip(i),Tip(i+1));
                Triangle(Brass,star+Z*.09f,Tip(i+1),Tip(i));
            }
            for(int j=0;j<14;j++)
            {
                Vector3 gift=p+Ring(j*Mathf.PI/7)*.744f;
                float h=Range(.177f,.347f);
                int c=Fiesta[j%5];
                Box(c,gift+Y*(.19f+h*.5f),.222f,h,.211f);
                Box(j%2==0?Chalk:Brass,gift+Y*(.19f+h*.5f),.046f,h+.01f,.218f);
                Box(j%2==0?Chalk:Brass,gift+Y*(.19f+h*.5f),.229f,h+.011f,.039f);
            }
            holidays=Finish("Christmas square");
        }
    }
}
