using System;
using System.Collections.Generic;
using Aoc.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aoc.Prototype
{
    /// <summary>One reusable mesh with four material batches for strategic unit markers.</summary>
    internal sealed class StrategicArmyRenderer : IDisposable
    {
        private readonly GameObject root;
        private readonly Mesh mesh;
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<int>[] triangles;
        private readonly bool[] picked;
        private readonly float heightOffset;
        public StrategicGroups Groups { get; }
        public bool Visible => root.activeSelf;

        /// <summary>Initialize a single renderer; no objects are created for individual units or groups.</summary>
        public StrategicArmyRenderer(Transform parent, Material player, Material opponent, Material selected, Material neutral, WorldLayout world, ProceduralTerrain terrain = null, Material[] playerMaterials = null)
        {
            heightOffset = terrain == null ? 0f : ProceduralTerrain.MaximumHeight / 1000f;
            int players = playerMaterials?.Length ?? 2;
            triangles = new List<int>[players + 2]; for (int i = 0; i < triangles.Length; i++) triangles[i] = new List<int>();
            Groups = new StrategicGroups(-world.HalfWidth, -world.HalfDepth, world.HalfWidth, world.HalfDepth, players);
            picked = new bool[Groups.Capacity];
            // Reserve enough for a selected outline and marker for every bucket, plus settlements.
            int maximumQuads = Groups.Capacity * 2 + 16;
            vertices.Capacity = normals.Capacity = maximumQuads * 4;
            foreach (var list in triangles) list.Capacity = maximumQuads * 6;
            try
            {
                root = new GameObject("Strategic army markers");
                root.transform.SetParent(parent, false);
                mesh = new Mesh { name = "Strategic marker batches", indexFormat = IndexFormat.UInt32 };
                mesh.MarkDynamic();
                root.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = root.AddComponent<MeshRenderer>();
                var materials = new Material[players + 2]; materials[0] = player; materials[1] = opponent; materials[2] = selected; materials[3] = neutral;
                for (int i = 2; i < players; i++) materials[i + 2] = playerMaterials[i];
                renderer.sharedMaterials = materials;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                root.SetActive(false);
            }
            catch
            {
                try { Dispose(); }
                catch (Exception cleanupError) { Debug.LogWarning("Renderer initialization cleanup failed: " + cleanupError.Message); }
                throw;
            }
        }

        /// <summary>Toggle the overview representation without touching the simulation.</summary>
        public void SetVisible(bool visible) => root.SetActive(visible);

        /// <summary>Refresh reusable group snapshots and rebuild a small batched billboard mesh.</summary>
        public void Refresh(Match match, HashSet<int> selected, Camera camera)
        {
            Groups.Clear();
            for (int i = 0; i < match.UnitCount; i++)
            {
                UnitState unit = match.UnitAt(i);
                if (match.CanSeeUnit(0, unit)) Groups.Add(unit, selected.Contains(unit.Id));
            }
            vertices.Clear(); normals.Clear();
            foreach (var list in triangles) list.Clear();
            for (int i = 0; i < Groups.Capacity; i++)
            {
                var group = Groups.At(i);
                if (group.Count == 0) continue;
                float size = Radius(group, camera);
                Vector3 center = MarkerCenter(group, camera);
                if (group.Selected > 0) Quad(center + camera.transform.forward * .04f, size * 1.25f, camera, 2);
                Quad(center, size, camera, group.Faction < 2 ? group.Faction : group.Faction + 2);
            }
            for (int i = 0; !match.ClassicRules && i < match.SettlementCount; i++)
            {
                if (!match.TryGetKnownSettlement(0, i, out SettlementState settlement, out _)) continue;
                Vector3 center = new Vector3(settlement.Position.X / 1000f, 7f + heightOffset, settlement.Position.Z / 1000f);
                float size = (settlement.Kind == SettlementKind.City ? 16f : settlement.Fortress ? 12f : 8f) * 2f * camera.orthographicSize / Mathf.Max(1, camera.pixelHeight);
                Quad(center, size, camera, settlement.Owner < 0 ? 3 : settlement.Owner < 2 ? settlement.Owner : settlement.Owner + 2, true);
            }
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.subMeshCount = triangles.Length;
            for (int i = 0; i < triangles.Length; i++) mesh.SetTriangles(triangles[i], i, false);
            mesh.RecalculateBounds();
        }

        /// <summary>Return the marker center, separated slightly by faction in screen space.</summary>
        internal Vector3 MarkerCenter(StrategicGroups.Group group, Camera camera) => group.Center + Vector3.up * heightOffset +
            camera.transform.right * (group.Faction == 0 ? -1f : 1f) * Radius(group, camera) * .6f;

        /// <summary>Keep markers legible at distant zoom without per-unit geometry.</summary>
        private static float Radius(StrategicGroups.Group group, Camera camera) =>
            (2.3f + Mathf.Min(3.2f, .65f * Mathf.Log(group.Count, 2f))) * (2f * camera.orthographicSize / Mathf.Max(1, camera.pixelHeight));

        /// <summary>Append a camera-facing diamond with consistent winding and explicit normals.</summary>
        private void Quad(Vector3 center, float radius, Camera camera, int material, bool square = false)
        {
            int first = vertices.Count;
            Vector3 right = camera.transform.right * radius, up = camera.transform.up * radius;
            if (square)
            {
                vertices.Add(center - up + right); vertices.Add(center - up - right);
                vertices.Add(center + up - right); vertices.Add(center + up + right);
            }
            else
            {
                vertices.Add(center - up); vertices.Add(center - right); vertices.Add(center + up); vertices.Add(center + right);
            }
            for (int i = 0; i < 4; i++) normals.Add(-camera.transform.forward);
            var list = triangles[material];
            list.Add(first); list.Add(first + 1); list.Add(first + 2);
            list.Add(first); list.Add(first + 2); list.Add(first + 3);
        }

        /// <summary>Pick the nearest displayed marker of the requested faction, using the same projected center as rendering.</summary>
        public int Pick(Vector2 point, int faction, Camera camera, Match match = null)
        {
            int best = -1;
            float bestDistance = float.PositiveInfinity;
            for (int i = 0; i < Groups.Capacity; i++)
            {
                var group = Groups.At(i);
                if (group.Count == 0 || (faction == -2 ? match == null || group.Faction != 0 && !match.CanShareTacticalControl(0,group.Faction) : faction < 0 ? match == null || !match.IsHostile(0, group.Faction) : group.Faction != faction)) continue;
                Vector3 screen = camera.WorldToScreenPoint(MarkerCenter(group, camera));
                if (screen.z <= 0) continue;
                float distance = (point - new Vector2(screen.x, screen.y)).sqrMagnitude;
                float radius = Mathf.Max(10f, Radius(group, camera) * camera.pixelHeight / (2f * camera.orthographicSize) * 1.3f);
                if (distance <= radius * radius && distance < bestDistance) { best = i; bestDistance = distance; }
            }
            return best;
        }

        /// <summary>Resolve a click or drag into a reusable mask of player marker buckets.</summary>
        public void PickSelection(Vector2 point, Rect rect, bool click, Camera camera, Match match = null)
        {
            Array.Clear(picked, 0, picked.Length);
            if (click)
            {
                int key = Pick(point, match == null ? 0 : -2, camera, match);
                if (key >= 0) picked[key] = true;
                return;
            }
            for (int i = 0; i < Groups.Capacity; i++)
            {
                var group = Groups.At(i);
                if (group.Count == 0 || group.Faction != 0 && (match == null || !match.CanShareTacticalControl(0,group.Faction))) continue;
                Vector3 screen = camera.WorldToScreenPoint(MarkerCenter(group, camera));
                picked[i] = screen.z > 0 && rect.Contains(new Vector2(screen.x, screen.y));
            }
        }

        /// <summary>Check whether a unit belongs to a picked bucket.</summary>
        public bool IsPicked(UnitState unit)
        {
            int key = Groups.Key(unit);
            return key >= 0 && picked[key];
        }

        private bool disposed;

        /// <summary>Destroy owned mesh and presentation object; shared materials belong to the prototype.</summary>
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (root != null) { root.SetActive(false); UnityEngine.Object.Destroy(root); }
            UnityEngine.Object.Destroy(mesh);
        }
    }
}
