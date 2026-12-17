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
            Assert.That(generated.Validation.MinimumHomeDistanceCells,Is.GreaterThan(0));
            for (int f=0;f<players;f++)
            {
                var site=generated.Terrain.Settlements.At(f);
                Assert.That(site.HomeFaction,Is.EqualTo(f));
                Assert.That(site.Kind,Is.EqualTo(SettlementKind.Fortress));
            }
            var options=new ClassicMatchOptions(Enumerable.Repeat(Civilization.Gaul,players).ToArray());
            using var match=new Match(navigation:generated.Roads.CreateClassicNavigation(),terrain:generated.Terrain,
                classicRules:true,matchOptions:options);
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
        [Test]
        public void ModularCircuitHasFourDisjointGateways()
        {
            var world=WorldLayout.Prototype;
            var navigation=new NavigationGrid(new bool[world.Columns(NavigationGrid.CellSize)*world.Rows(NavigationGrid.CellSize)],world);
            Position center=navigation.GetCellCenter(24,16);
            var pieces=GeneratedSettlementLayout.Fortifications(center).ToArray();
            Assert.That(pieces.Count(p=>p.Kind==ClassicStructureKind.Gate),Is.EqualTo(4));
            Assert.That(pieces.Count(p=>p.Kind==ClassicStructureKind.Wall),Is.EqualTo(24));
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
            var center = new Position(0, 0);
            var anchors = new HashSet<Position>();
            for (int service = 0; service < ClassicResearch.ServiceCount; service++)
            {
                var point = GeneratedSettlementLayout.ServicePosition(center, service, variant);
                Assert.That(anchors.Add(point), Is.True);
                Assert.That(System.Math.Max(System.Math.Abs(point.X), System.Math.Abs(point.Z)), Is.LessThanOrEqualTo(12000));
                for (int unit = 0; unit < Match.StartingUnitsPerFaction; unit++)
                    Assert.That(point, Is.Not.EqualTo(GeneratedSettlementLayout.StartingPosition(center, unit)));
            }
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
            using var match=new Match(navigation:nav,terrain:generated.Terrain,classicRules:true,matchOptions:options);
            for (int f=0;f<players;f++)
            {
                int home=match.HomeSettlement(f);
                var all=Enumerable.Range(0,match.StructureCount).Select(match.StructureAt).Where(s=>s.Site==home).ToArray();
                Assert.That(all.Length,Is.EqualTo(46));
                Assert.That(all.Count(s=>s.Kind==ClassicStructureKind.Gate && s.GateOpen && s.GeneratedSpan==3),Is.EqualTo(4));
                Assert.That(all.Select(s=>s.Position).Distinct().Count(),Is.EqualTo(all.Length));
                Assert.That(match.LivingCount(f),Is.EqualTo(Match.StartingUnitsPerFaction));
                foreach (var piece in all.Where(s=>s.GeneratedSpan>0 && s.Kind!=ClassicStructureKind.Gate))
                    foreach (int cell in GeneratedSettlementLayout.Footprint(world,NavigationGrid.CellSize,piece.Position,piece.GeneratedSpan,piece.GeneratedAlongZ))
                        Assert.That(nav.IsBlocked(cell%nav.WidthCells,cell/nav.WidthCells),Is.True);
            }
        }

        /// <summary>The larger roster is an explicit simulation experiment, never a silently enabled Classic configuration.</summary>
        [TestCase(16,4)]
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
                classicRules:true,matchOptions:options,fogOfWar:true);
            Assert.That(match.PlayerCount,Is.EqualTo(count));
            Assert.That(match.LivingCount(count-1),Is.EqualTo(Match.StartingUnitsPerFaction));
            Assert.That((match.HostileMask(0)&(1<<(count-1)))!=0,Is.True);
            match.Step();
            Assert.That(match.Fog.VisibleCells(count-1),Is.GreaterThan(0));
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

    }
}
