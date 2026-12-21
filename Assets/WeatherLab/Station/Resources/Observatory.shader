Shader "WeatherLab/Observatory"
{
    Properties
    {
        _ARM("Occlusion Roughness Metal",2D)="white" {}
        _NormalGL("Normal",2D)="gray" {}
        _Noise("Noise", 2D) = "gray" {}
        _LakeMirror("Lake reflection", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            sampler2D _Noise, _ARM, _NormalGL;
            float4 _WeatherExtra; // clouds, snowfall, snow cover and eastward wind component
            float4 _Station; // tablet, storm, water, limited supply
            float _Fidelity;
            sampler2D _LakeMirror;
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
                o.p = TransformObjectToWorld(a.pos);
                if (a.uv.x==13)
                {
                    float bend=sin(_Breeze.w*2.7+o.p.z*.15+o.p.x*.22);
                    o.p.x+=_WeatherExtra.w*_Breeze.x*(.2+.22*bend)*saturate((o.p.y+21)/9);
                }
                o.n = TransformObjectToWorldNormal(a.n);
                o.pos = TransformWorldToHClip(o.p);
                o.type = a.uv.x;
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
                    if(t==3) c*=.78+.22*saturate((p.y+21)*.24);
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
                        float2 q=p.xz-float2(0,75);
                        q=float2(dot(q,float2(.956,.292)),dot(q,float2(-.292,.956)));
                        float2 offset=float2(-6*_Solar.x,-6-12*(1-_Solar.y));
                        float2 rect=abs(q-offset*.5+float2(2,0))-float2(20.5,8.5)-abs(offset)*.5;
                        float shade=1-smoothstep(-.4,.85,max(rect.x,rect.y));
                        float ao=exp(-length(max(abs(q+float2(2,0))-float2(20.5,8.5),0))*.46);
                        c*=1-.14*ao-.31*sunStrength*shade;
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
                    float sun=saturate(dot(n,normalize(float3(-.54,.8,.42))));
                    float ambient=.66+.16*n.y+.09*n.z-.065*n.x;
                    float fromWindow=saturate((p.z+5)/8);
                    float edge=saturate(min(6.19-abs(p.x),min(p.y,4.27-p.y))*3);
                    float occlusion=lerp(.75,1,edge);
                    float contact=length(max(float2(abs(p.x)-2.36,abs(p.z-.1)-.54),0));
                    if(t==5)
                    {
                        occlusion*=.96-.46*exp(-contact*4);
                        float2 window=p.xz-float2(-.42,3.55)*(3.45-p.z)*.2;
                        float glint=smoothstep(.55,1.1,p.z+1.6)*smoothstep(3.9,3.68,abs(window.x));
                        glint*=smoothstep(.035,.12,abs(abs(window.x)-1.98));
                        c+=glint*float3(.11,.094,.069)*sunStrength;
                        occlusion*=.85+.15*saturate((5.88-abs(p.x))*1.6);
                        c*=.98+.046*grain;
                        c*=1-.36*max(band(uv.x/.92,.0025),band(uv.y/.92,.0025));
                    }
                    if(t==1)
                    {
                        if(abs(p.y-.9)<.004)
                        {
                            float2 q=float2(abs(p.x)/1.2,p.z+1.32);
                            float2 wing=max(abs(q-float2(1.22,1.38))-float2(.52,.22),0);
                            occlusion*=1-.44*exp(-length(wing)*7);
                            occlusion*=1-.22*exp(-9*length(max(abs(q-float2(0,1.47))-float2(.52,.23),0)));
                        }
                        float2 wood=(an.y>.66?uv:uv.yx)*float2(2.4,47);
                        float pores=noise(wood*float2(5,3));
                        wood.y+=.4*sin(wood.x*2.7)+.09*pores;
                        float rings=sin(wood.y*1.7+noise(wood*.33)*5);
                        c*=.98+.03*rings+.056*(pores-.5);
                        wood.y+=2.6*noise(float2(uv.x*.88,uv.y*4));
                        c*=.82+.23*noise(wood)+.11*noise(wood*2.3)+grain*.025;
                    }
                    if(t==10) c*=.88+.20*grain;
                    if(t==0) c*=.985+.018*noise(uv*52)+.018*grain;
                    if(t==6) c*=.95+.09*noise(uv*float2(8,390));
                    float3 ambientColour=lerp(float3(.63,.69,.79),float3(.98,1,1.02),d);
                    float3 light=ambient*ambientColour+sun*.26*sunStrength;
                    light+=float3(.14,.125,.095)*(.67+.33*(1-d));
                    light+=float3(.14,.20,.245)*fromWindow*(.28+sunStrength)*(.32+.68*saturate(n.z+.4));
                    float lamp = exp(-1.6*dot(p.xz-float2(-2.4,.13),p.xz-float2(-2.4,.13)));
                    light+=float3(.26,.17,.08)*lamp;
                    light+=float3(.33,.096,.018)*s*fromWindow;
                    c*=occlusion*min(light,1.13)*(1-.09*rain);
                    float fresnel=pow(1-saturate(dot(-rd,n)),3);
                    if(t==6 || t==5)
                    {
                        float2 texcoord=uv*(t==5?.74:1.55);
                        float3 arm=tex2D(_ARM,texcoord).rgb;
                        float2 relief=tex2D(_NormalGL,texcoord).xy*2-1;
                        float3 normal=normalize(n+(t==5?float3(relief.x,0,relief.y):float3(relief,0))*.22);
                        float3 eye=-rd,L=normalize(float3(-.44,.78,.34)),H=normalize(eye+L);
                        float nl=saturate(dot(normal,L)),nv=max(.04,saturate(dot(normal,eye)));
                        float nh=saturate(dot(normal,H)),vh=saturate(dot(eye,H));
                        float rough=.35+.52*arm.g;
                        float metal=t==5?.24:.48+.44*arm.b;
                        float a2=rough*rough*rough*rough;
                        float den=nh*nh*(a2-1)+1;
                        float D=a2/(3.141593*den*den);
                        float k=(rough+1)*(rough+1)*.125;
                        float G=nl/(nl*(1-k)+k)*nv/(nv*(1-k)+k);
                        float3 F0=lerp(.04,c,metal);
                        float3 F=F0+(1-F0)*pow(1-vh,5);
                        c*=lerp(.82,1,arm.r);
                        c+=D*G*F/(4*nv)*(.18+.45*sunStrength)+fresnel*.09;
                        if(t==5)
                        {
                            float lane=abs(abs(p.x)-3.72);
                            c+=float3(.025,.17,.27)*exp(-lane*4);
                            c+=float3(.015,.055,.094)*exp(-abs(p.x)*1.6-abs(p.z+1));
                        }
                    }
                    c+=float3(.012,.065,.11)*exp(-abs(p.y-4)*2.2);
                    c+=_Station.y*float3(.17,.032,.006)*(.5+.5*sin(_Time.y*3))*saturate(p.y*.35);
                    if(t!=5) c+=.012*(grain-.5);
                    c+=flash*fromWindow*.16;
                }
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
