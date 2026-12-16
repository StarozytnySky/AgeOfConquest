using System;
using System.Collections.Generic;
using System.Reflection;
using Aoc.Simulation;
using NUnit.Framework;

namespace Aoc.Tests
{
    public sealed class ClassicAuditIVTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        /// <summary>Use the same infrastructure-enabled two-nation fixture as the existing Classic tests.</summary>
        private static Match CreateMatch() => new Match(classicRules:true,
            matchOptions:new ClassicMatchOptions(new[] { Civilization.Gaul, Civilization.Roman }));

        /// <summary>Set a controlled local stock without running the unrelated production clock.</summary>
        private static void SetStock(Match match,int site,bool gold,int amount)
        {
            var stocks = (List<SettlementEconomy>)typeof(Match).GetField("localEconomies",PrivateInstance).GetValue(match);
            var stock = stocks[site];
            if (gold) stock.Gold = amount; else stock.Food = amount;
            stocks[site] = stock;
        }

        /// <summary>Check the native minimum verifier and both manual load sizes.
        /// Partial loading is still a managed candidate, not an asserted native engine formula.</summary>
        [TestCase(0,250,true)]
        [TestCase(100,250,true)]
        [TestCase(250,250,true)]
        [TestCase(1000,1000,true)]
        [TestCase(100,1000,false)]
        [TestCase(1000,1000,false)]
        public void ManualMuleAcknowledgesOnlySuccessfulCreation(int stock,int requested,bool gold)
        {
            using var match = CreateMatch();
            int site = match.HomeSettlement(0);
            SetStock(match,site,gold,stock);
            Assert.That(match.LastManualCargoMule(0),Is.EqualTo(-1));
            bool expected = stock >= Match.MinimumCargoCreationStock;
            Assert.That(match.QueueCreateCargoMule(0,site,gold,requested),Is.EqualTo(expected));
            match.Step();
            int id = match.LastManualCargoMule(0);
            if (!expected)
            {
                Assert.That(id,Is.EqualTo(-1));
                return;
            }
            Assert.That(match.TryGetUnit(id,out UnitState mule),Is.True);
            Assert.That(mule.ClassId,Is.EqualTo(ClassicUnitClass.Wagon));
            Assert.That(mule.Faction,Is.Zero);
            Assert.That(gold ? mule.CargoGold : mule.CargoFood,Is.EqualTo(Math.Min(stock,requested)));
            Assert.That(match.LastManualCargoMule(1),Is.EqualTo(-1));
        }

        /// <summary>A carrier created by the automatic route pipeline must not steal local HUD selection.</summary>
        [Test]
        public void AutomaticCarrierDoesNotPublishManualSelection()
        {
            using var match = CreateMatch();
            int site = match.HomeSettlement(0);
            SetStock(match,site,true,1000);
            var orderType = typeof(Match).GetNestedType("Order",BindingFlags.NonPublic);
            object order = Activator.CreateInstance(orderType);
            orderType.GetField("Faction").SetValue(order,0);
            orderType.GetField("SettlementId").SetValue(order,site);
            orderType.GetField("ExpectedItem").SetValue(order,250);
            orderType.GetField("Append").SetValue(order,true);
            int before = match.UnitCount;
            typeof(Match).GetMethod("CreateLoadedMule",PrivateInstance).Invoke(match,new[] { order });
            Assert.That(match.UnitCount,Is.EqualTo(before+1));
            Assert.That(match.LastManualCargoMule(0),Is.EqualTo(-1));
        }

        /// <summary>The provisional interest interval is measured from the exact borrow tick.</summary>
        [Test]
        public void LoanUsesBorrowTickInsteadOfWorldSecond()
        {
            using var match = CreateMatch();
            match.Step();
            int site = match.HomeSettlement(0), start = match.Tick;
            typeof(Match).GetMethod("ApplyLoanAction",PrivateInstance).Invoke(match,new object[] { site,TownAction.TakeLoan });
            Assert.That(match.LoanOutstanding(0,site),Is.EqualTo(Match.LoanAmount));
            Assert.That(match.LoanInterestRemaining(0,site),Is.EqualTo(Match.LoanPeriod));
            var tick = typeof(Match).GetProperty("Tick");
            var resolve = typeof(Match).GetMethod("ResolveLoans",PrivateInstance);
            tick.SetValue(match,start+Match.LoanPeriod-1); resolve.Invoke(match,null);
            Assert.That(match.LoanOutstanding(0,site),Is.EqualTo(Match.LoanAmount));
            tick.SetValue(match,start+Match.LoanPeriod); resolve.Invoke(match,null);
            Assert.That(match.LoanOutstanding(0,site),Is.EqualTo(Match.LoanAmount+Match.LoanAmount*Match.LoanInterestPercent/100));
        }

        /// <summary>A partial repayment consumes exactly the available gold, without restarting the debt clock.</summary>
        [Test]
        public void LoanPartialRepaymentPreservesDueTick()
        {
            using var match = CreateMatch();
            int site = match.HomeSettlement(0);
            var apply = typeof(Match).GetMethod("ApplyLoanAction",PrivateInstance);
            apply.Invoke(match,new object[] { site,TownAction.TakeLoan });
            int due = match.LoanInterestRemaining(0,site);
            SetStock(match,site,true,1000);
            apply.Invoke(match,new object[] { site,TownAction.RepayLoan });
            Assert.That(match.LoanOutstanding(0,site),Is.EqualTo(3000));
            Assert.That(match.SettlementEconomyAt(site).Gold,Is.Zero);
            Assert.That(match.LoanInterestRemaining(0,site),Is.EqualTo(due));
        }

        /// <summary>Passengers already en route reserve seats before any additional boarding order.</summary>
        [TestCase(0,0,60)]
        [TestCase(58,1,1)]
        [TestCase(59,1,0)]
        public void BoardingReservationsReduceFreeSeats(int aboard,int reserved,int expected)
        {
            using var match = CreateMatch();
            const int ship = 99999;
            var passengers = (SortedDictionary<int,List<int>>)typeof(Match)
                .GetField("shipPassengers",PrivateInstance).GetValue(match);
            var ids = new List<int>();
            for (int i = 0; i < aboard; i++) ids.Add(10000+i);
            passengers.Add(ship,ids);
            var plans = (System.Collections.IDictionary)typeof(Match)
                .GetField("boarding",PrivateInstance).GetValue(match);
            var planType = typeof(Match).GetNestedType("BoardingPlan",BindingFlags.NonPublic);
            for (int i = 0; i < reserved; i++)
            {
                object plan = Activator.CreateInstance(planType);
                planType.GetField("Ship").SetValue(plan,ship);
                plans.Add(20000+i,plan);
            }
            int free = (int)typeof(Match).GetMethod("FreeBoardingSeats",PrivateInstance)
                .Invoke(match,new object[] { ship });
            Assert.That(free,Is.EqualTo(expected));
        }

        /// <summary>A researched helper may join a visible ritual while its first caster is still approaching.</summary>
        [Test]
        public void HelpSacrificeCanJoinPreparingRitual()
        {
            using var match = new Match(classicRules:true,matchOptions:new ClassicMatchOptions(
                new[] { Civilization.Gaul, Civilization.Roman },helpSacrificePlayers:new[] { 0 }));
            Position point = match.UnitAt(0).Position;
            var spawn = typeof(Match).GetMethod("Spawn",PrivateInstance);
            Assert.That(spawn.Invoke(match,new object[] { 0,UnitKind.Infantry,point,ClassicUnitClass.GDruid,-1 }),Is.True);
            int caster = match.UnitAt(match.UnitCount-1).Id;
            Assert.That(spawn.Invoke(match,new object[] { 0,UnitKind.Infantry,point,ClassicUnitClass.GDruid,-1 }),Is.True);
            int helper = match.UnitAt(match.UnitCount-1).Id;
            var planType = typeof(Match).GetNestedType("RitualPlan",BindingFlags.NonPublic);
            object plan = Activator.CreateInstance(planType,true);
            planType.GetField("Owner").SetValue(plan,0);
            planType.GetField("Kind").SetValue(plan,ClassicRitual.Invisibility);
            planType.GetField("Center").SetValue(plan,point);
            typeof(Match).GetMethod("AddRitualCaster",PrivateInstance).Invoke(match,new[] { plan,(object)caster });
            Assert.That(match.CanHelpSacrifice(0,helper,caster),Is.True);
            Assert.That(match.CanHelpSacrifice(0,caster,caster),Is.False);
        }

        /// <summary>Native build_catapult explicitly excludes heroes and water units.</summary>
        [Test]
        public void HeroCannotBuildCatapult()
        {
            using var match = CreateMatch();
            Position position = match.UnitAt(0).Position;
            var spawn = typeof(Match).GetMethod("Spawn",PrivateInstance);
            Assert.That(spawn.Invoke(match,new object[] { 0,UnitKind.Infantry,position,ClassicUnitClass.Hero,-1 }),Is.True);
            int id = match.UnitAt(match.UnitCount-1).Id;
            Assert.That((bool)typeof(Match).GetMethod("CanBuildCatapult",PrivateInstance).Invoke(match,new object[] { 0,id }),Is.False);
            Assert.That(match.QueueBuildCatapult(0,new[] { id },position),Is.False);
        }
    }
}
