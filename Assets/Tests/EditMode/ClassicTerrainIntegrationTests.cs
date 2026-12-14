using Aoc.Prototype;
using Aoc.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Aoc.Tests
{
    /// <summary>Validate pure terrain presentation encodings without a graphics device or original files.</summary>
    public sealed class ClassicTerrainIntegrationTests
    {
        /// <summary>Every mask has the exact TL/TR/BR/BL bit convention.</summary>
        [Test]
        public void AllMaskPatterns()
        {
            for (int i = 0; i < 16; i++)
                Assert.That(ClassicTerrainCorners.Mask((i & 8) != 0 ? 3 : 0, (i & 4) != 0 ? 3 : 0,
                    (i & 2) != 0 ? 3 : 0, (i & 1) != 0 ? 3 : 0, 3), Is.EqualTo(i));
        }

        /// <summary>Neighbouring tiles share corner identifiers; edges duplicate the nearest cell.</summary>
        [Test]
        public void SharedCornersAndOuterEdges()
        {
            var lattice = ClassicTerrainCorners.BuildFromCells(new byte[] { 0, 3, 6, 8 }, 2, 2);
            Assert.That(lattice.Length, Is.EqualTo(9));
            Assert.That(lattice[4], Is.EqualTo(new Color32(6, 8, 3, 0)));
            Assert.That(lattice[0], Is.EqualTo(new Color32(0, 0, 0, 0)));
            Assert.That(lattice[8], Is.EqualTo(new Color32(8, 8, 8, 8)));
            Assert.That(lattice[3].g, Is.EqualTo(lattice[4].r));
            Assert.That(lattice[3].b, Is.EqualTo(lattice[4].a));
            Assert.That(lattice[1].r, Is.EqualTo(lattice[4].a));
            Assert.That(lattice[1].g, Is.EqualTo(lattice[4].b));
        }

        /// <summary>Native terrain retains distinct ground IDs, the invalid ID and source Y orientation.</summary>
        [Test]
        public void NativeLayerIdsAndOrientation()
        {
            // DIRG, step 64, four bits per sample, 128 x 128 source units.
            byte[] raw = { 68, 73, 82, 71, 64, 0, 0, 0, 4, 0, 0, 0,
                128, 0, 0, 0, 128, 0, 0, 0, 0x21, 0xf3 };
            var grid = NativeMapGrid.Decode(NativeGridLayer.Terrain, raw, 128, 128);
            var lattice = ClassicTerrainCorners.BuildNative(grid);
            Assert.That(lattice[4], Is.EqualTo(new Color32(1, 2, 15, 3)));
            Assert.That(lattice[0], Is.EqualTo(new Color32(3, 3, 3, 3)));
            Assert.That(lattice[8], Is.EqualTo(new Color32(2, 2, 2, 2)));
            Assert.Throws<System.ArgumentException>(() => ClassicTerrainCorners.BuildNative(null));
        }

        /// <summary>Native light samples remain exact bytes until the optional shader calibration.</summary>
        [TestCase(0)]
        [TestCase(16)]
        [TestCase(21)]
        [TestCase(255)]
        public void NativeLightBytes(int value)
        {
            Assert.That(TerrainSurfaceArt.EncodeNativeLight(value), Is.EqualTo(new Color32((byte)value, 0, 0, 255)));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => TerrainSurfaceArt.EncodeNativeLight(-1));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => TerrainSurfaceArt.EncodeNativeLight(256));
        }

        /// <summary>The provisional animation loops and handles frozen or invalid time.</summary>
        [TestCase(0f, 0)]
        [TestCase(.25f, 1)]
        [TestCase(1.95f, 9)]
        [TestCase(2f, 0)]
        [TestCase(2.5f, 2)]
        [TestCase(2.6f, 3)]
        [TestCase(2.8f, 4)]
        [TestCase(3.6f, 8)]
        [TestCase(3599.8f, 9)]
        [TestCase(float.NaN, 0)]
        [TestCase(float.PositiveInfinity, 0)]
        [TestCase(-1f, 0)]
        public void WaterAnimationFrame(float phase, int expected) =>
            Assert.That(LocalClassicTerrainPack.WaterFrameAt(phase), Is.EqualTo(expected));

        /// <summary>Every sample of the bounded one-hour simulation presentation clock keeps the
        /// provisional five-frame-per-second water cadence, including exact frame boundaries.</summary>
        [Test]
        public void WaterAnimationMatchesSimulationTickBoundaries()
        {
            for (int tick=0; tick<3600*Match.TicksPerSecond; tick++)
            {
                int expected = tick / (Match.TicksPerSecond/5) % 10;
                int actual = LocalClassicTerrainPack.WaterFrameAt(tick/(float)Match.TicksPerSecond);
                if (actual != expected) Assert.Fail($"Water tick {tick}: expected {expected}, got {actual}");
            }
        }

        /// <summary>Exact 200ms decor rows loop independently and freeze at their first frame.</summary>
        [TestCase(0,5,0,false,0)]
        [TestCase(0,5,4,false,1)]
        [TestCase(5,5,20,false,5)]
        [TestCase(10,14,55,false,23)]
        [TestCase(10,14,56,false,10)]
        [TestCase(10,14,55,true,10)]
        [TestCase(2,0,4,false,-1)]
        [TestCase(5,7,27,false,11)]
        [TestCase(5,7,28,false,5)]
        [TestCase(5,7,27,true,5)]
        [TestCase(17,14,55,false,30)]
        [TestCase(-1,7,4,false,-1)]
        public void NativeDecorMotion(int start,int rows,int tick,bool reduced,int expected) =>
            Assert.That(ClassicSettlementRenderer.MotionFrame(start,rows,tick,reduced),Is.EqualTo(expected));

        /// <summary>Keep the old atlas indices valid while admitting the expanded source rows.</summary>
        [TestCase(5,false,"well1-motion-00")]
        [TestCase(23,false,"well2-motion-13")]
        [TestCase(24,false,null)]
        [TestCase(5,true,"oakstump-motion-00")]
        [TestCase(11,true,"oakstump-motion-06")]
        [TestCase(12,true,"well1-motion-00")]
        [TestCase(30,true,"well2-motion-13")]
        [TestCase(31,true,null)]
        public void MotionAtlasLayout(int slot,bool expanded,string expected) =>
            Assert.That(LocalClassicArchitecturePack.MotionEntryId(slot,expanded),Is.EqualTo(expected));

        /// <summary>Map the current simulation categories without changing passability.</summary>
        [Test]
        public void OriginalLayerMapping()
        {
            Assert.That(ClassicTerrainCorners.Layer(TerrainSurface.Grass, RoadKind.None, false), Is.EqualTo(3));
            Assert.That(ClassicTerrainCorners.Layer(TerrainSurface.Grass, RoadKind.None, true), Is.EqualTo(9));
            Assert.That(ClassicTerrainCorners.Layer(TerrainSurface.Highland, RoadKind.None, false), Is.EqualTo(6));
            Assert.That(ClassicTerrainCorners.Layer(TerrainSurface.Rock, RoadKind.None, false), Is.EqualTo(8));
            Assert.That(ClassicTerrainCorners.Layer(TerrainSurface.Rock, RoadKind.None, true), Is.EqualTo(11));
            Assert.That(ClassicTerrainCorners.Layer(TerrainSurface.Grass, RoadKind.Local, false), Is.EqualTo(7));
            Assert.That(ClassicTerrainCorners.Layer(TerrainSurface.Grass, RoadKind.Main, false), Is.EqualTo(14));
            Assert.That(ClassicTerrainCorners.Layer(TerrainSurface.Water, RoadKind.Main, false), Is.EqualTo(9));
        }

        /// <summary>Wet classifications share the existing chunk depth threshold; land never becomes water.</summary>
        [TestCase(TerrainSurface.Grass, 5000, 9)]
        [TestCase(TerrainSurface.Rock, 0, 11)]
        [TestCase(TerrainSurface.Water, 1999, 12)]
        [TestCase(TerrainSurface.Water, 2000, 13)]
        public void WaterLayerMapping(TerrainSurface surface, int depth, int expected) =>
            Assert.That(ClassicTerrainCorners.WaterLayer(surface,depth), Is.EqualTo(expected));

        /// <summary>Global water masks share the same corners and duplicate the world edge.</summary>
        [Test]
        public void WaterLatticeSharesCorners()
        {
            var lattice = ClassicTerrainCorners.BuildFromCells(new byte[] { 9, 12, 12, 13 },2,2);
            Assert.That(lattice[4], Is.EqualTo(new Color32(12,13,12,9)));
            Assert.That(lattice[0], Is.EqualTo(new Color32(9,9,9,9)));
            Assert.That(lattice[8], Is.EqualTo(new Color32(13,13,13,13)));
            Assert.That(lattice[3].g, Is.EqualTo(lattice[4].r));
            Assert.That(lattice[3].b, Is.EqualTo(lattice[4].a));
        }

        /// <summary>Shore movement is bounded, loops, and freezes for reduced-motion or invalid time.</summary>
        [TestCase(0f,0f)]
        [TestCase(1f,.25f)]
        [TestCase(4f,0f)]
        [TestCase(5f,.25f)]
        [TestCase(-1f,0f)]
        public void WavePhase(float phase,float expected) =>
            Assert.That(LocalClassicTerrainPack.WavePhaseAt(phase), Is.EqualTo(expected));

        /// <summary>Check all four mask families and all 16 corner patterns in the comparison scene.</summary>
        [Test]
        public void ComparisonGridCoverage()
        {
            var grid = ClassicTerrainComparison.BuildGrid();
            Assert.That(grid.Length, Is.EqualTo(96));
            for (int i = 0; i < 64; i++)
            {
                Color32 c = grid[i];
                Assert.That(c.r / 16, Is.EqualTo(i / 16));
                Assert.That(ClassicTerrainCorners.Mask(c.r % 16, c.g, c.b, c.a, 3), Is.EqualTo(i % 16));
            }
            Assert.That(ClassicTerrainComparison.PatchCount, Is.EqualTo(96));
            Assert.That(grid[70], Is.EqualTo(new Color32(10,10,9,9)));
            Assert.That(grid[71], Is.EqualTo(new Color32(11,11,9,9)));
            for (int layer=0;layer<16;layer++)
                Assert.That(grid[72+layer],Is.EqualTo(new Color32((byte)layer,(byte)layer,(byte)layer,(byte)layer)));
            for (int i=0;i<8;i++)
                Assert.That(grid[88+i],Is.EqualTo(ClassicTerrainComparison.ShorePatch(i)));
        }

        /// <summary>Use the source 720 ms timeline with eight directions and a frozen reduced-motion row.</summary>
        [Test]
        public void FishSwimmingTimeline()
        {
            for (int tick=0;tick<200;tick++)
            for (int direction=0;direction<8;direction++)
            {
                int row = (int)(((long)tick*1000/Match.TicksPerSecond)%720/72);
                Assert.That(ClassicSettlementRenderer.FishAnimationIndex(tick,direction,false),Is.EqualTo(row*8+direction));
                Assert.That(ClassicSettlementRenderer.FishAnimationIndex(tick,direction,true),Is.EqualTo(direction));
            }
            Assert.That(ClassicSettlementRenderer.FishAnimationIndex(-1,0,false),Is.Zero);
        }

        /// <summary>Incomplete or conflicting fish atlases must retain the previous static fallback.</summary>
        [Test]
        public void FishAtlasRejectsIncompleteData()
        {
            var descriptor = new LocalClassicArchitecturePack.Descriptor
            {
                schema=9, season="spring", width=2048, height=512,
                pixelsPerWorldUnit=44f, sha256=new string('a',64),
                entries=new LocalClassicArchitecturePack.Entry[80]
            };
            for (int i=0;i<80;i++)
                descriptor.entries[i] = new LocalClassicArchitecturePack.Entry
                {
                    id="fish-swim-"+i.ToString("D2",System.Globalization.CultureInfo.InvariantCulture),
                    x=2+i*6, y=2, width=2, height=2
                };
            Assert.That(LocalClassicArchitecturePack.ValidNativeDecor(descriptor,"spring",false,true),Is.True);
            Assert.That(LocalClassicArchitecturePack.ValidNativeDecor(descriptor,"winter",false,true),Is.False);
            descriptor.entries[79].id="fish-swim-78";
            Assert.That(LocalClassicArchitecturePack.ValidNativeDecor(descriptor,"spring",false,true),Is.False);
        }

        /// <summary>Only exported local filenames can be consumed by the loader.</summary>
        [TestCase("textures/grass1024.png", true)]
        [TestCase("textures/runtime-water-13.png", true)]
        [TestCase("textures/../outside.png", false)]
        [TestCase("textures/a/b.png", false)]
        [TestCase("textures/.png", false)]
        [TestCase("C:/outside.png", false)]
        [TestCase("textures/a\\outside.png", false)]
        public void LocalPaths(string path, bool accepted) =>
            Assert.That(LocalClassicTerrainPack.ValidTexturePath(path), Is.EqualTo(accepted));

        /// <summary>Summer maps to spring; distinct fall and winter packs keep their original IDs.</summary>
        [Test]
        public void SeasonMapping()
        {
            Assert.That(LocalClassicTerrainPack.SeasonId(WorldSeason.Spring), Is.EqualTo("classic-local-spring"));
            Assert.That(LocalClassicTerrainPack.SeasonId(WorldSeason.Summer), Is.EqualTo("classic-local-spring"));
            Assert.That(LocalClassicTerrainPack.SeasonId(WorldSeason.Autumn), Is.EqualTo("classic-local-autumn"));
            Assert.That(LocalClassicTerrainPack.SeasonId(WorldSeason.Winter), Is.EqualTo("classic-local-winter"));
        }

        /// <summary>Accept measured in-range parameters and reject non-finite or unsupported values.</summary>
        [Test]
        public void CameraProfileValidation()
        {
            var profile = new ClassicCameraCalibration { schema = 1, pitch = 45, yaw = 45, zoom = 18,
                referenceHeight = 1080, worldDistance = 8, relativeResidual = .01f };
            Assert.That(profile.IsValid(), Is.True);
            profile.zoom = float.NaN;
            Assert.That(profile.IsValid(), Is.False);
            profile.zoom = 18; profile.relativeResidual = .03f;
            Assert.That(profile.IsValid(), Is.False);
            profile.relativeResidual = 0; profile.pitch = 10;
            Assert.That(profile.IsValid(), Is.False);
        }
    }
}
