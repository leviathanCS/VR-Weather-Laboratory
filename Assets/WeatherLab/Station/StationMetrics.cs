using System;
using UnityEngine;
using UnityEngine.Profiling;
using Unity.Profiling;

namespace WeatherLab.Station
{
    internal sealed class StationMetrics : IDisposable
    {
        public static readonly string[] Profiles={"Quest 2","Quest 3","PCVR Low","PCVR Medium","PCVR High","PCVR Ultra"};
        public static readonly float[] Scales={.78f,.94f,.7f,.85f,1f,1.15f};
        public static readonly int[] Mirrors={0,384,384,768,1280,1536};
        public static readonly float[] Periods={1,.33f,.35f,.2f,.1f,.067f};
        public float Fps,Ms;
        public double Cpu,Gpu;
        public long Draws=-1,Memory;
        public int Objects;
        readonly FrameTiming[] timing=new FrameTiming[1];
        readonly ProfilerRecorder calls=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count");
        readonly ProfilerRecorder ram=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"System Used Memory");
        float sum,nextCount;
        int frames;
        public void Tick(Transform root)
        {
            FrameTimingManager.CaptureFrameTimings();
            frames++;
            sum+=Time.unscaledDeltaTime;
            if(sum<.5f)return;
            Ms=sum*1000/frames;
            Fps=frames/sum;
            sum=0; frames=0;
            if(FrameTimingManager.GetLatestTimings(1,timing)>0)
            {
                Cpu=timing[0].cpuFrameTime;
                Gpu=timing[0].gpuFrameTime;
            }
            Memory=(ram.Valid && ram.LastValue>0?ram.LastValue:Profiler.GetTotalAllocatedMemoryLong())/1048576;
            Draws=calls.Valid && calls.LastValue>0?calls.LastValue:-1;
            if(nextCount<Time.unscaledTime)
            {
                Objects=Count(root);
                nextCount=Time.unscaledTime+2;
            }
        }
        static int Count(Transform root)
        {
            if(!root.gameObject.activeInHierarchy)return 0;
            int n=1;
            for(int i=0;i<root.childCount;i++) n+=Count(root.GetChild(i));
            return n;
        }
        public string MemoryLabel => ram.Valid && ram.LastValue>0?"RAM procesu":"Alokace Unity";
        public void Dispose(){calls.Dispose();ram.Dispose();}
    }
}
