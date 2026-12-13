using System;
using NUnit.Framework;
using Aoc.Simulation;

namespace Aoc.Tests
{
    public sealed class ClassicEconomyTests
    {
        [TestCase(50)]
        [TestCase(100)]
        [TestCase(150)]
        public void HomePopulationAndStocksUseReferencePresets(int population)
        {
            using var match = new Match(classicRules: true, startingPopulation: population);
            var home = match.SettlementEconomyAt(0);
            Assert.That(home.Population, Is.EqualTo(population));
            Assert.That(home.Gold, Is.EqualTo(2500));
            Assert.That(home.Food, Is.EqualTo(220));
            Assert.That(match.SettlementEconomyAt(1).Population, Is.EqualTo(population));
        }

        [Test]
        public void UnsupportedPopulationPresetIsRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Match(classicRules: true, startingPopulation: 75));
        }

        [TestCase(SettlementKind.Fortress, 24, 0)]
        [TestCase(SettlementKind.City, 24, 0)]
        [TestCase(SettlementKind.Village, 0, 20)]
        public void ProductionIsLocalAndKindSpecific(SettlementKind kind, int gold, int food)
        {
            var state = new SettlementEconomy { Population = 100 };
            for (int tick = 1; tick < ClassicEconomy.ProductionTicks; tick++)
                state = ClassicEconomy.Advance(state, kind, tick);
            Assert.That(state.Gold + state.Food, Is.Zero);
            state = ClassicEconomy.Advance(state, kind, ClassicEconomy.ProductionTicks);
            Assert.That(state.Gold, Is.EqualTo(gold));
            Assert.That(state.Food, Is.EqualTo(food));
        }

        [Test]
        public void FractionalProductionIsNotLost()
        {
            var state = new SettlementEconomy { Population = 11 };
            for (int tick = 40; tick <= 200; tick += 40)
                state = ClassicEconomy.Advance(state, SettlementKind.Fortress, tick);
            Assert.That(state.Gold, Is.EqualTo(13));
        }

        [Test]
        public void GrowthOccursAfterProductionAtTwentySeconds()
        {
            var state = new SettlementEconomy { Population = 100 };
            for (int tick = 1; tick <= 400; tick++)
                state = ClassicEconomy.Advance(state, SettlementKind.Village, tick);
            Assert.That(state.Population, Is.EqualTo(101));
            Assert.That(state.Food, Is.EqualTo(200));
        }

        [Test]
        public void ProductionSaturatesWithoutOverflow()
        {
            var state = new SettlementEconomy { Population = ClassicEconomy.PopulationLimit,
                Gold = ClassicEconomy.StockLimit - 1 };
            state = ClassicEconomy.Advance(state, SettlementKind.Fortress, 400);
            Assert.That(state.Population, Is.EqualTo(ClassicEconomy.PopulationLimit));
            Assert.That(state.Gold, Is.EqualTo(ClassicEconomy.StockLimit));
        }

        /// <summary>Natural growth stops at the authored target, without deleting manually added population.</summary>
        [TestCase(39,40)]
        [TestCase(40,40)]
        [TestCase(45,45)]
        public void AuthoredGrowthTargetDoesNotErasePopulation(int start,int expected)
        {
            var state=ClassicEconomy.Advance(new SettlementEconomy { Population=start },SettlementKind.Village,
                ClassicEconomy.GrowthTicks,populationGrowthLimit:40,foodCapacity:12);
            Assert.That(state.Population,Is.EqualTo(expected));
            Assert.That(state.Food,Is.LessThanOrEqualTo(12));
        }

        /// <summary>Separate resource capacities bound production without deleting previously stored overflow.</summary>
        [Test]
        public void AuthoredProductionPreservesExistingStock()
        {
            var state=ClassicEconomy.Advance(new SettlementEconomy { Population=100,Gold=50,Food=2 },
                SettlementKind.Fortress,ClassicEconomy.ProductionTicks,10,100,40,5);
            Assert.That(state.Gold,Is.EqualTo(50));
            Assert.That(state.Food,Is.EqualTo(5));
        }

        [Test]
        public void RecruitmentDebitsOnlyTheSelectedOwnedSite()
        {
            using var match = new Match(classicRules: true);
            var before = match.SettlementEconomyAt(0);
            var other = match.SettlementEconomyAt(1);
            int units = match.UnitCount;
            match.QueueRecruit(0, 0, ClassicUnitClass.GSwordsman);
            match.QueueRecruit(0, 1, ClassicUnitClass.GSwordsman);
            match.QueueRecruit(0, 2, ClassicUnitClass.GSwordsman);
            match.Step();
            var after = match.SettlementEconomyAt(0);
            Assert.That(match.UnitCount, Is.EqualTo(units + 1));
            Assert.That(after.Gold, Is.EqualTo(before.Gold - 60));
            Assert.That(after.Population, Is.EqualTo(before.Population - 1));
            Assert.That(after.Food, Is.EqualTo(before.Food));
            Assert.That(match.SettlementEconomyAt(1).Gold, Is.EqualTo(other.Gold));
            Assert.That(match.GetStock(0).Gold, Is.EqualTo(after.Gold));
        }

        [Test]
        public void QueuedRecruitmentCannotOverspendLocalGold()
        {
            using var match = new Match(classicRules: true);
            int units = match.UnitCount;
            for (int i = 0; i < 10; i++) match.QueueRecruit(0, 0, ClassicUnitClass.Hero);
            match.Step();
            Assert.That(match.UnitCount, Is.EqualTo(units + 3));
            Assert.That(match.SettlementEconomyAt(0).Gold, Is.EqualTo(100));
            Assert.That(match.SettlementEconomyAt(0).Population, Is.EqualTo(97));
            Assert.That(match.GetRecruitmentStatus(0, 0, ClassicUnitClass.Hero),
                Is.EqualTo(RecruitmentStatus.InsufficientGold));
        }

        [Test]
        public void QueuedRecruitmentCannotCrossPopulationFloor()
        {
            using var match = new Match(classicRules: true, startingPopulation: 50);
            int units = match.UnitCount;
            for (int i = 0; i < 70; i++) match.QueueRecruit(0, 0, ClassicUnitClass.GArcher);
            match.Step();
            Assert.That(match.UnitCount, Is.EqualTo(units + 40));
            Assert.That(match.SettlementEconomyAt(0).Population, Is.EqualTo(10));
            Assert.That(match.SettlementEconomyAt(0).Gold, Is.EqualTo(900));
            Assert.That(match.GetRecruitmentStatus(0, 0, ClassicUnitClass.GArcher),
                Is.EqualTo(RecruitmentStatus.InsufficientPopulation));
        }

        [Test]
        public void VillageCannotRecruitAndInvalidSitesAreRejected()
        {
            var state = new SettlementEconomy { Population = 100, Gold = 2500 };
            Assert.That(ClassicEconomy.Check(SettlementKind.Village, state, 60), Is.EqualTo(RecruitmentStatus.NoRecruitment));
            using var match = new Match(classicRules: true);
            Assert.That(match.GetRecruitmentStatus(0, -1, ClassicUnitClass.GArcher), Is.EqualTo(RecruitmentStatus.InvalidSettlement));
            Assert.That(match.GetRecruitmentStatus(0, 1, ClassicUnitClass.GArcher), Is.EqualTo(RecruitmentStatus.NotOwned));
            Assert.That(match.GetRecruitmentStatus(0, 0, ClassicUnitClass.RArcher), Is.EqualTo(RecruitmentStatus.InvalidClass));
        }

        [Test]
        public void BlockedRecruitmentSiteDoesNotDebitInventory()
        {
            var nav = NavigationGrid.CreatePrototype();
            using var match = new Match(navigation: nav, classicRules: true);
            Position center = match.SettlementAt(0).Position;
            int x = match.World.XCell(center.X, NavigationGrid.CellSize);
            int z = match.World.ZCell(center.Z, NavigationGrid.CellSize);
            Assert.That(match.TrySetObstacle(x, z, true), Is.True);
            int units = match.UnitCount;
            var before = match.SettlementEconomyAt(0);
            match.QueueRecruit(0, 0, ClassicUnitClass.GSwordsman);
            match.Step();
            Assert.That(match.UnitCount, Is.EqualTo(units));
            Assert.That(match.SettlementEconomyAt(0).Gold, Is.EqualTo(before.Gold));
            Assert.That(match.SettlementEconomyAt(0).Population, Is.EqualTo(before.Population));
        }

        [Test]
        public void MatchAdvancesLocalProductionAndLegacyRemainsSeparate()
        {
            using var match = new Match(classicRules: true);
            using var legacy = new Match();
            for (int tick = 0; tick < 40; tick++) { match.Step(); legacy.Step(); }
            Assert.That(match.SettlementEconomyAt(0).Gold, Is.EqualTo(2524));
            Assert.That(match.SettlementEconomyAt(2).Food, Is.EqualTo(10));
            Assert.That(match.GetStock(0).Food, Is.EqualTo(220));
            Assert.That(legacy.GetStock(0).Gold, Is.EqualTo(308));
        }
    }
}
