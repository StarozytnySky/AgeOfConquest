using System;
using System.Linq;
using Aoc.Simulation;
using NUnit.Framework;

namespace Aoc.Tests
{
    /// <summary>Hydrology regression cases shared by Unity and the managed test project.</summary>
    public sealed class WorldHydrologyTests
    {
        /// <summary>All families reproduce the same water masks, depths and component IDs.</summary>
        [TestCase(MapFamily.Continent, 1, int.MinValue)]
        [TestCase(MapFamily.Mountainous, 8, int.MaxValue)]
        [TestCase(MapFamily.Coastal, 2, 1729)]
        [TestCase(MapFamily.Island, 1, -17)]
        [TestCase(MapFamily.SmallIslands, 4, 17)]
        [TestCase(MapFamily.LargeIslands, 1, 0)]
        [TestCase(MapFamily.Mediterranean, 2, -1)]
        public void WaterIsDeterministic(MapFamily family, int scale, int seed)
        {
            var terrain = new ProceduralTerrain(WorldLayout.FromScale(scale), seed, family);
            var other = new ProceduralTerrain(terrain.World, seed, family);
            var land = terrain.CreateNavigation(); var water = terrain.Hydrology.CreateNavigation();
            int wet = 0;
            for (int z = 0; z < terrain.Rows; z++)
                for (int x = 0; x < terrain.Columns; x++)
                {
                    var h = terrain.Hydrology; var k = h.KindAt(x, z); int d = h.DepthAt(x, z);
                    Assert.That(k, Is.EqualTo(other.Hydrology.KindAt(x, z)));
                    Assert.That(d, Is.EqualTo(other.Hydrology.DepthAt(x, z)));
                    Assert.That(h.RegionAt(x, z), Is.EqualTo(other.Hydrology.RegionAt(x, z)));
                    Assert.That(water.IsStaticBlocked(x, z), Is.EqualTo(d < WorldHydrology.DefaultDraft));
                    Assert.That(k == WaterKind.None, Is.EqualTo(d == 0));
                    Assert.That(k == WaterKind.None, Is.EqualTo(h.RegionAt(x, z) == 0));
                    Assert.That(d, Is.InRange(0, WorldHydrology.MaximumDepth));
                    if (k == WaterKind.None) continue;
                    wet++;
                    Assert.That(terrain.SurfaceAt(x, z), Is.EqualTo(TerrainSurface.Water));
                    Assert.That(land.IsStaticBlocked(x, z), Is.True);
                    Assert.That(terrain.SurfaceHeightAt(land.GetCellCenter(x, z)), Is.Zero);
                }
            Assert.That(wet, Is.EqualTo(terrain.Hydrology.WaterCellCount));
            Assert.That(wet, Is.GreaterThan(0));
        }

        /// <summary>The inland outlet is connected to its lake and the land starts remain reachable.</summary>
        [TestCase(1, 0)] [TestCase(1, -1)] [TestCase(4, 1729)] [TestCase(8, int.MinValue)]
        public void InlandWaterPreservesStarts(int scale, int seed)
        {
            var terrain = new ProceduralTerrain(WorldLayout.FromScale(scale), seed);
            var h = terrain.Hydrology; var land = terrain.CreateNavigation(); var water = h.CreateNavigation();
            int lakes = 0, rivers = 0; Position lake = default, river = default;
            for (int z = 0; z < h.Rows; z++)
                for (int x = 0; x < h.Columns; x++)
                {
                    if (h.KindAt(x, z) == WaterKind.Lake) { lakes++; lake = water.GetCellCenter(x, z); }
                    if (h.KindAt(x, z) == WaterKind.River) { rivers++; river = water.GetCellCenter(x, z); }
                }
            Assert.That(lakes, Is.GreaterThan(0)); Assert.That(rivers, Is.GreaterThan(0));
            Assert.That(h.RegionCount, Is.EqualTo(1));
            Assert.That(water.TryGetWaypoint(river, lake, out _), Is.True);
            for (int i = 0; i < 5; i++)
            {
                var p = terrain.SettlementPosition(i);
                Assert.That(terrain.HeightAt(p), Is.Zero);
                Assert.That(land.TryGetWaypoint(p, terrain.SettlementPosition(0), out _), Is.True);
                Assert.That(water.IsWalkable(p), Is.False);
            }
        }

        /// <summary>Classic infantry can use generated shallows without changing the dry road mask.</summary>
        [Test]
        public void ClassicLandMaskSeparatesShallowsFromDryRoads()
        {
            var terrain = new ProceduralTerrain(WorldLayout.FromScale(2), 1729, MapFamily.Island);
            var roads = new WorldRoads(new WorldVegetation(terrain));
            var dry = roads.CreateNavigation();
            var classic = roads.CreateClassicNavigation();
            int shallow = 0, deep = 0;
            for (int z = 0; z < terrain.Rows; z++)
                for (int x = 0; x < terrain.Columns; x++)
                {
                    if (terrain.SurfaceAt(x, z) != TerrainSurface.Water) continue;
                    Assert.That(dry.IsBlocked(x,z), Is.True);
                    if (terrain.Hydrology.DepthAt(x,z) < WorldHydrology.DeepWaterDepth)
                    { Assert.That(classic.IsBlocked(x,z), Is.False); shallow++; }
                    else { Assert.That(classic.IsBlocked(x,z), Is.True); deep++; }
                }
            Assert.That(shallow, Is.GreaterThan(0));
            Assert.That(deep, Is.GreaterThan(0));
        }

        /// <summary>Deep draft rejects shallow water, and masks do not share mutable state.</summary>
        [Test]
        public void DraftFiltersShallows()
        {
            var terrain = new ProceduralTerrain(WorldLayout.FromScale(2), 1729, MapFamily.Island);
            var h = terrain.Hydrology; var shallow = h.CreateNavigation(); var deep = h.CreateNavigation(2500);
            int rejected = 0, allowed = 0;
            for (int z = 0; z < h.Rows; z++)
                for (int x = 0; x < h.Columns; x++)
                {
                    if (!shallow.IsStaticBlocked(x, z) && deep.IsStaticBlocked(x, z)) rejected++;
                    if (!deep.IsStaticBlocked(x, z)) allowed++;
                }
            Assert.That(rejected, Is.GreaterThan(0)); Assert.That(allowed, Is.GreaterThan(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => h.CreateNavigation(0));
        }

        /// <summary>Crossings and port candidates are on dry banks rather than in water or rock.</summary>
        [Test]
        public void ShoreAndCrossingCandidatesAreDry()
        {
            var terrain = new ProceduralTerrain(WorldLayout.Prototype, 0);
            var land = terrain.CreateNavigation(); var h = terrain.Hydrology;
            var crossings = h.RiverCrossings().ToArray(); var shores = h.ShoreSites().ToArray();
            Assert.That(shores, Is.Not.Empty); Assert.That(crossings, Is.Not.Empty);
            foreach (Position p in shores) Assert.That(land.IsWalkable(p), Is.True);
            foreach (var crossing in crossings)
            {
                Assert.That(land.IsWalkable(crossing.FirstBank), Is.True);
                Assert.That(land.IsWalkable(crossing.SecondBank), Is.True);
                Assert.That(crossing.WaterCells, Is.InRange(1, 3));
            }
        }

        /// <summary>Shared shore vertices meet the water level; deep interior vertices are submerged.</summary>
        [Test]
        public void ShoreVerticesMeetSurface()
        {
            var terrain = new ProceduralTerrain(WorldLayout.Prototype, 1729, MapFamily.Island);
            int shores = 0, submerged = 0;
            for (int z = 1; z < terrain.Rows; z++)
                for (int x = 1; x < terrain.Columns; x++)
                {
                    int wet = 0;
                    for (int dz = -1; dz <= 0; dz++) for (int dx = -1; dx <= 0; dx++)
                        if (terrain.Hydrology.KindAt(x + dx, z + dz) != WaterKind.None) wet++;
                    if (wet == 4) { Assert.That(terrain.VertexHeight(x, z), Is.LessThan(0)); submerged++; }
                    else if (wet > 0) { Assert.That(terrain.VertexHeight(x, z), Is.Zero); shores++; }
                }
            Assert.That(shores, Is.GreaterThan(0)); Assert.That(submerged, Is.GreaterThan(0));
        }
    }
}
