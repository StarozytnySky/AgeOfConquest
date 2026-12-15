using Aoc.Simulation;
using NUnit.Framework;

namespace Aoc.Tests
{
    public sealed class ClassicTacticalOrdersTests
    {
        /// <summary>Shift preserves the first movement goal and starts the second only after arrival.</summary>
        [Test]
        public void ShiftQueuesGroundWaypoints()
        {
            using var match = new Match(classicRules: true);
            Position start = match.UnitAt(1).Position;
            Position first = new Position(start.X + 600, start.Z);
            Position second = new Position(start.X + 1200, start.Z);
            Assert.That(match.QueueTacticalGround(0, new[] { 1 }, TacticalOrderMode.Move, first), Is.True);
            Assert.That(match.QueueTacticalGround(0, new[] { 1, 1 }, TacticalOrderMode.Move, second, true), Is.True);
            match.Step();
            Assert.That(match.UnitAt(1).Destination, Is.EqualTo(first));
            Assert.That(match.PendingTacticalOrders(0, 1), Is.EqualTo(1));
            bool reachedFirst = false;
            for (int i = 0; i < 30; i++) { match.Step(); reachedFirst |= match.UnitAt(1).Position.Equals(first); }
            Assert.That(reachedFirst, Is.True);
            Assert.That(match.UnitAt(1).Position, Is.EqualTo(second));
            Assert.That(match.GetTacticalMode(0, 1), Is.EqualTo(TacticalOrderMode.None));
        }

        /// <summary>Ordinary patrol and attack-move selections do not install a hero march-speed barrier.</summary>
        [TestCase(TacticalOrderMode.Move)]
        [TestCase(TacticalOrderMode.Patrol)]
        [TestCase(TacticalOrderMode.AttackMove)]
        public void TacticalSelectionStartsWithoutFormationAssembly(TacticalOrderMode mode)
        {
            using var match = new Match(classicRules: true);
            int[] ids = { 1, 2, 3 };
            var starts = new Position[ids.Length];
            for (int i = 0; i < ids.Length; i++) starts[i] = match.UnitAt(ids[i]).Position;
            Assert.That(match.QueueTacticalGround(0, ids, mode, new Position(-12000, 6000)), Is.True);
            match.Step();
            for (int i = 0; i < ids.Length; i++)
            {
                Assert.That(match.UnitAt(ids[i]).Position, Is.Not.EqualTo(starts[i]));
                Assert.That(match.UnitAt(ids[i]).SquadMoveSpeed, Is.Zero);
            }
        }

        /// <summary>A new ordinary order replaces a plan, without executing the old queued destination later.</summary>
        [Test]
        public void IndependentOrderCancelsQueue()
        {
            using var match = new Match(classicRules: true);
            Position start = match.UnitAt(1).Position;
            match.QueueTacticalGround(0, new[] { 1 }, TacticalOrderMode.Move, new Position(start.X + 3000, start.Z));
            match.QueueTacticalGround(0, new[] { 1 }, TacticalOrderMode.Move, new Position(start.X + 4000, start.Z), true);
            match.Step();
            match.QueueMove(0, 1, start);
            for (int i = 0; i < 20; i++) match.Step();
            Assert.That(match.UnitAt(1).Position, Is.EqualTo(start));
            Assert.That(match.PendingTacticalOrders(0, 1), Is.Zero);
        }

        /// <summary>A queued attack does not replace movement until the preceding waypoint has been reached.</summary>
        [Test]
        public void ShiftQueuesExplicitAttack()
        {
            using var match = new Match(classicRules: true);
            Position start = match.UnitAt(1).Position;
            Position first = new Position(start.X + 600, start.Z);
            match.QueueTacticalGround(0, new[] { 1 }, TacticalOrderMode.Move, first);
            Assert.That(match.QueueTacticalAttack(0, new[] { 1 }, 9, true), Is.True);
            match.Step();
            Assert.That(match.UnitAt(1).TargetId, Is.EqualTo(-1));
            Assert.That(match.PendingTacticalOrders(0, 1), Is.EqualTo(1));
            for (int i = 0; i < 10; i++) match.Step();
            Assert.That(match.UnitAt(1).TargetId, Is.EqualTo(9));
            Assert.That(match.GetTacticalMode(0, 1), Is.EqualTo(TacticalOrderMode.AttackTarget));
        }

        /// <summary>A typed attack retains the selected class when its first target becomes hidden.</summary>
        [Test]
        public void TypedAttackRetargetsOnlyVisibleMatchingClass()
        {
            var store = new ManagedUnitStore();
            using var match = new Match(classicRules: true, unitStore: store);
            var first = store[10]; var replacement = store[14];
            replacement.ClassId = first.ClassId; store[14] = replacement;
            Assert.That(match.QueueAttackUnitType(0, new[] { 1 }, first.Id), Is.True);
            match.Step();
            Assert.That(match.UnitAt(1).TargetId, Is.EqualTo(first.Id));
            first = store[10]; first.RitualHidden = true; store[10] = first;
            replacement = store[14];
            Position attackerPosition = store[1].Position;
            replacement.Position = replacement.Destination = new Position(attackerPosition.X + 6000, attackerPosition.Z);
            store[14] = replacement;
            match.Step();
            Assert.That(match.UnitAt(1).TargetId, Is.EqualTo(replacement.Id));
            replacement = store[14]; replacement.RitualHidden = true; store[14] = replacement;
            match.Step();
            Assert.That(match.UnitAt(1).TargetId, Is.EqualTo(-1));
        }

        /// <summary>Approach revalidates the visible target at execution and never assigns a combat target.</summary>
        [Test]
        public void ApproachRejectsTargetHiddenBeforeExecution()
        {
            var store = new ManagedUnitStore();
            using var match = new Match(classicRules: true, unitStore: store);
            var target = store[9];
            Assert.That(match.QueueApproachUnit(0, new[] { 1 }, target.Id), Is.True);
            target.RitualHidden = true; store[9] = target;
            Assert.That(match.QueueApproachUnit(0, new[] { 1 }, target.Id), Is.False);
            Assert.That(match.QueueAttackUnitType(0, new[] { 1 }, target.Id), Is.False);
            Assert.That(match.QueueApproachUnit(-1, new[] { 1 }, 2), Is.False);
            Assert.That(match.QueueApproachUnit(0, new[] { 1 }, 1), Is.False);
            match.Step();
            Assert.That(match.UnitAt(1).TargetId, Is.EqualTo(-1));
            Assert.That(match.GetTacticalMode(0, 1), Is.EqualTo(TacticalOrderMode.None));
        }

        /// <summary>Move toward the latest visible position instead of the original click location.</summary>
        [Test]
        public void ApproachRefreshesMovingTarget()
        {
            var store = new ManagedUnitStore();
            using var match = new Match(classicRules: true, unitStore: store);
            var target = store[2]; Position start = store[1].Position;
            target.Position = target.Destination = new Position(start.X + 6000, start.Z); store[2] = target;
            Assert.That(match.QueueApproachUnit(0, new[] { 1 }, target.Id), Is.True);
            match.Step();
            Assert.That(store[1].Destination, Is.EqualTo(target.Position));
            target = store[2]; target.Position = target.Destination = new Position(start.X + 12000, start.Z + 3000); store[2] = target;
            for (int i = 0; i < 5; i++) match.Step();
            Assert.That(store[1].Destination, Is.EqualTo(target.Position));
            Assert.That(store[1].TargetId, Is.EqualTo(-1));
        }

        /// <summary>Stop pursuing an unseen hostile and preserve a subsequent explicitly queued waypoint.</summary>
        [Test]
        public void ApproachLossAdvancesQueuedWaypoint()
        {
            var store = new ManagedUnitStore();
            using var match = new Match(classicRules: true, unitStore: store);
            var target = store[9]; Position start = store[1].Position;
            target.Position = target.Destination = new Position(start.X + 12000, start.Z); store[9] = target;
            Position waypoint = new Position(start.X, start.Z + 3000);
            Assert.That(match.QueueApproachUnit(0, new[] { 1 }, target.Id), Is.True);
            Assert.That(match.QueueTacticalGround(0, new[] { 1 }, TacticalOrderMode.Move, waypoint, true), Is.True);
            match.Step();
            target = store[9]; target.RitualHidden = true; store[9] = target;
            match.Step();
            Assert.That(store[1].Destination, Is.EqualTo(waypoint));
            Assert.That(store[1].TargetId, Is.EqualTo(-1));
            Assert.That(match.PendingTacticalOrders(0, 1), Is.Zero);
        }

        /// <summary>Approach completes inside the source-backed stopping-distance candidate.</summary>
        [Test]
        public void ApproachCompletesAtStoppingDistance()
        {
            var store = new ManagedUnitStore();
            using var match = new Match(classicRules: true, unitStore: store);
            var target = store[2]; Position start = store[1].Position;
            target.Position = target.Destination = new Position(start.X + 6000, start.Z); store[2] = target;
            Assert.That(match.QueueApproachUnit(0, new[] { 1 }, target.Id), Is.True);
            for (int i = 0; i < 100 && (i == 0 || match.GetTacticalMode(0, 1) != TacticalOrderMode.None); i++) match.Step();
            Assert.That(match.GetTacticalMode(0, 1), Is.EqualTo(TacticalOrderMode.None));
            Assert.That(store[1].Position.DistanceSquared(store[2].Position), Is.LessThanOrEqualTo(500L * 500));
        }

        /// <summary>A hero combat reposition does not replace the attached soldier's existing attack.</summary>
        [Test]
        public void HeroCombatRepositionPreservesArmyAttackAndHolds()
        {
            var store = new ManagedUnitStore();
            using var match = new Match(classicRules: true, unitStore: store);
            match.QueueHeroAttach(0, 0, new[] { 1 });
            match.Step();
            var enemy = store[9];
            Position start = store[0].Position;
            enemy.Position = enemy.Destination = new Position(start.X + 6000, start.Z);
            store[9] = enemy;
            Assert.That(match.QueueTacticalAttack(0, new[] { 0, 1 }, enemy.Id, hero: 0), Is.True);
            match.Step();
            Position destination = store[0].Position;
            Assert.That(match.QueueHeroCombatReposition(0, 0, destination), Is.True);
            match.Step();
            Assert.That(match.UnitAt(0).TargetId, Is.EqualTo(-1));
            Assert.That(match.UnitAt(1).TargetId, Is.EqualTo(enemy.Id));
            Assert.That(match.HeroCommander(0, 1), Is.EqualTo(0));
            for (int i = 0; i < 10; i++) match.Step();
            Assert.That(match.GetTacticalMode(0, 0), Is.EqualTo(TacticalOrderMode.Move));
            Assert.That(match.UnitAt(0).Position, Is.EqualTo(destination));
        }

        /// <summary>Reject combat reposition without a local visible enemy, outside half sight, or while standing ground.</summary>
        [Test]
        public void HeroCombatRepositionChecksSourceConditions()
        {
            var store = new ManagedUnitStore();
            using var match = new Match(classicRules: true, unitStore: store);
            Position start = store[0].Position;
            Assert.That(match.QueueHeroCombatReposition(0, 0, start), Is.False);
            var enemy = store[9]; enemy.Position = enemy.Destination = new Position(start.X + 6000, start.Z); store[9] = enemy;
            Assert.That(match.QueueHeroCombatReposition(0, 0, new Position(start.X + 8000, start.Z)), Is.False);
            Assert.That(match.QueueHeroCombatReposition(0, 0, start), Is.True);
            Assert.That(match.QueueTacticalGround(0, new[] { 0 }, TacticalOrderMode.StandGround, start), Is.True);
            match.Step();
            Assert.That(match.QueueHeroCombatReposition(0, 0, start), Is.False);
        }

        /// <summary>A slain explicit target is retired and a complete hero roster starts reforming.</summary>
        [Test]
        public void HeroReformsAfterTargetDies()
        {
            var movement = new ContactFixture { Distance = 500, Enabled = false };
            var store = new ManagedUnitStore();
            using var match = new Match(classicRules: true, movement: movement, unitStore: store);
            match.QueueHeroAttach(0, 0, new[] { 1, 2 });
            match.Step();
            UnitState target = store[9]; target.Health = 1; store[9] = target;
            // Keep this a single-target recovery fixture: Engage may legitimately
            // acquire a different visible enemy instead of reforming immediately.
            for (int i = 10; i < store.Count; i++)
            {
                UnitState other = store[i];
                if (other.Faction == 1) { other.RitualHidden = true; store[i] = other; }
            }
            match.QueueTacticalAttack(0, new[] { 0, 1, 2 }, 9, hero: 0);
            movement.Enabled = true;
            for (int i = 0; i < 40 && match.TryGetUnit(9, out _); i++) match.Step();
            movement.Enabled = false;
            Assert.That(match.TryGetUnit(9, out _), Is.False);
            for (int i = 0; i < 20; i++) match.Step();
            Assert.That(match.HeroCommander(0, 1), Is.EqualTo(0));
            Assert.That(match.UnitAt(1).TargetId, Is.EqualTo(-1));
            Assert.That(match.UnitAt(1).Destination, Is.Not.EqualTo(match.UnitAt(2).Destination));
        }

        /// <summary>Advance considers the native maxattack value, not just visual class or weapon implementation.</summary>
        [TestCase(ClassicUnitClass.Peasant, false)]
        [TestCase(ClassicUnitClass.Wagon, false)]
        [TestCase(ClassicUnitClass.GSwordsman, true)]
        [TestCase(ClassicUnitClass.GDruid, true)]
        public void AdvanceUsesNativeAttackValue(ClassicUnitClass id, bool expected)
        {
            Assert.That(Match.HasNativeAttackValue(new UnitState { ClassId = id }), Is.EqualTo(expected));
        }

        /// <summary>Spatial acquisition ignores passive targets when requested by an advance.</summary>
        [Test]
        public void SpatialAdvanceFindsArmedEnemyBehindPassiveTarget()
        {
            using var store = new ManagedUnitStore();
            // The grid works on authoritative field slots, not the presentation's archetype.
            store.Add(new UnitState { Id = 0, Faction = 0, Health = 100, ClassId = ClassicUnitClass.Hero, Position = default });
            store.Add(new UnitState { Id = 1, Faction = 1, Health = 100, ClassId = ClassicUnitClass.Peasant, Position = new Position(100, 0) });
            store.Add(new UnitState { Id = 2, Faction = 1, Health = 100, ClassId = ClassicUnitClass.GSwordsman, Position = new Position(300, 0) });
            var spatial = new SpatialGrid(3, WorldLayout.Prototype);
            spatial.Rebuild(store);
            Assert.That(spatial.FindEnemy(store, store[0], 1000), Is.EqualTo(1));
            Assert.That(spatial.FindEnemy(store, store[0], 1000, combatOnly: true), Is.EqualTo(2));
        }

        /// <summary>A patrol visits its destination and returns to the original location repeatedly.</summary>
        [Test]
        public void PatrolReturnsToOrigin()
        {
            using var match = new Match(classicRules: true);
            Position start = match.UnitAt(1).Position;
            Position end = new Position(start.X + 500, start.Z);
            match.QueueTacticalGround(0, new[] { 1 }, TacticalOrderMode.Patrol, end);
            int endpoints = 0, origins = 0;
            for (int i = 0; i < 40; i++)
            {
                match.Step();
                if (match.UnitAt(1).Position.Equals(end)) endpoints++;
                if (match.UnitAt(1).Position.Equals(start)) origins++;
            }
            Assert.That(endpoints, Is.GreaterThanOrEqualTo(2));
            Assert.That(origins, Is.GreaterThanOrEqualTo(2));
            Assert.That(match.GetTacticalMode(0, 1), Is.EqualTo(TacticalOrderMode.Patrol));
        }

        /// <summary>An idle hero reacts to a visible attacker beyond immediate melee range.</summary>
        [Test]
        public void IdleHeroRespondsToRecordedThreat()
        {
            var store=new ManagedUnitStore();
            using var match=new Match(classicRules:true,unitStore:store);
            UnitState hero=store[0], enemy=store[9];
            hero.Position=hero.Destination=new Position(0,0);
            enemy.Position=enemy.Destination=new Position(3000,0);
            store[0]=hero; store[9]=enemy;
            typeof(Match).GetMethod("RecordHeroThreat",System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic).Invoke(match,new object[]{hero,enemy.Id});
            match.Step();
            Assert.That(match.UnitAt(0).TargetId,Is.EqualTo(enemy.Id));
            Assert.That(match.GetTacticalMode(0,hero.Id),Is.EqualTo(TacticalOrderMode.Engage));
        }

        /// <summary>Move ignores an adjacent enemy while attack-move acquires it; stand-ground never pursues beyond its anchor radius.</summary>
        [TestCase(TacticalOrderMode.Move, 500, false)]
        [TestCase(TacticalOrderMode.AttackMove, 4000, true)]
        [TestCase(TacticalOrderMode.Patrol, 4000, true)]
        [TestCase(TacticalOrderMode.StandGround, 4000, false)]
        public void DistinctCombatPolicies(TacticalOrderMode mode, int enemyDistance, bool pursues)
        {
            var movement = new ContactFixture { Distance = enemyDistance };
            using var match = new Match(classicRules: true, movement: movement);
            Position start = match.UnitAt(1).Position;
            Position goal = mode == TacticalOrderMode.StandGround ? start : new Position(start.X + 5000, start.Z);
            match.QueueTacticalGround(0, new[] { 1 }, mode, goal);
            for (int i = 0; i < 6; i++) match.Step();
            UnitState unit = match.UnitAt(1);
            Assert.That(unit.TargetId >= 0, Is.EqualTo(pursues));
            if (mode == TacticalOrderMode.Move) Assert.That(unit.AttackWindup, Is.Zero);
            if (mode == TacticalOrderMode.StandGround) Assert.That(unit.Position, Is.EqualTo(start));
        }

        /// <summary>Stand-ground permits a strike within weapon range without changing the order destination.</summary>
        [Test]
        public void StandGroundAttacksWithoutChase()
        {
            var movement = new ContactFixture { Distance = 500 };
            using var match = new Match(classicRules: true, movement: movement);
            Position start = match.UnitAt(1).Position;
            match.QueueTacticalGround(0, new[] { 1 }, TacticalOrderMode.StandGround, start);
            match.Step();
            Assert.That(match.UnitAt(1).AttackWindup, Is.GreaterThan(0));
            Assert.That(match.UnitAt(1).Position, Is.EqualTo(start));
            Assert.That(match.UnitAt(1).Destination, Is.EqualTo(start));
        }

        /// <summary>Melee guards pursue within the native 120-unit radius, then return to the original slot.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void MeleeGuardPursuesLocallyAndReturns(bool spatial)
        {
            var movement = new ContactFixture { Distance = 2200 };
            using var match = new Match(classicRules: true, movement: movement, useSpatialGrid: spatial);
            Position anchor = match.UnitAt(1).Position;
            Assert.That(match.QueueTacticalGround(0, new[] { 1 }, TacticalOrderMode.StandGround, anchor), Is.True);
            match.Step();
            Assert.That(match.UnitAt(1).TargetId, Is.EqualTo(9));
            match.Step();
            Assert.That(match.UnitAt(1).Position, Is.Not.EqualTo(anchor));
            Assert.That(match.UnitAt(1).TacticalDestination, Is.EqualTo(anchor));
            movement.Distance = 6000;
            for (int i = 0; i < 30; i++) match.Step();
            Assert.That(match.UnitAt(1).TargetId, Is.EqualTo(-1));
            Assert.That(match.UnitAt(1).Position, Is.EqualTo(anchor));
            Assert.That(match.GetTacticalMode(0, 1), Is.EqualTo(TacticalOrderMode.StandGround));
        }

        /// <summary>Ranged guards fire without entering melee pursuit.</summary>
        [Test]
        public void RangedGuardDoesNotLeaveItsAnchor()
        {
            var movement = new ContactFixture { Distance = 4000 };
            var store = new ManagedUnitStore();
            using var match = new Match(classicRules: true, movement: movement, unitStore: store);
            UnitState archer = store[1]; archer.ClassId = ClassicUnitClass.GArcher; archer.Kind = UnitKind.Archer; archer.Health = 140; store[1] = archer;
            Assert.That(match.QueueTacticalGround(0, new[] { 1 }, TacticalOrderMode.StandGround, archer.Position), Is.True);
            match.Step();
            Assert.That(store[1].AttackWindup, Is.GreaterThan(0));
            for (int i = 0; i < 20; i++) match.Step();
            Assert.That(store[1].Position, Is.EqualTo(archer.Position));
            Assert.That(store[1].TargetId, Is.EqualTo(-1));
        }

        /// <summary>A stationary mage heals a nearby ally at the action moment without taking a movement order.</summary>
        [Test]
        public void StationaryMageHealsWithoutChasing()
        {
            var store = new ManagedUnitStore();
            using var match = new Match(classicRules: true, unitStore: store);
            UnitState mage = store[1]; mage.ClassId = ClassicUnitClass.GDruid; mage.Kind = UnitKind.Archer; mage.Health = 120; store[1] = mage;
            UnitState patient = store[2]; patient.Health -= 60; store[2] = patient;
            Assert.That(match.QueueTacticalGround(0, new[] { 1 }, TacticalOrderMode.StandGround, mage.Position), Is.True);
            for (int i = 0; i < 33; i++) match.Step();
            Assert.That(store[2].Health, Is.EqualTo(patient.Health));
            match.Step();
            Assert.That(store[2].Health, Is.GreaterThan(patient.Health));
            int afterFirst = store[2].Health;
            for (int i = 0; i < Match.HealPeriod - 1; i++) match.Step();
            Assert.That(store[2].Health, Is.EqualTo(afterFirst));
            match.Step();
            Assert.That(store[2].Health, Is.GreaterThan(afterFirst));
            Assert.That(store[1].Position, Is.EqualTo(mage.Position));
            Assert.That(store[1].Destination, Is.EqualTo(mage.Position));
            Assert.That(match.GetTacticalMode(0, 1), Is.EqualTo(TacticalOrderMode.StandGround));
        }

        /// <summary>A replacement order cancels stationary healing before its action moment.</summary>
        [Test]
        public void StationaryHealIsCancelledByMove()
        {
            var store = new ManagedUnitStore();
            using var match = new Match(classicRules: true, unitStore: store);
            UnitState mage = store[1]; mage.ClassId = ClassicUnitClass.GDruid; mage.Kind = UnitKind.Archer; mage.Health = 120; store[1] = mage;
            UnitState patient = store[2]; patient.Health -= 60; store[2] = patient;
            match.QueueTacticalGround(0, new[] { 1 }, TacticalOrderMode.StandGround, mage.Position);
            for (int i = 0; i < 20; i++) match.Step();
            Assert.That(match.IsHealing(0, 1), Is.True);
            match.QueueMove(0, 1, new Position(mage.Position.X + 6000, mage.Position.Z));
            for (int i = 0; i < 25; i++) match.Step();
            Assert.That(store[2].Health, Is.EqualTo(patient.Health));
            Assert.That(match.IsHealing(0, 1), Is.False);
        }

        /// <summary>One newer independent order leaves other members of the old plan and their pending steps intact.</summary>
        [Test]
        public void PartialOverridePreservesOtherParticipants()
        {
            using var match = new Match(classicRules: true);
            Position start = match.UnitAt(1).Position;
            Position end = new Position(start.X + 6000, start.Z);
            match.QueueTacticalGround(0, new[] { 1, 2 }, TacticalOrderMode.Move, end);
            match.QueueTacticalGround(0, new[] { 1, 2 }, TacticalOrderMode.Move, start, true);
            match.Step();
            match.QueueMove(0, 1, start);
            match.Step();
            Assert.That(match.PendingTacticalOrders(0, 1), Is.Zero);
            Assert.That(match.PendingTacticalOrders(0, 2), Is.EqualTo(1));
        }

        /// <summary>Newly attached soldiers receive an assembly goal and independent commands remain respected.</summary>
        [Test]
        public void IdleAttachAssemblesAndRespectsOverride()
        {
            using var match = new Match(classicRules: true);
            Position start = match.UnitAt(1).Position;
            match.QueueHeroAttach(0, 0, new[] { 1 });
            for (int i = 0; i < 6; i++) match.Step();
            Assert.That(match.UnitAt(1).Destination, Is.Not.EqualTo(start));
            match.QueueMove(0, 1, start);
            for (int i = 0; i < 20; i++) match.Step();
            Assert.That(match.UnitAt(1).Destination, Is.EqualTo(start));
            Assert.That(match.HeroCommander(0, 1), Is.EqualTo(0));
        }

        /// <summary>Distant friendly soldiers approach a shared location, then practice without lethal damage.</summary>
        [Test]
        public void DistantTrainingPartnersApproach()
        {
            using var match = new Match(classicRules: true);
            Assert.That(match.UnitAt(1).Position.DistanceSquared(match.UnitAt(7).Position), Is.GreaterThan((long)Match.TrainingRange * Match.TrainingRange));
            match.QueueTraining(0, new[] { 1, 7 });
            match.Step();
            Assert.That(match.UnitAt(1).TrainingPartnerId, Is.EqualTo(7));
            Assert.That(match.UnitAt(1).Experience, Is.Zero);
            for (int i = 0; i < 60; i++) match.Step();
            Assert.That(match.UnitAt(1).Experience, Is.GreaterThan(0));
            Assert.That(match.UnitAt(7).Experience, Is.GreaterThan(0));
        }

        /// <summary>Reject foreign identities, unsupported modes and friendly targets without changing a plan.</summary>
        [Test]
        public void InvalidCommandsDoNotEnqueue()
        {
            using var match = new Match(classicRules: true);
            Position start = match.UnitAt(1).Position;
            Assert.That(match.QueueTacticalGround(0, new[] { 9 }, TacticalOrderMode.Move, start), Is.False);
            Assert.That(match.QueueTacticalGround(0, new[] { 1 }, TacticalOrderMode.AttackTarget, start), Is.False);
            Assert.That(match.QueueTacticalAttack(0, new[] { 1 }, 2), Is.False);
            Assert.That(match.QueueTacticalAttack(-1, new[] { 1 }, 9), Is.False);
        }

        /// <summary>A concealed guard drops its committed strike without revealing itself.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void ConcealedGuardDoesNotCommitAttack(bool spatial)
        {
            var movement = new ContactFixture { Distance = 500 };
            var store = new ManagedUnitStore();
            using var match = new Match(classicRules:true, movement:movement, unitStore:store, useSpatialGrid:spatial);
            var anchor = store[1].Position;
            Assert.That(match.QueueTacticalGround(0,new[]{1},TacticalOrderMode.StandGround,anchor),Is.True);
            match.Step();
            Assert.That(store[1].AttackWindup,Is.GreaterThan(0));
            var guard = store[1]; guard.RitualHidden = true; store[1] = guard;
            match.Step();
            Assert.That(store[1].RitualHidden,Is.True);
            Assert.That(store[1].AttackWindup,Is.Zero);
            Assert.That(store[1].PendingAttackTarget,Is.EqualTo(-1));
            Assert.That(store[1].TargetId,Is.EqualTo(-1));
            Assert.That(store[1].Destination,Is.EqualTo(anchor));
        }

        /// <summary>Ordinary explicit attack can engage a nearby replacement, but a queued order takes precedence.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void OrdinaryAttackRespectsQueuedOrderOnTargetLoss(bool queued)
        {
            var movement = new ContactFixture { Distance = 3500 };
            var store = new ManagedUnitStore();
            using var match = new Match(classicRules:true,movement:movement,unitStore:store);
            int original = store[10].Id;
            Assert.That(match.QueueTacticalAttack(0,new[]{1},original),Is.True);
            var waypoint = new Position(store[1].Position.X-3000,store[1].Position.Z);
            if (queued) Assert.That(match.QueueTacticalGround(0,new[]{1},TacticalOrderMode.Move,waypoint,true),Is.True);
            match.Step();
            var hidden = store[10]; hidden.RitualHidden = true; store[10] = hidden;
            match.Step();
            Assert.That(store[1].TargetId,Is.EqualTo(queued ? -1 : store[9].Id));
            if (queued) Assert.That(store[1].Destination,Is.EqualTo(waypoint));
        }

        /// <summary>Nearby armed enemies interrupt practice before any experience is awarded.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void TrainingStopsWhenEnemyApproaches(bool spatial)
        {
            var movement = new ContactFixture { Distance = 3500 };
            var store = new ManagedUnitStore();
            using var match = new Match(classicRules:true,movement:movement,unitStore:store,useSpatialGrid:spatial);
            match.QueueTraining(0,new[]{1,2});
            match.Step();
            Assert.That(store[1].TrainingPartnerId,Is.EqualTo(-1));
            Assert.That(store[2].TrainingPartnerId,Is.EqualTo(-1));
            Assert.That(store[1].Experience,Is.Zero);
            Assert.That(store[2].Experience,Is.Zero);
        }

        /// <summary>Passive attack commands approach a visible hostile without assigning a combat target.</summary>
        [TestCase(ClassicUnitClass.GDruid)]
        [TestCase(ClassicUnitClass.RPriest)]
        [TestCase(ClassicUnitClass.Peasant)]
        [TestCase(ClassicUnitClass.Wagon)]
        public void PassiveAttackApproachesWithoutWeapon(ClassicUnitClass kind)
        {
            var movement = new ContactFixture { Distance = 1000 };
            var store = new ManagedUnitStore();
            using var match = new Match(classicRules:true,movement:movement,unitStore:store);
            var member = store[1]; member.ClassId = kind; member.Health = ClassicUnitCatalog.Get(kind).Health; store[1] = member;
            Assert.That(match.QueueTacticalAttack(0,new[]{1},store[9].Id),Is.True);
            match.Step();
            Assert.That(store[1].TargetId,Is.EqualTo(-1));
            Assert.That(store[1].AttackWindup,Is.Zero);
            Assert.That(store[1].PendingAttackTarget,Is.EqualTo(-1));
            Assert.That(store[1].TacticalMode,Is.Not.EqualTo(TacticalOrderMode.AttackTarget));
        }

        private sealed class ContactFixture : IMovementBackend
        {
            public int Distance;
            public bool Enabled = true;
            /// <summary>Place an opponent at a stable relative position while preserving authoritative chunk bookkeeping.</summary>
            public void Execute(MovementInput[] input, Position[] output, int count)
            {
                for (int i = 0; i < count; i++) output[i] = MovementKernel.Advance(input[i]);
                if (Enabled && count > 9) output[9] = new Position(output[1].X + Distance, output[1].Z);
            }
            public void Dispose() { }
        }
    }
}
