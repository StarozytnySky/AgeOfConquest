using Aoc.Simulation;
using NUnit.Framework;

namespace Aoc.Tests
{
    public sealed class MatchTests
    {
        [Test]
        public void InitialScenarioHasTwoArmiesAndFiveSettlements()
        {
            var match = new Match();
            Assert.That(match.LivingCount(0), Is.EqualTo(9));
            Assert.That(match.LivingCount(1), Is.EqualTo(9));
            Assert.That(match.SettlementCount, Is.EqualTo(5));
            Assert.That(match.SettlementAt(2).Owner, Is.EqualTo(-1));
        }

        [Test]
        public void RecruitmentChargesExactlyOnceAtTickBoundary()
        {
            var match = new Match();
            Stock before = match.GetStock(0);
            match.QueueRecruit(0, UnitKind.Infantry);
            Assert.That(match.UnitCount, Is.EqualTo(18));
            match.Step();
            Assert.That(match.UnitCount, Is.EqualTo(19));
            Assert.That(match.GetStock(0).Gold, Is.EqualTo(before.Gold - 45));
            Assert.That(match.GetStock(0).Food, Is.EqualTo(before.Food - 25));
            match.Step();
            Assert.That(match.GetStock(0).Gold, Is.EqualTo(before.Gold - 45));
        }

        [Test]
        public void RecruitmentCannotOverspendOrCreateHeroes()
        {
            var match = new Match();
            for (int i = 0; i < 50; i++) match.QueueRecruit(0, UnitKind.Cavalry);
            match.QueueRecruit(0, UnitKind.Hero);
            match.QueueRecruit(0, (UnitKind)999);
            match.Step();
            Assert.That(match.LivingCount(0), Is.EqualTo(12));
            Assert.That(match.GetStock(0).Gold, Is.EqualTo(15));
            Assert.That(match.GetStock(0).Food, Is.EqualTo(85));
        }

        [Test]
        public void ForeignAndInvalidOrdersAreIgnored()
        {
            var match = new Match();
            Position before = match.UnitAt(9).Position;
            match.QueueMove(0, 9, new Position(0, 0));
            match.QueueMove(0, -1, new Position(0, 0));
            match.QueueAttack(0, 0, 1);
            match.QueueAttack(0, 0, 999);
            match.Step();
            Assert.That(match.UnitAt(9).Position.X, Is.EqualTo(before.X));
            Assert.That(match.UnitAt(0).TargetId, Is.EqualTo(-1));
        }

        [Test]
        public void MoveIsClampedAndAppliedAtNextTick()
        {
            var match = new Match();
            Position before = match.UnitAt(0).Position;
            match.QueueMove(0, 0, new Position(int.MaxValue, int.MinValue));
            Assert.That(match.UnitAt(0).Position.X, Is.EqualTo(before.X));
            match.Step();
            Assert.That(match.UnitAt(0).Destination.X, Is.EqualTo(Match.HalfWidth));
            Assert.That(match.UnitAt(0).Destination.Z, Is.EqualTo(-Match.HalfDepth));
            Assert.That(match.UnitAt(0).Position.X, Is.GreaterThan(before.X));
        }

        [Test]
        public void FortressProducesAtTwentyTicks()
        {
            var match = new Match();
            for (int i = 0; i < 19; i++) match.Step();
            Assert.That(match.GetStock(0).Gold, Is.EqualTo(300));
            match.Step();
            Assert.That(match.GetStock(0).Gold, Is.EqualTo(304));
            Assert.That(match.GetStock(0).Food, Is.EqualTo(225));
        }

        [Test]
        public void UncontestedVillageCanBeCaptured()
        {
            var match = new Match();
            match.QueueMove(0, 0, match.SettlementAt(4).Position);
            for (int i = 0; i < 550; i++) match.Step();
            Assert.That(match.SettlementAt(4).Owner, Is.EqualTo(0));
        }

        [Test]
        public void EnemyOrderAcquiresTargetAndCombatInflictsDamage()
        {
            var match = new Match();
            match.QueueAttack(0, 0, 9);
            match.QueueAttack(1, 9, 0);
            match.Step();
            Assert.That(match.UnitAt(0).TargetId, Is.EqualTo(9));
            for (int i = 0; i < 300; i++) match.Step();
            Assert.That(!match.TryGetUnit(0, out UnitState blue) || blue.Health < 220 ||
                !match.TryGetUnit(9, out UnitState red) || red.Health < 220, Is.True);
        }

        [Test]
        public void SameOrdersProduceSameState()
        {
            var a = new Match(); var b = new Match();
            for (int t = 0; t < 600; t++)
            {
                if (t % 100 == 0)
                {
                    a.QueueRecruit(0, UnitKind.Archer); b.QueueRecruit(0, UnitKind.Archer);
                    a.QueueMove(0, 0, new Position(0, 18000)); b.QueueMove(0, 0, new Position(0, 18000));
                }
                a.Step(); b.Step();
            }
            Assert.That(a.Tick, Is.EqualTo(b.Tick));
            Assert.That(a.Result, Is.EqualTo(b.Result));
            Assert.That(a.UnitCount, Is.EqualTo(b.UnitCount));
            for (int i = 0; i < a.UnitCount; i++)
            {
                UnitState x = a.UnitAt(i), y = b.UnitAt(i);
                Assert.That(x.Position.X, Is.EqualTo(y.Position.X));
                Assert.That(x.Position.Z, Is.EqualTo(y.Position.Z));
                Assert.That(x.Health, Is.EqualTo(y.Health));
                Assert.That(x.TargetId, Is.EqualTo(y.TargetId));
            }
            for (int i = 0; i < a.SettlementCount; i++)
                Assert.That(a.SettlementAt(i).Owner, Is.EqualTo(b.SettlementAt(i).Owner));
            Assert.That(a.GetStock(0).Gold, Is.EqualTo(b.GetStock(0).Gold));
        }
    }
}
