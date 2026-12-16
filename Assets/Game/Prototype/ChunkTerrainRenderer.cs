using System;
using System.Collections.Generic;
using Aoc.Simulation;
using UnityEngine;
using Unity.Profiling;

using Unity.Scripting.LifecycleManagement;

namespace Aoc.Prototype
{
    /// <summary>Presentation-only chunk visibility and a reusable pool of flat tiles or generated terrain meshes.</summary>
    internal sealed class ChunkTerrainRenderer : IDisposable
    {
        [NoAutoStaticsCleanup] // Process-wide profiler marker; no match state.
        private static readonly ProfilerMarker TerrainMeshMarker = new ProfilerMarker("AOC.World.TerrainMesh");
        [NoAutoStaticsCleanup] // Process-wide profiler marker; no match state.
        private static readonly ProfilerMarker StreamingMarker = new ProfilerMarker("AOC.World.Streaming");
        private readonly WorldLayout world;
        private readonly Transform parent;
        private readonly Material material;
        private readonly ProceduralTerrain terrain;
        private readonly WorldRoads roads;
        private readonly Material[] terrainMaterials;
        private readonly TerrainSurfaceArt surfaceArt;
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<Color32> nativeLight = new List<Color32>();
        private readonly List<Vector2> uv = new List<Vector2>();
        private readonly List<Vector4> tangents = new List<Vector4>();
        private readonly int[] cellMaterials = new int[(WorldLayout.ChunkSize / ProceduralTerrain.Step) * (WorldLayout.ChunkSize / ProceduralTerrain.Step)];
        private readonly bool[] mergedCells = new bool[(WorldLayout.ChunkSize / ProceduralTerrain.Step) * (WorldLayout.ChunkSize / ProceduralTerrain.Step)];
        private readonly int[] waterVertices = new int[(WorldLayout.ChunkSize / ProceduralTerrain.Step + 1) * (WorldLayout.ChunkSize / ProceduralTerrain.Step + 1)];
        private readonly List<int>[] indices = { new List<int>(), new List<int>(), new List<int>(), new List<int>(), new List<int>(), new List<int>(), new List<int>() };
        public const int BuildsPerFrame = 8;
        public const int InactiveCacheLimit = 24;
        public const int EvictionsPerFrame = 16;
        private readonly WorldChunkVisibility visibility;
        private readonly WorldOverlayGeometry overlays;
        private readonly GameObject[] tiles;
        // Mesh lifetime is independent of the scene hierarchy's destruction order.
        private readonly HashSet<Mesh> ownedMeshes = new HashSet<Mesh>();
        private bool disposed;
        private readonly long[] lastUsed;
        private readonly int[] triangleCounts;
        private readonly ChunkBuildBudget budget = new ChunkBuildBudget(BuildsPerFrame);
        private readonly ChunkBuildBudget evictionBudget = new ChunkBuildBudget(EvictionsPerFrame);
        private long stamp;
        private int processedRevision = -1;
        public bool UsesLayeredSurface => surfaceArt != null;
        public bool UsesClassicSurface => surfaceArt?.IsClassic ?? false;
        public bool UsesLocalClassicSurface => surfaceArt?.IsLocalClassic ?? false;
        internal bool UsesAnimatedLocalWater => surfaceArt?.HasAnimatedLocalWater == true;
        internal bool NativeLightPreview => surfaceArt?.NativeLightPreview == true;
        internal bool NativeShorePreview => surfaceArt?.NativeShorePreview == true;
        internal bool NativeLightMap => surfaceArt?.NativeLightMap == true;
        internal bool NativeSeamPreview => surfaceArt?.NativeSeamPreview == true;

        /// <summary>Toggle the experimental continuous edge preview for authored terrain.</summary>
        internal void ToggleNativeSeamPreview() => surfaceArt?.ToggleNativeSeamPreview();

        /// <summary>Toggle the authored light calibration preview without rebuilding chunks.</summary>
        internal void ToggleNativeLightPreview() => surfaceArt?.ToggleNativeLightPreview();

        /// <summary>Toggle the authored shore preview without changing geometry or pathfinding.</summary>
        internal void ToggleNativeShorePreview() => surfaceArt?.ToggleNativeShorePreview();

        /// <summary>Toggle the independent raw authored light diagnostic.</summary>
        internal void ToggleNativeLightMap() => surfaceArt?.ToggleNativeLightMap();
        public int VisibleCount => visibility.Count;
        public int AllocatedTileCount { get; private set; }
        public int ResidentVisibleCount { get; private set; }
        public int VisibleTriangleCount { get; private set; }
        public int PendingCount => VisibleCount - ResidentVisibleCount;
        public int BuildsThisFrame => budget.Used;
        public int PendingEvictions => Math.Max(0, AllocatedTileCount - ResidentVisibleCount - InactiveCacheLimit);
        public int EvictionsThisFrame => evictionBudget.Used;
        public int TotalBuilds { get; private set; }
        public int CacheHits { get; private set; }

        /// <summary>Prepare conservative chunk bounds without creating scene objects.</summary>
        public ChunkTerrainRenderer(WorldLayout world, Transform parent, Material material, ProceduralTerrain terrain = null, WorldRoads roads = null, WorldSeason season = WorldSeason.Summer, WorldChunkVisibility visibility = null, WorldOverlayGeometry overlays = null, bool useDefaultSurfaceArt = true, bool useLocalClassic = false, bool allowAuthoredFallback = false)
        {
            this.world = world; this.parent = parent; this.material = material; this.terrain = terrain; this.roads = roads;
            material.color = EnvironmentPalette.GroundColor(season, 0);
            if (terrain?.NativeAssembly != null)
            {
                surfaceArt=allowAuthoredFallback && !useLocalClassic ? null : TerrainSurfaceArt.TryCreate(terrain,roads,season,true,false);
                if (surfaceArt==null)
                {
                    if (!allowAuthoredFallback) throw new MapGenerationException("Authored preview requires local original terrain art.");
                    terrainMaterials=new[] { material,
                        new Material(material) { color=new Color(.58f,.47f,.31f) },
                        new Material(material) { color=EnvironmentPalette.GroundColor(season,2) },
                        EnvironmentPalette.CreateAnimated(material,new Color(.26f,.52f,.56f),1,false),
                        EnvironmentPalette.CreateAnimated(material,new Color(.13f,.32f,.47f),1,false) };
                }
                else terrainMaterials=new[] { surfaceArt.Material };
            }
            else if (terrain != null)
            {
                if (useDefaultSurfaceArt || useLocalClassic) surfaceArt = TerrainSurfaceArt.TryCreate(terrain, roads, season, useLocalClassic, useDefaultSurfaceArt);
                Material shallow = surfaceArt?.CreateLocalWater(false) ?? EnvironmentPalette.CreateAnimated(material, new Color(.26f, .52f, .56f), 1, false);
                Material deep = surfaceArt?.CreateLocalWater(true) ?? EnvironmentPalette.CreateAnimated(material, new Color(.13f, .32f, .47f), 1, false);
                // Keep seven slots for compatibility; the layered path only populates land slot zero.
                terrainMaterials = surfaceArt != null
                    ? new[] { surfaceArt.Material, surfaceArt.Material, surfaceArt.Material, shallow, deep, surfaceArt.Material, surfaceArt.Material }
                    : new[] { material, new Material(material) { color = EnvironmentPalette.GroundColor(season, 1) },
                        new Material(material) { color = EnvironmentPalette.GroundColor(season, 2) }, shallow, deep,
                        new Material(material) { color = new Color(.52f, .43f, .30f) },
                        new Material(material) { color = new Color(.68f, .57f, .39f) } };
            }
            this.visibility = visibility ?? new WorldChunkVisibility(world);
            this.overlays = overlays;
            tiles = new GameObject[world.ChunkCount];
            lastUsed = new long[tiles.Length]; triangleCounts = new int[tiles.Length];
        }

        /// <summary>Stream nearest missing chunks under a frame budget; retain a bounded inactive LRU cache.</summary>
        public void Refresh(Camera camera)
        {
            using var profile = StreamingMarker.Auto();
            visibility.Refresh(camera);
            budget.Begin(Time.frameCount); evictionBudget.Begin(Time.frameCount);
            if (processedRevision == visibility.Revision &&
                (PendingCount == 0 || budget.Used == budget.Limit) &&
                (PendingEvictions == 0 || evictionBudget.Used == evictionBudget.Limit)) return;
            processedRevision = visibility.Revision;
            int inactive = 0;
            ResidentVisibleCount = VisibleTriangleCount = 0;
            for (int i = 0; i < tiles.Length; i++)
            {
                GameObject tile = tiles[i];
                if (tile == null) continue;
                if (visibility.Contains(i))
                {
                    if (!tile.activeSelf) { CacheHits++; tile.SetActive(true); }
                    lastUsed[i] = ++stamp;
                    ResidentVisibleCount++; VisibleTriangleCount += triangleCounts[i];
                }
                else
                {
                    if (tile.activeSelf) tile.SetActive(false);
                    inactive++;
                }
            }
            for (int j = 0; j < visibility.Count; j++)
            {
                int i = visibility.At(j);
                if (tiles[i] != null) continue;
                if (!budget.TryTake()) break;
                GameObject tile;
                if (inactive > InactiveCacheLimit)
                {
                    tile = TakeOldestInactive();
                    inactive--;
                }
                else tile = CreateTile();
                tiles[i] = tile;
                world.GetChunkBounds(i, out Position minimum, out Position maximum);
                tile.name = "Terrain chunk " + i;
                if (terrain == null)
                {
                    tile.transform.position = new Vector3((minimum.X + maximum.X) / 2000f, -.5f, (minimum.Z + maximum.Z) / 2000f);
                    tile.transform.localScale = new Vector3((maximum.X - minimum.X) / 1000f, 1f, (maximum.Z - minimum.Z) / 1000f);
                    triangleCounts[i] = 12;
                }
                else
                {
                    tile.transform.position = new Vector3(minimum.X / 1000f, 0f, minimum.Z / 1000f);
                    tile.transform.localScale = Vector3.one;
                    triangleCounts[i] = terrain.NativeAssembly != null ? BuildNativeMesh(tile.GetComponent<MeshFilter>().sharedMesh,i,minimum) : BuildMesh(tile.GetComponent<MeshFilter>().sharedMesh, minimum, maximum);
                }
                overlays?.Build(i);
                lastUsed[i] = ++stamp; tile.SetActive(true);
                ResidentVisibleCount++; VisibleTriangleCount += triangleCounts[i]; TotalBuilds++;
            }
            while (inactive > InactiveCacheLimit && evictionBudget.TryTake())
            {
                DestroyTile(TakeOldestInactive());
                AllocatedTileCount--; inactive--;
            }
        }

        /// <summary>Detach the least recently visible cached tile, without destroying its reusable mesh.</summary>
        private GameObject TakeOldestInactive()
        {
            int oldest = -1;
            for (int i = 0; i < tiles.Length; i++)
                if (tiles[i] != null && !visibility.Contains(i) && (oldest < 0 || lastUsed[i] < lastUsed[oldest]))
                    oldest = i;
            if (oldest < 0) throw new InvalidOperationException("Inactive terrain cache is inconsistent.");
            GameObject tile = tiles[oldest]; tiles[oldest] = null;
            overlays?.Release(oldest);
            return tile;
        }

        /// <summary>Only present detailed units on a resident visible tile; simulation remains independent.</summary>
        public bool IsVisible(Position position) => IsResidentVisible(world.ChunkAt(position));

        /// <summary>Check that a visible sector has completed its geometry build.</summary>
        public bool IsResidentVisible(int chunk) => visibility.Contains(chunk) && tiles[chunk] != null;

        /// <summary>Create one pool object when the visible chunk high-water mark increases.</summary>
        private GameObject CreateTile()
        {
            GameObject tile = terrain == null ? GameObject.CreatePrimitive(PrimitiveType.Cube) : new GameObject("Generated terrain chunk");
            tile.SetActive(false);
            tile.transform.SetParent(parent, false);
            Collider collider = tile.GetComponent<Collider>();
            if (collider != null) { collider.enabled = false; UnityEngine.Object.Destroy(collider); }
            if (terrain == null) tile.GetComponent<Renderer>().sharedMaterial = material;
            else
            {
                var mesh = new Mesh { name = "Pooled terrain mesh" };
                ownedMeshes.Add(mesh);
                mesh.MarkDynamic();
                tile.AddComponent<MeshFilter>().sharedMesh = mesh;
                tile.AddComponent<MeshRenderer>().sharedMaterials = terrainMaterials;
            }
            AllocatedTileCount++;
            return tile;
        }

        /// <summary>Sample the shared height field for tactical rendering; flat reference scenes return zero.</summary>
        public float GroundHeight(Position position) => terrain == null ? 0f : terrain.HeightAt(position) / 1000f;

        /// <summary>Return the visible land or water surface used by supplementary sprites.</summary>
        public float SurfaceHeight(Position position) => terrain == null ? 0f : terrain.SurfaceHeightAt(position) / 1000f;

        /// <summary>Fill a pooled chunk mesh using the global lattice, including matching border normals.</summary>
        private int BuildNativeMesh(Mesh mesh,int id,Position minimum)
        {
            var native=terrain.NativeAssembly;
            var chunk=native.BuildTerrainChunk(id,NativeWorldAssembly.PreviewHeightScale,NativeWorldAssembly.PreviewHeightZero);
            vertices.Clear(); normals.Clear(); nativeLight.Clear(); foreach(var list in indices) list.Clear();
            int step=native.HeightStep;
            foreach (var vertex in chunk.Vertices)
            {
                vertices.Add(new Vector3((vertex.Position.X-minimum.X)/1000f,vertex.Height/1000f,(vertex.Position.Z-minimum.Z)/1000f));
                nativeLight.Add(TerrainSurfaceArt.EncodeNativeLight(vertex.Light));
                int x=(vertex.Position.X+world.HalfWidth)/step,z=(vertex.Position.Z+world.HalfDepth)/step;
                int left=Math.Max(0,x-1),right=Math.Min(world.Columns(step),x+1);
                int bottom=Math.Max(0,z-1),top=Math.Min(world.Rows(step),z+1);
                float dx=(native.PreviewVertexHeight(right,z)-native.PreviewVertexHeight(left,z))/(float)((right-left)*step);
                float dz=(native.PreviewVertexHeight(x,top)-native.PreviewVertexHeight(x,bottom))/(float)((top-bottom)*step);
                normals.Add(new Vector3(-dx,1,-dz).normalized);
            }
            if (surfaceArt!=null)
                foreach (int index in chunk.Indices) indices[0].Add(index);
            else
                for(int i=0;i<chunk.Indices.Count;i+=3)
                {
                    int a=chunk.Indices[i],b=chunk.Indices[i+1],c=chunk.Indices[i+2];
                    Position pa=chunk.Vertices[a].Position,pb=chunk.Vertices[b].Position,pc=chunk.Vertices[c].Position;
                    int terrainId=native.Sample(NativeGridLayer.Terrain,new Position((pa.X+pb.X+pc.X)/3,(pa.Z+pb.Z+pc.Z)/3));
                    int materialIndex=terrainId==12?3:terrainId==13?4:terrainId==8||terrainId==11?2:terrainId==2?1:0;
                    indices[materialIndex].Add(a); indices[materialIndex].Add(b); indices[materialIndex].Add(c);
                }
            mesh.Clear(); mesh.SetVertices(vertices); mesh.SetNormals(normals);
            if(surfaceArt!=null) mesh.SetColors(nativeLight);
            mesh.subMeshCount=terrainMaterials.Length;
            for(int i=0;i<terrainMaterials.Length;i++) mesh.SetTriangles(indices[i],i);
            mesh.RecalculateBounds();
            return chunk.Indices.Count/3;
        }

        private int BuildMesh(Mesh mesh, Position minimum, Position maximum)
        {
            using var profile = TerrainMeshMarker.Auto();
            int step = ProceduralTerrain.Step;
            int x0 = (minimum.X + world.HalfWidth) / step, z0 = (minimum.Z + world.HalfDepth) / step;
            int columns = (maximum.X - minimum.X) / step, rows = (maximum.Z - minimum.Z) / step;
            vertices.Clear(); normals.Clear();
            foreach (var list in indices) list.Clear();
            Array.Fill(waterVertices, -1);
            for (int z = 0; z <= rows; z++)
                for (int x = 0; x <= columns; x++)
                {
                    int gx = x0 + x, gz = z0 + z;
                    vertices.Add(new Vector3(x * step / 1000f, terrain.VertexHeight(gx, gz) / 1000f, z * step / 1000f));
                    int left = Math.Max(0, gx - 1), right = Math.Min(terrain.Columns, gx + 1);
                    int bottom = Math.Max(0, gz - 1), top = Math.Min(terrain.Rows, gz + 1);
                    float dx = (terrain.VertexHeight(right, gz) - terrain.VertexHeight(left, gz)) / (float)((right - left) * step);
                    float dz = (terrain.VertexHeight(gx, top) - terrain.VertexHeight(gx, bottom)) / (float)((top - bottom) * step);
                    normals.Add(new Vector3(-dx, 1f, -dz).normalized);
                }
            Array.Clear(mergedCells, 0, mergedCells.Length);
            for (int z = 0; z < rows; z++)
            for (int x = 0; x < columns; x++)
            {
                TerrainSurface surface = terrain.SurfaceAt(x0 + x, z0 + z);
                RoadKind road = roads?.At(x0 + x, z0 + z) ?? RoadKind.None;
                cellMaterials[z * columns + x] = surface == TerrainSurface.Water
                    ? (terrain.Hydrology.DepthAt(x0 + x, z0 + z) >= ClassicTerrainCorners.DeepWaterDepth ? 4 : 3)
                    : road == RoadKind.Main ? 6 : road == RoadKind.Local ? 5 : (int)surface;
            }
            for (int z = 0; z < rows; z++)
            for (int x = 0; x < columns; x++)
            {
                int cell = z * columns + x;
                if (mergedCells[cell]) continue;
                int materialIndex = cellMaterials[cell];
                bool wet = materialIndex == 3 || materialIndex == 4;
                // Coalesce only aligned 2x2 blocks that preserve the exact surface and material.
                // Water is planar; land must have identical heights AND normals at every original vertex.
                int span = 1;
                if ((x & 1) == 0 && (z & 1) == 0 && x + 1 < columns && z + 1 < rows &&
                    cellMaterials[cell + 1] == materialIndex && cellMaterials[cell + columns] == materialIndex &&
                    cellMaterials[cell + columns + 1] == materialIndex && (wet || FlatUniform(x, z, columns)))
                {
                    span = 2;
                    mergedCells[cell + 1] = mergedCells[cell + columns] = mergedCells[cell + columns + 1] = true;
                }
                int a, b, c, d;
                if (wet)
                {
                    a = WaterVertex(x, z, columns, step); b = WaterVertex(x + span, z, columns, step);
                    c = WaterVertex(x, z + span, columns, step); d = WaterVertex(x + span, z + span, columns, step);
                }
                else
                {
                    a = z * (columns + 1) + x; b = a + span;
                    c = a + span * (columns + 1); d = c + span;
                }
                var list = indices[surfaceArt != null && !wet ? 0 : materialIndex];
                list.Add(a); list.Add(c); list.Add(b); list.Add(b); list.Add(c); list.Add(d);
            }
            // Continuous world-space UVs keep textures aligned across pooled chunk boundaries.
            uv.Clear(); tangents.Clear();
            for (int i = 0; i < vertices.Count; i++)
            {
                Vector3 v = vertices[i];
                uv.Add(WorldArtCatalog.TerrainUv(minimum.X / 1000f + v.x, minimum.Z / 1000f + v.z));
                Vector3 tangent = Vector3.ProjectOnPlane(Vector3.right, normals[i]).normalized;
                tangents.Add(new Vector4(tangent.x, tangent.y, tangent.z, -1f));
            }
            mesh.Clear(); mesh.SetVertices(vertices); mesh.SetNormals(normals);
            mesh.SetUVs(0, uv); mesh.SetTangents(tangents); mesh.subMeshCount = indices.Length;
            int triangles = 0;
            for (int i = 0; i < indices.Length; i++)
            {
                mesh.SetTriangles(indices[i], i, false); triangles += indices[i].Count / 3;
            }
            mesh.RecalculateBounds();
            return triangles;
        }

        /// <summary>Prove a land block is exactly flat with constant lighting normals before simplifying it.</summary>
        private bool FlatUniform(int x, int z, int columns)
        {
            int first = z * (columns + 1) + x;
            float height = vertices[first].y;
            Vector3 normal = normals[first];
            for (int dz = 0; dz < 3; dz++) for (int dx = 0; dx < 3; dx++)
            {
                int index = first + dz * (columns + 1) + dx;
                if (vertices[index].y != height || !normals[index].Equals(normal)) return false;
            }
            return true;
        }

        /// <summary>Reuse water surface vertices inside a chunk, independent of the submerged lattice.</summary>
        private int WaterVertex(int x, int z, int columns, int step)
        {
            int slot = z * (columns + 1) + x;
            if (waterVertices[slot] >= 0) return waterVertices[slot];
            int index = vertices.Count;
            vertices.Add(new Vector3(x * step / 1000f, WorldHydrology.SurfaceLevel / 1000f, z * step / 1000f));
            normals.Add(Vector3.up);
            waterVertices[slot] = index;
            return index;
        }

        /// <summary>Release a tile and its owned mesh, never the shared primitive mesh.</summary>
        private void DestroyTile(GameObject tile)
        {
            if (tile == null) return;
            tile.SetActive(false);
            if (terrain != null)
            {
                var filter = tile.GetComponent<MeshFilter>();
                if (filter != null && ownedMeshes.Remove(filter.sharedMesh))
                    UnityEngine.Object.Destroy(filter.sharedMesh);
            }
            UnityEngine.Object.Destroy(tile);
        }

        /// <summary>Animate two shared water materials; their geometry and logical depth never change.</summary>
        public void ApplyEnvironment(float phase, float strength, float light)
        {
            if (terrainMaterials == null) return;
            surfaceArt?.SetLight(light);
            if (terrain?.NativeAssembly != null)
            {
                if(surfaceArt!=null) surfaceArt.AnimateLocalWater(terrainMaterials[0],phase);
                else
                {
                    EnvironmentPalette.Animate(terrainMaterials[3],phase,strength,light);
                    EnvironmentPalette.Animate(terrainMaterials[4],phase,strength,light);
                }
                return;
            }
            if (UsesLocalClassicSurface)
            {
                terrainMaterials[3].SetFloat("_EnvironmentLight", light);
                terrainMaterials[4].SetFloat("_EnvironmentLight", light);
                surfaceArt.AnimateLocalWater(terrainMaterials[3], phase);
                surfaceArt.AnimateLocalWater(terrainMaterials[4], phase);
            }
            else
            {
                EnvironmentPalette.Animate(terrainMaterials[3], phase, strength, light);
                EnvironmentPalette.Animate(terrainMaterials[4], phase, strength, light);
            }
        }

        /// <summary>Release all owned presentation tiles, both visible and pooled.</summary>
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            foreach (GameObject tile in tiles) DestroyTile(tile);
            // Children may already have been destroyed by Unity during scene unload.
            foreach (Mesh mesh in ownedMeshes)
                if (mesh != null) UnityEngine.Object.Destroy(mesh);
            ownedMeshes.Clear();
            if (terrainMaterials != null)
                for (int i = 1; i < terrainMaterials.Length; i++)
                    if (surfaceArt == null || i == 3 || i == 4) UnityEngine.Object.Destroy(terrainMaterials[i]);
            surfaceArt?.Dispose();
            Array.Clear(tiles, 0, tiles.Length);
            AllocatedTileCount = ResidentVisibleCount = VisibleTriangleCount = 0;
        }
    }
}
