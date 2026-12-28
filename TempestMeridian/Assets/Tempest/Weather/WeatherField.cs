using UnityEngine;

namespace Tempest
{
    // One small bilinear map shared across precipitation, terrain and cloud banks.
    // Sample the simulation itself so lingering fronts and local accumulation agree.
    internal sealed class WeatherField
    {
        const int W = 40, H = 32;
        static readonly int Map = Shader.PropertyToID("_TempestField");
        readonly Texture2D map;
        readonly Color32[] pixels = new Color32[W * H];
        float untilRefresh;
        Front sampled;
        bool uploaded;
        Vector2 centre;
        Vector4 previous;
        public float MaxRain { get; private set; }
        public float MaxSnow { get; private set; }
        public float GlassRain { get; private set; }

        public WeatherField()
        {
            map = new Texture2D(W, H, TextureFormat.RGBA32, false, true)
            {
                name = "City precipitation and accumulation",
                filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
            };
            Shader.SetGlobalTexture(Map, map);
            untilRefresh = -1;
        }

        public void Sample(Front front, float dt, float rain, float snow, Vector4 climate)
        {
            untilRefresh -= dt;
            var state = new Vector4(rain, snow, climate.w, climate.z);
            if (sampled == front && untilRefresh > 0 && (front == null ? previous == state :
                (front.Center - centre).sqrMagnitude < .16f && (previous - state).sqrMagnitude < .0064f))
                return;
            previous = state;
            sampled = front;
            untilRefresh = front == null ? .5f : front.Quality == 0 ? .19f : .127f;
            centre = front == null ? Vector2.zero : front.Center;
            MaxRain = MaxSnow = GlassRain = 0;
            bool dirty=!uploaded;
            if (front == null)
            {
                dirty=true;
                Color32 uniform = new Color(rain, snow, climate.w, climate.z);
                for (int i = 0; i < pixels.Length; ++i) pixels[i] = uniform;
                MaxRain = GlassRain = rain;
                MaxSnow = snow;
            }
            else
            {
                for (int j = 0; j < H; ++j)
                for (int i = 0; i < W; ++i)
                {
                    float x = 32f * (i + .5f) / W - 16f;
                    float z = 25.6f * (j + .5f) / H;
                    float r = front.RainAt(x, z), s = front.SnowAt(x, z);
                    int index=i+W*j;
                    Color32 next=new Color(r,s,front.WetAt(x,z),front.SnowCoverAt(x,z));
                    Color32 old=pixels[index];
                    if(old.r!=next.r || old.g!=next.g || old.b!=next.b || old.a!=next.a)
                    {
                        pixels[index]=next;
                        dirty=true;
                    }
                    MaxRain = Mathf.Max(MaxRain, r);
                    MaxSnow = Mathf.Max(MaxSnow, s);
                    if (j == 1 && Mathf.Abs(x) < 3.4f) GlassRain = Mathf.Max(GlassRain, r);
                }
            }
            // Compare at actual map precision. Calm weather and paused fronts
            // can keep their last texture without a render-thread upload.
            if(!dirty)return;
            map.SetPixels32(pixels);
            uploaded=true;
            map.Apply(false, false);
        }

        public void Release() => Object.Destroy(map);
    }
}
