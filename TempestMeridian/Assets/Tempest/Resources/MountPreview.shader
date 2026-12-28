Shader "Tempest/MountPreview"
{
    SubShader
    {
        Tags { "Queue"="Transparent+2" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct InData { float4 pos:POSITION; float3 normal:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct OutData { float4 pos:SV_POSITION; float3 world:TEXCOORD0; half rim:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            OutData vert(InData v)
            {
                OutData o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.world=TransformObjectToWorld(v.pos.xyz);
                o.pos=TransformWorldToHClip(o.world);
                o.rim=1-saturate(dot(TransformObjectToWorldNormal(v.normal),GetWorldSpaceNormalizeViewDir(o.world)));
                return o;
            }
            half4 frag(OutData i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float ripple=i.world.y*35-_Time.y*.85;
                half sweep=smoothstep(.16h,.42h,abs(frac(ripple)-.5h))*(1-saturate(fwidth(ripple)*2));
                return half4(.10,.86,1,.235+.135*sweep+.36*i.rim);
            }
            ENDHLSL
        }
    }
}
