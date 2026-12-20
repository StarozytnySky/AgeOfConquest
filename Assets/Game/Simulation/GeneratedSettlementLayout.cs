using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    /// <summary>Independent modular town geometry in the procedural navigation lattice.
    /// The optional Classic mode projects original scenario layouts.</summary>
    public static class GeneratedSettlementLayout
    {
        public const int Version = 13;
        public const int PortClearanceCells = 3, PortSearchRadius = 42000;
        public const int TownPadCells = 11, VillagePadCells = 5;
        public const int WallRadiusCells = 8, GateSpanCells = 3;
        public const int TownMaximumRise = 3000, VillageMaximumRise = 1800;
        private const int Step = ProceduralTerrain.Step;

        public readonly struct Piece
        {
            public readonly ClassicStructureKind Kind;
            public readonly Position Position;
            public readonly int Span;
            public readonly bool AlongZ;
            internal readonly int SourceCode;

            internal int[] Cells(WorldLayout world, Position entrance) =>
                SourceCode == 0 ? Footprint(world, Step, Position, Span, AlongZ) :
                ClassicTownPart.Get(SourceCode).Cells(world, CenterBuildingPosition(entrance));

            internal Piece(ClassicStructureKind kind, Position position, int span, bool alongZ, int sourceCode = 0)
            { SourceCode = sourceCode; Kind = kind; Position = position; Span = span; AlongZ = alongZ; }
        }

        public static int PadCells(SettlementKind kind) => Match.IsTownHall(kind) ? TownPadCells : VillagePadCells;
        public static int MaximumRise(SettlementKind kind) => Match.IsTownHall(kind) ? TownMaximumRise : VillageMaximumRise;

        /// <summary>Reserve complete non-overlapping square pads and a dry exterior aisle.</summary>
        public static bool Separated(Position a, SettlementKind ak, Position b, SettlementKind bk, int extraCells = 0)
        {
            int separation = (PadCells(ak) + PadCells(bk) + 2 + extraCells) * Step;
            return Math.Abs(a.X - b.X) >= separation || Math.Abs(a.Z - b.Z) >= separation;
        }

        public static bool WithinPad(Position center, SettlementKind kind, Position point, int extraCells = 0)
        {
            int radius = (PadCells(kind) + extraCells) * Step;
            return Math.Abs(point.X - center.X) <= radius && Math.Abs(point.Z - center.Z) <= radius;
        }

        /// <summary>Five services around a central court, with distinct civic orientations.
        /// The cross-shaped access avenues and muster area remain unobstructed.</summary>
        public static Position ServicePosition(Position center, int service, int variant, bool classic = false)
        {
            // The camera looks along +X,+Z. Match each fixed facade to its court.
            Position hall = CenterBuildingPosition(center);
            if (classic)
            {
                if ((uint)service >= 5) throw new ArgumentOutOfRangeException(nameof(service));
                return ClassicTownData.Towns[variant & 3][service].Anchor(hall);
            }
            bool roman = (variant & 1) != 0;
            (int x, int z) = service switch
            {
                0 => (-5, 5),
                1 => roman ? (5, 5) : (5, -5),
                2 => (-5, -5),
                3 => roman ? (5, -5) : (5, 5),
                4 => roman ? (0, -5) : (0, 5),
                _ => throw new ArgumentOutOfRangeException(nameof(service))
            };
            return new Position(hall.X + x * Step, hall.Z + z * Step);
        }

        /// <summary>Nine unique muster cells clear of both factions’ doorways.</summary>
        public static Position StartingPosition(Position center, int index)
        {
            if ((uint)index >= Match.StartingUnitsPerFaction) throw new ArgumentOutOfRangeException(nameof(index));
            center = CenterBuildingPosition(center);
            return new Position(center.X + (index % 3 - 5) * Step, center.Z + (index / 3) * Step);
        }

        /// <summary>Generate the selected defensive circuit. Every panel owns a
        /// disjoint set of lattice cells including the four independently operated gates.</summary>
        public static IEnumerable<Piece> Fortifications(Position center, int variant = 0, bool classic = false)
        {
            center = CenterBuildingPosition(center);
            if (classic)
            {
                var parts = ClassicTownData.Towns[variant & 3];
                for (int i = ClassicResearch.ServiceCount; i < parts.Length; i++)
                {
                    var part = parts[i];
                    NativeWorldAssembly.Classify(part.Name, out _, out var kind);
                    yield return new Piece(kind.Value, part.Anchor(center), part.Count, false, ClassicTownPart.Code(variant, i));
                }
                yield break;
            }
            int rx = WallRadiusCells;
            int rz = WallRadiusCells;
            for (int z = -rz; z <= rz; z += 2 * rz)
                for (int x = -rx; x <= rx; x += 2 * rx)
                    yield return new Piece(ClassicStructureKind.Tower, new Position(center.X + x * Step, center.Z + z * Step), 1, false);
            for (int side = 0; side < 4; side++)
            {
                bool alongZ = side >= 2;
                int radius = alongZ ? rz : rx;
                int fixedRadius = alongZ ? rx : rz;
                int fixedCell = (side & 1) == 0 ? -fixedRadius : fixedRadius;
                // Classify each perimeter cell, then merge adjacent wall panels;
                // gate cells are always emitted as one independent three-cell opening.
                int towerOffset=4+((variant>>((side+1)&1))&1);
                ClassicStructureKind KindAt(int offset) =>
                    Math.Abs(offset)<=1?ClassicStructureKind.Gate:
                    Math.Abs(offset)==towerOffset?ClassicStructureKind.Tower:ClassicStructureKind.Wall;
                for (int offset=-radius+1;offset<radius;)
                {
                    var kind=KindAt(offset);
                    int span=1, maximum=kind==ClassicStructureKind.Gate?GateSpanCells:
                        kind==ClassicStructureKind.Wall?2:1;
                    while (span<maximum && offset+span<radius && KindAt(offset+span)==kind) span++;
                    int moving=offset*Step+(span-1)*Step/2;
                    Position position=alongZ?new Position(center.X+fixedCell*Step,center.Z+moving):
                        new Position(center.X+moving,center.Z+fixedCell*Step);
                    yield return new Piece(kind,position,span,alongZ);
                    offset+=span;
                }
            }
        }

        // The extra cells on each diagonal seal the corners against diagonal movement.
        public const int SourceScale = ClassicTownData.Scale;

        /// <summary>Project the center of each 64-unit road texel from the original terrain grid.</summary>
        public static IEnumerable<Position> StreetSamples(Position entrance, int variant)
        {
            var hall = CenterBuildingPosition(entrance);
            var road = ClassicTownData.Roads[variant & 3];
            for (int i = 0; i < road.Length; i += 2)
                yield return ClassicTownPart.Project(hall, road[i], road[i + 1]);
        }

        public static IEnumerable<int> StreetCells(WorldLayout world, Position entrance, int variant)
        {
            if (!world.ClassicTowns) yield break;
            foreach (var p in StreetSamples(entrance, variant))
                yield return world.ZCell(p.Z, Step) * world.Columns(Step) + world.XCell(p.X, Step);
        }

        internal static IEnumerable<int> ServiceCells(WorldLayout world, Position entrance, int variant, int service)
        {
            if (world.ClassicTowns)
                return ClassicTownData.Towns[variant & 3][service].Cells(world, CenterBuildingPosition(entrance));
            return BuildingReservation(world, ServicePosition(entrance, service, variant), ServiceRadiusX(service), ServiceRadiusCells);
        }

        /// <summary>Base procedural envelope radius; larger service types have a wider footprint.</summary>
        public const int ServiceRadiusCells = 1;

        /// <summary>Choose a radial doorway outside the service claim, facing the civic court.
        /// The point is snapped to the same lattice as the physical collision cells.</summary>
        public static Position ServiceEntrance(WorldLayout world, Position center, Position service, int serviceIndex = -1)
        {
            int x = world.XCell(service.X, Step), z = world.ZCell(service.Z, Step);
            Position hall = CenterBuildingPosition(center);
            // Follow the radial line to the first free cell beyond the rectangular claim.
            int dx = Math.Sign(hall.X - service.X), dz = Math.Sign(hall.Z - service.Z);
            int distance = 1 + (dz == 0 ? ServiceRadiusX(serviceIndex) : ServiceRadiusCells);
            if (world.ClassicTowns)
            {
                foreach (var plan in ClassicTownData.Towns)
                    for (int i = 0; i < ClassicResearch.ServiceCount; i++)
                    {
                        var part = plan[i];
                        if ((serviceIndex < 0 || serviceIndex == i) && part.Anchor(hall).Equals(service))
                            return new Position(hall.X + part.DoorX * Step, hall.Z + part.DoorZ * Step);
                    }
                throw new ArgumentException("Unknown service anchor.", nameof(service));
            }
            else
            {
                if (serviceIndex==0) distance=3;
                x += dx * distance;
                z += dz * distance;
            }
            return new Position(x * Step - world.HalfWidth + Step / 2, z * Step - world.HalfDepth + Step / 2);
        }

        /// <summary>Heavy production and assembly buildings use a wider original ground envelope.</summary>
        public static int ServiceRadiusX(int service) => service == 0 || service == 3 ? 2 : ServiceRadiusCells;

        /// <summary>The settlement coordinate remains its public doorway and road endpoint.
        /// The actual main building is one envelope north of this point.</summary>
        public static Position CenterBuildingPosition(Position entrance) =>
            new Position(entrance.X, entrance.Z - 2 * Step);

        /// <summary>Exact main-building and village-wing cells owned by the central structure.</summary>
        internal static IEnumerable<int> CenterFootprint(WorldLayout world, Position entrance, SettlementKind kind, int site)
        {
            if (kind == SettlementKind.Shipyard) yield break;
            foreach (int cell in BuildingReservation(world, CenterBuildingPosition(entrance),
                Match.IsTownHall(kind) ? 2 : 1, 1)) yield return cell;
            if (kind == SettlementKind.Village)
                for (int wing=0;wing<4;wing++)
                    foreach (int cell in BuildingReservation(world,VillageHousePosition(entrance,wing,site,world.ClassicTowns),1))
                        yield return cell;
        }

        public const int VillageScale = 12;
        public static string VillageHouseClass(int site, int wing) => ClassicTownData.Villages[site & 1][wing].Name;

        /// <summary>Return side-house anchors for optional local presentation; no separate economy.</summary>
        public static Position VillageHousePosition(Position center, int index, int variant, bool classic = false)
        {
            if ((uint)index >= 4) throw new ArgumentOutOfRangeException(nameof(index));
            if (classic)
            {
                var house = ClassicTownData.Villages[variant & 1][index];
                Position hall = CenterBuildingPosition(center);
                return new Position(hall.X + (house.X - house.Y) * VillageScale,
                    hall.Z - (house.X + house.Y) * VillageScale);
            }
            int x = (index & 1) == 0 ? -8000 : 8000;
            int z = index < 2 ? -6000 : 8000;
            if ((variant & 1) != 0) z = -z;
            if ((variant & 2) != 0) { int swap = x; x = z; z = swap; }
            return new Position(center.X + x, center.Z + z);
        }

        /// <summary>Conservative, original planning envelopes, not measured sprite bounds.
        /// Civic services, the main building and each village wing reserve their physical cells.
        /// The logical settlement doorway remains an unclaimed road endpoint.</summary>
        internal static IEnumerable<int> BuildingReservation(WorldLayout world, Position center, int radius) =>
            BuildingReservation(world, center, radius, radius);

        internal static IEnumerable<int> BuildingReservation(WorldLayout world, Position center, int radiusX, int radiusZ)
        {
            int w = world.Columns(Step), h = world.Rows(Step);
            int x = world.XCell(center.X, Step), z = world.ZCell(center.Z, Step);
            for (int dz = -radiusZ; dz <= radiusZ; dz++)
                for (int dx = -radiusX; dx <= radiusX; dx++)
                {
                    if ((uint)(x + dx) >= w || (uint)(z + dz) >= h)
                        throw new MapGenerationException("Building reservation leaves the world.");
                    yield return (z + dz) * w + x + dx;
                }
        }

        /// <summary>Reserve only the active source court. Combining alternative buildings can seal open gates.</summary>
        internal static IEnumerable<int> RoadReservations(WorldLayout world, SettlementSite site)
        {
            foreach (int cell in CenterFootprint(world,site.Position,site.Kind,site.Id)) yield return cell;
            if (Match.IsTownHall(site.Kind))
            {
                foreach (var piece in Fortifications(site.Position,world.ClassicTowns ? world.TownVariant(site) : site.Id,world.ClassicTowns))
                    if (piece.Kind != ClassicStructureKind.Gate)
                        foreach (int cell in piece.Cells(world, site.Position))
                            yield return cell;
                int first = world.ClassicTowns ? world.TownVariant(site) : 0;
                int limit = world.ClassicTowns ? first + 1 : 2;
                for (int variant = first; variant < limit; variant++)
                    for (int service = 0; service < ClassicResearch.ServiceCount; service++)
                        foreach (int cell in ServiceCells(world, site.Position, variant, service))
                            yield return cell;
            }
        }

        /// <summary>Shared clearance for a planned dock outside every existing settlement pad.</summary>
        internal static bool PortClear(Position point, WorldSettlements sites)
        {
            for (int i = 0; i < sites.Count; i++)
            {
                var other = sites.At(i);
                if (WithinPad(other.Position, other.Kind, point, PortClearanceCells)) return false;
            }
            return true;
        }

        /// <summary>Water proximity must extend beyond the entire reserved town pad.</summary>
        internal static int WaterSearchCells(SettlementKind kind, bool planned) =>
            planned && Match.IsTownHall(kind) ? PortSearchRadius / Step : 8;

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
