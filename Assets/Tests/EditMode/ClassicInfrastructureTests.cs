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

        /// <summary>Shift submits five barracks orders; every order rechecks the local queue limit and payment.</summary>
        [TestCase(1, 5)]
        [TestCase(4, Match.RecruitmentQueueLimit)]
        public void MultipleRecruitmentReservesOnlyAcceptedOrders(int clicks, int expected)
        {
            using var match = new Match(classicRules: true, matchOptions: new ClassicMatchOptions(new[] { Civilization.Gaul, Civilization.Roman }));
            int site = match.HomeSettlement(0);
            var before = match.SettlementEconomyAt(site);
            for (int i = 0; i < clicks; i++) match.QueueRecruit(0, site, ClassicUnitClass.GSwordsman, multiple: true);
            match.Step();
            Assert.That(match.RecruitmentPending(0, site, SettlementService.Barracks), Is.EqualTo(expected));
            Assert.That(match.SettlementEconomyAt(site).Gold, Is.EqualTo(before.Gold - 60 * expected));
            Assert.That(match.SettlementEconomyAt(site).Population, Is.EqualTo(before.Population - expected));
            Assert.That(match.TryGetRecruitmentProgress(0, site, SettlementService.Barracks, out var id, out int ticks, out int count), Is.True);
            Assert.That(id, Is.EqualTo(ClassicUnitClass.GSwordsman));
            Assert.That(ticks, Is.EqualTo(6 * Match.TicksPerSecond));
            Assert.That(count, Is.EqualTo(1));
            Assert.That(match.TryGetRecruitmentProgress(1, site, SettlementService.Barracks, out _, out _, out _), Is.False);
        }

        /// <summary>Inspect all owned jobs in order, preserving the active head and hiding foreign production.</summary>
        [Test]
        public void RecruitmentQueueReadIsFifoAndOwnerValidated()
        {
            using var match = new Match(classicRules: true, matchOptions: new ClassicMatchOptions(new[] { Civilization.Gaul, Civilization.Roman }));
            int site = match.HomeSettlement(0);
            match.QueueRecruit(0,site,ClassicUnitClass.GSwordsman);
            match.QueueRecruit(0,site,ClassicUnitClass.GArcher);
            match.Step();
            Assert.That(match.TryGetRecruitmentJob(0,site,SettlementService.Barracks,0,out var first,out int firstTicks,out int firstCount,out bool active),Is.True);
            Assert.That(first,Is.EqualTo(ClassicUnitClass.GSwordsman));
            Assert.That(firstTicks,Is.EqualTo(6*Match.TicksPerSecond));
            Assert.That(firstCount,Is.EqualTo(1));
            Assert.That(active,Is.True);
            Assert.That(match.TryGetRecruitmentJob(0,site,SettlementService.Barracks,1,out var second,out int secondTicks,out _,out active),Is.True);
            Assert.That(second,Is.EqualTo(ClassicUnitClass.GArcher));
            Assert.That(secondTicks,Is.EqualTo(10*Match.TicksPerSecond));
            Assert.That(active,Is.False);
            Assert.That(match.TryGetRecruitmentJob(1,site,SettlementService.Barracks,1,out _,out _,out _,out _),Is.False);
            Assert.That(match.TryGetRecruitmentJob(0,site,SettlementService.Barracks,-1,out _,out _,out _,out _),Is.False);
            Assert.That(match.TryGetRecruitmentJob(0,site,SettlementService.Barracks,2,out _,out _,out _,out _),Is.False);
            Assert.That(match.TryGetRecruitmentJob(0,site,(SettlementService)999,0,out _,out _,out _,out _),Is.False);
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
            var variants = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < match.UnitCount; i++)
                if (match.UnitAt(i).Faction == 0 && match.UnitAt(i).ClassId == ClassicUnitClass.Peasant)
                {
                    peasants++;
                    Assert.That(match.TryGetNativeUnitVisualClass(match.UnitAt(i).Id, out string sourceClass), Is.True);
                    variants.Add(sourceClass);
                }
            Assert.That(peasants, Is.EqualTo(5));
            Assert.That(variants, Is.EquivalentTo(nation == Civilization.Gaul ?
                new[] { "GVillager", "GWVillager" } : new[] { "RVillager", "RWVillager" }));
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
