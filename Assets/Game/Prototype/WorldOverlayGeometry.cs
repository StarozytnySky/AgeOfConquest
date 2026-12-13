using System;
using System.Collections.Generic;
using Aoc.Simulation;
using UnityEngine;
using Unity.Profiling;
using UnityEngine.Rendering;

using Unity.Scripting.LifecycleManagement;

namespace Aoc.Prototype
{
    /// <summary>One resident terrain-aligned mesh per chunk, shared by fog and territory passes.</summary>
    internal sealed class WorldOverlayGeometry : IDisposable
    {
        [NoAutoStaticsCleanup] // Process-wide profiler marker; no match state.
        private static readonly ProfilerMarker OverlayDrawMarker = new ProfilerMarker("AOC.World.OverlayDraw");
        [NoAutoStaticsCleanup] // Process-wide profiler marker; no match state.
        private static readonly ProfilerMarker OverlayMeshMarker = new ProfilerMarker("AOC.World.OverlayMesh");
        private readonly WorldLayout world;
        private readonly ProceduralTerrain terrain;
        private readonly Mesh[] meshes;
        private readonly List<Vector3> vertices = new List<Vector3>(578);
        private readonly List<int> indices = new List<int>(1536);
        private readonly int[] land = new int[289], water = new int[289];
        public int ResidentCount { get; private set; }

        /// <summary>Allocate only the chunk index; actual geometry follows the terrain build budget.</summary>
        public WorldOverlayGeometry(WorldLayout world, ProceduralTerrain terrain)
        {
            this.world = world; this.terrain = terrain;
            meshes = new Mesh[world.ChunkCount];
        }

        /// <summary>Generate a matching triangle lattice, sharing vertices within each surface plane.</summary>
        public void Build(int chunk)
        {
            using var profile = OverlayMeshMarker.Auto();
            if (meshes[chunk] != null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            if (terrain?.NativeAssembly != null)
            {
                var native=terrain.NativeAssembly.BuildTerrainChunk(chunk,NativeWorldAssembly.PreviewHeightScale,NativeWorldAssembly.PreviewHeightZero);
                vertices.Clear(); indices.Clear();
                foreach (var vertex in native.Vertices) vertices.Add(new Vector3(vertex.Position.X/1000f,vertex.Height/1000f+.18f,vertex.Position.Z/1000f));
                foreach (int index in native.Indices) indices.Add(index);
                var authored=new Mesh { name="Authored world overlay "+chunk };
                authored.SetVertices(vertices); authored.SetTriangles(indices,0); authored.RecalculateBounds();
                authored.UploadMeshData(true); meshes[chunk]=authored; ResidentCount++; return;
            }
            world.GetChunkBounds(chunk, out Position min, out Position max);
            int step = ProceduralTerrain.Step;
            int columns = (max.X - min.X) / step, rows = (max.Z - min.Z) / step;
            vertices.Clear(); indices.Clear(); Array.Fill(land, -1); Array.Fill(water, -1);
            for (int z = 0; z < rows; z++) for (int x = 0; x < columns; x++)
            {
                bool wet = terrain != null && terrain.SurfaceAt(world.XCell(min.X + x * step, step),
                    world.ZCell(min.Z + z * step, step)) == TerrainSurface.Water;
                int a = Vertex(min, x, z, columns, wet), b = Vertex(min, x + 1, z, columns, wet);
                int c = Vertex(min, x, z + 1, columns, wet), d = Vertex(min, x + 1, z + 1, columns, wet);
                indices.Add(a); indices.Add(c); indices.Add(b);
                indices.Add(b); indices.Add(c); indices.Add(d);
            }
            var mesh = new Mesh { name = "Shared world overlay " + chunk };
            mesh.SetVertices(vertices); mesh.SetTriangles(indices, 0); mesh.RecalculateBounds();
            mesh.UploadMeshData(true); meshes[chunk] = mesh; ResidentCount++;
        }

        /// <summary>Share a vertex only within the same surface, preserving shoreline height discontinuities.</summary>
        private int Vertex(Position min, int x, int z, int columns, bool wet)
        {
            int[] map = wet ? water : land;
            int key = z * (columns + 1) + x;
            if (map[key] >= 0) return map[key];
            int wx = min.X + x * ProceduralTerrain.Step, wz = min.Z + z * ProceduralTerrain.Step;
            int height = wet ? WorldHydrology.SurfaceLevel : terrain?.HeightAt(new Position(wx, wz)) ?? 0;
            int index = vertices.Count;
            vertices.Add(new Vector3(wx / 1000f, height / 1000f + .18f, wz / 1000f));
            map[key] = index; return index;
        }

        /// <summary>Submit only resident visible meshes, optionally skipping chunks with no overlay coverage.</summary>
        public int Render(Camera camera, Material material, WorldChunkVisibility visibility, bool[] coverage = null)
        {
            using var profile = OverlayDrawMarker.Auto();
            if (material == null || camera == null) return 0;
            int draws = 0;
            for (int i = 0; i < visibility.Count; i++)
            {
                int chunk = visibility.At(i);
                Mesh mesh = meshes[chunk];
                if (mesh == null || (coverage != null && !coverage[chunk])) continue;
                var parameters = new RenderParams(material) { camera = camera, worldBounds = visibility.BoundsAt(chunk),
                    shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false,
                    lightProbeUsage = LightProbeUsage.Off };
                Graphics.RenderMesh(parameters, mesh, 0, Matrix4x4.identity);
                draws++;
            }
            return draws;
        }

        /// <summary>Release geometry in lockstep with terrain cache eviction.</summary>
        public void Release(int chunk)
        {
            if (meshes[chunk] == null) return;
            UnityEngine.Object.Destroy(meshes[chunk]); meshes[chunk] = null; ResidentCount--;
        }

        /// <summary>Release all retained mesh resources.</summary>
        public void Dispose()
        {
            for (int i = 0; i < meshes.Length; i++) Release(i);
        }
    }
}
