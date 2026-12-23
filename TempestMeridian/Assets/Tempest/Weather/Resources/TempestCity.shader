Shader "Tempest/City"
{
    Properties
    {
        [MainTexture] _BaseMap("City palette", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Town"
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_TempestSurface);
            SAMPLER(sampler_TempestSurface);
            float4 _TempestClimate; // cloud coverage, rainbow, settled snow, retained rain
            float4 _TempestHaze;    // horizon in linear light and storm intensity
            #include "TempestField.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                half4 illumination : TEXCOORD2;
                half4 surface : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 world = TransformObjectToWorld(input.positionOS);
                half3 normal = TransformObjectToWorldNormal(input.normalOS);
                half light = saturate(dot(normal, _MainLightPosition.xyz));
                half3 fill = lerp(half3(.36h, .465h, .64h), half3(.185h, .244h, .36h), _TempestHaze.w);
                half3 irradiance = fill * (.92h + .28h * normal.y);
                irradiance += half3(.108h, .067h, .038h) * saturate(.72h - normal.y) * (1.0h - _TempestHaze.w);
                irradiance += _MainLightColor.rgb * (.84h * light);
                float3 view = _WorldSpaceCameraPos - world;
                float distanceToEye = max(length(view), .01);
                view /= distanceToEye;
                half fog = smoothstep(5.5h - 2.5h * _TempestHaze.w, 40.0h - 10.0h * _TempestHaze.w, distanceToEye);
                half grazing = 1.0h - saturate(dot(normal, view));
                output.positionWS = world;
                output.positionCS = TransformWorldToHClip(world);
                output.uv = input.uv;
                output.illumination = half4(irradiance, light);
                output.surface = half4(normal.y, fog * (.65h + .16h * _TempestHaze.w), -view.y, grazing * grazing);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half4 paint = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half3 colour = paint.rgb * input.illumination.rgb;
                float3 p = input.positionWS;
                half up = input.surface.x;
                half4 weather = WeatherAt(p.xz);
                half wet = weather.b;
                half snow = weather.a;
                half storm = max(weather.r, weather.g * .63h);
                // Project the same drifting field onto roofs and streets. Use a
                // second, stationary projection for fine plaster and stone grain.
                float2 cloudUV = (p.xz + p.y * float2(-.61, -.56) - _TempestWind.xy) * .041;
                half shade = SAMPLE_TEXTURE2D(_TempestSurface, sampler_TempestSurface, cloudUV).r;
                shade = smoothstep(.60h - .3h * _TempestClimate.x, .86h - .3h * _TempestClimate.x, shade);
                shade *= (.10h + .34h * _TempestClimate.x) * (1.0h - .68h * _TempestHaze.w);
                shade = saturate(shade + storm * .32h);
                half3 grain = SAMPLE_TEXTURE2D(_TempestSurface, sampler_TempestSurface,
                    (p.xz + float2(.32, 1.15) * p.y) * .44).rgb;
                half occlusion = (1.0h - smoothstep(.33h, .96h, p.y)) * (1.0h - saturate(up));
                colour *= (.84h + .20h * grain.b + .12h * grain.g) * (1.0h - .42h * occlusion);
                // Palette alpha near .8 denotes glass. Reflect the upper sky
                // above eye level and keep lower storeys tinted by the street.
                half glazing = step(.70h, paint.a) * step(paint.a, .90h);
                half sky = smoothstep(-.075h, .29h, input.surface.z);
                half3 reflected = lerp(half3(.055h, .112h, .16h), _TempestHaze.rgb, sky);
                colour = lerp(colour, reflected, glazing * (.15h + .37h * input.surface.w + .12h * grain.r));
                if ((wet + snow) > .001h && up > .13h && p.y > .332)
                {
                    half3 detail = SAMPLE_TEXTURE2D(_TempestSurface, sampler_TempestSurface, p.xz * .251).rgb;
                    colour *= 1.0h - .20h * wet;
                    // The road mesh is only a few millimetres above the paving. Draw
                    // pools on those faces directly to avoid depth fighting in stereo.
                    half street = step(.351, p.y) * step(p.y, .375) * step(.97h, up);
                    half shore = (.18h + .335h * wet) - detail.r;
                    half puddle = smoothstep(-.018h, .014h, shore) * street * saturate(7.5h * wet);
                    half3 reflection = lerp(half3(.13h, .49h, .71h), half3(.075h, .21h, .35h), _TempestHaze.w);
                    reflection += half3(.51h, .63h, .67h) * smoothstep(.73h, .86h, detail.g);
                    reflection = lerp(reflection, _TempestHaze.rgb, .37h + .26h * input.surface.w);
                    reflection += half3(.84h, .36h, .15h) * _TempestDay.y * detail.g * .45h;
                    reflection += .118h * (1.0h - smoothstep(.00h, .038h, shore));
                    colour = lerp(colour, reflection, puddle * .91h);

                    // Slopes hold less snow. Irregular edges advance with accumulation,
                    // while tyre lanes stay darker along the principal avenue.
                    half track = 1.0h - smoothstep(.032h, .072h, abs(abs(p.x) - .235));
                    half retention = smoothstep(.14h, .61h, up);
                    half ground = detail.r * .57h + detail.b * .43h + .12h * (1.0h - up);
                    half drift = smoothstep(ground - .10h, ground + .08h, snow * 1.23h);
                    half cover = saturate(drift + snow * .30h) * retention * saturate(14.0h * snow);
                    cover *= 1.0h - street * (.08h + track * .52h);
                    half3 ice = half3(.77h, .91h, 1.0h) * (.93h + .12h * detail.b);
                    ice *= .44h + .56h * input.illumination.rgb;
                    colour = lerp(colour, ice, cover);
                }
                colour *= NightTint();
                colour *= 1.0h - shade * half3(1.0h, .91h, .73h);
                // Protect bright plaster and snow from hard clipping in sunlight.
                half peak = max(colour.r, max(colour.g, colour.b));
                colour *= rcp(1.0h + .53h * max(0.0h, peak - .77h));
                // Alpha 12 is an independently powered beacon or fire. The
                // remaining bulbs and occupied rooms lose light with the grid.
                half emergency = 1 - step(.002h, abs(paint.a - .04706h));
                half electric = 1 - step(.60h, paint.a);
                half offline = _TempestBlackout * electric * (1 - emergency);
                half3 lit = paint.rgb * (1.36h + .42h * (1 - _TempestDay.x)) + .045h;
                colour = lerp(lit, colour, saturate(paint.a * 1.38h));
                colour = lerp(colour, half3(.018h, .033h, .057h) * NightTint(), offline);
                // Diffuse ambient spill on wet paving fades with the grid.
                half pavement = step(.351, p.y) * step(p.y, .375) * step(.97h, up);
                half lamps = pavement * wet * (1 - _TempestDay.x) * (1 - _TempestBlackout);
                colour += half3(.38h, .16h, .045h) * lamps * smoothstep(.62h, .85h, grain.g);
                half3 air = _TempestHaze.rgb * half3(.77h, .9h, 1.0h);
                return half4(lerp(colour, air, input.surface.y), 1);
            }
            ENDHLSL
        }
    }
}
