using Aoc.Simulation;
using NUnit.Framework;

namespace Aoc.Tests
{
    public sealed class ClassicFinalExpansionTests
    {
        /// <summary>Authored scatter uses the same source-space scale as catapult range, without changing generated worlds.</summary>
        [TestCase(false,5000)]
        [TestCase(true,3125)]
        public void CatapultScatterUsesWorldScale(bool authored,int expectedRadius)
        {
            var center = new Position(0,0);
            Assert.That(ClassicUnitCatalog.ReferenceDistance(Match.CatapultVariationRadius,authored),Is.EqualTo(expectedRadius));
            long largest = 0;
            for (int tick=0;tick<256;tick++)
            {
                var point = Match.CatapultScatter(WorldLayout.Prototype,center,7,tick,authored);
                long distance = point.DistanceSquared(center);
                Assert.That(distance,Is.LessThanOrEqualTo((long)expectedRadius*expectedRadius));
                Assert.That(point,Is.EqualTo(Match.CatapultScatter(WorldLayout.Prototype,center,7,tick,authored)));
                largest = System.Math.Max(largest,distance);
            }
            Assert.That(largest,Is.GreaterThan((long)expectedRadius*expectedRadius/2));
        }

        /// <summary>Named hero sight overrides affect the fog radius without changing ordinary hero stats.</summary>
        [TestCase("Keltill",500,4)]
        [TestCase("larax",500,4)]
        [TestCase("GHero01",600,5)]
        [TestCase(null,600,5)]
        public void NativeHeroSightReference(string source,int sight,int cells)
        {
            var hero = new UnitState { ClassId = ClassicUnitClass.Hero, Kind = UnitKind.Hero };
            Assert.That(ClassicUnitCatalog.SightReference(hero.ClassId,source),Is.EqualTo(sight));
            Assert.That(ClassicUnitCatalog.SightCells(hero,true,source),Is.EqualTo(cells));
            Assert.That(ClassicUnitCatalog.SightCells(hero,false),Is.EqualTo(8));
        }

        /// <summary>Only Mist consumes once per loop animation, after the initial one-shot.</summary>
        [TestCase(ClassicRitual.CloudOfPlague,30,60)]
        [TestCase(ClassicRitual.GhoulSummoning,20,20)]
        [TestCase(ClassicRitual.Invisibility,20,20)]
        [TestCase(ClassicRitual.BeastControl,20,20)]
        public void NativeRitualTiming(ClassicRitual kind,int interval,int first)
        {
            Assert.That(Match.RitualPulseInterval(kind),Is.EqualTo(interval));
            Assert.That(Match.RitualFirstPulseDelay(kind),Is.EqualTo(first));
        }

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
        public void NeutralMovementIsDeterministicAndBounded()
        {
            var options = new ClassicMatchOptions(new[] { Civilization.Gaul, Civilization.Roman });
            using var first = new Match(classicRules:true,matchOptions:options);
            using var second = new Match(classicRules:true,matchOptions:options);
            Assert.That(first.WildlifeCount,Is.GreaterThan(0));
            var initial = new Position[first.WildlifeCount];
            for (int i = 0; i < initial.Length; i++) initial[i] = first.WildlifeAt(i).Position;
            for (int t = 0; t < 120; t++) { first.Step(); second.Step(); }
            bool moved = false;
            for (int i = 0; i < initial.Length; i++)
            {
                var animal = first.WildlifeAt(i);
                Assert.That(animal.Position,Is.EqualTo(second.WildlifeAt(i).Position));
                Assert.That(animal.Position,Is.EqualTo(first.World.Clamp(animal.Position)));
                moved |= !initial[i].Equals(animal.Position);
            }
            Assert.That(moved,Is.True);
        }

        /// <summary>Close deer prey is damaged by a neutral wolf without adding either animal to player population.</summary>
        [Test]
        public void NeutralWolfHuntsNearbyDeer()
        {
            using var match = new Match(world:WorldLayout.FromScale(4),classicRules:true,
                matchOptions:new ClassicMatchOptions(new[] { Civilization.Gaul,Civilization.Roman }));
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var animals = (System.Collections.Generic.List<WildlifeState>)typeof(Match).GetField("wildlife",flags).GetValue(match);
            animals.Clear();
            var add = typeof(Match).GetMethod("AddNeutralAnimal",flags);
            var point = new Position(0,match.World.HalfDepth-1000);
            add.Invoke(match,new object[] { ClassicUnitClass.Wolf,point,0 });
            add.Invoke(match,new object[] { ClassicUnitClass.Deer,point,1 });
            int before = match.TotalLivingCount;
            match.Step();
            Assert.That(match.WildlifeAt(1).Health,Is.LessThan(ClassicUnitCatalog.Get(ClassicUnitClass.Deer).Health));
            Assert.That(match.TotalLivingCount,Is.EqualTo(before));
        }

        /// <summary>The native random-map restriction flags suppress the corresponding initial objects.</summary>
        [Test]
        public void OptionalMapObjectsCanBeDisabled()
        {
            var options = new ClassicMatchOptions(new[] { Civilization.Gaul,Civilization.Roman },disableWildlife:true,disableRuins:true,disableStonehenge:true);
            using var match = new Match(classicRules:true,matchOptions:options);
            Assert.That(match.WildlifeCount,Is.Zero);
            Assert.That(match.RuinCount,Is.Zero);
            Assert.That(match.HasStonehenge,Is.False);
            Assert.That(match.TeutonCampCount,Is.Zero);
        }

        /// <summary>Small maps seed complete groups with class-specific sizes from the original placement table.</summary>
        [Test]
        public void SmallMapWildlifeGroupsHaveReferenceSizes()
        {
            using var match = new Match(classicRules:true,matchOptions:new ClassicMatchOptions(new[] { Civilization.Gaul,Civilization.Roman }));
            var groups = new System.Collections.Generic.Dictionary<int,int>();
            var classes = new System.Collections.Generic.Dictionary<int,ClassicUnitClass>();
            for (int i = 0; i < match.WildlifeCount; i++)
            {
                var animal = match.WildlifeAt(i);
                groups.TryGetValue(animal.PackId,out int count);
                groups[animal.PackId] = count+1;
                classes[animal.PackId] = animal.ClassId;
            }
            Assert.That(groups.Count,Is.GreaterThan(0));
            foreach (var group in groups)
            {
                switch (classes[group.Key])
                {
                    case ClassicUnitClass.Crow: Assert.That(group.Value,Is.InRange(3,6)); break;
                    case ClassicUnitClass.Wolf: Assert.That(group.Value,Is.InRange(2,5)); break;
                    case ClassicUnitClass.Eagle: Assert.That(group.Value,Is.InRange(1,2)); break;
                    case ClassicUnitClass.Deer: Assert.That(group.Value,Is.InRange(2,4)); break;
                    default: Assert.Fail("Unexpected wildlife class"); break;
                }
            }
        }

        /// <summary>Five nearby members split into two bounded wolf packs using stable identities.</summary>
        [Test]
        public void LargeWolfPackSplitsDeterministically()
        {
            using var match = new Match(world:WorldLayout.FromScale(4),classicRules:true,matchOptions:new ClassicMatchOptions(new[] { Civilization.Gaul,Civilization.Roman }));
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var animals = (System.Collections.Generic.List<WildlifeState>)typeof(Match).GetField("wildlife",flags).GetValue(match);
            animals.Clear();
            var add = typeof(Match).GetMethod("AddNeutralAnimal",flags);
            var point = new Position(0,match.World.HalfDepth-1000);
            for (int i = 0; i < 5; i++) add.Invoke(match,new object[] { ClassicUnitClass.Wolf,point,0 });
            match.Step();
            var packs = new System.Collections.Generic.HashSet<int>();
            for (int i = 0; i < 5; i++) packs.Add(match.WildlifeAt(i).PackId);
            Assert.That(packs.Count,Is.EqualTo(2));
        }

        /// <summary>Preserve the exact source difficulty values and copy per-player options immutably.</summary>
        [TestCase(ClassicAiDifficulty.Easy,10000,100,1,0)]
        [TestCase(ClassicAiDifficulty.Normal,5000,-1,3,10)]
        [TestCase(ClassicAiDifficulty.Hard,2000,-1,10,20)]
        public void DifficultyProfilesPreserveReferenceParameters(ClassicAiDifficulty difficulty,int milliseconds,int limit,int attention,int druids)
        {
            var profile = ClassicAiProfile.For(difficulty);
            Assert.That(profile.RecruitMilliseconds,Is.EqualTo(milliseconds));
            Assert.That(profile.PlannerIntervalTicks,Is.EqualTo(milliseconds*Match.TicksPerSecond/1000));
            Assert.That(profile.MaxMilitary,Is.EqualTo(limit));
            Assert.That(profile.MaxAttentionPoints,Is.EqualTo(attention));
            Assert.That(profile.DruidsPerHundred,Is.EqualTo(druids));
            var levels = new[] { ClassicAiDifficulty.Normal,difficulty };
            var options = new ClassicMatchOptions(new[] { Civilization.Gaul,Civilization.Roman },difficulties:levels);
            levels[1] = (ClassicAiDifficulty)99;
            using var match = new Match(classicRules:true,matchOptions:options);
            Assert.That(match.AiDifficultyAt(1),Is.EqualTo(difficulty));
        }

        [Test]
        public void LoadedMuleTransfersLocalGoldWithoutDuplication()
        {
            using var match = new Match(classicRules:true,matchOptions:new ClassicMatchOptions(new[] { Civilization.Gaul, Civilization.Roman }));
            int site = match.HomeSettlement(0);
            int before = match.SettlementEconomyAt(site).Gold;
            Assert.That(match.QueueCreateCargoMule(0,site,true,999),Is.False);
            Assert.That(match.QueueCreateCargoMule(1,site,true,Match.SmallCargoLoad),Is.False);
            Assert.That(match.QueueCreateCargoMule(0,site,true,Match.SmallCargoLoad),Is.True);
            match.Step();
            int carried = 0;
            for (int i = 0; i < match.UnitCount; i++)
            {
                var u = match.UnitAt(i);
                if (u.Faction == 0 && u.ClassId == ClassicUnitClass.Wagon) carried += u.CargoGold;
            }
            Assert.That(carried,Is.EqualTo(Match.SmallCargoLoad));
            Assert.That(match.SettlementEconomyAt(site).Gold,Is.EqualTo(before-carried));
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
