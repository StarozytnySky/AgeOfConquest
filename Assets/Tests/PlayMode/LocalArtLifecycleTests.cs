using System;
using System.Collections;
using System.IO;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Aoc.Prototype;
using Aoc.Simulation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Aoc.Tests
{
    /// <summary>Exercise real loaders with synthetic assets without changing the installed local packs.</summary>
    public sealed class LocalArtLifecycleTests
    {
        // Synthetic 2x2 RGBA texture from the atlas regression fixture, not original artwork.
        private const string TinyPng = "iVBORw0KGgoAAAANSUhEUgAAAAIAAAACCAYAAABytg0kAAAAGklEQVR4nGPgEpH7p2Fk85/BLSCqISWvggEAL1IFiqPMfH0AAAAASUVORK5CYII=";

        /// <summary>Return the lower-case SHA-256 descriptor for a synthetic payload.</summary>
        private static string Hash(byte[] bytes)
        {
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }

        /// <summary>Make a unique temporary root, independent from editor and player local-art paths.</summary>
        private static string NewRoot() => Path.Combine(Path.GetTempPath(), "aoc-local-art-test-" + Guid.NewGuid().ToString("N"));

        /// <summary>Expect only the specific fallback emitted by the selected loader.</summary>
        private static void Expect(string prefix) => LogAssert.Expect(LogType.Warning, new Regex("^" + Regex.Escape(prefix)));

        /// <summary>Missing, legacy, damaged and restored base HUD; invalid optional HUD must not discard the base.</summary>
        [UnityTest]
        public IEnumerator HudFallbackAndRetryAreIndependent()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("No graphics device.");
            string root = NewRoot(), hud = Path.Combine(root, "hud");
            Directory.CreateDirectory(root);
            LocalClassicHudPack pack = null;
            try
            {
                Expect("Local classic HUD unavailable;");
                Assert.That(LocalClassicHudPack.TryLoadFrom(root), Is.Null);
                Directory.CreateDirectory(hud);
                byte[] png = Convert.FromBase64String(TinyPng);
                var ids = new[] { "gaul-top", "gaul-bottom", "rome-top", "rome-bottom" };
                var entries = new string[ids.Length];
                for (int i = 0; i < ids.Length; i++)
                {
                    File.WriteAllBytes(Path.Combine(hud, ids[i] + ".png"), png);
                    entries[i] = $"{{\"id\":\"{ids[i]}\",\"width\":2,\"height\":2,\"sha256\":\"{Hash(png)}\"}}";
                }
                string manifest = Path.Combine(hud, "hud.json");
                File.WriteAllText(manifest, $"{{\"schema\":1,\"entries\":[{string.Join(",", entries)}]}}");
                pack = LocalClassicHudPack.TryLoadFrom(root);
                Assert.That(pack, Is.Not.Null);
                Assert.That(pack.Get("rome-top"), Is.Not.Null);
                var firstTexture = pack.Get("rome-top");
                pack.Dispose(); pack = null;
                yield return null;
                Assert.That(firstTexture == null, Is.True);

                File.WriteAllBytes(Path.Combine(hud, "rome-top.png"), new byte[] { 1, 2, 3 });
                Expect("Local classic HUD unavailable;");
                Assert.That(LocalClassicHudPack.TryLoadFrom(root), Is.Null);
                File.WriteAllBytes(Path.Combine(hud, "rome-top.png"), png);
                string extension = Path.Combine(root, "fidelity", "hud");
                Directory.CreateDirectory(extension);
                File.WriteAllText(Path.Combine(extension, "hud.json"), "{}");
                Expect("Optional fidelity HUD hud unavailable;");
                pack = LocalClassicHudPack.TryLoadFrom(root);
                Assert.That(pack, Is.Not.Null);
                Assert.That(pack.Get("rome-top"), Is.Not.Null);
                pack.Dispose(); pack = null;
                yield return null;
                LogAssert.NoUnexpectedReceived();
            }
            finally
            {
                pack?.Dispose();
                Directory.Delete(root, true);
            }
        }

        /// <summary>Legacy identical portrait duplicates do not discard valid extension icons; mismatches do.</summary>
        [UnityTest]
        public IEnumerator IdenticalHudDuplicatesKeepExtensionAndRejectConflicts()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("No graphics device.");
            string root=NewRoot(), hud=Path.Combine(root,"hud"), extra=Path.Combine(root,"fidelity","hud");
            Directory.CreateDirectory(hud); Directory.CreateDirectory(extra);
            LocalClassicHudPack pack=null;
            try
            {
                byte[] png=Convert.FromBase64String(TinyPng);
                string Entry(string id,string hash) => $"{{\"id\":\"{id}\",\"width\":2,\"height\":2,\"sha256\":\"{hash}\"}}";
                var ids=new[]{"gaul-top","gaul-bottom","rome-top","rome-bottom","portrait-gaul-shipyard"};
                var entries=new string[ids.Length];
                for (int i=0;i<ids.Length;i++)
                {
                    File.WriteAllBytes(Path.Combine(hud,ids[i]+".png"),png);
                    entries[i]=Entry(ids[i],Hash(png));
                }
                File.WriteAllText(Path.Combine(hud,"hud.json"),$"{{\"schema\":1,\"entries\":[{string.Join(",",entries)}]}}");
                string duplicate="portrait-gaul-shipyard", unique="item-1";
                foreach (string id in new[]{duplicate,unique,"item-2","item-3"})
                    File.WriteAllBytes(Path.Combine(extra,id+".png"),png);
                string manifest=Path.Combine(extra,"hud.json");
                string additions=string.Join(",",new[]{Entry(unique,Hash(png)),Entry("item-2",Hash(png)),Entry("item-3",Hash(png))});
                File.WriteAllText(manifest,$"{{\"schema\":1,\"entries\":[{additions},{Entry(duplicate,Hash(png))}]}}");
                pack=LocalClassicHudPack.TryLoadFrom(root);
                Assert.That(pack,Is.Not.Null);
                Assert.That(pack.Get(unique),Is.Not.Null);
                Assert.That(pack.Get(duplicate),Is.Not.Null);
                pack.Dispose(); pack=null;
                yield return null;

                File.WriteAllText(manifest,$"{{\"schema\":1,\"entries\":[{additions},{Entry(duplicate,new string('0',64))}]}}");
                Expect("Optional fidelity HUD hud unavailable;");
                pack=LocalClassicHudPack.TryLoadFrom(root);
                Assert.That(pack.Get(duplicate),Is.Not.Null);
                Assert.That(pack.Get(unique),Is.Null);
                LogAssert.NoUnexpectedReceived();
            }
            finally { pack?.Dispose(); Directory.Delete(root,true); }
        }

        /// <summary>Exercise native PNG decoding with the real graphics device, not headless EditMode.</summary>
        [Test]
        public void AtlasMatchesUnityPngDecoderOnGraphicsDevice()
        {
            Assert.That(SystemInfo.graphicsDeviceType, Is.Not.EqualTo(GraphicsDeviceType.Null));
            byte[] png = Convert.FromBase64String(TinyPng);
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
            try
            {
                Assert.That(ImageConversion.LoadImage(texture, png, false), Is.True);
                Color32[] pixels = texture.GetPixels32();
                byte[] raw = ClassicAtlasPixels.TryDecode(png, 2, 2, false);
                Assert.That(raw, Is.Not.Null);
                Assert.That(raw.Length, Is.EqualTo(pixels.Length * 4));
                for (int i = 0; i < pixels.Length; i++)
                {
                    Assert.That(pixels[i].r, Is.EqualTo(raw[i * 4]));
                    Assert.That(pixels[i].g, Is.EqualTo(raw[i * 4 + 1]));
                    Assert.That(pixels[i].b, Is.EqualTo(raw[i * 4 + 2]));
                    Assert.That(pixels[i].a, Is.EqualTo(raw[i * 4 + 3]));
                }
            }
            finally { Object.Destroy(texture); }
        }

        /// <summary>Exercise real compact atlas upload and release CPU readability on a supported graphics device.</summary>
        [Test]
        public void AtlasR8UploadOnGraphicsDevice()
        {
            Assert.That(SystemInfo.graphicsDeviceType, Is.Not.EqualTo(GraphicsDeviceType.Null));
            Assert.That(SystemInfo.SupportsTextureFormat(TextureFormat.R8), Is.True,
                "The compact R8 atlas acceptance case requires an R8-capable graphics device.");
            var pixels = new ClassicAtlasPixels(new byte[] { 128, 0, 254, 255 }, true, true);
            var texture = pixels.Upload("Synthetic compact shadow", 2, 2);
            try
            {
                Assert.That(texture.format, Is.EqualTo(TextureFormat.R8));
                Assert.That(texture.isReadable, Is.False);
                Assert.That(texture.filterMode, Is.EqualTo(FilterMode.Point));
            }
            finally { Object.Destroy(texture); }
        }

        /// <summary>Dispose and reload a synthetic audio pack on a surviving host without leaking components.</summary>
        [UnityTest]
        public IEnumerator AudioPackCanBeDisposedTwiceAndReloaded()
        {
            string root = NewRoot();
            Directory.CreateDirectory(root);
            var host = new GameObject("AOC audio lifecycle test");
            LocalClassicAudioPack pack = null;
            try
            {
                byte[] pcm = { 0, 0 };
                string hash = Hash(pcm), id = hash.Substring(0, 32);
                File.WriteAllBytes(Path.Combine(root, id + ".pcm"), pcm);
                File.WriteAllText(Path.Combine(root, "audio.json"),
                    $"{{\"schema\":1,\"clips\":[{{\"id\":\"{id}\",\"sha256\":\"{hash}\",\"frames\":1,\"channels\":1,\"rate\":22050}}],\"groups\":[],\"bindings\":[]}}");
                for (int attempt = 0; attempt < 2; attempt++)
                {
                    pack = LocalClassicAudioPack.TryLoadFrom(root, host);
                    Assert.That(pack, Is.Not.Null);
                    Assert.That(host.GetComponents<AudioSource>().Length, Is.EqualTo(5));
                    pack.Reset(0);
                    pack.Dispose();
                    pack.Dispose();
                    yield return null;
                    Assert.That(host.GetComponents<AudioSource>(), Is.Empty);
                    Assert.That(host.GetComponents<AudioListener>(), Is.Empty);
                    pack = null;
                }
            }
            finally
            {
                pack?.Dispose();
                Object.Destroy(host);
                Directory.Delete(root, true);
            }
            yield return null;
        }

        /// <summary>Load a synthetic legacy terrain pack, reject an invalid mask and retry without stale textures.</summary>
        [UnityTest]
        public IEnumerator TerrainLegacyFallbackAndRetry()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || GraphicsSettings.currentRenderPipeline == null)
                Assert.Ignore("No supported render pipeline or graphics device.");
            string root = NewRoot(), id = LocalClassicTerrainPack.SeasonId(WorldSeason.Spring);
            string folder = Path.Combine(root, id), textures = Path.Combine(folder, "textures");
            Directory.CreateDirectory(root);
            LocalClassicTerrainPack pack = null;
            Texture2D mask = null;
            try
            {
                Expect("Local classic terrain unavailable;");
                Assert.That(LocalClassicTerrainPack.TryLoadFrom(root, WorldSeason.Spring, true), Is.Null);
                Directory.CreateDirectory(textures);
                byte[] png = Convert.FromBase64String(TinyPng);
                File.WriteAllBytes(Path.Combine(textures, "layer.png"), png);
                mask = new Texture2D(1024, 184, TextureFormat.RGBA32, false);
                mask.SetPixels32(new Color32[1024 * 184]); mask.Apply();
                byte[] maskPng = mask.EncodeToPNG();
                string maskPath = Path.Combine(folder, "transition-atlas.png");
                File.WriteAllBytes(maskPath, maskPng);
                var layers = new string[16];
                string hash = Hash(png);
                for (int i = 0; i < layers.Length; i++)
                    layers[i] = $"{{\"layer\":{i},\"width\":2,\"height\":2,\"path\":\"textures/layer.png\",\"sha256\":\"{hash}\"}}";
                File.WriteAllText(Path.Combine(folder, "runtime.json"),
                    $"{{\"schema\":1,\"id\":\"{id}\",\"maskSha256\":\"{Hash(maskPng)}\",\"layers\":[{string.Join(",", layers)}]}}");
                pack = LocalClassicTerrainPack.TryLoadFrom(root, WorldSeason.Spring, true);
                Assert.That(pack, Is.Not.Null);
                Assert.That(pack.HasAnimatedWater, Is.False);
                pack.Dispose(); pack = null;
                yield return null;

                File.WriteAllBytes(maskPath, new byte[] { 1, 2, 3 });
                Expect("Local classic terrain unavailable;");
                Assert.That(LocalClassicTerrainPack.TryLoadFrom(root, WorldSeason.Spring, true), Is.Null);
                File.WriteAllBytes(maskPath, maskPng);
                pack = LocalClassicTerrainPack.TryLoadFrom(root, WorldSeason.Spring, true);
                Assert.That(pack, Is.Not.Null);
                pack.Dispose(); pack = null;
                yield return null;
                LogAssert.NoUnexpectedReceived();
            }
            finally
            {
                pack?.Dispose();
                if (mask != null) Object.Destroy(mask);
                Directory.Delete(root, true);
            }
        }
    }
}
