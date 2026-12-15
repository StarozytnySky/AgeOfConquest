using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    /// <summary>Enumerates a deterministic centered lattice once, with bounded clearance checks.</summary>
    internal static class FormationSlots
    {
        private const int Spacing = 1400;
        private const int Radius = 350;

        /// <summary>Reduce unnecessary crossing paths by swapping compatible destination slots.
        /// Use bounded pair swaps for small groups, rank assignments for large ones; keep the slot set.</summary>
        internal static void ReduceCrossings(IReadOnlyList<Position> origins, IList<Position> slots,
            IReadOnlyList<int> roles = null)
        {
            int count = slots.Count;
            if (count < 2 || origins.Count != count || roles != null && roles.Count != count) return;
            if (count > 64)
            {
                if (roles == null) ReduceLargeSelectionCrossings(origins, slots);
                return;
            }
            for (int pass = 0; pass < 2; pass++)
            {
                bool changed = false;
                for (int i = 0; i < count - 1; i++)
                for (int j = i + 1; j < count; j++)
                {
                    if (roles != null && roles[i] != roles[j]) continue;
                    // The cost difference cancels the squared lengths of the destinations.
                    // Map coordinates are bounded; decimal is unnecessary in the normal world range.
                    long dx = (long)origins[i].X - origins[j].X;
                    long dz = (long)origins[i].Z - origins[j].Z;
                    long sx = (long)slots[i].X - slots[j].X;
                    long sz = (long)slots[i].Z - slots[j].Z;
                    if (dx * sx + dz * sz >= 0) continue;
                    Position swap = slots[i]; slots[i] = slots[j]; slots[j] = swap;
                    changed = true;
                }
                if (!changed) break;
            }
        }

        /// <summary>Rank large ordinary selections along both axes in O(n log n) time.
        /// Accept a proposed assignment only when it reduces total squared travel distance.</summary>
        private static void ReduceLargeSelectionCrossings(IReadOnlyList<Position> origins, IList<Position> slots)
        {
            int count = slots.Count;
            var units = new int[count];
            var targets = new int[count];
            var best = new Position[count];
            long bestCost = 0;
            for (int i = 0; i < count; i++)
            {
                units[i] = targets[i] = i;
                best[i] = slots[i];
                bestCost += origins[i].DistanceSquared(slots[i]);
            }
            for (int axis = 0; axis < 2; axis++)
            {
                bool horizontal = axis == 0;
                Array.Sort(units, (a, b) => ComparePosition(origins[a], origins[b], a, b, horizontal));
                Array.Sort(targets, (a, b) => ComparePosition(slots[a], slots[b], a, b, horizontal));
                long cost = 0;
                for (int i = 0; i < count; i++)
                    cost += origins[units[i]].DistanceSquared(slots[targets[i]]);
                if (cost >= bestCost) continue;
                bestCost = cost;
                for (int i = 0; i < count; i++) best[units[i]] = slots[targets[i]];
            }
            for (int i = 0; i < count; i++) slots[i] = best[i];
        }

        /// <summary>Sort by the selected world axis, then the other axis, then stable input order.</summary>
        private static int ComparePosition(Position a, Position b, int ai, int bi, bool horizontal)
        {
            int primary = horizontal ? a.X.CompareTo(b.X) : a.Z.CompareTo(b.Z);
            if (primary != 0) return primary;
            int secondary = horizontal ? a.Z.CompareTo(b.Z) : a.X.CompareTo(b.X);
            return secondary != 0 ? secondary : ai.CompareTo(bi);
        }

        /// <summary>Reserve distinct safe positions first, compress spacing only if necessary,
        /// and share the resulting rally points only if the physical region has insufficient capacity.</summary>
        internal static List<Position> FindClassicRally(WorldLayout world, NavigationGrid navigation, Position center,
            int count, int physicalRadius)
        {
            int radius = Math.Max(200, physicalRadius);
            int compactSpacing = radius * 2;
            int normalSpacing = Math.Max(Spacing, compactSpacing);
            var slots = Find(world, navigation, center, count, true, true, normalSpacing, radius);
            if (slots.Count < count && compactSpacing < normalSpacing)
            {
                var compact = Find(world, navigation, center, count, true, true, compactSpacing, radius);
                if (compact.Count > slots.Count) slots = compact;
            }
            int distinct = slots.Count;
            if (distinct == 0) return slots;
            for (int i = distinct; i < count; i++) slots.Add(slots[i % distinct]);
            return slots;
        }

        /// <summary>Find up to count distinct slots nearest the requested center in square-ring order.
        /// Every candidate is inspected at most once; no pairwise reservation scans are needed.</summary>
        public static List<Position> Find(WorldLayout world, NavigationGrid navigation, Position center, int count, bool anchorAtClick = false, bool keepRegion = false,
            int spacing = Spacing, int radius = Radius)
        {
            if (spacing <= 0 || radius < 0 || spacing < radius * 2) throw new ArgumentOutOfRangeException(nameof(spacing));
            var result = new List<Position>(count);
            center = world.Clamp(center);
            int region = keepRegion && navigation != null ? navigation.PhysicalRegion(center) : -1;
            if (keepRegion && navigation != null && region < 0) return result;
            if (world.HalfWidth < radius || world.HalfDepth < radius) return result;
            int columns = (world.HalfWidth * 2 - radius * 2) / spacing + 1;
            int rows = (world.HalfDepth * 2 - radius * 2) / spacing + 1;
            int originX = -world.HalfWidth + radius, originZ = -world.HalfDepth + radius;
            if (anchorAtClick)
            {
                // Shift the lattice to the exact click whenever its clearance footprint fits the world.
                int x = Math.Max(originX, Math.Min(world.HalfWidth - radius, center.X));
                int z = Math.Max(originZ, Math.Min(world.HalfDepth - radius, center.Z));
                originX += (x - originX) % spacing; originZ += (z - originZ) % spacing;
                columns = (world.HalfWidth - radius - originX) / spacing + 1;
                rows = (world.HalfDepth - radius - originZ) / spacing + 1;
            }
            int cx = Math.Max(0, Math.Min(columns - 1, (center.X - originX + spacing / 2) / spacing));
            int cz = Math.Max(0, Math.Min(rows - 1, (center.Z - originZ + spacing / 2) / spacing));
            int maxRing = Math.Max(Math.Max(cx, columns - 1 - cx), Math.Max(cz, rows - 1 - cz));
            for (int ring = 0; ring <= maxRing && result.Count < count; ring++)
            {
                int left = cx - ring, right = cx + ring, bottom = cz - ring, top = cz + ring;
                for (int x = Math.Max(0, left); x <= Math.Min(columns - 1, right) && result.Count < count; x++)
                    Add(x, bottom);
                if (top != bottom)
                    for (int x = Math.Max(0, left); x <= Math.Min(columns - 1, right) && result.Count < count; x++)
                        Add(x, top);
                for (int z = Math.Max(0, bottom + 1); z <= Math.Min(rows - 1, top - 1) && result.Count < count; z++)
                {
                    Add(left, z);
                    if (right != left && result.Count < count) Add(right, z);
                }
            }
            return result;

            // Use map-aligned spacing even when the requested center is near a boundary.
            void Add(int x, int z)
            {
                if (x < 0 || x >= columns || z < 0 || z >= rows) return;
                var slot = new Position(originX + x * spacing, originZ + z * spacing);
                if (navigation == null || ((!keepRegion || navigation.PhysicalRegion(slot) == region) &&
                    navigation.HasClearance(slot, radius))) result.Add(slot);
            }
        }
    }
}
