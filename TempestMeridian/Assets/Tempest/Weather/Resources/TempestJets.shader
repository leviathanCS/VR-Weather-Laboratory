Shader "Tempest/WeatherJets"
{
    Properties { _Jet("Clock and charge", Vector)=(0,0,0,0) }
    SubShader
    {
        Tags { "Queue"="Transparent-5" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha One
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "TempestField.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Jet;
            CBUFFER_END
            struct Attributes
            {
                float3 seed : POSITION;
                float4 corner : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 colour : COLOR;
                half2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings Vertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 seed=input.seed;
                float side=input.corner.z;
                float3 source=float3(3.13*side,2.26,1.94);
                float3 end=_TempestLaunch.xyz;
                float3 p;
                float2 corner=input.corner.xy;
                float t=frac(seed.x+_Jet.x*(.84+.37*seed.z));
                float a=seed.y*6.283+side*(t*12+_Jet.x*3.8);
                float2 radial=float2(cos(a),sin(a));
                float size=.009+.019*seed.z;
                float visible;
                float3 axis=float3(0,1,0);
                if (input.corner.w<.5)
                {
                    // Accelerate the leading wave out on a rising curved path.
                    float3 control=(source+end)*.5+float3(-side*.65,.6,.35);
                    float3 p0=lerp(source,control,t);
                    float3 p1=lerp(control,end,t);
                    p=lerp(p0,p1,t);
                    axis=normalize(p1-p0);
                    float3 across=normalize(cross(axis,float3(0,1,0))+.00001);
                    p+=(across*radial.x+cross(axis,across)*radial.y)*(.18+.21*t)*(.44+.56*seed.z);
                    visible=saturate((_TempestBurst.y-t)*14)*(1-smoothstep(.86,1,t));
                    size*=1+.93*t;
                    corner.y*=1.8+1.6*seed.y;
                }
                else if(input.corner.w<1.5)
                {
                    p=source+float3(radial.x,radial.y,-.35)*(.23+.09*t);
                    axis=float3(radial.y,-radial.x,0);
                    visible=1-t;
                    size*=2.0;
                    corner.y*=2;
                }
                else
                {
                    p=end+float3(radial.x*1.4,radial.y*.49,seed.z-.5)*t;
                    axis=float3(radial.x,radial.y,0);
                    visible=_TempestBurst.z*(1-t);
                    size*=2.4;
                }
                float3 view=normalize(_WorldSpaceCameraPos-p);
                float3 right=normalize(cross(axis,view)+float3(.00001,0,0));
                float3 up=cross(view,right);
                p+=size*(corner.x*right+corner.y*up)*saturate(visible*4);
                output.positionCS=TransformObjectToHClip(p);
                half3 tint=side<0?half3(.09h,.72h,1):half3(1,.41h,.047h);
                tint=lerp(tint,half3(.61h,.85h,1),_Jet.y*.88);
                tint=lerp(tint,half3(.57h,.29h,1),_Jet.z*.7);
                output.colour=half4(tint,visible*saturate(_TempestBurst.x*2.35));
                output.uv=input.corner.xy;
                return output;
            }
            half4 Fragment(Varyings input):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half d=saturate(1-dot(input.uv,input.uv));
                return half4(input.colour.rgb+(.81h*d*d),input.colour.a*d*d);
            }
            ENDHLSL
        }
    }
}
