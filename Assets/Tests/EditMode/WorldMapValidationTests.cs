using System;
using System.Collections.Generic;
using System.Linq;
using Aoc.Simulation;
using NUnit.Framework;

namespace Aoc.Tests
{
    /// <summary>Validate the actual composed static world and bounded seed policy without Unity.</summary>
    public sealed class WorldMapValidationTests
    {
        [TestCase(0, 34, 159, 424, -374)]
        [TestCase(1, 38, 273, -152, 599)]
        [TestCase(2, 36, 235, 411, -434)]
        [TestCase(3, 38, 322, 594, -173)]
        public void SourceTownsPreserveOriginalOffsetsAndReachableDoors(int variant, int panels, int samples, int x, int y)
        {
            var world = WorldLayout.ForSkirmishScale(4, true);
            var entrance = new Position(1000, 1000);
            var hall = GeneratedSettlementLayout.CenterBuildingPosition(entrance);
            var barracks = GeneratedSettlementLayout.ServicePosition(entrance, 0, variant, true);
            Assert.That(barracks.X - hall.X, Is.EqualTo((x - y) * 13));
            Assert.That(barracks.Z - hall.Z, Is.EqualTo(-(x + y) * 13));
            Assert.That(GeneratedSettlementLayout.StreetSamples(entrance, variant).Distinct().Count(), Is.EqualTo(samples));
            var site = new SettlementSite(variant, entrance, SettlementKind.City, -1, false);
            Assert.That(WorldMapValidator.HasCivicAccess(world, site, variant), Is.True);
            var claimed = new HashSet<int>(GeneratedSettlementLayout.CenterFootprint(world, entrance, site.Kind, variant));
            var ring = GeneratedSettlementLayout.Fortifications(entrance, variant, true).ToArray();
            Assert.That(ring.Length, Is.EqualTo(panels));
            Assert.That(ring.Count(p => p.Kind == ClassicStructureKind.Gate), Is.EqualTo(4));
            foreach (var piece in ring)
            {
                var cells = piece.Cells(world, entrance);
                Assert.That(cells, Is.Not.Empty);
                foreach (int i in cells) Assert.That(claimed.Add(i), Is.True);
            }
            for (int i = 0; i < ClassicResearch.ServiceCount; i++)
                foreach (int cell in GeneratedSettlementLayout.ServiceCells(world, entrance, variant, i))
                    Assert.That(claimed.Add(cell), Is.True);
            var reserved = new HashSet<int>(claimed);
            foreach (var gate in ring.Where(p => p.Kind == ClassicStructureKind.Gate))
                reserved.ExceptWith(gate.Cells(world, entrance));
            Assert.That(GeneratedSettlementLayout.RoadReservations(world, site), Is.EquivalentTo(reserved));
            const int step = NavigationGrid.CellSize;
            for (int i = 0; i < Match.StartingUnitsPerFaction; i++)
            {
                var point = GeneratedSettlementLayout.StartingPosition(entrance, i);
                Assert.That(claimed.Contains(world.ZCell(point.Z,step)*world.Columns(step)+world.XCell(point.X,step)), Is.False);
            }
        }

        [TestCase(0, "ghouse1")]
        [TestCase(1, "rhouse06")]
        public void SourceVillagesKeepFourDistinctHouses(int id, string first)
        {
            var world = WorldLayout.ForSkirmishScale(4, true);
            var site = new SettlementSite(id, new Position(1000, 1000), SettlementKind.Village, -1, false);
            Assert.That(GeneratedSettlementLayout.VillageHouseClass(id, 0), Is.EqualTo(first));
            Assert.That(GeneratedSettlementLayout.CenterFootprint(world, site.Position, site.Kind, id).Distinct().Count(), Is.EqualTo(45));
            Assert.That(WorldMapValidator.HasSettlementEntranceAccess(world, site), Is.True);
        }

        [Test]
        public void GeneratedTownSourceClassesFollowPlayerCivilizations()
        {
            var options = new ClassicMatchOptions(new[]{Civilization.Roman, Civilization.Gaul},
                disableWildlife:true, disableRuins:true, disableStonehenge:true);
            var world = WorldLayout.ForSkirmishScale(4, true, options);
            Assert.That(WorldMapGeneration.TryGenerate(world,1729,MapFamily.Continent,ForestDensity.Normal,
                SettlementDensity.Classic,5,4,out var generated,out _,players:2,plannedStarts:true), Is.True);
            using var match = new Match(navigation:generated.Roads.CreateClassicNavigation(),terrain:generated.Terrain,
                classicRules:true,matchOptions:options,generatedRoads:generated.Roads);
            for (int f = 0; f < 2; f++)
            {
                int home = match.HomeSettlement(f);
                var parts = Enumerable.Range(0,match.StructureCount).Select(match.StructureAt)
                    .Where(s => s.Site == home && s.TownSourceClass != null).ToArray();
                Assert.That(parts.Count(s => s.Kind == ClassicStructureKind.Gate), Is.EqualTo(4));
                Assert.That(parts.All(s => s.TownSourceClass[0] == (f == 0 ? 'r' : 'g')), Is.True);
                foreach (var part in parts.Where(s => (uint)s.Kind < ClassicResearch.ServiceCount))
                    Assert.That(match.TryGeneratedServiceEntrance(part.Id, out _), Is.True);
            }
        }

        [Test]
        public void DefaultLayoutKeepsGrassAndMovesBarracksExitTowardHall()
        {
            var world = WorldLayout.ForSkirmishScale(4);
            var center = new Position(1000, 1000);
            var hall = GeneratedSettlementLayout.CenterBuildingPosition(center);
            var barracks = GeneratedSettlementLayout.ServicePosition(center, 0, 0);
            var door = GeneratedSettlementLayout.ServiceEntrance(world, center, barracks, 0);
            Assert.That(GeneratedSettlementLayout.StreetCells(world, center, 0), Is.Empty);
            Assert.That(door.X, Is.EqualTo(hall.X - 2 * ProceduralTerrain.Step));
            Assert.That(door.Z, Is.EqualTo(hall.Z + 2 * ProceduralTerrain.Step));
        }

        [Test]
        public void IndependentLayerSeedsAreStableAndDistinct()
        {
            foreach (int seed in new[]{0,1729,-1729,int.MinValue,int.MaxValue})
            {
                var layers=Enumerable.Range(1,7).Select(layer=>WorldMapGeneration.LayerSeed(seed,layer)).ToArray();
                Assert.That(layers.Distinct().Count(),Is.EqualTo(7));
                Assert.That(Enumerable.Range(1,7).Select(layer=>WorldMapGeneration.LayerSeed(seed,layer)),Is.EqualTo(layers));
            }
        }

        [TestCase(MapFamily.Continent)]
        [TestCase(MapFamily.LargeIslands)]
        public void ReworkedSkirmishIsDeterministicAndHasNoRoadNetwork(MapFamily family)
        {
            var world=WorldLayout.ForSkirmishScale(4);
            GeneratedWorld Generate()
            {
                Assert.That(WorldMapGeneration.TryGenerate(world,1729,family,ForestDensity.Normal,SettlementDensity.Classic,7,
                    8,out var generated,out var attempts,players:4,plannedStarts:true),Is.True,
                    string.Join("; ",attempts.SelectMany(a=>a.Issues).Select(i=>i.Message)));
                return generated;
            }
            var first=Generate(); var second=Generate();
            Assert.That(first.Validation.Fingerprint,Is.EqualTo(second.Validation.Fingerprint));
            Assert.That(first.Roads.HasRoadLayer,Is.False);
            Assert.That(first.Roads.LinkCount,Is.Zero);
            Assert.That(first.Roads.CrossingCount,Is.Zero);
            Assert.That(first.Roads.RoadCellCount,Is.Zero);
            Assert.That(first.Validation.RoadCells,Is.Zero);
            for (int z=0;z<first.Terrain.Rows;z++)
                for (int x=0;x<first.Terrain.Columns;x++)
                {
                    Assert.That(first.Roads.At(x,z),Is.EqualTo(RoadKind.None));
                    if (!first.Vegetation.BlocksCell(x,z)) continue;
                    for (int dz=-1;dz<=1;dz++) for(int dx=-1;dx<=1;dx++)
                        if (dx!=0 || dz!=0) Assert.That(first.Vegetation.BlocksCell(x+dx,z+dz),Is.False);
                }
            Assert.That(first.Validation.PlayerAccess.All(access=>access.NearestFoodCells>=0),Is.True);
        }

        [Test]
        public void PlannedWoodlandDensityIsNestedAndDoesNotUseOneParityClass()
        {
            Assert.That(WorldMapGeneration.TryGenerate(WorldLayout.ForSkirmishScale(2),1729,MapFamily.Continent,
                ForestDensity.None,SettlementDensity.Classic,5,8,out var generated,out var attempts,plannedStarts:true),Is.True,
                string.Join("; ",attempts.SelectMany(a=>a.Issues).Select(i=>i.Message)));
            var terrain=generated.Terrain;
            var sparse=new WorldVegetation(terrain,ForestDensity.Sparse);
            var normal=new WorldVegetation(terrain,ForestDensity.Normal);
            var dense=new WorldVegetation(terrain,ForestDensity.Dense);
            var parities=new HashSet<int>();
            for (int z=0;z<terrain.Rows;z++) for (int x=0;x<terrain.Columns;x++)
            {
                if (sparse.BlocksCell(x,z)) Assert.That(normal.BlocksCell(x,z),Is.True);
                if (normal.BlocksCell(x,z)) Assert.That(dense.BlocksCell(x,z),Is.True);
                if (dense.BlocksCell(x,z)) parities.Add((x&1)+2*(z&1));
            }
            Assert.That(dense.TreeCount,Is.GreaterThan(sparse.TreeCount));
            Assert.That(parities.Count,Is.GreaterThan(1));
        }

        /// <summary>All seven families retain a playable settlement component and off-road movement.</summary>
        [TestCase(MapFamily.Continent)] [TestCase(MapFamily.Coastal)] [TestCase(MapFamily.Island)]
        [TestCase(MapFamily.SmallIslands)] [TestCase(MapFamily.LargeIslands)] [TestCase(MapFamily.Mountainous)]
        [TestCase(MapFamily.Mediterranean)]
        public void EveryFamilyProducesPlayableWorld(MapFamily family)
        {
            var world = WorldLayout.FromScale(2);
            bool success = WorldMapGeneration.TryGenerate(world, 1729, family, ForestDensity.Dense, SettlementDensity.Dense, 0,
                WorldMapGeneration.DefaultAttempts, out var generated, out var attempts);
            Assert.That(success, Is.True, string.Join("; ", attempts.SelectMany(a => a.Issues).Select(i => i.Code + ": " + i.Message)));
            var report = generated.Validation;
            Assert.That(report.IsPlayable, Is.True);
            Assert.That(report.ActualSettlements, Is.GreaterThanOrEqualTo(5));
            Assert.That(report.WalkableCells, Is.GreaterThan(report.RoadCells));
            Assert.That(report.SettlementLandRegions.Count, Is.EqualTo(report.ActualSettlements));
            Assert.That(report.SettlementLandRegions.All(label => label > 0 && label <= report.LandComponents), Is.True);
            Assert.That(report.RegionContacts.Count, Is.GreaterThan(0));
            foreach (var contact in report.RegionContacts)
            {
                Assert.That(contact.LandRegion, Is.InRange(1, report.LandComponents));
                Assert.That(contact.WaterRegion, Is.InRange(1, report.WaterComponents));
                Assert.That(contact.NavigableEdges, Is.InRange(0, contact.ShoreEdges));
            }
            Assert.That(report.HomeComponentCells, Is.GreaterThan(0));
            Assert.That(report.HomeDistanceCells, Is.GreaterThan(0));
            Assert.That(report.WaterCells, Is.GreaterThan(0));
            Assert.That(report.FirstSpawnCells, Is.GreaterThan(0));
            Assert.That(report.SecondSpawnCells, Is.GreaterThan(0));
            Assert.That(report.Fingerprint, Does.Match("^[0-9A-F]{16}$"));
            Assert.That(report.WalkableCells + report.RockCells + report.WaterCells + report.TreeCells, Is.EqualTo(report.TotalCells));
            using var match = new Match(navigation: generated.Navigation, terrain: generated.Terrain);
            Assert.That(match.LivingCount(0), Is.EqualTo(Match.StartingUnitsPerFaction));
            Assert.That(match.LivingCount(1), Is.EqualTo(Match.StartingUnitsPerFaction));
        }

        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        [TestCase(7)]
        [TestCase(8)]
        public void HugeClassicIslandsKeepEveryStartingRegionSupplied(int players)
        {
            var options = new ClassicMatchOptions(Enumerable.Range(0, players)
                .Select(i => i % 2 == 0 ? Civilization.Gaul : Civilization.Roman).ToArray());
            var world = WorldLayout.ForSkirmishScale(8, true, options);
            Assert.That(WorldMapGeneration.TryGenerate(world, 685072142, MapFamily.LargeIslands,
                ForestDensity.Normal, SettlementDensity.Normal, 0, WorldMapGeneration.DefaultAttempts,
                out var generated, out var attempts, preferBalanced: true, players: players, plannedStarts: true),
                Is.True, string.Join(" / ", attempts.SelectMany(a => a.Issues).Select(i => i.Message)));
            Assert.That(generated.Validation.PlannedPlayers, Is.EqualTo(players));
            Assert.That(generated.Validation.PlayerAccess.All(a => a.NearestFoodCells >= 0), Is.True);
            var roads = generated.Roads;
            var regions = Enumerable.Range(0, players).Select(roads.RegionOfSite).Distinct().ToArray();
            Assert.That(regions.Length, Is.GreaterThan(1));
            foreach (int region in regions)
                Assert.That(Enumerable.Range(0, roads.PortCount)
                    .Any(i => roads.RegionOfSite(roads.PortAt(i).SettlementId) == region), Is.True);
        }

        [Test]
        public void LargeIslandSeedsProduceSixRepeatableCoastlines()
        {
            string Mask(int seed)
            {
                int layer = WorldMapGeneration.LayerSeed(seed, 1);
                var cells = new System.Text.StringBuilder();
                for (int z = -975; z < 1000; z += 50)
                    for (int x = -975; x < 1000; x += 50)
                        cells.Append(ClassicMapTopology.IsLand(MapFamily.LargeIslands, x, z, layer, true) ? '1' : '0');
                return cells.ToString();
            }
            int[] seeds = { 685072142, 4, 1, 2, 3, 7 };
            Assert.That(seeds.Select(s => ClassicMapTopology.IslandPattern(WorldMapGeneration.LayerSeed(s, 1))),
                Is.EquivalentTo(Enumerable.Range(0, 6)));
            var masks = seeds.Select(Mask).ToArray();
            Assert.That(masks.Distinct().Count(), Is.EqualTo(6));
            Assert.That(seeds.Select(Mask), Is.EqualTo(masks));
        }

        /// <summary>All participants are planned before vegetation and routes; no neutral site is promoted at startup.</summary>
        [TestCase(MapFamily.Continent,2)]
        [TestCase(MapFamily.Continent,8)]
        [TestCase(MapFamily.Coastal,4)]
        [TestCase(MapFamily.Island,4)]
        [TestCase(MapFamily.SmallIslands,4)]
        [TestCase(MapFamily.LargeIslands,4)]
        [TestCase(MapFamily.Mountainous,4)]
        [TestCase(MapFamily.Mediterranean,4)]
        public void PlannedSkirmishRetainsRosterAndNeutralEconomy(MapFamily family,int players)
        {
            var world=WorldLayout.FromScale(4);
            Assert.That(WorldMapGeneration.TryGenerate(world,1729,family,ForestDensity.Normal,SettlementDensity.Classic,players+3,
                4,out var generated,out var attempts,players:players,plannedStarts:true),Is.True,
                string.Join("; ",attempts.SelectMany(a=>a.Issues).Select(i=>i.Message)));
            Assert.That(generated.Validation.PlannedPlayers,Is.EqualTo(players));
            Assert.That(generated.Validation.ActualSettlements,Is.EqualTo(players+3));
            var homeRegions=Enumerable.Range(0,players).Select(generated.Roads.RegionOfSite).Distinct().Count();
            if (homeRegions==players) Assert.That(generated.Validation.MinimumHomeDistanceCells,Is.EqualTo(-1));
            else Assert.That(generated.Validation.MinimumHomeDistanceCells,Is.GreaterThan(0));
            Assert.That(generated.Validation.PlayerAccess.All(a=>a.NearestFoodCells>=0),Is.True);
            if (homeRegions>1)
            {
                Assert.That(WorldSettlements.AllowsIslandStarts(family),Is.True);
                Assert.That(generated.Roads.PortCount,Is.GreaterThanOrEqualTo(homeRegions));
            }
            for (int f=0;f<players;f++)
            {
                var site=generated.Terrain.Settlements.At(f);
                Assert.That(site.HomeFaction,Is.EqualTo(f));
                Assert.That(site.Kind,Is.EqualTo(SettlementKind.Fortress));
            }
            var options=new ClassicMatchOptions(Enumerable.Repeat(Civilization.Gaul,players).ToArray());
            using var match=new Match(navigation:generated.Roads.CreateClassicNavigation(),terrain:generated.Terrain,
                classicRules:true,matchOptions:options,generatedRoads:generated.Roads);
            for (int f=0;f<players;f++)
            {
                Assert.That(match.HomeSettlement(f),Is.EqualTo(f));
                Assert.That(match.LivingCount(f),Is.EqualTo(Match.StartingUnitsPerFaction));
            }
            for (int i=players;i<players+3;i++) Assert.That(match.SettlementAt(i).Owner,Is.EqualTo(-1));
        }

        /// <summary>Automatic quotas grow with the roster; an impossible explicit quota is rejected before generation.</summary>
        [Test]
        public void SkirmishQuotaReservesNeutralSites()
        {
            Assert.That(WorldSettlements.SkirmishTargetCount(WorldLayout.Prototype,SettlementDensity.Classic,0,8),Is.EqualTo(11));
            Assert.Throws<ArgumentOutOfRangeException>(()=>WorldSettlements.SkirmishTargetCount(WorldLayout.Prototype,SettlementDensity.Dense,10,8));
        }

        /// <summary>Every roster size has a supported quota on the largest procedural world;
        /// invalid sizes cannot silently truncate the roster.</summary>
        [Test]
        public void QuotaSupportsEveryRosterSizeThroughThirtyTwo()
        {
            var world=WorldLayout.ForSkirmishScale(8);
            for (int players=2;players<=32;players++)
                Assert.That(WorldSettlements.SkirmishTargetCount(world,SettlementDensity.Classic,0,players),
                    Is.GreaterThanOrEqualTo(players+3));
            Assert.Throws<ArgumentOutOfRangeException>(()=>WorldSettlements.SkirmishTargetCount(world,SettlementDensity.Classic,0,1));
            Assert.Throws<ArgumentOutOfRangeException>(()=>WorldSettlements.SkirmishTargetCount(world,SettlementDensity.Classic,0,33));
        }

        /// <summary>In a validated archipelago every occupied island has food and a dock;
        /// the dry route graph must never manufacture a road across water.</summary>
        [Test]
        public void ArchipelagoRoutesRemainOnTheirOwnLand()
        {
            var world=WorldLayout.ForSkirmishScale(4);
            Assert.That(WorldMapGeneration.TryGenerate(world,1729,MapFamily.LargeIslands,ForestDensity.None,
                SettlementDensity.Classic,0,8,out var generated,out var attempts,players:4,plannedStarts:true),Is.True,
                string.Join("; ",attempts.SelectMany(a=>a.Issues).Select(i=>i.Message)));
            var roads=generated.Roads;
            var regions=Enumerable.Range(0,4).Select(roads.RegionOfSite).Distinct().ToArray();
            Assert.That(regions.Length,Is.GreaterThan(1));
            foreach (int region in regions)
            {
                Assert.That(Enumerable.Range(4,roads.Terrain.Settlements.Count-4).Any(i=>
                    roads.RegionOfSite(i)==region && roads.Terrain.Settlements.At(i).Kind==SettlementKind.Village),Is.True);
                Assert.That(Enumerable.Range(0,roads.PortCount).Any(i=>roads.RegionOfSite(roads.PortAt(i).SettlementId)==region),Is.True);
            }
            for (int a=0;a<4;a++)
                for (int b=a+1;b<4;b++)
                    {
                        Assert.That(roads.SharesLandRegion(a,b),Is.EqualTo(roads.RegionOfSite(a)==roads.RegionOfSite(b)));
                        Assert.That(roads.TryGetTransportRoute(a,b,out _),Is.False);
                    }
        }

        /// <summary>Planned geometry is reproducible and distinct seeds do not keep the same fixed start coordinates.</summary>
        [Test]
        public void PlannedSkirmishSeedMovesStartingSites()
        {
            var world=WorldLayout.FromScale(2);
            ProceduralTerrain Build(int seed)=>new ProceduralTerrain(world,seed,MapFamily.Continent,SettlementDensity.Classic,0,2,true);
            var first=Build(1729); var same=Build(1729); var different=Build(1730);
            Assert.That(first.SettlementPosition(0),Is.EqualTo(same.SettlementPosition(0)));
            Assert.That(first.SettlementPosition(0),Is.Not.EqualTo(different.SettlementPosition(0)));
        }

        /// <summary>All pieces own exactly the perimeter cells; opening the four gateways
        /// permits entry and closing them separates the courtyard.</summary>
        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void ModularCircuitHasFourDisjointGateways(int variant)
        {
            var world=WorldLayout.Prototype;
            var navigation=new NavigationGrid(new bool[world.Columns(NavigationGrid.CellSize)*world.Rows(NavigationGrid.CellSize)],world);
            Position center=navigation.GetCellCenter(24,16);
            var pieces=GeneratedSettlementLayout.Fortifications(center,variant).ToArray();
            Assert.That(pieces.Count(p=>p.Kind==ClassicStructureKind.Gate),Is.EqualTo(4));
            Assert.That(pieces.Count(p=>p.Kind==ClassicStructureKind.Tower),Is.EqualTo(12));
            var claimed=new HashSet<int>();
            for (int i=0;i<pieces.Length;i++)
            {
                var p=pieces[i];
                int[] cells=GeneratedSettlementLayout.Footprint(world,NavigationGrid.CellSize,p.Position,p.Span,p.AlongZ);
                foreach (int cell in cells) Assert.That(claimed.Add(cell),Is.True);
                navigation.ReplaceDynamicFootprint(i,cells);
            }
            Assert.That(claimed.Count,Is.EqualTo(8*GeneratedSettlementLayout.WallRadiusCells));
            Position exterior=navigation.GetCellCenter(24,27);
            Assert.That(navigation.PhysicalRegion(center),Is.Not.EqualTo(navigation.PhysicalRegion(exterior)));
            int gate=Array.FindIndex(pieces,p=>p.Kind==ClassicStructureKind.Gate);
            navigation.ReplaceDynamicFootprint(gate,Array.Empty<int>());
            Assert.That(navigation.PhysicalRegion(center),Is.EqualTo(navigation.PhysicalRegion(exterior)));
        }

        /// <summary>Every civic variant keeps anchors away from the perimeter and muster cells.</summary>
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void CivicAnchorsKeepPerimeterClear(int variant)
        {
            var world = WorldLayout.Prototype;
            var entrance = new Position(1000, 1000);
            var hall = GeneratedSettlementLayout.CenterBuildingPosition(entrance);
            var ring = GeneratedSettlementLayout.Fortifications(entrance, variant).ToArray();
            int left = ring.Min(p => p.Position.X), right = ring.Max(p => p.Position.X);
            int top = ring.Min(p => p.Position.Z), bottom = ring.Max(p => p.Position.Z);
            Assert.That(left + right, Is.EqualTo(2 * hall.X));
            Assert.That(top + bottom, Is.EqualTo(2 * hall.Z));
            int step = NavigationGrid.CellSize;
            int Cell(Position p) => world.ZCell(p.Z, step) * world.Columns(step) + world.XCell(p.X, step);
            for (int style = 0; style < 2; style++)
            {
                var occupied = new HashSet<int>(GeneratedSettlementLayout.CenterFootprint(world, entrance, SettlementKind.City, variant));
                var access = new HashSet<int> { Cell(entrance) };
                for (int service = 0; service < ClassicResearch.ServiceCount; service++)
                {
                    var point = GeneratedSettlementLayout.ServicePosition(entrance, service, style);
                    int rx = GeneratedSettlementLayout.ServiceRadiusX(service), rz = GeneratedSettlementLayout.ServiceRadiusCells;
                    Assert.That(point.X - rx * step, Is.GreaterThan(left));
                    Assert.That(point.X + rx * step, Is.LessThan(right));
                    Assert.That(point.Z - rz * step, Is.GreaterThan(top));
                    Assert.That(point.Z + rz * step, Is.LessThan(bottom));
                    foreach (int cell in GeneratedSettlementLayout.BuildingReservation(world, point, rx, rz))
                        Assert.That(occupied.Add(cell), Is.True);
                    var door = GeneratedSettlementLayout.ServiceEntrance(world, entrance, point, service);
                    Assert.That(door.DistanceSquared(hall), Is.LessThan(point.DistanceSquared(hall)));
                    Assert.That((long)(door.X-point.X)*(hall.Z-point.Z), Is.EqualTo((long)(door.Z-point.Z)*(hall.X-point.X)));
                    Assert.That(access.Add(Cell(door)), Is.True);
                }
                for (int unit = 0; unit < Match.StartingUnitsPerFaction; unit++)
                    Assert.That(access.Add(Cell(GeneratedSettlementLayout.StartingPosition(entrance, unit))), Is.True);
                Assert.That(occupied.Overlaps(access), Is.False);
            }
        }

        [Test]
        public void OpenSkirmishPadsRespectAdditionalClearance()
        {
            var origin = new Position(0,0);
            Assert.That(GeneratedSettlementLayout.Separated(origin,SettlementKind.City,new Position(86000,0),SettlementKind.Fortress,20), Is.False);
            Assert.That(GeneratedSettlementLayout.Separated(origin,SettlementKind.City,new Position(88000,0),SettlementKind.Fortress,20), Is.True);
            Assert.That(GeneratedSettlementLayout.Separated(origin,SettlementKind.City,new Position(0,54000),SettlementKind.Village,10), Is.False);
            Assert.That(GeneratedSettlementLayout.Separated(origin,SettlementKind.City,new Position(0,56000),SettlementKind.Village,10), Is.True);
        }

        [Test]
        public void GallicDruidHouseAndBarracksFaceTheCourtFromTheLeft()
        {
            var origin = new Position(1000,1000);
            var hall = GeneratedSettlementLayout.CenterBuildingPosition(origin);
            foreach (int kind in new[] { 0, 4 })
            {
                var point = GeneratedSettlementLayout.ServicePosition(origin,kind,0);
                var door = GeneratedSettlementLayout.ServiceEntrance(WorldLayout.Prototype,origin,point,kind);
                Assert.That(point.X - point.Z, Is.LessThan(hall.X - hall.Z));
                Assert.That(door.X - door.Z, Is.GreaterThan(point.X - point.Z));
            }
            Assert.That(GeneratedSettlementLayout.ServicePosition(origin,4,1).Z, Is.LessThan(hall.Z));
        }

        [TestCase(1, 7, 12, 16)]
        [TestCase(2, 14, 26, 35)]
        [TestCase(4, 36, 64, 88)]
        [TestCase(8, 51, 92, 96)]
        public void AutomaticDensityUsesPlayableArea(int scale, int sparse, int normal, int dense)
        {
            var world = WorldLayout.ForSkirmishScale(scale);
            if (scale >= 4)
            {
                var old = WorldLayout.FromScale(scale);
                Assert.That((long)world.HalfWidth * world.HalfDepth, Is.GreaterThan((long)old.HalfWidth * old.HalfDepth));
            }
            Assert.That(WorldSettlements.SkirmishTargetCount(world, SettlementDensity.Classic, 0, 2), Is.EqualTo(5));
            Assert.That(WorldSettlements.SkirmishTargetCount(world, SettlementDensity.Sparse, 0, 2), Is.EqualTo(sparse));
            Assert.That(WorldSettlements.SkirmishTargetCount(world, SettlementDensity.Normal, 0, 2), Is.EqualTo(normal));
            Assert.That(WorldSettlements.SkirmishTargetCount(world, SettlementDensity.Dense, 0, 2), Is.EqualTo(dense));
            foreach (SettlementDensity density in Enum.GetValues(typeof(SettlementDensity)))
                Assert.That(WorldSettlements.SkirmishTargetCount(world, density, 9, 2), Is.EqualTo(9));
        }

        [TestCase(62,1,13)]
        [TestCase(56,2,12)]
        [TestCase(8,4,4)]
        [TestCase(3,1,1)]
        public void FoodBudgetRetainsEveryRequiredIslandVillage(int neutral,int reserved,int expected)
        {
            Assert.That(WorldSettlements.FoodVillageTarget(neutral,reserved), Is.EqualTo(expected));
        }

        [Test]
        public void LargeContinentAddsAccessibleMinorSettlementsWithoutPadOverlap()
        {
            var world = WorldLayout.ForSkirmishScale(4);
            Assert.That(WorldMapGeneration.TryGenerate(world,1729,MapFamily.Continent,ForestDensity.Normal,
                SettlementDensity.Normal,0,8,out var generated,out var attempts,players:2,plannedStarts:true),Is.True,
                string.Join("; ",attempts.SelectMany(a=>a.Issues).Select(i=>i.Message)));
            var sites = generated.Terrain.Settlements;
            Assert.That(sites.RequestedCount, Is.EqualTo(64));
            Assert.That(sites.Count, Is.GreaterThan(22));
            var roles = new HashSet<SettlementKind>();
            for (int i = 0; i < sites.Count; i++)
            {
                var a = sites.At(i);
                if (i >= 2) roles.Add(a.Kind);
                Assert.That(generated.Roads.RegionOfSite(i), Is.EqualTo(generated.Roads.RegionOfSite(0)));
                for (int j = 0; j < i; j++)
                {
                    var b = sites.At(j);
                    Assert.That(GeneratedSettlementLayout.Separated(a.Position,a.Kind,b.Position,b.Kind), Is.True);
                }
            }
            int food = Enumerable.Range(2,sites.Count-2).Count(i => sites.At(i).Kind == SettlementKind.Village);
            Assert.That(food, Is.InRange(1,13));
            Assert.That(roles, Does.Contain(SettlementKind.Village));
            Assert.That(roles, Does.Contain(SettlementKind.GallicOutpost));
            Assert.That(roles, Does.Contain(SettlementKind.RomanOutpost));
        }

        /// <summary>Planned small and larger island worlds have non-overlapping civic pads,
        /// complete defenses, usable gate roads, and unique starting formations.</summary>
        [TestCase(1,MapFamily.Continent,2)]
        [TestCase(1,MapFamily.Island,2)]
        [TestCase(4,MapFamily.Mountainous,4)]
        public void CompleteTownLayoutSurvivesGeneration(int scale,MapFamily family,int players)
        {
            var world=WorldLayout.ForSkirmishScale(scale);
            Assert.That(WorldMapGeneration.TryGenerate(world,1729,family,ForestDensity.Normal,SettlementDensity.Classic,players+3,
                4,out var generated,out var attempts,players:players,plannedStarts:true),Is.True,
                string.Join("; ",attempts.SelectMany(a=>a.Issues).Select(i=>i.Message)));
            var nav=generated.Roads.CreateClassicNavigation();
            var options=new ClassicMatchOptions(Enumerable.Range(0,players).Select(i=>i%2==0?Civilization.Gaul:Civilization.Roman).ToArray(),
                disableWildlife:true,disableRuins:true,disableStonehenge:true);
            using var match=new Match(navigation:nav,terrain:generated.Terrain,classicRules:true,matchOptions:options,generatedRoads:generated.Roads);
            for (int f=0;f<players;f++)
            {
                int home=match.HomeSettlement(f);
                var all=Enumerable.Range(0,match.StructureCount).Select(match.StructureAt).Where(s=>s.Site==home).ToArray();
                Assert.That(all.Length,Is.EqualTo(1+ClassicResearch.ServiceCount+
                    GeneratedSettlementLayout.Fortifications(match.SettlementAt(home).Position,home).Count()));
                foreach (var building in all.Where(s=>(uint)s.Kind<ClassicResearch.ServiceCount))
                {
                    Assert.That(nav.IsWalkable(building.Position),Is.False);
                    Assert.That(match.TryGeneratedServiceEntrance(building.Id,out var doorway),Is.True);
                    Assert.That(nav.IsWalkable(doorway),Is.True);
                    foreach (int cell in match.GeneratedCivicFootprint(building.Id))
                        Assert.That(nav.IsBlocked(cell%nav.WidthCells,cell/nav.WidthCells),Is.True);
                }
                int center=match.SettlementCenterAt(home);
                Assert.That(nav.IsWalkable(match.StructureAt(center).Position),Is.False);
                Assert.That(match.TryGeneratedCenterEntrance(home,out var entrance),Is.True);
                Assert.That(entrance,Is.EqualTo(match.SettlementAt(home).Position));
                Assert.That(nav.IsWalkable(entrance),Is.True);
                foreach (int cell in match.GeneratedCivicFootprint(center))
                    Assert.That(nav.IsBlocked(cell%nav.WidthCells,cell/nav.WidthCells),Is.True);
                Assert.That(all.Count(s=>s.Kind==ClassicStructureKind.Gate && s.GateOpen && s.GeneratedSpan==3),Is.EqualTo(4));
                Assert.That(all.Select(s=>s.Position).Distinct().Count(),Is.EqualTo(all.Length));
                Assert.That(match.LivingCount(f),Is.EqualTo(Match.StartingUnitsPerFaction));
                foreach (var piece in all.Where(s=>s.GeneratedSpan>0 && s.Kind!=ClassicStructureKind.Gate))
                    foreach (int cell in GeneratedSettlementLayout.Footprint(world,NavigationGrid.CellSize,piece.Position,piece.GeneratedSpan,piece.GeneratedAlongZ))
                        Assert.That(nav.IsBlocked(cell%nav.WidthCells,cell/nav.WidthCells),Is.True);
            }
        }

        /// <summary>Original village wings and civic center claims are disjoint, and the entrance is unblocked.</summary>
        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void VillageClaimsKeepAllAccessAvenues(int variant)
        {
            var world=WorldLayout.ForSkirmishScale(2);
            var position=new Position(1000,1000);
            var site=new SettlementSite(variant,position,SettlementKind.Village,-1,false);
            var cells=GeneratedSettlementLayout.CenterFootprint(world,position,site.Kind,site.Id).ToArray();
            Assert.That(cells.Length,Is.EqualTo(45));
            Assert.That(cells.Distinct().Count(),Is.EqualTo(cells.Length));
            int entrance=world.ZCell(position.Z,ProceduralTerrain.Step)*world.Columns(ProceduralTerrain.Step)
                +world.XCell(position.X,ProceduralTerrain.Step);
            Assert.That(cells.Contains(entrance),Is.False,"The entrance must not be part of the building footprint.");
            Assert.That(WorldMapValidator.HasSettlementEntranceAccess(world,site),Is.True);
        }

        /// <summary>Service claims release independently and can be restored without blocking the center entrance.</summary>
        [Test]
        public void CivicFootprintDamageAndRestorePreservesEntrance()
        {
            var world=WorldLayout.ForSkirmishScale(2);
            Assert.That(WorldMapGeneration.TryGenerate(world,1729,MapFamily.Continent,ForestDensity.None,
                SettlementDensity.Classic,5,8,out var generated,out var attempts,players:2,plannedStarts:true),Is.True,
                string.Join("; ",attempts.SelectMany(a=>a.Issues).Select(i=>i.Message)));
            var nav=generated.Roads.CreateClassicNavigation();
            using var match=new Match(navigation:nav,terrain:generated.Terrain,classicRules:true,
                matchOptions:new ClassicMatchOptions(new[]{Civilization.Gaul,Civilization.Roman}),generatedRoads:generated.Roads);
            int home=match.HomeSettlement(0), service=match.ServiceStructure(home,SettlementService.Barracks);
            var cells=match.GeneratedCivicFootprint(service);
            Assert.That(cells.Length,Is.EqualTo(15));
            Assert.That(match.TryGeneratedCenterEntrance(home,out var entrance),Is.True);
            Assert.That(match.TryGeneratedServiceEntrance(service,out var serviceDoor),Is.True);
            Assert.That(nav.IsWalkable(serviceDoor),Is.True);
            typeof(Match).GetMethod("DamageStructure",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)
                .Invoke(match,new object[]{service,Match.BuildingHealth});
            Assert.That(match.StructureAt(service).Alive,Is.False);
            foreach (int cell in cells) Assert.That(nav.IsBlocked(cell%nav.WidthCells,cell/nav.WidthCells),Is.False);
            Assert.That(match.QueueStructureRepair(0,service),Is.True);
            for (int tick=0;tick<3*Match.TicksPerSecond;tick++) match.Step();
            Assert.That(match.StructureAt(service).Alive,Is.True);
            foreach (int cell in cells) Assert.That(nav.IsBlocked(cell%nav.WidthCells,cell/nav.WidthCells),Is.True);
            Assert.That(nav.IsWalkable(entrance),Is.True);
            Assert.That(nav.IsWalkable(serviceDoor),Is.True);
            Assert.That(match.QueueGarrisonEntry(0,new[]{0},home),Is.True);
            for (int tick=0;tick<300 && match.GarrisonCount(0,home)==0;tick++) match.Step();
            Assert.That(match.GarrisonCount(0,home),Is.EqualTo(1));
            Assert.That(match.QueueGarrisonExit(0,home),Is.True);
            match.Step();
            Assert.That(match.GarrisonCount(0,home),Is.Zero);
            Assert.That(match.TryGetUnit(0,out var released),Is.True);
            Assert.That(released.OnField && nav.IsWalkable(released.Position),Is.True);
            for (int site=0;site<generated.Terrain.Settlements.Count;site++)
            {
                if (match.SettlementAt(site).Kind!=SettlementKind.Village) continue;
                Assert.That(match.TryGeneratedCenterEntrance(site,out var villageDoor),Is.True);
                Assert.That(nav.IsWalkable(villageDoor),Is.True);
                foreach(int cell in match.GeneratedCivicFootprint(match.SettlementCenterAt(site)))
                    Assert.That(nav.IsBlocked(cell%nav.WidthCells,cell/nav.WidthCells),Is.True);
            }
        }

        /// <summary>The larger roster is an explicit simulation experiment, never a silently enabled Classic configuration.</summary>
        [TestCase(12,4)]
        [TestCase(16,4)]
        [TestCase(24,8)]
        [TestCase(32,8)]
        public void ExtendedRosterRequiresOptInAndPlansEveryHome(int count,int scale)
        {
            var nations=Enumerable.Repeat(Civilization.Gaul,count).ToArray();
            Assert.Throws<ArgumentOutOfRangeException>(()=>new ClassicMatchOptions(nations));
            var options=new ClassicMatchOptions(nations,experimentalExtendedRoster:true,disableWildlife:true,disableRuins:true,disableStonehenge:true);
            Assert.That(options.ExtendedRoster,Is.True);
            Assert.That(options.TeamAt(count-1),Is.EqualTo(count-1));
            var world=WorldLayout.ForSkirmishScale(scale);
            Assert.That(WorldSettlements.PlanningCapacity(world),Is.GreaterThanOrEqualTo(count));
            Assert.That(WorldMapGeneration.TryGenerate(world,1729,MapFamily.Continent,ForestDensity.None,SettlementDensity.Classic,count+3,
                4,out var generated,out var attempts,players:count,plannedStarts:true),Is.True,
                string.Join("; ",attempts.SelectMany(a=>a.Issues).Select(i=>i.Message)));
            using var match=new Match(navigation:generated.Roads.CreateClassicNavigation(),terrain:generated.Terrain,
                classicRules:true,matchOptions:options,fogOfWar:true,generatedRoads:generated.Roads);
            Assert.That(match.PlayerCount,Is.EqualTo(count));
            Assert.That(match.LivingCount(count-1),Is.EqualTo(Match.StartingUnitsPerFaction));
            Assert.That((match.HostileMask(0)&(1<<(count-1)))!=0,Is.True);
            match.Step();
            Assert.That(match.Fog.VisibleCells(count-1),Is.GreaterThan(0));
        }

        /// <summary>Opt-in full procedural acceptance matrix, including odd roster sizes.</summary>
        [Test, Explicit("Complete 2–32 roster generation matrix")]
        public void EveryRosterSizeGeneratesAndValidates()
        {
            for (int count=2;count<=32;count++)
            {
                var world=WorldLayout.ForSkirmishScale(count<=4?2:count<=16?4:8);
                Assert.That(WorldMapGeneration.TryGenerate(world,1729,MapFamily.Continent,ForestDensity.None,
                    SettlementDensity.Classic,count+3,8,out var generated,out var attempts,players:count,plannedStarts:true),Is.True,
                    $"Roster {count}: "+string.Join("; ",attempts.SelectMany(a=>a.Issues).Select(i=>i.Message)));
                Assert.That(generated.Validation.PlannedPlayers,Is.EqualTo(count));
                Assert.That(generated.Validation.PlayerAccess.Count,Is.EqualTo(count));
                Assert.That(generated.Validation.PlayerAccess.All(a=>a.NearestFoodCells>=0),Is.True);
            }
        }

        /// <summary>All four supported dimensions accept the same deterministic configuration and retain the original seed.</summary>
        [TestCase(1)] [TestCase(2)] [TestCase(4)] [TestCase(8)]
        public void ValidOriginalSeedIsNotReplaced(int scale)
        {
            bool success = WorldMapGeneration.TryGenerate(WorldLayout.FromScale(scale), 1729, MapFamily.Continent,
                ForestDensity.Normal, SettlementDensity.Classic, 0, 4, out var generated, out var reports);
            Assert.That(success, Is.True, string.Join("; ", reports.SelectMany(a => a.Issues).Select(i => i.Code)));
            Assert.That(generated.EffectiveSeed, Is.EqualTo(1729));
            Assert.That(reports.Count, Is.EqualTo(1));
            Assert.That(generated.Validation.Columns, Is.EqualTo(48 * scale));
            Assert.That(generated.Validation.Rows, Is.EqualTo(32 * scale));
        }

        /// <summary>Fingerprint is stable for the same geography and changes with a different seed or forest density.</summary>
        [Test]
        public void FingerprintsDescribeActualComposedWorld()
        {
            var world = WorldLayout.Prototype;
            string Fingerprint(int seed, ForestDensity density)
            {
                var roads = new WorldRoads(new WorldVegetation(new ProceduralTerrain(world, seed), density));
                return WorldMapValidator.Validate(roads, roads.CreateNavigation()).Fingerprint;
            }
            string original = Fingerprint(1729, ForestDensity.None);
            Assert.That(Fingerprint(1729, ForestDensity.None), Is.EqualTo(original));
            Assert.That(Fingerprint(-1729, ForestDensity.None), Is.Not.EqualTo(original));
            // Use a larger world for a positive plant population outside settlement clearances.
            var terrain = new ProceduralTerrain(WorldLayout.FromScale(2), 1729);
            var none = new WorldRoads(new WorldVegetation(terrain, ForestDensity.None));
            var dense = new WorldRoads(new WorldVegetation(terrain, ForestDensity.Dense));
            Assert.That(dense.Vegetation.PlantCount, Is.GreaterThan(0));
            Assert.That(WorldMapValidator.Validate(none, none.CreateNavigation()).Fingerprint,
                Is.Not.EqualTo(WorldMapValidator.Validate(dense, dense.CreateNavigation()).Fingerprint));
        }

        /// <summary>Incorrect navigation must fail even when the terrain and road objects are otherwise valid.</summary>
        [Test]
        public void RejectsWrongMask()
        {
            var terrain = new ProceduralTerrain(WorldLayout.Prototype, 1729);
            var roads = new WorldRoads(new WorldVegetation(terrain));
            var nav = new NavigationGrid(new bool[terrain.Columns * terrain.Rows], terrain.World);
            var report = WorldMapValidator.Validate(roads, nav);
            Assert.That(report.IsPlayable, Is.False);
            Assert.That(report.Issues.Any(i => i.Code == "land_mask" && i.IsError), Is.True);
        }

        /// <summary>Even with the correct terrain mask, old road speed bonuses are no longer valid gameplay data.</summary>
        [Test]
        public void RejectsNonuniformRoadSpeed()
        {
            var terrain = new ProceduralTerrain(WorldLayout.Prototype, 1729);
            var roads = new WorldRoads(new WorldVegetation(terrain));
            var reference = roads.CreateNavigation();
            var mask = new bool[reference.CellCount]; var speed = new byte[reference.CellCount];
            for (int z = 0; z < reference.DepthCells; z++) for (int x = 0; x < reference.WidthCells; x++)
            {
                int i = z * reference.WidthCells + x;
                mask[i] = reference.IsBlocked(x, z);
                speed[i] = (byte)(roads.At(x, z) == RoadKind.None ? 100 : 130);
            }
            var report = WorldMapValidator.Validate(roads, new NavigationGrid(mask, terrain.World, speed));
            Assert.That(report.IsPlayable, Is.False);
            Assert.That(report.Issues.Any(i => i.Code == "road_mask" && i.IsError), Is.True);
            Assert.That(report.Issues.Any(i => i.Code == "land_mask" && i.IsError), Is.False);
        }

        /// <summary>Wrong dimensions must return a diagnostic rather than index outside either grid.</summary>
        [Test]
        public void RejectsDifferentDimensions()
        {
            var terrain = new ProceduralTerrain(WorldLayout.Prototype, 1729);
            var roads = new WorldRoads(new WorldVegetation(terrain));
            var report = WorldMapValidator.Validate(roads, NavigationGrid.CreatePrototype(WorldLayout.FromScale(2)));
            Assert.That(report.IsPlayable, Is.False);
            Assert.That(report.Issues.Single().Code, Is.EqualTo("navigation_dimensions"));
        }

        /// <summary>Reject dynamic navigation mutations rather than mistakenly validating a running match as a fresh world.</summary>
        [Test]
        public void RejectsModifiedNavigation()
        {
            var terrain = new ProceduralTerrain(WorldLayout.Prototype, 1729);
            var roads = new WorldRoads(new WorldVegetation(terrain)); var nav = roads.CreateNavigation();
            using var match = new Match(navigation: nav, terrain: terrain);
            bool changed = false;
            for (int z = 0; z < nav.DepthCells && !changed; z++) for (int x = 0; x < nav.WidthCells && !changed; x++)
                changed = match.TrySetObstacle(x, z, true);
            Assert.That(changed, Is.True);
            Assert.That(WorldMapValidator.Validate(roads, nav).Issues.Single().Code, Is.EqualTo("navigation_mutated"));
        }

        /// <summary>Capacity warnings remain non-fatal and never force a new seed.</summary>
        [Test]
        public void SettlementShortfallDoesNotRejectPlayableMap()
        {
            bool success = WorldMapGeneration.TryGenerate(WorldLayout.Prototype, 1729, MapFamily.Continent,
                ForestDensity.None, SettlementDensity.Dense, 96, 4, out var generated, out var reports);
            Assert.That(success, Is.True);
            Assert.That(generated.EffectiveSeed, Is.EqualTo(1729));
            Assert.That(reports.Count, Is.EqualTo(1));
            Assert.That(generated.Validation.ActualSettlements, Is.LessThan(96));
            Assert.That(generated.Validation.Issues.Any(i => i.Code == "settlement_shortfall" && !i.IsError), Is.True);
        }

        /// <summary>All signed seeds produce unique deterministic attempts, including integer wraparound.</summary>
        [TestCase(int.MinValue)] [TestCase(int.MaxValue)] [TestCase(0)]
        public void RetrySequenceIsBoundedAndDeterministic(int seed)
        {
            var seen = new HashSet<int>();
            Assert.That(WorldMapGeneration.SeedForAttempt(seed, 0), Is.EqualTo(seed));
            for (int i = 0; i < WorldMapGeneration.MaximumAttempts; i++)
            {
                int candidate = WorldMapGeneration.SeedForAttempt(seed, i);
                Assert.That(seen.Add(candidate), Is.True);
                Assert.That(WorldMapGeneration.SeedForAttempt(seed, i), Is.EqualTo(candidate));
            }
            Assert.Throws<ArgumentOutOfRangeException>(() => WorldMapGeneration.SeedForAttempt(seed, WorldMapGeneration.MaximumAttempts));
        }

        /// <summary>Retry a known generation failure once, retain the original rejection and return the effective map.</summary>
        [Test]
        public void KnownFailureRetriesAndStopsOnSuccess()
        {
            var world = WorldLayout.Prototype;
            const int seed = 1729;
            int builds = 0;
            bool success = WorldMapGeneration.TryGenerateCore(world, seed, MapFamily.Continent, 4,
                candidate =>
                {
                    if (builds++ == 0) throw new MapGenerationException("Injected infeasible layout.");
                    return new WorldRoads(new WorldVegetation(new ProceduralTerrain(world, candidate), ForestDensity.None));
                }, WorldMapValidator.Validate, out var generated, out var reports);
            Assert.That(success, Is.True);
            Assert.That(builds, Is.EqualTo(2));
            Assert.That(reports.Count, Is.EqualTo(2));
            Assert.That(reports[0].Issues.Single().Code, Is.EqualTo("generation_feasibility"));
            Assert.That(generated.RequestedSeed, Is.EqualTo(seed));
            Assert.That(generated.EffectiveSeed, Is.EqualTo(WorldMapGeneration.SeedForAttempt(seed, 1)));
            Assert.That(generated.Attempts.Count, Is.EqualTo(2));
        }

        /// <summary>Retry hard validation failures, but stop at the exact limit and return no partial world.</summary>
        [Test]
        public void HardValidationFailuresExhaustBoundedAttempts()
        {
            var world = WorldLayout.Prototype;
            const int seed = -17;
            int builds = 0;
            bool success = WorldMapGeneration.TryGenerateCore(world, seed, MapFamily.Continent, 2,
                candidate =>
                {
                    builds++;
                    return new WorldRoads(new WorldVegetation(new ProceduralTerrain(world, candidate), ForestDensity.None));
                },
                (roads, nav) =>
                {
                    var report = new MapValidationReport(world, roads.Terrain.Seed, MapFamily.Continent);
                    report.Add("injected_error", "Synthetic validation failure.");
                    return report;
                }, out var generated, out var reports);
            Assert.That(success, Is.False);
            Assert.That(generated, Is.Null);
            Assert.That(builds, Is.EqualTo(2));
            Assert.That(reports.Count, Is.EqualTo(2));
            Assert.That(reports[1].Seed, Is.EqualTo(WorldMapGeneration.SeedForAttempt(seed, 1)));
            Assert.That(reports.All(r => !r.IsPlayable), Is.True);
        }

        /// <summary>Do not conceal an unexpected implementation failure behind random seed retries.</summary>
        [Test]
        public void UnexpectedFailurePropagatesWithoutRetry()
        {
            int builds = 0;
            Assert.Throws<InvalidOperationException>(() => WorldMapGeneration.TryGenerateCore(WorldLayout.Prototype, 1729,
                MapFamily.Continent, 4, candidate => { builds++; throw new InvalidOperationException("Unexpected fault."); },
                WorldMapValidator.Validate, out _, out _));
            Assert.That(builds, Is.EqualTo(1));
        }

        /// <summary>Invalid configuration is a caller error, not a feasibility failure eligible for retry.</summary>
        [Test]
        public void InvalidConfigurationDoesNotRetry()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => WorldMapGeneration.TryGenerate(WorldLayout.Prototype, 1729,
                MapFamily.Continent, ForestDensity.Normal, SettlementDensity.Classic, 4, 4, out _, out _));
            Assert.Throws<ArgumentOutOfRangeException>(() => WorldMapGeneration.TryGenerate(WorldLayout.Prototype, 1729,
                MapFamily.Continent, ForestDensity.Normal, SettlementDensity.Classic, 0, 0, out _, out _));
        }

        [TestCase(false,2)]
        [TestCase(true,1)]
        public void BalancePreferenceUsesBestPlayableCandidate(bool perfect,int expected)
        {
            var world=WorldLayout.Prototype;
            int builds=0;
            bool success=WorldMapGeneration.TryGenerateCore(world,1729,MapFamily.Continent,3,
                candidate=>new WorldRoads(new WorldVegetation(new ProceduralTerrain(world,candidate),ForestDensity.None)),
                (roads,nav)=>
                {
                    var report=new MapValidationReport(world,roads.Terrain.Seed,MapFamily.Continent);
                    int attempt=builds++;
                    if (attempt==0) report.Add("neutral_count_balance","Synthetic warning.",false);
                    if (attempt==0 || !perfect && attempt==1) report.Add("water_access_balance","Synthetic warning.",false);
                    if (!perfect && attempt==2) report.Add("water_access_balance","Synthetic warning.",false);
                    report.Add("settlement_shortfall","Unrelated warning.",false);
                    return report;
                },out var generated,out var reports,true);
            Assert.That(success,Is.True);
            Assert.That(generated.EffectiveSeed,Is.EqualTo(WorldMapGeneration.SeedForAttempt(1729,1)));
            Assert.That(reports.Count,Is.EqualTo(expected+1));
            Assert.That(generated.Validation.BalanceWarningCount,Is.EqualTo(perfect?0:1));
        }

        /// <summary>Cosmetic density leaves the land mask, geography and every constructed road unchanged.</summary>
        [Test]
        public void CosmeticDensityDoesNotChangeStrategicLayers()
        {
            var terrain = new ProceduralTerrain(WorldLayout.FromScale(2), 1729);
            var low = new WorldRoads(new WorldVegetation(terrain, ForestDensity.Normal, 0));
            var high = new WorldRoads(new WorldVegetation(terrain, ForestDensity.Normal, 100));
            var a = WorldMapValidator.Validate(low, low.CreateNavigation());
            var b = WorldMapValidator.Validate(high, high.CreateNavigation());
            Assert.That(a.IsPlayable && b.IsPlayable, Is.True);
            Assert.That(a.GeographyFingerprint, Is.EqualTo(b.GeographyFingerprint));
            Assert.That(a.Fingerprint, Is.Not.EqualTo(b.Fingerprint));
            Assert.That(a.TreeCells, Is.EqualTo(b.TreeCells));
            Assert.That(a.RoadCells, Is.EqualTo(b.RoadCells));
            Assert.That(low.LinkCount, Is.EqualTo(high.LinkCount));
            for (int i = 0; i < low.LinkCount; i++)
                Assert.That(low.LinkAt(i).Path.ToArray(), Is.EqualTo(high.LinkAt(i).Path.ToArray()));
        }

        /// <summary>All original civic variants retain connected gates and service entrances.</summary>
        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void CivicPlanningEnvelopeHasAccessibleServices(int variant)
        {
            var center = new Position(1000, 1000);
            for (int circuit=0;circuit<4;circuit++)
            {
                var site = new SettlementSite(circuit, center, SettlementKind.Fortress, 0, false);
                Assert.That(WorldMapValidator.HasCivicAccess(WorldLayout.FromScale(2), site, variant), Is.True);
            }
        }

        /// <summary>Roadless planned maps preserve conservative building reservations and dry port approaches.</summary>
        [Test]
        public void PlannedPortApproachesAndBuildingReservationsRemainValid()
        {
            Assert.That(WorldMapGeneration.TryGenerate(WorldLayout.ForSkirmishScale(2), 1729,
                MapFamily.Coastal, ForestDensity.Normal, SettlementDensity.Classic, 5, 4,
                out var world, out var reports, plannedStarts: true), Is.True,
                string.Join("; ", reports.SelectMany(a => a.Issues).Select(i => i.Message)));
            Assert.That(world.Roads.RoadCellCount,Is.Zero);
            foreach (int i in Enumerable.Range(0, world.Terrain.Settlements.Count))
            {
                var site = world.Terrain.Settlements.At(i);
                foreach (int cell in GeneratedSettlementLayout.RoadReservations(world.Terrain.World, site))
                    Assert.That(world.Roads.At(cell % world.Terrain.Columns, cell / world.Terrain.Columns), Is.EqualTo(RoadKind.None));
            }
            Assert.That(world.Validation.PlayerAccess.Count, Is.EqualTo(2));
            foreach (var access in world.Validation.PlayerAccess)
                Assert.That(access.NearestFoodCells, Is.GreaterThanOrEqualTo(0));
            using var match = new Match(navigation: world.Roads.CreateClassicNavigation(), terrain: world.Terrain,
                classicRules: true, matchOptions: new ClassicMatchOptions(new[] { Civilization.Gaul, Civilization.Roman }),
                generatedRoads: world.Roads);
            Assert.That(match.SettlementCount, Is.EqualTo(world.Terrain.Settlements.Count + world.Roads.PortCount));
            for (int port = 0; port < world.Roads.PortCount; port++)
            {
                var approach = world.Roads.PortAt(port);
                Assert.That(match.SettlementAt(world.Terrain.Settlements.Count + port).Position, Is.EqualTo(approach.Shore));
                Assert.That(GeneratedSettlementLayout.PortClear(approach.Shore, world.Terrain.Settlements), Is.True);
                Assert.That(world.Roads.HasNavigableWater(approach.Shore), Is.True);
            }
        }

        /// <summary>Explicit long-running acceptance sweep; feasible seeds must validate,
        /// infeasible seeds must return diagnostics rather than partial invalid worlds.</summary>
        [Test, Explicit("100-seed generation acceptance sweep")]
        public void PlannedSeedSweep()
        {
            int accepted = 0;
            for (int seed = 0; seed < 100; seed++)
            {
                bool success = WorldMapGeneration.TryGenerate(WorldLayout.ForSkirmishScale(2), seed,
                    MapFamily.Continent, ForestDensity.Normal, SettlementDensity.Classic, 5, 4,
                    out var generated, out var reports, plannedStarts: true);
                Assert.That(reports.Count, Is.InRange(1, 4), $"Seed {seed}");
                if (!success)
                {
                    Assert.That(generated, Is.Null, $"Seed {seed}");
                    Assert.That(reports.All(r => !r.IsPlayable), Is.True, $"Seed {seed}");
                    continue;
                }
                accepted++;
                Assert.That(generated.Validation.IsPlayable, Is.True, $"Seed {seed}");
                Assert.That(generated.Terrain.Settlements.Count, Is.EqualTo(5), $"Seed {seed}");
            }
            TestContext.WriteLine($"Accepted {accepted}/100 requested seeds.");
            Assert.That(accepted, Is.GreaterThan(0));
        }

    }
}
