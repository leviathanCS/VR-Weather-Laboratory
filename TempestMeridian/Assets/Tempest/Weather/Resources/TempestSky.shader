Shader "Tempest/Sky"
{
    Properties
    {
        _Horizon("Horizon", Vector) = (.87, .90, .76, 1)
        _Zenith("Zenith", Vector) = (.026, .34, .79, 1)
        _Sun("Sun", Vector) = (-.41, .29, .86, 1)
    }
    SubShader
    {
        Tags { "Queue"="Geometry+450" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "TempestSpectrum.hlsl"
            TEXTURE2D(_TempestSurface);
            SAMPLER(sampler_TempestSurface);
            #include "TempestField.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Horizon, _Zenith;
                float4 _Sun;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.direction = input.positionOS;
                return output;
            }

            // Sample the fine structure along the curtain, keeping a stable
            // angular pattern when the player moves to another viewing point.
            half3 PolarLights(float3 dir,float clock)
            {
                float x=dir.x/(.36+.64*abs(dir.z));
                float a=x*6.43+clock*.33;
                float base=.174+.033*sin(a)+.013*sin(2.88*a-clock*.79);
                float y=dir.y-base;
                float2 uv=float2(x*1.79-clock*.027,dir.y*.28+sin(a)*.047);
                half4 bands=SAMPLE_TEXTURE2D(_TempestVapour,sampler_TempestVapour,uv);
                half stripe=saturate(.31h+.77h*bands.r+.91h*(bands.g-.38h));
                half rise=smoothstep(-.032h,.012h,y);
                half edge=(1-smoothstep(.007h,.058h,abs(y-.019)))*rise;
                half tail=rise*(1-smoothstep(.025h,.197h+.18h*bands.r,y));
                half3 tint=lerp(half3(.016h,.91h,.49h),half3(.542h,.13h,.887h),smoothstep(.006h,.162h,y));
                float f=dir.y-.306-.038*sin(x*5-clock*.14);
                half farBand=1-smoothstep(.002h,.096h,abs(f));
                return tint*stripe*(.18h*edge+.66h*tail)+half3(.048h,.201h,.59h)*farBand*bands.r;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 dir = normalize(input.direction);
                if(_MeridianSpark.w>.001)
                    dir.y+=.0019*_MeridianSpark.w*sin(dir.x*85+_TempestLaunch.w*3.1)*(1-smoothstep(.03,.17,dir.y));
                half elevation = saturate(dir.y * 1.65h);
                half skyT = 1.0h - (1.0h - elevation) * (1.0h - elevation);
                half3 sky = lerp(_Horizon.rgb, _Zenith.rgb, skyT);
                // Two wind-sheared levels share a pre-integrated noise texture.
                // Projection on a curved ceiling compresses distant banks.
                float2 uv = dir.xz / (max(dir.y, 0.0) + .123);
                float2 drift = _TempestWind.xy;
                float2 weatherUV = uv*.174 - drift*.009;
                half4 cumulus = SAMPLE_TEXTURE2D(_TempestVapour, sampler_TempestVapour, weatherUV);
                half4 cirrus = SAMPLE_TEXTURE2D(_TempestVapour, sampler_TempestVapour,
                    uv * float2(.108, .252) - drift*.0042 + float2(.2,.48));
                half wisps = smoothstep(.47h,.78h,cirrus.r*.59h+cirrus.g*.41h);
                sky = lerp(sky, _Horizon.rgb, wisps*.32h*skyT);
                half weather = saturate(_TempestClimate.x + .21h*_TempestBurst.z);
                half signal = cumulus.r*.81h + cirrus.g*.19h;
                half shadow = cumulus.b;
                if (_TempestDay.w > 1.5)
                {
                    half4 eddies = SAMPLE_TEXTURE2D(_TempestVapour,sampler_TempestVapour,weatherUV*2.85-drift*.003);
                    signal += (eddies.r - .5h)*.124h;
                    shadow += (eddies.b - .5h)*.28h;
                }
                half threshold = .758h - .515h*weather;
                half veil = smoothstep(threshold-.022h,threshold+.097h,signal);
                veil *= smoothstep(.012h,.128h,dir.y)*smoothstep(.0h,.125h,weather);
                // Optical distance from the centre of the sun. Keep precision near the disc.
                float d=max(0.0,1.0-dot(dir,_Sun.xyz));
                half halo=rcp(1.0+48.0*d);
                half disc=1.0-smoothstep(.00054,.00065,d);
                half flare=rcp(1.0+1190.0*d);
                sky+=_Sun.w*(halo*halo*half3(.57h,.36h,.13h)+flare*half3(1,.85h,.44h));
                sky=lerp(sky,half3(1.45h,1.28h,.93h),disc*saturate(_Sun.w*1.6));
                // Stereographic projection avoids a vertical seam at the pole.
                if (_TempestDay.x < .999)
                {
                    float2 stars = 3.55 * dir.xz / (1.0 + max(dir.y, 0.0));
                    half spark = SAMPLE_TEXTURE2D(_TempestSurface, sampler_TempestSurface, stars).a;
                    sky += half3(.74h, .84h, 1) * spark * (1 - _TempestDay.x) * (1 - veil)
                        * smoothstep(.035h, .24h, dir.y);
                    float md = max(0.0, 1.0 - dot(dir, _TempestMoon.xyz));
                    float2 moonUV = (dir.xy - _TempestMoon.xy) * 6.5;
                    half relief = SAMPLE_TEXTURE2D(_TempestSurface, sampler_TempestSurface, moonUV).r;
                    half body = (1 - smoothstep(.00057, .00069, md)) * _TempestMoon.w;
                    sky += half3(.101h, .206h, .42h) * _TempestMoon.w * rcp(1 + 510 * md);
                    sky = lerp(sky, half3(.72h, .86h, 1) * (.66h + .48h * relief), body);
                }
                half thickness = saturate(.34h+(signal-threshold)*1.79h);
                half scatter = saturate(.87h+shadow*.43h-thickness*.77h);
                half3 highlight = lerp(half3(.088h,.134h,.25h),half3(1,.995h,.953h),_TempestDay.x);
                half3 deep = lerp(half3(.016h,.026h,.057h),half3(.27h,.39h,.53h),_TempestDay.x);
                half3 bodyLight = lerp(deep,highlight,scatter);
                bodyLight *= 1-.66h*weather;
                bodyLight += halo*(1-thickness)*half3(1,.77h,.45h)*_Sun.w;
                bodyLight += _TempestDay.y*half3(.43h,.145h,.043h)*scatter;
                bodyLight += _TempestBurst.w*half3(.143h,.21h,.39h)*(.55h+.45h*shadow);
                sky = lerp(sky,bodyLight,veil*.955h);
                if(_MeridianSky.x>.001)
                    sky+=PolarLights(dir,_TempestLaunch.w)*_MeridianSky.x;
                if(_MeridianSky.z>.001)
                {
                    float arc=sqrt(2*d);
                    half band=1-smoothstep(.002h,.016h,abs(arc-.158));
                    half bloom=1-smoothstep(.012h,.047h,abs(arc-.157));
                    half3 ice=lerp(half3(1,.21h,.038h),half3(.39h,.82h,1),smoothstep(.149h,.165h,arc));
                    sky+=_MeridianSky.z*(ice*band*.49h+half3(.169h,.164h,.147h)*bloom);
                    sky+=.079h*_MeridianSky.z*(1-smoothstep(.001h,.019h,abs(arc-.264)));
                }
                half dry=_MeridianSpark.x;
                sky=lerp(sky,sky*half3(1.4h,.73h,.52h),dry*.72h);
                sky+=half3(.167h,.071h,.021h)*_MeridianSpark.w*(1-smoothstep(.02h,.34h,dir.y));
                if(_MeridianStorm.x+_MeridianStorm.y+_MeridianFall.w>.001)
                    sky=MeridianAir(sky,_WorldSpaceCameraPos+dir*27);
                return half4(WithRainbow(sky, dir), 1);
            }
            ENDHLSL
        }
    }
}
