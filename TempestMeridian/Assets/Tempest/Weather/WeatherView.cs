using UnityEngine;
using UnityEngine.Rendering;

namespace Tempest
{
    /// <summary>Stylised weather for the tabletop city. Tick receives seven independent 0..1 controls.</summary>
    public sealed class WeatherView : MonoBehaviour
    {
        public event System.Action Lightning;
        public Vector3 StrikePosition => transform.TransformPoint(strike[8]);
        public Vector3 TornadoPosition => transform.TransformPoint(FunnelAxis(.4f));

        readonly WeatherGeometry geometry = new WeatherGeometry();
        readonly System.Random random = new System.Random(70185);
        readonly Vector3[] strike = new Vector3[21];
        readonly Vector3[] fork = new Vector3[10];
        readonly Vector3[] branch = new Vector3[8];
        readonly Vector3[] lower = new Vector3[15], upper = new Vector3[15];

        static readonly Bounds EffectBounds = new Bounds(new Vector3(0, 6, 16), new Vector3(60, 16, 36));
        static readonly int Day = Shader.PropertyToID("_TempestDay");
        static readonly int Region = Shader.PropertyToID("_TempestRegion");
        static readonly int Blackout = Shader.PropertyToID("_TempestBlackout");
        static readonly int Wind = Shader.PropertyToID("_TempestWind");
        static readonly int Solar = Shader.PropertyToID("_TempestSolar");
        static readonly int Moon = Shader.PropertyToID("_TempestMoon");
        static readonly int Zenith = Shader.PropertyToID("_Zenith");
        static readonly int Horizon = Shader.PropertyToID("_Horizon");
        static readonly int Disk = Shader.PropertyToID("_Sun");
        static readonly int Tint = Shader.PropertyToID("_Tint");
        static readonly int Drift = Shader.PropertyToID("_Drift");
        static readonly int Motion = Shader.PropertyToID("_Motion");
        static readonly int Amounts = Shader.PropertyToID("_Amounts");
        static readonly int ClimateData = Shader.PropertyToID("_TempestClimate");
        static readonly int Surface = Shader.PropertyToID("_TempestSurface");
        static readonly int Haze = Shader.PropertyToID("_TempestHaze");


        WeatherLayer sky, clouds, precipitation, effects, tide;
        Light key;
        Camera viewer;
        Texture2D surface;
        Vector4 climate = new Vector4(.28f, 0, 0, 0);
        float time, travel, twist, nextBolt, flash, glassWet, daylight = 1;
        float stormShade = -1;
        Vector3 vortexBase;
        float vortexHeight;
        Vector2 direction = Vector2.right, displacement;
        int meshQuality = -1;
        Front front;
        WeatherField field;
        WeatherLaunch launch;
        MeridianWeather events;
        static readonly int District = Shader.PropertyToID("_MeridianDistrict");
        Texture2D vapour;
        static readonly int Vapour = Shader.PropertyToID("_TempestVapour");
        static readonly int Wild = Shader.PropertyToID("_TempestWild");
        static readonly int Cyclone = Shader.PropertyToID("_TempestCyclone");
        static readonly int Eye = Shader.PropertyToID("_TempestEye");
        static readonly int Strike = Shader.PropertyToID("_TempestStrike");
        Vector4 previousClock = Vector4.negativeInfinity;
        public void Regional(Front front)
        {
            if(this.front==front)return;
            this.front=front;
            stormShade=-1;
            flash=glassWet=0;
        }
        Vector4 previousLight = Vector4.negativeInfinity;

        public static float WaterHeight(float flood) => flood <= 0 ? .22f : .24f + .93f * flood;

        /// <summary>Normalized conditions retained by the simulation across frames.</summary>
        public void Climate(float clouds, float rainbow, float snowCover, float wetness)
        {
            var state = new Vector4(Mathf.Clamp01(clouds), Mathf.Clamp01(rainbow),
                Mathf.Clamp01(snowCover), Mathf.Clamp01(wetness));
            if (state == climate) return;
            climate = state;
            Shader.SetGlobalVector(ClimateData, climate);
        }

        public void Build(Light sun, Camera cam)
        {
            viewer = cam;
            key = sun;
            key.transform.rotation = Quaternion.LookRotation(new Vector3(.58f, -.94f, .53f));
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fog = true;
            field = new WeatherField();
            launch = new WeatherLaunch(transform);
            events = new MeridianWeather(transform);
            surface = WeatherSurface.Create();
            vapour = WeatherSurface.Vapour();
            Shader.SetGlobalTexture(Vapour, vapour);
            Shader.SetGlobalTexture(Surface, surface);
            Shader.SetGlobalVector(ClimateData, climate);

            sky = new WeatherLayer(transform, "Sky and solar disc", "TempestSky");
            clouds = new WeatherLayer(transform, "Cumulus", "TempestBanks");
            precipitation = new WeatherLayer(transform, "Rain and snow", "TempestPrecipitation");
            effects = new WeatherLayer(transform, "Surface weather", "TempestWeather");
            tide = new WeatherLayer(transform, "Floodwater", "TempestWeather");
            geometry.FloodSurface(tide.mesh);
            geometry.Sky(sky.mesh);

            effects.mesh.MarkDynamic();
            effects.material.SetVector(Tint, Vector4.one);
            effects.material.SetVector(Drift, Vector4.zero);
            Tick(0, 0, .22f, 0, .75f, 0, 0, 0);
        }

        public void Tick(float dt, float rain, float wind, float snow, float sun, float thunder, float flood, float tornado)
        {
            int quality = Mathf.Clamp(front == null ? 1 : front.Quality, 0, 2);
            if (meshQuality != quality)
            {
                // A quality change reduces real vertex work on both eyes.
                geometry.Clouds(clouds.mesh, quality);
                geometry.Precipitation(precipitation.mesh, quality);
                meshQuality = quality;
            }
            time += dt;
            travel += dt * (1.3f + 4.7f * wind);
            field.Sample(front, dt, rain, snow, climate);
            rain = field.MaxRain;
            snow = field.MaxSnow;
            float bearing = (front == null ? 90 : front.Heading) * Mathf.Deg2Rad;
            direction = new Vector2(Mathf.Sin(bearing), Mathf.Cos(bearing));
            displacement += direction * (dt * (.19f + 1.98f * wind));
            Vector2 centre = front == null ? new Vector2(0, 10) : front.Center;
            float inverse = front == null ? 0 : 1f / Mathf.Max(1f, front.Radius);
            Shader.SetGlobalVector(Wind, new Vector4(displacement.x, displacement.y, direction.x, direction.y));
            Shader.SetGlobalVector(Region, new Vector4(centre.x, centre.y, inverse, climate.x));
            Shader.SetGlobalFloat(Blackout, front != null && front.Blackout ? 1f : 0f);
            float natural = front == null ? 0 : Mathf.Max(front.WildRain, front.WildSnow);
            Shader.SetGlobalVector(Wild, front==null ? Vector4.zero :
                new Vector4(front.NativeCenter.x,front.NativeCenter.y,natural,front.WildThunder));
            if (front != null) thunder = Mathf.Max(thunder, front.WildThunder);
            twist += dt * (2.1f + tornado * 2.3f);
            float wet = .34f * rain + .19f * snow + .48f * thunder + .24f * tornado;
            float coverage = front == null ? 1 : Mathf.Lerp(.5f, 1, Mathf.InverseLerp(4, 17, front.Radius));
            float darkness = Mathf.Clamp01(.22f * (1 - sun) + coverage * (.71f * climate.x * climate.x + wet));
            // Field refreshes are deliberately less frequent on headsets.
            // Ease their light contribution while keeping local lightning responsive.
            stormShade = stormShade < 0 ? darkness :
                Mathf.Lerp(stormShade,darkness,1-Mathf.Exp(-dt*7f));
            darkness=stormShade;
            float water = WaterHeight(flood);
            vortexBase=front==null ?
                new Vector3(2.7f+1.28f*Mathf.Sin(time*.57f),Mathf.Max(.35f,water),8.85f+1.14f*Mathf.Cos(time*.42f)) :
                new Vector3(front.Center.x+.32f*Mathf.Sin(time*.57f),Mathf.Max(.35f,water),Mathf.Max(2.4f,front.Center.y)+.27f*Mathf.Cos(time*.42f));
            vortexHeight=front==null?7.65f:Mathf.Clamp(4.29f+.146f*front.Center.y,4.68f,7.65f);
            Shader.SetGlobalVector(Cyclone,new Vector4(vortexBase.x,vortexBase.y,vortexBase.z,tornado));
            float flashPower = UpdateBolt(dt, thunder);
            Shader.SetGlobalVector(Strike,new Vector4(strike[12].x,strike[12].y,strike[12].z,flashPower));
            launch.Tick(dt,front,quality,time,flashPower);
            events.Tick(dt,time,front,quality,viewer.transform.position,direction,flashPower);
            LightScene(sun, snow, darkness, flashPower);

            float glass = field.GlassRain;
            if(front != null && Forecast.Has(front.Phenomena, Phenomena.Dew)) glass=Mathf.Max(glass,.72f);
            glassWet = Mathf.MoveTowards(glassWet, glass, dt * (glass > glassWet ? .9f : .155f));
            precipitation.renderer.enabled = rain > .002f || snow > .002f || glassWet > .002f;
            if (precipitation.renderer.enabled)
            {
                precipitation.material.SetVector(Motion, new Vector4(time, front == null ? 0 : front.WildWind, wind, water));
                precipitation.material.SetVector(Amounts, new Vector4(rain, snow, quality, glassWet));
            }

            tide.renderer.enabled = flood > 0;
            if (flood > 0)
            {
                tide.material.SetVector(Drift, new Vector4(time, travel, water, -1));
                tide.material.SetVector(Tint, Color.Lerp(new Color(.022f, .43f, .54f),
                    new Color(.014f, .163f, .287f), darkness));
            }
            float residualWind = front == null ? 0 : front.PrevWind;
            bool showResidual=residualWind>.25f && (front.PrevCenter-front.Center).sqrMagnitude>4f;
            effects.renderer.enabled = flashPower > .001f || wind > .25f || showResidual || tornado > 0 || rain > .005f;
            if (!effects.renderer.enabled) return;
            if (wind > .25f) Gusts((wind - .25f) / .75f, darkness, false);
            if (showResidual)
                Gusts((residualWind - .25f) / .75f, darkness, true);
            if (rain > 0) Ripples(rain, Mathf.Max(water, .22f + .1f * climate.w), darkness);
            if (tornado > 0) Funnel(tornado);
            if (flash > 0)
            {
                Bolt(strike, .048f, flashPower);
                Bolt(fork, .023f, flashPower);
                Bolt(branch, .017f, flashPower);
            }
            geometry.Commit(effects.mesh, EffectBounds, false);
        }

        void LightScene(float sun, float snow, float darkness, float pulse)
        {
            sky.renderer.transform.position = viewer.transform.position;
            Shader.SetGlobalVector(Eye, viewer.transform.position);
            float bank = Mathf.Max(climate.x, Mathf.Max(field.MaxRain, field.MaxSnow));
            clouds.renderer.enabled = bank > .005f;
            clouds.material.SetVector(Drift, new Vector4(0, 1.94f * bank, bank, 1));
            float hour = front == null ? 10f : front.Hour;
            float season = front == null ? .5f : front.Season;
            int quality = meshQuality;
            var state = new Vector4(sun, snow, darkness, pulse);
            var clock = new Vector4(hour, season, quality, climate.x);
            if (previousLight == state && previousClock == clock) return;
            previousLight = state;
            previousClock = clock;

            // Compress the solar arc into the observation window. Longer summer days
            // shift the horizon crossing, while a second arc tracks the silvery moon.
            float summer = Mathf.Sin(season * Mathf.PI * .5f);
            float hourAngle = (hour - 12) * (Mathf.PI / 12f);
            float altitude = Mathf.Cos(hourAngle) + .255f * summer;
            daylight = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.245f, .145f, altitude));
            float twilight = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.03f, .49f, Mathf.Abs(altitude)));
            float east = Mathf.Sin(hourAngle);
            Vector3 disk = new Vector3(.69f * east, .086f + .208f * altitude, 1).normalized;
            Vector3 moon = new Vector3(-.5f * east + .215f, .094f - .195f * altitude, 1).normalized;
            float visibility = 1 - .86f * darkness;
            float solarPower = sun * visibility * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.12f, .09f, altitude));
            var solar = new Vector4(disk.x, disk.y, disk.z, solarPower);
            Shader.SetGlobalVector(Day, new Vector4(daylight, twilight, season, quality));
            Shader.SetGlobalVector(Solar, solar);
            Shader.SetGlobalVector(Moon, new Vector4(moon.x, moon.y, moon.z, (1 - daylight) * visibility));

            float noon = 1 - Mathf.Abs(east);
            key.transform.rotation = Quaternion.LookRotation(new Vector3(-east * .88f + .18f,
                -.49f - .58f * noon, .56f));
            key.intensity = ((.62f + sun * .75f) * (1f - .55f * darkness) + .36f * pulse)
                * Mathf.Lerp(.56f, 1, daylight);
            Color ray = Color.Lerp(new Color(.96f, .96f, 1f), new Color(1f, .92f, .78f), .5f + .5f * summer);
            ray = Color.Lerp(ray, new Color(1f, .67f, .44f), .78f * twilight);
            key.color = Color.Lerp(new Color(.62f, .75f, 1f), Color.Lerp(ray, new Color(.71f, .83f, 1f), darkness), daylight);
            RenderSettings.ambientLight = Color.Lerp(new Color(.72f, .79f, .88f),
                new Color(.44f, .53f, .68f), darkness) * Mathf.Lerp(.66f, 1, daylight);
            Color horizon = Color.Lerp(new Color(.856f, .913f, .917f), new Color(.18f, .247f, .345f), darkness);
            Color zenith = Color.Lerp(new Color(.008f, .202f, .657f), new Color(.014f, .035f, .088f),
                Mathf.SmoothStep(0, 1, darkness * 1.27f));
            horizon = Color.Lerp(new Color(.018f, .042f, .102f), horizon, daylight);
            zenith = Color.Lerp(new Color(.0014f, .0045f, .022f), zenith, daylight);
            float dusk = twilight * (1 - .68f * darkness);
            horizon = Color.Lerp(horizon, new Color(.99f, .324f, .138f), .88f * dusk);
            zenith = Color.Lerp(zenith, new Color(.052f, .058f, .205f), .82f * dusk);
            Color haze = new Color(.085f, .11f, .174f) * pulse;
            RenderSettings.fogColor = (horizon + haze).gamma;
            RenderSettings.fogStartDistance = 13f - snow * 5f;
            RenderSettings.fogEndDistance = 49f - darkness * 12f - snow * 8f;

            Color distant = horizon + haze;
            Shader.SetGlobalVector(Haze, new Vector4(distant.r, distant.g, distant.b, darkness));
            sky.material.SetVector(Horizon, distant);
            sky.material.SetVector(Zenith, zenith + haze);
            sky.material.SetVector(Disk, solar);
            Color cloudTint = Color.Lerp(Color.white, new Color(.098f, .128f, .206f), darkness);
            cloudTint = Color.Lerp(new Color(.026f, .044f, .104f), cloudTint, daylight);
            cloudTint = Color.Lerp(cloudTint, new Color(.915f, .405f, .283f), .6f * dusk);
            clouds.material.SetVector(Tint, cloudTint + haze);
        }

        float UpdateBolt(float dt, float thunder)
        {
            flash = Mathf.Max(0, flash - dt);
            if (thunder <= 0 && flash<=0)
            {
                nextBolt = .05f;
                return 0;
            }
            // Integrate the current setting, so a quick increase takes effect
            // without waiting for a long interval from the preceding setting.
            nextBolt -= dt / Mathf.Lerp(6.6f, 2.25f, thunder);
            if (nextBolt <= 0)
            {
                float Range(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
                nextBolt = Range(.85f, 1.1f);
                flash = .33f;
                float x = Range(-5, 5), z = Range(10, 16) + Mathf.Max(0, viewer.transform.position.z - 5);
                if (front != null)
                {
                    var center = front.WildThunder > .1f ? front.NativeCenter : front.Center;
                    x = center.x + Range(-1.25f, 1.25f);
                    z = Mathf.Max(2, center.y + Range(-.75f, 1.5f));
                }
                float altitude = Mathf.Min(6.7f, 4.1f+.141f*z);
                float bend = Range(-1.2f,1.2f);
                for (int i = 0; i < strike.Length; ++i)
                {
                    float t = i / 20f;
                    float side = bend*(1-t) + .36f*Mathf.Sin(9*t) + Range(-.169f,.169f);
                    strike[i] = new Vector3(x+side, Mathf.Lerp(altitude,.34f,t),z+Range(-.15f,.15f));
                }
                branch[0]=strike[11];
                for(int i=1;i<branch.Length;++i)
                    branch[i]=branch[i-1]+new Vector3(Range(-.33f,.08f),-.19f,-.039f);
                fork[0] = strike[6];
                for (int i = 1; i < fork.Length; ++i)
                    fork[i] = fork[i - 1] + new Vector3(Range(-.05f, .58f), -.35f, .035f);
                Lightning?.Invoke();
            }
            // One short local glow, then a soft fade. No full-screen whiteout.
            float rise=Mathf.SmoothStep(0,1,(.33f-flash)/.045f);
            return rise * Mathf.SmoothStep(0, 1, flash / .285f) * (.45f + .48f * thunder);
        }

        void Bolt(Vector3[] points, float width, float pulse)
        {
            if(pulse<=.001f)return;
            Vector3 view = viewer.transform.position - points[0];
            Vector3 size = new Vector3(-view.z,0,view.x).normalized * (width * pulse);
            Vector3 offset = view.normalized * .009f;
            Color32 edge = new Color(.24f, .57f, 1f);
            for (int i = 1; i < points.Length; ++i)
            {
                Vector3 a = points[i - 1], b = points[i];
                geometry.Quad(a - size, a + size, b + size, b - size, edge);
                Vector3 core = size * .43f;
                a += offset; b += offset;
                geometry.Quad(a - core, a + core, b + core, b - core, Color.white);
            }
        }

        void Gusts(float wind, float darkness, bool previous)
        {
            Color32 colour = Color.Lerp(new Color(.78f, .96f, 1), new Color(.38f, .57f, .75f), darkness);
            for (int i = 0; i < 13; ++i)
            {
                float t = Mathf.Repeat(travel * (.041f + .002f * i) + .381f * i, 1);
                Vector3 a = new Vector3(-12f + 23f * t, 2.31f + 2.53f * Mathf.Repeat(i * .317f, 1),
                    5.3f + (i * 7 % 13));
                var tangent = new Vector3(direction.x, 0, direction.y);
                if (front != null)
                {
                    Vector2 center = previous ? front.PrevCenter : front.Center;
                    float radius = previous ? front.PrevRadius : front.Radius;
                    Vector2 sample = center + direction * ((t - .5f) * radius * 2.4f)
                        + new Vector2(-direction.y, direction.x) * ((i - 6) * .68f);
                    a.x = sample.x;
                    a.z = sample.y;
                    if (a.z < 1.82f || a.z > 23f || front.WindAt(a.x, a.z) < .16f) continue;
                }
                float size = Mathf.Sin(t * Mathf.PI) * wind;
                for (int j = 0; j < 5; ++j)
                {
                    Vector3 b = a + tangent * (.31f * size) + Vector3.up * (.064f * size * Mathf.Sin(i + t * 9 + .85f * j));
                    Vector3 h = Vector3.up * (.0048f * size * (3 - Mathf.Abs(2 - j)));
                    geometry.Quad(a - h, a + h, b + h, b - h, colour);
                    a = b;
                }
            }
        }

        static readonly Vector3[] Octagon =
        {
            Vector3.right, new Vector3(.707f,0,.707f), Vector3.forward, new Vector3(-.707f,0,.707f),
            Vector3.left, new Vector3(-.707f,0,-.707f), Vector3.back, new Vector3(.707f,0,-.707f)
        };

        void Ripples(float rain, float water, float darkness)
        {
            int map=Mathf.RoundToInt(Shader.GetGlobalFloat(District));
            bool coast=map==0||map==3||water>.359f;
            Color32 reflection = Color.Lerp(new Color(.69f, .9f, .97f), new Color(.21f, .48f, .68f), darkness);
            for (int i = 0; i < 44 * rain; ++i)
            {
                if(i%3==0&&!coast)continue;
                float cycle = time * 1.86f + i * .38197f;
                float life = Mathf.Repeat(cycle, 1);
                float seed = Mathf.Floor(cycle) * .267f + i * .618f;
                float x = 2 * Mathf.Repeat(seed, 1) - 1;
                float z = Mathf.Repeat(seed * 1.634f, 1);
                Vector3 p = i % 3 == 0 ? new Vector3(7*x, water, 6 + z*1.5f)
                    : i % 3 == 1 ? new Vector3(2.04f + .75f*x, water, 2.26f + z*1.5f)
                    : new Vector3(.47f*x, Mathf.Max(water, .365f), 2 + z*10);
                if (front != null)
                {
                    if (front.RainAt(p.x, p.z) < rain * Mathf.Repeat(i * .753f + .17f, 1)) continue;
                    p.y = Mathf.Max(WaterHeight(front.Flood), .22f + .1f * front.WetAt(p.x, p.z));
                    if (i % 3 == 2) p.y = Mathf.Max(p.y, .365f);
                }
                p.y += .005f;
                float radius = .019f + .115f * life;
                float inner = radius - .015f * (1 - life);
                for (int j = 0; j < 8; ++j)
                {
                    Vector3 a = Octagon[j], b = Octagon[(j + 1) % 8];
                    geometry.Quad(p + a * radius, p + b * radius, p + b * inner, p + a * inner, reflection);
                }
            }
        }

        // One axis and radius per row. All its facets share the same centre,
        // with no per-vertex re-evaluation of the time and ground position.
        Vector3 FunnelAxis(float height)
        {
            return new Vector3(vortexBase.x+(front==null?.57f:.42f)*Mathf.Sin(5.1f*height+time)*height,
                Mathf.Lerp(vortexBase.y,vortexHeight,height), vortexBase.z+(front==null?-.56f:.24f)*height);
        }

        static float FunnelRadius(float h,float scale)=>(.19f+.53f*h+1.44f*h*h*h)*scale;
        Vector3 FunnelPoint(float angle,float height,float scale,float extra)
        {
            float r=FunnelRadius(height,scale)+extra;
            return FunnelAxis(height)+new Vector3(Mathf.Cos(angle)*r,0,Mathf.Sin(angle)*r);
        }

        void Funnel(float intensity)
        {
            float scale = Mathf.Sqrt(intensity);
            Color slate = new Color(.038f, .065f, .118f), steel = new Color(.24f, .35f, .50f);
            for (int row = 0; row <= 16; ++row)
            {
                float t = row / 16f;
                float phase = twist * .59f - t * 3.1f;
                Vector3 centre=FunnelAxis(t);
                float radius=FunnelRadius(t,scale);
                for (int i = 0; i < 15; ++i)
                {
                    float angle = i * (Mathf.PI / 7f) + phase;
                    upper[i] = centre+new Vector3(Mathf.Cos(angle)*radius,0,Mathf.Sin(angle)*radius);
                    if (i == 0 || row == 0) continue;
                    float shade = .41f + .28f * Mathf.Cos(angle + 1.47f) + (i % 3) * .065f;
                    geometry.VortexQuad(lower[i - 1], lower[i], upper[i], upper[i - 1], Color.Lerp(slate, steel, shade),i,row);
                }
                System.Array.Copy(upper, lower, upper.Length);
            }

            // Offset broken ribbons rise and rotate independently of the funnel walls.
            for (int j = 0; j < 14; ++j)
            {
                float height = Mathf.Repeat(j * .363f + time * .158f, 1);
                float phase = j * 2.4f + twist * (1.38f - height * .32f);
                Color32 shade = j % 3 == 0 ? new Color(.47f, .65f, .79f) : new Color(.22f, .34f, .47f);
                Vector3 p = FunnelPoint(phase, height, scale, .28f * scale);
                for (int i = 1; i <= 12; ++i)
                {
                    Vector3 q = FunnelPoint(phase + .196f * i, height - i * .0035f, scale, .28f * scale);
                    Vector3 h = Vector3.up * (.08f * scale * Mathf.Sin(.24f * i) * Mathf.Sin(height * Mathf.PI));
                    geometry.Quad(p - h, p + h, q + h, q - h, shade);
                    p = q;
                }
            }
            for (int i = 0; i < 66 + meshQuality * 26; ++i)
            {
                float height = Mathf.Repeat(.382f * i + time * .26f, 1f);
                float angle = twist + i * 2.2f;
                Vector3 p = FunnelPoint(angle, height * .74f, scale, (.53f + (i % 7) * .11f) * scale);
                float size = (.038f + .012f * (i % 5)) * scale * Mathf.Sin(height * Mathf.PI);
                Vector3 x = new Vector3(Mathf.Sin(angle), Mathf.Cos(angle), .34f) * size;
                Vector3 y = new Vector3(-Mathf.Cos(angle), Mathf.Sin(angle), .53f) * (.63f * size);
                Color debris = i%4==0 ? new Color(.78f,.37f,.09f) : i%4==1 ? new Color(.32f,.49f,.142f) :
                    i%4==2 ? new Color(.56f,.59f,.61f) : slate;
                if(i%3==0)
                {
                    y*=.42f;
                    geometry.Quad(p-x-y,p+x-y,p+x+y,p-x+y,debris);
                }
                else geometry.Quad(p - x, p + y, p + x, p - y,debris);
            }
        }

        void OnDestroy()
        {
            events?.Release();
            launch?.Release();
            if (vapour) Destroy(vapour);
            field?.Release();
            if (surface) Destroy(surface);
            sky?.Release();
            clouds?.Release();
            precipitation?.Release();
            effects?.Release();
            tide?.Release();
        }
    }
}
