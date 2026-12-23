Shader "WeatherLab/RoomDepth"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZTest Always ZWrite Off
            Blend One One
            BlendOp Min
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4x4 _LightSpace;
            struct Output { float4 position:SV_POSITION; float depth:TEXCOORD0; };
            Output vert(float3 vertex:POSITION)
            {
                float3 world=TransformObjectToWorld(vertex);
                float3 light=mul(_LightSpace,float4(world,1)).xyz;
                Output o;
                o.position=float4(light.xy*2,.5,1);
                #if UNITY_UV_STARTS_AT_TOP
                    o.position.y=-o.position.y;
                #endif
                o.depth=light.z+.5;
                return o;
            }
            float frag(Output o):SV_Target { return o.depth; }
            ENDHLSL
        }
    }
}
