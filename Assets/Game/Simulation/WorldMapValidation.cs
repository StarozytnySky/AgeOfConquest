using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    /// <summary>One aggregated invariant failure or non-fatal quality observation.</summary>
    public sealed class MapValidationIssue
    {
        public string Code { get; }
        public string Message { get; }
        public bool IsError { get; }
        internal MapValidationIssue(string code, string message, bool error)
        { Code = code; Message = message; IsError = error; }
    }

    public enum MapQuality { Playable, PlayableWithWarnings, Rejected }

    /// <summary>Measured cardinal distances for a single planned start; -1 means unavailable.</summary>
    public readonly struct PlayerMapAccess
    {
        public readonly int Player, NearestNeutralCells, NearestFoodCells, NearestShoreCells, NearestForestCells;
        internal PlayerMapAccess(int player, int neutral, int food, int shore, int forest)
        { Player = player; NearestNeutralCells = neutral; NearestFoodCells = food; NearestShoreCells = shore; NearestForestCells = forest; }
    }

    /// <summary>Observed land-to-water contacts, not a promise of an existing port or crossing.
    /// Land IDs are validator flood labels; water IDs are the hydrology's stable region IDs.</summary>
    public readonly struct MapRegionContact
    {
        public readonly int LandRegion, WaterRegion, ShoreEdges, NavigableEdges;
        internal MapRegionContact(int land, int water, int shores, int navigable)
        { LandRegion = land; WaterRegion = water; ShoreEdges = shores; NavigableEdges = navigable; }
    }

    /// <summary>Public read-only metrics of a single generated map, independent of Unity.</summary>
    public sealed class MapValidationReport
    {
        private readonly List<MapValidationIssue> issues = new List<MapValidationIssue>();
        public int ValidatorVersion => WorldMapValidator.Version;
        public int Seed { get; }
        public MapFamily Family { get; }
        public int Columns { get; }
        public int Rows { get; }
        public int TotalCells => Columns * Rows;
        public int WaterCells { get; internal set; }
        public int SeaCells { get; internal set; }
        public int RiverCells { get; internal set; }
        public int LakeCells { get; internal set; }
        public int WaterComponents { get; internal set; }
        public int RockCells { get; internal set; }
        public int WalkableCells { get; internal set; }
        public int HomeComponentCells { get; internal set; }
        public int LandComponents { get; internal set; }
        public IReadOnlyList<MapRegionContact> RegionContacts { get; internal set; } = Array.Empty<MapRegionContact>();
        public IReadOnlyList<int> SettlementLandRegions { get; internal set; } = Array.Empty<int>();
        public int RequestedSettlements { get; internal set; }
        public int ActualSettlements { get; internal set; }
        public int PlannedPlayers { get; internal set; } = 2;
        public int MinimumHomeDistanceCells { get; internal set; } = -1;
        public int MinimumNeutralDistanceCells { get; internal set; } = -1;
        public int MaximumNeutralDistanceCells { get; internal set; } = -1;
        public IReadOnlyList<PlayerMapAccess> PlayerAccess { get; internal set; } = Array.Empty<PlayerMapAccess>();
        public int RoadCells { get; internal set; }
        public int TreeCells { get; internal set; }
        public int HomeDistanceCells { get; internal set; } = -1;
        public int FirstHomeArea { get; internal set; }
        public int SecondHomeArea { get; internal set; }
        public int FirstNeutralDistance { get; internal set; } = -1;
        public int SecondNeutralDistance { get; internal set; } = -1;
        public int FirstNearerNeutrals { get; internal set; }
        public int SecondNearerNeutrals { get; internal set; }
        public int EquidistantNeutrals { get; internal set; }
        public int FirstWaterDistance { get; internal set; } = -1;
        public int SecondWaterDistance { get; internal set; } = -1;
        public int FirstForestAccessDistance { get; internal set; } = -1;
        public int SecondForestAccessDistance { get; internal set; } = -1;
        public int FirstSpawnCells { get; internal set; }
        public int SecondSpawnCells { get; internal set; }
        public string Fingerprint { get; internal set; } = "";
        public string GeographyFingerprint { get; internal set; } = "";
        public int ErrorCount { get; private set; }
        public int WarningCount => issues.Count - ErrorCount;
        /// <summary>Count objective starting-position balance diagnostics separately from other quality observations.</summary>
        public int BalanceWarningCount
        {
            get
            {
                int count=0;
                foreach (var issue in issues)
                    if (!issue.IsError && issue.Code.EndsWith("_balance",StringComparison.Ordinal)) count++;
                return count;
            }
        }
        public bool IsPlayable => ErrorCount == 0;
        public MapQuality Quality => !IsPlayable ? MapQuality.Rejected :
            WarningCount == 0 ? MapQuality.Playable : MapQuality.PlayableWithWarnings;
        public IReadOnlyList<MapValidationIssue> Issues => issues.AsReadOnly();
        /// <summary>Construct an initially empty report, including failed generation attempts.</summary>
        internal MapValidationReport(WorldLayout world, int seed, MapFamily family)
        { Seed = seed; Family = family; Columns = world.Columns(ProceduralTerrain.Step); Rows = world.Rows(ProceduralTerrain.Step); }
        /// <summary>Record one diagnostic; warnings never cause a playable map to be discarded.</summary>
        internal void Add(string code, string message, bool error = true)
        { issues.Add(new MapValidationIssue(code, message, error)); if (error) ErrorCount++; }
    }

    /// <summary>Validate the final static land mask, settlements, transport, hydrology and vegetation.
    /// No pathfinding cache, simulation ticks or floating-point arithmetic are required.</summary>
    public static class WorldMapValidator
    {
        public const int Version = 7;

        /// <summary>Inspect the exact navigation grid that will be passed into the match.</summary>
        public static MapValidationReport Validate(WorldRoads roads, NavigationGrid navigation)
        {
            if (roads == null) throw new ArgumentNullException(nameof(roads));
            if (navigation == null) throw new ArgumentNullException(nameof(navigation));
            var terrain = roads.Terrain; var world = terrain.World; var sites = terrain.Settlements;
            var report = new MapValidationReport(world, terrain.Seed, terrain.Family)
            { RequestedSettlements = sites.RequestedCount, ActualSettlements = sites.Count, PlannedPlayers=sites.PlayerCount };
            int w = terrain.Columns, h = terrain.Rows, n = w * h;
            if (navigation.World.HalfWidth != world.HalfWidth || navigation.World.HalfDepth != world.HalfDepth)
            { report.Add("navigation_dimensions", "Navigation and terrain dimensions disagree."); return report; }
            if (navigation.Revision != 0)
            { report.Add("navigation_mutated", "Validation requires a fresh static navigation grid."); return report; }

            var walk = new bool[n]; var wetMask = new bool[n]; var seenPlant = new bool[n];
            int maskErrors = 0, waterErrors = 0, roadErrors = 0, plants = 0, trees = 0, plantErrors = 0;
            ulong hash = 14695981039346656037UL;
            Mix(ref hash, Version); Mix(ref hash, terrain.Seed); Mix(ref hash, (int)terrain.Family);
            Mix(ref hash, ProceduralTerrain.GeneratorVersion); Mix(ref hash, WorldVegetation.GeneratorVersion);
            Mix(ref hash, WorldSettlements.GeneratorVersion); Mix(ref hash, WorldRoads.GeneratorVersion);
            Mix(ref hash, WorldTerritories.GeneratorVersion);
            if (sites.PlannedStarts) Mix(ref hash,GeneratedSettlementLayout.Version);
            if (terrain.World.ClassicTowns) Mix(ref hash,47);
            Mix(ref hash, w); Mix(ref hash, h); Mix(ref hash,sites.PlayerCount); Mix(ref hash,sites.PlannedStarts?1:0);
            for (int z = 0; z <= h; z++) for (int x = 0; x <= w; x++) Mix(ref hash, terrain.VertexHeight(x, z));
            for (int z = 0; z < h; z++) for (int x = 0; x < w; x++)
            {
                int i = z * w + x;
                TerrainSurface surface = terrain.SurfaceAt(x, z);
                WaterKind water = terrain.Hydrology.KindAt(x, z);
                int depth = terrain.Hydrology.DepthAt(x, z), region = terrain.Hydrology.RegionAt(x, z);
                bool tree = roads.Vegetation.BlocksCell(x, z);
                bool wet = surface == TerrainSurface.Water;
                if (wet) { report.WaterCells++; wetMask[i] = true; }
                if (water == WaterKind.Sea) report.SeaCells++;
                else if (water == WaterKind.River) report.RiverCells++;
                else if (water == WaterKind.Lake) report.LakeCells++;
                if (surface == TerrainSurface.Rock) report.RockCells++;
                if (tree) report.TreeCells++;
                if (wet != (water != WaterKind.None) || (wet ? depth <= 0 || depth > WorldHydrology.MaximumDepth ||
                    region <= 0 || region > terrain.Hydrology.RegionCount : depth != 0 || region != 0)) waterErrors++;
                if (wet && (x > 0 && terrain.Hydrology.KindAt(x - 1, z) != WaterKind.None && terrain.Hydrology.RegionAt(x - 1, z) != region ||
                    z > 0 && terrain.Hydrology.KindAt(x, z - 1) != WaterKind.None && terrain.Hydrology.RegionAt(x, z - 1) != region)) waterErrors++;
                bool expected = !wet && surface != TerrainSurface.Rock && !tree;
                walk[i] = !navigation.IsBlocked(x, z);
                if (walk[i]) report.WalkableCells++;
                if (walk[i] != expected || navigation.IsStaticBlocked(x, z) == expected) maskErrors++;
                RoadKind road = roads.At(x, z);
                if (road != RoadKind.None) { report.RoadCells++; if (!walk[i]) roadErrors++; }
                if (navigation.SpeedPercentAt(navigation.GetCellCenter(x, z)) != 100) roadErrors++;
                Mix(ref hash, (int)surface); Mix(ref hash, (int)water); Mix(ref hash, depth); Mix(ref hash, region);
                Mix(ref hash, tree ? 1 : 0); Mix(ref hash, (int)road); Mix(ref hash, walk[i] ? 1 : 0);
            }
            if (report.WaterCells != terrain.Hydrology.WaterCellCount || waterErrors > 0)
                report.Add("hydrology", $"Water classification, depths or region labels disagree ({waterErrors} checks).");
            bool inland = terrain.Family == MapFamily.Continent || terrain.Family == MapFamily.Mountainous;
            if (inland ? report.SeaCells != 0 || report.RiverCells == 0 || report.LakeCells == 0 :
                report.SeaCells == 0 || report.RiverCells != 0 || report.LakeCells != 0)
                report.Add("water_family", "Water types do not match the selected map family.");
            if (maskErrors > 0) report.Add("land_mask", $"{maskErrors} navigation cells disagree with terrain or trees.");
            if (roadErrors > 0 || report.RoadCells != roads.RoadCellCount ||
                terrain.Settlements.PlannedStarts && (roads.HasRoadLayer || report.RoadCells != 0 || roads.LinkCount != 0 || roads.CrossingCount != 0))
                report.Add("road_mask", $"{roadErrors} road mask or uniform-speed checks failed.");
            for (int chunk = 0; chunk < world.ChunkCount; chunk++)
                foreach (Plant plant in roads.Vegetation.PlantsInChunk(chunk))
                {
                    plants++; if (plant.BlocksMovement) trees++;
                    Mix(ref hash, plant.Position.X); Mix(ref hash, plant.Position.Z); Mix(ref hash, (int)plant.Kind);
                    Mix(ref hash, plant.Height); Mix(ref hash, plant.Rotation); Mix(ref hash, plant.BlocksMovement ? 1 : 0);
                    if (!world.Contains(plant.Position)) { plantErrors++; continue; }
                    int i = Cell(world, w, plant.Position), x = i % w, z = i / w;
                    TerrainSurface surface = terrain.SurfaceAt(x, z);
                    if (world.ChunkAt(plant.Position) != chunk || seenPlant[i] || surface == TerrainSurface.Water ||
                        surface == TerrainSurface.Rock || plant.BlocksMovement != roads.Vegetation.BlocksCell(x, z) ||
                        plant.IsTree != plant.BlocksMovement) plantErrors++;
                    seenPlant[i] = true;
                }
            if (plantErrors > 0 || plants != roads.Vegetation.PlantCount || trees != roads.Vegetation.TreeCount || trees != report.TreeCells)
                report.Add("vegetation", $"{plantErrors} plant placement checks failed or counts disagree.");

            var queue = new int[n]; var labels = new int[n];
            var waterLabels = new int[n]; var regionIds = new HashSet<int>();
            for (int i = 0; i < n; i++)
            {
                if (!wetMask[i] || waterLabels[i] != 0) continue;
                int label = ++report.WaterComponents;
                int count = Flood(wetMask, w, h, i, queue, waterLabels, label, null);
                int declared = terrain.Hydrology.RegionAt(i % w, i / w);
                if (!regionIds.Add(declared)) waterErrors++;
                for (int j = 0; j < count; j++)
                    if (terrain.Hydrology.RegionAt(queue[j] % w, queue[j] / w) != declared) waterErrors++;
            }
            if (report.WaterComponents != terrain.Hydrology.RegionCount || waterErrors > 0 ||
                (inland && report.WaterComponents != 1))
                report.Add("water_connectivity", "Water region labels disagree with connectivity or the inland river and lake are disconnected.");
            for (int i = 0; i < n; i++)
            {
                if (!walk[i] || labels[i] != 0) continue;
                int label = ++report.LandComponents;
                Flood(walk, w, h, i, queue, labels, label, null);
            }
            report.RegionContacts = BuildRegionContacts(terrain, labels);
            int expectedComponents = terrain.Family == MapFamily.SmallIslands ? 4 :
                terrain.Family == MapFamily.LargeIslands ? 2 : terrain.Family == MapFamily.Mediterranean ? 3 : 1;
            if (report.LandComponents != expectedComponents)
                report.Add("land_topology", $"Expected {expectedComponents} land components; found {report.LandComponents}.", false);
            if (report.WalkableCells <= report.RoadCells)
                report.Add("offroad_access", "No traversable off-road land remains.");
            if (sites.Count < (sites.PlannedStarts ? sites.PlayerCount+3 : WorldSettlements.MinimumCount) || sites.Count > sites.RequestedCount)
                report.Add("settlement_count", "Settlement count is outside its supported target range.");
            else if (!sites.ReachedTarget)
                report.Add("settlement_shortfall", $"Placed {sites.Count} of {sites.RequestedCount} requested settlements.", false);
            var positions = new HashSet<int>(); int[] siteCells = new int[sites.Count];
            int siteErrors = 0;
            var state = new List<SettlementState>(sites.Count);
            for (int i = 0; i < sites.Count; i++)
            {
                SettlementSite site = sites.At(i);
                Mix(ref hash, site.Id); Mix(ref hash, site.Position.X); Mix(ref hash, site.Position.Z);
                if (world.ClassicTowns && Match.IsTownHall(site.Kind)) Mix(ref hash, world.TownVariant(site));
                Mix(ref hash, (int)site.Kind); Mix(ref hash, site.HomeFaction); Mix(ref hash, site.NearWater ? 1 : 0);
                int cell = Cell(world, w, site.Position); siteCells[i] = cell;
                if (!world.Contains(site.Position) || !walk[cell] || !positions.Add(cell) || site.Id != i ||
                    site.HomeFaction != (i < sites.PlayerCount ? i : -1) || (i < sites.PlayerCount && site.Kind != SettlementKind.Fortress) ||
                    site.NearWater != HasWaterNearby(terrain, cell, GeneratedSettlementLayout.WaterSearchCells(site.Kind, sites.PlannedStarts))) siteErrors++;
                if (sites.PlannedStarts || i >= WorldSettlements.MinimumCount)
                {
                    if (!HasExtraSitePad(terrain, walk, cell,sites.PlannedStarts?GeneratedSettlementLayout.PadCells(site.Kind):WorldSettlements.SitePadCells,
                        sites.PlannedStarts?GeneratedSettlementLayout.MaximumRise(site.Kind):WorldSettlements.MaximumSiteRise)) siteErrors++;
                    for (int j = 0; j < i; j++)
                        if (sites.PlannedStarts ? !GeneratedSettlementLayout.Separated(site.Position,site.Kind,sites.At(j).Position,sites.At(j).Kind) :
                            site.Position.DistanceSquared(sites.At(j).Position) < (long)WorldSettlements.ExtraSeparation * WorldSettlements.ExtraSeparation) siteErrors++;
                }
                state.Add(new SettlementState { Id = i, Owner = site.HomeFaction, HomeFaction = site.HomeFaction,
                    Kind = site.Kind, Fortress = site.Kind == SettlementKind.Fortress, Position = site.Position, CaptureFaction = -1 });
            }
            var settlementRegions = new int[siteCells.Length];
            for (int i = 0; i < siteCells.Length; i++) settlementRegions[i] = labels[siteCells[i]];
            report.SettlementLandRegions = Array.AsReadOnly(settlementRegions);
            if (sites.PlannedStarts && siteErrors==0) ValidateModularLayout(roads,walk,report);
            if (siteErrors > 0) report.Add("settlement_sites", $"{siteErrors} settlement identity, separation or placement checks failed.");
            if (sites.Count >= 2 && siteErrors == 0)
            {
                var a = new int[n]; var b = new int[n]; Array.Fill(a, -1); Array.Fill(b, -1);
                int home = siteCells[0];
                report.HomeComponentCells = Flood(walk, w, h, home, queue, null, 0, a);
                Flood(walk, w, h, siteCells[1], queue, null, 0, b);
                report.HomeDistanceCells = a[siteCells[1]];
                int disconnected = 0;
                foreach (int i in siteCells) if (a[i] < 0) disconnected++;
                bool islands = sites.PlannedStarts && WorldSettlements.AllowsIslandStarts(terrain.Family);
                if (!islands && (disconnected > 0 || report.HomeDistanceCells <= 0))
                    report.Add("settlement_connectivity", $"{disconnected} sites cannot be reached from the first home.");
                for (int i = 0; i < n; i++)
                {
                    if (a[i] < 0 || b[i] < 0) continue;
                    if (a[i] < b[i]) report.FirstHomeArea++;
                    else if (b[i] < a[i]) report.SecondHomeArea++;
                    int x = i % w, z = i / w;
                    if (IsShore(terrain, x, z))
                    {
                        report.FirstWaterDistance = MinimumDistance(report.FirstWaterDistance, a[i]);
                        report.SecondWaterDistance = MinimumDistance(report.SecondWaterDistance, b[i]);
                    }
                    if (roads.Vegetation.BlocksCell(x - 1, z) || roads.Vegetation.BlocksCell(x + 1, z) ||
                        roads.Vegetation.BlocksCell(x, z - 1) || roads.Vegetation.BlocksCell(x, z + 1))
                    {
                        report.FirstForestAccessDistance = MinimumDistance(report.FirstForestAccessDistance, a[i]);
                        report.SecondForestAccessDistance = MinimumDistance(report.SecondForestAccessDistance, b[i]);
                    }
                }
                for (int i = sites.PlayerCount; i < sites.Count; i++)
                {
                    int da = a[siteCells[i]], db = b[siteCells[i]];
                    if (da < 0 || db < 0) continue;
                    report.FirstNeutralDistance = MinimumDistance(report.FirstNeutralDistance, da);
                    report.SecondNeutralDistance = MinimumDistance(report.SecondNeutralDistance, db);
                    if (da < db) report.FirstNearerNeutrals++;
                    else if (db < da) report.SecondNearerNeutrals++;
                    else report.EquidistantNeutrals++;
                }
                ValidateStarts(terrain, navigation, labels, report);
                if (islands) ValidateIslandConnections(roads, report);
                if (sites.PlannedStarts) ValidatePlannedBalance(roads,sites,walk,w,h,siteCells,queue,report);
                if (!sites.PlannedStarts && Imbalanced(report.FirstHomeArea, report.SecondHomeArea))
                    report.Add("home_area_balance", "One home has more than twice the nearer walkable area of the other.", false);
                if (!sites.PlannedStarts && Imbalanced(report.FirstNeutralDistance, report.SecondNeutralDistance))
                    report.Add("neutral_distance_balance", "Nearest neutral settlement distances differ by more than 2:1.", false);
                if (!sites.PlannedStarts && Imbalanced(report.FirstNearerNeutrals, report.SecondNearerNeutrals))
                    report.Add("neutral_count_balance", "Nearby neutral settlement counts are uneven.", false);
                if (!sites.PlannedStarts && Imbalanced(report.FirstWaterDistance, report.SecondWaterDistance))
                    report.Add("water_access_balance", "Nearest reachable shore distances differ by more than 2:1.", false);
                if (!sites.PlannedStarts && Imbalanced(report.FirstForestAccessDistance, report.SecondForestAccessDistance))
                    report.Add("forest_access_balance", "Nearest reachable forest-edge distances differ by more than 2:1.", false);
                var territories = new WorldTerritories(world, terrain, state,sites.PlayerCount);
                int excluded = 0, assigned = 0; var counts = new int[sites.Count];
                for (int z = 0; z < h; z++) for (int x = 0; x < w; x++)
                {
                    int region = territories.RegionAt(x, z);
                    TerrainSurface surface = terrain.SurfaceAt(x, z);
                    bool dry = surface != TerrainSurface.Water && surface != TerrainSurface.Rock;
                    if (!dry && region != WorldTerritories.Unclaimed) excluded++;
                    if (region >= 0 && region < counts.Length) { counts[region]++; assigned++; }
                    Mix(ref hash, region);
                }
                for (int i = 0; i < counts.Length; i++)
                    if (territories.At(i).CellCount != counts[i] || territories.RegionAt(sites.At(i).Position) != i ||
                        territories.At(i).Owner != sites.At(i).HomeFaction) excluded++;
                int owned=territories.OwnedCells(-1);
                for (int f=0;f<sites.PlayerCount;f++) owned+=territories.OwnedCells(f);
                if (excluded > 0 || assigned + territories.UnclaimedCellCount != territories.ClaimableCellCount || owned!=assigned)
                    report.Add("territories", "Territory regions or area totals disagree with the land mask.");
            }
            ValidateRoads(roads, navigation, siteCells, report, ref hash);
            // Geography identity deliberately excludes trees, roads and vegetation density.
            // Full identity also observes the actual vertex height field, previously omitted.
            ulong geography = 14695981039346656037UL;
            Mix(ref geography, terrain.Seed); Mix(ref geography, (int)terrain.Family);
            Mix(ref geography, w); Mix(ref geography, h); Mix(ref geography, sites.PlayerCount);
            Mix(ref geography, sites.PlannedStarts ? GeneratedSettlementLayout.Version : 0);
            if (terrain.World.ClassicTowns) Mix(ref geography,47);
            for (int z = 0; z <= h; z++)
                for (int x = 0; x <= w; x++)
                {
                    int height = terrain.VertexHeight(x, z);
                    Mix(ref geography, height); Mix(ref hash, height);
                    if (x == w || z == h) continue;
                    Mix(ref geography, (int)terrain.SurfaceAt(x, z));
                    Mix(ref geography, (int)terrain.Hydrology.KindAt(x, z));
                    Mix(ref geography, terrain.Hydrology.DepthAt(x, z));
                }
            for (int i = 0; i < sites.Count; i++)
            {
                var site = sites.At(i);
                Mix(ref geography, site.Id); Mix(ref geography, site.Position.X); Mix(ref geography, site.Position.Z);
                Mix(ref geography, (int)site.Kind); Mix(ref geography, site.HomeFaction);
            }
            report.GeographyFingerprint = geography.ToString("X16", System.Globalization.CultureInfo.InvariantCulture);
            report.Fingerprint = hash.ToString("X16", System.Globalization.CultureInfo.InvariantCulture);
            return report;
        }

        /// <summary>Build a stable bipartite graph by scanning each cardinal shoreline once.
        /// Count both ordinary shore contacts and contacts that admit the default vessel draft.</summary>
        private static IReadOnlyList<MapRegionContact> BuildRegionContacts(ProceduralTerrain terrain, int[] land)
        {
            int w = terrain.Columns, h = terrain.Rows;
            var pairs = new SortedDictionary<long, MapRegionContact>();
            for (int cell = 0; cell < land.Length; cell++)
            {
                if (land[cell] == 0) continue;
                int x = cell % w, z = cell / w;
                if (x > 0) Add(land[cell], x - 1, z);
                if (x + 1 < w) Add(land[cell], x + 1, z);
                if (z > 0) Add(land[cell], x, z - 1);
                if (z + 1 < h) Add(land[cell], x, z + 1);
            }
            return new List<MapRegionContact>(pairs.Values).AsReadOnly();

            void Add(int region, int x, int z)
            {
                int water = terrain.Hydrology.RegionAt(x, z);
                if (water == 0) return;
                long key = ((long)region << 32) | (uint)water;
                pairs.TryGetValue(key, out var previous);
                pairs[key] = new MapRegionContact(region, water, previous.ShoreEdges + 1,
                    previous.NavigableEdges + (terrain.Hydrology.IsNavigable(x, z) ? 1 : 0));
            }
        }

        /// <summary>Independently verify the settlement's radius-dependent water-proximity hint.</summary>
        private static bool HasWaterNearby(ProceduralTerrain terrain, int cell, int radius)
        {
            int w = terrain.Columns, h = terrain.Rows, x = cell % w, z = cell / w;
            for (int dz = -radius; dz <= radius; dz++) for (int dx = -radius; dx <= radius; dx++)
                if (dx * dx + dz * dz <= radius * radius && x + dx >= 0 && x + dx < w && z + dz >= 0 && z + dz < h &&
                    terrain.Hydrology.KindAt(x + dx, z + dz) != WaterKind.None) return true;
            return false;
        }

        /// <summary>Verify the full dry, clear pad and maximum vertex relief of additional settlements.</summary>
        private static bool HasExtraSitePad(ProceduralTerrain terrain, bool[] walk, int cell,int pad,int maximumRise)
        {
            int w = terrain.Columns, h = terrain.Rows, x = cell % w, z = cell / w;
            if (x < pad || z < pad || x + pad >= w || z + pad >= h) return false;
            for (int dz = -pad; dz <= pad; dz++) for (int dx = -pad; dx <= pad; dx++)
                if (!walk[(z + dz) * w + x + dx]) return false;
            int low = int.MaxValue, high = int.MinValue;
            for (int dz = -pad; dz <= pad + 1; dz++) for (int dx = -pad; dx <= pad + 1; dx++)
            {
                int height = terrain.VertexHeight(x + dx, z + dz);
                low = Math.Min(low, height); high = Math.Max(high, height);
            }
            return high - low <= maximumRise;
        }

        /// <summary>Prove every planned fortification cell is unique, dry, and protected;
        /// construction roads must use gate openings, not pass through solid walls or towers.</summary>
        private static void ValidateModularLayout(WorldRoads roads,bool[] walk,MapValidationReport report)
        {
            var terrain=roads.Terrain; var world=terrain.World;
            int width=terrain.Columns, faults=0;
            var claimed=new HashSet<int>();
            for (int i=0;i<terrain.Settlements.Count;i++)
            {
                var site=terrain.Settlements.At(i);
                foreach (int cell in GeneratedSettlementLayout.RoadReservations(world, site))
                    if (!walk[cell] || roads.At(cell % width, cell / width) != RoadKind.None) faults++;
                var centerCells=new HashSet<int>();
                foreach (int cell in GeneratedSettlementLayout.CenterFootprint(world,site.Position,site.Kind,site.Id))
                    if (!walk[cell] || !centerCells.Add(cell) || !claimed.Add(cell)) faults++;
                if (centerCells.Contains(Cell(world,width,site.Position))) faults++;
                if (!Match.IsTownHall(site.Kind))
                {
                    if (!HasSettlementEntranceAccess(world,site)) faults++;
                    continue;
                }
                foreach (var piece in GeneratedSettlementLayout.Fortifications(site.Position,site.Id,world.ClassicTowns))
                    foreach (int cell in GeneratedSettlementLayout.Footprint(world,NavigationGrid.CellSize,piece.Position,piece.Span,piece.AlongZ))
                    {
                        if (!walk[cell] || !claimed.Add(cell)) faults++;
                        if (piece.Kind!=ClassicStructureKind.Gate)
                        {
                            if (roads.At(cell%width,cell/width)!=RoadKind.None) faults++;
                        }
                    }
                for (int variant = 0; variant < 4; variant++)
                {
                    var civic = new HashSet<int>(centerCells);
                    for (int service = 0; service < ClassicResearch.ServiceCount; service++)
                        foreach (int cell in GeneratedSettlementLayout.BuildingReservation(world,
                            GeneratedSettlementLayout.ServicePosition(site.Position, service, variant,world.ClassicTowns), GeneratedSettlementLayout.ServiceRadiusX(service), GeneratedSettlementLayout.ServiceRadiusCells))
                            if (!walk[cell] || claimed.Contains(cell) || !civic.Add(cell)) faults++;
                    if (site.HomeFaction >= 0)
                        for (int unit = 0; unit < Match.StartingUnitsPerFaction; unit++)
                            if (civic.Contains(Cell(world,width,GeneratedSettlementLayout.StartingPosition(site.Position,unit)))) faults++;
                    if (!HasCivicAccess(world, site, variant)) faults++;
                }
                if (site.HomeFaction>=0)
                    for (int unit=0;unit<Match.StartingUnitsPerFaction;unit++)
                    {
                        int cell=Cell(world,width,GeneratedSettlementLayout.StartingPosition(site.Position,unit));
                        if (!walk[cell] || claimed.Contains(cell)) faults++;
                    }
            }
            if (faults>0) report.Add("settlement_layout",$"{faults} modular layout or gate-road checks failed.");
        }

        /// <summary>Check the local planning envelope independently of road construction.
        /// Starting from the central court, every gate and building frontage must be reachable
        /// without passing through a conservative solid building or a closed wall segment.</summary>
        internal static bool HasCivicAccess(WorldLayout world, SettlementSite site, int variant)
        {
            int w = world.Columns(ProceduralTerrain.Step), radius = GeneratedSettlementLayout.TownPadCells;
            int center = Cell(world, w, site.Position);
            int cx = center % w, cz = center / w;
            var blocked = new HashSet<int>(GeneratedSettlementLayout.CenterFootprint(world,site.Position,site.Kind,site.Id));
            var gates = new List<int>();
            foreach (var piece in GeneratedSettlementLayout.Fortifications(site.Position,site.Id,world.ClassicTowns))
                foreach (int cell in GeneratedSettlementLayout.Footprint(world, ProceduralTerrain.Step, piece.Position, piece.Span, piece.AlongZ))
                    if (piece.Kind == ClassicStructureKind.Gate) gates.Add(cell); else blocked.Add(cell);
            for (int service = 0; service < ClassicResearch.ServiceCount; service++)
            {
                var cells = new List<int>(GeneratedSettlementLayout.BuildingReservation(world,
                    GeneratedSettlementLayout.ServicePosition(site.Position, service, variant,world.ClassicTowns), GeneratedSettlementLayout.ServiceRadiusX(service), GeneratedSettlementLayout.ServiceRadiusCells)).ToArray();
                foreach (int cell in cells) blocked.Add(cell);
            }
            var queue = new Queue<int>();
            var reached = new HashSet<int>();
            Visit(center);
            while (queue.Count > 0)
            {
                int i = queue.Dequeue();
                Visit(i - 1); Visit(i + 1); Visit(i - w); Visit(i + w);
            }
            foreach (int gate in gates) if (!reached.Contains(gate)) return false;
            for (int service=0;service<ClassicResearch.ServiceCount;service++)
            {
                Position anchor=GeneratedSettlementLayout.ServicePosition(site.Position,service,variant,world.ClassicTowns);
                Position entrance=GeneratedSettlementLayout.ServiceEntrance(world,site.Position,anchor,service);
                if (!reached.Contains(Cell(world,w,entrance))) return false;
            }
            return true;

            void Visit(int cell)
            {
                if (cell < 0 || cell >= w * world.Rows(ProceduralTerrain.Step) ||
                    Math.Abs(cell % w - cx) > radius || Math.Abs(cell / w - cz) > radius ||
                    blocked.Contains(cell) || !reached.Add(cell)) return;
                queue.Enqueue(cell);
            }
        }

        /// <summary>Check that village/outpost entrances can reach every perimeter direction.</summary>
        internal static bool HasSettlementEntranceAccess(WorldLayout world, SettlementSite site)
        {
            int w=world.Columns(ProceduralTerrain.Step), h=world.Rows(ProceduralTerrain.Step);
            int center=Cell(world,w,site.Position), cx=center%w, cz=center/w;
            int radius=GeneratedSettlementLayout.PadCells(site.Kind);
            var blocked=new HashSet<int>(GeneratedSettlementLayout.CenterFootprint(world,site.Position,site.Kind,site.Id));
            var reached=new HashSet<int>(); var queue=new Queue<int>();
            Visit(center);
            while(queue.Count>0)
            {
                int i=queue.Dequeue();
                Visit(i-1); Visit(i+1); Visit(i-w); Visit(i+w);
            }
            return reached.Contains(center-radius) && reached.Contains(center+radius) &&
                reached.Contains(center-radius*w) && reached.Contains(center+radius*w);
            void Visit(int cell)
            {
                if (cell<0 || cell>=w*h || Math.Abs(cell%w-cx)>radius || Math.Abs(cell/w-cz)>radius ||
                    blocked.Contains(cell) || !reached.Add(cell)) return;
                queue.Enqueue(cell);
            }
        }

        /// <summary>Require a real navigable water connection between occupied dry islands.
        /// Use the same first cardinal launch cell as the runtime dock binding.</summary>
        private static void ValidateIslandConnections(WorldRoads roads, MapValidationReport report)
        {
            var land = new HashSet<int>();
            for (int i=0;i<roads.Terrain.Settlements.Count;i++) land.Add(roads.RegionOfSite(i));
            if (land.Count <= 1) return;
            var water = roads.Terrain.Hydrology.CreateNavigation();
            var contacts = new Dictionary<int,HashSet<int>>();
            for (int i=0;i<roads.PortCount;i++)
            {
                var port=roads.PortAt(i);
                int x=roads.Terrain.World.XCell(port.Shore.X,NavigationGrid.CellSize);
                int z=roads.Terrain.World.ZCell(port.Shore.Z,NavigationGrid.CellSize);
                for (int direction=0;direction<4;direction++)
                {
                    int nx=x+(direction==0?-1:direction==1?1:0), nz=z+(direction==2?-1:direction==3?1:0);
                    if ((uint)nx>=water.WidthCells || (uint)nz>=water.DepthCells || !roads.Terrain.Hydrology.IsNavigable(nx,nz)) continue;
                    int region=water.PhysicalRegion(water.GetCellCenter(nx,nz));
                    if (region<0) continue;
                    if (!contacts.TryGetValue(region,out var linked)) contacts.Add(region,linked=new HashSet<int>());
                    linked.Add(roads.RegionOfSite(port.SettlementId));
                    break;
                }
            }
            var reached = new HashSet<int> { roads.RegionOfSite(0) };
            bool changed;
            do
            {
                int before=reached.Count;
                foreach (var group in contacts.Values)
                    if (group.Overlaps(reached)) reached.UnionWith(group);
                changed=reached.Count!=before;
            } while (changed);
            if (!land.IsSubsetOf(reached))
                report.Add("island_transport","Occupied islands lack mutually reachable navigable docks.");
        }

        /// <summary>Measure shortest dry routes from every home, not just the first two participants.</summary>
        private static void ValidatePlannedBalance(WorldRoads roads,WorldSettlements sites,bool[] walk,int w,int h,int[] cells,int[] queue,MapValidationReport report)
        {
            int players=sites.PlayerCount;
            int[] distances=new int[walk.Length], nearestOwner=new int[cells.Length], nearestDistance=new int[cells.Length];
            Array.Fill(nearestDistance,int.MaxValue);
            var cellOwner=new int[walk.Length]; var cellDistance=new int[walk.Length];
            Array.Fill(cellDistance,int.MaxValue);
            int minHome=int.MaxValue,minNeutral=int.MaxValue,maxNeutral=0;
            int minWater=int.MaxValue,maxWater=0,minForest=int.MaxValue,maxForest=0;
            var access = new PlayerMapAccess[players];
            for (int f=0;f<players;f++)
            {
                Array.Fill(distances,-1);
                Flood(walk,w,h,cells[f],queue,null,0,distances);
                for (int other=0;other<players;other++)
                    if (other!=f && distances[cells[other]]>=0) minHome=Math.Min(minHome,distances[cells[other]]);
                int shore=int.MaxValue,forest=int.MaxValue;
                for (int i=0;i<distances.Length;i++)
                {
                    int d=distances[i]; if (d<0) continue;
                    if (d<cellDistance[i]) { cellDistance[i]=d; cellOwner[i]=f; }
                    int x=i%w,z=i/w;
                    if (IsShore(roads.Terrain,x,z)) shore=Math.Min(shore,d);
                    if (roads.Vegetation.BlocksCell(x-1,z) || roads.Vegetation.BlocksCell(x+1,z) ||
                        roads.Vegetation.BlocksCell(x,z-1) || roads.Vegetation.BlocksCell(x,z+1)) forest=Math.Min(forest,d);
                }
                if (shore!=int.MaxValue) { minWater=Math.Min(minWater,shore); maxWater=Math.Max(maxWater,shore); }
                if (forest!=int.MaxValue) { minForest=Math.Min(minForest,forest); maxForest=Math.Max(maxForest,forest); }
                int closest=int.MaxValue, food=int.MaxValue;
                for (int i=players;i<cells.Length;i++)
                {
                    int d=distances[cells[i]];
                    if (d<0) continue;
                    closest=Math.Min(closest,d);
                    if (sites.At(i).Kind == SettlementKind.Village) food = Math.Min(food, d);
                    if (d<nearestDistance[i]) { nearestDistance[i]=d; nearestOwner[i]=f; }
                }
                access[f] = new PlayerMapAccess(f, Available(closest), Available(food), Available(shore), Available(forest));
                if (closest==int.MaxValue) report.Add("neutral_access","A player has no reachable neutral settlement.");
                else { minNeutral=Math.Min(minNeutral,closest); maxNeutral=Math.Max(maxNeutral,closest); }
            }
            report.PlayerAccess = Array.AsReadOnly(access);
            int minFood = int.MaxValue, maxFood = 0;
            foreach (var player in access)
            {
                if (player.NearestFoodCells < 0)
                    report.Add("food_access", $"Player {player.Player} has no reachable neutral food village.");
                else { minFood = Math.Min(minFood, player.NearestFoodCells); maxFood = Math.Max(maxFood, player.NearestFoodCells); }
            }
            if (minFood != int.MaxValue && Imbalanced(minFood, maxFood))
                report.Add("roster_food_balance", "Nearest neutral food village distances differ by more than 2:1.", false);
            report.MinimumHomeDistanceCells=minHome==int.MaxValue?-1:minHome;
            report.MinimumNeutralDistanceCells=minNeutral==int.MaxValue?-1:minNeutral;
            report.MaximumNeutralDistanceCells=maxNeutral;
            if (minNeutral!=int.MaxValue && Imbalanced(minNeutral,maxNeutral))
                report.Add("roster_neutral_distance_balance","Nearest neutral route differs by more than 2:1 across the roster.",false);
            var areas=new int[players];
            for (int i=0;i<cellDistance.Length;i++) if (cellDistance[i]!=int.MaxValue) areas[cellOwner[i]]++;
            int minArea=int.MaxValue,maxArea=0;
            foreach (int area in areas) { minArea=Math.Min(minArea,area); maxArea=Math.Max(maxArea,area); }
            if (Imbalanced(minArea,maxArea)) report.Add("roster_area_balance","Nearest dry land area differs by more than 2:1.",false);
            if (minWater!=int.MaxValue && Imbalanced(minWater,maxWater)) report.Add("roster_water_balance","Shore route distances differ by more than 2:1.",false);
            if (minForest!=int.MaxValue && Imbalanced(minForest,maxForest)) report.Add("roster_forest_balance","Forest edge route distances differ by more than 2:1.",false);
            var counts=new int[players];
            for (int i=players;i<cells.Length;i++) if (nearestDistance[i]!=int.MaxValue) counts[nearestOwner[i]]++;
            int min=int.MaxValue,max=0;
            foreach (int c in counts) { min=Math.Min(min,c); max=Math.Max(max,c); }
            if (max>min+1 && (min==0 || max>2*min))
                report.Add("roster_neutral_count_balance","Neutral settlements are unevenly distributed across starting homes.",false);
        }

        /// <summary>Check all initial unit placements using the same requested positions as Match.</summary>
        private static void ValidateStarts(ProceduralTerrain terrain, NavigationGrid navigation, int[] landLabels, MapValidationReport report)
        {
            int invalid = 0, relocated = 0;
            var firstSideCells = new HashSet<int>();
            bool coastal = terrain.Family != MapFamily.Continent && terrain.Family != MapFamily.Mountainous;
            for (int faction = 0; faction < terrain.Settlements.PlayerCount; faction++)
            {
                var occupied = new HashSet<int>();
                for (int i = 0; i < Match.StartingUnitsPerFaction; i++)
                {
                    bool planned=terrain.Settlements.PlannedStarts;
                    Position request = planned ? Match.PlannedStartingUnitPosition(terrain.SettlementPosition(faction),i) :
                        Match.StartingUnitPosition(terrain.SettlementPosition(faction), faction, i, coastal);
                    Position actual=request;
                    if ((!planned && !navigation.TryFindPlacement(request, 0, out actual)) || !navigation.IsWalkable(actual))
                    { invalid++; continue; }
                    int cell = Cell(terrain.World, terrain.Columns, actual);
                    if (landLabels[cell] == 0 || landLabels[cell] != landLabels[Cell(terrain.World, terrain.Columns, terrain.SettlementPosition(faction))]) invalid++;
                    if (actual.DistanceSquared(request) > 4000L * 4000) relocated++;
                    occupied.Add(cell);
                    if (firstSideCells.Contains(cell)) invalid++;
                }
                if (terrain.Settlements.PlannedStarts && occupied.Count!=Match.StartingUnitsPerFaction) invalid++;
                foreach (int cell in occupied) firstSideCells.Add(cell);
                if (faction == 0) report.FirstSpawnCells = occupied.Count; else if (faction==1) report.SecondSpawnCells = occupied.Count;
            }
            if (invalid > 0) report.Add("starting_units", $"{invalid} starting units cannot spawn on the connected land.");
            if (relocated > 0) report.Add("spawn_relocation", $"{relocated} starting units were moved over four meters from their requested position.", false);
        }

        /// <summary>Check the actual cell paths, dry crossings and settlement graph, independently of the route cache.</summary>
        private static void ValidateRoads(WorldRoads roads, NavigationGrid navigation, int[] sites, MapValidationReport report, ref ulong hash)
        {
            var world = roads.Terrain.World; int w = roads.Columns; int invalid = 0;
            for (int i = 0; i < roads.LinkCount; i++)
            {
                RoadLink link = roads.LinkAt(i); var path = link.Path;
                Mix(ref hash, link.FirstSettlement); Mix(ref hash, link.SecondSettlement); Mix(ref hash, (int)link.Kind);
                if (link.FirstSettlement < 0 || link.FirstSettlement >= sites.Length ||
                    link.SecondSettlement < 0 || link.SecondSettlement >= sites.Length || path.Length < 2)
                { invalid++; continue; }
                if (Cell(world, w, path[0]) != sites[link.FirstSettlement] ||
                    Cell(world, w, path[path.Length - 1]) != sites[link.SecondSettlement]) invalid++;
                for (int j = 0; j < path.Length; j++)
                {
                    Position pos = path[j]; Mix(ref hash, pos.X); Mix(ref hash, pos.Z);
                    if (!navigation.IsWalkable(pos) || (roads.HasRoadLayer && (int)roads.At(pos) < (int)link.Kind)) invalid++;
                    if (j > 0 && Math.Abs((long)pos.X - path[j - 1].X) + Math.Abs((long)pos.Z - path[j - 1].Z) != NavigationGrid.CellSize) invalid++;
                }
            }
            var roots = new Dictionary<int,int>();
            for (int i = 0; i < sites.Length; i++)
            {
                int region = roads.RegionOfSite(i);
                if (region == 0) { invalid++; continue; }
                if (!roots.TryGetValue(region,out int root)) roots.Add(region,i);
                else if (roads.HasRoadLayer && !roads.TryGetTransportRoute(root,i,out _)) invalid++;
            }
            for (int i = 0; i < roads.PortCount; i++)
            {
                PortApproach port = roads.PortAt(i);
                Mix(ref hash, port.SettlementId); Mix(ref hash, port.Shore.X); Mix(ref hash, port.Shore.Z);
                if (port.SettlementId < 0 || port.SettlementId >= sites.Length || !navigation.IsWalkable(port.Shore) ||
                    (roads.HasRoadLayer && roads.At(port.Shore) == RoadKind.None) || !IsShore(roads.Terrain, world.XCell(port.Shore.X, NavigationGrid.CellSize), world.ZCell(port.Shore.Z, NavigationGrid.CellSize))) invalid++;
                if (roads.Terrain.Settlements.PlannedStarts &&
                    (!GeneratedSettlementLayout.PortClear(port.Shore, roads.Terrain.Settlements) || !roads.HasNavigableWater(port.Shore))) invalid++;
                var approach = port.Path;
                if ((uint)port.SettlementId >= sites.Length || approach.Length == 0 ||
                    Cell(world, w, approach[0]) != sites[port.SettlementId] || !approach[approach.Length - 1].Equals(port.Shore))
                { invalid++; continue; }
                for (int j = 0; j < approach.Length; j++)
                {
                    Position point = approach[j]; Mix(ref hash, point.X); Mix(ref hash, point.Z);
                    if (!navigation.IsWalkable(point) || (roads.HasRoadLayer && roads.At(point) == RoadKind.None)) invalid++;
                    if (j > 0 && Math.Abs((long)point.X - approach[j - 1].X) + Math.Abs((long)point.Z - approach[j - 1].Z) != NavigationGrid.CellSize) invalid++;
                }
            }
            for (int i = 0; i < roads.CrossingCount; i++)
            {
                WaterCrossing crossing = roads.CrossingAt(i);
                Mix(ref hash, crossing.FirstBank.X); Mix(ref hash, crossing.FirstBank.Z);
                Mix(ref hash, crossing.SecondBank.X); Mix(ref hash, crossing.SecondBank.Z); Mix(ref hash, crossing.WaterCells);
                if (!navigation.IsWalkable(crossing.FirstBank) || !navigation.IsWalkable(crossing.SecondBank) || crossing.WaterCells <= 0)
                { invalid++; continue; }
                int dx = Math.Sign(crossing.SecondBank.X - crossing.FirstBank.X), dz = Math.Sign(crossing.SecondBank.Z - crossing.FirstBank.Z);
                if (Math.Abs(dx) + Math.Abs(dz) != 1 ||
                    Math.Abs((long)crossing.SecondBank.X - crossing.FirstBank.X) + Math.Abs((long)crossing.SecondBank.Z - crossing.FirstBank.Z) !=
                    (crossing.WaterCells + 1L) * NavigationGrid.CellSize) { invalid++; continue; }
                for (int j = 1; j <= crossing.WaterCells; j++)
                {
                    var p = new Position(crossing.FirstBank.X + j * dx * NavigationGrid.CellSize, crossing.FirstBank.Z + j * dz * NavigationGrid.CellSize);
                    if (roads.Terrain.Hydrology.KindAt(world.XCell(p.X, NavigationGrid.CellSize), world.ZCell(p.Z, NavigationGrid.CellSize)) != WaterKind.River) invalid++;
                }
            }
            if (invalid > 0) report.Add("transport_graph", $"{invalid} road path, graph or infrastructure checks failed.");
        }

        /// <summary>Four-neighbor flood fill; either label a component or calculate exact unweighted land distances.</summary>
        internal static int Flood(bool[] walk, int w, int h, int start, int[] queue, int[] labels, int label, int[] distance)
        {
            if (!walk[start]) return 0;
            int head = 0, tail = 0; queue[tail++] = start;
            if (labels != null) labels[start] = label;
            if (distance != null) distance[start] = 0;
            while (head < tail)
            {
                int i = queue[head++], x = i % w, z = i / w;
                if (x > 0) Visit(i - 1, i);
                if (x + 1 < w) Visit(i + 1, i);
                if (z > 0) Visit(i - w, i);
                if (z + 1 < h) Visit(i + w, i);
            }
            return tail;
            void Visit(int next, int previous)
            {
                if (!walk[next] || (labels != null ? labels[next] != 0 : distance[next] >= 0)) return;
                if (labels != null) labels[next] = label;
                if (distance != null) distance[next] = distance[previous] + 1;
                queue[tail++] = next;
            }
        }

        /// <summary>Determine whether a dry cell has a cardinal water neighbor.</summary>
        private static bool IsShore(ProceduralTerrain terrain, int x, int z) =>
            x > 0 && terrain.Hydrology.KindAt(x - 1, z) != WaterKind.None ||
            x + 1 < terrain.Columns && terrain.Hydrology.KindAt(x + 1, z) != WaterKind.None ||
            z > 0 && terrain.Hydrology.KindAt(x, z - 1) != WaterKind.None ||
            z + 1 < terrain.Rows && terrain.Hydrology.KindAt(x, z + 1) != WaterKind.None;

        /// <summary>Convert a known world position into a row-major cell.</summary>
        private static int Cell(WorldLayout world, int w, Position p) =>
            world.ZCell(p.Z, NavigationGrid.CellSize) * w + world.XCell(p.X, NavigationGrid.CellSize);
        /// <summary>Keep the nearest non-negative distance, using -1 for no candidate.</summary>
        private static int MinimumDistance(int old, int next) => old < 0 ? next : Math.Min(old, next);
        /// <summary>Flag a greater than twofold difference; absent data is not a fairness failure.</summary>
        private static int Available(int distance) => distance == int.MaxValue ? -1 : distance;

        private static bool Imbalanced(int a, int b) => a >= 0 && b >= 0 && Math.Max(a, b) > 2L * Math.Min(a, b) && Math.Max(a, b) - Math.Min(a, b) > 1;
        /// <summary>Mix an integer into a stable, non-cryptographic FNV-1a fingerprint.</summary>
        private static void Mix(ref ulong hash, int value)
        {
            unchecked { for (int i = 0; i < 4; i++) { hash ^= (byte)(value >> (i * 8)); hash *= 1099511628211UL; } }
        }
    }
}
