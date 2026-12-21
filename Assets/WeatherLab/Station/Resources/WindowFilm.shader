Shader "WeatherLab/WindowFilm"
{
    Properties { _Noise("Noise",2D)="gray" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct App { float3 pos:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Data { float4 clip:SV_POSITION; float3 p:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            float4 _Breeze,_WeatherExtra,_Climate;
            float _Fidelity;
            sampler2D _Noise;
            Data vert(App v)
            {
                Data o=(Data)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.p=TransformObjectToWorld(v.pos);
                o.clip=TransformWorldToHClip(o.p);
                return o;
            }
            float4 frag(Data i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 dir=normalize(i.p-GetCameraPositionWS());
                float edge=pow(1-abs(dir.z),3);
                float led=abs(abs(i.p.x+dir.x*4)-3.72);
                float bar=(1-smoothstep(.03,.07,led))*smoothstep(2.7,3.7,i.p.y);
                float water=_Climate.w-_WeatherExtra.y;
                float alpha=.008+.064*edge+.065*bar;
                float highlight=0;
                if(water>.03 && _Fidelity>.5)
                {
                    float2 uv=i.p.xy*float2(32,19);
                    float speed=tex2D(_Noise,float2(floor(uv.x)+.5,31.5)/256).r;
                    uv.y+=_Breeze.w*speed*speed*1.52;
                    float r=tex2D(_Noise,(floor(uv)+.5)/256).r;
                    float2 offset=frac(uv)-.22-frac(r*float2(223.14,31.48))*.56;
                    float mask=(1-smoothstep(.08,.14,length(offset)))*step(.68,r)*water;
                    highlight=smoothstep(.01,.08,offset.y)*mask;
                    alpha+=(.12*mask+.24*highlight)*smoothstep(.2,1.5,length(i.p-GetCameraPositionWS()));
                }
                return float4(float3(.29,.64,.92)+highlight,alpha);
            }
            ENDHLSL
        }
    }
}
