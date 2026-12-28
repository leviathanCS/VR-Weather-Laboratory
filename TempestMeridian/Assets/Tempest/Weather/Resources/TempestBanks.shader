Shader "Tempest/CloudBanks"
{
    Properties
    {
        _Tint("Cloud light", Vector)=(1,1,1,1)
        _Drift("Density", Vector)=(0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent-35" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "TempestField.hlsl"
            #include "TempestSpectrum.hlsl"
            float3 _TempestEye;
            float4 _TempestCyclone;
            float4 _TempestHaze;
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float4 _Drift;
            CBUFFER_END
            struct Attributes
            {
                float3 anchor:POSITION;
                float4 quad:TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS:SV_POSITION;
                float3 direction:TEXCOORD0;
                float4 uv:TEXCOORD1;
                half4 density:TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float2 corner=input.quad.xy;
                float kind=input.quad.z;
                float rank=input.quad.w;
                float3 c=input.anchor;
                float2 size;
                float rain, bank;
                float sheet=step(4.5,kind);
                if(kind>6.5)
                {
                    float t=frac(rank+.43*_TempestLaunch.w);
                    float angle=rank*6.283+_TempestLaunch.w*2.2;
                    float radius=(.54+t*.67)*_TempestCyclone.w;
                    c=_TempestCyclone.xyz+float3(cos(angle)*radius,.17+.67*t,sin(angle)*radius);
                    size=float2(.89,.46)*(.72+.6*t);
                    sheet=0;
                    rain=.68;
                    bank=_TempestCyclone.w*saturate(t*7)*(1-t);
                }
                else if(kind<.5)
                {
                    float2 span=float2(28,20);
                    c.xz=frac((c.xz+_TempestWind.xy+float2(14,-2))/span)*span+float2(-14,2);
                    half2 local=WeatherAt(c.xz).rg;
                    rain=local.x;
                    bank=smoothstep(.04,.44,max(local.x,local.y));
                    bank*=smoothstep(2,3.8,c.z)*(1-smoothstep(20,22,c.z));
                    bank*=1-smoothstep(11,14,abs(c.x));
                    size=float2(3.1+rank,1.56+rank*.57);
                    c.y-=bank*.52;
                }
                else
                {
                    bool weather=kind==2||kind==4||kind==6;
                    c=_TempestLaunch.xyz;
                    if(weather)
                    {
                        c.xz=_TempestWild.xy;
                        c.y=3.68+.107*max(0,c.z-3);
                    }
                    half2 local=WeatherAt(c.xz).rg;
                    rain=local.x;
                    float cover=weather?_TempestWild.z:max(_TempestRegion.w,max(local.x,local.y));
                    bank=smoothstep(.045,.72,cover);
                    size=float2(2.93+.087*c.z,1.27+.067*c.z);
                    if(kind==3||kind==4)
                    {
                        c+=float3((rank-.5)*size.x*3,.48,1);
                        size*=.83;
                        bank*=.74;
                    }
                    if(sheet>.5)
                    {
                        size.y=c.y*.52;
                        size.x*=.89;
                        c.y*=.54;
                        bank=weather?_TempestWild.z:max(local.x,local.y);
                    }
                    else
                    {
                        c.y+=size.y*.48;
                        c.xz+=_TempestWind.zw*(sin(_TempestLaunch.w*.68+rank*12)*.39-.89*(1-bank));
                        float pulse=weather?0:_TempestBurst.z;
                        size*=.46+.54*bank+.16*pulse;
                        bank=max(bank,pulse*.62);
                    }
                }
                // Derive the viewing plane once from the headset centre to keep
                // geometry and apparent size consistent between the two eyes.
                float3 offset=_TempestEye-c;
                float distanceToEye=length(offset);
                float3 right=float3(-offset.z,0,offset.x);
                right*=rsqrt(max(.000001,dot(right,right)));
                float3 up=sheet>.5?float3(0,1,0):normalize(cross(right,offset)+float3(0,.0001,0));
                bank*=smoothstep(1.45,3.7,distanceToEye);
                float3 pos=c+(corner.x*size.x*right+corner.y*size.y*up)*saturate(bank*10);
                float2 uv=corner*.5+.5;
                if(rank<.5)uv.x=1-uv.x;
                output.positionCS=TransformObjectToHClip(pos);
                output.direction=pos-_TempestEye;
                output.uv=float4(uv,uv*float2(.7,.44)+float2(rank,.13*rank)-_TempestWind.xy*.042);
                half spark=_TempestStrike.w*rcp(1+.12*dot(c.xz-_TempestStrike.xz,c.xz-_TempestStrike.xz));
                output.density=half4(bank,rain,sheet,spark);
                return output;
            }

            half4 Fragment(Varyings input):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv=input.uv.xy;
                half4 detail=SAMPLE_TEXTURE2D(_TempestVapour,sampler_TempestVapour,input.uv.zw);
                if(input.density.z>.5)
                {
                    // A translucent curtain beneath the bank marks distant rain.
                    half edge=saturate(1-abs(uv.x*2-1));
                    half height=smoothstep(.04,.42,uv.y)*(1-smoothstep(.72,1,uv.y));
                    half opacity=.10h+.19h*detail.r;
                    if(_TempestDay.w>.5)
                    {
                        float2 streak=float2(uv.x*1.65-uv.y*_TempestWind.z*.18,uv.y*.074+_TempestLaunch.w*.095);
                        opacity+=.23h*SAMPLE_TEXTURE2D(_TempestVapour,sampler_TempestVapour,streak).g;
                    }
                    half3 mist=lerp(_TempestHaze.rgb,half3(.25h,.46h,.63h)*NightTint(),.32h);
                    return half4(mist,edge*height*input.density.x*opacity);
                }
                float2 warped=uv+(detail.rg-.5)*float2(.148,.247);
                half4 shape=SAMPLE_TEXTURE2D(_TempestVapour,sampler_TempestVapour,warped);
                // The detail texture repeats. Feather the actual silhouette
                // before distortion can reveal the opposite edge of the tile.
                half2 edgeFade=saturate(min(uv,1-uv)*14);
                half alpha=smoothstep(.016h,.64h,shape.a)*saturate(.91h+.12h*detail.g)*edgeFade.x*edgeFade.y;
                half depth=saturate(.77h*shape.a+.46h*detail.r);
                half rim=(1-depth)*smoothstep(.15h,.84h,uv.y);
                if(_TempestDay.w>.5)rim*=saturate(.68h+.36h*dot(normalize(input.direction),_TempestSolar.xyz));
                half light=saturate(.14h+uv.y*.91h+(shape.b-.5h)*.59h+(detail.b-.5h)*.31h);
                half3 col=lerp(half3(.235h,.37h,.58h),half3(1,.987h,.93h),light);
                col*=1-.56h*input.density.y*depth;
                col*= _Tint.rgb;
                col+=rim*half3(.59h,.43h,.30h)*_TempestSolar.w;
                col+=half3(.45h,.64h,1)*input.density.w*(.77h+.23h*detail.r);
                col=WithRainbow(col,input.direction);
                return half4(col,alpha*input.density.x);
            }
            ENDHLSL
        }
    }
}
