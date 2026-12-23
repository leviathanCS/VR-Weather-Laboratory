using System;

namespace Tempest
{
    // Each landscape has its own continuous sound and a separate, irregularly timed
    // foreground event. The latter is positioned on a different bearing from the bed.
    internal sealed partial class SoundDesign
    {
        internal static float[] Region(int region,bool eventOnly)
        {
            var run=new SoundDesign{seed=unchecked(8137u+496123u*(uint)region+(eventOnly?159u:0u))};
            if(eventOnly)run.Event(region);else run.Landscape(region);
            return run.Finish();
        }

        void Landscape(int region)
        {
            Begin(15.8f,true);
            float swell=0,pulse=0,floor=0;
            for(int i=0;i<data.Length;i++)
            {
                if((i&63)==0)
                {
                    double t=(double)i/Rate;
                    swell=(float)(.53+.31*Math.Sin(1.71*t)+.16*Math.Sin(.87*t+1.6));
                    pulse=(float)(.5+.5*Math.Sin(t*5.87+1.3));
                    floor=(float)(.68+.21*Math.Sin(.61*t)+.10*Math.Cos(.21*t));
                }
                float grain=Noise();
                air+=.58f*(grain-air);
                body+=.115f*(air-body);
                low+=.032f*(body-low);
                sub+=.009f*(low-sub);
                float rumble=5.8f*(low-sub),mid=2.2f*(body-low),fine=air-body;
                data[i]=region switch
                {
                    0=>(.26f+.37f*swell)*(.53f*rumble+.35f*mid+.09f*fine),
                    1=>floor*(.45f*rumble+.36f*mid+.135f*fine)+pulse*.039f*fine,
                    2=>floor*(.7f*rumble+.4f*mid+.12f*fine)+.066f*swell*fine,
                    3=>(.13f+swell*swell)*(.25f*rumble+.47f*mid+.47f*fine),
                    4=>floor*(.16f*rumble+.15f*mid)+(.15f+swell*.26f)*(.23f*mid+.33f*fine),
                    5=>floor*(.29f*rumble+.14f*mid)+swell*(.075f*fine+.061f*mid),
                    6=>floor*(.18f*rumble+.06f*mid)+swell*swell*(.49f*mid+.34f*fine),
                    7=>floor*(.67f*rumble+.41f*mid+.16f*fine)+pulse*.26f*mid,
                    8=>(.35f+.42f*floor)*(.56f*rumble+.18f*mid)+swell*swell*.084f*fine,
                    _=>floor*(.79f*rumble+.17f*mid+.038f*fine+1.24f*sub)+swell*.13f*mid
                };
            }
            switch(region)
            {
                case 0:
                    // Salt spray, mooring chain under load and a distant buoy.
                    for(int i=0;i<6;i++)Friction(i*2.6f+.22f,1.71f,.28f,.42f,.068f);
                    for(int i=0;i<8;i++)Impact(3.42f+i*.094f,Random(680,1073),Random(.055f,.174f));
                    Tone(9.11f,3.8f,419,418,.068f,4f,.02f);
                    Tone(9.11f,2.7f,838,841,.042f,3f,.032f);
                    Tone(12.37f,2.24f,727,718,.035f,2.7f,.026f);
                    break;
                case 1:
                    // The rope of a chairlift passes over the sheaves, chair by chair.
                    for(int j=0;j<4;j++)
                    {
                        float t=j*3.94f+.30f;
                        Tone(t,1.63f,226,194,.06f,.97f,.4f);
                        for(int k=0;k<5;k++)Impact(t+.54f+.077f*k,261+k*12,.213f);
                        Friction(t+.37f,.94f,.31f,.29f,.08f);
                    }
                    break;
                case 2:
                    // Distant acceleration and elevator motor harmonics between the towers.
                    for(int j=0;j<3;j++)
                    {
                        float t=j*5.18f+.3f;
                        Tone(t,3.81f,63,118,.141f,.74f,.79f);
                        Tone(t,3.72f,188,353,.056f,.89f,1f);
                        Friction(t+1,2.26f,.42f,.58f,.077f);
                    }
                    break;
                case 3:
                    // Swell collapsing into foam followed by a much lighter retreat.
                    for(int j=0;j<4;j++)
                    {
                        float t=.38f+3.89f*j;
                        Friction(t,2.6f,.63f,.73f,.198f);
                        Friction(t+.63f,2.88f,.38f,.46f,.10f);
                        Friction(t+1.8f,1.72f,.27f,.81f,.18f);
                    }
                    break;
                case 4:
                    for(int j=0;j<7;j++)
                    {
                        float t=j*2.2f+.1f;
                        Friction(t,1.54f,.146f,.65f,.067f);
                        Tone(t+.64f,.35f,Random(1200,1600),986,.035f,2f,.108f);
                        Tone(t+.97f,.21f,983,1511,.029f,2f,.073f);
                    }
                    for(int j=0;j<27;j++)Tone(Random(.2f,15.53f),.085f,Random(362,745),1020,.023f,5f);
                    break;
                case 5:
                    // Insects in the grass, field birds and a distant livestock bell.
                    for(int j=0;j<37;j++)
                    {
                        float t=.19f+.422f*j;
                        Tone(t,.095f,3071,3314,.027f,2f,.022f);
                        Tone(t+.113f,.072f,2991,3167,.018f,2f,.017f);
                    }
                    for(int j=0;j<3;j++)
                    {
                        float t=Random(1.8f,12.4f);
                        Tone(t,.66f,534,532,.038f,4f);
                        Tone(t,.85f,778,776,.026f,4f);
                    }
                    break;
                case 6:
                    // Wind in the collectors and intermittent water at the oasis.
                    Tone(.53f,6.17f,277,302,.039f,1.08f,1.66f);
                    Tone(8.15f,7.19f,454,375,.039f,.27f,1.07f);
                    for(int j=0;j<46;j++)Tone(Random(.15f,15.4f),.132f,Random(353,593),868,.019f,4.7f);
                    break;
                case 7:
                    for(int j=0;j<13;j++)
                    {
                        float t=.064f+j*1.196f;
                        Rail(t,.19f);Rail(t+.071f,.098f);
                        Friction(t+.14f,.83f,.66f,.49f,.142f);
                        Tone(t,.73f,88,64,.231f,3f,.015f);
                    }
                    break;
                case 8:
                    Tone(.47f,5.63f,489,358,.028f,.7f,1.25f);
                    Tone(.94f,5.12f,151,154,.048f,.7f,1.1f);
                    Tone(7.84f,6.21f,188,93,.055f,.85f,1.03f);
                    for(int j=0;j<9;j++)Tone(Random(.43f,15.31f),.21f,Random(920,1210),164,.038f,4f,.009f);
                    break;
                case 9:
                    for(int j=0;j<64;j++)
                    {
                        float t=Random(.05f,15.6f);
                        Friction(t,.137f,.53f,.7f,.26f);
                        Tone(t,.174f,Random(430,730),92,.144f,4.7f);
                    }
                    for(int j=0;j<9;j++)Tone(Random(.046f,14.18f),1.21f,Random(82,104),38,.23f,3.6f,.1f);
                    break;
            }
        }

        void Event(int region)
        {
            Begin(4.63f);
            switch(region)
            {
                case 0:
                    // Multi-reed ship whistle and reflection from the quay.
                    for(int pass=0;pass<2;pass++)
                        for(int h=1;h<=5;h++)
                        {
                            float t=.067f+pass*2.41f,vol=(pass==0?.58f:.32f)/h;
                            Tone(t,pass==0?1.87f:1.04f,124*h,122.4f*h,vol,.45f,.204f);
                            Tone(t+.029f,pass==0?1.83f:1.04f,166*h,164*h,vol*.59f,.24f,.237f);
                            Tone(t+.384f,pass==0?2.16f:1.63f,122*h,121.5f*h,vol*.174f,2.1f,.272f);
                        }
                    break;
                case 1:
                    // Distant avalanche, slipping stone, then soft powder.
                    Slide(1f,2.27f);
                    Friction(1.12f,3.16f,.69f,.32f,.048f);
                    break;
                case 2:
                    for(int j=0;j<21;j++)Rail(.13f+.179f*j,.22f+.19f*(float)Math.Sin(j*.15));
                    Tone(.01f,3.88f,133,66,.31f,.65f,.54f);
                    Tone(1.13f,2.12f,1311,1140,.082f,.74f,.81f);
                    Tone(.44f,2.87f,322,265,.089f,.58f,.61f);
                    Friction(.79f,3.59f,.71f,.49f,.095f);
                    break;
                case 3:
                    for(int j=0;j<4;j++)
                    {
                        float t=.068f+j*.78f;
                        Tone(t,.55f,740,1262,.154f,1.7f,.129f);
                        Tone(t+.254f,.48f,1063,643,.132f,.87f,.11f);
                        Tone(t+.36f,.42f,2208,1420,.036f,1.3f,.128f);
                    }
                    Friction(.68f,3.58f,.212f,.45f,.118f);
                    break;
                case 4:
                    // Sawmill flywheel spin-up, loaded blade and sawdust.
                    for(int h=1;h<=5;h++)
                    {
                        Tone(.037f,1.51f,99*h,218*h,.227f/h,.47f,.304f);
                        Tone(1.146f,1.71f,218*h,186*h,.23f/h,.37f,.159f);
                        Tone(2.639f,1.91f,186*h,75*h,.156f/h,1.24f,.216f);
                    }
                    Friction(1.21f,2.61f,.39f,.66f,.141f);
                    break;
                case 5:
                    for(int j=0;j<29;j++)
                    {
                        float t=.048f+j*.147f;
                        Tone(t,.238f,121-j*.88f,79-j*.66f,.29f,3.2f);
                        Friction(t,.134f,.237f,.36f,.075f);
                        if(j%3==0)Impact(t,359-j*2,.102f);
                    }
                    Tone(.044f,4.5f,77,64,.126f,.57f,1.21f);
                    break;
                case 6:
                    // Tracking motors turn a bank of solar mirrors in the wind.
                    for(int j=0;j<3;j++)
                    {
                        float t=.074f+j*1.21f;
                        Impact(t,274,.348f);
                        Tone(t,1.02f,164,335,.121f,.43f,.22f);
                        Tone(t+.18f,.89f,559,431,.043f,.5f,.19f);
                        Friction(t+.28f,1.48f,.328f,.38f,.037f);
                    }
                    break;
                case 7:
                    for(int j=0;j<3;j++)
                    {
                        float t=.174f+j*1.178f;
                        Impact(t,190,.75f);
                        Impact(t+.061f,246,.41f);
                        Tone(t,.88f,462,460,.127f,3f);
                        Tone(t,1.13f,128,63,.54f,3.8f);
                        Friction(t+.41f,1.23f,.69f,.63f,.176f);
                    }
                    break;
                case 8:
                    // Ice fracture with distant, dispersive echoes.
                    for(int j=0;j<4;j++)
                    {
                        float t=.021f+j*.35f,v=.58f/(j+1);
                        Burst(t,.061f,v);
                        Tone(t,.38f,1901,132,.51f*v,3.61f);
                        Tone(t+.04f,.78f,637,74,v,3.88f);
                        Tone(t+.12f,2.3f,98,63,.58f*v,1.71f,.26f);
                    }
                    Friction(.18f,2.95f,.418f,.321f,.073f);
                    break;
                case 9:
                    Slide(.44f,3.32f);
                    Tone(.19f,3.84f,74,36,.48f,2.13f,.176f);
                    for(int j=0;j<43;j++)Burst(Random(.71f,4.12f),.086f,Random(.069f,.322f));
                    break;
            }
        }

        void Slide(float delay,float tail)
        {
            for(int j=0;j<32;j++)
            {
                float t=delay+Random(0,tail*.72f),v=Random(.079f,.247f);
                Tone(t,.85f,Random(66,145),Random(31,79),v,2.8f,.067f);
                Friction(t,.96f,.45f,.27f,.053f);
            }
            Tone(.18f,1.86f,123,74,.161f,.44f,.57f);
            Burst(delay,.682f,.36f);
            Friction(delay,tail,.41f,.59f,.095f);
        }
    }
}
