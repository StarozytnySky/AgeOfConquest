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
