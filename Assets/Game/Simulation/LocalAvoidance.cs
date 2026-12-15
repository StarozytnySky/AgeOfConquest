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
        private int maximumActiveRadius;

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
            maximumActiveRadius = 0;
            for (int i = 0; i < count; i++)
            {
                radii[i] = ClassicRadius(units[i], authored);
                maximumActiveRadius = Math.Max(maximumActiveRadius, radii[i]);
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
                // An intermediate waypoint is not an intentional occupied destination.
                // Keep combat and exact final steps unchanged.
                if (unit.TargetId < 0 && unit.AttackWindup == 0 && !desired.Equals(unit.Destination) &&
                    !HasClassicSpace(i, from, desired, unit.Destination, out int blocker) && blocker >= 0)
                {
                    long dx = (long)desired.X - from.X, dz = (long)desired.Z - from.Z;
                    MovementInput other = inputs[blocker];
                    bool movingTraffic = other.Speed > 0 && !other.From.Equals(other.To);
                    bool following = movingTraffic && AlignedTraffic(dx, dz, other);
                    // In a column, regulate distance first instead of zigzagging around
                    // the unit in front. For opposing traffic, prefer gentle lateral steering.
                    if (following && TryShorterStep(i, from, desired, goal, unit.Destination, navigation, out Position shortStep))
                        accepted = shortStep;

                    // Opposing columns prefer the same relative side, not a tick-dependent
                    // choice. Aligned traffic waits before attempting to overtake.
                    bool waitInColumn = following && accepted.Equals(desired) && ShouldYield(unit.Id, tick);
                    if (waitInColumn) accepted = from;
                    int preferredSide = movingTraffic && !following ? -1 : 1;
                    for (int sideIndex = 0; sideIndex < 2 && accepted.Equals(desired); sideIndex++)
                    for (int angle = 0; angle < 2; angle++)
                    {
                        int side = sideIndex == 0 ? preferredSide : -preferredSide;
                        int cosine = angle == 0 ? 236 : 181;
                        int sine = angle == 0 ? 98 : 181;
                        var candidate = new Position(from.X + (int)((dx * cosine - side * dz * sine) / 256),
                            from.Z + (int)((dz * cosine + side * dx * sine) / 256));
                        if (candidate.Equals(desired) ||
                            !IsTrafficStep(i, from, candidate, goal, unit.Destination, navigation)) continue;
                        accepted = candidate;
                        break;
                    }
                    if (accepted.Equals(desired) && !following &&
                        TryShorterStep(i, from, desired, goal, unit.Destination, navigation, out Position reduced))
                        accepted = reduced;

                    // Yield briefly only to traffic with its own movement intent. Every
                    // fourth tick per stable ID allows soft passage, so this policy cannot
                    // impose a permanent hard block. Stationary occupants and saturated
                    // neighbor queries keep the legacy soft fallback.
                    if (accepted.Equals(desired) && movingTraffic && ShouldYield(unit.Id, tick))
                        accepted = from;
                }
                proposed[i] = accepted;
                Insert(i, accepted);
            }
        }

        /// <summary>Identify roughly aligned movement intents using integer dot and cross products.</summary>
        private static bool AlignedTraffic(long dx, long dz, MovementInput other)
        {
            long x = (long)other.To.X - other.From.X, z = (long)other.To.Z - other.From.Z;
            long dot = dx * x + dz * z;
            return dot > 0 && Math.Abs(dx * z - dz * x) <= dot;
        }

        /// <summary>Try half and quarter forward steps without creating a new movement budget.</summary>
        private bool TryShorterStep(int id, Position from, Position desired, Position goal, Position destination,
            NavigationGrid navigation, out Position accepted)
        {
            long dx = (long)desired.X - from.X, dz = (long)desired.Z - from.Z;
            for (int divisor = 2; divisor <= 4; divisor *= 2)
            {
                var candidate = new Position(from.X + (int)(dx / divisor), from.Z + (int)(dz / divisor));
                if (!IsTrafficStep(id, from, candidate, goal, destination, navigation)) continue;
                accepted = candidate;
                return true;
            }
            accepted = from;
            return false;
        }

        /// <summary>Check progress, physical terrain and local spacing for a bounded alternative step.</summary>
        private bool IsTrafficStep(int id, Position from, Position candidate, Position goal, Position destination,
            NavigationGrid navigation) =>
            !candidate.Equals(from) && candidate.DistanceSquared(goal) < from.DistanceSquared(goal) &&
            world.Clamp(candidate).Equals(candidate) &&
            (navigation == null || navigation.CanTraverse(from, candidate)) &&
            HasClassicSpace(id, from, candidate, destination, out _);

        /// <summary>Stagger soft traffic release ticks by stable unit ID without persistent state.</summary>
        internal static bool ShouldYield(int id, int tick) =>
            (unchecked((uint)id + (uint)tick) & 3u) != 0u;

        /// <summary>Return the converted reference radius for active land traffic only.</summary>
        internal static int ClassicRadius(UnitState unit, bool authored = false)
        {
            if (!unit.OnField || unit.ClassId == ClassicUnitClass.ShipL || unit.ClassId == ClassicUnitClass.ShipS ||
                unit.ClassId == ClassicUnitClass.Eagle || unit.ClassId == ClassicUnitClass.Crow) return 0;
            if (unit.ClassId == ClassicUnitClass.Legacy) return 350;
            return Math.Min(MaxClassicRadius, Math.Max(1,
                ClassicUnitCatalog.ReferenceDistance(ClassicUnitCatalog.Get(unit.ClassId).Radius, authored)));
        }

        /// <summary>Find the closest known obstruction along the whole proposed step.
        /// Inspect at most 32 entries; a saturated query without a known blocker stays soft.</summary>
        private bool HasClassicSpace(int id, Position from, Position candidate, Position goal, out int blocker)
        {
            blocker = -1;
            int range = radii[id] + maximumActiveRadius;
            int left = X(Math.Min(from.X, candidate.X) - range), right = X(Math.Max(from.X, candidate.X) + range);
            int bottom = Z(Math.Min(from.Z, candidate.Z) - range), top = Z(Math.Max(from.Z, candidate.Z) + range);
            int inspected = 0;
            long nearest = long.MaxValue;
            for (int z = bottom; z <= top; z++)
            for (int x = left; x <= right; x++)
            for (int j = Head(z * Columns + x); j >= 0; j = next[j])
            {
                if (++inspected > 32) return false;
                int radius = radii[id] + radii[j];
                long limit = (long)radius * radius;
                // The original candidate policy allows intentional occupied destinations.
                if (goal.DistanceSquared(positions[j]) < limit ||
                    !SweptConflict(from, candidate, positions[j], radius)) continue;
                long distance = from.DistanceSquared(positions[j]);
                if (distance < nearest)
                { nearest = distance; blocker = j; }
            }
            return blocker < 0;
        }

        /// <summary>Detect a crossing of a neighboring physical disk between two movement samples.
        /// An already overlapping unit may move outward, but not through the other unit.</summary>
        internal static bool SweptConflict(Position from, Position to, Position obstacle, int radius)
        {
            long limit = (long)radius * radius;
            long initial = from.DistanceSquared(obstacle);
            long dx = (long)to.X - from.X, dz = (long)to.Z - from.Z;
            long ox = (long)obstacle.X - from.X, oz = (long)obstacle.Z - from.Z;
            long projection = dx * ox + dz * oz;
            if (initial < limit && projection <= 0) return false;
            if (to.DistanceSquared(obstacle) < limit) return true;
            if (projection <= 0) return false;
            long lengthSquared = dx * dx + dz * dz;
            if (projection >= lengthSquared) return false;
            // The inspected neighbors and actual per-tick steps are bounded in world space.
            // Compare against a conservatively rounded length without squaring a cross product.
            long cross = Math.Abs(dx * oz - dz * ox);
            return cross < radius * MovementKernel.LengthCeiling(dx, dz);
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
