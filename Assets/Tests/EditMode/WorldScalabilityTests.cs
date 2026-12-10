using System;
using System.Collections.Generic;
using Aoc.Simulation;
using NUnit.Framework;
#if UNITY_EDITOR
using Aoc.Jobs;
#endif

namespace Aoc.Tests
{
    /// <summary>Stable identity retirement, hierarchical navigation and mass-order regression coverage.</summary>
    public sealed class WorldScalabilityTests
    {
        /// <summary>Repeated retire/recruit cycles reuse dense slots, never historical IDs.</summary>
        [Test]
        public void ManagedStoreReclaimsSlotsWithoutIdentityReuse()
        {
            using var store = new ManagedUnitStore();
            store.Add(new UnitState { Id = 0, Health = 100 });
            for (int id = 1; id <= 100000; id++)
            {
                store.Add(new UnitState { Id = id, Health = 100 });
                store.RemoveAtSwap(0);
                Assert.That(store.Count, Is.EqualTo(1));
                Assert.That(store[0].Id, Is.EqualTo(id));
            }
            Assert.Throws<ArgumentException>(() => store.Add(new UnitState { Id = 0 }));
        }

        /// <summary>Combat retirement preserves surviving handles and stale commands cannot affect reused slots.</summary>
        [Test]
        public void CasualtiesAreRetiredFromAuthoritativeMatch()
        {
            using var match = Match.CreateBenchmark(100);
            CombatTestScenario.QueueMeetingOrders(match);
            for (int i = 0; i < 180; i++) match.Step();
            Assert.That(match.UnitCount, Is.EqualTo(match.LivingCount(0) + match.LivingCount(1)));
            Assert.That(match.UnitCount, Is.LessThan(100));
            int retired = -1;
            for (int id = 0; id < 100; id++)
                if (!match.TryGetUnit(id, out _)) { retired = id; break; }
            Assert.That(retired, Is.GreaterThanOrEqualTo(0));
            for (int i = 0; i < match.UnitCount; i++)
            {
                UnitState state = match.UnitAt(i);
                Assert.That(state.Alive, Is.True);
                Assert.That(match.TryGetUnit(state.Id, out UnitState byId), Is.True);
                Assert.That(byId, Is.EqualTo(state));
            }
            using var reference = Match.CreateBenchmark(100);
            CombatTestScenario.QueueMeetingOrders(reference);
            for (int i = 0; i < 180; i++) reference.Step();
            match.QueueMove(0, retired, new Position(0, 0));
            match.QueueMove(1, retired, new Position(0, 0));
            if (match.UnitCount > 0) match.QueueAttack(match.UnitAt(0).Faction, match.UnitAt(0).Id, retired);
            match.Step(); reference.Step();
            Assert.That(match.UnitCount, Is.EqualTo(reference.UnitCount));
            for (int i = 0; i < match.UnitCount; i++) Assert.That(match.UnitAt(i), Is.EqualTo(reference.UnitAt(i)));
        }

        /// <summary>A portal route finds a distant gap and becomes disconnected after a temporary closure.</summary>
        [Test]
        public void HierarchyRoutesAcrossChunksAndInvalidatesPortals()
        {
            WorldLayout world = WorldLayout.FromScale(2);
            int width = world.Columns(NavigationGrid.CellSize), height = world.Rows(NavigationGrid.CellSize);
            var mask = new bool[width * height];
            int wall = width / 2 - 1, gap = height * 3 / 4;
            for (int z = 0; z < height; z++) if (z != gap) mask[z * width + wall] = true;
            var navigation = new NavigationGrid(mask, world);
            Assert.That(navigation.UsesHierarchy, Is.True);
            Position start = navigation.GetCellCenter(12, 12), goal = navigation.GetCellCenter(width - 13, 12);
            Position current = start;
            bool passedGap = false;
            for (int step = 0; step < 3000 && !current.Equals(goal); step++)
            {
                Assert.That(navigation.TryGetWaypoint(current, goal, out Position next), Is.True);
                Assert.That(navigation.IsWalkable(next), Is.True);
                Assert.That(current.DistanceSquared(next), Is.EqualTo((long)NavigationGrid.CellSize * NavigationGrid.CellSize));
                passedGap |= navigation.Contains(wall, gap, next);
                current = next;
            }
            Assert.That(current, Is.EqualTo(goal));
            Assert.That(passedGap, Is.True);
            using var match = new Match(navigation: navigation);
            Assert.That(match.TrySetObstacle(wall, gap, true), Is.True);
            Assert.That(navigation.TryGetWaypoint(start, goal, out _), Is.False);
            Assert.That(match.TrySetObstacle(wall, gap, false), Is.True);
            Assert.That(navigation.TryGetWaypoint(start, goal, out _), Is.True);
        }

        /// <summary>Ten thousand simultaneous orders use distinct clear destinations in a 20k-unit match.</summary>
        [Test]
        public void LargeFormationHasUniqueClearSlots()
        {
            var world = WorldLayout.ForBenchmark(20000);
            var navigation = NavigationGrid.CreatePrototype(world);
            using var match = Match.CreateBenchmark(20000, navigation: navigation);
            var ids = new List<int>();
            for (int i = 0; i < match.UnitCount; i++) if (match.UnitAt(i).Faction == 0) ids.Add(match.UnitAt(i).Id);
            Assert.That(ids.Count, Is.EqualTo(10000));
            match.QueueFormationMove(0, ids, new Position(world.HalfWidth, world.HalfDepth));
            match.Step();
            var destinations = new HashSet<Position>();
            foreach (int id in ids)
            {
                Assert.That(match.TryGetUnit(id, out UnitState state), Is.True);
                Assert.That(navigation.HasClearance(state.Destination, 350), Is.True);
                Assert.That(destinations.Add(state.Destination), Is.True);
            }
            Assert.That(navigation.FieldsBuiltThisTick, Is.LessThanOrEqualTo(136));
        }

        /// <summary>Many different goals on the legacy grid defer work rather than generating unlimited full-map fields.</summary>
        [Test]
        public void NavigationMissesHaveDeterministicTickBudget()
        {
            var navigation = NavigationGrid.CreatePrototype();
            using var match = Match.CreateBenchmark(1000, navigation: navigation);
            var ids = new List<int>();
            for (int i = 0; i < match.UnitCount; i++) if (match.UnitAt(i).Faction == 0) ids.Add(match.UnitAt(i).Id);
            match.QueueFormationMove(0, ids, new Position(-25000, 0));
            match.Step();
            Assert.That(navigation.DeferredQueries, Is.GreaterThan(0));
            Assert.That(navigation.FieldsBuiltThisTick, Is.LessThanOrEqualTo(32));
            for (int tick = 0; tick < 10; tick++)
            {
                match.Step();
                Assert.That(navigation.FieldsBuiltThisTick, Is.LessThanOrEqualTo(32));
            }
        }

#if UNITY_EDITOR
        /// <summary>Moving a surviving entity into a retired slot updates native job indexing without changing identity.</summary>
        [Test]
        public void EcsRetirementRemapsNativeMovementSlot()
        {
            using var store = new EcsUnitStore();
            for (int id = 0; id < 3; id++) store.Add(new UnitState { Id = id, Health = 100 });
            store.RemoveAtSwap(0);
            store.Add(new UnitState { Id = 3, Health = 100 });
            Assert.That(store[0].Id, Is.EqualTo(2));
            Assert.That(store[1].Id, Is.EqualTo(1));
            Assert.That(store[2].Id, Is.EqualTo(3));
            var input = new MovementInput[3];
            var output = new Position[3];
            for (int i = 0; i < input.Length; i++) input[i] = new MovementInput
                { From = new Position(i * 1000, 0), To = new Position(i * 1000 + 100, 0), Speed = 100 };
            store.Execute(input, output, input.Length);
            for (int i = 0; i < output.Length; i++) Assert.That(output[i], Is.EqualTo(input[i].To));
            Assert.Throws<ArgumentException>(() => store.Add(new UnitState { Id = 0 }));
        }
#endif
    }
}
