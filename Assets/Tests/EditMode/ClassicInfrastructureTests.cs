using Aoc.Simulation;
using NUnit.Framework;

namespace Aoc.Tests
{
    public sealed class ClassicInfrastructureTests
    {
        /// <summary>Exercise the real planner starting with empty garrisons and no scripted player actions.</summary>
        [TestCase(Civilization.Gaul, ClassicAiDifficulty.Easy, true)]
        [TestCase(Civilization.Roman, ClassicAiDifficulty.Normal, true)]
        [TestCase(Civilization.Gaul, ClassicAiDifficulty.Hard, false)]
        [TestCase(Civilization.Roman, ClassicAiDifficulty.Expert, false)]
        public void AiMobilizesAndCapturesFromEmptyStart(Civilization nation, ClassicAiDifficulty difficulty, bool fog)
        {
            var options = new ClassicMatchOptions(new[] { Civilization.Gaul, nation }, disableWildlife:true,
                difficulties:new[] { ClassicAiDifficulty.Normal, difficulty });
            using var match = new Match(classicRules:true, fogOfWar:fog, matchOptions:options);
            Assert.That(match.LivingCount(1), Is.Zero);
            bool field = false, capturing = false, expanded = false;
            for (int tick = 0; tick < 150 * Match.TicksPerSecond && match.Result == MatchResult.Running; tick++)
            {
                match.Step();
                for (int i = 0; i < match.UnitCount; i++)
                {
                    var unit = match.UnitAt(i);
                    if (unit.Faction != 1 || !unit.OnField) continue;
                    field = true;
                    int site = match.CaptureTarget(1, unit.Id);
                    if (site < 0) continue;
                    Assert.That(match.TryGetKnownSettlement(1,site,out _,out _), Is.True);
                    capturing = true;
                }
                for (int site = 0; site < match.SettlementCount; site++)
                    if (site != match.HomeSettlement(1) && match.SettlementAt(site).Owner == 1) expanded = true;
                if (field && capturing && expanded) break;
            }
            Assert.That(field, Is.True, "Recruits remained inside the garrison.");
            Assert.That(capturing, Is.True, "The planner never issued a capture order.");
            Assert.That(expanded, Is.True, "No territory changed hands.");
            Assert.That(match.LivingCount(0), Is.Zero);
        }

        /// <summary>A lone defender must respond before recruitment and without a commander.</summary>
        [Test]
        public void AiDefendsWithOneSoldierBeforeRecruitment()
        {
            using var match = new Match(classicRules:true, matchOptions:new ClassicMatchOptions(
                new[] { Civilization.Gaul, Civilization.Roman }, disableWildlife:true));
            var spawn = typeof(Match).GetMethod("Spawn",System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var home = match.SettlementAt(match.HomeSettlement(1)).Position;
            Assert.That(spawn.Invoke(match,new object[] { 1,UnitKind.Infantry,home,ClassicUnitClass.RHastatus,-1 }),Is.True);
            int defender = match.UnitAt(match.UnitCount - 1).Id;
            Assert.That(spawn.Invoke(match,new object[] { 0,UnitKind.Infantry,new Position(home.X-13000,home.Z),ClassicUnitClass.GSwordsman,-1 }),Is.True);
            for (int i = 0; i < 2 * Match.TicksPerSecond; i++) match.Step();
            Assert.That(match.GetTacticalMode(1,defender), Is.EqualTo(TacticalOrderMode.AttackTarget));
            Assert.That(match.CaptureTarget(1,defender), Is.EqualTo(-1));
        }

        /// <summary>Check that an actual generated walled start can discover and take a village through fog.</summary>
        [TestCase(Civilization.Gaul)]
        [TestCase(Civilization.Roman)]
        public void AiExpandsBeyondGeneratedWalls(Civilization nation)
        {
            var options = new ClassicMatchOptions(new[] { Civilization.Gaul,nation },
                disableWildlife:true,disableRuins:true,disableStonehenge:true);
            var world = WorldLayout.ForSkirmishScale(4,true,options);
            Assert.That(WorldMapGeneration.TryGenerate(world,1729,MapFamily.Continent,ForestDensity.Normal,
                SettlementDensity.Classic,5,4,out var map,out _,players:2,plannedStarts:true), Is.True);
            using var match = new Match(navigation:map.Roads.CreateClassicNavigation(),terrain:map.Terrain,
                fogOfWar:true,classicRules:true,matchOptions:options,generatedRoads:map.Roads);
            for (int i = 0; i < 240 * Match.TicksPerSecond && match.Result == MatchResult.Running; i++)
            {
                match.Step();
                for (int site = 0; site < match.SettlementCount; site++)
                    if (site != match.HomeSettlement(1) && match.SettlementAt(site).Owner == 1) return;
            }
            Assert.Fail("No expansion within four simulated minutes.");
        }

        /// <summary>A closed enemy gate must receive a real hit through fog, not just a queued order.</summary>
        [Test]
        public void AiReachesAndDamagesGeneratedGate()
        {
            var options = new ClassicMatchOptions(new[] { Civilization.Gaul,Civilization.Roman },
                disableWildlife:true,disableRuins:true,disableStonehenge:true);
            var world = WorldLayout.ForSkirmishScale(4,true,options);
            Assert.That(WorldMapGeneration.TryGenerate(world,1729,MapFamily.Continent,ForestDensity.Normal,
                SettlementDensity.Classic,5,4,out var map,out _,players:2,plannedStarts:true), Is.True);
            using var match = new Match(navigation:map.Roads.CreateClassicNavigation(),terrain:map.Terrain,
                fogOfWar:true,classicRules:true,matchOptions:options,generatedRoads:map.Roads);
            int home = match.HomeSettlement(0);
            Assert.That(match.TryGetKnownSettlement(1,home,out _,out _), Is.False);
            for (int tick = 0; tick < 750 * Match.TicksPerSecond && match.Result == MatchResult.Running; tick++)
            {
                match.Step();
                if (tick % Match.TicksPerSecond != 0) continue;
                for (int i = 0; i < match.StructureCount; i++)
                {
                    var building = match.StructureAt(i);
                    if (building.Site == home && building.Kind == ClassicStructureKind.Gate &&
                        building.Health < building.MaximumHealth) return;
                }
            }
            Assert.Fail("The army did not damage a gate.");
        }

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

        [TestCase(ClassicUnitClass.Hero, SettlementService.Arena)]
        [TestCase(ClassicUnitClass.GSwordsman, SettlementService.Barracks)]
        public void RecruitStartsAtItsActualBuilding(ClassicUnitClass id, SettlementService service)
        {
            using var match = new Match(classicRules:true,matchOptions:new ClassicMatchOptions(new[] { Civilization.Gaul,Civilization.Roman }));
            int site=match.HomeSettlement(0), lastId=-1;
            for (int i=0;i<match.UnitCount;i++) lastId=System.Math.Max(lastId,match.UnitAt(i).Id);
            int structure=match.ServiceStructure(site,service);
            Assert.That(structure,Is.GreaterThanOrEqualTo(0));
            Position origin=match.StructureAt(structure).Position;
            Assert.That(origin.DistanceSquared(match.SettlementAt(site).Position),Is.GreaterThan((long)ClassicSupply.ArrivalRadius*ClassicSupply.ArrivalRadius));
            match.QueueRecruit(0,site,id);
            for (int i=0;i<=ClassicRecruitment.Spec(id).Seconds*Match.TicksPerSecond;i++) match.Step();
            UnitState unit=default;
            bool found=false;
            for (int i=0;i<match.UnitCount;i++)
            {
                var candidate=match.UnitAt(i);
                if (candidate.Id<=lastId || candidate.Faction!=0 || candidate.ClassId!=id) continue;
                unit=candidate; found=true; break;
            }
            Assert.That(found,Is.True);
            Assert.That(unit.OnField,Is.True);
            Assert.That(unit.Position,Is.EqualTo(origin));
            Assert.That(match.RecruitmentPending(0,site,service),Is.Zero);
            match.Step();
            Assert.That(match.TryGetUnit(unit.Id,out var moving),Is.True);
            Assert.That(moving.OnField,Is.True);
            Assert.That(moving.Destination,Is.EqualTo(match.SettlementAt(site).Position));
        }

        [Test]
        public void CancelRecruitmentPreservesOtherJobsAndRefundsOnlyOnce()
        {
            using var match = new Match(classicRules:true,matchOptions:new ClassicMatchOptions(new[] { Civilization.Gaul,Civilization.Roman }));
            int site=match.HomeSettlement(0);
            var before=match.SettlementEconomyAt(site);
            match.QueueRecruit(0,site,ClassicUnitClass.GSwordsman);
            match.QueueRecruit(0,site,ClassicUnitClass.GArcher);
            match.QueueRecruit(0,site,ClassicUnitClass.GSwordsman);
            match.Step();
            Assert.That(match.RecruitmentClassPending(0,site,ClassicUnitClass.GSwordsman,out bool active,out int remaining,out int duration),Is.EqualTo(2));
            Assert.That(active,Is.True);
            Assert.That(remaining,Is.EqualTo(duration));
            Assert.That(match.QueueCancelRecruitment(1,site,ClassicUnitClass.GSwordsman),Is.False);
            Assert.That(match.QueueCancelRecruitment(0,site,ClassicUnitClass.GSwordsman),Is.True);
            match.Step();
            Assert.That(match.RecruitmentClassPending(0,site,ClassicUnitClass.GSwordsman,out _,out _,out _),Is.EqualTo(1));
            Assert.That(match.QueueCancelRecruitment(0,site,ClassicUnitClass.GSwordsman),Is.True);
            Assert.That(match.QueueCancelRecruitment(0,site,ClassicUnitClass.GSwordsman),Is.True);
            match.Step();
            Assert.That(match.SettlementEconomyAt(site).Gold,Is.EqualTo(before.Gold-40));
            Assert.That(match.SettlementEconomyAt(site).Population,Is.EqualTo(before.Population-1));
            Assert.That(match.TryGetRecruitmentProgress(0,site,SettlementService.Barracks,out var head,out _,out _),Is.True);
            Assert.That(head,Is.EqualTo(ClassicUnitClass.GArcher));
        }

        /// <summary>Clicking the first displayed job cancels that job only, even when the class is queued again.</summary>
        [Test]
        public void CancelExactRecruitmentCardKeepsLaterSameClassAndOtherService()
        {
            using var match=new Match(classicRules:true,matchOptions:new ClassicMatchOptions(new[]{Civilization.Gaul,Civilization.Roman}));
            int site=match.HomeSettlement(0);
            var before=match.SettlementEconomyAt(site);
            match.QueueRecruit(0,site,ClassicUnitClass.GSwordsman);
            match.Step();
            match.QueueRecruit(0,site,ClassicUnitClass.GArcher);
            match.QueueRecruit(0,site,ClassicUnitClass.GSwordsman);
            match.QueueRecruit(0,site,ClassicUnitClass.Hero);
            match.Step();
            Assert.That(match.RecruitmentPending(0,site,SettlementService.Barracks),Is.EqualTo(3));
            Assert.That(match.RecruitmentPending(0,site,SettlementService.Arena),Is.EqualTo(1));
            Assert.That(match.QueueCancelRecruitmentJob(1,site,SettlementService.Barracks,0),Is.False);
            Assert.That(match.QueueCancelRecruitmentJob(0,site,SettlementService.Barracks,0),Is.True);
            Assert.That(match.QueueCancelRecruitmentJob(0,site,SettlementService.Barracks,0),Is.True);
            match.Step();
            Assert.That(match.RecruitmentPending(0,site,SettlementService.Barracks),Is.EqualTo(2));
            Assert.That(match.TryGetRecruitmentProgress(0,site,SettlementService.Barracks,out var head,out _,out _),Is.True);
            Assert.That(head,Is.EqualTo(ClassicUnitClass.GArcher));
            Assert.That(match.TryGetRecruitmentJob(0,site,SettlementService.Barracks,1,out var tail,out _,out _,out _),Is.True);
            Assert.That(tail,Is.EqualTo(ClassicUnitClass.GSwordsman));
            Assert.That(match.RecruitmentPending(0,site,SettlementService.Arena),Is.EqualTo(1));
            Assert.That(match.SettlementEconomyAt(site).Gold,Is.EqualTo(before.Gold-900));
            Assert.That(match.SettlementEconomyAt(site).Population,Is.EqualTo(before.Population-2));
        }

        [Test]
        public void CancelHeroTrainingReturnsReservation()
        {
            using var match = new Match(classicRules:true,matchOptions:new ClassicMatchOptions(new[] { Civilization.Gaul,Civilization.Roman }));
            int site=match.HomeSettlement(0), count=match.LivingCount(0);
            int gold=match.SettlementEconomyAt(site).Gold;
            match.QueueRecruit(0,site,ClassicUnitClass.Hero);
            match.Step();
            Assert.That(match.QueueCancelRecruitment(0,site,ClassicUnitClass.Hero),Is.True);
            match.Step();
            Assert.That(match.SettlementEconomyAt(site).Gold,Is.EqualTo(gold));
            Assert.That(match.RecruitmentPending(0,site,SettlementService.Arena),Is.Zero);
            Assert.That(match.LivingCount(0),Is.EqualTo(count));
        }

        [Test]
        public void BlacksmithProgressAndCancellationAreCommandSpecific()
        {
            using var match = new Match(classicRules:true,matchOptions:new ClassicMatchOptions(new[] { Civilization.Gaul,Civilization.Roman }));
            int site=match.HomeSettlement(0), index=ClassicResearch.Find("Steel Weapons"), other=ClassicResearch.Find("Gaul Axeman");
            int gold=match.SettlementEconomyAt(site).Gold;
            Assert.That(match.QueueResearch(0,site,index),Is.True);
            match.Step();
            Assert.That(match.TryGetResearchProgress(0,site,index,out int remaining,out int duration),Is.True);
            Assert.That(remaining,Is.EqualTo(30*Match.TicksPerSecond));
            Assert.That(remaining,Is.EqualTo(duration));
            Assert.That(match.TryGetResearchProgress(0,site,other,out _,out _),Is.False);
            Assert.That(match.QueueCancelResearch(0,site,other),Is.False);
            Assert.That(match.QueueCancelResearch(1,site,index),Is.False);
            Assert.That(match.QueueCancelResearch(0,site,index),Is.True);
            Assert.That(match.QueueCancelResearch(0,site,index),Is.True);
            match.Step();
            Assert.That(match.TryGetResearchProgress(0,site,index,out _,out _),Is.False);
            Assert.That(match.SettlementEconomyAt(site).Gold,Is.EqualTo(gold));
            Assert.That(match.HasResearch(0,site,"Steel Weapons"),Is.False);
            Assert.That(match.GetResearchStatus(0,site,index),Is.EqualTo(ResearchStatus.Available));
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

        /// <summary>AI selects a valid idle local producer, rather than repeatedly filling a busy service.</summary>
        [Test]
        public void AiRecruitmentUsesIdleOwnedStronghold()
        {
            using var match = new Match(classicRules:true,matchOptions:new ClassicMatchOptions(new[]{Civilization.Gaul,Civilization.Roman}));
            int home = match.HomeSettlement(0);
            Assert.That(match.FindAiRecruitmentSite(0, ClassicUnitClass.GSwordsman), Is.EqualTo(home));
            Assert.That(match.FindAiRecruitmentSite(0, ClassicUnitClass.RHastatus), Is.EqualTo(-1));
            match.QueueRecruit(0, home, ClassicUnitClass.GSwordsman);
            match.Step();
            Assert.That(match.RecruitmentPending(0, home, SettlementService.Barracks), Is.EqualTo(1));
            Assert.That(match.FindAiRecruitmentSite(0, ClassicUnitClass.GSwordsman), Is.EqualTo(-1));
            Assert.That(match.FindAiRecruitmentSite(0, ClassicUnitClass.Hero), Is.EqualTo(home));
        }

        /// <summary>Paid hero training pauses while the town holder has no free space.</summary>
        [Test]
        public void HeroRecruitmentWaitsForHolderCapacity()
        {
            using var match = new Match(classicRules:true,matchOptions:new ClassicMatchOptions(new[]{Civilization.Gaul,Civilization.Roman}));
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            int home = match.HomeSettlement(0);
            match.QueueRecruit(0, home, ClassicUnitClass.Hero);
            match.Step();
            Assert.That(match.TryGetRecruitmentProgress(0,home,SettlementService.Arena,out _,out int remaining,out _), Is.True);
            var holders = (System.Collections.Generic.List<int>[])typeof(Match).GetField("garrisons",flags).GetValue(match);
            // Isolate capacity from the cost of spawning 10,000 actual troops; run only recruitment.
            var occupants = holders[home];
            for (int i=0;i<Match.TownHallCapacity;i++) occupants.Add(-1);
            typeof(Match).GetProperty("Tick").GetSetMethod(true).Invoke(match,new object[]{match.Tick+1});
            typeof(Match).GetMethod("ResolveRecruitment",flags).Invoke(match,null);
            Assert.That(match.TryGetRecruitmentProgress(0,home,SettlementService.Arena,out _,out int paused,out _), Is.True);
            Assert.That(paused, Is.EqualTo(remaining));
            occupants.Clear();
            typeof(Match).GetProperty("Tick").GetSetMethod(true).Invoke(match,new object[]{match.Tick+1});
            typeof(Match).GetMethod("ResolveRecruitment",flags).Invoke(match,null);
            Assert.That(match.TryGetRecruitmentProgress(0,home,SettlementService.Arena,out _,out int resumed,out _), Is.True);
            Assert.That(resumed, Is.EqualTo(remaining-1));
        }

        /// <summary>Source Normal/Hard donation reserves 250 food; Easy does not donate.</summary>
        [TestCase(ClassicAiDifficulty.Easy, 1050, false)]
        [TestCase(ClassicAiDifficulty.Normal, 1049, false)]
        [TestCase(ClassicAiDifficulty.Normal, 1050, true)]
        [TestCase(ClassicAiDifficulty.Hard, 1050, true)]
        public void AiPopulationDonationRespectsProfile(ClassicAiDifficulty difficulty,int food,bool expected)
        {
            using var match = new Match(classicRules:true,matchOptions:new ClassicMatchOptions(new[]{Civilization.Gaul,Civilization.Roman},
                difficulties:new[]{ClassicAiDifficulty.Normal,difficulty}));
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            int home=match.HomeSettlement(1);
            var stocks=(System.Collections.Generic.List<SettlementEconomy>)typeof(Match).GetField("localEconomies",flags).GetValue(match);
            var stock=stocks[home]; stock.Food=food; stocks[home]=stock;
            typeof(Match).GetMethod("PlanAiSettlementEconomy",flags).Invoke(match,new object[]{1});
            match.Step();
            Assert.That(match.TownActionRemaining(1,home,TownAction.IncreasePopulation)>0,Is.EqualTo(expected));
            Assert.That(stocks[home].Food,Is.EqualTo(food-(expected?800:0)));
        }

        /// <summary>Only the hard Roman profile buys food under the source minimum stock thresholds.</summary>
        [TestCase(ClassicAiDifficulty.Normal,3000,99,false)]
        [TestCase(ClassicAiDifficulty.Hard,2999,99,false)]
        [TestCase(ClassicAiDifficulty.Hard,3000,100,false)]
        [TestCase(ClassicAiDifficulty.Hard,3000,99,true)]
        public void AiBuysFoodOnlyWhenEligible(ClassicAiDifficulty difficulty,int gold,int food,bool expected)
        {
            using var match = new Match(classicRules:true,matchOptions:new ClassicMatchOptions(new[]{Civilization.Gaul,Civilization.Roman},
                difficulties:new[]{ClassicAiDifficulty.Normal,difficulty}));
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            int home=match.HomeSettlement(1);
            var stocks=(System.Collections.Generic.List<SettlementEconomy>)typeof(Match).GetField("localEconomies",flags).GetValue(match);
            var stock=stocks[home]; stock.Gold=gold; stock.Food=food; stocks[home]=stock;
            typeof(Match).GetMethod("PlanAiSettlementEconomy",flags).Invoke(match,new object[]{1});
            match.Step();
            Assert.That(stocks[home].Gold,Is.EqualTo(gold-(expected?500:0)));
            Assert.That(stocks[home].Food,Is.EqualTo(food+(expected?500:0)));
        }
    }
}
