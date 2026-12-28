Shader "Tempest/WorkshopSteel"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _TempestClimate;
            float4 _TempestSystems; // power loss, alarm, release intensity, tier
            float4 _TempestLamp;
            float4 _StationWeather; // overcast, ice, impact, time since release
            float4 _TempestDay;
            float4 _TempestInterior; // sunrise, sunset, desk fixture output, solar bearing
            TEXTURE2D(_PlantCoating);
            SAMPLER(sampler_PlantCoating);
            TEXTURE2D(_PlantTread);
            SAMPLER(sampler_PlantTread);

            struct Attr
            {
                float3 p:POSITION;
                half3 n:NORMAL;
                half4 c:COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Data
            {
                float4 p:SV_POSITION;
                float3 wp:TEXCOORD0;
                half3 n:TEXCOORD1;
                half4 c:COLOR;
                float2 brush:TEXCOORD2;
                half4 mat:TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Data Vert(Attr i)
            {
                Data o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.wp=TransformObjectToWorld(i.p);
                o.p=TransformWorldToHClip(o.wp);
                o.brush=(i.p.xy+i.p.z*float2(.89,.73))*float2(1.17,1.3);
                o.n=TransformObjectToWorldNormal(i.n);
                half3 c=i.c.rgb;
                half hi=max(c.r,max(c.g,c.b));
                half lo=min(c.r,min(c.g,c.b));
                half paint=saturate((hi-lo-.14h)*3.65h);
                half metal=(1-paint*.90h)*smoothstep(.10h,.63h,hi);
                // AO is baked into the opaque vertex alpha, emission uses zero.
                half ao=i.c.a;
                half bevel=saturate((1-max(abs(i.n.x),max(abs(i.n.y),abs(i.n.z))))*5.0h);
                o.c=half4(c*(c*(c*.305306h+.682171h)+.012523h),ao);
                // Dark seals and synthetic grips stay matte even on a restored station.
                o.mat=half4(paint,metal,bevel,smoothstep(.094h,.34h,hi));
                return o;
            }

            half4 Frag(Data i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half rank=_TempestSystems.w;
                half worn=1-rank*.86h;
                half release=_TempestSystems.z;
                half power=(1-_TempestSystems.x*.79h)*(1-release*.158h);
                half3 voltage=power+_TempestSystems.y*half3(.57h,.017h,.008h);
                half tread=step(i.wp.y,.0025)*step(.9h,i.n.y);
                float2 uv=lerp(i.brush,i.wp.xz*1.72,tread);
                float2 dx=ddx(uv),dy=ddy(uv);
                // Emissive hardware uses a dedicated vertex flag. Skip the texture and
                // reflected-light calculations for light strips, indicators and faceplates.
                UNITY_BRANCH if(i.c.a<.001h)
                {
                    half3 lampDelta=abs(i.wp-half3(2.435,2.539,-5.504));
                    half tube=step(lampDelta.x,.52h)*step(lampDelta.y,.029h)*step(lampDelta.z,.081h);
                    half outputGain=lerp(1,_TempestInterior.z,tube);
                    half circuit=step(3.42h,i.wp.y)*step(i.wp.y,3.49h);
                    half railPulse=1-smoothstep(.03h,.63h,abs(i.wp.z+5.73h-_StationWeather.w*5.2h));
                    half3 ramp=half3(.37,.84,1)*railPulse*circuit*step(.0h,_StationWeather.w);
                    return half4((i.c.rgb*(1.12h+release*.49h+rank*.22h)+ramp)*voltage*outputGain,1);
                }
                half3 view=normalize(GetWorldSpaceViewDir(i.wp));
                half3 n=normalize(i.n);
                half3 baseCol=i.c.rgb;
                half paint=i.mat.x;
                half alloy=i.mat.y;
                half bevel=i.mat.z;
                half finish=i.mat.w;
                half ao=i.c.a;
                half4 sampleData;
                UNITY_BRANCH if(tread>.5h)
                    sampleData=SAMPLE_TEXTURE2D_GRAD(_PlantTread,sampler_PlantTread,uv,dx,dy);
                else
                    sampleData=SAMPLE_TEXTURE2D_GRAD(_PlantCoating,sampler_PlantCoating,uv,dx,dy);

                // Height gradients are packed around 0.5. Keep the low-amplitude texture on
                // moving controls in object space and the stamped deck in world space.
                half2 grad=sampleData.rg-.5h;
                half3 delta=lerp(half3(grad.x,grad.y,grad.x*.89h+grad.y*.73h),
                                 half3(grad.x,0,grad.y),tread);
                n=normalize(n+delta*(.21h+worn*.12h+tread*.28h));
                half grime=sampleData.b-.52h;
                half wornEdge=bevel*saturate(1.23h-sampleData.a);
                half bare=smoothstep(.73h,.98h,sampleData.a+wornEdge*.18h)*(1-tread)*(.19h+.81h*finish);
                half oxidized=smoothstep(.69h,.89h,sampleData.a)*saturate(-grime*5)*(1-tread);
                half3 plate=lerp(half3(.33,.38,.40),half3(.57,.68,.74),rank);
                half3 metal=lerp(plate,half3(.18,.059,.019),oxidized*worn);
                half polish=saturate(alloy*.48h+grime*.72h+rank*.33h+bare*.4h);
                // Newer instruments retain the safety paint and acquire cleaner, brighter alloy.
                baseCol=lerp(baseCol,plate,(1-paint)*alloy*rank*.22h);
                baseCol*=1+grime*(.42h+worn*.38h);
                baseCol=lerp(baseCol,metal,bare*(.34h+.38h*bevel)*worn);
                baseCol*=1+sampleData.a*tread*.125h;

                float x=i.wp.x-(i.wp.x< -4?-7:i.wp.x>4?7:0);
                half side=abs(x);
                half z=i.wp.z;
                half y=i.wp.y;
                half front=abs(z+1.24h);
                half back=abs(z+5.33h);
                half nearDesk=min(front-.87h,back-.61h);
                half ground=1-smoothstep(.025h,.72h,y);
                half wallDistance=min(3.91h-side,min(z+6.02h,1.35h-z));
                half cove=saturate(1-wallDistance*1.3h);
                // Both banks of cabinets cast broad and then denser contact shadows.
                half deskDistance=max(side-1.6h,nearDesk);
                half shadow=1-ground*(.32h*saturate(1.05h-deskDistance)
                              +.45h*saturate(1-deskDistance*5.7h));
                // The raised base of each console and the low rubber wall skirt
                // have a tight contact penumbra inside the softer baked occlusion.
                half support=min(max(side-.452h,abs(z+1.33h)-.27h),max(side-.875h,abs(z+5.21h)-.33h));
                half contact=1-smoothstep(.008h,.172h,min(support,wallDistance));
                shadow*=1-.56h*contact*tread;
                half enclosure=(1-.31h*cove)*(1-.24h*smoothstep(3.19h,4.0h,y));
                half footing=1-.18h*(1-smoothstep(.03h,1.22h,y));
                half3 tint=i.wp.x>4?half3(1,.41,.13):i.wp.x< -4?half3(.12,.75,1):half3(.30,.91,.86);
                half panelDistance=min(abs(z+1.33h),abs(z+4.16h));
                half intensity=saturate(1-.17h*abs(side-1.80h)-.21h*panelDistance);
                half windowLight=saturate((z+4.6h)*.205h)*saturate(4.1h-abs(i.wp.x));
                half day=saturate(_TempestDay.x);
                half3 key=half3(.91,.935,1)*saturate(dot(n,half3(-.408,.756,-.51)));
                half3 fill=half3(.55,.74,.96)*saturate(dot(n,half3(.72,.49,.48)));
                half3 daylight=lerp(half3(.18,.29,.45),half3(1,.90,.70),day)*windowLight;
                half grey=_StationWeather.x;
                half ice=_StationWeather.y;
                half impact=_StationWeather.z;
                daylight=lerp(daylight,daylight*half3(.39,.66,1.18),grey);
                daylight+=windowLight*(ice*half3(.253,.492,.66)+impact*half3(.26,.64,.92));
                half3 indirect=half3(.149,.177,.212)+n.y*.071h+tint*(.036h+rank*.035h);
                half3 lighting=indirect+key*(.76h+.35h*intensity)+fill*.54h
                               +daylight*(.12h+.45h*saturate(n.z+.31h*n.y));
                // Long, angled daylight footprints from the observation window. Their
                // colour and bearing follow the same local solar arc as the outdoor sky.
                half east=_TempestInterior.w;
                half aperture=i.wp.x+(1.15h-z)*east*.58h;
                half beam=saturate(3.55h-abs(aperture))*saturate((z+6.6h)*.152h);
                half facingDay=saturate(dot(n,half3(.42h*east,.31h,.76h))+.42h);
                half3 lowSun=_TempestInterior.x*half3(.84,.46,.217)
                           +_TempestInterior.y*half3(.97,.277,.081);
                lighting*=lerp(half3(.694,.786,.92),half3(1,1,1),day);
                lighting+=lowSun*(.16h+beam*facingDay*.92h)*(1-grey*.81h);
                lighting*=1-grey*half3(.26,.11,.015);
                lighting+=beam*facingDay*half3(.094,.25,.32)*(impact+.36h*ice);
                half3 fixture=i.wp-half3(2.435,2.539,-5.504);
                half localLamp=saturate(1-dot(fixture.xz,fixture.xz)*1.32h)*saturate(1-abs(fixture.y)*.48h);
                lighting+=localLamp*half3(.48,.44,.319)*_TempestInterior.z;
                lighting*=1-.56h*localLamp*(1-_TempestInterior.z);
                half3 reflected=reflect(-view,n);
                half nv=saturate(dot(n,view));
                half edge=(1-nv)*(1-nv);
                // Rough reflection of the workshop strip lights and panoramic window.
                half horizon=1-smoothstep(.06h,.36h,abs(reflected.y-.58h));
                half band=1-smoothstep(.026h,.126h,abs(reflected.y-.62h));
                // Broaden sub-pixel highlights at grazing angles. The same normal and
                // mip footprint drive both the solid paint and its clear coat.
                half roughness=max(.0h,1-polish);
                half strip=1-smoothstep(.009h,.053h+.055h*roughness,abs(reflected.y-.64h));
                half lobe=saturate(dot(reflected,half3(-.46,.65,-.60)));
                half lobe4=lobe*lobe*lobe*lobe;
                half spot=lobe4*lobe4;
                half sheen=(.086h+.52h*alloy+.28h*polish+.07h*paint)*(.45h+.55h*finish);
                half3 shine=(half3(.59,.82,1.0)*(.083h*horizon+.092h*band+.105h*strip*polish)
                         +half3(1,.95,.89)*spot*(.10h+.29h*spot*spot)
                         +daylight*saturate(reflected.z-.54h)*.22h)*sheen;
                // Project the actual panoramic aperture onto the brushed finish.
                // Match the broad daylight and the narrow reflected top gasket.
                half3 ray=reflected*min(21.0h,max(0,1.16h-z)/max(.13h,reflected.z));
                half2 windowPos=abs(half2(i.wp.x,y-2.0h)+ray.xy);
                half blur=.19h+roughness*.38h;
                half apron=max(windowPos.x-3.31h,windowPos.y-1.26h);
                half apertureReflection=(1-smoothstep(-blur,blur,apron))*saturate(reflected.z*3.0h);
                half glint=1-smoothstep(.01h,blur,abs(windowPos.y-1.22h));
                shine+=daylight*apertureReflection*sheen*(.099h+glint*.32h)*(1-.77h*tread);
                shine+=edge*(half3(.075,.092,.115)+tint*.052h)*(.28h+.23h*finish+polish);
                shine+=bevel*(.015h+.042h*alloy)*plate;
                half3 col=(baseCol*lighting+shine)*enclosure*shadow*footing*ao*(.76h+.24h*ao);
                col*=1-.15h*saturate(_TempestClimate.x);
                half3 reflectedLED=tint*(.016h+.052h*rank+.112h*release);
                col+=reflectedLED*(edge+.24h)*ao*intensity;
                col*=voltage;
                col+=half3(.003,.008,.015)*_TempestSystems.x;
                if(_TempestLamp.w>.001)
                {
                    float3 offset=_TempestLamp.xyz-i.wp;
                    float d2=max(dot(offset,offset),.001);
                    half facing=saturate(dot(n,offset*rsqrt(d2))*.78h+.22h);
                    half falloff=saturate(1-d2*.29)*rcp(1+d2*2.7);
                    col+=half3(1,.87h,.66h)*(baseCol+.055h)*facing*falloff*(_TempestLamp.w*1.7);
                }
                return half4(col,1);
            }
            ENDHLSL
        }
    }
}
