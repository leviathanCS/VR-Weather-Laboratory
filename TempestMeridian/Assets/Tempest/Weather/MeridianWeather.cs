using UnityEngine;
using static Tempest.Phenomena;

namespace Tempest
{
    // One transparent draw for transient, spatial phenomena. Thin arcs,
    // sheets, sparks and particles share a bounded mesh and the weather clock.
    internal sealed class MeridianWeather
    {
        static readonly int Surface=Shader.PropertyToID("_MeridianSurface"),
            Sky=Shader.PropertyToID("_MeridianSky"),Storm=Shader.PropertyToID("_MeridianStorm"),
            Fall=Shader.PropertyToID("_MeridianFall"),Spark=Shader.PropertyToID("_MeridianSpark"),
            Crystal=Shader.PropertyToID("_MeridianCrystal");
        readonly WeatherGeometry geo=new WeatherGeometry();
        readonly WeatherLayer layer;
        readonly Texture2D crystal;
        readonly float[] amount=new float[30];
        static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        static Color C(float r,float g,float b,float alpha)=>new Color(r,g,b,alpha);
        static float Frac(float x)=>x-Mathf.Floor(x);
        static float Ease(float a,float b,float value)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,value));
        static float Pulse(float u)=>Mathf.Sin(Mathf.Clamp01(u)*Mathf.PI);
        float clock,flash;
        int tier;
        Vector3 eye,focus,right,heading;
        public MeridianWeather(Transform parent)
        {
            layer=new WeatherLayer(parent,"Atmospheric events","TempestMeridian");
            layer.mesh.MarkDynamic();
            layer.renderer.enabled=false;
            crystal=WeatherSurface.Crystal();
            Shader.SetGlobalTexture(Crystal,crystal);
        }

        public void Release()
        {
            layer.Release();
            Object.Destroy(crystal);
        }

        public void Tick(float dt,float time,Front front,int quality,Vector3 centre,Vector2 bearing,float bolt)
        {
            clock=time; tier=quality; eye=centre; flash=bolt;
            int bits=front==null?0:front.Phenomena;
            float step=dt*2.7f;
            for(int i=10;i<amount.Length;i++)
                amount[i]=Mathf.MoveTowards(amount[i],Forecast.Has(bits,i)?1:0,step);
            Shader.SetGlobalVector(Surface,V4(Hoarfrost,Dew,Ice,BlackIce));
            Shader.SetGlobalVector(Sky,V4(Aurora,DoubleBow,Halo,Sprites));
            Shader.SetGlobalVector(Storm,V4(Fog,Sandstorm,Hurricane,Supercell));
            Shader.SetGlobalVector(Fall,V4(Drizzle,Showers,Hail,Ash));
            Shader.SetGlobalVector(Spark,V4(DryStorm,Meteors,BallLightning,Forecast.Heat));

            float active=amount[Fog]+amount[Hoarfrost]+amount[Dew]+amount[Showers]+amount[Sandstorm]+
                amount[Hurricane]+amount[Supercell]+amount[Ash]+amount[Sprites]+amount[Meteors]+amount[BallLightning];
            if(front==null || active<.001f)
            {
                if(layer.renderer.enabled)layer.renderer.enabled=false;
                return;
            }
            focus=V(front.Center.x,0,Mathf.Max(2.55f,front.Center.y));
            heading=V(bearing.x,0,bearing.y);
            right=Vector3.Cross(Y,focus-eye);
            right=right.sqrMagnitude<.01f?X:right.normalized;
            if(amount[Hoarfrost]>.001f&&eye.z<1.24f)
                Quad(V(0,2.0f,1.291f),3.41f*X,1.388f*Y,3,C(.81f,.94f,1,amount[Hoarfrost]));
            if(amount[Fog]>.001f)Mist(amount[Fog],false);
            if(amount[Sandstorm]>.001f)Mist(amount[Sandstorm],true);
            if(amount[Ash]>.001f)Eruption(amount[Ash]);
            if(amount[Dew]>.001f)Glisten(amount[Dew]);
            if(amount[Showers]>.001f)Shafts(amount[Showers]);
            if(amount[Hurricane]>.001f)Rotation(amount[Hurricane],true);
            if(amount[Supercell]>.001f)Rotation(amount[Supercell],false);
            if(amount[BallLightning]>.001f)Globe(amount[BallLightning]);
            if(amount[Meteors]>.001f)MeteorShower(amount[Meteors]);
            if(amount[Sprites]>.001f)RedSprites(amount[Sprites]);
            layer.renderer.enabled=true;
            geo.Commit(layer.mesh,new Bounds(V(0,7,10),V(84,42,72)),false);
        }

        Vector4 V4(int a,int b,int c,int d)=>new Vector4(amount[a],amount[b],amount[c],amount[d]);

        void Quad(Vector3 p,Vector3 x,Vector3 y,int kind,Color color,float seed=0)
        {
            if(color.a<.004f)return;
            geo.Patch(p-x-y,p-x+y,p+x+y,p+x-y,color,kind,seed);
        }

        void Ribbon(Vector3 a,Vector3 b,float from,float to,int kind,Color color,float seed=0)
        {
            if(color.a<.004f)return;
            Vector3 axis=Vector3.Cross(b-a,eye-a);
            if(axis.sqrMagnitude<.0000001f)return;
            axis.Normalize();
            geo.Patch(a-axis*from,b-axis*to,b+axis*to,a+axis*from,color,kind,seed);
        }

        void Glow(Vector3 heart,float size,Color color,int mode=0)
        {
            Vector3 view=heart-eye;
            if(view.sqrMagnitude<.64f)return;
            Vector3 u=Vector3.Cross(Y,view).normalized;
            Vector3 v=Vector3.Cross(view,u).normalized;
            Quad(heart,size*u,size*v,mode,color);
        }

        void Mist(float a,bool sand)
        {
            // Different heights and speeds locally occlude the buildings.
            for(int i=0;i<6+tier*2;i++)
            {
                float seed=Frac(i*.618034f);
                float t=Frac(clock*(sand?.18f:.037f)+i*.38197f);
                Vector3 p=focus+V((t-.5f)*14,.78f+seed*(sand?2.45f:.98f),5.24f-i*.89f);
                if(p.z<1.75f||(p-eye).sqrMagnitude<3.2f)continue;
                Color tint=sand?C(.71f,.32f,.084f,.77f):C(.71f,.81f,.85f,.49f);
                tint.a*=a*Pulse(t);
                Quad(p,right*4.85f,Y*(sand?2.35f:1.04f),2,tint,seed);
            }
            if(!sand)return;
            for(int i=0;i<94+48*tier;i++)
            {
                float t=Frac(clock*(.44f+.19f*Frac(i*.46f))+i*.618034f);
                float height=.62f+3.46f*Frac(i*.31238f);
                Vector3 p=focus+V(16*t-8,height+.12f*Mathf.Sin(22*t+i),10*Frac(i*.1714f)-2.5f);
                if(p.z<1.72f||(p-eye).sqrMagnitude<2.8f)continue;
                float r=.009f+.012f*Frac(.628f*i);
                Quad(p,V(.065f,.011f,0),Y*r,0,C(1,.62f,.188f,a*Pulse(t)));
            }
        }

        void Eruption(float a)
        {
            // A cooling column of ash expands as it shears away from the vent.
            for(int i=0;i<12+tier*3;i++)
            {
                float t=Frac(i*.618f+clock*.157f);
                float r=.39f+2.18f*t;
                Vector3 p=focus+Y*(.84f+t*5.2f)+heading*(t*t*3.1f)+X*(.48f*Mathf.Sin(i+5*t));
                Color tint=Color.Lerp(C(1,.207f,.027f,1),C(.079f,.067f,.078f,1),Ease(0,.35f,t));
                tint.a=a*Pulse(t)*.95f;
                Quad(p,right*r,Y*(r*.87f),2,tint,i*.13f);
            }
            for(int i=0;i<92+45*tier;i++)
            {
                float seed=Frac(i*.712743f),t=Frac(i*.618f+clock*(.17f+seed*.12f));
                bool spark=i%4==0;
                Vector3 p=focus+V((Frac(.38f*i)-.5f)*(spark?3:12),0,(seed-.25f)*6);
                if(spark)p.y=.7f+Mathf.Sin(t*Mathf.PI)*(1.8f+2.6f*seed);
                else p.y=.52f+5*(1-t);
                p+=heading*t*(spark?1.27f:3.38f);
                if(p.z<1.75f||(p-eye).sqrMagnitude<2.1f)continue;
                if(spark)Glow(p,.071f,C(1,.246f,.046f,Pulse(t)*a),4);
                else
                {
                    float rot=i+clock*3.1f;
                    Vector3 size=V(Mathf.Sin(rot),Mathf.Cos(rot),.33f)*.031f;
                    Quad(p,size,V(-size.y,size.x,.004f)*.58f,5,C(.064f,.056f,.062f,a*Pulse(t)));
                }
            }
        }

        void Glisten(float a)
        {
            for(int i=0;i<65+tier*26;i++)
            {
                float t=Frac(i*.618f+clock*.61f), x=Frac(i*.231f)-.5f;
                float z=1.94f+14.76f*Frac(i*.371f);
                Vector3 p=V(x*1.04f,.403f,z);
                float sparkle=Pulse(t);
                sparkle*=sparkle;
                float r=.029f*sparkle;
                Quad(p,right*r,Y*(r*1.57f),6,C(.85f,1,1,sparkle*a));
            }
        }

        void Shafts(float a)
        {
            for(int i=0;i<4;i++)
            {
                float wave=Frac(.237f*i+clock*.235f);
                Vector3 p=focus+V(i*1.03f-1.6f,.68f,i*.72f+.19f);
                Ribbon(p,p+V(-2.3f,4.7f,.73f),.92f,.186f,1,C(1,.895f,.627f,.21f*a*Pulse(wave)));
            }
        }

        void Rotation(float a,bool hurricane)
        {
            int rings=hurricane?4:3;
            int count=19+tier*4;
            float cloudBase=3.03f+focus.z*.093f;
            // Tilted, ragged spiral bands give a cyclone a broad hollow eye.
            // A supercell instead has a solid rotating shelf under its anvil.
            for(int j=0;j<rings;j++)
            {
                float spin=clock*(hurricane?1.43f:.63f)+j*2.17f;
                float height=hurricane?.79f+j*.97f:cloudBase+j*.53f;
                for(int i=0;i<count;i++)
                {
                    float t=i/(float)count;
                    float angle=spin+t*5.96f;
                    float radius=hurricane?1.57f+t*2.3f+j*.41f:1.61f+j*.93f+t*.56f;
                    Vector3 p=focus+V(radius*Mathf.Cos(angle),height+.29f*Mathf.Sin(i*.73f+spin),radius*Mathf.Sin(angle));
                    if(p.z<1.66f||(p-eye).sqrMagnitude<3.6f)continue;
                    float size=(.66f+.18f*j)*(.81f+.38f*Frac(i*.618f+j));
                    Color tint=hurricane?C(.427f,.608f,.783f,.53f):C(.065f,.103f,.21f,.802f);
                    tint=Color.Lerp(tint,C(.92f,.97f,1,1),flash*.76f);
                    tint.a*=a*Pulse(t);
                    Quad(p,right*size*1.28f,Y*size*(hurricane?.54f:.69f),2,tint,i*.172f);
                }
            }
            if(!hurricane)
            {
                Quad(focus+Y*(cloudBase+.52f),right*3.51f,Y*1.33f,2,
                    C(.083f,.137f,.237f,a*.924f),.46f);
                return;
            }
            for(int i=0;i<47+tier*17;i++)
            {
                float phi=i*2.42f+clock*(2.02f+Frac(i*.721f));
                float r=2.2f+1.66f*Frac(i*.732f);
                Vector3 p=focus+V(r*Mathf.Cos(phi),.74f+2.91f*Frac(i*.1873f-clock*.17f),r*Mathf.Sin(phi));
                if(p.z<1.91f||(p-eye).sqrMagnitude<2.1f)continue;
                Ribbon(p,p+V(-Mathf.Sin(phi),.135f,Mathf.Cos(phi))*.64f,.022f,.005f,1,C(.55f,.81f,.93f,a*.84f));
            }
        }

        void Globe(float a)
        {
            Vector3 p=focus+V(1.16f*Mathf.Sin(clock*1.36f),2.42f+.37f*Mathf.Sin(clock*2.4f),.72f*Mathf.Cos(clock*1.6f));
            if((p-eye).sqrMagnitude<1.3f)return;
            float r=.183f+.028f*Mathf.Sin(clock*6.2f);
            Glow(p,r*3.4f,C(.31f,.162f,1,a*.82f));
            Glow(p,r*1.16f,C(.73f,.78f,1,a),4);
            for(int j=0;j<9;j++)
            {
                Vector3 last=p;
                for(int i=1;i<=7;i++)
                {
                    float phi=j*2.4f+clock*.77f+.21f*Mathf.Sin(i*2.36f+clock*6+j);
                    Vector3 q=p+V(Mathf.Cos(phi),Mathf.Sin(phi),.37f*Mathf.Cos(i))*i*(.061f+.025f*Mathf.Sin(clock+j));
                    Ribbon(last,q,.02f,.012f,1,C(.55f,.76f,1,a*(1-i*.11f)));
                    last=q;
                }
            }
        }

        void MeteorShower(float a)
        {
            // Hold the apparent radiant fixed against the far sky as the player
            // walks, with perspective divergence away from that point.
            for(int i=0;i<16+6*tier;i++)
            {
                float life=Frac(clock*(.372f+.28f*Frac(i*.876f))+i*.618f);
                if(life>.47f)continue;
                float t=life/.47f;
                float side=Frac(i*.2737f)-.5f;
                Vector3 origin=eye+V(6+side*22,10+6*Frac(i*.76f),32);
                Vector3 axis=V(-10+side*18,-9.6f-4*Frac(i*.43f),0);
                Vector3 p=origin+axis*t;
                Vector3 tail=p-axis*.22f;
                float bright=Pulse(t)*a;
                Ribbon(tail,p,.011f,.094f,1,C(.57f,.805f,1,bright));
                Ribbon(tail,p,.004f,.041f,1,C(1,.94f,.765f,bright));
                Glow(p,.22f,C(.73f,.851f,1,bright),4);
            }
        }

        void RedSprites(float a)
        {
            float t=Frac(clock*.348f);
            float light=a*Mathf.Max(flash,Pulse(t*2.37f));
            if(light<.004f)return;
            for(int j=0;j<5;j++)
            {
                Vector3 core=eye+V(-8.1f+j*3.13f,7.23f+Mathf.Sin(j*7.1f),26);
                Glow(core,1.7f,C(.87f,.035f,.154f,.53f*light));
                for(int branch=-2;branch<=2;branch++)
                {
                    Vector3 last=core;
                    for(int i=1;i<=8;++i)
                    {
                        float y=i*(branch==0?.48f:-.298f);
                        Vector3 q=core+V(branch*i*.061f+.103f*Mathf.Sin(i+j*3+branch),y,0);
                        Ribbon(last,q,.079f,.046f,1,C(1,.128f,.185f,light*(1-.093f*i)));
                        last=q;
                    }
                }
            }
        }
    }
}
