Shader "Tempest/Frost"
{
    Properties { _MainTex("Rime crystal mask",2D)="black" {} }
    SubShader
    {
        Tags { "Queue"="Transparent+9" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _TempestDay;
            float4 _StationWeather;
            struct Input { float3 pos:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Output { float4 clip:SV_POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Output Vert(Input i)
            {
                Output o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.clip=TransformObjectToHClip(i.pos);
                o.uv=(i.pos.xy-float2(-3.31,.731))/float2(6.62,2.55);
                return o;
            }
            half4 Frag(Output i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half needle=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).r;
                half2 rim=min(i.uv,1-i.uv)*half2(2.596,1);
                half d=min(rim.x,rim.y);
                half depth=_StationWeather.y;
                half breadth=depth*(.13h+.076h*needle);
                half veil=1-smoothstep(0,.067h+depth*.067h,d);
                half crystallize=1-smoothstep(breadth,breadth+.044h,d);
                half3 tint=lerp(half3(.39,.66,.82),half3(.98,1,1),saturate(needle*1.67h));
                half light=.52h+.45h*saturate(_TempestDay.x)+_StationWeather.z*.24h;
                half opacity=(veil*veil*.34h+crystallize*needle*1.72h)*saturate(depth*2.6h);
                return half4(tint*light,min(opacity,.91h));
            }
            ENDHLSL
        }
    }
}
