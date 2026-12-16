using Aoc.Simulation;
using NUnit.Framework;

namespace Aoc.Tests
{
    public sealed class ClassicProgressionTests
    {
        /// <summary>XP uses the observed cumulative curve, with the documented provisional one-based indexing.</summary>
        [TestCase(1, 0)]
        [TestCase(2, 180)]
        [TestCase(4, 540)]
        [TestCase(10, 1620)]
        [TestCase(11, 1900)]
        [TestCase(12, 2280)]
        [TestCase(100, 427320)]
        public void ReferenceCurve(int level, int threshold)
        {
            Assert.That(ClassicProgression.Threshold(level), Is.EqualTo(threshold));
            Assert.That(ClassicProgression.Level(threshold), Is.EqualTo(level));
            if (level > 1) Assert.That(ClassicProgression.Level(threshold - 1), Is.EqualTo(level - 1));
        }

        /// <summary>Original target-level divisor produces a new reward at each multiple of eight.</summary>
        [TestCase(1, 1)]
        [TestCase(7, 1)]
        [TestCase(8, 2)]
        [TestCase(16, 3)]
        public void TargetLevelExperience(int level, int reward) =>
            Assert.That(ClassicProgression.KillExperience(level), Is.EqualTo(reward));

        /// <summary>Level increases preserve missing HP, distinguish heroes, and do not resurrect dead units.</summary>
        [TestCase(ClassicUnitClass.GSwordsman, 250, 5)]
        [TestCase(ClassicUnitClass.Hero, 1000, 20)]
        public void MaximumHealthAndGrant(ClassicUnitClass id, int baseHealth, int gain)
        {
            var unit = State(id, 1, baseHealth - 17);
            ClassicProgression.Grant(ref unit, ClassicProgression.Threshold(2));
            Assert.That(unit.Experience, Is.EqualTo(180));
            Assert.That(unit.Health, Is.EqualTo(baseHealth + gain - 17));
            Assert.That(ClassicProgression.MaximumHealth(id, unit.Experience), Is.EqualTo(baseHealth + gain));
            unit.Health = 0;
            ClassicProgression.Grant(ref unit, 1000);
            Assert.That(unit.Health, Is.Zero);
            Assert.That(unit.Experience, Is.EqualTo(180));
        }

        /// <summary>Cap training and maximum XP without allowing a training grant to reduce earned levels.</summary>
        [Test]
        public void BoundedExperienceAndTrainingCap()
        {
            var unit = State(ClassicUnitClass.GSwordsman, 1, 250);
            ClassicProgression.Grant(ref unit, int.MaxValue, ClassicProgression.TrainingMaximumLevel);
            Assert.That(ClassicProgression.Level(unit.Experience), Is.EqualTo(4));
            ClassicProgression.Grant(ref unit, int.MaxValue);
            Assert.That(ClassicProgression.Level(unit.Experience), Is.EqualTo(ClassicProgression.MaximumLevel));
            int xp = unit.Experience;
            ClassicProgression.Grant(ref unit, 100, ClassicProgression.TrainingMaximumLevel);
            Assert.That(unit.Experience, Is.EqualTo(xp));
            var mule = State(ClassicUnitClass.Wagon, 2, 200);
            ClassicProgression.Grant(ref mule, 1000);
            Assert.That(mule.Experience, Is.Zero);
        }

        /// <summary>Fractional army gains accumulate without truncating each individual reward to zero.</summary>
        [Test]
        public void CommanderShareRetainsRemainder()
        {
            var hero = State(ClassicUnitClass.Hero, 1, 1000);
            for (int i = 0; i < 9; i++) ClassicProgression.GrantArmyExperience(ref hero, 1);
            Assert.That(hero.Experience, Is.Zero);
            Assert.That(hero.ArmyExperienceRemainder, Is.EqualTo(9));
            ClassicProgression.GrantArmyExperience(ref hero, 2);
            Assert.That(hero.Experience, Is.EqualTo(1));
            Assert.That(hero.ArmyExperienceRemainder, Is.EqualTo(1));
        }

        /// <summary>Attachment grants reversible effective levels, not permanent XP or bonus health.</summary>
        [Test]
        public void AttachedExperienceIsReversible()
        {
            var store = new ManagedUnitStore();
            using var match = new Match(classicRules: true, unitStore: store);
            var hero = store[0]; hero.Experience = 720; store[0] = hero;
            match.QueueHeroAttach(0, 0, new[] { 1 });
            match.Step();
            var member = store[1];
            Assert.That(match.EffectiveLevel(member), Is.EqualTo(2));
            Assert.That(member.Experience, Is.Zero);
            Assert.That(match.GetUnitSpec(member).Health, Is.EqualTo(250));
            match.QueueHeroDetach(0, 0, new[] { 1 }); match.Step();
            Assert.That(match.EffectiveLevel(store[1]), Is.EqualTo(1));
        }

        /// <summary>Nation-specific borrowed experience remains bounded and reversible.</summary>
        [TestCase(Civilization.Gaul, 180)]
        [TestCase(Civilization.Roman, 266)]
        public void CandidateNationExperienceShare(Civilization nation, int expected)
        {
            Assert.That(ClassicProgression.EffectiveExperience(0, 720, nation), Is.EqualTo(expected));
            Assert.That(ClassicProgression.EffectiveExperience(0, 0, nation), Is.Zero);
        }

        /// <summary>Documented standing line bonus and block defense use the candidate damage model.</summary>
        [Test]
        public void StandingFormationDamageModel()
        {
            var attacker = State(ClassicUnitClass.GSwordsman, 1, 250);
            var defender = State(ClassicUnitClass.GSpearman, 2, 300);
            int normal = ClassicCombat.EquippedDamage(attacker, defender, 1, 1);
            Assert.That(ClassicCombat.EquippedDamage(attacker, defender, 1, 1, attackFormation: HeroFormation.Line),
                Is.EqualTo(normal * 150 / 100));
            Assert.That(ClassicCombat.EquippedDamage(attacker, defender, 1, 1, defenseFormation: HeroFormation.Block),
                Is.LessThan(normal));
            Assert.That(ClassicCombat.EquippedDamage(attacker, defender, 1, 1, attackFormation: HeroFormation.HorseWings),
                Is.EqualTo(normal));
        }

        /// <summary>Unassigned soldiers never receive a standing formation bonus.</summary>
        [Test]
        public void IndependentStandingUnitHasNoFormationBonus()
        {
            using var match = new Match(classicRules: true);
            UnitState member = match.UnitAt(1);
            member.TacticalMode = TacticalOrderMode.StandGround;
            member.Destination = member.Position;
            Assert.That(match.ActiveStandingFormation(member), Is.Null);
        }

        /// <summary>Assembled followers receive the candidate bonus; independent orders remove it.</summary>
        [Test]
        public void StandingFormationRequiresFollowingAndAssembly()
        {
            using var match = new Match(classicRules: true);
            match.QueueHeroAttach(0, 0, new[] { 1 });
            match.QueueHeroFormation(0, 0, HeroFormation.Line);
            for (int tick = 0; tick < 200; tick++)
            {
                match.Step();
                if (match.ActiveStandingFormation(match.UnitAt(1)) == HeroFormation.Line) break;
            }
            Assert.That(match.ActiveStandingFormation(match.UnitAt(1)), Is.EqualTo(HeroFormation.Line));
            match.QueueMove(0, 1, match.UnitAt(1).Position);
            match.Step();
            Assert.That(match.ActiveStandingFormation(match.UnitAt(1)), Is.Null);
        }

        /// <summary>Defense determines the upper endpoint of the documented twenty-level damage band.</summary>
        [TestCase(30, 1, 16)]
        [TestCase(7, 1, 16)]
        [TestCase(1, 1, 13)]
        [TestCase(1, 15, 6)]
        [TestCase(1, 50, 6)]
        public void TypedDamageInterpolation(int attacker, int defender, int damage) =>
            Assert.That(ClassicCombat.LevelDamage(ClassicUnitClass.GSwordsman, ClassicUnitClass.GSpearman, attacker, defender), Is.EqualTo(damage));

        /// <summary>Charge waits exactly ten simulation seconds after the last valid strike, including blocked strikes.</summary>
        [Test]
        public void ChargeBoundary()
        {
            var horse = State(ClassicUnitClass.GHorseman, 1, 480);
            var target = State(ClassicUnitClass.GSwordsman, 2, 250);
            horse.LastStrikeTick = 0;
            Assert.That(ClassicSpecialities.StrikeDamage(horse, target, 10, 199), Is.EqualTo(10));
            Assert.That(ClassicSpecialities.StrikeDamage(horse, target, 10, 200), Is.EqualTo(60));
            ClassicSpecialities.RecordStrike(ref horse, target.Id, 200);
            Assert.That(ClassicSpecialities.StrikeDamage(horse, target, 10, 201), Is.EqualTo(10));
        }

        /// <summary>Repeated same-target attacks increase the bonus, but switching targets starts a fresh chain.</summary>
        [Test]
        public void AttackSkillChain()
        {
            var a = State(ClassicUnitClass.GAxeman, 1, 220);
            var b = State(ClassicUnitClass.RGladiator, 2, 300);
            var c = State(ClassicUnitClass.RHastatus, 3, 220);
            Assert.That(ClassicSpecialities.StrikeDamage(a, b, 10, 1), Is.EqualTo(10));
            ClassicSpecialities.RecordStrike(ref a, b.Id, 1);
            Assert.That(ClassicSpecialities.StrikeDamage(a, b, 10, 2), Is.EqualTo(11));
            ClassicSpecialities.RecordStrike(ref a, b.Id, 2);
            Assert.That(ClassicSpecialities.StrikeDamage(a, b, 10, 3), Is.EqualTo(12));
            Assert.That(ClassicSpecialities.StrikeDamage(a, c, 10, 3), Is.EqualTo(10));
            ClassicSpecialities.RecordStrike(ref a, c.Id, 3);
            Assert.That(ClassicSpecialities.StrikeDamage(a, b, 10, 4), Is.EqualTo(10));
        }

        /// <summary>Archive death-blow threshold is strict; low-health ranged damage is reduced by the provisional curve.</summary>
        [Test]
        public void DeathBlowAndSpread()
        {
            var target = State(ClassicUnitClass.GSwordsman, 2, 100);
            var woman = State(ClassicUnitClass.GWFighter, 1, 280);
            Assert.That(ClassicSpecialities.StrikeDamage(woman, target, 10, 1), Is.EqualTo(10));
            target.Health = 99;
            Assert.That(ClassicSpecialities.StrikeDamage(woman, target, 10, 1), Is.EqualTo(99));
            var archer = State(ClassicUnitClass.GArcher, 3, 140);
            target.Health = 250;
            Assert.That(ClassicSpecialities.StrikeDamage(archer, target, 10, 1), Is.EqualTo(10));
            target.Health = 125;
            Assert.That(ClassicSpecialities.StrikeDamage(archer, target, 10, 1), Is.EqualTo(6));
        }

        /// <summary>Counter damage uses the data-defined melee-only spike and trample fractions.</summary>
        [TestCase(ClassicUnitClass.RPraetorian, true, 20)]
        [TestCase(ClassicUnitClass.RPraetorian, false, 0)]
        [TestCase(ClassicUnitClass.RLiberatus, true, 10)]
        [TestCase(ClassicUnitClass.RLiberatus, false, 0)]
        [TestCase(ClassicUnitClass.RGladiator, true, 0)]
        public void Retaliation(ClassicUnitClass id, bool melee, int damage) =>
            Assert.That(ClassicSpecialities.Retaliation(id, 20, melee), Is.EqualTo(damage));

        /// <summary>History distinguishes stable identities and only forgets entries at a documented deterministic bound.</summary>
        [Test]
        public void DefensiveStandHistory()
        {
            using var match = new Match(classicRules: true);
            Assert.That(match.FirstDefensiveStrike(1, 9), Is.True);
            Assert.That(match.FirstDefensiveStrike(1, 9), Is.False);
            Assert.That(match.FirstDefensiveStrike(2, 9), Is.True);
            for (int i = 0; i < Match.DefensiveHistoryLimit; i++) Assert.That(match.FirstDefensiveStrike(1, 100 + i), Is.True);
            Assert.That(match.FirstDefensiveStrike(1, 9), Is.True);
        }

        /// <summary>A real tick blocks the first hostile hit, but allows a subsequent hit from the same attacker.</summary>
        [Test]
        public void DefensiveStandBlocksFirstHitInMatch()
        {
            var store = new ManagedUnitStore();
            using var match = Match.CreateBenchmark(2, new ContactMovement(), unitStore: store, classicRules: true);
            var a = store[0]; var b = store[1];
            b.Cooldown = 100; store[1] = b;
            Commit(ref a, b.Id); store[0] = a; match.Step();
            Assert.That(store[1].Health, Is.EqualTo(b.Health));
            a = store[0]; Commit(ref a, b.Id); store[0] = a; match.Step();
            Assert.That(store[1].Health, Is.EqualTo(b.Health - 6));
        }

        /// <summary>One actual kill earns target-level XP once; vampire restoration excludes overkill.</summary>
        [Test]
        public void VampireKillAndExperienceInMatch()
        {
            var store = new ManagedUnitStore();
            using var match = Match.CreateBenchmark(2, new ContactMovement(), unitStore: store, classicRules: true);
            var a = store[0]; var b = store[1];
            a.ClassId = ClassicUnitClass.GVikingLord; a.Health = 800;
            b.ClassId = ClassicUnitClass.RGladiator; b.Health = 20; b.Cooldown = 100;
            b.Experience = ClassicProgression.Threshold(8);
            Commit(ref a, b.Id); store[0] = a; store[1] = b;
            match.Step();
            Assert.That(match.TryGetUnit(b.Id, out _), Is.False);
            Assert.That(match.TryGetUnit(a.Id, out a), Is.True);
            // Even minimum Viking damage is 20, hence the actual 20 HP kill heals 10.
            Assert.That(a.Health, Is.EqualTo(810));
            Assert.That(a.Experience, Is.EqualTo(2));
        }

        /// <summary>Real member kills grant personal XP and carry the fractional share into the living commander.</summary>
        [Test]
        public void MemberKillPromotesSoldierAndCommander()
        {
            var store = new ManagedUnitStore();
            var movement = new ContactMovement { Source = 1, Target = 9, Enabled = false };
            using var match = new Match(movement: movement, classicRules: true, unitStore: store);
            match.QueueHeroAttach(0, 0, new[] { 1 }); match.Step();
            var hero = store[0]; hero.Experience = 179; hero.ArmyExperienceRemainder = 9; store[0] = hero;
            var member = store[1]; member.Experience = 179; store[1] = member;
            var victim = store[9]; victim.ClassId = ClassicUnitClass.RGladiator; victim.Health = 1; victim.Cooldown = 100;
            Commit(ref member, victim.Id); store[1] = member; store[9] = victim;
            movement.Enabled = true; match.Step();
            Assert.That(match.TryGetUnit(victim.Id, out _), Is.False);
            Assert.That(match.TryGetUnit(member.Id, out member), Is.True);
            Assert.That(match.TryGetUnit(hero.Id, out hero), Is.True);
            Assert.That(member.Experience, Is.EqualTo(180));
            Assert.That(member.Health, Is.EqualTo(255));
            Assert.That(hero.Experience, Is.EqualTo(180));
            Assert.That(hero.Health, Is.EqualTo(1020));
            Assert.That(hero.ArmyExperienceRemainder, Is.Zero);
        }

        /// <summary>Reflected damage participates in simultaneous casualty retirement and can earn a single kill.</summary>
        [Test]
        public void SpikeRetaliationCanKillAttacker()
        {
            var store = new ManagedUnitStore();
            using var match = Match.CreateBenchmark(2, new ContactMovement(), unitStore: store, classicRules: true);
            var a = store[0]; var b = store[1];
            a.Health = 10; b.ClassId = ClassicUnitClass.RPraetorian; b.Health = 600; b.Cooldown = 100;
            Commit(ref a, b.Id); store[0] = a; store[1] = b;
            match.Step();
            Assert.That(match.TryGetUnit(a.Id, out _), Is.False);
            Assert.That(match.TryGetUnit(b.Id, out b), Is.True);
            Assert.That(b.Health, Is.EqualTo(587));
            Assert.That(b.Experience, Is.EqualTo(1));
        }

        /// <summary>Two lethal direct strikes still resolve simultaneously and cannot resurrect an attacker.</summary>
        [Test]
        public void SimultaneousDeathsRemainSimultaneous()
        {
            var store = new ManagedUnitStore();
            using var match = Match.CreateBenchmark(2, new ContactMovement(), unitStore: store, classicRules: true);
            var a = store[0]; var b = store[1];
            a.ClassId = ClassicUnitClass.GVikingLord; b.ClassId = ClassicUnitClass.RGladiator;
            a.Health = b.Health = 1; Commit(ref a, b.Id); Commit(ref b, a.Id);
            store[0] = a; store[1] = b; match.Step();
            Assert.That(match.UnitCount, Is.Zero);
        }

        /// <summary>Training is queued, rejects foreign IDs and duplicates, grants XP and stops on a move command.</summary>
        [Test]
        public void TrainingAndCancellation()
        {
            var store = new ManagedUnitStore();
            using var match = new Match(classicRules: true, unitStore: store);
            match.QueueTraining(0, new[] { 1, 2, 2, 9, -1 });
            Assert.That(store[1].Experience, Is.Zero);
            match.Step();
            Assert.That(store[1].TrainingPartnerId, Is.EqualTo(2));
            Assert.That(store[2].TrainingPartnerId, Is.EqualTo(1));
            Assert.That(store[1].Experience, Is.EqualTo(1));
            Assert.That(store[2].Experience, Is.EqualTo(1));
            Assert.That(store[1].Health, Is.LessThan(250));
            Assert.That(store[9].Experience, Is.Zero);
            match.QueueMove(0, 1, store[1].Position); match.Step();
            Assert.That(store[1].TrainingPartnerId, Is.EqualTo(-1));
            Assert.That(store[2].TrainingPartnerId, Is.EqualTo(-1));
        }

        /// <summary>Practice never kills a unit at the ten percent floor, even when both partners are nearly exhausted.</summary>
        [Test]
        public void TrainingStopsAtHealthFloorAndLevelCap()
        {
            var store = new ManagedUnitStore();
            using var match = new Match(classicRules: true, unitStore: store);
            var a = store[1]; var b = store[2];
            a.Health = 26; b.Health = 25; // floors: 25 / 24
            store[1] = a; store[2] = b;
            match.QueueTraining(0, new[] { 1, 2 }); match.Step();
            Assert.That(store[1].Health, Is.EqualTo(25));
            Assert.That(store[2].Health, Is.EqualTo(24));
            match.Step();
            Assert.That(store[1].TrainingPartnerId, Is.EqualTo(-1));
            Assert.That(store[2].TrainingPartnerId, Is.EqualTo(-1));
            a = store[1]; b = store[2]; a.Health = 250; b.Health = 240;
            a.Experience = ClassicProgression.Threshold(4); store[1] = a; store[2] = b;
            match.QueueTraining(0, new[] { 1, 2 }); match.Step();
            Assert.That(store[1].TrainingPartnerId, Is.EqualTo(-1));
        }

        /// <summary>A capped hero can still start and stop its army's training with a single order.</summary>
        [Test]
        public void HeroTrainingIncludesMembersAtCommanderCap()
        {
            var store = new ManagedUnitStore();
            using var match = new Match(classicRules: true, unitStore: store);
            var hero = store[0];
            hero.Experience = ClassicProgression.Threshold(ClassicProgression.TrainingMaximumLevel);
            store[0] = hero;
            match.QueueHeroAttach(0, hero.Id, new[] { 1, 2 });
            match.Step();
            match.QueueTraining(0, new[] { hero.Id });
            match.Step();
            Assert.That(store[0].TrainingPartnerId, Is.EqualTo(-1));
            Assert.That(store[1].TrainingPartnerId, Is.EqualTo(2));
            Assert.That(store[2].TrainingPartnerId, Is.EqualTo(1));
            match.QueueStopTraining(0, new[] { hero.Id });
            match.Step();
            Assert.That(store[1].TrainingPartnerId, Is.EqualTo(-1));
            Assert.That(store[2].TrainingPartnerId, Is.EqualTo(-1));
        }

        /// <summary>Non-direct damage stops both participants without damaging the partner.</summary>
        [Test]
        public void ExternalDamageCancelsReciprocalTraining()
        {
            var store = new ManagedUnitStore();
            using var match = new Match(classicRules:true,unitStore:store);
            match.QueueTraining(0,new[]{1,2});
            match.Step();
            Assert.That(store[1].TrainingPartnerId,Is.EqualTo(2));
            int partnerHealth = store[2].Health;
            var damage = typeof(Match).GetMethod("DamageItemTarget",System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            damage.Invoke(match,new object[]{1,1,1,-1,false});
            Assert.That(store[1].TrainingPartnerId,Is.EqualTo(-1));
            Assert.That(store[2].TrainingPartnerId,Is.EqualTo(-1));
            Assert.That(store[2].Health,Is.EqualTo(partnerHealth));
        }

        /// <summary>Only hostile attributable damage updates the hero threat; direct unit IDs win same-tick ties.</summary>
        [Test]
        public void HostileDamageUpdatesHeroThreatWithoutInventedAttacker()
        {
            using var match = new Match(classicRules:true);
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var damage = typeof(Match).GetMethod("DamageItemTarget",flags);
            var recent = typeof(Match).GetMethod("RecentlyAttacked",flags);
            int id = match.UnitAt(0).Id;
            object[] query = {id,50,-1,0};
            damage.Invoke(match,new object[]{id,1,0,-1,false});
            Assert.That(recent.Invoke(match,query),Is.False);
            damage.Invoke(match,new object[]{id,1,1,-1,false});
            Assert.That(recent.Invoke(match,query),Is.True);
            Assert.That(query[2],Is.EqualTo(-1));
            damage.Invoke(match,new object[]{id,1,1,10,false});
            damage.Invoke(match,new object[]{id,1,1,9,false});
            damage.Invoke(match,new object[]{id,1,1,-1,false});
            Assert.That(recent.Invoke(match,query),Is.True);
            Assert.That(query[2],Is.EqualTo(9));
        }

        /// <summary>Build a pure reference state with an initially ready charge and no previous target.</summary>
        private static UnitState State(ClassicUnitClass id, int identity, int health) => new UnitState
        { Id = identity, ClassId = id, Health = health, LastStrikeTargetId = -1, LastStrikeTick = -ClassicSpecialities.ChargeTicks, TrainingPartnerId = -1 };

        /// <summary>Prepare a strike at its existing authoritative action boundary, without simulating its windup.</summary>
        private static void Commit(ref UnitState unit, int target)
        { unit.PendingAttackTarget = target; unit.AttackWindup = 1; unit.Cooldown = ClassicCombat.AttackPeriodTicks; }

        /// <summary>Move the benchmark's second unit into contact while Match maintains its chunk accounting.</summary>
        private sealed class ContactMovement : IMovementBackend
        {
            public int Source, Target = 1;
            public bool Enabled = true;
            /// <summary>Use the shared movement kernel except for the scripted contact.</summary>
            public void Execute(MovementInput[] input, Position[] output, int count)
            {
                for (int i = 0; i < count; i++) output[i] = MovementKernel.Advance(input[i]);
                if (Enabled && Source < count && Target < count) output[Target] = output[Source];
            }
            public void Dispose() { }
        }
    }
}
