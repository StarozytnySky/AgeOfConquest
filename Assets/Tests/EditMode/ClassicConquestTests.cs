using Aoc.Simulation;
using NUnit.Framework;

namespace Aoc.Tests
{
    public sealed class ClassicConquestTests
    {
        [Test]
        public void EquipmentIsReversibleAndCannotBeDuplicated()
        {
            using var match = new Match(classicRules: true);
            UnitState hero = match.UnitAt(0);
            int maximum = match.GetUnitSpec(hero).Health;
            int item = match.PlaceItem(ClassicItem.EagleFeather, hero.Position);
            Assert.That(match.QueueItemPickup(0, hero.Id, item), Is.True);
            match.QueueItemPickup(0, hero.Id, item);
            match.Step();
            Assert.That(match.InventoryAt(0, hero.Id, 0).Id, Is.EqualTo(item));
            Assert.That(match.InventoryAt(0, hero.Id, 1).Empty, Is.True);
            Assert.That(match.GetUnitSpec(match.UnitAt(0)).Health, Is.EqualTo(maximum + 200));
            Assert.That(match.QueueItemDrop(0, hero.Id, 0), Is.True);
            match.Step();
            Assert.That(match.InventoryAt(0, hero.Id, 0).Empty, Is.True);
            Assert.That(match.GetUnitSpec(match.UnitAt(0)).Health, Is.EqualTo(maximum));
            int copies = 0;
            for (int i = 0; i < match.GroundItemCount; i++) if (match.GroundItemAt(i).Item.Id == item) copies++;
            Assert.That(copies, Is.EqualTo(1));
        }

        [Test]
        public void HerbsConsumeOneInstanceAndRestoreHealth()
        {
            var store = new ManagedUnitStore();
            using var match = new Match(unitStore: store, classicRules: true);
            UnitState hero = store[0]; hero.Health = 100; store[0] = hero;
            int item = match.PlaceItem(ClassicItem.HealingHerbs, hero.Position);
            match.QueueItemPickup(0, hero.Id, item); match.Step();
            match.QueueItemUse(0, hero.Id, 0); match.QueueItemUse(0, hero.Id, 0); match.Step();
            Assert.That(store[0].Health, Is.EqualTo(match.GetUnitSpec(store[0]).Health));
            Assert.That(match.InventoryAt(0, hero.Id, 0).Empty, Is.True);
        }

        [Test]
        public void MushroomRequiresMoreThanNinetyPercentAndSpendsHealth()
        {
            var store = new ManagedUnitStore();
            using var match = new Match(unitStore: store, classicRules: true);
            UnitState hero = store[0]; int item = match.PlaceItem(ClassicItem.PoisonMushroom, hero.Position);
            match.QueueItemPickup(0, hero.Id, item); match.Step();
            hero = store[0]; hero.Health = match.GetUnitSpec(hero).Health * 9 / 10; store[0] = hero;
            match.QueueItemUse(0, hero.Id, 0); match.Step();
            Assert.That(match.InventoryAt(0, hero.Id, 0).Empty, Is.False);
            hero = store[0]; hero.Health = match.GetUnitSpec(hero).Health; store[0] = hero;
            match.QueueItemUse(0, hero.Id, 0); match.Step();
            Assert.That(ClassicProgression.Level(store[0].Experience), Is.EqualTo(2));
            Assert.That(store[0].Health, Is.EqualTo(match.GetUnitSpec(store[0]).Health / 10 + 5));
            Assert.That(match.InventoryAt(0, hero.Id, 0).Empty, Is.True);
        }

        [Test]
        public void CeasefireCancelsExplicitTargetAndRejectsFutureAttacks()
        {
            using var match = new Match(classicRules: true);
            Assert.That(match.QueueTacticalAttack(0, new[] { 0 }, 9), Is.True);
            Assert.That(match.QueueDiplomacy(0, 1, DiplomaticRelation.Ally), Is.True);
            match.Step();
            Assert.That(match.IsHostile(1, 0), Is.False);
            Assert.That(match.UnitAt(0).TargetId, Is.EqualTo(-1));
            Assert.That(match.QueueTacticalAttack(0, new[] { 0 }, 9), Is.False);
            match.QueueDiplomacy(0, 1, DiplomaticRelation.Enemy); match.Step();
            Assert.That(match.QueueTacticalAttack(0, new[] { 0 }, 9), Is.True);
        }

        [Test]
        public void StandingNearSettlementDoesNotCaptureAndLoyaltyRecovers()
        {
            var store = new ManagedUnitStore();
            using var match = new Match(unitStore: store, classicRules: true);
            // Direct fixture positioning isolates loyalty from travel; no casualties or cross-chunk movement in the assertions.
            Position site = match.SettlementAt(2).Position;
            UnitState hero = store[0]; hero.Position = hero.Destination = site; store[0] = hero;
            for (int i = 0; i < Match.LoyaltyInterval; i++) match.Step();
            Assert.That(match.SettlementAt(2).Loyalty, Is.EqualTo(100));
            Assert.That(match.QueueCapture(0, new[] { 0 }, 2), Is.True);
            for (int i = 0; i < Match.LoyaltyInterval; i++) match.Step();
            Assert.That(match.SettlementAt(2).Loyalty, Is.EqualTo(99));
            match.QueueMove(0, 0, site);
            for (int i = 0; i < Match.LoyaltyInterval; i++) match.Step();
            Assert.That(match.SettlementAt(2).Loyalty, Is.EqualTo(100));
        }

        [Test]
        public void HiddenCaptorRevealsOnArrival()
        {
            var store = new ManagedUnitStore();
            using var match = new Match(unitStore: store, classicRules: true);
            var hero = store[0]; hero.Position = hero.Destination = match.SettlementAt(2).Position;
            hero.RitualHidden = true; store[0] = hero;
            Assert.That(match.QueueCapture(0, new[] { hero.Id }, 2), Is.True);
            match.Step();
            Assert.That(store[0].RitualHidden, Is.False);
            Assert.That(match.CaptureTarget(0, hero.Id), Is.EqualTo(2));
        }

        [Test]
        public void CeasefireStopsMarchTowardHostileSettlement()
        {
            using var match = new Match(classicRules: true);
            int hero = match.UnitAt(0).Id;
            Assert.That(match.QueueCapture(0, new[] { hero }, match.HomeSettlement(1)), Is.True);
            Assert.That(match.QueueDiplomacy(0, 1, DiplomaticRelation.Neutral), Is.True);
            match.Step();
            Assert.That(match.CaptureTarget(0, hero), Is.EqualTo(-1));
            Assert.That(match.UnitAt(0).Destination, Is.EqualTo(match.UnitAt(0).Position));
        }

        [Test]
        public void ExploreRejectsCommanderWithArmy()
        {
            using var match = new Match(classicRules: true, fogOfWar: true);
            match.QueueHeroAttach(0, 0, new[] { 1 }); match.Step();
            Assert.That(match.QueueExplore(0, new[] { 0 }, match.UnitAt(0).Position), Is.False);
            Assert.That(match.QueueExplore(0, new[] { 2 }, match.UnitAt(2).Position), Is.True);
        }
    }
}
