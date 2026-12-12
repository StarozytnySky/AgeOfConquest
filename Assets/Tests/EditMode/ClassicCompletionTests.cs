using System;
using Aoc.Simulation;
using NUnit.Framework;

namespace Aoc.Tests
{
    public sealed class ClassicCompletionTests
    {
        [TestCase(4)]
        [TestCase(8)]
        public void WorldStressDistributesPopulationAcrossPlayers(int players)
        {
            var nations = new Civilization[players];
            for (int i = 0; i < players; i++) nations[i] = i % 2 == 0 ? Civilization.Gaul : Civilization.Roman;
            var options = new ClassicMatchOptions(nations, enableInfrastructure: false);
            var terrain = new ProceduralTerrain(WorldLayout.FromScale(8), 1729, MapFamily.Continent, SettlementDensity.Normal);
            var roads = new WorldRoads(new WorldVegetation(terrain, ForestDensity.Dense));
            using var match = Match.CreateWorldStress(800, terrain, roads.CreateNavigation(), classicRoster: true, matchOptions: options);
            Assert.That(match.PlayerCount, Is.EqualTo(players));
            for (int i = 0; i < players; i++) Assert.That(match.LivingCount(i), Is.EqualTo(800 / players));
            match.Step();
            Assert.That(match.Tick, Is.EqualTo(1));
        }

        [TestCase(-1)]
        [TestCase(8)]
        public void InvalidViewerCannotReadUnitsOrSettlements(int viewer)
        {
            using var match = new Match(classicRules: true);
            Assert.That(match.CanSeeUnit(viewer, match.UnitAt(0)), Is.False);
            Assert.That(match.TryGetKnownSettlement(viewer, 0, out _, out _), Is.False);
            Assert.That(match.TryGetKnownSettlement(0, -1, out _, out _), Is.False);
        }

        [TestCase(ClassicVictoryRule.Elimination, -1)]
        [TestCase(ClassicVictoryRule.ScoreLimit, -1)]
        [TestCase(ClassicVictoryRule.TimeLimitScore, 900)]
        [TestCase(ClassicVictoryRule.TimeLimitMilitary, 900)]
        public void OnlyTimedVictoryRulesExposeCountdown(ClassicVictoryRule rule, int expected)
        {
            var options = new ClassicMatchOptions(new[] { Civilization.Gaul, Civilization.Roman }, rule, victoryLimit: 900);
            using var match = new Match(classicRules: true, matchOptions: options);
            Assert.That(match.VictorySecondsRemaining, Is.EqualTo(expected));
        }

        [Test]
        public void BattleTacticsUsesNativeResearchParameters()
        {
            var research = ClassicResearch.At(ClassicResearch.Find("Battle tactics"));
            Assert.That(research.Nation, Is.EqualTo(Civilization.Gaul));
            Assert.That(research.Service, Is.EqualTo(SettlementService.Arena));
            Assert.That(research.Gold, Is.EqualTo(2000));
            Assert.That(research.Seconds, Is.EqualTo(25));
        }

        [Test]
        public void CargoBoatSharesCapacityAndConservesResources()
        {
            var site = new SettlementEconomy { Gold = 800, Food = 500 };
            var boat = new UnitState { ClassId = ClassicUnitClass.ShipS, Health = 400 };
            Assert.That(ClassicSupply.FoodCapacity(boat.ClassId), Is.Zero);
            Assert.That(ClassicSupply.Transfer(ref site, ref boat, TransportAction.LoadFood), Is.EqualTo(500));
            Assert.That(ClassicSupply.Transfer(ref site, ref boat, TransportAction.LoadGold), Is.EqualTo(500));
            Assert.That(boat.CargoFood + boat.CargoGold, Is.EqualTo(1000));
            ClassicSupply.Transfer(ref site, ref boat, TransportAction.UnloadFood);
            ClassicSupply.Transfer(ref site, ref boat, TransportAction.UnloadGold);
            Assert.That(site.Food, Is.EqualTo(500));
            Assert.That(site.Gold, Is.EqualTo(800));
        }

        [Test]
        public void AlliedVisionRevocationPreservesExplorationOnly()
        {
            var fog = new WorldFog(WorldLayout.Prototype, 0);
            using var units = new ManagedUnitStore();
            var position = new Position(40000, 0);
            units.Add(new UnitState { Id = 0, Faction = 1, Health = 100, Position = position, TargetId = -1 });
            fog.Refresh(units, Array.Empty<SettlementState>(), sharedSight: new[] { 3, 3, 0, 0, 0, 0, 0, 0 });
            Assert.That(fog.At(0, position), Is.EqualTo(FogState.Visible));
            fog.Refresh(units, Array.Empty<SettlementState>(), sharedSight: new[] { 1, 2 });
            Assert.That(fog.At(0, position), Is.EqualTo(FogState.Remembered));
            Assert.That(fog.At(1, position), Is.EqualTo(FogState.Visible));
        }

        [Test]
        public void ConcealedUnitCannotBeSeenByOtherFaction()
        {
            using var match = new Match(classicRules: true);
            var unit = match.UnitAt(0);
            unit.RitualHidden = true;
            Assert.That(match.CanSeeUnit(unit.Faction, unit), Is.True);
            Assert.That(match.CanSeeUnit(1 - unit.Faction, unit), Is.False);
        }

        [TestCase("Ghoul Summoning", 1600, 20)]
        [TestCase("Invisibility", 500, 10)]
        [TestCase("Cloud of Plague", 2000, 20)]
        public void RitualResearchUsesObservedCosts(string name, int gold, int seconds)
        {
            var research = ClassicResearch.At(ClassicResearch.Find(name));
            Assert.That(research.Gold, Is.EqualTo(gold));
            Assert.That(research.Seconds, Is.EqualTo(seconds));
            Assert.That(research.Service, Is.EqualTo(SettlementService.Religion));
        }

        [Test]
        public void GhoulIsNotAnOrdinaryRecruit()
        {
            var ghoul = ClassicUnitCatalog.Get(ClassicUnitClass.GGhost);
            Assert.That(ghoul.Health, Is.EqualTo(600));
            Assert.That(ClassicSupply.FoodCapacity(ghoul.Id), Is.Zero);
            Assert.That(ClassicUnitCatalog.CanRecruit(Civilization.Gaul, ghoul.Id), Is.False);
            Assert.That(ClassicCombat.CanAttack(ghoul.Id), Is.False);
        }

        [Test]
        public void ScoreAndTimeLimitsAreIndependentOptions()
        {
            var nations = new[] { Civilization.Gaul, Civilization.Roman };
            Assert.That(new ClassicMatchOptions(nations, ClassicVictoryRule.ScoreLimit).VictoryLimit, Is.EqualTo(5000));
            Assert.That(new ClassicMatchOptions(nations, ClassicVictoryRule.TimeLimitScore).VictoryLimit, Is.EqualTo(1800));
            Assert.That(new ClassicMatchOptions(nations, ClassicVictoryRule.TimeLimitMilitary, victoryLimit: 900).VictoryLimit, Is.EqualTo(900));
            Assert.That(Match.SuddenDeathSeconds, Is.EqualTo(300));
        }
        [TestCase(SettlementKind.Village, 5000)]
        [TestCase(SettlementKind.City, 100000)]
        [TestCase(SettlementKind.Shipyard, 10000)]
        public void SettlementStockLimitsBoundUnloading(SettlementKind kind, int limit)
        {
            Assert.That(ClassicEconomy.Capacity(kind), Is.EqualTo(limit));
            var site = new SettlementEconomy { Food = limit - 10 };
            var mule = new UnitState { ClassId = ClassicUnitClass.Wagon, CargoFood = 250, Health = 100 };
            Assert.That(ClassicSupply.Transfer(ref site, ref mule, TransportAction.UnloadFood, limit), Is.EqualTo(10));
            Assert.That(site.Food, Is.EqualTo(limit));
            Assert.That(mule.CargoFood, Is.EqualTo(240));
        }

        [Test]
        public void PortDoesNotProduceOrGrowAndCannotRecruitSoldiers()
        {
            var site = new SettlementEconomy { Food = 150 };
            site = ClassicEconomy.Advance(site, SettlementKind.Shipyard, ClassicEconomy.GrowthTicks);
            Assert.That(site.Food, Is.EqualTo(150));
            Assert.That(site.Gold, Is.Zero);
            Assert.That(site.Population, Is.Zero);
            Assert.That(ClassicEconomy.Check(SettlementKind.Shipyard, site, 60), Is.EqualTo(RecruitmentStatus.NoRecruitment));
            Assert.That(Match.IsTownHall(SettlementKind.Shipyard), Is.False);
        }

        [Test]
        public void DiplomaticGrantIsDirectionalAndChangesAtTickBoundary()
        {
            var options = new ClassicMatchOptions(new[] { Civilization.Gaul, Civilization.Roman },
                ClassicVictoryRule.HomeCapture, enableInfrastructure: false, teams: new[] { 0, 0 });
            using var match = new Match(classicRules: true, matchOptions: options);
            Assert.That(match.QueueDiplomaticPolicy(1, 0, DiplomaticPolicy.Support | DiplomaticPolicy.Control), Is.True);
            Assert.That(match.HasDiplomaticGrant(1, 0, DiplomaticPolicy.Control), Is.False);
            match.Step();
            Assert.That(match.CanShareTacticalControl(0, 1), Is.True);
            Assert.That(match.CanShareTacticalControl(1, 0), Is.False);
            Assert.That(match.SupplyMask(0), Is.EqualTo(3));
            Assert.That(match.SupplyMask(1), Is.EqualTo(2));
            Assert.That(match.QueueDiplomaticPolicy(1, 0, DiplomaticPolicy.None), Is.True);
            match.Step();
            Assert.That(match.CanShareTacticalControl(0, 1), Is.False);
        }

        [Test]
        public void TributeRejectsForeignAndSelfDestinations()
        {
            using var match = new Match(classicRules: true);
            Assert.That(match.QueueTribute(0, 0, 1), Is.False);
            Assert.That(match.QueueTribute(0, 0, 0), Is.False);
            Assert.That(match.QueueTribute(0, 0, -1), Is.True);
            match.Step();
            Assert.That(match.TributeTarget(0), Is.EqualTo(-1));
        }
    }
}
