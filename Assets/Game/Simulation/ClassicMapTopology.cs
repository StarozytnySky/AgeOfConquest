using System;

namespace Aoc.Simulation
{
    /// <summary>Stable serialized identifiers for the seven classic-inspired map families.</summary>
    public enum MapFamily { Continent = 0, Coastal = 1, Island = 2, SmallIslands = 3, LargeIslands = 4, Mountainous = 5, Mediterranean = 6 }

    /// <summary>Integer normalized land masks; independent of resolution and presentation.</summary>
    internal static class ClassicMapTopology
    {
        /// <summary>Evaluate a seeded topology at a normalized cell center in [-1000,1000].</summary>
        public static bool IsLand(MapFamily family, int x, int z, int seed, bool planned=false)
        {
            // Bounded perturbation keeps designed channels open and the main landmass usable.
            int dx = ProceduralTerrain.Noise(x, z, 450, seed) * 35 / 1000;
            int dz = ProceduralTerrain.Noise(x, z, 450, seed ^ 1879) * 35 / 1000;
            if (planned)
            {
                // A distinct, normalized multi-scale distortion; no original bitmap is copied.
                dx+=ProceduralTerrain.Noise(x,z,850,seed^54317)*70/1000+
                    ProceduralTerrain.Noise(x,z,220,seed^21563)*20/1000;
                dz+=ProceduralTerrain.Noise(x,z,850,seed^43591)*70/1000+
                    ProceduralTerrain.Noise(x,z,220,seed^8467)*20/1000;
            }
            x += dx; z += dz;
            if (planned && (seed&4)!=0) { int old=x; x=z; z=-old; }
            if ((seed & 1) != 0) x = -x;
            if ((seed & 2) != 0) z = -z;
            switch (family)
            {
                case MapFamily.Continent:
                case MapFamily.Mountainous: return true;
                case MapFamily.Coastal: return x < 340 + ProceduralTerrain.Noise(0, z, 700, seed ^ 773) * 180 / 1000;
                case MapFamily.Island: return Ellipse(x, z, 0, 0, 830, 830);
                case MapFamily.SmallIslands:
                    return Ellipse(x, z, -380, 0, 530, 760) || Ellipse(x, z, 490, -580, 245, 280)
                        || Ellipse(x, z, 690, 70, 220, 260) || Ellipse(x, z, 370, 640, 210, 230);
                case MapFamily.LargeIslands:
                    return Ellipse(x, z, -470, 0, 465, 870) || Ellipse(x, z, 510, 0, 415, 810);
                case MapFamily.Mediterranean:
                    return z < -360 + ProceduralTerrain.Noise(x, 0, 650, seed ^ 2203) * 100 / 1000
                        || z > 360 + ProceduralTerrain.Noise(x, 0, 650, seed ^ 3301) * 100 / 1000
                        || Ellipse(x, z, 0, 0, 230, 160);
                default: throw new ArgumentOutOfRangeException(nameof(family));
            }
        }

        /// <summary>Evaluate an ellipse without floating point or integer overflow.</summary>
        private static bool Ellipse(int x, int z, int cx, int cz, int rx, int rz)
        {
            long dx = x - cx, dz = z - cz;
            return dx * dx * rz * rz + dz * dz * rx * rx <= (long)rx * rx * rz * rz;
        }
    }
}
