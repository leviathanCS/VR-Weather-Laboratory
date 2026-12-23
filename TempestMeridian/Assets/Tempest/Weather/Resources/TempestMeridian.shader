Shader "Tempest/RegionalPhenomena"
{
    SubShader
    {
        Tags { "Queue"="Transparent-11" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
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

            struct Attributes
            {
                float3 pos:POSITION;
                half4 color:COLOR;
                float4 patchUV:TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS:SV_POSITION;
                float4 data:TEXCOORD0;
                half4 color:COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS=TransformObjectToHClip(input.pos);
                output.color=input.color;
                output.data=input.patchUV;
                return output;
            }

            half4 Fragment(Varyings input):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half4 c=input.color;
                float2 uv=input.data.xy;
                float kind=input.data.z;
                half radial=saturate(1-dot(uv,uv));
                if(kind<.5)
                {
                    c.a*=radial*radial;
                }
                else if(kind<1.5)
                {
                    c.a*=saturate((1-abs(uv.x))*1.56h);
                }
                else if(kind<2.5)
                {
                    // Moving condensation at ground level or around the eye wall.
                    float2 field=uv*float2(.37,.28)+input.data.w;
                    field-=float2(_TempestLaunch.w*.039,_TempestLaunch.w*.016);
                    half4 steam=SAMPLE_TEXTURE2D(_TempestVapour,sampler_TempestVapour,field);
                    half dim=.49h+.59h*steam.b+.13h*uv.y;
                    c.rgb*=dim*lerp(half3(.24h,.31h,.46h),half3(1,1,1),_TempestDay.x);
                    c.a*=smoothstep(.007h,.66h,radial)*smoothstep(.16h,.63h,steam.r*.68h+steam.g*.32h);
                }
                else if(kind<3.5)
                {
                    // Frost grows inward from the window frame. Its pattern stays
                    // attached to the glass as the player turns or leans in.
                    half border=max(abs(uv.x),abs(uv.y));
                    float2 p=uv*float2(1.48,.65);
                    half4 frost=SAMPLE_TEXTURE2D(_MeridianCrystal,sampler_MeridianCrystal,p);
                    half4 mist=SAMPLE_TEXTURE2D(_TempestVapour,sampler_TempestVapour,p*.55);
                    half deposit=smoothstep(.525h,.91h,border+.28h*(mist.r-.48h));
                    c.rgb*=.72h+.23h*frost.b+.16h*mist.g;
                    c.a*=deposit*(.081h+.57h*frost.b+.25h*mist.r);
                }
                else if(kind<4.5)
                {
                    half hot=smoothstep(.1h,.69h,radial);
                    c.rgb+=hot*half3(.29h,.41h,.42h);
                    c.a*=smoothstep(.01h,.43h,radial);
                }
                else if(kind<5.5)
                {
                    c.a*=1-smoothstep(.73h,1.4h,abs(uv.x)+.62h*abs(uv.y));
                }
                else
                {
                    c.a*=radial*(1-smoothstep(.045h,.227h,min(abs(uv.x),abs(uv.y))));
                }
                return c;
            }
            ENDHLSL
        }
    }
}
