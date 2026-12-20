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
        private readonly Position[] path;
        public ReadOnlySpan<Position> Path => path;
        internal PortApproach(int settlementId, Position shore, Position[] path)
        { SettlementId = settlementId; Shore = shore; this.path = path; }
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
        public const int GeneratorVersion = 8;
        private const int ShoreSearchRadius = 16000;
        private readonly RoadKind[] cells; // Allocated only for legacy prototype road fixtures.
        public bool HasRoadLayer => cells != null;
        private readonly bool[] blocked;
        private readonly List<int>[] adjacency;
        private readonly int[] roadRegions;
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

        /// <summary>Build dry reachability and shore approaches; roads are confined to legacy fixtures.</summary>
        public WorldRoads(WorldVegetation vegetation)
        {
            Vegetation = vegetation ?? throw new ArgumentNullException(nameof(vegetation));
            blocked = new bool[Columns * Rows];
            if (!Terrain.Settlements.PlannedStarts) cells = new RoadKind[blocked.Length];
            for (int z = 0; z < Rows; z++) for (int x = 0; x < Columns; x++)
            {
                TerrainSurface surface = Terrain.SurfaceAt(x, z);
                blocked[z * Columns + x] = surface == TerrainSurface.Rock || surface == TerrainSurface.Water || vegetation.BlocksCell(x, z);
            }
            var builder = new Builder(this);
            roadRegions = WorldSettlements.LabelRegions(Columns, Rows, builder.CanRouteCell);
            int count = Terrain.Settlements.Count;
            adjacency = new List<int>[count];
            for (int i = 0; i < count; i++) adjacency[i] = new List<int>();
            // Planned maps have free terrain navigation, not a road network.
            // Port approaches remain dry reachability paths, without painting terrain.
            if (HasRoadLayer) BuildLegacyBackbone(builder,count);
            else
                for (int site=0;site<count;site++)
                    if (RegionOfSite(site)==0 || (!WorldSettlements.AllowsIslandStarts(Terrain.Family) && !SharesLandRegion(0,site)))
                        throw new MapGenerationException("Settlement entrance is disconnected from the dry land region.");
            BuildShoreApproaches(builder);
            if (HasRoadLayer)
                foreach (WaterCrossing crossing in Terrain.Hydrology.RiverCrossings())
                    if (!blocked[Cell(crossing.FirstBank)] && !blocked[Cell(crossing.SecondBank)] &&
                        (At(crossing.FirstBank) != RoadKind.None || At(crossing.SecondBank) != RoadKind.None)) crossings.Add(crossing);
        }

        /// <summary>Retain the historical two-home prototype fixture topology.</summary>
        private void BuildLegacyBackbone(Builder builder,int count)
        {
            var joined = new bool[count]; joined[0]=true;
            AddLink(builder,0,1,RoadKind.Main); joined[1]=true;
            var nearest = new long[count]; var source = new int[count];
            Array.Fill(nearest, long.MaxValue);
            UpdateNearest(0, joined, nearest, source);
            UpdateNearest(1,joined,nearest,source);
            for (int remaining = count - 2; remaining > 0; remaining--)
            {
                int next = -1;
                for (int i = 0; i < count; i++)
                    if (!joined[i] && (next < 0 || nearest[i] < nearest[next])) next = i;
                if (nearest[next] == long.MaxValue)
                    throw new MapGenerationException("Settlement is disconnected from the dry road network.");
                int first=source[next];
                RoadKind kind=Terrain.Settlements.At(first).Kind!=SettlementKind.Village &&
                    Terrain.Settlements.At(next).Kind!=SettlementKind.Village ? RoadKind.Main : RoadKind.Local;
                AddLink(builder, first, next, kind);
                joined[next] = true; UpdateNearest(next, joined, nearest, source);
            }
        }

        /// <summary>Read a stable transport edge by index.</summary>
        public RoadLink LinkAt(int index) => links[index];
        /// <summary>Read a potential port approach by index.</summary>
        public PortApproach PortAt(int index) => ports[index];
        /// <summary>Read a dry-bank crossing candidate; it is not a traversable bridge.</summary>
        public WaterCrossing CrossingAt(int index) => crossings[index];
        /// <summary>Read the road type at a grid cell; out-of-bounds cells have no road.</summary>
        public RoadKind At(int x, int z) => HasRoadLayer && x >= 0 && x < Columns && z >= 0 && z < Rows ? cells[z * Columns + x] : RoadKind.None;
        /// <summary>Read road type at an integer world position.</summary>
        public RoadKind At(Position p) => HasRoadLayer && Terrain.World.Contains(p) ? cells[Cell(p)] : RoadKind.None;

        /// <summary>Find legacy road link IDs; planned skirmishes have no road graph. Use SharesLandRegion for dry reachability.</summary>
        public bool TryGetTransportRoute(int from, int to, out int[] route)
        {
            route = Array.Empty<int>();
            if (!HasRoadLayer) return false;
            if (from < 0 || from >= adjacency.Length || to < 0 || to >= adjacency.Length) return false;
            if (from == to) return true;
            // At most 96 sites: a deterministic dense Dijkstra avoids heap allocation and
            // chooses the shortest physical road distance rather than the fewest graph edges.
            var previous = new int[adjacency.Length]; var incoming = new int[adjacency.Length];
            var distances = new long[adjacency.Length]; var visited = new bool[adjacency.Length];
            Array.Fill(previous, -1); Array.Fill(distances, long.MaxValue);
            previous[from] = from; distances[from] = 0;
            for (int step = 0; step < adjacency.Length; step++)
            {
                int current = -1;
                for (int i = 0; i < adjacency.Length; i++)
                    if (!visited[i] && distances[i] != long.MaxValue &&
                        (current < 0 || distances[i] < distances[current])) current = i;
                if (current < 0 || current == to) break;
                visited[current] = true;
                foreach (int edge in adjacency[current])
                {
                    RoadLink link = links[edge];
                    int next = link.FirstSettlement == current ? link.SecondSettlement : link.FirstSettlement;
                    long candidate = distances[current] + link.Length;
                    if (visited[next] || candidate >= distances[next]) continue;
                    distances[next] = candidate; previous[next] = current; incoming[next] = edge;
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
                if (joined[i] || RegionOfSite(i) != RegionOfSite(id)) continue;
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
            // Favor the common navigable basin over small isolated lakes. Keep a
            // local fallback if an island has no port candidate on that basin.
            int[] basins=null; int[] basinSizes=null;
            bool archipelago=Terrain.Settlements.PlannedStarts && WorldSettlements.AllowsIslandStarts(Terrain.Family);
            if (archipelago)
            {
                basins=WorldSettlements.LabelRegions(Columns,Rows,i=>Terrain.Hydrology.IsNavigable(i%Columns,i/Columns));
                int largestLabel=0;
                foreach (int label in basins) largestLabel=Math.Max(largestLabel,label);
                basinSizes=new int[largestLabel+1];
                foreach (int label in basins) if (label>0) basinSizes[label]++;
            }
            int BasinSize(int cell)
            {
                if (basins==null) return 0;
                int x=cell%Columns,z=cell/Columns;
                for (int direction=0;direction<4;direction++)
                {
                    int nx=x+(direction==0?-1:direction==1?1:0),nz=z+(direction==2?-1:direction==3?1:0);
                    if ((uint)nx>=Columns || (uint)nz>=Rows) continue;
                    int label=basins[nz*Columns+nx];
                    if (label>0) return basinSizes[label];
                }
                return 0;
            }
            for (int id = 0; id < Terrain.Settlements.Count; id++)
            {
                SettlementSite site = Terrain.Settlements.At(id);
                if (!site.NearWater || (Terrain.Settlements.PlannedStarts ? !Match.IsTownHall(site.Kind) : site.Kind == SettlementKind.Village)) continue;
                int start = Cell(site.Position);
                bool planned = Terrain.Settlements.PlannedStarts;
                int radius = planned ? GeneratedSettlementLayout.PortSearchRadius : ShoreSearchRadius;
                long best = (long)radius * radius + 1;
                int target = -1, bestBasin=0;
                foreach (Position shore in shores)
                {
                    int cell = Cell(shore); long distance = site.Position.DistanceSquared(shore);
                    if (roadRegions[cell] != roadRegions[start] || roadRegions[cell] == 0 || used.Contains(cell) || distance > (long)radius*radius) continue;
                    int basin=BasinSize(cell);
                    // On open maps favor a shore around 38 m away without losing a viable island port.
                    long score = planned && Terrain.World.HalfWidth >= 192000
                        ? Math.Abs(distance - 38000L * 38000) : distance;
                    if (basin<bestBasin || basin==bestBasin && score>=best) continue;
                    if (planned)
                    {
                        if (!GeneratedSettlementLayout.PortClear(shore, Terrain.Settlements) || !HasNavigableWater(shore)) continue;
                        bool overlapsPort = false;
                        foreach (var existing in ports)
                            if (existing.Shore.DistanceSquared(shore) < 8000L * 8000) { overlapsPort = true; break; }
                        if (overlapsPort) continue;
                    }
                    best = score; target = cell; bestBasin=basin;
                }
                if (target >= 0)
                {
                    Position[] path = builder.Route(start, target, RoadKind.Local);
                    if (path != null) { used.Add(target); ports.Add(new PortApproach(id, Center(target), path)); }
                }
            }

        }

        /// <summary>Return a stable dry construction component for a planned settlement.</summary>
        internal int RegionOfSite(int site) => roadRegions[Cell(Terrain.Settlements.At(site).Position)];

        /// <summary>Check open land reachability between settlement entrances without a road network.</summary>
        public bool SharesLandRegion(int first,int second)
        {
            int count=Terrain.Settlements.Count;
            if ((uint)first>=count || (uint)second>=count) return false;
            int region=RegionOfSite(first);
            return region>0 && region==RegionOfSite(second);
        }

        /// <summary>Require a cardinal launch cell usable by a vessel, not merely a wet bank.</summary>
        internal bool HasNavigableWater(Position shore)
        {
            int x = Terrain.World.XCell(shore.X, NavigationGrid.CellSize);
            int z = Terrain.World.ZCell(shore.Z, NavigationGrid.CellSize);
            return x > 0 && Terrain.Hydrology.IsNavigable(x - 1, z) ||
                x + 1 < Columns && Terrain.Hydrology.IsNavigable(x + 1, z) ||
                z > 0 && Terrain.Hydrology.IsNavigable(x, z - 1) ||
                z + 1 < Rows && Terrain.Hydrology.IsNavigable(x, z + 1);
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
            private readonly bool[] reservedBuildings;
            private readonly CellMinHeap heap;

            /// <summary>Precompute slope sampling and allocate bounded scratch once per world.</summary>
            public Builder(WorldRoads world)
            {
                this.world = world; int count = world.blocked.Length;
                distances = new int[count]; previous = new int[count]; heights = new int[count]; costs = new int[count]; heap = new CellMinHeap(count);
                reservedBuildings = new bool[count];
                if (world.Terrain.Settlements.PlannedStarts)
                    for (int site=0;site<world.Terrain.Settlements.Count;site++)
                    {
                        var s=world.Terrain.Settlements.At(site);
                        foreach (int cell in GeneratedSettlementLayout.RoadReservations(world.Terrain.World, s))
                            reservedBuildings[cell] = true;
                    }
                for (int i = 0; i < count; i++)
                {
                    heights[i] = world.Terrain.HeightAt(world.Center(i));
                    costs[i] = world.Terrain.SurfaceAt(i % world.Columns, i / world.Columns) == TerrainSurface.Highland ? 140 : 100;
                }
            }

            /// <summary>Use the exact construction mask for reachability and path endpoints.</summary>
            public bool CanRouteCell(int cell) => !world.blocked[cell] && !reservedBuildings[cell];

            /// <summary>Find a dry path; only legacy fixtures paint its cells.</summary>
            public Position[] Route(int start, int goal, RoadKind kind)
            {
                if (!CanRouteCell(start) || !CanRouteCell(goal)) return null;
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
                    if (world.HasRoadLayer)
                    {
                        if (world.cells[i] == RoadKind.None) world.RoadCellCount++;
                        if ((byte)world.cells[i] < (byte)kind) world.cells[i] = kind;
                    }
                }
                return path;
            }

            /// <summary>Relax one dry cardinal edge with strictly positive integer construction cost.</summary>
            private void Visit(int from, int next)
            {
                if (!CanRouteCell(next)) return;
                int cost = (!world.HasRoadLayer || world.cells[next] == RoadKind.None ? costs[next] : 60) + Math.Abs(heights[from] - heights[next]) / 10;
                int candidate = distances[from] + cost;
                if (candidate >= distances[next]) return;
                distances[next] = candidate; previous[next] = from; heap.Decrease(next);
            }
        }
    }
}
