using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    /// <summary>Exact connectivity hierarchy for large maps: local walkable regions, portal graph and local reverse fields.
    /// Coarse routes minimize portal hops or approximate regional travel cost, not exact global travel time.</summary>
    internal sealed class HierarchicalRoutes
    {
        private const int Side = WorldLayout.ChunkSize / NavigationGrid.CellSize;
        private const int LocalCells = Side * Side;
        private const int MaximumCoarseCacheSize = 32;
        private const int CoarseBudgetBytes = 8 * 1024 * 1024;
        private int coarseCapacity = MaximumCoarseCacheSize;
        private const int LocalCacheSize = 512;
        private readonly int width, height;
        private readonly bool[] blocked;
        private readonly int[] travelCosts;
        private readonly CellMinHeap localHeap;
        private CellMinHeap coarseHeap;
        private int[] regionCosts;
        private readonly int[] regions, queue;
        private readonly List<List<Portal>> edges = new List<List<Portal>>();
        private readonly Dictionary<int, int[]> coarse = new Dictionary<int, int[]>();
        private readonly Queue<int> coarseOrder = new Queue<int>();
        private readonly Dictionary<int, int[]> local = new Dictionary<int, int[]>();
        private readonly Queue<int> localOrder = new Queue<int>();
        private bool dirty = true;
        private int[] connectedComponents;
        private struct Portal { public int ToRegion, FromCell, ToCell; }

        /// <summary>Allocate reusable topology scratch for the current map.</summary>
        public HierarchicalRoutes(int width, int height, bool[] blocked, int[] travelCosts = null)
        {
            this.width = width; this.height = height; this.blocked = blocked; this.travelCosts = travelCosts;
            if (travelCosts != null) localHeap = new CellMinHeap(LocalCells);
            regions = new int[blocked.Length]; queue = new int[blocked.Length];
        }

        /// <summary>Invalidate topology and all derived fields after an obstacle edit.</summary>
        public void Invalidate() { dirty = true; connectedComponents = null; coarse.Clear(); coarseOrder.Clear(); local.Clear(); localOrder.Clear(); }

        /// <summary>Return the physical connected component of a free cell using the existing portal graph.
        /// The component labels are cached until the collision topology changes.</summary>
        internal int ComponentOf(int cell)
        {
            Prepare();
            int region = regions[cell];
            if (region < 0) return -1;
            if (connectedComponents == null)
            {
                connectedComponents = new int[edges.Count];
                Array.Fill(connectedComponents, -1);
                for (int root = 0; root < edges.Count; root++)
                {
                    if (connectedComponents[root] >= 0) continue;
                    int head = 0, tail = 1;
                    queue[0] = root; connectedComponents[root] = root;
                    while (head < tail)
                    {
                        int current = queue[head++];
                        foreach (Portal portal in edges[current])
                        {
                            int neighbor = portal.ToRegion;
                            if (connectedComponents[neighbor] >= 0) continue;
                            connectedComponents[neighbor] = root;
                            queue[tail++] = neighbor;
                        }
                    }
                }
            }
            return connectedComponents[region];
        }

        /// <summary>Build exact four-neighbor connected components within each chunk and connect boundary portals.</summary>
        public void Prepare()
        {
            if (!dirty) return;
            Array.Fill(regions, -1);
            edges.Clear();
            for (int cell = 0; cell < blocked.Length; cell++)
            {
                if (blocked[cell] || regions[cell] >= 0) continue;
                int region = edges.Count, head = 0, tail = 1;
                edges.Add(new List<Portal>());
                queue[0] = cell; regions[cell] = region;
                while (head < tail)
                {
                    int current = queue[head++];
                    for (int direction = 0; direction < 4; direction++)
                    {
                        int next = Neighbor(current, direction);
                        if (next < 0 || blocked[next] || regions[next] >= 0 || !SameChunk(cell, next)) continue;
                        regions[next] = region; queue[tail++] = next;
                    }
                }
            }
            // Preserve all boundary crossings, so wide openings can carry several lanes.
            for (int cell = 0; cell < blocked.Length; cell++)
            {
                if (regions[cell] < 0) continue;
                for (int direction = 1; direction < 4; direction += 2)
                {
                    int next = Neighbor(cell, direction);
                    if (next < 0 || regions[next] < 0 || regions[next] == regions[cell]) continue;
                    int a = regions[cell], b = regions[next];
                    edges[a].Add(new Portal { ToRegion = b, FromCell = cell, ToCell = next });
                    edges[b].Add(new Portal { ToRegion = a, FromCell = next, ToCell = cell });
                }
            }
            if (travelCosts != null)
            {
                regionCosts = new int[edges.Count]; var counts = new int[edges.Count];
                for (int i = 0; i < regions.Length; i++)
                {
                    int region = regions[i]; if (region < 0) continue;
                    regionCosts[region] += travelCosts[i]; counts[region]++;
                }
                for (int i = 0; i < regionCosts.Length; i++) regionCosts[i] = Math.Max(1, regionCosts[i] / counts[i]);
                coarseHeap = new CellMinHeap(edges.Count);
            }
            coarseCapacity = Math.Max(1, Math.Min(MaximumCoarseCacheSize, CoarseBudgetBytes / Math.Max(sizeof(int), edges.Count * sizeof(int))));
            dirty = false;
        }

        /// <summary>Resolve an adjacent cell, with cache misses charged to deterministic per-tick work budgets.
        /// False means disconnected or temporarily deferred when a budget is exhausted.</summary>
        public bool TryNext(int start, int goal, int laneKey, ref int coarseBudget, ref int localBudget, out int next, out bool deferred, bool preferGoalAligned = false)
        {
            Prepare();
            next = -1; deferred = false;
            int source = regions[start], target = regions[goal];
            if (source < 0 || target < 0) return false;
            int exit = goal;
            if (source != target)
            {
                if (!coarse.TryGetValue(target, out int[] distances))
                {
                    if (coarseBudget <= 0) { deferred = true; return false; }
                    coarseBudget--;
                    distances = BuildCoarse(target);
                }
                if (distances[source] < 1) return false;
                // Classic uses a goal-aligned band of descending portals instead of the
                // first region in scan order. Keep the selection independent of the current
                // cell: changing a lane during approach would cause oscillation.
                if (preferGoalAligned && travelCosts == null)
                {
                    if (!TryGoalAlignedPortal(source, goal, laneKey, distances, out Portal portal)) return false;
                    if (start == portal.FromCell) { next = portal.ToCell; return true; }
                    exit = portal.FromCell;
                }
                else
                {
                    // Preserve legacy and weighted routing, including its original tie breaking.
                    int nextRegion = -1, lanes = 0;
                    foreach (Portal portal in edges[source])
                    {
                        if (distances[portal.ToRegion] < 0 || distances[portal.ToRegion] + CoarseEdgeCost(source, portal.ToRegion) != distances[source]) continue;
                        if (nextRegion < 0) nextRegion = portal.ToRegion;
                        if (portal.ToRegion == nextRegion) lanes++;
                    }
                    if (lanes == 0) return false;
                    int lane = (int)(unchecked((uint)laneKey + (uint)goal) % (uint)lanes);
                    foreach (Portal portal in edges[source])
                    {
                        if (portal.ToRegion != nextRegion) continue;
                        if (lane-- != 0) continue;
                        if (start == portal.FromCell) { next = portal.ToCell; return true; }
                        exit = portal.FromCell; break;
                    }
                }
            }
            if (!local.TryGetValue(exit, out int[] field))
            {
                if (localBudget <= 0) { deferred = true; return false; }
                localBudget--;
                field = BuildLocal(exit);
            }
            int distance = field[LocalIndex(start)];
            if (distance <= 0) return false;
            for (int direction = 0; direction < 4; direction++)
            {
                int candidate = Neighbor(start, direction);
                if (candidate >= 0 && regions[candidate] == source && field[LocalIndex(candidate)] >= 0 &&
                    field[LocalIndex(candidate)] + EdgeCost(start, candidate) == distance)
                { next = candidate; return true; }
            }
            return false;
        }

        /// <summary>Choose a stable lane near the geometric goal among all descending portals.
        /// The band spreads nearby destinations without selecting a distant portal arbitrarily.
        /// This is a candidate regional policy, not the original SPF algorithm.</summary>
        private bool TryGoalAlignedPortal(int source, int goal, int laneKey, int[] distances, out Portal selected)
        {
            selected = default;
            int best = int.MaxValue;
            foreach (Portal portal in edges[source])
            {
                if (distances[portal.ToRegion] != distances[source] - 1) continue;
                best = Math.Min(best, PortalGoalDistance(portal, goal));
            }
            if (best == int.MaxValue) return false;
            const int laneBand = 2;
            int count = 0;
            foreach (Portal portal in edges[source])
                if (distances[portal.ToRegion] == distances[source] - 1 &&
                    PortalGoalDistance(portal, goal) <= best + laneBand) count++;
            int lane = (int)(unchecked((uint)laneKey + (uint)goal) % (uint)count);
            foreach (Portal portal in edges[source])
            {
                if (distances[portal.ToRegion] != distances[source] - 1 ||
                    PortalGoalDistance(portal, goal) > best + laneBand) continue;
                if (lane-- != 0) continue;
                selected = portal;
                return true;
            }
            return false;
        }

        /// <summary>Measure a portal's remaining grid distance to the destination cell.</summary>
        private int PortalGoalDistance(Portal portal, int goal) =>
            Math.Abs(portal.ToCell % width - goal % width) + Math.Abs(portal.ToCell / width - goal / width);

        /// <summary>Build a reverse portal-region field shared across all destinations within one region.</summary>
        private int[] BuildCoarse(int goal)
        {
            int[] field;
            if (coarse.Count == coarseCapacity)
            {
                int retired = coarseOrder.Dequeue(); field = coarse[retired]; coarse.Remove(retired);
            }
            else field = new int[edges.Count];
            Array.Fill(field, -1);
            if (regionCosts != null)
            {
                coarseHeap.Reset(field); field[goal] = 0; coarseHeap.Decrease(goal);
                while (coarseHeap.Count > 0)
                {
                    int current = coarseHeap.Pop();
                    foreach (Portal portal in edges[current])
                    {
                        int next = portal.ToRegion, cost = field[current] + CoarseEdgeCost(current, next);
                        if (field[next] >= 0 && field[next] <= cost) continue;
                        field[next] = cost; coarseHeap.Decrease(next);
                    }
                }
                coarse.Add(goal, field); coarseOrder.Enqueue(goal); return field;
            }
            int head = 0, tail = 1; queue[0] = goal; field[goal] = 0;
            while (head < tail)
            {
                int current = queue[head++];
                foreach (Portal portal in edges[current])
                {
                    if (field[portal.ToRegion] >= 0) continue;
                    field[portal.ToRegion] = field[current] + 1;
                    queue[tail++] = portal.ToRegion;
                }
            }
            coarse.Add(goal, field); coarseOrder.Enqueue(goal); return field;
        }

        /// <summary>Build a compact reverse field limited to a single connected chunk region.</summary>
        private int[] BuildLocal(int goal)
        {
            int[] field;
            if (local.Count == LocalCacheSize)
            {
                int retired = localOrder.Dequeue(); field = local[retired]; local.Remove(retired);
            }
            else field = new int[LocalCells];
            Array.Fill(field, -1);
            if (travelCosts != null)
            {
                BuildWeightedLocal(goal, field);
                local.Add(goal, field); localOrder.Enqueue(goal); return field;
            }
            int region = regions[goal], head = 0, tail = 1;
            queue[0] = goal; field[LocalIndex(goal)] = 0;
            while (head < tail)
            {
                int current = queue[head++];
                int distance = field[LocalIndex(current)] + 1;
                for (int direction = 0; direction < 4; direction++)
                {
                    int candidate = Neighbor(current, direction);
                    if (candidate < 0 || regions[candidate] != region || field[LocalIndex(candidate)] >= 0) continue;
                    field[LocalIndex(candidate)] = distance; queue[tail++] = candidate;
                }
            }
            local.Add(goal, field); localOrder.Enqueue(goal); return field;
        }

        /// <summary>Calculate the same center-to-center travel cost used by the full navigation grid.</summary>
        private int EdgeCost(int a, int b) => travelCosts == null ? 1 : travelCosts[a] + travelCosts[b];

        /// <summary>Approximate travel between adjacent regions by their mean walkable-cell costs. Portal lane spreading is retained.</summary>
        private int CoarseEdgeCost(int a, int b) => regionCosts == null ? 1 : regionCosts[a] + regionCosts[b];

        /// <summary>Compute a weighted local field within the selected portal region.</summary>
        private void BuildWeightedLocal(int goal, int[] field)
        {
            int region = regions[goal], x0 = goal % width / Side * Side, z0 = goal / width / Side * Side;
            int root = LocalIndex(goal); field[root] = 0;
            localHeap.Reset(field); localHeap.Decrease(root);
            while (localHeap.Count > 0)
            {
                int slot = localHeap.Pop();
                int current = (z0 + slot / Side) * width + x0 + slot % Side;
                for (int direction = 0; direction < 4; direction++)
                {
                    int next = Neighbor(current, direction);
                    if (next < 0 || regions[next] != region) continue;
                    int localSlot = LocalIndex(next), cost = field[slot] + EdgeCost(current, next);
                    if (field[localSlot] >= 0 && field[localSlot] <= cost) continue;
                    field[localSlot] = cost; localHeap.Decrease(localSlot);
                }
            }
        }

        /// <summary>Return a valid adjacent cell without crossing a row or map edge.</summary>
        private int Neighbor(int cell, int direction)
        {
            int x = cell % width, z = cell / width;
            switch (direction)
            {
                case 0: return x > 0 ? cell - 1 : -1;
                case 1: return x + 1 < width ? cell + 1 : -1;
                case 2: return z > 0 ? cell - width : -1;
                default: return z + 1 < height ? cell + width : -1;
            }
        }

        /// <summary>Compare chunk coordinates for two cells.</summary>
        private bool SameChunk(int a, int b) => a % width / Side == b % width / Side && a / width / Side == b / width / Side;

        /// <summary>Convert a global cell to its compact local field index.</summary>
        private int LocalIndex(int cell) => cell / width % Side * Side + cell % width % Side;
    }
}
