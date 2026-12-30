using System.Collections.Generic;
using HumanityScattered.UI;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.UI;

namespace HumanityScattered.Dev
{
    /// <summary>F3: frame times and render statistics. Also the data source for the benchmark.</summary>
    public sealed class PerfOverlay : MonoBehaviour
    {
        Game g; Canvas canvas; Text text; LineGraphic graph; readonly float[] ring = new float[240]; int head; float next; ProfilerRecorder draws, setpass, tris, verts; readonly FrameTiming[] timing = new FrameTiming[1];
        public double CpuMs { get; private set; } public double GpuMs { get; private set; } public long DrawCalls => draws.Valid ? draws.LastValue : -1; public long SetPass => setpass.Valid ? setpass.LastValue : -1; public long Triangles => tris.Valid ? tris.LastValue : -1;

        public void Init(Game game) { g = game; }
        void OnEnable() { draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count"); setpass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count"); tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count"); verts = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Vertices Count"); }
        void OnDisable() { draws.Dispose(); setpass.Dispose(); tris.Dispose(); verts.Dispose(); }

        void Build()
        {
            canvas = Ui.Overlay("Performance", 80); canvas.transform.SetParent(transform, false); var p = Ui.Place(Ui.Box(canvas.transform, Tone.Panel), new Vector2(0, 1), new Vector2(24, -24), new Vector2(430, 330)); text = Ui.Place(Ui.Label(p.transform, "", 17, Tone.Text, TextAnchor.UpperLeft, Ui.Face.Mono), new Vector2(0, 1), new Vector2(16, -12), new Vector2(400, 220)); graph = Ui.Place(Ui.Node("Graph", p.transform).gameObject.AddComponent<LineGraphic>(), Vector2.zero, new Vector2(15, 12), new Vector2(400, 80), Vector2.zero); graph.raycastTarget = false; canvas.enabled = false;
        }

        /// <summary>Where the time of a long frame went. The numbers arrive some frames later, so the bench asks for them.</summary>
        public string Long = ""; readonly FrameTiming[] recent = new FrameTiming[8]; double lastLong;
        void Seek() { uint n = FrameTimingManager.GetLatestTimings(8, recent); for (int i = 0; i < n; i++) { ref var t = ref recent[i]; if (t.cpuFrameTime < 100 || t.frameStartTimestamp <= lastLong) continue; lastLong = t.frameStartTimestamp; Long = $"{t.cpuFrameTime:0} ms: main thread {t.cpuMainThreadFrameTime:0}, waiting for the picture {t.cpuMainThreadPresentWaitTime:0}, render thread {t.cpuRenderThreadFrameTime:0}, GPU {t.gpuFrameTime:0}"; Debug.Log("[HS]   long frame took " + Long); } }

        void Update()
        {
            float ms = Time.unscaledDeltaTime * 1000; ring[head++ % ring.Length] = ms; FrameTimingManager.CaptureFrameTimings(); Seek(); if (FrameTimingManager.GetLatestTimings(1, timing) > 0) { CpuMs = timing[0].cpuMainThreadFrameTime + 0; GpuMs = timing[0].gpuFrameTime; }
            if (!g.Ready) return; if (!canvas) Build(); if (g.automation == null && Input.GetKeyDown(KeyCode.F3)) canvas.enabled = !canvas.enabled; if (!canvas.enabled) return;
            graph.segs.Clear(); for (int i = 1; i < ring.Length; i++) { float a = ring[(head + i - 1) % ring.Length], b = ring[(head + i) % ring.Length]; float X(int k) => -200 + k * 400f / ring.Length; float Y(float v) => -40 + Mathf.Min(v, 50) * 1.6f; graph.Line(new Vector2(X(i - 1), Y(a)), new Vector2(X(i), Y(b)), 1.5f, b > 33.4f ? Tone.Bad : b > 17 ? Tone.Accent : Tone.Good); } graph.Line(new Vector2(-200, -40 + 26.7f), new Vector2(200, -40 + 26.7f), 1, Tone.Line); graph.SetVerticesDirty();
            if (Time.unscaledTime < next) return; next = Time.unscaledTime + 0.25f; var s = new List<float>(ring); s.Sort(); float avg = 0; foreach (var v in s) avg += v / s.Count;
            text.text = $"{1000 / Mathf.Max(avg, 0.01f):0} FPS   {avg:0.0} ms   1% {s[s.Count - 3]:0.0} ms\nCPU {CpuMs:0.0} ms   GPU {GpuMs:0.0} ms\nDraws {DrawCalls}   SetPass {SetPass}\nTris {Triangles / 1000:#,0}k   Verts {verts.LastValue / 1000:#,0}k\nRocks {g.field.Drawn}/{g.field.Count}   Shots {g.fx.LiveShots}\nMemory {Profiler.GetTotalAllocatedMemoryLong() >> 20} MB   GC {System.GC.GetTotalMemory(false) >> 20} MB\n{Screen.width}x{Screen.height} x{g.settings.renderScale:0.00}  {g.settings.quality}  MSAA {g.settings.msaa}\nOrigin {Space.WorldSpace.Origin.x / 1000:0}, {Space.WorldSpace.Origin.y / 1000:0}, {Space.WorldSpace.Origin.z / 1000:0} km\n{SystemInfo.graphicsDeviceName}";
        }
    }
}
