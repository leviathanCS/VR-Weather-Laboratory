Shader "WeatherLab/Observatory"
{
    Properties
    {
        _Parquet("Oak parquet",2D)="white" {}
        _ParquetARM("Parquet ARM",2D)="white" {}
        _ParquetNormal("Parquet normals",2D)="gray" {}
        _Veneer("Oak veneer",2D)="white" {}
        _Setts("Paving",2D)="gray" {}
        _SettNormals("Paving normals",2D)="gray" {}
        _Masonry("Sandstone",2D)="gray" {}
        _MasonryNormals("Sandstone normals",2D)="gray" {}
        _Stucco("Stucco",2D)="white" {}
        _Clay("Terracotta",2D)="gray" {}
        _Slate("Slate",2D)="gray" {}
        _ARM("Occlusion Roughness Metal",2D)="white" {}
        _NormalGL("Normal",2D)="gray" {}
        _Noise("Noise", 2D) = "gray" {}
        _LakeMirror("Lake reflection", 2D) = "black" {}
        _SunDepth("Window depth", 2D) = "white" {}
        _SunMapped("Desktop shadows", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma multi_compile_local _ WL_CITY
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            sampler2D _Parquet, _ParquetARM, _ParquetNormal, _Veneer;
            sampler2D _Noise, _ARM, _NormalGL;
            float4 _WeatherExtra; // clouds, snowfall, snow cover and eastward wind component
            float4 _Station; // tablet, storm, water, limited supply
            float _Fidelity;
            sampler2D _LakeMirror;
            sampler2D _SunDepth;
            float4 _SunDepth_TexelSize;
            float4x4 _LightSpace;
            float _SunMapped;
            float4 _Climate; // day, sunset, extinction, rain
            float4 _Solar;   // direction and flash
            float4 _Breeze;  // speed, wetness, hour, simulation time
            struct Attributes
            {
                float3 pos:POSITION;
                float3 n:NORMAL;
                float4 c:COLOR;
                float2 uv:TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 pos:SV_POSITION;
                float3 p:TEXCOORD0;
                float3 n:TEXCOORD1;
                float4 c:COLOR;
                float type:TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings vert(Attributes a)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(a);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                if(a.uv.x==15)
                {
                    float stepPhase=sin(_Breeze.w*5+unity_ObjectToWorld._m03*.33);
                    a.pos.z+=sign(a.pos.x)*(.32*stepPhase-.14)*saturate(1-a.pos.y/.72);
                }
                o.p = TransformObjectToWorld(a.pos);
                if (a.uv.x==13)
                {
                    float bend=sin(_Breeze.w*2.7+o.p.z*.15+o.p.x*.22);
                    o.p.x+=_WeatherExtra.w*_Breeze.x*(.2+.22*bend)*saturate((o.p.y+26)/9);
                }
                o.n = TransformObjectToWorldNormal(a.n);
                o.pos = TransformWorldToHClip(o.p);
                o.type = a.uv.x==15?3:a.uv.x;
                o.c = a.c;
                return o;
            }
            float noise(float2 p){return tex2D(_Noise,p/256).r;}
            float3 haze()
            {
                float3 sky = lerp(float3(.105,.18,.29),float3(.84,.924,.966),_Climate.x);
                return lerp(lerp(sky,float3(1,.659,.427),_Climate.y*.85),float3(.45,.55,.63)*(.4+.6*_Climate.x),_WeatherExtra.x*.84);
            }
            float3 atmosphere(float3 rd)
            {
                float3 high = lerp(float3(.027,.067,.175),float3(.17,.53,.798),_Climate.x);
                high = lerp(high,float3(.22,.31,.405),_WeatherExtra.x*.86);
                float h = max(0,rd.y);
                float3 c = lerp(haze(),high,saturate(pow(h,.62)*1.48));
                float glow = saturate(dot(rd,_Solar.xyz));
                float2 uv = rd.xz / (h+.075)*1.09 + float2(_Breeze.w*(.013+.038*_Breeze.x)*_WeatherExtra.w,_Breeze.w*.005);
                float clouds = noise(uv)*.53+noise(uv*2.7)*.255+noise(uv*5.7)*.135+noise(uv*13)*.08;
                float cloudCover = smoothstep(.44-.25*_WeatherExtra.x,.65-.18*_WeatherExtra.x,clouds)*smoothstep(.0,.12,h);
                float3 cloudColor = lerp(float3(.13,.21,.33),float3(1,.997,.96),_Climate.x);
                cloudColor = lerp(cloudColor,float3(1,.72,.56),_Climate.y*.7);
                cloudColor = lerp(cloudColor,float3(.4,.51,.61)*(.4+.6*_Climate.x),_WeatherExtra.x);
                c = lerp(c,cloudColor*(1.15-.3*clouds),cloudCover*.97);
                c += (1-_WeatherExtra.x)*(.6+.4*_Climate.x)*(pow(glow,12)*.17+pow(glow,220)*.45+smoothstep(.99965,.99979,glow)*.9)*float3(1,.86,.54);
                float stars = smoothstep(.982,1,noise(floor(rd.xy*620)+.5))*pow(1-_Climate.x,5)*.8;
                c += stars*(1-cloudCover)*saturate(h*4);
                float moon=saturate(dot(rd,normalize(float3(-.29,.29,1))));
                c+=(.14*pow(moon,76)+.89*smoothstep(.99942,.99955,moon))*(1-_Climate.x)*(1-_WeatherExtra.x)*float3(.84,.9,1);
                return c;
            }
            float band(float u,float w)
            {
                return 1-smoothstep(w,w+fwidth(u),abs(frac(u+.5)-.5));
            }
            float streaks(float2 uv, float t)
            {
                uv.x += uv.y * (.42 * _Breeze.x * _WeatherExtra.w);
                uv *= float2(232, 12);
                float rnd=noise(float2(floor(uv.x)+.5,23.5));
                uv.y += t*(10+5*rnd)+rnd*31;
                float r = noise(floor(uv)+.5);
                float2 d = frac(uv);
                return step(.79,r) * saturate(1-abs(d.x-.5)*4.1) * saturate(1-abs(d.y-.5)*(3+5*rnd));
            }
            float roomShadow(float3 p,float3 n)
            {
                if(_SunMapped<.5)
                {
                    float3 atPane=p+_Solar.xyz*(5.49-p.z)/max(.1,_Solar.z);
                    return smoothstep(0,.08,atPane.y)*(1-smoothstep(4.13,4.22,atPane.y))*
                        (1-smoothstep(7.7,7.88,abs(atPane.x)));
                }
                float3 pos=mul(_LightSpace,float4(p+n*.034,1)).xyz+.5;
                float lit=0;
                [unroll] for(int j=-1;j<=1;j++)
                [unroll] for(int k=-1;k<=1;k++)
                {
                    float2 uv=pos.xy+float2(j,k)*_SunDepth_TexelSize.xy;
                    lit+=step(pos.z-.0012,tex2Dlod(_SunDepth,float4(uv,0,0)).r);
                }
                return lit/9;
            }
            float contactBox(float2 p,float2 halfSize,float radius)
            {
                float2 delta=max(abs(p)-halfSize,0);
                return exp(-length(delta)/radius);
            }
            #if defined(WL_CITY)
            #include "CityLighting.hlsl"
            #endif
            float4 frag(Varyings i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 p=i.p;
                float3 n=normalize(i.n);
                float3 dir=p-GetCameraPositionWS();
                float dist=length(dir);
                float3 rd=dir/dist;
                float d=_Climate.x, s=_Climate.y, rain=_Climate.w-_WeatherExtra.y, flash=_Solar.w;
                float3 c=i.c.rgb;
                int t=(int)round(i.type);
                float3 fog=haze();
                float sunStrength=d*(1-_WeatherExtra.x*.68);
                float cover=_WeatherExtra.z;
                float wet=_Breeze.y;
                if (t==11)
                {
                    c = atmosphere(rd);
                    c = lerp(c,fog,saturate((_Climate.z-.0011)*23)*.96);
                    c *= 1-rain*.22;
                    c += flash*(.085+.30*pow(saturate(dot(rd,normalize(float3(-.18,.27,1)))),56));
                }
                else if (t==12)
                {
                    float2 uv=p.xz;
                    float time=_Breeze.w;
                    float detail=noise(uv*float2(.42,3.8)+time*float2(.23,.72));
                    float wave=noise(uv*float2(.23,1.52)-time*.27)*.62+detail*.38;
                    float3 refl=reflect(rd,normalize(float3((detail-.5)*.045,1,(wave-.5)*(.07+rain*.17))));
                    float2 reflectedUV=.5+float2(rd.x,-rd.y)/(max(.05,rd.z)*float2(4,2));
                    reflectedUV+=float2(detail-.5,wave-.5)*float2(.004,.016)*(1+rain*2+_Breeze.x);
                    float3 sky=LinearToSRGB(tex2D(_LakeMirror,saturate(reflectedUV)).rgb);
                    sky=_Fidelity<.5?haze():lerp(atmosphere(refl),sky,smoothstep(.18,.61,rd.z));
                    float shimmer=pow(saturate(dot(refl,_Solar.xyz)),350);
                    float shoreline=smoothstep(.22,.01,abs(rd.y));
                    float3 lake=lerp(float3(.028,.115,.155),float3(.13,.505,.527),d);
                    c=lerp(lake,sky,.46+.32*shoreline+.12*wave);
                    c+=float3(1,.86,.6)*shimmer*.61*sunStrength;
                    c+= (wave-.48)*(.08+.17*rain)+smoothstep(.73,.88,detail)*(.035+.12*rain);
                    c=lerp(c,fog,1-exp(-dist*_Climate.z));
                    c*=1-.23*rain;
                    c+=flash*.095;
                }
                #if defined(WL_CITY)
                else c=shadeCity(p,n,rd,c,t,dist);
                #else
                else if (t==2 || t==4)
                {
                    if(t==2 && p.z<4.4 && c.g>.65 && c.b>.72)
                    {
                        float alert=max(_Station.y,_Station.w*step(_Station.z,.08));
                        c*=.81+.16*_Station.x+.055*sin(_Time.y*2+p.x+p.z);
                        c=lerp(c,float3(1,.34,.15),alert*(.53+.33*sin(_Time.y*3)));
                    }
                    if(t==4) c=lerp(c,float3(1,.675,.25),saturate(1-d+.24*rain)*(.62+.38*step(.42,noise(floor(p.xy*.51)))));
                    if(t==4) c=lerp(c,fog,1-exp(-dist*_Climate.z));
                }
                else if (t==3 || t==8 || t==9 || t==13)
                {
                    float facing = saturate(dot(n,normalize(float3(-.6,.68,-.38))));
                    float variation = noise(p.xz*.19+p.y*.05);
                    c*=lerp(float3(.205,.31,.48),float3(.9,.98,1.03),d);
                    c*=.81+.38*facing+.17*(variation-.5);
                    c*=lerp(float3(1,1,1),float3(1.3,.85,.66),s*.8);
                    if(t==13) c*=.82+.24*variation;
                    if(t==3)
                    {
                        c*=.78+.22*saturate((p.y+26)*.24);
                        float2 stoneUV=abs(n.x)>.64?p.zy:p.xy;
                        float2 blocks=stoneUV*float2(1.31,2.85);
                        blocks.x+=.5*frac(floor(blocks.y)*.5)*2;
                        float2 courses=abs(frac(blocks)-.5);
                        float masonry=.88+.16*noise(floor(blocks)+.5)-.12*smoothstep(.45,.5,max(courses.x,courses.y));
                        float monument=step(-46.5,p.x)*step(p.x,17.2)*step(112,p.z)*step(p.z,151);
                        c*=lerp(1,masonry,monument);
                        float beam=.45+.55*pow(abs(sin(p.x*.39+p.z*.08)),3);
                        c+=float3(.56,.31,.095)*monument*beam*saturate(1-d)*saturate(1-(p.y+26)/82)*saturate(i.c.r*1.8);
                    }
                    if(t==8)
                    {
                        float seam=band(p.x/.61,.026);
                        c*=1-.17*seam;
                        c+=.07*sunStrength*pow(1-abs(dot(rd,n)),3);
                    }
                    if(t==8 || t==9) c*=1-.24*_Breeze.y;
                    if(t==9)
                    {
                        // Analytic contact and directional shadow of the nave on the paving.
                        float2 q=p.xz-float2(-14,133);

                        float2 offset=float2(-6*_Solar.x,-6-12*(1-_Solar.y));
                        float2 rect=abs(q-offset*.5+float2(2,0))-float2(27,12)-abs(offset)*.5;
                        float shade=1-smoothstep(-.4,.85,max(rect.x,rect.y));
                        float ao=exp(-length(max(abs(q+float2(2,0))-float2(27,12),0))*.46);
                        c*=1-.14*ao-.31*sunStrength*shade;
                        float2 lamp=float2(p.x-(-63),frac((p.z-32)/18+.5)*18-9);
                        float2 lampB=float2(p.x-32-round((p.z-32)/18),lamp.y);
                        float spill=exp(-min(dot(lamp,lamp),dot(lampB,lampB))*.052);
                        c+=float3(.46,.29,.12)*spill*(1-d)*step(23,p.z)*step(p.z,185);
                        c*=.96+.07*noise(floor(p.xz*4)+.5);
                        float mortar=max(band(p.x/.84,.015),band(p.z/.84,.015));
                        c*=1-.16*mortar*(1-smoothstep(46,102,dist));
                        float pools=smoothstep(.48,.62,noise(p.xz*.19)+.13*noise(p.xz*1.1))*wet;
                        c=lerp(c,fog*.73,pools*.78);
                        c+=pools*.17*pow(1-abs(rd.y),4);
                    }
                    if(t==8 || t==9 || t==13)c=lerp(c,float3(.88,.95,1)*(.35+.65*d),cover*saturate(abs(n.y)+.4*variation));
                    c*=1-_WeatherExtra.x*.19;
                    c=lerp(c,fog,1-exp(-dist*_Climate.z));
                    c+=flash*.16;
                }
                else
                {
                    float3 an=abs(n);
                    float2 uv=an.y>.66?p.xz:(an.z>.66?p.xy:p.zy);
                    float grain=noise(uv*550);
                    float sun=saturate(dot(n,_Solar.xyz));
                    float fromWindow=saturate((p.z+5.4)/9.6);
                    float edge=min(6.03-abs(p.x),min(p.y,4.22-p.y));
                    float occlusion=lerp(.72,1,smoothstep(0,.39,edge));
                    float direct=0;
                    if(sun>.01 && d>.005) direct=sun*roomShadow(p,n)*sunStrength*(1-.64*_Climate.w);
                    if(t==5)
                    {
                        float2 pods=float2(abs(p.x)-2.328,p.z-.14);
                        float2 base=p.xz-float2(0,-.17);
                        float ao=max(contactBox(pods,float2(.55,.67),.23),contactBox(base,float2(.74,.49),.22));
                        ao=max(ao,contactBox(float2(abs(p.x)-6.96,p.z+1.12),float2(.78,4.58),.18));
                        occlusion=1-.71*ao;
                        occlusion*=.69+.31*saturate((5.48-p.z)*2);
                        float3 reflected=reflect(rd,n);
                        float3 pane=p+reflected*(5.49-p.z)/max(.04,reflected.z);
                        float glass=step(.02,reflected.z)*(1-smoothstep(3.4,4.3,pane.y))*
                            (1-smoothstep(7.3,8.1,abs(pane.x)));
                        c=LinearToSRGB(tex2D(_Parquet,uv*.29).rgb)*float3(.87,.86,.84);
                        c+=glass*float3(.085,.095,.105)*(.13+.87*d);
                    }
                    if(t==1)
                    {
                        if(abs(p.y-.9)<.004)
                        {
                            float tank=contactBox(p.xz-float2(2.58,-.22),float2(.29,.19),.065);
                            float plants=max(length(float2(abs(p.x-.185)-2.465,p.z-.53))-.108,0);
                            occlusion*=1-.5*max(tank,exp(-plants*10));
                        }
                        float2 wood=an.y>.66 || abs(p.z)<.7?uv:uv.yx;
                        c=lerp(c,LinearToSRGB(tex2D(_Veneer,wood*.75).rgb),.78);
                    }
                    if(t==10) c*=.88+.20*grain;
                    if(t==0) c*=.985+.018*noise(uv*52)+.018*grain;
                    if(t==6) c*=.95+.09*noise(uv*float2(8,390));
                    float3 ambientColour=lerp(float3(.48,.57,.72),float3(.84,.9,.98),d);
                    float3 light=(.63+.13*n.y+.07*n.z)*ambientColour;
                    float2 toRail=float2(4.87-abs(p.x),4.01-p.y);
                    float rail=exp(-abs(toRail.x)*1.6/(.35+.48*max(0,toRail.y)));
                    light+=float3(.34,.35,.34)*rail*(.55+.45*n.y);
                    light+=float3(.16,.18,.21)*(.65+.35*n.y);
                    light+=float3(.24,.29,.32)*fromWindow*sunStrength*(.44+.56*saturate(n.z+.4));
                    float3 warm=lerp(float3(1,.86,.65),float3(1,.48,.19),s);
                    light+=warm*(direct*.98+.35*s*fromWindow);
                    float3 toLamp=float3(-2.56,1.78,.37)-p;
                    toLamp.z-=.36*max(0,toLamp.y);
                    float lamp=exp(-3.6*dot(toLamp.xz,toLamp.xz))*saturate(toLamp.y*3);
                    light+=float3(.86,.56,.27)*lamp*(1-.54*d)*(.6+.4*n.y);
                    c*=occlusion*light*(1-.09*rain);
                    float fresnel=pow(1-saturate(dot(-rd,n)),3);
                    float3 spec=reflect(rd,n);
                    float railHit=abs(abs(p.x+spec.x*(4.01-p.y)/max(.025,spec.y))-4.87);
                    float strip=step(.025,spec.y)*exp(-railHit*(t==6?6:2.4));
                    c+=strip*float3(.8,.92,1)*occlusion*(t==6?.25:t==5?.12:.058);
                    if(t==1) c+=.09*fresnel+.075*strip;
                    if(t==6 || t==5)
                    {
                        float2 texcoord=uv*(t==5?.29:1.55);
                        float3 arm=t==5?tex2D(_ParquetARM,texcoord).rgb:tex2D(_ARM,texcoord).rgb;
                        float2 relief=(t==5?tex2D(_ParquetNormal,texcoord).xy:tex2D(_NormalGL,texcoord).xy)*2-1;
                        float3 normal=normalize(n+(t==5?float3(relief.x,0,relief.y):float3(relief,0))*.22);
                        float3 eye=-rd,L=_Solar.xyz,H=normalize(eye+L);
                        float nl=saturate(dot(normal,L)),nv=max(.04,saturate(dot(normal,eye)));
                        float nh=saturate(dot(normal,H)),vh=saturate(dot(eye,H));
                        float rough=.35+.52*arm.g;
                        float metal=t==5?0:.48+.44*arm.b;
                        float a2=rough*rough*rough*rough;
                        float den=nh*nh*(a2-1)+1;
                        float D=a2/(3.141593*den*den);
                        float k=(rough+1)*(rough+1)*.125;
                        float G=nl/(nl*(1-k)+k)*nv/(nv*(1-k)+k);
                        float3 F0=lerp(.04,c,metal);
                        float3 F=F0+(1-F0)*pow(1-vh,5);
                        c*=lerp(.82,1,arm.r);
                        c+=D*G*F/(4*nv)*(.09+.65*direct)+fresnel*.09;
                    }
                    c+=float3(.012,.065,.11)*exp(-abs(p.y-4)*2.2);
                    c+=_Station.y*float3(.17,.032,.006)*(.5+.5*sin(_Time.y*3))*saturate(p.y*.35);
                    if(t!=5) c+=.012*(grain-.5);
                    // Soft highlight roll-off retains detail on pale enamel in sunlight.
                    float3 excess=max(0,c-.75);
                    c=min(c,.75)+excess/(1+excess*3.4);
                    c+=flash*fromWindow*.16;
                }
                #endif
                if (_Climate.w>0 && GetCameraPositionWS().y>0 && (t==3 || t==4 || t==8 || t==9 || t>=11))
                {
                    // Project precipitation onto a world-space layer so both eyes see consistent depth.
                    float2 uv=rd.xy/max(.12,rd.z)+GetCameraPositionWS().xy/24;
                    float time=_Breeze.w;
                    if(rain>.001)
                    {
                        float fall=streaks(uv,time);
                        if(_Fidelity>.5)fall+=.6*streaks(uv*1.53+2,time*1.21);
                        c+=rain*fall*float3(.32,.35,.42);
                    }
                    if(_WeatherExtra.y>.001)
                    {
                        float snow=0;
                        [unroll] for(int j=0;j<3;j++)
                        {
                            float2 q=uv*(26+13*j);
                            q.y+=time*(2.5+j);
                            q.x-=time*_Breeze.x*_WeatherExtra.w*(5+4*j);
                            q.x+=sin(time*1.6+q.y*.38)*.33;
                            float r=noise(floor(q)+.5);
                            float2 flakeOffset=frac(q)-.18-.64*frac(float2(37.1,81.7)*r);
                            snow+=smoothstep(.105,.015,length(flakeOffset))*step(.71,r);
                        }
                        c=lerp(c,float3(.89,.94,1),saturate(snow*_WeatherExtra.y));
                    }
                }
                return float4(SRGBToLinear(saturate(c)),1);
            }
            ENDHLSL
        }
    }
}
