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
                Expect("Optional fidelity HUD unavailable;");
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
