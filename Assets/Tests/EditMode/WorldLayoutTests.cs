using System;
using System.Collections.Generic;
using Aoc.Simulation;
using NUnit.Framework;

namespace Aoc.Tests
{
    /// <summary>World geometry, scalable storage and actual simulation regression cases.</summary>
    public sealed class WorldLayoutTests
    {
        /// <summary>All chunks exactly cover the map, including the inclusive outer boundary.</summary>
        [TestCase(1)] [TestCase(2)] [TestCase(4)] [TestCase(8)]
        public void ChunksCoverWorld(int scale)
        {
            var world = WorldLayout.FromScale(scale);
            long area = 0;
            for (int i = 0; i < world.ChunkCount; i++)
            {
                world.GetChunkBounds(i, out Position min, out Position max);
                Assert.That(world.ChunkAt(min), Is.EqualTo(i));
                Assert.That(world.ChunkAt(new Position(max.X - 1, max.Z - 1)), Is.EqualTo(i));
                area += (long)(max.X - min.X) * (max.Z - min.Z);
            }
            Assert.That(area, Is.EqualTo(4L * world.HalfWidth * world.HalfDepth));
            Assert.That(world.ChunkAt(new Position(world.HalfWidth, world.HalfDepth)), Is.EqualTo(world.ChunkCount - 1));
            Assert.That(world.ChunkAt(new Position(world.HalfWidth + 1, 0)), Is.EqualTo(-1));
        }

        /// <summary>Extended stress tiers create real units with unique initial positions and run a tick.</summary>
        [TestCase(10000)] [TestCase(20000)] [TestCase(30000)] [TestCase(50000)]
        public void LargeArmiesRun(int count)
        {
            using var match = Match.CreateBenchmark(count);
            var positions = new HashSet<Position>();
            for (int i = 0; i < match.UnitCount; i++)
            {
                Assert.That(match.UnitAt(i).Id, Is.EqualTo(i));
                Assert.That(positions.Add(match.UnitAt(i).Position), Is.True);
            }
            Assert.That(positions.Count, Is.EqualTo(count));
            match.Step();
            Assert.That(match.Tick, Is.EqualTo(1));
            AssertPopulation(match);
        }

        /// <summary>Reject navigation dimensions inconsistent with the owning match.</summary>
        [Test]
        public void RejectsMismatchedNavigation()
        {
            Assert.Throws<ArgumentException>(() => new Match(navigation: NavigationGrid.CreatePrototype(), world: WorldLayout.FromScale(2)));
        }

        /// <summary>Use the larger map for movement, cell coordinates, and dynamic obstacles.</summary>
        [Test]
        public void NavigationUsesWorldBounds()
        {
            var world = WorldLayout.FromScale(4);
            var grid = NavigationGrid.CreatePrototype(world);
            using var match = new Match(navigation: grid, localAvoidance: true);
            Position goal = new Position(world.HalfWidth, world.HalfDepth);
            match.QueueMove(0, 0, new Position(int.MaxValue, int.MaxValue));
            match.Step();
            Assert.That(match.UnitAt(0).Destination, Is.EqualTo(goal));
            Position cell = grid.GetCellCenter(grid.WidthCells - 1, grid.DepthCells - 1);
            Assert.That(grid.IsWalkable(cell), Is.True);
            Assert.That(match.TrySetObstacle(grid.WidthCells - 1, grid.DepthCells - 1, true), Is.True);
            Assert.That(grid.IsWalkable(cell), Is.False);
            Assert.That((long)grid.CacheCapacity * grid.WidthCells * grid.DepthCells * sizeof(int), Is.LessThanOrEqualTo(16L * 1024 * 1024));
        }

        /// <summary>Small initial buffers grow during spawn and first tick without losing stable IDs.</summary>
        [Test]
        public void GrowsUnitBuffers()
        {
            using var match = new Match(localAvoidance: true, initialUnitCapacity: 2);
            int before = match.UnitCount;
            match.QueueRecruit(0, UnitKind.Infantry);
            match.Step();
            Assert.That(match.UnitCount, Is.EqualTo(before + 1));
            for (int i = 0; i < match.UnitCount; i++) Assert.That(match.UnitAt(i).Id, Is.EqualTo(i));
            AssertPopulation(match);
        }

        /// <summary>Check chunk population against actual living state after movement and combat.</summary>
        [Test]
        public void PopulationTracksMovementAndCasualties()
        {
            using var match = Match.CreateBenchmark(100, world: WorldLayout.FromScale(2));
            CombatTestScenario.QueueMeetingOrders(match);
            for (int i = 0; i < 180; i++)
            {
                match.Step();
                AssertPopulation(match);
            }
            Assert.That(match.LivingCount(0) + match.LivingCount(1), Is.LessThan(100));
        }

        /// <summary>Compare incremental counts with a complete scan of authoritative unit state.</summary>
        private static void AssertPopulation(Match match)
        {
            var counts = new int[match.World.ChunkCount * 2];
            for (int i = 0; i < match.UnitCount; i++)
            {
                UnitState unit = match.UnitAt(i);
                Assert.That(match.World.Contains(unit.Position), Is.True);
                if (unit.Alive) counts[match.World.ChunkAt(unit.Position) * 2 + unit.Faction]++;
            }
            for (int i = 0; i < match.World.ChunkCount; i++)
            for (int faction = 0; faction < 2; faction++)
                Assert.That(match.GetChunkPopulation(i, faction), Is.EqualTo(counts[i * 2 + faction]));
        }
    }
}
