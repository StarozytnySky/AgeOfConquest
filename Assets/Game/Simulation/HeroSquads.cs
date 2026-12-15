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
        internal const int Spacing = 1400;
        private const int Radius = 350;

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
            IReadOnlyList<UnitState> members, HeroFormation formation)
        {
            var result = new Position?[members.Count + 1];
            var used = new HashSet<Position>();
            const int directionScale = HeadingScale;
            Position heading = Heading(from, center);
            int fx = heading.X, fz = heading.Z;
            // A small rounding margin prevents rotated adjacent slots from falling below Spacing.
            int rotationScale = fx != 0 && fz != 0 ? directionScale - 48 : directionScale;
            center = world.Clamp(center);
            List<Position> fallback = null;
            Position fallbackCenter = center;
            int anchorRegion = -1;
            result[0] = Reserve(center);
            if (!result[0].HasValue) return result;
            center = result[0].Value;
            if (navigation != null) anchorRegion = navigation.PhysicalRegion(center);
            int front = 0, wings = 0, core = 0;
            for (int i = 0; i < members.Count; i++)
            {
                int x, z;
                switch (Role(members[i], formation))
                {
                    case 0:
                        int width = Math.Max(formation == HeroFormation.Line ? 6 : 3, (members.Count + 4) / 5);
                        x = (front % width * 2 - width + 1) * Spacing / 2;
                        // Extra rows extend forward, never cross the hero or rear support.
                        z = (front / width + 1) * Spacing;
                        front++;
                        break;
                    case 1:
                        x = (wings % 2 == 0 ? -1 : 1) * (3 + wings / 6) * Spacing;
                        z = (1 - wings / 2 % 3) * Spacing;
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
                            x *= Spacing; z *= Spacing;
                        }
                        else { x = (core % 3 - 1) * Spacing; z = -(core / 3 + 1) * Spacing; }
                        core++;
                        break;
                }
                result[i + 1] = Reserve(new Position(center.X + (x * fz + z * fx) / rotationScale,
                    center.Z + (-x * fx + z * fz) / rotationScale));
            }
            return result;

            Position? Reserve(Position requested)
            {
                if (Fits(requested)) { used.Add(requested); return requested; }
                // Do not scan the whole map for an obstructed squad destination.
                if (fallback == null)
                {
                    fallback = new List<Position>();
                    for (int z = -12; z <= 12; z++)
                        for (int x = -12; x <= 12; x++)
                        {
                            var candidate = new Position(fallbackCenter.X + x * Spacing, fallbackCenter.Z + z * Spacing);
                            if (Clear(candidate)) fallback.Add(candidate);
                        }
                }
                int best = -1; long distance = long.MaxValue;
                for (int i = 0; i < fallback.Count; i++)
                {
                    var candidate = fallback[i];
                    if (!InAnchorRegion(candidate) || !Separated(candidate)) continue;
                    long d = requested.DistanceSquared(candidate);
                    if (d < distance) { distance = d; best = i; }
                }
                if (best < 0) return null;
                used.Add(fallback[best]); return fallback[best];
            }

            bool Clear(Position p) => Math.Abs((long)p.X) <= world.HalfWidth - Radius && Math.Abs((long)p.Z) <= world.HalfDepth - Radius &&
                (navigation == null || navigation.HasClearance(p, Radius));

            // The final army must not be split by an impassable wall or closed gate.
            // A conditional gate may still be used to reach this shared final region.
            bool InAnchorRegion(Position p) => navigation == null || anchorRegion < 0 ||
                navigation.PhysicalRegion(p) == anchorRegion;

            bool Fits(Position p) => Clear(p) && InAnchorRegion(p) && Separated(p);

            bool Separated(Position p)
            {
                // Bounded by the source hero capacity (50), not total army size.
                foreach (Position occupied in used)
                    if (p.DistanceSquared(occupied) < (long)Spacing * Spacing) return false;
                return true;
            }
        }
    }
}
