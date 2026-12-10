using System;
using Aoc.Simulation;
using NUnit.Framework;

namespace Aoc.Tests
{
    /// <summary>Engine-independent terrain generation and navigation regression cases.</summary>
    public sealed class ProceduralTerrainTests
    {
        /// <summary>Equal seeds reproduce every vertex and different seeds change the field.</summary>
        [TestCase(1)] [TestCase(4)] [TestCase(8)]
        public void SeedIsDeterministic(int scale)
        {
            var world = WorldLayout.FromScale(scale);
            var first = new ProceduralTerrain(world, -17);
            var same = new ProceduralTerrain(world, -17);
            var other = new ProceduralTerrain(world, 18);
            int differences = 0;
            for (int z = 0; z <= first.Rows; z++)
                for (int x = 0; x <= first.Columns; x++)
                {
                    int height = first.VertexHeight(x, z);
                    Assert.That(height, Is.EqualTo(same.VertexHeight(x, z)));
                    Assert.That(Math.Abs(height), Is.LessThanOrEqualTo(ProceduralTerrain.MaximumHeight));
                    if (height != other.VertexHeight(x, z)) differences++;
                }
            Assert.That(differences, Is.GreaterThan(0));
        }

        /// <summary>Sampling reproduces lattice vertices including the inclusive world edges.</summary>
        [Test]
        public void VertexSamplingMatches()
        {
            var world = WorldLayout.Prototype;
            var terrain = new ProceduralTerrain(world, int.MinValue);
            for (int z = 0; z <= terrain.Rows; z++)
                for (int x = 0; x <= terrain.Columns; x++)
                    Assert.That(terrain.HeightAt(new Position(x * ProceduralTerrain.Step - world.HalfWidth,
                        z * ProceduralTerrain.Step - world.HalfDepth)), Is.EqualTo(terrain.VertexHeight(x, z)));
        }

        /// <summary>Both triangles and the shared diagonal interpolate the same height as their vertices.</summary>
        [Test]
        public void TriangleInterpolationMatches()
        {
            var world = WorldLayout.FromScale(2);
            var terrain = new ProceduralTerrain(world, 1729);
            for (int z = 0; z < terrain.Rows; z++)
                for (int x = 0; x < terrain.Columns; x++)
                {
                    int px = x * ProceduralTerrain.Step - world.HalfWidth, pz = z * ProceduralTerrain.Step - world.HalfDepth;
                    int a = terrain.VertexHeight(x, z), b = terrain.VertexHeight(x + 1, z), c = terrain.VertexHeight(x, z + 1), d = terrain.VertexHeight(x + 1, z + 1);
                    Assert.That(terrain.HeightAt(new Position(px + 500, pz + 500)), Is.EqualTo((2 * a + b + c) / 4).Within(1));
                    Assert.That(terrain.HeightAt(new Position(px + 1500, pz + 1500)), Is.EqualTo((2 * d + b + c) / 4).Within(1));
                    Assert.That(terrain.HeightAt(new Position(px + 1000, pz + 1000)), Is.EqualTo((b + c) / 2).Within(1));
                }
        }

        /// <summary>Starting settlements and units are on flat connected walkable land on each tested scale.</summary>
        [TestCase(1)] [TestCase(2)] [TestCase(8)]
        public void SettlementCorridorsArePlayable(int scale)
        {
            var terrain = new ProceduralTerrain(WorldLayout.FromScale(scale), 1729);
            NavigationGrid grid = terrain.CreateNavigation();
            using var match = new Match(navigation: grid);
            Assert.That(match.UnitCount, Is.EqualTo(18));
            for (int i = 0; i < match.SettlementCount; i++)
            {
                var p = match.SettlementAt(i).Position;
                Assert.That(terrain.HeightAt(p), Is.Zero);
                Assert.That(grid.IsWalkable(p), Is.True);
                Assert.That(grid.TryGetWaypoint(p, match.SettlementAt(0).Position, out _), Is.True);
            }
            for (int i = 0; i < match.UnitCount; i++) Assert.That(grid.IsWalkable(match.UnitAt(i).Position), Is.True);
            match.Step();
        }

        /// <summary>Every steep or isolated rock cell is blocked; each navigation mask is independently mutable.</summary>
        [Test]
        public void SurfaceAndNavigationAgree()
        {
            var terrain = new ProceduralTerrain(WorldLayout.FromScale(4), 1729);
            var a = terrain.CreateNavigation(); var b = terrain.CreateNavigation();
            int rocks = 0;
            for (int z = 0; z < terrain.Rows; z++)
                for (int x = 0; x < terrain.Columns; x++)
                {
                    bool rock = terrain.SurfaceAt(x, z) == TerrainSurface.Rock;
                    Assert.That(a.IsStaticBlocked(x, z), Is.EqualTo(rock || terrain.SurfaceAt(x, z) == TerrainSurface.Water));
                    if (rock) rocks++;
                }
            Assert.That(rocks, Is.GreaterThan(0));
            using var match = new Match(navigation: a);
            int cx = terrain.Columns / 2, cz = terrain.Rows / 2;
            Assert.That(match.TrySetObstacle(cx, cz, true), Is.True);
            Assert.That(a.IsBlocked(cx, cz), Is.True);
            Assert.That(b.IsBlocked(cx, cz), Is.False);
        }
    }
}
