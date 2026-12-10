using System;
using System.Collections.Generic;
using Aoc.Simulation;
using NUnit.Framework;

namespace Aoc.Tests
{
    /// <summary>Exercise the authoritative territory layer without a Unity renderer.</summary>
    public sealed class WorldTerritoriesTests
    {
        /// <summary>On flat land the partition equals Manhattan distance with lower-ID ties.</summary>
        [TestCase(1)] [TestCase(8)]
        public void FlatPartitionMatchesDistanceOracle(int scale)
        {
            var world = WorldLayout.FromScale(scale);
            using var match = new Match(world: world);
            WorldTerritories t = match.Territories;
            int[] counts = new int[match.SettlementCount];
            for (int z = 0; z < t.Rows; z++) for (int x = 0; x < t.Columns; x++)
            {
                int best = -1, distance = int.MaxValue;
                for (int i = 0; i < match.SettlementCount; i++)
                {
                    Position p = match.SettlementAt(i).Position;
                    int d = Math.Abs(x - world.XCell(p.X, WorldTerritories.Step)) + Math.Abs(z - world.ZCell(p.Z, WorldTerritories.Step));
                    if (d < distance) { best = i; distance = d; }
                }
                Assert.That(t.RegionAt(x,z), Is.EqualTo(best)); counts[best]++;
            }
            for (int i = 0; i < counts.Length; i++) Assert.That(t.At(i).CellCount, Is.EqualTo(counts[i]));
            Assert.That(t.UnclaimedCellCount, Is.Zero);
            Assert.That(t.RegionAt(new Position(world.HalfWidth + 1, 0)), Is.EqualTo(WorldTerritories.Unclaimed));
            Assert.That(t.RegionAt(new Position(world.HalfWidth, world.HalfDepth)), Is.EqualTo(t.RegionAt(t.Columns-1,t.Rows-1)));
            AssertAccounting(t);
        }

        /// <summary>All seven families retain connected region geography and exclude water and rock, regardless of vegetation.</summary>
        [TestCase(MapFamily.Continent)] [TestCase(MapFamily.Coastal)] [TestCase(MapFamily.Island)]
        [TestCase(MapFamily.SmallIslands)] [TestCase(MapFamily.LargeIslands)] [TestCase(MapFamily.Mountainous)] [TestCase(MapFamily.Mediterranean)]
        public void TerrainRegionsAreConnectedAndStable(MapFamily family)
        {
            var world = WorldLayout.FromScale(2);
            var terrain = new ProceduralTerrain(world, 1729, family, SettlementDensity.Dense);
            using var match = new Match(navigation: terrain.CreateNavigation(), terrain: terrain);
            using var forest = new Match(navigation: new WorldVegetation(terrain, ForestDensity.Dense).CreateNavigation(), terrain: terrain);
            WorldTerritories t = match.Territories;
            int dry = 0, unclaimed = 0;
            for (int z = 0; z < t.Rows; z++) for (int x = 0; x < t.Columns; x++)
            {
                int region = t.RegionAt(x,z);
                Assert.That(forest.Territories.RegionAt(x,z), Is.EqualTo(region));
                TerrainSurface surface = terrain.SurfaceAt(x,z);
                if (surface == TerrainSurface.Water || surface == TerrainSurface.Rock)
                { Assert.That(region, Is.EqualTo(WorldTerritories.Unclaimed)); continue; }
                dry++;
                if (region == WorldTerritories.Unclaimed) unclaimed++;
                else Assert.That(region, Is.InRange(0, t.RegionCount-1));
            }
            Assert.That(t.ClaimableCellCount, Is.EqualTo(dry));
            Assert.That(t.UnclaimedCellCount, Is.EqualTo(unclaimed));
            if (family == MapFamily.SmallIslands || family == MapFamily.LargeIslands || family == MapFamily.Mediterranean)
                Assert.That(unclaimed, Is.GreaterThan(0));
            var visited = new bool[t.Columns*t.Rows]; var queue = new Queue<int>();
            for (int i = 0; i < t.RegionCount; i++)
            {
                Position p = match.SettlementAt(i).Position;
                Assert.That(t.RegionAt(p), Is.EqualTo(i));
                Assert.That(t.At(i).Owner, Is.EqualTo(match.SettlementAt(i).Owner));
                int count = 0;
                Visit(world.ZCell(p.Z, WorldTerritories.Step)*t.Columns + world.XCell(p.X, WorldTerritories.Step));
                while (queue.Count != 0)
                {
                    int cell = queue.Dequeue(), x = cell % t.Columns, z = cell / t.Columns; count++;
                    if (x > 0) Visit(cell-1); if (x+1 < t.Columns) Visit(cell+1);
                    if (z > 0) Visit(cell-t.Columns); if (z+1 < t.Rows) Visit(cell+t.Columns);
                }
                Assert.That(count, Is.EqualTo(t.At(i).CellCount));
                void Visit(int cell)
                {
                    if (visited[cell] || t.RegionAt(cell%t.Columns,cell/t.Columns) != i) return;
                    visited[cell] = true; queue.Enqueue(cell);
                }
            }
            AssertAccounting(t);
        }

        /// <summary>Disputes never transfer ownership prematurely; cancellation and completed capture update only region control.</summary>
        [Test]
        public void DisputeAndCaptureUpdateIncrementally()
        {
            var backend = new CaptureFixture();
            using var match = new Match(backend);
            WorldTerritories t = match.Territories;
            int region = t.RegionAt(new Position(0,0));
            int count = t.At(region).CellCount, blue = t.OwnedCells(0), neutral = t.OwnedCells(-1);
            int revision = t.Revision;
            backend.Mode = 1; match.Step();
            Assert.That(t.At(region).Contested, Is.True);
            Assert.That(t.At(region).Owner, Is.EqualTo(-1));
            Assert.That(t.ContestedCellCount, Is.EqualTo(count));
            Assert.That(t.Revision, Is.EqualTo(revision+1));
            match.Step(); Assert.That(t.Revision, Is.EqualTo(revision+1));
            backend.Mode = 2; match.Step();
            Assert.That(t.At(region).Contested, Is.True);
            Assert.That(match.SettlementAt(region).CaptureTicks, Is.Zero);
            Assert.That(t.Revision, Is.EqualTo(revision+1));
            backend.Mode = 0; match.Step();
            Assert.That(t.At(region).Contested, Is.False); Assert.That(t.ContestedCellCount, Is.Zero);
            Assert.That(t.Revision, Is.EqualTo(revision+2));
            backend.Mode = 1;
            for (int i = 0; i < Match.CaptureDuration-1; i++) match.Step();
            Assert.That(t.At(region).Owner, Is.EqualTo(-1));
            match.Step();
            Assert.That(t.At(region).Owner, Is.EqualTo(0)); Assert.That(t.At(region).Contested, Is.False);
            Assert.That(t.OwnedCells(0), Is.EqualTo(blue+count)); Assert.That(t.OwnedCells(-1), Is.EqualTo(neutral-count));
            Assert.That(t.RegionAt(new Position(0,0)), Is.EqualTo(region));
            Assert.That(t.Revision, Is.EqualTo(revision+4));
            Assert.That(match.Result, Is.EqualTo(MatchResult.Running));
            AssertAccounting(t);
        }

        /// <summary>Territorial ownership never acts as a movement restriction, and isolated benchmarks allocate no regions.</summary>
        [Test]
        public void MovementAndBenchmarkAreIndependent()
        {
            using var match = new Match();
            UnitState unit = match.UnitAt(0);
            Position target = match.SettlementAt(1).Position;
            Assert.That(match.Territories.At(match.Territories.RegionAt(target)).Owner, Is.EqualTo(1));
            match.QueueMove(0, unit.Id, target); match.Step();
            Assert.That(match.TryGetUnit(unit.Id, out UnitState moved), Is.True);
            Assert.That(moved.Destination, Is.EqualTo(target));
            using var benchmark = Match.CreateBenchmark(1000);
            Assert.That(benchmark.Territories, Is.Null);
        }

        /// <summary>Check that controlled, neutral and unclaimed areas account for every eligible cell.</summary>
        private static void AssertAccounting(WorldTerritories t)
        {
            Assert.That(t.OwnedCells(-1)+t.OwnedCells(0)+t.OwnedCells(1)+t.UnclaimedCellCount, Is.EqualTo(t.ClaimableCellCount));
            Assert.That(t.OwnedSquareMeters(0), Is.EqualTo(t.OwnedCells(0)*4L));
            Assert.That(t.ContestedCellCount, Is.InRange(0,t.ClaimableCellCount-t.UnclaimedCellCount));
        }

        /// <summary>Controlled movement isolates capture and contested transitions from autonomous routing.</summary>
        private sealed class CaptureFixture : IMovementBackend
        {
            private Position[] initial;
            public int Mode;
            /// <summary>Place the two heroes in the capture radius but beyond each other's weapon range.</summary>
            public void Execute(MovementInput[] input, Position[] output, int count)
            {
                if (initial == null)
                {
                    initial = new Position[count]; for (int i = 0; i < count; i++) initial[i] = input[i].From;
                }
                for (int i = 0; i < count; i++) output[i] = i < initial.Length ? initial[i] : input[i].From;
                if (Mode == 1 || Mode == 2) output[0] = new Position(-3500,0);
                if (Mode == 2) output[9] = new Position(3500,0);
            }
            /// <summary>No external resources are owned.</summary>
            public void Dispose() { }
        }
    }
}
