using System;
using System.IO;
using System.Threading;
using Aoc.Prototype;
using Aoc.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Aoc.Tests
{
    /// <summary>Regression contracts for the exact exported pixel layout, queue ownership and animation timings.</summary>
    public sealed class ClassicAtlasStreamingTests
    {
        // Synthetic 2x2 filter-zero RGBA PNG, not original art.
        private const string Png = "iVBORw0KGgoAAAANSUhEUgAAAAIAAAACCAYAAABytg0kAAAAGklEQVR4nGPgEpH7p2Fk85/BLSCqISWvggEAL1IFiqPMfH0AAAAASUVORK5CYII=";
        private const string OtherFilter = "iVBORw0KGgoAAAANSUhEUgAAAAIAAAACCAYAAABytg0kAAAAGklEQVR4nGPkEpH7p2Fk85/BLSCqISWvggEAL2QFi/RxdFoAAAAASUVORK5CYII=";

        /// <summary>Preserve orientation and exact alpha 254 marker in raw RGBA32.</summary>
        [Test]
        public void RgbaBottomUp()
        {
            var bytes = ClassicAtlasPixels.TryDecode(Convert.FromBase64String(Png),2,2,false);
            CollectionAssert.AreEqual(new byte[]{70,80,90,128,100,110,120,0,10,20,30,254,40,50,60,255},bytes);
        }

        /// <summary>Extract exact shadow opacity using one byte per pixel without changing row order.</summary>
        [Test]
        public void ShadowBottomUp()
        {
            var bytes = ClassicAtlasPixels.TryDecode(Convert.FromBase64String(Png),2,2,true);
            CollectionAssert.AreEqual(new byte[]{128,0,254,255},bytes);
            Assert.That(new ClassicAtlasPixels(bytes,true,true).ByteCount(2,2),Is.EqualTo(4));
        }

        /// <summary>Use the ordinary PNG path for alternative filters and reject invalid dimensions.</summary>
        [Test]
        public void OtherLayoutFallsBack()
        {
            Assert.That(ClassicAtlasPixels.TryDecode(Convert.FromBase64String(OtherFilter),2,2,false),Is.Null);
            Assert.That(ClassicAtlasPixels.TryDecode(Convert.FromBase64String(Png),3,2,false),Is.Null);
        }

        /// <summary>Detect an altered zlib checksum even when the expected output dimensions match.</summary>
        [Test]
        public void InvalidChecksum()
        {
            byte[] png = Convert.FromBase64String(Png);
            int idatLength = (png[33]<<24)|(png[34]<<16)|(png[35]<<8)|png[36];
            png[41+idatLength-1] ^= 1;
            Assert.Throws<InvalidDataException>(()=>ClassicAtlasPixels.TryDecode(png,2,2,false));
        }

        /// <summary>Ensure the original Unity decoder agrees on bottom-up color bytes when a graphics device is present.</summary>
        [Test]
        public void MatchesUnityPngDecoder()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) Assert.Ignore("No graphics device.");
            byte[] png = Convert.FromBase64String(Png);
            var texture = new Texture2D(2,2,TextureFormat.RGBA32,false,false);
            try
            {
                Assert.That(ImageConversion.LoadImage(texture,png,false),Is.True);
                Color32[] pixels = texture.GetPixels32();
                byte[] raw = ClassicAtlasPixels.TryDecode(png,2,2,false);
                for (int i=0;i<pixels.Length;i++)
                {
                    Assert.That(pixels[i].r,Is.EqualTo(raw[i*4])); Assert.That(pixels[i].g,Is.EqualTo(raw[i*4+1]));
                    Assert.That(pixels[i].b,Is.EqualTo(raw[i*4+2])); Assert.That(pixels[i].a,Is.EqualTo(raw[i*4+3]));
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(texture); }
        }

        /// <summary>Compare the lookup table against original timeline scanning across looping and one-shot poses.</summary>
        [TestCase(8)] [TestCase(12)]
        public void TimelineParity(int directions)
        {
            var d = new LocalClassicUnitPack.Descriptor { duration=205, durations=new[]{33,72,100}, timelineRows=new[]{2,1,2}, directions=directions };
            byte[] table = LocalClassicUnitPack.BuildTimeline(d);
            foreach(bool loop in new[]{true,false})
            for(int tick=-2;tick<200;tick++)
            for(int angle=-180;angle<=180;angle+=15)
                Assert.That(LocalClassicUnitPack.SampleTimeline(d,table,tick,angle,loop),Is.EqualTo(LocalClassicUnitPack.FrameIndex(d,tick,angle,loop)));
        }

        /// <summary>Only one worker result may be pending; disposing drops unstarted work without publishing.</summary>
        [Test]
        public void QueueOwnership()
        {
            using var queue = new ClassicAtlasQueue<string>();
            using var started = new ManualResetEventSlim();
            using var release = new ManualResetEventSlim();
            int second = 0;
            queue.Enqueue(1,()=>{started.Set();release.Wait(2000);return "first";});
            try
            {
                Assert.That(started.Wait(2000),Is.True);
                queue.Enqueue(2,()=>{Interlocked.Increment(ref second);return "second";});
                Assert.That(queue.Pending,Is.EqualTo(2));
                Assert.That(queue.TryTake(out _),Is.False);
                Assert.That(second,Is.Zero);
                release.Set();
                ClassicAtlasQueue<string>.Result result = null;
                Assert.That(SpinWait.SpinUntil(()=>queue.TryTake(out result),2000),Is.True);
                Assert.That(result.Slot,Is.EqualTo(1)); Assert.That(result.Value,Is.EqualTo("first"));
                Assert.That(second,Is.Zero);
                queue.Dispose(); queue.Advance();
                Assert.That(queue.Pending,Is.Zero); Assert.That(queue.TryTake(out _),Is.False); Assert.That(second,Is.Zero);
            }
            finally { release.Set(); }
        }
        /// <summary>After a failed read, the next request can still be consumed in FIFO order.</summary>
        [Test]
        public void QueueAdvancesAfterFailure()
        {
            using var queue = new ClassicAtlasQueue<string>();
            queue.Enqueue(1,()=>throw new InvalidDataException("Invalid source"));
            queue.Enqueue(2,()=>"next");
            ClassicAtlasQueue<string>.Result result = null;
            Assert.That(SpinWait.SpinUntil(()=>queue.TryTake(out result),2000),Is.True);
            Assert.That(result.Slot,Is.EqualTo(1)); Assert.That(result.Error,Is.TypeOf<InvalidDataException>());
            queue.Advance();
            Assert.That(SpinWait.SpinUntil(()=>queue.TryTake(out result),2000),Is.True);
            Assert.That(result.Slot,Is.EqualTo(2)); Assert.That(result.Value,Is.EqualTo("next"));
            Assert.That(queue.Pending,Is.Zero);
        }

        /// <summary>Upload a compact texture only on a device with support; CPU readability must be released.</summary>
        [Test]
        public void R8Upload()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null ||
                !SystemInfo.SupportsTextureFormat(TextureFormat.R8)) Assert.Ignore("R8 unavailable.");
            var pixels = new ClassicAtlasPixels(new byte[]{128,0,254,255},true,true);
            var texture = pixels.Upload("Synthetic compact shadow",2,2);
            try
            {
                Assert.That(texture.format,Is.EqualTo(TextureFormat.R8));
                Assert.That(texture.isReadable,Is.False);
                Assert.That(texture.filterMode,Is.EqualTo(FilterMode.Point));
            }
            finally { UnityEngine.Object.DestroyImmediate(texture); }
        }
    }
}
