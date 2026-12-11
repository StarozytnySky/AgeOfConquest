using Aoc.Simulation;
using NUnit.Framework;

namespace Aoc.Tests
{
    public sealed class ClassicInfrastructureTests
    {
        [Test]
        public void ReferenceResearchCostsAndScope()
        {
            Assert.That(ClassicResearch.Count, Is.EqualTo(41));
            var d = ClassicResearch.At(ClassicResearch.Find("Mass Heal"));
            Assert.That(d.Gold, Is.EqualTo(1500));
            Assert.That(d.Seconds, Is.EqualTo(20));
            Assert.That(d.Service, Is.EqualTo(SettlementService.Religion));
            Assert.That(d.Nation, Is.EqualTo(Civilization.Gaul));
        }

        [Test]
        public void ResearchReservesGoldOnceAndRequiresPrerequisite()
        {
            using var match = new Match(classicRules: true, matchOptions: new ClassicMatchOptions(new[] { Civilization.Gaul, Civilization.Roman }));
            int site = match.HomeSettlement(0), chamber = ClassicResearch.Find("Ritual chamber"), heal = ClassicResearch.Find("Mass Heal");
            int gold = match.SettlementEconomyAt(site).Gold;
            Assert.That(match.GetResearchStatus(0, site, heal), Is.EqualTo(ResearchStatus.MissingPrerequisite));
            Assert.That(match.QueueResearch(1, site, chamber), Is.False);
            Assert.That(match.QueueResearch(0, site, chamber), Is.True);
            Assert.That(match.QueueResearch(0, site, chamber), Is.True);
            match.Step();
            Assert.That(match.SettlementEconomyAt(site).Gold, Is.EqualTo(gold - 1000));
            Assert.That(match.GetResearchStatus(0, site, chamber), Is.EqualTo(ResearchStatus.Busy));
            for (int i = 0; i < 15 * Match.TicksPerSecond; i++) match.Step();
            Assert.That(match.HasResearch(0, site, "Ritual chamber"), Is.True);
            Assert.That(match.GetResearchStatus(0, site, chamber), Is.EqualTo(ResearchStatus.Completed));
            Assert.That(match.GetResearchStatus(0, site, heal), Is.EqualTo(ResearchStatus.Available));
        }

        [Test]
        public void RecruitmentReservesPaymentAndUsesTimedService()
        {
            using var match = new Match(classicRules: true, matchOptions: new ClassicMatchOptions(new[] { Civilization.Gaul, Civilization.Roman }));
            int site = match.HomeSettlement(0), count = match.LivingCount(0);
            var before = match.SettlementEconomyAt(site);
            Assert.That(match.GetRecruitmentStatus(0, site, ClassicUnitClass.GAxeman), Is.EqualTo(RecruitmentStatus.MissingEquipment));
            match.QueueRecruit(0, site, ClassicUnitClass.GSwordsman);
            match.Step();
            var after = match.SettlementEconomyAt(site);
            Assert.That(after.Gold, Is.EqualTo(before.Gold - 60));
            Assert.That(after.Population, Is.EqualTo(before.Population - 1));
            Assert.That(match.LivingCount(0), Is.EqualTo(count));
            Assert.That(match.RecruitmentPending(0, site, SettlementService.Barracks), Is.EqualTo(1));
            for (int i = 0; i < 6 * Match.TicksPerSecond; i++) match.Step();
            Assert.That(match.LivingCount(0), Is.EqualTo(count + 1));
            Assert.That(match.RecruitmentPending(0, site, SettlementService.Barracks), Is.Zero);
        }

        [TestCase(Civilization.Gaul)]
        [TestCase(Civilization.Roman)]
        public void CallPeasantsReservesFivePopulationWithoutGold(Civilization nation)
        {
            using var match = new Match(classicRules: true, matchOptions: new ClassicMatchOptions(new[] { nation, Civilization.Roman }));
            int site = match.HomeSettlement(0);
            var before = match.SettlementEconomyAt(site);
            Assert.That(match.GetRecruitmentStatus(0, site, ClassicUnitClass.Peasant), Is.EqualTo(RecruitmentStatus.Available));
            match.QueueRecruit(0, site, ClassicUnitClass.Peasant);
            match.Step();
            var after = match.SettlementEconomyAt(site);
            Assert.That(after.Gold, Is.EqualTo(before.Gold));
            Assert.That(after.Population, Is.EqualTo(before.Population - 5));
            Assert.That(match.RecruitmentPending(0, site, SettlementService.Tavern), Is.EqualTo(1));
            for (int i = 0; i < 25 * Match.TicksPerSecond + 20; i++) match.Step();
            int peasants = 0;
            for (int i = 0; i < match.UnitCount; i++)
                if (match.UnitAt(i).Faction == 0 && match.UnitAt(i).ClassId == ClassicUnitClass.Peasant) peasants++;
            Assert.That(peasants, Is.EqualTo(5));
        }

        [Test]
        public void LoanRequiresLocalFreeBeer()
        {
            using var match = new Match(classicRules: true, matchOptions: new ClassicMatchOptions(new[] { Civilization.Gaul, Civilization.Roman }));
            int site = match.HomeSettlement(0);
            Assert.That(match.QueueTownAction(0, site, TownAction.TakeLoan), Is.False);
            Assert.That(match.QueueResearch(0, site, ClassicResearch.Find("Free Beer")), Is.True);
            for (int i = 0; i <= 15 * Match.TicksPerSecond; i++) match.Step();
            Assert.That(match.QueueTownAction(0, site, TownAction.TakeLoan), Is.True);
            match.Step();
            Assert.That(match.LoanOutstanding(0, site), Is.EqualTo(4000));
            Assert.That(match.QueueTownAction(0, site, TownAction.TakeLoan), Is.False);
            Assert.That(match.QueueTownAction(0, site, TownAction.RepayLoan), Is.True);
            match.Step();
            Assert.That(match.LoanOutstanding(0, site), Is.Zero);
        }

        [Test]
        public void TeamFoodSupportStopsWhenAllianceEnds()
        {
            using var match = new Match(classicRules: true, matchOptions: new ClassicMatchOptions(new[] { Civilization.Gaul, Civilization.Roman, Civilization.Gaul }, teams: new[] { 0, 0, 1 }, sharedSupport: true));
            Assert.That(match.Relation(0, 1), Is.EqualTo(DiplomaticRelation.Ally));
            Assert.That(match.SupplyMask(0), Is.EqualTo(3));
            Assert.That(match.SupplyMask(2), Is.EqualTo(4));
            Assert.That(match.QueueDiplomacy(0, 1, DiplomaticRelation.Neutral), Is.True);
            match.Step();
            Assert.That(match.SupplyMask(0), Is.EqualTo(1));
        }
    }
}
