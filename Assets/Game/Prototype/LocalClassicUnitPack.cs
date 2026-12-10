using System;
using System.IO;
using Aoc.Simulation;
using UnityEngine;
using UnityEngine.Rendering;
using Unity.Scripting.LifecycleManagement;

namespace Aoc.Prototype
{
    /// <summary>Local, presentation-only directional animation atlases with a bounded match-owned GPU cache.</summary>
    internal sealed class LocalClassicUnitPack : IDisposable
    {
        private const long Budget = 320L * 1024 * 1024;
        [NoAutoStaticsCleanup] // Fixed reference IDs, never match state.
        internal static readonly string[] Ids = {
            "GSwordsman", "GArcher", "GAxeman", "GSpearman", "GHorseman", "GWFighter",
            "GVikingLord", "GDruid", "RHastatus", "RArcher", "RGladiator", "RPrinciple",
            "RScout", "RPraetorian", "RLiberatus", "RPriest", "HeroGaul", "HeroRoman"
        };
        [NoAutoStaticsCleanup] // Fixed clip names.
        internal static readonly string[] Poses = { "idle", "walk", "attack", "death" };

        [Serializable]
        internal sealed class Entry
        {
            public int x, y, width, height, left, top;

            /// <summary>Inset UVs to the center of the outer pixels and invert the source Y axis.</summary>
            internal Vector4 Frame(int w, int h) =>
                new Vector4((x + .5f) / w, (h - y - height + .5f) / h,
                    (width - 1f) / w, (height - 1f) / h);

            /// <summary>Keep the original projected origin and crop size in the shared card convention.</summary>
            internal Matrix4x4 Matrix(Vector3 origin, Camera camera, float pixelsPerUnit)
            {
                Vector3 anchor = origin + camera.transform.right * ((left + width * .5f) / pixelsPerUnit)
                    - camera.transform.up * ((top + height * .875f) / pixelsPerUnit);
                float downward = Mathf.Max(0, (top + height) / pixelsPerUnit * camera.transform.up.y);
                if (camera.transform.forward.y < -.05f)
                    anchor -= camera.transform.forward * (downward / -camera.transform.forward.y);
                return Matrix4x4.TRS(anchor, camera.transform.rotation,
                    new Vector3(width / pixelsPerUnit, height / pixelsPerUnit, 1));
            }
        }

        [Serializable]
        internal sealed class Descriptor
        {
            public int schema, width, height, rows, directions, duration, actionTime;
            public string pose, sha256;
            public float pixelsPerWorldUnit;
            public int[] durations, timelineRows;
            public Entry[] entries;
        }

        internal sealed class Clip : IDisposable
        {
            internal readonly Descriptor Data;
            internal readonly Texture2D Texture;
            internal readonly Material Material;
            internal readonly Vector4[] Frames;

            /// <summary>Cache atlas UVs once; no frame metadata allocations during rendering.</summary>
            internal Clip(Descriptor data, Texture2D texture, Material material)
            {
                Data = data; Texture = texture; Material = material;
                Frames = new Vector4[data.entries.Length];
                for (int i = 0; i < Frames.Length; i++) Frames[i] = data.entries[i].Frame(data.width, data.height);
            }

            /// <summary>Release owned GPU resources.</summary>
            public void Dispose()
            {
                UnityEngine.Object.Destroy(Material);
                UnityEngine.Object.Destroy(Texture);
            }
        }

        private readonly Shader shader;
        private readonly bool hasGraphics;
        private readonly Clip[] clips = new Clip[18 * 4];
        private readonly bool[] attempted = new bool[18 * 4];
        private long bytes;
        private bool disposed;

        /// <summary>Create an empty cache; no original asset is required to start a match.</summary>
        internal LocalClassicUnitPack(Shader shader)
        {
            this.shader = shader;
            hasGraphics = SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;
        }

        /// <summary>Resolve known classes; legacy, wagon and other unsupported classes retain their independent art.</summary>
        internal static int ClassIndex(ClassicUnitClass id, int faction)
        {
            int value = (int)id;
            if (value >= (int)ClassicUnitClass.GSwordsman && value <= (int)ClassicUnitClass.RPriest)
                return value - (int)ClassicUnitClass.GSwordsman;
            if (id == ClassicUnitClass.Hero) return faction == 1 ? 17 : 16;
            return -1;
        }

        /// <summary>Resolve the original row-major direction column. Zero faces down; indices increase toward screen left.</summary>
        internal static int Direction(float heading, int directions) =>
            (Mathf.RoundToInt(heading * directions / 360f) + directions / 2 + directions) % directions;

        /// <summary>Sample original positive frame durations with looped idle/walk and clamped attack/death.</summary>
        internal static int FrameIndex(Descriptor d, int elapsedTicks, float heading, bool loop)
        {
            long ms = (long)Mathf.Max(0, elapsedTicks) * 1000 / Match.TicksPerSecond;
            int time = (int)(loop ? ms % d.duration : Math.Min(ms, d.duration - 1L));
            int row = d.timelineRows[d.timelineRows.Length - 1];
            for (int i = 0; i < d.durations.Length; i++)
            {
                if (time < d.durations[i]) { row = d.timelineRows[i]; break; }
                time -= d.durations[i];
            }
            return row * d.directions + Direction(heading, d.directions);
        }

        /// <summary>Validate all manifest bounds before allocating textures; known identifiers are never taken from paths.</summary>
        internal static bool Valid(Descriptor d, string pose)
        {
            if (d == null || d.schema != 1 || d.pose != pose || !PowerOfTwo(d.width) || !PowerOfTwo(d.height) ||
                d.rows < 1 || d.rows > 64 || (d.directions != 8 && d.directions != 12) ||
                !(d.pixelsPerWorldUnit >= 16 && d.pixelsPerWorldUnit <= 128) ||
                string.IsNullOrEmpty(d.sha256) || d.sha256.Length != 64 ||
                d.duration <= 0 || d.duration > 60000 || d.actionTime < 0 || d.actionTime > d.duration ||
                d.durations == null || d.timelineRows == null || d.durations.Length < 1 ||
                d.durations.Length > 128 || d.durations.Length != d.timelineRows.Length ||
                d.entries == null || d.entries.Length != d.rows * d.directions) return false;
            long total = 0;
            for (int i = 0; i < d.durations.Length; i++)
            {
                if (d.durations[i] <= 0 || d.durations[i] > 60000 ||
                    d.timelineRows[i] < 0 || d.timelineRows[i] >= d.rows) return false;
                total += d.durations[i];
            }
            if (total != d.duration) return false;
            for (int i = 0; i < d.entries.Length; i++)
            {
                Entry e = d.entries[i];
                if (e == null || e.width < 1 || e.height < 1 || e.width > 512 || e.height > 512 ||
                    e.x < 2 || e.y < 2 || e.x > d.width - e.width - 2 || e.y > d.height - e.height - 2 ||
                    e.left < -1024 || e.left > 1024 || e.top < -1024 || e.top > 1024) return false;
                for (int j = 0; j < i; j++)
                {
                    Entry other = d.entries[j];
                    if (e.x < other.x + other.width + 2 && e.x + e.width + 2 > other.x &&
                        e.y < other.y + other.height + 2 && e.y + e.height + 2 > other.y) return false;
                }
            }
            return true;
        }

        /// <summary>Only bounded power-of-two atlas dimensions are accepted.</summary>
        private static bool PowerOfTwo(int n) => n >= 64 && n <= 4096 && (n & (n - 1)) == 0;

        /// <summary>Try each known clip at most once per match; invalid, missing or over-budget clips fall back independently.</summary>
        internal Clip Get(int classIndex, int pose)
        {
            if (disposed || classIndex < 0 || classIndex >= Ids.Length || pose < 0 || pose >= Poses.Length ||
                !hasGraphics) return null;
            int slot = classIndex * Poses.Length + pose;
            if (attempted[slot]) return clips[slot];
            attempted[slot] = true;
            Texture2D texture = null;
            Material material = null;
            try
            {
                string folder = Path.Combine(LocalClassicTerrainPack.LocalRoot, "units", Ids[classIndex]);
                string path = Path.Combine(folder, Poses[pose]);
                if (!File.Exists(path + ".json")) return null;
                var d = JsonUtility.FromJson<Descriptor>(System.Text.Encoding.UTF8.GetString(
                    LocalClassicTerrainPack.ReadBounded(path + ".json", 256 * 1024)));
                if (!Valid(d, Poses[pose])) throw new InvalidDataException("Invalid unit descriptor.");
                long size = (long)d.width * d.height * 4;
                if (bytes + size > Budget) throw new InvalidDataException("Unit texture cache budget exceeded.");
                texture = LocalClassicTerrainPack.LoadTexture(path + ".png", d.sha256, d.width, d.height, false, false);
                texture.filterMode = FilterMode.Point; texture.wrapMode = TextureWrapMode.Clamp;
                material = new Material(shader) { name = Ids[classIndex] + " " + Poses[pose],
                    enableInstancing = true, mainTexture = texture };
                // Original team palette remapping is a separate CK-12.8 task.
                material.SetFloat("_TeamRemap", 0);
                var clip = new Clip(d, texture, material);
                clips[slot] = clip; bytes += size;
                return clip;
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException ||
                ex is ArgumentException || ex is InvalidOperationException || ex is UnityException ||
                ex is System.Security.SecurityException)
            {
                if (material != null) UnityEngine.Object.Destroy(material);
                if (texture != null) UnityEngine.Object.Destroy(texture);
                Debug.LogWarning("Local classic unit clip unavailable; using packaged art. " + ex.Message);
                return null;
            }
        }

        /// <summary>Dispose every clip exactly once at match teardown.</summary>
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            foreach (Clip clip in clips) clip?.Dispose();
            Array.Clear(clips, 0, clips.Length);
            bytes = 0;
        }
    }
}
