using System;
using Aoc.Simulation;
using UnityEngine;

namespace Aoc.Prototype
{
    /// <summary>One conservative frustum snapshot shared by the world presentation layers.</summary>
    public sealed class WorldChunkVisibility
    {
        private readonly Bounds[] bounds;
        private readonly bool[] visible, directlyVisible;
        private readonly int[] ordered;
        private readonly float[] distances;
        private readonly Plane[] planes = new Plane[6];
        private readonly DistanceOrder comparer;
        private Matrix4x4 lastMatrix;
        private bool hasMatrix;
        private float architectureOverhang;
        public int Count { get; private set; }
        public int Revision { get; private set; }
        public int ChunkCount => bounds.Length;

        /// <summary>Precompute bounds that include terrain, water and the prototype vegetation height.</summary>
        public WorldChunkVisibility(WorldLayout world)
        {
            bounds = new Bounds[world.ChunkCount];
            visible = new bool[bounds.Length]; directlyVisible = new bool[bounds.Length]; ordered = new int[bounds.Length];
            distances = new float[bounds.Length]; comparer = new DistanceOrder(distances, directlyVisible);
            for (int i = 0; i < bounds.Length; i++)
            {
                world.GetChunkBounds(i, out Position min, out Position max);
                bounds[i] = new Bounds(new Vector3((min.X + max.X) / 2000f, 4f, (min.Z + max.Z) / 2000f),
                    new Vector3((max.X - min.X) / 1000f + 8f, 32f, (max.Z - min.Z) / 1000f + 8f));
            }
        }

        /// <summary>Invalidate the snapshot when architecture can extend beyond the normal chunk envelope.
        /// Do not alter the physical chunk bounds used by other presentation layers.</summary>
        internal void SetArchitectureOverhang(float radius)
        {
            if (float.IsNaN(radius) || float.IsInfinity(radius) || radius < 0f)
                throw new ArgumentOutOfRangeException(nameof(radius));
            // The base bounds already include four world units horizontally.
            float extra = Mathf.Max(0f, radius - 4f);
            if (extra == architectureOverhang) return;
            architectureOverhang = extra;
            hasMatrix = false;
        }

        /// <summary>Refresh on changed culling matrix or overhang; prioritize normal visible chunks over the guard band.</summary>
        public void Refresh(Camera camera)
        {
            Matrix4x4 matrix = camera.cullingMatrix;
            if (hasMatrix && matrix.Equals(lastMatrix)) return;
            hasMatrix = true; lastMatrix = matrix;
            GeometryUtility.CalculateFrustumPlanes(matrix, planes);
            Count = 0;
            Ray ray = camera.ViewportPointToRay(new Vector3(.5f, .5f, 0f));
            Vector3 center = Mathf.Abs(ray.direction.y) > .0001f
                ? ray.GetPoint(-ray.origin.y / ray.direction.y) : camera.transform.position;
            for (int i = 0; i < bounds.Length; i++)
            {
                directlyVisible[i] = GeometryUtility.TestPlanesAABB(planes, bounds[i]);
                visible[i] = directlyVisible[i];
                if (!visible[i] && architectureOverhang > 0f)
                {
                    Bounds expanded = bounds[i];
                    expanded.Expand(2f * architectureOverhang);
                    visible[i] = GeometryUtility.TestPlanesAABB(planes, expanded);
                }
                if (!visible[i]) continue;
                ordered[Count++] = i;
                Vector3 delta = bounds[i].center - center;
                distances[i] = delta.x * delta.x + delta.z * delta.z;
            }
            Array.Sort(ordered, 0, Count, comparer);
            Revision++;
        }

        /// <summary>Check the current conservative visibility of one chunk.</summary>
        public bool Contains(int chunk) => chunk >= 0 && chunk < visible.Length && visible[chunk];

        /// <summary>Get a visible chunk by its camera-priority order.</summary>
        public int At(int index) => index >= 0 && index < Count ? ordered[index] : throw new ArgumentOutOfRangeException(nameof(index));

        /// <summary>Reuse the same conservative world bounds for instanced submission.</summary>
        public Bounds BoundsAt(int chunk) => bounds[chunk];

        private sealed class DistanceOrder : System.Collections.Generic.IComparer<int>
        {
            private readonly float[] distances;
            private readonly bool[] directlyVisible;
            public DistanceOrder(float[] distances, bool[] directlyVisible)
            { this.distances = distances; this.directlyVisible = directlyVisible; }
            public int Compare(int a, int b)
            {
                if (directlyVisible[a] != directlyVisible[b]) return directlyVisible[a] ? -1 : 1;
                int order = distances[a].CompareTo(distances[b]);
                return order != 0 ? order : a.CompareTo(b);
            }
        }
    }
}
