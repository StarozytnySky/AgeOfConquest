using System;
using Aoc.Simulation;
using NUnit.Framework;

namespace Aoc.Tests
{
    /// <summary>Exercise road geography and weighted movement without Unity or rendering.</summary>
    public sealed class WorldRoadsTests
    {
        /// <summary>All families retain their land mask, connected transport graph and deterministic roads.</summary>
        [TestCase(MapFamily.Continent)] [TestCase(MapFamily.Coastal)] [TestCase(MapFamily.Island)]
        [TestCase(MapFamily.SmallIslands)] [TestCase(MapFamily.LargeIslands)] [TestCase(MapFamily.Mountainous)] [TestCase(MapFamily.Mediterranean)]
        public void RoadsConnectEverySettlementWithoutBlockingOffRoad(MapFamily family)
        {
            var terrain = new ProceduralTerrain(WorldLayout.FromScale(2), -12345, family, SettlementDensity.Dense);
            var forest = new WorldVegetation(terrain, ForestDensity.Dense);
            var roads = new WorldRoads(forest); var again = new WorldRoads(forest);
            var nav = roads.CreateNavigation(); var original = forest.CreateNavigation();
            Assert.That(roads.LinkCount, Is.EqualTo(terrain.Settlements.Count - 1));
            Assert.That(roads.LinkAt(0).Kind, Is.EqualTo(RoadKind.Main));
            int offRoad = 0, paved = 0;
            for (int z = 0; z < terrain.Rows; z++) for (int x = 0; x < terrain.Columns; x++)
            {
                RoadKind kind = roads.At(x, z);
                Assert.That(kind, Is.EqualTo(again.At(x, z)));
                Assert.That(nav.IsBlocked(x, z), Is.EqualTo(original.IsBlocked(x, z)));
                if (kind == RoadKind.None) { if (!nav.IsBlocked(x, z)) offRoad++; continue; }
                paved++;
                Assert.That(nav.IsBlocked(x, z), Is.False);
                Assert.That(nav.SpeedPercentAt(nav.GetCellCenter(x, z)), Is.EqualTo(kind == RoadKind.Main ? 130 : 115));
            }
            Assert.That(offRoad, Is.GreaterThan(0)); Assert.That(paved, Is.EqualTo(roads.RoadCellCount));
            for (int i = 0; i < roads.LinkCount; i++)
            {
                RoadLink link = roads.LinkAt(i); var path = link.Path;
                Assert.That(path.Length, Is.GreaterThan(1));
                Assert.That(path.ToArray(), Is.EqualTo(again.LinkAt(i).Path.ToArray()));
                Assert.That(nav.IsWalkable(path[0]), Is.True);
                Assert.That(nav.Contains(terrain.World.XCell(terrain.Settlements.At(link.FirstSettlement).Position.X, NavigationGrid.CellSize),
                    terrain.World.ZCell(terrain.Settlements.At(link.FirstSettlement).Position.Z, NavigationGrid.CellSize), path[0]), Is.True);
                Assert.That(nav.Contains(terrain.World.XCell(terrain.Settlements.At(link.SecondSettlement).Position.X, NavigationGrid.CellSize),
                    terrain.World.ZCell(terrain.Settlements.At(link.SecondSettlement).Position.Z, NavigationGrid.CellSize), path[path.Length - 1]), Is.True);
                for (int j = 1; j < path.Length; j++)
                {
                    Assert.That(path[j].DistanceSquared(path[j - 1]), Is.EqualTo(4000000L));
                    Assert.That(nav.IsWalkable(path[j]), Is.True);
                    Assert.That((int)roads.At(path[j]), Is.GreaterThanOrEqualTo((int)link.Kind));
                }
            }
            for (int i = 0; i < terrain.Settlements.Count; i++)
            {
                Assert.That(roads.TryGetTransportRoute(0, i, out int[] route), Is.True);
                int current = 0;
                foreach (int edge in route)
                {
                    RoadLink link = roads.LinkAt(edge);
                    Assert.That(current == link.FirstSettlement || current == link.SecondSettlement, Is.True);
                    current = current == link.FirstSettlement ? link.SecondSettlement : link.FirstSettlement;
                }
                Assert.That(current, Is.EqualTo(i));
            }
            for (int i = 0; i < roads.PortCount; i++)
            {
                PortApproach port = roads.PortAt(i);
                Assert.That(roads.At(port.Shore), Is.Not.EqualTo(RoadKind.None));
                Assert.That(nav.IsWalkable(port.Shore), Is.True);
                Assert.That(terrain.Settlements.At(port.SettlementId).NearWater, Is.True);
            }
            for (int i = 0; i < roads.CrossingCount; i++)
            {
                WaterCrossing crossing = roads.CrossingAt(i);
                Assert.That(nav.IsWalkable(crossing.FirstBank) && nav.IsWalkable(crossing.SecondBank), Is.True);
                var midpoint = new Position((crossing.FirstBank.X + crossing.SecondBank.X) / 2, (crossing.FirstBank.Z + crossing.SecondBank.Z) / 2);
                Assert.That(nav.IsWalkable(midpoint), Is.False);
            }
        }

        /// <summary>Time-weighted routing favors a longer fast road only when it is actually cheaper; works in both grid sizes.</summary>
        [TestCase(1)] [TestCase(2)]
        public void FasterDetourAndShortOffRoadRoute(int scale)
        {
            var world = WorldLayout.FromScale(scale); int w = world.Columns(NavigationGrid.CellSize);
            var mask = new bool[w * world.Rows(NavigationGrid.CellSize)]; var speed = new byte[mask.Length];
            Array.Fill(speed, (byte)100);
            for (int x = 2; x <= 12; x++) speed[3 * w + x] = 130;
            var nav = new NavigationGrid(mask, world, speed);
            var start = nav.GetCellCenter(2, 4); var goal = nav.GetCellCenter(12, 4);
            // Entire route is inside one 16x16 region even when hierarchical navigation is active.
            Assert.That(nav.TryGetWaypoint(start, goal, out Position next), Is.True);
            Assert.That(next, Is.EqualTo(nav.GetCellCenter(2, 3)));
            Assert.That(nav.TryGetWaypoint(start, nav.GetCellCenter(3, 4), out next), Is.True);
            Assert.That(next, Is.EqualTo(nav.GetCellCenter(3, 4)));
            Assert.That(nav.ScaleSpeed(nav.GetCellCenter(2, 3), 130), Is.EqualTo(169));
            Assert.That(nav.ScaleSpeed(start, 130), Is.EqualTo(130));
        }

        /// <summary>Road speed reaches the authoritative movement phase rather than only changing displayed data.</summary>
        [Test]
        public void MovementUsesRoadSpeed()
        {
            var world = WorldLayout.Prototype; var mask = new bool[NavigationGrid.Columns * NavigationGrid.Rows];
            var speed = new byte[mask.Length]; Array.Fill(speed, (byte)130);
            using var match = new Match(navigation: new NavigationGrid(mask, world, speed));
            UnitState unit = match.UnitAt(0);
            match.QueueMove(0, unit.Id, new Position(unit.Position.X + 6000, unit.Position.Z)); match.Step();
            Assert.That(match.TryGetUnit(unit.Id, out UnitState moved), Is.True);
            Assert.That(Math.Abs(moved.Position.X - unit.Position.X) + Math.Abs(moved.Position.Z - unit.Position.Z),
                Is.InRange(Balance.Get(unit.Kind).Speed * 130 / 100 - 1, Balance.Get(unit.Kind).Speed * 130 / 100));
        }

        /// <summary>Political exposure is queried from current regions and does not change the road graph or walkability.</summary>
        [Test]
        public void ExposureIncludesBothHomeFactions()
        {
            var terrain = new ProceduralTerrain(WorldLayout.Prototype, 1729);
            var roads = new WorldRoads(new WorldVegetation(terrain));
            using var match = new Match(navigation: roads.CreateNavigation(), terrain: terrain);
            var exposure = roads.GetExposure(0, match.Territories, 0);
            Assert.That(exposure.Friendly, Is.GreaterThan(0)); Assert.That(exposure.Hostile, Is.GreaterThan(0));
            Assert.That(exposure.Friendly + exposure.Hostile + exposure.Neutral + exposure.Unclaimed, Is.EqualTo(roads.LinkAt(0).Path.Length));
            var other = roads.GetExposure(0, match.Territories, 1);
            Assert.That(other.Friendly, Is.EqualTo(exposure.Hostile));
            Assert.That(roads.TryGetTransportRoute(-1, 0, out _), Is.False);
        }

        /// <summary>Changing obstacles invalidates weighted fields without deleting road data or permitting a blocked goal.</summary>
        [TestCase(1)] [TestCase(2)]
        public void WeightedNavigationInvalidatesAfterObstacleChange(int scale)
        {
            var world = WorldLayout.FromScale(scale); int w = world.Columns(NavigationGrid.CellSize);
            var mask = new bool[w * world.Rows(NavigationGrid.CellSize)]; var speed = new byte[mask.Length]; Array.Fill(speed, (byte)130);
            var nav = new NavigationGrid(mask, world, speed);
            using var match = new Match(navigation: nav);
            Position from = nav.GetCellCenter(2, 2), to = nav.GetCellCenter(4, 2);
            Assert.That(nav.TryGetWaypoint(from, to, out Position next), Is.True); Assert.That(next, Is.EqualTo(nav.GetCellCenter(3, 2)));
            Assert.That(match.TrySetObstacle(3, 2, true), Is.True);
            Assert.That(nav.TryGetWaypoint(from, to, out next), Is.True); Assert.That(next, Is.Not.EqualTo(nav.GetCellCenter(3, 2)));
            Assert.That(nav.TryGetWaypoint(from, nav.GetCellCenter(3, 2), out _), Is.False);
            Assert.That(match.TrySetObstacle(3, 2, false), Is.True);
            Assert.That(nav.TryGetWaypoint(from, to, out next), Is.True); Assert.That(next, Is.EqualTo(nav.GetCellCenter(3, 2)));
        }
        /// <summary>Weighted local fields cross chunk boundaries through valid portals without entering blocked cells.</summary>
        [Test]
        public void WeightedHierarchyCrossesPortal()
        {
            var world = WorldLayout.FromScale(2); int w = world.Columns(NavigationGrid.CellSize), h = world.Rows(NavigationGrid.CellSize);
            var mask = new bool[w * h]; var speed = new byte[mask.Length]; Array.Fill(speed, (byte)100);
            for (int z = 0; z < h; z++) if (z != 8) mask[z * w + 16] = true;
            for (int x = 1; x < w - 1; x++) speed[8 * w + x] = 130;
            var nav = new NavigationGrid(mask, world, speed);
            Position current = nav.GetCellCenter(2, 8), goal = nav.GetCellCenter(26, 8);
            int steps = 0;
            while (!current.Equals(goal) && steps++ < 200)
            {
                Assert.That(nav.TryGetWaypoint(current, goal, out Position next), Is.True);
                Assert.That(current.DistanceSquared(next), Is.EqualTo(4000000L));
                Assert.That(nav.IsWalkable(next), Is.True); current = next;
            }
            Assert.That(current, Is.EqualTo(goal));
        }

        /// <summary>Travel speed profiles are immutable snapshots and malformed values are rejected.</summary>
        [Test]
        public void SpeedProfileIsValidatedAndCopied()
        {
            var mask = new bool[NavigationGrid.Columns * NavigationGrid.Rows]; var speed = new byte[mask.Length];
            Array.Fill(speed, (byte)115);
            var nav = new NavigationGrid(mask, speedPercent: speed);
            speed[0] = 0;
            Assert.That(nav.SpeedPercentAt(nav.GetCellCenter(0, 0)), Is.EqualTo(115));
            Assert.Throws<ArgumentOutOfRangeException>(() => new NavigationGrid(mask, speedPercent: speed));
            Assert.Throws<ArgumentException>(() => new NavigationGrid(mask, speedPercent: new byte[1]));
        }
    }
}
