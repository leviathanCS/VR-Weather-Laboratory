Shader "Tempest/HorizonCity"
{
    Properties
    {
        [HideInInspector] _Civic("District response", Vector) = (0.7,1,1,1)
        [HideInInspector] _WindSupply("Wind farm test", Float) = 0
        [HideInInspector] _Basin("Freshwater catchment", Vector) = (0,0,0,0)
        [NoScaleOffset] _LightField("Ground lighting", 2D) = "black" {}
        [NoScaleOffset] _Reflection("Waterfront", 2D) = "black" {}
        [NoScaleOffset] _Masonry("Masonry", 2D) = "white" {}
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
            TEXTURE2D(_LightField);
            SAMPLER(sampler_LightField);
            TEXTURE2D(_Reflection);
            SAMPLER(sampler_Reflection);
            TEXTURE2D(_Masonry);
            SAMPLER(sampler_Masonry);
            CBUFFER_START(UnityPerMaterial)
                float4 _Pulse;
                float4 _Civic; // reservoir, electric circuits, nature, commerce
                float _WindSupply;
                float4 _Basin; // local freshwater centre XZ, inverse radii
                float4 _Legacy; // structural damage, freeze, burn, crop condition
                float4 _Zone; // burn origin xz, region, construction
            CBUFFER_END
            TEXTURE2D(_TempestSurface);
            SAMPLER(sampler_TempestSurface);
            float4 _TempestClimate; // cloud coverage, rainbow, settled snow, retained rain
            float4 _TempestHaze;    // horizon in linear light and storm intensity
            #include "../../Weather/Resources/TempestField.hlsl"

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
                half3 normal : TEXCOORD4;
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
                half3 fill = lerp(half3(.273h, .367h, .536h), half3(.164h, .232h, .33h), _TempestHaze.w);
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
                output.normal = normal;
                output.illumination = half4(irradiance, light);
                output.surface = half4(normal.y, fog * (.65h + .16h * _TempestHaze.w), -view.y, grazing * grazing);
                return output;
            }

            half IsFinish(half channel,half material)
            {
                return 1.0h - step(1.7h,abs(channel-material));
            }

            // Ray projected into a baked orthographic view of the opposite shore.
            // Each eye has an independent ray. There is no secondary camera pass.
            half4 Canal(float3 p,half3 dye,half4 weather,half lamp)
            {
                float3 view=normalize(p-GetCameraPositionWS());
                half2 wave=SAMPLE_TEXTURE2D(_TempestSurface,sampler_TempestSurface,
                    p.xz*float2(.33,1.3)+_Time.y*float2(.028,-.076)).rg-.5h;
                half2 crossWave=SAMPLE_TEXTURE2D(_TempestSurface,sampler_TempestSurface,
                    p.zx*float2(1.64,.52)+_Time.y*float2(.073,.021)).gb-.5h;
                wave+=crossWave*(.54h+weather.r*.8h);
                float travel=max(0,8.22-p.z)/max(.18,view.z);
                float2 hit=p.xy+float2(view.x,-view.y)*travel+wave*float2(.19,.62);
                float2 uv=hit*float2(.046875,.166667)+float2(.5,0);
                half4 skyline=SAMPLE_TEXTURE2D(_Reflection,sampler_Reflection,uv);
                half visible=skyline.a*smoothstep(.04h,.47h,view.z)*step(5.71,p.z)*step(p.z,7.77)*step(hit.y,5.95);
                half3 environment=lerp(_TempestHaze.rgb*.83h,skyline.rgb*NightTint(),visible);
                half fresnel=saturate(1.0h+view.y+wave.x*.24h);
                half3 albedo=dye*(.58h+wave.y*.14h)*NightTint();
                half3 result=lerp(albedo,environment,.13h+.55h*fresnel*fresnel);
                half spark=smoothstep(.28h,.44h,wave.x*.57h+wave.y*.64h);
                half shimmer=saturate(dot(normalize(float3(-view.x,-view.y,-view.z)),
                    reflect(-_TempestSolar.xyz,half3(0,1,0))));
                result+=spark*(.057h+.43h*shimmer*shimmer)*_TempestDay.x;
                result+=half3(.81h,.45h,.19h)*lamp*(.4h+spark)*(1-_TempestDay.x)*(1-_TempestBlackout)*_Civic.y;
                result*=1-.31h*_TempestHaze.w;
                // Expose an uneven silt band when the district draws down its
                // freshwater. Salt water, ice floes and shipping lanes stay open.
                if(_Basin.z>0 && _Civic.x<.70 && _Legacy.y<.46)
                {
                    half2 basinUV=(p.xz-_Basin.xy)*_Basin.zw;
                    half radius=dot(basinUV,basinUV);
                    half grain=SAMPLE_TEXTURE2D(_TempestSurface,sampler_TempestSurface,p.xz*.78).b;
                    half level=smoothstep(.04h,.70h,_Civic.x);
                    half silt=radius*.86h+grain*.19h-level*1.35h;
                    half3 mud=lerp(half3(.183h,.105h,.055h),half3(.62h,.40h,.20h),
                        saturate(silt*2+grain*.24h))*NightTint();
                    half shore=smoothstep(-.044h,.037h,silt)*(1-smoothstep(1.05h,1.4h,radius));
                    result=lerp(result,mud*(.7h+grain*.58h),shore*(1-.69h*weather.b));
                }
                if(_Legacy.y>.015)
                {
                    half3 grain=SAMPLE_TEXTURE2D(_Masonry,sampler_Masonry,p.xz*.19).rgb;
                    half shelf=smoothstep(grain.b-.3h,grain.b+.27h,_Legacy.y*1.35h)*saturate(_Legacy.y*5);
                    half3 sheet=half3(.448h,.742h,.862h)*(.69h+.36h*grain.r)*NightTint();
                    sheet+=.21h*smoothstep(.72h,.85h,grain.b);
                    result=lerp(result,sheet,shelf);
                }
                result=MeridianGround(p,1.0h,result,1.0h);
                return half4(lerp(result,_TempestHaze.rgb,smoothstep(12,48,distance(GetCameraPositionWS(),p))),1);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half4 paint = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half3 colour = paint.rgb * input.illumination.rgb;
                float3 p = input.positionWS;
                half up = input.surface.x;
                half4 weather = WeatherAt(p.xz);
                half4 atlas=SAMPLE_TEXTURE2D(_LightField,sampler_LightField,p.xz*float2(.03125,.04166667)+float2(.5,0));
                half kind=paint.a*255;
                if(IsFinish(kind,244)>.5h) return Canal(p,paint.rgb,weather,atlas.a);
                if(IsFinish(kind,24)>.5h)
                {
                    half crust=SAMPLE_TEXTURE2D(_TempestSurface,sampler_TempestSurface,
                      p.xz*float2(.42,.253)+float2(.027,_Time.y*.14)).r;
                    half3 incandescent=paint.rgb*(.82h+.98h*crust);
                    return half4(lerp(incandescent,half3(.137h,.041h,.028h),smoothstep(.59h,.77h,crust)),1);
                }
                half wet = weather.b;
                half snow = weather.a*(1-step(.729,frac(input.uv.y*32.0)));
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
                // Mipmapped, world-aligned finishes. The palette index carries
                // the material family on every batch including moving parts.
                half3 n=input.normal;
                float2 wall=float2(abs(n.z)>abs(n.x)?p.x:p.z,p.y);
                half4 tile=SAMPLE_TEXTURE2D(_Masonry,sampler_Masonry,
                    (abs(up)>.60h ? p.xz : wall)*float2(.705,.705));
                half aggregate=tile.b-.54h;
                half foliage=IsFinish(kind,190);
                half tarmac=IsFinish(kind,180);
                half stone=IsFinish(kind,219);
                half roof=IsFinish(kind,235);
                half brick=IsFinish(kind,169);
                half wood=IsFinish(kind,227);
                // Resolve repeated details to their mean as they approach a
                // pixel in either eye. Keep plaster and brick distinct up close.
                half verticalDetail=saturate(1.0h-fwidth(p.y)*23.0h);
                half plank=lerp(.76h,smoothstep(.08h,.16h,abs(frac(p.y*11)-.5h)),verticalDetail);
                half plaster=IsFinish(kind,213);
                half patina=plaster*(.26h*(grain.r-.5h)+.18h*aggregate);
                patina-=saturate(plaster+brick+stone)*occlusion*(.16h+.12h*grain.r);
                colour*=1.0h + patina + aggregate*(.14h+.55h*tarmac+.35h*foliage)
                    + tarmac*(grain.b-.5h)*.31h
                    + stone*(tile.g-.79h)*.59h+roof*(tile.a-.75h)*.89h
                    + brick*(tile.r-.8h)*.64h+wood*((plank-.8h)*.16h+(grain.b-.5h)*.31h);
                // Cool understorey, warm upper leaves and a translucent edge.
                half crown=saturate(.49h+.44h*up+(grain.b-.5h)*.55h);
                colour*=lerp(half3(1,1,1),lerp(half3(.63h,.79h,.92h),half3(1.1h,1.04h,.85h),crown),foliage);
                colour+=half3(.59h,.77h,.44h)*foliage*input.surface.w*(.019h+.049h*crown);
                half decline=(1-_Civic.z)*foliage;
                colour=lerp(colour,half3(.327h,.174h,.064h)*input.illumination.rgb,
                            decline*(.38h+.54h*grain.r));
                // Palette alpha near .8 denotes glass. Reflect the upper sky
                // above eye level and keep lower storeys tinted by the street.
                half glazing = IsFinish(kind,204);
                half sky = smoothstep(-.075h, .29h, input.surface.z);
                half3 reflected = lerp(half3(.055h, .112h, .16h), _TempestHaze.rgb, sky);
                half band=smoothstep(.46h,.52h,grain.r)*(1-smoothstep(.5h,.75h,grain.r));
                reflected+=half3(.076h,.094h,.12h)*band;
                // Independently tinted panes retain the stable building circuit ID.
                reflected*=.81h+.27h*frac(input.uv.x*32.0);
                reflected+=half3(.19h,.13h,.076h)*_TempestDay.y*sky;
                colour = lerp(colour, reflected, glazing * (.21h + .48h * input.surface.w + .08h * grain.r));
                half edge=saturate(_MainLightPosition.x/max(_MainLightPosition.y,.12h)*.67h);
                half west=saturate(-_MainLightPosition.x/max(_MainLightPosition.y,.12h)*.56h);
                half shadow=lerp(lerp(atlas.r,atlas.g,west),atlas.b,edge);
                shadow*=1-smoothstep(.38h,1.34h,p.y);
                shadow*=.42h+.52h*saturate(up);
                shadow*=1-.74h*_TempestClimate.x;
                colour*=1.0h-.10h*atlas.r*occlusion;
                if ((wet + snow) > .001h && up > .13h && p.y > .332)
                {
                    half3 detail = SAMPLE_TEXTURE2D(_TempestSurface, sampler_TempestSurface, p.xz * .251).rgb;
                    colour *= 1.0h - .20h * wet;
                    // The road mesh is only a few millimetres above the paving. Draw
                    // pools on those faces directly to avoid depth fighting in stereo.
                    half street = step(.351, p.y) * step(p.y, .375) * step(.97h, up);
                    half shore = (.18h + .335h * wet) - detail.r;
                    half puddle = smoothstep(-.026h, .021h, shore) * street * saturate(7.5h * wet);
                    half3 reflection = lerp(half3(.13h, .49h, .71h), half3(.075h, .21h, .35h), _TempestHaze.w);
                    reflection += half3(.51h, .63h, .67h) * smoothstep(.73h, .86h, detail.g);
                    reflection = lerp(reflection, _TempestHaze.rgb, .37h + .26h * input.surface.w);
                    reflection += half3(.84h, .36h, .15h) * _TempestDay.y * detail.g * .45h;
                    reflection += .118h * (1.0h - smoothstep(.00h, .038h, shore));
                    half gloss = saturate(.38h+.54h*input.surface.w+.12h*detail.b);
                    colour = lerp(colour, reflection, puddle * gloss);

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
                colour*=1-shadow*half3(.58h,.49h,.355h);
                colour *= NightTint();
                colour *= 1.0h - shade * half3(1.0h, .91h, .73h);
                // Protect bright plaster and snow from hard clipping in sunlight.
                half peak = max(colour.r, max(colour.g, colour.b));
                colour *= rcp(1.0h + .53h * max(0.0h, peak - .77h));
                // Alpha 12 is an independently powered beacon or fire. The
                // remaining bulbs and occupied rooms lose light with the grid.
                half emergency = 1 - step(.002h, abs(paint.a - .04706h));
                half electric = 1 - step(.60h, paint.a);
                // Each facade pane has a fixed circuit. Restore light in groups,
                // independent of the viewing eye and distance. Emergency lights
                // remain visible throughout a grid failure.
                // Use a continuous mask here. The mobile compiler can otherwise
                // reuse a min16 predicate for the branch and the supply mix.
                float grid=_Civic.y*(1.0-_TempestBlackout);
                // When returning power from the wind farm the streets switch on
                // in order from the western substation to the far quay.
                UNITY_BRANCH if(_WindSupply>.5)
                {
                    float reach=saturate((p.x+.18*p.z+8.8)*.047);
                    grid=saturate((grid-reach*.61)*2.57);
                }
                float circuit=frac(input.uv.x*32.0);
                float room=1.0-saturate(abs((float)kind-107.0)*2.0);
                float supply=lerp(saturate(2.0*grid),smoothstep(circuit-.055,circuit+.055,grid),room);
                float offline=(1.0-supply)*electric*(1.0-emergency);
                half3 lit=paint.rgb*(1.15h+.67h*(1-_TempestDay.x))+.035h;
                float blinds=lerp(.90, .68+.32*smoothstep(.1,.22,abs(frac(p.y*19.0)-.5)),verticalDetail);
                lit*=lerp(1.0,blinds*(1.0-.48*_TempestDay.x),room);
                colour = lerp(lit, colour, saturate(paint.a * 1.38h));
                colour = lerp(colour, half3(.018h, .033h, .057h) * NightTint(), offline);
                // Dark glass in a shutdown, then additional occupied storefronts
                // after dusk as the commercial district recovers.
                colour*=1-glazing*(1-grid)*.77h;
                half tenants=glazing*(1-_TempestDay.x)*smoothstep(.66h,.96h,circuit)*grid*_Civic.w;
                colour=lerp(colour,half3(.982h,.545h,.193h),tenants*.77h);
                half recovered=glazing*grid*_WindSupply*smoothstep(.35h,.62h,circuit);
                colour=lerp(colour,half3(1,.486h,.092h),recovered*.89h);
                // Diffuse ambient spill on wet paving fades with the grid.
                half pavement = step(.351, p.y) * step(p.y, .375) * step(.97h, up);
                half lamps = pavement * wet * (1 - _TempestDay.x) * grid;
                colour += half3(.38h, .16h, .045h) * lamps * smoothstep(.62h, .85h, grain.g);
                half night=(1-.93h*_TempestDay.x)*grid;
                half bulb=atlas.a*(1-smoothstep(.42h,1.34h,p.y));
                colour+=half3(.57h,.294h,.105h)*night*bulb*(.34h+.38h*wet+.16h*grain.r);
                if(_Legacy.z>.001)
                {
                    float reach=_Legacy.z*lerp(7.5,14.0,1.0-saturate(abs(_Zone.z-4.0)));
                    half scorched=1-smoothstep(reach-.64h,reach+.69h,distance(p.xz,_Zone.xy)+grain.r*.28h);
                    half surfaceMask=saturate(foliage+(1-smoothstep(.43h,.98h,p.y))*.69h+wood*.58h);
                    colour=lerp(colour,half3(.042h,.034h,.034h)*NightTint(),surfaceMask*scorched*.93h);
                }
                colour=MeridianGround(p,up,colour,0.0h);
                // A short signal runs away from the station on successful release.
                half sweep=abs(distance(p.xz,_Pulse.xy)-_Pulse.z);
                colour+=half3(.033h,.27h,.33h)*_Pulse.w*(1-smoothstep(0,.39h,sweep))*saturate(up);
                half3 air = _TempestHaze.rgb * half3(.77h, .9h, 1.0h);
                input.surface.y=saturate(input.surface.y+storm*.085h+smoothstep(8.0,32.0,p.z)*.135h);
                return half4(lerp(colour, air, input.surface.y), 1);
            }
            ENDHLSL
        }
    }
}
