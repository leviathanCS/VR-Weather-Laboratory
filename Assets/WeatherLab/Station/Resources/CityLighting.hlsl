// Colour calculations use the same display-space convention as Observatory.
sampler2D _Setts, _SettNormals, _Masonry, _MasonryNormals, _Stucco, _Clay, _Slate;

float cityVisibility(float3 p,float3 n)
{
    if(_SunMapped<.5) return 1;
    float3 q=mul(_LightSpace,float4(p+n*.17,1)).xyz+.5;
    if(any(abs(q.xy-.5)>.49) || q.z<0 || q.z>1) return 1;
    float visible=0;
    [unroll] for(int j=-1;j<=1;j++)
    [unroll] for(int k=-1;k<=1;k++)
        visible+=step(q.z-.00073,tex2Dlod(_SunDepth,float4(q.xy+float2(j,k)*_SunDepth_TexelSize.xy,0,0)).r);
    return visible/9;
}

float3 shadeCity(float3 p,float3 n,float3 rd,float3 base,int t,float dist)
{
    n=dot(n,rd)>0?-n:n;
    float day=_Climate.x, dusk=_Climate.y, wet=_Breeze.y;
    float sun=day*(1-.83*_WeatherExtra.x);
    float h=p.y+26;
    float variation=noise(p.xz*.19+p.y*.05);
    float3 c=base, surf=n;
    float2 wall=abs(n.x)>.64?p.zy:p.xy;
    float shadow=cityVisibility(p,n);
    float contact=1;
    float3 glow=0;
    if(t==9)
    {
        float2 uv=p.xz*.233;
        float3 rock=LinearToSRGB(tex2D(_Setts,uv).rgb);
        float2 ripple=tex2D(_SettNormals,uv).rg*2-1;
        surf=normalize(n+float3(ripple.x,0,ripple.y)*.47);
        float material=dot(rock,float3(.3,.55,.15));
        float marble=max(band(p.x/10,.017),band((p.z-1)/10,.017));
        float edge=max(band(p.x/10,.026),band((p.z-1)/10,.026));
        float lane=1-smoothstep(.46,.59,base.r);
        float3 plaza=lerp(float3(.623,.569,.525),float3(.743,.706,.65),marble);
        plaza*=1-.105*(edge-marble);
        c=lerp(plaza,float3(.348,.365,.391),lane)*(.44+material*1.14);
        c*=.93+.09*noise(p.xz*.21)+.045*noise(p.xz*1.73);
        float2 q=abs(float2(p.x+14,p.z-132)) - float2(28,12);
        contact*=1-.35*exp(-length(max(q,0))*.31);
        float side=min(abs(p.x+80),abs(p.x-58));
        contact*=1-.27*exp(-side*.16);
        float2 lamp=float2(p.x+63,frac((p.z-32)/18+.5)*18-9);
        float2 lampB=float2(p.x-32-round((p.z-32)/18),lamp.y);
        float spill=exp(-min(dot(lamp,lamp),dot(lampB,lampB))*.052);
        glow+=float3(.56,.36,.15)*spill*(1-day)*step(23,p.z)*step(p.z,185);
        float pools=smoothstep(.43,.58,noise(p.xz*.19)+.13*noise(p.xz*1.1))*wet;
        c*=1-wet*.32;
        glow+=pools*haze()*(.13+.34*pow(1-abs(rd.y),3));
    }
    else if(t==16 || t==17)
    {
        if(t==16)
        {
            float2 uv=wall*float2(.171,.21);
            float3 blocks=LinearToSRGB(tex2D(_Masonry,uv).rgb);
            float2 relief=tex2D(_MasonryNormals,uv).rg*2-1;
            surf=normalize(n+(abs(n.x)>.64?float3(0,relief.y,relief.x):float3(relief,0))*.58);
            c*=.34+blocks*1.18;
            c*=.88+.17*noise(wall*float2(.9,.16));
            float beam=.2+.8*pow(abs(sin(p.x*.39+p.z*.08)),3);
            glow+=float3(.66,.38,.16)*beam*(1-day)*saturate(1-h/80)*saturate(base.r*1.8);
        }
        else
        {
            float3 plaster=LinearToSRGB(tex2D(_Stucco,wall*.137).rgb);
            c*=.28+.9*plaster;
            c*=.93+.1*noise(wall*float2(.83,.053));
            float courses=band(h/.56,.021)*(1-smoothstep(3.4,4.1,h));
            c*=1-.23*courses;
        }
        contact*=.69+.31*saturate(h*.19);
        c*=1-.14*wet;
    }
    else if(t==8 || t==18)
    {
        float3 across=normalize(float3(n.z+.00001,0,-n.x));
        float3 uphill=cross(n,across);
        float2 uv=abs(n.y)>.995?p.xz:float2(dot(p,across),dot(p,uphill));
        uv*=float2(.223,.217);
        float3 tiles=t==8?LinearToSRGB(tex2D(_Clay,uv).rgb):LinearToSRGB(tex2D(_Slate,uv).rgb);
        float tones=dot(tiles,float3(.35,.52,.13));
        if(t==8)c=lerp(base,tiles,.46)*(.76+.64*tones);
        else c=lerp(base,tiles*.76,.43)*(.74+.71*tones);
        c*=1-.24*wet;
        c*=.93+.14*variation;
    }
    else if(t==4 || t==19)
    {
        float2 uv=wall*float2(.137,.22);
        float light=noise(floor(uv)+.5);
        float tint=pow(1-saturate(dot(-rd,n)),2);
        c=lerp(base,float3(.58,.68,.72),.16+.42*tint+.13*light);
        glow=lerp(float3(1,.51,.19),float3(1,.84,.48),light)*saturate(1-day+.08*_Climate.w);
        if(t==19)glow*=.14+.79*step(.48,light);
    }
    else if(t==13)
    {
        c*=.68+.54*noise(p.xz*1.8+p.y*.94);
        contact*=.76+.24*saturate(h*.14);
    }
    else if(t==20)
    {
        c*=.54+.53*noise(wall*float2(7,3));
        glow+=float3(.33,.17,.08)*(1-day)*variation;
    }
    if(t==8 || t==18 || t==9 || t==13)
        c=lerp(c,float3(.87,.916,.96),_WeatherExtra.z*saturate(n.y+.18*variation));
    float face=saturate(dot(surf,_Solar.xyz));
    float ambient=saturate(.6+.35*n.y-.19*n.z+.10*n.x);
    float3 sky=lerp(float3(.13,.185,.29),float3(.69,.77,.89),day);
    float3 direct=lerp(float3(1.0,.889,.735),float3(1,.51,.25),dusk);
    float3 illumination=sky*(.52+.49*ambient)+sun*direct*(.15+.62*face)*shadow;
    illumination*=1-.19*sun*(1-shadow);
    c=c*illumination*contact+glow;
    if(t==8 || t==18 || t==9)
        c+=sun*shadow*(.05+.19*wet)*pow(saturate(dot(reflect(rd,surf),_Solar.xyz)),18);
    c+=_Solar.w*.18;
    float extinction=_Climate.z*.83+.000002*max(0,dist-255);
    return lerp(c,haze(),1-exp(-dist*extinction));
}
