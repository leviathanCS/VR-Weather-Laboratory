Shader "Tempest/Dew"
{
    Properties { _Dew("Age, wetness, fan, displacement",Vector)=(0,0,1,0) }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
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
            CBUFFER_START(UnityPerMaterial)
                float4 _Dew;
            CBUFFER_END
            float4 _TempestDay;
            float4 _StationWeather;
            float4 _TempestInterior;
            struct Input
            {
                float3 p:POSITION;
                float4 uv:TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Output
            {
                float4 clip:SV_POSITION;
                half4 bead:TEXCOORD0;
                half2 wave:TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Output Vert(Input i)
            {
                Output o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 p=TransformObjectToWorld(i.p);
                float seed=i.uv.w;
                float variant=frac(seed*573.17);
                float2 q=i.uv.xy;
                float alpha=0;
                o.wave=0;
                if(i.uv.z>1.5)
                {
                    float t=frac(seed+_Dew.x*(.52+.19*variant));
                    float wind=.5+.5*sin(seed*24.6+t*3.1+_Dew.x*2.52);
                    p+=float3((wind-.5)*.043*t-.114*_Dew.z*t*t,.252*t,.027*sin(seed*27.4+t*4.5)*t);
                    float radius=.011+.041*t;
                    p+=mul((float3x3)UNITY_MATRIX_I_V,float3(q.x*radius,q.y*radius*1.72,0));
                    alpha=saturate(t*7)*(1-t)*(1-t);
                    o.wave=half2(t*4.3+seed*3.74,wind);
                }
                else
                {
                    // Beads accumulate slowly, then break free into narrow moving trails.
                    float t=frac(seed+_Dew.x*(.073+.115*variant));
                    float yphase=saturate(t*1.38-.12);
                    float trail=step(.5,i.uv.z);
                    float descent=yphase*yphase*(1.71-.71*yphase);
                    // Water hesitates on a surface imperfection before dripping again.
                    descent=saturate(descent+.011*sin(descent*36+seed*79));
                    float r=(.005+variant*.010)*(.5+.5*sqrt(_Dew.y));
                    float drift=sin(seed*16+descent*17);
                    float gate=smoothstep(.02,.17,t)*(1-smoothstep(.73,1,t));
                    alpha=gate*saturate((_Dew.y-seed*.52)*6);
                    p.x+=_Dew.w+q.x*r+trail*drift*.019;
                    p.y=lerp(p.y-.047*descent,3.226-2.47*descent,trail);
                    float spread=1.35+trail*(7+24*variant);
                    float vertical=lerp(q.y,(q.y+1)*.5*spread-1,trail);
                    p.y+=r*vertical;
                    o.wave=half2(vertical,seed*6.28);
                    alpha*=saturate((3.28-p.y)*6)*saturate((p.y-.733)*8);
                    if(alpha<=.00001 && _Dew.y<seed*.52) p=TransformObjectToWorld(i.p);
                }
                o.clip=TransformWorldToHClip(p);
                o.bead=half4(q,i.uv.z,alpha);
                return o;
            }

            half4 Frag(Output i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half2 q=i.bead.xy;
                if(i.bead.z>1.5h)
                {
                    half x=q.x+.205h*sin(q.y*4+i.wave.x);
                    half vapor=saturate(1-x*x-q.y*q.y);
                    half density=vapor*vapor*i.bead.a*(.22h+.11h*i.wave.y);
                    return half4(half3(.98,.94,.84)*(.40h+.60h*_TempestInterior.z),density);
                }
                half y=i.wave.x;
                half2 bead=half2(q.x,y*.94h);
                half d=dot(bead,bead);
                half trail=saturate(y*.9h)*saturate(1-y*.037h);
                half x=q.x+.26h*sin(i.wave.y+y*.29h)+.053h*sin(y*1.14h);
                half width=.11h+.26h*trail;
                half streak=trail*saturate(1-abs(x)/width);
                half meniscus=trail*saturate(1-abs(x-width*.77h)*8.0h);
                half rim=saturate(1-abs(d-.68h)*3.04h);
                half2 c=bead-half2(-.34h,.37h);
                half glint=saturate(1-dot(c,c)*5.82h);
                half fill=saturate(1-d);
                half light=saturate(.58h+y*.45h);
                half3 col=lerp(half3(.017,.062,.105),half3(.70,.93,1),light);
                col=lerp(col,half3(.97,.995,1),glint);
                col=lerp(col,half3(.055,.185,.231),streak);
                half a=(rim*.61h+fill*.235h+glint*.79h+streak*.45h+meniscus*.31h)*i.bead.w;
                return half4(col*(.51h+.49h*_TempestDay.x+.24h*_StationWeather.z),saturate(a));
            }
            ENDHLSL
        }
    }
}
