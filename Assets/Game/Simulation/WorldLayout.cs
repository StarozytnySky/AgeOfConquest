using System;

namespace Aoc.Simulation
{
    // Prototype is an immutable value object, independent of any match or Unity play session.
    // Do not introduce Unity.Scripting into the engine-free simulation assembly.
#pragma warning disable UAL0010, UAL0013
    /// <summary>Immutable centered rectangular world, measured in integer simulation millimeters.</summary>
    public sealed class WorldLayout
    {
        public const int ChunkSize = 32000;
        public const int MaximumHalfExtent = 384000;
        public static WorldLayout Prototype { get; } = new WorldLayout(48000, 32000);
        public bool ClassicTowns { get; }
        private readonly uint romanHomes;

        public int TownVariant(SettlementSite site)
        {
            int style = site.HomeFaction < 0 ? site.Id & 1 : (int)((romanHomes >> site.HomeFaction) & 1u);
            return style | (site.Id & 2);
        }

        public int HalfWidth { get; }
        public int HalfDepth { get; }
        public int ChunkColumns { get; }
        public int ChunkRows { get; }
        public int ChunkCount => ChunkColumns * ChunkRows;

        /// <summary>Require navigation-aligned extents within the bounded prototype memory envelope.</summary>
        public WorldLayout(int halfWidth, int halfDepth) : this(halfWidth,halfDepth,false,null) { }

        private WorldLayout(int halfWidth,int halfDepth,bool classicTowns,ClassicMatchOptions options)
        {
            ClassicTowns = classicTowns;
            if (classicTowns)
                for (int i=0;i<(options?.PlayerCount ?? 2);i++)
                    if ((options?.NationAt(i) ?? ClassicUnitCatalog.NationForFaction(i)) == Civilization.Roman)
                        romanHomes |= 1u << i;
            if (halfWidth < 48000 || halfWidth > MaximumHalfExtent || halfWidth % 2000 != 0)
                throw new ArgumentOutOfRangeException(nameof(halfWidth));
            if (halfDepth < 32000 || halfDepth > MaximumHalfExtent || halfDepth % 2000 != 0)
                throw new ArgumentOutOfRangeException(nameof(halfDepth));
            HalfWidth = halfWidth; HalfDepth = halfDepth;
            ChunkColumns = Columns(ChunkSize); ChunkRows = Rows(ChunkSize);
        }

        /// <summary>Create one of the supported world scale presets.</summary>
        public static WorldLayout FromScale(int scale)
        {
            if (scale != 1 && scale != 2 && scale != 4 && scale != 8)
                throw new ArgumentOutOfRangeException(nameof(scale));
            return new WorldLayout(48000 * scale, 32000 * scale);
        }

        /// <summary>Random skirmishes need room for complete fortresses; leave the legacy
        /// small prototype and benchmark world dimensions unchanged.</summary>
        public static WorldLayout ForSkirmishScale(int scale,bool classicTowns,ClassicMatchOptions options = null)
        {
            var preset=ForSkirmishScale(scale);
            return classicTowns ? new WorldLayout(preset.HalfWidth,preset.HalfDepth,true,options) : preset;
        }

        public static WorldLayout ForSkirmishScale(int scale) =>
            scale==1?new WorldLayout(96000,64000):scale==2?new WorldLayout(144000,96000):
            scale==4?new WorldLayout(256000,172000):
            scale==8?new WorldLayout(384000,320000):FromScale(scale);

        /// <summary>Select a stress world large enough for distinct formation positions.</summary>
        public static WorldLayout ForBenchmark(int count) => FromScale(count <= 5000 ? 1 : count <= 10000 ? 2 : 4);

        /// <summary>Count cells covering the full width, including a partial final cell.</summary>
        public int Columns(int size) => CellCount(HalfWidth, size);
        /// <summary>Count cells covering the full depth, including a partial final cell.</summary>
        public int Rows(int size) => CellCount(HalfDepth, size);
        /// <summary>Compute a positive cell count with ceiling division.</summary>
        private static int CellCount(int half, int size)
        {
            if (size <= 0) throw new ArgumentOutOfRangeException(nameof(size));
            return (int)((2L * half + size - 1) / size);
        }
        /// <summary>Map the inclusive outer boundary to the last cell, never to an extra column.</summary>
        public int XCell(long x, int size) => (int)Math.Max(0, Math.Min(Columns(size) - 1, (x + HalfWidth) / size));
        /// <summary>Map the inclusive outer boundary to the last cell, never to an extra row.</summary>
        public int ZCell(long z, int size) => (int)Math.Max(0, Math.Min(Rows(size) - 1, (z + HalfDepth) / size));
        /// <summary>Check inclusive world bounds.</summary>
        public bool Contains(Position p) => p.X >= -HalfWidth && p.X <= HalfWidth && p.Z >= -HalfDepth && p.Z <= HalfDepth;
        /// <summary>Clamp an arbitrary coordinate to the current world, not the legacy prototype.</summary>
        public Position Clamp(Position p) => new Position(Math.Max(-HalfWidth, Math.Min(HalfWidth, p.X)), Math.Max(-HalfDepth, Math.Min(HalfDepth, p.Z)));
        /// <summary>Return the row-major chunk index or -1 outside the map.</summary>
        public int ChunkAt(Position p) => Contains(p) ? Math.Min(ChunkRows - 1, (p.Z + HalfDepth) / ChunkSize) * ChunkColumns + Math.Min(ChunkColumns - 1, (p.X + HalfWidth) / ChunkSize) : -1;
        /// <summary>Get exact chunk extents; edge chunks may be smaller than a full chunk.</summary>
        public void GetChunkBounds(int index, out Position minimum, out Position maximum)
        {
            if (index < 0 || index >= ChunkCount) throw new ArgumentOutOfRangeException(nameof(index));
            int x = -HalfWidth + index % ChunkColumns * ChunkSize;
            int z = -HalfDepth + index / ChunkColumns * ChunkSize;
            minimum = new Position(x, z);
            maximum = new Position(Math.Min(HalfWidth, x + ChunkSize), Math.Min(HalfDepth, z + ChunkSize));
        }
    }
#pragma warning restore UAL0010, UAL0013
}
