using System;
using System.Collections.Generic;
using Aoc.Simulation;
using NUnit.Framework;

namespace Aoc.Tests
{
    /// <summary>Validate map topology, reproducibility, navigation and playable starting sites.</summary>
    public sealed class ClassicMapTests
    {
        /// <summary>Every family supports reproducible heights and five reachable settlements on multiple scales.</summary>
        [TestCase(MapFamily.Continent, 1, int.MinValue)] [TestCase(MapFamily.Continent, 4, -792389973)]
        [TestCase(MapFamily.Coastal, 1, int.MinValue)] [TestCase(MapFamily.Coastal, 4, -792389973)]
        [TestCase(MapFamily.Island, 1, int.MinValue)] [TestCase(MapFamily.Island, 4, -792389973)]
        [TestCase(MapFamily.SmallIslands, 1, int.MinValue)] [TestCase(MapFamily.SmallIslands, 4, -792389973)]
        [TestCase(MapFamily.LargeIslands, 1, int.MinValue)] [TestCase(MapFamily.LargeIslands, 4, -792389973)]
        [TestCase(MapFamily.Mountainous, 1, int.MinValue)] [TestCase(MapFamily.Mountainous, 4, -792389973)]
        [TestCase(MapFamily.Mediterranean, 1, int.MinValue)] [TestCase(MapFamily.Mediterranean, 4, -792389973)]
        public void FamilyIsPlayable(MapFamily family, int scale, int seed)
        {
            var world = WorldLayout.FromScale(scale);
            var terrain = new ProceduralTerrain(world, seed, family);
            var other = new ProceduralTerrain(world, seed, family);
            var navigation = terrain.CreateNavigation();
            int water = 0;
            for (int z = 0; z < terrain.Rows; z++)
                for (int x = 0; x < terrain.Columns; x++)
                {
                    TerrainSurface surface = terrain.SurfaceAt(x, z);
                    Assert.That(other.SurfaceAt(x, z), Is.EqualTo(surface));
                    Assert.That(navigation.IsStaticBlocked(x, z), Is.EqualTo(surface == TerrainSurface.Water || surface == TerrainSurface.Rock));
                    if (surface != TerrainSurface.Water) continue;
                    water++;
                    Assert.That(terrain.Hydrology.DepthAt(x, z), Is.GreaterThan(0));
                    Assert.That(terrain.SurfaceHeightAt(navigation.GetCellCenter(x, z)), Is.EqualTo(WorldHydrology.SurfaceLevel));
                }
            for (int z = 0; z <= terrain.Rows; z++)
                for (int x = 0; x <= terrain.Columns; x++)
                    Assert.That(other.VertexHeight(x, z), Is.EqualTo(terrain.VertexHeight(x, z)));
            if (family == MapFamily.Continent || family == MapFamily.Mountainous) Assert.That(water, Is.GreaterThan(0));
            else Assert.That(water, Is.GreaterThan(terrain.Columns * terrain.Rows / 10));
            using var match = new Match(navigation: navigation, terrain: terrain);
            Assert.That(match.SettlementCount, Is.EqualTo(5));
            Assert.That(match.UnitCount, Is.EqualTo(18));
            for (int i = 0; i < match.SettlementCount; i++)
            {
                Position p = match.SettlementAt(i).Position;
                Assert.That(p, Is.EqualTo(terrain.SettlementPosition(i)));
                Assert.That(p, Is.EqualTo(other.SettlementPosition(i)));
                Assert.That(terrain.HeightAt(p), Is.Zero);
                Assert.That(navigation.IsWalkable(p), Is.True);
                Assert.That(navigation.TryGetWaypoint(p, match.SettlementAt(0).Position, out _), Is.True);
                for (int j = 0; j < i; j++) Assert.That(p.DistanceSquared(match.SettlementAt(j).Position), Is.GreaterThanOrEqualTo(12000L * 12000));
            }
            match.QueueRecruit(0, UnitKind.Infantry);
            match.Step();
            Assert.That(match.LivingCount(0), Is.EqualTo(10));
            for (int i = 0; i < match.UnitCount; i++) Assert.That(navigation.IsWalkable(match.UnitAt(i).Position), Is.True);
        }

        /// <summary>Sea separates land components without converting the other islands into impassable rock.</summary>
        [TestCase(MapFamily.SmallIslands, 1)] [TestCase(MapFamily.LargeIslands, 2)] [TestCase(MapFamily.Mediterranean, 4)]
        public void DisconnectedLandCannotBeReachedOnFoot(MapFamily family, int scale)
        {
            var terrain = new ProceduralTerrain(WorldLayout.FromScale(scale), 1729, family);
            var navigation = terrain.CreateNavigation();
            Position home = terrain.SettlementPosition(0);
            var visited = new bool[terrain.Columns * terrain.Rows];
            var queue = new Queue<int>();
            int start = terrain.World.ZCell(home.Z, ProceduralTerrain.Step) * terrain.Columns + terrain.World.XCell(home.X, ProceduralTerrain.Step);
            visited[start] = true; queue.Enqueue(start);
            while (queue.Count > 0)
            {
                int cell = queue.Dequeue(), x = cell % terrain.Columns, z = cell / terrain.Columns;
                Visit(x - 1, z); Visit(x + 1, z); Visit(x, z - 1); Visit(x, z + 1);
            }
            for (int z = 0; z < terrain.Rows; z++)
                for (int x = 0; x < terrain.Columns; x++)
                {
                    if (visited[z * terrain.Columns + x] || terrain.SurfaceAt(x, z) != TerrainSurface.Grass) continue;
                    Assert.That(navigation.TryGetWaypoint(home, navigation.GetCellCenter(x, z), out _), Is.False);
                    return;
                }
            Assert.Fail("Expected a separate walkable landmass.");

            void Visit(int x, int z)
            {
                if (x < 0 || x >= terrain.Columns || z < 0 || z >= terrain.Rows) return;
                int i = z * terrain.Columns + x;
                if (visited[i] || navigation.IsStaticBlocked(x, z)) return;
                visited[i] = true; queue.Enqueue(i);
            }
        }

        /// <summary>The mountain family alters relief rather than simply renaming the continental layout.</summary>
        [Test]
        public void MountainousReliefIsDistinct()
        {
            var world = WorldLayout.FromScale(2);
            var continent = new ProceduralTerrain(world, 1729);
            var mountains = new ProceduralTerrain(world, 1729, MapFamily.Mountainous);
            int different = 0, rocks = 0;
            for (int z = 0; z < mountains.Rows; z++)
                for (int x = 0; x < mountains.Columns; x++)
                {
                    if (mountains.VertexHeight(x, z) != continent.VertexHeight(x, z)) different++;
                    if (mountains.SurfaceAt(x, z) == TerrainSurface.Rock) rocks++;
                    Assert.That(Math.Abs(mountains.VertexHeight(x, z)), Is.LessThanOrEqualTo(ProceduralTerrain.MaximumHeight));
                }
            Assert.That(different, Is.GreaterThan(0));
            Assert.That(rocks, Is.GreaterThan(0));
        }

        /// <summary>Reject unknown serialized map family identifiers instead of silently generating another map.</summary>
        [Test]
        public void InvalidFamilyIsRejected() => Assert.Throws<ArgumentOutOfRangeException>(() => new ProceduralTerrain(WorldLayout.Prototype, 0, (MapFamily)99));
    }
}
