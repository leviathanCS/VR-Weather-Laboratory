using UnityEngine;
using System.Threading.Tasks;

namespace Tempest
{
    public sealed partial class Soundscape
    {
        sealed class RegionBank
        {
            public int id;
            public float[] loop,foreground;
        }
        Task<RegionBank> nextBank;
        int region=-1,audibleRegion=-1;
        float outside=.66f,dayBirds=1f,nextSound=3.1f,clockAge,dripAge;
        float StreetAmount=>region==2?.39f:region==0?.33f:region==7?.28f:region==3?.105f:0;
        float TrainAmount=>region==2?.39f:region==0?.42f:region==7?.21f:0;
        AudioSource tableFan,coolingFan,fire,tick,window,ballast,drops,landscape,activity;
        static readonly Vector3[] machines={
            new Vector3(-7,1.3f,-1.7f),new Vector3(7,1.3f,-1.7f),
            new Vector3(0,1.3f,-1.7f),new Vector3(0,1,7),
            new Vector3(-7,1.3f,-5.1f),new Vector3(0,1.3f,-5.1f),new Vector3(7,1.3f,-5.1f)};
        static readonly Vector3[] landmarks={
            new Vector3(-4,.85f,7),new Vector3(-4,2.4f,14),new Vector3(4,.3f,9),
            new Vector3(5,1.8f,7),new Vector3(-3,.5f,6),new Vector3(-1,.5f,9),
            new Vector3(-5,1,9),new Vector3(4,1.5f,10),new Vector3(-5,1,12),new Vector3(3.2f,3,14)
        };

        void RoomSpeakers()
        {
            AudioSource Local(string name,float x,float y,float z,float radius)
            {
                var s=Speaker(name,1f);
                s.minDistance=.86f;
                s.maxDistance=radius;
                s.transform.position=new Vector3(x,y,z);
                return s;
            }
            tableFan=Local("Desk bearings",2.84f,1.24f,-5.53f,5.9f);
            coolingFan=Local("Climate exchanger",7.84f,1.92f,.27f,8.85f);
            tick=Local("Escapement",2.44f,2.2f,-5.62f,4.7f);
            window=Local("Window track",0,1.88f,1.12f,10.5f);
            ballast=Local("Lamp ballast",2.47f,2.73f,-5.47f,8.15f);
            drops=Local("Condensation",0,.66f,1.15f,8.4f);
            fire=Local("Burning timber",-1.96f,.72f,3.8f,17.4f);
            landscape=Speaker("District",.61f);
            landscape.transform.position=new Vector3(1.7f,1,8.3f);
            landscape.minDistance=5.1f;
            landscape.maxDistance=28f;
            activity=Speaker("Landmark",.91f);
            activity.minDistance=4.8f;
            activity.maxDistance=34;
            linkage.spatialBlend=.61f;
            linkage.minDistance=1.55f;linkage.maxDistance=8f;
            motor.transform.position=new Vector3(-6.34f,1.32f,-5.02f);
            starter.transform.position=motor.transform.position;
            starter.spatialBlend=.87f;
            motor.maxDistance=starter.maxDistance=11.2f;
        }

        // Only one background synthesis job may run at a time. Changing the district
        // rapidly discards obsolete samples before creating any native audio objects.
        void PrepareRegion(int index,float dt)
        {
            if(index!=region)
            {
                region=index;
                activity.Stop();
                bell.Stop();horn.Stop();birds.Stop();
                nextSound=Range(2.3f,4.2f);
                nextBell=Range(3.5f,7.4f);
            }
            if(nextBank!=null && nextBank.IsCompleted)
            {
                if(nextBank.IsFaulted)Debug.LogException(nextBank.Exception,this);
                else if(!nextBank.IsCanceled && nextBank.Result.id==region)
                {
                    if(landscape.volume>.012f && dt>0)return;
                    var bank=nextBank.Result;
                    void Replace(AudioSource source,float[] samples,bool loop)
                    {
                        source.Stop();
                        if(source.clip)Destroy(source.clip);
                        source.clip=AudioClip.Create(source.name+" "+region,samples.Length,1,SoundDesign.Rate,false);
                        source.clip.SetData(samples,0);
                        source.loop=loop;
                        source.volume=0;
                        if(loop)source.Play();
                    }
                    Replace(landscape,bank.loop,true);
                    Replace(activity,bank.foreground,false);
                    activity.transform.position=landmarks[region];
                    audibleRegion=region;
                }
                nextBank=null;
            }
            if(region==audibleRegion || nextBank!=null)return;
            var token=cancellation.Token;
            nextBank=Task.Run(()=>
            {
                var result=new RegionBank{id=index,loop=SoundDesign.Region(index,false)};
                token.ThrowIfCancellationRequested();
                result.foreground=SoundDesign.Region(index,true);
                return result;
            },token);
        }

        internal void Environment(float dt,int level,int room,float hour,float rain,float burning,float fan,bool power)
        {
            if(cancellation==null)return;
            PrepareRegion(Mathf.Clamp(level,0,9),dt);
            float fade=1-Mathf.Exp(-4*dt);
            outside=Mathf.Lerp(outside,room==3?1:room==2||room==5?.76f:.48f,fade);
            dayBirds=Mathf.Clamp01(Mathf.Min(hour-5,20-hour)*.67f);
            if(room>=0 && room<machines.Length)linkage.transform.position=machines[room];
            float target=audibleRegion==region?.436f*outside*(1-rain*.36f):0;
            Mix(landscape,target,audibleRegion==region?fade:1-Mathf.Exp(-17*dt));
            Mix(tableFan,.107f*fan,fade);
            tableFan.pitch=.52f+fan*.478f;
            Mix(coolingFan,power?.158f:0,fade);
            coolingFan.pitch=.77f+(boosting?.23f:.08f);
            Mix(fire,Mathf.Clamp01(burning)*.39f,fade);
            if(dt<=0)return;
            if(audibleRegion==region && (nextSound-=dt)<=0f)
            {
                nextSound=Range(14.5f,29.3f);
                if(!muted)
                {
                    activity.volume=(region==4?.225f:.32f)*outside*(1-.37f*rain);
                    activity.pitch=Range(.90f,1.04f);
                    activity.Play();
                }
            }
            if((clockAge-=dt)<=0f)
            {
                clockAge+=1;
                if(room==2||room==5)Shot(tick,"clock",.066f,Range(.988f,1.01f));
            }
            if(rain>.17f && (dripAge-=dt)<=0f)
            {
                dripAge=Range(.54f,1.77f)/Mathf.Max(.27f,rain);
                drops.transform.position=new Vector3(Range(-2.87f,2.87f),.66f,1.16f);
                Shot(drops,"drip",.121f*rain,Range(.87f,1.18f));
            }
        }

        internal void Rattle(float strength)
        {
            if(window)Shot(window,"window",.31f*strength,Range(.926f,1.11f));
        }

        internal void Ballast()
        {
            if(ballast)Shot(ballast,"ballast",.176f,Range(.96f,1.03f));
        }

        void CloseRegions()
        {
            if(landscape && landscape.clip)Destroy(landscape.clip);
            if(activity && activity.clip)Destroy(activity.clip);
            nextBank=null;
        }
    }
}
