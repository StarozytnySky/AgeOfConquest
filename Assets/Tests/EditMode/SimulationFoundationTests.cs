#if UNITY_EDITOR
using Aoc.Jobs;
#endif
using Aoc.Simulation;
using NUnit.Framework;

namespace Aoc.Tests
{
    public sealed class SimulationFoundationTests
    {
        [TestCase(0, 0, 100, 0, 40, 40, 0)]
        [TestCase(0, 0, -100, 100, 40, -28, 28)]
        [TestCase(0, 0, 3, 4, 7, 3, 4)]
        [TestCase(0, 0, 3, 4, 5, 3, 4)]
        [TestCase(9, -9, 100, 100, 0, 9, -9)]
        public void MovementKernelUsesIntegerRules(int x, int z, int tx, int tz, int speed, int expectedX, int expectedZ)
        {
            Position result = MovementKernel.Advance(new MovementInput
            {
                From = new Position(x, z), To = new Position(tx, tz), Speed = speed
            });
            Assert.That(result.X, Is.EqualTo(expectedX));
            Assert.That(result.Z, Is.EqualTo(expectedZ));
        }

        /// <summary>Movement never spends more than its integer Euclidean budget and does not slow diagonals materially.</summary>
        [TestCase(10000, 10000)]
        [TestCase(-10000, 10000)]
        [TestCase(10000, -7000)]
        [TestCase(-3000, -10000)]
        public void DirectionIndependentMovementBudget(int x, int z)
        {
            var from = new Position(0, 0);
            const int speed = 100;
            var next = MovementKernel.Advance(new MovementInput { From = from, To = new Position(x, z), Speed = speed });
            Assert.That(next.DistanceSquared(from), Is.InRange(98L * 98, 100L * 100));
        }

        /// <summary>Extreme public coordinates remain monotonic and avoid overflow when both axes are wide.</summary>
        [Test]
        public void WideDiagonalMovementRemainsBounded()
        {
            var from = new Position(int.MinValue, int.MinValue);
            var next = MovementKernel.Advance(new MovementInput
                { From = from, To = new Position(int.MaxValue, int.MaxValue), Speed = int.MaxValue });
            Assert.That(next.X, Is.GreaterThan(from.X));
            Assert.That(next.X, Is.EqualTo(next.Z));
            Assert.That(next.DistanceSquared(from), Is.LessThanOrEqualTo((long)int.MaxValue * int.MaxValue));
        }

        [TestCase(100)]
        [TestCase(500)]
        [TestCase(1000)]
        [TestCase(2000)]
        [TestCase(5000)]
        public void BenchmarkCreatesRequestedArmySize(int count)
        {
            using (var match = Match.CreateBenchmark(count))
            {
                Assert.That(match.UnitCount, Is.EqualTo(count));
                Assert.That(match.LivingCount(0), Is.EqualTo(count / 2));
                Assert.That(match.LivingCount(1), Is.EqualTo(count / 2));
                match.Step();
                Assert.That(match.Tick, Is.EqualTo(1));
            }
        }

        /// <summary>Repeat short isolated Classic traffic runs at the required active-unit scales.
        /// This is not a full-world or performance acceptance benchmark.</summary>
        [TestCase(5000)]
        [TestCase(10000)]
        [TestCase(20000)]
        public void ClassicTrafficRemainsDeterministicAtScale(int count)
        {
            using var a = Match.CreateBenchmark(count, localAvoidance: true, classicRules: true);
            using var b = Match.CreateBenchmark(count, localAvoidance: true, classicRules: true);
            Assert.That(a.UnitCount, Is.EqualTo(count));
            Assert.That(b.UnitCount, Is.EqualTo(count));
            for (int tick = 0; tick < 8; tick++)
            {
                a.Step(); b.Step();
                Assert.That(a.Tick, Is.EqualTo(b.Tick));
                Assert.That(a.UnitCount, Is.EqualTo(b.UnitCount));
                for (int i = 0; i < a.UnitCount; i++)
                    if (!a.UnitAt(i).Equals(b.UnitAt(i))) Assert.Fail($"Traffic diverged at {tick}/{i}.");
            }
        }

        [Test]
        public void SpatialGridMatchesFullScanInCombat()
        {
            using (var indexed = Match.CreateBenchmark(100))
            using (var reference = Match.CreateBenchmark(100, useSpatialGrid: false))
            {
                CombatTestScenario.QueueMeetingOrders(indexed);
                CombatTestScenario.QueueMeetingOrders(reference);
                for (int tick = 0; tick < 180; tick++)
                {
                    indexed.Step(); reference.Step();
                    AssertEquivalent(indexed, reference);
                }
                Assert.That(indexed.LivingCount(0) + indexed.LivingCount(1), Is.LessThan(100));
            }
        }

        [Test]
        public void SpatialGridMatchesFullScanDuringNormalPlay()
        {
            using (var indexed = new Match())
            using (var reference = new Match(useSpatialGrid: false))
            {
                for (int tick = 0; tick < 600; tick++)
                {
                    if (tick % 100 == 0)
                    {
                        indexed.QueueRecruit(0, UnitKind.Infantry);
                        reference.QueueRecruit(0, UnitKind.Infantry);
                        indexed.QueueMove(0, 0, indexed.SettlementAt(4).Position);
                        reference.QueueMove(0, 0, reference.SettlementAt(4).Position);
                    }
                    indexed.Step(); reference.Step();
                    AssertEquivalent(indexed, reference);
                }
            }
        }

#if UNITY_EDITOR
        [Test]
        public void JobsBackendMatchesManagedBackend()
        {
            using (var managed = Match.CreateBenchmark(100))
            using (var jobs = Match.CreateBenchmark(100, new BurstMovementBackend()))
            {
                for (int tick = 0; tick < 120; tick++)
                {
                    managed.Step(); jobs.Step();
                    AssertEquivalent(managed, jobs);
                }
            }
        }

        [Test]
        public void JobsBackendGrowsAndReleasesBuffers()
        {
            var backend = new BurstMovementBackend();
            try
            {
                var input = new MovementInput[300];
                var output = new Position[300];
                input[299] = new MovementInput { From = new Position(0, 0), To = new Position(99, 0), Speed = 7 };
                backend.Execute(input, output, 2);
                backend.Execute(input, output, 300);
                Assert.That(output[299].X, Is.EqualTo(7));
            }
            finally
            {
                backend.Dispose();
                backend.Dispose();
            }
            Assert.Throws<System.ObjectDisposedException>(() => backend.Execute(new MovementInput[1], new Position[1], 1));
        }

#endif

        [Test]
        public void MatchCannotStepAfterDisposal()
        {
            var match = new Match();
            match.Dispose();
            match.Dispose();
            Assert.Throws<System.ObjectDisposedException>(() => match.Step());
        }

        private static void AssertEquivalent(Match a, Match b)
        {
            Assert.That(a.Tick, Is.EqualTo(b.Tick));
            Assert.That(a.Result, Is.EqualTo(b.Result));
            Assert.That(a.UnitCount, Is.EqualTo(b.UnitCount));
            Assert.That(a.SettlementCount, Is.EqualTo(b.SettlementCount));
            for (int i = 0; i < a.UnitCount; i++)
                Assert.That(a.UnitAt(i), Is.EqualTo(b.UnitAt(i)), "Unit " + i);
            for (int i = 0; i < a.SettlementCount; i++)
                Assert.That(a.SettlementAt(i), Is.EqualTo(b.SettlementAt(i)), "Settlement " + i);
            for (int faction = 0; faction < 2; faction++)
            {
                Assert.That(a.GetStock(faction), Is.EqualTo(b.GetStock(faction)));
                Assert.That(a.LivingCount(faction), Is.EqualTo(b.LivingCount(faction)));
                int actual = 0;
                for (int i = 0; i < a.UnitCount; i++)
                    if (a.UnitAt(i).Alive && a.UnitAt(i).Faction == faction) actual++;
                Assert.That(a.LivingCount(faction), Is.EqualTo(actual));
            }
        }
    }

    /// <summary>Shared combat fixture independent of the throughput benchmark's crossing orders.</summary>
    internal static class CombatTestScenario
    {
        /// <summary>
        /// Override benchmark destinations with two adjacent ranks one world unit apart.
        /// Units remain in melee range after arrival, while automatic target acquisition
        /// (rather than explicit attack targets) exercises the spatial and reference scans.
        /// </summary>
        /// <param name="match">Fresh 100-unit benchmark without navigation or local avoidance.</param>
        internal static void QueueMeetingOrders(Match match)
        {
            for (int i = 0; i < match.UnitCount; i++)
            {
                UnitState unit = match.UnitAt(i);
                match.QueueMove(unit.Faction, unit.Id, new Position(unit.Faction * 1000, unit.Position.Z));
            }
        }
    }
}
