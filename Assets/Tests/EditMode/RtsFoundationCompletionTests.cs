using System;
using System.Collections.Generic;
using Aoc.Simulation;
using NUnit.Framework;
#if UNITY_EDITOR
using Aoc.Jobs;
#endif

namespace Aoc.Tests
{
    /// <summary>Storage ownership, dynamic navigation, formation placement and deterministic local separation.</summary>
    public sealed class RtsFoundationCompletionTests
    {
        /// <summary>Managed storage cannot reorder IDs or append an invalid stable index.</summary>
        [Test]
        public void ManagedStorageRetainsStableIds()
        {
            using (var store = new ManagedUnitStore())
            {
                store.Add(new UnitState { Id = 0, Health = 10 });
                Assert.Throws<ArgumentException>(() => store.Add(new UnitState { Id = 2 }));
                Assert.Throws<ArgumentException>(() => store[0] = new UnitState { Id = 1 });
                UnitState state = store[0]; state.Health = 3; store[0] = state;
                Assert.That(store[0].Health, Is.EqualTo(3));
                Assert.That(store.Count, Is.EqualTo(1));
            }
        }

        /// <summary>A match uses the supplied store directly and releases it on disposal.</summary>
        [Test]
        public void MatchOwnsSuppliedStorage()
        {
            var store = new ManagedUnitStore();
            using (var match = new Match(unitStore: store))
            {
                Assert.That(store.Count, Is.EqualTo(match.UnitCount));
                match.QueueMove(0, 0, new Position(-20000, 0));
                match.Step();
                Assert.That(store[0], Is.EqualTo(match.UnitAt(0)));
                Assert.That(store[0].Destination, Is.EqualTo(new Position(-20000, 0)));
            }
            Assert.That(store.Count, Is.Zero);
        }

        /// <summary>Adding and removing temporary terrain invalidates a previously cached goal field.</summary>
        [Test]
        public void DynamicObstacleInvalidatesNavigation()
        {
            var mask = new bool[NavigationGrid.Columns * NavigationGrid.Rows];
            mask[0] = true;
            var grid = new NavigationGrid(mask);
            using (var match = new Match(navigation: grid))
            {
                Position start = NavigationGrid.CellCenter(20, 10), end = NavigationGrid.CellCenter(22, 10);
                Assert.That(grid.TryGetWaypoint(start, end, out Position before), Is.True);
                Assert.That(before, Is.EqualTo(NavigationGrid.CellCenter(21, 10)));
                Assert.That(match.TrySetObstacle(21, 10, true), Is.True);
                Assert.That(grid.Revision, Is.EqualTo(1));
                Assert.That(grid.TryGetWaypoint(start, end, out Position detour), Is.True);
                Assert.That(detour, Is.Not.EqualTo(before));
                Assert.That(match.TrySetObstacle(21, 10, true), Is.True);
                Assert.That(grid.Revision, Is.EqualTo(1));
                Assert.That(match.TrySetObstacle(21, 10, false), Is.True);
                Assert.That(grid.Revision, Is.EqualTo(2));
                Assert.That(grid.TryGetWaypoint(start, end, out Position after), Is.True);
                Assert.That(after, Is.EqualTo(before));
            }
        }

        /// <summary>Temporary obstacles cannot overwrite static terrain or trap a living unit.</summary>
        [Test]
        public void OccupiedAndStaticCellsCannotBeChanged()
        {
            var grid = NavigationGrid.CreatePrototype();
            using (var match = new Match(navigation: grid))
            {
                Position unit = match.UnitAt(0).Position;
                int x = (unit.X + Match.HalfWidth) / NavigationGrid.CellSize;
                int z = (unit.Z + Match.HalfDepth) / NavigationGrid.CellSize;
                Assert.That(match.TrySetObstacle(x, z, true), Is.False);
                Assert.That(match.TrySetObstacle(19, 12, false), Is.False);
                Assert.That(grid.Revision, Is.Zero);
                Assert.That(grid.IsWalkable(unit), Is.True);
            }
        }

        /// <summary>Formation assignments reject foreign IDs and produce distinct clear destinations.</summary>
        [Test]
        public void FormationSlotsRespectClearance()
        {
            var grid = NavigationGrid.CreatePrototype();
            using (var match = new Match(navigation: grid))
            {
                Position foreign = match.UnitAt(9).Destination;
                match.QueueFormationMove(0, new[] { 4, 3, 2, 1, 0, 0, 9, -1 }, NavigationGrid.CellCenter(19, 15));
                match.Step();
                var slots = new List<Position>();
                for (int i = 0; i < 5; i++)
                {
                    Position slot = match.UnitAt(i).Destination;
                    Assert.That(grid.HasClearance(slot, 350), Is.True);
                    foreach (Position other in slots)
                        Assert.That(slot.DistanceSquared(other), Is.GreaterThanOrEqualTo(490000));
                    slots.Add(slot);
                }
                Assert.That(match.UnitAt(9).Destination, Is.EqualTo(foreign));
            }
        }

        /// <summary>Classic traffic can sidestep using class radii without spending extra movement or changing the order.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void ClassicTrafficSteersOrKeepsIntentionalContact(bool occupiedGoal)
        {
            using var store = new ManagedUnitStore();
            var from = new Position(0, 0);
            var blocker = new Position(1000, 0);
            var goal = occupiedGoal ? blocker : new Position(4000, 0);
            store.Add(new UnitState { Id = 0, ClassId = ClassicUnitClass.GSwordsman, Health = 100,
                Position = from, Destination = goal, TargetId = -1 });
            store.Add(new UnitState { Id = 1, ClassId = ClassicUnitClass.GSwordsman, Health = 100,
                Position = blocker, Destination = blocker, TargetId = -1 });
            var inputs = new[] { new MovementInput { From = from, To = goal, Speed = 300 },
                new MovementInput { From = blocker, To = blocker, Speed = 0 } };
            var proposed = new[] { MovementKernel.Advance(inputs[0]), blocker };
            var resolver = new LocalAvoidance(2, WorldLayout.Prototype);
            resolver.ResolveClassic(store, inputs, proposed, null, 0);
            Assert.That(proposed[0].DistanceSquared(from), Is.LessThanOrEqualTo(300L * 300));
            Assert.That(proposed[0].X, Is.GreaterThan(0));
            Assert.That(proposed[1], Is.EqualTo(blocker));
            Assert.That(store[0].Destination, Is.EqualTo(goal));
            if (occupiedGoal) Assert.That(proposed[0], Is.EqualTo(new Position(300, 0)));
            else Assert.That(proposed[0].Z, Is.Not.Zero);
        }

        /// <summary>Prefer a gentle steering correction when it is sufficient to avoid a new overlap.</summary>
        [Test]
        public void ClassicTrafficPrefersSmallDeflection()
        {
            using var store = new ManagedUnitStore();
            var origin = new Position(0, 0);
            var blocker = new Position(1020, 0);
            var goal = new Position(4000, 0);
            store.Add(new UnitState { Id = 0, ClassId = ClassicUnitClass.GSwordsman, Health = 100,
                Position = origin, Destination = goal, TargetId = -1 });
            store.Add(new UnitState { Id = 1, ClassId = ClassicUnitClass.GSwordsman, Health = 100,
                Position = blocker, Destination = blocker, TargetId = -1 });
            var input = new[] { new MovementInput { From = origin, To = goal, Speed = 300 },
                new MovementInput { From = blocker, To = blocker, Speed = 0 } };
            var proposed = new[] { MovementKernel.Advance(input[0]), blocker };
            new LocalAvoidance(2, WorldLayout.Prototype).ResolveClassic(store, input, proposed, null, 0);
            Assert.That(proposed[0], Is.EqualTo(new Position(276, 114)));
            Assert.That(proposed[0].DistanceSquared(blocker), Is.GreaterThanOrEqualTo(750L * 750));
            Assert.That(proposed[0].DistanceSquared(origin), Is.LessThanOrEqualTo(300L * 300));
        }

        /// <summary>Aligned moving traffic prefers forward spacing to unnecessary lateral weaving.</summary>
        [Test]
        public void ClassicTrafficFollowsColumnWithoutWeaving()
        {
            using var store = new ManagedUnitStore();
            var from = new Position(0, 0);
            var blocker = new Position(1020, 0);
            var goal = new Position(4000, 0);
            var blockerGoal = new Position(5000, 0);
            store.Add(new UnitState { Id = 0, ClassId = ClassicUnitClass.GSwordsman, Health = 100,
                Position = from, Destination = goal, TargetId = -1 });
            store.Add(new UnitState { Id = 1, ClassId = ClassicUnitClass.GSwordsman, Health = 100,
                Position = blocker, Destination = blockerGoal, TargetId = -1 });
            var input = new[] { new MovementInput { From = from, To = goal, Speed = 300 },
                new MovementInput { From = blocker, To = blockerGoal, Speed = 100 } };
            var proposed = new[] { MovementKernel.Advance(input[0]), MovementKernel.Advance(input[1]) };
            new LocalAvoidance(2, WorldLayout.Prototype).ResolveClassic(store, input, proposed, null, 0);
            Assert.That(proposed[0], Is.EqualTo(new Position(150, 0)));
        }

        /// <summary>Opposing units prefer the same relative passing side in either direction.</summary>
        [TestCase(1)]
        [TestCase(-1)]
        public void OpposingTrafficPrefersConsistentSide(int direction)
        {
            using var store = new ManagedUnitStore();
            var origin = new Position(0, 0);
            var blocker = new Position(1020 * direction, 0);
            var goal = new Position(4000 * direction, 0);
            var opposingGoal = new Position(-4000 * direction, 0);
            store.Add(new UnitState { Id = 0, ClassId = ClassicUnitClass.GSwordsman, Health = 100,
                Position = origin, Destination = goal, TargetId = -1 });
            store.Add(new UnitState { Id = 1, ClassId = ClassicUnitClass.GSwordsman, Health = 100,
                Position = blocker, Destination = opposingGoal, TargetId = -1 });
            var inputs = new[] { new MovementInput { From = origin, To = goal, Speed = 300 },
                new MovementInput { From = blocker, To = opposingGoal, Speed = 100 } };
            var proposed = new[] { MovementKernel.Advance(inputs[0]), MovementKernel.Advance(inputs[1]) };
            new LocalAvoidance(2, WorldLayout.Prototype).ResolveClassic(store, inputs, proposed, null, 0);
            Assert.That(proposed[0], Is.EqualTo(new Position(276 * direction, -114 * direction)));
            Assert.That(proposed[0].DistanceSquared(origin), Is.LessThanOrEqualTo(300L * 300));
        }

        /// <summary>In a narrow corridor a follower shortens its step before overlapping moving traffic.</summary>
        [Test]
        public void ClassicTrafficShortensStepInCorridor()
        {
            Position result = CorridorTrafficStep(650, 1, 0, true);
            Assert.That(result, Is.EqualTo(new Position(150, 125)));
        }

        /// <summary>Yield on a known traffic conflict but retain a periodic soft release.</summary>
        [TestCase(1, 0, 0)]
        [TestCase(0, 0, 300)]
        public void ClassicTrafficYieldIsBounded(int id, int tick, int expectedX)
        {
            Assert.That(CorridorTrafficStep(500, id, tick, true), Is.EqualTo(new Position(expectedX, 125)));
        }

        /// <summary>Stationary occupants cannot permanently block a corridor under the soft policy.</summary>
        [Test]
        public void ClassicTrafficStationaryOccupantKeepsSoftRelease()
        {
            Assert.That(CorridorTrafficStep(500, 1, 0, false), Is.EqualTo(new Position(300, 125)));
        }

        /// <summary>Every stable identity has exactly one release tick in four consecutive ticks.</summary>
        [Test]
        public void ClassicTrafficReleaseIsFairAcrossStableIds()
        {
            for (int id = 0; id < 128; id++)
            {
                int releases = 0;
                for (int tick = 3; tick < 7; tick++)
                    if (!LocalAvoidance.ShouldYield(id, tick)) releases++;
                Assert.That(releases, Is.EqualTo(1));
            }
        }

        /// <summary>Build a one-cell wide authored corridor with a known moving or stationary blocker.</summary>
        private static Position CorridorTrafficStep(int gap, int id, int tick, bool moving)
        {
            var world = WorldLayout.Prototype;
            const int size = 250;
            int columns = world.Columns(size), rows = world.Rows(size);
            var mask = new bool[columns * rows];
            for (int z = 0; z < rows; z++)
                for (int x = 0; x < columns; x++)
                    mask[z * columns + x] = z != world.ZCell(125, size);
            var grid = new NavigationGrid(mask, world, cellSizeMillimeters: size);
            using var store = new ManagedUnitStore();
            var from = new Position(0, 125);
            var blocker = new Position(gap, 125);
            var goal = new Position(4000, 125);
            var blockerGoal = moving ? new Position(5000, 125) : blocker;
            // Allocate identities in order, then retire the prefix without reusing IDs.
            // The follower remains in dense slot zero for both release-phase cases.
            for (int retired = 0; retired < id; retired++)
                store.Add(new UnitState { Id = retired });
            store.Add(new UnitState { Id = id, ClassId = ClassicUnitClass.GSwordsman, Health = 100,
                Position = from, Destination = goal, TargetId = -1 });
            for (int retired = id - 1; retired >= 0; retired--) store.RemoveAtSwap(retired);
            Assert.That(store[0].Id, Is.EqualTo(id));
            store.Add(new UnitState { Id = id + 1, ClassId = ClassicUnitClass.GSwordsman, Health = 100,
                Position = blocker, Destination = blockerGoal, TargetId = -1 });
            var inputs = new[] { new MovementInput { From = from, To = goal, Speed = 300 },
                new MovementInput { From = blocker, To = blockerGoal, Speed = moving ? 100 : 0 } };
            var proposed = new[] { MovementKernel.Advance(inputs[0]), MovementKernel.Advance(inputs[1]) };
            new LocalAvoidance(2, world).ResolveClassic(store, inputs, proposed, grid, tick, true);
            Assert.That(grid.CanTraverse(from, proposed[0]), Is.True);
            Assert.That(proposed[0].DistanceSquared(from), Is.LessThanOrEqualTo(300L * 300));
            return proposed[0];
        }

        /// <summary>Detect an intermediate crossing even if both endpoints are clear; allow outward escape.</summary>
        [TestCase(-1100, 1100, 0, true)]
        [TestCase(-1100, 1100, 800, false)]
        [TestCase(-300, -1000, 0, false)]
        [TestCase(-300, 1000, 0, true)]
        [TestCase(-1100, -900, 0, false)]
        public void SweptTrafficChecksWholeStep(int from, int to, int obstacleZ, bool expected)
        {
            Assert.That(LocalAvoidance.SweptConflict(new Position(from, 0), new Position(to, 0),
                new Position(0, obstacleZ), 750), Is.EqualTo(expected));
        }

        /// <summary>Land collision uses the source unit radius and ignores held and flying entities.</summary>
        [Test]
        public void ClassicTrafficUsesClassRadii()
        {
            var unit = new UnitState { ClassId = ClassicUnitClass.GSwordsman, Health = 100 };
            Assert.That(LocalAvoidance.ClassicRadius(unit), Is.EqualTo(15 * ClassicUnitCatalog.MillimetersPerReferenceUnit));
            Assert.That(LocalAvoidance.ClassicRadius(unit, true), Is.EqualTo(234));
            unit.ClassId = ClassicUnitClass.Hero;
            Assert.That(LocalAvoidance.ClassicRadius(unit), Is.EqualTo(30 * ClassicUnitCatalog.MillimetersPerReferenceUnit));
            unit.HolderSite = 1;
            Assert.That(LocalAvoidance.ClassicRadius(unit), Is.Zero);
            unit.HolderSite = 0; unit.ClassId = ClassicUnitClass.Eagle;
            Assert.That(LocalAvoidance.ClassicRadius(unit), Is.Zero);
        }

        /// <summary>Local avoidance is repeatable and prevents new overlaps in a separated stress scenario.</summary>
        [Test]
        public void LocalAvoidancePreventsNewOverlaps()
        {
            using (var a = Match.CreateBenchmark(100, localAvoidance: true))
            using (var b = Match.CreateBenchmark(100, localAvoidance: true))
            {
                for (int tick = 0; tick < 160; tick++)
                {
                    a.Step(); b.Step();
                    for (int i = 0; i < a.UnitCount; i++)
                    {
                        UnitState unit = a.UnitAt(i);
                        Assert.That(unit, Is.EqualTo(b.UnitAt(i)));
                        if (!unit.Alive) continue;
                        for (int j = 0; j < i; j++)
                        {
                            UnitState other = a.UnitAt(j);
                            if (other.Alive && unit.Position.DistanceSquared(other.Position) < 490000)
                                Assert.Fail($"Units {i} and {j} overlap at tick {tick}.");
                        }
                    }
                }
            }
        }

        /// <summary>Stress routing starts every agent in a walkable cell and remains inside the map.</summary>
        [Test]
        public void NavigationStressRemainsWalkable()
        {
            var grid = NavigationGrid.CreatePrototype();
            using (var match = Match.CreateBenchmark(500, navigation: grid, localAvoidance: true))
            {
                Assert.That(match.UnitCount, Is.EqualTo(500));
                for (int tick = 0; tick < 100; tick++)
                {
                    match.Step();
                    for (int i = 0; i < match.UnitCount; i++)
                        if (!grid.IsWalkable(match.UnitAt(i).Position)) Assert.Fail($"Blocked unit {i} at tick {tick}.");
                }
            }
        }

#if UNITY_EDITOR
        /// <summary>The ECS store and its movement job must reproduce the reference authoritative state.</summary>
        [Test]
        public void AuthoritativeEcsMatchesManagedWithNavigation()
        {
            using (var managed = new Match(navigation: NavigationGrid.CreatePrototype(), localAvoidance: true))
            {
                var store = new EcsUnitStore();
                using (var ecs = new Match(store, navigation: NavigationGrid.CreatePrototype(), unitStore: store, localAvoidance: true))
                {
                    for (int tick = 0; tick < 260; tick++)
                    {
                        if (tick % 65 == 0)
                        {
                            managed.QueueRecruit(0, UnitKind.Infantry); ecs.QueueRecruit(0, UnitKind.Infantry);
                            managed.QueueFormationMove(0, new[] { 0, 1, 2 }, new Position(-3000, 1000));
                            ecs.QueueFormationMove(0, new[] { 0, 1, 2 }, new Position(-3000, 1000));
                        }
                        if (tick == 30 || tick == 120)
                            Assert.That(ecs.TrySetObstacle(24, 10, tick == 30), Is.EqualTo(managed.TrySetObstacle(24, 10, tick == 30)));
                        managed.Step(); ecs.Step();
                        Assert.That(ecs.UnitCount, Is.EqualTo(managed.UnitCount));
                        for (int i = 0; i < managed.UnitCount; i++) Assert.That(ecs.UnitAt(i), Is.EqualTo(managed.UnitAt(i)));
                        for (int i = 0; i < managed.SettlementCount; i++) Assert.That(ecs.SettlementAt(i), Is.EqualTo(managed.SettlementAt(i)));
                        for (int f = 0; f < 2; f++) Assert.That(ecs.GetStock(f), Is.EqualTo(managed.GetStock(f)));
                        Assert.That(ecs.Result, Is.EqualTo(managed.Result));
                    }
                }
                Assert.Throws<ObjectDisposedException>(() => { var state = store[0]; });
                store.Dispose();
            }
        }

        /// <summary>Authoritative component storage can be paired with the managed reference movement backend.</summary>
        [Test]
        public void EcsStorageWorksWithReferenceMovement()
        {
            using (var reference = Match.CreateBenchmark(100))
            using (var match = Match.CreateBenchmark(100, unitStore: new EcsUnitStore()))
            {
                for (int tick = 0; tick < 100; tick++)
                {
                    reference.Step(); match.Step();
                    for (int i = 0; i < match.UnitCount; i++) Assert.That(match.UnitAt(i), Is.EqualTo(reference.UnitAt(i)));
                }
            }
        }
#endif
    }
}
