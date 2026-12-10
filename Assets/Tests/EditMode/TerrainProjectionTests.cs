using Aoc.Prototype;
using Aoc.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Aoc.Tests
{
    public sealed class TerrainProjectionTests
    {
        /// <summary>Pick the rendered triangle at a known point from the classic camera direction.</summary>
        [TestCase(-35000, 26000)] [TestCase(46000, -31000)] [TestCase(0, 0)]
        public void RayHitsHeightField(int x, int z)
        {
            var terrain = new ProceduralTerrain(WorldLayout.Prototype, 1729);
            var position = new Position(x, z);
            var target = new Vector3(x / 1000f, terrain.SurfaceHeightAt(position) / 1000f, z / 1000f);
            Vector3 direction = Quaternion.Euler(60, 45, 0) * Vector3.forward;
            Assert.That(TerrainProjection.TryPick(terrain, new Ray(target - direction * 80, direction), out Position result), Is.True);
            Assert.That(result.DistanceSquared(position), Is.LessThanOrEqualTo(9));
        }

        /// <summary>Pick the visible sea surface instead of the submerged bed from an oblique ray.</summary>
        [Test]
        public void PicksWaterSurface()
        {
            var terrain = new ProceduralTerrain(WorldLayout.Prototype, 1729, MapFamily.Island);
            for (int z = 2; z < terrain.Rows - 2; z++)
                for (int x = 2; x < terrain.Columns - 2; x++)
                {
                    if (terrain.SurfaceAt(x, z) != TerrainSurface.Water || terrain.VertexHeight(x, z) >= -500) continue;
                    var p = terrain.CreateNavigation().GetCellCenter(x, z);
                    var target = new Vector3(p.X / 1000f, 0, p.Z / 1000f);
                    Vector3 direction = Quaternion.Euler(60, 45, 0) * Vector3.forward;
                    Assert.That(TerrainProjection.TryPick(terrain, new Ray(target - direction * 80, direction), out Position result), Is.True);
                    Assert.That(result.DistanceSquared(p), Is.LessThanOrEqualTo(9));
                    return;
                }
            Assert.Fail("Expected a submerged sea vertex.");
        }

        /// <summary>Reject ground commands with no intersection in the playable world.</summary>
        [Test]
        public void RejectsOutsideWorld()
        {
            var terrain = new ProceduralTerrain(WorldLayout.Prototype, 1729);
            Assert.That(TerrainProjection.TryPick(terrain, new Ray(new Vector3(100, 40, 100), Vector3.down), out _), Is.False);
        }
    }
}
