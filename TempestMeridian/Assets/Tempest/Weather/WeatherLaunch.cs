using UnityEngine;

namespace Tempest
{
    // The impellers live just beyond the tower glazing. A single stream mesh
    // routes the two plumes, their charge rings and the cloud ignition spark.
    internal sealed class WeatherLaunch
    {
        static readonly int Burst = Shader.PropertyToID("_TempestBurst");
        static readonly int Target = Shader.PropertyToID("_TempestLaunch");
        static readonly int Jet = Shader.PropertyToID("_Jet");
        readonly Forge frame;
        readonly Transform[] blades = new Transform[2];
        readonly WeatherLayer jets;
        float age = 10, last, speed, roll;
        int tier = -1;
        static readonly Vector3 X=Vector3.right, Y=Vector3.up, Z=Vector3.forward;

        public WeatherLaunch(Transform root)
        {
            frame = new Forge(Art.Node(root, "Eave turbines", Vector3.zero));
            for (int i = 0; i < 2; ++i) Impeller(i);
            frame.Finish();
            jets = new WeatherLayer(root, "Cloud seeding streams", "TempestJets");
        }

        void Impeller(int index)
        {
            const int Ink=0x102032, Slate=0x425D73, Edge=0x8FAABA, Alloy=0xC4D5DC, Gold=0xF5A535;
            int side = 2*index-1;
            Vector3 p = new Vector3(side*3.13f, 2.26f, 1.94f);
            var fan = frame.Part("Air intake",p);
            fan.Root.localRotation = Quaternion.Euler(12,side*20,0);
            frame.Rod(p+Y*.23f, new Vector3(side*3.69f,3.54f,1.52f),.077f,Slate,false,10);
            frame.Rod(p-X*(side*.10f)+Y*.17f, new Vector3(side*3.38f,3.52f,1.55f),.028f,Alloy,false,8);
            frame.Rod(p-Y*.135f, new Vector3(side*3.82f,2.1f,1.454f),.081f,Ink,false,12);
            fan.Rod(.055f*Z,.34f*Z,.238f,Slate,false,24);
            fan.Rod(.281f*Z,.331f*Z,.255f,Gold,false,24);
            fan.Rod(.33f*Z,.38f*Z,.214f,Ink,false,24);
            fan.Rod(.124f*Z,.141f*Z,.297f,Edge,false,24);
            fan.Rod(.116f*Z,.017f*Z,.284f,Ink,false,32);
            fan.Ring(Vector3.zero,Z,.275f,.037f,Slate,false,32);
            fan.Ring(-.021f*Z,Z,.304f,.012f,Alloy,false,32);
            fan.Ring(-.024f*Z,Z,.253f,.008f,side<0?0x3DCAED:0xFFAD53,true,32);
            for (int j=0;j<8;++j)
            {
                var q=Quaternion.AngleAxis(j*45,Z);
                var a=q*Y*.28f;
                fan.Box(a-Z*.024f,new Vector3(.041f,.058f,.047f),j%2==0?Gold:Edge,false,q);
                fan.Rod(a-Z*.039f,a-Z*.051f,.012f,Ink,false,6);
            }
            var wheel=fan.Part("Variable pitch turbine",-Z*.007f);
            blades[index]=wheel.Root;
            for (int j=0;j<11;++j)
            {
                Vector3 EdgeAt(float t,float s)
                {
                    float angle=j*360f/11+t*t*22+s*(14-t*4);
                    return Quaternion.AngleAxis(angle,Z)*Y*(.043f+.198f*t)+Z*(s*.012f);
                }
                for (int k=0;k<4;++k)
                {
                    float t=k*.25f,u=t+.25f;
                    wheel.Quad(EdgeAt(t,1),EdgeAt(u,1),EdgeAt(u,-.58f),EdgeAt(t,-.58f),k==3?Edge:Alloy);
                    wheel.Quad(EdgeAt(t,-.58f),EdgeAt(u,-.58f),EdgeAt(u,-1),EdgeAt(t,-1),Slate);
                }
            }
            wheel.Rod(-.051f*Z,.022f*Z,.068f,Ink,false,16);
            wheel.Rod(-.056f*Z,-.05f*Z,.047f,Gold,false,8);
            wheel.Rod(-.061f*Z,-.056f*Z,.029f,Alloy,false,6);
        }

        public void Tick(float dt, Front front, int quality, float clock, float flash)
        {
            float strength = front==null ? 0 : Mathf.Clamp01(front.Burst);
            if (strength>last && (last<=.001f || age>1.41f)) age = strength*1.4f;
            else age += dt;
            last = strength;
            float jet = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.16f,1.08f,age));
            float charge = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.71f,1.36f,age)) * strength;
            Shader.SetGlobalVector(Burst,new Vector4(strength,jet,charge,flash));
            Vector2 focus=front==null?new Vector2(0,12):front.Center;
            Vector3 target = new Vector3(focus.x, 3.54f+.112f*Mathf.Max(0,focus.y-3f), Mathf.Max(3,focus.y));
            Shader.SetGlobalVector(Target,new Vector4(target.x,target.y,target.z,clock));
            speed=Mathf.MoveTowards(speed,Mathf.Sqrt(strength),dt*(strength>speed?2.36f:.48f));
            roll=Mathf.Repeat(roll+dt*(6f+speed*711),360);
            blades[0].localRotation=Quaternion.AngleAxis(roll,Z);
            blades[1].localRotation=Quaternion.AngleAxis(-roll,Z);
            jets.renderer.enabled=strength>.008f;
            if (tier!=quality)
            {
                tier=quality;
                BuildSeeds(quality);
            }
            if (!jets.renderer.enabled) return;
            jets.material.SetVector(Jet,new Vector4(clock,front.Snow,front.Thunder,front.Sun));
        }

        void BuildSeeds(int quality)
        {
            var random=new System.Random(9347);
            float Next()=>(float)random.NextDouble();
            int count=164+quality*76;
            var seeds=new Vector3[count*8];
            var corners=new Vector4[seeds.Length];
            var triangles=new int[count*12];
            for(int i=0;i<2*count;++i)
            {
                int n=i*4, index=i%count;
                var seed=new Vector3(Next(),Next(),Next());
                float kind = index<20 ? 1 : index<42 ? 2 : 0;
                for(int j=0;j<4;++j)
                {
                    seeds[n+j]=seed;
                    corners[n+j]=new Vector4(j==0||j==3?-1:1,j<2?-1:1,i<count?-1:1,kind);
                }
                int t=i*6;
                triangles[t]=n;triangles[t+1]=n+1;triangles[t+2]=n+2;
                triangles[t+3]=n;triangles[t+4]=n+2;triangles[t+5]=n+3;
            }
            var mesh=jets.mesh;
            mesh.Clear();
            mesh.vertices=seeds;
            mesh.SetUVs(0,corners);
            mesh.triangles=triangles;
            mesh.bounds=new Bounds(new Vector3(0,3.7f,11),new Vector3(28,9,24));
        }

        public void Release()
        {
            frame.Dispose();
            Object.Destroy(frame.Root.gameObject);
            jets.Release();
        }
    }
}
