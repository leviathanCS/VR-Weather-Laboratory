using UnityEngine;
using System.Collections.Generic;

namespace Tempest
{
    // One kinematic proxy per tracked hand. The tracked pose stays immutable.
    // The projected pose is used for rendering and for acquiring nearby controls.
    sealed partial class HandCollision
    {
        const float Step=.008f,Skin=.00055f;
        const int Capacity=96;
        readonly List<TouchShape> candidates=new List<TouchShape>(384);
        TouchShape[] hulls=new TouchShape[512];
        readonly PadPoint[] pads=new PadPoint[Capacity],work=new PadPoint[Capacity],scratch=new PadPoint[Capacity];
        readonly Vector3[] from=new Vector3[Capacity];
        readonly float[] distances=new float[160],indexDistances=new float[160];
        readonly float[] fingerGaps=new float[5];
        readonly FingerPose[] previous=new FingerPose[5],goal=new FingerPose[5];
        readonly int[] first=new int[6];
        int count,solidCount;
        int previousGrip=-1;
        public int Fingers {get;private set;}
        public int Limited {get;private set;}
        public int Closest {get;private set;}
        public int Hits {get;private set;}
        public int ProbeCount=>count;
        public Vector3 Position {get;private set;}
        public Quaternion Rotation {get;private set;}
        public bool Ready {get;private set;}
        public float Overlap {get;private set;}
        public Vector3 Tip {get;private set;}
        public float Gap(int id)=>Ready&&id>=0&&id<distances.Length?distances[id]:100;
        public float IndexGap(int id)=>Ready&&id>=0&&id<indexDistances.Length?indexDistances[id]:100;
        public float DigitGap(int i)=>fingerGaps[i];
        public int LinkStart(int i)=>first[i];
        public Vector3 Centre(int i)=>Position+from[i];
        public float Radius(int i)=>pads[i].Radius;
        bool touching,softImpact;
        float clearFor,sincePulse;
        Vector3 lastRaw,lastIndex,lastNormal;
        public void Reset(){Ready=touching=false;previousGrip=-1;clearFor=sincePulse=0;lastNormal=Vector3.zero;}
        int Build(Gloves glove)
        {
            int n=glove.PalmPads(pads);
            for(int i=0;i<5;i++)
            {
                first[i]=n;
                goal[i]=glove.Finger(i);
                n=glove.DigitPads(pads,n,i,goal[i]);
            }
            first[5]=n;
            return n;
        }
        // Dense radar terrain may occupy hundreds of tiny solids at once.
        // Bucket their padded bounds into a hand-local grid once per sweep,
        // keeping the exact order for tied contacts. Large carries and sleeves
        // use the unfiltered set. Each candidate can appear only once per cell.
        const int Slots=512;
        readonly int[] cellCount=new int[64];
        readonly ushort[] cellBodies=new ushort[64*Slots];
        bool indexed;
        Vector3 gridOrigin,gridFactor;
        static int Bin(float value)=>value>=3?3:value<=0?0:(int)value;
        int ContactCell(Vector3 p)=>Bin((p.x-gridOrigin.x)*gridFactor.x)
            +4*Bin((p.y-gridOrigin.y)*gridFactor.y)+16*Bin((p.z-gridOrigin.z)*gridFactor.z);
        void IndexContacts(Vector3 lo,Vector3 hi)
        {
            indexed=solidCount>=16&&solidCount<=Slots;
            if(!indexed)return;
            System.Array.Clear(cellCount,0,64);
            gridOrigin=lo;
            Vector3 span=hi-lo;
            gridFactor=new Vector3(4/Mathf.Max(.001f,span.x),4/Mathf.Max(.001f,span.y),4/Mathf.Max(.001f,span.z));
            float radius=.0001f;
            for(int i=0;i<count;i++)radius=Mathf.Max(radius,pads[i].Radius);
            for(ushort i=0;i<solidCount;i++)
            {
                ref var h=ref hulls[i];
                float f=radius+(h.Id>=0?.0241f:.0041f);
                int l=ContactCell(h.Min-Vector3.one*f),u=ContactCell(h.Max+Vector3.one*f);
                for(int z=l&48;z<=(u&48);z+=16)
                for(int y=l&12;y<=(u&12);y+=4)
                for(int x=l&3;x<=(u&3);x++)
                {
                    int c=x+y+z;
                    cellBodies[c*Slots+cellCount[c]++]=i;
                }
            }
        }
        // Distance and normal at a padded phalanx. An AABB reject avoids
        // evaluating thousands of faraway surfaces on standalone headsets.
        float Deepest(Vector3 root,PadPoint[] points,int start,int end,out Vector3 direction,int skipId=int.MinValue)
        {
            float worst=0;
            direction=Vector3.zero;
            for(int j=start;j<end;j++)
            {
                Vector3 p=root+points[j].Offset;
                float r=points[j].Radius+Skin;
                int cell=indexed?ContactCell(p):0;
                int length=indexed?cellCount[cell]:solidCount;
                for(int i=0;i<length;i++)
                {
                    ref var obj=ref hulls[indexed?cellBodies[cell*Slots+i]:i];
                    if(!obj.Near(p,r)||obj.Id==skipId||obj.BeyondPlane(p,r))continue;
                    float depth=r-obj.Distance(p,out var normal);
                    if(depth>worst&&normal.sqrMagnitude>.8f){direction=normal;worst=depth;softImpact=obj.Soft;}
                }
            }
            return worst;
        }
        bool Clear(Gloves glove,int digit,float fraction,Vector3 position,Quaternion rotation)
        {
            var flex=FingerPose.Between(previous[digit],goal[digit],fraction);
            int k=glove.DigitPads(scratch,0,digit,flex);
            for(int j=0;j<k;j++)scratch[j].Offset=rotation*scratch[j].Offset;
            return Deepest(position,scratch,0,k,out _)<=.00025f;
        }
        void Conform(Gloves glove,Vector3 p,Quaternion q)
        {
            // A stopped index must not lock the other three fingers. Restrict
            // only the bone chain that would curl through the surface.
            Limited=0;
            for(int i=0;i<5;i++)
            {
                if(Quaternion.Dot(previous[i].First,goal[i].First)>.999998f&&
                   Quaternion.Dot(previous[i].Middle,goal[i].Middle)>.999998f)continue;
                if(Deepest(p,work,first[i],first[i+1],out _)<=.0003f||!Clear(glove,i,0,p,q))continue;
                float a=0,b=1;
                for(int j=0;j<7;j++)
                {
                    float m=(a+b)*.5f;
                    if(Clear(glove,i,m,p,q))a=m;else b=m;
                }
                goal[i]=FingerPose.Between(previous[i],goal[i],a);
                glove.PlaceFinger(i,goal[i]);Limited|=1<<i;
                glove.DigitPads(pads,first[i],i,goal[i]);
                for(int j=first[i];j<first[i+1];j++)work[j].Offset=q*pads[j].Offset;
            }
        }
        void Measure(Vector3 p,out bool soft)
        {
            systemClear();
            float best=.023f;
            soft=false;
            Closest=-1;Overlap=0;Fingers=0;
            for(int j=0;j<count;j++)
            {
                Vector3 at=p+work[j].Offset;
                int digit=work[j].Finger;
                float r=work[j].Radius;
                int cell=indexed?ContactCell(at):0;
                int length=indexed?cellCount[cell]:solidCount;
                for(int i=0;i<length;i++)
                {
                    ref var obj=ref hulls[indexed?cellBodies[cell*Slots+i]:i];
                    if(!obj.Near(at,r+(obj.Id>=0?.024f:.004f))||obj.BeyondPlane(at,r+.024f))continue;
                    float gap=obj.Distance(at,out _)-r;
                    if(gap<best){Closest=obj.Id;soft=obj.Soft;best=gap;}
                    // The watch and cuff collide but can never pick up an object.
                    if(obj.Id>=0&&obj.Id<distances.Length&&(digit>=0||j<Gloves.GripPads))
                    {
                        if(gap<distances[obj.Id])distances[obj.Id]=gap;
                        if(digit==0&&j>=first[1]-3&&gap<indexDistances[obj.Id])indexDistances[obj.Id]=gap;
                    }
                    if(digit>=0)
                    {
                        if(gap<fingerGaps[digit])fingerGaps[digit]=gap;
                        if(gap<.0026f)Fingers|=1<<digit;
                    }
                    if(-gap>Overlap)Overlap=-gap;
                }
            }
            Minimum=best;
            void systemClear()
            {
                for(int i=0;i<distances.Length;i++)distances[i]=indexDistances[i]=100;
                for(int i=0;i<5;i++)fingerGaps[i]=100;
            }
        }
        public float Minimum {get;private set;}

        void OtherHand(HandCollision other,Vector3 lo,Vector3 hi)
        {
            if(other==null||!other.Ready)return;
            for(int j=0;j<other.count;j++)
            {
                Vector3 p=other.Position+other.from[j];
                float r=other.pads[j].Radius;
                if(p.x+r<lo.x||p.x-r>hi.x||p.y+r<lo.y||p.y-r>hi.y||p.z+r<lo.z||p.z-r>hi.z)continue;
                var ball=TouchShape.Ball(p,Vector3.one*r);
                ball.Soft=true;ball.Id=SurfaceId.OtherHand;
                candidates.Add(ball);
            }
        }
        void LimitSleeve(Gloves glove,TouchSpace world,HandCollision other)
        {
            var sleeve=glove.Sleeve;
            var size=sleeve.localScale;
            Vector3 axis=-sleeve.forward,start=sleeve.position;
            // The sleeve retracts along its length. Its outside radius
            // stays constant, even when the wrist comes close to the visor.
            const float length=.165f,r=.059f;
            float end=length*size.z;
            var margin=Vector3.one*.061f;
            Vector3 last=start+axis*end;
            var lo=Vector3.Min(start,last)-margin;
            var hi=Vector3.Max(start,last)+margin;
            Collect(world,other,lo,hi);
            float safe=end;
            int ticks=Mathf.Max(1,Mathf.CeilToInt(end/.014f));
            for(int iTick=0;iTick<=ticks;iTick++)
            {
                float offset=end*iTick/ticks;
                Vector3 p=start+axis*offset;
                bool blocked=false;
                for(int i=0;i<solidCount;i++)
                {
                    ref var obj=ref hulls[i];
                    if(obj.Near(p,r)&&obj.Distance(p,out _)<r){blocked=true;break;}
                }
                if(blocked){safe=Mathf.Max(0,offset-.018f);break;}
            }
            bool on=safe>.012f;
            if(on!=sleeve.gameObject.activeSelf)sleeve.gameObject.SetActive(on);
            if(on&&safe<end)sleeve.localScale=new Vector3(1,1,safe/length);
        }

        void Collect(TouchSpace world,HandCollision other,Vector3 lo,Vector3 hi)
        {
            indexed=false;
            world.Collect(lo,hi,candidates);
            OtherHand(other,lo,hi);
            solidCount=candidates.Count;
            if(solidCount>hulls.Length)hulls=new TouchShape[Mathf.NextPowerOfTwo(solidCount)];
            candidates.CopyTo(hulls);
        }

        // Returns a single new-contact impulse, never a pulse on every frame.
        public float Resolve(TouchSpace world,Gloves glove,Transform anchor,Transform head,Vector3 raw,
            int grip,float dt,HandCollision other=null,bool finalPose=true)
        {
            Vector3 target=anchor.position;
            Quaternion rotation=anchor.rotation;
            int n=Build(glove);
            bool initial=!Ready||n!=count;
            count=n;
            Vector3 origin=initial?head.position-Vector3.up*.14f:Position;
            Vector3 delta=target-origin;
            // Query the actual swept chain, not a half-metre cube. A little
            // slack allows the surface solver to slide along oblique edges.
            Vector3 lo=origin,hi=origin;
            Vector3 rawIndex=glove.Point;
            float angular=0;
            for(int j=0;j<n;j++)
            {
                work[j]=pads[j];work[j].Offset=rotation*pads[j].Offset;
                if(initial)from[j]=work[j].Offset;
                angular=Mathf.Max(angular,(from[j]-work[j].Offset).sqrMagnitude);
                var a=origin+from[j];var b=target+work[j].Offset;
                var margin=Vector3.one*(pads[j].Radius+.034f);
                lo=Vector3.Min(lo,Vector3.Min(a,b)-margin);
                hi=Vector3.Max(hi,Vector3.Max(a,b)+margin);
            }
            Collect(world,other,lo,hi);IndexContacts(lo,hi);
            Limited=0;
            if(!initial&&grip<0&&previousGrip<0&&solidCount>0)Conform(glove,target,rotation);
            for(int j=0;j<n;j++)pads[j].Offset=work[j].Offset;
            // Do not repeatedly sweep the entire distance to a tracked palm
            // behind a wall. Keep a small inward test and all tangential motion.
            if(!initial&&grip<0&&previousGrip<0&&lastNormal.sqrMagnitude>.9f)
            {
                float inward=Vector3.Dot(delta,lastNormal);
                if(inward<-.006f)delta+=lastNormal*(-.006f-inward);
            }
            float distance=delta.magnitude+Mathf.Sqrt(angular);
            int steps=solidCount==0?1:Mathf.Clamp(Mathf.CeilToInt(distance/Step),1,256);
            Vector3 direction=delta/steps;
            Vector3 root=origin;
            bool pressing=false;
            Vector3 normal=Vector3.zero;
            // A moving handle already occupies its final pose. Sweep the
            // fingers against the rest of the world throughout the stroke,
            // then include the handle itself at the final position.
            bool follows=grip>=0&&!initial&&previousGrip==grip;
            // Substeps also cover rapid rotations between samples.
            for(int step=1;step<=steps;step++)
            {
                float t=step/(float)steps;
                for(int j=0;j<n;j++)work[j].Offset=Vector3.LerpUnclamped(from[j],pads[j].Offset,t);
                root+=direction;
                int loops=step==steps?10:4;
                var planned=Vector3.LerpUnclamped(origin,target,t);
                for(int pass=0;pass<loops;pass++)
                {
                    // A slide round a raised rim can deflect a fingertip
                    // outside the straight sweep. Extend the working set
                    // before testing that finger against the adjacent panel.
                    if((root-planned).sqrMagnitude>.026f*.026f)
                    {
                        bool extend=false;
                        for(int j=0;j<n;j++)
                        {
                            var at=root+work[j].Offset;
                            float r=work[j].Radius+.004f;
                            if(at.x-r>=lo.x&&at.x+r<=hi.x&&at.y-r>=lo.y&&at.y+r<=hi.y&&at.z-r>=lo.z&&at.z+r<=hi.z)continue;
                            Vector3 pad=Vector3.one*(r+.034f);
                            lo=Vector3.Min(lo,at-pad);hi=Vector3.Max(hi,at+pad);
                            extend=true;
                        }
                        if(extend){Collect(world,other,lo,hi);IndexContacts(lo,hi);}
                    }
                    float d=Deepest(root,work,0,n,out Vector3 push,follows&&step<steps?grip:int.MinValue);
                    if(d<.000025f)break;
                    root+=push*(d+.000024f);normal=push;pressing=true;
                    // Motion along the obstacle remains possible.
                    float into=Vector3.Dot(direction,push);
                    if(into<0)direction-=push*into;
                }
                if(pressing&&angular<.000001f&&direction.sqrMagnitude<1e-10f&&step<steps-1)step=steps-1;
            }
            Measure(root,out bool soft);
            // Recover from a squeeze between two closing surfaces by keeping
            // the last clear articulated pose. Avoid switching sides of a wall.
            if(!initial&&Overlap>.001f)
            {
                for(int j=0;j<n;j++)scratch[j]=new PadPoint(from[j],pads[j].Radius,pads[j].Finger);
                if(Deepest(Position,scratch,0,n,out _)<=Skin)
                {
                    root=Position;rotation=Rotation;
                    for(int i=0;i<5;i++){goal[i]=previous[i];glove.PlaceFinger(i,goal[i]);}
                    for(int j=0;j<n;j++)work[j]=scratch[j];
                    Measure(root,out soft);
                }
            }
            bool hit=Minimum<.0028f;
            float pulse=0;
            // A glancing impact can start and end inside a single frame.
            if(!hit&&pressing)soft=softImpact;
            // The late pass has no extra elapsed time, but a returning
            // actuator may have reached a stationary finger since polling.
            if(!initial&&(hit||pressing)&&!touching&&sincePulse>.066f)
            {
                float movement=Mathf.Max((raw-lastRaw).magnitude,(rawIndex-lastIndex).magnitude);
                if(pressing)movement=Mathf.Max(movement,(root-target).magnitude);
                float speed=movement/(dt>0?Mathf.Max(.006f,dt):1f/72);
                pulse=Mathf.Lerp(.104f,.43f,Mathf.InverseLerp(.028f,1.58f,speed))*(soft?.54f:1);
                sincePulse=0;Hits++;
            }
            if(initial)sincePulse=.08f;
            else sincePulse+=dt;
            if(hit||pressing){touching=true;clearFor=0;}
            else if(Minimum>.005f){clearFor+=dt;if(clearFor>.029f)touching=false;}
            lastRaw=raw;lastIndex=rawIndex;lastNormal=hit?normal:Vector3.zero;
            Position=root;Rotation=rotation;previousGrip=grip;
            anchor.SetPositionAndRotation(root,rotation);
            Tip=glove.Point;Ready=true;
            for(int j=0;j<n;j++)from[j]=work[j].Offset;
            for(int i=0;i<5;i++)previous[i]=goal[i];
            if(finalPose){glove.LightWatch(head);LimitSleeve(glove,world,other);}
            return pulse;
        }
    }
}
