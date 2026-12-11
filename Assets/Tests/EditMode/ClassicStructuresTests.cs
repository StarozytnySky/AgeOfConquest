using System.Collections.Generic;
using Aoc.Simulation;
using NUnit.Framework;

namespace Aoc.Tests
{
    public sealed class ClassicStructuresTests
    {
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
