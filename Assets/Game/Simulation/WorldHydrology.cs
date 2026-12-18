using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    /// <summary>Stable water classifications. A river may connect a lake to the world edge.</summary>
    public enum WaterKind : byte { None, Sea, River, Lake }

    /// <summary>A possible straight crossing between two dry, walkable banks. No bridge is constructed.</summary>
    public readonly struct WaterCrossing
    {
        public Position FirstBank { get; }
        public Position SecondBank { get; }
        public int WaterCells { get; }
        internal WaterCrossing(Position first, Position second, int cells)
        { FirstBank = first; SecondBank = second; WaterCells = cells; }
    }

    /// <summary>Immutable cell-level hydrology and independent four-neighbor water connectivity.</summary>
    public sealed class WorldHydrology
    {
        public const int SurfaceLevel = 0;
        public const int MaximumDepth = 5000;
        public const int DefaultDraft = 600;
        public const int DeepWaterDepth = 2000;
        private readonly WorldLayout world;
        private readonly WaterKind[] kinds;
        private readonly int[] depths, regions;
        private readonly bool[] landBlocked;
        public int Columns { get; }
        public int Rows { get; }
        public int RegionCount { get; }
        public int WaterCellCount { get; }

        /// <summary>Compute shore distance, depth and stable region labels in linear time.</summary>
        internal WorldHydrology(WorldLayout world, WaterKind[] source, bool[] blocked)
        {
            this.world = world; Columns = world.Columns(ProceduralTerrain.Step); Rows = world.Rows(ProceduralTerrain.Step);
            kinds = (WaterKind[])source.Clone(); landBlocked = (bool[])blocked.Clone();
            depths = new int[kinds.Length]; regions = new int[kinds.Length];
            var distance = new int[kinds.Length]; var queue = new int[kinds.Length];
            int head = 0, tail = 0, water = 0;
            for (int i = 0; i < kinds.Length; i++)
            {
                if (kinds[i] == WaterKind.None) continue;
                water++;
                int x = i % Columns, z = i / Columns;
                if ((x > 0 && kinds[i - 1] == WaterKind.None) || (x + 1 < Columns && kinds[i + 1] == WaterKind.None)
                    || (z > 0 && kinds[i - Columns] == WaterKind.None) || (z + 1 < Rows && kinds[i + Columns] == WaterKind.None))
                { distance[i] = 1; queue[tail++] = i; }
            }
            WaterCellCount = water;
            while (head < tail)
            {
                int i = queue[head++];
                for (int direction = 0; direction < 4; direction++)
                {
                    int next = Neighbor(i, direction);
                    if (next < 0 || kinds[next] == WaterKind.None || distance[next] != 0) continue;
                    distance[next] = distance[i] + 1; queue[tail++] = next;
                }
            }
            int region = 0;
            for (int i = 0; i < kinds.Length; i++)
            {
                if (kinds[i] == WaterKind.None) continue;
                int d = Math.Max(1, distance[i]);
                depths[i] = kinds[i] == WaterKind.Sea ? Math.Min(MaximumDepth, 500 + d * 500)
                    : kinds[i] == WaterKind.Lake ? Math.Min(3500, 500 + d * 450) : Math.Min(2000, 400 + d * 350);
                if (regions[i] != 0) continue;
                region++; head = 0; tail = 0; regions[i] = region; queue[tail++] = i;
                while (head < tail)
                {
                    int current = queue[head++];
                    for (int direction = 0; direction < 4; direction++)
                    {
                        int next = Neighbor(current, direction);
                        if (next < 0 || kinds[next] == WaterKind.None || regions[next] != 0) continue;
                        regions[next] = region; queue[tail++] = next;
                    }
                }
            }
            RegionCount = region;
        }

        /// <summary>Return one cardinal neighbor, or -1 at the world boundary, without allocating an iterator.</summary>
        private int Neighbor(int i, int direction)
        {
            switch (direction)
            {
                case 0: return i % Columns > 0 ? i - 1 : -1;
                case 1: return i % Columns + 1 < Columns ? i + 1 : -1;
                case 2: return i >= Columns ? i - Columns : -1;
                default: return i < kinds.Length - Columns ? i + Columns : -1;
            }
        }

        /// <summary>Finalize shore eligibility after the owning generator has reclassified carved land slopes.</summary>
        internal void CompleteLandMask(bool[] blocked) => Array.Copy(blocked, landBlocked, landBlocked.Length);

        /// <summary>Validate a cell index instead of silently clamping it.</summary>
        private int Index(int x, int z)
        {
            if (x < 0 || x >= Columns || z < 0 || z >= Rows) throw new ArgumentOutOfRangeException();
            return z * Columns + x;
        }

        /// <summary>Return the water category, or None for dry ground.</summary>
        public WaterKind KindAt(int x, int z) => kinds[Index(x, z)];
        /// <summary>Return the logical cell depth in millimeters, or zero on land.</summary>
        public int DepthAt(int x, int z) => depths[Index(x, z)];
        /// <summary>Return a stable positive water component ID, or zero on land.</summary>
        public int RegionAt(int x, int z) => regions[Index(x, z)];
        /// <summary>Check whether a water cell admits a vessel of the specified draft.</summary>
        public bool IsNavigable(int x, int z, int draft = DefaultDraft)
        {
            if (draft <= 0) throw new ArgumentOutOfRangeException(nameof(draft));
            return DepthAt(x, z) >= draft;
        }

        /// <summary>Create an independent navigation mask for a given draft; no land traversal is allowed.</summary>
        public NavigationGrid CreateNavigation(int draft = DefaultDraft)
        {
            if (draft <= 0) throw new ArgumentOutOfRangeException(nameof(draft));
            var mask = new bool[kinds.Length];
            for (int i = 0; i < mask.Length; i++) mask[i] = depths[i] < draft;
            return new NavigationGrid(mask, world);
        }

        /// <summary>Find dry walkable cells bordering water of sufficient draft; candidates only, not validated ports.</summary>
        public IEnumerable<Position> ShoreSites(int draft = DefaultDraft)
        {
            if (draft <= 0) throw new ArgumentOutOfRangeException(nameof(draft));
            for (int i = 0; i < kinds.Length; i++)
            {
                if (landBlocked[i]) continue;
                for (int direction = 0; direction < 4; direction++)
                {
                    int next = Neighbor(i, direction);
                    if (next >= 0 && depths[next] >= draft) { yield return Center(i % Columns, i / Columns); break; }
                }
            }
        }

        /// <summary>Enumerate short cardinal river crossings with dry walkable banks, once per direction.</summary>
        public IEnumerable<WaterCrossing> RiverCrossings(int maximumWaterCells = 3)
        {
            if (maximumWaterCells < 1 || maximumWaterCells > 16) throw new ArgumentOutOfRangeException(nameof(maximumWaterCells));
            for (int z = 0; z < Rows; z++)
                for (int x = 0; x < Columns; x++)
                {
                    if (landBlocked[z * Columns + x]) continue;
                    for (int axis = 0; axis < 2; axis++)
                    {
                        int dx = axis == 0 ? 1 : 0, dz = axis == 1 ? 1 : 0;
                        int count = 0, nx = x + dx, nz = z + dz;
                        while (nx < Columns && nz < Rows && count < maximumWaterCells && kinds[nz * Columns + nx] == WaterKind.River)
                        { count++; nx += dx; nz += dz; }
                        if (count > 0 && nx < Columns && nz < Rows && !landBlocked[nz * Columns + nx])
                            yield return new WaterCrossing(Center(x, z), Center(nx, nz), count);
                    }
                }
        }

        /// <summary>Convert a cell to its centered integer world position.</summary>
        private Position Center(int x, int z) => new Position(x * ProceduralTerrain.Step - world.HalfWidth + ProceduralTerrain.Step / 2,
            z * ProceduralTerrain.Step - world.HalfDepth + ProceduralTerrain.Step / 2);

        /// <summary>Generate a seeded inland lake and a connected meandering outlet within one quadrant.</summary>
        internal static void GenerateInland(WaterKind[] target, int columns, int rows, int seed, bool varied=false)
        {
            if (varied)
            {
                GeneratePlannedBasin(target,columns,rows,seed);
                return;
            }
            int cx = columns * 4 / 5, cz = rows * 4 / 5;
            int rx = Math.Max(3, columns / 11), rz = Math.Max(2, rows / 11);
            bool flipX = (seed & 1) != 0, flipZ = (seed & 2) != 0;
            void Set(int x, int z, WaterKind kind)
            {
                if (flipX) x = columns - 1 - x;
                if (flipZ) z = rows - 1 - z;
                int i = z * columns + x;
                if (target[i] != WaterKind.Lake) target[i] = kind;
            }
            for (int z = cz - rz; z <= cz + rz; z++)
                for (int x = cx - rx; x <= cx + rx; x++)
                {
                    long dx = x - cx, dz = z - cz;
                    if (dx * dx * rz * rz + dz * dz * rx * rx <= (long)rx * rx * rz * rz) Set(x, z, WaterKind.Lake);
                }
            int previous = cz, halfWidth = Math.Min(2, columns / 96);
            for (int x = cx; x < columns; x++)
            {
                int next = cz + ProceduralTerrain.Noise(x * 1000, 0, 6000, seed ^ 7411) * Math.Max(2, rz / 2) / 1000;
                // Fill vertical connectors as well as the next column, so the river is cardinal-connected.
                for (int z = Math.Max(0,Math.Min(previous, next) - halfWidth); z <= Math.Min(rows-1,Math.Max(previous, next) + halfWidth); z++)
                    Set(x, z, WaterKind.River);
                previous = next;
            }
        }
        /// <summary>Carve a connected asymmetric lake and outlet towards a seeded map edge.</summary>
        private static void GeneratePlannedBasin(WaterKind[] target,int columns,int rows,int seed)
        {
            // Operate in a local basin coordinate system so all four outlet directions are possible.
            bool transpose=(seed&4)!=0;
            int width=transpose?rows:columns, height=transpose?columns:rows;
            int cx=width*3/4, cz=height*(62+((seed>>8)&15))/100;
            int rx=Math.Max(3,width/11), rz=Math.Max(2,height/10);
            void Set(int u,int v,WaterKind kind)
            {
                if ((seed&1)!=0) u=width-1-u;
                if ((seed&2)!=0) v=height-1-v;
                int index=transpose?u*columns+v:v*columns+u;
                if (target[index]!=WaterKind.Lake) target[index]=kind;
            }
            for (int v=cz-rz;v<=cz+rz;v++) for (int u=cx-rx;u<=cx+rx;u++)
            {
                long du=u-cx,dv=v-cz;
                if (du*du*rz*rz+dv*dv*rx*rx<=(long)rx*rx*rz*rz)
                    Set(u,v,WaterKind.Lake);
            }
            int previous=cz, half=Math.Min(2,width/100);
            for (int u=cx;u<width;u++)
            {
                int next=cz+ProceduralTerrain.Noise(u*1000,0,11000,seed^7411)*Math.Max(2,rz/2)/1000;
                for (int v=Math.Max(0,Math.Min(previous,next)-half);
                    v<=Math.Min(height-1,Math.Max(previous,next)+half);v++)
                    Set(u,v,WaterKind.River);
                previous=next;
            }
        }
    }
}
