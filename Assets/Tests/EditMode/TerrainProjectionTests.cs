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

        /// <summary>Clip shallow rays at the actual world edges, not at distant height-slab endpoints.</summary>
        [Test]
        public void ClipsShallowRayToWorldFootprint()
        {
            var ray = new Ray(new Vector3(-100, 2, 0), new Vector3(1, -.001f, 0).normalized);
            Assert.That(TerrainProjection.TryClipToWorld(WorldLayout.Prototype, ray, out var start, out var end), Is.True);
            Assert.That(start.x, Is.EqualTo(-48f).Within(.001f));
            Assert.That(end.x, Is.EqualTo(48f).Within(.001f));
            Assert.That(start.y, Is.EqualTo(1.948f).Within(.001f));
            Assert.That(end.y, Is.EqualTo(1.852f).Within(.001f));
        }

        /// <summary>Reject rays that pass outside a different slab or point away from the world.</summary>
        [TestCase(-100, 2, 33, 1, -.001f, 0)]
        [TestCase(-100, 2, 0, -1, -.001f, 0)]
        [TestCase(0, 7, 0, 1, 0, 0)]
        public void RejectsDisjointSlabs(float x,float y,float z,float dx,float dy,float dz)
        {
            var ray = new Ray(new Vector3(x,y,z),new Vector3(dx,dy,dz).normalized);
            Assert.That(TerrainProjection.TryClipToWorld(WorldLayout.Prototype,ray,out _,out _),Is.False);
        }

        /// <summary>Retain inclusive outer terrain corners for vertical ground commands.</summary>
        [TestCase(-48000,-32000)]
        [TestCase(48000,32000)]
        [TestCase(-48000,32000)]
        [TestCase(48000,-32000)]
        public void PicksInclusiveWorldCorners(int x,int z)
        {
            var terrain = new ProceduralTerrain(WorldLayout.Prototype,1729);
            var ray = new Ray(new Vector3(x/1000f,20,z/1000f),Vector3.down);
            Assert.That(TerrainProjection.TryPick(terrain,ray,out var hit),Is.True);
            Assert.That(hit,Is.EqualTo(new Position(x,z)));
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
