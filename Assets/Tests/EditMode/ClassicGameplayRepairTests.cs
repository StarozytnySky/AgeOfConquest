using System.Collections.Generic;
using System.Reflection;
using Aoc.Simulation;
using NUnit.Framework;

namespace Aoc.Tests
{
    public sealed class ClassicGameplayRepairTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        [TestCase(0,0)]
        [TestCase(9,0)]
        [TestCase(10,1)]
        [TestCase(99,9)]
        public void DamageExperienceUsesActualHealthLoss(int damage,int experience)
        {
            Assert.That(ClassicProgression.CombatExperience(damage),Is.EqualTo(experience));
        }

        [Test]
        public void NonlethalHeroStrikeGrantsExperience()
        {
            var store=new ManagedUnitStore();
            var movement=new ContactMovement();
            using var match=new Match(classicRules:true,unitStore:store,movement:movement);
            var hero=store[0]; hero.Experience=179; hero.AttackWindup=1; hero.PendingAttackTarget=9;
            hero.Cooldown=ClassicCombat.AttackPeriodTicks; store[0]=hero;
            var target=store[9]; target.ClassId=ClassicUnitClass.RGladiator; target.Health=300; target.Cooldown=100; store[9]=target;
            match.Step();
            Assert.That(match.TryGetUnit(9,out target),Is.True);
            Assert.That(target.Health,Is.LessThan(300));
            Assert.That(store[0].Experience,Is.GreaterThanOrEqualTo(180));
        }

        [Test]
        public void SmallHeroMoveCorrectionRetainsMemberSlots()
        {
            using var match=new Match(classicRules:true);
            match.QueueHeroAttach(0,0,new[]{1,2});
            Assert.That(match.QueueHeroMove(0,0,new Position(-12000,0)),Is.True);
            match.Step();
            var before1=match.UnitAt(1).Destination;
            var before2=match.UnitAt(2).Destination;
            Assert.That(match.QueueHeroMove(0,0,new Position(-11700,0)),Is.True);
            match.Step();
            Assert.That(match.UnitAt(1).Destination,Is.EqualTo(new Position(before1.X+300,before1.Z)));
            Assert.That(match.UnitAt(2).Destination,Is.EqualTo(new Position(before2.X+300,before2.Z)));
        }

        [Test]
        public void OutpostCaptureStartsWithLoyaltyWithoutHealthGate()
        {
            var store=new ManagedUnitStore();
            using var match=new Match(classicRules:true,unitStore:store);
            var sites=(List<SettlementState>)typeof(Match).GetField("settlements",PrivateInstance).GetValue(match);
            var site=sites[2]; site.Owner=1; site.Kind=SettlementKind.GallicOutpost; sites[2]=site;
            var hero=store[0]; hero.Position=hero.Destination=new Position(site.Position.X+3500,site.Position.Z); store[0]=hero;
            Assert.That(match.OutpostNeedsWeakening(2),Is.False);
            Assert.That(match.QueueCapture(0,new[]{hero.Id},2),Is.True);
            for (int i=0;i<Match.LoyaltyInterval;i++) match.Step();
            Assert.That(match.CaptureTarget(0,hero.Id),Is.EqualTo(2));
            Assert.That(match.SettlementAt(2).Loyalty,Is.LessThan(100));
        }

        [Test]
        public void ResearchPausesPaidDruidTrainingWithoutLosingProgress()
        {
            using var match=new Match(classicRules:true,matchOptions:new ClassicMatchOptions(new[]{Civilization.Gaul,Civilization.Roman}));
            int site=match.HomeSettlement(0), chamber=ClassicResearch.Find("Ritual chamber");
            match.QueueRecruit(0,site,ClassicUnitClass.GDruid);
            match.QueueRecruit(0,site,ClassicUnitClass.GDruid);
            for(int i=0;i<20;i++) match.Step();
            Assert.That(match.TryGetRecruitmentJob(0,site,SettlementService.Religion,0,out _,out int remaining,out _,out bool active),Is.True);
            Assert.That(active,Is.True);
            Assert.That(match.QueueResearch(0,site,chamber),Is.True);
            for(int i=0;i<10;i++) match.Step();
            Assert.That(match.TryGetRecruitmentJob(0,site,SettlementService.Religion,0,out _,out int paused,out _,out active),Is.True);
            Assert.That(active,Is.False);
            Assert.That(paused,Is.EqualTo(remaining));
            for(int i=0;i<15*Match.TicksPerSecond;i++) match.Step();
            Assert.That(match.HasResearch(0,site,"Ritual chamber"),Is.True);
            Assert.That(match.TryGetRecruitmentJob(0,site,SettlementService.Religion,0,out _,out int resumed,out _,out active),Is.True);
            Assert.That(active,Is.True);
            Assert.That(resumed,Is.LessThan(paused));
        }

        [Test]
        public void IdleDruidHealsNearbyFriendlyUnitWithoutOrder()
        {
            var store=new ManagedUnitStore();
            using var match=new Match(classicRules:true,unitStore:store);
            var druid=store[1]; druid.ClassId=ClassicUnitClass.GDruid;
            druid.Health=ClassicUnitCatalog.Get(druid.ClassId).Health; druid.Destination=druid.Position; store[1]=druid;
            var patient=store[2]; patient.Position=patient.Destination=druid.Position;
            patient.Health=60; store[2]=patient;
            for(int i=0;i<Match.HealPeriod;i++) match.Step();
            Assert.That(store[2].Health,Is.GreaterThan(60));
            Assert.That(store[1].Position,Is.EqualTo(druid.Position));
        }

        [Test]
        public void HungrySoldierRefillsOutsideTownCenter()
        {
            var store=new ManagedUnitStore();
            using var match=new Match(classicRules:true,unitStore:store);
            int home=match.HomeSettlement(0);
            Position center=match.SettlementAt(home).Position;
            var unit=store[1]; unit.Position=unit.Destination=new Position(center.X+8000,center.Z);
            unit.Food=0; store[1]=unit;
            int food=match.SettlementEconomyAt(home).Food;
            typeof(Match).GetMethod("ResolveSupply",PrivateInstance).Invoke(match,null);
            Assert.That(store[1].Food,Is.GreaterThan(0));
            Assert.That(match.SettlementEconomyAt(home).Food,Is.LessThan(food));
        }

        [Test]
        public void EngageNowStopsAnExistingMove()
        {
            using var match=new Match(classicRules:true);
            match.QueueMove(0,1,new Position(-12000,8000));
            match.Step();
            Assert.That(match.QueueEngageNow(0,new[]{1}),Is.True);
            match.Step();
            var unit=match.UnitAt(1);
            Assert.That(unit.Destination,Is.EqualTo(unit.Position));
        }

        private sealed class ContactMovement : IMovementBackend
        {
            public void Execute(MovementInput[] input,Position[] output,int count)
            {
                for(int i=0;i<count;i++) output[i]=MovementKernel.Advance(input[i]);
                if(count>9) output[9]=output[0];
            }
            public void Dispose() { }
        }
    }
}
