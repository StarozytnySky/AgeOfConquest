using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    /// <summary>Formation identities observed in the original FORMATIONS.XML.</summary>
    public enum HeroFormation { HorseWings, Line, Block, RangedWings }

    /// <summary>Stable-ID squad membership. Each soldier belongs to at most one living commander.</summary>
    internal sealed class HeroSquadRoster
    {
        internal sealed class Squad
        {
            public readonly List<int> Members = new List<int>();
            public HeroFormation Formation = HeroFormation.HorseWings;
        }

        private readonly Dictionary<int, Squad> squads = new Dictionary<int, Squad>();
        private readonly Dictionary<int, int> commanders = new Dictionary<int, int>();

        /// <summary>Read a commander's roster without allocating one for an unassigned hero.</summary>
        public Squad Find(int hero) => squads.TryGetValue(hero, out Squad squad) ? squad : null;

        /// <summary>Resolve the unique commander, or -1 for an independent unit.</summary>
        public int Commander(int member) => commanders.TryGetValue(member, out int hero) ? hero : -1;

        /// <summary>Allocate squad state only when a command actually needs it.</summary>
        private Squad Ensure(int hero)
        {
            if (!squads.TryGetValue(hero, out Squad squad)) squads.Add(hero, squad = new Squad());
            return squad;
        }

        /// <summary>Attach or transfer a member atomically; a full destination never detaches it.</summary>
        public bool Attach(int hero, int member, int capacity)
        {
            if (hero == member || capacity <= 0 || Commander(member) == hero) return false;
            var squad = Find(hero);
            if (squad != null && squad.Members.Count >= capacity) return false;
            Detach(member);
            squad = Ensure(hero);
            squad.Members.Insert(~squad.Members.BinarySearch(member), member);
            commanders.Add(member, hero);
            return true;
        }

        /// <summary>Remove one membership without changing the unit's stable identity.</summary>
        public bool Detach(int member)
        {
            if (!commanders.TryGetValue(member, out int hero)) return false;
            var squad = squads[hero];
            squad.Members.RemoveAt(squad.Members.BinarySearch(member));
            commanders.Remove(member);
            return true;
        }

        /// <summary>Store a formation independently for each commander.</summary>
        public void SetFormation(int hero, HeroFormation formation) => Ensure(hero).Formation = formation;

        /// <summary>Retire all links associated with a dead commander or soldier.</summary>
        public void Retire(int id)
        {
            Detach(id);
            if (!squads.TryGetValue(id, out Squad squad)) return;
            foreach (int member in squad.Members) commanders.Remove(member);
            squads.Remove(id);
        }

        /// <summary>Release match-owned state.</summary>
        public void Clear() { squads.Clear(); commanders.Clear(); }
    }

    /// <summary>Reference-inspired, integer formation placement; exact CK spacing is uncalibrated.</summary>
    internal static class HeroFormationGeometry
    {
        private const int LegacyRadius = 700;
        private const int LegacyClearance = 350;

        /// <summary>Convert the inherited formation radius using the current world's scale.</summary>
        internal static int FormationRadius(UnitState unit, bool authored) =>
            unit.ClassId == ClassicUnitClass.Legacy ? LegacyRadius :
                ClassicUnitCatalog.ReferenceDistance(ClassicUnitCatalog.FormationRadiusReference(unit.ClassId), authored);

        /// <summary>Use the actual physical radius for terrain clearance, not the larger formation radius.</summary>
        private static int Clearance(UnitState unit, bool authored) =>
            unit.ClassId == ClassicUnitClass.Legacy ? LegacyClearance :
                ClassicUnitCatalog.ReferenceDistance(ClassicUnitCatalog.Get(unit.ClassId).Radius, authored);

        /// <summary>Only exchange slots with compatible roles and identical spacing and clearance requirements.</summary>
        internal static int SlotRole(UnitState unit, HeroFormation formation, bool authored) =>
            ((Role(unit, formation) * 2 + (unit.ClassId != ClassicUnitClass.Legacy && ClassicCombat.CanAttack(unit.ClassId) ? 1 : 0)) * 2048 +
                FormationRadius(unit, authored)) * 2048 + Clearance(unit, authored);

        /// <summary>Classify support and wing units before generic front-line roles.</summary>
        internal static int Role(UnitState unit, HeroFormation formation)
        {
            if (unit.ClassId == ClassicUnitClass.GDruid || unit.ClassId == ClassicUnitClass.RPriest || unit.ClassId == ClassicUnitClass.Peasant) return 2;
            // Original TeutonArcher inherits Ranged, despite the cavalry visual archetype.
            bool mountedRanged = unit.ClassId == ClassicUnitClass.TeutonArcher;
            if ((formation == HeroFormation.HorseWings && unit.Kind == UnitKind.Cavalry && !mountedRanged) ||
                (formation == HeroFormation.RangedWings && (unit.Kind == UnitKind.Archer || mountedRanged))) return 1;
            return formation == HeroFormation.Block ? 2 : 0;
        }

        internal const int HeadingScale = 16384;

        /// <summary>Return a fixed-point unit heading, retaining precision for short steps.</summary>
        internal static Position Heading(Position from, Position to)
        {
            long x = (long)to.X - from.X, z = (long)to.Z - from.Z;
            if (Math.Abs(x) <= int.MaxValue / 1024 && Math.Abs(z) <= int.MaxValue / 1024)
            { x *= 1024; z *= 1024; }
            long length = MovementKernel.LengthCeiling(x, z);
            return length == 0 ? new Position(0, HeadingScale) :
                new Position((int)(x * HeadingScale / length), (int)(z * HeadingScale / length));
        }

        /// <summary>Rotate toward the actual route direction by at most about 11.25 degrees per tick.
        /// This candidate angular rate is not a measured native engine constant.</summary>
        internal static Position TurnHeading(Position current, Position desired)
        {
            const int cosine = 16069, sine = 3196;
            long dot = (long)current.X * desired.X + (long)current.Z * desired.Z;
            if (dot >= (long)HeadingScale * cosine) return desired;
            long cross = (long)current.Z * desired.X - (long)current.X * desired.Z;
            int side = cross >= 0 ? 1 : -1;
            var rotated = new Position(
                (int)(((long)current.X * cosine + (long)current.Z * side * sine) / HeadingScale),
                (int)(((long)current.Z * cosine - (long)current.X * side * sine) / HeadingScale));
            return Heading(default, rotated);
        }

        /// <summary>Rotate the final world-space slot offset from its order heading into its live march heading.</summary>
        internal static Position RotateOffset(Position offset, Position reference, Position heading)
        {
            if (reference.Equals(heading)) return offset;
            long dot = (long)reference.X * heading.X + (long)reference.Z * heading.Z;
            long cross = (long)reference.Z * heading.X - (long)reference.X * heading.Z;
            long denominator = (long)HeadingScale * HeadingScale;
            return new Position((int)((offset.X * dot + offset.Z * cross) / denominator),
                (int)((offset.Z * dot - offset.X * cross) / denominator));
        }

        /// <summary>Choose unique walkable slots for hero and members, facing the order destination.
        /// The returned positions correspond to the input order; blocked slots use a local lattice fallback.</summary>
        public static Position?[] Place(WorldLayout world, NavigationGrid navigation, Position from, Position center,
            IReadOnlyList<UnitState> members, HeroFormation formation, bool authored = false, bool compact = false)
        {
            var result = new Position?[members.Count + 1];
            var used = new List<(Position Point, int Radius)>(members.Count + 1);
            // The source exposes radii but not its native slot solver. Use the sum of
            // radii as a candidate minimum center distance and keep role-based rows.
            var commander = new UnitState { ClassId = ClassicUnitClass.Hero, Kind = UnitKind.Hero };
            int heroRadius = compact ? Clearance(commander, authored) : FormationRadius(commander, authored);
            var roleRadii = new int[3];
            int fallbackSpacing = LegacyRadius * 2;
            foreach (UnitState member in members)
            {
                int radius = compact ? Clearance(member, authored) : FormationRadius(member, authored);
                int role = Role(member, formation);
                roleRadii[role] = Math.Max(roleRadii[role], radius);
                fallbackSpacing = Math.Min(fallbackSpacing, radius * 2);
            }
            const int directionScale = HeadingScale;
            Position heading = Heading(from, center);
            int fx = heading.X, fz = heading.Z;
            // A small rounding margin protects minimum pairwise formation separation.
            int rotationScale = fx != 0 && fz != 0 ? directionScale - 48 : directionScale;
            center = world.Clamp(center);
            List<Position> fallback = null;
            Position fallbackCenter = center;
            int anchorRegion = navigation == null ? -1 : navigation.PhysicalRegion(center);
            result[0] = Reserve(center, heroRadius, Clearance(commander, authored));
            if (!result[0].HasValue) return result;
            center = result[0].Value;
            if (navigation != null) anchorRegion = navigation.PhysicalRegion(center);
            int front = 0, wings = 0, core = 0;
            for (int i = 0; i < members.Count; i++)
            {
                int x, z;
                int role = Role(members[i], formation);
                int radius = compact ? Clearance(members[i], authored) : FormationRadius(members[i], authored);
                int rowRadius = roleRadii[role];
                int spacing = rowRadius * 2 + 4; // fixed-point rotation rounding margin
                int anchorGap = heroRadius + rowRadius + 4;
                switch (role)
                {
                    case 0:
                        int width = Math.Max(formation == HeroFormation.Line ? 6 : 3, (members.Count + 4) / 5);
                        x = (front % width * 2 - width + 1) * spacing / 2;
                        // Extra rows extend forward, never cross the hero or rear support.
                        z = anchorGap + front / width * spacing;
                        front++;
                        break;
                    case 1:
                        x = (wings % 2 == 0 ? -1 : 1) * (3 + wings / 6) * spacing;
                        z = (1 - wings / 2 % 3) * spacing;
                        wings++;
                        break;
                    default:
                        if (formation == HeroFormation.Block)
                        {
                            // Surround the hero in expanding square rings.
                            int ring = 1, index = core;
                            while (index >= ring * 8) { index -= ring * 8; ring++; }
                            int side = ring * 2;
                            if (index < side) { x = -ring + index; z = -ring; }
                            else if (index < side * 2) { x = ring; z = -ring + index - side; }
                            else if (index < side * 3) { x = ring - (index - side * 2); z = ring; }
                            else { x = -ring; z = ring - (index - side * 3); }
                            int pitch = Math.Max(spacing, anchorGap);
                            x *= pitch; z *= pitch;
                        }
                        else { x = (core % 3 - 1) * spacing; z = -anchorGap - core / 3 * spacing; }
                        core++;
                        break;
                }
                result[i + 1] = Reserve(new Position(center.X + (int)(((long)x * fz + (long)z * fx) / rotationScale),
                    center.Z + (int)((-(long)x * fx + (long)z * fz) / rotationScale)), radius, Clearance(members[i], authored));
            }
            return result;

            Position? Reserve(Position requested, int radius, int clearance)
            {
                if (Fits(requested, radius, clearance)) { used.Add((requested, radius)); return requested; }
                // Do not scan the whole map for an obstructed squad destination.
                if (fallback == null)
                {
                    fallback = new List<Position>();
                    for (int z = -12; z <= 12; z++)
                        for (int x = -12; x <= 12; x++)
                        {
                            var candidate = new Position(fallbackCenter.X + x * fallbackSpacing, fallbackCenter.Z + z * fallbackSpacing);
                            // Clearance varies by member; cache coordinates, not clearance results.
                            if (world.Contains(candidate)) fallback.Add(candidate);
                        }
                }
                int best = -1; long distance = long.MaxValue;
                for (int i = 0; i < fallback.Count; i++)
                {
                    var candidate = fallback[i];
                    if (!Fits(candidate, radius, clearance)) continue;
                    long d = requested.DistanceSquared(candidate);
                    if (d < distance) { distance = d; best = i; }
                }
                if (best < 0) return null;
                used.Add((fallback[best], radius)); return fallback[best];
            }

            bool Clear(Position p, int clearance) => Math.Abs((long)p.X) <= world.HalfWidth - clearance &&
                Math.Abs((long)p.Z) <= world.HalfDepth - clearance &&
                (navigation == null || navigation.HasClearance(p, clearance));

            // The final army must not be split by an impassable wall or closed gate.
            // A conditional gate may still be used to reach this shared final region.
            bool InAnchorRegion(Position p) => navigation == null || anchorRegion < 0 ||
                navigation.PhysicalRegion(p) == anchorRegion;

            bool Fits(Position p, int radius, int clearance) => Clear(p, clearance) && InAnchorRegion(p) && Separated(p, radius);

            bool Separated(Position p, int radius)
            {
                // Bounded by the source hero capacity (50), not total army size.
                foreach (var occupied in used)
                {
                    long distance = radius + occupied.Radius;
                    if (p.DistanceSquared(occupied.Point) < distance * distance) return false;
                }
                return true;
            }
        }
    }
}
