using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    /// <summary>Deterministic navigation on the bounded prototype battlefield.
    /// Reverse distance fields are shared by units targeting the same cell; optional costs use integer Dijkstra.</summary>
    public sealed class NavigationGrid
    {
        public const int CellSize = 2000;
        public int CellSizeMillimeters { get; }
        public const int Columns = Match.HalfWidth * 2 / CellSize;
        public const int Rows = Match.HalfDepth * 2 / CellSize;
        public WorldLayout World { get; }
        public int WidthCells { get; }
        public int DepthCells { get; }
        public int CellCount => WidthCells * DepthCells;
        private const int MaximumCacheCapacity = 128;
        private const int CacheBudgetBytes = 16 * 1024 * 1024;
        public int CacheCapacity { get; }
        private readonly bool[] blocked;
        private readonly bool[] staticBlocked;
        private readonly byte[] speedPercent;
        private readonly int[] travelCosts;
        private readonly CellMinHeap weightedQueue;
        private int obstacleCount;
        // Allocated only for explicitly registered multi-cell footprints. Legacy single-cell
        // dynamic obstacles remain independent from reference-counted footprint owners.
        private bool[] legacyDynamic;
        private int[] footprintCounts;
        private readonly Dictionary<int, int[]> dynamicFootprints = new Dictionary<int, int[]>();
        public int Revision { get; private set; }
        // Gate planning depends on ownership as well as effective occupancy.
        internal int ConditionalGateRevision { get; private set; }
        private readonly int[][] fields;
        private readonly int[] goals;
        private readonly int[] slots;
        private readonly int[] queue;
        private int[] staticRegions;
        private int[] physicalRegions;
        private int nextField;
        private readonly HierarchicalRoutes hierarchy;
        private const int FullFieldBudget = 32;
        private const int CoarseFieldBudget = 8;
        private const int LocalFieldBudget = 128;
        private int remainingFull, remainingCoarse, remainingLocal;
        public bool UsesHierarchy => hierarchy != null;
        public int DeferredQueries { get; private set; }
        public int FieldsBuiltThisTick { get; private set; }

        /// <summary>One safe, adjacent-cell waypoint retained by a unit across cache evictions.</summary>
        internal struct RouteHint
        {
            public int Start, Goal, Revision, Next;
            public bool Valid, Direct, Smoothed;
            public Position ExactGoal;
        }

        /// <summary>Copy a row-major obstacle mask. Static terrain is immutable; dynamic changes invalidate cached fields.</summary>
        public NavigationGrid(bool[] blockedCells, WorldLayout world = null, byte[] speedPercent = null, int cellSizeMillimeters = CellSize)
        {
            World = world ?? WorldLayout.Prototype;
            if (cellSizeMillimeters != CellSize && cellSizeMillimeters != 250) throw new ArgumentOutOfRangeException(nameof(cellSizeMillimeters));
            CellSizeMillimeters = cellSizeMillimeters;
            WidthCells = World.Columns(CellSizeMillimeters); DepthCells = World.Rows(CellSizeMillimeters);
            CacheCapacity = Math.Max(1, Math.Min(MaximumCacheCapacity, CacheBudgetBytes / (CellCount * sizeof(int))));
            fields = new int[CacheCapacity][]; goals = new int[CacheCapacity];
            slots = new int[CellCount]; queue = new int[CellCount];
            if (blockedCells == null || blockedCells.Length != CellCount)
                throw new ArgumentException("Expected one flag per navigation cell.", nameof(blockedCells));
            blocked = (bool[])blockedCells.Clone();
            staticBlocked = (bool[])blocked.Clone();
            if (speedPercent != null)
            {
                if (speedPercent.Length != CellCount) throw new ArgumentException("Expected one speed percentage per cell.", nameof(speedPercent));
                bool uniform = true;
                for (int i = 0; i < CellCount; i++)
                {
                    if (speedPercent[i] < 1 || speedPercent[i] > 200) throw new ArgumentOutOfRangeException(nameof(speedPercent));
                    if (speedPercent[i] != 100) uniform = false;
                }
                // A reference-speed profile must use the same routing and memory path as no profile.
                if (!uniform)
                {
                    this.speedPercent = (byte[])speedPercent.Clone(); travelCosts = new int[CellCount];
                    for (int i = 0; i < CellCount; i++) travelCosts[i] = (10000 + this.speedPercent[i] / 2) / this.speedPercent[i];
                    if (CellCount <= Columns * Rows) weightedQueue = new CellMinHeap(CellCount);
                }
            }
            if (CellCount > Columns * Rows) hierarchy = new HierarchicalRoutes(WidthCells, DepthCells, blocked, travelCosts);
            foreach (bool cell in blocked) if (cell) obstacleCount++;
            for (int i = 0; i < goals.Length; i++) goals[i] = -1;
            for (int i = 0; i < slots.Length; i++) slots[i] = -1;
        }

        /// <summary>Build navigation from an independently established permanent mask and complete owner claims.
        /// The exact union must reproduce the observed initial mask; a matching union alone is not evidence of ownership.
        /// No native source pass bits are classified by this API.</summary>
        internal static NavigationGrid CreateWithSeparatedObstacles(bool[] observed, bool[] permanent,
            IReadOnlyDictionary<int,int[]> owners, WorldLayout world, int cellSizeMillimeters=CellSize)
        {
            if (world==null || observed==null || permanent==null || owners==null || observed.Length!=permanent.Length ||
                (cellSizeMillimeters!=CellSize && cellSizeMillimeters!=250) ||
                observed.Length!=world.Columns(cellSizeMillimeters)*world.Rows(cellSizeMillimeters))
                throw new ArgumentException("Invalid separated collision masks.");
            var union=(bool[])permanent.Clone();
            var validated=new SortedDictionary<int,int[]>();
            foreach (var entry in owners)
            {
                if (entry.Key<0 || entry.Value==null || entry.Value.Length==0) throw new ArgumentException("Invalid obstacle owner.");
                var cells=new SortedSet<int>();
                foreach (int cell in entry.Value)
                {
                    if ((uint)cell>=union.Length || !cells.Add(cell)) throw new ArgumentException("Invalid or duplicate obstacle cell.");
                    union[cell]=true;
                }
                var copy=new int[cells.Count]; cells.CopyTo(copy); validated.Add(entry.Key,copy);
            }
            for (int i=0;i<union.Length;i++) if (union[i]!=observed[i])
                throw new ArgumentException("Separated obstacle union differs from the observed mask.");
            // Construct with the observed union so the initial hierarchy/cache topology is exact.
            var grid=new NavigationGrid(union,world,cellSizeMillimeters:cellSizeMillimeters);
            Array.Copy(permanent,grid.staticBlocked,permanent.Length);
            if (validated.Count!=0)
            {
                grid.footprintCounts=new int[grid.CellCount]; grid.legacyDynamic=new bool[grid.CellCount];
                foreach (var entry in validated)
                {
                    grid.dynamicFootprints.Add(entry.Key,entry.Value);
                    foreach (int cell in entry.Value) grid.footprintCounts[cell]++;
                }
            }
            return grid;
        }

        /// <summary>Create the reproducible obstacle demonstration, leaving forts and villages accessible.</summary>
        public static NavigationGrid CreatePrototype(WorldLayout world = null)
        {
            world = world ?? WorldLayout.Prototype;
            int columns = world.Columns(CellSize), rows = world.Rows(CellSize);
            var mask = new bool[columns * rows];
            for (int z = rows / 2 - 4; z < rows / 2 + 4; z++)
            {
                mask[z * columns + columns / 2 - 5] = true;
                mask[z * columns + columns / 2 + 4] = true;
            }
            return new NavigationGrid(mask, world);
        }

        /// <summary>Compatibility helper for legacy prototype coordinates.</summary>
        public static Position CellCenter(int x, int z) => Center(WorldLayout.Prototype, x, z);

        /// <summary>Return the exact center of a cell in this world.</summary>
        public Position GetCellCenter(int x, int z) => Center(World, x, z, CellSizeMillimeters);

        /// <summary>Validate the cell and compute its integer center.</summary>
        private static Position Center(WorldLayout world, int x, int z, int size = CellSize)
        {
            if (x < 0 || x >= world.Columns(size)) throw new ArgumentOutOfRangeException(nameof(x));
            if (z < 0 || z >= world.Rows(size)) throw new ArgumentOutOfRangeException(nameof(z));
            return new Position(x * size - world.HalfWidth + size / 2,
                z * size - world.HalfDepth + size / 2);
        }

        /// <summary>Check whether a valid cell is blocked by static terrain.</summary>
        public bool IsBlocked(int x, int z)
        {
            ValidateCell(x, z);
            return blocked[z * WidthCells + x];
        }

        /// <summary>Determine whether immutable terrain blocks this cell.</summary>
        public bool IsStaticBlocked(int x, int z)
        {
            ValidateCell(x, z);
            return staticBlocked[z * WidthCells + x];
        }

        /// <summary>Check whether an on-map position lies within the specified cell.</summary>
        public bool Contains(int x, int z, Position position)
        {
            ValidateCell(x, z);
            return CellOf(position) == z * WidthCells + x;
        }

        /// <summary>Change temporary occupancy and invalidate all cached reverse fields.</summary>
        internal void SetDynamicBlocked(int x, int z, bool value)
        {
            ValidateCell(x, z);
            int cell = z * WidthCells + x;
            if (staticBlocked[cell]) return;
            bool previous = legacyDynamic != null ? legacyDynamic[cell] : blocked[cell];
            if (previous == value) return;
            ConditionalGateRevision++;
            if (legacyDynamic != null) legacyDynamic[cell] = value;
            bool effective = value || (footprintCounts != null && footprintCounts[cell] != 0);
            if (UpdateBlockedCell(cell, effective)) InvalidateRoutes();
        }

        /// <summary>Atomically replace one obstacle owner's exact row-major cell footprint.
        /// Static terrain and other owners are never cleared. An empty set removes that owner.
        /// No source-coordinate or gate-state assumptions are made by this grid primitive.</summary>
        internal void ReplaceDynamicFootprint(int ownerId, IReadOnlyList<int> cells)
        {
            if (ownerId < 0) throw new ArgumentOutOfRangeException(nameof(ownerId));
            if (cells == null) throw new ArgumentNullException(nameof(cells));
            var unique = new SortedSet<int>();
            foreach (int cell in cells)
            {
                if ((uint)cell >= CellCount) throw new ArgumentOutOfRangeException(nameof(cells));
                unique.Add(cell);
            }
            dynamicFootprints.TryGetValue(ownerId, out int[] previous);
            if (previous == null && unique.Count == 0) return;
            var next = new int[unique.Count];
            unique.CopyTo(next);
            if (previous != null && previous.Length == next.Length)
            {
                bool same = true;
                for (int i = 0; i < next.Length; i++) if (previous[i] != next[i]) { same = false; break; }
                if (same) return;
            }
            ConditionalGateRevision++;
            if (footprintCounts == null)
            {
                footprintCounts = new int[CellCount];
                legacyDynamic = new bool[CellCount];
                for (int i = 0; i < CellCount; i++) legacyDynamic[i] = blocked[i] && !staticBlocked[i];
            }
            // Only effective changes invalidate fields. Cells common to both footprints
            // are evaluated after all increments/decrements to avoid transient revisions.
            if (previous != null) foreach (int cell in previous) footprintCounts[cell]--;
            foreach (int cell in next) footprintCounts[cell]++;
            bool changed = false;
            if (previous != null) foreach (int cell in previous)
                changed |= UpdateBlockedCell(cell, staticBlocked[cell] || legacyDynamic[cell] || footprintCounts[cell] != 0);
            foreach (int cell in next)
                changed |= UpdateBlockedCell(cell, staticBlocked[cell] || legacyDynamic[cell] || footprintCounts[cell] != 0);
            if (next.Length == 0) dynamicFootprints.Remove(ownerId);
            else dynamicFootprints[ownerId] = next;
            if (changed) InvalidateRoutes();
        }

        /// <summary>Update the effective occupancy flag without invalidating the route cache per cell.</summary>
        private bool UpdateBlockedCell(int cell, bool value)
        {
            if (blocked[cell] == value) return false;
            blocked[cell] = value;
            obstacleCount += value ? 1 : -1;
            return true;
        }

        /// <summary>Invalidate all route caches once after an effective occupancy change.</summary>
        private void InvalidateRoutes()
        {
            Revision++;
            physicalRegions = null;
            for (int i = 0; i < goals.Length; i++) goals[i] = -1;
            for (int i = 0; i < slots.Length; i++) slots[i] = -1;
            nextField = 0;
            hierarchy?.Invalidate();
        }

        /// <summary>Check an axis-aligned clearance footprint against the map and all covered cells.</summary>
        public bool HasClearance(Position position, int radius)
        {
            if (radius < 0 || radius > CellSize) throw new ArgumentOutOfRangeException(nameof(radius));
            if (!IsWalkable(position)) return false;
            int first = CellOf(new Position(position.X - radius, position.Z - radius));
            int last = CellOf(new Position(position.X + radius, position.Z + radius));
            if (first < 0 || last < 0) return false;
            for (int z = first / WidthCells; z <= last / WidthCells; z++)
                for (int x = first % WidthCells; x <= last % WidthCells; x++)
                    if (blocked[z * WidthCells + x]) return false;
            return true;
        }

        /// <summary>Keep an exact clear placement, or select the nearest free cell center in stable order.</summary>
        public bool TryFindPlacement(Position requested, int radius, out Position result,
            ISet<Position> reserved = null)
        {
            requested = World.Clamp(requested);
            if (HasClearance(requested, radius) && IsAvailable(requested, radius, reserved))
            { result = requested; return true; }
            result = requested;
            long best = long.MaxValue;
            for (int i = 0; i < CellCount; i++)
            {
                Position candidate = GetCellCenter(i % WidthCells, i / WidthCells);
                long distance = candidate.DistanceSquared(requested);
                if (distance >= best || !HasClearance(candidate, radius) ||
                    !IsAvailable(candidate, radius, reserved)) continue;
                best = distance;
                result = candidate;
            }
            return best != long.MaxValue;
        }

        /// <summary>Check separation from reserved placements, not just exact coordinate equality.</summary>
        private static bool IsAvailable(Position candidate, int radius, ISet<Position> reserved)
        {
            if (reserved == null) return true;
            long spacing = (long)radius * radius * 4;
            foreach (Position other in reserved)
                if (candidate.Equals(other) || candidate.DistanceSquared(other) < spacing) return false;
            return true;
        }

        /// <summary>Validate a short movement step, forbidding diagonal corner cutting between blocked cells.</summary>
        internal bool CanTraverse(Position from, Position to)
        {
            int a = CellOf(from), b = CellOf(to);
            if (a < 0 || b < 0 || blocked[a] || blocked[b]) return false;
            int ax = a % WidthCells, az = a / WidthCells, bx = b % WidthCells, bz = b / WidthCells;
            if (Math.Abs(ax - bx) > 1 || Math.Abs(az - bz) > 1)
                return CellSizeMillimeters != CellSize && HasDirectRoute(from,to);
            return ax == bx || az == bz || (!blocked[az * WidthCells + bx] && !blocked[bz * WidthCells + ax]);
        }

        /// <summary>Test the exact segment against grid boundaries with integer cross-products.
        /// The bounded search rejects blocked corner cuts and never changes the navigation topology.</summary>
        internal bool HasDirectRoute(Position from, Position to, int maximumCells = 256)
        {
            int start = CellOf(from), goal = CellOf(to);
            if (start < 0 || goal < 0 || blocked[start] || blocked[goal]) return false;
            if (start == goal || obstacleCount == 0) return true;
            int x = start % WidthCells, z = start / WidthCells;
            int gx = goal % WidthCells, gz = goal / WidthCells;
            if (Math.Abs(gx - x) + Math.Abs(gz - z) > maximumCells) return false;
            long dx = (long)to.X - from.X, dz = (long)to.Z - from.Z;
            int sx = Math.Sign(dx), sz = Math.Sign(dz);
            long ax = Math.Abs(dx), az = Math.Abs(dz);
            long bx = sx > 0 ? (long)(x + 1) * CellSizeMillimeters - World.HalfWidth - from.X : (long)from.X - ((long)x * CellSizeMillimeters - World.HalfWidth);
            long bz = sz > 0 ? (long)(z + 1) * CellSizeMillimeters - World.HalfDepth - from.Z : (long)from.Z - ((long)z * CellSizeMillimeters - World.HalfDepth);
            while (x != gx || z != gz)
            {
                // Stop crossing an axis when its destination cell has been reached.
                long tx = x == gx ? long.MaxValue : bx * az;
                long tz = z == gz ? long.MaxValue : bz * ax;
                if (tx == tz)
                {
                    if (blocked[z * WidthCells + x + sx] || blocked[(z + sz) * WidthCells + x]) return false;
                    x += sx; z += sz; bx += CellSizeMillimeters; bz += CellSizeMillimeters;
                }
                else if (tx < tz) { x += sx; bx += CellSizeMillimeters; }
                else { z += sz; bz += CellSizeMillimeters; }
                if (blocked[z * WidthCells + x]) return false;
            }
            return true;
        }

        private const int ShortRouteNodeLimit = 2048;
        private HashSet<int> shortRouteVisited;

        /// <summary>Prove a route within a geometric distance using a clear segment or a bounded
        /// cardinal-cell path. False also covers budget exhaustion; this is not native PathTo.
        /// The query does not create reverse fields or change route hints.</summary>
        internal bool HasRouteWithinDistance(Position from, Position to, int maximumDistance, ref int remainingNodes)
        {
            if (maximumDistance < 0 || from.DistanceSquared(to) > (long)maximumDistance * maximumDistance) return false;
            int start = CellOf(from), goal = CellOf(to);
            if (start < 0 || goal < 0 || blocked[start] || blocked[goal]) return false;
            if (HasDirectRoute(from, to)) return true;
            if (remainingNodes <= 0) return false;
            Position first = GetCellCenter(start % WidthCells, start / WidthCells);
            Position last = GetCellCenter(goal % WidthCells, goal / WidthCells);
            long available = maximumDistance -
                MovementKernel.LengthCeiling((long)first.X - from.X, (long)first.Z - from.Z) -
                MovementKernel.LengthCeiling((long)last.X - to.X, (long)last.Z - to.Z);
            if (available < 0) return false;
            int maximumSteps = (int)(available / CellSizeMillimeters);
            int gx = goal % WidthCells, gz = goal / WidthCells;
            int LowerBound(int cell) => Math.Abs(cell % WidthCells - gx) + Math.Abs(cell / WidthCells - gz);
            if (LowerBound(start) > maximumSteps) return false;
            if (shortRouteVisited == null) shortRouteVisited = new HashSet<int>();
            shortRouteVisited.Clear();
            shortRouteVisited.Add(start);
            int head = 0, tail = 1, nodes = Math.Min(ShortRouteNodeLimit, remainingNodes);
            queue[0] = start;
            for (int depth = 0; head < tail && depth <= maximumSteps; depth++)
            {
                int end = tail;
                while (head < end)
                {
                    if (nodes-- <= 0) return false;
                    remainingNodes--;
                    int cell = queue[head++];
                    if (cell == goal) return true;
                    if (depth == maximumSteps) continue;
                    for (int direction = 0; direction < 4; direction++)
                    {
                        int next = CardinalNeighbor(cell, direction);
                        if (next < 0 || blocked[next] || depth + 1 + LowerBound(next) > maximumSteps ||
                            !shortRouteVisited.Add(next)) continue;
                        queue[tail++] = next;
                    }
                }
            }
            return false;
        }

        /// <summary>Test static four-neighbour connectivity. Dynamic panels are deliberately ignored;
        /// a positive result is not proof of a currently traversable route. The immutable index is built once on demand.</summary>
        internal bool AreStaticallyConnected(Position from,Position to)
        {
            int a=CellOf(from), b=CellOf(to);
            if (a<0 || b<0 || staticBlocked[a] || staticBlocked[b]) return false;
            if (a==b) return true;
            if (staticRegions==null) BuildStaticRegions();
            return staticRegions[a]==staticRegions[b];
        }

        /// <summary>Label immutable free cells in stable row-major order, reusing the existing field queue.</summary>
        private void BuildStaticRegions()
        {
            var labels=new int[CellCount];
            int region=0;
            for (int i=0;i<CellCount;i++)
            {
                if (staticBlocked[i] || labels[i]!=0) continue;
                region++;
                int head=0,tail=0;
                labels[i]=region; queue[tail++]=i;
                while (head<tail)
                {
                    int cell=queue[head++],x=cell%WidthCells,z=cell/WidthCells;
                    if (x>0) Visit(cell-1);
                    if (x+1<WidthCells) Visit(cell+1);
                    if (z>0) Visit(cell-WidthCells);
                    if (z+1<DepthCells) Visit(cell+WidthCells);
                }
                void Visit(int cell)
                {
                    if (staticBlocked[cell] || labels[cell]!=0) return;
                    labels[cell]=region; queue[tail++]=cell;
                }
            }
            staticRegions=labels;
        }

        /// <summary>Return the currently connected physical region, or -1 for an invalid position.
        /// Dynamic gates remain actual obstacles; region labels are invalidated with the route cache.</summary>
        internal int PhysicalRegion(Position position)
        {
            int cell = CellOf(position);
            if (cell < 0 || blocked[cell]) return -1;
            if (hierarchy != null) return hierarchy.ComponentOf(cell);
            if (physicalRegions == null)
            {
                physicalRegions = new int[CellCount];
                Array.Fill(physicalRegions, -1);
                for (int root = 0; root < CellCount; root++)
                {
                    if (blocked[root] || physicalRegions[root] >= 0) continue;
                    int head = 0, tail = 1;
                    queue[0] = root; physicalRegions[root] = root;
                    while (head < tail)
                    {
                        int current = queue[head++];
                        for (int direction = 0; direction < 4; direction++)
                        {
                            int neighbor = CardinalNeighbor(current, direction);
                            if (neighbor < 0 || blocked[neighbor] || physicalRegions[neighbor] >= 0) continue;
                            physicalRegions[neighbor] = root; queue[tail++] = neighbor;
                        }
                    }
                }
            }
            return physicalRegions[cell];
        }

        /// <summary>Return an orthogonally adjacent cell without crossing a row or map boundary.</summary>
        private int CardinalNeighbor(int cell, int direction)
        {
            int x = cell % WidthCells, z = cell / WidthCells;
            switch (direction)
            {
                case 0: return x > 0 ? cell - 1 : -1;
                case 1: return x + 1 < WidthCells ? cell + 1 : -1;
                case 2: return z > 0 ? cell - WidthCells : -1;
                default: return z + 1 < DepthCells ? cell + WidthCells : -1;
            }
        }

        /// <summary>Find physical boundary approaches of each connected part of a removable gate claim.
        /// A static, legacy or overlapping obstacle never becomes a conditional passage.
        /// Only approaches within the gate's automatic activation range are returned.
        /// This method does not modify any collision mask.</summary>
        internal List<Position[]> ConditionalGateApproaches(int ownerId, Position center, int activationRange)
        {
            var groups = new List<Position[]>();
            if (!dynamicFootprints.TryGetValue(ownerId, out int[] cells) || activationRange <= 0) return groups;
            var remaining = new HashSet<int>();
            foreach (int cell in cells)
                if (blocked[cell] && !staticBlocked[cell] && !legacyDynamic[cell] && footprintCounts[cell] == 1)
                    remaining.Add(cell);
            var pending = new Queue<int>();
            var boundary = new SortedSet<int>();
            long rangeSquared = (long)activationRange * activationRange;
            foreach (int seed in cells)
            {
                if (!remaining.Remove(seed)) continue;
                pending.Enqueue(seed); boundary.Clear();
                while (pending.Count != 0)
                {
                    int current = pending.Dequeue();
                    for (int direction = 0; direction < 4; direction++)
                    {
                        int neighbor = CardinalNeighbor(current, direction);
                        if (neighbor < 0) continue;
                        if (remaining.Remove(neighbor)) pending.Enqueue(neighbor);
                        else if (!blocked[neighbor])
                        {
                            Position point = GetCellCenter(neighbor % WidthCells, neighbor / WidthCells);
                            if (point.DistanceSquared(center) <= rangeSquared) boundary.Add(neighbor);
                        }
                    }
                }
                if (boundary.Count < 2) continue;
                var approaches = new Position[boundary.Count];
                int index = 0;
                foreach (int cell in boundary) approaches[index++] = GetCellCenter(cell % WidthCells, cell / WidthCells);
                groups.Add(approaches);
            }
            return groups;
        }

        /// <summary>Check whether a position lies on the map in an unblocked cell.</summary>
        public bool IsWalkable(Position position)
        {
            int cell = CellOf(position);
            return cell >= 0 && !blocked[cell];
        }

        /// <summary>Resolve the next adjacent-cell center, or the exact destination in the goal cell.
        /// Return false for blocked, out-of-bounds or disconnected endpoints.</summary>
        public bool TryGetWaypoint(Position from, Position destination, out Position waypoint)
        {
            var hint = new RouteHint();
            int full = int.MaxValue, coarse = int.MaxValue, local = int.MaxValue;
            return ResolveWaypoint(from, destination, 0, ref hint, ref full, ref coarse, ref local, out waypoint, out _);
        }

        /// <summary>Reset deterministic work limits once per authoritative simulation tick.</summary>
        internal void BeginTick()
        {
            remainingFull = FullFieldBudget; remainingCoarse = CoarseFieldBudget; remainingLocal = LocalFieldBudget;
            DeferredQueries = FieldsBuiltThisTick = 0;
            if (obstacleCount > 0 || travelCosts != null) hierarchy?.Prepare();
        }

        /// <summary>Resolve a waypoint under the tick budget; distinguish deferred work from unreachable routes.</summary>
        internal bool TryGetWaypointForTick(Position from, Position destination, int laneKey, ref RouteHint hint, out Position waypoint, out bool deferred, bool preferDirect = false)
        {
            int before = remainingFull + remainingCoarse + remainingLocal;
            bool result = ResolveWaypoint(from, destination, laneKey, ref hint, ref remainingFull, ref remainingCoarse, ref remainingLocal, out waypoint, out deferred, preferDirect);
            FieldsBuiltThisTick += before - remainingFull - remainingCoarse - remainingLocal;
            if (deferred) DeferredQueries++;
            return result;
        }

        /// <summary>Reuse valid per-unit waypoints; route only on a cell, target, or topology change.</summary>
        private bool ResolveWaypoint(Position from, Position destination, int laneKey, ref RouteHint hint, ref int fullBudget,
            ref int coarseBudget, ref int localBudget, out Position waypoint, out bool deferred, bool preferDirect = false)
        {
            waypoint = from; deferred = false;
            int start = CellOf(from), goal = CellOf(destination);
            if (start < 0 || goal < 0 || blocked[start] || blocked[goal]) return false;
            if ((obstacleCount == 0 && travelCosts == null) || start == goal)
            {
                waypoint = destination;
                hint.Valid = false;
                return true;
            }
            bool matchingHint = hint.Valid && hint.Start == start && hint.Goal == goal && hint.Revision == Revision;
            if (preferDirect && travelCosts == null && hint.Valid && !hint.Direct && hint.Goal == goal && hint.Revision == Revision &&
                hint.ExactGoal.Equals(destination))
            {
                Position retained = GetCellCenter(hint.Next % WidthCells, hint.Next / WidthCells);
                if (!from.Equals(retained) && HasDirectRoute(from, retained))
                {
                    // Local steering may have changed the approach cell. Keep the existing
                    // step-safety fallback active even for a formerly adjacent waypoint.
                    hint.Start = start; hint.Smoothed = true;
                    waypoint = retained; return true;
                }
                hint.Valid = false; matchingHint = false;
            }
            if (preferDirect && hint.Valid && hint.Direct && hint.Goal == goal && hint.Revision == Revision &&
                hint.ExactGoal.Equals(destination) && (matchingHint || HasDirectRoute(from, destination)))
            {
                hint.Start = start;
                waypoint = destination;
                return true;
            }
            if (matchingHint && !hint.Direct && (!preferDirect || hint.ExactGoal.Equals(destination)))
            {
                waypoint = GetCellCenter(hint.Next % WidthCells, hint.Next / WidthCells);
                return true;
            }
            hint.Valid = false;
            if (preferDirect && travelCosts == null && HasDirectRoute(from, destination))
            {
                hint = new RouteHint { Valid = true, Direct = true, Start = start, Goal = goal, Revision = Revision, ExactGoal = destination };
                waypoint = destination;
                return true;
            }
            int next = -1;
            if (hierarchy != null)
            {
                if (!hierarchy.TryNext(start, goal, laneKey, ref coarseBudget, ref localBudget, out next, out deferred, preferDirect)) return false;
            }
            else
            {
                if (slots[goal] < 0)
                {
                    if (fullBudget <= 0) { deferred = true; return false; }
                    fullBudget--;
                }
                int[] field = GetField(goal);
                int distance = field[start];
                if (distance < 1) return false;
                int x = start % WidthCells, z = start / WidthCells;
                if (x > 0 && Descends(start, start - 1, field)) next = start - 1;
                else if (x + 1 < WidthCells && Descends(start, start + 1, field)) next = start + 1;
                else if (z > 0 && Descends(start, start - WidthCells, field)) next = start - WidthCells;
                else if (z + 1 < DepthCells && Descends(start, start + WidthCells, field)) next = start + WidthCells;
                if (next < 0) return false;
            }
            int adjacent = next;
            // Keep the existing route topology; skip a bounded number of grid turns only when
            // the entire replacement segment is physically clear. Weighted paths stay unchanged.
            if (preferDirect && travelCosts == null)
            {
                for (int step = 0; step < 6 && next != goal; step++)
                {
                    int candidate;
                    if (hierarchy != null)
                    {
                        if (!hierarchy.TryNext(next, goal, laneKey, ref coarseBudget, ref localBudget,
                            out candidate, out _, preferDirect)) break;
                    }
                    else
                    {
                        int[] field = GetField(goal);
                        candidate = -1;
                        for (int direction = 0; direction < 4; direction++)
                        {
                            int neighbor = CardinalNeighbor(next, direction);
                            if (neighbor >= 0 && Descends(next, neighbor, field)) { candidate = neighbor; break; }
                        }
                        if (candidate < 0) break;
                    }
                    if (candidate == start || candidate == next ||
                        !HasDirectRoute(from, GetCellCenter(candidate % WidthCells, candidate / WidthCells))) break;
                    next = candidate;
                }
            }
            hint = new RouteHint { Valid = true, Smoothed = next != adjacent, Start = start, Goal = goal,
                Revision = Revision, Next = next, ExactGoal = destination };
            waypoint = GetCellCenter(next % WidthCells, next / WidthCells);
            return true;
        }

        /// <summary>Locate the cell using inclusive map limits; return -1 outside the battlefield.</summary>
        private int CellOf(Position position)
        {
            if (position.X < -World.HalfWidth || position.X > World.HalfWidth ||
                position.Z < -World.HalfDepth || position.Z > World.HalfDepth) return -1;
            int x = Math.Min(WidthCells - 1, (position.X + World.HalfWidth) / CellSizeMillimeters);
            int z = Math.Min(DepthCells - 1, (position.Z + World.HalfDepth) / CellSizeMillimeters);
            return z * WidthCells + x;
        }

        /// <summary>Reject invalid integer cell indices instead of wrapping to another row.</summary>
        private void ValidateCell(int x, int z)
        {
            if (x < 0 || x >= WidthCells) throw new ArgumentOutOfRangeException(nameof(x));
            if (z < 0 || z >= DepthCells) throw new ArgumentOutOfRangeException(nameof(z));
        }

        /// <summary>Return a cached distance field or build one using reusable bounded scratch memory.</summary>
        private int[] GetField(int goal)
        {
            int cached = slots[goal];
            if (cached >= 0) return fields[cached];

            int slot = nextField;
            if (goals[slot] >= 0) slots[goals[slot]] = -1;
            nextField = (nextField + 1) % CacheCapacity;
            int[] field = fields[slot] ?? (fields[slot] = new int[CellCount]);
            for (int i = 0; i < field.Length; i++) field[i] = -1;
            if (travelCosts != null)
            {
                BuildWeightedField(goal, field);
                goals[slot] = goal; slots[goal] = slot;
                return field;
            }
            int head = 0, tail = 1;
            queue[0] = goal;
            field[goal] = 0;
            while (head < tail)
            {
                int cell = queue[head++];
                int x = cell % WidthCells, z = cell / WidthCells;
                int distance = field[cell] + 1;
                if (x > 0) Visit(cell - 1, distance, field, ref tail);
                if (x + 1 < WidthCells) Visit(cell + 1, distance, field, ref tail);
                if (z > 0) Visit(cell - WidthCells, distance, field, ref tail);
                if (z + 1 < DepthCells) Visit(cell + WidthCells, distance, field, ref tail);
            }
            goals[slot] = goal;
            slots[goal] = slot;
            return field;
        }

        /// <summary>Return the static travel speed multiplier for an on-map position, or the reference speed outside.</summary>
        public int SpeedPercentAt(Position position)
        {
            if (speedPercent == null) return 100;
            int cell = CellOf(position);
            return cell < 0 ? 100 : speedPercent[cell];
        }

        /// <summary>Scale base movement speed using the current cell, before dispatch to any movement backend.</summary>
        public int ScaleSpeed(Position position, int speed) => speed <= 0 ? 0 : speedPercent == null ? speed :
            (int)Math.Max(1L, Math.Min(int.MaxValue, (long)speed * SpeedPercentAt(position) / 100));

        /// <summary>Check the reverse distance gradient using the same edge cost as the field builder.</summary>
        private bool Descends(int from, int next, int[] field) => field[next] >= 0 && field[from] == field[next] +
            (travelCosts == null ? 1 : travelCosts[from] + travelCosts[next]);

        /// <summary>Build a reverse travel-time field using a bounded indexed heap; blocked cells remain unreachable.</summary>
        private void BuildWeightedField(int goal, int[] field)
        {
            weightedQueue.Reset(field); field[goal] = 0; weightedQueue.Decrease(goal);
            while (weightedQueue.Count != 0)
            {
                int current = weightedQueue.Pop(), x = current % WidthCells, z = current / WidthCells;
                if (x > 0) Relax(current, current - 1, field);
                if (x + 1 < WidthCells) Relax(current, current + 1, field);
                if (z > 0) Relax(current, current - WidthCells, field);
                if (z + 1 < DepthCells) Relax(current, current + WidthCells, field);
            }
        }

        /// <summary>Relax one undirected edge with center-to-center travel cost from both endpoint speeds.</summary>
        private void Relax(int from, int next, int[] field)
        {
            if (blocked[next]) return;
            int cost = field[from] + travelCosts[from] + travelCosts[next];
            if (field[next] >= 0 && field[next] <= cost) return;
            field[next] = cost; weightedQueue.Decrease(next);
        }

        /// <summary>Enqueue each reachable cell once, excluding blocked terrain.</summary>
        private void Visit(int cell, int distance, int[] field, ref int tail)
        {
            if (blocked[cell] || field[cell] >= 0) return;
            field[cell] = distance;
            queue[tail++] = cell;
        }
    }
}
