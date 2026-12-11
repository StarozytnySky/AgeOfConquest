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
        /// <summary>The opt-in CK-12.12 fixture uses every playable visual class and real living units.</summary>
        [Test]
        public void ClassicStressUsesCompleteRoster()
        {
            var terrain = new ProceduralTerrain(WorldLayout.FromScale(8),1729,MapFamily.Continent,SettlementDensity.Normal);
            var roads = new WorldRoads(new WorldVegetation(terrain,ForestDensity.Dense));
            using var match = Match.CreateWorldStress(20000,terrain,roads.CreateNavigation(),classicRoster:true);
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
