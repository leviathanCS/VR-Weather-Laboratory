using System;

namespace Tempest
{
    // Pure sample synthesis, with an independent deterministic noise sequence per clip.
    internal sealed partial class SoundDesign
    {
        public const int Rate = 24000;
        public static readonly string[] Controls =
            { "press", "grab", "drop", "success", "error", "win", "start", "refill", "travel",
              "generator", "plug", "fault", "discovery", "activate", "fastRelease", "pump", "ratchet",
              "chain", "step", "valve", "hose", "lever", "latch", "alarm", "lock", "fuse", "cable",
              "key", "aim", "crate", "lift", "steam", "door", "shutdown", "restart", "shutters" };
        public static readonly string[] Ambience =
            { "motor", "pipes", "thunder", "city", "track", "bell", "birds", "wind", "rain", "snow", "storm", "flood", "tornado", "horn",
              "tableFan", "condenser", "window", "ballast", "clock", "drip", "embers" };

        const int Seam = Rate / 4;
        const double Turn = Math.PI * 2;
        uint seed = 193;
        float[] data;
        float sub, low, body, air;
        int length;
        bool loop;

        public static float[] Render(string key) => new SoundDesign().Make(key);

        float[] Make(string key)
        {
            foreach (char c in key) seed = unchecked(seed * 31 + c);
            switch (key)
            {
                case "tableFan":
                    Begin(3.2f,true);
                    Bed("motor");
                    for(int i=0;i<data.Length;i++)
                    {
                        double t=Turn*i/Rate;
                        double rotor=Math.Sin(17.5*t);
                        data[i]=(float)(data[i]*(.59+.25*rotor)+.049*Math.Sin(118.75*t)+.028*Math.Sin(236.25*t)*rotor);
                    }
                    break;
                case "condenser":
                    Begin(4.5f,true);
                    Bed("wind");
                    for(int i=0;i<data.Length;i++)
                    {
                        double t=Turn*i/Rate;
                        data[i]=(float)(data[i]*(.76+.15*Math.Sin(32*t))+.041*Math.Sin(132*t)+.023*Math.Sin(263.333*t));
                    }
                    break;
                case "window":
                    Begin(1.25f);
                    Friction(.02f,.87f,.34f,.23f,.028f);
                    Tone(.018f,.84f,123,103,.42f,5.6f,.027f);
                    for(int i=0;i<9;i++)
                    {
                        float amp=.57f/(1+i*.36f);
                        float at=.02f+i*.093f+Random(0,.026f);
                        Impact(at,Random(593,683),amp);
                        Tone(at,.241f,2052,2048,.165f*amp,3.8f);
                    }
                    break;
                case "ballast":
                    Begin(.72f);
                    Impact(.013f,728,.53f);
                    Tone(.028f,.19f,97,103,.58f,.4f);
                    Tone(.032f,.181f,203,196,.33f,.6f);
                    Friction(.136f,.41f,.84f,.72f,.24f);
                    Impact(.42f,1007,.29f);
                    break;
                case "clock":
                    Begin(.118f);
                    Impact(.005f,1697,.33f);
                    Impact(.017f,709,.57f);
                    break;
                case "drip":
                    Begin(.34f);
                    Tone(.001f,.085f,595,1130,.31f,4.7f);
                    Friction(.003f,.161f,.79f,.84f,.26f);
                    Tone(.039f,.20f,1164,1275,.127f,5.1f);
                    break;
                case "embers":
                    Begin(5.1f,true);
                    Bed("wind");
                    for(int i=0;i<104;i++)
                    {
                        float t=Random(0,5.1f);
                        Friction(t,Random(.016f,.123f),Random(.18f,.73f),.83f,.15f);
                        if(i%5==1)Tone(t,.045f,Random(460,900),191,.19f,4f,.001f);
                    }
                    break;
                case "shutters":
                    Begin(2.26f);
                    Rail(.014f,.45f);
                    Impact(.089f,381,.66f);
                    Tone(.099f,1.77f,88,189,.22f,.33f,.277f);
                    Tone(.734f,1.17f,376,258,.097f,.39f,.32f);
                    Friction(.112f,1.94f,.57f,.23f,.037f);
                    for(int i=0;i<12;i++)
                    {
                        float t=.20f+1.64f*(float)Math.Acos(1-(i+.5f)/6)/3.14159f;
                        Impact(t,237+(i&1)*72,.22f);
                        Friction(t+.017f,.264f,.31f,.34f,.09f);
                    }
                    Rail(1.934f,.57f);
                    Tone(1.968f,.262f,132,67,.37f,4f);
                    break;
                case "door":
                    Begin(.68f);
                    Impact(.013f,490,.51f);
                    Friction(.018f,.57f,.86f,.49f,.107f);
                    Tone(.055f,.53f,95,224,.13f,.61f,.127f);
                    Tone(.243f,.33f,340,235,.042f,1,.045f);
                    Impact(.46f,286,.71f);
                    Tone(.478f,.18f,129,53,.41f,4f);
                    break;
                case "steam":
                    Begin(1.38f);
                    Impact(.008f,683,.22f);
                    Friction(.009f,1.342f,.61f,.71f,.136f);
                    Friction(.082f,.903f,.41f,.84f,.42f);
                    Tone(.18f,.76f,1374,804,.029f,2f,.17f);
                    break;
                case "shutdown":
                    Begin(1.42f);
                    Impact(.008f,427,.76f);
                    Impact(.044f,379,.66f);
                    Tone(.012f,1.31f,183,42,.61f,2f,.062f);
                    Tone(.015f,1.21f,370,78,.31f,2.1f,.051f);
                    Friction(.048f,.63f,.53f,.366f,.07f);
                    break;
                case "restart":
                    Begin(1.26f);
                    Impact(.008f,331,.76f);
                    Impact(.099f,573,.57f);
                    Tone(.15f,.84f,47,194,.54f,1.2f,.16f);
                    Note(.52f,440,.47f);
                    Note(.69f,660,.54f);
                    break;
                case "alarm":
                    Begin(.89f);
                    for(int i=0;i<2;i++)
                    {
                        Tone(i*.4f,.35f,466,622,.42f,.6f,.054f);
                        Tone(i*.4f,.35f,931,1244,.12f,.8f,.065f);
                    }
                    break;
                case "lock":
                    Begin(.41f);
                    for(int i=0;i<4;i++) Impact(i*.052f,1306-i*67,.39f);
                    Impact(.21f,486,.89f);
                    Tone(.213f,.19f,183,92,.35f,4f);
                    break;
                case "cable":
                    Begin(.35f);
                    Impact(.008f,740,.54f);
                    Friction(.023f,.145f,.61f,.4f,.11f);
                    Impact(.142f,334,.84f);
                    Tone(.149f,.167f,241,140,.45f,5f);
                    break;
                case "fuse":
                    Begin(.25f);
                    Impact(.006f,2045,.45f);
                    Impact(.057f,1200,.71f);
                    Tone(.059f,.15f,395,362,.24f,6f);
                    break;
                case "key":
                    Begin(.52f);
                    Friction(.002f,.212f,.38f,.45f,.13f);
                    Impact(.066f,1309,.31f);
                    Impact(.118f,965,.59f);
                    Tone(.14f,.36f,90,246,.41f,1.1f,.04f);
                    break;
                case "aim":
                    Begin(.22f);
                    Impact(.003f,1278,.29f);
                    Tone(.012f,.198f,726,740,.27f,6f);
                    break;
                case "crate":
                    Begin(.71f);
                    Impact(.015f,314,.74f);
                    Friction(.038f,.47f,.67f,.54f,.087f);
                    Tone(.07f,.35f,538,307,.11f,1.14f,.052f);
                    Impact(.448f,223,.61f);
                    Tone(.451f,.219f,112,42,.41f,4f);
                    break;
                case "lift":
                    Begin(1.64f);
                    Impact(.009f,203,.58f);
                    Tone(.074f,1.27f,82,171,.47f,.62f,.178f);
                    Tone(.263f,1.09f,210,302,.13f,.85f,.206f);
                    Note(1.062f,740,.561f);
                    break;
                case "pump":
                    Begin(.54f);
                    // A rubber piston seats, the check valve closes, then water runs past it.
                    Friction(.003f,.18f,.89f,.19f,.027f);
                    Tone(.011f,.22f,182,53,.54f,5f);
                    Impact(.089f,358,.59f);
                    Tone(.088f,.32f,116,91,.31f,5f);
                    WaterJet(.097f,.38f);
                    break;
                case "ratchet":
                    Begin(.123f);
                    Impact(.003f,1232,.78f);
                    Impact(.027f,1737,.35f);
                    break;
                case "chain":
                    Begin(.264f);
                    for(int i=0;i<4;i++)
                        Impact(.003f+.032f*i+Random(0,.012f),Random(1300f,2120f),.65f-i*.107f);
                    Tone(.015f,.22f,540,532,.081f,4f);
                    break;
                case "step":
                    Begin(.285f);
                    // Heel and toe on a damped steel deck. The quiet metal tail carries the room.
                    Friction(.002f,.108f,.86f,.24f,.024f);
                    Friction(.082f,.146f,.62f,.34f,.057f);
                    Tone(.009f,.113f,142,68,.46f,5.4f);
                    Tone(.096f,.16f,115,74,.24f,6f);
                    Tone(.014f,.243f,286,285,.048f,5f);
                    Tone(.105f,.173f,697,696,.019f,7f);
                    break;
                case "valve":
                    Begin(.237f);
                    Friction(.005f,.202f,.52f,.47f,.11f);
                    Tone(.003f,.205f,362,517,.115f,1.3f,.059f);
                    Tone(.032f,.13f,713,855,.055f,1.5f,.031f);
                    Impact(.072f,678,.39f);
                    break;
                case "hose":
                    Begin(.72f);
                    Impact(.006f,576,.83f);
                    Impact(.069f,347,.67f);
                    Tone(.073f,.18f,162,94,.37f,6f);
                    WaterJet(.074f,.585f);
                    break;
                case "lever":
                    Begin(.44f);
                    Friction(.007f,.199f,.84f,.28f,.083f);
                    Tone(.004f,.161f,270,156,.22f,1.5f,.043f);
                    Impact(.131f,311,.96f);
                    Tone(.132f,.281f,126,69,.47f,5.7f);
                    Impact(.181f,795,.34f);
                    Tone(.187f,.232f,143,148,.112f,4f);
                    break;
                case "latch":
                    Begin(.268f);
                    Impact(.006f,1610,.51f);
                    Friction(.010f,.102f,.45f,.47f,.08f);
                    Impact(.074f,620,.77f);
                    Tone(.078f,.168f,232,137,.29f,5f);
                    break;
                case "motor":
                    Begin(4.0f, true);
                    Bed(key);
                    // Fan wash and a low four-pole motor hum. All harmonics close on full cycles.
                    for (int i = 0; i < data.Length; i++)
                    {
                        double t = Turn * i / Rate;
                        double load=.83+.11*Math.Sin(1.25*t)+.06*Math.Sin(.75*t);
                        double hum=.19*Math.Sin(96*t)+.105*Math.Sin(192*t)+.036*Math.Sin(384*t);
                        double shaft=.14*Math.Sin(48*t)+.092*Math.Sin(144*t)+.036*Math.Sin(193.25*t);
                        data[i]=(float)(load*(hum+shaft)+data[i]*(.73+.26*Math.Sin(24*t)));
                    }
                    break;
                case "pipes":
                    Begin(5.2f,true);
                    Bed(key);
                    for(int i=0;i<28;i++)
                    {
                        float at=Random(.02f,5.08f),freq=Random(311,788);
                        Tone(at,.116f,freq,1.56f*freq,Random(.017f,.056f),5.5f);
                    }
                    for(int i=0;i<data.Length;i++)
                    {
                        double t=Turn*i/Rate;
                        double pulse=Math.Sin(t*10/5.2);
                        data[i]=(float)(data[i]*(.73+.17*pulse)+.037*Math.Sin(226*t)+.015*Math.Sin(448*t));
                    }
                    break;
                case "generator":
                    Begin(1.37f);
                    Rail(.012f, .72f);
                    Rail(.10f, .48f);
                    Tone(.11f, 1.2f, 44, 116, .42f, .6f, .23f);
                    Tone(.11f, 1.15f, 132, 348, .18f, .4f, .27f);
                    Tone(.21f, .89f, 286, 626, .08f, .65f, .17f);
                    break;
                case "plug":
                    Begin(.29f);
                    Burst(.013f, .044f, .7f);
                    Tone(.02f, .096f, 360, 152, .55f, 4);
                    Burst(.078f, .064f, .6f);
                    Tone(.081f, .18f, 1170, 905, .32f, 6);
                    break;
                case "fault":
                    Begin(.81f);
                    for (int i = 0; i < 2; i++)
                    {
                        Tone(.37f * i, .31f, 415, 324, .54f, 1f, .037f);
                        Tone(.37f * i, .31f, 421, 333, .28f, 1f, .037f);
                        Tone(.37f * i, .31f, 830, 648, .14f, 1f, .037f);
                    }
                    break;
                case "discovery":
                    Begin(1.60f);
                    Note(0, 587, .55f);
                    Note(.10f, 740, .73f);
                    Note(.20f, 988, .95f);
                    Note(.32f, 1175, .76f);
                    Note(.55f, 1479, 1.04f);
                    break;
                case "fastRelease":
                case "activate":
                    // Latch, sequential contactors, turbine run-up, pressure wave and release.
                    float run=key=="fastRelease"?.5f:1;
                    float atPeak=RainTrial.ImpactAt*run;
                    Begin(atPeak+2.71f);
                    Rail(.014f,.54f);
                    Impact(.078f,464,.6f);
                    Impact(.206f,730,.4f);
                    Tone(.037f,.493f,151,53,.42f,2f,.02f);
                    for(int i=0;i<RainTrial.ContactCount;i++)
                    {
                        float at=run*RainTrial.ContactAt(i);
                        Impact(at,263+i*81,.268f-.021f*i);
                        Friction(at,.22f,.33f,.54f,.115f);
                    }
                    Tone(run*.128f,run*1.27f,61,163,.38f,.04f,.22f);
                    Tone(run*.145f,run*1.242f,123,327,.21f,.01f,.43f);
                    Tone(run*.238f,run*1.13f,412,978,.091f,.1f,.53f);
                    Tone(run*.563f,run*.82f,479,979,.084f,.12f,.47f);
                    Friction(run*.891f,run*.49f,.31f,.68f,.18f);
                    Impact(atPeak+.001f,202,.78f);
                    Burst(atPeak+.026f,.84f,.49f);
                    Tone(atPeak+.009f,1.48f,147,36,.67f,3.8f,.011f);
                    Tone(atPeak+.016f,1.31f,225,78,.31f,3.6f,.03f);
                    Tone(atPeak+.037f,2.59f,89,55,.38f,2.9f,.145f);
                    Friction(atPeak+.023f,2.23f,.94f,.38f,.053f);
                    Friction(atPeak+.085f,1.64f,.42f,.74f,.25f);
                    Tone(atPeak+.068f,1.93f,493,494,.147f,3f,.074f);
                    Tone(atPeak+.146f,2.05f,739,742,.10f,3f,.121f);
                    Tone(atPeak+.263f,2.32f,988,986,.082f,3.9f,.189f);
                    Tone(atPeak+.346f,1.97f,1480,1476,.037f,4.52f,.154f);
                    break;
                case "city":
                    Begin(12.4f, true);
                    Bed(key);
                    // Vehicles approach, then recede with a small downward pitch shift.
                    for (int i = 0; i < 7; i++)
                    {
                        float at = Random(-1f, 11f), f = Random(85, 145);
                        for (int h = 1; h <= 3; h++)
                            Tone(at, 2.45f, f * h, f * .79f * h, .09f / h, .6f, .84f);
                    }
                    break;
                case "track":
                    Begin(5.92f, true);
                    Bed(key);
                    for (float t = .19f; t < 5.92f; t += .74f)
                    {
                        Rail(t, 1f);
                        Rail(t + .108f, .7f);
                    }
                    Tone(.42f, 3.8f, 348, 375, .06f, .27f, .6f);
                    Tone(1.3f, 1.1f, 1440, 1491, .035f, 1f, .4f);
                    break;
                case "bell":
                    Begin(2.1f);
                    for (float t = .01f; t < .45f; t += .34f)
                    {
                        Tone(t, 1.6f, 826, 826, .65f, 6);
                        Tone(t, 1.3f, 835, 835, .27f, 6);
                        Tone(t, .93f, 1732, 1732, .28f, 6);
                        Tone(t, .39f, 3011, 3011, .18f, 6);
                        Burst(t, .023f, .23f);
                    }
                    break;
                case "birds":
                    Begin(1.25f);
                    Chirp(.01f, .14f, 2230, 3310);
                    Chirp(.19f, .068f, 2770, 2310);
                    Chirp(.32f, .097f, 2190, 3260);
                    Chirp(.61f, .12f, 2480, 3340);
                    Chirp(.78f, .09f, 2930, 2570);
                    Chirp(.89f, .16f, 2860, 1810);
                    break;
                case "horn":
                    Begin(1.1f);
                    foreach (float t in new[] { .01f, .32f })
                    {
                        float d = t < .2f ? .16f : .45f;
                        Tone(t, d, 389, 381, .55f, .4f, .04f);
                        Tone(t, d, 493, 482, .45f, .4f, .04f);
                        Tone(t, d, 778, 762, .25f, .4f, .04f);
                    }
                    break;
                case "rain":
                    Begin(7.23f, true);
                    Bed(key);
                    for (int i = 0; i < 740; i++)
                    {
                        float t = Random(-.04f, 7.48f);
                        Burst(t, Random(.01f, .053f), Random(.09f, .45f));
                        float f = Random(440, 2900);
                        Tone(t, .032f, f, f * 1.27f, Random(.04f, .17f), 5, .001f);
                    }
                    break;
                case "wind":
                    Begin(11.9f, true);
                    Bed(key);
                    Tone(1.2f, 4.5f, 361, 404, .042f, 1, 1.1f);
                    Tone(7.2f, 3.3f, 521, 452, .028f, 1, .88f);
                    break;
                case "snow":
                    Begin(9.71f, true);
                    Bed(key);
                    for (int i = 0; i < 32; i++)
                    {
                        float f = Random(1500f, 4200f);
                        Tone(Random(0f, 9.71f), .38f, f, f * 1.01f, Random(.015f, .055f), 3f, .028f);
                    }
                    break;
                case "flood":
                    Begin(8.13f, true);
                    Bed(key);
                    for (int i = 0; i < 240; i++)
                    {
                        float f = Random(180, 970);
                        Tone(Random(-.11f, 8.38f), Random(.04f, .18f), f, f * 2.6f, Random(.03f, .22f), 5);
                    }
                    break;
                case "storm":
                    Begin(10.47f, true);
                    Bed(key);
                    break;
                case "thunder":
                    Begin(4.8f);
                    Bed(key);
                    Burst(.105f, .18f, .62f);
                    Burst(.183f, .14f, .4f);
                    Burst(.43f, .31f, .22f);
                    break;
                case "tornado":
                    Begin(8.64f, true);
                    Bed(key);
                    for (float t = 0; t < 8.5f; t += 1.08f)
                    {
                        Tone(t, .92f, 123, 61, .24f, .9f, .25f);
                        Tone(t + .1f, .77f, 321, 249, .075f, .8f, .22f);
                        Burst(t + Random(.05f, .65f), .047f, .25f);
                    }
                    break;
                case "press":
                    Begin(.115f);
                    Burst(0, .026f, .53f);
                    Tone(0, .082f, 1060, 738, .43f, 6, .001f);
                    Tone(.019f, .06f, 280, 242, .31f, 4);
                    break;
                case "grab":
                    Begin(.21f);
                    Burst(0, .045f, .21f);
                    Tone(0, .18f, 246, 594, .61f, 4);
                    break;
                case "drop":
                    Begin(.24f);
                    Tone(0, .19f, 327, 107, .63f, 4);
                    Burst(.06f, .044f, .43f);
                    break;
                case "refill":
                    Begin(.99f);
                    for (int i = 0; i < 32; i++)
                    {
                        float f = Random(210, 530) + i * 19;
                        Tone(i * .019f, .1f, f, 2.2f * f, Random(.11f, .34f), 3);
                    }
                    Note(.48f, 659, .35f);
                    Note(.61f, 880, .37f);
                    break;
                case "travel":
                    Begin(.74f);
                    Bed(key);
                    Tone(0, .67f, 230, 776, .13f, 1, .22f);
                    break;
                case "error":
                    Begin(.47f);
                    Tone(0, .2f, 277, 261, .59f, 2);
                    Tone(.15f, .31f, 196, 146, .63f, 2);
                    break;
                case "start":
                    Begin(.94f);
                    Note(0, 440, .47f);
                    Note(.13f, 587, .53f);
                    Note(.26f, 740, .65f);
                    break;
                case "success":
                    Begin(.84f);
                    Note(0, 587, .45f);
                    Note(.11f, 880, .45f);
                    Note(.23f, 1175, .59f);
                    break;
                case "win":
                    Begin(2.4f);
                    Note(0, 294, .91f);
                    Note(.14f, 440, .78f);
                    Note(.28f, 587, .81f);
                    Note(.42f, 740, .67f);
                    Note(.7f, 880, 1.2f);
                    Note(.84f, 1175, 1.55f);
                    Note(.84f, 294, 1.55f);
                    break;
                default: throw new ArgumentOutOfRangeException(nameof(key));
            }
            return Finish();
        }

        void Begin(float duration, bool repeat = false)
        {
            loop = repeat;
            length = (int)(duration * Rate);
            data = new float[length + (repeat ? Seam : 0)];
        }

        float Noise()
        {
            seed ^= seed << 13;
            seed ^= seed >> 17;
            seed ^= seed << 5;
            return (seed >> 8) * (2f / 16777216f) - 1f;
        }

        float Random(float a, float b) => a + (b - a) * (.5f + .5f * Noise());

        // Sum bands from cascaded filters. Slow modulation moves the gusts and rolling thunder.
        void Bed(string key)
        {
            float sway = 0, crest = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate;
                if ((i & 63) == 0)
                {
                    sway = (float)(.63 + .24 * Math.Sin(t * 1.84) + .13 * Math.Sin(t * 3.08));
                    crest = (float)(.67 + .33 * Math.Sin(t * Turn / 1.08));
                }
                float n = Noise();
                air += .45f * (n - air);
                body += .15f * (air - body);
                low += .044f * (body - low);
                sub += .018f * (low - sub);
                float rumble = 6f * (low - sub), wash = 2.2f * (body - low), hiss = air - body;
                data[i] = key switch
                {
                    "motor" => .40f * rumble + .22f * wash + .12f * hiss,
                    "pipes" => (.23f+.31f*sway)*(.58f*wash+.31f*hiss+.24f*rumble),
                    "city" => (.57f + sway * .43f) * (.48f * rumble + .38f * wash + .17f * hiss),
                    "track" => .39f * rumble + .36f * wash + .14f * hiss + .04f * n,
                    "rain" => (.79f + .21f * sway) * (.3f * wash + .54f * hiss + .19f * n),
                    "wind" => sway * (.75f * rumble + .34f * wash + .13f * hiss),
                    "snow" => (.64f + .36f * sway) * (.32f * wash + .28f * hiss + .14f * rumble),
                    "flood" => (.52f + .48f * sway) * (.57f * wash + .45f * rumble + .25f * hiss),
                    "storm" => sway * sway * (rumble + .37f * sub + .08f * wash),
                    "thunder" => t < .1f ? 0f : (float)Math.Exp(-.79f * (t - .1f)) *
                        (.46f + crest) * (rumble + 1.1f * sub + .21f * wash),
                    "tornado" => (.28f + crest) * (.81f * rumble + .43f * wash + .2f * hiss),
                    "travel" => (float)Math.Sin(Turn * .5 * t / .74) * (.39f * wash + .25f * hiss),
                    _ => 0
                };
            }
        }

        void Tone(float at, float seconds, float from, float to, float volume, float decay, float attack = .003f)
        {
            int start = (int)(at * Rate);
            int count = (int)(seconds * Rate);
            double phase = 0, step = Turn * from / Rate, delta = Turn * (to - from) / (Rate * count);
            float gain = volume, fall = (float)Math.Exp(-decay / count);
            float rise = 1f / (attack * Rate);
            float release = 1f / Math.Min(count / 3, Rate * Math.Max(attack, .018f));
            for (int i = 0; i < count && start + i < data.Length; i++)
            {
                float env = Math.Min(1f, Math.Min(i * rise, (count - i) * release));
                if (start + i >= 0) data[start + i] += (float)Math.Sin(phase) * env * gain;
                phase += step;
                step += delta;
                gain *= fall;
            }
        }

        void Burst(float at, float seconds, float volume)
        {
            int start = (int)(at * Rate), count = (int)(seconds * Rate);
            float signal = 0;
            for (int i = 0; i < count && start + i < data.Length; i++)
            {
                signal += .58f * (Noise() - signal);
                float env = 1f - (float)i / count;
                if (start + i >= 0) data[start + i] += signal * volume * env * env * Math.Min(1f, i / 12f);
            }
        }

        // Brief, inharmonic modes of a metal impact, with a much faster contact transient.
        void Impact(float at, float f, float volume)
        {
            Burst(at,.033f,.91f*volume);
            Tone(at,.114f,f,f*.985f,.41f*volume,6.6f,.001f);
            Tone(at,.085f,1.71f*f,1.71f*f,.21f*volume,6f,.001f);
            Tone(at,.055f,2.39f*f,2.39f*f,.16f*volume,5f,.001f);
        }

        void Friction(float at,float duration,float gain,float fast,float slow)
        {
            int begin=(int)(at*Rate), length=(int)(duration*Rate);
            float high=0, lowPass=0;
            for(int i=0;i<length && begin+i<data.Length;i++)
            {
                high+=fast*(Noise()-high);
                lowPass+=slow*(high-lowPass);
                float t=(float)i/length;
                float env=Math.Min(1f,18f*t)*(1-t)*(1-t);
                data[begin+i]+=(high-lowPass)*env*gain;
            }
        }

        void WaterJet(float at,float duration)
        {
            Friction(at,duration,.82f,.42f,.075f);
            Friction(at,duration*.72f,.42f,.79f,.45f);
            for(int i=0;i<13;i++)
            {
                float f=Random(231,863);
                Tone(at+Random(.014f,duration*.81f),.082f,f,f*1.95f,Random(.05f,.17f),4.7f);
            }
        }

        void Rail(float t, float v)
        {
            Burst(t, .087f, .85f * v);
            Tone(t, .16f, 171, 130, .72f * v, 6f);
            Tone(t, .11f, 735, 704, .29f * v, 6f);
            Tone(t, .14f, 2155, 2144, .11f * v, 5f);
        }

        void Note(float at, float f, float duration)
        {
            Tone(at, duration, f, f, .62f, 4);
            Tone(at, duration, f * 2.01f, f * 2f, .17f, 8);
            Tone(at, duration, f * 3f, f * 3f, .08f, 11);
        }

        void Chirp(float at, float d, float f0, float f1)
        {
            Tone(at, d, f0, f1, .65f, .7f, .021f);
            Tone(at, d, f0 * 2, f1 * 2, .13f, 1f, .021f);
            Tone(at + .048f, d, f0, f1, .09f, .7f, .021f);
        }

        float[] Finish()
        {
            if (loop)
            {
                // Use the overrun in a quarter-second, equal-power seam instead of a hard wrap.
                for (int i = 0; i < Seam; i++)
                {
                    double p = Turn * .25 * i / Seam;
                    data[i] = (float)(data[i] * Math.Sin(p) + data[length + i] * Math.Cos(p));
                }
                Array.Resize(ref data, length);
            }
            else
            {
                for (int i = 0; i < 96; i++)
                {
                    data[i] *= i / 96f;
                    data[length - i - 1] *= i / 96f;
                }
            }

            float peak = .001f;
            double power = 0;
            foreach (float sample in data)
            {
                peak = Math.Max(peak, Math.Abs(sample));
                power += sample * sample;
            }
            float gain = .78f / peak;
            if (loop) gain = Math.Min(gain, .14f / (float)Math.Sqrt(power / length));
            for (int i = 0; i < length; i++) data[i] *= gain;
            return data;
        }
    }
}
