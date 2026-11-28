using System;
using System.Collections.Generic;
using System.IO;
using Unity.Profiling;
using UnityEngine;

namespace ProjectRex
{
    internal sealed class RexPerformanceProbe : MonoBehaviour
    {
        [Serializable]
        sealed class Result
        {
            public string device, graphics, unity, segment;
            public int width, height, quality, frames, streamingSamples;
            public float seconds, fps, medianMs, p95Ms, cpuMedianMs, cpuP95Ms, gpuMedianMs, gpuP95Ms,
                peakMemoryMB, meanDrawCalls, meanSubmittedTriangles, streamingP95Ms, maximumSpeed;
        }

        const float Window=60;
        readonly List<float> frames=new List<float>(4000);
        readonly List<float> cpu=new List<float>(4000), gpu=new List<float>(4000), streaming=new List<float>();
        readonly FrameTiming[] timings=new FrameTiming[1];
        RexWorld world;
        ProfilerRecorder memory, drawCalls, triangles;
        float start;
        double draws, submitted;
        int drawSamples, triangleSamples, quality;
        long peakBytes;
        float maximumSpeed;
        bool running;
        string status="Profile 60 s";
        string segment="Walking";
        static readonly string[] Segments={"Walking","Traversal","Thermal"};
        int selection;

        public void Initialize(RexWorld rex) => world=rex;

        void OnGUI()
        {
            if (!world || !world.Traversal) return;
            if (!running)
                selection=GUI.Toolbar(new Rect(13,126,200,26),selection,Segments);
            if (GUI.Button(new Rect(13,157,200,26),running ? $"Profiling {Mathf.CeilToInt(Window-Time.unscaledTime+start)}s" : status))
            {
                if (!running) Begin();
            }
        }

        void Begin()
        {
            frames.Clear();
            cpu.Clear();
            gpu.Clear();
            streaming.Clear();
            draws=submitted=0;
            drawSamples=triangleSamples=0;
            peakBytes=0;
            maximumSpeed=0;
            quality=world.Environment.quality;
            segment=Segments[selection];
            memory=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"Total Used Memory",1);
            drawCalls=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count",1);
            triangles=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Triangles Count",1);
            world.TileLoaded+=RecordStreaming;
            running=true;
            start=Time.unscaledTime;
        }

        void LateUpdate()
        {
            if (!running) return;

            frames.Add(Time.unscaledDeltaTime*1000);
            maximumSpeed=Mathf.Max(maximumSpeed,world.Traversal.HorizontalSpeed);
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1,timings)>0)
            {
                if (timings[0].cpuFrameTime>0) cpu.Add((float)timings[0].cpuFrameTime);
                if (timings[0].gpuFrameTime>0) gpu.Add((float)timings[0].gpuFrameTime);
            }
            if (memory.Valid) peakBytes=Math.Max(peakBytes,memory.LastValue);
            if (drawCalls.Valid) { draws+=drawCalls.LastValue; drawSamples++; }
            if (triangles.Valid) { submitted+=triangles.LastValue; triangleSamples++; }
            if (Time.unscaledTime-start>=Window) Finish();
        }

        void RecordStreaming(float elapsedMs) => streaming.Add(elapsedMs);

        void Finish()
        {
            var seconds=Time.unscaledTime-start;
            var result=new Result
            {
                device=SystemInfo.deviceModel, graphics=SystemInfo.graphicsDeviceName,
                unity=Application.unityVersion, segment=segment, width=Screen.width, height=Screen.height,
                quality=quality, frames=frames.Count, seconds=seconds, fps=frames.Count/seconds,
                medianMs=Percentile(frames,.5f), p95Ms=Percentile(frames,.95f),
                cpuMedianMs=Percentile(cpu,.5f), cpuP95Ms=Percentile(cpu,.95f),
                gpuMedianMs=Percentile(gpu,.5f), gpuP95Ms=Percentile(gpu,.95f),
                peakMemoryMB=memory.Valid ? peakBytes/1048576f : -1,
                meanDrawCalls=drawSamples>0 ? (float)(draws/drawSamples) : -1,
                meanSubmittedTriangles=triangleSamples>0 ? (float)(submitted/triangleSamples) : -1,
                streamingSamples=streaming.Count, streamingP95Ms=Percentile(streaming,.95f), maximumSpeed=maximumSpeed
            };
            End();
            string path=Path.Combine(Application.persistentDataPath,$"Rex-{segment}-{DateTime.UtcNow:yyyyMMdd-HHmmss}.json");
            try
            {
                File.WriteAllText(path,JsonUtility.ToJson(result,true));
                Debug.Log("Rudrapur profile saved to "+path);
                status="Profile saved · Run again";
            }
            catch (IOException error)
            {
                Debug.LogWarning("Rudrapur profile could not be written. "+error.Message);
                status="Profile write failed";
            }
        }

        static float Percentile(List<float> values,float percentile)
        {
            if (values.Count==0) return -1;
            values.Sort();
            return values[Mathf.Clamp(Mathf.CeilToInt(values.Count*percentile)-1,0,values.Count-1)];
        }

        void End()
        {
            world.TileLoaded-=RecordStreaming;
            memory.Dispose();
            drawCalls.Dispose();
            triangles.Dispose();
            running=false;
        }

        void OnDestroy()
        {
            if (running) End();
        }
    }
}
