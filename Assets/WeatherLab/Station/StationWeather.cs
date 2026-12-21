using System;
using UnityEngine;

namespace WeatherLab.Station
{
    // One clock and reservoir shared by instruments, physical samples and both input modes.
    public sealed class StationWeather
    {
        public float Hour { get; private set; } = 16.25f;
        public float Fog { get; private set; }
        public float Rain { get; private set; } // total precipitation, including snow
        public float Wind { get; private set; } = .2f;
        public float Temperature { get; private set; } = 18;
        public float Clouds { get; private set; } = .25f;
        public float Bearing { get; private set; } = 70;
        public float Snow => Rain * Mathf.SmoothStep(0,1,Mathf.InverseLerp(2,-1,Temperature));
        public float Liquid => Rain-Snow;
        public float Snowpack { get; private set; }
        public float Wetness { get; private set; }
        public float Flash { get; private set; }
        public bool Storm { get; private set; }
        public bool UseTank=true, Instant, Frozen;
        public float TargetHour=16.25f,TargetFog,TargetRain,TargetWind=.2f;
        public float TargetTemperature=18,TargetClouds=.25f,TargetBearing=70;
        public float Speed=1;
        public float Water { get; private set; } = 1;
        public bool Empty => UseTank && Water<=0;
        public float Flow => UseTank && !Frozen ? Rain/180f : 0;
        public int StrikeCount { get; private set; }
        public float Visibility => 3.912f / Extinction;
        public float Extinction => .0011f + .062f * Fog * Fog + .006f * Rain + .009f * Snow;
        public float Daylight => Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.18f,.32f,SolarHeight));
        public float SolarHeight => Mathf.Sin((Hour-6)*Mathf.PI/12f);
        public float Sunset => Mathf.Exp(-Mathf.Pow((SolarHeight-.07f)*4.3f,2));
        public event Action Lightning;
        float untilStrike;
        public bool Pump(float dt){Water=Mathf.Min(1,Water+dt*.12f);return Water<1;}
        public void Refill() => Water=1;
        public void ToggleStorm()
        {
            if(Empty) return;
            Storm=!Storm;
            TargetWind=Storm?1:.2f;
            TargetRain=Storm?1:0;
            TargetClouds=Storm?1:.25f;
            untilStrike=2.8f;
        }
        public void SetRain(float value)
        {
            TargetRain=Empty?0:Mathf.Clamp01(value);
            if(TargetRain==0) Storm=false;
        }
        public void Clear()
        {
            Storm=false;
            TargetFog=TargetRain=0;
            TargetWind=.2f;
            TargetClouds=.08f;
        }
        public void Reset()
        {
            Clear();
            TargetHour=16.25f;
            TargetTemperature=18;
            TargetClouds=.25f;
            TargetBearing=70;
            Flash=Snowpack=Wetness=0;
            StrikeCount=0;
            Speed=1;
            Frozen=false;
            Refill();
            bool smooth=!Instant;
            Instant=true;
            Step(0);
            Instant=!smooth;
        }
        float Approach(float a,float b,float step) => Instant?b:Mathf.MoveTowards(a,b,step);
        public void Step(float dt)
        {
            if(Frozen) return;
            dt=Mathf.Max(0,dt)*Speed;
            Hour=Mathf.Repeat(Hour+Approach(0,Mathf.DeltaAngle(Hour*15,TargetHour*15)/15,6*dt),24);
            Fog=Approach(Fog,Mathf.Clamp01(TargetFog),.36f*dt);
            Wind=Approach(Wind,Mathf.Clamp01(TargetWind),.42f*dt);
            Bearing=Mathf.Repeat(Bearing+Approach(0,Mathf.DeltaAngle(Bearing,TargetBearing),85*dt),360);
            Temperature=Approach(Temperature,Mathf.Clamp(TargetTemperature,-20,40),6*dt);
            if(Empty) SetRain(0);
            Rain=Approach(Rain,Mathf.Clamp01(TargetRain),.48f*dt);
            Clouds=Approach(Clouds,Mathf.Max(Mathf.Clamp01(TargetClouds),Rain*.92f),.4f*dt);
            if(UseTank)
            {
                Water=Mathf.Max(0,Water-Flow*dt);
                if(Empty) { SetRain(0); Rain=0; }
            }
            float melt=Mathf.Min(Snowpack,dt*Mathf.Max(0,Temperature)*.006f);
            Snowpack=Mathf.Clamp01(Snowpack+dt*Snow*.066f-melt);
            Wetness=Mathf.Clamp01(Mathf.MoveTowards(Wetness,Liquid,dt*(Liquid>Wetness?.24f:.012f+.0017f*Mathf.Max(0,Temperature)))+melt);
            Flash=Mathf.MoveTowards(Flash,0,3.4f*dt);
            if(!Storm || Rain<.6f || Wind<.65f) return;
            untilStrike-=dt;
            if(untilStrike>0) return;
            untilStrike=6+(StrikeCount*7%5);
            StrikeCount++;
            Flash=1;
            Lightning?.Invoke();
        }
    }
}
