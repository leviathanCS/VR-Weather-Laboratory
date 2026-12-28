Shader "Tempest/PlantGlass"
{
    Properties { _Flow("Travel, pressure, steam age, vent override",Vector)=(0,0,0,0) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Flow;
            CBUFFER_END
            float4 _TempestSystems;
            float4 _StationWeather;
            struct Input
            {
                float3 pos:POSITION;
                float4 uv:TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Output
            {
                float4 clip:SV_POSITION;
                float4 uv:TEXCOORD0;
                half2 lens:TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Output Vert(Input i)
            {
                Output o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 world=TransformObjectToWorld(i.pos);
                o.uv=i.uv;
                o.lens=0;
                if(i.uv.z>1.5)
                {
                    float seed=abs(i.uv.w);
                    float jet=step(2.5,i.uv.z);
                    float t=saturate((_Flow.z-.61*seed)*1.12);
                    float wave=sin(seed*47.7);
                    float3 drift=float3(sign(i.uv.w)*(.25+.125*wave),.53+.15*wave,cos(seed*82)*.16);
                    drift=lerp(drift,float3(sign(i.uv.w)*(.124+.08*wave),.73+.21*wave,cos(seed*82)*.144),jet);
                    world+=drift*float3(sqrt(t),lerp(t*t,t,jet),t);
                    float size=(.052+.178*t)*(1+.22*wave);
                    world.x+=sin(seed*35+t*6)*.035*t;
                    world+=mul((float3x3)UNITY_MATRIX_I_V,float3(i.uv.xy*size,0));
                    o.lens.x=saturate(t*7)*(1-t)*lerp(max(saturate(_Flow.y*6),_Flow.w),saturate(_TempestSystems.z*1.7),jet);
                    o.lens.y=seed+t*.57;
                }
                else
                {
                    float theta=saturate((i.uv.x-2.136)/.55)*1.5707963;
                    theta+=saturate((i.uv.x-19.925)/.55)*1.5707963;
                    float3 norm=float3(cos(theta)*cos(i.uv.y),-sin(theta)*cos(i.uv.y),sin(i.uv.y));
                    float3 view=normalize(GetWorldSpaceViewDir(world));
                    o.lens.x=1-saturate(dot(norm,view));
                    o.lens.y=norm.y;
                }
                o.clip=TransformWorldToHClip(world);
                return o;
            }
            half4 Frag(Output i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half gain=1-.65h*_TempestSystems.x;
                half surge=_TempestSystems.z;
                if(i.uv.z>1.5)
                {
                    half2 p=i.uv.xy;
                    half eddy=.5h+.5h*sin(p.x*7.0h+i.lens.y*13.0h+sin(p.y*8.0h+i.lens.y*4.0h));
                    half haze=saturate(1-dot(p,p)+.11h*eddy);
                    return half4(half3(.84,.93,.99)*gain,haze*haze*i.lens.x*(.237h+.14h*eddy));
                }
                half edge=saturate(i.lens.x)*saturate(i.lens.x);
                if(i.uv.z>.5)
                {
                    half glint=smoothstep(.82h,.995h,cos(i.uv.y*5.0+.36));
                    half reflection=smoothstep(.922h,.986h,cos(i.uv.y*3.0-.62));
                    half3 glass=lerp(half3(.34,.61,.77),half3(.89,.99,1),glint);
                    return half4(glass*gain,.028h+.42h*edge+.23h*glint+.12h*reflection);
                }
                float x=i.uv.x-_Flow.x;
                float r=i.uv.y;
                float wave=sin(x*14+r*2)*.049+sin(x*7-r)*.063;
                float level=saturate(.49+(_Flow.y-.56-i.lens.y*.42+wave)*19);
                float curl=.5+.5*sin(x*11+r*3+sin(x*23-r));
                float crest=smoothstep(.92,.995,curl);
                float3 water=lerp(float3(.005,.145,.38),float3(.025,.61,.90),.72*curl+.24*edge);
                water+=float3(.37,.45,.48)*crest;
                // Short moving stripes travel with the pump output towards the climate wing.
                float pulse=smoothstep(.80,.88,frac(x*1.5))*(1-smoothstep(.956,1,frac(x*1.5)));
                water+=float3(.38,.57,.53)*pulse;
                float current=abs(frac(x*.47+.02*sin(r*4))-.5);
                float charge=surge*(1-smoothstep(.014,.138,current));
                water+=float3(.37,.69,.58)*charge+float3(.018,.19,.12)*surge;
                // A compression front races from the pump to the center of the window.
                float reach=abs(i.uv.x-(_StationWeather.w*7.5+1.32));
                float crestLight=(1-smoothstep(.11,1.82,reach))*step(.0,_StationWeather.w);
                water+=float3(.75,1.14,1.09)*crestLight;
                return half4(water*gain,saturate(.33+.36*level+.21*pulse+.46*charge+.5*crestLight)*saturate(_Flow.y*7+surge));
            }
            ENDHLSL
        }
    }
}
