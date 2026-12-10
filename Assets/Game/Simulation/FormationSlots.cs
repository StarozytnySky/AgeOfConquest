using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    /// <summary>Enumerates a deterministic centered lattice once, with bounded clearance checks.</summary>
    internal static class FormationSlots
    {
        private const int Spacing = 1400;
        private const int Radius = 350;

        /// <summary>Find up to count distinct slots nearest the requested center in square-ring order.
        /// Every candidate is inspected at most once; no pairwise reservation scans are needed.</summary>
        public static List<Position> Find(WorldLayout world, NavigationGrid navigation, Position center, int count)
        {
            var result = new List<Position>(count);
            center = world.Clamp(center);
            int columns = (world.HalfWidth * 2 - Radius * 2) / Spacing + 1;
            int rows = (world.HalfDepth * 2 - Radius * 2) / Spacing + 1;
            int originX = -world.HalfWidth + Radius, originZ = -world.HalfDepth + Radius;
            int cx = Math.Max(0, Math.Min(columns - 1, (center.X - originX + Spacing / 2) / Spacing));
            int cz = Math.Max(0, Math.Min(rows - 1, (center.Z - originZ + Spacing / 2) / Spacing));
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
                var slot = new Position(originX + x * Spacing, originZ + z * Spacing);
                if (navigation == null || navigation.HasClearance(slot, Radius)) result.Add(slot);
            }
        }
    }
}
