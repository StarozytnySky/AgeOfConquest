using System;
using Aoc.Simulation;
using UnityEngine;
using Unity.Profiling;
using UnityEngine.Rendering;

using Unity.Scripting.LifecycleManagement;

namespace Aoc.Prototype
{
    /// <summary>Faction-private texture; geometry is streamed and shared with the territory overlay.</summary>
    internal sealed class FogOverlayRenderer : IDisposable
    {
        [NoAutoStaticsCleanup] // Process-wide profiler marker; no match state.
        private static readonly ProfilerMarker FogMarker = new ProfilerMarker("AOC.World.FogRefresh");
        private readonly WorldFog fog;
        private readonly WorldOverlayGeometry geometry;
        private readonly WorldChunkVisibility visibility;
        private readonly Material material;
        private readonly Color32[] pixels;
        private readonly bool[] coverage;
        private int revision = -1;
        public Texture2D Mask { get; }
        public Vector4 Bounds { get; }
        public int SubmittedChunks { get; private set; }
        public int TextureUploads { get; private set; }

        /// <summary>Create the player mask without generating a second set of terrain meshes.</summary>
        public FogOverlayRenderer(WorldFog fog, WorldOverlayGeometry geometry, WorldChunkVisibility visibility)
        {
            this.fog = fog; this.geometry = geometry; this.visibility = visibility;
            var world = fog.World;
            Bounds = new Vector4(-world.HalfWidth / 1000f, -world.HalfDepth / 1000f,
                1000f / (2 * world.HalfWidth), 1000f / (2 * world.HalfDepth));
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            Shader shader = Resources.Load<Shader>("AocFogOverlay");
            if (shader == null || !shader.isSupported) throw new InvalidOperationException("Fog overlay shader is missing or unsupported.");
            Mask = new Texture2D(fog.Columns, fog.Rows, TextureFormat.RGBA32, false, true)
                { name = "Player fog", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            pixels = new Color32[fog.CellCount]; coverage = new bool[world.ChunkCount];
            material = new Material(shader);
            material.SetTexture("_FogMask", Mask); material.SetVector("_FogBounds", Bounds);
            Refresh();
        }

        /// <summary>Upload only changed visibility; skip fully visible chunks in subsequent submissions.</summary>
        public void Refresh()
        {
            using var profile = FogMarker.Auto();
            if (Mask == null || revision == fog.Revision(0)) return;
            Array.Clear(coverage, 0, coverage.Length);
            int cellsPerChunk = WorldLayout.ChunkSize / WorldFog.CellSize;
            for (int z = 0; z < fog.Rows; z++) for (int x = 0; x < fog.Columns; x++)
            {
                FogState state = fog.At(0, x, z);
                byte alpha = state == FogState.Visible ? (byte)0 : state == FogState.Remembered ? (byte)145 : (byte)255;
                pixels[z * fog.Columns + x] = new Color32(0, 0, 0, alpha);
                if (alpha != 0) coverage[z / cellsPerChunk * fog.World.ChunkColumns + x / cellsPerChunk] = true;
            }
            Mask.SetPixels32(pixels); Mask.Apply(false, false); revision = fog.Revision(0); TextureUploads++;
        }

        /// <summary>Submit the mask each frame, including while paused.</summary>
        public void Render(Camera camera)
        {
            Refresh();
            SubmittedChunks = geometry.Render(camera, material, visibility, coverage);
        }

        /// <summary>Release only the mask and material; the shared geometry belongs to the world view.</summary>
        public void Dispose()
        {
            if (material != null) UnityEngine.Object.Destroy(material);
            if (Mask != null) UnityEngine.Object.Destroy(Mask);
        }
    }
}
