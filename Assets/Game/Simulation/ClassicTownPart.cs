using System;

namespace Aoc.Simulation
{
    /// <summary>Source anchors stay at full precision. Only navigation uses discrete cells.</summary>
    internal sealed class ClassicTownPart
    {
        internal readonly string Name;
        internal readonly int X, Y, DoorX, DoorZ;
        private readonly int[] offsets;
        internal int Count => offsets.Length / 2;

        internal ClassicTownPart(string name, int x, int y, int doorX, int doorZ, params int[] cells)
        {
            Name = name;
            X = x;
            Y = y;
            DoorX = doorX;
            DoorZ = doorZ;
            offsets = cells;
        }

        internal static int Code(int variant, int index) => 1 + (variant & 3) * 64 + index;
        internal static ClassicTownPart Get(int code) => ClassicTownData.Towns[(code - 1) / 64][(code - 1) % 64];

        internal static Position Project(Position hall, int x, int y) =>
            new Position(hall.X + (x - y) * ClassicTownData.Scale, hall.Z - (x + y) * ClassicTownData.Scale);

        internal Position Anchor(Position hall) => Project(hall, X, Y);

        internal int[] Cells(WorldLayout world, Position hall)
        {
            const int step = NavigationGrid.CellSize;
            int w = world.Columns(step), h = world.Rows(step);
            int x = world.XCell(hall.X, step), z = world.ZCell(hall.Z, step);
            var result = new int[Count];
            for (int i = 0; i < result.Length; i++)
            {
                int u = x + offsets[i * 2], v = z + offsets[i * 2 + 1];
                if ((uint)u >= w || (uint)v >= h) throw new MapGenerationException("Town outside reserved area.");
                result[i] = v * w + u;
            }
            return result;
        }
    }
}
