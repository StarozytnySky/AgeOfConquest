using System;
using System.Collections.Generic;
using Aoc.Simulation;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Rendering;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aoc.Prototype
{
    /// <summary>Presentation-only instanced mesh entities in Unity's default rendering world.</summary>
    internal sealed class EntityArmyRenderer : IDisposable
    {
        private readonly World world;
        private readonly EntityManager manager;
        private readonly Entity template;
        private readonly UnitArtLibrary art;
        private readonly List<Entity> entities = new List<Entity>();
        private readonly List<int> visualKeys = new List<int>();
        private readonly List<bool> enabled = new List<bool>();
        private readonly List<Position> lastPositions = new List<Position>();
        private readonly List<UnitKind> lastKinds = new List<UnitKind>();
        private readonly List<bool> transformWritten = new List<bool>();
        public int TransformWrites { get; private set; }
        private bool disposed;
        public int VisibleCount { get; private set; }
        public int LowDetailCount { get; private set; }

        /// <summary>Prepare shared meshes/materials without creating per-unit GameObjects.</summary>
        public EntityArmyRenderer(Material player, Material opponent, Material selected, UnitArtLibrary art)
        {
            this.art = art;
            world = World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated || GraphicsSettings.currentRenderPipeline == null)
                throw new InvalidOperationException("Entities Graphics requires an active default ECS world and URP.");
            manager = world.EntityManager;
            var assets = new RenderMeshArray(new[] { player, opponent, selected }, art.Meshes);
            var description = new RenderMeshDescription(ShadowCastingMode.Off, receiveShadows: true);
            template = manager.CreateEntity();
            try
            {
                RenderMeshUtility.AddComponents(template, manager, description, assets,
                    MaterialMeshInfo.FromRenderMeshArrayIndices(0, 0));
                if (!manager.HasComponent<LocalToWorld>(template))
                    manager.AddComponentData(template, new LocalToWorld());
                Bounds bounds = art.CombinedBounds;
                manager.SetComponentData(template, new RenderBounds { Value = new AABB
                {
                    Center = new float3(bounds.center.x, bounds.center.y, bounds.center.z),
                    Extents = new float3(bounds.extents.x, bounds.extents.y, bounds.extents.z)
                } });
                manager.AddComponent<Prefab>(template);
            }
            catch
            {
                manager.DestroyEntity(template);
                throw;
            }
        }

        /// <summary>Publish only visual transforms and shared mesh/material indices; simulation state is never mutated.</summary>
        public void Refresh(Match match, HashSet<int> selected, Camera camera, ChunkTerrainRenderer chunks)
        {
            if (disposed || !world.IsCreated) return;
            VisibleCount = 0;
            LowDetailCount = TransformWrites = 0;
            float pixelsPerUnit = camera.pixelHeight / Math.Max(1f, 2f * camera.orthographicSize);
            Trim(match.UnitCount);
            while (entities.Count < match.UnitCount)
            {
                entities.Add(Entity.Null);
                visualKeys.Add(-1);
                enabled.Add(false);
                lastPositions.Add(default); lastKinds.Add(default); transformWritten.Add(false);
            }
            for (int i = 0; i < match.UnitCount; i++)
            {
                UnitState unit = match.UnitAt(i);
                Entity entity = entities[i];
                if (!unit.Alive)
                {
                    if (entity != Entity.Null) manager.DestroyEntity(entity);
                    entities[i] = Entity.Null;
                    visualKeys[i] = -1; enabled[i] = false; transformWritten[i] = false;
                    continue;
                }
                if ((Match.IsWaterUnit(unit.ClassId) || Match.IsWildlife(unit.ClassId)) || !match.CanSeeUnit(0, unit) || !chunks.IsVisible(unit.Position))
                {
                    if (entity != Entity.Null && enabled[i]) { manager.SetEnabled(entity, false); enabled[i] = false; }
                    continue;
                }
                bool isSelected = selected.Contains(unit.Id);
                // Orthographic zoom drives screen-size LOD; hysteresis avoids switching every frame.
                bool lowDetail = UnitArtLibrary.IsDistant(pixelsPerUnit, isSelected, visualKeys[i] >= 0 && visualKeys[i] % 2 == 1);
                int meshIndex = UnitArtLibrary.MeshIndex(unit.Kind, lowDetail);
                int materialIndex = isSelected ? 2 : unit.Faction;
                int key = materialIndex * UnitArtLibrary.MeshCount + meshIndex;
                if (entity == Entity.Null)
                {
                    entity = manager.Instantiate(template);
                    entities[i] = entity; enabled[i] = true; transformWritten[i] = false;
                }
                else if (!enabled[i]) { manager.SetEnabled(entity, true); enabled[i] = true; }
                bool detailChanged = visualKeys[i] < 0 || (visualKeys[i] % 2 == 1) != lowDetail;
                if (visualKeys[i] != key)
                {
                    manager.SetComponentData(entity, MaterialMeshInfo.FromRenderMeshArrayIndices(materialIndex, meshIndex));
                    // The template bounds conservatively enclose all catalog meshes.
                    // The world bounds system applies the current per-instance scale.
                    visualKeys[i] = key;
                }
                if (!transformWritten[i] || detailChanged || !lastPositions[i].Equals(unit.Position) || lastKinds[i] != unit.Kind)
                {
                    Vector3 size = UnitArtLibrary.Scale(unit.Kind, lowDetail);
                    var scale = new float3(size.x, size.y, size.z);
                    var position = new float3(unit.Position.X / 1000f,
                        chunks.GroundHeight(unit.Position) + art.GroundOffset(unit.Kind, lowDetail), unit.Position.Z / 1000f);
                    manager.SetComponentData(entity, new LocalToWorld { Value = float4x4.TRS(position, quaternion.identity, scale) });
                    lastPositions[i] = unit.Position; lastKinds[i] = unit.Kind; transformWritten[i] = true;
                    TransformWrites++;
                }
                VisibleCount++;
                if (lowDetail) LowDetailCount++;
            }
        }

        /// <summary>Release surplus render slots even while tactical presentation is hidden.</summary>
        public void Trim(int count)
        {
            if (disposed || !world.IsCreated) return;
            while (entities.Count > count)
            {
                int last = entities.Count - 1;
                if (entities[last] != Entity.Null) manager.DestroyEntity(entities[last]);
                entities.RemoveAt(last);
                visualKeys.RemoveAt(last);
                enabled.RemoveAt(last);
                lastPositions.RemoveAt(last); lastKinds.RemoveAt(last); transformWritten.RemoveAt(last);
            }
        }

        /// <summary>Hide or show only presentation entities when changing map mode.</summary>
        public void SetVisible(bool visible)
        {
            if (disposed || !world.IsCreated) return;
            // Showing is handled by Refresh, which enables only visible chunks.
            if (visible) return;
            for (int i = 0; i < entities.Count; i++)
                if (entities[i] != Entity.Null && enabled[i] && manager.Exists(entities[i]))
                { manager.SetEnabled(entities[i], false); enabled[i] = false; }
            VisibleCount = 0; LowDetailCount = TransformWrites = 0;
        }

        /// <summary>Destroy only entities created by this renderer; never dispose Unity's default world.</summary>
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (world.IsCreated)
            {
                foreach (Entity entity in entities)
                    if (entity != Entity.Null && manager.Exists(entity)) manager.DestroyEntity(entity);
                if (manager.Exists(template)) manager.DestroyEntity(template);
            }
            entities.Clear();
            visualKeys.Clear(); enabled.Clear(); lastPositions.Clear(); lastKinds.Clear(); transformWritten.Clear();
        }
    }
}
