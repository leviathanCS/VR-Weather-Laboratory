Shader "Tempest/Precipitation"
{
    Properties
    {
        _Motion("Motion", Vector) = (0, 0, 0, .22)
        _Amounts("Rain and snow", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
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
            float3 _TempestEye;

            CBUFFER_START(UnityPerMaterial)
                float4 _Motion;
                float4 _Amounts;
            CBUFFER_END

            struct Attributes
            {
                float3 seed : POSITION;
                float2 corner : TEXCOORD0;
                float4 variation : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                half3 shape : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // All flakes and drops are a single buffer. The only per-frame input is
            // weather state, so changing intensity never spawns particle objects.
            Varyings Vertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float flake = input.variation.r;
                float budget = lerp(.5, 1, _Amounts.z * .5);
                output.shape = half3(input.corner, flake);
                // One stereo-stable plane per streak. Each eye still projects it
                // independently, including while looking straight up or down.
                float3 observer = _WorldSpaceCameraPos;
                #if defined(USING_STEREO_MATRICES)
                    observer = _TempestEye;
                #endif
                // Skip the other particle population and all field fetches when
                // the last of the rain is only running down the tower glass.
                if ((flake < .3 && _Amounts.x < .002) || (flake > .7 && _Amounts.y < .002))
                {
                    output.positionCS = float4(-2,-2,0,1);
                    output.color = half4(0,0,0,0);
                    return output;
                }
                if (flake > .3 && flake < .7)
                {
                    // Beads stay on the physical window plane, never the camera.
                    float fall = frac(input.seed.z + _Motion.x * (.11 + .16 * input.variation.a));
                    float dew = _MeridianSurface.y;
                    fall = lerp(fall,.33+.38*input.seed.z,dew);
                    float slide = smoothstep(.34, 1, fall)*(1-dew);
                    float x = 6.7 * input.seed.x - 3.35 + .009 * sin(18 * fall);
                    float y = .68 + 2.75 * input.seed.y - slide * (.23 + .95 * input.seed.z);
                    float amount = max(WeatherAt(float2(x, 1.3)).r, _Amounts.w * .34);
                    float visible = saturate((amount - input.variation.g) * 18) * (1-smoothstep(1.02,1.29,observer.z));
                    visible *= smoothstep(.67, .82, y) * (1 - smoothstep(3.21, 3.35, y));
                    visible *= smoothstep(.01, .17, fall) * (1 - smoothstep(.84, 1, fall));
                    float width = (.009 + .016 * input.variation.b)*(1-.31*dew);
                    float2 xy = float2(x, y) + input.corner * float2(width, width * (1.17 + slide * 3.24)) * visible;
                    output.positionCS = TransformObjectToHClip(float3(xy, 1.294));
                    output.color = half4(.66h, .88h, 1, visible * .8);
                    output.shape = half3(input.corner, 2);
                    return output;
                }
                float size = .66 + input.variation.b * .75;
                float speed = .76 + input.variation.a * .52;
                float drizzle = _MeridianFall.x*(1-flake);
                speed *= 1-.49*drizzle;
                float hail=step(input.seed.z*.76+.03,_MeridianFall.z)*(1-flake);
                float3 p;
                float2 extent = float2(26, 20.25);
                p.xz = frac(input.seed.xz + _TempestWind.xy * speed * 1.66 / extent) * extent + float2(-13, 1.7);
                p.y = frac(input.seed.y - _Motion.x * speed * lerp(.98, .137, flake)) * 8.0 + .28;
                if(hail>.5)
                {
                    // Accelerating fall and a short rebound at the waterline.
                    float t=frac(input.seed.y+_Motion.x*speed*1.23);
                    float h=saturate(t/.76);
                    p.y=max(.398,_Motion.w+.035)+6.52*(1-h*h)+.38*sin(saturate((t-.76)/.24)*3.14159);
                    output.shape.z=3;
                }
                half2 local = WeatherAt(p.xz).rg;
                float density = lerp(local.x, local.y, flake);
                density = saturate(density*1.41);
                float2 delta = p.xz-_TempestWild.xy;
                float breeze = max(_Motion.z, _Motion.y*saturate(1-dot(delta,delta)*.023));
                float strength = saturate((density - input.variation.g) * 18.0);
                p.x += sin(_Motion.x * 2.3 + input.seed.z * 31.0) * .21 * flake;
                p.z += cos(_Motion.x * 1.63 + input.seed.x * 14.0) * .17 * flake;
                float3 eye = observer - p;
                // Keep both inspection points, controllers and the operator's face clear.
                float distanceToEye=length(eye);
                float fade = smoothstep(.9, 1.68, distanceToEye);
                fade *= saturate((p.y - _Motion.w) * 8.0) * saturate(8.28 - p.y);
                float radius = lerp(.0067, .033, flake) * size * (1.27 - .27 * budget);
                radius *= 1 + .83*smoothstep(8.0,22.0,distanceToEye);
                fade *= smoothstep(1.70, 2.04, p.z) * (1 - smoothstep(21.3, 21.95, p.z));
                // Fade the wrapped strip, preventing edge-to-edge pops over town.
                fade *= saturate((13-abs(p.x))*1.6);
                float3 right = float3(eye.z, 0, -eye.x);
                right *= rsqrt(max(.000001,dot(right,right)));
                radius=lerp(radius*(1-.38*drizzle),.031*size,hail);
                float3 up = lerp(float3(-.08 * breeze * _TempestWind.z, .139, -.08 * breeze * _TempestWind.w), float3(0, radius/size, 0), max(hail,flake));
                up*=1-.67*drizzle;
                float2 diamond = float2(input.corner.x - input.corner.y, input.corner.x + input.corner.y) * .7071;
                float2 corner = lerp(input.corner, diamond, flake * input.variation.a);
                p += (right * corner.x * radius + up * corner.y * size) * strength * fade;
                output.positionCS = TransformObjectToHClip(p);
                output.color = lerp(half4(.57h, .85h, 1, .79h), half4(.93h, .98h, 1, .96h), flake);
                output.color=lerp(output.color,half4(.795h,.924h,1,.97h),hail);
                output.color.rgb*=lerp(half3(.43h,.58h,.76h),half3(1,1,1),_TempestDay.x);
                output.color.rgb+=_TempestBurst.w*.21h;
                output.color.a *= fade * strength;
                return output;
            }
            half4 Fragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half2 b = input.shape.xy;
                if (input.shape.z>2.5)
                {
                    half edge=dot(b,b);
                    half light=saturate(.67h+.39h*b.y-.31h*b.x);
                    return half4(input.color.rgb*light+.33h*step(.86h,light),input.color.a*(1-smoothstep(.64h,1,edge)));
                }
                if (input.shape.z > 1.5)
                {
                    b.x*=1+.34h*max(0,b.y);
                    half radius = dot(b, b);
                    half highlight = saturate(1 - 4.5h * dot(b - half2(-.3h, .38h), b - half2(-.3h, .38h)));
                    half rim = smoothstep(.3h, .91h, radius);
                    half3 c = lerp(half3(.035h, .094h, .14h), input.color.rgb, saturate(.34h - b.y + highlight));
                    return half4(c, input.color.a * (.23h + .44h * rim + .7h * highlight) * (1 - smoothstep(.75h, 1, radius)));
                }
                half4 c=input.color;
                if(input.shape.z>.5)
                {
                    half radial=dot(b,b);
                    c.a *= 1-smoothstep(.33h,.96h,radial);
                    if(_TempestDay.w>.5)
                    {
                        half3 bands=abs(half3(b.x,b.x*.5h+b.y*.866h,b.x*.5h-b.y*.866h));
                        c.a*=1-.56h*smoothstep(.056h,.18h,min(bands.x,min(bands.y,bands.z)));
                    }
                }
                else
                {
                    half profile=saturate(1-b.x*b.x);
                    c.a*=profile*saturate((1.04h-b.y)*.77h)*(1-smoothstep(.72h,1.0h,-b.y));
                    c.rgb+=.31h*smoothstep(.52h,.95h,-b.y);
                }
                return c;
            }
            ENDHLSL
        }
    }
}
