using System.Collections.Generic;
using System.Reflection;
using Aoc.Simulation;
using NUnit.Framework;

namespace Aoc.Tests
{
    public sealed class ClassicStructuresTests
    {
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
            // Fixture only: create a battle ship without waiting for a port's build and economy.
            var spawn = typeof(Match).GetMethod("Spawn",BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(spawn.Invoke(match,new object[] { 1,UnitKind.Archer,point,ClassicUnitClass.ShipL }),Is.True);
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
