using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tempest
{
    public sealed partial class CityView
    {
        const int Turf = 0x7db84d, Meadow = 0xa2cc56, Soil = 0x97633b, Straw = 0xd7d64d,
            Leaf = 0x5bad3d, Sprout = 0x95d638, Glimmer = 0xfff672, Berry = 0xff6a52;
        const float FieldY = .405f;
        readonly List<(Vector3 p,float height,float radius)> saplings =
            new List<(Vector3,float,float)>();
        readonly Transform[] turbines = new Transform[2];
        Mesh orchard;
        Vector3[] basePose, bentPose;
        int[] treeEnds,treeSource;
        Vector4[] lastBend;
        Transform lake, floatGauge, growing, furrows, festival;
        float lakeLevel = .22f, floodLevel = .22f, flow, bendClock;
        readonly float[] rpm=new float[2], rotorAngle=new float[2];
        int previousClimate = -1;

        /// <summary>The game model accumulates drought, rain and snow. Only change
        /// the miniature palette when a visible step is crossed, keeping meshes shared.</summary>
        public void Climate(float dt,float rain,float snowCover,float heatStress,float wetness)
        {
            if (!paint) return;
            heat=heatStress;
            // Each parcel remembers water received locally when a front moves away.
            if(front!=null)
            {
                rain=front.RainAt(2.05f,3);
                wetness=front.WetAt(2.05f,3);
                snowCover=front.SnowCoverAt(-1.9f,3.05f);
            }
            wetness = Mathf.Clamp01(wetness);
            float next = .22f + .10f*Mathf.Max(wetness,Mathf.InverseLerp(.32f,.92f,reserve)*.91f);
            flow += dt * (.42f + Mathf.Clamp01(rain)*2.1f);
            if (lake && next != lakeLevel)
            {
                lakeLevel = next;
                UpdateWater();
            }

            if (front!=null) wetness=front.WetAt(-1.9f,3.05f);
            if(memorySet && (city==0||city==5||city==6))
            {
                wetness=Mathf.Max(wetness,growth*.87f);
                heatStress=Mathf.Max(heatStress,1-growth);
            }
            float scarcity=1-Mathf.InverseLerp(.15f,.64f,reserve);
            float wilt=Mathf.Max(heatStress*(1-wetness),Mathf.Max(thinning,scarcity*.83f)*(1-.63f*wetness));
            wilt=Mathf.Clamp01(wilt);
            float vitality = Mathf.Clamp01(.74f+.26f*wetness-.67f*wilt-.39f*snowCover);
            if(growing)growing.localScale = V(1,.27f+.88f*vitality,1);
            if(furrows)Show(furrows,reserve>=.4f || wetness>.2f || (front!=null && front.RainAt(-1.9f,3.05f)>.15f));
            if(furrows)furrows.localPosition = Y*(Ground+.009f+wetness*.032f);
            int step = season*4096 + Mathf.RoundToInt(wilt*40)*64+Mathf.RoundToInt(wetness*40);
            bool ripened=city==0&&plots[0]&&Ripen();
            if (step==previousClimate)
            {
                if(ripened)swatches.Apply(false,false);
                return;
            }
            previousClimate = step;
            ChangeLeaf(Scrub,0x82be53,0xce9352,wetness,wilt);
            ChangeLeaf(Turf,0x569b40,0xb98546,wetness,wilt);
            ChangeLeaf(Meadow,0x7abc4d,0xc7994e,wetness,wilt);
            ChangeLeaf(Soil,0x654227,0xc58b5e,wetness,wilt);
            ChangeLeaf(Leaf,0x39932a,0x996c39,wetness,wilt);
            ChangeLeaf(Sprout,0x86c93b,0xd39847,wetness,wilt);
            ChangeLeaf(Straw,0xc8d351,0xdeaa5e,wetness,wilt);
            ChangeLeaf(0x368559,0x286947,0x905738,wetness,wilt);
            ChangeLeaf(0x62a747,0x458e45,0xac7842,wetness,wilt);
            ChangeLeaf(0x8ec751,0x77b846,0xcda253,wetness,wilt);
            ChangeLeaf(0x215b59,0x1d5754,0x4c5541,wetness,wilt*.39f);
            ChangeLeaf(0x35786b,0x2e7564,0x646348,wetness,wilt*.39f);
            ChangeLeaf(0x8bc4a7,0x65a97f,0x857754,wetness,wilt*.39f);
            ChangeLeaf(0x81b36a,0x659d55,0xb69460,wetness,wilt);
            ChangeLeaf(0x65a878,0x4f9764,0xaa8551,wetness,wilt);
            ChangeLeaf(0x7aa58b,0x628f76,0xb28b56,wetness,wilt);
            swatches.Apply(false,false);
        }

        static Color32 RGB(int c) => new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
        void ChangeLeaf(int original,int watered,int dry,float water,float drought)
        {
            if (!inks.TryGetValue(original, out Vector2 uv)) return;
            var fresh = Color32.Lerp(RGB(original),RGB(watered),water);
            if (city!=3 && (original==0x62a747 || original==0x368559 || original==0x8ec751))
            {
                if(season==0) fresh=Color32.Lerp(fresh,RGB(0xbedf75),.18f);
                if(season==2) fresh=RGB(original==0x8ec751?0xffbe47:original==0x62a747?0xd96634:0x9a4037);
                if(season==3) fresh=Color32.Lerp(fresh,RGB(0x75796a),.84f);
            }
            var tone=Color32.Lerp(fresh,RGB(dry),drought);
            tone.a=FinishType(original);
            swatches.SetPixel((int)(uv.x*32),(int)(uv.y*32),tone);
        }

        void UpdateWater()
        {
            float water = Mathf.Max(lakeLevel, floodLevel);
            lake.localPosition = Y*lakeLevel;
            floatGauge.localPosition = Y*water;
            flecks.localPosition = V(Mathf.Sin(gust)*.088f,water+.008f,Mathf.Sin(flow*1.35f)*.018f);
            if(city==3)
            {
                launch.localPosition=V(4.28f+Mathf.Sin(raceTime-.814f)*2.462f,water,Canal-.23f);
                sail.localPosition=V(-4.52f+Mathf.Sin(raceTime*.941f+.435f)*2.357f,water,Canal+.094f);
                return;
            }
            launch.localPosition = V(4.23f + Mathf.Sin(time*.24f-.8f)*2.46f, water, Canal-.24f);
            sail.localPosition = V(-4.52f + Mathf.Cos(time*.174f)*2.22f, water, Canal+.19f);
        }

        void Lake(int sea)
        {
            // Angled banks expose a sandy shoreline as the water recedes. A narrow
            // spillway behind the gauge runs beneath the tram viaduct into the canal.
            float[] z = {1.86f,2.14f,2.56f,3.04f,3.53f,3.77f,4.14f};
            float[] west = {1.63f,1.31f,1.16f,1.23f,1.56f,1.81f,1.88f};
            float[] east = {2.26f,2.59f,2.78f,2.93f,2.81f,2.38f,2.19f};
            for (int i=1;i<z.Length;i++)
            {
                Vector3 l = V(.88f,Ground,z[i-1]), r = V(3.23f,Ground,z[i-1]);
                Vector3 l2 = V(.88f,Ground,z[i]), r2 = V(3.23f,Ground,z[i]);
                Vector3 a = V(west[i-1],.165f,z[i-1]), b = V(east[i-1],.165f,z[i-1]);
                Vector3 a2 = V(west[i],.165f,z[i]), b2 = V(east[i],.165f,z[i]);
                Vector3 u = Vector3.Lerp(l,a,.35f), v = Vector3.Lerp(r,b,.35f);
                Vector3 u2 = Vector3.Lerp(l2,a2,.35f), v2 = Vector3.Lerp(r2,b2,.35f);
                Quad(Turf,l,l2,u2,u);
                Quad(0xe4c181,u,u2,a2,a);
                Quad(0xe4c181,b,b2,v2,v);
                Quad(Meadow,v,v2,r2,r);
            }
            Box(Slate,V(1.40f,.25f,4.93f),.96f,.158f,1.58f);
            Box(Slate,V(2.71f,.25f,4.93f),1.04f,.158f,1.58f);
            // Painted depth staff and floating collar.
            Box(InkBlue,V(1.50f,.384f,2.97f),.059f,.473f,.058f);
            for (int j=0;j<7;j++)
                Box(j%2==0?Chalk:Signal,V(1.50f,.23f+j*.05f,2.93f),.073f,.048f,.025f);
            Box(Brass,V(1.5f,.604f,2.97f),.106f,.042f,.096f);
            for (int j=0;j<12;j++)
            {
                Vector3 p = V(3.09f+Range(-.052f,.052f),.29f,2.32f+j*.113f);
                Spire(Leaf,p,.024f,.005f,Range(.17f,.36f),4);
            }
            Finish("Grassy lake banks and spillway");

            Patch(sea,V(0,0,Canal),28,2.006f);
            Patch(sea,V(2.055f,0,3.79f),2.35f,3.86f);
            lake=Finish("Lake stage");
            Spire(Brass,V(1.50f,.008f,2.97f),.116f,.11f,.039f);
            Spire(Signal,V(1.50f,.046f,2.97f),.11f,.084f,.027f);
            floatGauge=Finish("Floating level marker");
            for (int i=0;i<16;i++)
                Patch(i%5==0 ? Snow : 0x8de4df,V(Range(1.68f,2.52f),0,Range(2.34f,3.67f)),Range(.048f,.167f),.012f);
        }

        void Cultivate()
        {
            // Each parcel uses strips of turf divided by recessed irrigation runs.
            Patch(Turf,V(-2.01f,.363f,3.03f),2.38f,2.19f);
            for (int k=0;k<6;k++)
            {
                float x=-1.071f-k*.331f;
                Box(k%2==0 ? Meadow : Turf,V(x,.382f,3.063f),.269f,.046f,1.742f);
                Patch(Soil,V(x,FieldY+.002f,3.063f),.201f,1.686f);
            }
            for (int s=-1;s<=1;s+=2)
            {
                float x=3.98f*s;
                Patch(Turf,V(x,.364f,8.96f),1.5f,2.18f);
                for (int j=0;j<4;j++)
                    Box(j%2==0 ? Turf : Meadow,V(x-.48f+j*.32f,.382f,8.275f),.284f,.046f,.643f);
                var basePoint=V(x,Ground,9.04f);
                Vector3 hub=basePoint+Y*(s<0?2.89f:2.55f);
                Cast(basePoint,.21f,.21f,hub.y-Ground,.84f);
                Spire(Slate,basePoint,.288f,.199f,.146f,10);
                Spire(Snow,basePoint+Y*.147f,.105f,.056f,hub.y-Ground-.147f,8);
                Spire(Signal,hub-Y*.243f,.067f,.064f,.063f,8);
                Box(Snow,hub,.236f,.213f,.46f);
                Box(Teal,hub+Z*.238f,.19f,.169f,.057f);
                Box(Steel,hub-Z*.257f,.097f,.097f,.182f);
            }
            Finish("Terraced plots and wind farm");

            for (int k=0;k<5;k++)
                Patch(0x36b8cd,V(-1.2365f-k*.331f,0,3.063f),.061f,1.733f);
            furrows=Finish("Irrigation channels");
            for (int k=0;k<6;k++)
            {
                int row=k/2;
                for(int j=0;j<8;j++)
                    Crop(-1.071f-k*.331f+Range(-.023f,.023f),2.355f+j*.20f,k<3,row);
                if(k%2==1)
                {
                    plots[row]=Finish("Terrace "+row);
                    plots[row].localPosition=Y*FieldY;
                }
            }
            for(int s=-1;s<=1;s+=2)
                for(int k=0;k<4;k++)
                    for(int j=0;j<3;j++)
                        Crop(3.98f*s-.48f+k*.32f,8.06f+j*.20f,s<0);
            growing=Finish("Crops");
            growing.localPosition=Y*FieldY;
            for (int i=0;i<2;i++)
            {
                for (int blade=0;blade<3;blade++)
                {
                    float angle=blade*Mathf.PI*2/3;
                    Vector3 a = V(Mathf.Sin(angle),Mathf.Cos(angle),0);
                    Vector3 b = Vector3.Cross(Z,a);
                    Vector3 inner=a*.096f, shoulder=a*.30f+b*.033f, tip=a*.919f-b*.018f;
                    Rod(Snow,inner,shoulder,.083f);
                    Blade(Snow,shoulder,b*.079f,tip,b*.038f);
                    Blade(Signal,tip,b*.038f,tip+a*.103f,b*.026f);
                }
                Disc(Snow,Vector3.zero-Z*.062f,-Z,.14f);
                Disc(Teal,Vector3.zero-Z*.073f,-Z,.079f);
                Disc(Brass,Vector3.zero-Z*.083f,-Z,.044f);
                turbines[i]=Finish("Turbine blades "+(i+1));
                turbines[i].localPosition=V(i==0 ? -3.98f : 3.98f,Ground+(i==0 ? 2.89f : 2.55f),8.712f);
            }
            if (city==0) Festival();
            Holidays();
        }

        void Blade(int c,Vector3 start,Vector3 width,Vector3 end,Vector3 tip)
        {
            Quad(c,start-width,start+width,end+tip,end-tip);
            Quad(c,start-width,end-tip,end+tip,start+width);
        }

        void Crop(float x,float z,bool grain,int row=-1)
        {
            Vector3 p=V(x,0,z);
            float h=grain ? Range(.184f,.274f) : Range(.088f,.155f);
            int leaf=row<0?Leaf:Stem(row),sprout=row<0?Sprout:Tip(row);
            Spire(leaf,p,.027f,.009f,h,4,false);
            for(int i=0;i<4;i++)
            {
                Vector3 direction=Ring(i*Mathf.PI*.5f+.54f);
                Vector3 center=p+direction*(grain ? .047f : .054f)+Y*(h*.39f);
                Vector3 side=Vector3.Cross(direction,Y)*(grain ? .029f : .052f);
                Vector3 end=p+direction*(grain ? .085f : .118f)+Y*(h*.73f);
                int color=i%2==0?leaf:sprout;
                Quad(color,p,center+side,end,center-side);
                Quad(color,p,center-side,end,center+side);
            }
            if(grain) Spire(row<0?Straw:Grain(row),p+Y*(h*.77f),.036f,.012f,h*.38f,5);
            else Spire(sprout,p+Y*(h*.39f),.077f,0,h*.72f,6);
        }

        void BuildOrchard()
        {
            treeEnds = new int[saplings.Count];
            lastBend = new Vector4[saplings.Count];
            for(int i=0;i<saplings.Count;i++)
            {
                (Vector3 p, float size, float r) = saplings[i];
                Canopy(p,size,r,i);
                treeEnds[i]=points.Count;
            }
            basePose=points.ToArray();
            bentPose=(Vector3[])basePose.Clone();
            var corners=new MotionCorners(basePose.Length);
            for(int i=0;i<treeEnds.Length;i++)corners.Group(basePose,i==0?0:treeEnds[i-1],treeEnds[i]);
            treeSource=corners.Source;
            orchard=Finish("Wind through the trees",true).GetComponent<MeshFilter>().sharedMesh;
        }

        void DriveWind(float dt,float wind)
        {
            for(int i=0;i<2;i++)
            {
                if(!turbines[i])continue;
                float local=front==null ? wind : front.WindAt(i==0?-3.98f:3.98f,9.04f);
                float target=Mathf.SmoothStep(0,38,Mathf.InverseLerp(.09f,.95f,local));
                rpm[i]=Mathf.MoveTowards(rpm[i],target,dt*22);
                rotorAngle[i]=Mathf.Repeat(rotorAngle[i]+dt*rpm[i]*6,360);
                turbines[i].localRotation=Quaternion.AngleAxis(47*i-rotorAngle[i],Z);
            }
            if(festival)
                festival.localPosition=V(.74f*Mathf.Sin(gust*.49f),3.84f+.23f*Mathf.Sin(time*.66f),12.84f);
            if(orchard==null)return;
            bendClock-=dt;
            if(bendClock>0) return;
            float interval=front==null?.034f:1f/(12+9*front.Quality);
            bendClock=Mathf.Max(0,bendClock+interval);
            Vector3 downwind=front==null?X:Ring(front.Heading*Mathf.Deg2Rad);
            Vector3 tangent=Vector3.Cross(Y,downwind);
            // Keep the roots fixed and sweep the crowns with a travelling gust.
            bool changed=false;
            int j=0;
            for(int i=0;i<saplings.Count;i++)
            {
                Vector3 p=saplings[i].p;
                float loss=VegetationLoss(p);
                float phase=gust*1.38f-p.x*.75f+p.z*.41f;
                float strength=front==null?wind:front.WindAt(p.x,p.z);
                float lean=strength*(.16f+.121f*Mathf.Sin(phase)+.044f*Mathf.Sin(phase*1.81f));
                float curl=.06f*strength*Mathf.Sin(phase*.79f);
                Vector3 slope=(downwind*lean-Y*(.44f*lean*lean)+tangent*curl)/saplings[i].height;
                // Keep untouched crowns in the previous vertex buffer. This also
                // suppresses the entire mesh upload in calm weather.
                var bend=new Vector4(slope.x,slope.y,slope.z,loss);
                if(lastBend[i]==bend){j=treeEnds[i];continue;}
                lastBend[i]=bend;changed=true;
                for(;j<treeEnds[i];j++)
                {
                    int source=treeSource[j];
                    if(source!=j){bentPose[j]=bentPose[source];continue;}
                    Vector3 v=basePose[j];
                    float dy=v.y-p.y,weight=dy*dy;
                    v.x+=slope.x*weight;v.y+=slope.y*weight;v.z+=slope.z*weight;
                    if(loss>0)
                    {
                        float taper=loss*Mathf.Clamp01((dy/saplings[i].height-.18f)*6.8f);
                        v.x+=(p.x-v.x)*taper*.95f;
                        v.z+=(p.z-v.z)*taper*.95f;
                        v.y-=dy*taper*.25f;
                    }
                    bentPose[j]=v;
                }
            }
            if(changed)orchard.SetVertices(bentPose,0,bentPose.Length,MeshUpdateFlags.DontRecalculateBounds);
        }
    }
}
