using UnityEngine;

namespace Tempest
{
    /// <summary>Four mechanical instruments connected to the climate plant's supply and return lines.</summary>
    public sealed class ClimateLab : MonoBehaviour
    {
        const int Ink = 0x0C1726, Seal = 0x152739, Iron = 0x223A50, Blue = 0x35526B,
            Slate = 0x536E84, Alloy = 0x849EB1, Steel = 0xB1C6D3, White = 0xE2F0F6,
            Copper = 0xB66732, Gold = 0xEE9222, Yellow = 0xFFBD34, Pale = 0xFFDF80,
            Fire = 0xFF622C, Ice = 0x6CE8FF, Teal = 0x168DAB, Aqua = 0x1AC8E2,
            Glass = 0x256181, Mint = 0x96FFF7, Sea = 0x086785, Fog = 0xA6CADF;
        const float Heat = -1.09f, Water = -.38f, Mist = .39f, Air = 1.10f;
        static readonly Vector3 X = Vector3.right, Y = Vector3.up, Z = Vector3.forward;
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Vector3 Ray(float degrees) => Quaternion.AngleAxis(degrees, Z) * Y;

        Forge f;
        Transform slide, level, wheel, waterLine, billow, pull, rotor, lever, piston, droplet;
        UnityEngine.UI.Text dialReading;
        int previousHumidity=-1;
        float showUntil;
        readonly Transform[] chain = new Transform[5];
        float age, speed, angle;

        public void Build()
        {
            if (f != null) return;
            f = new Forge(transform);
            Manifold();
            Base(Heat, Fire);
            Base(Water, Aqua);
            Base(Mist, Ice);
            Base(Air, Yellow);
            Thermostat();
            Hydrator();
            Condenser();
            Blower();
            f.Finish();
            Tick(0, .6f, .5f, .3f, .15f);
        }

        public void Tick(float dt, float temp, float humidity, float cloud, float wind, int percentage=-1, bool turning=false)
        {
            age += dt;
            slide.localPosition = V(Heat, 1.02f + .62f * temp, -.16f);
            level.localScale = V(1, .02f + .62f * (1 - temp), 1);
            wheel.localRotation = Quaternion.AngleAxis((.5f-humidity)*RainTrial.HumiditySweep, Z);
            waterLine.localScale = V(1, .016f + .74f * humidity, 1);
            // Keep the exact, sensor-rounded setting in view while the wheel turns.
            // This plate is fixed to the axle, so the digits always stay upright.
            if(turning)showUntil=age+1.25f;
            bool show=percentage>=0 && age<showUntil;
            if(dialReading.enabled!=show)
            {
                dialReading.enabled=show;
                droplet.gameObject.SetActive(!show);
            }
            if(show && percentage!=previousHumidity)
            {
                dialReading.text=percentage+"%";
                previousHumidity=percentage;
            }

            pull.localPosition = V(Mist, 1.7f - .62f * cloud, -.24f);
            // Four interlocking links unroll at a time from the chain hoist.
            for (int i = 0; i < chain.Length; ++i)
            {
                float extension = Mathf.Clamp01(1 + 4 * cloud - i);
                bool visible = extension > .001f;
                if (chain[i].gameObject.activeSelf != visible) chain[i].gameObject.SetActive(visible);
                if (visible) chain[i].localScale = V(1, extension, 1);
            }
            float radius = .61f + .39f * cloud;
            billow.localScale = V(radius, .08f + cloud * (.91f + .025f * Mathf.Sin(age * 1.9f)), radius);
            billow.localRotation = Quaternion.AngleAxis(age * 16f + Mathf.Sin(age * .8f) * 12f, Y);

            lever.localPosition = V(Air, 1.04f + .56f * wind, -.22f);
            piston.localScale = V(1, .15f + .56f * wind, 1);
            speed = Mathf.MoveTowards(speed, wind, dt * (wind > speed ? .91f : .52f));
            angle = Mathf.Repeat(angle - dt * speed * 576, 360);
            rotor.localRotation = Quaternion.AngleAxis(angle, Z);
        }

        void OnDestroy() => f?.Dispose();

        void Tube(float x, float bottom, float top, float z, float r, int color, int sides = 16)
            => f.Rod(V(x, bottom, z), V(x, top, z), r, color, false, sides);

        void Disc(Vector3 center, float radius, float thickness, int color, int sides = 36)
            => f.Rod(center + Z * (.5f * thickness), center - Z * (.5f * thickness), radius, color, false, sides);

        void Bolt(Vector3 p, float r = .012f)
        {
            Disc(p, r * 1.3f, .008f, Ink, 8);
            Disc(p - Z * .006f, r, .011f, Alloy, 6);
        }

        void Flange(Vector3 p, float radius, int count)
        {
            for (int k = 0; k < count; ++k)
                Bolt(p + Ray((k + .5f) * 360 / count) * radius);
        }

        void Grille(Vector3 p, float w, int count)
        {
            f.Box(p, V(w + .034f, count * .027f + .034f, .018f), Slate);
            f.Box(p - Z * .011f, V(w, count * .027f, .015f), Ink);
            for (int k = 0; k < count; ++k)
                f.Box(p - Z * .022f + Y * ((k + .5f - .5f * count) * .027f),
                    V(w, .013f, .03f), Blue, false, Quaternion.AngleAxis(20, X));
        }

        void Manifold()
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 1.53f;
                f.Box(V(x, 1.53f, .97f), V(.14f, 3.06f, .2f), Iron);
                f.Box(V(x, 1.53f, .86f), V(.086f, 3.06f, .026f), Slate);
                f.Box(V(x, .12f, .97f), V(.23f, .24f, .34f), Blue);
                Tube(x, 0, 2.82f, .64f, .052f, Steel);
                for (int i = 0; i < 6; ++i)
                {
                    float y = .37f + i * .46f;
                    Tube(x, y, y + .073f, .64f, .067f, Iron);
                    f.Box(V(x, y + .035f, .77f), V(.06f, .045f, .22f), Ink);
                }
            }
            f.Box(V(0, 3.04f, .94f), V(3.21f, .19f, .24f), Iron);
            f.Box(V(0, 2.95f, .81f), V(3.21f, .027f, .06f), Alloy);
            for (int i = 0; i < 3; ++i)
            {
                float y = i == 0 ? .39f : i == 1 ? 2.55f : 2.81f;
                float r = i == 1 ? .055f : .086f;
                f.Rod(V(-1.54f, y, .64f), V(1.54f, y, .64f), r, i == 1 ? Copper : Slate);
                for (int j = -2; j <= 2; ++j)
                {
                    Vector3 p = V(j * .76f, y, .64f);
                    f.Rod(p - X * .062f, p + X * .062f, r + .02f, Iron);
                    f.Rod(p - X * .019f, p + X * .019f, r + .024f, i == 1 ? Gold : Alloy);
                }
            }
            // Split each supply line into a jacketed riser and a thin pilot tube.
            foreach (float x in new[] { Heat, Water, Mist, Air })
            {
                Tube(x, .39f, 2.81f, .64f, .074f, Blue);
                Tube(x + .19f, .46f, 2.55f, .64f, .033f, Copper, 12);
                Tube(x, 1.71f, 2.35f, .27f, .081f, Alloy);
                f.Rod(V(x, 2.35f, .27f), V(x, 2.35f, .64f), .082f, Alloy);
                f.Ball(V(x, 2.35f, .27f), Vector3.one * .166f, Alloy);
                f.Rod(V(x, 2.35f, .39f), V(x, 2.35f, .46f), .099f, Seal);
                Tube(x, 2.10f, 2.24f, .27f, .106f, Iron);
                Tube(x, 2.16f, 2.19f, .27f, .11f, Yellow);
                f.Box(V(x, 2.95f, .66f), V(.52f, .063f, .19f), Seal);
                f.Box(V(x, 2.915f, .631f), V(.45f, .014f, .118f), White, true);
            }
        }

        void Base(float x, int port)
        {
            f.Box(V(x, .066f, .27f), V(.664f, .132f, .87f), Ink);
            f.Box(V(x, .144f, .27f), V(.632f, .075f, .823f), Slate);
            f.Box(V(x, .422f, .263f), V(.542f, .534f, .613f), Iron);
            f.Box(V(x, .413f, -.052f), V(.484f, .414f, .035f), Blue);
            Grille(V(x, .386f, -.076f), .328f, 7);
            for (int s = -1; s <= 1; s += 2)
            {
                float px = x + s * .271f;
                Tube(px, .178f, .67f, .007f, .034f, Alloy, 10);
                Tube(px, .19f, .25f, .007f, .046f, Seal, 10);
                Tube(px, .57f, .67f, .007f, .046f, Seal, 10);
                Bolt(V(x + s * .21f, .584f, -.072f));
                Bolt(V(x + s * .21f, .247f, -.072f));
            }
            f.Box(V(x, .668f, .247f), V(.611f, .079f, .683f), Ink);
            f.Box(V(x, .719f, .247f), V(.581f, .052f, .644f), Alloy);
            f.Box(V(x, .668f, -.099f), V(.339f, .02f, .012f), port, true);
            for (int i = 0; i < 5; ++i)
                f.Box(V(x - .08f + .04f * i, .557f, -.074f), V(.022f, .04f, .01f),
                    Yellow, false, Quaternion.AngleAxis(-28f, Z));
        }

        void Thermostat()
        {
            f.Box(V(Heat, 1.335f, .254f), V(.572f, 1.197f, .502f), Iron);
            f.Box(V(Heat, 1.338f, .014f), V(.533f, 1.098f, .08f), Alloy);
            f.Box(V(Heat, 1.336f, -.026f), V(.48f, 1.04f, .031f), Ink);
            Grille(V(Heat, 1.89f, -.002f), .37f, 2);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = Heat + s * .279f;
                Tube(x, .737f, 1.926f, .057f, .04f, s < 0 ? Copper : Teal);
                for (int i = 0; i < 4; ++i)
                {
                    float y = .775f + .353f * i;
                    Tube(x, y, y + .056f, .057f, .051f, Seal);
                    Bolt(V(Heat + s * .241f, i == 0 ? .813f : i == 1 ? 1.12f : i == 2 ? 1.55f : 1.844f, -.028f));
                }
                Tube(Heat + s * .055f, .935f, 1.72f, -.083f, .013f, Steel, 12);
            }
            f.Box(V(Heat, .95f, -.07f), V(.193f, .065f, .116f), Slate);
            f.Box(V(Heat, 1.713f, -.07f), V(.193f, .065f, .116f), Slate);
            Tube(Heat, .955f, 1.71f, -.072f, .023f, Blue, 10);
            for (int i = 0; i < 18; ++i)
                Tube(Heat, .973f + i * .041f, .984f + i * .041f, -.072f, .026f, Ink, 8);

            // A shutter reveals the graduated mercury column as the grip rises.
            float glass = Heat + .167f;
            f.Box(V(glass, 1.326f, -.053f), V(.099f, .814f, .027f), Glass);
            int[] tint = { 0x24B6FF, 0x32C7FE, 0x4DDDF6, 0x85EFF2, 0xDAF6D6,
                0xFFE880, 0xFFBF43, 0xFF8F2B, 0xFF632B, 0xFF4431 };
            for (int i = 0; i < 10; ++i)
                f.Box(V(glass, 1.051f + i * .062f, -.071f), V(.058f, .062f, .012f), tint[i], true);
            f.Ball(V(glass, .975f, -.072f), V(.105f, .105f, .068f), Aqua, true);
            f.Ball(V(glass + .014f, .99f, -.104f), V(.028f, .021f, .008f), White, true);
            f.Box(V(glass, 1.011f, -.07f), V(.055f, .03f, .018f), Aqua, true);
            var mask = f.Part("Thermometer shutter", V(glass, 1.66f, -.08f));
            level = mask.Root;
            mask.Box(-.5f * Y, V(.059f, 1, .004f), 0x29465B);
            for (int s = -1; s <= 1; s += 2)
                Tube(glass + s * .036f, 1.002f, 1.66f, -.079f, .006f, s < 0 ? Slate : Steel, 8);
            f.Box(V(glass + .018f, 1.33f, -.085f), V(.004f, .581f, .002f), Fog, true);
            for (int i = 0; i <= 20; ++i)
            {
                float w = i % 4 == 0 ? .114f : i % 2 == 0 ? .071f : .042f;
                f.Box(V(Heat - .088f - w * .5f, 1.02f + i * .031f, -.049f),
                    V(w, i % 4 == 0 ? .009f : .005f, .012f), i % 4 == 0 ? White : Alloy, true);
            }
            Vector3 hot = V(Heat, 1.79f, -.055f), cold = V(Heat, .88f, -.055f);
            f.Box(hot, V(.068f, .014f, .015f), Fire, true);
            f.Box(hot, V(.014f, .068f, .015f), Fire, true);
            f.Box(cold, V(.068f, .014f, .015f), Ice, true);

            var g = f.Part("Thermal carriage", V(Heat, 1.33f, -.16f),RainTrial.Heat);
            slide = g.Root;
            g.Box(V(0, 0, .068f), V(.167f, .088f, .073f), Gold);
            g.Box(V(.112f, 0, .055f), V(.19f, .014f, .016f), Yellow, true);
            g.Rod(-X * .15f, X * .15f, .033f, Yellow);
            g.Rod(-X * .093f, X * .093f, .035f, Ink);
            for (int i = -4; i <= 4; ++i)
                g.Rod(X * (i * .02f - .004f), X * (i * .02f + .004f), .036f, Blue, false, 12);
            for (int s = -1; s <= 1; s += 2)
                g.Rod(X * (s * .134f), X * (s * .157f), .044f, Pale);
        }

        void Hydrator()
        {
            const float z = .234f;
            Tube(Water, .742f, 1.819f, z, .252f, Blue, 32);
            f.Ball(V(Water, 1.779f, z), V(.508f, .342f, .51f), Teal);
            for (int i = 0; i < 2; ++i)
            {
                float y = .79f + .967f * i;
                Tube(Water, y - .044f, y + .045f, z, .289f, Iron, 32);
                Tube(Water, y - .012f, y + .013f, z, .292f, Alloy, 32);
                Tube(Water, y + (i == 0 ? .045f : -.058f), y + (i == 0 ? .058f : -.045f), z, .263f, Aqua, 32);
            }
            var fill = f.Part("Reservoir level", V(Water, .891f, z));
            waterLine = fill.Root;
            for (int s = -1; s <= 1; s += 2)
            {
                float dx = .258f * s;
                Tube(Water + dx, .81f, 1.748f, z, .038f, Glass, 12);
                fill.Rod(X * dx, X * dx + Y, .041f, Aqua, true, 12);
                Tube(Water + dx + .015f, .87f, 1.662f, z - .039f, .004f, White, 6);
                Tube(Water + dx, .816f, .884f, z, .051f, Steel);
                Tube(Water + dx, 1.655f, 1.728f, z, .051f, Steel);
            }
            f.Box(V(Water, .929f, -.012f), V(.24f, .105f, .064f), Ink);
            for (int i = 0; i < 7; ++i)
                f.Box(V(Water - .09f + .03f * i, .929f, -.047f), V(.015f, .049f, .011f), Teal, true);

            Vector3 centre = V(Water, 1.36f, -.18f);
            Disc(centre + Z * .163f, .292f, .136f, Iron, 48);
            Disc(centre + Z * .089f, .278f, .024f, Alloy, 48);
            Disc(centre + Z * .074f, .253f, .015f, Ink, 48);
            Flange(centre + Z * .076f, .264f, 12);
            f.Ring(centre + Z * .066f, Z, .232f, .007f, Aqua, true);
            // Overlapping diaphragm vanes sweep inwards towards the spindle.
            for (int i = 0; i < 12; ++i)
            {
                float a = i * 30;
                Vector3 p = centre + Z * (.065f - .0003f * i);
                f.Quad(p + Ray(a + 30) * .224f, p + Ray(a) * .224f,
                    p + Ray(a + 53) * .055f, p + Ray(a + 83) * .055f, i % 2 == 0 ? Sea : Glass);
            }
            for(int i=0;i<=20;i++)
            {
                Vector3 v=Ray((.5f-i/20f)*RainTrial.HumiditySweep);
                Vector3 face=centre+Z*.044f;
                bool end=i==0 || i==20;
                f.Rod(face+v*.235f,face+v*(end?.27f:i%2==0?.256f:.246f),
                    end?.008f:.004f,end?Yellow:i%2==0?Ice:Teal,true,6);
            }
            var dial = f.Part("Iris handwheel", centre,RainTrial.Moisture);
            wheel = dial.Root;
            dial.Ring(Vector3.zero, Z, .195f, .022f, Aqua, false, 48);
            dial.Ring(-Z * .019f, Z, .195f, .005f, Ice, true, 48);
            for (int i = 0; i < 6; ++i)
            {
                Vector3 v = Ray(i * 60);
                dial.Rod(.047f * v, .194f * v, .018f, Teal, false, 10);
                dial.Rod(.153f * v, .19f * v, .025f, Iron, false, 10);
                dial.Rod(.161f * v, .179f * v, .026f, i == 0 ? Yellow : Steel, false, 10);
            }
            dial.Box(V(0, .194f, -.002f), V(.044f, .052f, .058f), Gold);
            dial.Box(V(0, .194f, -.033f), V(.025f, .047f, .006f), Pale, true);
            // The spindle and rim are both valid contact surfaces.
            dial.Pane(new Vector3(0,0,-.033f),new Vector3(.105f,.105f,.035f));
            Disc(centre + Z * .018f, .077f, .094f, Steel, 8);
            Disc(centre - Z * .034f, .06f, .016f, Sea);
            var emblem=f.Part("Idle water drop",centre-Z*.046f-Y*.01f);
            droplet=emblem.Root;
            emblem.Ball(Vector3.zero, V(.053f, .05f, .019f), Mint, true);
            emblem.Quad(-.026f*X,Y*.048f-.003f*X,Y*.048f+.003f*X,.026f*X,Mint,true);
            dialReading=f.Label("",centre-Z*.047f,.039f,White);
            dialReading.name="Humidity on spindle";
            // Mark the sign as well as the two hard stops.
            for(int sign=-1;sign<=1;sign+=2)
            {
                var p=centre+V(sign*.061f,-.262f,.019f);
                f.Box(p,V(.041f,.009f,.009f),Ice,true);
                if(sign>0)f.Box(p,V(.009f,.04f,.008f),Ice,true);
            }
        }

        void Condenser()
        {
            const float z = .241f;
            Vector3 foot = V(Mist, .884f, z);
            Tube(Mist, .743f, .872f, z, .301f, Blue, 32);
            Tube(Mist, .791f, .836f, z, .308f, Steel, 32);
            Tube(Mist, .87f, .884f, z, .25f, Ice, 32);
            Tube(Mist, 1.751f, 1.884f, z, .298f, Iron, 32);
            Tube(Mist, 1.786f, 1.848f, z, .306f, Alloy, 32);
            f.Ball(V(Mist, 1.861f, z), V(.55f, .194f, .55f), Blue);
            // The dark curved liner and narrow bands of reflected light suggest
            // the tube without adding a sorted transparency pass on the headset.
            Vector3 Rim(float degrees) => foot + Quaternion.AngleAxis(degrees, Y) * (.261f * Z);
            for (int i = -10; i < 10; ++i)
            {
                Vector3 a = Rim(i * 11), b = Rim((i + 1) * 11);
                f.Quad(a, a + .874f * Y, b + .874f * Y, b, i % 2 == 0 ? 0x17475F : 0x194B64);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 post = Rim(105 * s);
                Tube(post.x, .839f, 1.788f, post.z, .024f, Slate);
                Tube(post.x, .865f, .957f, post.z, .033f, Iron);
                Tube(post.x, 1.678f, 1.791f, post.z, .033f, Iron);
                Vector3 shine = Rim(s == 1 ? 117 : -139);
                f.Box(shine + .447f * Y, V(.009f, .735f, .006f), Ice, true);
                f.Box(shine + .624f * Y - .016f * X, V(.004f, .226f, .006f), White, true);
            }
            for (int i = 0; i < 2; ++i)
                f.Ring(foot + Y * (.028f + .808f * i), Y, .257f, .007f, Ice, true, 32);

            var fog = f.Part("Condensed vapour", foot,SurfaceId.None);
            billow = fog.Root;
            fog.Ball(V(0, .246f, 0), V(.433f, .468f, .425f), Fog);
            for (int i = 0; i < 8; ++i)
            {
                Vector3 p = Quaternion.AngleAxis(i * 137f, Y) * X * (.104f - .005f * i);
                fog.Ball(p + Y * (.191f + i * .071f), V(.248f, .265f, .252f),
                    i < 3 ? 0xA6CBDA : i < 5 ? 0xC6E2F0 : White);
            }
            fog.Ball(V(-.055f, .72f, .013f), V(.258f, .267f, .255f), 0xF5FCFF);
            f.Box(V(Mist, 1.934f, .009f), V(.112f, .097f, .554f), Steel);
            f.Box(V(Mist, 1.963f, -.221f), V(.165f, .11f, .136f), Ink);
            Disc(V(Mist, 1.96f, -.294f), .047f, .017f, Gold, 12);
            Bolt(V(Mist, 1.96f, -.306f), .014f);

            var g = f.Part("Hoist pull", V(Mist, 1.70f, -.24f),RainTrial.Mist);
            pull = g.Root;
            g.Rod(-X * .118f, X * .118f, .024f, Yellow);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 end = X * (s * .108f);
                g.Rod(end, Y * .087f + X * (.024f * s), .015f, Gold, false, 10);
                g.Rod(X * (s * .10f), X * (s * .126f), .029f, Seal, false, 10);
            }
            g.Rod(.073f * Y, .095f * Y, .035f, Ink, false, 8);
            for (int i = -3; i <= 3; ++i)
                g.Rod(X * (.024f * i - .003f), X * (.024f * i + .003f), .025f, Copper, false, 12);
            for (int i = 0; i < chain.Length; ++i)
            {
                var bank = g.Part("Chain", Y * (.09f + i * .155f));
                chain[i] = bank.Root;
                for (int j = 0; j < 4; ++j)
                    bank.Ring(Y * (.03875f * (j + .5f)), Quaternion.AngleAxis(j % 2 == 0 ? -42 : 48, Y) * Z,
                        .021f, .0045f, j % 2 == 0 ? Steel : Slate, false, 10);
            }
        }

        void Blower()
        {
            Vector3 c = V(Air, 1.543f, .074f);
            f.Box(V(Air, 1.019f, .309f), V(.469f, .563f, .403f), Blue);
            Grille(V(Air, 1.029f, .105f), .338f, 8);
            f.Box(V(Air, 1.094f, .323f), V(.552f, .07f, .435f), Alloy);
            Disc(c + Z * .257f, .331f, .31f, Slate, 48);
            Disc(c + Z * .128f, .346f, .084f, Iron, 48);
            Disc(c + Z * .083f, .301f, .02f, Ink, 48);
            f.Ring(c + Z * .054f, Z, .323f, .037f, Alloy, false, 48);
            f.Ring(c + Z * .023f, Z, .317f, .011f, Iron, false, 48);
            f.Ring(c + Z * .016f, Z, .294f, .006f, Yellow, true, 48);
            Flange(c + Z * .014f, .333f, 12);

            var impeller = f.Part("Variable speed impeller", c + Z * .041f);
            rotor = impeller.Root;
            // Each blade sweeps backwards and twists from its root to the tip.
            for (int b = 0; b < 7; ++b)
            {
                Vector3 Edge(float t, float side)
                {
                    float a = b * (360f / 7f) - 27 * t * t + side * (18 - 6 * t);
                    return Ray(a) * (.049f + t * .234f) + Z * (side * (.018f - t * .012f));
                }
                for (int j = 0; j < 7; ++j)
                {
                    float t = j / 7f, u = (j + 1) / 7f;
                    impeller.Quad(Edge(t, 1), Edge(u, 1), Edge(u, -.62f), Edge(t, -.62f),
                        j == 6 ? Yellow : Steel);
                    impeller.Quad(Edge(t, -.62f), Edge(u, -.62f), Edge(u, -1), Edge(t, -1), Slate);
                }
            }
            impeller.Rod(-Z * .043f, Z * .025f, .081f, Blue);
            impeller.Rod(-Z * .053f, -Z * .041f, .057f, Gold, false, 8);
            impeller.Rod(-Z * .061f, -Z * .054f, .032f, Ink, false, 6);
            for (int i = 0; i < 6; ++i)
                f.Rod(c + Ray(60 * i) * .083f - Z * .01f,
                    c + Ray(60 * i) * .316f + Z * .01f, .007f, Iron, false, 8);
            for (int i = 0; i < 3; ++i)
                f.Ring(c - Z * .009f, Z, .09f + .068f * i, .005f, Iron, false, 40);

            // A telescoping ram and keyed guide keep the throttle vertical.
            f.Box(V(Air, .781f, -.062f), V(.346f, .092f, .426f), Slate);
            Tube(Air, .808f, .891f, -.164f, .081f, Ink);
            Tube(Air, .868f, .907f, -.164f, .056f, Gold);
            var ram = f.Part("Throttle piston", V(Air, .89f, -.164f));
            piston = ram.Root;
            ram.Rod(Vector3.zero, Y, .024f, Steel, false, 12);
            f.Box(V(Air + .144f, 1.245f, -.117f), V(.087f, .867f, .074f), Iron);
            f.Box(V(Air + .144f, 1.321f, -.155f), V(.067f, .634f, .013f), Ink);
            for (int i = 0; i <= 10; ++i)
                f.Box(V(Air + .144f, 1.04f + .056f * i, -.164f),
                    V(i % 2 == 0 ? .052f : .03f, .012f, .01f), i > 7 ? Yellow : White, true);

            var g = f.Part("Wind throttle", V(Air, 1.04f, -.22f),RainTrial.Blower);
            lever = g.Root;
            g.Box(V(.067f, 0, .04f), V(.19f, .05f, .066f), Blue);
            g.Box(V(.14f, 0, .026f), V(.093f, .021f, .027f), Yellow, true);
            g.Ball(Vector3.zero, V(.129f, .147f, .13f), Yellow);
            g.Rod(.047f * Y, .058f * Y, .046f, Ink, false, 16);
            g.Rod(-.032f * Z, -.068f * Z, .045f, Iron);
            for (int s = -1; s <= 1; s += 2)
                g.Box(V(.012f * s, .004f, -.071f), V(.012f, .035f, .004f), Pale, true,
                    Quaternion.AngleAxis(47 * s, Z));
        }
    }
}
