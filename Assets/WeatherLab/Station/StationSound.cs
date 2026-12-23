using System;
using UnityEngine;

namespace WeatherLab.Station
{
    // Generated once from seeded noise. No external samples or audio middleware.
    internal sealed class StationSound : IDisposable
    {
        const int Rate=24000;
        readonly AudioSource wind,rain,click,thunder,open,close;
        readonly System.Random random=new(186);
        readonly Transform root,listener;
        float Noise() => (float)random.NextDouble()*2-1;
        public StationSound(Transform root,Transform listener)
        {
            this.root=root;
            this.listener=listener;
            float low=0, mid=0, deep=0;
            wind=Source("Vítr",5,t=>(low=Mathf.Lerp(low,Noise(),.033f))*(.64f+.31f*Mathf.Sin(2*Mathf.PI*t/5)),true);
            rain=Source("Déšť",4,t=>(mid=Mathf.Lerp(mid,Noise(),.55f))*.34f+Noise()*.06f,true);
            click=Source("Tlačítko",.09f,t=>Mathf.Exp(-61*t)*(.32f*Noise()+.38f*Mathf.Sin(t*2890)),false);
            open=Source("Aktivace",.38f,t=>.145f*Mathf.Sin(6.283f*t*(390+740*t))*Mathf.Sin(t*8.26f)*Mathf.Exp(-t*5),false);
            close=Source("Uspání",.27f,t=>.12f*Mathf.Sin(6.283f*t*(590-660*t))*Mathf.Sin(t*11.63f)*Mathf.Exp(-t*8),false);
            thunder=Source("Hrom",4,t=>{
                deep=Mathf.Lerp(deep,Noise(),.018f);
                return Mathf.Clamp(deep*5+Mathf.Sin(t*286)*.12f,-1,1)*Mathf.Min(1,20*t)*Mathf.Exp(-t*1.12f);
            },false);
            thunder.transform.localPosition=new Vector3(-25,12,91);
            thunder.spatialBlend=1;
            thunder.minDistance=83;
        }
        AudioSource Source(string name,float seconds,Func<float,float> sample,bool loop)
        {
            var a=Geometry.Group(root,name,Vector3.zero).AddComponent<AudioSource>();
            a.playOnAwake=false;
            float[] data=new float[(int)(Rate*seconds)];
            for(int i=0;i<data.Length;i++) data[i]=sample(i/(float)Rate);
            a.clip=AudioClip.Create(name,data.Length,1,Rate,false);
            a.clip.SetData(data,0);
            a.loop=loop;
            if(loop) { a.volume=0; a.Play(); }
            return a;
        }
        public void Thunder() => thunder.PlayDelayed(Vector3.Distance(thunder.transform.position,listener.position)/343f);
        public void Signal(bool opened)=>(opened?open:close).Play();
        public void Reset()=>thunder.Stop();
        public void Mix(StationWeather weather,bool clicked)
        {
            rain.volume=.46f*weather.Liquid;
            wind.volume=.49f*weather.Wind*weather.Wind;
            if(clicked) click.Play();
        }
        public void Dispose()
        {
            foreach(var a in new[]{rain,wind,click,thunder,open,close}) if(a) UnityEngine.Object.Destroy(a.clip);
        }
    }
}
