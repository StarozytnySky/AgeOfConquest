using System;
using Aoc.Simulation;
using UnityEngine;
using Unity.Profiling;
using UnityEngine.Rendering;

using Unity.Scripting.LifecycleManagement;

namespace Aoc.Prototype
{
    /// <summary>One immutable region texture and a small dynamic palette; no per-region geometry or material instances.</summary>
    internal sealed class TerritoryOverlayRenderer : IDisposable
    {
        [NoAutoStaticsCleanup] // Process-wide profiler marker; no match state.
        private static readonly ProfilerMarker PaletteMarker = new ProfilerMarker("AOC.World.TerritoryPalette");
        private readonly WorldTerritories territories;
        private readonly WorldOverlayGeometry geometry;
        private readonly WorldChunkVisibility visibility;
        private readonly Color[] colors;
        private readonly FogOverlayRenderer fog;
        private readonly Match match;
        private Texture2D regions, palette;
        private Color32[] palettePixels;
        private bool[] coverage;
        private Material material;
        private int revision = -1, fogRevision = -1;
        private bool unavailable;
        public bool Visible { get; private set; }
        public int SubmittedChunks { get; private set; }
        public int PaletteUploads { get; private set; }

        /// <summary>Keep immutable geography and shared geometry; allocate the lookup textures only when enabled.</summary>
        public TerritoryOverlayRenderer(WorldTerritories territories, WorldOverlayGeometry geometry,
            WorldChunkVisibility visibility, Color player, Color opponent, FogOverlayRenderer fog = null, Match match = null)
        {
            this.territories = territories; this.geometry = geometry; this.visibility = visibility; this.fog = fog; this.match = match;
            colors = new Color[(match?.PlayerCount ?? 2) + 1]; colors[0] = new Color(.78f, .68f, .44f); colors[1] = match?.NativePlan == null && match?.ClassicRules != true ? player : ClassicPlayerColors.At(match,0); colors[2] = match?.NativePlan == null && match?.ClassicRules != true ? opponent : ClassicPlayerColors.At(match,1);
            for (int i = 3; i < colors.Length; i++) colors[i] = ClassicPlayerColors.At(match,i - 1);
        }

        /// <summary>Enable the presentation without affecting the simulation; a failed setup does not reveal ownership.</summary>
        public void SetVisible(bool visible)
        {
            if (visible && material == null && !unavailable && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                try { Build(); }
                catch (Exception ex)
                {
                    Dispose(); unavailable = true;
                    Debug.LogWarning("Territory overlay unavailable: " + ex.Message);
                }
            }
            Visible = visible && !unavailable;
            if (Visible) Refresh();
            else SubmittedChunks = 0;
        }

        /// <summary>Upload static region and border indices once; only the small palette changes on captures.</summary>
        private void Build()
        {
            Shader shader = Resources.Load<Shader>("AocTerritoryOverlay");
            if (shader == null || !shader.isSupported) throw new InvalidOperationException("Territory shader is missing or unsupported.");
            int width = territories.Columns, height = territories.Rows, entries = territories.RegionCount + 1;
            regions = new Texture2D(width, height, TextureFormat.RGBA32, false, true)
                { name = "Territory region IDs", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[width * height];
            coverage = new bool[territories.World.ChunkCount];
            int cellsPerChunk = WorldLayout.ChunkSize / WorldTerritories.Step;
            for (int z = 0; z < height; z++) for (int x = 0; x < width; x++)
            {
                Color32 encoded = TerritoryTextureLayout.Encode(territories, x, z);
                pixels[z * width + x] = encoded;
                if (encoded.r != 0) coverage[z / cellsPerChunk * territories.World.ChunkColumns + x / cellsPerChunk] = true;
            }
            regions.SetPixels32(pixels); regions.Apply(false, true);
            // Row zero is fill; row one is outline. Alpha zero means unknown or hidden.
            palette = new Texture2D(entries, 2, TextureFormat.RGBA32, false, true)
                { name = "Territory control palette", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            palettePixels = new Color32[entries * 2];
            material = new Material(shader);
            var world = territories.World;
            material.SetVector("_FogBounds", new Vector4(-world.HalfWidth / 1000f, -world.HalfDepth / 1000f,
                1000f / (2 * world.HalfWidth), 1000f / (2 * world.HalfDepth)));
            material.SetVector("_RegionGrid", new Vector4(width, height, 1f / entries, 0));
            material.SetTexture("_RegionMask", regions); material.SetTexture("_RegionPalette", palette);
            if (match?.Fog != null)
            {
                if (fog?.Mask == null) throw new InvalidOperationException("Territory visibility requires a valid fog mask.");
                material.SetFloat("_FogEnabled", 1); material.SetTexture("_FogMask", fog.Mask);
            }
            revision = -1; fogRevision = -1;
        }

        /// <summary>Update only the palette when displayed region ownership or sight changes.</summary>
        public void Refresh()
        {
            using var profile = PaletteMarker.Auto();
            int nextFogRevision = match?.Fog?.Revision(0) ?? -1;
            if (material == null || (revision == territories.Revision && fogRevision == nextFogRevision)) return;
            bool changed = revision < 0;
            int entries = territories.RegionCount + 1;
            for (int i = 0; i < territories.RegionCount; i++)
            {
                TerritoryState state = territories.At(i);
                int owner = state.Owner;
                bool known = true;
                if (match?.Fog != null)
                {
                    known = match.TryGetKnownSettlement(0, i, out SettlementState site, out bool current) && current;
                    if (known) owner = site.Owner;
                }
                Color fill = Color.clear, edge = Color.clear;
                if (known)
                {
                    fill = colors[owner + 1]; fill.a = owner < 0 ? .13f : .23f;
                    edge = state.Contested ? new Color(1f, .64f, .13f, .95f) : colors[owner + 1];
                    if (!state.Contested) edge.a = .78f;
                }
                Color32 f = fill, e = edge;
                int index = i + 1;
                if (!palettePixels[index].Equals(f) || !palettePixels[entries + index].Equals(e)) changed = true;
                palettePixels[index] = f; palettePixels[entries + index] = e;
            }
            if (changed) { palette.SetPixels32(palettePixels); palette.Apply(false, false); PaletteUploads++; }
            revision = territories.Revision; fogRevision = nextFogRevision;
        }

        /// <summary>Submit one shared terrain-aligned pass per visible resident chunk.</summary>
        public void Render(Camera camera)
        {
            SubmittedChunks = 0;
            if (!Visible) return;
            Refresh(); SubmittedChunks = geometry.Render(camera, material, visibility, coverage);
        }

        /// <summary>Release lookup textures and the material; the world view owns all overlay meshes.</summary>
        public void Dispose()
        {
            Visible = false; SubmittedChunks = 0;
            if (regions != null) UnityEngine.Object.Destroy(regions);
            if (palette != null) UnityEngine.Object.Destroy(palette);
            if (material != null) UnityEngine.Object.Destroy(material);
            regions = palette = null; material = null; palettePixels = null; coverage = null;
        }
    }
}
