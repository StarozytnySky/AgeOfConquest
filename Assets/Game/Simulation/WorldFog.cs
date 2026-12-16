using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    public enum FogState : byte { Unexplored, Remembered, Visible }

    /// <summary>Temporary sight source; lifetime is managed by the simulation.</summary>
    public struct ScoutSight
    {
        public int Owner, EndTick;
        public Position Center;
    }

    /// <summary>Deterministic, faction-private cell visibility. No camera, physics, or Unity dependency.</summary>
    public sealed class WorldFog
    {
        public const int CellSize = 2000, RefreshPeriod = 4, AlgorithmVersion = 1;
        private const int MaxRadius = 12;
        // OUTPOST_BEHAVIOR_WATCH: orbit 1000, WatchEye sight 550, one degree per
        // 140–149 ms. The candidate uses three fixed ticks and a stable site phase.
        private const int WatchOrbitReference = 1000, WatchSightReference = 550, WatchStepTicks = 3;
        private static readonly int[] WatchQuarterSine =
        {
            0, 175, 349, 523, 698, 872, 1045, 1219, 1392, 1564, 1736, 1908, 2079, 2250, 2419, 2588, 2756, 2924, 3090, 3256, 3420, 3584, 3746, 3907, 4067, 4226, 4384, 4540, 4695, 4848, 5000, 5150, 5299, 5446, 5592, 5736, 5878, 6018, 6157, 6293, 6428, 6561, 6691, 6820, 6947, 7071, 7193, 7314, 7431, 7547, 7660, 7771, 7880, 7986, 8090, 8192, 8290, 8387, 8480, 8572, 8660, 8746, 8829, 8910, 8988, 9063, 9135, 9205, 9272, 9336, 9397, 9455, 9511, 9563, 9613, 9659, 9703, 9744, 9781, 9816, 9848, 9877, 9903, 9925, 9945, 9962, 9976, 9986, 9994, 9998, 10000
        };
        private readonly int Factions;
        private readonly bool authored;
        private readonly byte[][] sources, previous;
        private readonly FogState[][] states;
        private readonly SettlementState[][] intel;
        private readonly bool[][] known;
        private readonly int[] explored, visible, revisions, explorationRevisions;
        private readonly int[] spans;
        private readonly int[,] widths = new int[MaxRadius + 1, MaxRadius + 1];
        private bool initialized;
        private IReadOnlyList<int> sightMasks;
        public WorldLayout World { get; }
        public int Columns { get; }
        public int Rows { get; }
        public int CellCount => Columns * Rows;

        /// <summary>Allocate reusable grids and integer circle spans for a fixed world and settlement count.</summary>
        public WorldFog(WorldLayout world, int settlementCount, int playerCount = 2,bool authored=false)
        {
            if (playerCount < 2 || playerCount > Match.RosterCapacity) throw new ArgumentOutOfRangeException(nameof(playerCount));
            Factions = playerCount; this.authored=authored;
            sources = new byte[Factions][]; previous = new byte[Factions][]; states = new FogState[Factions][]; intel = new SettlementState[Factions][]; known = new bool[Factions][];
            explored = new int[Factions]; visible = new int[Factions]; revisions = new int[Factions]; explorationRevisions = new int[Factions];
            World = world ?? throw new ArgumentNullException(nameof(world));
            if (settlementCount < 0) throw new ArgumentOutOfRangeException(nameof(settlementCount));
            Columns = world.Columns(CellSize); Rows = world.Rows(CellSize);
            spans = new int[(Columns + 1) * Rows];
            for (int f = 0; f < Factions; f++)
            {
                sources[f] = new byte[CellCount]; previous[f] = new byte[CellCount]; states[f] = new FogState[CellCount];
                intel[f] = new SettlementState[settlementCount]; known[f] = new bool[settlementCount];
            }
            for (int r = 1; r <= MaxRadius; r++) for (int dz = 0; dz <= r; dz++)
            {
                int dx = r;
                while (dx * dx + dz * dz > r * r) dx--;
                widths[r, dz] = dx;
            }
        }

        /// <summary>Read the current cell state; out-of-world positions are never visible.</summary>
        public FogState At(int faction, Position position) => World.Contains(position)
            ? At(faction, World.XCell(position.X, CellSize), World.ZCell(position.Z, CellSize)) : FogState.Unexplored;

        /// <summary>Read a cell without clamping invalid indices into a visible border cell.</summary>
        public FogState At(int faction, int x, int z) => (uint)faction < Factions && (uint)x < Columns && (uint)z < Rows
            ? states[faction][z * Columns + x] : FogState.Unexplored;

        /// <summary>Return the coverage revision for a valid faction.</summary>
        public int Revision(int faction) => revisions[faction];
        /// <summary>Track only newly discovered geography for static presentation caches.</summary>
        public int ExplorationRevision(int faction) => explorationRevisions[faction];
        /// <summary>Count cells ever seen by this faction, including currently visible cells.</summary>
        public int ExploredCells(int faction) => explored[faction];
        /// <summary>Count cells currently covered by this faction's sight sources.</summary>
        public int VisibleCells(int faction) => visible[faction];

        /// <summary>Expose only a living friendly unit or a currently visible hostile unit.</summary>
        public bool CanSee(int faction, UnitState unit) => unit.OnField && (uint)faction < Factions &&
            (unit.Faction == faction || (!unit.RitualHidden && At(faction, unit.Position) == FogState.Visible));

        /// <summary>Read the last observed settlement snapshot, never the live unseen state.</summary>
        public bool TryRecall(int faction, int index, out SettlementState settlement)
        {
            if ((uint)faction < Factions && (uint)index < intel[faction].Length && known[faction][index])
            { settlement = intel[faction][index]; return true; }
            settlement = default; return false;
        }

        /// <summary>Collect living units and owned settlements; collapse co-located sources to their maximum sight radius.</summary>
        public void Refresh(IUnitStore units, IReadOnlyList<SettlementState> settlements, IReadOnlyList<ClassicStructureState> structures = null, IReadOnlyList<int> sharedSight = null, IReadOnlyList<ScoutSight> temporarySight = null, IReadOnlyDictionary<int,string> authoredClasses = null, int watchTick = -1, IReadOnlyList<TeutonCampState> camps = null)
        {
            if (units == null) throw new ArgumentNullException(nameof(units));
            if (settlements == null || settlements.Count != intel[0].Length) throw new ArgumentException("Settlement count changed.", nameof(settlements));
            if (sharedSight != null && sharedSight.Count < Factions) throw new ArgumentException("One sight mask per faction is required.",nameof(sharedSight));
            sightMasks = sharedSight;
            for (int f = 0; f < Factions; f++) Array.Clear(sources[f], 0, CellCount);
            for (int i = 0; i < units.Count; i++)
            {
                UnitState u = units[i];
                if (!u.OnField) continue;
                string sourceClass = null;
                if (authored && u.ClassId == ClassicUnitClass.Hero && authoredClasses != null)
                    authoredClasses.TryGetValue(u.Id,out sourceClass);
                Add(u.Faction, u.Position, ClassicUnitCatalog.SightCells(u,authored,sourceClass));
            }
            for (int i = 0; i < settlements.Count; i++)
            {
                SettlementState s = settlements[i];
                Add(s.Owner, s.Position, s.Kind == SettlementKind.Shipyard || ClassicEconomy.IsOutpost(s.Kind) ? (ClassicUnitCatalog.ReferenceDistance(900,authored) + CellSize - 1) / CellSize : s.Kind == SettlementKind.City ? 10 : s.Fortress ? 9 : 7);
                if (watchTick >= 0 && (uint)s.Owner < Factions && ClassicEconomy.IsOutpost(s.Kind))
                    Add(s.Owner, WatchEyePosition(World,s.Position,i,watchTick,authored),
                        (ClassicUnitCatalog.ReferenceDistance(WatchSightReference,authored)+CellSize-1)/CellSize);
            }
            if (structures != null) foreach (var building in structures)
            {
                if (!building.Alive || building.Kind == ClassicStructureKind.SettlementCenter) continue;
                int owner = building.Site >= 0 ? settlements[building.Site].Owner : building.Owner;
                int sight = building.Kind == ClassicStructureKind.Shipyard ? 900 : building.Kind == ClassicStructureKind.Tower ? 500 : building.Kind == ClassicStructureKind.Catapult ? (building.Built ? 850 : 150) : 600;
                Add(owner, building.Position, (ClassicUnitCatalog.ReferenceDistance(sight,authored) + CellSize - 1) / CellSize);
            }
            if (temporarySight != null) foreach (var scout in temporarySight) Add(scout.Owner, scout.Center, Match.ScoutAreaRadiusCells);
            if (camps != null) foreach (var camp in camps)
                Add(camp.Owner,camp.Position,(ClassicUnitCatalog.ReferenceDistance(ClassicTeutonCamp.Sight,authored)+CellSize-1)/CellSize);
            for (int f = 0; f < Factions; f++)
            {
                if (!initialized || SourcesChanged(f)) Rebuild(f);
                for (int i = 0; i < settlements.Count; i++)
                {
                    SettlementState s = settlements[i];
                    bool lostOwnSite = known[f][i] && intel[f][i].Owner == f && s.Owner != f;
                    if (s.Owner != f && !lostOwnSite && At(f, s.Position) != FogState.Visible) continue;
                    // A faction knows when it loses one of its own settlements, even if its sight expires immediately.
                    intel[f][i] = s; known[f][i] = true;
                }
            }
            initialized = true;
        }

        /// <summary>Calculate the candidate WatchEye orbit with integer coordinates and no shared random state.</summary>
        internal static Position WatchEyePosition(WorldLayout world, Position center, int site, int tick, bool authored)
        {
            int angle = (int)(((long)site*137 - Math.Max(0,tick)/WatchStepTicks)%360+360)%360;
            int radius = ClassicUnitCatalog.ReferenceDistance(WatchOrbitReference,authored);
            int x = (int)((long)radius*WatchSine(angle)/10000);
            int z = (int)((long)radius*WatchSine((angle+90)%360)/10000);
            return world.Clamp(new Position(center.X+x,center.Z+z));
        }

        /// <summary>Read the fixed-point sine table by reflecting the first quadrant.</summary>
        private static int WatchSine(int angle)
        {
            int quadrant=angle/90, offset=angle%90;
            int value=WatchQuarterSine[(quadrant&1)==0?offset:90-offset];
            return quadrant>=2?-value:value;
        }

        /// <summary>Reveal terrain and current settlement locations without granting persistent active vision.</summary>
        public void ExploreCircle(int faction, Position center, int radius, IReadOnlyList<SettlementState> settlements)
        {
            if ((uint)faction >= Factions || radius < 0) return;
            long squared = (long)radius * radius; bool changed = false;
            for (int z = 0; z < Rows; z++) for (int x = 0; x < Columns; x++)
            {
                int i = z * Columns + x;
                if (states[faction][i] != FogState.Unexplored) continue;
                var p = World.Clamp(new Position(-World.HalfWidth + x * CellSize + CellSize / 2, -World.HalfDepth + z * CellSize + CellSize / 2));
                if (center.DistanceSquared(p) > squared) continue;
                states[faction][i] = FogState.Remembered; explored[faction]++; changed = true;
            }
            for (int i = 0; i < settlements.Count; i++) if (center.DistanceSquared(settlements[i].Position) <= squared)
            { intel[faction][i] = settlements[i]; known[faction][i] = true; }
            if (changed) { revisions[faction]++; explorationRevisions[faction]++; }
        }

        /// <summary>Record a sight radius in cell units; neutral sources grant no vision.</summary>
        private void Add(int faction, Position position, int radius)
        {
            if ((uint)faction >= Factions || !World.Contains(position)) return;
            int i = World.ZCell(position.Z, CellSize) * Columns + World.XCell(position.X, CellSize);
            uint mask = sightMasks == null ? 1u << faction : unchecked((uint)sightMasks[faction]);
            // Most sources have no shared vision. Avoid a faction-wide loop for every unit.
            if (mask == (1u << faction))
            {
                if (sources[faction][i] < radius) sources[faction][i] = (byte)radius;
                return;
            }
            // Only inspect bits up to the last granted viewer; never extend vision transitively.
            for (int viewer = 0; viewer < Factions && mask != 0; viewer++, mask >>= 1)
                if ((mask & 1) != 0 && sources[viewer][i] < radius) sources[viewer][i] = (byte)radius;
        }

        /// <summary>Skip rasterization if no source cell or maximum radius has changed.</summary>
        private bool SourcesChanged(int faction)
        {
            byte[] a = sources[faction], b = previous[faction];
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return true;
            return false;
        }

        /// <summary>Rasterize circles with row difference spans, then preserve exploration in a linear scan.</summary>
        private void Rebuild(int faction)
        {
            byte[] source = sources[faction];
            Array.Copy(source, previous[faction], CellCount);
            Array.Clear(spans, 0, spans.Length);
            int stride = Columns + 1;
            for (int z = 0; z < Rows; z++) for (int x = 0; x < Columns; x++)
            {
                int r = source[z * Columns + x]; if (r == 0) continue;
                for (int row = Math.Max(0, z - r); row <= Math.Min(Rows - 1, z + r); row++)
                {
                    int dx = widths[r, Math.Abs(row - z)];
                    int start = row * stride + Math.Max(0, x - dx);
                    int end = row * stride + Math.Min(Columns, x + dx + 1);
                    spans[start]++; spans[end]--;
                }
            }
            bool changed = false;
            int previousExplored = explored[faction], count = 0;
            for (int z = 0; z < Rows; z++)
            {
                int coverage = 0;
                for (int x = 0; x < Columns; x++)
                {
                    coverage += spans[z * stride + x];
                    int i = z * Columns + x; FogState old = states[faction][i];
                    FogState next = coverage > 0 ? FogState.Visible : old == FogState.Unexplored ? old : FogState.Remembered;
                    if (next == FogState.Visible) count++;
                    if (old == next) continue;
                    if (old == FogState.Unexplored) explored[faction]++;
                    states[faction][i] = next; changed = true;
                }
            }
            visible[faction] = count;
            if (changed) revisions[faction]++;
            if (previousExplored != explored[faction]) explorationRevisions[faction]++;
        }
    }
}
