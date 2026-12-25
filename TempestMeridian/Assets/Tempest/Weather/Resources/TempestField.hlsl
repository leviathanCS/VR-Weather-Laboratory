#ifndef TEMPEST_FIELD_INCLUDED
#define TEMPEST_FIELD_INCLUDED
TEXTURE2D(_TempestField);
SAMPLER(sampler_TempestField);
TEXTURE2D(_TempestVapour);
SAMPLER(sampler_TempestVapour);
float4 _TempestBurst;       // impeller power, stream tip, charge, lightning
float4 _TempestLaunch;      // condensation point xyz and clock
float4 _TempestWild;        // natural cell xz, moisture and thunder
float4 _TempestStrike;      // bolt xyz, local illumination
float4 _TempestDay;         // daylight, twilight, season, quality
float4 _TempestWind;        // accumulated advection xz, heading unit vector xz
float4 _TempestRegion;      // primary cell xz, inverse radius, cloud density
float _TempestBlackout;
float4 _TempestMoon;
float4 _TempestSolar;
float2 FieldUV(float2 xz) { return xz * float2(.03125, .0390625) + float2(.5, 0); }
half4 WeatherAt(float2 xz)
{
    // Red and green hold liquid and solid precipitation. Blue and alpha
    // preserve wetness and snow on this patch after a bank has moved on.
    return SAMPLE_TEXTURE2D_LOD(_TempestField, sampler_TempestField, FieldUV(xz), 0);
}
half3 NightTint()
{
    return lerp(half3(.088h, .155h, .286h), half3(1, 1, 1), _TempestDay.x);
}

// Each channel eases independently when a release changes. Keep groups as
// uniform vectors so the common clear-weather path skips all detail samples.
float4 _MeridianSurface;     // hoarfrost, dew, ice, black ice
float4 _MeridianSky;         // aurora, secondary rainbow, solar halo, red sprites
float4 _MeridianFall;        // drizzle, showers, hail, volcanic ash
float4 _MeridianStorm;       // fog, sand, hurricane, supercell
float4 _MeridianSpark;       // dry electrical storm, meteors, ball lightning, heat
TEXTURE2D(_MeridianCrystal);
SAMPLER(sampler_MeridianCrystal);

half3 MeridianAir(float3 colour,float3 p)
{
    half3 load=half3(_MeridianStorm.x,_MeridianStorm.y,_MeridianFall.w);
    half intensity=max(load.x,max(load.y,load.z));
    if(intensity<.001h)return colour;
    half depth=smoothstep(2,20,distance(_WorldSpaceCameraPos,p));
    half layer=1-smoothstep(.15,6.8,p.y);
    half3 mist=lerp(half3(.072h,.117h,.189h),half3(.702h,.792h,.832h),_TempestDay.x);
    mist=lerp(mist,half3(.697h,.342h,.088h)*NightTint(),load.y);
    mist=lerp(mist,half3(.192h,.122h,.118h)*NightTint(),load.z);
    return lerp(colour,mist,depth*intensity*(.28h+.61h*layer));
}

half3 MeridianGround(float3 p,half up,half3 original,half water)
{
    half4 cover=_MeridianSurface;
    half3 colour=original;
    if(dot(cover,half4(1,1,1,1))>.001h)
    {
        float2 delta=(p.xz-_TempestRegion.xy)*_TempestRegion.z;
        half zone=1-smoothstep(.035h,1.58h,dot(delta,delta));
        float2 uv=p.xz+float2(.33,1.13)*p.y;
        half4 textureDetail=SAMPLE_TEXTURE2D(_MeridianCrystal,sampler_MeridianCrystal,uv*.306).rgba;
        half3 windward=half3(.71h,.875h,1)*(.67h+.33h*textureDetail.a)*NightTint();
        half frost=saturate(textureDetail.b*.83h+.39h*up+.15h)*zone;
        colour=lerp(colour,windward,cover.x*frost*saturate(.55h+.58h*up));
        half sheen=saturate(up);
        float3 eye=normalize(_WorldSpaceCameraPos-p);
        half fresnel=1-saturate(eye.y);
        half3 incident=reflect(-eye,half3(0,1,0));
        half glint=smoothstep(.865h,.986h,dot(incident,_TempestSolar.xyz))*_TempestSolar.w;
        half dew=cover.y*zone*sheen;
        colour*=1-.08h*dew;
        colour+=half3(.69h,.93h,1)*textureDetail.g*dew*(.42h+glint);
        if(water>.5h)
        {
            half3 pane=lerp(half3(.20h,.48h,.61h),half3(.718h,.884h,.95h),textureDetail.a);
            pane+=.32h*textureDetail.r+.18h*textureDetail.b+.22h*glint;
            colour=lerp(colour,pane*NightTint(),(.21h+.70h*zone)*cover.z);
        }
        else
        {
            half lane=(1-smoothstep(.374h,.46h,p.y))*step(.34,p.y)*smoothstep(.85h,.99h,up);
            half3 glaze=half3(.43h,.68h,.83h)+.35h*textureDetail.r+.24h*glint;
            colour=lerp(colour,glaze*NightTint(),cover.z*lane*zone*(.23h+.33h*textureDetail.a));
            half3 gloss=lerp(half3(.027h,.05h,.078h),half3(.40h,.579h,.716h),fresnel*fresnel);
            gloss+=.147h*textureDetail.r+.32h*glint;
            colour=lerp(colour,gloss*NightTint(),cover.w*zone*lane*.87h);
        }
    }
    if(water>.5h&&_MeridianSky.x>.001)
    {
        half ripple=sin(p.x*3.1+sin(p.z*4.3+_TempestLaunch.w)+_TempestLaunch.w*.53);
        colour+=half3(.018h,.198h,.14h)*saturate(ripple)*_MeridianSky.x;
    }
    return MeridianAir(colour,p);
}
#endif
