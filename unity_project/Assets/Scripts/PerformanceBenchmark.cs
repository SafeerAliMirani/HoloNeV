using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.Profiling;

public class PerformanceBenchmark : MonoBehaviour
{
    public bool autoStart = false;
    public KeyCode startKey = KeyCode.B;
    public int[] neuronCounts = { 100, 1000, 10000, 50000, 100000, 288027 };
    public bool sweepCubeAndSphere = true;
    public float settleSeconds = 1.0f;
    public float warmupSeconds = 0.75f;
    public float measureSeconds = 4.0f;
    public bool showOverlay = true;

    private enum State { Static, Rotating, Scaling }

    private NeuronDataLoader loader;
    private NeuronRenderer rend;

    private bool running, collecting;
    private string stamp, status = "idle";
    private State state;
    private int count;
    private string meshName = "Cube";
    private float angle, scaleVal = 1f, scaleDir = 1f;
    private int prevVSync, prevTarget;
    private Mesh originalMesh, cubeMesh, sphereMesh;
    private bool anyGpuTiming;

    private readonly List<float> ms = new List<float>(4000);
    private readonly List<double> cpuMain = new List<double>(4000);
    private readonly List<double> gpu = new List<double>(4000);
    private readonly List<long> gpuMem = new List<long>(400);
    private readonly FrameTiming[] timing = new FrameTiming[1];

    private readonly StringBuilder summary = new StringBuilder();
    private readonly StringBuilder raw = new StringBuilder();

    void Start()
    {
        loader = FindObjectOfType<NeuronDataLoader>();
        rend = FindObjectOfType<NeuronRenderer>();
        Directory.CreateDirectory(OutDir());
        if (autoStart) Begin();
    }

    void Update()
    {
        if (Input.GetKeyDown(startKey) && !running) Begin();
        if (!collecting) return;

        if (state == State.Rotating)
        {
            angle += 30f * Time.deltaTime;
            rend.UpdateRotation(angle);
        }
        else if (state == State.Scaling)
        {
            scaleVal += scaleDir * 0.5f * Time.deltaTime;
            if (scaleVal > 2f) { scaleVal = 2f; scaleDir = -1f; }
            else if (scaleVal < 0.5f) { scaleVal = 0.5f; scaleDir = 1f; }
            rend.UpdateScale(scaleVal);
        }
    }

    private void Begin()
    {
        if (loader == null || rend == null)
        {
            Debug.LogError("Benchmark: NeuronDataLoader / NeuronRenderer not found.");
            return;
        }
        running = true;
        anyGpuTiming = false;
        stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");

        prevVSync = QualitySettings.vSyncCount;
        prevTarget = Application.targetFrameRate;
        QualitySettings.vSyncCount = 0;       // uncap so workstation FPS is true throughput
        Application.targetFrameRate = -1;

        originalMesh = rend.instanceMesh;
        cubeMesh = MakePrimitiveMesh(PrimitiveType.Cube);
        sphereMesh = MakePrimitiveMesh(PrimitiveType.Sphere);

        summary.Clear();
        raw.Clear();
        summary.AppendLine("mesh,mesh_vertices,xr_active,neurons,state,frames,mean_fps,mean_ms,median_ms,std_ms,min_ms,max_ms,p95_ms,p99_ms,one_pct_low_fps,pct_below_60,pct_below_45,cpu_main_ms,gpu_ms,gpu_mem_mb");
        raw.AppendLine("mesh,xr_active,neurons,state,frame,ms,fps,cpu_main_ms,gpu_ms");

        StartCoroutine(Sweep());
    }

    private Mesh MakePrimitiveMesh(PrimitiveType t)
    {
        var go = GameObject.CreatePrimitive(t);
        var m = go.GetComponent<MeshFilter>().sharedMesh; // built-in shared mesh, survives Destroy
        Destroy(go);
        return m;
    }

    private IEnumerator Sweep()
    {
        var meshes = new List<KeyValuePair<string, Mesh>>();
        meshes.Add(new KeyValuePair<string, Mesh>("Cube", cubeMesh));
        if (sweepCubeAndSphere) meshes.Add(new KeyValuePair<string, Mesh>("Sphere", sphereMesh));

        bool xr = UnityEngine.XR.XRSettings.isDeviceActive;

        foreach (var mk in meshes)
        {
            meshName = mk.Key;
            rend.instanceMesh = mk.Value;
            foreach (int c in neuronCounts)
            {
                count = c;
                status = $"{meshName}: loading {c}";
                var mode = c >= 288027 ? NeuronDataLoader.DatasetLoadMode.Full : NeuronDataLoader.DatasetLoadMode.Partial;
                loader.SetDatasetMode(mode, c);
                yield return new WaitForSeconds(settleSeconds);

                foreach (State s in new[] { State.Static, State.Rotating, State.Scaling })
                    yield return Condition(s, meshName, mk.Value.vertexCount, xr);
            }
        }

        rend.instanceMesh = originalMesh;
        QualitySettings.vSyncCount = prevVSync;
        Application.targetFrameRate = prevTarget;

        string tag = xr ? "ondevice" : "workstation";
        File.WriteAllText(Path.Combine(OutDir(), $"summary_{tag}_{stamp}.csv"), summary.ToString());
        File.WriteAllText(Path.Combine(OutDir(), $"frametimes_{tag}_{stamp}.csv"), raw.ToString());

        if (!anyGpuTiming)
            Debug.LogWarning("Benchmark: GPU/CPU frame times were all zero. Enable Player > Other Settings > 'Frame Timing Stats' and re-run.");
        Debug.Log($"Benchmark complete ({tag}) -> {OutDir()}");
        status = "done";
        running = false;
    }

    private IEnumerator Condition(State s, string mn, int verts, bool xr)
    {
        state = s;
        angle = 0f; scaleVal = 1f; scaleDir = 1f;
        rend.UpdateRotation(0f);
        rend.UpdateScale(1f);

        ms.Clear(); cpuMain.Clear(); gpu.Clear(); gpuMem.Clear();

        status = $"{mn} {count} {s} (warmup)";
        float t = 0f;
        while (t < warmupSeconds) { t += Time.unscaledDeltaTime; yield return null; }

        status = $"{mn} {count} {s}";
        collecting = true;
        t = 0f;
        int memTick = 0;
        while (t < measureSeconds)
        {
            float fm = Time.unscaledDeltaTime * 1000f;
            ms.Add(fm);

            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, timing) > 0)
            {
                cpuMain.Add(timing[0].cpuMainThreadFrameTime);
                gpu.Add(timing[0].gpuFrameTime);
                if (timing[0].gpuFrameTime > 0) anyGpuTiming = true;
            }
            if (++memTick >= 30) { memTick = 0; gpuMem.Add(Profiler.GetAllocatedMemoryForGraphicsDriver()); }

            t += Time.unscaledDeltaTime;
            yield return null;
        }
        collecting = false;

        WriteCondition(s, mn, verts, xr);
    }

    private void WriteCondition(State s, string mn, int verts, bool xr)
    {
        int n = ms.Count;
        if (n == 0) return;

        var sorted = new List<float>(ms);
        sorted.Sort();

        float mean = ms.Average();
        double sq = 0;
        foreach (var v in ms) sq += (v - mean) * (v - mean);
        float std = (float)Math.Sqrt(sq / n);

        int onePct = Mathf.Max(1, Mathf.RoundToInt(n * 0.01f));
        float slow = 0f;
        for (int i = n - onePct; i < n; i++) slow += sorted[i];
        float onePctLowFps = 1000f / (slow / onePct);

        float below60 = 100f * ms.Count(x => x > 1000f / 60f) / n;
        float below45 = 100f * ms.Count(x => x > 1000f / 45f) / n;
        double cpu = cpuMain.Count > 0 ? cpuMain.Average() : 0;
        double g = gpu.Count > 0 ? gpu.Average() : 0;
        float memMb = gpuMem.Count > 0 ? gpuMem.Max() / 1e6f : 0;

        var ic = CultureInfo.InvariantCulture;
        summary.AppendLine(string.Join(",", new[]
        {
            mn, verts.ToString(ic), xr ? "1" : "0", count.ToString(ic), s.ToString(), n.ToString(ic),
            (1000f / mean).ToString("F2", ic), mean.ToString("F4", ic), Pct(sorted, 50).ToString("F4", ic),
            std.ToString("F4", ic), sorted[0].ToString("F4", ic), sorted[n - 1].ToString("F4", ic),
            Pct(sorted, 95).ToString("F4", ic), Pct(sorted, 99).ToString("F4", ic),
            onePctLowFps.ToString("F2", ic), below60.ToString("F2", ic), below45.ToString("F2", ic),
            cpu.ToString("F4", ic), g.ToString("F4", ic), memMb.ToString("F2", ic)
        }));

        for (int i = 0; i < n; i++)
        {
            float f = ms[i];
            raw.Append(mn).Append(',').Append(xr ? "1" : "0").Append(',').Append(count).Append(',').Append(s).Append(',')
               .Append(i).Append(',').Append(f.ToString("F4", ic)).Append(',').Append((f > 0 ? 1000f / f : 0).ToString("F2", ic)).Append(',')
               .Append((i < cpuMain.Count ? cpuMain[i] : 0).ToString("F4", ic)).Append(',')
               .Append((i < gpu.Count ? gpu[i] : 0).ToString("F4", ic)).Append('\n');
        }
    }

    private static float Pct(List<float> sorted, float p)
    {
        if (sorted.Count == 1) return sorted[0];
        float rank = (p / 100f) * (sorted.Count - 1);
        int lo = Mathf.FloorToInt(rank);
        int hi = Mathf.CeilToInt(rank);
        return Mathf.Lerp(sorted[lo], sorted[hi], rank - lo);
    }

    private string OutDir() => Path.Combine(Application.persistentDataPath, "Benchmark");

    private void OnApplicationQuit()
    {
        if (running)
        {
            QualitySettings.vSyncCount = prevVSync;
            Application.targetFrameRate = prevTarget;
            if (rend != null && originalMesh != null) rend.instanceMesh = originalMesh;
        }
    }

    void OnGUI()
    {
        if (!showOverlay) return;
        GUI.Label(new Rect(12, 12, 760, 24),
            running ? $"BENCHMARK (auto): {status}" : $"press {startKey} to run full automatic benchmark");
    }
}
