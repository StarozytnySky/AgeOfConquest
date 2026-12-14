using Aoc.Prototype;
using Aoc.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Aoc.Tests
{
    /// <summary>Presentation scheduling, culling and compact territory texture regressions.</summary>
    public sealed class RenderingOptimizationTests
    {
        /// <summary>Repeated refreshes in a single frame never reset the work budget.</summary>
        [Test]
        public void BuildBudgetIsFrameScoped()
        {
            var budget = new ChunkBuildBudget(8);
            Assert.That(budget.TryTake(), Is.False);
            budget.Begin(12);
            for (int i = 0; i < 8; i++) Assert.That(budget.TryTake(), Is.True);
            budget.Begin(12);
            Assert.That(budget.TryTake(), Is.False);
            Assert.That(budget.Used, Is.EqualTo(8));
            budget.Begin(13);
            Assert.That(budget.Used, Is.Zero);
            Assert.That(budget.TryTake(), Is.True);
        }

        /// <summary>Reject invalid work limits.</summary>
        [TestCase(0)] [TestCase(-1)]
        public void InvalidBudgetIsRejected(int limit)
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new ChunkBuildBudget(limit));
        }

        /// <summary>Reuse the frustum snapshot for the same matrix and invalidate it when the camera moves.</summary>
        [Test]
        public void SharedVisibilityTracksCamera()
        {
            var world = WorldLayout.FromScale(8);
            var view = new WorldChunkVisibility(world);
            var obj = new GameObject("Chunk camera test");
            try
            {
                var camera = obj.AddComponent<Camera>();
                camera.orthographic = true; camera.orthographicSize = 20f; camera.aspect = 1f;
                camera.farClipPlane = 1000f;
                obj.transform.SetPositionAndRotation(new Vector3(0, 100, 0), Quaternion.Euler(90, 0, 0));
                view.Refresh(camera);
                Assert.That(view.Count, Is.InRange(1, world.ChunkCount - 1));
                int oldRevision = view.Revision, oldFirst = view.At(0);
                Assert.That(view.Contains(oldFirst), Is.True);
                view.Refresh(camera);
                Assert.That(view.Revision, Is.EqualTo(oldRevision));
                obj.transform.position = new Vector3(200, 100, 120);
                camera.ResetCullingMatrix();
                view.Refresh(camera);
                Assert.That(view.Revision, Is.GreaterThan(oldRevision));
                Assert.That(view.At(0), Is.Not.EqualTo(oldFirst));
                Assert.That(view.Contains(-1), Is.False);
                var seen = new System.Collections.Generic.HashSet<int>();
                for (int i = 0; i < view.Count; i++) Assert.That(seen.Add(view.At(i)), Is.True);
            }
            finally { Object.DestroyImmediate(obj); }
        }

        /// <summary>Large architecture keeps its off-screen anchor chunk eligible without delaying direct-view chunks.</summary>
        [Test]
        public void ArchitectureOverhangExpandsAndRestoresVisibility()
        {
            var world = WorldLayout.FromScale(8);
            var view = new WorldChunkVisibility(world);
            var obj = new GameObject("Architecture guard band test");
            try
            {
                var camera = obj.AddComponent<Camera>();
                camera.orthographic = true; camera.orthographicSize = 10f; camera.aspect = 1f;
                camera.farClipPlane = 1000f;
                obj.transform.SetPositionAndRotation(new Vector3(0, 100, 0), Quaternion.Euler(90, 0, 0));
                int edge = world.ChunkAt(new Position(40000, 0));
                view.Refresh(camera);
                int initialCount = view.Count, revision = view.Revision;
                var physicalBounds = view.BoundsAt(edge);
                Assert.That(view.Contains(edge), Is.False);
                var direct = new System.Collections.Generic.HashSet<int>();
                for (int i = 0; i < initialCount; i++) direct.Add(view.At(i));

                view.SetArchitectureOverhang(30f);
                view.Refresh(camera);
                Assert.That(view.Contains(edge), Is.True);
                Assert.That(view.Count, Is.GreaterThan(initialCount));
                Assert.That(view.Revision, Is.GreaterThan(revision));
                Assert.That(view.BoundsAt(edge), Is.EqualTo(physicalBounds));
                for (int i = 0; i < initialCount; i++)
                    Assert.That(direct.Contains(view.At(i)), Is.True);

                revision = view.Revision;
                view.SetArchitectureOverhang(30f);
                view.Refresh(camera);
                Assert.That(view.Revision, Is.EqualTo(revision));
                view.SetArchitectureOverhang(0f);
                view.Refresh(camera);
                Assert.That(view.Contains(edge), Is.False);
                Assert.That(view.Count, Is.EqualTo(initialCount));
            }
            finally { Object.DestroyImmediate(obj); }
        }

        /// <summary>Reject invalid overhang values instead of corrupting the shared culling snapshot.</summary>
        [TestCase(-1f)] [TestCase(float.NaN)] [TestCase(float.PositiveInfinity)]
        public void InvalidArchitectureOverhangIsRejected(float radius)
        {
            var view = new WorldChunkVisibility(WorldLayout.Prototype);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => view.SetArchitectureOverhang(radius));
        }

        /// <summary>The cosmetic arrow path clamps endpoints and does not change the stored target.</summary>
        [TestCase(-1f,0,0)]
        [TestCase(.5f,500,1000)]
        [TestCase(2f,1000,2000)]
        public void ArrowTraceInterpolation(float progress, int x, int z)
        {
            var shot = new ClassicArrowVisual(new Position(0,0),new Position(1000,2000),10);
            Assert.That(ClassicSpriteArmyRenderer.ArrowGround(shot,progress), Is.EqualTo(new Position(x,z)));
        }

        /// <summary>All combat and port structures suppress unrelated settlement recruitment.</summary>
        [TestCase(ClassicStructureKind.Gate,true)]
        [TestCase(ClassicStructureKind.Wall,true)]
        [TestCase(ClassicStructureKind.Tower,true)]
        [TestCase(ClassicStructureKind.Catapult,true)]
        [TestCase(ClassicStructureKind.Shipyard,true)]
        [TestCase(ClassicStructureKind.SettlementCenter,false)]
        public void StructureContextSuppressesSettlementCommands(ClassicStructureKind kind,bool expected)
        {
            Assert.That(PrototypeView.SuppressesSettlementCommands(kind),Is.EqualTo(expected));
        }

        /// <summary>Every texture index and edge flag agrees with the authoritative region adjacency.</summary>
        [Test]
        public void TerritoryTexturePreservesRegionEdges()
        {
            var terrain = new ProceduralTerrain(WorldLayout.FromScale(1), 1729, MapFamily.Island);
            using var match = new Match(navigation: terrain.CreateNavigation(), terrain: terrain);
            WorldTerritories regions = match.Territories;
            int excluded = 0, claimed = 0;
            for (int z = 0; z < regions.Rows; z++) for (int x = 0; x < regions.Columns; x++)
            {
                int region = regions.RegionAt(x, z);
                Color32 encoded = TerritoryTextureLayout.Encode(regions, x, z);
                Assert.That(encoded.r, Is.EqualTo(region + 1));
                if (region < 0) { Assert.That(encoded.a, Is.Zero); excluded++; continue; }
                claimed++;
                Assert.That(encoded.a, Is.EqualTo(255));
                Assert.That((encoded.g & TerritoryTextureLayout.South) != 0, Is.EqualTo(regions.RegionAt(x, z - 1) != region));
                Assert.That((encoded.g & TerritoryTextureLayout.North) != 0, Is.EqualTo(regions.RegionAt(x, z + 1) != region));
                Assert.That((encoded.g & TerritoryTextureLayout.West) != 0, Is.EqualTo(regions.RegionAt(x - 1, z) != region));
                Assert.That((encoded.g & TerritoryTextureLayout.East) != 0, Is.EqualTo(regions.RegionAt(x + 1, z) != region));
            }
            Assert.That(excluded, Is.GreaterThan(0));
            Assert.That(claimed, Is.GreaterThan(0));
        }
    }
}
