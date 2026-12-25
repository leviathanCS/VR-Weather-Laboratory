#ifndef TEMPEST_SPECTRUM_INCLUDED
#define TEMPEST_SPECTRUM_INCLUDED
#include "TempestField.hlsl"
float4 _TempestClimate;

half3 RainbowBand(half3 background,float band,half opacity,half reverse)
{
    half fade=saturate(1.0-abs(band-.5)*1.96);
    half hue=lerp(1-saturate(band),saturate(band),reverse)*.766h;
    half3 rgb=saturate(abs(frac(hue+half3(0,.6667h,.3333h))*6-3)-1);
    half3 spectrum=.075h+rgb*rgb*.96h;
    return lerp(background,spectrum,opacity*smoothstep(.0h,.19h,fade));
}

// Both angular arcs are continuous across banks. The larger one has
// reversed colours and a fainter edge, separated by a darker band.
half3 WithRainbow(half3 background,float3 direction)
{
    if(_TempestClimate.y<.001 || direction.z<=0)return background;
    float2 plane=direction.xy/max(.05,direction.z);
    float radius=length(plane-float2(.145,-.832))-1.056+.048*_MeridianSky.y;
    half fade=smoothstep(.02h,.125h,plane.y)*_TempestClimate.y;
    half3 result=RainbowBand(background,radius*14.25,.84h*fade,0);
    if(_MeridianSky.y>.001)
    {
        half weight=fade*_MeridianSky.y;
        result*=1-.113h*weight*smoothstep(.061h,.073h,radius)*(1-smoothstep(.091h,.103h,radius));
        result=RainbowBand(result,(radius-.098)*16.1,weight*.66h,1);
    }
    return result;
}
#endif
