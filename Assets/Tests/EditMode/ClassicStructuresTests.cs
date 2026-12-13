using System.Collections.Generic;
using System.Reflection;
using Aoc.Simulation;
using NUnit.Framework;

namespace Aoc.Tests
{
    public sealed class ClassicStructuresTests
    {
        /// <summary>Only temporary policies return to automatic at their source-derived deadline.</summary>
        [TestCase(ClassicGateMode.TemporaryOpen, ClassicGateMode.Automatic)]
        [TestCase(ClassicGateMode.TemporaryClosed, ClassicGateMode.Automatic)]
        [TestCase(ClassicGateMode.Open, ClassicGateMode.Open)]
        [TestCase(ClassicGateMode.Closed, ClassicGateMode.Closed)]
        [TestCase(ClassicGateMode.Automatic, ClassicGateMode.Automatic)]
        public void GatePolicyExpiresAtDeadline(ClassicGateMode mode, ClassicGateMode expired)
        {
            Assert.That(Match.GateOverrideTicks, Is.EqualTo(10 * Match.TicksPerSecond));
            Assert.That(Match.EffectiveGateMode(mode, 300, 299), Is.EqualTo(mode));
            Assert.That(Match.EffectiveGateMode(mode, 300, 300), Is.EqualTo(expired));
        }

        /// <summary>A queued temporary open action changes navigation and expires without modifying permanent policies.</summary>
        [Test]
        public void QueuedGateOverrideExpiresOnAutomaticPoll()
        {
            var navigation = new NavigationGrid(new bool[NavigationGrid.Columns * NavigationGrid.Rows]);
            using var match = new Match(classicRules:true, navigation:navigation,
                matchOptions:new ClassicMatchOptions(new[] { Civilization.Gaul, Civilization.Roman }));
            int x = 0, z = 0;
            var add = typeof(Match).GetMethod("AddStructure",BindingFlags.Instance | BindingFlags.NonPublic);
            int gate = (int)add.Invoke(match,new object[] { ClassicStructureKind.Gate, match.HomeSettlement(0),
                0, navigation.GetCellCenter(x,z), Match.BuildingHealth, true });
            Assert.That(match.SetGeneratedStructureFootprint(gate,true),Is.True);
            for (int i = 0; i < Match.TicksPerSecond/2-1; i++) match.Step();
            Assert.That(match.QueueGateMode(1,gate,ClassicGateMode.TemporaryOpen), Is.False);
            Assert.That(match.QueueGateMode(0,gate,(ClassicGateMode)99), Is.False);
            Assert.That(match.QueueGateMode(0,gate,ClassicGateMode.TemporaryOpen), Is.True);
            match.Step();
            Assert.That(match.StructureAt(gate).GateMode, Is.EqualTo(ClassicGateMode.TemporaryOpen));
            Assert.That(match.StructureAt(gate).GateOpen, Is.True);
            Assert.That(navigation.IsBlocked(x,z), Is.False);
            Assert.That(match.GateOverrideRemaining(gate), Is.EqualTo(Match.GateOverrideTicks));
            for (int i = 0; i < Match.GateOverrideTicks-1; i++) match.Step();
            Assert.That(match.GateOverrideRemaining(gate), Is.EqualTo(1));
            match.Step();
            Assert.That(match.StructureAt(gate).GateMode, Is.EqualTo(ClassicGateMode.Automatic));
            Assert.That(match.GateOverrideRemaining(gate), Is.Zero);
        }

        /// <summary>Destruction, repair and opening of known generated claims cannot erase another obstacle.</summary>
        [TestCase(ClassicStructureKind.Wall)]
        [TestCase(ClassicStructureKind.Gate)]
        public void GeneratedFortificationClaimIsIndependent(ClassicStructureKind kind)
        {
            var nav=new NavigationGrid(new bool[NavigationGrid.Columns*NavigationGrid.Rows]);
            using var match=new Match(classicRules:true,navigation:nav,
                matchOptions:new ClassicMatchOptions(new[]{Civilization.Gaul,Civilization.Roman}));
            var add=typeof(Match).GetMethod("AddStructure",BindingFlags.Instance|BindingFlags.NonPublic);
            int id=(int)add.Invoke(match,new object[]{kind,match.HomeSettlement(0),0,nav.GetCellCenter(0,0),Match.BuildingHealth,true});
            Assert.That(match.SetGeneratedStructureFootprint(id,true),Is.True);
            Assert.That(match.TrySetObstacle(0,0,true),Is.True);
            typeof(Match).GetMethod("DamageStructure",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(match,new object[]{id,Match.BuildingHealth});
            Assert.That(match.StructureAt(id).Alive,Is.False);
            Assert.That(nav.IsBlocked(0,0),Is.True);
            Assert.That(match.TrySetObstacle(0,0,false),Is.True);
            Assert.That(nav.IsBlocked(0,0),Is.False);
            Assert.That(match.QueueStructureRepair(0,id),Is.True);
            for (int i=0;i<3*Match.TicksPerSecond;i++) match.Step();
            Assert.That(match.StructureAt(id).Alive,Is.True);
            Assert.That(nav.IsBlocked(0,0),Is.True);
        }

        /// <summary>Catapult removal emits exactly one optional cosmetic event and preserves authoritative health.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void CatapultDestructionFeedbackIsOptional(bool presentation)
        {
            using var match=new Match(classicRules:true,matchOptions:new ClassicMatchOptions(
                new[]{Civilization.Gaul,Civilization.Roman}));
            var flags=BindingFlags.Instance|BindingFlags.NonPublic;
            Position point=match.UnitAt(0).Position;
            int id=(int)typeof(Match).GetMethod("AddStructure",flags).Invoke(match,new object[]{
                ClassicStructureKind.Catapult,-1,0,point,Match.CatapultHealth,true});
            match.SetWorldEffectPresentation(presentation);
            var damage=typeof(Match).GetMethod("DamageStructure",flags);
            damage.Invoke(match,new object[]{id,1});
            Assert.That(match.StructureAt(id).Health,Is.EqualTo(Match.CatapultHealth-1));
            Assert.That(match.WorldEffectCount,Is.Zero);
            damage.Invoke(match,new object[]{id,Match.CatapultHealth});
            damage.Invoke(match,new object[]{id,Match.CatapultHealth});
            Assert.That(match.StructureAt(id).Alive,Is.False);
            Assert.That(match.WorldEffectCount,Is.EqualTo(presentation?1:0));
            if (!presentation) return;
            var effect=match.WorldEffectAt(0);
            Assert.That(effect.Kind,Is.EqualTo(ClassicWorldEffectKind.CatapultDestroyed));
            Assert.That(effect.Owner,Is.Zero);
            Assert.That(effect.Position,Is.EqualTo(point));
            Assert.That(effect.Tick,Is.EqualTo(match.Tick));
        }

        [Test]
        public void TeutonCampUsesNativeRosterLimitsAndDoesNotDuplicateUnits()
        {
            var camp = new ClassicTeutonCamp(); int next = 0;
            Assert.That(camp.AdvanceSecond(() => next++), Is.EqualTo(18));
            for (int i = 0; i < ClassicTeutonCamp.ActiveArmy; i++) Assert.That(camp.DeployNext(), Is.EqualTo(i));
            Assert.That(camp.DeployNext(), Is.EqualTo(-1));
            Assert.That(camp.TryCapture(0,false), Is.False);
            Assert.That(camp.Return(0), Is.True);
            Assert.That(camp.Return(0), Is.False);
            Assert.That(camp.DeployNext(), Is.EqualTo(0));
            for (int i = 0; i < next; i++) Assert.That(camp.Retire(i), Is.True);
            Assert.That(camp.OutsideCount, Is.Zero);
            Assert.That(camp.TryCapture(0,true), Is.False);
            Assert.That(camp.TryCapture(0,false), Is.True);
            Assert.That(camp.Owner, Is.Zero);
            Assert.That(camp.Capacity, Is.EqualTo(20));
        }

        [Test]
        public void TeutonCampRespawnsPairsAndBoundsCapacity()
        {
            var camp = new ClassicTeutonCamp(); int next = 0;
            camp.AdvanceSecond(() => next++);
            for (int t = 0; t < 2000; t++) camp.AdvanceSecond(() => next++);
            Assert.That(camp.Count, Is.EqualTo(40));
            Assert.That(next, Is.EqualTo(40));
            Assert.That(camp.InsideCount, Is.EqualTo(40));
        }

        /// <summary>Authored tents start with the source roster without occupying player population or enabling random placement.</summary>
        [Test]
        public void AuthoredTeutonCampStartsShelteredAndDeploysAgainstNearbyPlayers()
        {
            var nations = new[] { Civilization.Gaul,Civilization.Roman };
            using var baseline = new Match(classicRules:true,matchOptions:new ClassicMatchOptions(nations));
            Assert.That(baseline.TeutonCampCount,Is.Zero);
            var home = baseline.UnitAt(0).Position;
            var point = new Position(home.X,home.Z+1000);
            using var match = new Match(classicRules:true,matchOptions:new ClassicMatchOptions(nations,teutonCamps:new[] { point }));
            Assert.That(match.TeutonCampCount,Is.EqualTo(1));
            Assert.That(match.TeutonCampAt(0).Owner,Is.EqualTo(-1));
            Assert.That(match.TeutonCampAt(0).Count,Is.EqualTo(18));
            Assert.That(match.TeutonCampAt(0).OutsideCount,Is.Zero);
            Assert.That(match.TotalLivingCount,Is.EqualTo(baseline.TotalLivingCount));
            for (int i = 0; i < Match.TicksPerSecond; i++) match.Step();
            Assert.That(match.TeutonCampAt(0).OutsideCount,Is.EqualTo(ClassicTeutonCamp.ActiveArmy));
            Assert.That(match.TeutonTroopCount(0),Is.EqualTo(match.TeutonCampAt(0).Count));
        }

        /// <summary>Preserve the death identity and original timeline without increasing player population.</summary>
        [Test]
        public void TeutonCasualtyRetainsPresentationIdentityAndExpires()
        {
            using var match = new Match(classicRules:true,matchOptions:new ClassicMatchOptions(
                new[] { Civilization.Gaul,Civilization.Roman }));
            int population = match.TotalLivingCount;
            var troop = new TeutonTroopState { Id = 17, ClassId = ClassicUnitClass.TeutonMetal,
                Position = new Position(1000,2000), Facing = new Position(0,-1), Health = 0 };
            var record = typeof(Match).GetMethod("RecordTeutonCasualty",BindingFlags.Instance | BindingFlags.NonPublic);
            record.Invoke(match,new object[] { 2,troop,-1 });
            Assert.That(match.TeutonCasualtyCount,Is.EqualTo(1));
            var casualty = match.TeutonCasualtyAt(0);
            Assert.That(casualty.Camp,Is.EqualTo(2));
            Assert.That(casualty.TroopId,Is.EqualTo(17));
            Assert.That(casualty.Owner,Is.EqualTo(-1));
            Assert.That(casualty.Position,Is.EqualTo(troop.Position));
            Assert.That(casualty.Facing,Is.EqualTo(troop.Facing));
            Assert.That(casualty.ClassId,Is.EqualTo(troop.ClassId));
            int duration = 8800*Match.TicksPerSecond/1000;
            Assert.That(casualty.IsVisibleAtTick(casualty.DeathTick-1),Is.False);
            Assert.That(casualty.IsVisibleAtTick(casualty.DeathTick+duration-1),Is.True);
            Assert.That(casualty.IsVisibleAtTick(casualty.DeathTick+duration),Is.False);
            Assert.That(match.TotalLivingCount,Is.EqualTo(population));
        }

        /// <summary>Scenario tent definitions cannot alias each other or be configured without infrastructure.</summary>
        [Test]
        public void AuthoredTeutonCampOptionsRejectInvalidDefinitions()
        {
            var nations = new[] { Civilization.Gaul,Civilization.Roman };
            var point = new Position(1000,1000);
            Assert.Throws<System.ArgumentException>(() => new ClassicMatchOptions(nations,teutonCamps:new[] { point,point }));
            Assert.Throws<System.ArgumentException>(() => new ClassicMatchOptions(nations,enableInfrastructure:false,teutonCamps:new[] { point }));
            Assert.Throws<System.ArgumentException>(() => new Match(classicRules:true,matchOptions:new ClassicMatchOptions(nations,teutonCamps:new[] { new Position(int.MaxValue,0) })));
        }

        /// <summary>Repeated authored tent simulations retain identical roster order, movement and health.</summary>
        [Test]
        public void AuthoredTeutonPatrolIsDeterministic()
        {
            var options = new ClassicMatchOptions(new[] { Civilization.Gaul,Civilization.Roman },teutonCamps:new[] { new Position(-27000,1000) });
            using var first = new Match(classicRules:true,matchOptions:options);
            using var second = new Match(classicRules:true,matchOptions:options);
            for (int t = 0; t < 80; t++) { first.Step(); second.Step(); }
            Assert.That(first.TeutonTroopCount(0),Is.EqualTo(second.TeutonTroopCount(0)));
            for (int i = 0; i < first.TeutonTroopCount(0); i++)
            {
                var a = first.TeutonTroopAt(0,i); var b = second.TeutonTroopAt(0,i);
                Assert.That(a.Id,Is.EqualTo(b.Id)); Assert.That(a.Health,Is.EqualTo(b.Health));
                Assert.That(a.Position,Is.EqualTo(b.Position)); Assert.That(a.Outside,Is.EqualTo(b.Outside));
            }
        }

        /// <summary>Generated tents are deterministic and bounded; the scenario opt-in never changes player population.</summary>
        [Test]
        public void GeneratedTeutonCampsAreBoundedAndDeterministic()
        {
            var nations = new[] { Civilization.Gaul,Civilization.Roman };
            var options = new ClassicMatchOptions(nations,generateTeutonCamps:true);
            using var first = new Match(world:WorldLayout.FromScale(2),classicRules:true,matchOptions:options);
            using var second = new Match(world:WorldLayout.FromScale(2),classicRules:true,matchOptions:options);
            Assert.That(first.TeutonCampCount,Is.InRange(1,7));
            Assert.That(second.TeutonCampCount,Is.EqualTo(first.TeutonCampCount));
            Assert.That(first.TotalLivingCount,Is.EqualTo(2*Match.StartingUnitsPerFaction));
            for (int i = 0; i < first.TeutonCampCount; i++)
            {
                Position point = first.TeutonCampAt(i).Position;
                Assert.That(first.World.Contains(point),Is.True);
                Assert.That(second.TeutonCampAt(i).Position,Is.EqualTo(point));
                for (int j = 0; j < i; j++) Assert.That(point.DistanceSquared(first.TeutonCampAt(j).Position),Is.GreaterThanOrEqualTo(46875L*46875));
            }
        }

        /// <summary>Authored and generated tent configurations cannot be combined.</summary>
        [Test]
        public void GeneratedTeutonCampOptionsRejectInvalidCombinations()
        {
            var nations = new[] { Civilization.Gaul,Civilization.Roman };
            Assert.Throws<System.ArgumentException>(() => new ClassicMatchOptions(nations,generateTeutonCamps:true,enableInfrastructure:false));
            Assert.Throws<System.ArgumentException>(() => new ClassicMatchOptions(nations,generateTeutonCamps:true,teutonCamps:new[] { new Position(1000,1000) }));
        }

        [Test]
        public void BoardingAllowsNonHostileVesselsButDoesNotGrantShipControl()
        {
            var terrain = new ProceduralTerrain(WorldLayout.FromScale(1),1729,MapFamily.Coastal);
            using var match = new Match(classicRules:true, terrain:terrain, navigation:terrain.CreateNavigation(),
                matchOptions:new ClassicMatchOptions(new[] { Civilization.Gaul, Civilization.Roman }));
            var water = terrain.Hydrology.CreateNavigation();
            Position point = default; bool found = false;
            for (int z = 0; z < water.DepthCells && !found; z++) for (int x = 0; x < water.WidthCells; x++)
                if (!water.IsBlocked(x,z)) { point = water.GetCellCenter(x,z); found = true; break; }
            Assert.That(found,Is.True);
            // Fixture only: create a battle ship on the field (holderSite = -1) without waiting for a port.
            var spawn = typeof(Match).GetMethod("Spawn",BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(spawn.Invoke(match,new object[] { 1,UnitKind.Archer,point,ClassicUnitClass.ShipL,-1 }),Is.True);
            int ship = match.UnitAt(match.UnitCount-1).Id;
            var passengers = (SortedDictionary<int,List<int>>)typeof(Match).GetField("shipPassengers",BindingFlags.Instance | BindingFlags.NonPublic).GetValue(match);
            passengers.Add(ship,new List<int>());
            Assert.That(match.CanBoardVessel(0,ship),Is.False);
            Assert.That(match.QueueDiplomacy(0,1,DiplomaticRelation.Neutral),Is.True);
            match.Step();
            Assert.That(match.CanBoardVessel(0,ship),Is.True);
            Assert.That(match.QueueShipMove(0,ship,point),Is.False);
            Assert.That(match.QueueBoardShip(0,new[] { match.UnitAt(0).Id },ship),Is.True);
            Assert.That(match.QueueDiplomacy(0,1,DiplomaticRelation.Enemy),Is.True);
            match.Step();
            Assert.That(match.CanBoardVessel(0,ship),Is.False);
        }

        [Test]
        public void TownServicesHaveStableIndependentIdentity()
        {
            using var match = new Match(classicRules: true, matchOptions: new ClassicMatchOptions(new[] { Civilization.Gaul, Civilization.Roman }));
            int site = match.HomeSettlement(0);
            var ids = new HashSet<int>();
            for (int i = 0; i < ClassicResearch.ServiceCount; i++)
            {
                int id = match.ServiceStructure(site, (SettlementService)i);
                Assert.That(id, Is.GreaterThanOrEqualTo(0));
                Assert.That(ids.Add(id), Is.True);
                Assert.That(match.StructureOwner(id), Is.EqualTo(0));
                Assert.That(match.StructureAt(id).Health, Is.EqualTo(Match.BuildingHealth));
                Assert.That(match.QueueStructureRepair(0,id), Is.False);
                Assert.That(match.QueueGateMode(0,id,ClassicGateMode.Open), Is.False);
            }
        }

        [Test]
        public void NavalReferenceConstantsAndDefenses()
        {
            var ship = ClassicUnitCatalog.Get(ClassicUnitClass.ShipL);
            Assert.That(ship.Health, Is.EqualTo(3000));
            Assert.That(ship.SlashDefense, Is.EqualTo(10));
            Assert.That(ship.PierceDefense, Is.EqualTo(15));
            Assert.That(Match.ShipCapacity, Is.EqualTo(60));
            Assert.That(Match.ShipGold, Is.EqualTo(1000));
            Assert.That(Match.ShipBuildSeconds, Is.EqualTo(20));
            Assert.That(Match.IsWaterUnit(ClassicUnitClass.ShipS), Is.True);
            Assert.That(Match.IsWaterUnit(ClassicUnitClass.Hero), Is.False);
        }

        [Test]
        public void CatapultRequiresOwnedEligibleCrewAndValidGround()
        {
            using var match = new Match(classicRules: true, matchOptions: new ClassicMatchOptions(new[] { Civilization.Gaul, Civilization.Roman }));
            var ids = new List<int>();
            for (int i = 0; i < match.UnitCount; i++)
            {
                var u = match.UnitAt(i);
                if (u.Faction == 0 && u.ClassId == ClassicUnitClass.GSwordsman) ids.Add(u.Id);
            }
            Assert.That(Match.CatapultCapacity, Is.EqualTo(10));
            Assert.That(Match.CatapultBuildPercent, Is.EqualTo(15));
            Assert.That(match.QueueBuildCatapult(0,new int[0],new Position(0,0)), Is.False);
            Assert.That(match.QueueBuildCatapult(1,ids,new Position(0,0)), Is.False);
            Assert.That(match.QueueBuildCatapult(0,ids,new Position(int.MaxValue,int.MaxValue)), Is.False);
        }
    }
}
