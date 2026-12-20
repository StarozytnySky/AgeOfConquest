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
            if (planned) return PlannedLand(family,x,z,seed);
            // Legacy prototype geography remains isolated from generated skirmishes.
            int dx = ProceduralTerrain.Noise(x, z, 450, seed) * 35 / 1000;
            int dz = ProceduralTerrain.Noise(x, z, 450, seed ^ 1879) * 35 / 1000;
            x += dx; z += dz;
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

        /// <summary>Independent asymmetric land envelopes with bounded multiscale coast variation.</summary>
        private static bool PlannedLand(MapFamily family,int x,int z,int seed)
        {
            if (family == MapFamily.LargeIslands) return LargeIslandLand(x,z,seed);
            x+=ProceduralTerrain.Noise(x,z,650,seed)*65/1000;
            z+=ProceduralTerrain.Noise(x,z,500,seed^1879)*65/1000;
            if ((seed&1)!=0) x=-x;
            if ((seed&2)!=0) z=-z;
            switch (family)
            {
                case MapFamily.Continent:
                case MapFamily.Mountainous: return true;
                case MapFamily.Coastal: return x<430+z/10+ProceduralTerrain.Noise(0,z,600,seed^773)*120/1000;
                case MapFamily.Island: return Ellipse(x,z,-35,20,870,850);
                case MapFamily.SmallIslands:
                    return Ellipse(x,z,-380,30,550,850) || Ellipse(x,z,510,-590,260,300)
                        || Ellipse(x,z,690,130,220,260) || Ellipse(x,z,350,680,200,230);
                case MapFamily.Mediterranean:
                    return z<-300+ProceduralTerrain.Noise(x,0,700,seed^2203)*80/1000
                        || z>300+ProceduralTerrain.Noise(x,0,700,seed^3301)*80/1000
                        || Ellipse(x,z,-80,10,250,130);
                default: throw new ArgumentOutOfRangeException(nameof(family));
            }
        }

        // Straits split continuous shelves. Each shore is displaced independently at three scales.
        internal static int IslandPattern(int seed) => (int)(((uint)seed >> 3) % 6u);

        private static bool LargeIslandLand(int x, int z, int seed)
        {
            if (Math.Abs(x) >= 975 || Math.Abs(z) >= 975) return false;
            if ((seed & 1) != 0) x = -x;
            if ((seed & 2) != 0) z = -z;
            if ((seed & 4) != 0) (x,z) = (z,x);
            int u = x + ProceduralTerrain.Noise(x,z,650,seed) * 165 / 1000
                + ProceduralTerrain.Noise(x,z,220,seed ^ 3517) * 73 / 1000
                + ProceduralTerrain.Noise(x,z,73,seed ^ 127) * 26 / 1000;
            int v = z + ProceduralTerrain.Noise(x,z,580,seed ^ 1879) * 155 / 1000
                + ProceduralTerrain.Noise(x,z,205,seed ^ 911) * 68 / 1000
                + ProceduralTerrain.Noise(x,z,81,seed ^ 739) * 28 / 1000;
            // Cut coves around the outer rim and keep a continuous navigable sea.
            if (Math.Abs(u)>960 || Math.Abs(v)>960 || Math.Abs(u)+Math.Abs(v)>1760) return false;
            int strait = 68 + (int)(((uint)seed >> 12) % 45u);
            int offset = (int)(((uint)seed >> 20) % 201u) - 100;
            int a = u - offset, b = v + offset;
            switch (IslandPattern(seed))
            {
                case 0: // Opposing coasts along an oblique sound.
                    return Math.Abs(a + b*3/5) > strait + Math.Max(0, 170 - Math.Abs(b)/2);
                case 1: // Three shores around a branching channel.
                    return a < -strait + b/5 || a > strait + b/5 && Math.Abs(b+a/4)>strait;
                case 2: // Four corner islands with a wider central crossing.
                    return Math.Abs(a+b/6)>strait && Math.Abs(b-a/7)>strait &&
                        Math.Abs(a)+Math.Abs(b)>365;
                case 3: // Two broad coasts and a smaller central island.
                    return Math.Abs(a+b/7)>strait+Math.Max(25,395-Math.Abs(b)/2) ||
                        Ellipse(a,b,0,0,218,285);
                case 4: // Two staggered headlands facing across a winding channel.
                    return Math.Abs(a - Math.Max(-345,Math.Min(345,b*2))) > strait + 45;
                default: // Twin outer shelves and a long middle island.
                    return Math.Abs(a+b/5)>390+strait ||
                        Math.Abs(a+b/5)<300-strait/2 && Math.Abs(b)<710;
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
