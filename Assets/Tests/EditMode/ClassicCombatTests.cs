using System;
using System.Collections.Generic;
using NUnit.Framework;
using Aoc.Simulation;

namespace Aoc.Tests
{
    public sealed class ClassicCombatTests
    {
        /// <summary>Displayed equipment stats match the actual maximum-damage strike and typed defenses.</summary>
        [Test]
        public void EquippedStatsMatchCombatBand()
        {
            var attacker = new UnitState { ClassId=ClassicUnitClass.Hero, ItemAttack=3, ItemMaxAttack=5, ItemSlash=2, ItemPierce=4 };
            var defender = new UnitState { ClassId=ClassicUnitClass.GSwordsman };
            var stats = ClassicCombat.EquippedStats(attacker);
            Assert.That(stats.MinAttack,Is.EqualTo(13));
            Assert.That(stats.MaxAttack,Is.EqualTo(48));
            Assert.That(stats.SlashDefense,Is.EqualTo(22));
            Assert.That(stats.PierceDefense,Is.EqualTo(24));
            Assert.That(ClassicCombat.EquippedDamage(attacker,defender,1,1,true),Is.EqualTo(stats.MaxAttack));
        }

        [Test]
        public void ReferenceCatalogContainsAllKnownClasses()
        {
            Assert.That(ClassicUnitCatalog.Count, Is.EqualTo(30));
            for (int i = 1; i <= ClassicUnitCatalog.Count; i++)
            {
                var d = ClassicUnitCatalog.Get((ClassicUnitClass)i);
                Assert.That((int)d.Id, Is.EqualTo(i));
                Assert.That(d.Health, Is.GreaterThan(0));
                Assert.That(d.MaxAttack, Is.GreaterThanOrEqualTo(d.MinAttack));
            }
            Assert.That(ClassicUnitCatalog.Get(ClassicUnitClass.Hero).MaxArmy, Is.EqualTo(50));
            Assert.That(ClassicUnitCatalog.Get(ClassicUnitClass.Wagon).Gold, Is.EqualTo(-1));
        }

        [TestCase(Civilization.Gaul, ClassicUnitClass.GSwordsman, ClassicUnitClass.RHastatus)]
        [TestCase(Civilization.Roman, ClassicUnitClass.RHastatus, ClassicUnitClass.GSwordsman)]
        public void RosterUsesOnlyItsNation(Civilization nation, ClassicUnitClass first, ClassicUnitClass foreign)
        {
            var unique = new HashSet<ClassicUnitClass>();
            for (int i = 0; i < ClassicUnitCatalog.PlayableRosterSize; i++)
            {
                var id = ClassicUnitCatalog.RosterAt(nation, i);
                Assert.That(unique.Add(id), Is.True);
                Assert.That(ClassicUnitCatalog.CanRecruit(nation, id), Is.True);
            }
            Assert.That(unique.Count, Is.EqualTo(9));
            Assert.That(ClassicUnitCatalog.DefaultClass(nation, UnitKind.Infantry), Is.EqualTo(first));
            Assert.That(ClassicUnitCatalog.CanRecruit(nation, foreign), Is.False);
            Assert.That(ClassicUnitCatalog.CanRecruit(nation, ClassicUnitClass.ShipL), Is.False);
            Assert.That(ClassicUnitCatalog.CanRecruit(nation, ClassicUnitClass.TeutonWolf), Is.False);
        }

        [TestCase(ClassicUnitClass.GSwordsman, 250, 6, 16, 2, 12, 100)]
        [TestCase(ClassicUnitClass.RHastatus, 220, 8, 20, 32, 0, 75)]
        [TestCase(ClassicUnitClass.RScout, 360, 6, 18, 0, 10, 250)]
        public void ReferenceValuesAndProvisionalSpeed(ClassicUnitClass id, int health, int min, int max, int slash, int pierce, int speed)
        {
            var d = ClassicUnitCatalog.Get(id);
            Assert.That(d.Health, Is.EqualTo(health));
            Assert.That(d.MinAttack, Is.EqualTo(min));
            Assert.That(d.MaxAttack, Is.EqualTo(max));
            Assert.That(d.SlashDefense, Is.EqualTo(slash));
            Assert.That(d.PierceDefense, Is.EqualTo(pierce));
            Assert.That(ClassicUnitCatalog.Spec(id).Speed, Is.EqualTo(speed));
        }

        [Test]
        public void AttackDamageIsTypedAndDeterministic()
        {
            for (int tick = 0; tick < 500; tick++)
            {
                int slash = ClassicCombat.Damage(ClassicUnitClass.GSwordsman, ClassicUnitClass.RHastatus, 1, 2, tick);
                int pierce = ClassicCombat.Damage(ClassicUnitClass.GArcher, ClassicUnitClass.RHastatus, 1, 2, tick);
                Assert.That(slash, Is.EqualTo(6));
                Assert.That(pierce, Is.EqualTo(16));
                Assert.That(pierce, Is.EqualTo(ClassicCombat.Damage(ClassicUnitClass.GArcher, ClassicUnitClass.RHastatus, 1, 2, tick)));
            }
        }

        [Test]
        public void ReligiousAndUnsupportedClassesDoNotDirectlyAttack()
        {
            Assert.That(ClassicCombat.CanAttack(ClassicUnitClass.GDruid), Is.False);
            Assert.That(ClassicCombat.CanAttack(ClassicUnitClass.RPriest), Is.False);
            Assert.That(ClassicCombat.CanAttack(ClassicUnitClass.Catapult), Is.False);
            Assert.That(ClassicCombat.Damage(ClassicUnitClass.GDruid, ClassicUnitClass.RHastatus, 1, 2, 100), Is.Zero);
        }

        [TestCase(ClassicUnitClass.GArcher, 20, 16)]
        [TestCase(ClassicUnitClass.RPrinciple, 17, 5)]
        [TestCase(ClassicUnitClass.Hero, 18, 8)]
        [TestCase(ClassicUnitClass.Wolf, 14, 13)]
        public void AttackTimingUsesReferenceClip(ClassicUnitClass id, int period, int action)
        {
            Assert.That(ClassicCombat.PeriodFor(id), Is.EqualTo(period));
            Assert.That(ClassicCombat.ActionFor(id), Is.EqualTo(action));
        }

        [TestCase(ClassicUnitClass.GDruid, 12)]
        [TestCase(ClassicUnitClass.RPriest, 6)]
        public void MageLearnsAtActionMomentWithoutTakingTeacherExperience(ClassicUnitClass id, int actionTicks)
        {
            var store = new ManagedUnitStore();
            using var match = new Match(classicRules: true, unitStore: store);
            var teacher = store[0]; teacher.Experience = 3; store[0] = teacher;
            var learner = store[1]; learner.ClassId = id; learner.Health = ClassicUnitCatalog.Get(id).Health;
            learner.Position = learner.Destination = teacher.Position; store[1] = learner;
            Assert.That(match.QueueLearn(0, learner.Id, teacher.Id), Is.True);
            match.Step();
            Assert.That(match.TryGetMageVisualAction(0,learner.Id,out bool teaching,out int elapsed,out Position target),Is.True);
            Assert.That(teaching,Is.True);
            Assert.That(elapsed,Is.Zero);
            Assert.That(target,Is.EqualTo(teacher.Position));
            for (int i = 1; i < actionTicks; i++) match.Step();
            Assert.That(store[1].Experience, Is.Zero);
            match.Step();
            Assert.That(store[1].Experience, Is.EqualTo(1));
            Assert.That(store[0].Experience, Is.EqualTo(3));
            match.QueueMove(0, learner.Id, learner.Position);
            match.Step();
            Assert.That(match.IsLearning(0, learner.Id), Is.False);
            Assert.That(match.TryGetMageVisualAction(0,learner.Id,out _,out _,out _),Is.False);
        }

        [Test]
        public void LegacyMatchRemainsUnchanged()
        {
            using var match = Match.CreateBenchmark(2);
            var u = match.UnitAt(0);
            Assert.That(u.ClassId, Is.EqualTo(ClassicUnitClass.Legacy));
            Assert.That(u.Health, Is.EqualTo(Balance.Get(u.Kind).Health));
        }

        [Test]
        public void ClassicRecruitmentUsesExactClassAndGold()
        {
            using var match = new Match(classicRules: true);
            int before = match.UnitCount;
            Stock stock = match.GetStock(0);
            match.QueueRecruit(0, ClassicUnitClass.GAxeman);
            match.QueueRecruit(0, ClassicUnitClass.RGladiator);
            match.QueueRecruit(0, ClassicUnitClass.ShipL);
            match.QueueRecruit(0, 1, ClassicUnitClass.Hero); // Rival fortress cannot recruit for this faction.
            match.Step();
            Assert.That(match.UnitCount, Is.EqualTo(before + 1));
            var u = match.UnitAt(match.UnitCount - 1);
            Assert.That(u.ClassId, Is.EqualTo(ClassicUnitClass.GAxeman));
            Assert.That(u.Health, Is.EqualTo(220));
            Assert.That(match.GetStock(0).Gold, Is.EqualTo(stock.Gold - 150));
            Assert.That(match.GetStock(0).Food, Is.EqualTo(stock.Food));
        }

        [Test]
        public void AttackCommitsBeforeClassSpecificAction()
        {
            var store = new ManagedUnitStore();
            using var match = Match.CreateBenchmark(2, classicRules: true, unitStore: store);
            // Use an opponent without first-strike immunity to isolate damage timing.
            var opponent = store[1]; opponent.ClassId = ClassicUnitClass.RGladiator; opponent.Health = 300; store[1] = opponent;
            AdvanceToWindup(match);
            int a = match.UnitAt(0).Health, b = match.UnitAt(1).Health;
            int early = ClassicCombat.ActionFor(ClassicUnitClass.RGladiator);
            int late = ClassicCombat.ActionFor(ClassicUnitClass.GSwordsman);
            for (int i = 1; i < early; i++) match.Step();
            Assert.That(match.UnitAt(0).Health, Is.EqualTo(a));
            Assert.That(match.UnitAt(1).Health, Is.EqualTo(b));
            match.Step();
            Assert.That(match.UnitAt(0).Health, Is.LessThan(a));
            Assert.That(match.UnitAt(1).Health, Is.EqualTo(b));
            for (int i = early; i < late; i++) match.Step();
            Assert.That(match.UnitAt(1).Health, Is.LessThan(b));
        }

        /// <summary>A committed action can hit a normally moving target, but cannot follow an arbitrary relocation.</summary>
        [Test]
        public void CommittedStrikeAllowsBoundedTargetTravel()
        {
            using var match = Match.CreateBenchmark(2,classicRules:true);
            var attacker = match.UnitAt(0); attacker.Position = new Position(0,0);
            var target = match.UnitAt(1);
            int range = match.GetUnitSpec(attacker).Range;
            int travel = match.GetUnitSpec(target).Speed * ClassicCombat.ActionFor(attacker.ClassId);
            Assert.That(travel,Is.GreaterThan(0));
            target.Position = new Position(range+travel,0);
            Assert.That(match.WithinCommittedStrikeReach(attacker,target,range),Is.True);
            target.Position = new Position(range+travel+1,0);
            Assert.That(match.WithinCommittedStrikeReach(attacker,target,range),Is.False);
        }

        [Test]
        public void NewMoveCancelsPendingHitWithoutResettingRecovery()
        {
            using var match = Match.CreateBenchmark(2, classicRules: true);
            AdvanceToWindup(match);
            var a = match.UnitAt(0); var b = match.UnitAt(1);
            match.QueueMove(a.Faction, a.Id, a.Position);
            match.QueueMove(b.Faction, b.Id, b.Position);
            for (int i = 0; i < ClassicCombat.ActionTicks; i++) match.Step();
            Assert.That(match.UnitAt(0).Health, Is.EqualTo(a.Health));
            Assert.That(match.UnitAt(1).Health, Is.EqualTo(b.Health));
            Assert.That(match.UnitAt(0).AttackWindup, Is.Zero);
            Assert.That(match.UnitAt(0).Cooldown, Is.GreaterThan(0));
        }

        /// <summary>Only source-declared bow and battleship classes produce arrow visuals.</summary>
        [TestCase(ClassicUnitClass.GArcher,true,ClassicArrowKind.Arrow)]
        [TestCase(ClassicUnitClass.RArcher,true,ClassicArrowKind.Arrow)]
        [TestCase(ClassicUnitClass.TeutonArcher,true,ClassicArrowKind.Arrow)]
        [TestCase(ClassicUnitClass.ShipL,true,ClassicArrowKind.FireArrow)]
        [TestCase(ClassicUnitClass.ShipS,false,ClassicArrowKind.Arrow)]
        [TestCase(ClassicUnitClass.GDruid,false,ClassicArrowKind.Arrow)]
        [TestCase(ClassicUnitClass.GSpearman,false,ClassicArrowKind.Arrow)]
        [TestCase(ClassicUnitClass.Catapult,false,ClassicArrowKind.Arrow)]
        public void SourceProjectileClassMapping(ClassicUnitClass unit,bool expected,ClassicArrowKind expectedKind)
        {
            Assert.That(Match.TryArrowKind(unit,out var kind),Is.EqualTo(expected));
            Assert.That(kind,Is.EqualTo(expectedKind));
        }

        /// <summary>Source Ranged building projectiles inherit Fire_Arrow without altering unit-target shots.</summary>
        [TestCase(ClassicUnitClass.GArcher,true)]
        [TestCase(ClassicUnitClass.RArcher,true)]
        [TestCase(ClassicUnitClass.TeutonArcher,true)]
        [TestCase(ClassicUnitClass.ShipL,true)]
        [TestCase(ClassicUnitClass.GSpearman,false)]
        public void SourceBuildingProjectileClass(ClassicUnitClass unit,bool expected)
        {
            Assert.That(Match.TryBuildingArrowKind(unit,out var kind),Is.EqualTo(expected));
            if (expected) Assert.That(kind,Is.EqualTo(ClassicArrowKind.FireArrow));
        }

        /// <summary>Cosmetic variant selection and source clip lengths do not depend on the simulation RNG.</summary>
        [Test]
        public void ArrowPresentationVariantAndDuration()
        {
            var variants = new System.Collections.Generic.HashSet<int>();
            for (int tick=0;tick<100;tick++)
            {
                var shot = new ClassicArrowVisual(new Position(100,200),new Position(300,400),tick);
                int variant = Match.ArrowPresentationVariant(shot);
                variants.Add(variant);
                Assert.That(Match.ArrowPresentationVariant(shot),Is.EqualTo(variant));
                Assert.That(variant,Is.InRange(0,2));
            }
            Assert.That(variants.Count,Is.EqualTo(3));
            var fire = new ClassicArrowVisual(new Position(0,0),new Position(100,100),0,ClassicArrowKind.FireArrow);
            Assert.That(Match.ArrowPresentationVariant(fire),Is.EqualTo(3));
            Assert.That(Match.ArrowPresentationTicks(fire.Kind),Is.EqualTo(11));
            Assert.That(Match.ArrowPresentationTicks(ClassicArrowKind.Arrow),Is.EqualTo(10));
        }

        /// <summary>Bound presentation history under a dense burst, then expire it without gameplay effects.</summary>
        [Test]
        public void WorldEffectHistoryIsBoundedAndOptional()
        {
            using var match = Match.CreateBenchmark(2,classicRules:true);
            var position = match.UnitAt(0).Position;
            match.RecordWorldEffect(position,ClassicWorldEffectKind.Heal);
            Assert.That(match.WorldEffectCount,Is.Zero);
            match.SetWorldEffectPresentation(true);
            for (int i=0;i<Match.WorldEffectCapacity+11;i++)
                match.RecordWorldEffect(new Position(position.X+i,position.Z),ClassicWorldEffectKind.Heal);
            Assert.That(match.WorldEffectCount,Is.EqualTo(Match.WorldEffectCapacity));
            Assert.That(match.WorldEffectDropped,Is.EqualTo(11));
            Assert.That(match.WorldEffectAt(0).Position.X,Is.EqualTo(position.X+11));
            Assert.Throws<System.ArgumentOutOfRangeException>(()=>match.WorldEffectAt(-1));
            match.SetWorldEffectPresentation(false);
            Assert.That(match.WorldEffectCount,Is.Zero);
            Assert.That(match.WorldEffectDropped,Is.Zero);
            match.SetWorldEffectPresentation(true);
            match.RecordWorldEffect(position,ClassicWorldEffectKind.Teach);
            Assert.That(match.WorldEffectAt(0).Kind,Is.EqualTo(ClassicWorldEffectKind.Teach));
            for (int i=0;i<Match.WorldEffectRetentionTicks;i++) match.Step();
            Assert.That(match.WorldEffectCount,Is.Zero);
        }

        /// <summary>Cosmetic arrow recording must never alter authoritative damage, movement or recovery.</summary>
        [Test]
        public void ArrowPresentationDoesNotChangeCombat()
        {
            var visualStore = new ManagedUnitStore();
            var plainStore = new ManagedUnitStore();
            using var visual = Match.CreateBenchmark(2,classicRules: true,unitStore: visualStore);
            using var plain = Match.CreateBenchmark(2,classicRules: true,unitStore: plainStore);
            foreach (var store in new[] { visualStore, plainStore })
            {
                var archer = store[0]; archer.ClassId = ClassicUnitClass.GArcher;
                archer.Kind = UnitKind.Archer; archer.Health = 140; store[0] = archer;
                var target = store[1]; target.ClassId = ClassicUnitClass.RGladiator;
                target.Health = 300; store[1] = target;
            }
            visual.SetArrowPresentation(true);
            bool observed = false;
            for (int tick = 0; tick < 160; tick++)
            {
                visual.Step(); plain.Step();
                Assert.That(plain.ArrowVisualCount, Is.Zero);
                Assert.That(visual.UnitCount, Is.EqualTo(plain.UnitCount));
                for (int i = 0; i < plain.UnitCount; i++)
                {
                    Assert.That(visual.UnitAt(i).Id, Is.EqualTo(plain.UnitAt(i).Id));
                    Assert.That(visual.UnitAt(i).Health, Is.EqualTo(plain.UnitAt(i).Health));
                    Assert.That(visual.UnitAt(i).Position, Is.EqualTo(plain.UnitAt(i).Position));
                    Assert.That(visual.UnitAt(i).Cooldown, Is.EqualTo(plain.UnitAt(i).Cooldown));
                }
                observed |= visual.ArrowVisualCount > 0;
                for (int i = 0; i < visual.ArrowVisualCount; i++)
                {
                    Assert.That(visual.Tick-visual.ArrowVisualAt(i).Tick, Is.InRange(0,Match.ArrowVisualDurationTicks-1));
                    Assert.That(visual.ArrowVisualAt(i).Kind,Is.EqualTo(ClassicArrowKind.Arrow));
                }
            }
            Assert.That(observed, Is.True);
            visual.SetArrowPresentation(false);
            Assert.That(visual.ArrowVisualCount, Is.Zero);
        }

        /// <summary>Retain only previously seen deaths across fog loss and expire them at the original deadline.</summary>
        [Test]
        public void ObservedCasualtySurvivesFogLossWithoutRecordingUnseenDeaths()
        {
            using var match = new Match(classicRules:true,fogOfWar:true);
            using var empty = new ManagedUnitStore();
            var sites = new List<SettlementState>();
            for (int i=0;i<match.SettlementCount;i++)
            {
                var site = match.SettlementAt(i); site.Owner = -1; sites.Add(site);
            }
            var point = new Position(0,0);
            var sight = new[] { new ScoutSight { Owner=0,Center=point,EndTick=100 } };
            var record = typeof(Match).GetMethod("RecordUnitCasualtyVisual",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            var tick = typeof(Match).GetProperty("Tick").GetSetMethod(true);
            var events = new List<Match.UnitCasualtyVisual>();
            var victim = new UnitState { Id=100000,Faction=1,ClassId=ClassicUnitClass.RGladiator,Position=point,Health=0 };
            match.SetUnitCasualtyPresentation(true);
            match.Fog.Refresh(empty,sites,temporarySight:sight);
            Assert.That(match.Fog.At(0,point),Is.EqualTo(FogState.Visible));
            record.Invoke(match,new object[]{victim});
            var concealed = victim; concealed.Id += 2; concealed.RitualHidden = true;
            record.Invoke(match,new object[]{concealed});
            match.Fog.Refresh(empty,sites);
            Assert.That(match.Fog.At(0,point),Is.EqualTo(FogState.Remembered));
            var unseen = victim; unseen.Id++;
            record.Invoke(match,new object[]{unseen});
            match.CopyUnitCasualtyVisuals(-1,events);
            Assert.That(events,Is.Empty);
            match.CopyObservedUnitCasualtyVisuals(-1,events);
            Assert.That(events.Count,Is.EqualTo(1));
            Assert.That(events[0].Unit.Id,Is.EqualTo(victim.Id));
            match.Fog.Refresh(empty,sites,temporarySight:sight);
            match.CopyUnitCasualtyVisuals(-1,events);
            Assert.That(events.Count,Is.EqualTo(1));
            Assert.That(events[0].Unit.Id,Is.EqualTo(victim.Id));
            match.CopyObservedUnitCasualtyVisuals(match.Tick,events);
            Assert.That(events,Is.Empty);
            tick.Invoke(match,new object[]{Match.UnitCasualtyRetentionTicks});
            match.CopyObservedUnitCasualtyVisuals(-1,events);
            Assert.That(events,Is.Empty);
        }

        /// <summary>Keep the newest bounded observations and report overflow without changing unit storage.</summary>
        [Test]
        public void ObservedCasualtyHistoryReportsOverflow()
        {
            using var match = Match.CreateBenchmark(2,classicRules:true);
            match.SetUnitCasualtyPresentation(true);
            var record = typeof(Match).GetMethod("RecordUnitCasualtyVisual",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            var events = new List<Match.UnitCasualtyVisual>();
            for (int i=0;i<4100;i++)
                record.Invoke(match,new object[]{new UnitState { Id=100000+i,Faction=1,Health=0,ClassId=ClassicUnitClass.RGladiator }});
            match.CopyObservedUnitCasualtyVisuals(-1,events);
            Assert.That(events.Count,Is.EqualTo(4096));
            Assert.That(events[0].Unit.Id,Is.EqualTo(100004));
            Assert.That(match.UnitCasualtyVisualDropped,Is.EqualTo(4));
            Assert.That(match.UnitCount,Is.EqualTo(2));
            match.SetUnitCasualtyPresentation(false);
            match.CopyObservedUnitCasualtyVisuals(-1,events);
            Assert.That(events,Is.Empty);
            Assert.That(match.UnitCasualtyVisualDropped,Is.Zero);
        }

        /// <summary>Actual combat retirement is observed once, independently of render cadence.</summary>
        [Test]
        public void FieldCasualtyPresentationUsesDeathTick()
        {
            var store = new ManagedUnitStore();
            using var match = Match.CreateBenchmark(2,classicRules:true,unitStore:store);
            var victim = store[1]; victim.ClassId=ClassicUnitClass.RGladiator; victim.Health=1; store[1]=victim;
            match.SetUnitCasualtyPresentation(true);
            var events = new System.Collections.Generic.List<Match.UnitCasualtyVisual>();
            for (int i=0;i<200 && match.TryGetUnit(victim.Id,out _);i++) match.Step();
            Assert.That(match.TryGetUnit(victim.Id,out _),Is.False);
            match.CopyUnitCasualtyVisuals(-1,events);
            Assert.That(events.Exists(x=>x.Unit.Id==victim.Id && x.DeathTick==match.Tick),Is.True);
            match.CopyUnitCasualtyVisuals(match.Tick,events);
            Assert.That(events,Is.Empty);
            match.SetUnitCasualtyPresentation(false);
            match.CopyUnitCasualtyVisuals(-1,events);
            Assert.That(events,Is.Empty);
        }

        [Test]
        public void ClassicGridMatchesFullScan()
        {
            using var grid = Match.CreateBenchmark(32, classicRules: true);
            using var scan = Match.CreateBenchmark(32, useSpatialGrid: false, classicRules: true);
            for (int i = 0; i < 250; i++)
            {
                grid.Step(); scan.Step();
                Assert.That(grid.UnitCount, Is.EqualTo(scan.UnitCount));
                for (int j = 0; j < grid.UnitCount; j++)
                {
                    var a = grid.UnitAt(j); var b = scan.UnitAt(j);
                    Assert.That(a.Id, Is.EqualTo(b.Id));
                    Assert.That(a.Health, Is.EqualTo(b.Health));
                    Assert.That(a.Experience, Is.EqualTo(b.Experience));
                    Assert.That(a.LastStrikeTargetId, Is.EqualTo(b.LastStrikeTargetId));
                    Assert.That(a.ConsecutiveStrikes, Is.EqualTo(b.ConsecutiveStrikes));
                    Assert.That(a.Position, Is.EqualTo(b.Position));
                    Assert.That(a.PendingAttackTarget, Is.EqualTo(b.PendingAttackTarget));
                    Assert.That(a.AttackWindup, Is.EqualTo(b.AttackWindup));
                }
            }
        }

        /// <summary>Advance a symmetric two-unit encounter to the first committed attack.</summary>
        private static void AdvanceToWindup(Match match)
        {
            for (int i = 0; i < 200; i++)
            {
                match.Step();
                if (match.UnitAt(0).AttackWindup == ClassicCombat.ActionFor(match.UnitAt(0).ClassId) &&
                    match.UnitAt(1).AttackWindup == ClassicCombat.ActionFor(match.UnitAt(1).ClassId)) return;
            }
            Assert.Fail("Both infantry units should commit an attack in their shared melee range.");
        }

        /// <summary>The native idle hero selects armed enemies; a direct player attack still permits a mule target.</summary>
        [Test]
        public void IdleHeroDoesNotAttackPassiveMuleButExplicitAttackDoes()
        {
            var store=new ManagedUnitStore();
            using var match=new Match(classicRules:true,unitStore:store);
            var hero=store[0];
            Assert.That(hero.ClassId,Is.EqualTo(ClassicUnitClass.Hero));
            int hostileSlot=-1;
            for (int i=0;i<store.Count;i++)
                if (store[i].Faction!=hero.Faction) { hostileSlot=i; break; }
            Assert.That(hostileSlot,Is.GreaterThanOrEqualTo(0));
            var mule=store[hostileSlot];
            mule.ClassId=ClassicUnitClass.Wagon; mule.Health=400;
            mule.Position=mule.Destination=new Position(hero.Position.X+100,hero.Position.Z);
            mule.TargetId=-1; mule.PendingAttackTarget=-1; mule.AttackWindup=0;
            store[hostileSlot]=mule;
            match.Step();
            Assert.That(match.TryGetUnit(hero.Id,out var idle),Is.True);
            Assert.That(idle.AttackWindup,Is.Zero);
            Assert.That(idle.TargetId,Is.EqualTo(-1));
            Assert.That(match.QueueTacticalAttack(hero.Faction,new[] { hero.Id },mule.Id),Is.True);
            match.Step();
            Assert.That(match.TryGetUnit(hero.Id,out var attacking),Is.True);
            Assert.That(attacking.PendingAttackTarget,Is.EqualTo(mule.Id));
            Assert.That(attacking.AttackWindup,Is.GreaterThan(0));
        }

    }
}
