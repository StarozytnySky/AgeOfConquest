using Aoc.Simulation;
using NUnit.Framework;
using System.Collections.Generic;

namespace Aoc.Tests
{
    public sealed class ClassicExpansionTests
    {
        [Test]
        public void IndependentNationsAndHomesForFourPlayers()
        {
            using var match = new Match(classicRules: true, fogOfWar: true, matchOptions: new ClassicMatchOptions(new[] { Civilization.Roman, Civilization.Roman, Civilization.Gaul, Civilization.Gaul }));
            Assert.That(match.PlayerCount, Is.EqualTo(4));
            var sites = new HashSet<int>();
            for (int p = 0; p < match.PlayerCount; p++)
            {
                Assert.That(sites.Add(match.HomeSettlement(p)), Is.True);
                Assert.That(match.SettlementAt(match.HomeSettlement(p)).Owner, Is.EqualTo(p));
                Assert.That(match.LivingCount(p), Is.EqualTo(Match.StartingUnitsPerFaction));
                Assert.That(match.Fog.VisibleCells(p), Is.GreaterThan(0));
            }
            Assert.That(match.NationOf(0), Is.EqualTo(Civilization.Roman));
            Assert.That(match.NationOf(2), Is.EqualTo(Civilization.Gaul));
        }

        [Test]
        public void BilateralAllianceDoesNotChangeOtherPlayers()
        {
            using var match = new Match(classicRules: true, matchOptions: new ClassicMatchOptions(new[] { Civilization.Gaul, Civilization.Roman, Civilization.Roman }));
            Assert.That(match.QueueDiplomacy(0, 2, DiplomaticRelation.Ally), Is.True);
            match.Step();
            Assert.That(match.Relation(2, 0), Is.EqualTo(DiplomaticRelation.Ally));
            Assert.That(match.IsHostile(0, 1), Is.True);
            Assert.That(match.IsHostile(2, 1), Is.True);
        }

        [Test]
        public void GarrisonPreservesLivingIdentityAndRemovesFieldVisibility()
        {
            var store = new ManagedUnitStore();
            using var match = new Match(classicRules: true, unitStore: store);
            int site = match.HomeSettlement(0), count = match.LivingCount(0);
            UnitState hero = store[0]; hero.Position = hero.Destination = match.SettlementAt(site).Position; store[0] = hero;
            Assert.That(match.QueueGarrisonEntry(0, new[] { hero.Id }, site), Is.True);
            match.Step();
            Assert.That(match.GarrisonCount(0, site), Is.EqualTo(1));
            Assert.That(match.TryGetUnit(hero.Id, out UnitState hidden), Is.True);
            Assert.That(hidden.OnField, Is.False);
            Assert.That(match.CanSeeUnit(0, hidden), Is.False);
            Assert.That(match.TryGetGarrisonOccupant(0,site,0,out UnitState occupant),Is.True);
            Assert.That(occupant.Id,Is.EqualTo(hero.Id));
            Assert.That(occupant.OnField,Is.False);
            Assert.That(match.TryGetGarrisonOccupant(1,site,0,out _),Is.False);
            Assert.That(match.TryGetGarrisonOccupant(0,site,-1,out _),Is.False);
            Assert.That(match.TryGetGarrisonOccupant(0,site,1,out _),Is.False);
            Assert.That(match.LivingCount(0), Is.EqualTo(count));
            Assert.That(match.QueueGarrisonExit(0, site), Is.True);
            match.Step();
            Assert.That(match.TryGetUnit(hero.Id, out UnitState released) && released.OnField, Is.True);
            Assert.That(match.GarrisonCount(0, site), Is.Zero);
            Assert.That(match.TryGetGarrisonOccupant(0,site,0,out _),Is.False);
        }

        /// <summary>Release one requested occupant and never reinterpret a repeated order as the next card.</summary>
        [Test]
        public void GarrisonUnitExitUsesStableIdentity()
        {
            var store = new ManagedUnitStore();
            using var match = new Match(classicRules:true,unitStore:store);
            int site=match.HomeSettlement(0), living=match.LivingCount(0);
            UnitState first=store[0], second=store[1];
            Assert.That(first.Faction,Is.EqualTo(0));
            Assert.That(second.Faction,Is.EqualTo(0));
            first.Position=first.Destination=second.Position=second.Destination=match.SettlementAt(site).Position;
            store[0]=first; store[1]=second;
            Assert.That(match.QueueGarrisonEntry(0,new[] {first.Id,second.Id},site),Is.True);
            match.Step();
            Assert.That(match.GarrisonCount(0,site),Is.EqualTo(2));
            Assert.That(match.QueueGarrisonUnitExit(1,site,first.Id),Is.False);
            Assert.That(match.QueueGarrisonUnitExit(0,site,int.MaxValue),Is.False);
            Assert.That(match.QueueGarrisonUnitExit(0,site,second.Id),Is.True);
            Assert.That(match.QueueGarrisonUnitExit(0,site,second.Id),Is.True);
            match.Step();
            Assert.That(match.GarrisonCount(0,site),Is.EqualTo(1));
            Assert.That(match.TryGetGarrisonOccupant(0,site,0,out UnitState remaining),Is.True);
            Assert.That(remaining.Id,Is.EqualTo(first.Id));
            Assert.That(match.TryGetUnit(second.Id,out UnitState released) && released.OnField,Is.True);
            Assert.That(match.QueueGarrisonUnitExit(0,site,second.Id),Is.False);
            Assert.That(match.LivingCount(0),Is.EqualTo(living));
            Assert.That(match.QueueGarrisonExit(0,site),Is.True);
            match.Step();
            Assert.That(match.GarrisonCount(0,site),Is.Zero);
        }

        /// <summary>Ordinary occupants of the same class share one card and each hero keeps a unique card.</summary>
        [Test]
        public void GarrisonCardsGroupOrdinaryUnitsButNotHeroes()
        {
            var store = new ManagedUnitStore();
            using var match = new Match(classicRules:true,unitStore:store);
            int site = match.HomeSettlement(0);
            match.QueueRecruit(0, ClassicUnitClass.Hero);
            match.Step();
            int secondHero = store[store.Count-1].Id;
            Assert.That(store[store.Count-1].ClassId,Is.EqualTo(ClassicUnitClass.Hero));
            Assert.That(store[1].ClassId,Is.EqualTo(store[5].ClassId));
            Position center = match.SettlementAt(site).Position;
            int[] ids = { 0,1,5,secondHero };
            foreach (int id in ids)
            {
                var unit = store[id]; unit.Position = unit.Destination = center; store[id] = unit;
            }
            Assert.That(match.QueueGarrisonEntry(0,ids,site),Is.True);
            match.Step();
            Assert.That(match.GarrisonCount(0,site),Is.EqualTo(4));
            var cards = new List<Match.GarrisonCard>();
            match.CopyGarrisonCards(0,site,-1,cards);
            Assert.That(cards.Count,Is.EqualTo(3));
            Assert.That(cards.FindAll(card => card.IsHero).Count,Is.EqualTo(2));
            Assert.That(cards.FindAll(card => card.IsHero && card.Count == 0).Count,Is.EqualTo(2));
            var soldiers = cards.Find(card => !card.IsHero);
            Assert.That(soldiers.Count,Is.EqualTo(2));
            var selected = new List<int>();
            match.CopyGarrisonCardSelection(0,site,soldiers,selected);
            Assert.That(selected,Is.EquivalentTo(new[] {1,5}));
            Assert.That(match.GarrisonCount(0,site),Is.EqualTo(4), "Selecting a card must not release units.");
            Position target = match.World.Clamp(new Position(center.X+10000,center.Z));
            Assert.That(match.QueueGarrisonSelectionExit(1,site,selected,target),Is.False);
            Assert.That(match.QueueGarrisonSelectionExit(0,site,selected,new Position(int.MaxValue,int.MaxValue)),Is.False);
            Assert.That(match.QueueGarrisonSelectionExit(0,site,selected,target),Is.True);
            match.Step();
            Assert.That(match.GarrisonCount(0,site),Is.EqualTo(2));
            Assert.That(match.TryGetUnit(1,out var first) && first.OnField,Is.True);
            Assert.That(match.TryGetUnit(5,out var second) && second.OnField,Is.True);
            Assert.That(first.TacticalMode,Is.EqualTo(TacticalOrderMode.Move));
            Assert.That(second.TacticalMode,Is.EqualTo(TacticalOrderMode.Move));
            Assert.That(first.Destination,Is.Not.EqualTo(center));
            Assert.That(second.Destination,Is.Not.EqualTo(center));
            Assert.That(match.QueueGarrisonSelectionExit(0,site,selected,target),Is.False);
            match.CopyGarrisonCards(1,site,-1,cards);
            Assert.That(cards.Count,Is.Zero);
        }

        /// <summary>A held army occupies one hero card; the expanded roster displays each class
        /// and exiting that card preserves the commander and leaves unrelated troops inside.</summary>
        [Test]
        public void GarrisonHeroCardExpandsAndReleasesOnlyItsArmy()
        {
            var store = new ManagedUnitStore();
            using var match = new Match(classicRules:true,unitStore:store);
            int site = match.HomeSettlement(0);
            Position center = match.SettlementAt(site).Position;
            foreach (int id in new[] {0,1,2,5})
            {
                var unit = store[id]; unit.Position = unit.Destination = center; store[id] = unit;
            }
            Assert.That(match.QueueGarrisonEntry(0,new[] {0,1,2,5},site),Is.True);
            match.Step();
            Assert.That(match.GarrisonCount(0,site),Is.EqualTo(4));
            match.QueueHeroAttach(0,0,new[] {1,5});
            match.Step();
            Assert.That(match.HeroMemberCount(0,0),Is.EqualTo(2));
            var cards = new List<Match.GarrisonCard>();
            match.CopyGarrisonCards(0,site,-1,cards);
            Assert.That(cards.Count,Is.EqualTo(2));
            var hero = cards.Find(card => card.IsHero);
            Assert.That(hero.Count,Is.EqualTo(2));
            var selected = new List<int>();
            match.CopyGarrisonCardSelection(0,site,hero,selected);
            Assert.That(selected,Is.EquivalentTo(new[] {0,1,5}));
            match.CopyGarrisonCards(0,site,0,cards);
            Assert.That(cards.Count,Is.EqualTo(2));
            Assert.That(cards[0].Representative,Is.EqualTo(0));
            Assert.That(cards[1].Count,Is.EqualTo(2));
            Assert.That(match.GarrisonCount(0,site),Is.EqualTo(4));
            Position target = match.World.Clamp(new Position(center.X+10000,center.Z));
            Assert.That(match.QueueGarrisonSelectionExit(0,site,selected,target),Is.True);
            match.Step();
            Assert.That(match.GarrisonCount(0,site),Is.EqualTo(1));
            Assert.That(match.TryGetGarrisonOccupant(0,site,0,out var remaining),Is.True);
            Assert.That(remaining.Id,Is.EqualTo(2));
            Assert.That(match.HeroCommander(0,1),Is.EqualTo(0));
            Assert.That(match.HeroCommander(0,5),Is.EqualTo(0));
            foreach (int id in selected)
                Assert.That(match.TryGetUnit(id,out var unit) && unit.OnField,Is.True);
        }

        [Test]
        public void RomanFoodPurchaseDebitsOnlyOwnedLocalStock()
        {
            using var match = new Match(classicRules: true, matchOptions: new ClassicMatchOptions(new[] { Civilization.Roman, Civilization.Gaul }));
            int site = match.HomeSettlement(0); var before = match.SettlementEconomyAt(site);
            Assert.That(match.QueueTownAction(0, site, TownAction.BuyFood), Is.True);
            Assert.That(match.QueueTownAction(1, site, TownAction.BuyFood), Is.False);
            match.Step();
            var after = match.SettlementEconomyAt(site);
            Assert.That(after.Gold, Is.EqualTo(before.Gold - 500));
            Assert.That(after.Food, Is.EqualTo(before.Food + 500));
        }
        /// <summary>Instant food purchase does not consume, restart or block the current timed tavern job.</summary>
        [Test]
        public void RomanFoodPurchasePreservesTimedPopulationJob()
        {
            using var match = new Match(classicRules: true, matchOptions: new ClassicMatchOptions(new[] { Civilization.Roman, Civilization.Gaul }));
            int site = match.HomeSettlement(0);
            Assert.That(match.QueueTownAction(0, site, TownAction.BuyFood), Is.True);
            Assert.That(match.QueueTownAction(0, site, TownAction.BuyFood), Is.True);
            match.Step();
            Assert.That(match.QueueTownAction(0, site, TownAction.IncreasePopulation), Is.True);
            match.Step();
            int remaining = match.TownActionRemaining(0, site, TownAction.IncreasePopulation);
            var before = match.SettlementEconomyAt(site);
            Assert.That(remaining, Is.GreaterThan(0));
            Assert.That(match.TownActionRemaining(0, site, TownAction.BuyFood), Is.Zero);
            Assert.That(match.QueueTownAction(0, site, TownAction.IncreasePopulation), Is.False);
            Assert.That(match.QueueTownAction(0, site, TownAction.BuyFood), Is.True);
            match.Step();
            var after = match.SettlementEconomyAt(site);
            Assert.That(after.Gold, Is.EqualTo(before.Gold - 500));
            Assert.That(after.Food, Is.EqualTo(before.Food + 500));
            Assert.That(match.TownActionRemaining(0, site, TownAction.IncreasePopulation), Is.EqualTo(remaining - 1));
        }

        /// <summary>Several accepted instant requests cannot overspend local gold when applied in one tick.</summary>
        [Test]
        public void InstantFoodOrdersRevalidateAvailableGold()
        {
            using var match = new Match(classicRules: true, matchOptions: new ClassicMatchOptions(new[] { Civilization.Roman, Civilization.Gaul }));
            int site = match.HomeSettlement(0);
            var before = match.SettlementEconomyAt(site);
            int affordable = before.Gold / 500;
            for (int i = 0; i < affordable + 2; i++) Assert.That(match.QueueTownAction(0, site, TownAction.BuyFood), Is.True);
            match.Step();
            var after = match.SettlementEconomyAt(site);
            Assert.That(after.Gold, Is.EqualTo(before.Gold - affordable * 500));
            Assert.That(after.Food, Is.EqualTo(before.Food + affordable * 500));
        }
    }
}
