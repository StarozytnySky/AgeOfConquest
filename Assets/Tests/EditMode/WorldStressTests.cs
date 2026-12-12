using System.Collections.Generic;
using Aoc.Simulation;
using NUnit.Framework;

namespace Aoc.Tests
{
    /// <summary>Generated-world stress fixture with normal simulation systems, not a render-only fake army.</summary>
    public sealed class WorldStressTests
    {
        /// <summary>Populate traversable distinct cells while retaining settlements and independent faction fog.</summary>
        [TestCase(20000)] [TestCase(50000)]
        public void GeneratedWorldContainsRequestedLivePopulation(int count)
        {
            var terrain = new ProceduralTerrain(WorldLayout.FromScale(8), 1729, MapFamily.Continent, SettlementDensity.Normal);
            var vegetation = new WorldVegetation(terrain, ForestDensity.Dense);
            var roads = new WorldRoads(vegetation);
            var navigation = roads.CreateNavigation();
            using var match = Match.CreateWorldStress(count, terrain, navigation);
            Assert.That(match.UnitCount, Is.EqualTo(count));
            Assert.That(match.LivingCount(0), Is.EqualTo(count / 2));
            Assert.That(match.LivingCount(1), Is.EqualTo(count / 2));
            Assert.That(match.SettlementCount, Is.GreaterThan(5));
            Assert.That(match.Territories, Is.Not.Null);
            Assert.That(match.Fog, Is.Not.Null);
            Assert.That(match.Fog.ExploredCells(0), Is.GreaterThan(0));
            var used = new HashSet<int>();
            for (int i = 0; i < match.UnitCount; i++)
            {
                UnitState unit = match.UnitAt(i);
                Assert.That(unit.Alive && navigation.IsWalkable(unit.Position), Is.True);
                int cell = match.World.ZCell(unit.Position.Z, NavigationGrid.CellSize) * navigation.WidthCells +
                    match.World.XCell(unit.Position.X, NavigationGrid.CellSize);
                bool distinct = used.Add(cell);
                // The normal starting garrison may share a cell; every extra fixture unit must have its own.
                if (i >= 18) Assert.That(distinct, Is.True);
            }
        }
        /// <summary>Faction masks must preserve stable-ID ties and be cleared when cells are reused.</summary>
        [Test]
        public void SpatialFactionMaskPreservesHostileSearch()
        {
            using var units = new ManagedUnitStore();
            var source = new UnitState { Id = 0, Faction = 0, Health = 100, Position = new Position(0, 0) };
            units.Add(source);
            units.Add(new UnitState { Id = 1, Faction = 1, Health = 100, Position = new Position(1000, 0) });
            units.Add(new UnitState { Id = 2, Faction = 1, Health = 100, Position = new Position(-1000, 0) });
            var grid = new SpatialGrid(3, WorldLayout.Prototype);
            grid.Rebuild(units);
            Assert.That(grid.FindEnemy(units, source, 2000, hostileMask: 2), Is.EqualTo(1));
            Assert.That(grid.FindEnemy(units, source, 2000, hostileMask: 1), Is.EqualTo(-1));
            var dead = units[1]; dead.Health = 0; units[1] = dead;
            Assert.That(grid.FindEnemy(units, source, 2000, hostileMask: 2), Is.EqualTo(2));
            units.RemoveAtSwap(1);
            units.RemoveAtSwap(1);
            grid.Rebuild(units);
            Assert.That(grid.FindEnemy(units, source, 2000, hostileMask: 2), Is.EqualTo(-1));
        }

        /// <summary>Presence pruning must not count civilians, carriers or dead soldiers as combat presence.</summary>
        [Test]
        public void SpatialPresenceAndFoodMasksPreserveFilters()
        {
            using var units = new ManagedUnitStore();
            var source = new UnitState { Id = 0, Faction = 0, Health = 100, Position = new Position(0, 0), ClassId = ClassicUnitClass.GSwordsman };
            units.Add(source);
            units.Add(new UnitState { Id = 1, Faction = 1, Health = 100, Position = new Position(1000, 0), ClassId = ClassicUnitClass.Peasant });
            units.Add(new UnitState { Id = 2, Faction = 1, Health = 100, Position = new Position(2000, 0), ClassId = ClassicUnitClass.Wagon, CargoFood = 10 });
            var grid = new SpatialGrid(3, WorldLayout.Prototype);
            grid.Rebuild(units);
            Assert.That(grid.Presence(units, source.Position, 4000), Is.EqualTo(1));
            Assert.That(grid.Presence(units, source.Position, 4000, true), Is.EqualTo(3));
            Assert.That(grid.FindFoodMule(units, source, 4000), Is.EqualTo(-1));
            Assert.That(grid.FindFoodMule(units, source, 4000, 3), Is.EqualTo(2));
        }

        /// <summary>Every stress faction retains its owned home and independent infrastructure in the full fixture.</summary>
        [TestCase(4)] [TestCase(8)]
        public void MultiFactionStressRetainsInfrastructure(int players)
        {
            var terrain = new ProceduralTerrain(WorldLayout.FromScale(8),1729,MapFamily.Continent,SettlementDensity.Normal);
            var roads = new WorldRoads(new WorldVegetation(terrain,ForestDensity.Dense));
            var nations = new Civilization[players];
            for (int i = 0; i < players; i++) nations[i] = i % 2 == 0 ? Civilization.Gaul : Civilization.Roman;
            using var match = Match.CreateWorldStress(players * 20,terrain,roads.CreateNavigation(),classicRoster:true,
                matchOptions: new ClassicMatchOptions(nations, ClassicVictoryRule.Elimination, enableInfrastructure:true));
            Assert.That(match.InfrastructureEnabled, Is.True);
            Assert.That(match.StructuresEnabled, Is.True);
            for (int faction = 0; faction < players; faction++)
            {
                int home = match.HomeSettlement(faction);
                Assert.That(match.SettlementAt(home).Owner, Is.EqualTo(faction));
                Assert.That(match.StructureAt(match.SettlementCenterAt(home)).Owner, Is.EqualTo(faction));
                Assert.That(match.LivingCount(faction), Is.EqualTo(20));
            }
            for (int i = 0; i < 120; i++) match.Step();
            Assert.That(match.Tick, Is.EqualTo(120));
        }

        /// <summary>The opt-in CK-12.12 fixture uses every playable visual class and real living units.</summary>
        [Test]
        public void ClassicStressUsesCompleteRoster()
        {
            var terrain = new ProceduralTerrain(WorldLayout.FromScale(8),1729,MapFamily.Continent,SettlementDensity.Normal);
            var roads = new WorldRoads(new WorldVegetation(terrain,ForestDensity.Dense));
            using var match = Match.CreateWorldStress(20000,terrain,roads.CreateNavigation(),classicRoster:true,
                matchOptions: new ClassicMatchOptions(new[] { Civilization.Gaul, Civilization.Roman }, ClassicVictoryRule.HomeCapture, enableInfrastructure:true));
            Assert.That(match.InfrastructureEnabled, Is.True);
            Assert.That(match.ClassicRules,Is.True);
            Assert.That(match.LivingCount(0)+match.LivingCount(1),Is.EqualTo(20000));
            for (int faction=0;faction<2;faction++)
            {
                var classes = new HashSet<ClassicUnitClass>();
                for (int n=0;n<match.UnitCount;n++)
                {
                    var unit = match.UnitAt(n);
                    if (unit.Faction==faction) { Assert.That(unit.Alive,Is.True); classes.Add(unit.ClassId); }
                }
                for (int n=0;n<ClassicUnitCatalog.PlayableRosterSize;n++)
                    Assert.That(classes.Contains(ClassicUnitCatalog.RosterAt(match.NationOf(faction),n)),Is.True);
            }
        }
    }
}
