using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    public enum RoadKind : byte { None, Local, Main }

    /// <summary>Stable transport link between settlements, with the original ordered cell path.</summary>
    public sealed class RoadLink
    {
        public int FirstSettlement { get; }
        public int SecondSettlement { get; }
        public RoadKind Kind { get; }
        private readonly Position[] path;
        public ReadOnlySpan<Position> Path => path;
        public int Length => (path.Length - 1) * NavigationGrid.CellSize;
        internal RoadLink(int first, int second, RoadKind kind, Position[] path)
        { FirstSettlement = first; SecondSettlement = second; Kind = kind; this.path = path; }
    }

    /// <summary>A dry road approach to a prospective port; no port or vessel is spawned.</summary>
    public readonly struct PortApproach
    {
        public int SettlementId { get; }
        public Position Shore { get; }
        internal PortApproach(int settlementId, Position shore) { SettlementId = settlementId; Shore = shore; }
    }

    /// <summary>Current political exposure of a road link; disputed cells overlap ownership categories.</summary>
    public readonly struct RoadExposure
    {
        public readonly int Friendly, Hostile, Neutral, Unclaimed, Contested;
        internal RoadExposure(int friendly, int hostile, int neutral, int unclaimed, int contested)
        { Friendly = friendly; Hostile = hostile; Neutral = neutral; Unclaimed = unclaimed; Contested = contested; }
    }

    /// <summary>Deterministic, optional road layer over the walkable terrain and immutable forest mask.</summary>
    public sealed class WorldRoads
    {
        public const int GeneratorVersion = 3;
        private const int ShoreSearchRadius = 16000;
        private readonly RoadKind[] cells;
        private readonly bool[] blocked;
        private readonly List<int>[] adjacency;
        private readonly List<RoadLink> links = new List<RoadLink>();
        private readonly List<PortApproach> ports = new List<PortApproach>();
        private readonly List<WaterCrossing> crossings = new List<WaterCrossing>();
        public WorldVegetation Vegetation { get; }
        public ProceduralTerrain Terrain => Vegetation.Terrain;
        public int Columns => Terrain.Columns;
        public int Rows => Terrain.Rows;
        public int LinkCount => links.Count;
        public int PortCount => ports.Count;
        public int CrossingCount => crossings.Count;
        public int RoadCellCount { get; private set; }

        /// <summary>Build a connected settlement backbone and short dry shore approaches without changing obstacles.</summary>
        public WorldRoads(WorldVegetation vegetation)
        {
            Vegetation = vegetation ?? throw new ArgumentNullException(nameof(vegetation));
            cells = new RoadKind[Columns * Rows]; blocked = new bool[cells.Length];
            for (int z = 0; z < Rows; z++) for (int x = 0; x < Columns; x++)
            {
                TerrainSurface surface = Terrain.SurfaceAt(x, z);
                blocked[z * Columns + x] = surface == TerrainSurface.Rock || surface == TerrainSurface.Water || vegetation.BlocksCell(x, z);
            }
            var builder = new Builder(this);
            int count = Terrain.Settlements.Count;
            adjacency = new List<int>[count];
            for (int i = 0; i < count; i++) adjacency[i] = new List<int>();
            // Prim's tree over site distances; each selected edge is routed through actual walkable cells.
            // Connect the two home forts first to guarantee a recognizable main trade axis.
            bool planned=Terrain.Settlements.PlannedStarts;
            var joined = new bool[count]; joined[0]=true;
            if (!planned) { AddLink(builder,0,1,RoadKind.Main); joined[1]=true; }
            var nearest = new long[count]; var source = new int[count];
            Array.Fill(nearest, long.MaxValue);
            UpdateNearest(0, joined, nearest, source);
            if (!planned) UpdateNearest(1,joined,nearest,source);
            for (int remaining = count - (planned?1:2); remaining > 0; remaining--)
            {
                int next = -1;
                for (int i = 0; i < count; i++)
                    if (!joined[i] && (next < 0 || nearest[i] < nearest[next])) next = i;
                int first = source[next];
                RoadKind kind = (planned ? Match.IsTownHall(Terrain.Settlements.At(first).Kind) && Match.IsTownHall(Terrain.Settlements.At(next).Kind) :
                    Terrain.Settlements.At(first).Kind!=SettlementKind.Village && Terrain.Settlements.At(next).Kind!=SettlementKind.Village) ? RoadKind.Main : RoadKind.Local;
                AddLink(builder, first, next, kind);
                joined[next] = true; UpdateNearest(next, joined, nearest, source);
            }
            // Add a bounded alternate local route for isolated home nodes where a nearby second site exists.
            if (planned)
                for (int f=0;f<Terrain.Settlements.PlayerCount;f++)
                {
                    if (adjacency[f].Count>=2) continue;
                    int other=-1; long best=long.MaxValue;
                    for (int i=0;i<count;i++)
                    {
                        if (i==f) continue;
                        bool linked=false;
                        foreach (int edge in adjacency[f])
                            if (links[edge].FirstSettlement==i || links[edge].SecondSettlement==i) { linked=true; break; }
                        if (linked) continue;
                        long d=Terrain.Settlements.At(f).Position.DistanceSquared(Terrain.Settlements.At(i).Position);
                        if (d<best) { best=d; other=i; }
                    }
                    if (other>=0 && best<=48000L*48000) AddLink(builder,f,other,RoadKind.Local);
                }
            BuildShoreApproaches(builder);
            foreach (WaterCrossing crossing in Terrain.Hydrology.RiverCrossings())
                if (!blocked[Cell(crossing.FirstBank)] && !blocked[Cell(crossing.SecondBank)] &&
                    (At(crossing.FirstBank) != RoadKind.None || At(crossing.SecondBank) != RoadKind.None)) crossings.Add(crossing);
        }

        /// <summary>Read a stable transport edge by index.</summary>
        public RoadLink LinkAt(int index) => links[index];
        /// <summary>Read a potential port approach by index.</summary>
        public PortApproach PortAt(int index) => ports[index];
        /// <summary>Read a dry-bank crossing candidate; it is not a traversable bridge.</summary>
        public WaterCrossing CrossingAt(int index) => crossings[index];
        /// <summary>Read the road type at a grid cell; out-of-bounds cells have no road.</summary>
        public RoadKind At(int x, int z) => x >= 0 && x < Columns && z >= 0 && z < Rows ? cells[z * Columns + x] : RoadKind.None;
        /// <summary>Read road type at an integer world position.</summary>
        public RoadKind At(Position p) => Terrain.World.Contains(p) ? cells[Cell(p)] : RoadKind.None;

        /// <summary>Find ordered transport link IDs connecting two settlements, without restricting ordinary off-road movement.</summary>
        public bool TryGetTransportRoute(int from, int to, out int[] route)
        {
            route = Array.Empty<int>();
            if (from < 0 || from >= adjacency.Length || to < 0 || to >= adjacency.Length) return false;
            if (from == to) return true;
            var previous = new int[adjacency.Length]; var incoming = new int[adjacency.Length];
            Array.Fill(previous, -1); previous[from] = from;
            var queue = new Queue<int>(); queue.Enqueue(from);
            while (queue.Count != 0 && previous[to] < 0)
            {
                int current = queue.Dequeue();
                foreach (int edge in adjacency[current])
                {
                    RoadLink link = links[edge];
                    int next = link.FirstSettlement == current ? link.SecondSettlement : link.FirstSettlement;
                    if (previous[next] >= 0) continue;
                    previous[next] = current; incoming[next] = edge; queue.Enqueue(next);
                }
            }
            if (previous[to] < 0) return false;
            var reversed = new List<int>();
            for (int i = to; i != from; i = previous[i]) reversed.Add(incoming[i]);
            reversed.Reverse(); route = reversed.ToArray(); return true;
        }

        /// <summary>Inspect current territory owners along one road on demand; ownership never changes movement legality.</summary>
        public RoadExposure GetExposure(int linkIndex, WorldTerritories territories, int faction)
        {
            if (territories == null) throw new ArgumentNullException(nameof(territories));
            if (territories.World.HalfWidth != Terrain.World.HalfWidth || territories.World.HalfDepth != Terrain.World.HalfDepth)
                throw new ArgumentException("Territory dimensions must match the road world.", nameof(territories));
            if (faction < 0 || faction >= territories.PlayerCount) throw new ArgumentOutOfRangeException(nameof(faction));
            int friendly = 0, hostile = 0, neutral = 0, unclaimed = 0, contested = 0;
            foreach (Position p in links[linkIndex].Path)
            {
                int region = territories.RegionAt(p);
                if (region == WorldTerritories.Unclaimed) { unclaimed++; continue; }
                TerritoryState state = territories.At(region);
                if (state.Owner == faction) friendly++; else if (state.Owner < 0) neutral++; else hostile++;
                if (state.Contested) contested++;
            }
            return new RoadExposure(friendly, hostile, neutral, unclaimed, contested);
        }

        /// <summary>Build an unweighted land grid. Roads and highlands do not change movement speed or routing costs.</summary>
        public NavigationGrid CreateNavigation() => new NavigationGrid(blocked, Terrain.World);

        /// <summary>Build the Classic runtime land mask, retaining dry road-generation constraints separately.</summary>
        public NavigationGrid CreateClassicNavigation()
        {
            var mask = (bool[])blocked.Clone();
            for (int z = 0; z < Rows; z++)
                for (int x = 0; x < Columns; x++)
                    if (Terrain.SurfaceAt(x, z) == TerrainSurface.Water &&
                        Terrain.Hydrology.DepthAt(x, z) < WorldHydrology.DeepWaterDepth &&
                        !Vegetation.BlocksCell(x, z))
                        mask[z * Columns + x] = false;
            return new NavigationGrid(mask, Terrain.World);
        }

        /// <summary>Update the closest already-connected site, using stable settlement order for ties.</summary>
        private void UpdateNearest(int id, bool[] joined, long[] nearest, int[] source)
        {
            Position p = Terrain.Settlements.At(id).Position;
            for (int i = 0; i < joined.Length; i++)
            {
                if (joined[i]) continue;
                long distance = p.DistanceSquared(Terrain.Settlements.At(i).Position);
                if (distance < nearest[i] || distance == nearest[i] && id < source[i]) { nearest[i] = distance; source[i] = id; }
            }
        }

        /// <summary>Build an actual cardinal land route for a selected backbone edge.</summary>
        private void AddLink(Builder builder, int a, int b, RoadKind kind)
        {
            Position[] path = builder.Route(Cell(Terrain.Settlements.At(a).Position), Cell(Terrain.Settlements.At(b).Position), kind);
            if (path == null) throw new MapGenerationException("Connected settlement sites have no dry road route.");
            adjacency[a].Add(links.Count); adjacency[b].Add(links.Count);
            links.Add(new RoadLink(a, b, kind, path));
        }

        /// <summary>Attach one nearby reachable dry shore candidate per water-adjacent town or fortress.</summary>
        private void BuildShoreApproaches(Builder builder)
        {
            var shores = new List<Position>(Terrain.Hydrology.ShoreSites());
            var used = new HashSet<int>();
            // Every current settlement belongs to the home land component. Ignore geographically close shores on other islands.
            var reachable = new bool[cells.Length]; var queue = new int[cells.Length];
            int head = 0, tail = 1; queue[0] = Cell(Terrain.Settlements.At(0).Position); reachable[queue[0]] = true;
            while (head < tail)
            {
                int current = queue[head++], x = current % Columns, z = current / Columns;
                if (x > 0) Visit(current - 1);
                if (x + 1 < Columns) Visit(current + 1);
                if (z > 0) Visit(current - Columns);
                if (z + 1 < Rows) Visit(current + Columns);
            }
            for (int id = 0; id < Terrain.Settlements.Count; id++)
            {
                SettlementSite site = Terrain.Settlements.At(id);
                if (!site.NearWater || (Terrain.Settlements.PlannedStarts ? !Match.IsTownHall(site.Kind) : site.Kind == SettlementKind.Village)) continue;
                int start = Cell(site.Position);
                long best = (long)ShoreSearchRadius * ShoreSearchRadius + 1;
                int target = -1;
                foreach (Position shore in shores)
                {
                    int cell = Cell(shore); long distance = site.Position.DistanceSquared(shore);
                    if (!reachable[cell] || used.Contains(cell) || distance >= best) continue;
                    best = distance; target = cell;
                }
                if (target >= 0 && builder.Route(start, target, RoadKind.Local) != null)
                { used.Add(target); ports.Add(new PortApproach(id, Center(target))); }
            }
            void Visit(int cell)
            {
                if (blocked[cell] || reachable[cell]) return;
                reachable[cell] = true; queue[tail++] = cell;
            }
        }

        /// <summary>Map a known in-world position to a row-major cell.</summary>
        private int Cell(Position p) => Terrain.World.ZCell(p.Z, NavigationGrid.CellSize) * Columns + Terrain.World.XCell(p.X, NavigationGrid.CellSize);
        /// <summary>Convert a cell index into its exact world center.</summary>
        private Position Center(int cell) => new Position(cell % Columns * NavigationGrid.CellSize - Terrain.World.HalfWidth + NavigationGrid.CellSize / 2,
            cell / Columns * NavigationGrid.CellSize - Terrain.World.HalfDepth + NavigationGrid.CellSize / 2);

        /// <summary>Reusable deterministic construction search; prefer gentle terrain and reuse existing tracks.</summary>
        private sealed class Builder
        {
            private readonly WorldRoads world;
            private readonly int[] distances, previous, heights, costs;
            private readonly bool[] reservedWalls;
            private readonly CellMinHeap heap;

            /// <summary>Precompute slope sampling and allocate bounded scratch once per world.</summary>
            public Builder(WorldRoads world)
            {
                this.world = world; int count = world.cells.Length;
                distances = new int[count]; previous = new int[count]; heights = new int[count]; costs = new int[count]; heap = new CellMinHeap(count);
                reservedWalls = new bool[count];
                if (world.Terrain.Settlements.PlannedStarts)
                    for (int site=0;site<world.Terrain.Settlements.Count;site++)
                    {
                        var s=world.Terrain.Settlements.At(site);
                        if (!Match.IsTownHall(s.Kind)) continue;
                        foreach (var piece in GeneratedSettlementLayout.Fortifications(s.Position))
                        {
                            if (piece.Kind==ClassicStructureKind.Gate) continue;
                            foreach (int cell in GeneratedSettlementLayout.Footprint(world.Terrain.World,NavigationGrid.CellSize,piece.Position,piece.Span,piece.AlongZ))
                                reservedWalls[cell]=true;
                        }
                    }
                for (int i = 0; i < count; i++)
                {
                    heights[i] = world.Terrain.HeightAt(world.Center(i));
                    costs[i] = world.Terrain.SurfaceAt(i % world.Columns, i / world.Columns) == TerrainSurface.Highland ? 140 : 100;
                }
            }

            /// <summary>Find a minimum construction-cost path, paint its cells and retain its stable ordered geometry.</summary>
            public Position[] Route(int start, int goal, RoadKind kind)
            {
                if (world.blocked[start] || world.blocked[goal]) return null;
                Array.Fill(distances, int.MaxValue); heap.Reset(distances);
                distances[start] = 0; previous[start] = -1; heap.Decrease(start);
                while (heap.Count > 0)
                {
                    int cell = heap.Pop(); if (cell == goal) break;
                    int x = cell % world.Columns, z = cell / world.Columns;
                    if (x > 0) Visit(cell, cell - 1);
                    if (x + 1 < world.Columns) Visit(cell, cell + 1);
                    if (z > 0) Visit(cell, cell - world.Columns);
                    if (z + 1 < world.Rows) Visit(cell, cell + world.Columns);
                }
                if (distances[goal] == int.MaxValue) return null;
                int length = 0;
                for (int i = goal; i >= 0; i = previous[i]) length++;
                var path = new Position[length];
                for (int i = goal; i >= 0; i = previous[i])
                {
                    path[--length] = world.Center(i);
                    if (world.cells[i] == RoadKind.None) world.RoadCellCount++;
                    if ((byte)world.cells[i] < (byte)kind) world.cells[i] = kind;
                }
                return path;
            }

            /// <summary>Relax one dry cardinal edge with strictly positive integer construction cost.</summary>
            private void Visit(int from, int next)
            {
                if (world.blocked[next] || reservedWalls[next]) return;
                int cost = (world.cells[next] == RoadKind.None ? costs[next] : 60) + Math.Abs(heights[from] - heights[next]) / 10;
                int candidate = distances[from] + cost;
                if (candidate >= distances[next]) return;
                distances[next] = candidate; previous[next] = from; heap.Decrease(next);
            }
        }
    }
}
