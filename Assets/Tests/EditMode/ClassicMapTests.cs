using System;
using System.Collections.Generic;
using Aoc.Simulation;
using NUnit.Framework;

namespace Aoc.Tests
{
    /// <summary>Validate map topology, reproducibility, navigation and playable starting sites.</summary>
    public sealed class ClassicMapTests
    {
        /// <summary>Build an exact little-endian DIRG fixture.</summary>
        private static byte[] GridBytes(int step, int bits, int width, int height, params byte[] payload)
        {
            using var stream = new System.IO.MemoryStream();
            using var writer = new System.IO.BinaryWriter(stream);
            writer.Write(new byte[] { 68, 73, 82, 71 });
            writer.Write(step); writer.Write(bits); writer.Write(width); writer.Write(height);
            writer.Write(payload);
            return stream.ToArray();
        }

        /// <summary>Native terrain samples preserve row order and nibble order.</summary>
        [Test]
        public void NativeTerrainSamples()
        {
            byte[] raw = GridBytes(64, 4, 128, 128, 0x21, 0x43);
            var grid = NativeMapGrid.Decode(NativeGridLayer.Terrain, raw, 128, 128);
            raw[20] = 0;
            Assert.That(grid.Sample(0,0), Is.EqualTo(1));
            Assert.That(grid.Sample(1,0), Is.EqualTo(2));
            Assert.That(grid.SampleAt(0,64), Is.EqualTo(3));
            Assert.That(grid.SampleAt(127,127), Is.EqualTo(4));
            Assert.Throws<ArgumentOutOfRangeException>(() => grid.SampleAt(128,0));
            Assert.Throws<ArgumentOutOfRangeException>(() => grid.Sample(-1,0));
        }

        /// <summary>Pass bits are raw unsigned values, with padding excluded.</summary>
        [Test]
        public void NativePassBits()
        {
            var grid = NativeMapGrid.Decode(NativeGridLayer.Pass, GridBytes(16,1,48,16,0xfd),48,16);
            Assert.That(grid.Sample(0,0), Is.EqualTo(1));
            Assert.That(grid.Sample(1,0), Is.Zero);
            Assert.That(grid.Sample(2,0), Is.EqualTo(1));
            Assert.Throws<ArgumentOutOfRangeException>(() => grid.Sample(3,0));
        }

        /// <summary>Native height and decoration values are not interpreted as signed data.</summary>
        [Test]
        public void NativeByteAndWordSamples()
        {
            var heights = NativeMapGrid.Decode(NativeGridLayer.Height, GridBytes(32,8,64,32,0x80,0xff),64,32);
            Assert.That(heights.Sample(0,0), Is.EqualTo(128));
            Assert.That(heights.Sample(1,0), Is.EqualTo(255));
            var decor = NativeMapGrid.Decode(NativeGridLayer.Decoration, GridBytes(64,16,128,64,0x34,0x12,0xff,0xff),128,64);
            Assert.That(decor.Sample(0,0), Is.EqualTo(4660));
            Assert.That(decor.Sample(1,0), Is.EqualTo(65535));
        }

        /// <summary>Wrong dimensions, bit width, magic and payload lengths are rejected.</summary>
        [Test]
        public void NativeGridRejectsMalformedData()
        {
            Assert.Throws<ArgumentException>(() => NativeMapGrid.Decode(NativeGridLayer.Terrain, GridBytes(64,4,128,128,0x21),128,128));
            Assert.Throws<ArgumentException>(() => NativeMapGrid.Decode(NativeGridLayer.Terrain, GridBytes(64,8,128,128,0,0,0,0),128,128));
            Assert.Throws<ArgumentException>(() => NativeMapGrid.Decode(NativeGridLayer.Terrain, GridBytes(64,4,128,128,0x21,0x43),64,128));
            byte[] invalid = GridBytes(64,4,128,128,0x21,0x43);
            invalid[0] = 0;
            Assert.Throws<ArgumentException>(() => NativeMapGrid.Decode(NativeGridLayer.Terrain, invalid,128,128));
        }

        /// <summary>All six source grids and the object identity index are required; owner 16 is not remapped.</summary>
        [Test]
        public void NativeWorldSourcePreservesOriginalIdentity()
        {
            var files = new Dictionary<string, byte[]>
            {
                ["Terrain.decor.grid"] = GridBytes(64,16,64,64,0x34,0x12),
                ["Terrain.height.grid"] = GridBytes(32,8,64,64,1,2,3,4),
                ["Terrain.light.grid"] = GridBytes(32,8,64,64,16,16,16,16),
                ["Terrain.pass.grid"] = GridBytes(16,1,64,64,0x01,0x80),
                ["Terrain.terrain.grid"] = GridBytes(64,4,64,64,0x0d),
                ["Terrain.trans.grid"] = GridBytes(64,4,64,64,0x00),
                ["map.obj.xml"] = System.Text.Encoding.UTF8.GetBytes(
                    "<mapobject><scriptobj class=\"Crow\" num=\"7\" x=\"10\" y=\"20\" player=\"16\"/>" +
                    "<settlement id=\"8\"><scriptobj class=\"GGate0\" num=\"9\" x=\"40\" y=\"50\"/></settlement></mapobject>")
            };
            var source = NativeWorldSource.Load(64,64,n => files[n],2,1);
            Assert.That(source.CopyObjectXml(), Is.EqualTo(files["map.obj.xml"]));
            byte[] copy = source.CopyObjectXml();
            copy[0] = 0;
            Assert.That(source.CopyObjectXml(), Is.EqualTo(files["map.obj.xml"]));
            Assert.That(source.Objects[0].Owner, Is.EqualTo(16));
            Assert.That(source.Objects[1].SettlementId, Is.EqualTo(8));
            Assert.That(source.Objects[1].Owner, Is.Null);
            Assert.That(source.Objects[1].X, Is.EqualTo(40));
            Assert.That(source.Grid(NativeGridLayer.Terrain).Sample(0,0), Is.EqualTo(13));
            Assert.Throws<System.IO.InvalidDataException>(() => NativeWorldSource.Load(64,64,n => files[n],1,1));
            files.Remove("Terrain.pass.grid");
            Assert.Throws<KeyNotFoundException>(() => NativeWorldSource.Load(64,64,n => files[n],2,1));
        }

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
