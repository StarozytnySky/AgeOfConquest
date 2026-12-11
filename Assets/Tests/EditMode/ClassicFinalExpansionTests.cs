using Aoc.Simulation;
using NUnit.Framework;

namespace Aoc.Tests
{
    public sealed class ClassicFinalExpansionTests
    {
        [Test]
        public void SharedTacticalControlIsOptInAndDoesNotTransferOwnership()
        {
            using var match = new Match(classicRules:true,matchOptions:new ClassicMatchOptions(
                new[] { Civilization.Gaul,Civilization.Roman,Civilization.Gaul },teams:new[] { 0,0,1 },sharedControl:true));
            int ally = -1, enemy = -1;
            for (int i = 0; i < match.UnitCount; i++)
            {
                var unit = match.UnitAt(i);
                if (unit.Faction == 1 && unit.ClassId == ClassicUnitClass.RHastatus) ally = unit.Id;
                if (unit.Faction == 2 && unit.ClassId == ClassicUnitClass.GSwordsman) enemy = unit.Id;
            }
            Assert.That(ally,Is.GreaterThanOrEqualTo(0)); Assert.That(enemy,Is.GreaterThanOrEqualTo(0));
            Assert.That(match.QueueTacticalGround(0,new[] { enemy },TacticalOrderMode.Move,new Position(0,0)),Is.False);
            Assert.That(match.QueueTacticalGround(0,new[] { ally },TacticalOrderMode.Move,new Position(0,0)),Is.True);
            match.Step();
            Assert.That(match.TryGetUnit(ally,out UnitState moved),Is.True);
            Assert.That(moved.Faction,Is.EqualTo(1));
            Assert.That(moved.TacticalMode,Is.EqualTo(TacticalOrderMode.Move));
            Assert.That(match.QueueDiplomacy(0,1,DiplomaticRelation.Neutral),Is.True);
            match.Step();
            Assert.That(match.TryGetUnit(ally,out UnitState stopped),Is.True);
            Assert.That(stopped.Destination,Is.EqualTo(stopped.Position));
            Assert.That(match.CanControlUnit(0,stopped),Is.False);
        }

        [Test]
        public void SharedControlDefaultsToDisabled()
        {
            using var match = new Match(classicRules:true,matchOptions:new ClassicMatchOptions(
                new[] { Civilization.Gaul,Civilization.Roman,Civilization.Gaul },teams:new[] { 0,0,1 }));
            Assert.That(match.CanShareTacticalControl(0,1),Is.False);
        }

        [Test]
        public void WildlifeReferenceValuesAndRecruitmentIsolation()
        {
            Assert.That(Match.BeastControlToll,Is.EqualTo(2));
            Assert.That(Match.BeastControlSight,Is.EqualTo(1500));
            var research = ClassicResearch.At(ClassicResearch.Find("Beast control"));
            Assert.That(research.Gold,Is.EqualTo(250)); Assert.That(research.Seconds,Is.EqualTo(20));
            Assert.That(ClassicUnitCatalog.Get(ClassicUnitClass.Wolf).Health,Is.EqualTo(240));
            Assert.That(ClassicUnitCatalog.Get(ClassicUnitClass.Eagle).ReferenceSpeed,Is.EqualTo(180));
            Assert.That(ClassicUnitCatalog.Get(ClassicUnitClass.Crow).Sight,Is.EqualTo(900));
            Assert.That(Match.IsFlyingAnimal(ClassicUnitClass.Deer),Is.False);
            Assert.That(Match.IsFlyingAnimal(ClassicUnitClass.Eagle),Is.True);
            Assert.That(ClassicUnitCatalog.CanRecruit(Civilization.Gaul,ClassicUnitClass.Eagle),Is.False);
            Assert.That(ClassicSupply.FoodCapacity(ClassicUnitClass.Wolf),Is.Zero);
        }

        [Test]
        public void NeutralWildlifeDoesNotOccupyPlayerPopulation()
        {
            using var match = new Match(classicRules:true,matchOptions:new ClassicMatchOptions(new[] { Civilization.Gaul,Civilization.Roman }));
            Assert.That(match.WildlifeCount,Is.GreaterThan(0));
            Assert.That(match.TotalLivingCount,Is.EqualTo(2*Match.StartingUnitsPerFaction));
            for (int i = 0; i < match.WildlifeCount; i++) Assert.That(match.WildlifeAt(i).Neutral,Is.True);
        }

        [Test]
        public void SiegeScatterIsRepeatableAndBounded()
        {
            Position center = new Position(0,0);
            long radius = Match.CatapultVariationRadius * ClassicUnitCatalog.MillimetersPerReferenceUnit;
            for (int tick = 0; tick < 256; tick++)
            {
                Position point = Match.CatapultScatter(WorldLayout.Prototype,center,7,tick);
                Assert.That(point,Is.EqualTo(Match.CatapultScatter(WorldLayout.Prototype,center,7,tick)));
                Assert.That(point.DistanceSquared(center),Is.LessThanOrEqualTo(radius*radius));
            }
            Assert.That(Match.CatapultSplashRadius,Is.EqualTo(100));
        }
    }
}
