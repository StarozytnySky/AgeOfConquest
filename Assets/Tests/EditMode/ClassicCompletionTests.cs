using System;
using Aoc.Simulation;
using NUnit.Framework;

namespace Aoc.Tests
{
    public sealed class ClassicCompletionTests
    {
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
    }
}
