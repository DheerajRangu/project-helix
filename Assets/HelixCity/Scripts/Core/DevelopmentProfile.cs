using System;
using System.Collections.Generic;
using System.IO;
using Unity.Profiling;
using UnityEngine;

namespace HelixCity
{
    public sealed class DevelopmentProfile : MonoBehaviour
    {
        public EnvironmentController environment;
        public ChunkStreamingController streaming;
        public bool Recording => elapsed > 0;
        public string Status { get; private set; } = "";
        const float Duration = 90;
        readonly List<float> times = new(5500);
        readonly FrameTiming[] timings = new FrameTiming[1];
        ProfilerRecorder drawCalls, triangles, allocation;
        float elapsed;
        double cpuSum, gpuSum;
        int cpuCount, gpuCount, drawPeak, sectorPeak, trianglePeak;
        long peakMemory, gcBytes;
        int quality;
        int generationZero;
        float peakLoad;

        [Serializable]
        sealed class Report
        {
            public string device, platform;
            public int quality, frames, peakDrawCalls, peakTriangles, peakSectors, collections;
            public float seconds, fps, p50Milliseconds, p95Milliseconds, peakReportedSceneLoadMilliseconds;
            public double meanCpuMilliseconds, meanGpuMilliseconds;
            public long peakUnityBytes, recordedGcAllocationBytes;
        }

        public void Begin()
        {
            if(!Debug.isDebugBuild || Recording) return;
            times.Clear();
            elapsed=float.Epsilon;
            cpuSum=gpuSum=0;
            cpuCount=gpuCount=drawPeak=trianglePeak=sectorPeak=0;
            peakMemory=gcBytes=0;
            peakLoad=0;
            generationZero=GC.CollectionCount(0);
            quality=environment.quality;
            drawCalls=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count");
            triangles=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Triangles Count");
            allocation=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame");
            Status="Recording 90 seconds";
        }

        void Update()
        {
            if(!Recording) return;
            if(environment.quality!=quality) { StopCounters(); Status="Quality changed. Start a new sample."; return; }
            elapsed+=Time.unscaledDeltaTime;
            times.Add(Time.unscaledDeltaTime*1000);
            FrameTimingManager.CaptureFrameTimings();
            if(FrameTimingManager.GetLatestTimings(1,timings)>0)
            {
                if(timings[0].cpuFrameTime>0){cpuSum+=timings[0].cpuFrameTime;cpuCount++;}
                if(timings[0].gpuFrameTime>0){gpuSum+=timings[0].gpuFrameTime;gpuCount++;}
            }
            if(drawCalls.Valid) drawPeak=Mathf.Max(drawPeak,(int)drawCalls.LastValue);
            if(triangles.Valid) trianglePeak=Mathf.Max(trianglePeak,(int)triangles.LastValue);
            if(allocation.Valid) gcBytes+=allocation.LastValue;
            peakMemory=Math.Max(peakMemory,UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong());
            sectorPeak=Mathf.Max(sectorPeak,streaming.loaded);
            peakLoad=Mathf.Max(peakLoad,streaming.lastLoadMilliseconds);
            if(elapsed>=Duration) Save();
        }

        void Save()
        {
            times.Sort();
            var report=new Report
            {
                device=SystemInfo.deviceModel,platform=Application.platform.ToString(),quality=quality,
                frames=times.Count, seconds=elapsed, fps=times.Count/elapsed,
                p50Milliseconds=times[(times.Count-1)/2],p95Milliseconds=times[(int)((times.Count-1)*.95f)],
                meanCpuMilliseconds=cpuCount>0?cpuSum/cpuCount:-1,
                meanGpuMilliseconds=gpuCount>0?gpuSum/gpuCount:-1,
                peakDrawCalls=drawCalls.Valid?drawPeak:-1,peakTriangles=triangles.Valid?trianglePeak:-1,
                peakSectors=sectorPeak,peakUnityBytes=peakMemory,recordedGcAllocationBytes=allocation.Valid?gcBytes:-1,
                peakReportedSceneLoadMilliseconds=peakLoad, collections=GC.CollectionCount(0)-generationZero,
            };
            StopCounters();
            try
            {
                string file=$"helix-profile-{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}-q{quality}.json";
                File.WriteAllText(Path.Combine(Application.persistentDataPath,file),JsonUtility.ToJson(report,true));
                Status="Saved " + file;
            }
            catch(IOException error) { Status="Profile write failed: " + error.Message; }
        }

        void OnDisable() => StopCounters();

        void StopCounters()
        {
            if(drawCalls.Valid) drawCalls.Dispose();
            if(triangles.Valid) triangles.Dispose();
            if(allocation.Valid) allocation.Dispose();
            elapsed=0;
        }
    }
}
