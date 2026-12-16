using System;
using System.Collections.Generic;
using Aoc.Simulation;
using NUnit.Framework;

namespace Aoc.Tests
{
    public sealed class HeroSquadTests
    {
        /// <summary>Initial commanders are independent and use the observed source default.</summary>
        [Test]
        public void ReferenceCapacityAndDefault()
        {
            using var match = new Match(classicRules: true);
            Assert.That(match.HeroCapacity(0, 0), Is.EqualTo(50));
            Assert.That(match.HeroCapacity(1, 9), Is.EqualTo(50));
            Assert.That(match.HeroCapacity(0, 9), Is.Zero);
            Assert.That(match.HeroCapacity(0, 1), Is.Zero);
            Assert.That(match.HeroMemberCount(0, 0), Is.Zero);
            Assert.That(match.GetHeroFormation(0, 0), Is.EqualTo(HeroFormation.HorseWings));
        }

        /// <summary>Orders are applied at the tick boundary and deduplicate invalid and foreign candidates.</summary>
        [Test]
        public void AttachChecksOwnershipAndIdentity()
        {
            using var match = new Match(classicRules: true);
            match.QueueHeroAttach(0, 0, new[] { 4, 1, 0, 4, 9, 10, -1, 999 });
            Assert.That(match.HeroMemberCount(0, 0), Is.Zero);
            match.Step();
            var copy = new List<int>();
            match.CopyHeroMembers(0, 0, copy);
            Assert.That(copy, Is.EqualTo(new[] { 1, 4 }));
            copy.Clear();
            Assert.That(match.HeroMemberCount(0, 0), Is.EqualTo(2));
            Assert.That(match.HeroCommander(1, 1), Is.EqualTo(-1));
            match.CopyHeroMembers(1, 0, copy);
            Assert.That(copy, Is.Empty);
        }

        /// <summary>Read only the owned attached army, not the hero, unrelated soldiers or foreign rosters.</summary>
        [Test]
        public void ArmyHealthTracksOwnedRosterWithoutCommander()
        {
            using var match = new Match(classicRules:true);
            Assert.That(match.TryGetHeroArmyHealth(0,0,out long hp,out long max),Is.False);
            Assert.That(hp,Is.Zero); Assert.That(max,Is.Zero);
            match.QueueHeroAttach(0,0,new[] { 1,4 });
            match.Step();
            Assert.That(match.TryGetUnit(1,out var first),Is.True);
            Assert.That(match.TryGetUnit(4,out var second),Is.True);
            Assert.That(match.TryGetHeroArmyHealth(0,0,out hp,out max),Is.True);
            Assert.That(hp,Is.EqualTo((long)first.Health+second.Health));
            Assert.That(max,Is.EqualTo((long)match.GetUnitSpec(first).Health+match.GetUnitSpec(second).Health));
            Assert.That(match.TryGetHeroArmyHealth(1,0,out hp,out max),Is.False);
            Assert.That(hp,Is.Zero); Assert.That(max,Is.Zero);
            match.QueueHeroDetach(0,0,new[] { 1 });
            match.Step();
            Assert.That(match.TryGetUnit(4,out second),Is.True);
            Assert.That(match.TryGetHeroArmyHealth(0,0,out hp,out max),Is.True);
            Assert.That(hp,Is.EqualTo(second.Health));
            Assert.That(max,Is.EqualTo(match.GetUnitSpec(second).Health));
        }

        /// <summary>Army food follows current roster membership, not selection or foreign units.</summary>
        [Test]
        public void ArmyFoodTracksCommanderAndOwnedRoster()
        {
            using var match = new Match(classicRules:true);
            Assert.That(match.TryGetUnit(0,out var hero),Is.True);
            Assert.That(match.TryGetHeroArmyFood(0,0,out long food,out long max,out int count),Is.True);
            Assert.That(food,Is.EqualTo(hero.Food));
            Assert.That(max,Is.EqualTo(ClassicSupply.FoodCapacity(hero.ClassId)));
            Assert.That(count,Is.EqualTo(1));
            match.QueueHeroAttach(0,0,new[] { 1,4,10 });
            match.Step();
            Assert.That(match.TryGetUnit(0,out hero),Is.True);
            Assert.That(match.TryGetUnit(1,out var first),Is.True);
            Assert.That(match.TryGetUnit(4,out var second),Is.True);
            Assert.That(match.TryGetHeroArmyFood(0,0,out food,out max,out count),Is.True);
            Assert.That(count,Is.EqualTo(3));
            Assert.That(food,Is.EqualTo((long)hero.Food+first.Food+second.Food));
            Assert.That(max,Is.EqualTo((long)ClassicSupply.FoodCapacity(hero.ClassId)+
                ClassicSupply.FoodCapacity(first.ClassId)+ClassicSupply.FoodCapacity(second.ClassId)));
            Assert.That(match.TryGetHeroArmyFood(1,0,out food,out max,out count),Is.False);
            Assert.That(food,Is.Zero); Assert.That(max,Is.Zero); Assert.That(count,Is.Zero);
            match.QueueHeroDetach(0,0,new[] { 1 });
            match.Step();
            Assert.That(match.TryGetUnit(0,out hero),Is.True);
            Assert.That(match.TryGetUnit(4,out second),Is.True);
            Assert.That(match.TryGetHeroArmyFood(0,0,out food,out max,out count),Is.True);
            Assert.That(count,Is.EqualTo(2));
            Assert.That(food,Is.EqualTo((long)hero.Food+second.Food));
        }

        /// <summary>Right-clicking a friendly commander queues selected soldiers, without selecting the hero first.</summary>
        [Test]
        public void ContextualAttachAcceptsSoldiersOnly()
        {
            using var match = new Match(classicRules: true);
            Assert.That(match.TryQueueHeroAttachFromSelection(0, 0, new[] { 1, 2, 1, 9, -1 }), Is.True);
            Assert.That(match.HeroMemberCount(0, 0), Is.Zero);
            match.Step();
            Assert.That(match.HeroMemberCount(0, 0), Is.EqualTo(2));
            Assert.That(match.HeroCommander(0, 1), Is.EqualTo(0));
            Assert.That(match.HeroCommander(0, 2), Is.EqualTo(0));
            Assert.That(match.HasHeroAttachCandidates(0, 0, new[] { 0, 1, 2 }), Is.False);
            Assert.That(match.TryQueueHeroAttachFromSelection(0, 0, new[] { 0, 1, 2 }), Is.True);
            match.Step();
            Assert.That(match.HeroMemberCount(0, 0), Is.EqualTo(2));
        }

        /// <summary>Invalid heroes and non-soldier selections do not consume the contextual attachment command.</summary>
        [Test]
        public void ContextualAttachRejectsInvalidTargets()
        {
            using var match = new Match(classicRules: true);
            Assert.That(match.TryQueueHeroAttachFromSelection(0, 9, new[] { 1 }), Is.False);
            Assert.That(match.TryQueueHeroAttachFromSelection(0, 1, new[] { 2 }), Is.False);
            Assert.That(match.TryQueueHeroAttachFromSelection(0, 0, new[] { 0, 9, 10 }), Is.False);
            match.Step();
            Assert.That(match.HeroMemberCount(0, 0), Is.Zero);
        }

        /// <summary>Clicking a commander expands selection to living members, deduplicates and removes foreign IDs.</summary>
        [Test]
        public void HeroSelectionExpandsCurrentRoster()
        {
            using var match = new Match(classicRules: true);
            match.QueueHeroAttach(0, 0, new[] { 1, 2 });
            match.Step();
            var selection = new List<int> { 2, 0, 2, 9, -1, 4 };
            var selected = new HashSet<int> { 999 };
            match.ExpandHeroSelection(0, selection, selected);
            Assert.That(selection, Is.EqualTo(new[] { 0, 1, 2, 4 }));
            Assert.That(selected, Is.EquivalentTo(selection));
            match.QueueHeroDetach(0, 0, new[] { 1 });
            match.Step();
            selection.Clear(); selection.Add(0);
            match.ExpandHeroSelection(0, selection, selected);
            Assert.That(selection, Is.EqualTo(new[] { 0, 2 }));
            Assert.That(selected, Is.EquivalentTo(selection));
            selection.Clear(); selection.Add(2);
            match.ExpandHeroSelection(0, selection, selected);
            Assert.That(selection, Is.EqualTo(new[] { 2 }));
        }

        /// <summary>Selected soldiers can transfer using the same contextual attachment path.</summary>
        [Test]
        public void ContextualAttachTransfersSelectedSoldiers()
        {
            using var match = new Match(classicRules: true);
            match.QueueRecruit(0, ClassicUnitClass.Hero);
            match.Step();
            int other = match.UnitAt(match.UnitCount - 1).Id;
            match.QueueHeroAttach(0, 0, new[] { 1, 2 });
            match.Step();
            Assert.That(match.TryQueueHeroAttachFromSelection(0, other, new[] { 1, 1 }), Is.True);
            match.Step();
            Assert.That(match.HeroCommander(0, 1), Is.EqualTo(other));
            Assert.That(match.HeroCommander(0, 2), Is.EqualTo(0));
        }

        /// <summary>Friendly soldiers may share a destination even with an old avoidance setting enabled.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void ClassicSoldierCanReachOccupiedPosition(bool withNavigation)
        {
            var navigation = withNavigation ? new NavigationGrid(new bool[NavigationGrid.Columns * NavigationGrid.Rows]) : null;
            using var match = new Match(navigation: navigation, classicRules: true, localAvoidance: true);
            Position destination = match.UnitAt(2).Position;
            match.QueueMove(0, 1, destination);
            for (int tick = 0; tick < 40; tick++) match.Step();
            Assert.That(match.UnitAt(1).Position, Is.EqualTo(destination));
            Assert.That(match.UnitAt(2).Position, Is.EqualTo(destination));
        }

        /// <summary>Soft avoidance must not permanently block two soldiers exchanging destinations.</summary>
        [Test]
        public void ClassicSoldiersCanCrossInOppositeDirections()
        {
            using var match = new Match(classicRules: true, localAvoidance: true);
            Position first = match.UnitAt(1).Position, second = match.UnitAt(2).Position;
            match.QueueMove(0, 1, second);
            match.QueueMove(0, 2, first);
            for (int tick = 0; tick < 40; tick++) match.Step();
            Assert.That(match.UnitAt(1).Position, Is.EqualTo(second));
            Assert.That(match.UnitAt(2).Position, Is.EqualTo(first));
        }

        /// <summary>Removing unit separation does not make an impassable terrain barrier traversable.</summary>
        [Test]
        public void ClassicTerrainBarrierStillBlocksMovement()
        {
            var blocked = new bool[NavigationGrid.Columns * NavigationGrid.Rows];
            for (int z = 0; z < NavigationGrid.Rows; z++) blocked[z * NavigationGrid.Columns + NavigationGrid.Columns / 2] = true;
            var navigation = new NavigationGrid(blocked);
            using var match = new Match(navigation: navigation, classicRules: true, localAvoidance: true);
            Position start = match.UnitAt(1).Position;
            Assert.That(start.X, Is.LessThan(0));
            match.QueueMove(0, 1, new Position(5000, start.Z));
            for (int tick = 0; tick < 40; tick++) match.Step();
            Assert.That(match.UnitAt(1).Position, Is.EqualTo(start));
            Assert.That(navigation.IsWalkable(match.UnitAt(1).Position), Is.True);
        }

        /// <summary>Two commanders may recruit separate armies and transfer one unit without duplication.</summary>
        [Test]
        public void MultipleHeroesAndTransfer()
        {
            using var match = new Match(classicRules: true);
            match.QueueRecruit(0, ClassicUnitClass.Hero);
            match.Step();
            int other = match.UnitAt(match.UnitCount - 1).Id;
            Assert.That(other, Is.Not.EqualTo(0));
            match.QueueHeroAttach(0, 0, new[] { 1, 2 });
            match.QueueHeroAttach(0, other, new[] { 3, 1 });
            match.QueueHeroFormation(0, other, HeroFormation.Block);
            match.Step();
            Assert.That(match.HeroCommander(0, 1), Is.EqualTo(other));
            Assert.That(match.HeroMemberCount(0, 0), Is.EqualTo(1));
            Assert.That(match.HeroMemberCount(0, other), Is.EqualTo(2));
            Assert.That(match.GetHeroFormation(0, 0), Is.EqualTo(HeroFormation.HorseWings));
            Assert.That(match.GetHeroFormation(0, other), Is.EqualTo(HeroFormation.Block));
        }

        /// <summary>A full roster rejects transfers without releasing the original membership.</summary>
        [Test]
        public void CapacityAndFailedTransferAreAtomic()
        {
            var roster = new HeroSquadRoster();
            for (int i = 100; i < 150; i++) Assert.That(roster.Attach(1, i, 50), Is.True);
            Assert.That(roster.Attach(2, 200, 50), Is.True);
            Assert.That(roster.Attach(1, 200, 50), Is.False);
            Assert.That(roster.Commander(200), Is.EqualTo(2));
            Assert.That(roster.Find(1).Members.Count, Is.EqualTo(50));
            Assert.That(roster.Attach(1, 100, 50), Is.False);
            Assert.That(roster.Attach(2, 100, 50), Is.True);
            Assert.That(roster.Attach(1, 200, 50), Is.True);
        }

        /// <summary>Freedom, transport, heroes and legacy classes are never accepted as regular soldiers.</summary>
        [TestCase(ClassicUnitClass.GVikingLord, false)]
        [TestCase(ClassicUnitClass.RLiberatus, false)]
        [TestCase(ClassicUnitClass.Hero, false)]
        [TestCase(ClassicUnitClass.Wagon, false)]
        [TestCase(ClassicUnitClass.Legacy, false)]
        [TestCase(ClassicUnitClass.Peasant, true)]
        [TestCase(ClassicUnitClass.GDruid, true)]
        [TestCase(ClassicUnitClass.RPriest, true)]
        [TestCase(ClassicUnitClass.RHastatus, true)]
        public void Eligibility(ClassicUnitClass id, bool expected)
        {
            Assert.That(Match.CanJoinHero(new UnitState { Health = 1, ClassId = id }), Is.EqualTo(expected));
            Assert.That(Match.CanJoinHero(new UnitState { Health = 0, ClassId = id }), Is.False);
        }

        /// <summary>Detach individual soldiers, then disband the remainder without affecting another squad.</summary>
        [Test]
        public void DetachAndDisband()
        {
            using var match = new Match(classicRules: true);
            match.QueueHeroAttach(0, 0, new[] { 1, 2, 3 });
            match.QueueHeroAttach(1, 9, new[] { 10 });
            match.QueueHeroDetach(0, 0, new[] { 2, 10 });
            match.Step();
            Assert.That(match.HeroCommander(0, 2), Is.EqualTo(-1));
            Assert.That(match.HeroCommander(1, 10), Is.EqualTo(9));
            match.QueueHeroDetach(0, 0);
            match.Step();
            Assert.That(match.HeroMemberCount(0, 0), Is.Zero);
            Assert.That(match.HeroMemberCount(1, 9), Is.EqualTo(1));
        }

        /// <summary>Retirement frees a soldier's slot and a commander's surviving members.</summary>
        [Test]
        public void RosterRetirementPreservesIndependentArmies()
        {
            var roster = new HeroSquadRoster();
            roster.Attach(1, 10, 50); roster.Attach(1, 20, 50); roster.Attach(2, 30, 50);
            roster.Retire(10);
            Assert.That(roster.Find(1).Members, Is.EqualTo(new[] { 20 }));
            roster.Retire(1);
            Assert.That(roster.Commander(20), Is.EqualTo(-1));
            Assert.That(roster.Find(1), Is.Null);
            Assert.That(roster.Commander(30), Is.EqualTo(2));
        }

        /// <summary>Actual combat retirement releases the commander's living soldiers and their march cap.</summary>
        [Test]
        public void CommanderDeathReleasesMembership()
        {
            var store = new ManagedUnitStore();
            var movement = new ContactFixtureMovement();
            using var match = new Match(movement: movement, unitStore: store, classicRules: true);
            match.QueueHeroAttach(0, 0, new[] { 1, 3 });
            match.QueueHeroMove(0, 0, new Position(-12000, 0));
            match.Step();
            var hero = store[0]; hero.Health = 1; store[0] = hero;
            var enemy = store[9];
            // Seed a committed adjacent strike within the existing fixed-tick combat contract.
            enemy.PendingAttackTarget = hero.Id; enemy.AttackWindup = 1;
            store[9] = enemy;
            movement.Contact = true;
            match.Step();
            Assert.That(match.TryGetUnit(0, out _), Is.False);
            Assert.That(match.HeroCommander(0, 1), Is.EqualTo(-1));
            Assert.That(match.TryGetUnit(1, out var survivor), Is.True);
            Assert.That(survivor.SquadMoveSpeed, Is.Zero);
        }

        /// <summary>Deterministic fixture moves the enemy into contact while Match updates chunk counts.</summary>
        private sealed class ContactFixtureMovement : IMovementBackend
        {
            public bool Contact;
            /// <summary>Use the shared kernel except for the scripted one-tick contact fixture.</summary>
            public void Execute(MovementInput[] input, Position[] output, int count)
            {
                for (int i = 0; i < count; i++) output[i] = MovementKernel.Advance(input[i]);
                if (Contact) output[9] = output[0];
            }
            /// <summary>No native resources are allocated.</summary>
            public void Dispose() { }
        }

        /// <summary>Each formation reserves distinct destinations and caps common march speed.</summary>
        [TestCase(HeroFormation.HorseWings)]
        [TestCase(HeroFormation.Line)]
        [TestCase(HeroFormation.Block)]
        [TestCase(HeroFormation.RangedWings)]
        public void GroupMoveUsesCurrentRosterAndFormation(HeroFormation formation)
        {
            using var match = new Match(classicRules: true);
            int[] ids = { 1, 2, 3, 4 };
            match.QueueHeroAttach(0, 0, ids);
            match.QueueHeroFormation(0, 0, formation);
            match.QueueHeroMove(0, 0, new Position(-12000, 0));
            match.Step();
            Assert.That(match.TryGetUnit(0, out var hero), Is.True);
            Assert.That(hero.SquadMoveSpeed, Is.EqualTo(75));
            var positions = new HashSet<Position> { hero.Destination };
            foreach (int id in ids)
            {
                Assert.That(match.TryGetUnit(id, out var unit), Is.True);
                Assert.That(unit.SquadMoveSpeed, Is.EqualTo(75));
                Assert.That(positions.Add(unit.Destination), Is.True);
            }
            match.QueueMove(0, 4, new Position(-14000, 5000));
            match.Step();
            Assert.That(match.TryGetUnit(4, out var independent), Is.True);
            Assert.That(independent.SquadMoveSpeed, Is.Zero);
            Assert.That(match.HeroCommander(0, 4), Is.EqualTo(-1));
        }

        /// <summary>March immediately and converge on the final formation without waiting for exact assembly.</summary>
        [Test]
        public void HeroFormationMovesWhileMembersCatchUp()
        {
            using var match = new Match(classicRules: true);
            int[] ids = { 0, 1, 2, 3 };
            match.QueueHeroAttach(0, 0, new[] { 1, 2, 3 });
            match.QueueHeroFormation(0, 0, HeroFormation.Line);
            var start = match.UnitAt(0).Position;
            var goal = new Position(-12000, 6000);
            match.QueueHeroMove(0, 0, goal);
            match.Step();
            Assert.That(match.UnitAt(0).Position, Is.Not.EqualTo(start));
            Assert.That(match.UnitAt(0).Position.DistanceSquared(goal), Is.LessThan(start.DistanceSquared(goal)));
            for (int tick = 0; tick < 800; tick++)
            {
                bool arrived = true;
                foreach (int id in ids)
                {
                    Assert.That(match.TryGetUnit(id, out UnitState unit), Is.True);
                    arrived &= unit.Position.Equals(unit.Destination);
                }
                if (arrived) break;
                match.Step();
            }
            var destinations = new HashSet<Position>();
            foreach (int id in ids)
            {
                Assert.That(match.TryGetUnit(id, out UnitState unit), Is.True);
                Assert.That(unit.Position, Is.EqualTo(unit.Destination));
                Assert.That(destinations.Add(unit.Position), Is.True);
            }
            Assert.That(match.UnitAt(0).Position, Is.EqualTo(goal));
        }

        /// <summary>The front line follows the actual diagonal heading, not a snapped cardinal axis.</summary>
        [TestCase(10000, 10000)]
        [TestCase(-10000, 10000)]
        [TestCase(10000, -10000)]
        [TestCase(-10000, -10000)]
        public void LineFacesDiagonalOrders(int x, int z)
        {
            var members = new List<UnitState>();
            for (int i = 0; i < 6; i++)
                members.Add(new UnitState { Id = i + 1, ClassId = ClassicUnitClass.GSwordsman, Kind = UnitKind.Infantry });
            var center = new Position(x, z);
            var slots = HeroFormationGeometry.Place(WorldLayout.Prototype, null, new Position(0, 0), center, members, HeroFormation.Line);
            Assert.That(slots[0], Is.EqualTo(center));
            for (int i = 1; i < slots.Length; i++)
            {
                Assert.That(slots[i].HasValue, Is.True);
                var p = slots[i].Value;
                long forward = (long)(p.X - center.X) * x + (long)(p.Z - center.Z) * z;
                Assert.That(forward, Is.GreaterThan(0));
                for (int j = 0; j < i; j++)
                {
                    long distance = 650 + (j == 0 ? 1125 : 650);
                    Assert.That(p.DistanceSquared(slots[j].Value), Is.GreaterThanOrEqualTo(distance * distance));
                }
            }
        }

        /// <summary>Live heading rotates the local slot without modifying its final destination.</summary>
        [Test]
        public void MarchSlotsRotateWithRouteHeading()
        {
            Position north = HeroFormationGeometry.Heading(default, new Position(0, 1000));
            Position east = HeroFormationGeometry.Heading(default, new Position(1000, 0));
            var first = HeroFormationGeometry.TurnHeading(north, east);
            Assert.That(first.X, Is.GreaterThan(0));
            Assert.That(first.Z, Is.GreaterThan(first.X));
            for (int i = 0; i < 16; i++) first = HeroFormationGeometry.TurnHeading(first, east);
            Assert.That(first, Is.EqualTo(east));
            Assert.That(HeroFormationGeometry.RotateOffset(new Position(1400, 2800), north, east),
                Is.EqualTo(new Position(2800, -1400)));
        }

        /// <summary>Even a reversal has a stable turn direction and converges instead of stalling.</summary>
        [Test]
        public void MarchHeadingConvergesOnReversal()
        {
            Position heading = new Position(0, HeroFormationGeometry.HeadingScale);
            Position reverse = new Position(0, -HeroFormationGeometry.HeadingScale);
            var first = HeroFormationGeometry.TurnHeading(heading, reverse);
            Assert.That(first.X, Is.GreaterThan(0));
            for (int i = 0; i < 24; i++) first = HeroFormationGeometry.TurnHeading(first, reverse);
            Assert.That(first, Is.EqualTo(reverse));
        }

        /// <summary>Swapping compatible slots reduces crossing paths and preserves the reserved slot set.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void SlotAssignmentRespectsRoles(bool differentRoles)
        {
            var origins = new[] { new Position(-4000, 0), new Position(4000, 0) };
            var slots = new[] { new Position(4000, 5000), new Position(-4000, 5000) };
            var original = (Position[])slots.Clone();
            FormationSlots.ReduceCrossings(origins, slots, differentRoles ? new[] { 0, 1 } : new[] { 0, 0 });
            Assert.That(slots[0], Is.EqualTo(original[differentRoles ? 0 : 1]));
            Assert.That(slots[1], Is.EqualTo(original[differentRoles ? 1 : 0]));
        }

        /// <summary>Large ordinary selections improve rank assignment without changing slot identities.</summary>
        [Test]
        public void LargeSelectionAssignmentReducesCrossingCost()
        {
            const int count = 100;
            var origins = new Position[count];
            var slots = new Position[count];
            for (int i = 0; i < count; i++)
            {
                origins[i] = new Position(i * 500, -4000);
                slots[i] = new Position((count - 1 - i) * 500, 4000);
            }
            FormationSlots.ReduceCrossings(origins, slots);
            for (int i = 0; i < count; i++)
                Assert.That(slots[i], Is.EqualTo(new Position(origins[i].X, 4000)));
        }

        /// <summary>Ordinary selections do not reserve the far side of a disconnected wall either.</summary>
        [Test]
        public void OrdinaryFormationSlotsRemainInTargetRegion()
        {
            var mask = new bool[NavigationGrid.Columns * NavigationGrid.Rows];
            for (int z = 0; z < NavigationGrid.Rows; z++) mask[z * NavigationGrid.Columns + NavigationGrid.Columns / 2] = true;
            var navigation = new NavigationGrid(mask);
            var center = new Position(-1000, 0);
            var slots = FormationSlots.Find(WorldLayout.Prototype, navigation, center, 24, true, true);
            Assert.That(slots.Count, Is.EqualTo(24));
            foreach (Position slot in slots)
                Assert.That(navigation.PhysicalRegion(slot), Is.EqualTo(navigation.PhysicalRegion(center)));
        }

        /// <summary>Final formation slots remain on the commander's side of a disconnected wall.</summary>
        [Test]
        public void HeroFormationDoesNotReserveSlotsAcrossWall()
        {
            var mask = new bool[NavigationGrid.Columns * NavigationGrid.Rows];
            for (int z = 0; z < NavigationGrid.Rows; z++) mask[z * NavigationGrid.Columns + NavigationGrid.Columns / 2] = true;
            var navigation = new NavigationGrid(mask);
            var members = new List<UnitState>();
            for (int i = 0; i < 18; i++) members.Add(new UnitState
                { Id = i + 1, ClassId = ClassicUnitClass.GSwordsman, Kind = UnitKind.Infantry });
            var center = new Position(-1000, 0);
            var slots = HeroFormationGeometry.Place(WorldLayout.Prototype, navigation,
                new Position(-10000, 0), center, members, HeroFormation.Line);
            foreach (Position? slot in slots)
            {
                Assert.That(slot.HasValue, Is.True);
                Assert.That(navigation.PhysicalRegion(slot.Value), Is.EqualTo(navigation.PhysicalRegion(center)));
            }
        }

        /// <summary>Ordinary selections move independently instead of waiting for an assembled hero-style march.</summary>
        [Test]
        public void OrdinarySelectionStartsMovingWithoutAssembly()
        {
            using var match = new Match(classicRules: true);
            int[] ids = { 1, 2, 3 };
            var starts = new Position[ids.Length];
            for (int i = 0; i < ids.Length; i++) starts[i] = match.UnitAt(ids[i]).Position;
            Assert.That(match.QueueFormationMove(0, ids, new Position(-12000, 6000)), Is.True);
            match.Step();
            for (int i = 0; i < ids.Length; i++)
            {
                Assert.That(match.TryGetUnit(ids[i], out UnitState unit), Is.True);
                Assert.That(unit.SquadMoveSpeed, Is.Zero);
                Assert.That(unit.Position, Is.Not.EqualTo(starts[i]));
            }
        }

        /// <summary>A newer individual move detaches the soldier and overrides the march.</summary>
        [Test]
        public void IndividualOrderOverridesFormationMarch()
        {
            using var match = new Match(classicRules: true);
            match.QueueHeroAttach(0, 0, new[] { 1, 2 });
            match.QueueHeroMove(0, 0, new Position(-12000, 0));
            match.Step();
            Position target = new Position(-28000, 5000);
            match.QueueMove(0, 1, target);
            for (int tick = 0; tick < 10; tick++) match.Step();
            Assert.That(match.TryGetUnit(1, out UnitState soldier), Is.True);
            Assert.That(soldier.Destination, Is.EqualTo(target));
            Assert.That(soldier.SquadMoveSpeed, Is.Zero);
            Assert.That(match.HeroCommander(0, 1), Is.EqualTo(-1));
        }

        /// <summary>Role classification moves cavalry or ranged units to the corresponding wings.</summary>
        [Test]
        public void WingRolesMatchSourceClasses()
        {
            var horse = new UnitState { Kind = UnitKind.Cavalry, ClassId = ClassicUnitClass.GHorseman };
            var archer = new UnitState { Kind = UnitKind.Archer, ClassId = ClassicUnitClass.GArcher };
            var support = new UnitState { Kind = UnitKind.Archer, ClassId = ClassicUnitClass.GDruid };
            Assert.That(HeroFormationGeometry.Role(horse, HeroFormation.HorseWings), Is.EqualTo(1));
            Assert.That(HeroFormationGeometry.Role(archer, HeroFormation.HorseWings), Is.EqualTo(0));
            Assert.That(HeroFormationGeometry.Role(archer, HeroFormation.RangedWings), Is.EqualTo(1));
            Assert.That(HeroFormationGeometry.Role(support, HeroFormation.RangedWings), Is.EqualTo(2));
            var peasant = new UnitState { Kind = UnitKind.Infantry, ClassId = ClassicUnitClass.Peasant };
            var mountedArcher = new UnitState { Kind = UnitKind.Cavalry, ClassId = ClassicUnitClass.TeutonArcher };
            Assert.That(HeroFormationGeometry.Role(mountedArcher, HeroFormation.HorseWings), Is.EqualTo(0));
            Assert.That(HeroFormationGeometry.Role(mountedArcher, HeroFormation.RangedWings), Is.EqualTo(1));
            foreach (HeroFormation formation in Enum.GetValues(typeof(HeroFormation)))
                Assert.That(HeroFormationGeometry.Role(peasant, formation), Is.EqualTo(2));
        }

        /// <summary>Escorted civilians are roster members and move to central support slots rather than the front line.</summary>
        [Test]
        public void HeroCanEscortPeasants()
        {
            var store = new ManagedUnitStore();
            using var match = new Match(classicRules: true, unitStore: store);
            UnitState civilian = store[1]; civilian.ClassId = ClassicUnitClass.Peasant; civilian.Health = 100; store[1] = civilian;
            match.QueueHeroAttach(0, 0, new[] { civilian.Id, 2 });
            match.QueueHeroFormation(0, 0, HeroFormation.Line);
            Position center = new Position(-12000, 0);
            match.QueueHeroMove(0, 0, center);
            match.Step();
            Assert.That(match.HeroCommander(0, civilian.Id), Is.EqualTo(0));
            Assert.That(match.HeroMemberCount(0, 0), Is.EqualTo(2));
            Assert.That(store[1].Destination, Is.Not.EqualTo(store[2].Destination));
            Assert.That(store[1].TargetId, Is.EqualTo(-1));
        }

        /// <summary>Full formations remain separated and within bounds at a map edge.</summary>
        [TestCase(HeroFormation.HorseWings)]
        [TestCase(HeroFormation.Line)]
        [TestCase(HeroFormation.Block)]
        [TestCase(HeroFormation.RangedWings)]
        public void FiftyMembersAtMapEdge(HeroFormation formation)
        {
            var members = new List<UnitState>();
            for (int i = 0; i < 50; i++) members.Add(new UnitState { Id = i + 1, ClassId = ClassicUnitClass.GSwordsman, Kind = UnitKind.Infantry });
            var world = WorldLayout.Prototype;
            var nav = new NavigationGrid(new bool[NavigationGrid.Columns * NavigationGrid.Rows]);
            var slots = HeroFormationGeometry.Place(world, nav, new Position(0, 0), new Position(world.HalfWidth, world.HalfDepth), members, formation);
            Assert.That(slots.Length, Is.EqualTo(51));
            for (int i = 0; i < slots.Length; i++)
            {
                Assert.That(slots[i].HasValue, Is.True);
                Assert.That(nav.HasClearance(slots[i].Value, i == 0 ? 750 : 375), Is.True);
                for (int j = 0; j < i; j++)
                {
                    long distance = 650 + (j == 0 ? 1125 : 650);
                    Assert.That(slots[i].Value.DistanceSquared(slots[j].Value), Is.GreaterThanOrEqualTo(distance * distance));
                }
            }
        }

        /// <summary>Formation radii follow inherited class properties and the active world scale.</summary>
        [TestCase(ClassicUnitClass.GSwordsman, 26)]
        [TestCase(ClassicUnitClass.GDruid, 26)]
        [TestCase(ClassicUnitClass.GHorseman, 35)]
        [TestCase(ClassicUnitClass.TeutonArcher, 35)]
        [TestCase(ClassicUnitClass.Hero, 45)]
        public void ReferenceFormationRadiusMatchesClass(ClassicUnitClass id, int expected)
        {
            var unit = new UnitState { ClassId = id };
            Assert.That(ClassicUnitCatalog.FormationRadiusReference(id), Is.EqualTo(expected));
            Assert.That(HeroFormationGeometry.FormationRadius(unit, false), Is.EqualTo(expected * 25));
            Assert.That(HeroFormationGeometry.FormationRadius(unit, true),
                Is.EqualTo((expected * 125 + 4) / 8));
        }

        /// <summary>Every mixed-class pair keeps its own minimum separation, even after diagonal rotation.</summary>
        [TestCase(false, HeroFormation.Line)]
        [TestCase(true, HeroFormation.Line)]
        [TestCase(false, HeroFormation.HorseWings)]
        [TestCase(true, HeroFormation.RangedWings)]
        [TestCase(true, HeroFormation.Block)]
        public void MixedFormationRespectsPairRadii(bool authored, HeroFormation formation)
        {
            var members = new List<UnitState>();
            for (int i = 0; i < 24; i++)
            {
                ClassicUnitClass id = i % 4 == 0 ? ClassicUnitClass.GHorseman :
                    i % 4 == 1 ? ClassicUnitClass.GArcher :
                    i % 4 == 2 ? ClassicUnitClass.GDruid : ClassicUnitClass.GSwordsman;
                members.Add(new UnitState { Id = i + 1, ClassId = id, Kind = ClassicUnitCatalog.Get(id).Archetype });
            }
            var center = new Position(10000, 10000);
            var slots = HeroFormationGeometry.Place(WorldLayout.Prototype, null, default, center, members, formation, authored);
            var radii = new int[slots.Length];
            radii[0] = ClassicUnitCatalog.ReferenceDistance(45, authored);
            for (int i = 1; i < radii.Length; i++) radii[i] = HeroFormationGeometry.FormationRadius(members[i - 1], authored);
            for (int i = 0; i < slots.Length; i++)
            {
                Assert.That(slots[i].HasValue, Is.True);
                for (int j = 0; j < i; j++)
                {
                    long distance = radii[i] + radii[j];
                    Assert.That(slots[i].Value.DistanceSquared(slots[j].Value), Is.GreaterThanOrEqualTo(distance * distance));
                }
            }
        }

        /// <summary>Mixed physical radii never exchange unequal-clearance slots during crossing reduction.</summary>
        [Test]
        public void MixedSizeSlotsHaveDifferentAssignmentRoles()
        {
            var foot = new UnitState { ClassId = ClassicUnitClass.GSwordsman, Kind = UnitKind.Infantry };
            var horse = new UnitState { ClassId = ClassicUnitClass.GHorseman, Kind = UnitKind.Cavalry };
            Assert.That(HeroFormationGeometry.Role(foot, HeroFormation.Line), Is.EqualTo(HeroFormationGeometry.Role(horse, HeroFormation.Line)));
            Assert.That(HeroFormationGeometry.SlotRole(foot, HeroFormation.Line, true),
                Is.Not.EqualTo(HeroFormationGeometry.SlotRole(horse, HeroFormation.Line, true)));
        }

        /// <summary>Try compact unique slots first and keep all selected units when a region has finite capacity.</summary>
        [TestCase(4)]
        [TestCase(20)]
        public void DenseRallyDoesNotDropSelectedUnits(int count)
        {
            var world = WorldLayout.Prototype;
            var mask = new bool[NavigationGrid.Columns * NavigationGrid.Rows];
            Array.Fill(mask, true);
            int x = NavigationGrid.Columns / 2, z = NavigationGrid.Rows / 2;
            mask[z * NavigationGrid.Columns + x] = false;
            var nav = new NavigationGrid(mask);
            var center = nav.GetCellCenter(x, z);
            var slots = FormationSlots.FindClassicRally(world, nav, center, count, 300);
            Assert.That(slots.Count, Is.EqualTo(count));
            Assert.That(new HashSet<Position>(slots).Count, Is.GreaterThan(1));
            if (count == 4) Assert.That(new HashSet<Position>(slots).Count, Is.EqualTo(count));
            else Assert.That(new HashSet<Position>(slots).Count, Is.LessThan(count));
            foreach (Position slot in slots)
            {
                Assert.That(nav.HasClearance(slot, 300), Is.True);
                Assert.That(nav.PhysicalRegion(slot), Is.EqualTo(nav.PhysicalRegion(center)));
            }
        }

        /// <summary>Compact hero placement preserves physical separation rather than sharing a formation slot.</summary>
        [Test]
        public void CompactHeroPlacementRetainsPhysicalSpacing()
        {
            var members = new List<UnitState>();
            for (int i = 0; i < 8; i++) members.Add(new UnitState { Id = i + 1, Kind = UnitKind.Infantry, ClassId = ClassicUnitClass.GSwordsman });
            var slots = HeroFormationGeometry.Place(WorldLayout.Prototype, null, default, new Position(0, 10000), members, HeroFormation.Line, compact: true);
            for (int i = 0; i < slots.Length; i++)
            {
                Assert.That(slots[i].HasValue, Is.True);
                for (int j = 0; j < i; j++)
                {
                    long distance = 375 + (j == 0 ? 750 : 375);
                    Assert.That(slots[i].Value.DistanceSquared(slots[j].Value), Is.GreaterThanOrEqualTo(distance * distance));
                }
            }
        }

        /// <summary>Attack commands reject friendly targets and fan out to combatant members only.</summary>
        [Test]
        public void AttackFansOutAndRejectsFriendlyTargets()
        {
            var store = new ManagedUnitStore();
            using var match = new Match(classicRules: true, unitStore: store);
            var melee = store[1]; melee.ClassId = ClassicUnitClass.GSwordsman; store[1] = melee;
            var archer = store[2]; archer.ClassId = ClassicUnitClass.GArcher; store[2] = archer;
            match.QueueHeroAttach(0, 0, new[] { 1, 2 });
            match.QueueHeroAttack(0, 0, 1);
            match.Step();
            Assert.That(match.UnitAt(0).TargetId, Is.EqualTo(-1));
            var enemy = store[9];
            enemy.Position = enemy.Destination = new Position(store[0].Position.X + 6000, store[0].Position.Z);
            store[9] = enemy;
            // An unrelated moving soldier must retain its explicit order; an idle
            // nearby soldier may independently defend itself on its search tick.
            Position independentGoal = new Position(store[4].Position.X - 5000, store[4].Position.Z);
            match.QueueMove(0, 4, independentGoal);
            match.QueueHeroAttack(0, 0, 9);
            match.Step();
            Assert.That(match.UnitAt(0).TargetId, Is.EqualTo(9));
            Assert.That(match.GetTacticalMode(0, 1), Is.EqualTo(TacticalOrderMode.Engage));
            Assert.That(match.GetTacticalMode(0, 2), Is.EqualTo(TacticalOrderMode.AttackTarget));
            Assert.That(match.UnitAt(2).TargetId, Is.EqualTo(9));
            Assert.That(match.HeroMemberCount(0, 0), Is.EqualTo(2));
            Assert.That(match.HeroCommander(0, 3), Is.EqualTo(-1));
            Assert.That(match.GetTacticalMode(0, 3), Is.EqualTo(TacticalOrderMode.Engage));
            Assert.That(match.UnitAt(3).TargetId, Is.EqualTo(9));
            Assert.That(match.HeroCommander(0, 4), Is.EqualTo(-1));
            Assert.That(match.GetTacticalMode(0, 4), Is.EqualTo(TacticalOrderMode.Move));
            Assert.That(match.UnitAt(4).TargetId, Is.EqualTo(-1));
            Assert.That(match.UnitAt(4).Destination, Is.EqualTo(independentGoal));
        }

        /// <summary>A distant visible target starts a formation approach before individual engagement.</summary>
        [Test]
        public void DistantHeroAttackMarchesBeforeFanOut()
        {
            using var match = new Match(classicRules: true);
            match.QueueHeroAttach(0, 0, new[] { 1, 2 });
            match.QueueHeroAttack(0, 0, 9);
            match.Step();
            Assert.That(match.GetTacticalMode(0, 0), Is.EqualTo(TacticalOrderMode.Move));
            Assert.That(match.UnitAt(0).TargetId, Is.EqualTo(-1));
            Assert.That(match.UnitAt(1).SquadMoveSpeed, Is.GreaterThan(0));
            Assert.That(match.UnitAt(1).Destination, Is.Not.EqualTo(match.UnitAt(2).Destination));
        }

        /// <summary>A nearby enemy behind a long terrain detour starts a coordinated march, not immediate fan-out.</summary>
        [Test]
        public void NearbyObstructedHeroAttackUsesFormationApproach()
        {
            var mask = new bool[NavigationGrid.Columns * NavigationGrid.Rows];
            int x = NavigationGrid.Columns / 2, z = NavigationGrid.Rows / 2;
            for (int row = 1; row < NavigationGrid.Rows; row++) mask[row * NavigationGrid.Columns + x] = true;
            var navigation = new NavigationGrid(mask);
            var store = new ManagedUnitStore();
            using var match = new Match(classicRules: true, navigation: navigation, unitStore: store);
            UnitState hero = store[0], soldier = store[1], enemy = store[9];
            hero.Position = hero.Destination = navigation.GetCellCenter(x - 1, z);
            soldier.Position = soldier.Destination = navigation.GetCellCenter(x - 2, z);
            enemy.Position = enemy.Destination = navigation.GetCellCenter(x + 1, z);
            store[0] = hero; store[1] = soldier; store[9] = enemy;
            Assert.That(navigation.AreStaticallyConnected(hero.Position, enemy.Position), Is.True);
            Assert.That(navigation.HasDirectRoute(hero.Position, enemy.Position), Is.False);
            match.QueueHeroAttach(0, 0, new[] { 1 });
            match.QueueHeroAttack(0, 0, 9);
            match.Step();
            Assert.That(match.HeroCommander(0, 1), Is.EqualTo(0));
            Assert.That(match.GetTacticalMode(0, 0), Is.EqualTo(TacticalOrderMode.Move));
            Assert.That(store[0].TargetId, Is.EqualTo(-1));
            Assert.That(store[1].SquadMoveSpeed, Is.GreaterThan(0));
        }

        /// <summary>A hidden target cannot keep driving the staged formation approach.</summary>
        [Test]
        public void HiddenTargetCancelsHeroAttackApproach()
        {
            var store = new ManagedUnitStore();
            using var match = new Match(classicRules: true, unitStore: store);
            match.QueueHeroAttach(0, 0, new[] { 1, 2 });
            match.QueueHeroAttack(0, 0, 9);
            match.Step();
            var oldGoal = match.UnitAt(0).Destination;
            UnitState target = store[9]; target.RitualHidden = true; store[9] = target;
            match.Step();
            Assert.That(match.UnitAt(0).TargetId, Is.EqualTo(-1));
            Assert.That(match.UnitAt(0).Destination, Is.Not.EqualTo(oldGoal));
            Assert.That(match.UnitAt(1).TargetId, Is.EqualTo(-1));
        }

        /// <summary>Native ranged ancestry is separate from the renderer's Archer or Cavalry archetype.</summary>
        [TestCase(ClassicUnitClass.GArcher, true)]
        [TestCase(ClassicUnitClass.RArcher, true)]
        [TestCase(ClassicUnitClass.TeutonArcher, true)]
        [TestCase(ClassicUnitClass.GDruid, false)]
        [TestCase(ClassicUnitClass.RPriest, false)]
        [TestCase(ClassicUnitClass.GHorseman, false)]
        [TestCase(ClassicUnitClass.RScout, false)]
        public void HeroAttackUsesNativeRangedAncestry(ClassicUnitClass id, bool expected)
        {
            Assert.That(Match.UsesExplicitHeroAttack(id), Is.EqualTo(expected));
        }

        /// <summary>An ordinary selection does not receive hero-specific engagement commands.</summary>
        [Test]
        public void OrdinaryAttackKeepsExplicitTarget()
        {
            using var match = new Match(classicRules: true);
            Assert.That(match.QueueTacticalAttack(0, new[] { 1, 2 }, 9), Is.True);
            match.Step();
            Assert.That(match.GetTacticalMode(0, 1), Is.EqualTo(TacticalOrderMode.AttackTarget));
            Assert.That(match.GetTacticalMode(0, 2), Is.EqualTo(TacticalOrderMode.AttackTarget));
            Assert.That(match.UnitAt(1).TargetId, Is.EqualTo(9));
            Assert.That(match.UnitAt(2).TargetId, Is.EqualTo(9));
        }

        /// <summary>A late follower must not reset the existing commander's destination.</summary>
        [Test]
        public void LateAttachmentPreservesActiveMarch()
        {
            using var match = new Match(classicRules: true);
            match.QueueHeroAttach(0, 0, new[] { 1 });
            var goal = new Position(-12000, 6000);
            Assert.That(match.QueueHeroMove(0, 0, goal), Is.True);
            match.Step();
            Position commanderGoal = match.UnitAt(0).Destination;
            Position existingSlot = match.UnitAt(1).Destination;
            match.QueueHeroAttach(0, 0, new[] { 2 });
            for (int i = 0; i < 10; i++) match.Step();
            Assert.That(match.HeroCommander(0, 2), Is.EqualTo(0));
            Assert.That(match.UnitAt(0).Destination, Is.EqualTo(commanderGoal));
            Assert.That(match.UnitAt(1).Destination, Is.EqualTo(existingSlot));
            Assert.That(match.UnitAt(2).Destination, Is.Not.EqualTo(match.UnitAt(0).Position));
        }

        /// <summary>A distant soldier has an approach order, not membership; a new move cancels it.</summary>
        [Test]
        public void DistantAttachmentWaitsAndCanBeOverridden()
        {
            var store = new ManagedUnitStore();
            using var match = new Match(unitStore: store, world: WorldLayout.FromScale(2), classicRules: true);
            UnitState soldier = store[1];
            // Isolated fixture: move the soldier well beyond the source attach radius.
            soldier.Position = soldier.Destination = new Position(-match.World.HalfWidth + 1000, -match.World.HalfDepth + 1000);
            store[1] = soldier;
            Assert.That(soldier.Position.DistanceSquared(store[0].Position),
                Is.GreaterThan((long)ClassicUnitCatalog.ReferenceDistance(1500, false) * ClassicUnitCatalog.ReferenceDistance(1500, false)));
            match.QueueHeroAttach(0, 0, new[] { 1 });
            match.Step();
            Assert.That(match.HeroCommander(0, 1), Is.EqualTo(-1));
            Assert.That(match.PendingHeroCommander(0, 1), Is.EqualTo(0));
            Assert.That(store[1].Destination, Is.EqualTo(store[0].Position));
            Position overrideGoal = new Position(soldier.Position.X + 1000, soldier.Position.Z);
            match.QueueMove(0, 1, overrideGoal);
            match.Step();
            Assert.That(match.PendingHeroCommander(0, 1), Is.EqualTo(-1));
            Assert.That(store[1].Destination, Is.EqualTo(overrideGoal));
        }

        /// <summary>A pending request commits only after the soldier reaches the commander.</summary>
        [Test]
        public void DistantAttachmentCommitsOnArrival()
        {
            var store = new ManagedUnitStore();
            using var match = new Match(unitStore: store, world: WorldLayout.FromScale(2), classicRules: true);
            UnitState soldier = store[1];
            soldier.Position = soldier.Destination = new Position(-match.World.HalfWidth + 1000, -match.World.HalfDepth + 1000);
            store[1] = soldier;
            match.QueueHeroAttach(0, 0, new[] { 1 });
            match.Step();
            Assert.That(match.PendingHeroCommander(0, 1), Is.EqualTo(0));
            soldier = store[1]; soldier.Position = store[0].Position; store[1] = soldier;
            match.Step();
            Assert.That(match.PendingHeroCommander(0, 1), Is.EqualTo(-1));
            Assert.That(match.HeroCommander(0, 1), Is.EqualTo(0));
        }

        /// <summary>Static connectivity through a closed dynamic passage is not immediate admission.</summary>
        [Test]
        public void AttachmentWaitsForPhysicalPassage()
        {
            var store = new ManagedUnitStore();
            var navigation = new NavigationGrid(new bool[NavigationGrid.Columns * NavigationGrid.Rows]);
            using var match = new Match(unitStore: store, navigation: navigation, classicRules: true);
            int x = NavigationGrid.Columns / 2, z = NavigationGrid.Rows / 2 + 5;
            for (int row = 0; row < NavigationGrid.Rows; row++) navigation.SetDynamicBlocked(x, row, true);
            UnitState hero = store[0], soldier = store[1];
            hero.Position = hero.Destination = navigation.GetCellCenter(x + 1, z);
            soldier.Position = soldier.Destination = navigation.GetCellCenter(x - 1, z);
            store[0] = hero; store[1] = soldier;
            Assert.That(navigation.AreStaticallyConnected(soldier.Position, hero.Position), Is.True);
            Assert.That(navigation.PhysicalRegion(soldier.Position), Is.Not.EqualTo(navigation.PhysicalRegion(hero.Position)));
            match.QueueHeroAttach(0, 0, new[] { 1 });
            match.Step();
            Assert.That(match.HeroCommander(0, 1), Is.EqualTo(-1));
            Assert.That(match.PendingHeroCommander(0, 1), Is.EqualTo(0));
            navigation.SetDynamicBlocked(x, z, false);
            match.Step();
            Assert.That(match.HeroCommander(0, 1), Is.EqualTo(0));
            Assert.That(match.PendingHeroCommander(0, 1), Is.EqualTo(-1));
        }

        /// <summary>Cancelling a distant transfer restores the previous active follower, not the new roster.</summary>
        [Test]
        public void CancelledTransferRestoresPreviousFollower()
        {
            var store = new ManagedUnitStore();
            using var match = new Match(unitStore: store, world: WorldLayout.FromScale(2), classicRules: true);
            match.QueueRecruit(0, ClassicUnitClass.Hero);
            match.Step();
            int otherSlot = store.Count - 1;
            UnitState other = store[otherSlot];
            Assert.That(other.ClassId, Is.EqualTo(ClassicUnitClass.Hero));
            match.QueueHeroAttach(0, 0, new[] { 1 });
            match.Step();
            Assert.That(match.HeroCommander(0, 1), Is.EqualTo(0));
            other.Position = other.Destination = new Position(match.World.HalfWidth - 1000, match.World.HalfDepth - 1000);
            store[otherSlot] = other;
            match.QueueHeroAttach(0, other.Id, new[] { 1 });
            match.Step();
            Assert.That(match.PendingHeroCommander(0, 1), Is.EqualTo(other.Id));
            Assert.That(match.HeroCommander(0, 1), Is.EqualTo(0));
            match.QueueHeroDetach(0, other.Id, new[] { 1 });
            match.Step();
            Assert.That(match.PendingHeroCommander(0, 1), Is.EqualTo(-1));
            Assert.That(match.HeroCommander(0, 1), Is.EqualTo(0));
            UnitState soldier = store[1];
            // Isolate reassembly from the cancelled approach and the previous slot.
            soldier.Position = soldier.Destination = new Position(store[0].Position.X, store[0].Position.Z + 8000);
            store[1] = soldier;
            for (int i = 0; i < 10; i++) match.Step();
            Assert.That(store[1].Destination.DistanceSquared(store[0].Position),
                Is.LessThan(soldier.Position.DistanceSquared(store[0].Position)));
        }

        /// <summary>Army sight ranks all visible candidates by the commander, not just the observer's nearest enemy.</summary>
        [Test]
        public void ArmySightUsesSharedRankingAnchor()
        {
            using var store = new ManagedUnitStore();
            store.Add(new UnitState { Id = 0, Faction = 0, Health = 100, Position = new Position(10000, 0) });
            store.Add(new UnitState { Id = 1, Faction = 1, Health = 100, Position = new Position(9000, 0) });
            store.Add(new UnitState { Id = 2, Faction = 1, Health = 100, Position = new Position(6000, 0) });
            store.Add(new UnitState { Id = 3, Faction = 1, Health = 100, Position = new Position(5500, 0), RitualHidden = true });
            store.Add(new UnitState { Id = 4, Faction = 1, Health = 100, Position = new Position(0, 0) });
            store.Add(new UnitState { Id = 5, Faction = 1, Health = 100, Position = new Position(6000, 0) });
            var grid = new SpatialGrid(store.Count, WorldLayout.Prototype);
            grid.Rebuild(store);
            Assert.That(grid.FindEnemy(store, store[0], 5000, hostileMask: 2), Is.EqualTo(1));
            Assert.That(grid.FindEnemy(store, store[0], 5000, hostileMask: 2, rankFrom: new Position(0, 0)), Is.EqualTo(2));
        }

        /// <summary>Attach inside the same owned holder without spawning either occupant.</summary>
        [Test]
        public void AttachmentInSharedGarrison()
        {
            using var match = new Match(classicRules: true);
            Assert.That(match.QueueGarrisonEntry(0, new[] { 0, 1 }, 0), Is.True);
            for (int tick = 0; tick < 300 && match.GarrisonCount(0, 0) < 2; tick++) match.Step();
            Assert.That(match.GarrisonCount(0, 0), Is.EqualTo(2));
            match.QueueHeroAttach(0, 0, new[] { 1 });
            match.Step();
            Assert.That(match.HeroMemberCount(0, 0), Is.EqualTo(1));
            Assert.That(match.HeroCommander(0, 1), Is.EqualTo(0));
            Assert.That(match.GarrisonCount(0, 0), Is.EqualTo(2));
            Assert.That(match.TryGetUnit(1, out var soldier), Is.True);
            Assert.That(soldier.OnField, Is.False);
        }

        /// <summary>Holder-only assignment accepts eligible selected occupants and cannot pull field units inside.</summary>
        [Test]
        public void GarrisonHeroAttachKeepsBothOccupantsInside()
        {
            using var match=new Match(classicRules:true);
            Assert.That(match.QueueGarrisonHeroAttach(0,0,0,new[]{1}),Is.False);
            Assert.That(match.QueueGarrisonEntry(0,new[]{0,1},0),Is.True);
            for (int tick=0;tick<300 && match.GarrisonCount(0,0)<2;tick++) match.Step();
            Assert.That(match.GarrisonCount(0,0),Is.EqualTo(2));
            Assert.That(match.QueueGarrisonHeroAttach(1,0,0,new[]{1}),Is.False);
            Assert.That(match.QueueGarrisonHeroAttach(0,0,0,new[]{2,1,1}),Is.True);
            match.Step();
            Assert.That(match.HeroMemberCount(0,0),Is.EqualTo(1));
            Assert.That(match.HeroCommander(0,1),Is.EqualTo(0));
            Assert.That(match.HeroCommander(0,2),Is.EqualTo(-1));
            Assert.That(match.GarrisonCount(0,0),Is.EqualTo(2));
            Assert.That(match.TryGetUnit(1,out var soldier),Is.True);
            Assert.That(soldier.OnField,Is.False);
            Assert.That(match.QueueGarrisonHeroAttach(0,0,0,new[]{1}),Is.False);
        }

        /// <summary>Recheck the shared holder after a previously queued exit, rather than issuing a field attachment.</summary>
        [Test]
        public void GarrisonHeroAttachRejectsOccupantsReleasedBeforeExecution()
        {
            using var match=new Match(classicRules:true);
            Assert.That(match.QueueGarrisonEntry(0,new[]{0,1},0),Is.True);
            for (int tick=0;tick<300 && match.GarrisonCount(0,0)<2;tick++) match.Step();
            Assert.That(match.GarrisonCount(0,0),Is.EqualTo(2));
            Assert.That(match.QueueGarrisonExit(0,0),Is.True);
            Assert.That(match.QueueGarrisonHeroAttach(0,0,0,new[]{1}),Is.True);
            match.Step();
            Assert.That(match.GarrisonCount(0,0),Is.Zero);
            Assert.That(match.HeroCommander(0,1),Is.EqualTo(-1));
            Assert.That(match.PendingHeroCommander(0,1),Is.EqualTo(-1));
        }

        /// <summary>A commander enters with his army and both retain membership on release.</summary>
        [Test]
        public void HeroGarrisonRoundTripPreservesArmy()
        {
            using var match = new Match(classicRules: true);
            match.QueueHeroAttach(0, 0, new[] { 1 });
            match.Step();
            Assert.That(match.QueueGarrisonEntry(0, new[] { 0 }, 0), Is.True);
            for (int tick = 0; tick < 300 && match.GarrisonCount(0, 0) < 2; tick++) match.Step();
            Assert.That(match.GarrisonCount(0, 0), Is.EqualTo(2));
            Assert.That(match.HeroCommander(0, 1), Is.EqualTo(0));
            Assert.That(match.QueueGarrisonExit(0, 0), Is.True);
            match.Step();
            Assert.That(match.GarrisonCount(0, 0), Is.Zero);
            Assert.That(match.HeroCommander(0, 1), Is.EqualTo(0));
            Assert.That(match.TryGetUnit(1, out var soldier), Is.True);
            Assert.That(soldier.OnField, Is.True);
        }

        /// <summary>A contextual move without a recent attack begins in formation.</summary>
        [Test]
        public void SmartMoveStartsDefensiveFormation()
        {
            using var match = new Match(classicRules: true);
            match.QueueHeroAttach(0, 0, new[] { 1 });
            match.Step();
            Assert.That(match.QueueHeroSmartMove(0, 0, new Position(-12000, 6000)), Is.True);
            match.Step();
            Assert.That(match.UnitAt(0).SquadMoveSpeed, Is.GreaterThan(0));
            Assert.That(match.UnitAt(1).SquadMoveSpeed, Is.GreaterThan(0));
        }

        /// <summary>A recent committed strike selects independent retreat for a distant contextual click.</summary>
        [Test]
        public void SmartMoveRetreatsAfterIncomingStrike()
        {
            var store = new ManagedUnitStore();
            var movement = new ContactFixtureMovement();
            using var match = new Match(movement: movement, unitStore: store, classicRules: true);
            match.QueueHeroAttach(0, 0, new[] { 1 });
            match.Step();
            UnitState enemy = store[9];
            enemy.PendingAttackTarget = 0; enemy.AttackWindup = 1; store[9] = enemy;
            movement.Contact = true;
            match.Step();
            movement.Contact = false;
            Assert.That(match.QueueHeroSmartMove(0, 0, new Position(-46000, 30000)), Is.True);
            match.Step();
            Assert.That(store[0].SquadMoveSpeed, Is.Zero);
            Assert.That(store[1].SquadMoveSpeed, Is.Zero);
        }

        /// <summary>Two armies in a distributed stress world must never exceed individual capacity.</summary>
        [Test]
        public void RealMatchEnforcesPerHeroCapacity()
        {
            var terrain = new ProceduralTerrain(WorldLayout.FromScale(2), 1729, MapFamily.Continent, SettlementDensity.Normal);
            var roads = new WorldRoads(new WorldVegetation(terrain, ForestDensity.Normal));
            using var match = Match.CreateWorldStress(320, terrain, roads.CreateNavigation(), classicRoster: true);
            var candidates = new List<int>();
            int second = -1;
            for (int i = 0; i < match.UnitCount; i++)
            {
                var unit = match.UnitAt(i);
                if (unit.Faction != 0) continue;
                if (unit.ClassId == ClassicUnitClass.Hero && unit.Id != 0 && second < 0) second = unit.Id;
                if (Match.CanJoinHero(unit)) candidates.Add(unit.Id);
            }
            Assert.That(second, Is.GreaterThan(0));
            Assert.That(candidates.Count, Is.GreaterThanOrEqualTo(100));
            match.QueueHeroAttach(0, 0, candidates);
            match.Step();
            Assert.That(match.HeroMemberCount(0, 0), Is.InRange(1, 50));
            match.QueueHeroAttach(0, second, candidates.GetRange(50, candidates.Count - 50));
            match.Step();
            Assert.That(match.HeroMemberCount(0, second), Is.InRange(0, 50));
            Assert.That(match.HeroMemberCount(0, 0), Is.InRange(0, 50));
            var firstRoster = new List<int>();
            var secondRoster = new List<int>();
            match.CopyHeroMembers(0, 0, firstRoster);
            match.CopyHeroMembers(0, second, secondRoster);
            foreach (int member in firstRoster)
            {
                Assert.That(secondRoster.Contains(member), Is.False);
                Assert.That(match.HeroCommander(0, member), Is.EqualTo(0));
            }
            foreach (int member in secondRoster)
                Assert.That(match.HeroCommander(0, member), Is.EqualTo(second));
        }

        /// <summary>A full army protects free soldiers without counting them, and a newer order cancels protection.</summary>
        [Test]
        public void FullArmyUsesIndependentProtection()
        {
            var world = WorldLayout.FromScale(2);
            var terrain = new ProceduralTerrain(world, 1729, MapFamily.Continent, SettlementDensity.Normal);
            var grid = new NavigationGrid(new bool[world.Columns(NavigationGrid.CellSize) *
                world.Rows(NavigationGrid.CellSize)], world);
            var store = new ManagedUnitStore();
            using var match = Match.CreateWorldStress(320, terrain, grid, unitStore: store,
                localAvoidance: false, fogOfWar: false, classicRoster: true);
            var members = new List<int>();
            Position hero = store[0].Position;
            for (int i = 0; i < store.Count && members.Count < 51; i++)
            {
                UnitState unit = store[i];
                if (unit.Faction != 0 || !Match.CanJoinHero(unit)) continue;
                unit.Position = unit.Destination = world.Clamp(new Position(hero.X + 500, hero.Z));
                store[i] = unit;
                members.Add(unit.Id);
            }
            Assert.That(members.Count, Is.EqualTo(51));
            members.Sort();
            int escort = members[50];
            match.QueueHeroAttach(0, 0, members);
            match.Step();
            Assert.That(match.HeroMemberCount(0, 0), Is.EqualTo(50));
            Assert.That(match.HeroCommander(0, escort), Is.EqualTo(-1));
            Assert.That(match.ProtectedCommander(0, escort), Is.EqualTo(0));
            Assert.That(match.HasHeroAttachCandidates(0, 0, new[] { escort }), Is.False);
            match.QueueMove(0, escort, world.Clamp(new Position(hero.X + 2000, hero.Z)));
            match.Step();
            Assert.That(match.ProtectedCommander(0, escort), Is.EqualTo(-1));
            Assert.That(match.HeroMemberCount(0, 0), Is.EqualTo(50));
        }

        /// <summary>Only nearby trailing members can slow a march; far or ahead units keep their own routes.</summary>
        [TestCase(-1200, true)]
        [TestCase(-16000, false)]
        [TestCase(1200, false)]
        [TestCase(-300, false)]
        public void CatchupDoesNotWaitForDistantOrForwardMembers(int offset, bool expected)
        {
            Assert.That(Match.NeedsLocalCatchup(new Position(offset, 0), new Position(0, 0),
                new Position(1024, 0), 700), Is.EqualTo(expected));
        }

        /// <summary>Only nominal front ranks behind the commander trigger the stronger pacing correction.</summary>
        [TestCase(-500,1000,true)]
        [TestCase(500,1000,false)]
        [TestCase(-500,-1000,false)]
        public void FrontRankPacingRespectsMarchDirection(int memberX,int slotX,bool expected)
        {
            Assert.That(Match.FrontRankBehindCommander(new Position(memberX,0),default,
                new Position(slotX,0),default,new Position(16384,0)),Is.EqualTo(expected));
        }

        /// <summary>Only small forward overshoots may wait for a moving formation slot.</summary>
        [TestCase(400, 0, true)]
        [TestCase(-400, 0, false)]
        [TestCase(1000, 0, false)]
        [TestCase(400, 500, false)]
        public void FormationSlotOvershootIsLocal(int x, int z, bool expected)
        {
            Assert.That(Match.AheadOfMarchSlot(new Position(x, z), default,
                new Position(HeroFormationGeometry.HeadingScale, 0), 700), Is.EqualTo(expected));
        }

        /// <summary>Legacy and isolated benchmarks do not allocate or execute squad gameplay.</summary>
        [Test]
        public void LegacyAndBenchmarkRemainIndependent()
        {
            using var legacy = new Match();
            using var benchmark = Match.CreateBenchmark(20, classicRules: true);
            legacy.QueueHeroAttach(0, 0, new[] { 1 });
            benchmark.QueueHeroAttach(0, 0, new[] { 1 });
            legacy.Step(); benchmark.Step();
            Assert.That(legacy.HeroCapacity(0, 0), Is.Zero);
            Assert.That(benchmark.HeroMemberCount(0, 0), Is.Zero);
        }
    }
}
