Shader "Tempest/Weather"
{
    Properties
    {
        _Tint("Tint", Vector) = (1, 1, 1, 1)
        _Drift("Cloud motion", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "TempestField.hlsl"

            TEXTURE2D(_TempestSurface);
            SAMPLER(sampler_TempestSurface);

            float4 _TempestHaze;
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float4 _Drift;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                half4 color : COLOR;
                float4 cloud : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 color : COLOR;
                float3 direction : TEXCOORD0;
                float3 spin : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 pos = input.positionOS;
                if (_Drift.w < -.5)
                {
                    float wave = sin(dot(pos.xz, float2(1.7, 4.85)) + _Drift.x * 1.41);
                    wave += .52 * sin(dot(pos.xz, float2(-2.31, 7.7)) + _Drift.y * .67);
                    wave += .19*sin(dot(pos.xz-_TempestWind.xy,float2(4.5,-3.16)));
                    float amplitude = min(.033, (_Drift.z - .22) * .28);
                    pos.y = pos.y < -.5 ? .22 : _Drift.z + wave * amplitude;
                }
                output.positionCS = TransformObjectToHClip(pos);
                output.direction = _Drift.w < -.5 ? pos : TransformObjectToWorld(pos) - _WorldSpaceCameraPos;
                output.color = input.color.rgb * _Tint.rgb;
                output.spin = input.cloud.xyz;
                return output;
            }

            half3 FloodColour(float3 p, half3 baseColour)
            {
                // A flat normal per facet keeps the water in the city's low-poly style.
                float3 n = normalize(cross(ddy(p), ddx(p)));
                n *= n.y < 0 ? -1 : 1;
                half facing = saturate(.53h + n.z * 2.45h + n.x * 1.6h);
                half top = saturate(4.0h * n.y);
                float2 uv = float2(p.x, lerp(p.y, p.z, top));
                half3 flow = SAMPLE_TEXTURE2D(_TempestSurface, sampler_TempestSurface,
                    uv * float2(.184, .496) + float2(-.021, .034) * _Drift.y).rgb;
                half3 current = SAMPLE_TEXTURE2D(_TempestSurface, sampler_TempestSurface,
                    uv * float2(.31, .178) + float2(.031, .092) * _Drift.x).rgb;
                half curl = .46h * flow.r + .25h * current.b + .29h * facing;
                half3 water = baseColour * (.45h + .63h * facing + .40h * current.r);
                water += half3(.031h, .103h, .103h) * smoothstep(.52h, .56h, curl);
                half glint = smoothstep(.73h, .86h, flow.g) * smoothstep(.42h, .63h, curl);
                half crest = smoothstep(.678h, .707h, curl) * smoothstep(.43h, .62h, current.g);
                half3 foam = half3(.53h, .89h, .96h);
                water = lerp(water, foam, saturate(.44h * glint + .74h * crest));
                half depth = saturate((_Drift.z - p.y) * 2.7h);
                half3 edge = baseColour * (.38h + .53h * (1.0h - depth) + .27h * flow.r);
                edge += foam * (.31h * (1.0h - smoothstep(.02h, .14h, depth)));
                float3 view = normalize(_WorldSpaceCameraPos - p);
                half grazing = 1 - saturate(dot(view, n));
                n.xz += (flow.rb-current.rg)*.068h;
                half3 ray = reflect(-view, normalize(n));
                half sun = saturate((dot(ray, _TempestSolar.xyz) - .927h) * 13.7h) * _TempestSolar.w;
                half moon = saturate((dot(ray, _TempestMoon.xyz) - .92h) * 12.5h) * _TempestMoon.w;
                water *= NightTint();
                water += half3(1, .73h, .34h) * sun * sun * .52h;
                water += half3(.33h, .52h, .78h) * moon * moon * .38h;
                half fresnel = grazing*grazing;
                half3 sky = lerp(_TempestHaze.rgb,half3(.048h,.21h,.48h)*NightTint(),saturate(ray.y*1.6h));
                if(_TempestDay.w>.5)
                {
                    float2 skyUV = ray.xz / (max(ray.y,0)+.123)*.174 - _TempestWind.xy*.009;
                    half density = SAMPLE_TEXTURE2D(_TempestVapour,sampler_TempestVapour,skyUV).r;
                    sky += .17h*NightTint()*smoothstep(.43h,.62h,density);
                }
                water = lerp(water,sky,fresnel*.36h);
                water += half3(.22h,.41h,.68h)*_TempestStrike.w*flow.g*fresnel;
                return lerp(edge * NightTint(), water, top);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half3 result = input.color;
                if (_Drift.w < -.5) result = FloodColour(input.direction, result);
                else if (input.spin.z > .5)
                {
                    float lift = input.spin.y;
                    float2 uv = float2(2*input.spin.x+lift*1.72,lift*2.9)
                        - _TempestLaunch.w*float2(.26,.41);
                    half4 roll = SAMPLE_TEXTURE2D(_TempestVapour,sampler_TempestVapour,uv);
                    half grit = SAMPLE_TEXTURE2D(_TempestVapour,sampler_TempestVapour,
                        uv * float2(2, 1.8) + _TempestLaunch.w*.13 + roll.g*.22).g;
                    result *= .36h + roll.r*.83h + roll.b*.46h + .32h*grit;
                    result += half3(.15h,.21h,.30h)*smoothstep(.59h,.78h,roll.g*.6h+grit*.4h);
                    result *= lerp(half3(.33h,.49h,.70h),half3(1,1,1),_TempestDay.x);
                    result += half3(.24h,.44h,.71h)*_TempestStrike.w*grit;
                }
                return half4(result, 1);
            }
            ENDHLSL
        }
    }
}
