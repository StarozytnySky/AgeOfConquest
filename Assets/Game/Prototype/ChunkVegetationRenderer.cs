using System;
using System.Collections.Generic;
using Aoc.Simulation;
using UnityEngine;
using Unity.Profiling;
using UnityEngine.Rendering;

using Unity.Scripting.LifecycleManagement;

namespace Aoc.Prototype
{
    /// <summary>Static chunk batches with shared meshes, tactical detail and aggregated strategic canopy patches.</summary>
    public sealed class ChunkVegetationRenderer : IDisposable
    {
        [NoAutoStaticsCleanup] // Process-wide profiler marker; no match state.
        private static readonly ProfilerMarker VegetationMarker = new ProfilerMarker("AOC.World.Vegetation");
        private const int Trunk = 5, Patch = 6, BatchKinds = 7;
        private readonly Mesh[] meshes = new Mesh[BatchKinds];
        private readonly Material[] materials = new Material[BatchKinds];
        private readonly Matrix4x4[][][] batches;
        private readonly Matrix4x4[][][] exploredBatches;
        private readonly int[] exploredCounts, exploredRevisions;
        private WorldFog previousFog;
        private readonly WorldChunkVisibility visibility;
        private const int StrategicBatchSize = 256;
        private readonly Matrix4x4[][] strategicBatches;
        private readonly Bounds[] strategicBounds;
        private readonly int[] strategicSizes;
        private int strategicCount, strategicVisibility = -1, strategicExploration = -1, strategicTerrainBuilds = -1;
        private bool near = true;
        private readonly bool supported;
        private readonly bool hasGraphics;
        private readonly Mesh classicCard;
        private readonly Material[] classicMaterials;
        private readonly Material classicShadow;
        private readonly Texture2D localFoliage;
        public bool UsesLocalFoliage => localFoliage != null;
        public bool UsesClassicSprites => classicCard != null;
        private readonly Material[] distantMaterials = new Material[3];
        private readonly Mesh[] distantCrowns = new Mesh[3];
        private readonly bool[] borrowedMeshes = new bool[BatchKinds];
        private readonly bool[] borrowedCrowns = new bool[3];
        public int SubmittedInstances { get; private set; }
        public int SubmittedBatches { get; private set; }
        public long SubmittedTriangles { get; private set; }
        public int StrategicPatchCount { get; }

        /// <summary>Build immutable instance arrays once; no scene object or collider per plant.</summary>
        public ChunkVegetationRenderer(WorldVegetation vegetation, Material template, WorldRoads roads = null, WorldSeason season = WorldSeason.Summer, WorldChunkVisibility visibility = null, WorldArtCatalog art = null, bool useClassicSprites = true, bool useLocalArt = false)
        {
            var terrain = vegetation.Terrain;
            var world = terrain.World;
            supported = SystemInfo.supportsInstancing;
            hasGraphics = SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;
            batches = new Matrix4x4[world.ChunkCount][][];
            exploredBatches = new Matrix4x4[world.ChunkCount][][];
            exploredCounts = new int[world.ChunkCount * BatchKinds];
            exploredRevisions = new int[exploredCounts.Length]; Array.Fill(exploredRevisions, -1);
            this.visibility = visibility ?? new WorldChunkVisibility(world);
            int maximumBatches = (world.ChunkCount * 16 + StrategicBatchSize - 1) / StrategicBatchSize;
            strategicBatches = new Matrix4x4[maximumBatches][];
            strategicBounds = new Bounds[maximumBatches]; strategicSizes = new int[maximumBatches];
            if (!hasGraphics) return;
            try
            {
                if (useClassicSprites && ClassicFoliageArt.TryLoad(art, out Shader classicShader, out Texture2D atlas))
                {
                    classicCard = ClassicFoliageArt.CreateCard();
                    classicMaterials = new Material[5];
                    localFoliage = useLocalArt ? LocalClassicFoliagePack.TryLoad(season) : null;
                    for (int i = 0; i < classicMaterials.Length; i++)
                    {
                        bool original = localFoliage != null && i < 4;
                        classicMaterials[i] = ClassicFoliageArt.CreateMaterial(classicShader,original ? localFoliage : atlas,season,i,supported);
                        if (original)
                        {
                            classicMaterials[i].SetFloat("_LocalFoliage",1);
                            classicMaterials[i].color = Color.white;
                        }
                    }
                    classicShadow = ClassicFoliageArt.CreateMaterial(classicShader,atlas,season,0,supported,true);
                    if (UsesLocalFoliage) classicShadow.SetFloat("_LocalFoliage",1);
                }
                for (int i = 0; i < BatchKinds; i++)
                    materials[i] = EnvironmentPalette.CreateAnimated(template, EnvironmentPalette.PlantColor(season, i), i == Trunk || i == Patch ? 2 : 0, supported);
                for (int i = 0; i < BatchKinds; i++) meshes[i] = VegetationArt.Create(i);
                for (int i = 0; i < distantCrowns.Length; i++) distantCrowns[i] = VegetationArt.Create(i, true);
                if (art != null)
                {
                    for (int i = 0; i < BatchKinds; i++)
                    {
                        Mesh replacement = WorldArtCatalog.At(art.plants, i, WorldArtCatalog.PlantEnvelope);
                        if (replacement == null) continue;
                        UnityEngine.Object.Destroy(meshes[i]);
                        meshes[i] = replacement; borrowedMeshes[i] = true;
                    }
                    for (int i = 0; i < distantCrowns.Length; i++)
                    {
                        Mesh replacement = WorldArtCatalog.At(art.distantCrowns, i, WorldArtCatalog.PlantEnvelope);
                        if (replacement == null) continue;
                        UnityEngine.Object.Destroy(distantCrowns[i]);
                        distantCrowns[i] = replacement; borrowedCrowns[i] = true;
                    }
                }
                for (int i = 0; i < BatchKinds; i++)
                    VegetationArt.Configure(materials[i], !borrowedMeshes[i], i == Trunk);
                for (int i = 0; i < distantMaterials.Length; i++)
                {
                    if (borrowedMeshes[i] == borrowedCrowns[i]) distantMaterials[i] = materials[i];
                    else
                    {
                        distantMaterials[i] = new Material(materials[i]) { enableInstancing = supported };
                        VegetationArt.Configure(distantMaterials[i], !borrowedCrowns[i], false);
                    }
                }
                int patches = 0;
                for (int i = 0; i < batches.Length; i++)
                {
                    world.GetChunkBounds(i, out Position min, out Position max);
                    var lists = new List<Matrix4x4>[BatchKinds];
                    for (int k = 0; k < BatchKinds; k++) lists[k] = new List<Matrix4x4>();
                    var patchCounts = new int[16]; var patchPositions = new Position[16];
                    foreach (Plant plant in vegetation.PlantsInChunk(i))
                    {
                        var p = plant.Position;
                        if (!plant.IsTree && roads != null && roads.At(p) != RoadKind.None) continue;
                        Vector3 origin = new Vector3(p.X/1000f, terrain.HeightAt(p)/1000f, p.Z/1000f);
                        float h = plant.Height/1000f;
                        Quaternion rotation = Quaternion.Euler(0, plant.Rotation, 0);
                        if (plant.IsTree)
                        {
                            if (UsesClassicSprites)
                                lists[(int)plant.Kind].Add(Matrix4x4.TRS(origin, Quaternion.identity, FoliageScale(plant.Kind,h)));
                            else
                            {
                                lists[Trunk].Add(Matrix4x4.TRS(origin, rotation, new Vector3(h*.15f,h*.58f,h*.15f)));
                                lists[(int)plant.Kind].Add(Matrix4x4.TRS(origin+Vector3.up*h*.36f, rotation, new Vector3(h*.62f,h*.64f,h*.62f)));
                            }
                            int bucket = Math.Min(3,(p.Z-min.Z)/8000)*4 + Math.Min(3,(p.X-min.X)/8000);
                            if (patchCounts[bucket]++ == 0) patchPositions[bucket] = p;
                        }
                        else lists[(int)plant.Kind].Add(Matrix4x4.TRS(origin, rotation, UsesClassicSprites ? FoliageScale(plant.Kind,h) : new Vector3(h*1.1f,h,h*1.1f)));
                    }
                    for (int k = 0; k < patchCounts.Length; k++)
                    {
                        int count = patchCounts[k]; if (count == 0) continue;
                        // Anchor the aggregated canopy at a real tree, never at an averaged water position.
                        var p = patchPositions[k];
                        float width = Mathf.Min(5f, 1.8f+count*.65f);
                        lists[Patch].Add(Matrix4x4.TRS(new Vector3(p.X/1000f,terrain.HeightAt(p)/1000f,p.Z/1000f),Quaternion.identity,new Vector3(width,2.4f,width)));
                        patches++;
                    }
                    batches[i] = new Matrix4x4[BatchKinds][];
                    for (int k = 0; k < BatchKinds; k++) batches[i][k] = lists[k].ToArray();
                }
                StrategicPatchCount = patches;
            }
            catch
            {
                try { Dispose(); }
                catch (Exception cleanupError) { Debug.LogWarning("Renderer initialization cleanup failed: " + cleanupError.Message); }
                throw;
            }
        }

        /// <summary>Keep original cards square in source pixels; leave unsupported grass on the existing path.</summary>
        private Vector3 FoliageScale(PlantKind kind,float height) => UsesLocalFoliage && (int)kind < 4 ?
            LocalClassicFoliagePack.CardScale(kind,height) : ClassicFoliageArt.CardScale(kind,height);

        /// <summary>Submit visible chunk batches each frame, including while the simulation is paused.</summary>
        public void Render(Camera camera, bool strategic, WorldFog fog = null) => Render(camera, strategic, fog, null);

        /// <summary>Keep vegetation on resident terrain while geometry streams in.</summary>
        internal void Render(Camera camera, bool strategic, WorldFog fog, ChunkTerrainRenderer terrain,
            float spriteDepthScale = 1f, Texture2D fogMask = null, Vector4 fogBounds = default)
        {
            using var profile = VegetationMarker.Auto();
            SubmittedInstances = SubmittedBatches = 0;
            SubmittedTriangles = 0;
            if (!hasGraphics || camera == null) return;
            if (!ReferenceEquals(fog, previousFog))
            {
                previousFog = fog; Array.Fill(exploredRevisions, -1); strategicVisibility = -1;
            }
            visibility.Refresh(camera);
            if (strategic)
            {
                RenderStrategic(camera, fog, terrain);
                return;
            }
            // The same band as the other tactical cards preserves origin ordering across materials.
            // Remembered trees use anchor-based fog instead of intersecting a ground fog mesh.
            if (classicMaterials != null)
                foreach (Material body in classicMaterials)
                {
                    body.SetFloat("_SpriteDepthScale", spriteDepthScale);
                    bool shade = fogMask != null && spriteDepthScale < 1f;
                    body.SetFloat("_FogEnabled", shade ? 1f : 0f);
                    if (shade)
                    {
                        body.SetTexture("_FogMask", fogMask);
                        body.SetVector("_FogBounds", fogBounds);
                    }
                }
            // Avoid thrashing between LODs around the threshold during smooth camera motion.
            near = near ? camera.orthographicSize <= 32f : camera.orthographicSize < 28f;
            for (int j = 0; j < visibility.Count; j++)
            {
                int i = visibility.At(j);
                if (terrain != null && !terrain.IsResidentVisible(i)) continue;
                for (int k = 0; k < Patch; k++)
                    if (near || k < 3 || k == Trunk) Submit(camera,i,k,!near,fog);
            }
        }

        /// <summary>Combine visible strategic patches into bounded instanced batches, rebuilding only on changed view or exploration.</summary>
        private void RenderStrategic(Camera camera, WorldFog fog, ChunkTerrainRenderer terrain)
        {
            int exploration = fog?.ExplorationRevision(0) ?? -1;
            int builds = terrain?.TotalBuilds ?? -1;
            if (strategicVisibility != visibility.Revision || strategicExploration != exploration || strategicTerrainBuilds != builds)
            {
                strategicVisibility = visibility.Revision; strategicExploration = exploration; strategicTerrainBuilds = builds;
                strategicCount = 0; Array.Clear(strategicSizes, 0, strategicSizes.Length);
                for (int j = 0; j < visibility.Count; j++)
                {
                    int chunk = visibility.At(j);
                    if (terrain != null && !terrain.IsResidentVisible(chunk)) continue;
                    Matrix4x4[] data = Filtered(chunk, Patch, fog, out int count);
                    for (int i = 0; i < count; i++)
                    {
                        int batch = strategicCount / StrategicBatchSize, slot = strategicCount % StrategicBatchSize;
                        if (strategicBatches[batch] == null) strategicBatches[batch] = new Matrix4x4[StrategicBatchSize];
                        strategicBatches[batch][slot] = data[i];
                        if (slot == 0) strategicBounds[batch] = visibility.BoundsAt(chunk);
                        else strategicBounds[batch].Encapsulate(visibility.BoundsAt(chunk));
                        strategicSizes[batch]++; strategicCount++;
                    }
                }
            }
            int batchCount = (strategicCount + StrategicBatchSize - 1) / StrategicBatchSize;
            for (int i = 0; i < batchCount; i++)
                Draw(camera, Patch, meshes[Patch], strategicBatches[i], strategicSizes[i], strategicBounds[i]);
        }

        /// <summary>Return the original immutable matrices or a cached explored subset for one chunk.</summary>
        private Matrix4x4[] Filtered(int chunk, int kind, WorldFog fog, out int count)
        {
            var data = batches[chunk][kind]; count = data.Length;
            if (count == 0 || fog == null) return data;
            int key = chunk * BatchKinds + kind;
            if (exploredBatches[chunk] == null) exploredBatches[chunk] = new Matrix4x4[BatchKinds][];
            if (exploredBatches[chunk][kind] == null) exploredBatches[chunk][kind] = new Matrix4x4[count];
            var filtered = exploredBatches[chunk][kind];
            int revision = fog.ExplorationRevision(0);
            if (exploredRevisions[key] != revision)
            {
                int n = 0;
                for (int i = 0; i < count; i++)
                {
                    Matrix4x4 m = data[i];
                    var position = new Position(Mathf.RoundToInt(m.m03 * 1000), Mathf.RoundToInt(m.m23 * 1000));
                    if (fog.At(0, position) != FogState.Unexplored) filtered[n++] = m;
                }
                exploredCounts[key] = n; exploredRevisions[key] = revision;
            }
            count = exploredCounts[key]; return filtered;
        }

        /// <summary>Submit one tactical chunk without allocating a fresh instance array.</summary>
        private void Submit(Camera camera, int chunk, int kind, bool distant, WorldFog fog)
        {
            Matrix4x4[] data = Filtered(chunk, kind, fog, out int count);
            if (count == 0) return;
            if (UsesClassicSprites && kind < 5)
            {
                // Both cards and ground shadows share the original fog-filtered feet anchors.
                Draw(camera,kind,classicCard,data,count,visibility.BoundsAt(chunk),classicMaterials[kind]);
                if (!distant && kind < 3)
                    Draw(camera,kind,classicCard,data,count,visibility.BoundsAt(chunk),classicShadow);
                return;
            }
            Mesh mesh = distant && kind < 3 ? distantCrowns[kind] : meshes[kind];
            Draw(camera, kind, mesh, data, count, visibility.BoundsAt(chunk), distant && kind < 3 ? distantMaterials[kind] : null);
        }

        /// <summary>Submit at most 256 instances per draw; retain the non-instanced correctness fallback.</summary>
        private void Draw(Camera camera, int kind, Mesh mesh, Matrix4x4[] data, int count, Bounds bounds, Material material = null)
        {
            var parameters = new RenderParams(material != null ? material : materials[kind]) { camera = camera, worldBounds = bounds,
                shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, lightProbeUsage = LightProbeUsage.Off };
            if (supported)
            {
                Graphics.RenderMeshInstanced(parameters, mesh, 0, data, count);
                SubmittedBatches++;
            }
            else
            {
                // Correctness fallback on devices without instancing: obstacles must remain visible.
                for (int i = 0; i < count; i++) Graphics.RenderMesh(parameters, mesh, 0, data[i]);
                SubmittedBatches += count;
            }
            SubmittedInstances += count;
            SubmittedTriangles += (long)mesh.GetIndexCount(0) / 3 * count;
        }

        /// <summary>Update shared foliage uniforms, leaving static trunks and strategic patches unbent.</summary>
        public void ApplyEnvironment(float phase, float strength, float light)
        {
            if (classicMaterials != null)
                foreach (Material material in classicMaterials) EnvironmentPalette.Animate(material,phase,strength,light);
            for (int i = 0; i < BatchKinds; i++) EnvironmentPalette.Animate(materials[i], phase, strength, light);
            for (int i = 0; i < distantMaterials.Length; i++)
                if (distantMaterials[i] != materials[i]) EnvironmentPalette.Animate(distantMaterials[i], phase, strength, light);
        }

        private bool disposed;

        /// <summary>Destroy all renderer-owned resources when the match scene is unloaded.</summary>
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (classicCard != null) UnityEngine.Object.Destroy(classicCard);
            if (localFoliage != null) UnityEngine.Object.Destroy(localFoliage);
            if (classicShadow != null) UnityEngine.Object.Destroy(classicShadow);
            if (classicMaterials != null)
                foreach (Material material in classicMaterials) UnityEngine.Object.Destroy(material);
            for (int i = 0; i < meshes.Length; i++) if (!borrowedMeshes[i] && meshes[i] != null) UnityEngine.Object.Destroy(meshes[i]);
            for (int i = 0; i < distantCrowns.Length; i++) if (!borrowedCrowns[i] && distantCrowns[i] != null) UnityEngine.Object.Destroy(distantCrowns[i]);
            for (int i = 0; i < distantMaterials.Length; i++)
                if (distantMaterials[i] != null && distantMaterials[i] != materials[i]) UnityEngine.Object.Destroy(distantMaterials[i]);
            foreach (Material material in materials) if (material != null) UnityEngine.Object.Destroy(material);
        }
    }
}
