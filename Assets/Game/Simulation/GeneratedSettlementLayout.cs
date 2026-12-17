using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    /// <summary>Independent modular town geometry in the procedural navigation lattice.
    /// No authored map coordinates or original settlement templates are used.</summary>
    public static class GeneratedSettlementLayout
    {
        public const int Version = 2;
        public const int TownPadCells = 11, VillagePadCells = 5;
        public const int WallRadiusCells = 9, GateSpanCells = 3;
        public const int TownMaximumRise = 3000, VillageMaximumRise = 1800;
        private const int Step = ProceduralTerrain.Step;

        public readonly struct Piece
        {
            public readonly ClassicStructureKind Kind;
            public readonly Position Position;
            public readonly int Span;
            public readonly bool AlongZ;

            internal Piece(ClassicStructureKind kind, Position position, int span, bool alongZ)
            { Kind = kind; Position = position; Span = span; AlongZ = alongZ; }
        }

        public static int PadCells(SettlementKind kind) => Match.IsTownHall(kind) ? TownPadCells : VillagePadCells;
        public static int MaximumRise(SettlementKind kind) => Match.IsTownHall(kind) ? TownMaximumRise : VillageMaximumRise;

        /// <summary>Reserve complete non-overlapping square pads and a dry exterior aisle.</summary>
        public static bool Separated(Position a, SettlementKind ak, Position b, SettlementKind bk)
        {
            int separation = (PadCells(ak) + PadCells(bk) + 2) * Step;
            return Math.Abs(a.X - b.X) >= separation || Math.Abs(a.Z - b.Z) >= separation;
        }

        public static bool WithinPad(Position center, SettlementKind kind, Position point, int extraCells = 0)
        {
            int radius = (PadCells(kind) + extraCells) * Step;
            return Math.Abs(point.X - center.X) <= radius && Math.Abs(point.Z - center.Z) <= radius;
        }

        /// <summary>Five services around a central court, with distinct civic orientations.
        /// The cross-shaped access avenues and southern muster area remain unobstructed.</summary>
        public static Position ServicePosition(Position center, int service, int variant)
        {
            // Reserve the large arena in its own quadrant, away from the civic centre.
            int x, z;
            switch (service)
            {
                case 0: x = -11000; z = -9000; break;
                case 1: x = 11000; z = -9000; break;
                case 2: x = -11000; z = 9000; break;
                case 3: x = 10000; z = 10000; break;
                case 4: x = 0; z = -12000; break;
                default: throw new ArgumentOutOfRangeException(nameof(service));
            }
            if ((variant & 1) != 0) x = -x;
            // Keep the southern muster area free; swap the lateral service pairs instead.
            if ((variant & 2) != 0 && service < 2) x = -x;
            return new Position(center.X + x, center.Z + z);
        }

        /// <summary>Nine unique muster cells between the civic center and the southern gate.</summary>
        public static Position StartingPosition(Position center, int index)
        {
            if ((uint)index >= Match.StartingUnitsPerFaction) throw new ArgumentOutOfRangeException(nameof(index));
            return new Position(center.X + (index % 3 - 1) * Step, center.Z + (4 + index / 3) * Step);
        }

        /// <summary>Generate a continuous four-sided defensive circuit. Every panel owns a
        /// disjoint set of lattice cells; the four gate openings are three cells wide.</summary>
        public static IEnumerable<Piece> Fortifications(Position center)
        {
            int radius = WallRadiusCells;
            for (int z = -radius; z <= radius; z += 2 * radius)
                for (int x = -radius; x <= radius; x += 2 * radius)
                    yield return new Piece(ClassicStructureKind.Tower, new Position(center.X + x * Step, center.Z + z * Step), 1, false);
            for (int side = 0; side < 4; side++)
            {
                bool alongZ = side >= 2;
                int fixedCell = (side & 1) == 0 ? -radius : radius;
                // Two short panels and a connecting tower on either side of the central gate.
                int offset = -radius + 1;
                while (offset < radius)
                {
                    bool gate = offset == -1, tower = offset == -4 || offset == 4;
                    int span = gate ? GateSpanCells : tower ? 1 : 2;
                    int moving = offset * Step + (span - 1) * Step / 2;
                    Position position = alongZ ? new Position(center.X + fixedCell * Step, center.Z + moving)
                        : new Position(center.X + moving, center.Z + fixedCell * Step);
                    yield return new Piece(gate ? ClassicStructureKind.Gate : tower ? ClassicStructureKind.Tower : ClassicStructureKind.Wall, position, span, alongZ);
                    offset += span;
                }
            }
        }

        /// <summary>Return side-house anchors for optional local presentation; no separate economy.</summary>
        public static Position VillageHousePosition(Position center, int index, int variant)
        {
            if ((uint)index >= 4) throw new ArgumentOutOfRangeException(nameof(index));
            int x = (index & 1) == 0 ? -8000 : 8000;
            int z = index < 2 ? -6000 : 8000;
            if ((variant & 1) != 0) z = -z;
            if ((variant & 2) != 0) { int swap = x; x = z; z = swap; }
            return new Position(center.X + x, center.Z + z);
        }

        /// <summary>Enumerate the exact row-major cells claimed by a wall, gate or tower.</summary>
        internal static int[] Footprint(WorldLayout world, int cellSize, Position anchor, int span, bool alongZ)
        {
            int width = world.Columns(cellSize), height = world.Rows(cellSize);
            int x = world.XCell(anchor.X, cellSize), z = world.ZCell(anchor.Z, cellSize);
            var cells = new int[span];
            for (int i = 0; i < span; i++)
            {
                int offset = i - span / 2;
                int cx = x + (alongZ ? 0 : offset), cz = z + (alongZ ? offset : 0);
                if ((uint)cx >= width || (uint)cz >= height) throw new InvalidOperationException("Generated fortification leaves its reserved pad.");
                cells[i] = cz * width + cx;
            }
            return cells;
        }
    }
}
