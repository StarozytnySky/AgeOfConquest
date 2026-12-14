using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace Aoc.Prototype
{
    /// <summary>Developer-only measurement of a running classic world; frame time includes simulation, UI and frame cap.</summary>
    internal sealed class ClassicRenderBenchmark
    {
        private const int MinimumWarmup = 120, StableWarmup = 30, MaximumWarmup = 900, SampleCount = 300;
        private readonly int requestedUnits;
        private readonly bool localArt, optimizedAtlases;
        private double warmupPeakFrameMs, warmupPeakSpriteCpuMs, warmupPeakUploadMs;
        private int warmupPeakPending;
        private readonly Sample[] samples = new Sample[SampleCount];
        private readonly FrameTiming[] frameTimings = new FrameTiming[1];
        private readonly ClassicVisualCapture.Presentation snapshot = new ClassicVisualCapture.Presentation();
        private int warmup, stable, count;
        private bool done;
        internal string ReportPath { get; private set; }

        [Serializable]
        private sealed class ReportMetadata
        {
            public int schema = 2;
            public string gameVersion, unityVersion, operatingSystem, cpu, gpu, graphicsApi, cameraMode = "tactical", csvSha256;
            public int requestedUnits, sampleCount, warmupFrames, stableWarmupFrames, seed, vSync, targetFrameRate, graphicsMemoryMB;
            public bool editor, localArtRequested, optimizedAtlases, fog, infrastructure;
        }

        private struct Sample
        {
            internal int Tick, Alive, Sprites, Local, Shadows, Batches, Pending, Failed, R8, Width, Height, Arrows, Walls, Services;
            internal long UnitBytes, ShadowBytes, ManagedBytes, TotalAllocatedBytes, WallBytes, DroppedArrows, ServiceBytes;
            internal int Effects, EffectEvents;
            internal long DroppedEffects, DroppedCasualties;
            internal int Corpses;
            internal double FrameMs, SpriteCpuMs, UploadMs, DeviceCpuMs, DeviceGpuMs;
        }

        /// <summary>Allocate a bounded sample buffer once per developer fixture.</summary>
        internal ClassicRenderBenchmark(int units, bool localArt, bool optimizedAtlases)
        { requestedUnits = units; this.localArt = localArt; this.optimizedAtlases = optimizedAtlases; }

        /// <summary>Capture actual submitted sprite counters after LateUpdate, excluding paused and strategic frames.</summary>
        internal void Record(PrototypeView view, double spriteCpuMs)
        {
            if (done) return;
            view.FillRenderMetrics(snapshot);
            var p = snapshot;
            FrameTimingManager.CaptureFrameTimings();
            uint timingCount = FrameTimingManager.GetLatestTimings(1, frameTimings);
            // Unity can return older completed timings, or no timing at all on unsupported backends.
            double deviceCpu = timingCount > 0 ? frameTimings[0].cpuFrameTime : 0;
            double deviceGpu = timingCount > 0 ? frameTimings[0].gpuFrameTime : 0;
            if (warmup < MaximumWarmup && (warmup < MinimumWarmup || stable < StableWarmup))
            {
                warmup++;
                warmupPeakFrameMs = Math.Max(warmupPeakFrameMs,p.frameMilliseconds);
                warmupPeakSpriteCpuMs = Math.Max(warmupPeakSpriteCpuMs,spriteCpuMs);
                warmupPeakUploadMs = Math.Max(warmupPeakUploadMs,p.atlasUploadMilliseconds);
                warmupPeakPending = Math.Max(warmupPeakPending,p.pendingAtlases);
                stable = p.pendingAtlases == 0 && view.PendingTerrainChunks == 0 ? stable + 1 : 0;
                return;
            }
            samples[count++] = new Sample
            {
                Tick = view.SimulationTick, Alive = p.activeUnits, Sprites = p.spriteUnits, Local = p.localUnits,
                Shadows = p.localUnitShadows, Batches = p.spriteBatches, Pending = p.pendingAtlases,
                Failed = p.failedAtlases, R8 = p.compactShadowAtlases, Width = Screen.width, Height = Screen.height,
                UnitBytes = p.unitAtlasBytes, ShadowBytes = p.shadowAtlasBytes, FrameMs = p.frameMilliseconds,
                Arrows = p.arrowSprites, Walls = p.directionalWallSprites, WallBytes = p.directionalWallBytes, DroppedArrows = p.droppedArrowVisuals,
                Services = p.serviceSprites, ServiceBytes = p.serviceAtlasBytes,
                Effects = p.worldEffectSprites, EffectEvents = p.worldEffectEvents, DroppedEffects = p.droppedWorldEffects,
                Corpses = p.corpseSprites, DroppedCasualties = p.droppedUnitCasualties,
                SpriteCpuMs = spriteCpuMs, UploadMs = p.atlasUploadMilliseconds, DeviceCpuMs = deviceCpu, DeviceGpuMs = deviceGpu,
                ManagedBytes = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong(), TotalAllocatedBytes = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()
            };
            if (count != SampleCount) return;
            done = true;
            try { Write(view); }
            catch (Exception ex) { Debug.LogWarning("Classic rendering benchmark report failed: " + ex.Message); }
        }

        /// <summary>Write unaggregated samples and a hardware-tagged summary once, after all measurements are collected.</summary>
        private void Write(PrototypeView view)
        {
            string folder = Path.Combine(Application.persistentDataPath,"Benchmarks");
            Directory.CreateDirectory(folder);
            string stem = Path.Combine(folder,"classic-render-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+"-"+Guid.NewGuid().ToString("N").Substring(0,8));
            var csv = new StringBuilder("tick,alive,submitted_sprites,local_sprites,local_shadows,sprite_batches,pending_atlases,failed_atlases,r8_atlases,unit_atlas_bytes,shadow_atlas_bytes,width,height,frame_ms,sprite_cpu_ms,upload_cpu_ms,managed_bytes,total_unity_allocated_bytes,device_cpu_ms,device_gpu_ms,arrow_sprites,directional_wall_sprites,directional_wall_atlas_bytes,dropped_arrow_visuals,service_sprites,service_atlas_bytes,world_effect_sprites,world_effect_events,dropped_world_effects,corpse_sprites,dropped_unit_casualties\n");
            var frame = new double[count]; var cpu = new double[count]; var upload = new double[count];
            int minAlive = int.MaxValue, maxSprites = 0, maxLocal = 0, maxPending = 0, maxFailed = 0, maxR8 = 0;
            long maxUnitBytes = 0, maxShadowBytes = 0, maxWallBytes = 0, maxDroppedArrows = 0, maxServiceBytes = 0;
            int maxArrows = 0, maxWalls = 0, maxServices = 0, maxEffects = 0, maxEffectEvents = 0;
            long maxDroppedEffects = 0, maxDroppedCasualties = 0;
            int maxCorpses = 0;
            for (int i = 0; i < count; i++)
            {
                Sample s = samples[i];
                frame[i] = s.FrameMs; cpu[i] = s.SpriteCpuMs; upload[i] = s.UploadMs;
                minAlive = Math.Min(minAlive,s.Alive); maxSprites = Math.Max(maxSprites,s.Sprites);
                maxLocal = Math.Max(maxLocal,s.Local); maxPending = Math.Max(maxPending,s.Pending);
                maxFailed = Math.Max(maxFailed,s.Failed); maxR8 = Math.Max(maxR8,s.R8);
                maxUnitBytes = Math.Max(maxUnitBytes,s.UnitBytes); maxShadowBytes = Math.Max(maxShadowBytes,s.ShadowBytes);
                maxArrows = Math.Max(maxArrows,s.Arrows); maxWalls = Math.Max(maxWalls,s.Walls);
                maxWallBytes = Math.Max(maxWallBytes,s.WallBytes); maxDroppedArrows = Math.Max(maxDroppedArrows,s.DroppedArrows);
                maxEffects = Math.Max(maxEffects,s.Effects); maxEffectEvents = Math.Max(maxEffectEvents,s.EffectEvents);
                maxDroppedEffects = Math.Max(maxDroppedEffects,s.DroppedEffects);
                maxCorpses = Math.Max(maxCorpses,s.Corpses);
                maxDroppedCasualties = Math.Max(maxDroppedCasualties,s.DroppedCasualties);
                maxServices = Math.Max(maxServices,s.Services); maxServiceBytes = Math.Max(maxServiceBytes,s.ServiceBytes);
                csv.AppendFormat(CultureInfo.InvariantCulture,"{0},{1},{2},{3},{4},{5},{6},{7},{8},{9},{10},{11},{12},{13:F4},{14:F4},{15:F4},{16},{17},{18:F4},{19:F4},{20},{21},{22},{23},{24},{25},{26},{27},{28},{29},{30}\n",
                    s.Tick,s.Alive,s.Sprites,s.Local,s.Shadows,s.Batches,s.Pending,s.Failed,s.R8,s.UnitBytes,s.ShadowBytes,s.Width,s.Height,s.FrameMs,s.SpriteCpuMs,s.UploadMs,s.ManagedBytes,s.TotalAllocatedBytes,s.DeviceCpuMs,s.DeviceGpuMs,s.Arrows,s.Walls,s.WallBytes,s.DroppedArrows,s.Services,s.ServiceBytes,s.Effects,s.EffectEvents,s.DroppedEffects,s.Corpses,s.DroppedCasualties);
            }
            string csvPath = stem + ".csv";
            File.WriteAllText(csvPath, csv.ToString());
            string csvHash;
            using (var stream = File.OpenRead(csvPath))
            using (var sha = System.Security.Cryptography.SHA256.Create())
                csvHash = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
            var metadata = new ReportMetadata
            {
                gameVersion = Application.version, unityVersion = Application.unityVersion,
                operatingSystem = SystemInfo.operatingSystem, cpu = SystemInfo.processorType,
                gpu = SystemInfo.graphicsDeviceName, graphicsApi = SystemInfo.graphicsDeviceType.ToString(),
                graphicsMemoryMB = SystemInfo.graphicsMemorySize, requestedUnits = requestedUnits,
                sampleCount = count, warmupFrames = warmup, stableWarmupFrames = stable,
                seed = view.EffectiveMapSeed, vSync = QualitySettings.vSyncCount,
                targetFrameRate = Application.targetFrameRate, editor = Application.isEditor,
                localArtRequested = localArt, optimizedAtlases = optimizedAtlases,
                fog = view.FogEnabled, infrastructure = view.InfrastructureEnabled, csvSha256 = csvHash
            };

            var text = new StringBuilder();
            text.AppendLine("CK-12.12 classic world rendering benchmark (device timings may be delayed or unsupported)");
            text.AppendLine($"Unity={Application.unityVersion}; game={Application.version}; editor={Application.isEditor}; CPU={SystemInfo.processorType}; GPU={SystemInfo.graphicsDeviceName}; API={SystemInfo.graphicsDeviceType}; VRAM reported MB={SystemInfo.graphicsMemorySize}; OS={SystemInfo.operatingSystem}");
            text.AppendLine($"Requested={requestedUnits}; min alive={minAlive}; max submitted sprites={maxSprites}; max local sprites={maxLocal}; local art requested={localArt}; optimized loading/format={optimizedAtlases}; fog={view.FogEnabled}; infrastructure={view.InfrastructureEnabled}; seed={view.EffectiveMapSeed}; samples={count}; warmup frames={warmup}; stable warmup frames={stable}");
            text.AppendLine($"Resolution first/last={samples[0].Width}x{samples[0].Height}/{samples[count-1].Width}x{samples[count-1].Height}; VSync={QualitySettings.vSyncCount}; targetFrameRate={Application.targetFrameRate}; max pending={maxPending}; max failed={maxFailed}; max R8={maxR8}");
            text.AppendLine($"Ticks first/last={samples[0].Tick}/{samples[count-1].Tick}; peak nominal body bytes={maxUnitBytes}; peak nominal shadow bytes={maxShadowBytes}");
            text.AppendLine($"Max submitted arrows={maxArrows}; max directional wall sprites={maxWalls}; peak nominal directional wall atlas bytes={maxWallBytes}; peak dropped arrow visuals={maxDroppedArrows}");
            text.AppendLine($"Max submitted effects={maxEffects}; peak effect history={maxEffectEvents}; peak dropped effects={maxDroppedEffects}");
            text.AppendLine($"Max submitted corpses={maxCorpses}; peak dropped casualty observations/admissions={maxDroppedCasualties}");
            text.AppendLine($"Max submitted service buildings={maxServices}; peak nominal service atlas bytes={maxServiceBytes}");
            text.AppendLine(FormattableString.Invariant($"Warmup peak full-frame ms={warmupPeakFrameMs:F3}; sprite CPU ms={warmupPeakSpriteCpuMs:F3}; atlas pump ms={warmupPeakUploadMs:F3}; peak pending={warmupPeakPending}"));
            text.AppendLine($"Managed bytes first/last={samples[0].ManagedBytes}/{samples[count-1].ManagedBytes}; Unity allocated bytes first/last={samples[0].TotalAllocatedBytes}/{samples[count-1].TotalAllocatedBytes}");
            double frameTotal = 0; foreach (double value in frame) frameTotal += value;
            text.AppendLine(FormattableString.Invariant($"Observed mean FPS (includes frame cap)={(frameTotal > 0 ? 1000 * count / frameTotal : 0):F2}"));
            AppendStats(text,"Full frame (includes frame cap)",frame);
            AppendStats(text,"Classic sprite CPU submission (includes uploads)",cpu);
            AppendStats(text,"Atlas pump CPU (sync comparison loads are included in sprite CPU instead)",upload);
            AppendDeviceStats(text, "Unity device CPU", samples, count, false);
            AppendDeviceStats(text, "Unity device GPU", samples, count, true);
            text.AppendLine("Not a PASS/FAIL threshold. Live population can fall due to normal combat; submitted sprites are camera/chunk-filtered and need not equal living population. Local pack fallback and pending uploads are reported; compare identical resolution, seed, camera path and pack selection.");
            File.WriteAllText(stem + ".txt", text.ToString());
            File.WriteAllText(stem + ".json", JsonUtility.ToJson(metadata, true));
            ReportPath = stem + ".txt";
            Debug.Log("AOC classic rendering benchmark: " + ReportPath + "\n" + text);
        }

        /// <summary>Exclude unavailable device timings instead of reporting zero as a successful measurement.</summary>
        private static void AppendDeviceStats(StringBuilder text, string label, Sample[] source, int count, bool gpu)
        {
            var valid = new System.Collections.Generic.List<double>(count);
            for (int i = 0; i < count; i++)
            {
                double value = gpu ? source[i].DeviceGpuMs : source[i].DeviceCpuMs;
                if (value > 0 && !double.IsNaN(value) && !double.IsInfinity(value)) valid.Add(value);
            }
            text.AppendLine($"{label}: available samples={valid.Count}/{count} (may be delayed/repeated by Unity)");
            if (valid.Count > 0) AppendStats(text, label, valid.ToArray());
        }

        /// <summary>Report mean, nearest-rank p95/p99 and maximum for the supplied samples.</summary>
        private static void AppendStats(StringBuilder text, string label, double[] times)
        {
            Array.Sort(times);
            double sum = 0; foreach (double value in times) sum += value;
            text.AppendFormat(CultureInfo.InvariantCulture,"{0}: mean={1:F3} ms; p95={2:F3}; p99={3:F3}; max={4:F3}\n",
                label,sum/times.Length,times[(int)Math.Ceiling(times.Length*.95)-1],times[(int)Math.Ceiling(times.Length*.99)-1],times[times.Length-1]);
        }
    }
}
