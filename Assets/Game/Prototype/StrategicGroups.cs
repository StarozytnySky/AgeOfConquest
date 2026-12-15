using System;
using Aoc.Simulation;
using UnityEngine;

namespace Aoc.Prototype
{
    /// <summary>Reusable presentation buckets, not authoritative armies. One bucket per cell and faction.</summary>
    public sealed class StrategicGroups
    {
        public const int CellSize = 8000;
        private readonly int minX, minZ, columns, rows, cellSize;
        public int EffectiveCellSize => cellSize;
        private readonly Group[] groups;
        private readonly int players;
        public int Capacity => groups.Length;
        public int VisibleCount { get; private set; }
        public int LivingCount { get; private set; }

        public struct Group
        {
            public int Count, Selected, Representative, Hungry;
            public long SumX, SumZ;
            public int Faction;
            public Vector3 Center => Count == 0 ? Vector3.zero : new Vector3((float)(SumX / (double)Count / 1000), 5f, (float)(SumZ / (double)Count / 1000));
        }

        /// <summary>Allocate a bounded grid from the current world extents in simulation coordinates.</summary>
        public StrategicGroups(int minX, int minZ, int maxX, int maxZ, int playerCount = 2)
        {
            if (maxX < minX || maxZ < minZ) throw new ArgumentException("Invalid strategic bounds.");
            this.minX = minX; this.minZ = minZ; players = playerCount;
            // Preserve the classic 234-bucket grid at the default size, scale grouping on larger maps.
            long width = (long)maxX - minX, depth = (long)maxZ - minZ;
            cellSize = checked((int)Math.Max(CellSize, Math.Max((width + 11) / 12, (depth + 7) / 8)));
            columns = checked((int)(((long)maxX - minX) / cellSize + 1));
            rows = checked((int)(((long)maxZ - minZ) / cellSize + 1));
            groups = new Group[checked(columns * rows * players)];
        }

        /// <summary>Reset all buckets without creating per-unit objects.</summary>
        public void Clear()
        {
            Array.Clear(groups, 0, groups.Length);
            VisibleCount = LivingCount = 0;
        }

        /// <summary>Map a living two-faction unit to its presentation bucket, including boundary cells.</summary>
        public int Key(UnitState unit)
        {
            if (!unit.OnField || unit.Faction < 0 || unit.Faction >= players) return -1;
            int x = (int)Math.Max(0, Math.Min(columns - 1, ((long)unit.Position.X - minX) / cellSize));
            int z = (int)Math.Max(0, Math.Min(rows - 1, ((long)unit.Position.Z - minZ) / cellSize));
            return (z * columns + x) * players + unit.Faction;
        }

        /// <summary>Accumulate position, selection and lowest stable ID, regardless of iteration order.</summary>
        public void Add(UnitState unit, bool selected)
        {
            int key = Key(unit);
            if (key < 0) return;
            ref Group group = ref groups[key];
            if (group.Count == 0)
            {
                VisibleCount++;
                group.Faction = unit.Faction;
                group.Representative = unit.Id;
            }
            else group.Representative = Math.Min(group.Representative, unit.Id);
            group.Count++;
            LivingCount++;
            if (selected) group.Selected++;
            if (ClassicSupply.FoodCapacity(unit.ClassId)>0 && unit.Food<ClassicSupply.MealFood) group.Hungry++;
            group.SumX += unit.Position.X;
            group.SumZ += unit.Position.Z;
        }

        /// <summary>Return a read-only value snapshot of one bucket.</summary>
        public Group At(int key) => groups[key];
    }
}
