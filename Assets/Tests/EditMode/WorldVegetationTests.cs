using System;
using System.Collections.Generic;
using Aoc.Simulation;
using NUnit.Framework;

namespace Aoc.Tests
{
    /// <summary>Shared deterministic generation, navigation and scalability regressions.</summary>
    public sealed class WorldVegetationTests
    {
        /// <summary>Every family has reproducible plants, correct chunk ownership and unchanged land connectivity.</summary>
        [TestCase(MapFamily.Continent, 1, 1729)]
        [TestCase(MapFamily.Coastal, 2, -17)]
        [TestCase(MapFamily.Island, 1, int.MinValue)]
        [TestCase(MapFamily.SmallIslands, 4, 17)]
        [TestCase(MapFamily.LargeIslands, 2, 0)]
        [TestCase(MapFamily.Mountainous, 8, int.MaxValue)]
        [TestCase(MapFamily.Mediterranean, 1, -1)]
        public void DeterministicAndConnected(MapFamily family, int scale, int seed)
        {
            var terrain = new ProceduralTerrain(WorldLayout.FromScale(scale), seed, family);
            var a = new WorldVegetation(terrain, ForestDensity.Dense);
            var b = new WorldVegetation(new ProceduralTerrain(terrain.World, seed, family), ForestDensity.Dense);
            var nav = a.CreateNavigation(); var bare = terrain.CreateNavigation();
            int plants = 0, trees = 0;
            var seen = new HashSet<int>();
            for (int chunk = 0; chunk < terrain.World.ChunkCount; chunk++)
            {
                var left = a.PlantsInChunk(chunk); var right = b.PlantsInChunk(chunk);
                Assert.That(left.Length, Is.EqualTo(right.Length));
                Assert.That(left.Length, Is.LessThanOrEqualTo(256));
                for (int i = 0; i < left.Length; i++)
                {
                    var p = left[i]; var q = right[i]; plants++;
                    Assert.That(p.Position, Is.EqualTo(q.Position)); Assert.That(p.Kind, Is.EqualTo(q.Kind));
                    Assert.That(p.Height, Is.EqualTo(q.Height)); Assert.That(p.Rotation, Is.EqualTo(q.Rotation));
                    Assert.That(p.BlocksMovement, Is.EqualTo(q.BlocksMovement));
                    Assert.That(terrain.World.ChunkAt(p.Position), Is.EqualTo(chunk));
                    int x = terrain.World.XCell(p.Position.X, ProceduralTerrain.Step), z = terrain.World.ZCell(p.Position.Z, ProceduralTerrain.Step);
                    Assert.That(seen.Add(z * terrain.Columns + x), Is.True);
                    Assert.That(bare.IsStaticBlocked(x,z), Is.False);
                    Assert.That(nav.IsStaticBlocked(x,z), Is.EqualTo(p.IsTree));
                    Assert.That(p.BlocksMovement, Is.EqualTo(p.IsTree));
                    if (!p.IsTree) continue;
                    trees++;
                    for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++)
                        if (dx != 0 || dz != 0) Assert.That(nav.IsStaticBlocked(x+dx,z+dz), Is.False);
                }
            }
            Assert.That(plants, Is.EqualTo(a.PlantCount)); Assert.That(trees, Is.EqualTo(a.TreeCount));
            Assert.That(Components(nav), Is.EqualTo(Components(bare)));
            for (int i = 0; i < 5; i++) Assert.That(nav.IsWalkable(terrain.SettlementPosition(i)), Is.True);
            foreach (Position p in terrain.Hydrology.ShoreSites()) Assert.That(nav.IsWalkable(p), Is.True);
            using var match = new Match(navigation: nav, world: terrain.World, terrain: terrain);
            Assert.That(match.UnitCount, Is.EqualTo(18)); match.Step();
        }

        /// <summary>Increasing forest density never removes blocking trees; disabled mode exactly matches bare navigation.</summary>
        [Test]
        public void DensityAndEmptyMode()
        {
            var terrain = new ProceduralTerrain(WorldLayout.FromScale(4), 1729);
            var none = new WorldVegetation(terrain, ForestDensity.None);
            var sparse = new WorldVegetation(terrain, ForestDensity.Sparse);
            var normal = new WorldVegetation(terrain, ForestDensity.Normal);
            var dense = new WorldVegetation(terrain, ForestDensity.Dense);
            Assert.That(none.PlantCount, Is.Zero); Assert.That(sparse.TreeCount, Is.GreaterThan(0));
            Assert.That(normal.TreeCount, Is.GreaterThan(sparse.TreeCount));
            Assert.That(dense.TreeCount, Is.GreaterThan(normal.TreeCount));
            var bare = terrain.CreateNavigation(); var empty = none.CreateNavigation();
            for (int z = 0; z < terrain.Rows; z++) for (int x = 0; x < terrain.Columns; x++)
            {
                Assert.That(empty.IsStaticBlocked(x,z), Is.EqualTo(bare.IsStaticBlocked(x,z)));
                if (sparse.BlocksCell(x,z)) Assert.That(normal.BlocksCell(x,z), Is.True);
                if (normal.BlocksCell(x,z)) Assert.That(dense.BlocksCell(x,z), Is.True);
            }
        }

        /// <summary>Clear all settlement footprints and protect original inland roads from tree blockers.</summary>
        [Test]
        public void ProtectedSettlementsAndCorridors()
        {
            var terrain = new ProceduralTerrain(WorldLayout.FromScale(4), -17);
            var vegetation = new WorldVegetation(terrain, ForestDensity.Dense);
            for (int chunk = 0; chunk < terrain.World.ChunkCount; chunk++)
                foreach (Plant plant in vegetation.PlantsInChunk(chunk))
                {
                    Assert.That(Math.Abs(plant.Position.X), Is.GreaterThan(7700));
                    Assert.That(Math.Abs(plant.Position.Z), Is.GreaterThan(9700));
                    for (int i = 0; i < 5; i++)
                        Assert.That(plant.Position.DistanceSquared(terrain.SettlementPosition(i)), Is.GreaterThan(11500L * 11500));
                }
            Assert.That(vegetation.TreeCount, Is.GreaterThan(0));
        }

        /// <summary>Reject invalid inputs rather than silently generating an unknown density.</summary>
        [Test]
        public void InvalidDensity()
        {
            Assert.Throws<ArgumentNullException>(() => new WorldVegetation(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WorldVegetation(new ProceduralTerrain(WorldLayout.Prototype, 0), (ForestDensity)255));
        }

        /// <summary>Count four-connected components independently of the hierarchical navigation implementation.</summary>
        private static int Components(NavigationGrid grid)
        {
            int w = grid.WidthCells, h = grid.DepthCells, count = 0;
            var seen = new bool[w*h]; var queue = new int[w*h];
            for (int i = 0; i < seen.Length; i++)
            {
                if (seen[i] || grid.IsStaticBlocked(i%w,i/w)) continue;
                count++; int head = 0, tail = 0; seen[i] = true; queue[tail++] = i;
                while (head < tail)
                {
                    int cell = queue[head++], x = cell%w, z = cell/w;
                    if (x > 0) Visit(cell-1); if (x+1 < w) Visit(cell+1);
                    if (z > 0) Visit(cell-w); if (z+1 < h) Visit(cell+w);
                }
                void Visit(int cell)
                {
                    if (seen[cell] || grid.IsStaticBlocked(cell%w,cell/w)) return;
                    seen[cell] = true; queue[tail++] = cell;
                }
            }
            return count;
        }
    }
}
