using UnityEngine;

namespace Tempest
{
    public sealed partial class RainTrial
    {
        public int HintLevel;
        float burstAge=8,ambientAge;
        public int Assistance=>Job<Career.PerCity&&!Free?3:HintLevel;
        public string Brief=>Playground?"Volná hra":Free?"Vyber misi na tabletu":Task.Message;

        // A natural hazard fades only as the requested weather reaches its
        // target. It is rendered separately and cannot fulfil its own mission.
        void Natural(float strength,float rain,float snow,float wind)
        {
            Sky.NativeCenter=Front.Sites[GoalSite]+new Vector2(1.7f*(1-strength),3.7f*(1-strength));
            Sky.WildRain=strength*rain;
            Sky.WildSnow=strength*snow;
            Sky.WildWind=strength*wind;
            Sky.Sun*=1-.47f*strength*(rain+snow);
        }
        void LocalWeather(float dt)
        {
            ambientAge+=dt;
            float strength=(.72f+.19f*Mathf.Sin(ambientAge*.28f))*(1-Progress);
            switch(Job)
            {
                case 1: Natural(strength,.71f,0,.21f);break;
                case 6: Natural(strength,0,0,.91f);break;
                case 12: Natural(strength,.85f,0,.45f);break;
                case 22:
                case 32:
                case 45:
                    Natural(strength,0,0,Job==22?.12f:.82f);
                    if(strength>.18f)
                        Sky.Phenomena|=1<<(Job==22?Phenomena.Fog:Job==32?Phenomena.Sandstorm:Phenomena.Ash);
                    break;
                case 40:Natural(strength,0,.85f,.88f);break;
            }
        }
    }
}
