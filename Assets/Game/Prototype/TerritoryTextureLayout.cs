using System;
using Aoc.Simulation;
using UnityEngine;

namespace Aoc.Prototype
{
    /// <summary>Compact immutable region IDs and four edge flags for a point-sampled territory texture.</summary>
    public static class TerritoryTextureLayout
    {
        public const int South = 1, North = 2, West = 4, East = 8;

        /// <summary>Encode region ID plus one (zero means unclaimed), and per-cell border flags.</summary>
        public static Color32 Encode(WorldTerritories territories, int x, int z)
        {
            int region = territories.RegionAt(x, z);
            if (region == WorldTerritories.Unclaimed) return new Color32(0, 0, 0, 0);
            if (region >= 255) throw new ArgumentOutOfRangeException(nameof(territories), "Territory texture supports at most 255 regions.");
            int flags = 0;
            if (territories.RegionAt(x, z - 1) != region) flags |= South;
            if (territories.RegionAt(x, z + 1) != region) flags |= North;
            if (territories.RegionAt(x - 1, z) != region) flags |= West;
            if (territories.RegionAt(x + 1, z) != region) flags |= East;
            return new Color32((byte)(region + 1), (byte)flags, 0, 255);
        }
    }
}
