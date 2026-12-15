using Aoc.Simulation;
using NUnit.Framework;

namespace Aoc.Tests
{
    public sealed class ClassicConquestTests
    {
        /// <summary>Pickup and drop preserve item identity; the original chest marker is not carried into the inventory.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void EquipmentIsReversibleAndCannotBeDuplicated(bool inNativeChest)
        {
            using var match = new Match(classicRules: true);
            UnitState hero = match.UnitAt(0);
            int maximum = match.GetUnitSpec(hero).Health;
            int item = match.PlaceItem(ClassicItem.EagleFeather, hero.Position,inNativeChest);
            Assert.That(match.GroundItemAt(match.GroundItemCount-1).InNativeChest,Is.EqualTo(inNativeChest));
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
            for (int i = 0; i < match.GroundItemCount; i++) if (match.GroundItemAt(i).Item.Id == item)
            {
                copies++;
                Assert.That(match.GroundItemAt(i).InNativeChest,Is.False);
            }
            Assert.That(copies, Is.EqualTo(1));
        }

        /// <summary>A soldier can carry equipment, transfer it to a hero and receive it back without duplication.</summary>
        [Test]
        public void OrdinaryUnitInventoryTransfersPreserveIdentityAndBonuses()
        {
            var store = new ManagedUnitStore();
            using var match = new Match(classicRules: true, unitStore: store);
            var hero = store[0];
            var soldier = store[1];
            soldier.Position = soldier.Destination = hero.Position;
            store[1] = soldier;
            int maximum = match.GetUnitSpec(soldier).Health;
            int item = match.PlaceItem(ClassicItem.EagleFeather, soldier.Position);
            Assert.That(match.CanUseInventory(0, soldier.Id), Is.True);
            Assert.That(match.CanUseInventory(1, soldier.Id), Is.False);
            Assert.That(match.QueueItemPickup(0, soldier.Id, item), Is.True);
            match.Step();
            Assert.That(match.InventoryAt(0, soldier.Id, 0).Id, Is.EqualTo(item));
            Assert.That(match.GetUnitSpec(store[1]).Health, Is.EqualTo(maximum + 200));
            Assert.That(match.QueueItemUse(0, soldier.Id, 0), Is.False);
            Assert.That(match.QueueItemTransfer(0, soldier.Id, 0, soldier.Id), Is.False);
            Assert.That(match.QueueItemTransfer(0, soldier.Id, 0, hero.Id), Is.True);
            match.Step();
            Assert.That(match.InventoryAt(0, soldier.Id, 0).Empty, Is.True);
            Assert.That(match.InventoryAt(0, hero.Id, 0).Id, Is.EqualTo(item));
            Assert.That(match.GetUnitSpec(store[1]).Health, Is.EqualTo(maximum));
            Assert.That(match.QueueItemTransfer(0, hero.Id, 0, soldier.Id), Is.True);
            match.Step();
            Assert.That(match.InventoryAt(0, hero.Id, 0).Empty, Is.True);
            Assert.That(match.InventoryAt(0, soldier.Id, 0).Id, Is.EqualTo(item));
            Assert.That(match.QueueItemDrop(0, soldier.Id, 0), Is.True);
            match.Step();
            int copies = 0;
            for (int i = 0; i < match.GroundItemCount; i++)
                if (match.GroundItemAt(i).Item.Id == item) copies++;
            Assert.That(copies, Is.EqualTo(1));
        }

        /// <summary>The source unit interface is not hero-exclusive, while unsupported transport and wildlife remain separate.</summary>
        [TestCase(ClassicUnitClass.Hero, true, true)]
        [TestCase(ClassicUnitClass.GSwordsman, true, true)]
        [TestCase(ClassicUnitClass.RArcher, true, true)]
        [TestCase(ClassicUnitClass.GDruid, true, false)]
        [TestCase(ClassicUnitClass.RPriest, true, false)]
        [TestCase(ClassicUnitClass.Peasant, true, false)]
        [TestCase(ClassicUnitClass.Wagon, false, false)]
        [TestCase(ClassicUnitClass.ShipL, false, false)]
        [TestCase(ClassicUnitClass.Wolf, false, false)]
        public void SupportedCarriersAndRyeSpikesPriority(ClassicUnitClass id, bool carrier, bool military)
        {
            Assert.That(ClassicItems.CanCarry(id), Is.EqualTo(carrier));
            Assert.That(ClassicItems.IsMilitaryFoodRecipient(id), Is.EqualTo(military));
        }

        /// <summary>Active consumables can be used by an ordinary living soldier.</summary>
        [Test]
        public void SoldierUsesHealingHerbs()
        {
            var store = new ManagedUnitStore();
            using var match = new Match(classicRules: true, unitStore: store);
            var soldier = store[1]; soldier.Health = 50; store[1] = soldier;
            int item = match.PlaceItem(ClassicItem.HealingHerbs, soldier.Position);
            Assert.That(match.QueueItemPickup(0, soldier.Id, item), Is.True);
            match.Step();
            Assert.That(match.QueueItemUse(0, soldier.Id, 0), Is.True);
            match.Step();
            Assert.That(store[1].Health, Is.EqualTo(match.GetUnitSpec(store[1]).Health));
            Assert.That(match.InventoryAt(0, soldier.Id, 0).Empty, Is.True);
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

        /// <summary>Only mutual offers can establish an alliance; one player can end it without consent.</summary>
        [Test]
        public void DiplomaticOffersRequireMutualConsentAndAllowWithdrawal()
        {
            using var match = new Match(classicRules: true);
            Assert.That(match.QueueDiplomaticOffer(0,1,DiplomaticRelation.Ally), Is.True);
            Assert.That(match.DiplomaticOffer(0,1), Is.EqualTo(DiplomaticRelation.Enemy));
            match.Step();
            Assert.That(match.DiplomaticOffer(0,1), Is.EqualTo(DiplomaticRelation.Ally));
            Assert.That(match.Relation(0,1), Is.EqualTo(DiplomaticRelation.Enemy));
            Assert.That(match.QueueDiplomaticOffer(1,0,DiplomaticRelation.Neutral), Is.True);
            match.Step();
            Assert.That(match.Relation(0,1), Is.EqualTo(DiplomaticRelation.Neutral));
            Assert.That(match.QueueDiplomaticOffer(1,0,DiplomaticRelation.Ally), Is.True);
            match.Step();
            Assert.That(match.Relation(1,0), Is.EqualTo(DiplomaticRelation.Ally));
            Assert.That(match.QueueDiplomaticOffer(0,1,DiplomaticRelation.Enemy), Is.True);
            match.Step();
            Assert.That(match.IsHostile(0,1), Is.True);
            Assert.That(match.DiplomaticOffer(1,0), Is.EqualTo(DiplomaticRelation.Ally));
        }

        /// <summary>Negotiated ceasefire clears attacks through the same authoritative cleanup as direct scenario diplomacy.</summary>
        [Test]
        public void NegotiatedCeasefireCancelsTarget()
        {
            using var match = new Match(classicRules: true);
            Assert.That(match.QueueTacticalAttack(0,new[] { 0 },9), Is.True);
            Assert.That(match.QueueDiplomaticOffer(0,1,DiplomaticRelation.Neutral), Is.True);
            Assert.That(match.QueueDiplomaticOffer(1,0,DiplomaticRelation.Neutral), Is.True);
            match.Step();
            Assert.That(match.UnitAt(0).TargetId, Is.EqualTo(-1));
            Assert.That(match.IsHostile(0,1), Is.False);
        }

        /// <summary>Invalid and self-directed proposals never enter the order queue.</summary>
        [Test]
        public void InvalidDiplomaticOffersAreRejected()
        {
            using var match = new Match(classicRules: true);
            Assert.That(match.QueueDiplomaticOffer(-1,1,DiplomaticRelation.Ally), Is.False);
            Assert.That(match.QueueDiplomaticOffer(0,0,DiplomaticRelation.Ally), Is.False);
            Assert.That(match.QueueDiplomaticOffer(0,8,DiplomaticRelation.Ally), Is.False);
            Assert.That(match.QueueDiplomaticOffer(0,1,(DiplomaticRelation)99), Is.False);
        }

        [Test]
        public void StandingNearHostileSettlementDoesNotCaptureAndLoyaltyRecovers()
        {
            var store = new ManagedUnitStore();
            using var match = new Match(unitStore: store, classicRules: true);
            // Unlike an unclaimed village, an owned village must still be captured by explicit order.
            var sites=(System.Collections.Generic.List<SettlementState>)typeof(Match).GetField("settlements",
                System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(match);
            var owned=sites[2]; owned.Owner=1; sites[2]=owned;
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

        /// <summary>Unclaimed villages immediately accept a single eligible faction, with no explicit order.</summary>
        [TestCase(0,true)]
        [TestCase(1,true)]
        [TestCase(0,false)]
        [TestCase(1,false)]
        public void UnclaimedVillageCaptureUsesFieldPresence(int faction,bool spatial)
        {
            var store=new ManagedUnitStore();
            using var match=new Match(unitStore:store,classicRules:true,useSpatialGrid:spatial);
            int slot=-1;
            for (int i=0;i<store.Count;i++)
                if (store[i].Faction==faction && store[i].ClassId==ClassicUnitClass.Hero) { slot=i; break; }
            Assert.That(slot,Is.GreaterThanOrEqualTo(0));
            Assert.That(match.SettlementAt(2).Owner,Is.EqualTo(-1));
            var u=store[slot]; u.Position=u.Destination=match.SettlementAt(2).Position; store[slot]=u;
            match.Step();
            Assert.That(match.SettlementAt(2).Owner,Is.EqualTo(faction));
            Assert.That(match.SettlementAt(2).Loyalty,Is.EqualTo(100));
        }

        /// <summary>A civilian on foot can claim an unowned food village by presence, not a capture command.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void UnclaimedVillageAcceptsWalkingPeasant(bool spatial)
        {
            var store=new ManagedUnitStore();
            using var match=new Match(unitStore:store,classicRules:true,useSpatialGrid:spatial);
            var unit=store[1];
            unit.ClassId=ClassicUnitClass.Peasant;
            unit.Position=unit.Destination=match.SettlementAt(2).Position;
            store[1]=unit;
            Assert.That(match.SettlementAt(2).Owner,Is.EqualTo(-1));
            match.Step();
            Assert.That(match.SettlementAt(2).Owner,Is.EqualTo(0));
            Assert.That(match.CaptureTarget(0,unit.Id),Is.EqualTo(-1));
        }

        /// <summary>Only the neutral authored proximity claim has the wider footprint allowance.</summary>
        [TestCase(false,4500)]
        [TestCase(true,8000)]
        public void NeutralEconomicProximityRadius(bool authored,int expected)
        {
            Assert.That(Match.NeutralEconomicCaptureRadius(4500,authored),Is.EqualTo(expected));
        }

        /// <summary>Two competing field factions cannot receive the same neutral village by iteration order.</summary>
        [Test]
        public void ContestedUnclaimedVillageRemainsNeutral()
        {
            var store=new ManagedUnitStore();
            using var match=new Match(unitStore:store,classicRules:true);
            int placed=0;
            for (int i=0;i<store.Count;i++)
            {
                var u=store[i]; if (u.ClassId!=ClassicUnitClass.Hero) continue;
                u.Position=u.Destination=match.SettlementAt(2).Position; store[i]=u; placed++;
            }
            Assert.That(placed,Is.EqualTo(2));
            match.Step();
            Assert.That(match.SettlementAt(2).Owner,Is.EqualTo(-1));
        }

        [Test]
        public void HiddenCaptorRevealsOnArrival()
        {
            var store = new ManagedUnitStore();
            using var match = new Match(unitStore: store, classicRules: true);
            var sites=(System.Collections.Generic.List<SettlementState>)typeof(Match).GetField("settlements",
                System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(match);
            var owned=sites[2]; owned.Owner=1; sites[2]=owned;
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
