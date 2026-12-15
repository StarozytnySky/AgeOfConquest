using System;

namespace Aoc.Simulation
{
    /// <summary>Deterministic local separation for point agents with a conservative personal radius.
    /// A reusable spatial index tracks old and accepted positions; no physics or random state is used.</summary>
    internal sealed class LocalAvoidance
    {
        private const int Separation = 700;
        private const int Cell = 1000;
        private readonly WorldLayout world;
        private readonly int Columns, Rows;
        private readonly int[] heads, stamps;
        private int epoch;
        private int[] next, previous, cells;
        private Position[] positions;
        private int[] radii;

        /// <summary>Reserve bounded scratch buffers once for the owning match.</summary>
        public LocalAvoidance(int capacity, WorldLayout world)
        {
            this.world = world; Columns = world.Columns(Cell); Rows = world.Rows(Cell);
            heads = new int[Columns * Rows]; stamps = new int[heads.Length];
            next = new int[capacity]; previous = new int[capacity]; cells = new int[capacity];
            positions = new Position[capacity]; radii = new int[capacity];
        }

        /// <summary>Resolve proposed positions against other agents with tick-rotated priority.</summary>
        public void Resolve(IUnitStore units, Position[] proposed, NavigationGrid navigation, int tick)
        {
            int count = units.Count;
            Begin(count);
            if (count == 0) return;
            for (int i = 0; i < count; i++)
            {
                UnitState unit = units[i];
                if (unit.Alive) Insert(i, unit.Position);
            }
            int start = (int)((uint)tick % (uint)count);
            for (int offset = 0; offset < count; offset++)
            {
                int i = (start + offset) % count;
                UnitState unit = units[i];
                if (!unit.Alive) continue;
                Position from = unit.Position, desired = proposed[i];
                if (desired.Equals(from)) continue;
                Remove(i);
                Position accepted = from;
                if (CanMove(from, desired, navigation)) accepted = desired;
                else
                {
                    // Try equally bounded lateral steps, then wait. No extra movement budget is created.
                    int dx = desired.X - from.X, dz = desired.Z - from.Z;
                    Position left = new Position(from.X - dz, from.Z + dx);
                    Position right = new Position(from.X + dz, from.Z - dx);
                    if (((i + tick) & 1) != 0) { Position swap = left; left = right; right = swap; }
                    if (CanMove(from, left, navigation)) accepted = left;
                    else if (CanMove(from, right, navigation)) accepted = right;
                }
                proposed[i] = accepted;
                Insert(i, accepted);
            }
        }

        /// <summary>Reset the reusable spatial index and grow buffers only when necessary.</summary>
        private void Begin(int count)
        {
            if (epoch == int.MaxValue) { Array.Clear(stamps, 0, stamps.Length); epoch = 0; }
            epoch++;
            if (next.Length >= count) return;
            int capacity = Math.Max(count, next.Length * 2);
            Array.Resize(ref next, capacity); Array.Resize(ref previous, capacity);
            Array.Resize(ref cells, capacity); Array.Resize(ref positions, capacity);
            Array.Resize(ref radii, capacity);
        }

        // Land classes in the typed CK reference use radii up to 50 source units.
        private const int MaxClassicRadius = 50 * ClassicUnitCatalog.MillimetersPerReferenceUnit;

        /// <summary>Resolve ordinary Classic land traffic with bounded, soft steering.
        /// No soldier becomes a hard navigation obstacle; a congested passage may still be crossed.</summary>
        public void ResolveClassic(IUnitStore units, MovementInput[] inputs, Position[] proposed,
            NavigationGrid navigation, int tick, bool authored = false)
        {
            int count = units.Count;
            Begin(count);
            if (count == 0) return;
            for (int i = 0; i < count; i++)
            {
                radii[i] = ClassicRadius(units[i], authored);
                if (radii[i] != 0) Insert(i, units[i].Position);
            }
            int start = (int)((uint)tick % (uint)count);
            for (int offset = 0; offset < count; offset++)
            {
                int i = (start + offset) % count;
                if (radii[i] == 0) continue;
                UnitState unit = units[i];
                Position from = unit.Position, desired = proposed[i], goal = inputs[i].To;
                if (desired.Equals(from)) continue;
                Remove(i);
                Position accepted = desired;
                // Do not change combat approaches, exact final steps or alignment into a reached slot.
                if (unit.TargetId < 0 && unit.AttackWindup == 0 && !desired.Equals(goal) &&
                    !HasClassicSpace(i, from, desired, unit.Destination))
                {
                    // Prefer a small deflection before a full diagonal. Both rotations stay
                    // inside the movement budget. Keep a consistent passing-side preference
                    // relative to the direction of travel, including opposing columns.
                    long dx = (long)desired.X - from.X, dz = (long)desired.Z - from.Z;
                    for (int side = 1; side >= -1 && accepted.Equals(desired); side -= 2)
                    for (int angle = 0; angle < 2; angle++)
                    {
                        int cosine = angle == 0 ? 236 : 181;
                        int sine = angle == 0 ? 98 : 181;
                        var candidate = new Position(from.X + (int)((dx * cosine - side * dz * sine) / 256),
                            from.Z + (int)((dz * cosine + side * dx * sine) / 256));
                        if (candidate.Equals(from) || candidate.Equals(desired) ||
                            candidate.DistanceSquared(goal) >= from.DistanceSquared(goal) ||
                            !world.Clamp(candidate).Equals(candidate) ||
                            navigation != null && !navigation.CanTraverse(from, candidate) ||
                            !HasClassicSpace(i, from, candidate, unit.Destination)) continue;
                        accepted = candidate;
                        break;
                    }
                    // If neither side is clear, keep the original terrain-safe proposal. This is
                    // intentional soft avoidance, not a reconstruction of CK's native collision solver.
                }
                proposed[i] = accepted;
                Insert(i, accepted);
            }
        }

        /// <summary>Return the converted reference radius for active land traffic only.</summary>
        internal static int ClassicRadius(UnitState unit, bool authored = false)
        {
            if (!unit.OnField || unit.ClassId == ClassicUnitClass.ShipL || unit.ClassId == ClassicUnitClass.ShipS ||
                unit.ClassId == ClassicUnitClass.Eagle || unit.ClassId == ClassicUnitClass.Crow) return 0;
            if (unit.ClassId == ClassicUnitClass.Legacy) return 350;
            return Math.Min(MaxClassicRadius, Math.Max(1,
                ClassicUnitCatalog.ReferenceDistance(ClassicUnitCatalog.Get(unit.ClassId).Radius, authored)));
        }

        /// <summary>Test nearby agents, permitting separation and intentional occupied destinations.
        /// Bound dense-cell work to avoid quadratic processing of stacked units.</summary>
        private bool HasClassicSpace(int id, Position from, Position candidate, Position goal)
        {
            int range = radii[id] + MaxClassicRadius;
            int left = X(candidate.X - range), right = X(candidate.X + range);
            int bottom = Z(candidate.Z - range), top = Z(candidate.Z + range);
            int inspected = 0;
            for (int z = bottom; z <= top; z++)
            for (int x = left; x <= right; x++)
            for (int j = Head(z * Columns + x); j >= 0; j = next[j])
            {
                if (++inspected > 32) return false;
                long radius = radii[id] + radii[j], limit = radius * radius;
                long distance = candidate.DistanceSquared(positions[j]);
                if (distance < limit && distance <= from.DistanceSquared(positions[j]) &&
                    goal.DistanceSquared(positions[j]) >= limit) return false;
            }
            return true;
        }

        /// <summary>Reject new collisions and allow already overlapping agents only to separate.</summary>
        private bool CanMove(Position from, Position candidate, NavigationGrid navigation)
        {
            if (!world.Clamp(candidate).Equals(candidate) ||
                (navigation != null && !navigation.CanTraverse(from, candidate))) return false;
            int cx = X(candidate.X), cz = Z(candidate.Z);
            const long limit = (long)Separation * Separation;
            for (int z = Math.Max(0, cz - 1); z <= Math.Min(Rows - 1, cz + 1); z++)
            for (int x = Math.Max(0, cx - 1); x <= Math.Min(Columns - 1, cx + 1); x++)
            for (int j = Head(z * Columns + x); j >= 0; j = next[j])
            {
                long distance = candidate.DistanceSquared(positions[j]);
                if (distance < limit && distance <= from.DistanceSquared(positions[j])) return false;
            }
            return true;
        }

        /// <summary>Map the bounded horizontal coordinate to a cell index.</summary>
        private int X(int x) => world.XCell(x, Cell);
        /// <summary>Map the bounded depth coordinate to a cell index.</summary>
        private int Z(int z) => world.ZCell(z, Cell);

        /// <summary>Read the current tick's head without clearing every empty map cell.</summary>
        private int Head(int cell) => stamps[cell] == epoch ? heads[cell] : -1;

        /// <summary>Insert an agent at the head of its cell chain.</summary>
        private void Insert(int id, Position position)
        {
            positions[id] = position;
            int cell = Z(position.Z) * Columns + X(position.X);
            cells[id] = cell;
            previous[id] = -1;
            next[id] = Head(cell);
            stamps[cell] = epoch;
            if (next[id] >= 0) previous[next[id]] = id;
            heads[cell] = id;
        }

        /// <summary>Unlink an agent before evaluating its proposed move.</summary>
        private void Remove(int id)
        {
            if (previous[id] < 0) heads[cells[id]] = next[id];
            else next[previous[id]] = next[id];
            if (next[id] >= 0) previous[next[id]] = previous[id];
        }
    }
}
