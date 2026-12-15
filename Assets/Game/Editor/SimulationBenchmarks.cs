using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using Aoc.Jobs;
using Aoc.Simulation;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Aoc.Editor
{
    /// <summary>Repeatable simulation-only timing; excludes rendering and scene setup.</summary>
    public static class SimulationBenchmarks
    {
        private const int Warmup = 20;
        private const int Samples = 120;

        /// <summary>Measure reference, Jobs, ECS slice and authoritative ECS storage across deterministic workloads.</summary>
        [MenuItem("Age of Conquest/Benchmarks/Run Simulation Suite")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Run the suite outside Play Mode.");

            var csv = new StringBuilder("units,backend,storage,grid,navigation,avoidance,warmup,ticks,mean_ms,p95_ms,max_ms,alive_end,width_mm,depth_mm,workload,formation_ms,fields_built,deferred_queries\n");
            try
            {
                foreach (int count in new[] { 100, 500, 1000, 2000, 5000, 10000, 20000, 30000, 50000 })
                {
                    Measure(csv, count, "managed", true, new ManagedMovementBackend());
                    Measure(csv, count, "jobs", true, new BurstMovementBackend());
                    Measure(csv, count, "ecs-slice", true, new EcsMovementBackend());
                    var ecsStore = new EcsUnitStore();
                    Measure(csv, count, "ecs-authoritative", true, ecsStore, ecsStore);
                    Measure(csv, count, "managed", true, new ManagedMovementBackend(), navigation: true);
                    Measure(csv, count, "jobs", true, new BurstMovementBackend(), navigation: true);
                    var navigationStore = new EcsUnitStore();
                    Measure(csv, count, "ecs-authoritative", true, navigationStore, navigationStore, navigation: true);
                    if (count == 20000 || count == 50000)
                    {
                        Measure(csv, count, "managed", true, new ManagedMovementBackend(), navigation: true, formation: true);
                        var formationStore = new EcsUnitStore();
                        Measure(csv, count, "ecs-authoritative", true, formationStore, formationStore, navigation: true, formation: true);
                    }
                    if (count == 5000 || count == 10000 || count == 20000)
                    {
                        Measure(csv, count, "managed", true, new ManagedMovementBackend(), navigation: true, classicTraffic: true);
                        var trafficStore = new EcsUnitStore();
                        Measure(csv, count, "ecs-authoritative", true, trafficStore, trafficStore, navigation: true, classicTraffic: true);
                    }
                    if (count <= 1000)
                        Measure(csv, count, "managed", false, new ManagedMovementBackend());
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/simulation-benchmark.csv", csv.ToString());
            File.WriteAllText("Logs/simulation-benchmark-environment.txt",
                $"Unity: {Application.unityVersion}\nOS: {SystemInfo.operatingSystem}\nCPU: {SystemInfo.processorType}\nLogical CPUs: {SystemInfo.processorCount}\nRAM MB: {SystemInfo.systemMemorySize}\n" +
                "Editor timings; not player-build FPS. Check Burst compilation status separately.\n");
            Debug.Log("Age of Conquest benchmark complete: Logs/simulation-benchmark.csv");
        }

        /// <summary>Capture warmed simulation tick timings and identify the complete workload configuration.</summary>
        private static void Measure(StringBuilder csv, int count, string backend, bool grid, IMovementBackend movement,
            IUnitStore store = null, bool navigation = false, bool formation = false, bool classicTraffic = false)
        {
            var navigationGrid = navigation ? NavigationGrid.CreatePrototype(WorldLayout.ForBenchmark(count)) : null;
            using (var match = Match.CreateBenchmark(count, movement, grid, navigationGrid, store, localAvoidance: navigation, classicRules: classicTraffic))
            {
                if (!Application.isBatchMode)
                    EditorUtility.DisplayProgressBar("Simulation benchmark", $"{count} units / {backend} / grid={grid} / nav={navigation}", count / (float)Match.MaximumBenchmarkUnits);
                for (int i = 0; i < Warmup; i++) match.Step();
                double orderMs = 0;
                if (formation)
                {
                    var orderTimer = Stopwatch.StartNew();
                    match.QueueBenchmarkFormations();
                    orderTimer.Stop(); orderMs = orderTimer.Elapsed.TotalMilliseconds;
                }
                long fields = 0, deferred = 0;
                double[] times = new double[Samples];
                var timer = new Stopwatch();
                double sum = 0;
                for (int i = 0; i < Samples; i++)
                {
                    timer.Restart();
                    match.Step();
                    timer.Stop();
                    double ms = timer.Elapsed.TotalMilliseconds;
                    times[i] = ms;
                    sum += ms;
                    fields += navigationGrid?.FieldsBuiltThisTick ?? 0;
                    deferred += navigationGrid?.DeferredQueries ?? 0;
                }
                Array.Sort(times);
                double p95 = times[(int)Math.Ceiling(Samples * .95) - 1];
                csv.AppendFormat(CultureInfo.InvariantCulture,
                    "{0},{1},{2},{3},{4},{5},{6},{7},{8:F6},{9:F6},{10:F6},{11},{12},{13},{14},{15:F6},{16},{17}\n",
                    count, backend, store == null ? "managed" : "ecs", grid ? 1 : 0, navigation ? 1 : 0, navigation ? 1 : 0,
                    Warmup, Samples, sum / Samples, p95, times[Samples - 1], match.LivingCount(0) + match.LivingCount(1), match.World.HalfWidth * 2, match.World.HalfDepth * 2,
                    classicTraffic ? "classic-isolated-traffic" : formation ? "distributed-formation" : "baseline", orderMs, fields, deferred);
            }
        }
    }
}
